using System;
using System.Collections.Generic;

namespace Ringside.Animation.Pixel
{
    /// <summary>One leg of a scripted path: travel to (X, Y) screen px over Frames, with an optional hop arc.</summary>
    public struct PathLeg
    {
        public int Frames;
        public float X, Y;
        /// <summary>Peak lift (px) of a sine arc over this leg (0 = on the ground).</summary>
        public int Arc;
        /// <summary>Sprite to force during this leg: a sprite name, <see cref="PixelPath.Walk"/> for the walk cycle,
        /// or null to let the pose animator decide.</summary>
        public string Sprite;
        /// <summary>Ease out (fast start, soft landing) instead of linear travel.</summary>
        public bool EaseOut;
        /// <summary>Facing in depth for this leg; null = from the leg's travel (walk / run / hop legs), else profile.</summary>
        public PixelDepth? Depth;
        /// <summary>Body lift (px) at the start and end of the leg (standing on the ropes, flying off the top), added to the arc.</summary>
        public int Lift0, Lift1;
        /// <summary>What the body does to the ropes during this leg (null = nothing).</summary>
        public RopeTouch Rope;
        /// <summary>Facing (+1 right / -1 left) to turn to for this leg; 0 = keep.</summary>
        public int Face;
    }

    /// <summary>A sample of a path at one frame (whole pixels).</summary>
    public struct PathSample
    {
        public bool Active, Done;
        public int X, Y, Lift;
        public string Sprite;
        /// <summary>Facing in depth for this frame.</summary>
        public PixelDepth Depth;
        /// <summary>Rope contact this frame (null = none); <see cref="RopeAmount"/> is its strength 0..1.</summary>
        public RopeTouch Rope;
        public float RopeAmount;
        /// <summary>Facing to turn to (+1 / -1), 0 = keep.</summary>
        public int Face;
    }

    /// <summary>
    /// A scripted screen-space path for one wrestler (outside-the-ring travel, the lock-up approach):
    /// a start point, an optional delay, then legs. Positions are whole pixels every frame. Pure C#;
    /// the Unity director and the headless preview both sample it.
    /// </summary>
    public sealed class PixelPath
    {
        public const string Walk = "walk";

        public float StartX, StartY;
        /// <summary>Frames before the path takes control (the pose animator / grapple lock own the body until then).</summary>
        public int Delay;
        public readonly List<PathLeg> Legs = new List<PathLeg>();

        public PixelPath(float x, float y, int delay = 0) { StartX = x; StartY = y; Delay = Math.Max(0, delay); }

        /// <summary><see cref="StartFrom"/> has run.</summary>
        public bool Started { get; private set; }

        /// <summary>Move the start of the path to where the body really is. Leading holds (legs that go nowhere)
        /// hold there; the first leg that travels goes on to its own target.</summary>
        public void StartFrom(float x, float y)
        {
            Started = true;
            for (int i = 0; i < Legs.Count; i++)
            {
                var l = Legs[i];
                if (l.X != StartX || l.Y != StartY) break;
                l.X = x; l.Y = y; Legs[i] = l;
            }
            StartX = x; StartY = y;
        }

        public PixelPath To(float x, float y, int frames, string sprite = null, int arc = 0, bool easeOut = false)
        {
            Legs.Add(new PathLeg { X = x, Y = y, Frames = Math.Max(1, frames), Sprite = sprite, Arc = arc, EaseOut = easeOut });
            return this;
        }

        /// <summary>Set the facing in depth of the last leg.</summary>
        public PixelPath Facing(PixelDepth depth)
        {
            if (Legs.Count > 0) { var l = Legs[Legs.Count - 1]; l.Depth = depth; Legs[Legs.Count - 1] = l; }
            return this;
        }

        /// <summary>Lift the body over the last leg from <paramref name="from"/> to <paramref name="to"/> px (on the ropes, off the top).</summary>
        public PixelPath Lifted(int from, int to)
        {
            if (Legs.Count > 0) { var l = Legs[Legs.Count - 1]; l.Lift0 = from; l.Lift1 = to; Legs[Legs.Count - 1] = l; }
            return this;
        }

        /// <summary>The last leg pushes the ropes (see <see cref="RopeTouch"/>).</summary>
        public PixelPath Ropes(RopeTouch touch)
        {
            if (Legs.Count > 0) { var l = Legs[Legs.Count - 1]; l.Rope = touch; Legs[Legs.Count - 1] = l; }
            return this;
        }

