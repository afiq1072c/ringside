// Balance.Dream.cs: the late-career Dream Match booking (Tier 3 only): an offer against a legend or a top name,
// a build-up week, then a marquee match with a bigger payoff. Career/CareerManager.Dream.cs.
namespace Ringside
{
    public static partial class Balance
    {
        /// <summary>Weeks spent at Tier 3 before dream matches are offered ("late career").</summary>
        public const int DreamMatchMinWeeksAtTier3 = 40;
        /// <summary>Weekly chance of the offer once eligible and off cooldown.</summary>
        public const double DreamMatchOfferRate = 0.05;
        /// <summary>Weeks between one dream match and the next offer.</summary>
        public const int DreamMatchCooldownWeeks = 70;
        /// <summary>Weeks between accepting and the match (the build-up).</summary>
        public const int DreamMatchBuildUpWeeks = 1;
        /// <summary>Popularity gained from the build-up (hype video packages, press).</summary>
        public const double DreamMatchBuildUpPopularity = 4;
        /// <summary>Extra weekly pay multiple paid after the match.</summary>
        public const int DreamMatchPayMultiplier = 5;
        /// <summary>Popularity/prestige gain multiplier for the match itself (like a big show, a bit more).</summary>
        public const double DreamMatchGainMultiplier = 1.75;
        public const int DreamMatchLegacy = 1;
        public const int DreamMatchLegacyWin = 1;
        /// <summary>Give up (and free the slot) if the match cannot be played within this many weeks of its date.</summary>
        public const int DreamMatchGiveUpWeeks = 8;
    }
}
