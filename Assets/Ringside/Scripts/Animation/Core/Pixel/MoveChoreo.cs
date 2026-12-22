using System;

namespace Ringside.Animation.Pixel
{
    /// <summary>
    /// How a move is staged on screen: paths that run before the exchange (the set-up), when the exchange starts,
    /// and paths that run with it (the flight of a dive, the victim rolling away). Screen px, frames at 60 fps.
    /// </summary>
    public sealed class MovePlan
    {
        public MoveSetup Setup;
        public PixelPath AtkSetup, DefSetup;
        /// <summary>Frames after the set-up starts at which the exchange (the sequence) begins.</summary>
        public int ExchangeAt;
        /// <summary>Paths started together with the exchange (null = keep whatever path is running).</summary>
        public PixelPath AtkDuring, DefDuring;
        /// <summary>Core pose the defender holds once his set-up path is over (null = leave it).</summary>
        public string DefPose;
        /// <summary>Attacker facing for the exchange.</summary>
        public int Facing = 1;
        /// <summary>Frame (of the set-up paths) at which a body hits the turnbuckle (impact fx), 0 = none.</summary>
        public int ImpactAt;
        /// <summary>The corner the staging works (0 back-left, 1 back-right), -1 = none.</summary>
        public int Corner = -1;
    }

    /// <summary>
    /// Pure choreography for the presentation-level set-ups (<see cref="MoveSetup"/>): the Irish whip (wrist grab,
    /// whip, rebound off the ropes into the follow-up), the corner whip, climbing the turnbuckle and diving off it,
    /// the springboard, the running start and taking the victim to the mat. The Unity director and the headless
    /// preview build the same plans.
    /// </summary>
    public static class MoveChoreo
    {
        static int RunFrames(float from, float to) => Math.Max(4, (int)Math.Round(Math.Abs(to - from) / Balance.PixelRunPxPerFrame));
        static int WalkFrames(float fx, float fy, float tx, float ty) =>
            Math.Max(4, (int)Math.Round(Math.Sqrt((tx - fx) * (tx - fx) + (ty - fy) * (ty - fy)) / Balance.PixelWalkPxPerFrame));

        /// <summary>Frames for the whipped man to reach the grab at (gx, ay) without covering it in one hop.</summary>
        static int GrabFrames(float fx, float fy, float gx, float ay) =>
            Math.Max(4, (int)Math.Ceiling(Math.Sqrt((gx - fx) * (gx - fx) + (ay - fy) * (ay - fy)) / Balance.PixelGrapplePullPxPerFrame));

        static RopeSide SideOf(int dir) => dir > 0 ? RopeSide.Right : RopeSide.Left;

        /// <summary>Frames from the start of <paramref name="seq"/> to its first locked grapple frame, or to the hit.</summary>
        public static int ContactFrame(MoveSequence seq)
        {
            if (seq == null) return 0;
            int f = 0;
            foreach (var k in seq.Keys)
            {
                if (PixelGrapplePairs.TryGet(PixelPoseMap.SpriteFor(k.PoseName), out _)) return f;
                f += k.Frames;
                if (k.IsHit) return f;
            }
            return f;
        }

        /// <summary>Forward travel (px) of the sequence's lunges up to <paramref name="frame"/>.</summary>
        public static float LungePx(MoveSequence seq, int frame)
        {
            float px = 0f; int f = 0;
            if (seq == null) return 0f;
            foreach (var k in seq.Keys)
            {
                if (f >= frame) break;
                float part = Math.Min(1f, (frame - f) / (float)k.Frames);
                px += k.Lunge * part * Balance.PixelPPU;
                f += k.Frames;
            }
            return px;
        }

        /// <summary>Frames of the leading keys that stand on the turnbuckle (perch, perch-b) before the jump.</summary>
        public static int PerchFrames(MoveSequence seq)
        {
            int f = 0;
            foreach (var k in seq.Keys)
            {
                if (k.PoseName != PixelPosesExtra.Perch && k.PoseName != PixelPosesExtra.PerchB) break;
                f += k.Frames;
            }
            return f;
        }

        /// <summary>The back corner a top-rope move climbs: the one on the attacker's side of the ring.</summary>
        public static int CornerFor(float ax) => ax < Balance.PixelRingCenterX ? 0 : 1;

