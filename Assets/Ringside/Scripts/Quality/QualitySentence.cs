using System;
using System.Collections.Generic;

namespace Ringside.Quality
{
    /// <summary>
    /// One plain sentence on what earned or cost a match its stars, in place of the score breakdown. Each part is judged
    /// against what is usual on that tier, and says only what happened.
    /// </summary>
    public static class QualitySentence
    {
        struct Part { public double Share, Odd; public string Good, Bad; }

        public static string For(QualityReport q)
        {
            if (q == null) return "";
            if (q.StoleTheShow) return "Nobody came to see this one. It stole the show.";
            int t = Math.Max(0, Math.Min(Balance.UsualCrowd.Length - 1, q.Tier));
            var parts = new List<Part>
            {
                P(q.InternalLogic, Balance.InternalLogicMax, Balance.UsualLogic[t], Balance.LogicSpread, "selling that made every big hit count", "big hits that were shrugged off"),
                P(q.Shape, Balance.ShapeMax, Balance.UsualShape[t], Balance.ShapeSpread,
                    q.NearFalls >= 2 ? "a build full of near-falls" : "a build that kept rising",
                    q.NearFalls == 0 ? "not one near-fall" : "a flat build with little doubt about it"),
                P(q.CrowdInvestment, Balance.CrowdInvestmentMax, Balance.UsualCrowd[t], Balance.CrowdSpread, "a crowd louder than usual", "a crowd quieter than usual"),
                P(q.FinishPayoff, Balance.FinishPayoffMax, Balance.UsualFinish[t], Balance.FinishSpread,
                    q.FinisherEnding ? "a finisher that ended it properly" : q.SurpriseEnding ? "a pin out of nowhere" : "a finish that paid off",
                    q.NobodyPinnedEnding ? "an ending nobody could cheer" : "a flat finish"),
                P(q.Novelty, Balance.NoveltyMax, Balance.UsualNovelty[t], Balance.NoveltySpread, "plenty of variety", "too little variety"),
            };
            // Most unusual first, for good and for ill.
            parts.Sort((a, b) => b.Odd.CompareTo(a.Odd));
            var best = parts[0]; var next = parts[1]; var worst = parts[parts.Count - 1];
            bool praise = best.Odd >= Balance.WorthSaying, second = next.Odd >= Balance.WorthSaying, fault = worst.Odd <= -Balance.WorthSaying;
            // What was at stake can lift a match, but it is nothing the wrestlers did wrong when it is missing.
            if (q.Hype.Total / Balance.HypeMax >= 0.5)
            {
                second = praise; next = best; praise = true;
                best = new Part { Good = "a lot riding on it" };
            }

            if (praise && fault && q.DisplayStars > 2.0 && q.DisplayStars < 4.0) return Capital(best.Good) + " lifted it, but " + worst.Bad + " held it back.";
            if (praise && (!fault || q.DisplayStars >= 3.0)) return "What made it: " + best.Good + (second ? " and " + next.Good : "") + ".";
            if (fault) return "What held it back: " + worst.Bad + ".";
            if (q.DisplayStars >= 3.5) return "Good all round, with no one thing above the rest.";
            if (q.DisplayStars <= 2.0) return "It never caught, and no one thing was to blame.";
            return "A solid match, about what this level expects.";
        }

        static Part P(double value, double max, double usual, double spread, string good, string bad)
        {
            double share = max > 0 ? value / max : 0;
            return new Part { Share = share, Odd = (share - usual) / spread, Good = good, Bad = bad };
        }

        static string Capital(string s) => char.ToUpperInvariant(s[0]) + s.Substring(1);
    }
}
