using System;
using System.Collections.Generic;
using Ringside.Sim;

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
    /// How a sprite is drawn: in profile (facing right, flipped for left), facing the camera (Front: walking
    /// down the screen) or facing away from it (Back: walking up the screen, climbing in, climbing the corner).
    /// </summary>
    public enum PixelView { Side = 0, Front = 1, Back = 2 }

    /// <summary>
    /// One full-body pixel pose: 15 joints of a hand-authored skeleton (pixels, standard 43 px build).
    /// B = back limb (drawn behind the body, shaded), F = front limb. In Front/Back views x is the screen
    /// lateral axis: B = the screen-left limbs, F = the screen-right ones (neither is shaded as "behind").
    /// </summary>
    public sealed class PixelSkeleton
    {
        public string Name;
        public Pt Head, Neck, Pelvis, ShB, ElB, HaB, ShF, ElF, HaF, HipB, KnB, AnB, HipF, KnF, AnF;
        /// <summary>Pain face (squinted eye).</summary>
        public bool Hurt;
        /// <summary>Profile, facing the camera, or facing away (see <see cref="PixelView"/>).</summary>
        public PixelView View;
        /// <summary>Lying face down: the face points the other way (into the mat), no eye is drawn.</summary>
        public bool FaceDown;
        /// <summary>Toes point down instead of up (prone legs).</summary>
        public bool ToesDown;
        /// <summary>Secondary motion: long hair / mohawk tips trail by this many px (x forward, y up).</summary>
        public Pt HairTrail;
        /// <summary>Raised fingers on the front / back hand (the referee's counts and signals); 0 = none.</summary>
        public int FingersF, FingersB;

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
                Name = Name, Hurt = Hurt, View = View, FaceDown = FaceDown, ToesDown = ToesDown, HairTrail = HairTrail, FingersF = FingersF, FingersB = FingersB, Head = S(Head), Neck = S(Neck), Pelvis = S(Pelvis),
                ShB = S(ShB), ElB = S(ElB), HaB = S(HaB), ShF = S(ShF), ElF = S(ElF), HaF = S(HaF),
                HipB = S(HipB), KnB = S(KnB), AnB = S(AnB), HipF = S(HipF), KnF = S(KnF), AnF = S(AnF),
            };
        }

        /// <summary>This upper body carried on another pose's hips and legs.</summary>
        public PixelSkeleton OnLegsOf(string name, PixelSkeleton legs)
        {
            var s = ShiftUpper(name, legs.Pelvis.X - Pelvis.X, legs.Pelvis.Y - Pelvis.Y);
            s.HairTrail = HairTrail;
            s.Pelvis = legs.Pelvis; s.HipB = legs.HipB; s.KnB = legs.KnB; s.AnB = legs.AnB; s.HipF = legs.HipF; s.KnF = legs.KnF; s.AnF = legs.AnF;
            return s;
        }

        /// <summary>Copy with the upper body (head, neck, arms) shifted by (dx, dy): idle weight shift.</summary>
        public PixelSkeleton ShiftUpper(string name, float dx, float dy)
        {
            var d = new Pt(dx, dy);
            return new PixelSkeleton
            {
                Name = name, Hurt = Hurt, View = View, FaceDown = FaceDown, ToesDown = ToesDown, HairTrail = HairTrail + new Pt(-dx, 0), FingersF = FingersF, FingersB = FingersB, Head = Head + d, Neck = Neck + d, Pelvis = Pelvis,
                ShB = ShB + d, ElB = ElB + d, HaB = HaB + d, ShF = ShF + d, ElF = ElF + d, HaF = HaF + d,
                HipB = HipB, KnB = KnB, AnB = AnB, HipF = HipF, KnF = KnF, AnF = AnF,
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
        public const string WalkA = "walk-a", WalkB = "walk-b", WalkC = "walk-c", WalkD = "walk-d", Hop = "hop", Lifted = "lifted",
            IdleB = "idle-b", Tied = "tied", LiftedMid = "lifted-mid";
        /// <summary>Baked per-archetype curtain stance (see PixelMotionLibrary); idle when no baked frames are loaded.</summary>
        public const string Entrance = "entrance";
        /// <summary>Tag partners on the apron: hand on the top rope, reaching for the tag, clapping (2 frames).</summary>
        public const string ApronWait = "apron-wait", ApronReach = "apron-reach", ApronClap = "apron-clap", ApronClapB = "apron-clap-b";
        public static readonly string[] WalkCycle = { WalkA, WalkB, WalkC, WalkD };

        /// <summary>The original sprite set (side view); <see cref="SpriteNames"/> adds the extra moves and the facing views.</summary>
        static readonly string[] BaseNames =
        {
            PoseNames.Idle, PoseNames.Windup, PoseNames.Strike, PoseNames.Kick, PoseNames.Aerial, PoseNames.HitReact,
            PoseNames.Stagger, PoseNames.GrappleStart, PoseNames.GrappleHold, PoseNames.Thrown, PoseNames.Down,
            PoseNames.GetUp, PoseNames.Celebrate, PoseNames.Taunt, WalkA, WalkB, WalkC, WalkD, Hop, Lifted,
            IdleB, PoseNames.Ready, PoseNames.Follow, PoseNames.Recover, PoseNames.KickChamber, PoseNames.Jump, PoseNames.Lift,
            PoseNames.Slam, PoseNames.Cover, PoseNames.CelebrateB, PoseNames.HitReactB, PoseNames.StaggerB, Tied, LiftedMid,
            PoseNames.Lockup, PoseNames.LockupB, ApronWait, ApronReach, ApronClap, ApronClapB,
        };

        /// <summary>Every sprite drawn per wrestler (one 64x64 cell each): the base set, the extra move sprites
        /// (<see cref="PixelPosesExtra.Names"/>) and the facing-the-camera / facing-away variants ("name.down", "name.up").</summary>
        public static readonly string[] SpriteNames = AllNames();

        static string[] AllNames()
        {
            var l = new List<string>(BaseNames);
            foreach (var n in PixelPosesExtra.Names) if (!l.Contains(n)) l.Add(n);
            foreach (var n in PixelDirections.DirectionalBases)
            {
                l.Add(n + PixelDirections.DownSuffix);
                l.Add(n + PixelDirections.UpSuffix);
            }
            return l.ToArray();
        }

        static readonly HashSet<string> Known = new HashSet<string>(SpriteNames, StringComparer.OrdinalIgnoreCase);

        /// <summary>Sprite to show for an animation pose name (case-insensitive; unknown/null = idle).</summary>
        public static string SpriteFor(string poseName)
        {
            if (string.IsNullOrEmpty(poseName)) return PoseNames.Idle;
            string n = poseName.Trim().ToLowerInvariant();
            if (Known.Contains(n)) return n;
            if (PixelMotionLibrary.Active != null && PixelMotionLibrary.Active.Covers(n)) return n; // baked frames, sub-frames, defender cuts
            switch (n)
            {
                case "punch": case "chop": return PoseNames.Strike;
                case "hurt": case "sell": return PoseNames.HitReact;
                case "lying": case "prone": case "cover-down": return PoseNames.Down;
                case "flex": case "pose": return PoseNames.Taunt;
                case "walk": return WalkA;
                case "tie-up": case "collar-and-elbow": return PoseNames.Lockup;
                case "headlock": return PoseNames.GrappleStart;
                default: return PoseNames.Idle;
            }
        }

        /// <summary>4-frame walk cycle (contact, passing, contact, passing): the frame after <paramref name="framesWalked"/> walking frames.</summary>
        public static string WalkFrame(long framesWalked) =>
            WalkCycle[(int)((Math.Max(0, framesWalked) / Math.Max(1, Balance.PixelWalkStepFrames)) % WalkCycle.Length)];

        /// <summary>
        /// A body that has been worked on shows it: he holds the arm, the back or the neck while he stands, and limps on a bad leg.
        /// Side views only; any other sprite is returned as it is.
        /// </summary>
        public static string Nursing(string sprite, BodyPart part, long walkFrames, long heldFrames)
        {
            if (part == BodyPart.None || sprite == null) return sprite;
            if (sprite.StartsWith("walk-", StringComparison.Ordinal))
            {
                if (part == BodyPart.Leg) return PixelPosesExtra.LimpCycle[(int)(walkFrames / Math.Max(1.0, Balance.PixelWalkStepFrames * Balance.LimpStepFactor)) % 4];
                int step = Array.IndexOf(WalkCycle, sprite);
                return step < 0 || part == BodyPart.Neck ? sprite : (part == BodyPart.Arm ? PixelPosesExtra.ArmWalkCycle : PixelPosesExtra.BackWalkCycle)[step];
            }
            if (sprite != PoseNames.Idle && sprite != IdleB) return sprite;
            if (heldFrames % (Balance.HurtHoldFrames + Balance.HurtRestFrames) >= Balance.HurtHoldFrames) return sprite;
            bool b = heldFrames / Balance.HurtSwapFrames % 2 == 1;
            switch (part)
            {
                case BodyPart.Arm: return b ? PixelPosesExtra.HurtArmB : PixelPosesExtra.HurtArm;
                case BodyPart.Leg: return b ? PixelPosesExtra.HurtLegB : PixelPosesExtra.HurtLeg;
                case BodyPart.Back: return b ? PixelPosesExtra.HurtBackHoldB : PixelPosesExtra.HurtBackHold;
                default: return b ? PixelPosesExtra.HurtNeckB : PixelPosesExtra.HurtNeck;
            }
        }

        /// <summary>
        /// Secondary motion on a HELD pose: idle shifts its weight (2-frame pixel shift), a held hit-react
        /// heaves, a held stagger steps. <paramref name="heldFrames"/> = frames the pose has been showing.
        /// </summary>
        public static string Animate(string sprite, long heldFrames)
        {
            if (heldFrames < 0) heldFrames = 0;
            var baked = PixelMotionLibrary.Active?.Animate(sprite, heldFrames);
            if (baked != null) return baked;
            switch (sprite)
            {
                case PoseNames.Idle: return (heldFrames / Balance.PixelIdleShiftFrames) % 2 == 0 ? PoseNames.Idle : IdleB;
                case PoseNames.HitReact: return heldFrames >= Balance.PixelHeaveFrames && (heldFrames / Balance.PixelHeaveFrames) % 2 == 1 ? PoseNames.HitReactB : PoseNames.HitReact;
                case PoseNames.Stagger: return (heldFrames / Balance.PixelStaggerStepFrames) % 2 == 1 ? PoseNames.StaggerB : PoseNames.Stagger;
                default: return sprite;
            }
        }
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
            void Trail(string n, float x, float y) => d[n].HairTrail = new Pt(x, y);
            //                 head     neck     pelvis   shB      elB      haB      shF      elF      haF      hipB     knB      anB      hipF     knF      anF
            Add(PoseNames.Idle, false, 2, 38, 1, 33, -1, 19, -2, 31, -2, 25, 3, 23, 3, 31, 5, 25, 9, 28, -3, 19, -5, 10, -6, 2, 1, 19, 3, 10, 4, 2);
            d[PixelPoseMap.IdleB] = d[PoseNames.Idle].ShiftUpper(PixelPoseMap.IdleB, 0, -1);
            Add(PoseNames.Ready, false, 2, 37, 1, 32, -1, 18, -2, 30, -1, 24, 4, 23, 3, 30, 6, 25, 9, 27, -3, 18, -6, 10, -7, 2, 1, 18, 4, 10, 5, 2);
            // Walk: contact (front leg ahead), passing, contact (back leg ahead), passing. Arms swing opposite.
            Add(PixelPoseMap.WalkA, false, 2, 38, 1, 33, 0, 19, -1, 31, 1, 25, 4, 20, 2, 31, 0, 25, -3, 20, -2, 19, -4, 10, -8, 2, 1, 19, 4, 10, 7, 2);
            Add(PixelPoseMap.WalkB, false, 2, 39, 1, 34, 0, 20, -1, 32, -1, 25, 1, 19, 2, 32, 3, 25, 4, 19, -1, 20, 1, 12, -2, 6, 1, 20, 1, 11, 1, 2);
            Add(PixelPoseMap.WalkC, false, 2, 38, 1, 33, 0, 19, -1, 31, -2, 25, -4, 20, 2, 31, 4, 25, 7, 21, -2, 19, 2, 10, 6, 2, 1, 19, -2, 10, -6, 2);
            Add(PixelPoseMap.WalkD, false, 2, 39, 1, 34, 0, 20, -1, 32, 0, 25, 2, 19, 2, 32, 2, 25, 2, 19, -1, 20, 0, 11, 0, 2, 1, 20, 3, 12, 0, 6);
            Trail(PixelPoseMap.WalkB, -1, 0); Trail(PixelPoseMap.WalkD, -1, 0);
            Add(PoseNames.Windup, false, -2, 37, -2, 32, -1, 18, -4, 30, 0, 25, 5, 27, 0, 30, -5, 27, -4, 32, -3, 18, -7, 10, -9, 2, 0, 18, 4, 10, 6, 2);
            Add(PoseNames.Strike, false, 6, 36, 4, 32, 0, 18, 1, 30, -2, 24, 2, 22, 5, 30, 11, 30, 16, 30, -2, 18, -6, 10, -10, 2, 2, 18, 7, 10, 9, 2);
            Trail(PoseNames.Strike, -2, 1);
            Add(PoseNames.Follow, false, 7, 35, 5, 31, 1, 18, 2, 29, 0, 23, 4, 21, 6, 29, 11, 27, 14, 24, -1, 18, -5, 10, -9, 3, 3, 18, 8, 10, 10, 2);
            Trail(PoseNames.Follow, -1, 1);
            Add(PoseNames.Recover, false, 1, 38, 0, 33, -1, 19, -2, 31, -2, 25, 2, 22, 2, 31, 4, 25, 8, 26, -3, 19, -3, 11, -5, 4, 1, 19, 3, 10, 4, 2);
            Add(PoseNames.KickChamber, false, -2, 38, -2, 33, -1, 20, -4, 31, -7, 27, -8, 23, -1, 31, 2, 26, 5, 28, -2, 20, -2, 11, -3, 2, 1, 20, 6, 26, 5, 17);
            Add(PoseNames.Kick, false, -4, 38, -3, 33, -1, 19, -4, 31, -8, 26, -10, 22, -1, 31, 2, 26, 5, 29, -2, 19, -2, 10, -3, 2, 1, 20, 8, 22, 15, 25);
            Trail(PoseNames.Kick, -1, 0);
            Add(PoseNames.Jump, false, 3, 36, 2, 31, 0, 19, -1, 29, -5, 31, -8, 34, 2, 29, -2, 32, -5, 35, -1, 19, 4, 15, 2, 8, 1, 19, 6, 17, 5, 9);
            Trail(PoseNames.Jump, 0, -2);
            Add(PoseNames.Aerial, false, -15, 24, -11, 24, 2, 22, -9, 26, -12, 30, -15, 33, -9, 22, -12, 17, -15, 14, 1, 23, 9, 25, 16, 27, 2, 21, 10, 22, 17, 23);
            Trail(PoseNames.Aerial, -2, 1);
            // Head snapped back, chest thrown out, arms flung behind him and the front foot jolted off the mat: the hit has to read at a glance.
            Add(PoseNames.HitReact, true, -9, 35, -6, 31, 0, 18, -7, 29, -12, 29, -15, 34, -4, 29, -9, 24, -14, 23, -2, 18, -5, 10, -8, 2, 1, 18, 7, 12, 8, 5);
            Trail(PoseNames.HitReact, 2, 1);
            Add(PoseNames.HitReactB, true, -8, 33, -5, 29, -1, 17, -6, 27, -10, 23, -11, 18, -3, 27, -3, 21, 1, 18, -3, 17, -6, 10, -8, 2, 1, 17, 4, 9, 4, 2);
            Trail(PoseNames.HitReactB, 1, -1);
            Add(PoseNames.Stagger, true, 5, 33, 3, 30, -1, 18, 0, 28, 2, 21, 3, 16, 3, 28, 5, 22, 6, 17, -3, 18, -2, 10, -5, 2, 1, 18, 4, 9, 3, 2);
            Add(PoseNames.StaggerB, true, 4, 32, 2, 29, -1, 17, -1, 27, 0, 20, 2, 15, 2, 27, 4, 21, 5, 16, -2, 17, 1, 9, 2, 2, 0, 17, -3, 9, -5, 2);
            Add(PoseNames.GrappleStart, false, 5, 36, 3, 32, -1, 18, 0, 30, 6, 31, 11, 32, 4, 30, 9, 33, 13, 34, -3, 18, -6, 10, -8, 2, 1, 18, 4, 10, 5, 2);
            // Collar-and-elbow: front hand on the opponent's neck, back hand on their elbow, heads together,
            // staggered wide stance. B = jockeying for position (lower, driving forward).
            Add(PoseNames.Lockup, false, 6, 35, 4, 31, -1, 18, 1, 29, 5, 26, 10, 26, 5, 29, 9, 32, 13, 34, -3, 18, -7, 10, -10, 2, 1, 18, 5, 10, 7, 2);
            Add(PoseNames.LockupB, false, 7, 34, 5, 30, 0, 17, 2, 28, 6, 25, 11, 25, 6, 28, 10, 31, 14, 33, -2, 17, -7, 9, -12, 2, 2, 17, 6, 9, 8, 2);
            // Tag partners on the apron (facing the ring): hand on the top rope, reaching in for the tag, clapping.
            Add(PixelPoseMap.ApronWait, false, 1, 38, 0, 33, -1, 19, -2, 31, -3, 25, -2, 20, 2, 31, 6, 30, 9, 32, -3, 19, -4, 10, -5, 2, 1, 19, 2, 10, 3, 2);
            Add(PixelPoseMap.ApronReach, false, 5, 37, 4, 32, 0, 19, 2, 30, 0, 25, 1, 21, 6, 30, 11, 33, 16, 35, -3, 19, -5, 10, -7, 2, 1, 19, 2, 10, 2, 2);
            Trail(PixelPoseMap.ApronReach, -1, 0);
            Add(PixelPoseMap.ApronClap, false, 2, 38, 1, 33, -1, 19, -1, 31, 3, 26, 7, 29, 3, 31, 6, 26, 8, 29, -3, 19, -4, 10, -5, 2, 1, 19, 2, 10, 3, 2);
            Add(PixelPoseMap.ApronClapB, false, 2, 39, 1, 34, -1, 19, -1, 32, 2, 27, 5, 31, 3, 32, 7, 27, 11, 31, -3, 19, -4, 10, -5, 2, 1, 19, 2, 10, 3, 2);
            Add(PixelPoseMap.Tied, false, 4, 36, 2, 32, -1, 18, 0, 30, 5, 29, 10, 31, 3, 30, 8, 32, 12, 33, -3, 18, -5, 10, -7, 2, 1, 18, 4, 10, 4, 2);
            Add(PoseNames.Lift, false, 3, 33, 2, 29, -1, 16, -1, 27, 3, 22, 7, 22, 3, 27, 7, 24, 9, 26, -3, 16, -7, 9, -8, 2, 1, 16, 6, 9, 6, 2);
            Add(PoseNames.GrappleHold, false, 0, 38, 0, 33, 0, 18, -2, 31, -4, 37, -4, 43, 2, 31, 4, 37, 5, 43, -3, 18, -6, 10, -7, 2, 2, 18, 5, 10, 6, 2);
            Add(PoseNames.Slam, false, 6, 27, 4, 24, -1, 14, 1, 22, 6, 16, 11, 10, 4, 22, 9, 15, 13, 10, -3, 14, -8, 8, -10, 2, 1, 14, 7, 7, 7, 2);
            Trail(PoseNames.Slam, -1, 2);
            Add(PoseNames.Thrown, true, -14, 18, -10, 20, 3, 25, -8, 22, -11, 27, -13, 31, -8, 19, -10, 14, -12, 11, 3, 26, 8, 31, 12, 36, 4, 24, 10, 28, 15, 31);
            Add(PixelPoseMap.LiftedMid, true, -9, 5, -7, 9, 1, 19, -5, 11, -9, 12, -12, 10, -5, 8, -7, 4, -9, 1, 1, 20, 4, 27, 9, 32, 2, 19, 7, 25, 12, 29);
            Add(PoseNames.Down, true, -16, 5, -12, 5, 2, 4, -10, 6, -6, 9, -2, 8, -10, 4, -6, 2, -2, 2, 2, 5, 8, 9, 13, 3, 3, 3, 10, 3, 17, 2);
            Add(PixelPoseMap.Lifted, true, -16, 5, -12, 5, 2, 4, -10, 6, -13, 10, -15, 14, -10, 4, -7, 9, -4, 12, 2, 5, 8, 7, 14, 7, 3, 3, 9, 4, 15, 4);
            // The pin: up on his knees with the hips high, chest dropped across the other man, the near arm reaching back to hook the leg.
            Add(PoseNames.Cover, false, 20, 14, 16, 15, 1, 17, 14, 16, 18, 9, 22, 4, 13, 14, 7, 7, -1, 8, 1, 17, 2, 2, -7, 2, 2, 16, -4, 4, -12, 2);
            Add(PoseNames.GetUp, false, 3, 28, 1, 24, -2, 11, -1, 22, -3, 15, -2, 9, 2, 22, 5, 16, 6, 12, -3, 11, -4, 2, -11, 2, 0, 11, 6, 12, 6, 2);
            Add(PoseNames.Celebrate, false, 0, 38, 0, 33, 0, 19, -2, 31, -6, 36, -9, 42, 2, 31, 6, 36, 9, 42, -3, 19, -5, 10, -6, 2, 2, 19, 4, 10, 5, 2);
            Add(PoseNames.CelebrateB, false, 1, 39, 0, 34, 0, 19, -2, 32, -7, 32, -6, 37, 2, 32, 3, 38, 4, 45, -3, 19, -5, 10, -6, 2, 2, 19, 4, 10, 5, 2);
            Add(PoseNames.Taunt, false, 1, 38, 0, 33, 0, 19, -2, 31, -8, 31, -8, 37, 2, 31, 8, 31, 8, 37, -3, 19, -5, 10, -6, 2, 2, 19, 4, 10, 5, 2);
            Add(PixelPoseMap.Hop, false, 1, 40, 0, 35, 0, 22, -2, 33, -4, 28, -1, 25, 2, 33, 5, 28, 8, 30, -2, 22, -2, 15, -5, 10, 1, 22, 5, 16, 3, 10);
            Trail(PixelPoseMap.Hop, 0, -2);
            PixelPosesExtra.AddAll(d);
            return d;
        }
    }
}
