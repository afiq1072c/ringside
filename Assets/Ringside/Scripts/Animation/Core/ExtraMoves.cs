using System;
using System.Collections.Generic;
using System.Globalization;
using Ringside.Animation.Pixel;
using Ringside.Sim;

namespace Ringside.Animation
{
    /// <summary>What the presentation sets up before a sequence plays (the sim event is the same either way).</summary>
    public enum MoveSetup
    {
        None,
        /// <summary>Grab the wrist, whip to the ropes, the rebound runs into the move.</summary>
        IrishWhip,
        /// <summary>Whip into the corner (the defender hits the turnbuckle), then the attacker charges in.</summary>
        CornerWhip,
        /// <summary>Climb the nearest back turnbuckle, balance on top, then dive.</summary>
        TopRope,
        /// <summary>Run to the side ropes, spring off them, then fly.</summary>
        Springboard,
        /// <summary>Bounce off the ropes behind for a running start.</summary>
        RopeRun,
        /// <summary>The defender sells to the mat first (the move hits a body that is down).</summary>
        Grounded,
        /// <summary>Sit the man on the top turnbuckle, climb up beside him, and suplex him off it.</summary>
        Superplex,
        /// <summary>The corner whip as a link of an exchange: the victim runs into the corner, hits the buckle and slumps there.</summary>
        CornerSend,
    }

    /// <summary>
    /// The extra move set: own sequences for every sim move (chain links, the forearm), the named signature
    /// animations (Powerbomb, Moonsault...), and the presentation variants a sim move can be shown as (a Slam can
    /// be a German suplex, a Punch a chop). Added in code after moves.json loads, only where the JSON has no entry
    /// of that name, so the JSON can still override any of them. Each key reads "pose frames [!] [&gt;lunge]":
    /// "!" lands the hit at the end of that key, "&gt;0.3" travels 0.3 rig units forward over it.
    /// </summary>
    public static class ExtraMoves
    {
        // Sells (defender) beyond moves.json's light / medium / heavy / knockdown / slammed.
        public const string SellGut = "sell-gut", SellHead = "sell-head", SellBack = "sell-back", SellCorner = "sell-corner",
            SellHold = "sell-hold", SellLeg = "sell-leg", SellKnee = "sell-knee", SellArm = "sell-arm", SellSlammedBack = "slammed-back", SellFaceplant = "sell-faceplant";
        public const string ChairShot = "Chair Shot", SellWrecked = "wrecked";

        static readonly Dictionary<string, MoveSetup> Setups = new Dictionary<string, MoveSetup>(StringComparer.OrdinalIgnoreCase);
        static readonly List<MoveSequence> Built = new List<MoveSequence>();
        static readonly List<MoveSequence> BuiltSells = new List<MoveSequence>();

        /// <summary>Every sequence name defined here (sim moves, signatures, variants).</summary>
        public static IEnumerable<string> Names { get { foreach (var m in Built) yield return m.Name; } }

        /// <summary>The set-up a sequence needs (None for unknown names).</summary>
        public static MoveSetup SetupFor(string sequence) =>
            sequence != null && Setups.TryGetValue(sequence, out var s) ? s : MoveSetup.None;

        /// <summary>The sequence dives from height (top rope, springboard): the director flies it on a path.</summary>
        public static bool IsDive(string sequence)
        {
            var s = SetupFor(sequence);
            return s == MoveSetup.TopRope || s == MoveSetup.Springboard;
        }

        static readonly HashSet<string> DownTargets = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "Diving Elbow Drop", "Diving Splash", "Moonsault", "Elbow Drop", "Leg Drop", "Stomp", "Knee Drop" };

        /// <summary>The part of the body a move goes for, as it looks (None = all of him).</summary>
        public static BodyPart Works(string sequence)
        {
            switch (sequence)
            {
                case "Leg Lock": case "Sharpshooter": case "Knee Drop": case "Leg Kick": case "Low Dropkick": case "Chop Block": case "Drop Toe Hold": return BodyPart.Leg;
                case "Armbar": case "Wristlock": case "Arm Wringer": case "Arm Drag": case "Arm Breaker": case "Arm Kick": return BodyPart.Arm;
                case "Boston Crab": case "Back Suplex": case "German Suplex": case "Back Body Drop": case "Vertical Suplex": case "Snap Suplex": case "Belly to Belly": case "Spinebuster": return BodyPart.Back;
                case "Sleeper": case "Crossface": case "Side Headlock": case "Headlock Takeover": case "Neckbreaker": case "DDT": case "Piledriver": return BodyPart.Neck;
                default: return BodyPart.None;
            }
        }

        /// <summary>The move lands on a defender lying on the mat (the presentation puts him down first).</summary>
        public static bool TargetDown(string sequence) => sequence != null && DownTargets.Contains(sequence);

        // A hold by its name: the animation that holds the part the name says (first match wins).
        static readonly (string Key, string Hold)[] NamedHolds =
        {
            ("ankle", "Sharpshooter"), ("leg", "Sharpshooter"), ("figure", "Sharpshooter"), ("sharpshooter", "Sharpshooter"), ("scorpion", "Sharpshooter"),
            ("crab", "Boston Crab"), ("arm", "Armbar"), ("sleeper", "Sleeper"), ("choke", "Sleeper"),
            ("crossface", "Crossface"), ("lock", "Crossface"), ("clutch", "Crossface"), ("stretch", "Crossface"), ("hold", "Crossface"), ("submission", "Crossface"),
        };

