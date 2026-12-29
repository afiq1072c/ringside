using System;
using System.Collections.Generic;
using Ringside.Sim;
using Ringside.World;

// All MUTABLE career state lives here as plain [Serializable] classes with PUBLIC FIELDS ONLY,
// List<T> only (no Dictionary, no data properties, no polymorphic fields) so Unity's JsonUtility
// can serialize it. JsonUtility never writes null for nested classes, so "optional" sub-objects
// carry an Active flag or live in a 0/1-element list instead.

namespace Ringside.Career
{
    public enum Difficulty { Forgiving, Standard, Harsh }

    public enum ManagerFraming { NeverGoodEnough, LittleBrother, PromotersKid }

    public enum StatType { Power, Speed, Toughness, Charisma, Stamina }

    public enum CareerActionType
    {
        Train, Rest, Rehab, Presence, AcceptOffer, DeclineOffer, ResolveEvent, SkipTime,
        /// <summary>Comeback-only: take a protégé (Mentor opportunity).</summary>
        TakeProtege,
        /// <summary>Final Match arc: farewell tour / last title shot. Optional, repeatable.</summary>
        StartFinalRun,
    }

    public enum OfferKind { Contract, Booking }

    public enum BookingKind
    {
        None, IndieSpot, TitleShot, TagTitleShot, TournamentSlot, Grudge, OldRivalRematch, ProveItTitleShot, LegendReturns, DreamMatch,
    }

    public enum MatchKind { Singles, Tag, Title, Tournament, Grudge }

    public enum FallCycleType { Injury, Scandal, TorchPass }

    public enum FallStage { None, Foreshadowed, Presented }

    public enum CareerEventKind
    {
        Flavor, RivalHandshake, VeteranTrait, Sponsor, Media, RivalManagerTaunt, PartnerBetrayal, FinalMatchDecision, PromoterDinner, ExcursionOffer, ExcursionReturn,
        StableInvite, StableChallenge, YearGoal, FeudOpening, FeudAttack, FeudStakes, FeudLesson, FeudAftermath,
    }

    public enum MilestoneType { FirstTitle, HundredthMatch, FirstFiveStar, FirstGrudgeMatch, ComebackFromRetirement, Comeback }

    [Serializable]
    public sealed class InjuryState
    {
        public int WeeksRemaining;
        public int StatPenalty;
        public string Description = "";
    }

    /// <summary>
    /// The look picked on the new-career screen: indexes into the WrestlerLook palettes, so it saves as plain ints.
    /// Custom = false means "use the preset look (LookVariant)", which is what older saves get.
    /// </summary>
    [Serializable]
    public sealed class LookChoice
    {
        public bool Custom;
        public int Skin, Primary, Secondary, Hair;
        public int Head, Gear, Body;
        public bool CustomPads;
        public int Pads;

        public LookChoice Copy() => (LookChoice)MemberwiseClone();
    }

    /// <summary>The player's wrestler: template + all mutable career numbers.</summary>
    [Serializable]
    public sealed class WrestlerState
    {
        public string Id = "player";
        public string Name = "Rookie";
        public int LookVariant;
        /// <summary>Custom gear and colours from character creation (Custom = false: the preset look).</summary>
        public LookChoice Look = new LookChoice();
        /// <summary>Ring nickname picked at creation ("" = none), shown on the hub.</summary>
        public string Nickname = "";
        public Archetype Archetype = Archetype.Powerhouse;
        public int Power = 40, Speed = 40, Toughness = 40, Charisma = 40, Stamina = 40;
        public List<Trait> Traits = new List<Trait>();
        public string FinisherName = "Finisher";
        public FinishType FinisherType = FinishType.Pinfall;
        /// <summary>Named signature move ("" in older saves: filled from the archetype on load).</summary>
        public string SignatureName = "";
        /// <summary>Move names the player favors (the moveset picker; empty = the archetype's usual mix).</summary>
        public List<string> Favorites = new List<string>();
        /// <summary>What he goes for when ahead, hurt and late (Habits.Options). 0 = his own way, so old saves load unchanged.</summary>
        public int HabitAhead, HabitHurt, HabitLate;
        // Narrative traits (never mechanical)
        public string Hometown = "";
        public string Dream = "";
        public string Fear = "";
        public string Taunt = "";
        public int Chemistry = 50;

