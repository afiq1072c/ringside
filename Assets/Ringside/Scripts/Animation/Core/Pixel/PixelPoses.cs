using System;
using System.Collections.Generic;

namespace Ringside.Animation.Pixel
{
    /// <summary>A 2D point in sprite space: x forward (facing right), y up, origin = between the feet on the ground.</summary>
    public struct Pt
    {
        public float X, Y;
        public Pt(float x, float y) { X = x; Y = y; }
        public static Pt operator +(Pt a, Pt b) => new Pt(a.X + b.X, a.Y + b.Y);
        public static Pt operator -(Pt a, Pt b) => new Pt(a.X - b.X, a.Y - b.Y);
        public static Pt operator *(Pt a, float k) => new Pt(a.X * k, a.Y * k);
        public float Length => (float)Math.Sqrt(X * X + Y * Y);
        public Pt Normalized { get { float l = Length; return l < 1e-5f ? new Pt(0, 1) : new Pt(X / l, Y / l); } }
        public static float Dot(Pt a, Pt b) => a.X * b.X + a.Y * b.Y;
    }

    /// <summary>
    /// One full-body pixel pose: 15 joints of a hand-authored skeleton (pixels, standard 43 px build).
    /// B = back limb (drawn behind the body, shaded), F = front limb.
    /// </summary>
    public sealed class PixelSkeleton
    {
        public string Name;
        public Pt Head, Neck, Pelvis, ShB, ElB, HaB, ShF, ElF, HaF, HipB, KnB, AnB, HipF, KnF, AnF;
        /// <summary>Pain face (squinted eye).</summary>
        public bool Hurt;

        public static PixelSkeleton FromInts(string name, bool hurt, params int[] v)
        {
            if (v.Length != 30) throw new ArgumentException("A pixel skeleton needs 15 points (30 ints): " + name);
            Pt P(int i) => new Pt(v[i * 2], v[i * 2 + 1]);
            return new PixelSkeleton
            {
                Name = name, Hurt = hurt,
                Head = P(0), Neck = P(1), Pelvis = P(2),
                ShB = P(3), ElB = P(4), HaB = P(5), ShF = P(6), ElF = P(7), HaF = P(8),
                HipB = P(9), KnB = P(10), AnB = P(11), HipF = P(12), KnF = P(13), AnF = P(14),
            };
        }

        public PixelSkeleton Scaled(float k)
        {
            Pt S(Pt p) => new Pt((float)Math.Round(p.X * k), (float)Math.Round(p.Y * k));
            return new PixelSkeleton
            {
                Name = Name, Hurt = Hurt, Head = S(Head), Neck = S(Neck), Pelvis = S(Pelvis),
                ShB = S(ShB), ElB = S(ElB), HaB = S(HaB), ShF = S(ShF), ElF = S(ElF), HaF = S(HaF),
                HipB = S(HipB), KnB = S(KnB), AnB = S(AnB), HipF = S(HipF), KnF = S(KnF), AnF = S(AnF),
            };
        }

        public IEnumerable<Pt> Points()
        {
            yield return Head; yield return Neck; yield return Pelvis;
            yield return ShB; yield return ElB; yield return HaB; yield return ShF; yield return ElF; yield return HaF;
            yield return HipB; yield return KnB; yield return AnB; yield return HipF; yield return KnF; yield return AnF;
        }
    }

    /// <summary>
    /// Pixel sprite names and the mapping from animation pose names (PoseNames, played by
    /// PoseAnimatorCore) to sprite names. Unknown pose names show idle, never a missing sprite.
    /// </summary>
    public static class PixelPoseMap
    {
        public const string WalkA = "walk-a", WalkB = "walk-b", Hop = "hop", Lifted = "lifted";

        /// <summary>Every sprite drawn per wrestler (one 64x64 cell each).</summary>
        public static readonly string[] SpriteNames =
        {
            PoseNames.Idle, PoseNames.Windup, PoseNames.Strike, PoseNames.Kick, PoseNames.Aerial, PoseNames.HitReact,
            PoseNames.Stagger, PoseNames.GrappleStart, PoseNames.GrappleHold, PoseNames.Thrown, PoseNames.Down,
            PoseNames.GetUp, PoseNames.Celebrate, PoseNames.Taunt, WalkA, WalkB, Hop, Lifted,
        };

        static readonly HashSet<string> Known = new HashSet<string>(SpriteNames, StringComparer.OrdinalIgnoreCase);

        /// <summary>Sprite to show for an animation pose name (case-insensitive; unknown/null = idle).</summary>
        public static string SpriteFor(string poseName)
        {
            if (string.IsNullOrEmpty(poseName)) return PoseNames.Idle;
            string n = poseName.Trim().ToLowerInvariant();
            if (Known.Contains(n)) return n;
            switch (n)
            {
                case "punch": case "chop": return PoseNames.Strike;
                case "hurt": case "sell": return PoseNames.HitReact;
                case "lying": case "prone": case "cover-down": return PoseNames.Down;
                case "flex": case "pose": return PoseNames.Taunt;
                case "walk": return WalkA;
                default: return PoseNames.Idle;
            }
        }

        /// <summary>2-frame walk cycle: which frame shows after <paramref name="framesWalked"/> walking frames.</summary>
        public static string WalkFrame(long framesWalked) =>
            (framesWalked / Math.Max(1, Balance.PixelWalkStepFrames)) % 2 == 0 ? WalkA : WalkB;
    }

    /// <summary>The hand-authored skeleton for every sprite (standard build; builds scale + thicken it).</summary>
    public static class PixelPoses
    {
        static readonly Dictionary<string, PixelSkeleton> _poses = Build();

