// Balance.Career.cs: every career / world / fall / offer / contract / rivalry / title / marked-man /
// difficulty tuning number. Same rule as Balance.cs: logic never hardcodes a tuning number.
// Tune with `dotnet run --project Tools/CareerLogHarness -- 500 12345` and read the summary.
//
// Part of Ringside.Core (noEngineReferences = true): never reference UnityEngine.

namespace Ringside
{
    public static partial class Balance
    {
        /// <summary>Bump when career constants change meaningfully (logged by the career harness).</summary>
        public const int CareerVersion = 1;

        // =====================================================================
        // TIERS
        // =====================================================================
        public const int TierCount = 4;
        public const int MaxTier = 3;
        /// <summary>Base stat of an NPC opponent per tier (before spread).</summary>
        public static readonly int[] OpponentStatBase = { 38, 50, 61, 72 };
        /// <summary>Extra on every opponent at each level: below the top company two matches in three were won.</summary>
        public static readonly int[] OpponentEdge = { 0, 10, 10, 0 };
        /// <summary>± stat spread per tier. Tier 0 is LAWLESS: chaos opponents, wild variance.</summary>
        public static readonly int[] OpponentStatSpread = { 16, 8, 7, 6 };
        /// <summary>Training soft cap per tier (tier-gated training).</summary>
        public static readonly int[] TrainStatCap = { 60, 72, 86, 99 };
        /// <summary>How far under the tier's cap each type tops out, so the types end up different. Rows in Archetype
        /// order; columns Power, Speed, Toughness, Charisma, Stamina. Every row gives up the same total.</summary>
        public static readonly int[][] ArchetypeCapPenalty =
        {
            new[] { 0, 15, 0, 0, 8 },  // Powerhouse: slow, tires
            new[] { 8, 0, 0, 15, 0 },  // Technician: not a talker or a bruiser
            new[] { 15, 0, 8, 0, 0 },  // High-Flyer: light and breakable
            new[] { 0, 0, 15, 0, 8 },  // Showman: soft, tires
        };
        /// <summary>Share of that penalty in force at each tier: nothing at the start, all of it at the top, so the
        /// types grow apart as the career goes on and the early weeks are unchanged.</summary>
        public static readonly double[] ArchetypeCapPenaltyByTier = { 0, 0.33, 0.66, 1 };
        /// <summary>The most this type can train one stat at this tier.</summary>
        public static int ArchetypeCap(int tier, int archetype, int stat) =>
            TrainStatCap[tier] - (int)System.Math.Round(ArchetypeCapPenalty[archetype][stat] * ArchetypeCapPenaltyByTier[tier]);
        public const int StatMin = 1;
        public const int StatMax = 100;
        /// <summary>Tier crowd 0..100 (fed into hype avg popularity and crowd investment).</summary>
        public static readonly int[] TierPay = { 0, 150, 600, 2000 };
        /// <summary>Promoters pay veterans with history this much more ("the world remembers you").</summary>
        public const double VeteranPayMultiplier = 1.25;
        /// <summary>...and expect more: extra popularity lost per loss once the world remembers you.</summary>
        public const double VeteranExpectationLossPenalty = 0.5;

        // =====================================================================
        // PLAYER START (rookie)
        // =====================================================================
        public const int RookieStatBase = 40;
        public const int RookieArchetypeBias = 8;
        public const int RookieAge = 20;
        public const int StartConfidence = 50;
        public const int StartTitlePopularity = 50;

