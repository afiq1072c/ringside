// Balance.cs: THE single home for every tuning constant in Ringside.
//
// Process rule: "Tuning happens via logs, not vibes." Every balance number lives
// here as a named const, grouped by system. Logic files never hardcode a tuning
// number. Change a value, run `dotnet test Tools/Ringside.Headless.sln` and
// `dotnet run --project Tools/MatchLogHarness`, read the output.
//
// Part of Ringside.Core (noEngineReferences = true): never reference UnityEngine.

namespace Ringside
{
    public static partial class Balance
    {
        /// <summary>Bump when constants change meaningfully so logs record which tuning produced them.</summary>
        public const int Version = 2;

        // =====================================================================
        // MATCH CLOCK
        // =====================================================================
        /// <summary>Real seconds per tick at 1x speed.</summary>
        public const double SecondsPerTick = 2.0;
        /// <summary>Earliest tick a match may end (150 ticks * 2s = 5:00).</summary>
        public const int MinMatchTicks = 150;
        /// <summary>Hard ceiling (210 ticks * 2s = 7:00). A finish is forced by here; there are no draws.</summary>
        public const int MaxMatchTicks = 210;
        // Each match rolls a target length per tier (TierStyles in Balance.Structure.cs); finish pressure builds after it.

        // Phase boundaries as fractions of the match's target length. The Opening phase is the feeling-out
        // beat plus the shine (beats: Balance.Structure.cs); the finish window is the near-fall stretch.
        public const double OpeningEndFraction = ShineEndFraction;
        public const double FinishWindowStartFraction = NearFallStretchFraction;

        // =====================================================================
        // MOMENTUM
        // =====================================================================
        public const double MomentumStart = 50.0;
        public const double MomentumMin = 0.0;
        public const double MomentumMax = 100.0;
        /// <summary>Points per tick that momentum decays toward 50. Paused during near-fall windows.</summary>
        public const double MomentumDecayPerTick = 0.5;
        /// <summary>Per-interaction momentum gain range (spec: small, 1 to 8).</summary>
        public const int MomentumShiftMin = 1;
        public const int MomentumShiftMax = 8;
        /// <summary>Defender loses this fraction of what the attacker gains on a hit.</summary>
        public const double DefenderLossFraction = 0.8;
        /// <summary>On a whiff/counter, the defender gains this fraction of the move's value.</summary>
        public const double CounterGainFraction = 0.6;
        /// <summary>Rubber band: extra gain per point the attacker trails by (keeps matches close).</summary>
        public const double RubberBandPerPointBehind = 0.04;
        /// <summary>Momentum lead that counts as "control" for phase detection.</summary>
        public const double ControlLeadThreshold = 15.0;

        // =====================================================================
        // STAT CAP MATH (hard rule): winProb = base + clamp(statDiff * k, -cap, +cap)
        // =====================================================================
        public const double WinProbBase = 0.5;
        /// <summary>k = cap / this: a 24-point stat gap saturates the tier's cap. (It was 50, which made a week of training worth
        /// almost nothing: +25 on every stat only reached 65%. Players could not feel their choices.)</summary>
        public const double StatGapForFullCap = 24.0;
        /// <summary>Tier-scaled caps on how much stats can shift a match. Index = tier.</summary>
        public static readonly double[] TierStatCap = { 0.30, 0.25, 0.20, 0.15 };
        /// <summary>
        /// How much of the match-level edge each individual tick roll receives. Calibrated so that
        /// the REALIZED match win rate (emergent from ~180 small rolls + rubber banding) lands on the
        /// formula's winProb. Tune with the TierWinRate tests, which print realized vs formula.
        /// </summary>
        public const double TickEdgeScale = 0.10;
        /// <summary>Per-tier multiplier on TickEdgeScale (the emergent win rate isn't perfectly linear in the cap). Index = tier.</summary>
        public static readonly double[] TierTickEdgeMultiplier = { 1.9, 1.62, 1.78, 1.5 };
        /// <summary>Weight of Speed difference in the initiative roll (who attacks this tick).</summary>
        public const double InitiativeSpeedWeight = 0.5;

