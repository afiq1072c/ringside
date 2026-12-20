namespace Ringside.Career
{
    /// <summary>
    /// THE SHOWDOWN scheduling rules (pure, testable). The Showdown is the climactic meeting with The Rival; it happens
    /// once per Rival (a new generation's new Rival gets their own). It is whichever comes FIRST of:
    ///   1. a title match against The Rival at Tier 3 (<see cref="Balance.ShowdownTitleMinTier"/>),
    ///   2. the rivalry's one-time Grudge Match against The Rival at Tier 2+ (<see cref="Balance.ShowdownGrudgeMinTier"/>),
    ///   3. the Final Match, when its opponent is The Rival,
    ///   4. a booking the career makes itself after <see cref="Balance.ShowdownForceAfterWeeks"/> match-weeks at Tier 3 with
    ///      The Rival there (so it ALWAYS happens in a normal career).
    /// </summary>
    public static class ShowdownRules
    {
        /// <summary>Does this planned match count as the Showdown?</summary>
        public static bool Qualifies(bool alreadyPlayed, bool opponentIsRival, bool isTag, bool isTutorial, int playerTier,
            bool isTitleMatch, bool isGrudge, bool isFinalMatch, bool forced, int weeksAtTier = int.MaxValue)
        {
            if (alreadyPlayed || !opponentIsRival || isTag || isTutorial) return false;
            if (forced || isFinalMatch) return true;
            if (isTitleMatch && playerTier >= Balance.ShowdownTitleMinTier && weeksAtTier >= Balance.ShowdownMinWeeksAtTier3) return true;
            if (isGrudge && playerTier >= Balance.ShowdownGrudgeMinTier) return true;
            return false;
        }

        /// <summary>Should the career book the Showdown itself this week (no natural meeting happened in time)?</summary>
        public static bool ShouldForce(bool alreadyPlayed, int playerTier, int rivalTier, bool rivalHealthy, int weeksReady,
            bool fallInProgress, bool tournamentActive)
        {
            if (alreadyPlayed || fallInProgress || tournamentActive || !rivalHealthy) return false;
            if (playerTier < Balance.ShowdownTitleMinTier || rivalTier < Balance.ShowdownForceRivalTier) return false;
            return weeksReady >= Balance.ShowdownForceAfterWeeks;
        }

        /// <summary>Does the match-week count toward the forced booking (Tier 3, The Rival there, not yet played)?</summary>
        public static bool CountsWeek(bool alreadyPlayed, int playerTier, int rivalTier) =>
            !alreadyPlayed && playerTier >= Balance.ShowdownTitleMinTier && rivalTier >= Balance.ShowdownForceRivalTier;
    }
}
