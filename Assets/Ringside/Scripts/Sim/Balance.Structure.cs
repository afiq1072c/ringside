// Balance.Structure.cs: the layout of a match (docs/match_structure_research.md).
//
// Every match follows one skeleton, "feeling out, shine, cut-off, heat, comeback, near-falls, finish":
// tick 1 is a collar-and-elbow lock-up, the feeling-out beat is chain wrestling (holds and counters),
// punches are saved for hope spots and the comeback, near-falls escalate (1, 2, 2.9) and are rationed
// by billing, the first finisher attempt is a tease in most matches, and the winning finisher comes straight
// out of a reversal, cut-off or counter. Tier decides how disciplined that layout is (TierStyles).
//
// Part of Ringside.Core (noEngineReferences = true): never reference UnityEngine.

namespace Ringside
{
    /// <summary>
    /// Per-beat move-mix multipliers, by move kind (MoveKind in Ringside.Sim). Big = extra multiplier for
    /// any move with value 5+ (clotheslines, slams, dropkicks), applied on top of the kind multiplier.
    /// </summary>
    public readonly struct MoveMix
    {
        public readonly double Strike, RestHold, Slam, Aerial, Taunt, Chain, Big;
        public MoveMix(double strike, double restHold, double slam, double aerial, double taunt, double chain, double big)
        { Strike = strike; RestHold = restHold; Slam = slam; Aerial = aerial; Taunt = taunt; Chain = chain; Big = big; }
    }

    /// <summary>
    /// How disciplined a tier's matches are. Same layout at every tier; the backyard is sloppy, the big
    /// promotion is NJPW: long chains, body-part work, forearm exchanges, fighting spirit, a protected finisher.
    /// </summary>
    public readonly struct TierStyle
    {
        public readonly string Model;
        /// <summary>Lock-up chains in the feeling-out beat (rolled in [min, max]).</summary>
        public readonly int ChainsMin, ChainsMax;
        /// <summary>Links per chain after the lock-up, before the Clean Break or Standoff.</summary>
        public readonly int ChainLinksMin, ChainLinksMax;
        /// <summary>Chance a chain ends in a Standoff (both reset in the middle) instead of a Clean Break at the ropes.</summary>
        public readonly double StandoffChance;
        /// <summary>Strike multiplier in the feeling-out beat (backyard punching is in character; Strong Style waits).</summary>
        public readonly double EarlyStrikeMultiplier;
        /// <summary>Strike multiplier in the shine (on top of the shine row of PhaseMoveMix).</summary>
        public readonly double ShineStrikeMultiplier;
        /// <summary>Extra miss chance on big moves (backyard botches).</summary>
        public readonly double BotchChance;
        /// <summary>Near-falls per match at standard billing (BillingNearFallCap and main-event bonus apply on top).</summary>
        public readonly int NearFallCap;
        /// <summary>Minimum ticks between two near-falls (indie near-falls come back to back).</summary>
        public readonly int NearFallCooldownTicks;
        /// <summary>Target match length in ticks. Kept inside SPEC's 150-210 window (5-7 minutes).</summary>
        public readonly int TargetTicksMin, TargetTicksMax;
        /// <summary>Forearm StrikeExchange beats (shine-to-heat cut-off and near-fall stretch).</summary>
        public readonly bool StrikeExchange;
        /// <summary>Once-per-wrestler FightingSpirit no-sell late in the match.</summary>
        public readonly bool FightingSpirit;
        /// <summary>Nobody kicks out of the true finisher (it can only be countered or escaped before impact).</summary>
        public readonly bool ProtectedFinisher;
        /// <summary>Technicians may finish with a submission on the worked body part.</summary>
        /// <summary>Hope spots per heat segment, at most.</summary>
        public readonly int MaxHopeSpots;
        /// <summary>Finisher kickouts (2.9) allowed per match.</summary>
        public readonly int FinisherKickoutsMax;
        /// <summary>Chance a Powerhouse/Showman takes one brash shot (shove, forearm, taunt) after a clean break.</summary>
        public readonly double BrashShotChance;

        public TierStyle(string model, int chainsMin, int chainsMax, int linksMin, int linksMax, double standoff,
                         double earlyStrike, double shineStrike, double botch, int nearFallCap, int nearFallCooldown,
                         int targetMin, int targetMax, bool strikeExchange, bool fightingSpirit, bool protectedFinisher,
                         int maxHopeSpots, int finisherKickouts, double brash)
        {
            Model = model; ChainsMin = chainsMin; ChainsMax = chainsMax; ChainLinksMin = linksMin; ChainLinksMax = linksMax;
            StandoffChance = standoff; EarlyStrikeMultiplier = earlyStrike; ShineStrikeMultiplier = shineStrike; BotchChance = botch;
            NearFallCap = nearFallCap; NearFallCooldownTicks = nearFallCooldown; TargetTicksMin = targetMin; TargetTicksMax = targetMax;
            StrikeExchange = strikeExchange; FightingSpirit = fightingSpirit; ProtectedFinisher = protectedFinisher;
            MaxHopeSpots = maxHopeSpots; FinisherKickoutsMax = finisherKickouts; BrashShotChance = brash;
        }
    }

