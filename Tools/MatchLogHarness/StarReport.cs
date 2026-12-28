using System;
using System.Collections.Generic;
using System.Linq;
using Ringside.Quality;
using Ringside.Sim;

namespace Ringside.Tools
{
    /// <summary>Star ratings by billing and tier with what each part of the formula gave, for strangers and for a hot rivalry.</summary>
    static class StarReport
    {
        public static void Run(int n)
        {
            Console.WriteLine($"== stars ({n} singles per row; average of each part, then how often each rating) ==");
            foreach (bool hot in new[] { false, true })
                foreach (var stakes in new[] { Stakes.Standard, Stakes.Title })
                    for (int tier = 0; tier < 4; tier++) Row(n, hot, stakes, tier);
        }

        static void Row(int n, bool hot, Stakes stakes, int tier)
        {
            var q = new List<QualityReport>(); double nfs = 0; int spam = 0, build = 0;
            for (int i = 0; i < n; i++)
            {
                var rng = new Random(9000 + i);
                int s = (int)Balance.OpponentStatBase[tier] + 4;
                WrestlerSnapshot W(string name) => WrestlerSnapshot.Uniform(name, s + rng.Next(14), (Archetype)rng.Next(4));
                var cfg = MatchConfig.Singles(W("A"), W("B"), tier, 50000 + i, stakes); cfg.Story = MatchStory.Auto;
                if (hot) { cfg.RivalryMeter = 60 + rng.Next(41); cfg.HasHistory = true; }
                var r = new MatchSimulator(cfg).RunToEnd();
                var one = MatchQualityScorer.Score(cfg, r, 25 + tier * 15);
                q.Add(one);
                int nf = r.Events.Count(e => e.Type == MatchEventType.NearFall);
                nfs += nf; if (nf > Balance.NearFallCap) spam++;
                if (one.Notes.Contains("uneven")) build++;
            }
            string Rate(double lo, double hi) => $"{q.Count(x => x.DisplayStars >= lo && x.DisplayStars < hi) * 100.0 / n:0}%";
            Console.WriteLine($"{(hot ? "rivals   " : "strangers")} {stakes,-8} t{tier}: {q.Average(x => x.Stars):0.00} stars | hype {q.Average(x => x.Hype.Total):0.00} logic {q.Average(x => x.InternalLogic):0.00} shape {q.Average(x => x.Shape):0.00} crowd {q.Average(x => x.CrowdInvestment):0.00} finish {q.Average(x => x.FinishPayoff):0.00} novelty {q.Average(x => x.Novelty):0.00}"
                + $" | near-falls {nfs / n:0.0}, over the cap {spam * 100 / n}%, uneven {build * 100 / n}% | under 2.5 {Rate(0, 2.5)}, 2.5 {Rate(2.5, 3)}, 3 {Rate(3, 3.5)}, 3.5 {Rate(3.5, 4)}, 4 {Rate(4, 4.5)}, 4.5 {Rate(4.5, 5)}, 5 {Rate(5, 6)}");
        }
    }
}
