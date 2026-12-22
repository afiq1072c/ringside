namespace Ringside
{
    /// <summary>The player's choices: the game plan before the bell and the favored moves.</summary>
    public static partial class Balance
    {
        /// <summary>Off = the Tale of the Tape offers no game plan (the one switch to remove the feature).</summary>
        public const bool GamePlanEnabled = true;

        /// <summary>A stat this far below (or above) the opponent's own average is a clear weakness (fit = 1).</summary>
        public const double PlanFitStatGap = 10.0;
        /// <summary>Go for broke: how far the opposition must out-stat you for the gamble to be fully right.</summary>
        public const double PlanUnderdogStatGap = 8.0;
        /// <summary>Hit-roll bias at full fit. A wrong plan costs more than a right one gains, so guessing is not free.</summary>
        public const double PlanGoodHitBias = 0.045;
        public const double PlanBadHitBias = 0.055;
        /// <summary>|Fit| at which commentary says the plan is paying off or backfiring.</summary>
        public const double PlanCallFit = 0.3;
        /// <summary>...and not before this share of the match.</summary>
        public const double PlanCallAfterFraction = 0.35;

        /// <summary>How much more often the plan's moves come up.</summary>
        public const double PlanMoveBoost = 2.0;
        public const double PlanLegDamageMultiplier = 1.5;

        /// <summary>The moveset picker: how many moves can be favored, and how much more often they come up.</summary>
        public const int FavoriteMoveCount = 3;
        public const double FavoriteMoveBoost = 2.5;

        /// <summary>The training forecast: how many weeks ahead it projects, and its simulations (batches of batch size).</summary>
        public const int ForecastWeeks = 4;
        public const int ForecastBatchSize = 100;
        public const int ForecastBatches = 8;
    }
}