        /// <summary>Where a wrestler stands to climb <paramref name="corner"/> (feet, in front of the post).</summary>
        public static void ClimbSpot(int corner, out float x, out float y)
        {
            PixelLayout.PostBase(corner, out int px, out int py);
            int s = corner % 2 == 0 ? -1 : 1;
            x = px - s * Balance.PixelCornerStandPx * 0.5f;
            y = py + 4;
        }

        /// <summary>Where the corner-whip victim stands (back to the turnbuckle).</summary>
        public static void CornerSpot(int corner, out float x, out float y)
        {
            PixelLayout.PostBase(corner, out int px, out int py);
            int s = corner % 2 == 0 ? -1 : 1;
            x = px - s * Balance.PixelCornerStandPx;
            y = py + 6;
        }

        /// <summary>The plan for <paramref name="setup"/>: attacker at (ax, ay), defender at (dx, dy), sequence
        /// <paramref name="seq"/>; <paramref name="landed"/> = the sim says it hit.</summary>
        public static MovePlan Plan(MoveSetup setup, MoveSequence seq, float ax, float ay, float dx, float dy, bool landed, bool targetDown)
        {
            int dir = dx >= ax ? 1 : -1;
            switch (setup)
            {
                case MoveSetup.IrishWhip: return IrishWhip(seq, ax, ay, dx, dir, dy);
                case MoveSetup.CornerWhip: return CornerWhip(seq, ax, ay, dx, dir, dy);
                case MoveSetup.TopRope: return TopRope(seq, ax, ay, dx, dy, landed, targetDown);
                case MoveSetup.Springboard: return Springboard(seq, ax, ay, dx, dy, dir, landed);
                case MoveSetup.RopeRun: return RopeRun(seq, ax, ay, dx, dy, dir);
                case MoveSetup.Grounded: return Grounded(seq, ax, ay, dx, dy, dir);
                case MoveSetup.CornerSend: return CornerSend(ax, ay, dx, dir, dy);
                case MoveSetup.Superplex: return Superplex(seq, ax, ay, dx, dy, landed);
                default: return new MovePlan { Setup = MoveSetup.None, Facing = dir };
            }
        }

        /// <summary>
        /// Irish whip: the attacker grabs the wrist (locked arm's length), whips the victim to the far ropes, the ropes
        /// give as he rebounds, and he runs back into the follow-up, arriving on its contact frame.
        /// </summary>
        public static MovePlan IrishWhip(MoveSequence seq, float ax, float ay, float dx, int dir, float? dy = null)
        {
            float gx = ax + dir * Balance.PixelWhipGrabDx;
            float rx = PixelRopes.SideRopeX(dir, ay) - dir * Balance.PixelReboundInsetPx;
            int contact = ContactFrame(seq);
            float meet = ax + dir * (LungePx(seq, contact) + (contact < seq.HitFrame ? 10 : 15));
            int grab = Balance.PixelWhipHoldFrames, thr = Balance.PixelWhipThrowFrames;

            int reach = GrabFrames(dx, dy ?? ay, gx, ay);
            var def = new PixelPath(dx, dy ?? ay)
                .To(gx, ay, reach, PixelPosesExtra.WhipHeld).Face(-dir)
                .Hold(grab - reach, PixelPosesExtra.WhipHeld)
                .To(gx + dir * 8, ay, thr, PixelPosesExtra.WhipSent).Face(dir)
                .To(rx, ay, RunFrames(gx + dir * 8, rx), PixelPosesExtra.RunToken).Face(dir)
                .Hold(Balance.PixelReboundFrames, PixelPosesExtra.Rebound).Ropes(RopeTouch.Rebound(SideOf(dir)))
                .To(meet, ay, RunFrames(rx, meet), PixelPosesExtra.RunToken).Face(-dir);
            var atk = new PixelPath(ax, ay)
                .Hold(Math.Max(grab, reach), PixelPosesExtra.WhipGrab).Face(dir)
                .Hold(thr, PixelPosesExtra.WhipThrow)
                .Hold(2, PoseNames.Ready);
            return new MovePlan
            {
                Setup = MoveSetup.IrishWhip, AtkSetup = atk, DefSetup = def, Facing = dir,
                ExchangeAt = Math.Max(atk.TotalFrames, def.TotalFrames - contact),
            };
        }

