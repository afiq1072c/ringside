using System.Collections.Generic;

namespace Ringside.Sim
{
    /// <summary>Chain = chain wrestling (lock-up, holds, takedowns, breaks): low value, no selling debt, reversible links.</summary>
    public enum MoveKind { Strike, RestHold, Slam, Aerial, Taunt, Finisher, Outside, Chain }
    public enum MoveStat { Power, Speed, Toughness, Charisma, Stamina }

    /// <summary>
    /// Pure-C# move definitions the simulator needs (name, hit frame, value). The Milestone 3
    /// Move data assets (pose sequences) must use the same names and hit frames; a test will
    /// assert they match. More moves = more entries here, not more code.
    /// </summary>
    public sealed class MoveDef
    {
        public string Name;
        public MoveKind Kind;
        /// <summary>Frame (60 fps) at which the hit lands in the pose sequence.</summary>
        public int HitFrame;
        public MoveStat Stat;
        /// <summary>Base momentum value 1..8.</summary>
        public int Value;
        /// <summary>Selling debt added on a clean hit.</summary>
        public double Debt;
        public bool IsBig => Value >= 5;
    }

    public static class MoveCatalog
    {
        public const string FinisherMoveId = "Finisher";

        public static readonly MoveDef Punch       = new MoveDef { Name = "Punch",       Kind = MoveKind.Strike,   HitFrame = 7,  Stat = MoveStat.Power,    Value = 2, Debt = 0 };
        public static readonly MoveDef Kick        = new MoveDef { Name = "Kick",        Kind = MoveKind.Strike,   HitFrame = 9,  Stat = MoveStat.Speed,    Value = 3, Debt = 1 };
        public static readonly MoveDef Clothesline = new MoveDef { Name = "Clothesline", Kind = MoveKind.Strike,   HitFrame = 11, Stat = MoveStat.Power,    Value = 5, Debt = 3 };
        public static readonly MoveDef Grapple     = new MoveDef { Name = "Grapple",     Kind = MoveKind.RestHold, HitFrame = 7,  Stat = MoveStat.Stamina,  Value = 1, Debt = 0 };
        public static readonly MoveDef Slam        = new MoveDef { Name = "Slam",        Kind = MoveKind.Slam,     HitFrame = 27, Stat = MoveStat.Power,    Value = 6, Debt = 5 };
        public static readonly MoveDef Dropkick    = new MoveDef { Name = "Dropkick",    Kind = MoveKind.Aerial,   HitFrame = 9,  Stat = MoveStat.Speed,    Value = 6, Debt = 4 };
        public static readonly MoveDef Taunt       = new MoveDef { Name = "Taunt",       Kind = MoveKind.Taunt,    HitFrame = 12, Stat = MoveStat.Charisma, Value = 3, Debt = 0 };
        /// <summary>Finisher: the wrestler's own finisher name is shown, the move id stays "Finisher".</summary>
        public static readonly MoveDef Finisher    = new MoveDef { Name = FinisherMoveId, Kind = MoveKind.Finisher, HitFrame = 41, Stat = MoveStat.Power, Value = 8, Debt = 8 };

        public static readonly MoveDef[] Regular = { Punch, Kick, Clothesline, Grapple, Slam, Dropkick, Taunt };
        /// <summary>The moves the pose library (moves.json) covers. Chain moves and the Forearm are NOT in it yet:
        /// the renderer falls back to an existing sequence for them (see ChainCatalogFallback).</summary>
        public static IEnumerable<MoveDef> All { get { foreach (var m in Regular) yield return m; yield return Finisher; } }

