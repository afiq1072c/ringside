namespace Ringside.Sim
{
    /// <summary>Honest odds for the Tale of the Tape: run the real sim N times headless. STUB: implementation pending.</summary>
    public static class MonteCarloOdds
    {
        /// <summary>Team A win rate over n sims with seeds seedBase..seedBase+n-1 (config's own seed untouched).</summary>
        public static double WinRateA(MatchConfig cfg, int n = Balance.OddsSimulations, int seedBase = 1) => 0.5;
    }
}