        // =====================================================================
        // WEEK / ACTIONS
        // =====================================================================
        public const int WeeksPerYear = 52;
        public const int TrainBaseGain = 3;
        /// <summary>Extra gain when a retired legend of yours is your trainer.</summary>
        public const int TrainLegendTrainerBonus = 1;
        public const int TrainMinGain = 1;
        /// <summary>Diminishing returns: full gain while at least this far below the tier cap, scaling down to the minimum.</summary>
        public const double TrainDiminishGap = 15.0;
        public static readonly int[] TrainCost = { 0, 50, 200, 600 };
        public const int TrainWear = 1;
        public const int TrainBrokeGainPenalty = 1;
        public const int RestWearRecovery = 18;
        public const int RehabWearRecovery = 28;
        public const int RehabInjuryWeeksReduction = 2;
        public const int RestConfidenceGain = 3;
        public const int PresenceCharismaGain = 1;
        public const int PresencePopularityGain = 3;
        /// <summary>Presence: tiny RNG (0..this) extra popularity.</summary>
        public const int PresencePopularityRng = 2;
        public const int PromoCalloutRivalry = 5;
        public const int DeclineWearRecovery = 5;
        public const int SkipTimeMaxWeeks = 8;
        public const int SkipTimeDefaultWeeks = 4;
        /// <summary>Quick-week policy: rest when wear is at or above this.</summary>
        public const int QuickWeekRestWear = 60;
        /// <summary>Non-fall choice events expire (safe option applied) after this many weeks.</summary>
        public const int EventExpiryWeeks = 2;
        public const int MaxPendingEvents = 4;
        /// <summary>Chance per week of a downtime flavor event.</summary>
        public const double FlavorEventChance = 0.18;
        public const int MaxNewsItems = 80;
        /// <summary>How many used news and event lines the save remembers so they do not come round again soon.</summary>
        public const int TextHistorySize = 600;
        /// <summary>Tier 2 sponsor events and tier 3 media events (added on top of the flavor roll).</summary>
        public const double SponsorEventChance = 0.06;
        public const int SponsorMoney = 500;
        public const int SponsorScrutinyConfidence = 2;
        public const double MediaEventChance = 0.06;
        public const int MediaPopularity = 2;
        public const int MediaConfidence = 2;
        public const int MaxMissedEvents = 60;

        // =====================================================================
        // POPULARITY / PRESTIGE / CONFIDENCE (per match)
        // =====================================================================
        public const int PopularityMin = 0;
        public const int PopularityMax = 100;
        /// <summary>No-spiral floor: popularity at the current tier never drops below this.</summary>
        public const int PopularityFloor = 5;
        public const double PopWin = 3.2;
        public const double PopLoss = 0.8;
        /// <summary>Popularity per star above StarsPivot (and minus per star below, for losses only on TV). 0.1 up with DebtNormalizer, so careers climb as fast as before.</summary>
        public const double PopPerStar = 1.4;
        public const double StarsPivot = 3.05;
        /// <summary>An ordinary match that was the talk of the night.</summary>
        public const int ConfidenceStoleTheShow = 3;
        /// <summary>Tier 3 MEDIA/EXPECTATIONS: losses cost popularity. Index = tier.</summary>
        public static readonly double[] PopLossPenalty = { 0.0, 0.0, 0.5, 1.5 };
        /// <summary>Tier 2 SPONSORS/SCRUTINY: a TV match at or below this many stars hurts ratings.</summary>
        public const double TvRatingsBadStars = 2.0;
        public const double TvRatingsGoodStars = 3.5;
        public const double TvRatingsPopSwing = 1.5;
        public const double BigShowMultiplier = 1.5;
        public const double TitleWinPopularity = 10;
        public const double TournamentWinPopularity = 10;

        public const double PrestigeMin = 0;
        public const double PrestigeFloor = 0;
        /// <summary>Prestige per win / loss by tier.</summary>
        public static readonly double[] PrestigeWin = { 1.0, 2.0, 3.0, 4.0 };
        public static readonly double[] PrestigeLoss = { 0.2, 0.4, 0.6, 0.8 };
        public const double PrestigePerStar = 0.8;
        public const double PrestigeTitleWin = 15;
        public const double PrestigeTournamentWin = 15;
        public const double PrestigeTitleDefense = 3;

        public const int ConfidenceMin = 0;
        public const int ConfidenceMax = 100;
        /// <summary>No-spiral hard floor.</summary>
        public const int ConfidenceFloor = 20;
        public const int ConfidenceWin = 4;
        public const int ConfidenceLoss = 5;
        /// <summary>Confidence adds this many stat points per 10 confidence above/below 50 (small).</summary>
        public const double ConfidenceStatPer10 = 0.5;