        // ---- chain wrestling (docs/match_structure_research.md). Low value (0-3), no selling debt: never near-falls.
        // Hit frames match the sequence each one falls back to for now (Grapple 7, Slam 27, Clothesline 11, Taunt 12).
        public static readonly MoveDef LockUp        = new MoveDef { Name = "Lock-Up",       Kind = MoveKind.Chain, HitFrame = 7,  Stat = MoveStat.Power,    Value = 1, Debt = 0 };
        public static readonly MoveDef CleanBreak    = new MoveDef { Name = "Clean Break",   Kind = MoveKind.Chain, HitFrame = 12, Stat = MoveStat.Charisma, Value = 1, Debt = 0 };
        public static readonly MoveDef SideHeadlock  = new MoveDef { Name = "Side Headlock", Kind = MoveKind.Chain, HitFrame = 7,  Stat = MoveStat.Power,    Value = 2, Debt = 0 };
        public static readonly MoveDef Wristlock     = new MoveDef { Name = "Wristlock",     Kind = MoveKind.Chain, HitFrame = 7,  Stat = MoveStat.Stamina,  Value = 2, Debt = 0 };
        public static readonly MoveDef ShoulderBlock = new MoveDef { Name = "Shoulder Block", Kind = MoveKind.Chain, HitFrame = 11, Stat = MoveStat.Power,   Value = 2, Debt = 0 };
        public static readonly MoveDef ArmDrag       = new MoveDef { Name = "Arm Drag",      Kind = MoveKind.Chain, HitFrame = 27, Stat = MoveStat.Speed,    Value = 3, Debt = 0 };
        public static readonly MoveDef HipToss       = new MoveDef { Name = "Hip Toss",      Kind = MoveKind.Chain, HitFrame = 27, Stat = MoveStat.Speed,    Value = 3, Debt = 0 };
        public static readonly MoveDef Standoff      = new MoveDef { Name = "Standoff",      Kind = MoveKind.Chain, HitFrame = 12, Stat = MoveStat.Charisma, Value = 0, Debt = 0 };
        /// <summary>Strong Style forearm (StrikeExchange). Open hand / forearm, not a closed fist.</summary>
        public static readonly MoveDef Forearm       = new MoveDef { Name = "Forearm",       Kind = MoveKind.Strike, HitFrame = 7, Stat = MoveStat.Toughness, Value = 2, Debt = 0 };

