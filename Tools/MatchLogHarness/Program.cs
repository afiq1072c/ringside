using System;
using System.Linq;
using Ringside.Sim;

namespace Ringside.Tools
{
    public static class Program
    {
        public static int Main(string[] args)
        {
            string mode = args.Length > 0 ? args[0] : "stats";
            if (mode == "stats") Stats();
            if (mode == "diag") Diag();
            if (mode == "probe") Probe();
            if (mode == "quality") QualityDist(args.Length > 1);
            return 0;
        }

        static void Diag()
        {
            int n = 1000; double fin = 0, fko = 0, nf = 0, rev = 0, hot = 0, tags = 0, sig = 0, cb = 0; int forced = 0; var hist = new int[8];
            for (int i = 0; i < n; i++)
            {
                var r = new MatchSimulator(MatchConfig.Singles(WrestlerSnapshot.Uniform("A", 60 + i % 30), WrestlerSnapshot.Uniform("B", 55), i % 4, 9000 + i)).RunToEnd();
                fin += r.Events.Count(e => e.Type == MatchEventType.Finisher);
                fko += r.Events.Count(e => e.Type == MatchEventType.Kickout && e.Value == 1);
                nf += r.Events.Count(e => e.Type == MatchEventType.NearFall);
                rev += r.Events.Count(e => e.Type == MatchEventType.Reversal);
                sig += r.Events.Count(e => e.Type == MatchEventType.Signature);
                cb += r.Events.Count(e => e.Type == MatchEventType.Comeback);
                if (r.ForcedFinish) forced++;
                hist[Math.Min(7, (r.Ticks - 150) / 10)]++;
            }
            Console.WriteLine($"per match: finishers {fin / n:0.00} finisherKickouts {fko / n:0.00} nearFalls {nf / n:0.00} reversals {rev / n:0.00} signatures {sig / n:0.00} comebacks {cb / n:0.00} forced {forced}");
            Console.WriteLine("end tick hist (150-159,160-..): " + string.Join(" ", hist));
            double tg = 0, ht = 0, dt = 0; int tf = 0;
            for (int i = 0; i < 300; i++)
            {
                var c = MatchConfig.Tag(WrestlerSnapshot.Uniform("A1", 60), WrestlerSnapshot.Uniform("A2", 60), WrestlerSnapshot.Uniform("B1", 60), WrestlerSnapshot.Uniform("B2", 60), 2, 77 + i);
                c.Strategy[0] = i % 2 == 0 ? TagStrategy.SaveHotTag : TagStrategy.StartStrong; c.FinishChoice[1] = TagFinishChoice.DoubleTeam;
                var r = new MatchSimulator(c).RunToEnd();
                tg += r.Events.Count(e => e.Type == MatchEventType.Tag); ht += r.Events.Count(e => e.Type == MatchEventType.HotTag); dt += r.Events.Count(e => e.Type == MatchEventType.DoubleTeam); if (r.ForcedFinish) tf++;
            }
            Console.WriteLine($"tag per match: tags {tg / 300:0.00} hot {ht / 300:0.00} doubleTeam {dt / 300:0.00} forced {tf}/300");
        }

