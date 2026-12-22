using System;
using System.Collections.Generic;
using Ringside.Quality;
using Ringside.Sim;

namespace Ringside.Career
{
    /// <summary>New-career setup + runtime hooks (hooks are not saved).</summary>
    public sealed class CareerOptions
    {
        public int Seed = 12345;
        public Difficulty Difficulty = Difficulty.Standard;
        public bool SimpleMode;
        public ManagerFraming Framing = ManagerFraming.NeverGoodEnough;
        public string Name = "";
        public Archetype Archetype = Archetype.Powerhouse;
        public int LookVariant;
        /// <summary>Custom gear and colours (null = the preset look).</summary>
        public LookChoice Look;
        public string Nickname = "";
        public string Hometown = "Scranton";
        public string Dream = "main-event the Grand Dome";
        public string Fear = "ending up like his old man";
        public string Taunt = "beats his chest twice";
        public string FinisherName = "";
        /// <summary>Named signature move ("" = a default from the name and archetype).</summary>
        public string SignatureName = "";
        /// <summary>Starting trait picked on the new career screen (one of <see cref="StartingTraits.For"/>);
        /// None or a trait the archetype doesn't offer = the archetype default.</summary>
        public Trait StartingTrait = Trait.None;
        /// <summary>Start as a Young Lion (dojo phase) before the open career.</summary>
        public bool YoungLion;

        /// <summary>When true, a booked match pauses the week as <see cref="PendingMatch"/> until the UI calls CompleteMatch.
        /// When false (headless / simple mode) matches resolve immediately.</summary>
        public bool InteractiveMatches;

        /// <summary>Test hook: replace the 5-Star scorer (so tests never depend on the scorer's exact values).</summary>
        public Func<MatchConfig, MatchResult, QualityReport> QualityOverride;
        /// <summary>Test hook: replace the match simulation (default: MatchSimulator.RunToEnd).</summary>
        public Func<MatchConfig, MatchResult> SimOverride;
        /// <summary>Quick-week hook: how to answer a fall event (default: its SafeOptionIndex).</summary>
        public Func<FallEvent, int> FallPolicy;
        /// <summary>Quick-week hook: how to answer a non-fall event (default: its SafeOptionIndex).</summary>
        public Func<CareerEvent, int> EventPolicy;
    }

    /// <summary>One thing the player can do this week (every action advances the week).</summary>
    [Serializable]
    public sealed class CareerAction
    {
        public CareerActionType Type;
        public StatType Stat;
        public string OfferId = "";
        public string EventId = "";
        public int OptionIndex;
        public int Weeks;
        public string Label = "";
        public string Description = "";

        public static CareerAction Train(StatType s) => new CareerAction { Type = CareerActionType.Train, Stat = s, Label = "Train " + s };
        public static CareerAction Rest() => new CareerAction { Type = CareerActionType.Rest, Label = "Rest" };
        public static CareerAction Rehab() => new CareerAction { Type = CareerActionType.Rehab, Label = "Rehab" };
        public static CareerAction Presence() => new CareerAction { Type = CareerActionType.Presence, Label = "Presence" };
        public static CareerAction Accept(string id) => new CareerAction { Type = CareerActionType.AcceptOffer, OfferId = id, Label = "Accept offer" };
        public static CareerAction Decline(string id) => new CareerAction { Type = CareerActionType.DeclineOffer, OfferId = id, Label = "Decline offer" };
        public static CareerAction Resolve(string id, int option) => new CareerAction { Type = CareerActionType.ResolveEvent, EventId = id, OptionIndex = option, Label = "Choose" };
        public static CareerAction Skip(int weeks) => new CareerAction { Type = CareerActionType.SkipTime, Weeks = weeks, Label = "Skip " + weeks + " weeks" };
        public static CareerAction TakeProtege() => new CareerAction { Type = CareerActionType.TakeProtege, Label = "Take a protégé" };
        public static CareerAction StartFinalRun() => new CareerAction { Type = CareerActionType.StartFinalRun, Label = "Start the farewell run" };

        public override string ToString() => Label;
    }

    /// <summary>A booked match waiting for the UI to play it (MatchConfig + career context).</summary>
    public sealed class PendingMatch
    {
        public MatchConfig Config;
        public int Week;
        public int Tier;
        public string PromotionId = "";
        public string ArenaName = "";
        public string OpponentId = "";
        public string OpponentName = "";
        public string PartnerName = "";
        public MatchKind Kind;
        public Stakes Stakes;
        public string Label = "";
        public string TitleId = "";
        public bool IsTitleMatch;
        public bool PlayerIsChampion;
        public bool IsTag;
        /// <summary>The player picked this booking by hand (not a quick week).</summary>
        public bool PlayerChose;
        /// <summary>Booked during a quick week: it draws a little less.</summary>
        public bool IsQuick;
        public bool IsGrudge;
        public bool IsTournament;
        public bool IsFinalMatch;
        /// <summary>THE SHOWDOWN: the climactic meeting with The Rival (see ShowdownRules). The UI plays the cutscene around it.</summary>
        public bool IsShowdown;
        public bool IsBigShow;
        /// <summary>First career match: the UI runs the scripted-ish tutorial presentation.</summary>
        public bool IsTutorialMatch;
        public bool IsMarkedManMatch;
        public string CareerMomentLabel = "";
        public double AvgPopularity;
        public int OpponentPopularity;
        /// <summary>Tale of the Tape hype (MatchQualityScorer.ComputeHype).</summary>
        public HypeReport Hype = new HypeReport();
        internal string OfferId = "";
        internal BookingKind Booking;
        internal string RivalryKey = "";
        internal bool LegendMatch;
        public bool IsDreamMatch;
        public bool IsYoungLion;
        public bool IsExcursion;
    }

    [Serializable]
    public sealed class MissedEvent
    {
        public int Week;
        public string Kind = "";
        public string Text = "";
    }

    /// <summary>Progress to the next tier, for the career screen's progress bar.</summary>
    public sealed class TierProgress
    {
        public int CurrentTier;
        public int NextTier;
        /// <summary>0..1. Visibly SHORTER requirement on a second climb (BeenThere).</summary>
        public double Fraction;
        public int Popularity;
        public int PopularityRequired;
        public int PopularityRequiredFirstClimb;
        public double Prestige;
        public double PrestigeRequired;
        public bool NeedsHonor;
        public bool HasHonor;
        public bool BeenThere;
        /// <summary>The visible "Veteran's Resolve" indicator: re-climbing after a fall.</summary>
        public bool VeteransResolve;
        public double GainMultiplier = 1.0;
        public bool Qualified;
        public bool AtTop;
    }

    /// <summary>What happened this week (also streamed through OnLog).</summary>
    public sealed class WeekReport
    {
        public int Week;
        public CareerAction Action;
        public bool AwaitingMatch;
        public MatchRecord Match;
        public List<CareerLogEntry> Log = new List<CareerLogEntry>();
    }
}
