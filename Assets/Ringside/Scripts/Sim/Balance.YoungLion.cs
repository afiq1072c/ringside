// Balance.YoungLion.cs: the Young Lion (dojo) phase at the start of a career (Career/CareerManager.YoungLion.cs).
namespace Ringside
{
    public static partial class Balance
    {
        public const string YoungLionArena = "The Dojo";
        public const string LabelYoungLion = "Young Lion match";
        /// <summary>
        /// The class, match by match: what is added to the senior's stats. It eases as the rookie learns, so each night
        /// is closer than the last. The classmate nights (<see cref="YoungLionClassmateEdge"/>) ignore this.
        /// </summary>
        public static readonly int[] YoungLionSeniorBonus = { 30, 24, 0, 16, 0, 10, 0 };
        /// <summary>Added to the player's own stats to make the classmate: a little ahead, then level, then beatable.</summary>
        public static readonly int[] YoungLionClassmateEdge = { 0, 0, 5, 0, 1, 0, -7 };
        /// <summary>Matches in the dojo. The last is the graduation match against the classmate.</summary>
        public const int YoungLionMatches = 7;
        /// <summary>Added to a dojo match's stars for every one already wrestled: the crowd warms to them.</summary>
        public const double YoungLionStarsPerMatch = 0.18;
        /// <summary>Added to every stat after each dojo match: the growth you can see.</summary>
        public const int YoungLionStatGrowth = 2;
        /// <summary>Heat with the classmate when both leave the dojo.</summary>
        public const int YoungLionClassmateHeat = 45;
        public const string LabelGraduation = "Graduation match";
        public const string LabelClassmate = "Class rivals";
        /// <summary>The dojo graduates everyone eventually, won or lost: never a dead end.</summary>
        public const int YoungLionMaxWeeks = 10;
        /// <summary>Graduation head start: popularity per average star above the floor, capped.</summary>
        public const double YoungLionStarsFloor = 1.0;
        public const double YoungLionPopularityPerStar = 14;
        public const int YoungLionPopularityMax = 18;
        public const int YoungLionGraduationConfidence = 10;
    }
}