        // =====================================================================
        // RNG SMOOTHING: streak breaker (hard rule)
        // =====================================================================
        /// <summary>N: breaker engages after this many  ticks won by one side.</summary>
        public const int StreakBreakerEngageAt = 6;
        /// <summary>M: breaker persists until the other side has won this many ticks.</summary>
        public const int StreakBreakerReleaseAfter = 3;
        /// <summary>Bias toward the trailing side while engaged (added to its tick win chance).</summary>
        public const double StreakBreakerBias = 0.22;
        /// <summary>Extra bias per tick the streak continues past N.</summary>
        public const double StreakBreakerEscalation = 0.15;
        /// <summary>Absolute guarantee: a side can never win more  ticks than this.</summary>
        public const int MaxConsecutiveTicks = 8;

        // =====================================================================
        // NEAR-FALLS AND FINISHERS
        // =====================================================================
        public const double NearFallMomentumThreshold = 65.0;
        public const double NearFallChance = 0.09;
        public const int NearFallCooldownTicks = 20;
        /// <summary>Ticks a near-fall window lasts (momentum decay paused inside it).</summary>
        public const int NearFallWindowTicks = 4;
        /// <summary>Defender momentum drop on a near-fall (the big move that set it up).</summary>
        public const double NearFallDefenderDrop = 10.0;
        /// <summary>Defender momentum gain on the kickout itself (the crowd lifts them).</summary>
        public const double KickoutMomentumGain = 6.0;

        public const double FinisherMomentumThreshold = 70.0;
        /// <summary>Per-tick finisher attempt chance once above the threshold, by phase.</summary>
        public const double FinisherChanceEarly = 0.04;
        public const double FinisherChanceFinishWindow = 0.22;
        /// <summary>Chance a finisher attempt gets countered, before the stat edge.</summary>
        public const double FinisherCounterBase = 0.22;
        /// <summary>Defender momentum drop when a finisher lands.</summary>
        public const double FinisherDefenderDrop = 22.0;
        /// <summary>Finisher pins only if defender momentum (after the drop) is below this.</summary>
        public const double PinThreshold = 30.0;
        /// <summary>Before MinMatchTicks a finisher can never pin (they kick out: drama, not a 3-minute match).</summary>
        public const bool NoPinsBeforeMinTicks = true;
        /// <summary>From the finish window on, the pin threshold rises by this much per tick (fatigue).</summary>
        public const double PinThresholdFatiguePerTick = 1.0;
        /// <summary>After the target length, finisher chance rises by this much per tick.</summary>
        public const double FinisherChanceFatiguePerTick = 0.10;
        /// <summary>After the target length, the finisher momentum threshold drops by this much per tick...</summary>
        public const double FinisherThresholdFatiguePerTick = 0.6;
        /// <summary>...down to this floor.</summary>
        public const double FinisherThresholdFloor = 58.0;
        /// <summary>Attacker momentum lost after the opponent kicks out of the finisher (frustration).</summary>
        public const double KickoutAttackerDrop = 10.0;
        /// <summary>Momentum surge for the defender on a finisher counter (reversal).</summary>
        public const double FinisherCounterSwing = 8.0;
        /// <summary>A missed big move is labelled a REVERSAL (vs a plain counter) with this chance.</summary>
        public const double ReversalChanceOnBigMiss = 0.25;
        /// <summary>Signature moves need this momentum and this gap since the wrestler's last one.</summary>
        public const double SignatureMomentum = 70.0;
        public const int SignatureCooldownTicks = 25;

        // =====================================================================
        // SELLING DEBT (feeds Match Quality "internal logic")
        // =====================================================================
        public const double RestHoldDebtRelief = 8.0;
        public const double DebtDecayPerQuietTick = 0.9;
        /// <summary>Above this debt, wrestlers favor rest holds (they sell the damage).</summary>
        public const double DebtRestHoldTrigger = 20.0;
        public const double DebtRestHoldWeightMultiplier = 2.5;
        /// <summary>Debt at the finish that zeroes the internal-logic base score. Matches end between about 55 and 115 (half of them near 85): at 60 that
        /// part of the rating was nearly always nothing, so no match could reach five stars and good selling went unnoticed.</summary>
        public const double DebtNormalizer = 120.0;

