using System;
using System.Collections.Generic;
using Ringside.Career;
using UnityEngine;

namespace Ringside.UI
{
    /// <summary>The player's numbers before a week ran (to animate what changed).</summary>
    public sealed class WeekSnapshot
    {
        public int Week, Money, Pop, Tier, Legacy, Generation;
        public int[] Stats = new int[5];

        public static WeekSnapshot Take(CareerManager c)
        {
            var p = c.Player;
            var s = new WeekSnapshot { Week = c.Week, Money = p.Money, Pop = p.CurrentPopularity(), Tier = p.Tier, Legacy = p.Legacy, Generation = c.Save.Generation };
            var stats = (StatType[])Enum.GetValues(typeof(StatType));
            s.Stats = new int[stats.Length];
            for (int i = 0; i < stats.Length; i++) s.Stats[i] = p.Stat(stats[i]);
            return s;
        }
    }

    /// <summary>Feedback for the week loop: snapshot before, celebrations in the post-week sequence, the changes after.</summary>
    public sealed partial class GameRoot
    {
        WeekSnapshot _weekBefore;
        readonly List<CareerLogEntry> _weekLog = new List<CareerLogEntry>();

        void BeginWeekFeedback()
        {
            if (Career == null) return;
            _weekBefore = WeekSnapshot.Take(Career);
            _weekLog.Clear();
        }

        void RecordWeekLog(CareerLogEntry e)
        {
            if (_weekBefore != null) _weekLog.Add(e);
        }

        /// <summary>Celebration steps for the post-week sequence (before the tier intro).</summary>
        void AddCelebrationSteps(List<Action<Action>> steps, bool quiet = false)
        {
            if (_weekBefore == null || Career == null) return;
            List<Celebration> cels;
            try { cels = Celebrations.FromLog(Career, _weekLog, _weekBefore); }
            catch (Exception e) { Debug.LogException(e); return; }
            for (int i = 0; i < cels.Count; i++)
            {
                var c = cels[i];
                // After the ending a belt or a milestone is a line in the corner, once the film is over: no card.
                if (quiet)
                    steps.Add(next => { Toasts.Show(c.Headline, string.IsNullOrEmpty(c.Detail) ? c.Sub : c.Detail, c.Accent); next(); });
                else if (i < Balance.UiMaxCelebrationsPerWeek)
                    steps.Add(next => Router.PushModal(Celebrations.Build(this, c, next)));
                else
                    Toasts.Show(c.Headline, string.IsNullOrEmpty(c.Detail) ? c.Sub : c.Detail, c.Accent);
            }
        }

        /// <summary>Cutscenes for this week's career moments (before the celebration cards).</summary>
        void AddSceneSteps(List<Action<Action>> steps, WeekReport report, bool storyWeek)
        {
            if (_weekBefore == null) return;
            try
            {
                // A celebration that opens on its own cutscene also takes the week: never two in a row.
                bool taken = storyWeek;
                var cels = Celebrations.FromLog(Career, _weekLog, _weekBefore);
                for (int i = 0; i < cels.Count && i < Balance.UiMaxCelebrationsPerWeek; i++)
                    if (cels[i].ColdOpen.Count > 0 && !Motion.Reduced && CareerScenes.CanPlay(this, cels[i].Still)) taken = true;
                if (CareerScenes.AddSteps(this, steps, _weekLog, report?.Match, _weekBefore, taken)) Autosave();
            }
            catch (Exception e) { Debug.LogException(e); }
        }

        /// <summary>Back in the room: the story's line, if a new one came. The walk screen shows the week's gains itself.</summary>
        void PlayWeekFeedback()
        {
            var before = _weekBefore;
            _weekBefore = null;
            _weekLog.Clear();
            if (before == null || Career == null) return;
            // Between chapters the story sends a line every few weeks; it stays on the locker's story card.
            var note = Career.StoryNoteNow(out bool fresh);
            if (fresh && note.HasValue && Career.PendingFall == null)
                Toasts?.Show(note.Value.From.Length == 0 ? "From the ringside chair" : note.Value.From, note.Value.Text, UiKit.Red);
        }

        string _storyRead;

        /// <summary>A story line came this week and the locker has not been opened since.</summary>
        public bool StoryNews
        {
            get
            {
                if (Career == null) return false;
                var note = Career.StoryNoteNow(out bool fresh);
                return fresh && note.HasValue && note.Value.Text != _storyRead;
            }
        }

        public void StoryNewsRead() => _storyRead = Career?.StoryNoteNow(out _)?.Text;

        /// <summary>The last week's changes, floated over the wrestler's head by the walk screen ("+$120", "+4 POP", "+3 POWER").</summary>
        public readonly List<(string text, Color color)> LastWeekDeltas = new List<(string, Color)>();

        void ComputeWeekDeltas()
        {
            var b = _weekBefore;
            if (b == null || Career == null) return;
            LastWeekDeltas.Clear();
            var p = Career.Player;
            int dm = p.Money - b.Money;
            if (dm != 0) LastWeekDeltas.Add(((dm > 0 ? "+$" : "-$") + Math.Abs(dm).ToString("N0"), dm > 0 ? UiKit.Green : UiKit.Red));
            if (b.Tier == p.Tier)
            {
                int dp = p.CurrentPopularity() - b.Pop;
                if (dp != 0) LastWeekDeltas.Add(((dp > 0 ? "+" : "") + dp + " POP", dp > 0 ? UiKit.Orange : UiKit.Red));
            }
            else LastWeekDeltas.Add(("TIER " + p.Tier + "!", UiFormat.TierColor(p.Tier)));
            int dl = p.Legacy - b.Legacy;
            if (dl != 0) LastWeekDeltas.Add(((dl > 0 ? "+" : "") + dl + " LEGACY", dl > 0 ? UiKit.Purple : UiKit.Red));
            var stats = (StatType[])Enum.GetValues(typeof(StatType));
            for (int i = 0; i < stats.Length && i < b.Stats.Length; i++)
            {
                int d = p.Stat(stats[i]) - b.Stats[i];
                if (d != 0) LastWeekDeltas.Add(((d > 0 ? "+" : "") + d + " " + UiFormat.StatName(stats[i]).ToUpperInvariant(), d > 0 ? UiFormat.StatColor(stats[i]) : UiKit.Red));
            }
        }

        bool MilestoneCelebratedThisWeek => _weekBefore != null;
    }
}