        public static readonly MoveDef[] Chain = { LockUp, CleanBreak, SideHeadlock, Wristlock, ShoulderBlock, ArmDrag, HipToss, Standoff };
        /// <summary>The chain links a holder can pick (lock-ups, breaks and standoffs are structural).</summary>
        public static readonly MoveDef[] ChainLinks = { SideHeadlock, Wristlock, ShoulderBlock, ArmDrag, HipToss };
        // ---- sequences (docs/sequential_wrestling_research.md): the position graph's links and the named counters.
        // Hit frames = their sequences in ExtraMoves (a test asserts they match).
        public static readonly MoveDef IrishWhip       = new MoveDef { Name = "Irish Whip",        Kind = MoveKind.Chain,    HitFrame = 15, Stat = MoveStat.Power,     Value = 2, Debt = 0 };
        public static readonly MoveDef CornerWhip      = new MoveDef { Name = "Corner Whip",       Kind = MoveKind.Chain,    HitFrame = 15, Stat = MoveStat.Power,     Value = 2, Debt = 0 };
        public static readonly MoveDef HeadlockTakeover = new MoveDef { Name = "Headlock Takeover", Kind = MoveKind.RestHold, HitFrame = 13, Stat = MoveStat.Stamina,   Value = 1, Debt = 0 };
        public static readonly MoveDef ArmWringer      = new MoveDef { Name = "Arm Wringer",       Kind = MoveKind.Chain,    HitFrame = 9,  Stat = MoveStat.Stamina,   Value = 2, Debt = 0 };
        public static readonly MoveDef Waistlock       = new MoveDef { Name = "Waistlock",         Kind = MoveKind.Chain,    HitFrame = 9,  Stat = MoveStat.Speed,     Value = 2, Debt = 0 };
        public static readonly MoveDef Snapmare        = new MoveDef { Name = "Snapmare",          Kind = MoveKind.Chain,    HitFrame = 13, Stat = MoveStat.Speed,     Value = 3, Debt = 0 };
        public static readonly MoveDef Leapfrog        = new MoveDef { Name = "Leapfrog",          Kind = MoveKind.Chain,    HitFrame = 7,  Stat = MoveStat.Speed,     Value = 2, Debt = 0 };
        public static readonly MoveDef DropDown        = new MoveDef { Name = "Drop-Down",         Kind = MoveKind.Chain,    HitFrame = 3,  Stat = MoveStat.Speed,     Value = 1, Debt = 0 };
        public static readonly MoveDef DropToeHold     = new MoveDef { Name = "Drop Toe Hold",     Kind = MoveKind.Chain,    HitFrame = 8,  Stat = MoveStat.Speed,     Value = 3, Debt = 0 };
        public static readonly MoveDef PushOff         = new MoveDef { Name = "Push Off",          Kind = MoveKind.Chain,    HitFrame = 7,  Stat = MoveStat.Power,     Value = 2, Debt = 0 };
        public static readonly MoveDef Headscissors    = new MoveDef { Name = "Headscissors",      Kind = MoveKind.Chain,    HitFrame = 11, Stat = MoveStat.Speed,     Value = 3, Debt = 0 };
        public static readonly MoveDef Duck            = new MoveDef { Name = "Duck",              Kind = MoveKind.Chain,    HitFrame = 3,  Stat = MoveStat.Speed,     Value = 1, Debt = 0 };
        public static readonly MoveDef Sidestep        = new MoveDef { Name = "Sidestep",          Kind = MoveKind.Chain,    HitFrame = 7,  Stat = MoveStat.Speed,     Value = 1, Debt = 0 };
        public static readonly MoveDef Lariat          = new MoveDef { Name = "Lariat",            Kind = MoveKind.Strike,   HitFrame = 11, Stat = MoveStat.Power,     Value = 4, Debt = 2 };
        public static readonly MoveDef GutKick         = new MoveDef { Name = "Gut Kick",          Kind = MoveKind.Strike,   HitFrame = 9,  Stat = MoveStat.Speed,     Value = 2, Debt = 0 };
        public static readonly MoveDef CornerChops     = new MoveDef { Name = "Corner Chops",      Kind = MoveKind.Strike,   HitFrame = 6,  Stat = MoveStat.Toughness, Value = 2, Debt = 0 };
        public static readonly MoveDef Stomp           = new MoveDef { Name = "Stomp",             Kind = MoveKind.Strike,   HitFrame = 8,  Stat = MoveStat.Power,     Value = 2, Debt = 0 };
        public static readonly MoveDef CornerSplash    = new MoveDef { Name = "Corner Splash",     Kind = MoveKind.Strike,   HitFrame = 13, Stat = MoveStat.Power,     Value = 5, Debt = 3 };
        public static readonly MoveDef BigBoot         = new MoveDef { Name = "Big Boot",          Kind = MoveKind.Strike,   HitFrame = 8,  Stat = MoveStat.Toughness, Value = 5, Debt = 3 };
        public static readonly MoveDef Superkick       = new MoveDef { Name = "Superkick",         Kind = MoveKind.Strike,   HitFrame = 10, Stat = MoveStat.Speed,     Value = 5, Debt = 3 };
        public static readonly MoveDef Enzuigiri       = new MoveDef { Name = "Enzuigiri",         Kind = MoveKind.Strike,   HitFrame = 10, Stat = MoveStat.Speed,     Value = 5, Debt = 3 };
        public static readonly MoveDef KneeStrike      = new MoveDef { Name = "Knee Strike",       Kind = MoveKind.Strike,   HitFrame = 7,  Stat = MoveStat.Speed,     Value = 5, Debt = 3 };
        public static readonly MoveDef Spinebuster     = new MoveDef { Name = "Spinebuster",       Kind = MoveKind.Slam,     HitFrame = 17, Stat = MoveStat.Power,     Value = 6, Debt = 5 };
        public static readonly MoveDef BackBodyDrop    = new MoveDef { Name = "Back Body Drop",    Kind = MoveKind.Slam,     HitFrame = 9,  Stat = MoveStat.Power,     Value = 5, Debt = 4 };
        public static readonly MoveDef Ddt             = new MoveDef { Name = "DDT",               Kind = MoveKind.Slam,     HitFrame = 17, Stat = MoveStat.Speed,     Value = 6, Debt = 5 };
        public static readonly MoveDef GermanSuplex    = new MoveDef { Name = "German Suplex",     Kind = MoveKind.Slam,     HitFrame = 19, Stat = MoveStat.Power,     Value = 7, Debt = 6 };
        public static readonly MoveDef BackSuplex      = new MoveDef { Name = "Back Suplex",       Kind = MoveKind.Slam,     HitFrame = 15, Stat = MoveStat.Power,     Value = 6, Debt = 5 };
        public static readonly MoveDef Cutter          = new MoveDef { Name = "Cutter",            Kind = MoveKind.Slam,     HitFrame = 9,  Stat = MoveStat.Speed,     Value = 6, Debt = 5 };
        public static readonly MoveDef ElbowDrop       = new MoveDef { Name = "Elbow Drop",        Kind = MoveKind.Aerial,   HitFrame = 14, Stat = MoveStat.Power,     Value = 4, Debt = 2 };
        public static readonly MoveDef Moonsault       = new MoveDef { Name = "Moonsault",         Kind = MoveKind.Aerial,   HitFrame = 33, Stat = MoveStat.Speed,     Value = 7, Debt = 6 };
        /// <summary>From the corner (near-fall stretch only): sit him on the top turnbuckle, climb up and suplex him off. The hit frame is its sequence's.</summary>
        public static readonly MoveDef Superplex       = new MoveDef { Name = "Superplex",         Kind = MoveKind.Slam,     HitFrame = 25, Stat = MoveStat.Power,     Value = 7, Debt = 6 };