        /// <summary>
        /// The rope-run hub (docs/sequential_wrestling_research.md): the man already sent into the ropes by the last
        /// link (a whip, a push off, a duck) runs on to the far ropes, rebounds and comes back into this link,
        /// arriving on its contact frame. The man in control waits, ready. No grab: the whip was the previous link.
        /// </summary>
        public static MovePlan RopeRunIn(MoveSequence seq, float ax, float ay, float dx, int dir)
        {
            float rx = PixelRopes.SideRopeX(dir, ay) - dir * Balance.PixelReboundInsetPx;
            int contact = ContactFrame(seq);
            float meet = ax + dir * (LungePx(seq, contact) + (contact < seq.HitFrame ? 10 : 15));
            if (Math.Abs(rx - dx) < 6) dx = rx - dir * 6;
            var def = new PixelPath(dx, ay)
                .To(rx, ay, RunFrames(dx, rx), PixelPosesExtra.RunToken).Face(dir)
                .Hold(Balance.PixelReboundFrames, PixelPosesExtra.Rebound).Ropes(RopeTouch.Rebound(SideOf(dir)))
                .To(meet, ay, RunFrames(rx, meet), PixelPosesExtra.RunToken).Face(-dir);
            var atk = new PixelPath(ax, ay).Hold(2, PoseNames.Ready).Face(dir);
            return new MovePlan
            {
                Setup = MoveSetup.IrishWhip, AtkSetup = atk, DefSetup = def, Facing = dir,
                ExchangeAt = Math.Max(atk.TotalFrames, def.TotalFrames - contact),
            };
        }

        /// <summary>The corner the man at screen x <paramref name="x"/> is in (back-left 0 / back-right 1).</summary>
        public static int CornerOf(float x) => x < Balance.PixelRingCenterX ? 0 : 1;

        /// <summary>Direction (+1 right / -1 left) from a corner toward the ring centre.</summary>
        public static int InwardOf(int corner) => corner % 2 == 0 ? 1 : -1;

        /// <summary>True when a body at (<paramref name="x"/>, <paramref name="y"/>) is standing in a back corner (the whip put him there).</summary>
        public static bool InCorner(float x, float y, out int corner)
        {
            corner = CornerOf(x);
            CornerSpot(corner, out float cx, out float cy);
            return Math.Abs(x - cx) <= Balance.PixelCornerNearPx && Math.Abs(y - cy) <= Balance.PixelCornerNearPx;
        }

        /// <summary>
        /// The corner whip as a link of an exchange (no follow-up in it: the next link carries on from the corner). The victim is whipped
        /// to the nearest corner in the whip's direction, runs in, hits the turnbuckle (the ropes shake) and slumps against it; he stays
        /// pinned there, upright and dazed, until the next link takes over (or staggers out if none comes).
        /// </summary>
        public static MovePlan CornerSend(float ax, float ay, float dx, int dir, float? dy = null)
        {
            int corner = dir > 0 ? 1 : 0;
            CornerSpot(corner, out float cx, out float cy);
            float gx = ax + dir * Balance.PixelWhipGrabDx;
            int grab = Balance.PixelWhipHoldFrames, thr = Balance.PixelWhipThrowFrames;
            int run = Math.Max(RunFrames(gx, cx), RunFrames(ay, cy));
            int hit = Balance.PixelCornerHitFrames;
            int reach = GrabFrames(dx, dy ?? ay, gx, ay);
            var def = new PixelPath(dx, dy ?? ay)
                .To(gx, ay, reach, PixelPosesExtra.WhipHeld).Face(-dir)
                .Hold(grab - reach, PixelPosesExtra.WhipHeld)
                .To(gx + dir * 6, ay, thr, PixelPosesExtra.WhipSent).Face(dir)
                .To(cx, cy, run, PixelPosesExtra.RunToken).Face(dir)
                .Hold(hit, PixelPosesExtra.CornerHit).Ropes(RopeTouch.CornerHit(corner)).Face(InwardOf(corner));
            int impactAt = def.TotalFrames - hit;
            def.Hold(2, PixelPosesExtra.CornerHit);
            int holdAt = def.TotalFrames;
            def.Hold(Balance.PixelCornerHoldFrames, PixelPosesExtra.CornerHit);
            AppendStaggerOut(def, corner, cx, cy);
            var atk = new PixelPath(ax, ay)
                .Hold(Math.Max(grab, reach), PixelPosesExtra.WhipGrab).Face(dir)
                .Hold(thr, PixelPosesExtra.WhipThrow)
                .Hold(Math.Max(1, holdAt - Math.Max(grab, reach) - thr), PoseNames.Ready);
            return new MovePlan
            {
                Setup = MoveSetup.CornerSend, AtkSetup = atk, DefSetup = def, Facing = dir, DefPose = PixelPosesExtra.CornerHit,
                ExchangeAt = holdAt, ImpactAt = impactAt, Corner = corner,
            };
        }