        /// <summary>The hold animation a submission called <paramref name="finisherName"/> is shown as, or null when the name does not say.</summary>
        public static string HoldNamed(string finisherName)
        {
            if (string.IsNullOrWhiteSpace(finisherName)) return null;
            foreach (var (key, hold) in NamedHolds) if (finisherName.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0) return hold;
            return null;
        }

        /// <summary>A hold kept on: the keys through the hit, then its last two hold frames alternating for <paramref name="frames"/>.</summary>
        public static MoveSequence Held(MoveSequence hold, int frames)
        {
            var seq = new MoveSequence { Name = hold.Name + " (held)", Sell = SellNames.None };
            string a = null, b = null;
            foreach (var k in hold.Keys)
            {
                seq.Keys.Add(k);
                if (k.IsHit) { a = k.PoseName; break; }
            }
            if (a == null) return hold;
            string stem = a.EndsWith("-b", StringComparison.Ordinal) ? a.Substring(0, a.Length - 2) : a;
            b = a != stem ? stem : PixelGrapplePairs.TryGet(a + "-b", out _) ? a + "-b" : a;
            if (!PixelGrapplePairs.TryGet(stem + PixelPosesExtra.TapSuffix, out _))
            {
                for (int f = 0, i = 0; f < frames; f += 12, i++) seq.Add(i % 2 == 0 ? a : b, 12, EaseType.Snap);
                return seq;
            }
            // The struggle tells a story over the same length: strain, reach for the ropes, dragged back, fading, the tap.
            int beat = Math.Max(1, frames / 7);
            foreach (var pose in new[] { a, b, stem + PixelPosesExtra.ReachSuffix, b, stem + PixelPosesExtra.FadeSuffix })
                seq.Add(pose, beat, EaseType.Snap);
            int tap = Math.Max(1, beat / 2);
            for (int f = beat * 5, i = 0; f < frames; f += tap, i++)
                seq.Add(stem + (i % 2 == 0 ? PixelPosesExtra.TapSuffix : PixelPosesExtra.TapBSuffix), Math.Min(tap, frames - f), EaseType.Snap);
            return seq;
        }

        // A hold that is not the end of its exchange stays on screen (looping its struggle) until the next link takes over:
        // sequence name -> its two struggle frames and the shove (rig units) each way.
        static readonly Dictionary<string, (string A, string B)> HoldFrames = new Dictionary<string, (string A, string B)>(StringComparer.OrdinalIgnoreCase)
        {
            { "Side Headlock", (PixelPosesExtra.Headlock, PixelPosesExtra.HeadlockB) },
            { "Wristlock", (PixelPosesExtra.Wristlock, PixelPosesExtra.Wristlock) },
            { "Arm Wringer", (PixelPosesExtra.Wristlock, PixelPosesExtra.Wristlock) },
            { "Waistlock", (PixelPosesExtra.GermanHold, PixelPosesExtra.GermanHold) },
            { "Lock-Up", (PoseNames.Lockup, PoseNames.LockupB) },
        };

        /// <summary>The struggle loop of a submission hold at <paramref name="frame"/> of <paramref name="total"/>: how long the victim's
        /// frame (strain) and the attacker's frame (the crank) last in this cycle, and the crank's shove.</summary>
        public static void StruggleStep(int frame, int total, out int strain, out int crank, out float lunge)
        {
            float p = total <= 0 ? 1f : Math.Min(1f, Math.Max(0f, frame / (float)total));
            strain = (int)Math.Round(Balance.SubmissionStrainFramesStart + (Balance.SubmissionStrainFramesEnd - Balance.SubmissionStrainFramesStart) * p);
            crank = (int)Math.Round(Balance.SubmissionCrankFramesStart + (Balance.SubmissionCrankFramesEnd - Balance.SubmissionCrankFramesStart) * p);
            lunge = Balance.SubmissionCrankLungeStart + (Balance.SubmissionCrankLungeEnd - Balance.SubmissionCrankLungeStart) * p;
        }

        /// <summary>The frames (after the hit) at which each crank of <see cref="StruggleHold"/> starts.</summary>
        public static List<int> StruggleCranks(int frames)
        {
            var list = new List<int>();
            for (int f = 0; f < frames;)
            {
                StruggleStep(f, frames, out int strain, out int crank, out _);
                f += strain; list.Add(f); f += crank;
            }
            return list;
        }