        /// <summary>Turn the body to <paramref name="facing"/> (+1 right / -1 left) for the last leg.</summary>
        public PixelPath Face(int facing)
        {
            if (Legs.Count > 0) { var l = Legs[Legs.Count - 1]; l.Face = Math.Sign(facing); Legs[Legs.Count - 1] = l; }
            return this;
        }

        /// <summary>Stay put for <paramref name="frames"/> showing <paramref name="sprite"/>.</summary>
        public PixelPath Hold(int frames, string sprite = null)
        {
            if (frames <= 0) return this;
            var e = End;
            return To(e.x, e.y, frames, sprite);
        }

        public (float x, float y) End => Legs.Count == 0 ? (StartX, StartY) : (Legs[Legs.Count - 1].X, Legs[Legs.Count - 1].Y);

        public int TotalFrames
        {
            get { int f = Delay; foreach (var l in Legs) f += l.Frames; return f; }
        }

        public PathSample Sample(int frame)
        {
            if (frame < Delay) return new PathSample { Active = false, X = R(StartX), Y = R(StartY) };
            int f = frame - Delay;
            float px = StartX, py = StartY;
            int lastLift = 0, lastFace = 0; PixelDepth? lastDepth = null;
            foreach (var l in Legs)
            {
                if (f < l.Frames)
                {
                    float t = (f + 1) / (float)l.Frames;
                    float e = l.EaseOut ? 1f - (1f - t) * (1f - t) : t;
                    int lift = (l.Arc > 0 ? (int)Math.Round(Math.Sin(t * Math.PI) * l.Arc) : 0) + (int)Math.Round(l.Lift0 + (l.Lift1 - l.Lift0) * e);
                    bool travel = l.Sprite == Walk || l.Sprite == PixelPosesExtra.RunToken || l.Sprite == PixelPoseMap.Hop;
                    return new PathSample
                    {
                        Active = true, X = R(px + (l.X - px) * e), Y = R(py + (l.Y - py) * e), Lift = lift,
                        Sprite = l.Sprite == Walk ? PixelPoseMap.WalkFrame(frame) : l.Sprite == PixelPosesExtra.RunToken ? PixelPosesExtra.RunFrame(frame) : l.Sprite,
                        Depth = l.Depth ?? (travel ? PixelDirections.FromDirection(l.X - px, l.Y - py, PixelDepth.Side) : PixelDepth.Side),
                        Rope = l.Rope, RopeAmount = l.Rope == null ? 0f : l.Rope.Profile(t), Face = l.Face,
                    };
                }
                f -= l.Frames; px = l.X; py = l.Y; lastLift = Legs.Count > 0 ? l.Lift1 : 0; lastDepth = l.Depth;
                if (l.Face != 0) lastFace = l.Face;
            }
            return new PathSample { Active = true, Done = true, X = R(px), Y = R(py), Depth = lastDepth ?? PixelDepth.Side, Face = lastFace };
        }

        static int R(float v) => (int)Math.Round(v);
    }

    /// <summary>
    /// Fire Pro-style outside choreography as <see cref="PixelPath"/>s (screen px, whole pixels):
    /// roll out under the bottom rope, climb out after them, the plancha over the top rope, sliding
    /// back in, climbing to and from the apron, the barricade whip, and the lock-up approach.
    /// Wrestlers leave and return through the FRONT ropes (toward the camera), like the classic games.
    /// </summary>
    public static class OutsideChoreo
    {
        public static float RingY => Balance.PixelFeetY;
        public static float ApronY => Balance.PixelApronFeetY;
        public static float FloorY => Balance.PixelFloorY;

        public static float ClampFloorX(float x) => Math.Max(Balance.PixelFloorMinX, Math.Min(Balance.PixelFloorMaxX, x));

        /// <summary>Clamp to the front apron strip (between the front posts).</summary>
        public static float ClampApronX(float x)
        {
            float half = Balance.PixelRingFrontHalf - Balance.PixelApronInset - 10;
            return Math.Max(Balance.PixelRingCenterX - half, Math.Min(Balance.PixelRingCenterX + half, x));
        }

        /// <summary>Feet line where a body passes under / through the front ropes.</summary>
        public static float FrontRopeY => Balance.PixelRingFrontY - Balance.PixelApronInset / 2f;
        /// <summary>Feet line on the floor just in front of the ring skirt (climbing up, rolling in).</summary>
        public static float SkirtFloorY => Balance.PixelRingFrontY + Balance.PixelRingSkirt + Balance.PixelSkirtGapPx;