        /// <summary>He comes off the buckle dazed: a few steps toward the ring centre onto the fighting line.</summary>
        public static void AppendStaggerOut(PixelPath p, int corner, float cx, float cy)
        {
            int inward = InwardOf(corner);
            float ox = cx + inward * Balance.PixelCornerStaggerOutPx;
            p.To(ox, Balance.PixelFeetY, Balance.PixelCornerStaggerFrames, PoseNames.Stagger).Face(inward);
        }

        /// <summary>The man working the corner walks up to the man in the buckle (the gap he strikes from) and squares up to him.</summary>
        public static PixelPath CornerApproach(float ax, float ay, float vx, float vy)
        {
            int dir = vx >= ax ? 1 : -1;
            float tx = vx - dir * Balance.PixelCornerWorkGapPx, ty = vy;
            if (Math.Abs(ax - tx) < 2 && Math.Abs(ay - ty) < 2) return new PixelPath(ax, ay).Hold(2, PoseNames.Ready).Face(dir);
            return new PixelPath(ax, ay).To(tx, ty, WalkFrames(ax, ay, tx, ty), PixelPath.Walk).Face(dir).Hold(2, PoseNames.Ready).Face(dir);
        }

        /// <summary>Back off for a run at the man in the corner (a splash or a clothesline): a few steps away, then he charges on the hit frame.</summary>
        public static PixelPath CornerBackOff(float ax, float ay, float vx, float vy)
        {
            int dir = vx >= ax ? 1 : -1;
            float tx = vx - dir * Balance.PixelCornerChargeBackPx;
            tx = Math.Max(Balance.PixelRingCenterX - 100f, Math.Min(Balance.PixelRingCenterX + 100f, tx));
            if (Math.Abs(ax - tx) < 8) return new PixelPath(ax, ay).Hold(2, PoseNames.Ready).Face(dir);
            return new PixelPath(ax, ay).To(tx, vy, WalkFrames(ax, ay, tx, vy), PixelPath.Walk).Face(dir).Hold(3, PoseNames.Ready).Face(dir);
        }

        /// <summary>The charge into the man in the corner: the sequence's running keys, carried from where he stands to the buckle, landing on the hit frame.</summary>
        public static PixelPath CornerCharge(MoveSequence seq, float ax, float ay, float vx, float vy)
        {
            int dir = vx >= ax ? 1 : -1;
            int frames = Math.Max(1, seq.HitFrame);
            var path = new PixelPath(ax, ay);
            if (seq.Name != "Corner Splash" || frames <= Balance.PixelSplashLeapFrames) return path.To(vx - dir * 12f, vy + 1f, frames).Face(dir);
            // A straight run in along the mat, then he leaves the ground for the last few frames and crashes chest first into the man in
            // the buckle (the ropes shake on the contact), and rolls off the body a few pixels as the man slumps.
            InCorner(vx, vy, out int corner);
            float t = (frames - Balance.PixelSplashLeapFrames) / (float)frames, takeX = vx - dir * Balance.PixelSplashTakeoffPx;
            return path.To(takeX, ay + (vy + 1f - ay) * t, frames - Balance.PixelSplashLeapFrames).Face(dir)
                       .To(vx - dir * 10f, vy + 1f, Balance.PixelSplashLeapFrames).Lifted(0, Balance.PixelSplashLiftPx).Face(dir)
                       .To(vx - dir * 16f, vy + 1f, 14).Lifted(Balance.PixelSplashLiftPx, 0).Face(dir).Ropes(RopeTouch.CornerHit(corner));
        }

