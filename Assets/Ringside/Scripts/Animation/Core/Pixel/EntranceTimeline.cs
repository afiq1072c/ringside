using System;
using System.Collections.Generic;

namespace Ringside.Animation.Pixel
{
    public enum EntranceStep { Curtain, Walk, Climb, RingWalk, StepOut, CornerPose }

    /// <summary>One step of one wrestler's entrance, in frames (60 fps at 1x).</summary>
    public sealed class EntranceSegment
    {
        public EntranceStep Step;
        public int Team, Member, Start, Frames;
        public int End => Start + Frames;
        public override string ToString() => $"T{Team}.{Member} {Step} {Start}+{Frames}";
    }

    /// <summary>Where a wrestler is and what it shows at one frame of the entrance (screen px, feet point).</summary>
    public struct EntranceSample
    {
        public bool Visible;
        public float Sx, Sy;
        public string Sprite;
        public int Facing;
        public EntranceStep Step;
        public bool Done;
        /// <summary>Facing in depth: walking down the ramp toward the camera shows the front view.</summary>
        public PixelDepth Depth;
        /// <summary>Rope contact (stepping through the side ropes) and its strength, or null.</summary>
        public RopeTouch Rope;
        public float RopeAmount, RopeAt;
    }

    /// <summary>
    /// The pre-match entrances as data: the opponent team comes out first, the player's team second
    /// (tag partners together, the partner a few frames behind and ending on the apron). Each wrestler:
    /// pose at the curtain, walk-cycle down the aisle, hop onto the apron and duck through the ropes,
    /// walk to the corner, pose. Then the bell. Pure C#: the Unity runner and the offline preview both
    /// sample the same timeline, so durations and positions are testable.
    /// </summary>
    public sealed class EntranceTimeline
    {
        public readonly List<EntranceSegment> Segments = new List<EntranceSegment>();
        /// <summary>Teams in entrance order (opponent first).</summary>
        public readonly int[] Order = new int[2];
        public bool Tag { get; private set; }
        /// <summary>Frame each team's entrance starts (index = team).</summary>
        public readonly int[] TeamStart = new int[2];
        public int BellFrame { get; private set; }
        public int TotalFrames { get; private set; }

        public static float AisleLength =>
            Dist(Balance.PixelCurtainX, Balance.PixelCurtainY, Balance.PixelRampBottomX, Balance.PixelRampBottomY) +
            Dist(Balance.PixelRampBottomX, Balance.PixelRampBottomY, Balance.PixelRingsideX, Balance.PixelRingsideY);

