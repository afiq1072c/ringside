namespace Ringside.Career
{
    /// <summary>
    /// THE SHOWDOWN scheduling rules (pure, testable). The Showdown is the climactic meeting with The Rival; it happens
    /// once per Rival (a new generation's new Rival gets their own). It is whichever comes FIRST of:
    ///   1. a title match against The Rival at Tier 3 (<see cref="Balance.ShowdownTitleMinTier"/>),
    ///   2. the rivalry's one-time Grudge Match against The Rival at Tier 3 (<see cref="Balance.ShowdownGrudgeMinTier"/>),
    ///   3. the Final Match, when its opponent is The Rival,
    /// In the first career the story decides (<see cref="HeldBack"/>, <see cref="StoryDue"/>): The Rival is kept back, and the
    /// Showdown comes <see cref="Balance.StoryLastNightWeeks"/> weeks after The Phone Call; 4 is only its safety net.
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

        /// <summary>The story's own booking: so many weeks after The Phone Call, at the Grand Dome, and nothing else in the way.</summary>
        public static bool StoryDue(bool alreadyPlayed, int playerTier, int weeksSincePhoneCall, bool fallInProgress) =>
            !alreadyPlayed && !fallInProgress && playerTier >= Balance.ShowdownTitleMinTier && weeksSincePhoneCall >= Balance.StoryLastNightWeeks;

        /// <summary>Is The Rival kept off the player's card, so the last night is not one more match between them? Title matches
        /// (<paramref name="title"/>) go ahead below the Grand Dome: a belt is never out of reach because of who holds it.</summary>
        public static bool HeldBack(bool alreadyPlayed, int playerTier, bool phoneCallSeen, int meetings, bool title) =>
            alreadyPlayed || phoneCallSeen || playerTier >= Balance.ShowdownTitleMinTier || (!title && meetings >= Balance.StoryRivalMeetings);

        /// <summary>Does the match-week count toward the forced booking (Tier 3, The Rival there, not yet played)?</summary>
        public static bool CountsWeek(bool alreadyPlayed, int playerTier, int rivalTier) =>
            !alreadyPlayed && playerTier >= Balance.ShowdownTitleMinTier && rivalTier >= Balance.ShowdownForceRivalTier;
    }
}
