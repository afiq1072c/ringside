using System;
using System.Collections.Generic;

namespace Ringside.Animation.Pixel
{
    /// <summary>
    /// The referee's sprites: his own hand-authored skeletons (watching, kneeling to count, the slap, checking a hold,
    /// the two-fingers signal, waving it off, calling for the bell, raising the winner's hand, counting the wrestlers
    /// on the floor with his fingers, separating, hopping out of the way, holding a hand out for the tag) plus the
    /// wrestlers' walk / run / idle skeletons with their facing views. Painted by <see cref="PixelWrestlerPainter"/>
    /// with a <see cref="PixelLook.Referee"/> look (striped shirt, dark trousers and shoes). Same scale and 64x64 cell
    /// as the wrestlers. Pure C#.
    /// </summary>
    public static class PixelRefereePoses
    {
        public const string Idle = "ref-idle", IdleB = "ref-idle-b", Watch = "ref-watch", Crouch = "ref-crouch", Kneel = "ref-kneel",
            Slide = "ref-slide", SlapUp = "ref-slap-up", Slap = "ref-slap", SlapNear = "ref-slap-near", Check = "ref-check", CheckB = "ref-check-b",
            ArmCheck = "ref-arm", Two = "ref-two", TwoUp = "ref-two-up", Wave = "ref-wave", WaveB = "ref-wave-b", Bell = "ref-bell", BellB = "ref-bell-b",
            Raise = "ref-raise", Point = "ref-point", Lean = "ref-lean", Separate = "ref-separate", Hop = "ref-hop", TagHand = "ref-tag";

        /// <summary>The outside count with the fingers of one hand (1..5), then both hands (6..9).</summary>
        public static string CountSprite(int n) => "ref-count-" + Math.Max(1, Math.Min(9, n));

        /// <summary>Sprites that have front ("name.down") and back ("name.up") views.</summary>
        static readonly string[] Directional =
        {
            Idle, IdleB, PixelPoseMap.WalkA, PixelPoseMap.WalkB, PixelPoseMap.WalkC, PixelPoseMap.WalkD,
            PixelPosesExtra.RunA, PixelPosesExtra.RunB, PixelPosesExtra.RunC, PixelPosesExtra.RunD,
        };

        static readonly Dictionary<string, PixelSkeleton> _poses = Build();

        /// <summary>Every sprite in the referee's set (painted once per match look).</summary>
        public static readonly string[] Names = BuildNames();

        public static bool Has(string name) => name != null && _poses.ContainsKey(name);

        /// <summary>The skeleton for <paramref name="name"/> (unknown: standing idle, never missing).</summary>
        public static PixelSkeleton Get(string name) => name != null && _poses.TryGetValue(name, out var s) ? s : _poses[Idle];

        /// <summary>The sprite to draw for <paramref name="sprite"/> facing <paramref name="depth"/> (its front/back view when it has one).</summary>
        public static string Directed(string sprite, PixelDepth depth)
        {
            if (depth == PixelDepth.Side || sprite == null) return sprite;
            string n = sprite + (depth == PixelDepth.Down ? PixelDirections.DownSuffix : PixelDirections.UpSuffix);
            return _poses.ContainsKey(n) ? n : sprite;
        }

        /// <summary>The referee's look: striped shirt, dark trousers and shoes, short hair.</summary>
        public static PixelLook Look() => new PixelLook
        {
            Referee = true, Head = PixelHead.ShortHair, Archetype = Sim.Archetype.Technician, Tights = true,
            Skin = Rgba.Hex(Balance.PixelRefSkin), Trunks = Rgba.Hex(Balance.PixelRefTrousers), Boots = Rgba.Hex(Balance.PixelRefShoes), Hair = Rgba.Hex(Balance.PixelRefHair),
        };

        /// <summary>Paint the whole set for <paramref name="look"/> (null: the default referee look).</summary>
        public static Dictionary<string, PixelCanvas> PaintAll(PixelLook look = null)
        {
            look = look ?? Look();
            look.Referee = true;
            var d = new Dictionary<string, PixelCanvas>(StringComparer.OrdinalIgnoreCase);
            foreach (var n in Names) d[n] = PixelWrestlerPainter.PaintSkeleton(look, Get(n));
            return d;
        }

        static string[] BuildNames()
        {
            var l = new List<string>(_poses.Keys);
            l.Sort(StringComparer.Ordinal);
            return l.ToArray();
        }

