// Balance.Stakes.cs: what careless play costs (Career/CareerManager.Stakes.cs) and the season goal
// (Career/CareerManager.Season.cs).
namespace Ringside
{
    public static partial class Balance
    {
        // Form: a bigger company only calls somebody who is winning.
        public const int FormMatches = 12;
        public const int FormWinsToMoveUp = 5;
        /// <summary>With a full run of matches and no more than this many wins, the office sends you down.</summary>
        public const int FormWinsSentDown = 3;
        public const int FormWinsWarning = 4;
        public const int SentDownCooldownWeeks = 30;
        /// <summary>Popularity from which bad form earns a last-chance match, not a release.</summary>
        public const int FormPopularSafe = 60;

        // A body that never rests.
        public const int WornFrom = 55;
        /// <summary>One point off every stat per this much wear over <see cref="WornFrom"/>.</summary>
        public const int WornWearPerStat = 4;
        public const int WornInjuryFrom = 70;
        public const int WornInjuryExtraWeeks = 4;

        // The season goal.
        public const int SeasonWeeks = 13;
        public const int SeasonWins = 6;
        public const double SeasonStars = 3.5;
        public const int SeasonStarMatches = 2;
        public const int SeasonPopularityGain = 12;
        public const int SeasonRewardPopularity = 4;
        public const int SeasonRewardLegacy = 2;
        public const int SeasonRewardPayWeeks = 2;
        public const int SeasonMissPopularity = 4;
        public const int SeasonMissConfidence = 8;
    }
}