        /// <summary>
        /// After a corner exchange that ends there (a splash, a superplex, a counter): the victim sells in the buckle, then staggers out
        /// onto the fighting line (<paramref name="delay"/> = frames his sell takes); the attacker walks out of the corner after his move.
        /// </summary>
        public static PixelPath CornerExit(float vx, float vy, int corner, int delay)
        {
            CornerSpot(corner, out float cx, out float cy);
            var p = new PixelPath(vx, vy, delay);
            AppendStaggerOut(p, corner, vx, vy);
            return p;
        }

        /// <summary>The attacker walks back to the fighting line, toward the ring centre, <paramref name="delay"/> frames after his move starts.</summary>
        public static PixelPath WalkOut(float x, float y, int corner, int delay, int pxIn)
        {
            float tx = x + InwardOf(corner) * pxIn;
            return new PixelPath(x, y, delay).To(tx, Balance.PixelFeetY, WalkFrames(x, y, tx, Balance.PixelFeetY), PixelPath.Walk).Face(InwardOf(corner));
        }

        /// <summary>
        /// Superplex: the victim (already in the corner, or walked there) is sat up on the top turnbuckle; the attacker climbs beside him
        /// (the ropes sag), balances, and the exchange hoists him and falls into the ring with him on the hit frame. A superplex the
        /// sim says was blocked (<paramref name="landed"/> false): the attacker is shoved off and crashes.
        /// </summary>
        public static MovePlan Superplex(MoveSequence seq, float ax, float ay, float dx, float dy, bool landed)
        {
            int corner = CornerOf(dx);
            int inward = InwardOf(corner), s = -inward;      // s: toward the post
            PixelLayout.PostBase(corner, out int px, out int py);
            float vx = px + s * 0f - s * 4f, vy = py + 6f;     // the seat: on the buckle, a little in front of the post
            float climbX = vx - s * Balance.PixelSuperplexGapPx, climbY = py + 4f;
            int lift = Balance.PixelPerchLiftPx, seat = Balance.PixelSuperplexSeatLiftPx, step = Balance.PixelClimbStepFrames;

            // The victim backs into the buckle, is sat up on it and held there.
            CornerSpot(corner, out float sx, out float sy);
            bool already = Math.Abs(dx - sx) < 4 && Math.Abs(dy - sy) < 4;
            var def = new PixelPath(dx, dy);
            if (!already) def.To(sx, sy, Math.Max(Balance.PixelGroundedStaggerFrames, WalkFrames(dx, dy, sx, sy) / 2), PoseNames.Stagger).Face(s);
            def.Hold(8, PixelPosesExtra.CornerHit).Face(inward).Ropes(RopeTouch.CornerHit(corner))
               .To(vx, vy, 4, PixelPosesExtra.CornerHit)
               .Hold(Balance.PixelSuperplexSeatFrames, PixelPosesExtra.PerchSeated).Face(inward).Lifted(0, seat).Ropes(RopeTouch.Climb(corner));
            int seated = def.TotalFrames;

            // The attacker steps up beside him and climbs.
            var atk = new PixelPath(ax, ay)
                .To(climbX, climbY, WalkFrames(ax, ay, climbX, climbY), PixelPath.Walk).Face(s)
                .Hold(step, PixelPosesExtra.RopeClimb).Facing(PixelDepth.Up).Lifted(0, Balance.PixelClimbStep1LiftPx).Ropes(RopeTouch.Climb(corner))
                .Hold(step, PixelPosesExtra.RopeClimbB).Facing(PixelDepth.Up).Lifted(Balance.PixelClimbStep1LiftPx, Balance.PixelClimbStep2LiftPx).Ropes(RopeTouch.Climb(corner))
                .Hold(4, PixelPosesExtra.Perch).Face(s).Lifted(Balance.PixelClimbStep2LiftPx, lift).Ropes(RopeTouch.Climb(corner));
            int at = Math.Max(atk.TotalFrames, seated);
            atk.Hold(at - atk.TotalFrames + 2, PixelPosesExtra.Perch).Lifted(lift, lift).Ropes(RopeTouch.Climb(corner));
            def.Hold(at - def.TotalFrames + 2, PixelPosesExtra.PerchSeated).Lifted(seat, seat).Ropes(RopeTouch.Climb(corner));

            // The exchange: heave him up on the buckle, then both fall into the ring (landing on the hit frame).
            int perch = PerchFrames(seq);
            int heave = 0, f = 0;
            foreach (var k in seq.Keys) { f += k.Frames; if (k.PoseName == PixelPosesExtra.Superplex) { heave = f; break; } }
            int hold = Math.Max(perch, heave - Balance.SeqHoldStruggleFrames); // up on the top through most of the heave
            int flight = Math.Max(4, seq.HitFrame - hold);
            float landX = climbX + inward * 10f, landY = Math.Max(climbY, Balance.PixelRingBackY + 8f);
            var during = new PixelPath(climbX, climbY)
                .Hold(hold, null).Lifted(lift, lift).Ropes(RopeTouch.Climb(corner));
            PixelPath defDuring = null;
            if (landed)
            {
                during.To(landX, landY, flight, null, 8).Lifted(lift, 0).Ropes(RopeTouch.Climb(corner));
            }
            else
            {
                during.To(climbX + inward * 16f, landY, flight, null, 10).Lifted(lift, 0);
                during.Hold(Balance.PixelCrashFrames, PoseNames.Down).Hold(10, PixelPosesExtra.HurtGut);
                defDuring = new PixelPath(vx, vy, 0).Hold(seq.HitFrame + 4, PixelPosesExtra.PerchSeated).Lifted(seat, seat)
                    .To(vx + inward * 6f, vy + 2f, 8, PoseNames.Stagger).Lifted(seat, 0);
            }
            return new MovePlan
            {
                Setup = MoveSetup.Superplex, AtkSetup = atk, DefSetup = def, AtkDuring = during, DefDuring = defDuring,
                Facing = s, DefPose = null, ExchangeAt = at, Corner = corner,
            };
        }

