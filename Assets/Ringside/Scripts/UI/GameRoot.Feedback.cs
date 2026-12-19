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

        /// <summary>After the hub is back: week tick, money / popularity floaters, stat bars filling.</summary>
        void PlayWeekFeedback()
        {
            var before = _weekBefore;
            _weekBefore = null;
            _weekLog.Clear();
            if (before == null || Career == null || Hub == null || Router.Current != Hub) return;
            var hub = Hub;
            try { hub.PrepareWeekFeedback(before); } catch (Exception e) { Debug.LogException(e); }
            float delay = Balance.UiScreenInMs + 40f;
            hub.Root?.schedule.Execute(() =>
            {
                try { hub.PlayWeekFeedback(before); }
                catch (Exception e) { Debug.LogException(e); }
            }).StartingIn((long)delay);
        }

        bool MilestoneCelebratedThisWeek => _weekBefore != null;
    }
}
