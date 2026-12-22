// Balance.Bookings.cs: how often the career books special match rules (Career/CareerManager.Stipulations.cs).
namespace Ringside
{
    public static partial class Balance
    {
        /// <summary>Two out of three falls is a main-event rule: from this tier up.</summary>
        public const int TwoFallsMinTier = 2;
        public const double TwoFallsTitleShotChance = 0.25;
        public const double TwoFallsDefenceChance = 0.2;
        public const double TwoFallsGrudgeChance = 0.5;
    }
}