        /// <summary>Whip into the corner: the victim hits the turnbuckle (ropes shake), then the attacker charges in.</summary>
        public static MovePlan CornerWhip(MoveSequence seq, float ax, float ay, float dx, int dir, float? dy = null)
        {
            int corner = dir > 0 ? 1 : 0;
            CornerSpot(corner, out float cx, out float cy);
            float gx = ax + dir * Balance.PixelWhipGrabDx;
            int grab = Balance.PixelWhipHoldFrames, thr = Balance.PixelWhipThrowFrames;
            int run = Math.Max(RunFrames(gx, cx), RunFrames(ay, cy));
            int reach = GrabFrames(dx, dy ?? ay, gx, ay);
            var def = new PixelPath(dx, dy ?? ay)
                .To(gx, ay, reach, PixelPosesExtra.WhipHeld).Face(-dir)
                .Hold(grab - reach, PixelPosesExtra.WhipHeld)
                .To(gx + dir * 6, ay, thr, PixelPosesExtra.WhipSent).Face(dir)
                .To(cx, cy, run, PixelPosesExtra.RunToken).Face(dir)
                .Hold(Balance.PixelCornerHitFrames, PixelPosesExtra.CornerHit).Ropes(RopeTouch.CornerHit(corner)).Face(-dir);
            var atk = new PixelPath(ax, ay)
                .Hold(Math.Max(grab, reach), PixelPosesExtra.WhipGrab).Face(dir)
                .Hold(thr, PixelPosesExtra.WhipThrow)
                .Hold(Math.Max(1, def.TotalFrames - Math.Max(grab, reach) - thr - Balance.PixelCornerHitFrames / 2), PoseNames.Ready);
            // The charge: run at a runner's pace; the last stretch is under the sequence's running keys and lands on the hit frame.
            var during = Charge(atk, ax, ay, cx - dir * 12, cy + 1, Math.Max(1, seq.HitFrame), dir);
            return new MovePlan
            {
                Setup = MoveSetup.CornerWhip, AtkSetup = atk, DefSetup = def, AtkDuring = during, Facing = dir,
                DefPose = PixelPosesExtra.CornerHit, ExchangeAt = atk.TotalFrames,
            };
        }