        public int Age = Balance.RookieAge;
        public int AgeWeeks;
        public int Tier;
        public int HighestTier;
        /// <summary>Popularity 0..100 per tier (index = tier). Count = Balance.TierCount.</summary>
        public List<int> TierPopularity = new List<int> { 0, 0, 0, 0 };
        public double Prestige;
        public int Confidence = Balance.StartConfidence;
        public int Wear;
        public int Legacy;
        public int Money;
        public InjuryState Injury = new InjuryState();
        public int SurgeryProtectWeeks;

        /// <summary>BEEN THERE flags: tiers this wrestler has reached (index = tier).</summary>
        public List<bool> BeenThere = new List<bool> { true, false, false, false };
        /// <summary>Weeks it took to first reach each tier from the previous (index = tier), and on re-climbs.</summary>
        public List<int> FirstClimbWeeks = new List<int> { 0, 0, 0, 0 };
        public List<int> ReClimbWeeks = new List<int> { 0, 0, 0, 0 };
        public int WeekEnteredTier;
        public int WeekTierStint;

        public int Matches, Wins, Losses;
        public int WinStreak, LosingStreak, TierWinStreak;
        public int FallsThisWrestler;
        public int StubbornLevel;
        public int TitlesWon;
        public double BestStars;

        public int Stat(StatType s)
        {
            switch (s)
            {
                case StatType.Power: return Power;
                case StatType.Speed: return Speed;
                case StatType.Toughness: return Toughness;
                case StatType.Charisma: return Charisma;
                default: return Stamina;
            }
        }

        public void SetStat(StatType s, int v)
        {
            v = Math.Max(Balance.StatMin, Math.Min(Balance.StatMax, v));
            switch (s)
            {
                case StatType.Power: Power = v; break;
                case StatType.Speed: Speed = v; break;
                case StatType.Toughness: Toughness = v; break;
                case StatType.Charisma: Charisma = v; break;
                default: Stamina = v; break;
            }
        }

        public double StatAverage() => (Power + Speed + Toughness + Charisma + Stamina) / 5.0;
        public int CurrentPopularity() => TierPopularity[Tier];
        public bool Has(Trait t) => Traits.Contains(t);
    }

    [Serializable]
    public sealed class InterventionRecord
    {
        public int Tick;
        public int Team;
        public string Kind = "";
        public int Arg;
    }

    /// <summary>Everything to show a match in Career History and replay it deterministically (config + seed + interventions).</summary>
    [Serializable]
    public sealed class MatchRecord
    {
        public int Index;
        public int Week;
        public int Tier;
        public string PromotionId = "";
        public string PlayerName = "";
        public string OpponentName = "";
        public string OpponentId = "";
        public MatchKind Kind;
        public Stakes Stakes;
        public string Label = "";
        public bool Won;
        public double Stars;
        public double DisplayStars;
        public int Seed;
        public FinishType Finish;
        public string FinishName = "";
        public MatchStory Story;
        public int Ticks;
        public List<int> Highlights = new List<int>();
        public List<InterventionRecord> Interventions = new List<InterventionRecord>();
        public MatchConfig Config = new MatchConfig();
        public bool TitleChanged;
        /// <summary>An ordinary match that was the talk of the night.</summary>
        public bool StoleTheShow;
        public bool Tutorial;
        /// <summary>What the player wore, so a replay shows the same wrestler (false in older saves).</summary>
        public bool HasPlayerLook;
        public LookChoice PlayerLook = new LookChoice();
        public int PlayerLookVariant;
    }

    [Serializable]
    public sealed class HeadToHeadEntry
    {
        public int Week;
        public int MatchIndex;
        public bool PlayerWon;
        public double Stars;
        public Stakes Stakes;
    }