        static float Dist(float x0, float y0, float x1, float y1) => (float)Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0));

        public static int WalkFrames(float px, float pxPerFrame) => Math.Max(1, (int)Math.Ceiling(px / Math.Max(0.01f, pxPerFrame)));

        /// <summary>Screen x where a wrestler of <paramref name="team"/> ends (lead: corner; partner: own apron).</summary>
        public static float FinalX(int team, int member)
        {
            if (member == 0) return team == 0 ? Balance.PixelCornerLeftX : Balance.PixelCornerRightX;
            return PartnerX(team);
        }

        /// <summary>Screen y where a wrestler ends (lead: the feet line; partner: the apron by his corner).</summary>
        public static float FinalY(int team, int member) => member == 0 ? Balance.PixelFeetY : Balance.PixelPartnerY;

        /// <summary>A team's waiting-partner spot on the side apron by its front corner (screen x; the right team mirrors).</summary>
        public static float PartnerX(int team) => team == 0 ? Balance.PixelPartnerX : 2 * Balance.PixelRingCenterX - Balance.PixelPartnerX;

        /// <summary>Where the legal man stands inside the ropes to tag his partner (screen x).</summary>
        public static float TagSpotX(int team) => team == 0 ? Balance.PixelTagSpotX : 2 * Balance.PixelRingCenterX - Balance.PixelTagSpotX;

        /// <summary>The in-ring walk ends here: the lead's corner, or (partner) the tag spot before stepping out.</summary>
        static float RingWalkTo(int team, int member) => member == 0 ? FinalX(team, 0) : TagSpotX(team);

        /// <summary>Facing toward the ring center from a team's corner.</summary>
        public static int CenterFacing(int team) => team == 0 ? 1 : -1;

        public static EntranceTimeline Build(int playerTeam, bool tag)
        {
            var tl = new EntranceTimeline { Tag = tag };
            playerTeam = playerTeam == 1 ? 1 : 0;
            tl.Order[0] = 1 - playerTeam; tl.Order[1] = playerTeam;
            int t = 0;
            for (int k = 0; k < 2; k++)
            {
                int team = tl.Order[k];
                tl.TeamStart[team] = t;
                int groupEnd = t;
                for (int m = 0; m < (tag ? 2 : 1); m++)
                {
                    int s = t + m * Balance.EntrancePartnerLagFrames;
                    tl.Add(EntranceStep.Curtain, team, m, ref s, Balance.EntranceCurtainFrames);
                    tl.Add(EntranceStep.Walk, team, m, ref s, WalkFrames(AisleLength, Balance.EntranceWalkPxPerFrame));
                    tl.Add(EntranceStep.Climb, team, m, ref s, Balance.EntranceClimbFrames);
                    float ringPx = Math.Abs(RingWalkTo(team, m) - Balance.PixelInsideStepX);
                    tl.Add(EntranceStep.RingWalk, team, m, ref s, WalkFrames(ringPx, Balance.EntranceRingWalkPxPerFrame));
                    if (m == 1) tl.Add(EntranceStep.StepOut, team, m, ref s, Balance.PixelTagStepOutFrames);
                    tl.Add(EntranceStep.CornerPose, team, m, ref s, Balance.EntranceCornerPoseFrames);
                    groupEnd = Math.Max(groupEnd, s);
                }
                t = groupEnd + (k == 0 ? Balance.EntranceGapFrames : 0);
            }
            tl.BellFrame = t;
            tl.TotalFrames = t + Balance.EntranceBellFrames;
            return tl;
        }

        void Add(EntranceStep step, int team, int member, ref int start, int frames)
        {
            Segments.Add(new EntranceSegment { Step = step, Team = team, Member = member, Start = start, Frames = Math.Max(1, frames) });
            start += Math.Max(1, frames);
        }

        public bool HasMember(int team, int member) => member == 0 || Tag;

        /// <summary>Last frame of a wrestler's entrance (exclusive).</summary>
        public int EndOf(int team, int member)
        {
            int e = 0;
            foreach (var s in Segments) if (s.Team == team && s.Member == member) e = Math.Max(e, s.End);
            return e;
        }

        public EntranceSample Sample(int frame, int team, int member)
        {
            EntranceSegment seg = null, first = null, last = null;
            foreach (var s in Segments)
            {
                if (s.Team != team || s.Member != member) continue;
                if (first == null) first = s;
                last = s;
                if (frame >= s.Start && frame < s.End) seg = s;
            }
            if (first == null || frame < first.Start) return new EntranceSample { Visible = false, Sprite = PoseNames.Idle, Facing = 1 };
            if (seg == null)
                return new EntranceSample
                {
                    Visible = true, Done = true, Sx = FinalX(team, member), Sy = FinalY(team, member),
                    Sprite = member == 0 ? PoseNames.Idle : PixelPoseMap.ApronWait,
                    Facing = CenterFacing(team), Step = EntranceStep.CornerPose,
                };
            int local = frame - seg.Start;
            float u = seg.Frames <= 1 ? 1f : local / (float)(seg.Frames - 1);
            var r = new EntranceSample { Visible = true, Step = seg.Step, Facing = 1 };
            switch (seg.Step)
            {
                case EntranceStep.Curtain:
                    r.Sx = Balance.PixelCurtainX; r.Sy = Balance.PixelCurtainY;
                    string stance = PixelPoseMap.SpriteFor(PixelPoseMap.Entrance);
                    r.Sprite = u < 0.18f ? stance : u < 0.5f ? PoseNames.Taunt : u < 0.82f ? stance : PoseNames.Taunt;
                    r.Facing = 1;
                    break;
                case EntranceStep.Walk:
                {
                    float d = u * AisleLength;
                    float l0 = Dist(Balance.PixelCurtainX, Balance.PixelCurtainY, Balance.PixelRampBottomX, Balance.PixelRampBottomY);
                    if (d <= l0)
                    {
                        float k = l0 <= 0 ? 1f : d / l0;
                        r.Sx = Lerp(Balance.PixelCurtainX, Balance.PixelRampBottomX, k); r.Sy = Lerp(Balance.PixelCurtainY, Balance.PixelRampBottomY, k);
                        r.Depth = PixelDirections.FromDirection(Balance.PixelRampBottomX - Balance.PixelCurtainX, Balance.PixelRampBottomY - Balance.PixelCurtainY, PixelDepth.Side);
                    }
                    else
                    {
                        float l1 = AisleLength - l0, k = l1 <= 0 ? 1f : (d - l0) / l1;
                        r.Sx = Lerp(Balance.PixelRampBottomX, Balance.PixelRingsideX, k); r.Sy = Lerp(Balance.PixelRampBottomY, Balance.PixelRingsideY, k);
                    }
                    r.Sprite = PixelPoseMap.WalkFrame(local);
                    break;
                }
                case EntranceStep.Climb:
                    if (u < 0.3f) { r.Sx = Balance.PixelRingsideX; r.Sy = Balance.PixelRingsideY; r.Sprite = PoseNames.Ready; }
                    else if (u < 0.6f)
                    {
                        float k = (u - 0.3f) / 0.3f;
                        r.Sx = Lerp(Balance.PixelRingsideX, Balance.PixelApronStepX, k);
                        r.Sy = Lerp(Balance.PixelRingsideY, Balance.PixelFeetY, k) - (float)Math.Sin(k * Math.PI) * 8f;
                        r.Sprite = PixelPoseMap.Hop;
                    }
                    else
                    {
                        float k = (u - 0.6f) / 0.4f;
                        r.Sx = Lerp(Balance.PixelApronStepX, Balance.PixelInsideStepX, k); r.Sy = Balance.PixelFeetY;
                        // Step through the side ropes: middle rope up, bottom rope down.
                        r.Sprite = k < 0.75f ? PixelPosesExtra.RopeStep : PoseNames.Idle;
                        if (k < 0.75f) { r.Rope = EntranceRopeStep; r.RopeAmount = (float)Math.Sin(k / 0.75f * Math.PI); r.RopeAt = Balance.PixelFeetY; }
                    }
                    break;
                case EntranceStep.RingWalk:
                {
                    float to = RingWalkTo(team, member);
                    r.Sx = Lerp(Balance.PixelInsideStepX, to, u); r.Sy = Balance.PixelFeetY;
                    r.Facing = to >= Balance.PixelInsideStepX ? 1 : -1;
                    r.Sprite = PixelPoseMap.WalkFrame(local);
                    break;
                }
                case EntranceStep.StepOut:
                {
                    // Through the ropes onto the side apron by the corner (a small hop over the middle rope).
                    float fx = TagSpotX(team), tx = PartnerX(team);
                    r.Sx = Lerp(fx, tx, u);
                    r.Sy = Lerp(Balance.PixelFeetY, Balance.PixelPartnerY, u) - (float)Math.Sin(u * Math.PI) * 6f;
                    r.Facing = tx >= fx ? 1 : -1;
                    r.Sprite = u < 0.75f ? PixelPoseMap.Hop : PixelPoseMap.ApronWait;
                    break;
                }
                default:
                    r.Sx = FinalX(team, member); r.Sy = FinalY(team, member);
                    r.Facing = CenterFacing(team);
                    r.Sprite = member == 1 ? (u < 0.5f ? PixelPoseMap.ApronClap : PixelPoseMap.ApronWait)
                        : u < 0.4f ? PixelPoseMap.SpriteFor(PixelPoseMap.Entrance) : u < 0.75f ? PoseNames.Taunt : PixelPoseMap.SpriteFor(PixelPoseMap.Entrance);
                    break;
            }
            r.Sx = (float)Math.Round(r.Sx); r.Sy = (float)Math.Round(r.Sy);
            return r;
        }

        static readonly RopeTouch EntranceRopeStep = RopeTouch.StepThrough(RopeSide.Left);

        static float Lerp(float a, float b, float t) => a + (b - a) * Math.Max(0f, Math.Min(1f, t));
    }
}