        // =====================================================================
        // TRAITS (effects stay small: traits differentiate, they don't decide)
        // =====================================================================
        public const double ComebackKidThreshold = 30.0;
        public const double ComebackKidGainMultiplier = 1.35;
        public const double GlassCannonDealMultiplier = 1.3;
        public const double GlassCannonTakeMultiplier = 1.3;
        /// <summary>Glass Cannon "should have paid off" if the match is at least this long with no payoff.</summary>
        public const int GlassCannonExpectedPayoffTicks = 170;
        public const double CrowdFavoriteCrowdThreshold = 60.0;
        public const double CrowdFavoriteGainBonus = 1.0;
        public const double IronWillPinThresholdReduction = 8.0;
        public const double ShowmanTauntMultiplier = 1.6;
        public const double VeteranDebtMultiplier = 0.7;
        public const double MentorChemistryBonus = 10.0;
        // Veteran-only pool (unlocked on a comeback climb; used from Milestone 2)
        public const double OldLionThreshold = 20.0;
        public const double OldLionGainMultiplier = 1.10;
        public const double RingGeneralFinisherChanceReduction = 0.25;

        // =====================================================================
        // TAG MATCHES
        // =====================================================================
        /// <summary>Legal wrestler looks for a tag below this momentum.</summary>
        public const double TagSeekMomentum = 46.0;
        /// <summary>Base per-tick chance to reach the corner while seeking a tag; chemistry adds to it.</summary>
        public const double TagChanceBase = 0.16;
        public const double TagChancePerChemistry = 0.0025;
        /// <summary>"Save the hot tag" strategy delays tagging until momentum is lower.</summary>
        public const double SaveHotTagSeekMomentum = 34.0;
        public const double StartStrongTagChanceBonus = 0.08;
        /// <summary>A tag is HOT if the outgoing wrestler spent at least this many ticks of their stint below HotTagLowMomentum.</summary>
        public const int HotTagMinLowTicks = 2;
        public const double HotTagLowMomentum = 42.0;
        public const double HotTagSurge = 18.0;
        /// <summary>Resting partners recover toward this momentum per tick.</summary>
        public const double ApronRecoveryTarget = 58.0;
        public const double ApronRecoveryPerTick = 0.6;
        public const double DoubleTeamBaseChance = 0.45;
        public const double DoubleTeamChancePerChemistry = 0.004;
        public const double DoubleTeamPinBonus = 8.0;
        public const int MinTicksBetweenTags = 8;

        // =====================================================================
        // INTERVENTIONS (optional, never required)
        // =====================================================================
        public const int PepTalkUses = 2;
        public const double PepTalkMomentum = 6.0;
        public const int CallFinishDurationTicks = 8;
        public const double CallFinishChanceBonus = 0.25;
        // The corner (docs/CORNER_DESIGN.md). Every effect is small, time-boxed and charge-limited: no corner input can win a match.
        /// <summary>"Go for the finish!": one call a match, in the finish window.</summary>
        public const int CallFinishUses = 1;
        /// <summary>"Fire up!" (kind PepTalk): extra momentum when behind on momentum, plus a short rally (initiative) window.</summary>
        public const double PepTalkBehindBonus = 3.0;
        public const int RallyTicks = 5;
        public const double RallyInitiativeBias = 0.08;
        /// <summary>"Watch the counter!" (kind Brace): one use, in the near-fall stretch while the opponent is building.
        /// The opponent's finisher-attempt chance is scaled down for a few ticks (it can still come, and still land).</summary>
        public const int BraceUses = 1;
        public const int BraceTicks = 8;
        public const double BraceFinisherChanceMultiplier = 0.5;
        /// <summary>"Go for the finish!" lights up only when your wrestler is within this much momentum of the finisher threshold.</summary>
        public const double CallFinishReadyMargin = 8.0;
        /// <summary>While a finish call is live, the finisher is this much harder to counter; while braced, this much easier.</summary>
        public const double CallFinishCounterReduction = 0.10;
        public const double BraceCounterBonus = 0.10;
        /// <summary>"Work the [part]!" (kind WorkPart): one use, while your wrestler controls the heat and a body part is targeted.</summary>
        public const int WorkPartUses = 1;
        public const int WorkPartTicks = 12;
        public const double WorkPartDamageMultiplier = 1.75;
        /// <summary>Once called, the body-part payoff caps (attempt, counter, pin, sell) are this much higher for the rest of the match.</summary>
        public const double WorkPartCapMultiplier = 1.3;
        /// <summary>Stances (kind Tactics): momentum a hit takes away, scaled per stance (dealt x taken). A stance change has a cooldown.</summary>
        public const double AggressiveLossDealt = 1.15, AggressiveLossTaken = 1.08;
        public const double DefensiveLossDealt = 0.88, DefensiveLossTaken = 0.90;
        public const int TacticsCooldownTicks = 6;
        /// <summary>Test bound: the greediest corner moves a match's win rate by at most this much.</summary>
        public const double CornerMaxWinShift = 0.12;