        // ---- hardcore weapons (MatchSimulator.Hardcore.cs). The chair shot has its own sequence (ExtraMoves.ChairShot);
        // the table slam is wrestled as a slam and the presentation adds the table and the wreck sell.
        public static readonly MoveDef ChairShot = new MoveDef { Name = "Chair Shot", Kind = MoveKind.Strike, HitFrame = 17, Stat = MoveStat.Power, Value = 6, Debt = 4 };
        public static readonly MoveDef TableSlam = new MoveDef { Name = "Table Slam", Kind = MoveKind.Slam,   HitFrame = 27, Stat = MoveStat.Power, Value = 8, Debt = 5 };
        public static readonly MoveDef[] Weapons = { ChairShot, TableSlam };

        /// <summary>The sequence moves (position-graph links and named counters).</summary>
        public static readonly MoveDef[] Sequence =
        {
            IrishWhip, CornerWhip, HeadlockTakeover, ArmWringer, Waistlock, Snapmare, Leapfrog, DropDown, DropToeHold, PushOff,
            Headscissors, Duck, Sidestep, Lariat, GutKick, CornerChops, Stomp, CornerSplash, BigBoot, Superkick, Enzuigiri, KneeStrike,
            Spinebuster, BackBodyDrop, Ddt, GermanSuplex, BackSuplex, Cutter, ElbowDrop, Moonsault, Superplex,
        };

        /// <summary>Every in-ring move the sim can emit: All + Chain + Forearm + Sequence.</summary>
        public static IEnumerable<MoveDef> Everything
        {
            get
            {
                foreach (var m in All) yield return m;
                foreach (var m in Chain) yield return m;
                yield return Forearm;
                foreach (var m in Sequence) yield return m;
                yield return ChairShot;
            }
        }

