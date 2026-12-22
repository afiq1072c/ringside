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
            BondAfter(c);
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

        /// <summary>The last chapter told, or null before the first match.</summary>
        StoryChapter? StoryLast()
        {
            StoryChapter? last = null;
            foreach (var c in StoryScript.Order) if (c != StoryChapter.Prologue && c != StoryChapter.LastNight && StorySeen(c)) last = c;
            return last;
        }

        /// <summary>This week's line between two chapters, for the hub's story card, or null. <paramref name="isNew"/>: it came this week.</summary>
        public StoryNote? StoryNoteNow(out bool isNew)
        {
            isNew = false;
            var last = StoryLast();
            if (!StoryRunning || last == null || IsOnExcursion || IsYoungLion) return null;
            int since = _s.Week - _s.Story.LastWeek - Balance.StoryNoteFirstWeek;
            if (since < 0) return null;
            var notes = StoryNotes.After(last.Value, _s.Player.Name);
            if (notes.Count == 0) return null;
            int i = since / Balance.StoryNoteEveryWeeks;
            isNew = since % Balance.StoryNoteEveryWeeks == 0 && i < notes.Count;
            return notes[System.Math.Min(i, notes.Count - 1)];
        }

        /// <summary>What the story puts at ringside in this match, or null (abroad, in the dojo, before the first chapter).</summary>
        public StoryCorner StoryCornerFor(PendingMatch pm)
        {
            var last = StoryLast();
            if (last == null || pm?.Config == null || pm.Config.Venue != Ringside.Sim.ArenaVenue.ByTier) return null;
            if (_s.Generation > 0 && !StorySeen(StoryChapter.BootsAgain)) return null;
            int told = System.Array.IndexOf(StoryScript.Order, last.Value) - System.Array.IndexOf(StoryScript.Order, StoryChapter.GoodSuit) + 1;
            return new StoryCorner
            {
                Boots = last.Value != StoryChapter.EmptyChair,
                Retired = _s.Generation > 0,
                Kites = told <= 0 ? 0 : last.Value == StoryChapter.EmptyChair ? 1 : System.Math.Min(10, told * told / 4 + 1),
            };
        }

        /// <summary>What the booth may say about it in this match (empty when it has nothing to see).</summary>
        public List<string> StoryBoothLines(PendingMatch pm) =>
            StoryCornerFor(pm) == null || pm.IsTutorialMatch ? new List<string>() : StoryNotes.BoothAfter(StoryLast().Value, _s.Player.Name);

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