        public static PixelSkeleton Get(string spriteName) =>
            spriteName != null && _poses.TryGetValue(spriteName, out var s) ? s : _poses[PoseNames.Idle];

        public static bool Has(string spriteName) => spriteName != null && _poses.ContainsKey(spriteName);

        static Dictionary<string, PixelSkeleton> Build()
        {
            var d = new Dictionary<string, PixelSkeleton>(StringComparer.OrdinalIgnoreCase);
            void Add(string n, bool hurt, params int[] v) => d[n] = PixelSkeleton.FromInts(n, hurt, v);
            //                 head     neck     pelvis   shB      elB      haB      shF      elF      haF      hipB     knB      anB      hipF     knF      anF
            Add(PoseNames.Idle, false, 2, 38, 1, 33, -1, 19, -2, 31, -2, 25, 3, 23, 3, 31, 5, 25, 9, 28, -3, 19, -5, 10, -6, 2, 1, 19, 3, 10, 4, 2);
            Add(PixelPoseMap.WalkA, false, 2, 38, 1, 33, 0, 19, -1, 31, 2, 25, 5, 20, 2, 31, -1, 25, -3, 19, -2, 19, -4, 10, -8, 2, 1, 19, 4, 11, 7, 2);
            Add(PixelPoseMap.WalkB, false, 2, 39, 1, 34, 0, 20, -1, 32, -1, 25, 1, 19, 2, 32, 3, 25, 3, 19, -1, 20, 1, 12, -2, 5, 1, 20, 1, 11, 1, 2);
            Add(PoseNames.Windup, false, -2, 37, -2, 32, -1, 18, -4, 30, 0, 25, 5, 27, 0, 30, -5, 27, -4, 32, -3, 18, -7, 10, -9, 2, 0, 18, 4, 10, 6, 2);
            Add(PoseNames.Strike, false, 6, 36, 4, 32, 0, 18, 1, 30, -2, 24, 2, 22, 5, 30, 11, 30, 16, 30, -2, 18, -6, 10, -10, 2, 2, 18, 7, 10, 9, 2);
            Add(PoseNames.Kick, false, -4, 38, -3, 33, -1, 19, -4, 31, -8, 26, -10, 22, -1, 31, 2, 26, 5, 29, -2, 19, -2, 10, -3, 2, 1, 20, 8, 22, 15, 25);
            Add(PoseNames.Aerial, false, -15, 24, -11, 24, 2, 22, -9, 26, -12, 30, -15, 33, -9, 22, -12, 17, -15, 14, 1, 23, 9, 25, 16, 27, 2, 21, 10, 22, 17, 23);
            Add(PoseNames.HitReact, true, -5, 37, -3, 32, -1, 18, -4, 30, -8, 32, -11, 36, -1, 30, 3, 34, 6, 38, -3, 18, -5, 10, -7, 2, 0, 18, 2, 10, 3, 2);
            Add(PoseNames.Stagger, true, 5, 33, 3, 30, -1, 18, 0, 28, 2, 21, 3, 16, 3, 28, 5, 22, 6, 17, -3, 18, -2, 10, -5, 2, 1, 18, 4, 9, 3, 2);
            Add(PoseNames.GrappleStart, false, 5, 36, 3, 32, -1, 18, 0, 30, 6, 29, 11, 30, 4, 30, 9, 32, 13, 34, -3, 18, -6, 10, -8, 2, 1, 18, 4, 10, 5, 2);
            Add(PoseNames.GrappleHold, false, 0, 38, 0, 33, 0, 18, -2, 31, -4, 37, -4, 43, 2, 31, 4, 37, 5, 43, -3, 18, -6, 10, -7, 2, 2, 18, 5, 10, 6, 2);
            Add(PoseNames.Thrown, true, -14, 18, -10, 20, 3, 25, -8, 22, -11, 27, -13, 31, -8, 19, -10, 14, -12, 11, 3, 26, 8, 31, 12, 36, 4, 24, 10, 28, 15, 31);
            Add(PoseNames.Down, true, -16, 5, -12, 5, 2, 4, -10, 6, -6, 9, -2, 8, -10, 4, -6, 2, -2, 2, 2, 5, 8, 9, 13, 3, 3, 3, 10, 3, 17, 2);
            Add(PixelPoseMap.Lifted, true, -16, 5, -12, 5, 2, 4, -10, 6, -13, 10, -15, 14, -10, 4, -7, 9, -4, 12, 2, 5, 8, 7, 14, 7, 3, 3, 9, 4, 15, 4);
            Add(PoseNames.GetUp, false, 3, 28, 1, 24, -2, 11, -1, 22, -3, 15, -2, 9, 2, 22, 5, 16, 6, 12, -3, 11, -4, 2, -11, 2, 0, 11, 6, 12, 6, 2);
            Add(PoseNames.Celebrate, false, 0, 38, 0, 33, 0, 19, -2, 31, -6, 36, -9, 42, 2, 31, 6, 36, 9, 42, -3, 19, -5, 10, -6, 2, 2, 19, 4, 10, 5, 2);
            Add(PoseNames.Taunt, false, 1, 38, 0, 33, 0, 19, -2, 31, -8, 31, -8, 37, 2, 31, 8, 31, 8, 37, -3, 19, -5, 10, -6, 2, 2, 19, 4, 10, 5, 2);
            Add(PixelPoseMap.Hop, false, 1, 40, 0, 35, 0, 22, -2, 33, -4, 28, -1, 25, 2, 33, 5, 28, 8, 30, -2, 22, -2, 15, -5, 10, 1, 22, 5, 16, 3, 10);
            return d;
        }
    }
}