        static void QualityDist(bool hot)
        {
            var rng = new Random(42); int n = 1000; var stars = new System.Collections.Generic.List<double>(); var debts = new System.Collections.Generic.List<double>();
            double il = 0, sh = 0, cr = 0, fp = 0, nv = 0, hy = 0;
            for (int i = 0; i < n; i++)
            {
                int tier = rng.Next(4);
                var cfg = MatchConfig.Singles(WrestlerSnapshot.Uniform("A", 40 + rng.Next(50)), WrestlerSnapshot.Uniform("B", 40 + rng.Next(50)), tier, 20000 + i, (Stakes)rng.Next(5));
                double pop = hot ? 90 : 20 + rng.Next(70);
                cfg.RivalryMeter = rng.NextDouble() < 0.3 ? rng.Next(101) : 0; cfg.CareerMomentFlag = rng.NextDouble() < 0.1; cfg.HasHistory = cfg.RivalryMeter > 0;
                if (hot) { cfg.TeamA[0].Traits.Add(Trait.ComebackKid); cfg.TeamB[0].Traits.Add(Trait.IronWill); cfg.Tier = 3; cfg.Stakes = Stakes.Title; cfg.RivalryMeter = 100; cfg.CareerMomentFlag = true; cfg.HasHistory = true; }
                var r = new MatchSimulator(cfg).RunToEnd();
                var q = Ringside.Quality.MatchQualityScorer.Score(cfg, r, pop);
                stars.Add(q.DisplayStars); debts.Add(r.FinalSellingDebt);
                il += q.InternalLogic; sh += q.Shape; cr += q.CrowdInvestment; fp += q.FinishPayoff; nv += q.Novelty; hy += q.Hype.Total;
                if (i < 5) Console.WriteLine($"{q.DisplayStars} {q.Notes}");
            }
            stars.Sort(); debts.Sort();
            Console.WriteLine($"avg hype {hy / n:0.00} logic {il / n:0.00} shape {sh / n:0.00} crowd {cr / n:0.00} payoff {fp / n:0.00} novelty {nv / n:0.00}");
            Console.WriteLine($"median {stars[n / 2]} p10 {stars[n / 10]} p90 {stars[n * 9 / 10]} fiveStar {stars.Count(x => x >= 5.0) * 100.0 / n:0.0}% debt p10/50/90 {debts[n / 10]:0} {debts[n / 2]:0} {debts[n * 9 / 10]:0}");
            Console.WriteLine(string.Join(" ", Enumerable.Range(2, 9).Select(k => $"{k / 2.0}:{stars.Count(x => x == k / 2.0)}")));
        }

        static void Probe()
        {
            int n = 500; double late = 0, above = 0; var maxHist = new int[11];
            for (int i = 0; i < n; i++)
            {
                var sim = new MatchSimulator(MatchConfig.Singles(WrestlerSnapshot.Uniform("A", 60), WrestlerSnapshot.Uniform("B", 60), 2, 300 + i));
                while (!sim.IsOver) { sim.Step(); if (sim.CurrentTick > sim.TargetTicks * 0.8) { late++; double mx = Math.Max(sim.Momentum(0), sim.Momentum(2)); if (mx > 70) above++; maxHist[(int)(mx / 10)]++; } }
            }
            Console.WriteLine($"finish-window ticks with someone >70: {above / late * 100:0.0}%  hist by 10s: {string.Join(" ", maxHist)}");
        }

        static void Stats()
        {
            for (int tier = 0; tier < 4; tier++)
            {
                int under = 0, n = 4000, forced = 0, maxStreak = 0; double ticks = 0, nf = 0;
                for (int i = 0; i < n; i++)
                {
                    var fav = WrestlerSnapshot.Uniform("Fav", 90); var dog = WrestlerSnapshot.Uniform("Dog", 40);
                    bool swap = i % 2 == 1;
                    var cfg = swap ? MatchConfig.Singles(dog, fav, tier, 1000 + i) : MatchConfig.Singles(fav, dog, tier, 1000 + i);
                    var r = new MatchSimulator(cfg).RunToEnd();
                    int dogTeam = swap ? 0 : 1;
                    if (r.WinningTeam == dogTeam) under++;
                    if (r.ForcedFinish) forced++;
                    maxStreak = Math.Max(maxStreak, r.MaxConsecutiveTicksBySide);
                    ticks += r.Ticks; nf += r.Events.Count(e => e.Type == MatchEventType.NearFall);
                }
                double formula = 1 - MatchSimulator.FormulaWinProb(90, 40, tier);
                Console.WriteLine($"Tier {tier}: underdog {under * 100.0 / n:0.0}% (formula {formula * 100:0.0}%) avgTicks {ticks / n:0} forced {forced} maxStreak {maxStreak} nearFalls/match {nf / n:0.00}");
            }
            for (int tier = 0; tier < 4; tier++)
            {
                int a = 0; int n = 1000;
                for (int i = 0; i < n; i++) { var r = new MatchSimulator(MatchConfig.Singles(WrestlerSnapshot.Uniform("A", 60), WrestlerSnapshot.Uniform("B", 60), tier, 5000 + i)).RunToEnd(); if (r.WinningTeam == 0) a++; }
                Console.WriteLine($"Tier {tier} even match: A wins {a / 10.0:0.0}%");
            }
        }
    }
}
