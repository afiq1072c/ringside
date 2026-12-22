namespace Ringside
{
    public static partial class Balance
    {
        // Yearly goals at the top tier (Career/CareerManager.Goals.cs).
        public const int GoalYearWeeks = 52;
        public const int GoalOfferWeeks = 4;
        public const int GoalTitleWins = 4;
        public const int GoalClassics = 8;
        public const double GoalClassicStars = 3.8;
        public const int GoalFeudWins = 19;
        public const int GoalRulesWins = 5;
        public const int GoalTagWins = 6;
        public const int GoalStableWins = 7;
        public const int GoalLegacy = 8, GoalPopularity = 5, GoalConfidence = 8;

        // How far a chosen goal leans the bookings.
        public const double GoalContenderBonus = 0.3;
        public const double GoalRivalryBias = 0.3, GoalRivalMeetBonus = 0.15;
        public const double GoalRulesHardcoreChance = 0.15, GoalRulesTwoFallsChance = 0.15;
        public const double GoalTagBonus = 0.3, GoalStableFeudBonus = 0.2;
    }
}
