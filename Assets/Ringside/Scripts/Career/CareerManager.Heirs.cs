using System;

namespace Ringside.Career
{
    /// <summary>
    /// The later careers' own story (Story/StoryHeirs): between the new wrestler and the one who retired, now in the
    /// ringside chair and in the gym. Nights that happen (a loss, a belt) bring their scene; the others follow the climb.
    /// Kept per generation in the same save fields as the first story's scenes.
    /// </summary>
    public sealed partial class CareerManager
    {
        /// <summary>A later career with somebody in the chair: it has a story of its own.</summary>
        public bool HeirRunning => _s.Generation > 0 && _s.HallOfFame.Count > 0;

        /// <summary>From the third career on it is a line of names, not one shadow.</summary>
        bool HeirLine => _s.Generation > 1;

        /// <summary>The last one to retire: who sits in the chair, and stands in the gym.</summary>
        public HallOfFameEntry HeirStar => HeirRunning ? _s.HallOfFame[_s.HallOfFame.Count - 1] : null;

        string HeirOlder => _s.HallOfFame.Count > 1 ? _s.HallOfFame[_s.HallOfFame.Count - 2].Name : "the one before me";

        string BeatKey(StoryBeat b) => b.Heir ? HeirKey(_s.Generation, b.Id) : b.Id;
        static string HeirKey(int generation, string id) => "g" + generation + ":" + id;
        bool HeirSeen(string id) => _s.Story.Beats.Contains(HeirKey(_s.Generation, id));

        public HeirStage HeirStageNow =>
            HeirLine ? HeirSeen(StoryScript.LineTop) ? HeirStage.Top : HeirSeen(StoryScript.LineWall) ? HeirStage.Compared : HeirStage.Start
            : HeirSeen(StoryScript.HeirTop) ? HeirStage.Top : HeirSeen(StoryScript.HeirBack) ? HeirStage.Back
            : HeirSeen(StoryScript.HeirBreak) ? HeirStage.Away : HeirSeen(StoryScript.HeirCompared) ? HeirStage.Compared : HeirStage.Start;

        /// <summary>The two of them have fallen out: nobody in the chair, nobody in the gym. (For a farewell run anybody comes back.)</summary>
        public bool HeirStarAway => HeirRunning && !_s.FinalRun.Active && HeirStageNow == HeirStage.Away;

        /// <summary>The week the star came back: there is something to say in the gym.</summary>
        public bool HeirStarIsBack => HeirRunning && HeirStageNow == HeirStage.Back && _s.Story.StageWeek == _s.Week;

        /// <summary>A new career starts its own story, and its own bond.</summary>
        void StartHeir() { _s.Story.StageWeek = _s.Week; _s.Story.Bond = Balance.StoryBondStart; }

        /// <summary>The scene this week brings, or null.</summary>
        StoryBeat HeirBeatNow()
        {
            var p = _s.Player;
            if (IsYoungLion || p.Matches == 0) return null;
            int since = _s.Week - Math.Max(_s.Story.StageWeek, _s.Story.LastBeatWeek);
            bool lost = p.Losses > 0 && p.WinStreak == 0, champion = !string.IsNullOrEmpty(_s.CurrentTitleId) || !string.IsNullOrEmpty(_s.CurrentTagTitleId);
            string id = null;
            bool Now(string next, bool ready, int gap) { if (HeirSeen(next)) return false; if (ready && since >= gap) id = next; return true; }
            if (HeirLine)
            {
                Now(StoryScript.LineWall, p.Tier >= 1, Balance.HeirGapWeeks);
                if (id == null && !Now(StoryScript.LineWall, false, 0) && !Now(StoryScript.LineWatched, p.Tier >= 2, Balance.HeirBreakWeeks))
                    Now(StoryScript.LineTop, p.Tier >= Balance.MaxTier, Balance.HeirGapWeeks);
                Now(StoryScript.LineBelt, champion, Balance.HeirNightWeeks);
                Now(StoryScript.LineLoss, lost, 1);
            }
            else if (HeirStageNow == HeirStage.Away) Now(StoryScript.HeirBack, true, Balance.HeirAwayWeeks);
            else
            {
                if (!Now(StoryScript.HeirCompared, p.Tier >= 1, Balance.HeirGapWeeks) && !Now(StoryScript.HeirBreak, p.Tier >= 2, Balance.HeirBreakWeeks))
                    Now(StoryScript.HeirTop, p.Tier >= Balance.MaxTier, Balance.HeirGapWeeks);
                // Nights that have just happened go first.
                Now(StoryScript.HeirBelt, champion, Balance.HeirNightWeeks);
                Now(StoryScript.HeirLoss, lost, 1);
            }
            return id == null ? null : StoryScript.HeirFor(id, HeirOlder, _s.HallOfFame.Count, _s.Generation == 2 && _s.Story.Beats.Contains(HeirKey(1, StoryScript.HeirBreak)));
        }

        /// <summary>This week's line from one of them.</summary>
        StoryNote? HeirNoteNow(out bool isNew)
        {
            isNew = false;
            if (IsOnExcursion || IsYoungLion) return null;
            string me = _s.Player.Name, star = HeirStar.Name;
            if (_s.FinalRun.Active) { isNew = true; return HeirNotes.Farewell(_s.FinalRun.WeeksRemaining, me, star, HeirOlder); }
            var stage = HeirStageNow;
            return NoteAt(_s.Week - _s.Story.StageWeek - Balance.StoryNoteFirstWeek, stage == HeirStage.Away ? Balance.HeirAwayNoteWeeks : Balance.StoryNoteEveryWeeks,
                HeirNotes.After(HeirLine, stage, me, star, HeirOlder), () => HeirNotes.Waiting(HeirLine, stage, me, star, HeirOlder), out isNew);
        }

        /// <summary>The story card's line in a later career.</summary>
        string HeirGoalNow()
        {
            string me = _s.Player.Name, star = HeirStar.Name;
            if (_s.FinalRun.Active) return "The farewell run. One last night, and it is " + me + "'s own.";
            var stage = HeirStageNow;
            if (stage == HeirStage.Start) return HeirLine ? "The back yards again. " + star + " has the chair now." : "The back yards again. This time " + star + " is in the chair.";
            if (stage == HeirStage.Away) return "The chair is empty. Keep wrestling. " + star + " is out there somewhere.";
            if (stage == HeirStage.Top) return HeirLine ? "One more name on the wall. No hurry." : "Not the next " + star + ". " + me + ".";
            if (HeirLine) return _s.Player.Tier >= 2 ? "The Grand Dome next. There is a row of boots by the curtain." : "There is an empty nail on the gym wall.";
            return stage == HeirStage.Back ? "The Grand Dome next. " + star + "'s boots are still there." : "Not the next " + star + ". Make them learn the other name.";
        }
    }
}