        // =====================================================================
        // NO SPIRALS: career streak-breaker
        // =====================================================================
        /// <summary>After this many straight losses the booker gives you a softer opponent.</summary>
        public const int CareerStreakBreakerAt = 3;
        /// <summary>Opponent stat reduction per loss past the threshold (stacks).</summary>
        public const int CareerStreakBreakerStatDrop = 8;
        public const int CareerStreakBreakerMaxDrop = 40;
        /// <summary>The same above the backyard: the booker helps less once it is a living.</summary>
        public const int CareerStreakBreakerMaxDropPro = 16;
        /// <summary>Losing streaks stop costing confidence/popularity after this many.</summary>
        public const int LosingStreakPenaltyCap = 3;
        /// <summary>Career-RNG breaker: after this many weeks with a bad roll (injury) the next roll is forced good.</summary>
        public const int CareerRngBadRollBreaker = 2;

        // =====================================================================
        // ADVANCEMENT
        // =====================================================================
        /// <summary>Popularity needed at tier T to get offers from tier T+1 (index = current tier).</summary>
        public static readonly int[] AdvancePopularity = { 40, 68, 60, 100 };
        /// <summary>Global prestige needed for offers from tier T (index = target tier).</summary>
        public static readonly double[] AdvancePrestige = { 0, 15, 55, 177 };
        /// <summary>Tier 3 requires a title or tournament win at tier 2.</summary>
        public const bool Tier3NeedsTier2Honor = true;
        /// <summary>Popularity at a tier when you debut there (first time / been there).</summary>
        public const int TierDebutPopularity = 15;
        public const int TierDebutPopularityBeenThere = 30;
        /// <summary>Popularity floor at the tier you land on after a fall / release.</summary>
        public const int FallLandingPopularity = 8;

        // =====================================================================
        // BEEN THERE (Anti-annoyance #4/#5)
        // =====================================================================
        /// <summary>Popularity/prestige gain multiplier while re-climbing a tier already reached (+45%, spec 40-60%).</summary>
        public const double BeenThereGainMultiplier = 1.45;
        /// <summary>Requirement multiplier on the second climb: the progress bar is VISIBLY SHORTER.</summary>
        public const double BeenThereRequirementMultiplier = 0.9;

        // =====================================================================
        // OFFERS
        // =====================================================================
        public const int MaxConcurrentOffers = 3;
        public const int OfferExpiryMinWeeks = 1;
        public const int OfferExpiryMaxWeeks = 2;
        /// <summary>Per-tier weekly roll for a contract offer from a qualifying promotion (index = offer tier).</summary>
        public static readonly double[] OfferRate = { 0.0, 0.55, 0.45, 0.40 };
        /// <summary>Weekly chance of a lateral same-tier offer (another promotion at your tier).</summary>
        public const double LateralOfferRate = 0.04;
        public static readonly int[] ContractWeeksMin = { 0, 8, 12, 16 };
        public static readonly int[] ContractWeeksMax = { 0, 14, 20, 26 };
        public const double TitleShotOfferRate = 0.06;
        public const int TitleShotCooldownWeeks = 10;
        /// <summary>Popularity at a tier that makes you the #1 contender.</summary>
        public static readonly int[] ContenderPopularity = { 18, 40, 45, 50 };
        public const double TagTitleShotOfferRate = 0.25;
        public const double OldRivalOfferRate = 0.18;
        /// <summary>An old rival resurfaces at most once in this many weeks (about twice a year), and not one met in the last of these.</summary>
        public const int OldRivalGapWeeks = 26, OldRivalAbsenceWeeks = 26;
        public const double ProveItOfferRate = 0.14;
        public const double LegendReturnsOfferRate = 0.06;
        public const int SafetyNetMaxTier = 1;
        /// <summary>The top two levels don't send their people to an indie hall for pocket money.</summary>
        public const int SpotShowMaxPlayerTier = 1;
        /// <summary>The spot show is a side job, not a second career: at most one every so many weeks.</summary>
        public const int SpotShowGapWeeks = 4;
        /// <summary>Short of this many training weeks' fees, the spot show pays double.</summary>
        public const int SpotShowBrokeWeeks = 4;
        /// <summary>A promo cut within this many weeks of the last is old news: the crowd gives this share of the popularity.</summary>
        public const int PromoFreshWeeks = 3;
        public const double PromoStaleShare = 0.25;

