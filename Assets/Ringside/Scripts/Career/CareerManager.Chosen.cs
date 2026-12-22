using System;
using Ringside.Sim;

namespace Ringside.Career
{
    /// <summary>
    /// A match the player picked is worth more than the one a training week brings, as long as the wrestler goes into it
    /// fresh and in training: the stat it leaned on improves, and more people notice. A quick week gets none of it, so
    /// choosing well beats skipping. Tunables: Balance.Chosen.cs.
    /// </summary>
    public sealed partial class CareerManager
    {
        bool _quick;

        /// <summary>What picking a booking adds, in the words shown next to it.</summary>
        public static string ChosenBookingNote => "Pick it yourself while fresh and in training: your most used stat improves, and +" + Balance.ChosenBookingPopularity + " popularity.";

        void ChosenBookingReward(PendingMatch pm, MatchResult result)
        {
            if (!pm.PlayerChose || pm.IsYoungLion || pm.IsExcursion) return;
            var p = _s.Player;
            // Turning up worn out, or without having trained lately, impresses nobody.
            if (p.Wear >= Balance.ChosenBookingMaxWear || _s.LastTrainedWeek < 0 || _s.Week - _s.LastTrainedWeek > Balance.ChosenBookingTrainedWithin) return;
            var st = MostUsedStat(result);
            int cur = p.Stat(st), gain = Math.Min(Balance.ChosenBookingStatGain, Math.Max(0, TrainCap(_s, st) - cur));
            p.SetStat(st, cur + gain);
            AddPopularity(Balance.ChosenBookingPopularity);
            AddPrestige(Balance.ChosenBookingPrestige);
            Log("PICKED", "Your pick paid off: " + (gain > 0 ? "+" + gain + " " + st.ToString().ToLowerInvariant() + ", " : "")
                + "+" + Balance.ChosenBookingPopularity + " popularity.");
        }

        /// <summary>The stat behind most of the player's moves; the weakest one if the match showed none.</summary>
        StatType MostUsedStat(MatchResult result)
        {
            var n = new int[Enum.GetValues(typeof(MoveStat)).Length];
            if (result.Events != null)
                foreach (var e in result.Events)
                {
                    if (e.Actor != 0 || string.IsNullOrEmpty(e.MoveName)) continue;
                    foreach (var m in MoveCatalog.Regular)
                        if (m.Name == e.MoveName) { n[(int)m.Stat]++; break; }
                }
            int best = 0;
            for (int i = 1; i < n.Length; i++) if (n[i] > n[best]) best = i;
            if (n[best] > 0) return (StatType)Enum.Parse(typeof(StatType), ((MoveStat)best).ToString());
            StatType weak = StatType.Power;
            foreach (StatType s in Enum.GetValues(typeof(StatType))) if (_s.Player.Stat(s) < _s.Player.Stat(weak)) weak = s;
            return weak;
        }
    }
}
