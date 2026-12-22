// Balance.Weekly.cs: weekly-show match variety (Career/CareerManager.Weekly.cs).
namespace Ringside
{
    public static partial class Balance
    {
        public const string LabelContender = "#1 contender match";
        public const string LabelNonTitle = "Non-title champion match";
        public const string LabelChallenge = "Champion's challenge";
        public const string LabelRevenge = "Revenge match";
        /// <summary>Chances per eligible weekly show.</summary>
        public const double WeeklyContenderChance = 0.15;
        public const double WeeklyNonTitleChance = 0.4;
        public const double WeeklyChallengeChance = 0.12;
        public const double WeeklyRevengeChance = 0.5;
        /// <summary>Winning a #1 contender match books an earned title shot (false = the match is for pride only).</summary>
        public static readonly bool ContenderWinEarnsShot = true;
        /// <summary>Weeks an earned title shot waits to be taken (it does not run down while you are injured).</summary>
        public const int EarnedShotExpiryWeeks = 4;
        /// <summary>Popularity this far short of contender level already gets contender matches.</summary>
        public const int WeeklyContenderPopularityMargin = 10;
    }
}
