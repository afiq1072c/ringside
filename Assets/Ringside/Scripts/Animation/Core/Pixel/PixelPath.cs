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
    }

    /// <summary>A sample of a path at one frame (whole pixels).</summary>
    public struct PathSample
    {
        public bool Active, Done;
        public int X, Y, Lift;
        public string Sprite;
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

        public PixelPath To(float x, float y, int frames, string sprite = null, int arc = 0, bool easeOut = false)
        {
            Legs.Add(new PathLeg { X = x, Y = y, Frames = Math.Max(1, frames), Sprite = sprite, Arc = arc, EaseOut = easeOut });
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
            foreach (var l in Legs)
            {
                if (f < l.Frames)
                {
                    float t = (f + 1) / (float)l.Frames;
                    float e = l.EaseOut ? 1f - (1f - t) * (1f - t) : t;
                    int lift = l.Arc > 0 ? (int)Math.Round(Math.Sin(t * Math.PI) * l.Arc) : 0;
                    return new PathSample
                    {
                        Active = true, X = R(px + (l.X - px) * e), Y = R(py + (l.Y - py) * e), Lift = lift,
                        Sprite = l.Sprite == Walk ? PixelPoseMap.WalkFrame(frame) : l.Sprite,
                    };
                }
                f -= l.Frames; px = l.X; py = l.Y;
            }
            return new PathSample { Active = true, Done = true, X = R(px), Y = R(py) };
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

        /// <summary>Roll under the bottom rope, drop to the floor, lie there a moment.</summary>
        public static PixelPath RollOut(float x, float y)
        {
            float ax = ClampApronX(x);
            return new PixelPath(x, y)
                .To(ax, ApronY, Balance.PixelRollSlideFrames, PoseNames.Down)
                .To(ax, FloorY, Balance.PixelRollDropFrames, PoseNames.Down, arc: 3)
                .Hold(Balance.PixelRollRecoverFrames, PoseNames.Down)
                .Hold(Balance.PixelSlideInGetUpFrames, PoseNames.GetUp);
        }

        /// <summary>Walk to the ropes and hop down to the floor beside <paramref name="landX"/>.</summary>
        public static PixelPath ClimbOut(float x, float y, float landX)
        {
            float ax = ClampApronX(x);
            return new PixelPath(x, y)
                .To(ax, ApronY - 4, Balance.PixelClimbOutWalkFrames, PixelPath.Walk)
                .To(ClampFloorX(landX), FloorY, Balance.PixelClimbOutHopFrames, PixelPoseMap.Hop, Balance.PixelHopArcPx);
        }

        /// <summary>
        /// Plancha: run to the front ropes, take off, fly over the top rope and land on (or next to) the
        /// target at the hit frame. The flight ends exactly at <paramref name="hitFrame"/>.
        /// </summary>
        public static PixelPath Dive(float x, float y, float landX, int hitFrame)
        {
            int run = Balance.PixelDiveRunFrames, jump = Balance.PixelDiveJumpFrames;
            int fly = Math.Max(4, hitFrame - run - jump);
            float tx = ClampApronX(x);
            return new PixelPath(x, y)
                .To(tx, Balance.PixelDiveTakeoffY, run, PixelPath.Walk)
                .Hold(jump, PoseNames.Jump)
                .To(ClampFloorX(landX), FloorY - 2, fly, PoseNames.Aerial, Balance.PixelDiveArcPx)
                .To(ClampFloorX(landX), FloorY, 2, PoseNames.Down);
        }

        /// <summary>A target sidestepping a dive (starts mid-flight).</summary>
        public static PixelPath Dodge(float x, float y, int dir, int delay) =>
            new PixelPath(x, y, delay).To(ClampFloorX(x + dir * Balance.PixelDiveDodgePx), y, 12, PixelPath.Walk, easeOut: true);

        /// <summary>Floor to the front apron (climb up), keeping x.</summary>
        public static PixelPath ToApron(float x, float y)
        {
            float ax = ClampApronX(x);
            return new PixelPath(x, y).To(ax, ApronY, Balance.PixelApronClimbFrames, PixelPoseMap.Hop, Balance.PixelHopArcPx + 4);
        }

        /// <summary>Back into the ring: from the floor slide under the bottom rope; from the apron step through the ropes.</summary>
        public static PixelPath Return(float x, float y, bool fromApron, float ringX, int delay = 0)
        {
            float ax = ClampApronX(x);
            var p = new PixelPath(x, y, delay);
            if (fromApron)
                return p.To(ax, ApronY - 6, 4, PoseNames.Ready)
                        .To(ringX, RingY, Balance.PixelClimbInFrames, PixelPoseMap.Hop, 5);
            return p.To(ax, ApronY + 4, Balance.PixelSlideInHopFrames, PixelPoseMap.Hop, Balance.PixelHopArcPx)
                    .To(ringX, RingY + 6, Balance.PixelSlideInFrames, PoseNames.Down, easeOut: true)
                    .To(ringX, RingY, Balance.PixelSlideInGetUpFrames, PoseNames.GetUp);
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