    /// <summary>Rivalry meter 0..100 per pair (player vs one opponent) + lightweight head-to-head history.</summary>
    [Serializable]
    public sealed class RivalryRecord
    {
        public string OpponentId = "";
        public string OpponentName = "";
        public int Meter;
        public int Meetings;
        public int PlayerWins, PlayerLosses;
        public double BestStars;
        public int BestMatchIndex = -1;
        public int LastMatchIndex = -1;
        public int LastWeek;
        /// <summary>Meter hit 100: one-time Grudge Match is available.</summary>
        public bool GrudgeAvailable;
        public int GrudgesResolved;
        /// <summary>History flag (set after a grudge, a betrayal or 3+ meetings): drives chemistry + old-rival content.</summary>
        public bool HasHistory;
        public bool FromBetrayal;
        /// <summary>How their last match went: its story and what won it ("" = not a pin or a hold, or an older save).</summary>
        public MatchStory LastStory;
        public string LastFinish = "";
        public bool PlayerWonLast;
        public List<HeadToHeadEntry> History = new List<HeadToHeadEntry>();
    }

    [Serializable]
    public sealed class Contract
    {
        public bool Active;
        public string PromotionId = "";
        public int Tier;
        public int WeeksTotal;
        public int WeeksRemaining;
        public int PayPerWeek;
        public int StartWeek;
        public bool SoftLanding;
        public int WinsUnderContract;
    }

    [Serializable]
    public sealed class PromotionCooldown
    {
        public string PromotionId = "";
        public int UntilWeek;
    }

    /// <summary>An offer. Shows opponent + difficulty tier, NEVER odds.</summary>
    [Serializable]
    public sealed class Offer
    {
        public string Id = "";
        public OfferKind Kind;
        public BookingKind Booking;
        public string PromotionId = "";
        public string PromotionName = "";
        public int Tier;
        public int CreatedWeek;
        public int ExpiresWeek;
        public int ContractWeeks;
        public int Pay;
        public string OpponentId = "";
        public string OpponentName = "";
        /// <summary>Difficulty shown on the card (tier of the opposition), not odds.</summary>
        public int DifficultyTier;
        public Stakes Stakes;
        public bool IsTag;
        public bool IsSafetyNet;
        public bool IsReSign;
        /// <summary>A title shot won in a #1 contender match.</summary>
        public bool Earned;
        /// <summary>Special rules for a booked match (older saves: a normal one-fall match).</summary>
        public Ringside.Sim.MatchStipulation Stipulation;
        public string Headline = "";
        public string Description = "";
    }

    [Serializable]
    public sealed class EventOption
    {
        public string Label = "";
        public string ConsequencePreview = "";
    }

    /// <summary>
    /// FULL-SCREEN Fall presentation: TITLE ("THE KNEE"), prose, 2–3 options each with a consequence
    /// preview, framing line, first-fall line, confirmation required.
    /// </summary>
    [Serializable]
    public sealed class FallEvent
    {
        public string Id = "";
        public FallCycleType Type;
        public int Cycle;
        public int WeekPresented;
        public int FromTier;
        public string Title = "";
        public string Prose = "";
        public string FramingLine = "";
        public bool IsFirstFall;
        /// <summary>Shown on the first fall only: the fall is the point, not a punishment.</summary>
        public string FirstFallLine = "";
        public bool RequiresConfirmation = true;
        public string ConfirmationPrompt = "Are you sure?";
        public string MusicCue = "fall_sting";
        public List<EventOption> Options = new List<EventOption>();
        public int SafeOptionIndex;
    }

    [Serializable]
    public sealed class FallState
    {
        public FallStage Stage;
        public FallCycleType PendingType;
        public int DueWeek;
        public string ForeshadowLine = "";
        public int WeeksAtPeak;
        public int LastFallWeek = -1000;
        /// <summary>Fight-through / deny: the drop that was previewed arrives on this week.</summary>
        public bool DelayedDropActive;
        public int DelayedDropWeek;
        public FallCycleType DelayedDropType;
        public List<FallEvent> Presented = new List<FallEvent>();
        public List<FallCycleType> CycleHistory = new List<FallCycleType>();
    }