    public static partial class Balance
    {
        // =====================================================================
        // STYLE BY TIER (index = tier). The doc's lengths (T0 110-140, T3 190-240) would break SPEC's
        // 150-210 tick window, so lengths are skewed per tier INSIDE that window instead.
        // =====================================================================
        public static readonly TierStyle[] TierStyles =
        {
            //            model                      chains links  stand  early shine botch nf cd   length    exch   spirit prot   hope fko brash
            new TierStyle("Backyard brawl",           1, 1,  0, 2,  0.20,  0.80, 1.20, 0.08, 1, 20, 152, 172, false, false, false, 2, 0, 0.45),
            new TierStyle("Indie spotfest",           1, 1,  2, 4,  0.70,  0.30, 0.70, 0.03, 4,  6, 156, 182, false, false, false, 4, 1, 0.30),
            new TierStyle("TV formula",               2, 2,  3, 5,  0.35,  0.15, 0.60, 0.01, 3, 10, 160, 195, false, false, false, 3, 1, 0.25),
            new TierStyle("Strong Style / King's Road", 2, 3, 4, 6, 0.40,  0.10, 0.45, 0.00, 4,  8, 170, 198, true,  true,  true,  3, 0, 0.20),
        };

        // =====================================================================
        // BILLING (inferred from MatchConfig: stakes, tier, rivalry, career moment)
        // =====================================================================
        /// <summary>Near-fall cap by billing (index = MatchBilling: Opener, Standard, MainEvent). Murphy: openers 1-2,
        /// standard 2-3, main events and title matches 3-5.</summary>
        public static readonly int[] BillingNearFallCap = { 2, 3, 5 };
        /// <summary>Main events add this to the tier's near-fall cap (then BillingNearFallCap clamps).</summary>
        public const int MainEventNearFallBonus = 2;
        /// <summary>Rivalry meter at or above this makes a match a main event.</summary>
        public const int MainEventRivalryMeter = 70;

        // =====================================================================
        // BEATS (fractions of the match's target length)
        // =====================================================================
        /// <summary>No new lock-up chain starts after this (the shine takes over).</summary>
        public const double FeelingOutMaxFraction = 0.14;
        /// <summary>The shine runs to here; the first control flip after it is the CutOff that starts the heat.</summary>
        public const double ShineEndFraction = 0.20;
        /// <summary>The comeback window opens here: the next time the heat defender wins a tick, they FireUp.</summary>
        public const double ComebackStartFraction = 0.60;
        /// <summary>The comeback's own cut-off (first tick the old heat side wins after this) starts the near-fall stretch.</summary>
        public const double NearFallStretchFraction = 0.75;
        /// <summary>If the comeback hasn't been cut off by here, the near-fall stretch starts anyway.</summary>
        public const double NearFallStretchForceFraction = 0.82;
        /// <summary>Last beat: the finish.</summary>
        public const double FinishBeatFraction = 0.95;

