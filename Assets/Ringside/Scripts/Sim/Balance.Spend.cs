// Balance.Spend.cs: what money buys once the gym fees stop mattering (Career/CareerManager.Spend.cs).
namespace Ringside
{
    public static partial class Balance
    {
        /// <summary>Both prices are in match fees of the wrestler's level, with a floor for the back yard.</summary>
        public const int PhysioFees = 4;
        public const int PhysioMinCost = 150;
        public const int PhysioWearRelief = 30;
        public const int PhysioEveryWeeks = 4;
        public const int CoachFees = 15;
        public const int CoachMinCost = 400;
        public const int CoachWeeks = 8;
        /// <summary>Extra on every training session while the coach is hired.</summary>
        public const int CoachGain = 2;
        /// <summary>How far past the level's training cap a coach can take a stat.</summary>
        public const int CoachCapBonus = 5;

        /// <summary>Bought once. A careful career holds about $20-50k by week 90 and $45-145k by week 120.</summary>
        public const int GymKitCost = 15000, IceBathCost = 30000, EntranceCost = 60000;
        public const int GymKitGain = 1;
        public const int IceBathWeeksOff = 1, IceBathRestBonus = 10;
        public const double EntrancePopularity = 1;

        /// <summary>The late career's money: the manager's school, in three steps and then paid for yearly.</summary>
        public static readonly int[] SchoolCosts = { 80000, 150000, 250000 };
        public const int SchoolUpkeepPerStep = 20000, SchoolYearWeeks = 52;
        public const int SchoolLegacy = 10, SchoolGraduateLegacy = 5;
        /// <summary>Extra on every stat the next wrestler starts with, per step of the school.</summary>
        public const int SchoolRookieStats = 2;
    }
}
