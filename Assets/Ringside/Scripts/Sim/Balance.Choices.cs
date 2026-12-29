namespace Ringside
{
    /// <summary>The player's choices: the game plan before the bell and the favored moves.</summary>
    public static partial class Balance
    {
        /// <summary>Off = the Tale of the Tape offers no game plan (the one switch to remove the feature).</summary>
        public const bool GamePlanEnabled = true;

        /// <summary>A stat this far below (or above) the opponent's own average is a clear weakness (fit = 1).</summary>
        public const double PlanFitStatGap = 7.0;
        /// <summary>Go for broke: how far the opposition must out-stat you for the gamble to be fully right.</summary>
        public const double PlanUnderdogStatGap = 6.0;
        /// <summary>Hit-roll bias at full fit. A wrong plan costs more than a right one gains, so guessing is not free.</summary>
        public const double PlanGoodHitBias = 0.045;
        public const double PlanBadHitBias = 0.055;
        // ---- the trade each plan makes, win or lose its read. Indexed by GamePlan: none, leg, strike, wear, broke.
        /// <summary>Hit-roll lean in the first <see cref="PlanEarlyEnd"/> of the match, and after <see cref="PlanLateStart"/>.</summary>
        public static readonly double[] PlanEarlyHitBias = { 0, -0.07, 0.07, 0, 0 };
        public static readonly double[] PlanLateHitBias = { 0, 0.02, 0.01, 0, 0 };
        public const double PlanEarlyEnd = 0.35, PlanLateStart = 0.65;
        public static readonly double[] PlanStars = { 0, 0.2, -0.25, -0.3, 0.35 };
        /// <summary>Extra body wear from the match (negative = saved).</summary>
        public static readonly int[] PlanWear = { 0, 0, 0, -3, 4 };
        public static readonly double[] PlanInjuryMultiplier = { 1, 1, 1, 0.6, 1.5 };

        /// <summary>A strength this pronounced (fit at or below minus this) is worth a warning in the scouting.</summary>
        public const double PlanWarnFit = 0.6;
        /// <summary>|Fit| at which commentary says the plan is paying off or backfiring.</summary>
        public const double PlanCallFit = 0.3;
        /// <summary>...and not before this share of the match.</summary>
        public const double PlanCallAfterFraction = 0.35;

        /// <summary>With no clear hole: a plan that fits at least this well does no worse than no plan (measured over 1,200 career matches)...</summary>
        public const double CornerLeanFit = 0.1;
        /// <summary>...one at or below minus this costs wins, so the corner never hints at it...</summary>
        public const double CornerCostlyFit = 0.3;
        /// <summary>...and from this body wear on, the corner thinks of the body first.</summary>
        public const int CornerSoreWear = 50;

        /// <summary>Real odds above and below which the poster and the corner speak of a favourite and an underdog. Between them it is anybody's match, whatever the stats say.</summary>
        public const double OddsFavourite = 0.6, OddsUnderdog = 0.4;
        /// <summary>A longer hint than this gets the smaller size on the fight poster, so it stays on one line.</summary>
        public const int CornerLongHint = 100, CornerHintSize = 23, CornerLongHintSize = 20;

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

namespace Ringside
{
    /// <summary>What Stamina and Charisma buy, so every stat is worth training.</summary>
    public static partial class Balance
    {
        /// <summary>Share of the match after which the Stamina edge counts, and its weight on the hit roll.</summary>
        public const double StaminaLateStart = 0.55;
        public const double StaminaLateWeight = 1.2;
        /// <summary>Momentum deficit at which the crowd gets behind a man, and the Charisma weight on his hit roll.</summary>
        public const double CrowdBehindMomentumGap = 6;
        public const double CrowdBehindWeight = 2.0;
        /// <summary>Stat lead worth a word from the booth.</summary>
        public const int StatCallGap = 12;
        /// <summary>Momentum lead that counts as "ahead" (or, behind by it, "hurt") for the player's habit picks.</summary>
        public const double HabitMomentumGap = 8;
        /// <summary>Share of the match after which the "late" habit is on.</summary>
        public const double HabitLateStart = 0.6;
        /// <summary>Stars per point of the match's average Charisma above (or below) the tier's usual, and the limit.</summary>
        public const double CharismaStarsPerPoint = 0.02;
        public const double CharismaStarsMax = 0.3;
        /// <summary>Career casts run this far above the tier base in Charisma, so that is where the bonus is zero.</summary>
        public const double CharismaStarsUsualAbove = 8;
        /// <summary>Extra purse and popularity per point of the player's Charisma above the tier's usual, and the limit.</summary>
        public const double CharismaPayPerPoint = 0.01;
        public const double CharismaPayMax = 0.5;
    }
}
