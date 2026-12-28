using System.Collections.Generic;

namespace Ringside.Quality
{
    /// <summary>One plain sentence on what earned or cost a match its stars, in place of the score breakdown.</summary>
    public static class QualitySentence
    {
        struct Part { public double Share; public string Good, Bad; }

        public static string For(QualityReport q)
        {
            if (q == null) return "";
            if (q.StoleTheShow) return "Nobody came to see this one. It stole the show.";
            var parts = new List<Part>
            {
                P(q.InternalLogic, Balance.InternalLogicMax, "selling that made every big hit count", "big hits that were shrugged off"),
                P(q.Shape, Balance.ShapeMax, "a build full of near-falls", "a flat build with little doubt about it"),
                P(q.CrowdInvestment, Balance.CrowdInvestmentMax, "a hot crowd", "a quiet crowd"),
                P(q.FinishPayoff, Balance.FinishPayoffMax, "a finish that paid off", "a flat finish"),
                P(q.Novelty, Balance.NoveltyMax, "plenty of variety", "too little variety"),
            };
            parts.Sort((a, b) => b.Share.CompareTo(a.Share));
            var best = parts[0]; var next = parts[1]; var worst = parts[parts.Count - 1];
            // What was at stake can lift a match, but it is nothing the wrestlers did wrong when it is missing.
            var hype = P(q.Hype.Total, Balance.HypeMax, "a lot riding on it", "nothing much riding on it");
            if (hype.Share >= 0.5) { next = best; best = hype; }

            bool praise = best.Share >= 0.5, fault = worst.Share < 0.5;
            if (praise && fault && q.DisplayStars > 2.0 && q.DisplayStars < 4.0) return Capital(best.Good) + " lifted it, but " + worst.Bad + " held it back.";
            if (praise && (!fault || q.DisplayStars >= 3.0)) return "What made it: " + best.Good + " and " + next.Good + ".";
            if (fault) return "What held it back: " + worst.Bad + ".";
            return "A solid match with nothing that stood out.";
        }

        static Part P(double value, double max, string good, string bad) => new Part { Share = max > 0 ? value / max : 0, Good = good, Bad = bad };

        static string Capital(string s) => char.ToUpperInvariant(s[0]) + s.Substring(1);
    }
}
