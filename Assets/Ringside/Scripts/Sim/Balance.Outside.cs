// Balance.Outside.cs: tuning for Fire Pro-style outside-the-ring action (roll-outs, dives,
// floor brawling, barricade whips, apron spots, the referee's count).
//
// In a normal match the count is drama only: wrestlers always beat it (a return is forced at
// OutsideCountMax). The rare count-out finish has its own script and numbers (Balance.Irregular.cs).
// Tuning goal: about 0-2 outside sequences per match, more in big-tier, grudge and brawler matches,
// while the underdog/tier-cap calibration tests stay green.
//
// Part of Ringside.Core (noEngineReferences = true): never reference UnityEngine.

namespace Ringside
{
    public static partial class Balance
    {
        // =====================================================================
        // OUTSIDE: WHEN A SEQUENCE STARTS (a roll-out after a clean big hit)
        // =====================================================================
        /// <summary>Base chance a clean big in-ring hit sends the defender rolling out to the floor.</summary>
        public const double OutsideRollOutChance = 0.050;
        /// <summary>Roll-out chance multiplier by tier (bigger stages, more outside spots). Index = tier.</summary>
        public static readonly double[] OutsideTierMultiplier = { 0.6, 0.85, 1.0, 1.25 };
        /// <summary>Defender momentum (after the hit) below this makes a roll-out to recover more likely...</summary>
        public const double OutsideLowMomentum = 38.0;
        public const double OutsideLowMomentumMultiplier = 1.6;
        /// <summary>...and so does a low Stamina stat (gassed wrestlers bail out).</summary>
        public const int OutsideLowStamina = 45;
        public const double OutsideLowStaminaMultiplier = 1.3;
        /// <summary>Brawlers (Powerhouse, Showman attackers) chase fights to the floor; Technicians keep it in the ring.</summary>
        public const double OutsideBrawlerMultiplier = 1.2;
        public const double OutsideTechnicianMultiplier = 0.7;
        /// <summary>Grudge matches and hot rivalries spill outside more often.</summary>
        public const double OutsideGrudgeMultiplier = 1.4;
        public const int OutsideHotRivalryMeter = 70;
        public const double OutsideHotRivalryMultiplier = 1.25;
        /// <summary>At most this many outside sequences per match (the story's last fight: one).</summary>
        public const int OutsideMaxSequencesPerMatch = 2, OutsideMaxSequencesShowdown = 1;
        /// <summary>A second trip is rare, and nothing like the first: a dive or the guard rail, a spot on the apron, and back in.</summary>
        public const double OutsideSecondTripMultiplier = 0.25;
        /// <summary>The count at which a second trip is over.</summary>
        public const int OutsideSecondTripCount = 2;
        /// <summary>Ticks after a sequence ends before another may start.</summary>
        public const int OutsideCooldownTicks = 30;
        /// <summary>No new sequence this close to the 7:00 ceiling (a sequence always ends well before it).</summary>
        public const int OutsideNoStartBeforeCeilingTicks = 20;

        // =====================================================================
        // OUTSIDE: THE REFEREE'S COUNT
        // =====================================================================
        /// <summary>The count-out. Reached only by the scripted finish: otherwise returns are forced at OutsideCountMax.</summary>
        public const int CountOutLimit = 10;
        /// <summary>Highest count in a normal match; anyone still outside slides in at this count.</summary>
        public const int OutsideCountMax = 9;
        /// <summary>Per-tick chance both wrestlers head back in, by count (index = count). Weighted to 7-9.</summary>
        public static readonly double[] OutsideReturnChanceByCount = { 0, 0, 0, 0, 0.02, 0.06, 0.15, 0.35, 0.6, 1.0 };
        /// <summary>Momentum the wrestler who rolled out recovers on the way out (the breather they went out for).</summary>
        public const double OutsideRollOutRecovery = 3.0;

        // =====================================================================
        // OUTSIDE: SPOTS
        // =====================================================================
        /// <summary>Dives need a high-flyer (or this much Speed) with this much momentum.</summary>
        public const int OutsideDiveMinSpeed = 75;
        public const double OutsideDiveMinMomentum = 58.0;
        /// <summary>Chance an eligible wrestler dives instead of following the opponent out (high-flyers / fast non-flyers).</summary>
        public const double OutsideDiveChanceHighFlyer = 0.6;
        public const double OutsideDiveChanceOther = 0.25;
        /// <summary>Base hit chances (before the capped stat edge) per spot. Dives are high risk.</summary>
        public const double OutsideDiveHitBase = 0.60;
        public const double OutsideBrawlHitBase = 0.62;
        public const double OutsideBarricadeHitBase = 0.58;
        public const double OutsideApronHitBase = 0.56;
        /// <summary>Extra momentum a diver loses when they crash and burn.</summary>
        public const double OutsideDiveMissSelfDamage = 8.0;
        /// <summary>Per floor tick: chance the exchange is a barricade whip instead of strikes (from count 2).</summary>
        public const double OutsideBarricadeChance = 0.22;
        public const double OutsideBarricadePowerhouseMultiplier = 1.6;
        /// <summary>On the return tick: chance the attacker hits an apron spot on the way back in (bigger tiers more).</summary>
        public static readonly double[] OutsideApronChanceByTier = { 0.15, 0.25, 0.35, 0.40 };
        /// <summary>Big outside spots (dive, barricade, apron) light up the crowd channel like a hot tag does
        /// (they refresh the near-fall proximity input of CrowdIntensityModel).</summary>
        public const bool OutsideBigSpotsPopCrowd = true;

        // =====================================================================
        // OUTSIDE: HIGHLIGHTS + COMMENTARY
        // =====================================================================
        public const double HighlightDiveWeight = 3.0;
        public const double HighlightDiveMissWeight = 2.5;
        public const double HighlightBarricadeWeight = 2.0;
        public const double HighlightApronWeight = 2.2;
        /// <summary>Chance a floor-brawl strike exchange gets its own line.</summary>
        public const double CommentaryFloorBrawlChance = 0.5;
        /// <summary>Counts the commentators call out loud ("the count is at seven!").</summary>
        public const int CommentaryCountCallFirst = 5;
        public const int CommentaryCountCallSecond = 7;
        /// <summary>A return at or above this count is "beat the count" drama.</summary>
        public const int CommentaryBeatCountFrom = 8;
    }
}
