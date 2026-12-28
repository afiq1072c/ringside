using System;
using System.Collections.Generic;

namespace Ringside.Animation.Pixel
{
    /// <summary>Which way a wrestler faces in the ring's depth axis: profile (left/right via flip), toward the camera, away.</summary>
    public enum PixelDepth { Side = 0, Down = 1, Up = 2 }

    /// <summary>
    /// Facing-the-camera ("name.down") and facing-away ("name.up") sprite variants: which sprites have them, how a
    /// sprite name becomes its directional variant, and how a facing is picked from movement / target direction.
    /// </summary>
    public static class PixelDirections
    {
        public const string DownSuffix = ".down", UpSuffix = ".up";

        /// <summary>Side sprites that also have a front view and a back view.</summary>
        public static readonly string[] DirectionalBases =
        {
            PoseNames.Idle, PixelPoseMap.IdleB, PoseNames.Ready, PixelPoseMap.WalkA, PixelPoseMap.WalkB, PixelPoseMap.WalkC, PixelPoseMap.WalkD,
            PixelPosesExtra.RunA, PixelPosesExtra.RunB, PixelPosesExtra.RunC, PixelPosesExtra.RunD,
            PoseNames.Strike, PoseNames.HitReact, PoseNames.Stagger, PixelPoseMap.Hop, PixelPosesExtra.RopeStep,
            PixelPosesExtra.HurtArm, PixelPosesExtra.HurtArmB, PixelPosesExtra.HurtLeg, PixelPosesExtra.HurtLegB,
            PixelPosesExtra.HurtBackHold, PixelPosesExtra.HurtBackHoldB,
            PixelPosesExtra.LimpA, PixelPosesExtra.LimpB, PixelPosesExtra.LimpC, PixelPosesExtra.LimpD,
        };

        static readonly HashSet<string> Bases = new HashSet<string>(DirectionalBases, StringComparer.OrdinalIgnoreCase);

        public static bool HasVariants(string sprite) => sprite != null && Bases.Contains(sprite);

        /// <summary>
        /// The sprite to draw for <paramref name="sprite"/> facing <paramref name="depth"/>: its directional variant when
        /// it has one ("-b" secondary-motion frames fall back to their base pose), else the side sprite unchanged.
        /// </summary>
        public static string Directional(string sprite, PixelDepth depth)
        {
            if (depth == PixelDepth.Side || string.IsNullOrEmpty(sprite) || sprite.EndsWith(DownSuffix) || sprite.EndsWith(UpSuffix)) return sprite;
            string baseName = sprite;
            if (!Bases.Contains(baseName))
            {
                if (baseName.EndsWith("-b") && Bases.Contains(baseName.Substring(0, baseName.Length - 2))) baseName = baseName.Substring(0, baseName.Length - 2);
                else return sprite;
            }
            return baseName + (depth == PixelDepth.Down ? DownSuffix : UpSuffix);
        }

        /// <summary>
        /// Facing from a screen-space direction (px, y down): mostly vertical = Down/Up, mostly horizontal = Side.
        /// Hysteresis: a diagonal keeps <paramref name="current"/> so the sprite does not flicker. Zero motion keeps it too.
        /// </summary>
        public static PixelDepth FromDirection(float dx, float dy, PixelDepth current)
        {
            float ax = Math.Abs(dx), ay = Math.Abs(dy);
            if (ax < 1e-4f && ay < 1e-4f) return current;
            float r = Balance.PixelDepthFaceRatio;
            if (ay > ax * r) return dy > 0 ? PixelDepth.Down : PixelDepth.Up;
            if (ax > ay * r) return PixelDepth.Side;
            return current; // diagonal: keep
        }

        /// <summary>Facing toward a target (px): only far enough and mostly vertical turns the body; otherwise profile.</summary>
        public static PixelDepth Toward(float dx, float dy)
        {
            if (Math.Abs(dy) < Balance.PixelDepthFaceMinPx) return PixelDepth.Side;
            return Math.Abs(dy) > Math.Abs(dx) * Balance.PixelDepthFaceRatio ? (dy > 0 ? PixelDepth.Down : PixelDepth.Up) : PixelDepth.Side;
        }
    }

    /// <summary>
    /// The extra hand-authored skeletons: facing-camera / facing-away views, the run cycle, ring exits and entries
    /// (log roll, stepping through the ropes, climbing), the Irish whip, the turnbuckle (climb, perch, dives),
    /// strikes, suplexes, slams, submissions, selling and get-up variety, taunts. Same joint layout as
    /// <see cref="PixelPoses"/>; the painter draws Front/Back views with its own layer order and face.
    /// </summary>
    public static class PixelPosesExtra
    {
        // ---- movement
        public const string RunA = "run-a", RunB = "run-b", RunC = "run-c", RunD = "run-d";
        public static readonly string[] RunCycle = { RunA, RunB, RunC, RunD };
        // ---- ring exits / entries
        public const string Prone = "prone", Roll = "roll", Seated = "seated", Kneel = "kneel", AllFours = "all-fours",
            RopeStep = "rope-step", RopeClimb = "rope-climb", RopeClimbB = "rope-climb-b";
        // ---- Irish whip, corner
        public const string WhipGrab = "whip-grab", WhipHeld = "whip-held", WhipThrow = "whip-throw", WhipSent = "whip-sent",
            Rebound = "rebound", BbdDuck = "bbd-duck", BbdRise = "bbd-rise", CornerHit = "corner-hit", CornerSlump = "corner-slump", Avalanche = "avalanche";
        // ---- top rope
        public const string Perch = "perch", PerchB = "perch-b", PerchSeated = "perch-seated", ElbowDrop = "elbow-drop", Splash = "splash",
            Crossbody = "crossbody", MoonsaultA = "moonsault-a", MoonsaultB = "moonsault-b", MoonsaultLand = "moonsault-land", LegDrop = "leg-drop";
        // ---- strikes
        public const string ChopRaise = "chop-raise", Chop = "chop", ForearmWindup = "forearm-windup", Forearm = "forearm",
            HeadbuttA = "headbutt-a", Headbutt = "headbutt", Superkick = "superkick", Enzuigiri = "enzuigiri", KneeStrike = "knee-strike",
            Spear = "spear", Lariat = "lariat", Shoulder = "shoulder";
        // ---- grapples (attacker / defender)
        public const string SuplexHook = "suplex-hook", SuplexHooked = "suplex-hooked", SuplexLift = "suplex-lift", SuplexedUp = "suplexed-up",
            SuplexFall = "suplex-fall", GermanHold = "german-hold", HeldFront = "held-front", GermanLift = "german-lift", Bridge = "bridge",
            PbHook = "pb-hook", PbBent = "pb-bent", PbLift = "pb-lift", OnShoulders = "on-shoulders", PbSlam = "pb-slam",
            PdHold = "pd-hold", Inverted = "inverted", PdSit = "pd-sit", DdtFall = "ddt-fall", Spiked = "spiked", Spinebuster = "spinebuster",
            Headlock = "headlock", HeadlockB = "headlock-b", Wristlock = "wristlock", Wristlocked = "wristlocked", ArmDrag = "armdrag", HipToss = "hiptoss",
            Superplex = "superplex";
        // ---- submissions
        public const string Armbar = "armbar", ArmbarB = "armbar-b", Armbarred = "armbarred", ArmbarredB = "armbarred-b",
            Crab = "crab", CrabB = "crab-b", Crabbed = "crabbed", CrabbedB = "crabbed-b", Sleeper = "sleeper", Choked = "choked", ChokedB = "choked-b",
            Crossface = "crossface", CrossfaceB = "crossface-b", ProneHeld = "prone-held";
        // A hold that hurts: straining for the ropes, fading, tapping out (attacker and defender frames share the suffix).
        public const string ReachSuffix = "-reach", FadeSuffix = "-fade", TapSuffix = "-tap", TapBSuffix = "-tap-b";
        public static readonly string[] HoldBases = { Armbar, Crab, Sleeper, Crossface };
        public static readonly string[] HoldDefenders = { Armbarred, Crabbed, Choked, ProneHeld };
        public static readonly string[] HoldSuffixes = { ReachSuffix, FadeSuffix, TapSuffix, TapBSuffix };
        // ---- corner splash, side on: leap, chest to chest, land
        public const string SplashLeap = "splash-leap", SplashHit = "splash-hit", SplashLand = "splash-land";
        // ---- hardcore: two-handed chair swing, and lying in what used to be a table
        public const string ChairWindup = "chair-windup", ChairSwing = "chair-swing", Wrecked = "wrecked";
        // ---- selling, taunts
        public const string HurtGut = "hurt-gut", HurtHead = "hurt-head", HurtBack = "hurt-back", Point = "point", Flex = "flex", HandsUp = "hands-up";
        // ---- sequence links (docs/sequential_wrestling_research.md): rope-run hub, counters
        public const string Leapfrog = "leapfrog", ToeHold = "toe-hold", Snapmare = "snapmare", Headscissors = "headscissors",
            Stomp = "stomp", BigBoot = "big-boot";