        // =====================================================================
        // PHASE MOVE-MIX TABLE (index = MatchBeat: FeelingOut, Shine, Heat, Comeback, NearFall, Finish)
        //                    Strike RestHold Slam Aerial Taunt Chain  Big
        // =====================================================================
        public static readonly MoveMix[] PhaseMoveMix =
        {
            new MoveMix(0.15, 1.0, 0.0, 0.0, 0.3, 1.0, 0.0),  // feeling out: chains only; strikes come from TierStyle.EarlyStrikeMultiplier
            new MoveMix(0.60, 0.6, 0.6, 1.2, 0.6, 2.0, 0.4),  // shine: arm drags, hip tosses, a dropkick, a first slam
            new MoveMix(1.00, 1.5, 1.0, 0.6, 0.8, 0.6, 0.8),  // heat: methodical holds and body-part work
            new MoveMix(2.00, 0.0, 1.2, 1.2, 0.5, 0.0, 1.5),  // comeback: strike combos, clotheslines, signature; NO holds
            new MoveMix(0.80, 0.3, 1.3, 1.3, 0.4, 0.0, 1.6),  // near-fall stretch: big moves trade back and forth
            new MoveMix(0.80, 0.2, 1.3, 1.3, 0.3, 0.0, 1.8),  // finish
        };
        /// <summary>The heat defender's moves during a hope spot: punches from the knees, a sunset flip, an arm drag.</summary>
        public static readonly MoveMix HopeSpotMoveMix = new MoveMix(2.0, 0.0, 0.4, 0.8, 0.0, 1.5, 0.5);

        // =====================================================================
        // CHAIN WRESTLING (feeling-out beat)
        // =====================================================================
        /// <summary>Weight of the capped stat edge in the lock-up (Power vs Power) and chain reversals.</summary>
        public const double ChainEdgeWeight = 2.0;
        /// <summary>Base chance the man in the hold reverses a chain link (Stamina for holds, Speed for takedowns).</summary>
        public const double ChainReverseBase = 0.34;
        /// <summary>Per link: chance the man in trouble reaches the ropes (ends the chain in a Clean Break).</summary>
        public const double ChainRopesChance = 0.12;
        /// <summary>Momentum a Clean Break gives the man who reached the ropes (Standoff gives nothing: Value 0).</summary>
        public const double CleanBreakGain = 1.0;
        /// <summary>Initiative bias for the side that won more feeling-out ticks, during the shine.</summary>
        public const double ShineInitiativeBias = 0.10;
        /// <summary>After ShineEndFraction, bias toward the side that hasn't been shining (the cut-off comes promptly).</summary>
        public const double CutOffInitiativeBias = 0.12;

        // =====================================================================
        // HEAT, HOPE SPOTS AND CUT-OFFS
        // =====================================================================
        /// <summary>The heat controller's bias on initiative and on its hit rolls (it wins most heat ticks).</summary>
        public const double HeatInitiativeBias = 0.22;
        public const double HeatHitBias = 0.10;
        /// <summary>Hope spot length in ticks (the defender's brief flash before the cut-off).</summary>
        public const int HopeSpotMinTicks = 1, HopeSpotMaxTicks = 3;
        /// <summary>Ticks between hope spots (a defender tick inside the gap is just a block).</summary>
        public const int HopeSpotMinGap = 9;
        /// <summary>Bias for the defender while a hope spot runs.</summary>
        public const double HopeSpotInitiativeBias = 0.22;
        public const double HopeSpotHitBias = 0.08;
        /// <summary>Hope spot over: bias for the controller until it cuts it off.</summary>
        public const double HopeSpotCutOffBias = 0.25;
        /// <summary>Chance a clean hope-spot hit becomes a quick roll-up for a one-count (once per match, budget permitting).</summary>
        public const double HopeSpotRollUpChance = 0.30;
        /// <summary>Tag matches: the heat side's quick tags (per tick, while its legal man is fresh)...</summary>
        public const double HeatQuickTagChance = 0.05;
        /// <summary>The shining team's swap before the cut-off (per tick, once).</summary>
        public const double TagShineChance = 0.20;
        /// <summary>Where the man in peril is stopped short of his corner (a share of the way from cut-off to hot tag),
        /// for a heat with one, two or three of them.</summary>
        public static readonly double[][] TagNearTagsAt = { new[] { 0.60 }, new[] { 0.40, 0.75 }, new[] { 0.28, 0.55, 0.82 } };
        public const double TagOneNearTagChance = 0.30, TagThreeNearTagChance = 0.25;
        /// <summary>The hot tag comes late, or the other side is ready for it and it does not turn the match.</summary>
        public const double TagHotLateChance = 0.20, TagHotFailChance = 0.18;
        public const double TagLateHotFraction = 0.70;
        /// <summary>Ticks before the fire-up can come after a snuffed hot tag.</summary>
        public const int TagStoppedTicks = 9;
        /// <summary>After the hot tag the other side is sometimes cut off from its own corner, for this many ticks.</summary>
        public const double TagSecondSpellChance = 0.30;
        public const int TagSecondSpellTicks = 24;
        /// <summary>The side in control has tagged by this point of its heat.</summary>
        public const double TagHeelTagAt = 0.20;
        /// <summary>The least the man in peril suffers before the hot tag, as a share of the match.</summary>
        public const double TagMinHeatFraction = 0.18;
        public const double TagNearTagShift = 2.0, CrowdPopNearTag = 0.6;
        /// <summary>Headless estimator: the crawl, the reach and the drag back.</summary>
        public const double EstNearTagSeconds = 3.5;
        /// <summary>Heat near-falls (a clear two) only from here, and only while they leave room in the cap.</summary>
        public const double HeatNearFallFromFraction = 0.40;

