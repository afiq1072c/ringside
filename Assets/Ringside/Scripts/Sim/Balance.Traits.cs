// Balance.Traits.cs: the starting-trait picks (three per archetype on the new career screen).
// Same rule as Balance.cs: effects stay small, traits differentiate, they don't decide.
// Each one is roughly the size of the original six (a ~1.3x multiplier on a narrow case, or a flat +1).
//
// Part of Ringside.Core (noEngineReferences = true): never reference UnityEngine.

namespace Ringside
{
    public static partial class Balance
    {
        /// <summary>Brute Force: a landed Power move costs the defender this much more momentum.</summary>
        public const double BruteForceLossMultiplier = 1.15;
        /// <summary>Juggernaut: while level or ahead on momentum, hits cost this fraction of the usual loss.</summary>
        public const double JuggernautTakeMultiplier = 0.8;
        /// <summary>Submission Specialist: a landed submission finisher is this much harder to reach the ropes from (pin threshold +).</summary>
        public const double SubmissionSpecialistThresholdBonus = 6.0;
        /// <summary>Counter Wrestler: momentum from countering a missed move is multiplied by this.</summary>
        public const double CounterWrestlerGainMultiplier = 1.3;
        /// <summary>Daredevil: momentum from a landed big move is multiplied by this...</summary>
        public const double DaredevilBigGainMultiplier = 1.2;
        /// <summary>...but a missed big move costs the Daredevil this much more of their own momentum.</summary>
        public const double DaredevilMissPenaltyMultiplier = 1.5;
        /// <summary>Springboard Artist: Speed moves land this much more often (added to the hit chance).</summary>
        public const double SpringboardArtistHitBonus = 0.04;
        /// <summary>Mic Worker: a landed taunt also costs the opponent this fraction of the usual hit loss (taunts normally cost nothing).</summary>
        public const double MicWorkerTauntLossFraction = 0.6;
    }
}
