namespace Ringside.Sim
{
    /// <summary>
    /// Honest odds for the Tale of the Tape: run the REAL sim N times headless (never a stat formula).
    /// Deterministic: the same booking always shows the same odds.
    ///
    /// Variance reduction (antithetic pairs): each seed is run twice, once as booked and once with the
    /// corners swapped. The same random stream then favors the same CORNER, so the pair's outcomes are
    /// anti-correlated and the estimate has less variance than N independent runs (tested: N=200 stays
    /// within 0.05 of a 2000-run reference). It also cancels any seat bias.
    /// </summary>
    public static class MonteCarloOdds
    {
        /// <summary>
        /// Team A win rate over n sims using seeds seedBase..seedBase+(n+1)/2-1, each as booked and
        /// corner-swapped (config's own seed untouched).
        /// </summary>
        public static double WinRateA(MatchConfig cfg, int n = Balance.OddsSimulations, int seedBase = 1)
        {
            if (n <= 0) return 0.5;
            int wins = 0;
            for (int i = 0; i < n; i++)
            {
                bool swapped = (i & 1) == 1;
                var c = cfg.WithSeed(seedBase + i / 2);
                c.Story = MatchStory.Plain; // a story never changes who wins (MatchStories.cs), and this is quicker
                c.Tutorial = false; // odds describe a real match, not the scripted tutorial
                if (swapped) SwapCorners(c);
                int winner = new MatchSimulator(c).RunToEnd().WinningTeam;
                if (winner == (swapped ? 1 : 0)) wins++;
            }
            return wins / (double)n;
        }

        static System.Tuple<MatchConfig, double> _last; // one object, so two threads never mix up a booking and its odds

        /// <summary>The odds of a booking with no plan picked: what the fight poster shows and what the corner goes by. The last booking is remembered.</summary>
        public static double Booked(MatchConfig cfg)
        {
            var last = _last;
            if (last != null && ReferenceEquals(last.Item1, cfg)) return last.Item2;
            var plain = cfg.WithSeed(cfg.Seed);
            plain.PlanA = GamePlan.None;
            double odds = WinRateA(plain);
            _last = System.Tuple.Create(cfg, odds);
            return odds;
        }

        static void SwapCorners(MatchConfig c)
        {
            var t = c.TeamA; c.TeamA = c.TeamB; c.TeamB = t;
            var s = c.Strategy[0]; c.Strategy[0] = c.Strategy[1]; c.Strategy[1] = s;
            var f = c.FinishChoice[0]; c.FinishChoice[0] = c.FinishChoice[1]; c.FinishChoice[1] = f;
            var p = c.PlanA; c.PlanA = c.PlanB; c.PlanB = p;
        }
    }
}
