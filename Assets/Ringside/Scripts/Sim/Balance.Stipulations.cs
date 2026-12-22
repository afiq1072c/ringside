// Balance.Stipulations.cs: numbers for match stipulations (MatchSimulator.Falls.cs).
//
// Part of Ringside.Core (noEngineReferences = true): never reference UnityEngine.

namespace Ringside
{
    public static partial class Balance
    {
        /// <summary>Tag matches: how often the partner runs in on a winning pin or hold (once a match at most), and how
        /// often the other partner cuts him off before he gets there.</summary>
        public const double PinSaveChance = 0.25, PinSaveCutOffChance = 0.35;
        /// <summary>On screen: how long a hold is on before the run-in, and how long the referee argues with the intruder.</summary>
        public const float PinSaveHoldSeconds = 1.6f, PinSaveArgueSeconds = 1.2f;
        /// <summary>Two out of three falls: each fall's length (target, earliest pin and ceiling) as a fraction of a
        /// one-fall match. A match that goes the distance runs about 1.65x as long.</summary>
        public static readonly double[] TwoFallsLength = { 0.65, 0.45, 0.85 };
        /// <summary>Near-fall ration per fall (never above the match's own cap): the big cover belongs to the decider.</summary>
        public static readonly int[] TwoFallsNearFallCap = { 2, 1, 99 };
        /// <summary>Second fall: the side a fall down digs in, so the match often goes to a decider.</summary>
        public const double SecondWindInitiativeBias = 0.05, SecondWindHitBias = 0.04;
        /// <summary>Body-part damage left after the break between falls.</summary>
        public const double FallRestDamageFactor = 0.6;
        /// <summary>Momentum the winner of a fall starts the next one ahead by.</summary>
        public const double FallWinnerMomentumBonus = 4;
        /// <summary>Selling debt left after the break between falls (MatchQualityScorer mirrors this).</summary>
        public const double FallRestDebtFactor = 0.5;

        // iron man
        /// <summary>The limit, in ticks: about twice a normal match.</summary>
        public const int IronManTicks = 360;
        /// <summary>Fall lengths as a fraction of a one-fall match: the first is wrestled out, later ones come quicker.</summary>
        public const double IronManFirstFallLength = 0.60, IronManFallLength = 0.48, IronManFallVariance = 0.40;
        /// <summary>Past this share of the limit the side behind fights twice as hard to get level.</summary>
        public const double IronManDesperation = 0.7;
        public const int IronManNearFallCap = 2;
        /// <summary>From this share of the limit the side behind is desperate: it presses (second-wind bias times
        /// IronManUrgencyWind), drops holds and taunts, covers after anything solid and goes early for the finisher.</summary>
        public const double IronManUrgencyFrom = 0.75, IronManUrgencyWind = 2.0, IronManUrgencyBigMoves = 1.8;
        public const double IronManUrgencyThreshold = 10.0, IronManUrgencyFinisherChance = 0.18;
        public const int IronManCoverMoveValue = 4, IronManExtraCovers = 3, IronManCoverCooldownTicks = 6, IronManCloseTicks = 30;
        public const double IronManUrgencyCounter = 0.30;
        public const double IronManCoverChance = 0.25, CrowdPopUrgency = 0.7;

        // hardcore
        /// <summary>Chance a regular exchange is a chair shot, by MatchBeat (none while feeling out).</summary>
        public static readonly double[] HardcoreChairChance = { 0, 0.14, 0.18, 0.14, 0.20, 0.20 };
        /// <summary>A few punches, then the weapons are fair game.</summary>
        public const int HardcoreEarliestWeaponTick = 7;
        public const int HardcoreMaxChairShots = 5, HardcoreWeaponCooldownTicks = 10, HardcoreMaxBlood = 3;
        /// <summary>The table comes out from the comeback on; once up, either side may put the other through it.</summary>
        public const double HardcoreTableSetupChance = 0.20, HardcoreTableSlamChance = 0.25;
        /// <summary>Not every hardcore match has a table.</summary>
        public const double HardcoreTableMatchChance = 0.85;
        public const double HardcoreChairBloodChance = 0.30, HardcoreTableBloodChance = 0.70;
        public const double HardcoreOutsideMultiplier = 3.5;
        public const double CrowdPopChairShot = 0.6, CrowdPopTable = 0.5, CrowdPopChairFetch = 0.4;
        /// <summary>The first hit from this tick on sends the man to the floor: hardcore brawls outside from the start.</summary>
        public const int HardcoreBrawlTick = 4;
        public const int HardcoreOutsideMaxSequences = 3, HardcoreOutsideCooldownTicks = 24;
        /// <summary>Like OutsideReturnChanceByCount, but nobody hurries back.</summary>
        public static readonly double[] HardcoreReturnChanceByCount = { 0, 0, 0, 0, 0, 0.05, 0.15, 0.30, 0.55, 1.0 };
        /// <summary>A floor exchange is a chair shot.</summary>
        public const double HardcoreFloorChairChance = 0.30;
        /// <summary>Share of finishers that use the table or a chair.</summary>
        public const double HardcoreWeaponFinishChance = 0.66;
        /// <summary>A chair attempt starts with fetching it; he then has this many ticks to use it.</summary>
        public const double HardcoreFetchChance = 0.5, HardcoreArmedInitiative = 0.7;
        public const int HardcoreArmedTicks = 6, HardcoreMaxChairLandings = 2;
        /// <summary>A slam lands on a chair left lying on the mat.</summary>
        public const double HardcoreChairLandingChance = 0.35;

        // on screen (seconds at 1x)
        /// <summary>The beat after a fall is scored, and the bell for the next one.</summary>
        public const float FallHoldSeconds = 3.0f, FallStartSeconds = 2.2f;
        /// <summary>Headless estimator: a fall's count (or tap) and the two beats around it.</summary>
        public const double EstFallSeconds = 9.0;
    }
}
