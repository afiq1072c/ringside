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
                case MoveSetup.IrishWhip: return IrishWhip(seq, ax, ay, dx, dir);
                case MoveSetup.CornerWhip: return CornerWhip(seq, ax, ay, dx, dir);
                case MoveSetup.TopRope: return TopRope(seq, ax, ay, dx, dy, landed, targetDown);
                case MoveSetup.Springboard: return Springboard(seq, ax, ay, dx, dy, dir, landed);
                case MoveSetup.RopeRun: return RopeRun(seq, ax, ay, dx, dy, dir);
                case MoveSetup.Grounded: return Grounded(seq, ax, ay, dx, dy, dir);
                default: return new MovePlan { Setup = MoveSetup.None, Facing = dir };
            }
        }

        /// <summary>
        /// Irish whip: the attacker grabs the wrist (locked arm's length), whips the victim to the far ropes, the ropes
        /// give as he rebounds, and he runs back into the follow-up, arriving on its contact frame.
        /// </summary>
        public static MovePlan IrishWhip(MoveSequence seq, float ax, float ay, float dx, int dir)
        {
            float gx = ax + dir * Balance.PixelWhipGrabDx;
            float rx = PixelRopes.SideRopeX(dir, ay) - dir * Balance.PixelReboundInsetPx;
            int contact = ContactFrame(seq);
            float meet = ax + dir * (LungePx(seq, contact) + (contact < seq.HitFrame ? 10 : 15));
            int grab = Balance.PixelWhipHoldFrames, thr = Balance.PixelWhipThrowFrames;

            var def = new PixelPath(dx, ay)
                .To(gx, ay, 4, PixelPosesExtra.WhipHeld).Face(-dir)
                .Hold(grab - 4, PixelPosesExtra.WhipHeld)
                .To(gx + dir * 8, ay, thr, PixelPosesExtra.WhipSent).Face(dir)
                .To(rx, ay, RunFrames(gx + dir * 8, rx), PixelPosesExtra.RunToken).Face(dir)
                .Hold(Balance.PixelReboundFrames, PixelPosesExtra.Rebound).Ropes(RopeTouch.Rebound(SideOf(dir)))
                .To(meet, ay, RunFrames(rx, meet), PixelPosesExtra.RunToken).Face(-dir);
            var atk = new PixelPath(ax, ay)
                .Hold(grab, PixelPosesExtra.WhipGrab).Face(dir)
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

        /// <summary>Whip into the corner: the victim hits the turnbuckle (ropes shake), then the attacker charges in.</summary>
        public static MovePlan CornerWhip(MoveSequence seq, float ax, float ay, float dx, int dir)
        {
            int corner = dir > 0 ? 1 : 0;
            CornerSpot(corner, out float cx, out float cy);
            float gx = ax + dir * Balance.PixelWhipGrabDx;
            int grab = Balance.PixelWhipHoldFrames, thr = Balance.PixelWhipThrowFrames;
            int run = Math.Max(RunFrames(gx, cx), RunFrames(ay, cy));
            var def = new PixelPath(dx, ay)
                .To(gx, ay, 4, PixelPosesExtra.WhipHeld).Face(-dir)
                .Hold(grab - 4, PixelPosesExtra.WhipHeld)
                .To(gx + dir * 6, ay, thr, PixelPosesExtra.WhipSent).Face(dir)
                .To(cx, cy, run, PixelPosesExtra.RunToken).Face(dir)
                .Hold(Balance.PixelCornerHitFrames, PixelPosesExtra.CornerHit).Ropes(RopeTouch.CornerHit(corner)).Face(-dir);
            var atk = new PixelPath(ax, ay)
                .Hold(grab, PixelPosesExtra.WhipGrab).Face(dir)
                .Hold(thr, PixelPosesExtra.WhipThrow)
                .Hold(Math.Max(1, def.TotalFrames - grab - thr - Balance.PixelCornerHitFrames / 2), PoseNames.Ready);
            // The charge: the sequence's running keys, carried to the corner on a path that lands on the hit frame.
            var during = new PixelPath(ax, ay).To(cx - dir * 12, cy + 1, Math.Max(1, seq.HitFrame)).Face(dir);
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

        /// <summary>Running start: bounce off the ropes behind, then the charge lands on the hit frame.</summary>
        public static MovePlan RopeRun(MoveSequence seq, float ax, float ay, float dx, float dy, int dir)
        {
            float rx = PixelRopes.SideRopeX(-dir, ay) + dir * Balance.PixelReboundInsetPx;
            var atk = new PixelPath(ax, ay)
                .To(rx, ay, RunFrames(ax, rx), PixelPosesExtra.RunToken).Face(-dir)
                .Hold(Balance.PixelReboundFrames, PixelPosesExtra.Rebound).Ropes(RopeTouch.Rebound(SideOf(-dir))).Face(-dir);
            var during = new PixelPath(rx, ay).To(dx - dir * 14, dy, Math.Max(4, seq.HitFrame)).Face(dir);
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
