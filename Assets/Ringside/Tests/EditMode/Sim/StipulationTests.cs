using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Ringside.Quality;
using Ringside.Sim;

namespace Ringside.Tests
{
    /// <summary>Match stipulations: two out of three falls.</summary>
    public class StipulationTests
    {
        static MatchConfig Falls(int i, bool tag = false)
        {
            var a = WrestlerSnapshot.Uniform("A", 45 + (i * 37) % 46, (Archetype)(i % 4));
            var b = WrestlerSnapshot.Uniform("B", 45 + (i * 53) % 46, (Archetype)((i / 4) % 4));
            var c = tag
                ? MatchConfig.Tag(a, WrestlerSnapshot.Uniform("A2", 60), b, WrestlerSnapshot.Uniform("B2", 60), i % 4, 50000 + i)
                : MatchConfig.Singles(a, b, i % 4, 40000 + i);
            c.Stipulation = MatchStipulation.TwoOutOfThreeFalls;
            return c;
        }

        static List<MatchEvent> Scores(MatchResult r) => r.Events.Where(e =>
            e.Type == MatchEventType.Fall || e.Type == MatchEventType.Pin || e.Type == MatchEventType.Submission).ToList();

        [Test]
        public void EveryMatch_IsWonByTheFirstSideToTwoFalls()
        {
            int threeFallers = 0;
            const int n = 300;
            for (int i = 0; i < n; i++)
            {
                var r = new MatchSimulator(Falls(i, tag: i % 5 == 0)).RunToEnd();
                var scores = Scores(r);
                Assert.That(r.Falls[r.WinningTeam], Is.EqualTo(2), $"seed {i}");
                Assert.That(r.Falls[1 - r.WinningTeam], Is.InRange(0, 1), $"seed {i}");
                Assert.That(scores.Count, Is.EqualTo(r.Falls[0] + r.Falls[1]), $"seed {i}: one scoring event per fall");
                Assert.That(scores.Take(scores.Count - 1).All(e => e.Type == MatchEventType.Fall), $"seed {i}: only the last ends the match");
                Assert.That(scores.Last().Type, Is.Not.EqualTo(MatchEventType.Fall), $"seed {i}");
                Assert.That(r.Events.Count(e => e.Type == MatchEventType.MatchEnd), Is.EqualTo(1), $"seed {i}");
                Assert.That(r.Events.Count(e => e.Type == MatchEventType.FallStart), Is.EqualTo(scores.Count - 1), $"seed {i}");
                if (scores.Count == 3) threeFallers++;
            }
            TestContext.WriteLine($"went to a third fall: {threeFallers}/{n}");
            Assert.That(threeFallers, Is.InRange(n / 4, n * 3 / 4), "a third fall should be common but not certain");
        }

        [Test]
        public void EachFall_TakesRealTime_AndTheWholeMatchIsLonger()
        {
            var shortest = int.MaxValue;
            double ticks = 0, plain = 0;
            const int n = 200;
            for (int i = 0; i < n; i++)
            {
                var cfg = Falls(i);
                var r = new MatchSimulator(cfg).RunToEnd();
                int last = 0;
                foreach (var e in Scores(r)) { shortest = System.Math.Min(shortest, e.Tick - last); last = e.Tick; }
                ticks += r.Ticks;
                var one = cfg.WithSeed(cfg.Seed);
                one.Stipulation = MatchStipulation.Standard;
                plain += new MatchSimulator(one).RunToEnd().Ticks;
            }
            TestContext.WriteLine($"shortest fall {shortest} ticks; match {ticks / n:0} vs one-fall {plain / n:0}");
            Assert.That(shortest, Is.GreaterThanOrEqualTo(40), "no fall should be over in seconds");
            Assert.That(ticks / plain, Is.InRange(1.25, 1.9));
        }

        [Test]
        public void SameSeed_SameMatch()
        {
            var a = new MatchSimulator(Falls(7)).RunToEnd();
            var b = new MatchSimulator(Falls(7)).RunToEnd();
            Assert.That(string.Join("\n", b.Events), Is.EqualTo(string.Join("\n", a.Events)));
        }

        [Test]
        public void StreakGuarantee_HoldsAcrossFalls()
        {
            for (int i = 0; i < 200; i++)
                Assert.That(new MatchSimulator(Falls(i)).RunToEnd().MaxConsecutiveTicksBySide, Is.LessThanOrEqualTo(Balance.MaxConsecutiveTicks), $"seed {i}");
        }

        [Test]
        public void SellingDebt_ScorerAgreesWithTheSim_AndTheMatchScores()
        {
            for (int i = 0; i < 60; i++)
            {
                var cfg = Falls(i);
                var r = new MatchSimulator(cfg).RunToEnd();
                Assert.That(MatchQualityScorer.RecomputeSellingDebt(cfg, r.Events), Is.EqualTo(r.FinalSellingDebt).Within(1e-9), $"seed {i}");
                Assert.That(MatchQualityScorer.Score(cfg, r, 60).Stars, Is.InRange(Balance.QualityMin, Balance.QualityMax));
            }
        }

        [Test]
        public void Highlights_Pacing_AndCommentary_KnowAboutFalls()
        {
            var cfg = Falls(11);
            var r = new MatchSimulator(cfg).RunToEnd();
            var fall = r.Events.First(e => e.Type == MatchEventType.Fall);
            Assert.That(HighlightSelector.Select(r).Select(i => r.Events[i].Tick), Does.Contain(fall.Tick));
            var (_, watch) = MatchPacing.EstimateMatchSeconds(r);
            var one = cfg.WithSeed(cfg.Seed);
            one.Stipulation = MatchStipulation.Standard;
            Assert.That(watch, Is.GreaterThan(MatchPacing.EstimateMatchSeconds(new MatchSimulator(one).RunToEnd()).after));
        }

        [Test]
        public void StandardMatch_HasNoFallEvents_AndEndsOneNil()
        {
            var cfg = Falls(3);
            cfg.Stipulation = MatchStipulation.Standard;
            var r = new MatchSimulator(cfg).RunToEnd();
            Assert.That(r.Events.Any(e => e.Type == MatchEventType.Fall || e.Type == MatchEventType.FallStart), Is.False);
            Assert.That(r.Falls[r.WinningTeam], Is.EqualTo(1));
            Assert.That(r.Falls[1 - r.WinningTeam], Is.EqualTo(0));
        }
    }
}