        // =====================================================================
        // TUTORIAL MATCH (first match: scripted-ish, still the real engine)
        // =====================================================================
        public const int TutorialNearFallTick = 80;
        public const int TutorialFinishTick = 140;
        /// <summary>Before this tick the tutorial leans toward team B (so A has something to come back from)...</summary>
        public const int TutorialComebackStartTick = 55;
        public const double TutorialEarlyBiasB = 0.08;
        /// <summary>...after it, toward team A.</summary>
        public const double TutorialLateBiasA = 0.14;
        /// <summary>Momentum the tutorial's scripted finisher is set up from.</summary>
        public const double TutorialFinishMomentum = 78.0;

        // =====================================================================
        // CROWD INTENSITY CHANNEL (one channel, four consumers)
        // crowd = baseCrowd(tier) * (0.4 + 0.3*volatility + 0.2*nearFallProximity + 0.1*rivalryHeat) * tierMultiplier
        // =====================================================================
        public static readonly double[] BaseCrowd = { 22.0, 55.0, 80.0, 100.0 };
        public static readonly double[] CrowdTierMultiplier = { 0.85, 0.95, 1.0, 1.05 };
        public const double CrowdWeightBase = 0.4;
        public const double CrowdWeightVolatility = 0.3;
        public const double CrowdWeightNearFall = 0.2;
        public const double CrowdWeightRivalry = 0.1;
        /// <summary>Ticks of momentum history used for volatility.</summary>
        public const int CrowdVolatilityWindow = 10;
        /// <summary>Average |momentum change| per tick that counts as fully volatile (1.0).</summary>
        public const double CrowdVolatilityFull = 5.0;
        /// <summary>Near-fall proximity fades to 0 over this many ticks after a near-fall/kickout/hot tag.</summary>
        public const int CrowdNearFallFadeTicks = 10;

