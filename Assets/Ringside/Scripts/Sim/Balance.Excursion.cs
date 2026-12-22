// Balance.Excursion.cs: the excursion abroad after the dojo and the return (Career/CareerManager.Excursion.cs).
namespace Ringside
{
    public static partial class Balance
    {
        public const string LabelExcursion = "Excursion match";
        public const string ExcursionArena = "Overseas tour";
        public const int ExcursionWeeks = 12;
        /// <summary>Learned abroad: every stat +base + average stars x per-star, never past the next tier's training cap.</summary>
        public const double ExcursionStatBase = 2;
        public const double ExcursionStatPerStar = 1.5;
        /// <summary>The buzz of coming home.</summary>
        public const int ExcursionReturnPopularity = 8;
        /// <summary>The new identity's specialty (two stats).</summary>
        public const int ExcursionPersonaStatBonus = 4;
    }
}
