using System;
using System.Collections.Generic;

namespace Ringside.Sim
{
    public enum Archetype { Powerhouse, Technician, HighFlyer, Showman }

    public enum Trait
    {
        None,
        ComebackKid, GlassCannon, CrowdFavorite, IronWill, Showman, Veteran, Mentor,
        // Veteran pool: only offered on a comeback climb (Milestone 2 gates this).
        OldLion, RingGeneral,
    }

    public enum Stakes { Standard, Title, Grudge, TournamentEarly, TournamentLate }

    public enum FinishType { Pinfall, Submission }

    public enum TagStrategy { StartStrong, SaveHotTag }
    public enum TagFinishChoice { OwnFinisher, DoubleTeam }
    public enum Tactics { Balanced, Aggressive, Defensive }

    public enum Phase { Opening, Control, Comeback, NearFallWindow, FinishWindow }

    /// <summary>
    /// Where a wrestler is standing (Fire Pro-style outside action). Legal wrestlers start InRing;
    /// tag partners waiting in their corner are on the Apron. Pins and submissions only happen with
    /// both wrestlers InRing.
    /// </summary>
    public enum RingLocation { InRing = 0, Apron = 1, Floor = 2 }

    /// <summary>Immutable per-match view of a wrestler. Built from a WrestlerData template + career state.</summary>
    [Serializable]
    public sealed class WrestlerSnapshot
    {
        public string Name = "Wrestler";
        public Archetype Archetype = Archetype.Powerhouse;
        public int Power = 50, Speed = 50, Toughness = 50, Charisma = 50, Stamina = 50;
        public List<Trait> Traits = new List<Trait>();
        public string FinisherName = "Finisher";
        public FinishType FinisherType = FinishType.Pinfall;
        public int Popularity = 50;
        /// <summary>Partner chemistry 0..100 (tag matches).</summary>
        public int Chemistry = 50;
        // Narrative traits: surfaced in commentary, never mechanical.
        public string Hometown = "";
        public string Dream = "";
        public string Taunt = "";

        public bool Has(Trait t) => Traits != null && Traits.Contains(t);
        public double StatAverage => (Power + Speed + Toughness + Charisma + Stamina) / 5.0;

        public static WrestlerSnapshot Uniform(string name, int stat, Archetype a = Archetype.Powerhouse) =>
            new WrestlerSnapshot { Name = name, Archetype = a, Power = stat, Speed = stat, Toughness = stat, Charisma = stat, Stamina = stat };
    }

    /// <summary>Everything the simulator needs. Same config + same seed = identical match.</summary>
    [Serializable]
    public sealed class MatchConfig
    {
        public int Tier;                       // 0..3
        public Stakes Stakes = Stakes.Standard;
        public int RivalryMeter;               // 0..100
        public bool HasHistory;                // past meetings or rivalry (chemistry bonus)
        public bool CareerMomentFlag;          // first title shot, comeback, final match, tier debut, rival returns
        public string CareerMomentLabel = "";
        public int Seed;
        public List<WrestlerSnapshot> TeamA = new List<WrestlerSnapshot>();
        public List<WrestlerSnapshot> TeamB = new List<WrestlerSnapshot>();
        public TagStrategy[] Strategy = { TagStrategy.StartStrong, TagStrategy.StartStrong };
        public TagFinishChoice[] FinishChoice = { TagFinishChoice.OwnFinisher, TagFinishChoice.OwnFinisher };
        public string ArenaName = "";
        /// <summary>Scripted-ish first match: RNG biased toward a team A comeback, forced near-fall at
        /// Balance.TutorialNearFallTick, forced team A finish at Balance.TutorialFinishTick.</summary>
        public bool Tutorial;

        public bool IsTag => TeamA.Count == 2 && TeamB.Count == 2;

        public static MatchConfig Singles(WrestlerSnapshot a, WrestlerSnapshot b, int tier, int seed, Stakes stakes = Stakes.Standard)
        {
            var c = new MatchConfig { Tier = tier, Seed = seed, Stakes = stakes };
            c.TeamA.Add(a); c.TeamB.Add(b);
            return c;
        }

        public static MatchConfig Tag(WrestlerSnapshot a1, WrestlerSnapshot a2, WrestlerSnapshot b1, WrestlerSnapshot b2, int tier, int seed)
        {
            var c = new MatchConfig { Tier = tier, Seed = seed };
            c.TeamA.Add(a1); c.TeamA.Add(a2); c.TeamB.Add(b1); c.TeamB.Add(b2);
            return c;
        }

        /// <summary>Shallow copy with a different seed (wrestler snapshots are shared; the sim never mutates them).</summary>
        public MatchConfig WithSeed(int seed)
        {
            var c = (MatchConfig)MemberwiseClone();
            c.Seed = seed;
            c.TeamA = new List<WrestlerSnapshot>(TeamA);
            c.TeamB = new List<WrestlerSnapshot>(TeamB);
            c.Strategy = (TagStrategy[])Strategy.Clone();
            c.FinishChoice = (TagFinishChoice[])FinishChoice.Clone();
            return c;
        }

