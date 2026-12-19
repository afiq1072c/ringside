using Ringside.Sim;

namespace Ringside.Quality
{
    /// <summary>
    /// THE 5-STAR FORMULA. Match Quality = clamp(PreMatchHype + InMatchPerformance, 1, 5).
    /// STUB API (signatures are the contract other systems code against). Full implementation pending.
    /// </summary>
    public static class MatchQualityScorer
    {
        /// <summary>Pre-match hype (0..2), shown on the Tale of the Tape before the bell.</summary>
        public static HypeReport ComputeHype(MatchConfig cfg, double avgPopularity) => new HypeReport();

        /// <summary>Full score from the event log (reads the sim's crowd channel; never recomputes crowd).</summary>
        public static QualityReport Score(MatchConfig cfg, MatchResult result, double avgPopularity)
            => new QualityReport { Stars = 2.5, DisplayStars = 2.5, Performance = 2.5 };

        public static double RoundToHalf(double stars) => System.Math.Round(stars * 2.0, System.MidpointRounding.AwayFromZero) / 2.0;
    }
}