        /// <summary>
        /// Top rope: the victim staggers toward the corner (and goes down for a splash / elbow / moonsault), the attacker
        /// walks to the back turnbuckle, climbs it in two steps (the ropes take his weight), balances on top, and flies;
        /// the flight lands on the hit frame. A miss: the victim rolls away and the attacker crashes.
        /// </summary>
        public static MovePlan TopRope(MoveSequence seq, float ax, float ay, float dx, float dy, bool landed, bool targetDown)
        {
            int corner = CornerFor(ax);
            int s = corner % 2 == 0 ? -1 : 1;            // which side the corner is on
            int face = -s;                               // facing back into the ring
            ClimbSpot(corner, out float cx, out float cy);
            PixelLayout.PostBase(corner, out int px, out int py);
            float tx = px + face * Balance.PixelDiveTargetDx, ty = py + Balance.PixelDiveTargetDy;

            int walk = WalkFrames(ax, ay, cx, cy);
            int step = Balance.PixelClimbStepFrames;
            var atk = new PixelPath(ax, ay)
                .To(cx, cy, walk, PixelPath.Walk)
                .Hold(step, PixelPosesExtra.RopeClimb).Facing(PixelDepth.Up).Lifted(0, Balance.PixelClimbStep1LiftPx).Ropes(RopeTouch.Climb(corner))
                .Hold(step, PixelPosesExtra.RopeClimbB).Facing(PixelDepth.Up).Lifted(Balance.PixelClimbStep1LiftPx, Balance.PixelClimbStep2LiftPx).Ropes(RopeTouch.Climb(corner))
                .Hold(4, PixelPosesExtra.Perch).Face(face).Lifted(Balance.PixelClimbStep2LiftPx, Balance.PixelPerchLiftPx).Ropes(RopeTouch.Climb(corner));

            int stagger = Math.Max(Balance.PixelGroundedStaggerFrames, WalkFrames(dx, dy, tx, ty) / 2);
            var def = new PixelPath(dx, dy).To(tx, ty, stagger, PoseNames.Stagger).Face(-face);
            if (targetDown) def.Hold(Balance.PixelGroundedFallFrames, PoseNames.Thrown).Hold(2, PoseNames.Down);
            else def.Hold(4, PoseNames.HitReact).Hold(2, PixelPosesExtra.HurtHead);

            int perch = PerchFrames(seq);
            int flight = Math.Max(4, seq.HitFrame - perch);
            float landX = tx - face * (targetDown ? 4 : 12);
            int lift = Balance.PixelPerchLiftPx;
            var during = new PixelPath(cx, cy)
                .Hold(perch, null).Lifted(lift, lift).Ropes(RopeTouch.Climb(corner))
                .To(landX, ty, flight, null, Balance.PixelTopRopeArcPx).Lifted(lift, 0).Ropes(RopeTouch.Climb(corner));
            PixelPath defDuring = null;
            if (!landed)
            {
                during.Hold(Balance.PixelCrashFrames, PoseNames.Down).Hold(10, PixelPosesExtra.HurtGut);
                float rollTo = tx + face * Balance.PixelDodgeRollPx;
                defDuring = new PixelPath(tx, ty, Math.Max(0, seq.HitFrame - Balance.PixelDodgeRollFrames))
                    .To(rollTo, ty, Balance.PixelDodgeRollFrames, PixelPosesExtra.Roll)
                    .Hold(Balance.PixelKneelFrames, PixelPosesExtra.Kneel)
                    .Hold(8, PoseNames.GetUp);
            }
            // Stay up on the turnbuckle until the dive takes over (a couple of spare frames so he never drops).
            int at = Math.Max(atk.TotalFrames, def.TotalFrames);
            atk.Hold(at - atk.TotalFrames + 2, PixelPosesExtra.Perch).Lifted(lift, lift).Ropes(RopeTouch.Climb(corner));
            return new MovePlan
            {
                Setup = MoveSetup.TopRope, AtkSetup = atk, DefSetup = def, AtkDuring = during, DefDuring = defDuring,
                Facing = face, DefPose = targetDown ? PoseNames.Down : PoseNames.Stagger,
                ExchangeAt = at,
            };
        }