        // ---- match stories: the attack before the bell, holding what was worked over, and limping on it
        public const string AmbushRunA = "ambush-run-a", AmbushRunB = "ambush-run-b", AmbushRaise = "ambush-raise", AmbushStrike = "ambush-strike",
            HurtArm = "hurt-arm", HurtArmB = "hurt-arm-b", HurtLeg = "hurt-leg", HurtLegB = "hurt-leg-b",
            HurtBackHold = "hurt-back-hold", HurtBackHoldB = "hurt-back-hold-b",
            LimpA = "limp-a", LimpB = "limp-b", LimpC = "limp-c", LimpD = "limp-d",
            HurtNeck = "hurt-neck", HurtNeckB = "hurt-neck-b", AmbushDown = "ambush-down", AmbushDownB = "ambush-down-b",
            LegHold = "leg-hold", LegHoldB = "leg-hold-b", LegHeld = "leg-held", LegHeldB = "leg-held-b",
            LegKick = "leg-kick", LowDropkick = "low-dropkick", ChopBlock = "chop-block";
        /// <summary>The walk on a bad leg, in the order of the normal walk cycle.</summary>
        public static readonly string[] LimpCycle = { LimpA, LimpB, LimpC, LimpD };
        /// <summary>The walk of a man holding his arm, and of one holding his back: normal steps, the upper body as when he stands.</summary>
        public static readonly string[] ArmWalkCycle = { "arm-walk-a", "arm-walk-b", "arm-walk-c", "arm-walk-d" }, BackWalkCycle = { "back-walk-a", "back-walk-b", "back-walk-c", "back-walk-d" };

        /// <summary>Every extra sprite name (side views and views authored as their own sprite).</summary>
        public static readonly string[] Names =
        {
            RunA, RunB, RunC, RunD, Prone, Roll, Seated, Kneel, AllFours, RopeStep, RopeClimb, RopeClimbB,
            WhipGrab, WhipHeld, WhipThrow, WhipSent, Rebound, BbdDuck, BbdRise, CornerHit, CornerSlump, Avalanche,
            Perch, PerchB, PerchSeated, ElbowDrop, Splash, Crossbody, MoonsaultA, MoonsaultB, MoonsaultLand, LegDrop,
            ChopRaise, Chop, ForearmWindup, Forearm, HeadbuttA, Headbutt, Superkick, Enzuigiri, KneeStrike, Spear, Lariat, Shoulder,
            SuplexHook, SuplexHooked, SuplexLift, SuplexedUp, SuplexFall, GermanHold, HeldFront, GermanLift, Bridge,
            PbHook, PbBent, PbLift, OnShoulders, PbSlam, PdHold, Inverted, PdSit, DdtFall, Spiked, Spinebuster,
            Headlock, HeadlockB, Wristlock, Wristlocked, ArmDrag, HipToss, Superplex,
            Armbar, ArmbarB, Armbarred, ArmbarredB, Crab, CrabB, Crabbed, CrabbedB, Sleeper, Choked, ChokedB, Crossface, CrossfaceB, ProneHeld,
            HurtGut, HurtHead, HurtBack, Point, Flex, HandsUp,
            ChairWindup, ChairSwing, Wrecked,
            Leapfrog, ToeHold, Snapmare, Headscissors, Stomp, BigBoot,
            SplashLeap, SplashHit, SplashLand,
            AmbushRunA, AmbushRunB, AmbushRaise, AmbushStrike, HurtArm, HurtArmB, HurtLeg, HurtLegB, HurtBackHold, HurtBackHoldB,
            LimpA, LimpB, LimpC, LimpD,
            HurtNeck, HurtNeckB, AmbushDown, AmbushDownB, LegHold, LegHoldB, LegHeld, LegHeldB, LegKick, LowDropkick, ChopBlock,
            ArmWalkCycle[0], ArmWalkCycle[1], ArmWalkCycle[2], ArmWalkCycle[3], BackWalkCycle[0], BackWalkCycle[1], BackWalkCycle[2], BackWalkCycle[3],
            Armbar + ReachSuffix, Armbar + FadeSuffix, Armbar + TapSuffix, Armbar + TapBSuffix,
            Armbarred + ReachSuffix, Armbarred + FadeSuffix, Armbarred + TapSuffix, Armbarred + TapBSuffix,
            Crab + ReachSuffix, Crab + FadeSuffix, Crab + TapSuffix, Crab + TapBSuffix,
            Crabbed + ReachSuffix, Crabbed + FadeSuffix, Crabbed + TapSuffix, Crabbed + TapBSuffix,
            Sleeper + ReachSuffix, Sleeper + FadeSuffix, Sleeper + TapSuffix, Sleeper + TapBSuffix,
            Choked + ReachSuffix, Choked + FadeSuffix, Choked + TapSuffix, Choked + TapBSuffix,
            Crossface + ReachSuffix, Crossface + FadeSuffix, Crossface + TapSuffix, Crossface + TapBSuffix,
            ProneHeld + ReachSuffix, ProneHeld + FadeSuffix, ProneHeld + TapSuffix, ProneHeld + TapBSuffix,
        };

        /// <summary>Run cycle frame after <paramref name="framesRun"/> running frames (contact, flight, contact, flight).</summary>
        public static string RunFrame(long framesRun) =>
            RunCycle[(int)((Math.Max(0, framesRun) / Math.Max(1, Balance.PixelRunStepFrames)) % RunCycle.Length)];

        /// <summary>Path sprite token: the run cycle (like <see cref="PixelPath.Walk"/> for the walk cycle).</summary>
        public const string RunToken = "run";

