namespace Ringside.Sim
{
    /// <summary>
    /// Honest odds for the Tale of the Tape: run the REAL sim N times headless (never a stat formula).
    /// Deterministic: seeds seedBase..seedBase+n-1, so the same booking always shows the same odds.
    /// </summary>
    public static class MonteCarloOdds
    {
        /// <summary>Team A win rate over n sims with seeds seedBase..seedBase+n-1 (config's own seed untouched).</summary>
        public static double WinRateA(MatchConfig cfg, int n = Balance.OddsSimulations, int seedBase = 1)
        {
            if (n <= 0) return 0.5;
            int wins = 0;
            for (int i = 0; i < n; i++)
            {
                var c = cfg.WithSeed(seedBase + i);
                c.Tutorial = false; // odds describe a real match, not the scripted tutorial
                if (new MatchSimulator(c).RunToEnd().WinningTeam == 0) wins++;
            }
            return wins / (double)n;
        }
    }
}