        /// <summary>
        /// A submission hold on screen for <paramref name="frames"/> after the hit: the victim strains in the hold's first frame for a
        /// while, then the attacker cranks it (its second frame, a shove into him) in pulses that come faster and harder. With
        /// <paramref name="release"/> the hold lets go at the end (a rope break); without, the tap beat follows the hold.
        /// With <paramref name="nearEscape"/> he gets his fingers to the ropes first (no crank while he does) and is dragged back.
        /// </summary>
        public static MoveSequence StruggleHold(MoveSequence hold, int frames, bool release, bool nearEscape = false)
        {
            var seq = new MoveSequence { Name = hold.Name + " (struggle)", Sell = SellNames.None };
            string a = null, b = null;
            foreach (var k in hold.Keys)
            {
                seq.Keys.Add(k);
                if (k.IsHit) { a = k.PoseName; break; }
            }
            if (a == null) return hold;
            foreach (var k in hold.Keys) if (k.PoseName != a && !k.PoseName.EndsWith(PixelPosesExtra.ReachSuffix, StringComparison.Ordinal) && PixelGrapplePairs.TryGet(k.PoseName, out _)) b = k.PoseName;
            b = b ?? a;
            // Holds with the drawn struggle tell it in order: strain, a hand out for the ropes, fading, then the tap.
            string stem = a.EndsWith("-b", StringComparison.Ordinal) ? a.Substring(0, a.Length - 2) : a;
            bool drawn = PixelGrapplePairs.TryGet(stem + PixelPosesExtra.TapSuffix, out _);
            float shoved = 0f; // the last crank's shove, eased back on the next strain so the pair does not creep
            for (int f = 0; f < frames;)
            {
                StruggleStep(f, frames, out int strain, out int crank, out float lunge);
                strain = Math.Min(strain, frames - f);
                crank = Math.Min(crank, frames - f - strain);
                float p = f / (float)frames;
                float reachFrom = nearEscape || release ? Balance.SubmissionReachFrom : 0.3f, reachTo = nearEscape ? Balance.SubmissionDraggedFrom : 0.65f;
                string held = !drawn || p < reachFrom ? a
                    : release || p < reachTo ? stem + PixelPosesExtra.ReachSuffix
                    : nearEscape && p < Balance.SubmissionDraggedBy ? b // dragged back
                    : stem + PixelPosesExtra.FadeSuffix;
                seq.Add(held, strain, EaseType.Snap, false, -shoved); f += strain;
                shoved = 0f;
                if (crank <= 0) continue;
                bool atRopes = drawn && nearEscape && p >= Balance.SubmissionRopesAt - 0.06f && p < Balance.SubmissionDraggedFrom;
                if (atRopes) lunge = 0f;
                seq.Add(atRopes ? held : b, crank, EaseType.Snap, false, lunge); f += crank;
                shoved = lunge;
            }
            if (!release && drawn)
            {
                int beat = Math.Max(1, (int)Math.Round(Balance.SubmissionTapBeatSeconds * Balance.AnimFramesPerSecond));
                int tap = Math.Max(1, beat / 4);
                for (int f = 0, i = 0; f < beat; f += tap, i++)
                    seq.Add(stem + (i % 2 == 0 ? PixelPosesExtra.TapSuffix : PixelPosesExtra.TapBSuffix), Math.Min(tap, beat - f), EaseType.Snap);
            }
            if (release) seq.Add(PoseNames.Recover, 6, EaseType.Snap).Add(PoseNames.Idle, 1, EaseType.Snap);
            return seq;
        }

        /// <summary>The sequence is a hold that <see cref="HoldLoop"/> can keep on.</summary>
        public static bool IsHoldLink(string sequence) => sequence != null && HoldFrames.ContainsKey(sequence);

        /// <summary>
        /// A hold kept on until the next link of its exchange takes over (no "release and reset" between links): the keys
        /// through the hit, then the hold's two struggle frames alternating (small shoves each way) for up to
        /// <paramref name="frames"/>, then the usual release. Unknown sequences are returned unchanged.
        /// </summary>
        public static MoveSequence HoldLoop(MoveSequence hold, int frames)
        {
            if (hold == null || !HoldFrames.TryGetValue(hold.Name, out var hf)) return hold;
            var seq = new MoveSequence { Name = hold.Name + " (held)", Sell = hold.Sell };
            bool hit = false;
            foreach (var k in hold.Keys) { seq.Keys.Add(k); if (k.IsHit) { hit = true; break; } }
            if (!hit) return hold;
            int step = Balance.SeqHoldStruggleFrames;
            for (int f = 0, i = 0; f < frames; f += step, i++)
                seq.Add(i % 2 == 0 ? hf.A : hf.B, step, EaseType.Snap, false, (i % 2 == 0 ? 1f : -1f) * Balance.SeqHoldStruggleLunge);
            seq.Add(PoseNames.Recover, 6, EaseType.Snap).Add(PoseNames.Idle, 1, EaseType.Snap);
            return seq;
        }