        public void Validate()
        {
            if (Tier < 0 || Tier > 3) throw new ArgumentOutOfRangeException(nameof(Tier));
            bool singles = TeamA.Count == 1 && TeamB.Count == 1;
            if (!singles && !IsTag) throw new ArgumentException("Matches are singles (1v1) or tag (2v2).");
        }
    }

    public enum MatchEventType
    {
        Tick, Interaction, MomentumChange, NearFall, Finisher, Kickout, Tag, HotTag, Pin, Submission,
        MatchEnd, CrowdIntensity, Move, Counter, Reversal, Comeback, Signature, TraitFired, DoubleTeam,
        PhaseChange, Intervention, StreakBreaker,
        // ---- outside-the-ring action (see MatchSimulator outside section / Balance.Outside.cs)
        /// <summary>A wrestler's RingLocation changed. Actor = slot, Value = (int)RingLocation, Detail = why
        /// ("rollout", "follow", "dive", "apron", "return", "tag").</summary>
        LocationChange,
        /// <summary>Actor (just hit by Target's big move) rolls out to the Floor to recover. Starts an outside sequence.</summary>
        RollOut,
        /// <summary>Plancha/tope onto the floor. Actor dives from InRing onto Target (Floor). Hit = connected; a miss is a crash.</summary>
        Dive,
        /// <summary>Strikes on the floor. Hit = Actor won the exchange; miss = Target blocked and fired back.</summary>
        FloorBrawl,
        /// <summary>Actor whips Target into the barricade (fence/guard rail). Hit = landed; miss = reversed.</summary>
        BarricadeWhip,
        /// <summary>Big move on the ring apron (both on the Apron). Hit = landed; miss = reversed.</summary>
        ApronSpot,
        /// <summary>Actor slides back into the ring. Value = the ref's count when they made it.</summary>
        ReturnToRing,
        /// <summary>The referee's count while a legal wrestler is outside. Value = count (1..Balance.OutsideCountMax).
        /// Emitted once per outside tick, before that tick's spot. It never reaches Balance.CountOutLimit.</summary>
        RefCount,
    }

    public static class MatchEventTypes
    {
        /// <summary>True for the outside-the-ring exchange events (the ones with a Move before them and a tick winner).</summary>
        public static bool IsOutsideSpot(MatchEventType t) =>
            t == MatchEventType.Dive || t == MatchEventType.FloorBrawl || t == MatchEventType.BarricadeWhip || t == MatchEventType.ApronSpot;

        /// <summary>True for any outside-the-ring event (spots, roll-outs, returns, the count, location changes).</summary>
        public static bool IsOutside(MatchEventType t) =>
            IsOutsideSpot(t) || t == MatchEventType.RollOut || t == MatchEventType.ReturnToRing || t == MatchEventType.RefCount || t == MatchEventType.LocationChange;
    }

    /// <summary>
    /// One entry of the event log. The log is the single source of truth: Match Quality,
    /// highlights, commentary and replays all read it. Flat struct-like class so it serializes cleanly.
    /// </summary>
    [Serializable]
    public sealed class MatchEvent
    {
        public int Index;
        public int Tick;
        public MatchEventType Type;
        /// <summary>Wrestler slot: 0,1 = team A wrestlers; 2,3 = team B wrestlers. -1 = none.</summary>
        public int Actor = -1;
        public int Target = -1;
        public double Value;
        public string MoveName = "";
        public int HitFrame;
        public bool Hit;
        public string Detail = "";
        /// <summary>Where Actor / Target stood when this event was emitted (InRing if no actor/target).
        /// LocationChange/RollOut/ReturnToRing are stamped AFTER the move (the new location).</summary>
        public RingLocation ActorLocation;
        public RingLocation TargetLocation;
        /// <summary>The referee's outside count when this event was emitted (0 = everyone legal is in the ring).</summary>
        public int RefCount;

        public override string ToString() =>
            $"[{Index}] t{Tick} {Type} a{Actor} t{Target} v{Value:0.##} {MoveName}{(HitFrame > 0 ? "@" + HitFrame : "")} {Detail}".TrimEnd();
    }

    [Serializable]
    public sealed class MatchResult
    {
        public int WinningTeam;        // 0 = A, 1 = B
        public int WinnerSlot;         // wrestler who scored the fall
        public int LoserSlot;
        public FinishType FinishType;
        public int Ticks;
        public double DurationSeconds;
        public bool ForcedFinish;      // hit the 7:00 ceiling (should be rare; logged for tuning)
        /// <summary>Tutorial match ended by its scripted finish (not a ceiling-forced finish).</summary>
        public bool TutorialScripted;
        /// <summary>The sim's selling debt when the match ended (Match Quality recomputes the same value from the log).</summary>
        public double FinalSellingDebt;
        public int Seed;
        public int MaxConsecutiveTicksBySide;
        /// <summary>Outside-the-ring sequences this match (each starts with a RollOut, ends when both legal wrestlers are back in).</summary>
        public int OutsideSequences;
        /// <summary>Highest referee count reached (never above Balance.OutsideCountMax).</summary>
        public int MaxRefCount;
        public List<MatchEvent> Events = new List<MatchEvent>();
        public List<double> CrowdSeries = new List<double>();
        public List<double>[] MomentumSeries = { new List<double>(), new List<double>(), new List<double>(), new List<double>() };
    }
}