        /// <summary>Springboard: run to the ropes behind, step up onto them (they sag), and fly back at the victim.</summary>
        public static MovePlan Springboard(MoveSequence seq, float ax, float ay, float dx, float dy, int dir, bool landed)
        {
            float rx = PixelRopes.SideRopeX(-dir, ay) + dir * Balance.PixelReboundInsetPx;
            int lift = Balance.PixelSpringboardLiftPx;
            var atk = new PixelPath(ax, ay)
                .To(rx, ay, RunFrames(ax, rx), PixelPosesExtra.RunToken).Face(-dir)
                .Hold(6, PixelPosesExtra.RopeStep).Face(dir).Lifted(0, lift).Ropes(RopeTouch.Springboard(SideOf(-dir)));
            int at = atk.TotalFrames;
            atk.Hold(2, PixelPosesExtra.RopeStep).Lifted(lift, lift).Ropes(RopeTouch.Springboard(SideOf(-dir)));
            float landX = dx - dir * 12;
            var during = new PixelPath(rx, ay)
                .To(landX, dy, Math.Max(4, seq.HitFrame), null, Balance.PixelTopRopeArcPx).Lifted(lift, 0).Ropes(RopeTouch.Springboard(SideOf(-dir)));
            PixelPath defDuring = null;
            if (!landed)
            {
                during.Hold(Balance.PixelCrashFrames, PoseNames.Down);
                defDuring = new PixelPath(dx, dy, Math.Max(0, seq.HitFrame - 10)).To(dx + dir * 18, dy, 10, PoseNames.Ready).Face(-dir);
            }
            return new MovePlan { Setup = MoveSetup.Springboard, AtkSetup = atk, AtkDuring = during, DefDuring = defDuring, Facing = dir, ExchangeAt = at };
        }

        /// <summary>
        /// A run from (x, y) to (tx, ty) that ends <paramref name="hit"/> frames into the move: whatever is too far to run in that
        /// time is added to <paramref name="setup"/> (run before the move starts). Returns the part that runs with the move.
        /// </summary>
        static PixelPath Charge(PixelPath setup, float x, float y, float tx, float ty, int hit, int face)
        {
            int total = RunFrames(x, tx);
            if (total > hit)
            {
                float t = (total - hit) / (float)total;
                float mx = x + (tx - x) * t, my = y + (ty - y) * t;
                setup.To(mx, my, total - hit, PixelPosesExtra.RunToken).Face(face);
                x = mx; y = my;
            }
            return new PixelPath(x, y).To(tx, ty, hit, total > hit ? PixelPosesExtra.RunToken : null).Face(face);
        }

        /// <summary>Running start: bounce off the ropes behind, then the charge lands on the hit frame.</summary>
        public static MovePlan RopeRun(MoveSequence seq, float ax, float ay, float dx, float dy, int dir)
        {
            float rx = PixelRopes.SideRopeX(-dir, ay) + dir * Balance.PixelReboundInsetPx;
            var atk = new PixelPath(ax, ay)
                .To(rx, ay, RunFrames(ax, rx), PixelPosesExtra.RunToken).Face(-dir)
                .Hold(Balance.PixelReboundFrames, PixelPosesExtra.Rebound).Ropes(RopeTouch.Rebound(SideOf(-dir))).Face(-dir);
            var during = Charge(atk, rx, ay, dx - dir * 14, dy, Math.Max(4, seq.HitFrame), dir);
            return new MovePlan { Setup = MoveSetup.RopeRun, AtkSetup = atk, AtkDuring = during, Facing = dir, ExchangeAt = atk.TotalFrames };
        }

        /// <summary>Take the victim to the mat first (stagger, fall), the attacker steps up beside him.</summary>
        public static MovePlan Grounded(MoveSequence seq, float ax, float ay, float dx, float dy, int dir)
        {
            var def = new PixelPath(dx, dy)
                .Hold(Balance.PixelGroundedStaggerFrames / 2, PoseNames.Stagger)
                .Hold(Balance.PixelGroundedFallFrames, PoseNames.Thrown)
                .Hold(2, PoseNames.Down);
            float stand = dx - dir * Balance.PixelGroundedGapPx;
            var atk = new PixelPath(ax, ay).To(stand, dy, Math.Max(def.TotalFrames, WalkFrames(ax, ay, stand, dy)), PixelPath.Walk).Face(dir);
            return new MovePlan
            {
                Setup = MoveSetup.Grounded, AtkSetup = atk, DefSetup = def, Facing = dir, DefPose = PoseNames.Down,
                ExchangeAt = Math.Max(atk.TotalFrames, def.TotalFrames),
            };
        }
    }
}