        internal static void AddAll(Dictionary<string, PixelSkeleton> d)
        {
            PixelSkeleton Add(string n, PixelView view, bool hurt, params int[] v)
            {
                var s = PixelSkeleton.FromInts(n, hurt, v);
                s.View = view;
                d[n] = s;
                return s;
            }
            const PixelView S = PixelView.Side, F = PixelView.Front, B = PixelView.Back;
            void Both(string n, bool hurt, params int[] v)
            {
                Add(n + PixelDirections.DownSuffix, F, hurt, v);
                Add(n + PixelDirections.UpSuffix, B, hurt, v);
            }

            // ================================================================ facing views
            //            head     neck     pelvis   shB      elB      haB      shF      elF      haF      hipB     knB      anB      hipF     knF      anF
            Both(PoseNames.Idle, false, 0, 38, 0, 33, 0, 19, -5, 31, -8, 25, -7, 21, 5, 31, 8, 25, 7, 21, -3, 19, -4, 10, -4, 2, 3, 19, 4, 10, 4, 2);
            d[PixelPoseMap.IdleB + PixelDirections.DownSuffix] = d[PoseNames.Idle + PixelDirections.DownSuffix].ShiftUpper(PixelPoseMap.IdleB + PixelDirections.DownSuffix, 0, -1);
            d[PixelPoseMap.IdleB + PixelDirections.UpSuffix] = d[PoseNames.Idle + PixelDirections.UpSuffix].ShiftUpper(PixelPoseMap.IdleB + PixelDirections.UpSuffix, 0, -1);
            Both(PoseNames.Ready, false, 0, 37, 0, 32, 0, 18, -5, 30, -9, 26, -6, 29, 5, 30, 9, 26, 6, 29, -3, 18, -5, 10, -5, 2, 3, 18, 5, 10, 5, 2);
            // Walk toward / away from the camera: the stepping foot lands lower (nearer), the trailing foot lifts; arms swing.
            Both(PixelPoseMap.WalkA, false, 0, 38, 0, 33, 0, 19, -5, 31, -8, 25, -6, 20, 5, 31, 8, 26, 7, 23, -3, 19, -3, 10, -3, 2, 3, 19, 3, 12, 3, 5);
            Both(PixelPoseMap.WalkB, false, 0, 39, 0, 34, 0, 20, -5, 32, -8, 26, -7, 22, 5, 32, 8, 26, 7, 22, -3, 20, -3, 11, -3, 2, 3, 20, 3, 13, 3, 7);
            Both(PixelPoseMap.WalkC, false, 0, 38, 0, 33, 0, 19, -5, 31, -8, 26, -7, 23, 5, 31, 8, 25, 6, 20, -3, 19, -3, 12, -3, 5, 3, 19, 3, 10, 3, 2);
            Both(PixelPoseMap.WalkD, false, 0, 39, 0, 34, 0, 20, -5, 32, -8, 26, -7, 22, 5, 32, 8, 26, 7, 22, -3, 20, -3, 13, -3, 7, 3, 20, 3, 11, 3, 2);
            Both(RunA, false, 0, 38, 0, 33, 0, 19, -5, 31, -9, 27, -6, 31, 5, 31, 8, 25, 7, 21, -3, 19, -3, 10, -3, 2, 3, 19, 4, 14, 4, 9);
            Both(RunB, false, 0, 40, 0, 35, 0, 21, -5, 33, -9, 29, -8, 25, 5, 33, 9, 29, 8, 25, -3, 21, -3, 13, -3, 7, 3, 21, 3, 13, 3, 6);
            Both(RunC, false, 0, 38, 0, 33, 0, 19, -5, 31, -8, 25, -7, 21, 5, 31, 9, 27, 6, 31, -3, 19, -4, 14, -4, 9, 3, 19, 3, 10, 3, 2);
            Both(RunD, false, 0, 40, 0, 35, 0, 21, -5, 33, -9, 29, -8, 25, 5, 33, 9, 29, 8, 25, -3, 21, -3, 13, -3, 6, 3, 21, 3, 13, 3, 7);
            Both(PoseNames.Strike, false, 0, 37, 0, 32, 0, 19, -5, 30, -9, 27, -7, 31, 5, 30, 5, 26, 2, 26, -3, 19, -5, 10, -6, 2, 3, 19, 4, 10, 4, 2);
            Both(PoseNames.HitReact, true, 1, 39, 0, 34, 0, 19, -5, 32, -10, 31, -13, 34, 5, 32, 10, 31, 13, 34, -3, 19, -4, 10, -5, 2, 3, 19, 4, 10, 5, 2);
            Both(PoseNames.Stagger, true, 1, 35, 0, 31, 0, 18, -5, 29, -7, 23, -7, 18, 5, 29, 7, 23, 7, 18, -3, 18, -5, 10, -4, 2, 3, 18, 3, 10, 5, 2);
            Both(PixelPoseMap.Hop, false, 0, 39, 0, 34, 0, 20, -5, 32, -9, 35, -10, 39, 5, 32, 9, 35, 10, 39, -3, 20, -5, 13, -4, 6, 3, 20, 5, 13, 4, 6);
            // Stepping through the ropes toward / away from the camera: bent at the waist, a knee lifted over the middle rope.
            Both(RopeStep, false, 0, 31, 0, 27, 0, 20, -6, 27, -9, 24, -11, 22, 6, 27, 9, 24, 11, 22, -3, 20, -3, 11, -3, 2, 3, 20, 8, 21, 8, 13);

            // ================================================================ run (side)
            Add(RunA, S, false, 5, 37, 4, 32, 0, 19, 1, 30, 5, 26, 8, 29, 3, 30, -1, 25, -4, 27, -1, 19, -6, 13, -11, 10, 1, 19, 6, 12, 8, 3);
            Add(RunB, S, false, 5, 39, 4, 34, 0, 21, 1, 32, 3, 27, 6, 29, 3, 32, 1, 27, -2, 28, -1, 21, -1, 13, -5, 7, 1, 21, 6, 16, 3, 10);
            Add(RunC, S, false, 5, 37, 4, 32, 0, 19, 1, 30, -3, 25, -5, 28, 3, 30, 7, 26, 10, 29, -1, 19, 4, 12, 7, 3, 1, 19, -4, 13, -10, 10);
            Add(RunD, S, false, 5, 39, 4, 34, 0, 21, 1, 32, -1, 27, -3, 29, 3, 32, 5, 27, 8, 29, -1, 21, 4, 16, 1, 10, 1, 21, -1, 13, -5, 7);
            d[RunB].HairTrail = new Pt(-2, 0); d[RunD].HairTrail = new Pt(-2, 0);

            // ================================================================ exits, entries, get-up variety
            Add(Prone, S, true, -16, 5, -12, 5, 2, 4, -10, 6, -13, 2, -17, 2, -10, 4, -14, 2, -18, 3, 2, 5, 9, 5, 16, 5, 3, 3, 10, 3, 17, 3).FaceDown = true;
            d[Prone].ToesDown = true;
            Add(Roll, S, true, -15, 8, -11, 8, 2, 8, -9, 10, -6, 13, -2, 12, -9, 7, -5, 5, -1, 9, 2, 9, 8, 12, 14, 9, 2, 7, 8, 8, 14, 5);
            Add(Seated, S, true, -3, 22, -3, 17, -3, 4, -3, 15, -6, 10, -9, 5, -2, 15, -5, 9, -8, 4, -3, 4, 4, 6, 11, 3, -2, 3, 5, 5, 12, 2);
            Add(Kneel, S, true, 3, 31, 2, 26, -2, 13, 0, 24, -1, 18, 1, 14, 2, 24, 6, 19, 7, 15, -3, 13, -4, 3, -11, 2, 0, 13, 6, 12, 6, 2);
            Add(AllFours, S, true, 10, 15, 7, 14, -5, 12, 5, 14, 6, 8, 7, 2, 6, 13, 8, 8, 9, 2, -5, 12, -4, 3, -12, 2, -4, 11, -2, 2, -10, 2);
            Add(RopeStep, S, false, 7, 31, 5, 27, -1, 20, 2, 27, 6, 23, 9, 21, 3, 27, 7, 24, 10, 22, -2, 20, -2, 11, -3, 2, 0, 20, 7, 24, 11, 18);
            Add(RopeClimb, B, false, 0, 38, 0, 33, 0, 19, -5, 31, -8, 36, -8, 41, 5, 31, 8, 35, 8, 40, -3, 19, -3, 10, -3, 2, 3, 19, 5, 24, 5, 17);
            Add(RopeClimbB, B, false, 0, 39, 0, 34, 0, 20, -5, 32, -8, 37, -8, 42, 5, 32, 8, 36, 8, 41, -3, 20, -5, 25, -5, 18, 3, 20, 3, 11, 3, 3);

            // ================================================================ Irish whip, corner
            Add(WhipGrab, S, false, -1, 38, -1, 33, -1, 19, -1, 31, 4, 28, 9, 27, 1, 31, 7, 27, 13, 26, -3, 19, -6, 10, -9, 2, 1, 19, 4, 10, 6, 2);
            Add(WhipHeld, S, false, -3, 37, -2, 32, 0, 19, -2, 30, -6, 26, -7, 22, 0, 30, 6, 28, 11, 27, -2, 19, -4, 10, -6, 2, 2, 19, 3, 10, 4, 2);
            Add(WhipThrow, S, false, 3, 37, 2, 32, 0, 19, 0, 30, -4, 27, -6, 24, 3, 31, 10, 31, 16, 30, -2, 19, -6, 10, -9, 2, 2, 19, 6, 10, 8, 2);
            Add(WhipSent, S, true, 5, 37, 4, 32, 0, 19, 1, 30, -4, 29, -9, 28, 3, 30, 6, 25, 9, 28, -1, 19, -5, 12, -10, 8, 1, 19, 6, 12, 7, 2);
            Add(Rebound, S, false, -5, 37, -4, 32, -1, 19, -3, 30, -8, 31, -11, 30, -2, 30, -7, 33, -10, 32, -2, 19, -1, 10, 2, 2, 0, 19, 3, 10, 5, 2);
            Add(BbdDuck, S, false, 9, 19, 6, 21, -3, 19, 3, 22, 5, 16, 7, 11, 4, 21, 7, 15, 9, 10, -3, 19, -4, 10, -6, 2, -1, 18, 2, 10, 3, 2);
            Add(BbdRise, S, false, -1, 38, -1, 33, 0, 19, -2, 31, -4, 36, -5, 41, 1, 31, 2, 36, 2, 41, -3, 19, -4, 10, -5, 2, 2, 19, 3, 10, 4, 2);
            Add(CornerHit, F, true, 0, 39, 0, 34, 0, 19, -5, 31, -10, 34, -14, 36, 5, 31, 10, 34, 14, 36, -3, 19, -4, 10, -5, 2, 3, 19, 4, 10, 5, 2);
            Add(CornerSlump, F, true, 1, 22, 0, 18, 0, 6, -5, 16, -9, 13, -12, 13, 5, 16, 9, 13, 12, 13, -3, 6, -6, 8, -7, 2, 3, 6, 6, 8, 7, 2);
            Add(Avalanche, B, false, 0, 39, 0, 34, 0, 21, -5, 32, -10, 35, -14, 37, 5, 32, 10, 35, 14, 37, -3, 21, -4, 12, -5, 5, 3, 21, 4, 13, 4, 6);

            // ================================================================ top rope
            Add(Perch, S, false, 2, 32, 1, 27, -2, 15, -1, 25, -6, 28, -11, 30, 1, 25, 6, 28, 11, 29, -3, 15, 2, 9, -2, 2, -1, 15, 4, 8, 1, 2);
            Add(PerchB, S, false, 4, 31, 2, 27, -2, 15, 0, 25, -5, 30, -9, 34, 2, 25, 8, 25, 12, 22, -3, 15, 2, 9, -2, 2, -1, 15, 4, 8, 1, 2);
            Add(PerchSeated, S, true, -2, 24, -2, 19, -2, 6, -2, 17, -5, 12, -7, 7, -1, 17, -4, 11, -6, 6, -2, 6, 5, 6, 6, -2, -1, 5, 6, 5, 7, -3);
            Add(ElbowDrop, S, false, 14, 12, 10, 12, -4, 12, 8, 13, 13, 16, 15, 20, 8, 11, 8, 5, 3, 7, -4, 13, -11, 14, -17, 14, -4, 11, -11, 11, -17, 10);
            Add(Splash, S, false, 15, 12, 11, 12, -3, 12, 9, 13, 12, 18, 15, 21, 9, 11, 12, 6, 15, 4, -3, 13, -9, 17, -15, 19, -3, 11, -9, 7, -15, 5).FaceDown = true;
            Add(Crossbody, S, false, 14, 15, 10, 15, -4, 14, 8, 16, 13, 18, 18, 18, 8, 14, 13, 12, 18, 12, -4, 15, -11, 17, -17, 16, -4, 13, -10, 11, -16, 9);
            Add(MoonsaultA, S, false, -10, 30, -7, 28, 2, 20, -5, 27, -10, 32, -14, 34, -5, 26, -10, 30, -14, 32, 2, 20, 8, 24, 12, 30, 3, 19, 9, 22, 13, 28);
            Add(MoonsaultB, S, false, -13, 16, -9, 17, 4, 20, -7, 18, -12, 23, -16, 25, -7, 16, -12, 20, -16, 22, 4, 21, 11, 24, 17, 22, 5, 19, 11, 21, 17, 19);
            Add(MoonsaultLand, S, false, -15, 12, -11, 12, 3, 12, -9, 13, -12, 18, -15, 21, -9, 11, -12, 6, -15, 4, 3, 13, 9, 17, 15, 19, 3, 11, 9, 7, 15, 5).FaceDown = true;
            Add(LegDrop, S, false, -6, 30, -5, 25, -1, 14, -4, 23, -9, 26, -13, 28, -3, 23, -8, 25, -12, 27, -1, 14, 6, 11, 12, 9, 0, 14, 8, 15, 15, 15);

            // ================================================================ strikes
            Add(ChopRaise, S, false, 1, 38, 0, 33, -1, 19, -2, 31, 2, 27, 6, 28, 2, 31, -2, 37, -5, 41, -3, 19, -5, 10, -6, 2, 1, 19, 3, 10, 4, 2);
            Add(Chop, S, false, 4, 37, 3, 32, 0, 19, -1, 30, -4, 25, -6, 22, 3, 30, 9, 29, 14, 26, -2, 19, -5, 10, -8, 2, 2, 19, 6, 10, 8, 2);
            Add(ForearmWindup, S, false, -1, 38, -1, 33, -1, 19, -2, 31, 1, 26, 4, 25, 1, 31, -4, 33, -1, 38, -3, 19, -6, 10, -8, 2, 1, 19, 3, 10, 4, 2);
            Add(Forearm, S, false, 5, 37, 4, 32, 0, 19, 0, 30, -3, 25, -2, 21, 4, 31, 10, 30, 11, 36, -2, 19, -6, 10, -9, 2, 2, 19, 6, 10, 8, 2);
            Add(HeadbuttA, S, false, -2, 38, -1, 33, -1, 19, 0, 31, 6, 32, 11, 35, 2, 31, 8, 32, 12, 35, -3, 19, -5, 10, -7, 2, 1, 19, 3, 10, 4, 2);
            Add(Headbutt, S, false, 8, 35, 5, 31, 0, 19, 2, 29, 7, 31, 11, 34, 4, 29, 9, 31, 12, 34, -2, 19, -5, 10, -8, 2, 2, 19, 6, 10, 8, 2);
            Add(Superkick, S, false, -6, 36, -4, 31, -1, 19, -3, 29, -7, 26, -9, 22, -2, 29, -6, 25, -6, 21, -2, 19, -2, 10, -3, 2, 1, 20, 9, 25, 17, 30);
            Add(Enzuigiri, S, false, -10, 24, -7, 25, 2, 22, -5, 27, -9, 30, -12, 28, -6, 24, -10, 20, -12, 17, 2, 23, 5, 30, 9, 37, 3, 21, 9, 22, 14, 26);
            Add(KneeStrike, S, false, 5, 40, 3, 35, 0, 23, 1, 33, -3, 30, -6, 33, 3, 33, -1, 29, -4, 31, -1, 23, -5, 15, -11, 12, 1, 23, 8, 29, 5, 20);
            Add(Spear, S, false, 14, 16, 10, 17, -3, 16, 8, 18, 13, 14, 17, 12, 9, 17, 14, 13, 18, 11, -3, 16, -8, 9, -14, 4, -2, 15, -5, 7, -8, 2);
            Add(Lariat, S, false, 5, 37, 3, 32, 0, 19, -1, 30, -6, 28, -10, 27, 3, 31, 10, 32, 16, 33, -2, 19, -6, 10, -9, 2, 2, 19, 6, 10, 8, 2);
            Add(Shoulder, S, false, 7, 34, 5, 30, -1, 18, 2, 29, 1, 24, 4, 22, 5, 29, 4, 24, 7, 23, -2, 18, -6, 10, -10, 2, 1, 18, 6, 10, 7, 2);

            // ================================================================ grapples
            Add(SuplexHook, S, false, 3, 37, 2, 32, -1, 19, 0, 31, 5, 28, 10, 24, 2, 31, 7, 30, 10, 27, -3, 19, -6, 10, -8, 2, 1, 19, 4, 10, 5, 2);
            Add(SuplexHooked, S, true, 7, 27, 4, 27, -2, 19, 2, 28, 7, 32, 10, 35, 3, 27, 6, 22, 8, 18, -3, 19, -4, 10, -6, 2, -1, 19, 1, 10, 1, 2);
            Add(SuplexLift, S, false, -1, 38, -1, 33, 0, 19, -1, 31, 1, 36, 2, 41, 0, 31, 3, 36, 4, 41, -3, 19, -4, 10, -5, 2, 2, 19, 3, 10, 4, 2);
            Add(SuplexedUp, S, true, 1, 4, 1, 9, 0, 23, 0, 11, -3, 15, -4, 19, 2, 11, 4, 15, 5, 18, -1, 23, -1, 32, -2, 40, 1, 23, 2, 32, 3, 40);
            Add(SuplexFall, S, false, -11, 16, -8, 18, -1, 9, -7, 18, -12, 20, -16, 18, -6, 17, -11, 19, -15, 16, -2, 9, 4, 9, 7, 2, 0, 9, 6, 10, 9, 2); // falling back, arms still hooked behind his head
            Add(GermanHold, S, false, 4, 37, 3, 32, 0, 19, 1, 31, 6, 26, 10, 24, 3, 31, 8, 25, 11, 23, -3, 19, -6, 10, -8, 2, 1, 19, 4, 10, 5, 2);
            Add(HeldFront, S, true, 4, 36, 3, 31, 0, 19, 1, 29, 4, 24, 6, 20, 3, 29, 6, 24, 8, 20, -2, 19, -4, 10, -5, 2, 2, 19, 3, 10, 4, 2);
            Add(GermanLift, S, false, -8, 33, -6, 29, 1, 18, -5, 28, -6, 34, -6, 39, -4, 28, -4, 34, -4, 39, 0, 18, 3, 10, 2, 2, 2, 18, 6, 10, 6, 2);
            Add(Bridge, S, false, -14, 4, -12, 7, 0, 14, -11, 9, -8, 13, -4, 16, -10, 8, -7, 12, -3, 15, 0, 14, 6, 10, 8, 2, 1, 14, 7, 11, 9, 2);
            Add(PbHook, S, false, 8, 30, 5, 28, -2, 19, 3, 28, 8, 24, 11, 21, 4, 27, 9, 22, 12, 19, -3, 19, -6, 10, -8, 2, -1, 19, 3, 10, 4, 2);
            Add(PbBent, S, true, 8, 14, 6, 17, -3, 20, 4, 18, 5, 12, 6, 7, 5, 17, 6, 11, 7, 6, -3, 20, -4, 11, -5, 2, -2, 19, 0, 10, 0, 2);
            Add(PbLift, S, false, 1, 38, 1, 33, 0, 19, -1, 31, 1, 36, 3, 38, 1, 31, 4, 36, 5, 38, -3, 19, -5, 10, -6, 2, 2, 19, 4, 10, 5, 2);
            Add(OnShoulders, S, true, 1, 22, 1, 17, 0, 5, 0, 15, 3, 11, 5, 8, 1, 15, 4, 10, 6, 8, 0, 5, 6, 5, 7, -3, 1, 5, 7, 4, 8, -3);
            Add(PbSlam, S, false, 8, 26, 5, 24, -2, 13, 3, 23, 7, 17, 10, 12, 4, 22, 8, 16, 11, 11, -3, 13, -9, 9, -11, 2, -1, 13, 5, 9, 5, 2);
            Add(PdHold, S, false, 1, 38, 0, 33, -1, 19, 0, 31, 4, 28, 6, 24, 1, 31, 5, 27, 7, 23, -3, 19, -5, 10, -6, 2, 1, 19, 4, 10, 5, 2);
            Add(Inverted, S, true, 0, 4, 0, 9, 0, 23, -1, 11, -3, 7, -4, 3, 1, 11, 3, 7, 4, 3, -1, 23, -1, 32, -2, 40, 1, 23, 2, 32, 3, 40);
            Add(PdSit, S, false, -2, 22, -2, 17, -3, 4, -2, 15, 2, 13, 5, 11, -1, 15, 3, 12, 6, 10, -3, 4, 4, 7, 11, 3, -2, 3, 5, 6, 12, 2);
            Add(DdtFall, S, false, -12, 10, -9, 11, 0, 6, -7, 11, -2, 14, 3, 14, -7, 10, -2, 12, 3, 12, 0, 6, 6, 8, 11, 4, 1, 5, 7, 6, 12, 2);
            Add(Spiked, S, true, 2, 3, 1, 7, -6, 18, 0, 8, 4, 5, 5, 2, 1, 7, 5, 4, 6, 2, -6, 18, -10, 25, -15, 30, -5, 17, -9, 24, -14, 28);
            Add(Spinebuster, S, false, 10, 26, 7, 24, -2, 13, 5, 23, 9, 17, 12, 12, 6, 22, 10, 16, 13, 11, -3, 13, -6, 4, -13, 2, 0, 13, 6, 11, 6, 2);
            Add(Headlock, S, false, 2, 38, 1, 33, -1, 19, -1, 31, 3, 27, 6, 25, 1, 31, 5, 26, 7, 24, -3, 19, -6, 10, -8, 2, 1, 19, 4, 10, 5, 2);
            Add(HeadlockB, S, false, 1, 37, 0, 32, -1, 18, -2, 30, 2, 25, 5, 24, 0, 30, 4, 24, 6, 23, -3, 18, -7, 10, -9, 2, 1, 18, 4, 9, 6, 2);
            Add(Wristlock, S, false, 1, 38, 0, 33, -1, 19, 0, 31, 5, 27, 10, 25, 2, 31, 7, 26, 11, 26, -3, 19, -5, 10, -7, 2, 1, 19, 3, 10, 4, 2);
            Add(Wristlocked, S, true, -5, 32, -3, 28, 0, 18, -1, 28, -4, 22, -3, 18, 0, 28, 5, 27, 9, 27, -2, 18, -5, 10, -6, 2, 2, 18, 3, 10, 4, 2);
            Add(ArmDrag, S, false, 3, 27, 2, 22, -2, 11, 0, 20, 5, 22, 9, 25, 2, 20, 6, 23, 9, 27, -3, 11, -5, 3, -12, 2, 0, 11, 6, 10, 6, 2);
            Add(HipToss, S, false, 3, 36, 2, 31, 0, 18, 1, 29, 5, 31, 8, 33, 3, 29, 7, 27, 9, 24, -3, 18, -6, 10, -8, 2, 2, 18, 5, 10, 6, 2);
            Add(Superplex, S, false, -3, 37, -2, 32, 0, 18, -2, 30, -1, 36, 0, 41, -1, 30, 1, 36, 2, 41, -2, 18, 2, 10, -1, 2, 1, 18, 5, 9, 3, 2);

            // ================================================================ submissions
            Add(Armbar, S, false, -9, 21, -7, 17, -1, 4, -7, 16, -5, 11, 0, 13, -5, 15, -2, 10, 1, 12, -1, 5, 6, 12, 13, 8, 0, 3, 8, 8, 15, 3);
            Add(ArmbarB, S, false, -13, 17, -10, 14, -1, 4, -10, 13, -8, 9, -2, 12, -8, 12, -5, 8, -1, 11, -1, 5, 6, 13, 13, 9, 0, 3, 9, 9, 16, 3);
            Add(Armbarred, S, true, -16, 5, -12, 5, 2, 4, -10, 6, -14, 9, -19, 11, -10, 4, -6, 2, -2, 2, 2, 5, 8, 9, 13, 3, 3, 3, 10, 3, 17, 2);
            Add(ArmbarredB, S, true, -16, 5, -12, 5, 2, 4, -10, 6, -15, 8, -21, 10, -10, 4, -15, 2, -20, 3, 2, 5, 8, 8, 13, 4, 3, 3, 10, 4, 16, 2);
            Add(Crab, S, false, -8, 31, -7, 26, -3, 15, -6, 24, -3, 19, 2, 22, -5, 24, -1, 19, 3, 23, -4, 15, 3, 11, -3, 2, -2, 15, 6, 12, 5, 2);
            Add(CrabB, S, false, -10, 29, -9, 24, -4, 14, -8, 22, -5, 18, 1, 22, -7, 22, -3, 18, 2, 23, -5, 14, 2, 10, -3, 2, -3, 14, 5, 11, 5, 2);
            Add(Crabbed, S, true, -16, 5, -12, 5, 0, 12, -10, 6, -13, 2, -17, 2, -10, 4, -14, 2, -18, 3, 0, 13, 8, 21, 1, 26, 1, 12, 10, 20, 3, 25).FaceDown = true;
            Add(CrabbedB, S, true, -16, 6, -12, 6, 0, 13, -10, 7, -15, 6, -20, 5, -10, 5, -14, 2, -18, 3, 0, 14, 8, 22, 1, 27, 1, 13, 10, 21, 3, 26).FaceDown = true;
            Add(Sleeper, S, false, 0, 27, 0, 22, -3, 10, -1, 20, 4, 17, 8, 19, 0, 20, 5, 19, 8, 21, -3, 10, -1, 2, -9, 2, -2, 10, 3, 2, -6, 2);
            Add(Choked, S, true, -3, 22, -3, 17, -3, 4, -3, 15, 1, 15, 1, 19, -2, 15, 2, 14, 2, 18, -3, 4, 4, 6, 11, 3, -2, 3, 5, 5, 12, 2);
            Add(ChokedB, S, true, -2, 21, -3, 16, -3, 4, -3, 14, 0, 12, 3, 16, -2, 14, 3, 15, 8, 13, -3, 4, 4, 7, 11, 4, -2, 3, 5, 5, 12, 2);
            Add(Crossface, S, false, 6, 12, 3, 12, -9, 10, 2, 13, 7, 10, 11, 8, 3, 11, 8, 8, 12, 7, -9, 10, -15, 7, -20, 3, -8, 9, -14, 5, -19, 2).FaceDown = true;
            Add(CrossfaceB, S, false, 5, 13, 2, 12, -9, 10, 1, 13, 6, 11, 10, 10, 2, 11, 7, 9, 11, 9, -9, 10, -15, 7, -20, 3, -8, 9, -14, 5, -19, 2).FaceDown = true;
            Add(ProneHeld, S, true, -16, 7, -12, 6, 2, 4, -10, 6, -13, 2, -17, 2, -10, 4, -14, 2, -18, 3, 2, 5, 9, 5, 16, 5, 3, 3, 10, 3, 17, 3).FaceDown = true;
            d[Crabbed].ToesDown = d[CrabbedB].ToesDown = d[ProneHeld].ToesDown = true;

            // The attacker's side of the struggle: he leans into it as the man reaches, then holds through the tap.
            void Alias(string name, string of) { var s = d[of].Scaled(1f); s.Name = name; d[name] = s; }
            foreach (var h in new[] { (Armbar, ArmbarB), (Crab, CrabB), (Sleeper, Sleeper), (Crossface, CrossfaceB) })
            {
                Alias(h.Item1 + ReachSuffix, h.Item2); Alias(h.Item1 + FadeSuffix, h.Item1);
                Alias(h.Item1 + TapSuffix, h.Item1); Alias(h.Item1 + TapBSuffix, h.Item2);
            }

            // The man in the hold: an arm stretched out for the ropes (head up), going limp (head and arm on the mat),
            // and the free hand slapping (tap up, tap down).
            Add(Armbarred + ReachSuffix, S, true, -17, 7, -13, 6, 2, 4, -10, 6, -14, 9, -19, 11, -11, 5, -17, 6, -23, 6, 2, 5, 9, 10, 14, 3, 3, 3, 10, 3, 17, 2);
            Add(Armbarred + FadeSuffix, S, true, -16, 3, -12, 4, 2, 4, -10, 5, -14, 9, -19, 11, -10, 3, -14, 1, -18, 1, 2, 5, 8, 7, 14, 3, 3, 3, 10, 3, 17, 2);
            Add(Armbarred + TapSuffix, S, true, -16, 5, -12, 5, 2, 4, -10, 6, -14, 9, -19, 11, -10, 4, -7, 9, -3, 13, 2, 5, 8, 9, 13, 3, 3, 3, 10, 3, 17, 2);
            Add(Armbarred + TapBSuffix, S, true, -16, 5, -12, 5, 2, 4, -10, 6, -14, 9, -19, 11, -10, 4, -6, 3, -2, 1, 2, 5, 8, 9, 13, 3, 3, 3, 10, 3, 17, 2);
            Add(Crabbed + ReachSuffix, S, true, -17, 9, -13, 7, 0, 12, -10, 7, -13, 2, -17, 2, -11, 6, -18, 5, -25, 5, 0, 13, 8, 21, 1, 26, 1, 12, 10, 20, 3, 25).FaceDown = true;
            Add(Crabbed + FadeSuffix, S, true, -16, 2, -12, 3, 0, 10, -10, 4, -13, 1, -17, 1, -10, 2, -14, 1, -18, 1, 0, 11, 8, 19, 1, 24, 1, 10, 10, 18, 3, 23).FaceDown = true;
            Add(Crabbed + TapSuffix, S, true, -16, 6, -12, 6, 0, 12, -10, 7, -13, 2, -17, 2, -10, 5, -13, 10, -17, 13, 0, 13, 8, 21, 1, 26, 1, 12, 10, 20, 3, 25).FaceDown = true;
            Add(Crabbed + TapBSuffix, S, true, -16, 6, -12, 6, 0, 13, -10, 7, -13, 2, -17, 2, -10, 5, -14, 3, -18, 1, 0, 14, 8, 22, 1, 27, 1, 13, 10, 21, 3, 26).FaceDown = true;
            Add(Choked + ReachSuffix, S, true, -1, 22, -2, 17, -3, 4, -3, 15, 1, 15, 1, 19, -1, 15, 5, 16, 12, 17, -3, 4, 4, 6, 11, 3, -2, 3, 5, 5, 12, 2);
            Add(Choked + FadeSuffix, S, true, 1, 18, -2, 15, -3, 4, -3, 13, -1, 8, 1, 3, -2, 13, 2, 8, 5, 3, -3, 4, 4, 6, 11, 3, -2, 3, 5, 5, 12, 2);
            Add(Choked + TapSuffix, S, true, -3, 22, -3, 17, -3, 4, -3, 15, 1, 15, 1, 19, -2, 14, 3, 11, 8, 13, -3, 4, 4, 6, 11, 3, -2, 3, 5, 5, 12, 2);
            Add(Choked + TapBSuffix, S, true, -3, 22, -3, 17, -3, 4, -3, 15, 1, 15, 1, 19, -2, 14, 3, 9, 8, 5, -3, 4, 4, 6, 11, 3, -2, 3, 5, 5, 12, 2);
            Add(ProneHeld + ReachSuffix, S, true, -17, 9, -13, 7, 2, 4, -10, 7, -13, 2, -17, 2, -11, 6, -18, 5, -25, 5, 2, 5, 9, 5, 16, 5, 3, 3, 10, 3, 17, 3).FaceDown = true;
            Add(ProneHeld + FadeSuffix, S, true, -16, 3, -12, 3, 2, 4, -10, 4, -13, 1, -17, 1, -10, 2, -14, 1, -18, 1, 2, 5, 9, 5, 16, 5, 3, 3, 10, 3, 17, 3).FaceDown = true;
            Add(ProneHeld + TapSuffix, S, true, -16, 7, -12, 6, 2, 4, -10, 6, -13, 2, -17, 2, -10, 5, -13, 10, -17, 13, 2, 5, 9, 5, 16, 5, 3, 3, 10, 3, 17, 3).FaceDown = true;
            Add(ProneHeld + TapBSuffix, S, true, -16, 7, -12, 6, 2, 4, -10, 6, -13, 2, -17, 2, -10, 5, -14, 3, -18, 1, 2, 5, 9, 5, 16, 5, 3, 3, 10, 3, 17, 3).FaceDown = true;
            foreach (var x in HoldSuffixes) d[Crabbed + x].ToesDown = d[ProneHeld + x].ToesDown = true;

            // ================================================================ corner splash (side on, facing the buckle)
            Add(SplashLeap, S, false, 3, 42, 2, 37, -1, 24, 1, 35, -2, 40, 1, 45, 2, 35, 6, 40, 10, 44, -2, 24, -6, 17, -12, 19, 0, 24, 7, 20, 3, 11);
            Add(SplashHit, S, false, 8, 40, 6, 36, 1, 22, 4, 34, 9, 39, 14, 41, 5, 33, 11, 31, 16, 34, 0, 22, -4, 14, -10, 10, 2, 22, 7, 15, 3, 7);
            Add(SplashLand, S, false, 2, 33, 2, 28, -2, 15, 0, 26, -4, 22, -5, 18, 2, 26, 7, 22, 11, 25, -4, 15, -7, 8, -10, 2, 0, 15, 7, 9, 8, 2);

            // ================================================================ hardcore
            Add(ChairWindup, S, false, -1, 38, -2, 33, -1, 19, -3, 31, -4, 37, -6, 41, -1, 31, 1, 37, -4, 41, -3, 19, -6, 10, -8, 2, 1, 19, 5, 10, 7, 2);
            Add(ChairSwing, S, false, 7, 34, 5, 30, 0, 18, 4, 28, 10, 28, 15, 27, 6, 28, 11, 29, 16, 28, -2, 18, -7, 10, -12, 2, 2, 18, 9, 11, 11, 2);
            Add(Wrecked, S, true, -13, 13, -10, 10, 0, 3, -9, 9, -13, 6, -17, 9, -7, 9, -3, 12, 1, 15, 0, 3, 8, 11, 14, 14, 1, 3, 10, 8, 17, 10);

            // ================================================================ match stories
            //              head    neck    pelvis  shB     elB     haB     shF     elF     haF     hipB    knB     anB     hipF    knF     anF
            // Charging in with the hands clasped high, then planted and arched back, then clubbing down across the back.
            Add(AmbushRunA, S, false, 8, 35, 6, 31, 0, 18, 3, 29, 2, 36, 5, 40, 6, 29, 9, 35, 7, 41, -1, 18, -6, 12, -11, 9, 1, 18, 6, 11, 8, 2);
            Add(AmbushRunB, S, false, 8, 37, 6, 33, 0, 20, 3, 31, 2, 38, 5, 42, 6, 31, 9, 37, 7, 43, -1, 20, 4, 13, 7, 3, 1, 20, -4, 14, -10, 11);
            Add(AmbushRaise, S, false, 0, 37, -1, 33, 0, 19, -2, 31, -5, 39, -7, 44, 1, 31, 3, 40, -4, 45, -2, 19, -6, 10, -9, 2, 2, 19, 7, 11, 9, 2);
            Add(AmbushStrike, S, false, 11, 29, 8, 27, -1, 17, 5, 26, 10, 21, 15, 17, 8, 25, 13, 22, 18, 18, -2, 17, -4, 9, -9, 2, 0, 17, 8, 11, 9, 2);
            d[AmbushStrike].HairTrail = new Pt(-2, 1);
            // The hurt arm hangs across the body with the other hand holding it.
            Add(HurtArm, S, true, 7, 32, 5, 28, -1, 18, 3, 27, 10, 22, 8, 20, 3, 25, 4, 18, 6, 11, -3, 18, -5, 10, -6, 2, 1, 18, 3, 10, 4, 2);
            // Weight off the bad leg, the foot barely touching, both hands at the knee.
            Add(HurtLeg, S, true, 6, 33, 4, 29, -3, 18, 2, 28, 2, 20, 6, 14, 5, 27, 9, 21, 8, 14, -4, 18, -4, 10, -4, 2, -1, 18, 6, 13, 4, 5);
            // Bent over, one hand reached round to the small of the back and the other braced on a knee.
            Add(HurtBackHold, S, true, 9, 31, 6, 29, -2, 18, 4, 27, 8, 20, 6, 13, 4, 28, -4, 27, -4, 20, -3, 18, -5, 10, -6, 2, 0, 18, 4, 10, 4, 2);
            // Limp: short step onto the bad (front) leg, drop onto it, long relieved step on the good one, drag the bad one up.
            Add(LimpA, S, true, 4, 36, 3, 31, 0, 18, 1, 29, -3, 23, -4, 18, 4, 29, 6, 22, 4, 16, -2, 18, -4, 10, -7, 2, 1, 18, 4, 10, 6, 2);
            Add(LimpB, S, true, 7, 33, 5, 29, 0, 17, 3, 27, 0, 21, 1, 16, 6, 26, 7, 20, 3, 14, -1, 17, 4, 11, 0, 5, 1, 17, 2, 9, 1, 2);
            Add(LimpC, S, true, 2, 39, 1, 34, 0, 20, -1, 32, 0, 25, 3, 20, 2, 32, 2, 25, 2, 19, -1, 20, 5, 12, 6, 2, 1, 20, -2, 11, -6, 4);
            Add(LimpD, S, true, 3, 37, 2, 32, 1, 19, 0, 30, 0, 23, 2, 18, 3, 30, 3, 23, 3, 17, 0, 19, 2, 10, 2, 2, 2, 19, -1, 11, -5, 2);
            Both(HurtArm, true, 1, 36, 0, 32, 0, 18, -5, 30, -7, 23, 1, 23, 5, 29, 7, 22, -1, 22, -3, 18, -4, 10, -4, 2, 3, 18, 4, 10, 4, 2);
            Both(HurtLeg, true, 1, 33, 1, 29, -1, 18, -4, 27, -6, 20, 1, 14, 6, 27, 9, 20, 4, 14, -4, 18, -4, 10, -4, 2, 2, 18, 5, 12, 3, 5);
            Both(HurtBackHold, true, 0, 33, 0, 29, 0, 18, -5, 28, -11, 24, -3, 19, 5, 28, 11, 24, 3, 19, -3, 18, -5, 10, -5, 2, 3, 18, 5, 10, 5, 2);
            Both(LimpA, true, 0, 37, 0, 32, 0, 18, -5, 30, -8, 24, -7, 19, 5, 30, 8, 23, 4, 15, -3, 18, -3, 10, -3, 2, 3, 18, 3, 11, 3, 3);
            Both(LimpB, true, 3, 34, 2, 29, 1, 17, -4, 27, -9, 23, -9, 18, 7, 27, 8, 20, 4, 13, -2, 17, -3, 10, -3, 5, 4, 17, 3, 9, 3, 2);
            Both(LimpC, true, -2, 39, -1, 34, -1, 20, -6, 32, -8, 26, -7, 21, 4, 32, 7, 26, 6, 21, -4, 20, -3, 11, -3, 2, 2, 20, 3, 12, 4, 5);
            Both(LimpD, true, 0, 37, 0, 32, 0, 18, -5, 30, -8, 24, -6, 19, 5, 30, 8, 23, 5, 15, -3, 18, -3, 10, -3, 2, 3, 18, 5, 11, 4, 3);
            // Head bowed, the elbow up and the hand clamped round the back of the neck.
            Add(HurtNeck, S, true, 4, 36, 2, 32, -1, 18, 0, 30, -2, 23, -1, 18, 2, 30, 8, 32, 0, 34, -3, 18, -5, 10, -7, 2, 1, 18, 3, 10, 4, 2);
            d[HurtNeckB] = d[HurtNeck].ShiftUpper(HurtNeckB, 0, -1);
            for (int i = 0; i < 4; i++)
            {
                d[ArmWalkCycle[i]] = d[HurtArm].OnLegsOf(ArmWalkCycle[i], d[PixelPoseMap.WalkCycle[i]]);
                d[BackWalkCycle[i]] = d[HurtBackHold].OnLegsOf(BackWalkCycle[i], d[PixelPoseMap.WalkCycle[i]]);
            }
            // On hands and knees after the attack, then pushing up off one foot.
            Add(AmbushDown, S, true, 13, 14, 9, 15, -4, 14, 6, 15, 7, 8, 8, 2, 7, 15, 10, 8, 11, 2, -4, 14, -5, 2, -14, 3, -4, 14, -2, 2, -11, 3);
            Add(AmbushDownB, S, true, 11, 21, 8, 20, -4, 14, 5, 19, 7, 11, 8, 2, 6, 19, 11, 12, 10, 3, -4, 14, -5, 2, -14, 3, -4, 14, 5, 11, 4, 2);
            // A leg hold: the man on his back with one leg hauled up, and in the second frame clutching the thigh.
            Add(LegHeld, S, true, -16, 5, -12, 5, 0, 4, -10, 6, -13, 2, -17, 2, -10, 4, -8, 9, -6, 13, 0, 4, 7, 9, 10, 2, 0, 5, 7, 12, 13, 14).FaceDown = false;
            Add(LegHeldB, S, true, -13, 12, -10, 9, 0, 4, -9, 9, -4, 6, 3, 8, -9, 9, -3, 10, 3, 10, 0, 4, 7, 9, 10, 2, 0, 5, 7, 12, 13, 14);
            // Kneeling at the feet with the ankle in both hands, then leaning back to twist it.
            // going for the knee: a flat kick, both feet from the side, a shoulder driven in low
            Add(LegKick, S, false, -5, 37, -4, 32, -1, 19, -5, 30, -9, 26, -10, 31, -2, 30, 2, 26, 1, 31, -2, 19, -2, 10, -3, 2, 1, 19, 8, 14, 16, 11);
            Add(LowDropkick, S, false, -15, 12, -11, 11, 2, 9, -9, 12, -12, 7, -14, 2, -9, 9, -8, 5, -11, 2, 1, 10, 9, 12, 16, 13, 2, 8, 9, 9, 17, 10);
            Add(ChopBlock, S, false, 11, 15, 8, 13, -5, 13, 7, 14, 11, 10, 15, 12, 7, 11, 12, 8, 16, 9, -6, 13, -12, 8, -18, 4, -4, 13, -1, 5, -8, 2);
            Add(LegHold, S, false, 0, 27, -1, 22, -3, 9, -2, 19, 2, 13, 7, 13, 0, 19, 4, 14, 7, 15, -3, 9, 2, 2, -8, 2, -3, 9, 5, 10, 5, 2);
            Add(LegHoldB, S, false, -6, 26, -5, 21, -4, 9, -6, 18, -1, 12, 5, 13, -4, 18, 1, 13, 6, 15, -4, 9, 2, 2, -8, 2, -4, 9, 5, 10, 5, 2);

            // The second frame of each hold is a breath down.
            foreach (var (from, to) in new[] { (HurtArm, HurtArmB), (HurtLeg, HurtLegB), (HurtBackHold, HurtBackHoldB) })
                foreach (var view in new[] { "", PixelDirections.DownSuffix, PixelDirections.UpSuffix })
                    d[to + view] = d[from + view].ShiftUpper(to + view, 0, -1);

            // ================================================================ selling, taunts
            Add(HurtGut, S, true, 7, 27, 5, 26, -1, 18, 3, 26, 4, 20, 5, 19, 4, 25, 5, 19, 6, 18, -2, 18, -4, 10, -6, 2, 1, 18, 4, 10, 4, 2);
            Add(HurtHead, S, true, 1, 37, 0, 32, -1, 19, -1, 30, -3, 24, -2, 20, 2, 30, 6, 34, 3, 38, -3, 19, -4, 10, -7, 2, 1, 19, 4, 10, 4, 2);
            Add(HurtBack, S, true, -3, 37, -2, 32, 1, 19, -1, 30, -4, 25, -2, 21, 0, 30, -3, 25, -1, 21, -1, 19, -3, 10, -5, 2, 3, 19, 5, 10, 6, 2);
            Add(Point, S, false, 1, 38, 0, 33, 0, 19, -2, 31, -5, 26, -2, 22, 2, 31, 5, 37, 8, 43, -3, 19, -5, 10, -6, 2, 2, 19, 4, 10, 5, 2);
            Add(Flex, F, false, 0, 38, 0, 33, 0, 19, -5, 31, -11, 31, -11, 37, 5, 31, 11, 31, 11, 37, -3, 19, -5, 10, -6, 2, 3, 19, 5, 10, 6, 2);
            // ================================================================ sequence links
            //            head     neck     pelvis   shB      elB      haB      shF      elF      haF      hipB     knB      anB      hipF     knF      anF
            // Leapfrog: airborne, legs split wide over the runner, hands reaching down.
            Add(Leapfrog, S, false, 4, 46, 3, 41, 0, 30, 1, 39, 4, 34, 6, 30, 3, 39, 7, 35, 9, 31, -2, 30, -9, 27, -15, 23, 2, 30, 9, 27, 15, 23);
            // Drop toe hold: dropped to the mat on the side, feet driven forward into the runner's ankles.
            Add(ToeHold, S, false, -12, 7, -9, 8, 2, 5, -8, 8, -12, 5, -15, 3, -8, 9, -11, 6, -14, 3, 2, 5, 9, 6, 15, 3, 3, 5, 9, 8, 16, 8);
            // Snapmare: dropped to a knee, both hands pulling the head over the shoulder.
            Add(Snapmare, S, false, 4, 28, 3, 23, -1, 13, 1, 22, -3, 26, -5, 30, 4, 22, 1, 27, -2, 31, -2, 13, -3, 3, -10, 2, 1, 13, 7, 12, 7, 2);
            // Headscissors: upside down in the air, legs wrapped around the other man's head.
            Add(Headscissors, S, false, -6, 14, -4, 17, 2, 26, -3, 18, -7, 15, -9, 12, -2, 17, -5, 13, -7, 10, 1, 26, 8, 33, 12, 38, 3, 26, 10, 31, 14, 34);
            // Stomp: front foot stamped down on the man on the mat.
            Add(Stomp, S, false, -1, 38, -1, 33, 0, 20, -2, 31, -6, 27, -6, 23, 1, 31, 4, 27, 6, 25, -2, 20, -4, 11, -6, 2, 2, 20, 9, 13, 12, 4);
            // Big boot: the front leg straight out at face height.
            Add(BigBoot, S, false, -4, 37, -3, 32, 0, 19, -3, 30, -7, 27, -9, 23, -1, 30, -4, 26, -3, 22, -2, 19, -3, 10, -4, 2, 2, 19, 11, 24, 19, 28);

            Add(HandsUp, S, false, -2, 38, -1, 33, 0, 19, -1, 31, 1, 35, 2, 40, 1, 31, 4, 35, 5, 40, -2, 19, -4, 10, -6, 2, 2, 19, 3, 10, 4, 2);
        }
    }
}