    /// <summary>Non-fall choice event (flavor events have one no-mechanic option).</summary>
    /// <summary>The running feud (CareerManager.Feud.cs).</summary>
    [Serializable]
    public sealed class FeudState
    {
        public bool Active;
        public string OpponentId = "";
        public string Name = "";
        public int Stage, Wins, Losses, Stakes, Count, LessonsTaken;
        public int LastMatchWeek, LastBeatWeek, EndedWeek;
        /// <summary>A scene is due and waits for a week without a story scene.</summary>
        public bool Waiting;
        /// <summary>Who a rematch was asked of, whether this feud is that rematch, and how the last one opened.</summary>
        public string RematchId = "", LastOpening = "";
        public bool Rematch;
        /// <summary>Who owes a favour (and from which week), and who was turned down.</summary>
        public string FriendId = "", GrudgeId = "";
        public int FriendWeek;
    }

    [Serializable]
    public sealed class CareerEvent
    {
        public string Id = "";
        public CareerEventKind Kind;
        public string Title = "";
        public string Text = "";
        public List<EventOption> Options = new List<EventOption>();
        public int SafeOptionIndex;
        public int CreatedWeek;
        public int ExpiresWeek;
        public string SubjectId = "";
    }

    [Serializable]
    public sealed class TitleReign
    {
        public string TitleId = "";
        public string TitleName = "";
        public int Tier;
        public int StartWeek;
        public int EndWeek = -1;
        public int Defenses;
        public int StartPrestige;
        public int PeakPrestige;
        public bool IsTag;
    }

    [Serializable]
    public sealed class MarkedManState
    {
        public bool Active;
        public int Tier;
        public int StartWeek;
        public int MatchesRemaining;
        public int OfferBlocksRemaining;
        public bool TriggeredThisStint;
    }

    [Serializable]
    public sealed class TagPartnerState
    {
        public bool Active;
        public string NpcId = "";
        public string Name = "";
        public int Trust = Balance.PartnerTrustStart;
        public int InjuredWeeks;
        public bool CarryArc;
        public bool LoyalRunOffered;
        public int Betrayals;
        public int SharedWins, SharedLosses;
    }

    /// <summary>The player's faction. All defaults = none, so older saves load unchanged.
    /// While Active is false, a filled member list is an invitation not yet answered.</summary>
    [Serializable]
    public sealed class StableState
    {
        public bool Active;
        public string Name = "";
        /// <summary>"" when the player leads.</summary>
        public string LeaderId = "";
        public bool PlayerLeads;
        /// <summary>The player's stablemates (the player is not listed).</summary>
        public List<string> MemberIds = new List<string>();
        public string RivalName = "";
        public List<string> RivalIds = new List<string>();
        /// <summary>0..100: how much the group still wants you.</summary>
        public int Standing;
        public int JoinedWeek;
        /// <summary>Week the last stable ended.</summary>
        public int LastWeek = -1000;
        public int Betrayals;
        public int LastAttackWeek = -1000;
        /// <summary>Who turned on you, walked out, or was walked out on, last.</summary>
        public string LastTurnName = "";
    }

    /// <summary>This year's goal at the top tier. All defaults = none, so older saves load unchanged.</summary>
    [Serializable]
    public sealed class GoalState
    {
        public bool Active;
        public string Kind = "";
        public int Progress, Target;
        public int EndWeek;
        public int NextOfferWeek;
        public int Completed;
    }

    [Serializable]
    public sealed class ProtegeState
    {
        public bool Active;
        public string Name = "";
        public Archetype Archetype;
        public double Power, Speed, Toughness, Charisma, Stamina;
        public int StartWeek;
        public string Hometown = "";
    }

    [Serializable]
    public sealed class HallOfFameEntry
    {
        public string Name = "";
        public string NpcId = "";
        public Archetype Archetype;
        public int Generation;
        public int RetiredWeek;
        public int Age;
        public int PeakTier;
        public int Legacy;
        public int Matches, Wins;
        public int Titles;
        public double BestStars;
        public List<string> NotableHistory = new List<string>();
        public List<Trait> Traits = new List<Trait>();
        /// <summary>What they looked like on the last night (false in older saves).</summary>
        public bool HasLook;
        public LookChoice Look = new LookChoice();
        public int LookVariant;
    }

