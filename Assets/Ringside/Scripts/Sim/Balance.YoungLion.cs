// Balance.YoungLion.cs: the Young Lion (dojo) phase at the start of a career (Career/CareerManager.YoungLion.cs).
namespace Ringside
{
    public static partial class Balance
    {
        public const string YoungLionArena = "The Dojo";
        public const string LabelYoungLion = "Young Lion match";
        /// <summary>Added to every stat of the senior across the ring: losing is the normal result.</summary>
        public const int YoungLionSeniorStatBonus = 36;
        /// <summary>Dojo respect from a match = stars x this (plus the win bonus). Graduate at YoungLionRespectToGraduate.</summary>
        public const double YoungLionRespectPerStar = 4.0;
        public const double YoungLionRespectForAWin = 3.0;
        public const double YoungLionRespectToGraduate = 100;
        public const int YoungLionMinMatches = 10;
        /// <summary>The dojo graduates everyone eventually: never a dead end.</summary>
        public const int YoungLionMaxWeeks = 40;
        /// <summary>Graduation head start: popularity per average star above the floor, capped.</summary>
        public const double YoungLionStarsFloor = 1.0;
        public const double YoungLionPopularityPerStar = 14;
        public const int YoungLionPopularityMax = 18;
        public const int YoungLionGraduationConfidence = 10;
    }
}
