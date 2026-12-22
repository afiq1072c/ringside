// Balance.Bookings.cs: how often the career books special match rules (Career/CareerManager.Stipulations.cs).
namespace Ringside
{
    public static partial class Balance
    {
        /// <summary>Two out of three falls is a main-event rule: from this tier up.</summary>
        public const int TwoFallsMinTier = 2;
        /// <summary>Iron man is for the biggest stage only.</summary>
        public const int IronManMinTier = 3;
        public const double TwoFallsTitleShotChance = 0.2;
        public const double IronManTitleShotChance = 0.1;
        public const double TwoFallsDefenceChance = 0.15;
        public const double IronManDefenceChance = 0.08;
        public const double HardcoreGrudgeChance = 0.5;
        public const double TwoFallsGrudgeChance = 0.25;
        /// <summary>The backyard is lawless: a revenge match there often turns hardcore.</summary>
        public const double HardcoreBackyardRevengeChance = 0.35;
    }
}