    [Serializable]
    public sealed class MilestoneRecord
    {
        public MilestoneType Type;
        public int Week;
        public string Detail = "";
    }

    [Serializable]
    public sealed class CareerLogEntry
    {
        public int Week;
        public int Tier;
        public string Type = "";
        public string Detail = "";
        public override string ToString() => $"Week {Week} | Tier {Tier} | {Type} | {Detail}";
    }

    [Serializable]
    public sealed class TournamentState
    {
        public bool Active;
        public string Name = "";
        public string PromotionId = "";
        public int Tier;
        public bool RoundRobin;
        public int Round;
        public int Wins;
        public int Losses;
        public int MatchesPlayed;
        public bool InFinal;
    }

    /// <summary>A booked dream match: accepted this week, built up for a week, then the marquee match.</summary>
    [Serializable]
    public sealed class DreamMatchState
    {
        public bool Active;
        public string OpponentId = "";
        public string OpponentName = "";
        public int MatchWeek;
        public int Count;
        public int LastWeek = -1000;
    }

    [Serializable]
    public sealed class FinalRunState
    {
        public bool Active;
        public int WeeksRemaining;
        public int TimesStarted;
        public bool FinalMatchBooked;
    }

    /// <summary>The optional Young Lion phase. All defaults = off, so older saves load unchanged.</summary>
    [Serializable]
    public sealed class YoungLionState
    {
        public bool Active;
        public bool Graduated;
        public int Matches;
        public int Wins;
        public double Respect;
        public double TotalStars;
        /// <summary>The other rookie in the class: the dojo's own rivalry.</summary>
        public string ClassmateId = "";
        public int ClassmateWins;
    }

    [Serializable]
    public sealed class BookerState
    {
        /// <summary>The last week with something big in it.</summary>
        public int LastBigWeek;
        public int LastIdea = -1;
        public string SeriesOpponentId = "";
        public int SeriesWins;
        public int SeriesLosses;
    }

    [Serializable]
    public sealed class SeasonState
    {
        public bool Active;
        public int Number;
        public string Kind = "";
        public int Progress, Target;
        public int EndWeek;
        public int Tier;
        public int StartPopularity;
        /// <summary>A title match came up this season (no blame for missing a chance that never came).</summary>
        public bool HadChance;
        public int Met, Missed;
    }

    [Serializable]
    public sealed class EventTally
    {
        public string Key = "";
        public int Count;
        public int LastWeek;
    }

    [Serializable]
    public sealed class ExcursionState
    {
        public bool Active;
        public bool Done;
        public int EndWeek;
        public int Matches;
        public int Wins;
        public double TotalStars;
    }

