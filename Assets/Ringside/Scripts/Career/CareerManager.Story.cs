using System.Collections.Generic;

namespace Ringside.Career
{
    /// <summary>
    /// When each chapter of the story (Story/StoryScript) comes. The story follows the career: it needs the career to
    /// move, never to be won. One chapter in a week at most, in order, with room to breathe between them; the nights
    /// that cannot wait (the first fall, the Showdown) first catch up on whatever has not been told. It belongs to the
    /// first wrestler of a save: later generations have their own (CareerManager.Heirs.cs), and this one behind them.
    /// </summary>
    public sealed partial class CareerManager
    {
        public StoryState Story => _s.Story;
        public bool StoryRunning => _s.Generation == 0;
        public bool StorySeen(StoryChapter c) => _s.Story.Seen.Contains((int)c);

        /// <summary>The chapter was shown (or skipped). Tells the save, not the simulation, except that Grant Sterling gets to the Dome.</summary>
        public void MarkStory(StoryChapter c, bool won = true)
        {
            if (StorySeen(c)) return;
            _s.Story.Seen.Add((int)c);
            _s.Story.LastWeek = _s.Week;
            if (c == StoryChapter.LearnToFall) _s.Story.FirstMatchWon = won;
            // Wherever he was, he is at the Dome by the time the story is.
            if (c == StoryChapter.Greenwich && StoryRunning && _s.Rival.Tier < _s.Player.Tier) _s.Rival.Progress = System.Math.Max(_s.Rival.Progress, Balance.RivalClimbThreshold);
            BondAfter(c);
        }

        /// <summary>Saves from before the story join it where they are: what has already happened counts as told.</summary>
        static void BringUpToStory(CareerSave s)
        {
            if (s.Story == null) s.Story = new StoryState();
            if (s.Generation > 0 && s.Story.StageWeek < 0) { s.Story.StageWeek = s.Week; s.Story.Bond = Balance.StoryBondStart; } // a later career from before those had a story
            if (s.Generation > 0 && s.Rival.ManagerName == PresetWrestlers.RivalManagerName) s.Rival.ManagerName = PresetWrestlers.LaterManagerName;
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

        /// <summary>The one the story was about, once retired (null before), so its pictures keep showing that wrestler.</summary>
        public HallOfFameEntry StoryVeteran => _s.Generation > 0 ? _s.HallOfFame.Find(h => h.Generation == 0) : null;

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
            if (HeirRunning) return HeirNoteNow(out isNew);
            var last = StoryLast();
            if (!StoryRunning || last == null || IsOnExcursion || IsYoungLion) return null;
            if (_s.FinalRun.Active && last == StoryChapter.Ringside) { isNew = true; return StoryNotes.Farewell(_s.FinalRun.WeeksRemaining, _s.Player.Name); }
            return NoteAt(_s.Week - _s.Story.LastWeek - Balance.StoryNoteFirstWeek, last.Value == StoryChapter.PhoneCall ? Balance.StoryNoteEveryCountdown : Balance.StoryNoteEveryWeeks,
                StoryNotes.After(last.Value, _s.Player.Name), () => StoryNotes.Waiting(last.Value, _s.Player.Name), out isNew);
        }

        /// <summary>The note a stretch has reached this many weeks after its first: its own in order, then the ones for a long wait.</summary>
        static StoryNote? NoteAt(int since, int every, List<StoryNote> notes, System.Func<List<StoryNote>> waiting, out bool isNew)
        {
            isNew = false;
            if (since < 0 || notes.Count == 0) return null;
            int i = since / every;
            if (i < notes.Count) { isNew = since % every == 0; return notes[i]; }
            // A chapter can wait a long time for the next company: small things, further apart, until it moves on.
            int late = since - notes.Count * every;
            isNew = late % Balance.StoryNoteEveryLate == 0;
            var wait = waiting();
            return wait[late / Balance.StoryNoteEveryLate % wait.Count];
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
                Retired = _s.Generation > 0, Empty = HeirStarAway,
                Kites = told <= 0 ? 0 : last.Value == StoryChapter.EmptyChair ? 1 : System.Math.Min(10, told * told / 4 + 1),
            };
        }

