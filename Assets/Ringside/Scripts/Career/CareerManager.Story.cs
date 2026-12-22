using System.Collections.Generic;

namespace Ringside.Career
{
    /// <summary>
    /// When each chapter of the story (Story/StoryScript) comes. The story follows the career: it needs the career to
    /// move, never to be won. One chapter in a week at most, in order, with room to breathe between them; the nights
    /// that cannot wait (the first fall, the Showdown) first catch up on whatever has not been told. It belongs to the
    /// first wrestler of a save: later generations have their own rivals, and the story behind them.
    /// </summary>
    public sealed partial class CareerManager
    {
        public StoryState Story => _s.Story;
        public bool StoryRunning => _s.Generation == 0;
        public bool StorySeen(StoryChapter c) => _s.Story.Seen.Contains((int)c);

        /// <summary>The chapter was shown (or skipped). Tells the save, never the simulation.</summary>
        public void MarkStory(StoryChapter c, bool won = true)
        {
            if (StorySeen(c)) return;
            _s.Story.Seen.Add((int)c);
            _s.Story.LastWeek = _s.Week;
            if (c == StoryChapter.LearnToFall) _s.Story.FirstMatchWon = won;
        }

        /// <summary>Saves from before the story join it where they are: what has already happened counts as told.</summary>
        static void BringUpToStory(CareerSave s)
        {
            if (s.Story == null) s.Story = new StoryState();
            if (s.Story.Version >= 1) return;
            s.Story.Version = 1;
            void Told(StoryChapter c) { if (!s.Story.Seen.Contains((int)c)) s.Story.Seen.Add((int)c); }
            Told(StoryChapter.Prologue);
            bool moved = s.Generation > 0 || s.Player.Matches > 0;
            if (moved) { Told(StoryChapter.Boots); Told(StoryChapter.LearnToFall); }
            if (s.Generation > 0 || s.ShowdownPlayed)
                foreach (var c in StoryScript.Order) if (c != StoryChapter.BootsAgain || s.Generation > 0) Told(c);
        }

        /// <summary>The name the chapter is about: after a retirement, the one who just hung up the boots.</summary>
        public string StoryName(StoryChapter c) =>
            _s.Generation > 0 && _s.HallOfFame.Count > 0 ? _s.HallOfFame[0].Generation == 0 ? _s.HallOfFame[0].Name : _s.HallOfFame.Find(h => h.Generation == 0)?.Name ?? _s.Player.Name : _s.Player.Name;

        /// <summary>Chapters to play before this match, in order (usually none).</summary>
        public List<StoryChapter> StoryBeforeMatch(PendingMatch pm)
        {
            var list = new List<StoryChapter>();
            if (!StoryRunning || pm == null) return list;
            if (_s.Player.Matches == 0 && !StorySeen(StoryChapter.Boots)) list.Add(StoryChapter.Boots);
            if (pm.IsShowdown && !StorySeen(StoryChapter.Ringside))
            {
                foreach (var c in new[] { StoryChapter.GoodSuit, StoryChapter.EmptyChair, StoryChapter.OneMoreMatch, StoryChapter.Greenwich, StoryChapter.PhoneCall, StoryChapter.LastNight })
                    if (!StorySeen(c)) list.Add(c);
            }
            return list;
        }

        /// <summary>Chapters to play now that the week is over, in order (usually none, else one). A lost match is a bad night,
        /// which is when "One More Match" would rather come.</summary>
        public List<StoryChapter> StoryAfterWeek(bool lostMatch = false)
        {
            var list = new List<StoryChapter>();
            if (_s.Generation == 1 && !StorySeen(StoryChapter.BootsAgain) && _s.HallOfFame.Count > 0) { list.Add(StoryChapter.BootsAgain); return list; }
            if (!StoryRunning) return list;
            if (_s.Player.Matches >= 1 && !StorySeen(StoryChapter.LearnToFall)) { list.Add(StoryChapter.LearnToFall); return list; }
            if (StorySeen(StoryChapter.Ringside)) return list;

            if (PendingFall != null && PendingFall.IsFirstFall && !StorySeen(StoryChapter.OneMoreMatch))
            {
                if (!StorySeen(StoryChapter.GoodSuit)) list.Add(StoryChapter.GoodSuit);
                if (!StorySeen(StoryChapter.EmptyChair)) list.Add(StoryChapter.EmptyChair);
                list.Add(StoryChapter.OneMoreMatch);
                return list;
            }
            if (_pending != null || PendingFall != null || IsOnExcursion || IsYoungLion) return list;
            int since = _s.Week - _s.Story.LastWeek, tier = _s.Player.Tier;
            if (since < Balance.StoryGapWeeks) return list;
            if (!StorySeen(StoryChapter.GoodSuit)) { if (tier >= 1) list.Add(StoryChapter.GoodSuit); }
            else if (!StorySeen(StoryChapter.EmptyChair)) { if (tier >= 2) list.Add(StoryChapter.EmptyChair); }
            else if (!StorySeen(StoryChapter.OneMoreMatch))
            {
                // The first fall brings it early (above); otherwise a bad night some weeks on, and always before the Dome.
                if (since >= (lostMatch ? Balance.StoryBadNightWeeks : Balance.StoryBadNightLatestWeeks) || tier >= 3) list.Add(StoryChapter.OneMoreMatch);
            }
            else if (!StorySeen(StoryChapter.Greenwich)) { if (tier >= 3) list.Add(StoryChapter.Greenwich); }
            else if (!StorySeen(StoryChapter.PhoneCall)) { if (since >= Balance.StoryPhoneCallWeeks) list.Add(StoryChapter.PhoneCall); }
            return list;
        }

        /// <summary>The next chapter this career is heading for, or null when the story has been told.</summary>
        public StoryChapter? StoryNext()
        {
            if (!StoryRunning) return null;
            foreach (var c in StoryScript.Order)
            {
                if (!StorySeen(c) && c != StoryChapter.LastNight) return c;
            }
            return null;
        }
    }
}
