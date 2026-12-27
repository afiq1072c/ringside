using System;
using System.Collections.Generic;
using Ringside.Career;
using UnityEngine;

namespace Ringside.UI
{
    /// <summary>The player's numbers before a week ran (to animate what changed).</summary>
    public sealed class WeekSnapshot
    {
        public int Week, Money, Pop, Tier, Legacy;
        public int[] Stats = new int[5];

        public static WeekSnapshot Take(CareerManager c)
        {
            var p = c.Player;
            var s = new WeekSnapshot { Week = c.Week, Money = p.Money, Pop = p.CurrentPopularity(), Tier = p.Tier, Legacy = p.Legacy };
            var stats = (StatType[])Enum.GetValues(typeof(StatType));
            s.Stats = new int[stats.Length];
            for (int i = 0; i < stats.Length; i++) s.Stats[i] = p.Stat(stats[i]);
            return s;
        }
    }

    /// <summary>Feedback for the week loop: snapshot before, celebrations in the post-week sequence, animated deltas after.</summary>
    public sealed partial class GameRoot
    {
        WeekSnapshot _weekBefore;
        /// <summary>This week's training still, label and colour (flashed behind the stat gains when the hub comes back).</summary>
        (string still, string label, Color accent)? _trainingFlash;
        /// <summary>The still of the last training the player did (Training tab header).</summary>
        public string LastTrainingStill { get; private set; }
        readonly List<CareerLogEntry> _weekLog = new List<CareerLogEntry>();

        void BeginWeekFeedback()
        {
            if (Career == null) return;
            _weekBefore = WeekSnapshot.Take(Career);
            // _trainingFlash is set by DoAction just before this week runs; a week that fails clears it (RunWeek).
            _weekLog.Clear();
        }

        void RecordWeekLog(CareerLogEntry e)
        {
            if (_weekBefore != null) _weekLog.Add(e);
        }

        /// <summary>Celebration steps for the post-week sequence (before the tier intro).</summary>
        void AddCelebrationSteps(List<Action<Action>> steps)
        {
            if (_weekBefore == null || Career == null) return;
            List<Celebration> cels;
            try { cels = Celebrations.FromLog(Career, _weekLog, _weekBefore); }
            catch (Exception e) { Debug.LogException(e); return; }
            for (int i = 0; i < cels.Count; i++)
            {
                var c = cels[i];
                if (i < Balance.UiMaxCelebrationsPerWeek)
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

        /// <summary>After the hub is back: week tick, money / popularity floaters, stat bars filling.</summary>
        void PlayWeekFeedback()
        {
            var before = _weekBefore;
            var flash = _trainingFlash;
            _weekBefore = null;
            _trainingFlash = null;
            _weekLog.Clear();
            bool onHub = Hub != null && Router.Current == Hub;
            if (before == null || Career == null || !(onHub || WalkMode)) return;
            // Between chapters the story sends a line every few weeks; it stays on the hub's story card.
            var note = Career.StoryNoteNow(out bool fresh);
            if (fresh && note.HasValue && Career.PendingFall == null)
                Toasts?.Show(note.Value.From.Length == 0 ? "From the ringside chair" : note.Value.From, note.Value.Text, UiKit.Red);
            if (!onHub) return; // the walk screen shows the week's gains itself
            var hub = Hub;
            if (flash.HasValue)
            {
                var f = flash.Value;
                // The banner layer sits under the floaters / bursts (Fx layer), so "+3 POWER" pops over the still.
                hub.Root?.schedule.Execute(() =>
                {
                    try { Cinematics.FlashCard(Router.BannerLayer, f.still, f.label, f.accent); }
                    catch (Exception e) { Debug.LogException(e); }
                }).StartingIn((long)Balance.UiScreenInMs);
            }
            try { hub.PrepareWeekFeedback(before); } catch (Exception e) { Debug.LogException(e); }
            float delay = Balance.UiScreenInMs + 40f;
            hub.Root?.schedule.Execute(() =>
            {
                try { hub.PlayWeekFeedback(before); }
                catch (Exception e) { Debug.LogException(e); }
            }).StartingIn((long)delay);
        }

        /// <summary>The last week's changes as short chips for the hub feed ("+$120", "+4 POP", "+3 POWER").</summary>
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