        /// <summary>Which existing pose sequence each new move borrows until it gets its own (the renderer's fallback).</summary>
        public static string FallbackSequence(string name)
        {
            switch (name)
            {
                case "Lock-Up": case "Side Headlock": case "Wristlock": return Grapple.Name;
                case "Arm Drag": case "Hip Toss": return Slam.Name;
                case "Shoulder Block": return Clothesline.Name;
                case "Table Slam": return Slam.Name;
                case "Clean Break": case "Standoff": return Taunt.Name;
                case "Forearm": return Punch.Name;
                // Named signature animations (SignatureMoves) until moves.json has their own sequences.
                case "Powerbomb": case "Spinebuster": case "Suplex": case "Submission Takedown": return Slam.Name;
                case "Springboard": case "Moonsault": case "Crossbody": case "Elbow Drop": return Dropkick.Name;
                case "Lariat": return Clothesline.Name;
                case "Superkick": return Kick.Name;
                default: return name;
            }
        }

        public static MoveDef ByName(string name)
        {
            foreach (var m in Everything) if (m.Name == name) return m;
            foreach (var m in Weapons) if (m.Name == name) return m;
            return null;
        }

        /// <summary>Chain-link weights per archetype, in ChainLinks order: Side Headlock, Wristlock, Shoulder Block, Arm Drag, Hip Toss.</summary>
        public static int[] ChainWeights(Archetype a)
        {
            switch (a)
            {
                case Archetype.Powerhouse: return new[] { 30, 8, 30, 6, 8 };
                case Archetype.Technician: return new[] { 18, 34, 14, 14, 14 };
                case Archetype.HighFlyer:  return new[] { 8, 16, 8, 34, 26 };
                default:                   return new[] { 22, 8, 20, 18, 16 }; // Showman
            }
        }

        /// <summary>Move selection weights per archetype, in Regular order: Punch, Kick, Clothesline, Grapple, Slam, Dropkick, Taunt.</summary>
        public static int[] Weights(Archetype a)
        {
            switch (a)
            {
                case Archetype.Powerhouse: return new[] { 22, 8, 20, 12, 22, 4, 6 };
                case Archetype.Technician: return new[] { 14, 16, 10, 28, 18, 8, 4 };
                case Archetype.HighFlyer:  return new[] { 12, 22, 8, 10, 8, 30, 6 };
                default:                   return new[] { 22, 12, 18, 10, 10, 10, 18 }; // Showman
            }
        }

        /// <summary>The archetype's signature: a big move that reads as "their move" when hit at high momentum.</summary>
        public static MoveDef Signature(Archetype a)
        {
            switch (a)
            {
                case Archetype.Powerhouse: return Slam;
                case Archetype.Technician: return Slam;
                case Archetype.HighFlyer:  return Dropkick;
                default:                   return Clothesline;
            }
        }
    }

    /// <summary>
    /// Outside-the-ring moves. Kept OUT of MoveCatalog.All on purpose: the in-ring pose library and
    /// selling-debt rebuild only cover in-ring moves. Their Move events carry these names and hit frames,
    /// so the renderer can key pose sequences on them (falling back to a generic strike if missing).
    /// Outside spots add no selling debt (Match Quality's debt model is in-ring only).
    /// </summary>
    public static class OutsideCatalog
    {
        public static readonly MoveDef Plancha       = new MoveDef { Name = "Plancha",       Kind = MoveKind.Outside, HitFrame = 24, Stat = MoveStat.Speed, Value = 8, Debt = 0 };
        public static readonly MoveDef FloorStrike   = new MoveDef { Name = "Floor Strike",  Kind = MoveKind.Outside, HitFrame = 8,  Stat = MoveStat.Power, Value = 3, Debt = 0 };
        public static readonly MoveDef BarricadeWhip = new MoveDef { Name = "Barricade Whip", Kind = MoveKind.Outside, HitFrame = 20, Stat = MoveStat.Power, Value = 6, Debt = 0 };
        public static readonly MoveDef ApronSuplex   = new MoveDef { Name = "Apron Suplex",  Kind = MoveKind.Outside, HitFrame = 30, Stat = MoveStat.Power, Value = 7, Debt = 0 };

        public static readonly MoveDef[] All = { Plancha, FloorStrike, BarricadeWhip, ApronSuplex };

        public static MoveDef ByName(string name)
        {
            foreach (var m in All) if (m.Name == name) return m;
            return null;
        }
    }
}