        // =====================================================================
        // CONTRACTS
        // =====================================================================
        /// <summary>At expiry the promotion re-offers if your popularity at the tier is at least this.</summary>
        public const int ReSignPopularity = 25;
        public const int ReSignMinWins = 2;
        public const int ReSignOfferWeeks = 2;
        public const double ContractBreakPrestigeHit = 4;
        public const int ContractBreakCooldownWeeks = 12;
        /// <summary>Contract length for the soft-landing deal after a fall/release.</summary>
        public const int SoftLandingContractWeeks = 10;

        // =====================================================================
        // MATCHES
        // =====================================================================
        public static readonly double[] TagMatchChance = { 0.0, 0.12, 0.22, 0.18 };
        public const int WearPerMatch = 4;
        public const int WearPerHardMatch = 3;
        public const int WearMax = 100;
        public const double InjuryBaseChance = 0.006;
        public const double InjuryPerWear = 0.0006;
        /// <summary>Tier 0 lawless: more injuries.</summary>
        public const double InjuryLawlessMultiplier = 1.4;
        /// <summary>A new wrestler cannot be hurt in the first weeks.</summary>
        public const int InjuryFreeWeeks = 8;
        /// <summary>After one injury the ring leaves you alone for this long, unless the body is worn out.</summary>
        public const int InjuryGapWeeks = 20;
        public const int InjuryWeeksMin = 2;
        public const int InjuryWeeksMax = 5;
        public const int InjuryStatPenalty = 5;
        /// <summary>A champion out this long or longer has to give the belt up.</summary>
        public const int InjuryVacateWeeks = 8;
        /// <summary>The send-off for a champion who defends once more before moving up.</summary>
        public const int FarewellPopularity = 5;
        public const double FarewellPrestige = 4;
        /// <summary>The first match of a career is the scripted-ish tutorial.</summary>
        public const bool TutorialFirstMatch = true;
        public const int HighlightCount = 8;
        /// <summary>Chance the weekly opponent is drawn from an existing rivalry (so meters build).</summary>
        public const double RivalryOpponentBias = 0.45;
        public const double RivalMeetChance = 0.12;
        /// <summary>The last this-many opponents sit out of the weekly opponent pick (match variety).</summary>
        public const int OpponentRecentAvoid = 3;
        /// <summary>This many meetings inside the window and a wrestler sits out until it passes.</summary>
        public const int OpponentMeetingsLimit = 3;
        public const int OpponentMeetingsWindow = 52;
        /// <summary>...unless that would leave fewer than this many to choose from.</summary>
        public const int OpponentChoiceFloor = 2;
        /// <summary>Meeting the rival after this long apart is a "rival returns" career moment.</summary>
        public const int RivalReturnGapWeeks = 20;
        /// <summary>Marked Man at Tier 3 (no tier above): opponents get this many stat points over the Tier 3 base.</summary>
        public const int MarkedManTopTierStatBonus = 8;

        // =====================================================================
        // RIVALRIES
        // =====================================================================
        public const int RivalryPerMeeting = 15;
        public const int RivalryTitleBonus = 10;
        public const int RivalryHandshake = 10;
        public const int RivalryMax = 100;
        public const int RivalryGrudgeAt = 100;
        public const double HandshakeEventChance = 0.25;
        public const int HandshakeEventMinMeter = 40;
        public const int BetrayalRivalryHeat = 40;
        /// <summary>Meetings after which a rivalry has "history" (chemistry bonus, old-rival content).</summary>
        public const int RivalryHistoryMeetings = 3;
        /// <summary>Career log: a rivalry beat is logged when the meter crosses a multiple of this.</summary>
        public const int RivalryLogStep = 50;

        // =====================================================================
        // TITLES
        // =====================================================================
        public const int TitlePrestigeStart = 50;
        public const int TitlePrestigeMin = 0;
        public const int TitlePrestigeMax = 100;
        public const int TitleDefenseGain = 5;
        public const int TitleDefenseGreatGain = 10;
        public const double TitleDefenseGreatStars = 4.0;
        public const int TitleWeakDefenseLoss = 5;
        public const double TitleWeakDefenseStars = 2.0;
        public const int TitleWeakDefenseOpponentPopularity = 30;
        /// <summary>Next champion after a vacated reign starts this much lower.</summary>
        public const int TitleVacatedStartPenalty = 10;
        public const int TitleDefenseIntervalWeeks = 5;
        public const int NpcTitleMatchIntervalWeeks = 5;