        /// <summary>
        /// Roll out: a log roll toward the camera (lying face up, on the side, face down...), under the bottom rope
        /// (it lifts as the body passes), a moment sitting on the apron edge, the drop to the floor onto all fours,
        /// then up to a knee and to the feet.
        /// </summary>
        public static PixelPath RollOut(float x, float y)
        {
            float ax = ClampApronX(x), ry = FrontRopeY;
            int step = Balance.PixelRollStepFrames;
            float d = (ry - 4 - y) / 4f;
            return new PixelPath(x, y)
                .To(x, y, 2, PoseNames.Down)
                .To(x + (ax - x) * 0.25f, y + d, step, PixelPosesExtra.Roll)
                .To(x + (ax - x) * 0.5f, y + d * 2, step, PixelPosesExtra.Prone)
                .To(x + (ax - x) * 0.75f, y + d * 3, step, PixelPosesExtra.Roll)
                .To(ax, ry - 4, step, PoseNames.Down)
                .To(ax, ApronY + 1, Balance.PixelRollUnderFrames, PixelPosesExtra.Roll).Ropes(RopeTouch.RollUnder())
                .To(ax, ApronY + 1, Balance.PixelApronSitFrames, PixelPosesExtra.Seated)
                .To(ax, FloorY, Balance.PixelRollDropFrames, PixelPosesExtra.AllFours, arc: 3)
                .Hold(Balance.PixelRollRecoverFrames, PixelPosesExtra.AllFours)
                .Hold(Balance.PixelKneelFrames, PixelPosesExtra.Kneel)
                .Hold(Balance.PixelSlideInGetUpFrames, PoseNames.GetUp);
        }

        /// <summary>
        /// Leave the ring on your feet: walk to the front ropes, step through them facing the camera (middle rope up,
        /// bottom rope down), stand on the apron a beat, hop down to the floor beside <paramref name="landX"/>.
        /// </summary>
        public static PixelPath ClimbOut(float x, float y, float landX)
        {
            float ax = ClampApronX(x), ry = FrontRopeY;
            return new PixelPath(x, y)
                .To(ax, ry - 8, Balance.PixelClimbOutWalkFrames, PixelPath.Walk)
                .To(ax, ApronY, Balance.PixelRopeStepFrames, PixelPosesExtra.RopeStep).Facing(PixelDepth.Down).Ropes(RopeTouch.StepThrough())
                .To(ax, ApronY, Balance.PixelApronStandFrames, PoseNames.Ready).Facing(PixelDepth.Down)
                .To(ClampFloorX(landX), FloorY, Balance.PixelClimbOutHopFrames, PixelPoseMap.Hop, Balance.PixelHopArcPx).Facing(PixelDepth.Down)
                .To(ClampFloorX(landX), FloorY, 4, PoseNames.Ready).Facing(PixelDepth.Down);
        }

        /// <summary>
        /// Plancha: run to the front ropes, take off (hands press the top rope down, the ropes shake), fly over the
        /// top rope and land on (or next to) the target at the hit frame. The flight ends exactly at <paramref name="hitFrame"/>.
        /// </summary>
        public static PixelPath Dive(float x, float y, float landX, int hitFrame)
        {
            int run = Balance.PixelDiveRunFrames, jump = Balance.PixelDiveJumpFrames;
            int fly = Math.Max(4, hitFrame - run - jump);
            float tx = ClampApronX(x);
            return new PixelPath(x, y)
                .To(tx, Balance.PixelDiveTakeoffY, run, PixelPath.Walk)
                .Hold(jump, PoseNames.Jump)
                .To(ClampFloorX(landX), FloorY - 2, fly, PoseNames.Aerial, Balance.PixelDiveArcPx).Ropes(RopeTouch.DiveOver())
                .To(ClampFloorX(landX), FloorY, 2, PoseNames.Down);
        }

        /// <summary>A target sidestepping a dive (starts mid-flight).</summary>
        public static PixelPath Dodge(float x, float y, int dir, int delay) =>
            new PixelPath(x, y, delay).To(ClampFloorX(x + dir * Balance.PixelDiveDodgePx), y, 12, PixelPath.Walk, easeOut: true);