        // =====================================================================
        // COMEBACK
        // =====================================================================
        /// <summary>Momentum the heat defender gets on the FireUp (the no-sell, the stomp, the crowd clap).</summary>
        public const double FireUpSurge = 10.0;
        public const double ComebackInitiativeBias = 0.20;
        public const double ComebackHitBias = 0.08;
        /// <summary>The fire-up flurry: this many strikes in a row before anything else.</summary>
        public const int ComebackComboMin = 3, ComebackComboMax = 5;
        /// <summary>The comeback leans on its signature (on top of the comeback row's Big multiplier).</summary>
        public const double ComebackSignatureMultiplier = 1.5;
        /// <summary>Chance the comeback's signature (its peak) gets a near-fall (a clear two).</summary>
        public const double ComebackPeakNearFallChance = 0.7;

        // =====================================================================
        // NEAR-FALLS (counts: "1" roll-up, "2" clear two, "2.9" so close)
        // =====================================================================
        public const string CountOne = "1", CountTwo = "2", CountClose = "2.9";
        /// <summary>Near-fall chance on a big hit in the near-fall stretch (rationed by the cap).</summary>
        public const double NearFallChanceStretch = 0.20;
        /// <summary>A main event is not over before it has had this many near-falls in its last stretch (about its last two minutes):
        /// until then no finisher wins it and a big move is covered far more often, with less rest between the covers.</summary>
        public const int MainEventLateNearFalls = 2;
        public const double LateStretchFraction = 0.84;
        public const double NearFallChanceOwed = 0.6;
        public const int NearFallOwedCooldownTicks = 6;
        /// <summary>...but it does not wait for them past the target length plus this many ticks.</summary>
        public const int NearFallOwedOverrunTicks = 12;
        /// <summary>Crowd proximity level a near-fall puts on the crowd channel, by count.</summary>
        public const double CrowdNearFallLevelOne = 0.5, CrowdNearFallLevelTwo = 0.85, CrowdNearFallLevelClose = 1.0;

        // =====================================================================
        // FINISHER: RULE OF THREE
        // =====================================================================
        /// <summary>The winning finisher lands within this many ticks of its team's reversal, cut-off or counter.</summary>
        public const int FinishAfterTurnTicks = 2;
        /// <summary>After a finisher that was escaped, countered or kicked out of nobody tries one for this many ticks: the two trade an exchange
        /// or two first, so the counter has its moment before the end.</summary>
        public const int FinisherBreatherTicks = 5;
        /// <summary>Once every near-fall is used up, the next proper finisher opening is taken.</summary>
        public const double FinisherChanceSpent = 0.8;
        /// <summary>Moves the man off a hot tag gets to himself, and how much surer they are to land.</summary>
        public const int HotTagRunMoves = 3;
        public const double HotTagRunHitBonus = 0.25;
        /// <summary>Share of matches with no tease in them: the first finisher may be the last. Some of those are still countered,
        /// so about a third of all matches end on the first attempt, and the audience never knows which kind it is.</summary>
        public const double NoTeaseChance = 0.42;
        /// <summary>No tease yet this late: a forced tease (somebody has to have tried it before the ceiling finish).</summary>
        public const int ForcedTeaseTicksBeforeCeiling = 6;