        // =====================================================================
        // MATCH QUALITY: THE 5-STAR FORMULA
        // MatchQuality = clamp(PreMatchHype + InMatchPerformance, 1.0, 5.0)
        // =====================================================================
        public const double QualityMin = 1.0;
        // What is usual on each tier for each part of the score (share of its maximum), and how far it usually strays.
        // The sentence after a match names what was unusual for that level, not what is always low there.
        public static readonly double[] UsualLogic = { 0.49, 0.48, 0.51, 0.56 };
        public static readonly double[] UsualShape = { 0.51, 0.78, 0.79, 0.80 };
        public static readonly double[] UsualCrowd = { 0.13, 0.38, 0.59, 0.80 };
        public static readonly double[] UsualFinish = { 0.49, 0.63, 0.63, 0.63 };
        public static readonly double[] UsualNovelty = { 0.78, 0.91, 0.93, 0.94 };
        public const double LogicSpread = 0.21, ShapeSpread = 0.22, CrowdSpread = 0.06, FinishSpread = 0.27, NoveltySpread = 0.14;
        /// <summary>Spreads from the usual before a part of the match is worth naming.</summary>
        public const double WorthSaying = 0.5;
        public const double QualityMax = 5.0;
        // Pre-match hype (0 to 2.0)
        public const double HypeMax = 2.0;
        public const double HypeRivalryWeight = 0.7;
        public const double HypeStakesTitle = 0.6;
        public const double HypeStakesGrudge = 0.6;
        public const double HypeStakesTournamentLate = 0.4;
        public const double HypeStakesTournamentEarly = 0.2;
        public const double HypeStakesStandard = 0.0;
        public const double HypeCrowdWeight = 0.5;
        public const double HypeCareerMoment = 0.4;
        /// <summary>Something rides on an ordinary booking: the next title shot (a contender match), or a bonus, a scout, a home crowd.</summary>
        public const double HypeContender = 0.35, HypeOccasion = 0.15;
        // Better than its billing (0 to 1.2): the match nobody came for that they all talk about afterwards. The less was expected, the more it counts.
        public const double BeyondMax = 1.2, BeyondStory = 0.4, BeyondSurprise = 0.45, BeyondPerPoint = 0.7;
        /// <summary>What an ordinary match does in the ring on each tier: beyond this it counts.</summary>
        public static readonly double[] BeyondParByTier = { 1.05, 1.45, 1.6, 1.65 };
        /// <summary>At this much hype everyone expected something great, and nothing is a surprise any more.</summary>
        public const double BeyondNoSurpriseHype = 1.1;
        /// <summary>From this much it stole the show: the results and the news say so.</summary>
        public const double StoleTheShow = 0.7, StoleTheShowStars = 3.0;
        /// <summary>Weeks before it can be said again: early in a career nobody expects anything, and it would come every month.</summary>
        public const int StoleTheShowEveryWeeks = 8;
        // In-match performance (0 to 3.0)
        public const double PerformanceMax = 3.0;
        public const double InternalLogicMax = 0.6;
        public const double InternalLogicDebtWeight = 0.4;
        public const double CallbackBonus = 0.2;
        public const double TraitIgnoredPenalty = 0.2;
        public const double ShapeMax = 0.8;
        public const double ShapeSlopeWeight = 0.35;
        /// <summary>Volatility rise (finish minus opening, in momentum points/tick) that earns the full slope score.</summary>
        public const double ShapeSlopeFull = 2.0;
        /// <summary>Slope score multiplier when the middle phase isn't between opening and finish.</summary>
        public const double ShapeNonMonotonicFactor = 0.6;
        public const double NearFallValue = 0.15;
        public const int NearFallFullValueCount = 3;
        /// <summary>Near-falls after the 3rd (up to the cap) are worth this fraction of NearFallValue.</summary>
        public const double NearFallDiminishedFactor = 0.5;
        /// <summary>Each near-fall beyond the 4th subtracts this (kickout spam).</summary>
        public const double NearFallSpamPenalty = 0.05;
        public const int NearFallCap = 4;
        public const double CrowdInvestmentMax = 0.5;
        public const double CrowdInvestmentMeanWeight = 0.6;
        public const double CrowdInvestmentPeakWeight = 0.4;
        public const double FinishPayoffMax = 0.7;
        public const double FinishFinisherBonus = 0.3;
        public const double FinishFromNearFallBonus = 0.2;
        /// <summary>A near-fall/kickout within this many ticks before the finish makes it "out of a near-fall exchange".</summary>
        public const int FinishNearFallLookback = 15;
        public const double FinishComebackBonus = 0.2;
        public const int FinishComebackLookback = 10;
        public const double FinishCallbackBonus = 0.2;
        public const double FinishSquashPenalty = 0.3;
        public const double NoveltyMax = 0.4;
        public const double NoveltyDistinctTypesForFull = 8.0;
        public const double ChemistryBonus = 0.1;

        // =====================================================================
        // MONTE CARLO ODDS (Tale of the Tape)
        // =====================================================================
        public const int OddsSimulations = 200;

        // =====================================================================
        // HIGHLIGHTS REEL
        // =====================================================================
        public const int HighlightMax = 8;
        /// <summary>Single-tick momentum change (one wrestler) that qualifies as a "big swing" highlight.</summary>
        public const double HighlightMinSwing = 6.0;

        // =====================================================================
        // COMMENTARY
        // =====================================================================
        /// <summary>A template is not reused until this many other templates of its type have been used.</summary>
        public const int CommentaryNoRepeatWindow = 4;
        public const double CrowdHotThreshold = 70.0;
        public const double CrowdWarmThreshold = 40.0;
        /// <summary>Chance a clean big-move hit gets its own line (the rest is left to TickColor / other events).</summary>
        public const double CommentaryBigMoveChance = 0.55;
        /// <summary>Chance a routine small move gets a line.</summary>
        public const double CommentarySmallMoveChance = 0.08;
        public const double CommentaryCounterChance = 0.5;
        public const double CommentaryTagChance = 1.0;
        /// <summary>Minimum ticks between two "the crowd is on its feet" lines.</summary>
        public const int CommentaryCrowdCooldownTicks = 18;
        /// <summary>Chance a TickColor line is a rivalry line when the pair has a rivalry.</summary>
        public const double CommentaryRivalryColorChance = 0.25;
        /// <summary>Chance a TickColor line is a narrative (hometown/dream/taunt) line when one exists.</summary>
        public const double CommentaryNarrativeColorChance = 0.2;
        /// <summary>Tutorial: tick of the "watch the momentum bars" explanation and of the pep-talk prompt.</summary>
        public const int TutorialMomentumHintTick = 6;
        /// <summary>Big hits a loser must absorb for the "worn down" loss explanation.</summary>
        public const int CommentaryWornDownHits = 14;
    }
}