        /// <summary>What the booth may say about it in this match (empty when it has nothing to see).</summary>
        public List<string> StoryBoothLines(PendingMatch pm)
        {
            if (StoryCornerFor(pm) == null || pm.IsTutorialMatch) return new List<string>();
            if (pm.IsShowdown && StoryRunning) return StoryNotes.BoothLastNight(_s.Player.Name);
            if (HeirRunning) return HeirNotes.Booth(HeirLine, HeirStarAway ? HeirStage.Away : HeirStageNow == HeirStage.Away ? HeirStage.Back : HeirStageNow, _s.Player.Name, HeirStar.Name);
            var lines = StoryNotes.BoothAfter(StoryLast().Value, _s.Player.Name);
            if (pm.OpponentId == _s.Rival.NpcId) lines.RemoveAll(l => l.Contains(_s.Rival.Name)); // he can't watch from the tunnel and be in the ring
            return lines;
        }

        /// <summary>What the story is waiting for, as things stand this week (the hub's story card), or null when it has been told.</summary>
        public string StoryGoalNow()
        {
            var next = StoryNext();
            if (next == null) return HeirRunning ? HeirGoalNow() : null;
            int tier = _s.Player.Tier;
            var c = next.Value;
            if (c == StoryChapter.GoodSuit && IsYoungLion) return "Get out of the dojo first. Somebody is watching.";
            if (c == StoryChapter.GoodSuit && tier >= 1) return "Out of the back yards at last. Somebody noticed.";
            if (c == StoryChapter.EmptyChair && tier >= 2) return "On television now. Silas Crane has seen it too.";
            if (c == StoryChapter.Greenwich && tier >= 3) return "The Grand Dome. The building where Theo fell.";
            if (c == StoryChapter.BootsAgain && _s.FinalRun.Active) return "The farewell run. One last night, and it is " + _s.Player.Name + "'s own.";
            if (c == StoryChapter.BootsAgain && _s.Story.Beats.Contains(StoryScript.WhenToStop) && CanStartFinalRun()) return "A farewell run, whenever it feels right. Ask the promoter for it.";
            var weeks = WeeksToLastNight();
            if (!weeks.HasValue) return StoryGoalOnTheWay(c, tier) ?? StoryScript.GoalOf(c);
            if (tier < Balance.ShowdownTitleMinTier) return "Get back to the Grand Dome. Grant Sterling is still up there.";
            return weeks.Value <= 0 ? "The last night. " + _s.Player.Name + " and Grant Sterling, at the Grand Dome."
                : (weeks.Value == 1 ? "One week" : weeks.Value + " weeks") + " to the last night: Grant Sterling, at the Grand Dome.";
        }

        /// <summary>The chapters that wait for the next company: how near it is, so the line moves with the career. Null: nothing new to say.</summary>
        string StoryGoalOnTheWay(StoryChapter c, int tier)
        {
            int from = c == StoryChapter.GoodSuit ? 0 : c == StoryChapter.EmptyChair ? 1 : c == StoryChapter.Greenwich ? 2 : -1;
            if (tier != from) return null;
            var way = GetTierProgress();
            bool half = way.Fraction >= Balance.StoryGoalHalfway;
            switch (c)
            {
                case StoryChapter.GoodSuit:
                    bool watched = _s.Story.Beats.Contains("back_row");
                    return way.Qualified ? (watched ? "The back yards are nearly behind us. The man in the good suit saw it." : "The back yards are nearly behind us. Somebody will ring.")
                        : watched ? "A man in a good suit came to watch. Make it out of the back yards."
                        : half ? "Halfway out of the back yards. Somebody is watching." : null;
                case StoryChapter.EmptyChair:
                    return way.Qualified ? "Television is about to ring." : half ? "Halfway to television. Silas Crane is watching too." : null;
                default:
                    return way.Qualified ? "The Grand Dome is about to ring. Theo's building." : half ? "Halfway to the Grand Dome, where Theo fell." : null;
            }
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