        static Dictionary<string, PixelSkeleton> Build()
        {
            var d = new Dictionary<string, PixelSkeleton>(StringComparer.OrdinalIgnoreCase);
            PixelSkeleton Add(string n, PixelView view, params int[] v)
            {
                var s = PixelSkeleton.FromInts(n, false, v);
                s.View = view;
                d[n] = s;
                return s;
            }
            const PixelView S = PixelView.Side, F = PixelView.Front;

            // Borrowed from the wrestlers: the walk and run cycles (side + facing views), the facing idle views.
            foreach (var n in Directional)
            {
                if (n == Idle || n == IdleB) continue;
                d[n] = PixelPoses.Get(n);
                d[n + PixelDirections.DownSuffix] = PixelPoses.Get(n + PixelDirections.DownSuffix);
                d[n + PixelDirections.UpSuffix] = PixelPoses.Get(n + PixelDirections.UpSuffix);
            }
            d[PoseNames.Idle] = PixelPoses.Get(PoseNames.Idle); // fallback name of the sprite sets
            d[Idle + PixelDirections.DownSuffix] = PixelPoses.Get(PoseNames.Idle + PixelDirections.DownSuffix);
            d[Idle + PixelDirections.UpSuffix] = PixelPoses.Get(PoseNames.Idle + PixelDirections.UpSuffix);
            d[IdleB + PixelDirections.DownSuffix] = PixelPoses.Get(PixelPoseMap.IdleB + PixelDirections.DownSuffix);
            d[IdleB + PixelDirections.UpSuffix] = PixelPoses.Get(PixelPoseMap.IdleB + PixelDirections.UpSuffix);

            //                 head     neck     pelvis   shB      elB      haB      shF      elF      haF      hipB     knB      anB      hipF     knF      anF
            // Standing, arms loose at his sides, watching.
            Add(Idle, S, 2, 38, 1, 33, 0, 19, -1, 31, -2, 25, -2, 20, 2, 31, 3, 25, 4, 20, -2, 19, -3, 10, -4, 2, 1, 19, 2, 10, 3, 2);
            d[IdleB] = d[Idle].ShiftUpper(IdleB, 0, -1);
            // Bent forward, hands on his knees: watching the action up close.
            Add(Watch, S, 7, 31, 5, 27, -2, 16, 2, 26, 3, 19, 3, 13, 4, 26, 6, 19, 6, 13, -3, 16, 2, 10, -2, 2, -1, 16, 5, 10, 3, 2);
            // A deep squat, looking down at the mat.
            Add(Crouch, S, 8, 24, 6, 21, -3, 11, 3, 20, 6, 15, 8, 11, 4, 20, 8, 15, 10, 12, -4, 11, 2, 9, -2, 2, -2, 11, 4, 8, 1, 2);
            // On his knees by the shoulders, leaning in (the count's rest pose).
            Add(Kneel, S, 8, 25, 6, 21, -3, 10, 4, 20, 6, 15, 8, 11, 5, 20, 9, 17, 12, 14, -4, 10, 0, 3, -9, 2, -2, 10, 3, 2, -6, 1);
            // Sliding in on his knees, arms out ahead.
            Add(Slide, S, 10, 22, 7, 19, -4, 10, 5, 18, 9, 16, 12, 15, 6, 18, 10, 15, 14, 13, -5, 10, -1, 3, -10, 2, -3, 10, 2, 2, -7, 1);
            // The slap: the hand up high, then flat on the mat (and stopped an inch above it on a 2.9).
            Add(SlapUp, S, 6, 27, 5, 22, -3, 10, 3, 21, 6, 16, 8, 12, 5, 21, 6, 28, 7, 34, -4, 10, 0, 3, -9, 2, -2, 10, 3, 2, -6, 1);
            Add(Slap, S, 11, 17, 8, 15, -4, 10, 6, 15, 8, 10, 10, 5, 7, 15, 12, 9, 15, 2, -5, 10, -1, 3, -10, 2, -3, 10, 2, 2, -7, 1);
            Add(SlapNear, S, 10, 19, 7, 17, -4, 10, 5, 16, 8, 11, 10, 6, 6, 16, 11, 12, 14, 7, -5, 10, -1, 3, -10, 2, -3, 10, 2, 2, -7, 1);
            // Checking a hold: down low by the man's head, a hand by his own ear (asking), or held out (the question).
            Add(Check, S, 11, 16, 8, 14, -4, 10, 6, 14, 9, 9, 11, 4, 7, 14, 10, 17, 11, 20, -5, 10, -1, 3, -10, 2, -3, 10, 2, 2, -7, 1);
            Add(CheckB, S, 11, 17, 8, 15, -4, 10, 6, 15, 9, 10, 11, 5, 7, 15, 11, 15, 15, 16, -5, 10, -1, 3, -10, 2, -3, 10, 2, 2, -7, 1);
            // The arm check: on his knees, lifting the man's arm by the wrist.
            Add(ArmCheck, S, 6, 27, 5, 23, -3, 10, 3, 21, 5, 15, 7, 11, 5, 21, 10, 21, 14, 24, -4, 10, 0, 3, -9, 2, -2, 10, 3, 2, -6, 1);
            // Two fingers up: on his knees after a kick-out, and standing.
            Add(Two, S, 4, 29, 3, 25, -3, 11, 2, 23, 2, 17, 4, 13, 4, 23, 7, 29, 8, 35, -4, 11, 0, 3, -9, 2, -2, 11, 3, 2, -6, 1).FingersF = 2;
            Add(TwoUp, S, 2, 38, 1, 33, 0, 19, -1, 31, -2, 25, -2, 20, 2, 31, 5, 36, 6, 42, -2, 19, -3, 10, -4, 2, 1, 19, 2, 10, 3, 2).FingersF = 2;
            // Waving it off (facing the camera): arms crossed in front, then spread wide.
            Add(Wave, F, 0, 38, 0, 33, 0, 19, -5, 31, -2, 28, 4, 27, 5, 31, 2, 28, -4, 27, -3, 19, -4, 10, -4, 2, 3, 19, 4, 10, 4, 2);
            Add(WaveB, F, 0, 38, 0, 33, 0, 19, -5, 31, -10, 31, -15, 31, 5, 31, 10, 31, 15, 31, -3, 19, -4, 10, -4, 2, 3, 19, 4, 10, 4, 2);
            // Calling for the bell: an arm straight up, waving to the timekeeper.
            Add(Bell, S, 1, 38, 0, 33, 0, 19, -1, 31, -2, 25, -2, 20, 1, 31, 2, 37, 2, 43, -2, 19, -3, 10, -4, 2, 1, 19, 2, 10, 3, 2);
            Add(BellB, S, 1, 38, 0, 33, 0, 19, -1, 31, -2, 25, -2, 20, 1, 31, 4, 37, 7, 42, -2, 19, -3, 10, -4, 2, 1, 19, 2, 10, 3, 2);
            // Raising the winner's hand: his arm up and forward, holding the wrist high.
            Add(Raise, S, 2, 38, 1, 33, 0, 19, -1, 31, -2, 25, -2, 20, 2, 31, 6, 37, 9, 43, -2, 19, -3, 10, -5, 2, 1, 19, 3, 10, 4, 2);
            // Pointing (a count from inside the ring, the side view of the outside count).
            Add(Point, S, 2, 38, 1, 33, 0, 19, -1, 31, -2, 25, -2, 20, 2, 31, 8, 31, 14, 32, -2, 19, -3, 10, -4, 2, 1, 19, 2, 10, 3, 2).FingersF = 1;
            // Leaning on the front ropes toward the camera, both hands on the top rope.
            Add(Lean, F, 0, 35, 0, 30, 0, 18, -5, 28, -8, 24, -9, 21, 5, 28, 8, 24, 9, 21, -3, 18, -4, 10, -4, 2, 3, 18, 4, 10, 4, 2);
            // The outside count, facing the camera: one hand on the rope, the other up with the fingers (6+: both hands up).
            for (int n = 1; n <= 9; n++)
            {
                var s = n <= 5
                    ? Add(CountSprite(n), F, 0, 37, 0, 32, 0, 19, -5, 30, -8, 25, -9, 21, 5, 30, 10, 34, 12, 39, -3, 19, -4, 10, -4, 2, 3, 19, 4, 10, 4, 2)
                    : Add(CountSprite(n), F, 0, 37, 0, 32, 0, 19, -5, 30, -10, 34, -12, 39, 5, 30, 10, 34, 12, 39, -3, 19, -4, 10, -4, 2, 3, 19, 4, 10, 4, 2);
                s.FingersF = Math.Min(5, n);
                s.FingersB = Math.Max(0, n - 5);
            }
            // Separating them in the corner: both arms out, pushing.
            Add(Separate, S, 4, 37, 3, 32, 0, 19, 1, 30, 6, 30, 11, 31, 3, 30, 9, 31, 14, 32, -2, 19, -5, 10, -7, 2, 1, 19, 3, 10, 5, 2);
            // A startled hop out of the way: knees up, hands up.
            Add(Hop, S, 0, 40, 0, 35, 0, 22, -2, 33, -5, 37, -6, 42, 2, 33, 5, 37, 6, 42, -2, 22, -2, 15, -5, 10, 1, 22, 5, 16, 3, 10);
            // Enforcing the tag: a hand held out toward the corner.
            Add(TagHand, S, 2, 38, 1, 33, 0, 19, -1, 31, -2, 25, -2, 20, 2, 31, 7, 33, 12, 35, -2, 19, -3, 10, -4, 2, 1, 19, 2, 10, 3, 2);
            return d;
        }
    }
}
