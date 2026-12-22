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
    }
}