        // =====================================================================
        // MARKED MAN
        // =====================================================================
        public const int MarkedManStreak = 3;
        public const int MarkedManMatches = 2;
        public const int MarkedManWeeks = 4;
        public const int MarkedManOfferBlocks = 1;
        public const int MarkedManTierBonus = 1;

        // =====================================================================
        // TOURNAMENTS / CALENDAR
        // =====================================================================
        public const int BracketRounds = 3;
        public const int RoundRobinBlockMatches = 4;
        public const int RoundRobinFinalWins = 3;
        public const int CalendarTournamentPeriod = 40;
        public const int CalendarRoadToTitlePeriod = 24;
        public const int CalendarBigShowPeriod = 26;

        // =====================================================================
        // TAG PARTNER
        // =====================================================================
        public const int PartnerTrustStart = 50;
        public const int PartnerTrustWin = 8;
        public const int PartnerTrustLossNoTag = 12;
        public const int PartnerTrustLoss = 3;
        public const int PartnerBetrayalTrust = 15;
        public const int PartnerLoyalTrust = 85;
        public const double PartnerInjuryChance = 0.05;
        public const int PartnerInjuryWeeks = 6;
        public const int PartnerCarryReturnTrust = 15;
        public const double CarryArcPopularityBonus = 1.0;

        // =====================================================================
        // THE RIVAL (parallel arc, abstract)
        // =====================================================================
        public const double RivalProgressPerWeekMin = 0.5;
        public const double RivalProgressPerWeekMax = 2.5;
        public const double RivalClimbThreshold = 30;
        public const double RivalTitleChance = 0.015;
        public const double RivalManagerTauntChance = 0.05;
        public const int RivalStartPopularity = 30;
        /// <summary>The rival is a little better than the tier's base.</summary>
        public const int RivalStatBonus = 4;
        /// <summary>Chance the rival (same promotion) is the challenger for your title defense.</summary>
        public const double RivalTitleChallengeChance = 0.5;

        // =====================================================================
        // WORLD
        // =====================================================================
        public const int RosterPerPromotion = 8;
        public const int NpcMatchesPerPromotionPerWeek = 2;
        public const int NpcPopularityWin = 2;
        public const int NpcPopularityLoss = 1;
        public const double MarqueeChampionInjuredChance = 0.06;
        public const double MarqueeTournamentSlotChance = 0.12;
        public const double NpcRetireChance = 0.004;
        public const int NpcPopularityBase = 20;
        public const double NpcPopularityPerCharisma = 0.33;
        public const int ContenderListSize = 3;
        /// <summary>Matches (and no worse than one loss more than wins) before a backyard newcomer is in a title picture.</summary>
        public const int ProvenMatches = 4;
        /// <summary>An NPC win counts as an upset when the winner's stat average is this far below the loser's.</summary>
        public const double UpsetStatMargin = 5;
        /// <summary>Champion-injured marquee: chance to hit any promotion instead of the player's home promotion.</summary>
        public const double MarqueeAnyPromotionChance = 0.5;
        public const int ChampionInjuryExtraWeeks = 3;
        public const int TournamentSlotLookaheadWeeks = 3;
        public const int TvRatingStep = 2;
        /// <summary>Progress bar tops out here until the tier-2 title/tournament requirement is met.</summary>
        public const double ProgressCapWithoutHonor = 0.95;

        // =====================================================================
        // AGE + WEAR (the only two career clocks in v1)
        // =====================================================================
        public const int AgeDeclineStart = 35;
        public const int AgeDeclineFastStart = 40;
        /// <summary>Stat points lost per year (spread across stats) past 35 / 40.</summary>
        public const int AgeDeclinePerYear = 3;
        public const int AgeDeclineFastPerYear = 6;
        /// <summary>No spirals: age never drags a stat below this (an old lion still knows the moves).</summary>
        public const int AgeDeclineStatFloor = 40;

