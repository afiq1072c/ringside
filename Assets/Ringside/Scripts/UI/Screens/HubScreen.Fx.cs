using System;
using Ringside.Career;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    public sealed partial class HubScreen
    {
        /// <summary>
        /// What the week changed, animated on the rebuilt hub: the week chip ticks up, money / popularity deltas float
        /// up from their chips, and every stat that moved fills (or drains) its bar from the old value with a
        /// "+3 POWER" pop, a burst and a chime. Stats on a tab that isn't showing get a toast instead.
        /// </summary>
        /// <summary>Show the old numbers right away (so the animation that follows starts from them, not jumps back).</summary>
        public void PrepareWeekFeedback(WeekSnapshot before)
        {
            if (before == null || C == null || Motion.Reduced) return;
            var p = C.Player;
            if (_weekChip != null) _weekChip.text = UiFormat.Week(before.Week);
            if (_moneyChip != null) _moneyChip.text = UiFormat.Money(before.Money);
            if (_popChip != null && before.Tier == p.Tier) _popChip.text = "POP " + before.Pop;
            var stats = (StatType[])Enum.GetValues(typeof(StatType));
            for (int i = 0; i < stats.Length && i < before.Stats.Length; i++)
            {
                if (!_statBars.TryGetValue(stats[i], out var bar)) continue;
                var fill = bar.Q("fill");
                var value = bar.Q<Label>("value");
                if (fill != null) fill.style.width = Length.Percent(Mathf.Clamp01(before.Stats[i] / 100f) * 100f);
                if (value != null) value.text = before.Stats[i].ToString();
            }
        }

        public void PlayWeekFeedback(WeekSnapshot before)
        {
            if (before == null || C == null || Root == null || Root.panel == null) return;
            var p = C.Player;
            var fx = App.Router.FxLayer;

            if (_weekChip != null && C.Week != before.Week)
            {
                Motion.Count(_weekChip, before.Week, C.Week, Balance.UiWeekTickMs, UiFormat.Week);
                Motion.Pop(_weekChip, 1.35f, Balance.UiWeekTickMs);
                UiSound.Play(UiSfx.Tick);
            }

            int dMoney = p.Money - before.Money;
            if (_moneyChip != null && dMoney != 0)
            {
                Motion.Count(_moneyChip, before.Money, p.Money, Balance.UiWeekTickMs * 2f, UiFormat.Money);
                Motion.Floater(fx, Center(_moneyChip), (dMoney > 0 ? "+$" : "-$") + Math.Abs(dMoney).ToString("N0"), dMoney > 0 ? UiKit.Green : UiKit.Red, 24, 120f);
                if (dMoney > 0) UiSound.Play(UiSfx.Coin, 0.7f);
            }

            int dPop = before.Tier == p.Tier ? p.CurrentPopularity() - before.Pop : 0;
            if (_popChip != null && dPop != 0)
            {
                Motion.Count(_popChip, before.Pop, p.CurrentPopularity(), Balance.UiWeekTickMs * 2f, v => "POP " + v);
                Motion.Floater(fx, Center(_popChip), (dPop > 0 ? "+" : "") + dPop + " POP", dPop > 0 ? UiKit.Yellow : UiKit.Red, 24, 260f);
            }

            var stats = (StatType[])Enum.GetValues(typeof(StatType));
            float delay = 200f;
            bool anyGain = false;
            for (int i = 0; i < stats.Length && i < before.Stats.Length; i++)
            {
                var st = stats[i];
                int now = p.Stat(st), was = before.Stats[i];
                if (now == was) continue;
                int d = now - was;
                string label = (d > 0 ? "+" : "") + d + " " + UiFormat.StatName(st).ToUpperInvariant();
                if (_statBars.TryGetValue(st, out var bar) && bar.panel != null)
                {
                    AnimateStat(bar, was, now, UiFormat.StatColor(st), label, d > 0, delay);
                    delay += 180f;
                }
                else App.Toasts.Show(label, UiFormat.StatName(st) + " " + was + " → " + now, d > 0 ? UiFormat.StatColor(st) : UiKit.Red, Balance.UiShortToastSeconds);
                if (d > 0) anyGain = true;
            }
            if (anyGain) UiSound.Play(UiSfx.Train);
        }

        void AnimateStat(VisualElement bar, int was, int now, Color color, string label, bool gain, float delayMs)
        {
            var fill = bar.Q("fill");
            var value = bar.Q<Label>("value");
            if (fill != null) Motion.FillBar(fill, was / 100f, now / 100f, Balance.UiStatGainMs, delayMs);
            if (value != null) Motion.Count(value, was, now, Balance.UiStatGainMs, v => v.ToString(), delayMs);
            // Flash the row.
            var baseBg = bar.resolvedStyle.backgroundColor;
            UiKit.Radius(bar, 6);
            Motion.Run(bar, 700f, t =>
            {
                float k = t < 0.2f ? t / 0.2f : 1f - (t - 0.2f) / 0.8f;
                bar.style.backgroundColor = Color.Lerp(new Color(1, 1, 1, 0), gain ? new Color(1f, 0.85f, 0.3f, 0.55f) : new Color(1f, 0.3f, 0.3f, 0.45f), k);
            }, () => bar.style.backgroundColor = new Color(0, 0, 0, 0), Motion.Linear, delayMs);
            var track = fill != null ? fill.parent : bar;
            var tb = track.worldBound;
            var end = new Vector2(tb.xMin + tb.width * Mathf.Clamp01(now / 100f), tb.center.y);
            var fx = App.Router.FxLayer;
            Motion.Floater(fx, new Vector2(end.x, tb.yMin - 6), label, gain ? color : UiKit.Red, 26, delayMs);
            if (gain) Motion.Burst(fx, end, color, -1, delayMs + Balance.UiStatGainMs * 0.6f);
            else Motion.Shake(bar, 300f, 4f);
        }

        static Vector2 Center(VisualElement e) => e.worldBound.center;
    }
}