        // =====================================================================
        // BODY-PART TARGETING (picked at the cut-off, worked in the heat)
        // =====================================================================
        /// <summary>Which body part each archetype works (index = Archetype; weights for Arm, Leg, Back, Neck).
        /// Powerhouses go after the back, Technicians the arm or the leg, High-Flyers and Showmen the neck.</summary>
        public static readonly double[][] BodyPartWeights =
        {
            new[] { 0.10, 0.15, 0.55, 0.20 }, // Powerhouse
            new[] { 0.45, 0.40, 0.05, 0.10 }, // Technician
            new[] { 0.10, 0.30, 0.20, 0.40 }, // HighFlyer
            new[] { 0.30, 0.10, 0.20, 0.40 }, // Showman
        };
        /// <summary>Damage per controller hit on the target: holds, strikes, big moves.</summary>
        public const double BodyPartHoldDamage = 2.0, BodyPartStrikeDamage = 1.0, BodyPartBigDamage = 3.0;
        /// <summary>Damage lowers the defender's chance to counter the finisher...</summary>
        public const double BodyPartCounterPerPoint = 0.003, BodyPartCounterMax = 0.08;
        /// <summary>...raises the finisher attempt chance...</summary>
        public const double BodyPartAttemptPerPoint = 0.002, BodyPartAttemptMax = 0.05;
        /// <summary>...and the pin / tap threshold.</summary>
        public const double BodyPartPinPerPoint = 0.12, BodyPartPinMax = 5.0;
        /// <summary>Selling: the damaged wrestler's momentum gains shrink by this per point (capped).</summary>
        public const double BodyPartSellPerPoint = 0.006, BodyPartSellMax = 0.18;

        // =====================================================================
        // TIER 3 (NJPW): STRIKE EXCHANGE, FIGHTING SPIRIT
        // =====================================================================
        /// <summary>Forearms traded in a StrikeExchange (alternating, one per tick) before one man drops.</summary>
        public const int StrikeExchangeMin = 3, StrikeExchangeMax = 7;
        /// <summary>Chance to stay up after a forearm (from the 3rd on): base + capped Toughness edge + momentum gap.</summary>
        public const double StrikeExchangeStayBase = 0.72;
        public const double StrikeExchangeMomentumWeight = 0.004;
        /// <summary>Momentum the man who drops to a knee loses (the winner gains the same).</summary>
        public const double StrikeExchangeSwing = 6.0;
        /// <summary>The second exchange starts this many ticks into the near-fall stretch.</summary>
        public const int StrikeExchangeStretchDelay = 3;
        /// <summary>FightingSpirit: a big move on a wrestler below this momentum, after the near-fall stretch starts...</summary>
        public const double FightingSpiritMomentum = 50.0;
        public const double FightingSpiritChance = 0.5;
        /// <summary>...is absorbed: they rise with this much momentum back (once per wrestler per match).</summary>
        public const double FightingSpiritSurge = 12.0;
        /// <summary>The no-seller gets the initiative bias for this many ticks after (one more burst, not the match).</summary>
        public const int FightingSpiritBurstTicks = 2;
        /// <summary>Body-part damage a Tier 3 Technician needs before going to the submission finish.</summary>
        public const double SubmissionFinishMinDamage = 8.0;

        // =====================================================================
        // CROWD POPS (the near-fall-proximity input of the crowd channel)
        // =====================================================================
        public const double CrowdPopLockUp = 0.30;      // applause for the opening tie-up
        public const double CrowdPopStandoff = 0.40;    // applause for the reset
        public const double CrowdPopCutOff = 0.35;
        public const double CrowdPopHopeSpot = 0.45;
        public const double CrowdPopFireUp = 0.85;
        public const double CrowdPopStrikeExchange = 0.70;
        public const double CrowdPopFightingSpirit = 0.90;
        public const double CrowdPopFinisherTease = 0.80;

        // =====================================================================
        // HIGHLIGHTS + COMMENTARY for the structure beats
        // =====================================================================
        public const double HighlightTeaseWeight = 2.5;
        public const double HighlightFightingSpiritWeight = 2.2;
        public const double HighlightFireUpWeight = 2.0;
        public const double HighlightStrikeExchangeWeight = 1.5;
        public const double HighlightFirstCutOffWeight = 1.0;
        /// <summary>Near-fall weights inside the NearFall category, by count (finisher kickouts stay at 2.0).</summary>
        public const double HighlightNearFallCloseWeight = 1.6, HighlightNearFallTwoWeight = 1.0, HighlightNearFallOneWeight = 0.6;
        /// <summary>Chance a routine chain link (hold, takedown) gets its own line; reversals are called more often.</summary>
        public const double CommentaryChainChance = 0.15;
        /// <summary>Chance a Clean Break or Standoff gets its own line.</summary>
        public const double CommentaryChainEndChance = 0.5;
        public const double CommentaryChainReversalChance = 0.55;
        /// <summary>Chance each forearm in a strike exchange gets a line (the start and the drop always do).</summary>
        public const double CommentaryForearmChance = 0.35;
    }
}