        /// <summary>
        /// Floor up onto the front apron: walk to the skirt, then climb (back to the camera, hands on the ropes,
        /// a knee up onto the apron), stand, and turn to <paramref name="toX"/> along the apron.
        /// </summary>
        public static PixelPath ToApron(float x, float y, float? toX = null, int delay = 0)
        {
            float ax = ClampApronX(x), tx = ClampApronX(toX ?? x), sy = SkirtFloorY;
            int c = Balance.PixelApronClimbFrames / 2;
            return new PixelPath(x, y, delay)
                .To(ax, sy, Math.Max(4, (int)(Math.Abs(y - sy) / Balance.PixelWalkPxPerFrame)), PixelPath.Walk)
                .To(ax, (sy + ApronY) / 2f, c, PixelPosesExtra.RopeClimb).Ropes(RopeTouch.RollUnder())
                .To(ax, ApronY, c, PixelPosesExtra.RopeClimbB)
                .To(tx, ApronY, Math.Max(4, (int)(Math.Abs(tx - ax) / Balance.PixelWalkPxPerFrame)), PixelPath.Walk);
        }

        /// <summary>
        /// Back into the ring. From the apron: step through the ropes with the back to the camera (middle rope up,
        /// bottom rope down) and walk in. From the floor: walk to the skirt, slide onto the apron and log-roll in under
        /// the bottom rope (it lifts), then get up on the mat and walk to <paramref name="ringX"/>.
        /// </summary>
        public static PixelPath Return(float x, float y, bool fromApron, float ringX, int delay = 0)
        {
            float ax = ClampApronX(x), ry = FrontRopeY;
            var p = new PixelPath(x, y, delay);
            if (fromApron)
                return p.To(ax, ApronY, 4, PoseNames.Ready).Facing(PixelDepth.Up)
                        .To(ax, ry - 8, Balance.PixelRopeStepFrames, PixelPosesExtra.RopeStep).Facing(PixelDepth.Up).Ropes(RopeTouch.StepThrough())
                        .To(ringX, RingY, Balance.PixelClimbInFrames, PixelPath.Walk);
            float sy = SkirtFloorY;
            float midY = (ry - 10 + RingY) / 2f;
            return p.To(ax, sy, Math.Max(4, (int)(Math.Abs(y - sy) / Balance.PixelWalkPxPerFrame)), PixelPath.Walk)
                    .To(ax, ApronY + 2, Balance.PixelSlideInHopFrames, PixelPosesExtra.Prone)
                    .To(ax, ry - 6, Balance.PixelRollInFrames, PixelPosesExtra.Roll).Ropes(RopeTouch.RollUnder())
                    .To(ax + (ringX - ax) * 0.5f, midY, Balance.PixelRollStepFrames, PoseNames.Down)
                    .Hold(Balance.PixelKneelFrames, PixelPosesExtra.Kneel)
                    .Hold(Balance.PixelSlideInGetUpFrames, PoseNames.GetUp)
                    .To(ringX, RingY, Math.Max(4, (int)(Math.Abs(ringX - ax) * 0.5f / Balance.PixelWalkPxPerFrame)), PixelPath.Walk);
        }

        /// <summary>Barricade whip victim: held by the attacker until the throw, then sent into the rail at the hit frame.</summary>
        public static PixelPath WhipIntoBarricade(float x, float y, int dir, int hitFrame, int lockFrames)
        {
            int travel = Balance.PixelBarricadeTravelFrames;
            int delay = Math.Max(0, Math.Min(lockFrames, hitFrame - travel));
            return new PixelPath(x, y, delay)
                .Hold(Math.Max(0, hitFrame - travel - delay), PoseNames.Stagger)
                .To(ClampFloorX(x + dir * Balance.PixelBarricadeTravelPx), Balance.PixelBarricadeHitY, travel, PoseNames.Stagger, easeOut: true);
        }

        /// <summary>Walk from wherever the body is back to the floor line.</summary>
        public static PixelPath Regroup(float x, float y, float toX) =>
            new PixelPath(x, y).To(ClampFloorX(toX), FloorY, Balance.PixelRegroupFrames, PixelPath.Walk);

        /// <summary>
        /// The lock-up approach: back off a step while circling a few px in depth (<paramref name="depthSign"/>
        /// +1 toward the camera, -1 away), then step in to the tie-up distance from <paramref name="meetX"/>.
        /// <paramref name="side"/> = -1 for the wrestler on the left.
        /// </summary>
        public static PixelPath Circle(float x, float y, int side, int depthSign, float meetX)
        {
            return new PixelPath(x, y)
                .To(x + side * Balance.PixelCircleBackPx, y + depthSign * Balance.PixelCircleDepthPx, Balance.PixelCircleFrames, PixelPath.Walk)
                .To(meetX + side * (Balance.PixelLockupDx + 6) * 0.5f, y, Balance.PixelStepInFrames, PixelPath.Walk);
        }
    }
}
