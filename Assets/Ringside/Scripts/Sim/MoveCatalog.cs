using System.Collections.Generic;

namespace Ringside.Sim
{
    public enum MoveKind { Strike, RestHold, Slam, Aerial, Taunt, Finisher, Outside }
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
        public static IEnumerable<MoveDef> All { get { foreach (var m in Regular) yield return m; yield return Finisher; } }

        public static MoveDef ByName(string name)
        {
            foreach (var m in All) if (m.Name == name) return m;
            return null;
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
