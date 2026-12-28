namespace Ringside
{
    public static partial class Balance
    {
        /// <summary>Feuds (Career/CareerManager.Feud.cs): one opponent at a time, built up over a few weeks.</summary>
        public const int FeudFirstWeek = 20;
        /// <summary>Calling out the same name on the mic is news once in this many weeks.</summary>
        public const int CalloutLogWeeks = 8;
        public const int FeudRestWeeks = 4;
        public const int FeudMatchEveryWeeks = 4;
        public const int FeudGivesUpWeeks = 20;
        /// <summary>A feud opponent is someone met in the last this-many weeks.</summary>
        public const int FeudRecentWeeks = 16;
        public const int FeudRematchPopularity = 6, FeudLetGoConfidence = 8;
        public const int FeudMaxTraits = 3;
        /// <summary>A feud match draws: extra for winning one.</summary>
        public const int FeudMatchWinPopularity = 2;
        public const double FeudMatchWinPrestige = 2;
        public const int FeudLoudPopularity = 3, FeudLoudHeat = 10, FeudQuietConfidence = 6;
        public const int FeudStrikePopularity = 4, FeudStrikeWear = 8, FeudStrikeHeat = 15, FeudWaitWear = 10, FeudWaitConfidence = 3;
        public const int FeudHardcorePopularity = 4, FeudHardcoreWear = 8;
        public const int FeudExilePopularity = 10, FeudExileLossPopularity = 8;
        public const double FeudExilePrestige = 6;
        public const int FeudWinPopularity = 4, FeudWinStat = 3, FeudLossConfidence = 5;
        public const double FeudWinPrestige = 2;
    }
}
