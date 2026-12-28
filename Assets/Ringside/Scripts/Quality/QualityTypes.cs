using System;

namespace Ringside.Quality
{
    /// <summary>Pre-match hype breakdown (0..2.0). Shown on the Tale of the Tape.</summary>
    [Serializable]
    public sealed class HypeReport
    {
        public double Rivalry, Stakes, Crowd, CareerMoment;
        public double Total;
    }

    /// <summary>Full 5-Star Formula breakdown. Total = clamp(Hype + Performance, 1, 5).</summary>
    [Serializable]
    public sealed class QualityReport
    {
        public HypeReport Hype = new HypeReport();
        // In-match performance (0..3.0)
        public double InternalLogic, Shape, CrowdInvestment, FinishPayoff, Novelty;
        public double Performance;
        /// <summary>Better than its billing (0..1.2): a story, a surprise or a fine match where nobody expected one.</summary>
        public double Beyond;
        public bool StoleTheShow => !Quiet && Beyond >= Balance.StoleTheShow && Stars >= Balance.StoleTheShowStars;
        /// <summary>It happened a few weeks ago already: the match keeps its stars, but nobody makes a fuss of it.</summary>
        public bool Quiet;
        public double Stars;         // raw, clamped 1..5
        public double DisplayStars;  // rounded to nearest 0.5
        public string Notes = "";    // human-readable reasons (callback, squash, etc.) for tuning logs
        // What happened, so the sentence after the match says nothing that did not.
        public int Tier, NearFalls;
        public bool FinisherEnding, SurpriseEnding, NobodyPinnedEnding;
    }
}