        // =====================================================================
        // FALL CYCLE (Anti-annoyance rules are HARD constraints)
        // =====================================================================
        /// <summary>Falls only happen at your peak: current tier == highest reached and at least this tier.</summary>
        public const int FallMinTier = 2;
        /// <summary>Weeks at peak before a fall can be rolled.</summary>
        public const int FallMinWeeksAtPeak = 30;
        /// <summary>Weekly fall chance once eligible (scaled by difficulty and wear).</summary>
        public const double FallChancePerWeek = 0.05;
        public const double FallWearChanceScale = 1.0;
        /// <summary>Guarantee: the fall arrives by this many weeks at peak (falls are content, not punishment).</summary>
        public const int FallMaxWeeksAtPeak = 70;
        /// <summary>Minimum weeks between one fall's resolution and the next fall roll.</summary>
        public const int FallMinSpacingWeeks = 95;
        /// <summary>Telegraph: foreshadow this many weeks before the full-screen fall event.</summary>
        public const int FallForeshadowWeeks = 2;
        public const int FallRestWeeks = 4;
        public const int FallSurgeryWeeks = 7;
        public const double FallRestWearKeep = 0.3;
        public const int FallSurgeryProtectWeeks = 26;
        public const double FallSurgeryInjuryMultiplier = 0.5;
        public const int FallFightThroughWeeks = 6;
        public const int FallFightThroughWear = 10;
        public const int FallFightThroughInjuryWeeks = 5;
        public const int FallScandalSuspensionWeeks = 3;
        public const int FallScandalConfidenceHit = 10;
        public const int FallScandalPopularityBonus = 10;
        public const double FallScandalPrestigeHit = 10;
        public const int FallScandalDenyWeeks = 4;
        public const int LegacyPerFall = 10;
        public const int LegacyPerTitle = 5;
        public const int LegacyPerTournament = 4;
        public const int LegacyPerGrudge = 3;
        /// <summary>Falls before the torch-pass cycle is offered.</summary>
        public const int TorchPassCycle = 3;

        // Stubborn veteran (declined the torch): escalating penalties per decline
        public const double StubbornAgeDeclinePerLevel = 0.5;
        public const double StubbornWearPerLevel = 0.25;

        // =====================================================================
        // COMEBACK IS A DIFFERENT GAME (second climb only)
        // =====================================================================
        public const int ProtegeStatStart = 35;
        public const double ProtegeGrowthPerWeek = 0.35;
        public const int ProtegeTrainBonus = 1;
        public const int ProtegeMaxStat = 70;

        // =====================================================================
        // MENTOR / LEGACY MODE
        // =====================================================================
        /// <summary>The next generation: points on every stat per point of the last one's legacy, capped.</summary>
        public const double LegacyStatBonusPerLegacy = 0.05;
        public const int LegacyStatBonusMax = 5;
        /// <summary>A protégé's training: one point for every few above a rookie's, capped.</summary>
        public const int ProtegePerStatBonus = 6;
        public const int ProtegeStatBonusMax = 4;
        /// <summary>No rookie starts closer to the backyard cap than this.</summary>
        public const int RookieRoomToTrain = 6;
        public const double LegacyPopularityPerLegacy = 0.2;
        public const int LegacyPopularityHeadStartMax = 12;

        // =====================================================================
        // FINAL MATCH ARC
        // =====================================================================
        public const int FinalRunMinAge = 34;
        public const int FinalRunMinLegacy = 40;
        public const int FinalRunWeeks = 4;

        // =====================================================================
        // DIFFICULTY (Forgiving / Standard / Harsh): index = (int)Difficulty
        // =====================================================================
        public static readonly double[] DifficultyFallChance = { 0.6, 1.0, 1.5 };
        /// <summary>Popularity/prestige gain scale per difficulty (Forgiving, Standard, Harsh): the pace of the climb.</summary>
        public static readonly double[] DifficultyGain = { 1.15, 1.0, 0.85 };
        public static readonly double[] DifficultyComebackBonus = { 1.15, 1.0, 0.85 };
        /// <summary>Multiplier on opponent stat spread (RNG variance).</summary>
        public static readonly double[] DifficultyVariance = { 0.7, 1.0, 1.3 };
        public static readonly double[] DifficultyInjury = { 0.7, 1.0, 1.3 };
    }
}
