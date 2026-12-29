// Balance.Showdown.cs: tunables for THE SHOWDOWN (the final-antagonist match against The Rival):
// when it is scheduled and the pre/post-match cutscene pacing (UI/ShowdownCutscene.cs).
// Part of Ringside.Core (noEngineReferences = true): never reference UnityEngine.

namespace Ringside
{
    public static partial class Balance
    {
        // ---- scheduling (Career/ShowdownRules.cs) ----
        /// <summary>A title match against The Rival at this tier or higher is the Showdown.</summary>
        public const int ShowdownTitleMinTier = 3;
        /// <summary>The rivalry's one-time Grudge Match against The Rival at this tier or higher is the Showdown (if it comes first).</summary>
        public const int ShowdownGrudgeMinTier = 3; // the story ends at the Grand Dome, not on the way there
        /// <summary>The story: quiet weeks between two chapters, and from the night at the Dome to the phone call.</summary>
        public const int StoryGapWeeks = 2, StoryPhoneCallWeeks = 6;
        /// <summary>From the phone call to the last night: the countdown to the Showdown, with a line from somebody every week of it.</summary>
        public const int StoryLastNightWeeks = 7, StoryNoteEveryCountdown = 1;
        /// <summary>Before that, the player meets The Rival this often in ordinary matches, and never at the Grand Dome.</summary>
        public const int StoryRivalMeetings = 2;
        /// <summary>From the empty chair to the night the manager says no: after a lost match, or at the latest.</summary>
        public const int StoryBadNightWeeks = 7, StoryBadNightLatestWeeks = 12;
        /// <summary>Weeks from a chapter or a short scene to the next short scene: normally, in the back yards (where nothing else happens yet), while the two aren't speaking, and after the end.</summary>
        public const int StoryBeatGapWeeks = 6, StoryBeatGapYard = 5, StoryBeatGapTense = 4, StoryBeatGapAfterEnd = 10;
        /// <summary>The bond between the manager and the wrestler: from 0 to this, and where it starts.</summary>
        public const int StoryBondMax = 10, StoryBondStart = 4;
        /// <summary>Between chapters: the first note this many weeks after one, then one every so many weeks.</summary>
        public const int StoryNoteFirstWeek = 1, StoryNoteEveryWeeks = 3, StoryNoteEveryLate = 4;
        /// <summary>A later career's own story (Career/CareerManager.Heirs.cs): weeks between two of its scenes, before the two fall out
        /// (and before the line's third scene), and after a scene until a belt just won gets its own.</summary>
        public const int HeirGapWeeks = 5, HeirBreakWeeks = 8, HeirNightWeeks = 2;
        /// <summary>How long the chair stays empty, and how often there is a line in that time.</summary>
        public const int HeirAwayWeeks = 6, HeirAwayNoteWeeks = 2;
        /// <summary>After the ending and this long at the top, the story brings up the farewell run.</summary>
        public const int StoryFarewellWeeks = 60;
        /// <summary>The story's goal line says "halfway" from this share of the way to the next company.</summary>
        public const double StoryGoalHalfway = 0.5;
        /// <summary>The booth's story lines: no more than this many a match, the first after this sim tick and then this far apart.</summary>
        public const int StoryBoothLines = 2, StoryBoothFirstTick = 24, StoryBoothGapTicks = 70;
        /// <summary>A natural Tier 3 title meeting counts as the Showdown only after this many weeks at Tier 3 (it should not land the week you arrive).</summary>
        public const int ShowdownMinWeeksAtTier3 = 10;
        /// <summary>The Rival must have climbed to this tier before the Showdown is forced onto the calendar.</summary>
        public const int ShowdownForceRivalTier = 3;
        /// <summary>Match-weeks spent at Tier 3 with The Rival there and no Showdown yet, before the career books one itself.</summary>
        public const int ShowdownForceAfterWeeks = 30;
        /// <summary>Legacy earned for playing the Showdown (win or lose: falls are dramatic, not punishing).</summary>
        public const int ShowdownLegacyBonus = 1;
        /// <summary>Extra legacy for winning it.</summary>
        public const int ShowdownLegacyWinBonus = 1;

        // ---- music (Presentation/Music.cs) ----
        /// <summary>The owner's song: drop final_showdown.mp3 into Resources/Ringside/Music and it plays; until then the fallback does.</summary>
        public const string ShowdownTrack = "final_showdown";
        /// <summary>Existing dramatic track used while the real song is missing.</summary>
        public const string ShowdownFallbackTrack = "entrance_motivation_epic_rock";

        // ---- cutscene pacing (UI/ShowdownCutscene.cs) ----
        /// <summary>Seconds each beat holds before advancing on its own (the dialogue types out inside this).</summary>
        public const float ShowdownArenaBeatSeconds = 3.6f;
        public const float ShowdownDialogueBeatSeconds = 3.8f;
        public const float ShowdownFaceOffBeatSeconds = 5.2f;
        public const float ShowdownEndingSeconds = 6.0f;
        public const float ShowdownCrossfadeSeconds = 0.55f;
        /// <summary>Dialogue typewriter speed, characters per second.</summary>
        public const float ShowdownTypeCharsPerSecond = 55f;
        public const float ShowdownLetterboxPct = 9f;
    }
}