    /// <summary>One save slot. Everything mutable about a career.</summary>
    [Serializable]
    public sealed class CareerSave
    {
        public int SaveVersion = SaveStore.CurrentVersion;
        public string CareerId = "";
        public int Seed;
        public int Week;
        public Difficulty Difficulty = Difficulty.Standard;
        public bool SimpleMode;
        public ManagerFraming Framing;
        public int Generation;
        public WrestlerState Player = new WrestlerState();
        public RivalState Rival = new RivalState();
        public WorldState World = new WorldState();
        public List<RivalryRecord> Rivalries = new List<RivalryRecord>();
        public List<MatchRecord> MatchHistory = new List<MatchRecord>();
        public List<string> NotableHistory = new List<string>();
        public List<MilestoneRecord> Milestones = new List<MilestoneRecord>();
        /// <summary>News and event lines used lately (TemplateComposer.History).</summary>
        public List<string> RecentText = new List<string>();
        /// <summary>Commentary lines said in this career, each once, the latest last (TemplateComposer.RemembersAll).</summary>
        public List<string> BoothHeard = new List<string>();
        public List<bool> TierIntroShown = new List<bool> { false, false, false, false };
        /// <summary>When each kind of cutscene last played (see <see cref="CutsceneCooldowns"/>).</summary>
        public List<SceneStamp> Scenes = new List<SceneStamp>();
        public int FallCycleCount;
        public FallState Fall = new FallState();
        public Contract Contract = new Contract();
        public string HomePromotionId = "";
        public List<PromotionCooldown> Cooldowns = new List<PromotionCooldown>();
        public List<Offer> Offers = new List<Offer>();
        public int NextId = 1;
        public List<TitleReign> TitleReigns = new List<TitleReign>();
        public string CurrentTitleId = "";
        public string CurrentTagTitleId = "";
        /// <summary>The belt still to be defended once before leaving for a bigger company.</summary>
        public string FarewellTitleId = "";
        public string FarewellTagTitleId = "";
        /// <summary>The manager's own school: how far it has grown, and who has come out of it.</summary>
        public int SchoolLevel;
        public int SchoolUpkeepWeek;
        /// <summary>Whose name is on the school: it stays through later generations.</summary>
        public string SchoolFounder = "";
        public List<string> SchoolGraduates = new List<string>();
        public int LastInjuryWeek = -1000;
        /// <summary>The big things money buys. The gym and the bath are the manager's and outlast a wrestler.</summary>
        public bool OwnsGymKit, OwnsIceBath, OwnsEntrance;
        public int LastTitleShotWeek = -1000;
        public int LastTagTitleShotWeek = -1000;
        public MarkedManState MarkedMan = new MarkedManState();
        public TagPartnerState Partner = new TagPartnerState();
        public StableState Stable = new StableState();
        public GoalState Goal = new GoalState();
        public ProtegeState Protege = new ProtegeState();
        public List<HallOfFameEntry> HallOfFame = new List<HallOfFameEntry>();
        public List<CareerEvent> Events = new List<CareerEvent>();
        public List<CareerLogEntry> History = new List<CareerLogEntry>();
        public TournamentState Tournament = new TournamentState();
        public FinalRunState FinalRun = new FinalRunState();
        public DreamMatchState Dream = new DreamMatchState();
        public YoungLionState YoungLion = new YoungLionState();
        public ExcursionState Excursion = new ExcursionState();
        public int BadRollStreak;
        public int VeteranTraitOffered;
        public bool ComebackPending;
        public int ComebackTargetTier;
        public bool IsComebackClimb;
        public bool TutorialDone;
        public bool FirstTitleShotTaken;
        public bool PostInjuryReturn;
        /// <summary>Promotion id whose next tournament you have a slot in (marquee "slot opens").</summary>
        public string TournamentInvite = "";
        /// <summary>THE SHOWDOWN (the climactic match with The Rival) has been played for the current Rival. Defaults false: old saves load unchanged.</summary>
        public bool ShowdownPlayed;
        /// <summary>Match-weeks at Tier 3 with The Rival there and no Showdown yet (the forced booking counts these).</summary>
        public int ShowdownWeeksReady;
        /// <summary>0 = not played, 1 = the player won it, -1 = the player lost it.</summary>
        public int ShowdownResult;
        public StoryState Story = new StoryState();
        public BookerState Booker = new BookerState();
        public SeasonState Season = new SeasonState();
        public int LastSentDownWeek = -1000;
        /// <summary>A popular wrestler in bad form: the next match decides whether they stay.</summary>
        public bool LastChance;
        /// <summary>The last week the backup spot show was on the desk.</summary>
        public int LastSpotShowWeek = -1000;
        public int LastPromoWeek = -1000;
        public int LastOldRivalWeek = -1000;
        public int LastTurnoverWeek = -1000, Turnovers;
        public FeudState Feud = new FeudState();
        /// <summary>The last week spent training (-1: never), for the reward for a picked booking.</summary>
        public int LastTrainedWeek = -1;
        public int CoachUntilWeek;
        public int PhysioReadyWeek;
        /// <summary>How often each small event has come, and when (see CareerManager.Variety).</summary>
        public List<EventTally> Tallies = new List<EventTally>();
    }
}