        // Holds that end their exchange (on the mat, or a headlock ground out): the struggle they keep up while the beat lasts.
        static readonly Dictionary<string, string[]> Struggles = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            { "Armbar", new[] { "armbar", "armbar-b", "armbar-reach", "armbar-b" } }, { "Boston Crab", new[] { "crab", "crab-b", "crab-reach", "crab-b" } },
            { "Sharpshooter", new[] { "crab-b", "crab", "crab-reach", "crab" } }, { "Sleeper", new[] { "sleeper", "sleeper-reach" } },
            { "Leg Lock", new[] { "leg-hold", "leg-hold-b" } }, { "Crossface", new[] { "crossface", "crossface-b", "crossface-reach", "crossface-b" } },
            { "Submission Takedown", new[] { "crossface", "crossface-b" } }, { "Grapple", new[] { "lockup", "lockup-b" } },
            { "Side Headlock", new[] { "headlock", "headlock-b" } }, { "Wristlock", new[] { "wristlock", "wristlock" } },
        };

        /// <summary>A submission hold: the other man is caught in it, not just tied up.</summary>
        public static bool TargetHeld(string sequence) => sequence != null && Struggles.TryGetValue(sequence, out _) && Built.Exists(m => m.Name == sequence && m.Sell == SellHold);

        /// <summary>The hold stays on for <paramref name="extra"/> more frames of struggle before the usual release. Anything else is returned unchanged.</summary>
        public static MoveSequence KeptOn(MoveSequence hold, int extra)
        {
            if (hold == null || extra < Balance.HoldStruggleFrames || !Struggles.TryGetValue(hold.Name, out var poses)) return hold;
            int hit = hold.Keys.FindIndex(k => k.IsHit), release = hit;
            if (hit < 0) return hold;
            while (release < hold.Keys.Count && Array.IndexOf(poses, hold.Keys[release].PoseName) >= 0) release++;
            var seq = new MoveSequence { Name = hold.Name, Sell = hold.Sell };
            for (int i = 0; i < release; i++) seq.Keys.Add(hold.Keys[i]);
            for (int f = 0, i = 0; f < extra; f += Balance.HoldStruggleFrames, i++)
                seq.Add(poses[i % poses.Length], Balance.HoldStruggleFrames, EaseType.Snap, false, (i % 2 == 0 ? 1f : -1f) * Balance.SeqHoldStruggleLunge);
            for (int i = release; i < hold.Keys.Count; i++) seq.Keys.Add(hold.Keys[i]);
            return seq;
        }

        /// <summary>A sell that stays on the feet (rocked back a step: light knockback).</summary>
        public static bool IsStandingSell(string sell) => sell == SellGut || sell == SellHead || sell == SellBack || sell == SellLeg || sell == SellArm;

        /// <summary>Add every sequence and sell the library does not have yet.</summary>
        public static void AddMissing(MoveLibrary lib)
        {
            if (lib == null) return;
            foreach (var m in Built) if (!lib.HasMove(m.Name)) lib.AddMove(m);
            foreach (var s in BuiltSells) if (lib.Sell(s.Name) == null) lib.AddSell(s);
        }

        static ExtraMoves()
        {
            // ------------------------------------------------ sim chain links and the forearm (hit frames = MoveCatalog)
            Move("Lock-Up", SellNames.None, "ready 2", "windup 4 >0.35", "lockup 1 !", "lockup 8", "lockup-b 6 >0.12", "lockup 6 >-0.1", "lockup-b 6 >0.08", "lockup 4", "recover 6", "idle 1");
            Move("Side Headlock", SellNames.None, "ready 2", "windup 4 >0.35", "headlock 1 !", "headlock 10", "headlock-b 8 >0.05", "headlock 8", "headlock-b 8 >-0.05", "headlock 6", "recover 6", "idle 1");
            Move("Wristlock", SellNames.None, "ready 2", "whip-grab 4 >0.3", "wristlock 1 !", "wristlock 12", "wristlock 10 >-0.08", "wristlock 10 >0.08", "recover 6", "idle 1");
            Move("Shoulder Block", SellNames.Heavy, "ready 3", "shoulder 7 >0.9", "shoulder 1 !", "shoulder 10", "recover 6", "idle 1");
            Move("Arm Drag", SellNames.Slammed, "ready 2", "whip-grab 8 >0.3", "armdrag 16", "armdrag 1 !", "armdrag 10", "kneel 6", "get-up 6", "recover 4", "idle 1");
            Move("Hip Toss", SellNames.Slammed, "ready 2", "whip-grab 8 >0.3", "hiptoss 16", "hiptoss 1 !", "hiptoss 12", "recover 8", "idle 1");
            Move("Clean Break", SellNames.None, "lockup 6", "ready 5", "hands-up 1 !", "hands-up 14", "ready 6", "idle 1");
            Move("Standoff", SellNames.None, "ready 6", "point 5", "point 1 !", "point 16", "ready 8", "idle 1");
            Move("Forearm", SellNames.Light, "ready 2", "forearm-windup 4 >0.25", "forearm 1 !", "forearm 8", "follow 4", "recover 5", "idle 1");

            // ------------------------------------------------ sequence links (MoveCatalog.Sequence; hit frames match)
            Move("Irish Whip", SellNames.None, "ready 2", "whip-grab 6 >0.25", "whip-grab 6", "whip-throw 1 !", "whip-throw 8", "ready 4", "idle 1");
            Move("Corner Whip", SellNames.None, "ready 2", "whip-grab 6 >0.25", "whip-grab 6", "whip-throw 1 !", "whip-throw 8", "ready 4", "idle 1");
            Move("Headlock Takeover", SellNames.Slammed, "headlock 6 >0.1", "headlock-b 6", "kneel 1 !", "kneel 12", "get-up 6", "idle 1");
            Move("Arm Wringer", SellNames.None, "whip-grab 4", "wristlock 4", "wristlock 1 !", "wristlock 12", "recover 6", "idle 1");
            Move("Waistlock", SellNames.None, "ready 2", "german-hold 6 >0.3", "german-hold 1 !", "german-hold 14", "recover 6", "idle 1");
            Move("Snapmare", SellNames.Slammed, "headlock 6 >0.1", "snapmare 6", "snapmare 1 !", "snapmare 10", "get-up 6", "idle 1");
            Move("Leapfrog", SellNames.None, "ready 3", "jump 3", "leapfrog 1 ! >0.6", "leapfrog 8 >0.4", "ready 4", "idle 1");
            Move("Drop-Down", SellNames.None, "ready 2", "prone 1 !", "prone 14", "kneel 6", "get-up 6", "idle 1");
            Move("Drop Toe Hold", SellFaceplant, "ready 2", "toe-hold 5 >0.3", "toe-hold 1 !", "toe-hold 10", "kneel 6", "get-up 6", "idle 1");
            Move("Push Off", SellNames.None, "headlock-b 6", "whip-throw 1 !", "whip-throw 8", "ready 4", "idle 1");
            Move("Headscissors", SellNames.Slammed, "jump 4 >0.3", "headscissors 6 >0.2", "headscissors 1 !", "headscissors 6", "down 8", "get-up 8", "idle 1");
            Move("Duck", SellNames.None, "bbd-duck 2", "bbd-duck 1 !", "bbd-duck 8", "ready 4", "idle 1");
            Move("Sidestep", SellNames.None, "ready 2", "hop 4 >-0.3", "hop 1 !", "ready 8", "idle 1");
            Move("Corner Chops", SellBack, "chop-raise 5", "chop 1 !", "chop 8", "chop-raise 5", "chop 6", "recover 5", "idle 1");
            Move("Stomp", SellNames.Slammed, "ready 2", "kick-chamber 5", "stomp 1 !", "stomp 8", "recover 5", "idle 1");
            Move("Big Boot", SellNames.Knockdown, "ready 2", "kick-chamber 5 >0.3", "big-boot 1 !", "big-boot 12", "recover 6", "idle 1");
            Move("Knee Strike", SellNames.Heavy, "ready 2", "knee-strike 4 >0.4", "knee-strike 1 !", "knee-strike 10", "recover 6", "idle 1");
            Move("Back Suplex", SellNames.SlammedLong, "german-hold 8 >0.2", "german-lift 6", "bridge 1 !", "bridge 16", "kneel 6", "get-up 8", "idle 1");
            Move("Cutter", SellNames.Slammed, "ready 2", "jump 3 >0.3", "ddt-fall 3 >0.2", "ddt-fall 1 !", "ddt-fall 14", "roll 6", "get-up 6", "idle 1");
            Setups["Stomp"] = MoveSetup.Grounded;
            Setups["Corner Whip"] = MoveSetup.CornerSend;

            // ------------------------------------------------ strikes
            Move("Chop", SellBack, "ready 2", "chop-raise 5 >0.2", "chop 1 !", "chop 10", "follow 4", "recover 5", "idle 1");
            Move("Forearm Smash", SellHead, "ready 2", "forearm-windup 6 >0.3", "forearm 1 !", "forearm 10", "follow 4", "recover 5", "idle 1");
            Move("Headbutt", SellHead, "ready 2", "headbutt-a 6", "headbutt 1 ! >0.2", "headbutt 8", "hurt-head 8", "recover 4", "idle 1");
            Move("Gut Kick", SellGut, "ready 3", "kick-chamber 5 >0.2", "kick 1 !", "kick 10", "kick-chamber 4", "recover 6", "idle 1");
            Move("Enzuigiri", SellNames.Heavy, "ready 3", "jump 3", "enzuigiri 3 >0.5", "enzuigiri 1 !", "enzuigiri 6", "down 10", "get-up 10", "recover 4", "idle 1");
            Move("Superkick", SellNames.Knockdown, "ready 3", "kick-chamber 6 >0.2", "superkick 1 !", "superkick 14", "kick-chamber 4", "recover 6", "idle 1");
            Move("Lariat", SellNames.Knockdown, "windup 8 >0.6", "lariat 2 >0.3", "lariat 1 !", "lariat 14", "follow 6", "recover 6", "idle 1");
            Move("Running Knee", SellNames.Heavy, "ready 2", "run-a 3 >0.5", "run-b 3 >0.5", "knee-strike 2 >0.3", "knee-strike 1 !", "knee-strike 10", "recover 6", "idle 1");
            Move("Spear", SellNames.Knockdown, "ready 4", "run-a 3 >0.5", "run-b 3 >0.5", "spear 3 >0.6", "spear 1 !", "spear 8", "kneel 8", "get-up 8", "idle 1");
            Move("Running Lariat", SellNames.Knockdown, "run-c 3 >0.5", "run-d 3 >0.5", "lariat 4 >0.4", "lariat 1 !", "lariat 14", "follow 6", "recover 6", "idle 1");
            Setups["Running Knee"] = MoveSetup.RopeRun; Setups["Spear"] = MoveSetup.RopeRun; Setups["Running Lariat"] = MoveSetup.RopeRun;

            // from a stand or against a runner: no set-up, so any link can be shown as one of these
            Move("Flying Forearm", SellNames.Knockdown, "ready 2", "run-a 3 >0.4", "jump 3 >0.3", "forearm-windup 3 >0.2", "forearm 1 !", "forearm 8", "down 10", "get-up 10", "recover 4", "idle 1");
            Move("Flying Crossbody", SellNames.Slammed, "ready 2", "jump 4 >0.3", "crossbody 6 >0.4", "crossbody 1 !", "down 14", "get-up 10", "recover 4", "idle 1");
            Move("Jumping Knee", SellNames.Knockdown, "ready 2", "jump 4 >0.3", "knee-strike 3 >0.3", "knee-strike 1 !", "knee-strike 10", "recover 6", "idle 1");
            Move("Spinning Heel Kick", SellNames.Knockdown, "ready 2", "kick-chamber 4 >0.2", "jump 3 >0.2", "enzuigiri 3 >0.2", "enzuigiri 1 !", "enzuigiri 6", "down 10", "get-up 10", "recover 4", "idle 1");
            Move("Hurricanrana", SellNames.Slammed, "ready 2", "jump 4 >0.3", "headscissors 8 >0.2", "headscissors 1 !", "headscissors 8", "down 8", "get-up 8", "idle 1");
            Move("Knee Drop", SellNames.Slammed, "ready 3", "jump 5 >0.2", "knee-strike 5 >0.2", "kneel 1 !", "kneel 12", "get-up 8", "idle 1");
            Move("Knee Lift", SellGut, "ready 2", "grapple-start 4 >0.2", "knee-strike 3 >0.1", "knee-strike 1 !", "knee-strike 8", "recover 6", "idle 1");
            Move("Corner Punches", SellHead, "ready 2", "forearm-windup 4", "forearm 1 !", "forearm 4", "forearm-windup 5", "forearm 5", "forearm-windup 5", "forearm 6", "recover 5", "idle 1");
            Setups["Knee Drop"] = MoveSetup.Grounded;
            // at the leg: what a man who works a knee does to it
            Move("Leg Kick", SellLeg, "ready 3", "kick-chamber 5 >0.2", "leg-kick 1 !", "leg-kick 10", "kick-chamber 4", "recover 6", "idle 1");
            Move("Low Dropkick", SellKnee, "ready 3", "hop 3 >0.3", "low-dropkick 3 >0.4", "low-dropkick 1 !", "low-dropkick 9", "down 8", "get-up 10", "recover 4", "idle 1");
            // at the arm: a kick to it, and the arm pulled down over a knee
            Move("Arm Kick", SellArm, "ready 3", "kick-chamber 5 >0.2", "kick 1 !", "kick 10", "kick-chamber 4", "recover 6", "idle 1");
            Move("Arm Breaker", SellArm, "whip-grab 5 >0.2", "wristlock 10", "wristlock 1 !", "wristlock 10", "recover 6", "idle 1");
            Move("Chop Block", SellKnee, "ready 3", "run-a 3 >0.4", "chop-block 3 >0.5", "chop-block 1 !", "chop-block 9", "kneel 8", "get-up 8", "recover 4", "idle 1");

            // ------------------------------------------------ Irish whip follow-ups (the defender runs back in off the ropes)
            Move("Whip Clothesline", SellNames.Heavy, "ready 4", "windup 5", "strike 1 !", "strike 12", "follow 6", "recover 6", "idle 1");
            Move("Whip Dropkick", SellNames.Heavy, "ready 2", "jump 3", "aerial 3", "aerial 1 !", "aerial 7", "down 14", "get-up 10", "recover 6", "idle 1");
            Move("Back Body Drop", SellNames.Slammed, "ready 2", "bbd-duck 6", "bbd-rise 1 !", "bbd-rise 14", "recover 8", "idle 1");
            Move("Whip Hip Toss", SellNames.Slammed, "whip-grab 6", "hiptoss 10", "hiptoss 1 !", "hiptoss 12", "recover 8", "idle 1");
            Move("Spinebuster", SellNames.SlammedLong, "ready 2", "grapple-start 6", "lift 8", "spinebuster 1 !", "spinebuster 16", "recover 10", "idle 1");
            Move("Whip Shoulder Block", SellNames.Heavy, "ready 3", "shoulder 4", "shoulder 1 !", "shoulder 12", "recover 6", "idle 1");
            foreach (var n in new[] { "Whip Clothesline", "Whip Dropkick", "Back Body Drop", "Whip Hip Toss", "Spinebuster", "Whip Shoulder Block" })
                Setups[n] = MoveSetup.IrishWhip;
            // hardcore (the match types flow decides when; PixelHardcorePainter draws the chair and table)
            Move(ChairShot, SellNames.Heavy, "ready 2", "chair-windup 14", "chair-swing 1 !", "chair-swing 10", "recover 8", "idle 1");
            Sell(SellWrecked, "hit-react 2", "wrecked 60", "seated 12", "kneel 10", "get-up 12", "idle 8");
            Move("Corner Splash", SellCorner, "run-a 4", "run-b 4", "splash-leap 4", "splash-hit 1 !", "splash-hit 8", "splash-land 6", "recover 8", "idle 1");
            Move("Corner Clothesline", SellCorner, "run-a 4", "run-b 4", "lariat 4", "lariat 1 !", "lariat 14", "recover 8", "idle 1");
            Setups["Corner Splash"] = MoveSetup.CornerWhip; Setups["Corner Clothesline"] = MoveSetup.CornerWhip;

            // ------------------------------------------------ suplexes and slams (locked: PixelGrapplePairs)
            Move("Snap Suplex", SellNames.Slammed, "suplex-hook 8 >0.3", "suplex-lift 5", "suplex-fall 1 !", "suplex-fall 14", "kneel 6", "get-up 6", "recover 4", "idle 1");
            Move("Vertical Suplex", SellNames.Slammed, "suplex-hook 8 >0.3", "suplex-lift 6", "suplex-lift 22", "suplex-fall 1 !", "suplex-fall 14", "kneel 6", "get-up 6", "recover 4", "idle 1");
            Move("Suplex", SellNames.SlammedLong, "ready 2", "suplex-hook 8 >0.3", "suplex-lift 6", "suplex-lift 26", "suplex-fall 1 !", "suplex-fall 16", "kneel 6", "get-up 8", "recover 4", "idle 1");
            Move("German Suplex", SellNames.SlammedLong, "german-hold 10 >0.3", "german-lift 8", "bridge 1 !", "bridge 22", "kneel 6", "get-up 8", "idle 1");
            Move("Belly to Belly", SellNames.Slammed, "grapple-start 8 >0.3", "lift 8", "suplex-fall 1 !", "suplex-fall 14", "kneel 6", "get-up 6", "idle 1");
            Move("Powerbomb", SellNames.SlammedLong, "ready 2", "pb-hook 10 >0.3", "pb-lift 10", "pb-lift 14", "pb-slam 1 !", "pb-slam 18", "recover 10", "idle 1");
            Move("Piledriver", SellNames.SlammedLong, "pb-hook 8 >0.3", "pd-hold 10", "pd-hold 12", "pd-sit 1 !", "pd-sit 18", "kneel 6", "get-up 8", "idle 1");
            Move("DDT", SellNames.Slammed, "headlock 8 >0.3", "headlock-b 8", "ddt-fall 1 !", "ddt-fall 16", "roll 6", "kneel 6", "get-up 6", "idle 1");
            Move("Neckbreaker", SellNames.Slammed, "headlock 8 >0.3", "headlock-b 6", "suplex-fall 1 !", "suplex-fall 14", "kneel 6", "get-up 6", "idle 1");
            // Superplex: perched beside the man sat on the top turnbuckle, heave him up, fall into the ring with him (hit = the landing).
            Move("Superplex", SellNames.SlammedLong, "perch 4", "superplex 12", "superplex 8", "suplex-fall 1 !", "suplex-fall 16", "kneel 6", "get-up 8", "recover 4", "idle 1");
            Setups["Superplex"] = MoveSetup.Superplex;
            Move("Spinebuster Slam", SellNames.Slammed, "grapple-start 8 >0.3", "lift 8", "spinebuster 1 !", "spinebuster 14", "recover 10", "idle 1");

            // ------------------------------------------------ aerial (top rope dives are flown on a path from the turnbuckle)
            Move("Diving Crossbody", SellNames.Slammed, "perch 8", "perch-b 6", "jump 4", "crossbody 12", "crossbody 1 !", "down 14", "get-up 10", "recover 4", "idle 1");
            Move("Crossbody", SellNames.Slammed, "perch 8", "perch-b 6", "jump 4", "crossbody 12", "crossbody 1 !", "down 14", "get-up 10", "recover 4", "idle 1");
            Move("Diving Elbow Drop", SellNames.SlammedLong, "perch 8", "perch-b 8", "jump 4", "elbow-drop 14", "elbow-drop 1 !", "elbow-drop 10", "kneel 8", "get-up 8", "idle 1");
            Move("Diving Splash", SellNames.SlammedLong, "perch 8", "perch-b 8", "jump 4", "splash 14", "splash 1 !", "splash 12", "kneel 8", "get-up 8", "idle 1");
            Move("Moonsault", SellNames.SlammedLong, "perch 8", "perch-b 8", "moonsault-a 6", "moonsault-b 10", "moonsault-land 1 !", "moonsault-land 12", "kneel 8", "get-up 8", "idle 1");
            Move("Missile Dropkick", SellNames.Heavy, "perch 8", "perch-b 6", "jump 4", "aerial 12", "aerial 1 !", "down 14", "get-up 10", "recover 4", "idle 1");
            Move("Springboard", SellNames.Heavy, "jump 4", "aerial 12", "aerial 1 !", "aerial 6", "down 14", "get-up 10", "recover 4", "idle 1");
            Move("Springboard Crossbody", SellNames.Slammed, "jump 4", "crossbody 12", "crossbody 1 !", "down 14", "get-up 10", "recover 4", "idle 1");
            foreach (var n in new[] { "Diving Crossbody", "Crossbody", "Diving Elbow Drop", "Diving Splash", "Moonsault", "Missile Dropkick" })
                Setups[n] = MoveSetup.TopRope;
            Setups["Springboard"] = MoveSetup.Springboard; Setups["Springboard Crossbody"] = MoveSetup.Springboard;
            Move("Elbow Drop", SellNames.Slammed, "ready 3", "jump 4 >0.2", "elbow-drop 6 >0.2", "elbow-drop 1 !", "elbow-drop 10", "kneel 8", "get-up 8", "idle 1");
            Move("Leg Drop", SellNames.Slammed, "ready 3", "jump 6", "leg-drop 8 >0.2", "leg-drop 1 !", "seated 12", "get-up 10", "idle 1");
            Setups["Elbow Drop"] = MoveSetup.Grounded; Setups["Leg Drop"] = MoveSetup.Grounded;

            // ------------------------------------------------ holds and submissions (RestHold variants; the defender is locked)
            Move("Armbar", SellHold, "whip-grab 4 >0.3", "armdrag 3", "armbar 1 !", "armbar 14", "armbar-b 10", "armbar-reach 10", "armbar-b 10", "kneel 6", "get-up 6", "idle 1");
            Move("Boston Crab", SellHold, "ready 2", "crab 5", "crab 1 !", "crab 14", "crab-b 10", "crab-reach 10", "crab-b 10", "recover 8", "idle 1");
            Move("Sharpshooter", SellHold, "ready 2", "crab-b 5", "crab-b 1 !", "crab-b 14", "crab-reach 10", "crab-b 12", "crab 10", "recover 8", "idle 1");
            Move("Sleeper", SellHold, "ready 2", "headlock 5 >0.2", "sleeper 1 !", "sleeper 18", "sleeper-reach 18 >0.03", "sleeper 12", "get-up 8", "idle 1");
            Move("Leg Lock", SellHold, "ready 2", "kneel 5", "leg-hold 1 !", "leg-hold 14", "leg-hold-b 12", "leg-hold 12", "leg-hold-b 12", "kneel 6", "get-up 6", "idle 1");
            Move("Crossface", SellHold, "ready 2", "kneel 5", "crossface 1 !", "crossface 12", "crossface-b 10", "crossface-reach 10", "crossface-b 10", "kneel 6", "get-up 6", "idle 1");
            Move("Submission Takedown", SellHold, "ready 2", "headlock 8 >0.3", "kneel 6", "crossface 1 !", "crossface 14", "crossface-b 12", "crossface 12", "crossface-b 12", "kneel 6", "get-up 8", "idle 1");

            // ------------------------------------------------ taunts
            Move("Point", SellNames.None, "ready 4", "point 7", "point 1 !", "point 22", "ready 6", "idle 1");
            Move("Flex", SellNames.None, "hands-up 5", "flex 6", "flex 1 !", "flex 24", "hands-up 6", "idle 1");
            Move("Crowd Taunt", SellNames.None, "taunt 5", "hands-up 6", "hands-up 1 !", "hands-up 16", "point 10", "idle 4");

            // ------------------------------------------------ sells
            Sell(SellGut, "hurt-gut 8", "hurt-gut 6", "stagger 4", "stagger-b 4", "idle 6");
            Sell(SellHead, "hurt-head 6", "hit-react-b 4", "hurt-head 6", "stagger 4", "idle 6");
            Sell(SellBack, "hurt-back 6", "hit-react-b 5", "hurt-back 5", "stagger-b 4", "idle 6");
            Sell(SellLeg, "hurt-leg 12", "hurt-leg-b 8", "hurt-leg 8", "limp-b 5", "idle 6");
            Sell(SellArm, "hurt-arm 12", "hurt-arm-b 8", "hurt-arm 10", "stagger 4", "idle 6");
            Sell(SellKnee, "hit-react 3", "kneel 10", "seated 22", "kneel 8", "get-up 8", "hurt-leg 14", "idle 6");
            Sell(SellCorner, "corner-hit 6", "corner-slump 36", "kneel 8", "get-up 10", "idle 6");
            Sell(SellHold, "down 16", "all-fours 8", "kneel 8", "get-up 8", "idle 6");
            Sell(SellFaceplant, "hit-react 2", "prone 26", "all-fours 8", "kneel 6", "get-up 8", "idle 6");
            Sell(SellSlammedBack, "hit-react 2", "down 30", "hurt-back 8", "seated 10", "kneel 8", "get-up 8", "idle 6");
        }

        static void Move(string name, string sell, params string[] keys) => Built.Add(Parse(name, sell, keys));
        static void Sell(string name, params string[] keys) => BuiltSells.Add(Parse(name, SellNames.None, keys));

        static MoveSequence Parse(string name, string sell, string[] keys)
        {
            var seq = new MoveSequence { Name = name, Sell = sell };
            foreach (var k in keys)
            {
                var parts = k.Split(' ');
                bool hit = false; float lunge = 0f;
                for (int i = 2; i < parts.Length; i++)
                {
                    if (parts[i] == "!") hit = true;
                    else if (parts[i].StartsWith(">", StringComparison.Ordinal)) lunge = float.Parse(parts[i].Substring(1), CultureInfo.InvariantCulture);
                }
                seq.Add(parts[0], int.Parse(parts[1], CultureInfo.InvariantCulture), EaseType.Snap, hit, lunge);
            }
            return seq;
        }
    }

    /// <summary>
    /// Which sequence a sim move is shown as. Deterministic (a stable hash of the tick, the actor and the move: never
    /// the sim's RNG) and archetype-weighted (Balance.PixelMoveVariants), so replays look the same every time.
    /// </summary>
    public static class MoveVariants
    {
        /// <summary>The sequences a sim move can be shown as (the move itself included).</summary>
        public static List<string> Options(string simMove)
        {
            var list = new List<string>();
            foreach (var v in Balance.PixelMoveVariants) if (v.Sim == simMove && !list.Contains(v.Seq)) list.Add(v.Seq);
            return list;
        }

        public static string Pick(string simMove, Archetype archetype, int tick, int actor)
        {
            if (simMove == null) return null;
            int total = 0;
            foreach (var v in Balance.PixelMoveVariants) if (v.Sim == simMove) total += Weight(v, archetype);
            if (total <= 0) return simMove;
            uint h = Hash(simMove, tick, actor);
            int roll = (int)(h % (uint)total);
            foreach (var v in Balance.PixelMoveVariants)
            {
                if (v.Sim != simMove) continue;
                roll -= Weight(v, archetype);
                if (roll < 0) return v.Seq;
            }
            return simMove;
        }

        /// <summary>The same with the caller's say: each sequence's weight times <paramref name="scale"/> (0 = not now).</summary>
        public static string Pick(string simMove, Archetype archetype, int tick, int actor, Func<string, double> scale)
        {
            if (simMove == null) return null;
            double total = 0;
            foreach (var v in Balance.PixelMoveVariants) if (v.Sim == simMove) total += Weight(v, archetype) * scale(v.Seq);
            if (total <= 0) return simMove;
            double roll = Hash(simMove, tick, actor) / 4294967296.0 * total;
            foreach (var v in Balance.PixelMoveVariants)
            {
                if (v.Sim != simMove) continue;
                double w = Weight(v, archetype) * scale(v.Seq);
                if (w <= 0) continue;
                roll -= w;
                if (roll < 0) return v.Seq;
            }
            return simMove;
        }

        static int Weight((string Sim, string Seq, int Pw, int Te, int Hf, int Sh) v, Archetype a)
        {
            switch (a)
            {
                case Archetype.Powerhouse: return v.Pw;
                case Archetype.Technician: return v.Te;
                case Archetype.HighFlyer: return v.Hf;
                default: return v.Sh;
            }
        }

        /// <summary>FNV-1a over the move name, the tick and the actor.</summary>
        static uint Hash(string s, int tick, int actor)
        {
            uint h = 2166136261;
            foreach (char c in s) { h ^= c; h *= 16777619; }
            h ^= (uint)tick; h *= 16777619;
            h ^= (uint)(actor + 7); h *= 16777619;
            h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
            return h;
        }

        /// <summary>
        /// The animation a finisher NAME asks for ("Titan Powerbomb", "Arata Crossface"), or null when the name says
        /// nothing (the generic Finisher sequence plays). Uses the same keywords as named signatures.
        /// </summary>
        public static string FinisherAnim(string finisherName)
        {
            if (string.IsNullOrWhiteSpace(finisherName)) return null;
            // The keyword table answers the archetype default when nothing matches: two archetypes with different
            // defaults agree only when a keyword matched.
            string a = SignatureMoves.AnimFor(finisherName, Archetype.Powerhouse), b = SignatureMoves.AnimFor(finisherName, Archetype.HighFlyer);
            return a == b ? a : null;
        }
    }
}
