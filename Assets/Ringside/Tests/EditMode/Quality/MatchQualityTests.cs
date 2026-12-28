using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Ringside.Quality;
using Ringside.Sim;

namespace Ringside.Tests
{
    /// <summary>The 5-Star Formula: sanity scenarios from the spec (hand-made logs) + a distribution check over real sims.</summary>
    public class MatchQualityTests
    {
        static MatchConfig Cfg(int tier, Stakes stakes = Stakes.Standard, int rivalry = 0, bool history = false, bool moment = false)
        {
            var c = MatchConfig.Singles(WrestlerSnapshot.Uniform("Hero", 70), WrestlerSnapshot.Uniform("Rival", 70), tier, 1, stakes);
            c.RivalryMeter = rivalry; c.HasHistory = history; c.CareerMomentFlag = moment;
            return c;
        }

        // ------------------------------------------------------------------ scenario logs

        /// <summary>Squash: one side runs through the other with big moves, no near-falls, no build.</summary>
        static MatchResult SquashLog(double crowd)
        {
            var b = new MatchLogBuilder { Crowd = crowd };
            b.Trade(10, 0, 2, 1, restEvery: 2).Phase(Phase.Control);
            for (int i = 0; i < 30; i++) b.Exchange(0, 2, i % 2 == 0 ? MoveCatalog.Slam : MoveCatalog.Clothesline, true, 4);
            b.Phase(Phase.FinishWindow);
            b.Exchange(0, 2, MoveCatalog.Slam, true, 4);
            return b.Finish(0, 2).Result;
        }

        /// <summary>A decent, ordinary match: slow start, back-and-forth middle, a couple of near-falls, a reversal, a finisher.</summary>
        static MatchResult DecentLog(double crowd)
        {
            var b = new MatchLogBuilder { Crowd = crowd };
            b.Trade(25, 0, 2, 1, restEvery: 2).Phase(Phase.Control);
            b.Trade(30, 0, 2, 3, restEvery: 2, big: MoveCatalog.Clothesline);
            b.Exchange(2, 0, MoveCatalog.Kick, false, 3);
            b.Trade(20, 0, 2, 3, restEvery: 2, big: MoveCatalog.Clothesline);
            b.Exchange(0, 2, MoveCatalog.Slam, true, 5).Signature(0, 2);
            b.NearFall(0, 2);
            b.Trade(30, 0, 2, 3, restEvery: 2, big: MoveCatalog.Clothesline);
            b.Exchange(0, 2, MoveCatalog.Dropkick, false, 6, reversal: true);
            b.NearFall(2, 0);
            b.Trade(10, 0, 2, 3, restEvery: 2, big: MoveCatalog.Clothesline);
            b.SetMomentum(0, 60).Phase(Phase.FinishWindow);
            b.Trade(24, 0, 2, 4, restEvery: 2, big: MoveCatalog.Slam);
            b.Crowd = crowd + 25;
            b.NearFall(2, 0);
            b.Crowd = crowd + 10;
            for (int i = 0; i < 4; i++) b.Exchange(0, 2, MoveCatalog.Slam, true, 5);
            return b.Finish(0, 2).Result;
        }

        /// <summary>A great match: slow build, rising volatility, 3 near-falls incl. a kicked-out finisher, a comeback, a callback finisher.</summary>
        static MatchResult GreatLog(double crowd)
        {
            var b = new MatchLogBuilder { Crowd = crowd * 0.8 };
            b.Trade(25, 0, 2, 1, restEvery: 2).Phase(Phase.Control);
            b.Crowd = crowd * 0.9;
            b.Trade(24, 0, 2, 3, restEvery: 2, big: MoveCatalog.Clothesline);
            b.Exchange(0, 2, MoveCatalog.Clothesline, false, 5);
            b.Exchange(2, 0, MoveCatalog.Slam, false, 6, reversal: true);
            b.Exchange(0, 2, MoveCatalog.Slam, true, 5).Signature(0, 2);
            b.NearFall(0, 2);
            b.Trade(24, 0, 2, 3, restEvery: 2, big: MoveCatalog.Clothesline);
            b.NearFall(0, 2, finisher: true);
            b.Trade(30, 0, 2, 3, restEvery: 2, big: MoveCatalog.Clothesline);
            b.Phase(Phase.FinishWindow);
            b.Crowd = crowd;
            b.Trade(20, 0, 2, 7, restEvery: 2, big: MoveCatalog.Slam);
            // The rival takes over late: the hero is in trouble for the last stretch...
            b.SetMomentum(2, 75);
            for (int i = 0; i < 5; i++) b.Exchange(2, 0, i % 2 == 0 ? MoveCatalog.Grapple : MoveCatalog.Dropkick, true, 7);
            b.NearFall(2, 0);
            b.Exchange(2, 0, MoveCatalog.Grapple, true, 7);
            // ...then reverses, comes back and hits the finisher he was kicked out of earlier.
            b.Exchange(2, 0, MoveCatalog.Slam, false, 8, reversal: true).Comeback(0, 2).Trait(0, Trait.ComebackKid, true);
            b.Exchange(0, 2, MoveCatalog.Grapple, true, 8);
            return b.Finish(0, 2, callback: true).Result;
        }

        // ------------------------------------------------------------------ the four sanity tests

        [Test]
        public void Sanity1_SquashInEmptyBackyard_IsAboutOneStar()
        {
            var q = MatchQualityScorer.Score(Cfg(0), SquashLog(crowd: 8), avgPopularity: 10);
            TestContext.WriteLine($"{q.DisplayStars} raw {q.Stars:0.00} hype {q.Hype.Total:0.00} perf {q.Performance:0.00} | {q.Notes}");
            Assert.That(q.DisplayStars, Is.EqualTo(1.0));
            Assert.That(q.Notes, Does.Contain("squash"));
        }

        [Test]
        public void Sanity2_StrangersMidSizeDecentMatch_IsAboutTwoAndAHalf()
        {
            var q = MatchQualityScorer.Score(Cfg(2), DecentLog(crowd: 50), avgPopularity: 50);
            TestContext.WriteLine($"{q.DisplayStars} raw {q.Stars:0.00} hype {q.Hype.Total:0.00} perf {q.Performance:0.00} | {q.Notes}");
            Assert.That(q.Stars, Is.InRange(2.0, 3.0));
            Assert.That(q.Hype.Rivalry, Is.EqualTo(0));
            Assert.That(q.Novelty, Is.LessThan(Balance.NoveltyMax)); // strangers: no chemistry bonus
        }

        [Test]
        public void Sanity3_HotRivalryTitleBigPromotionCallbackFinisher_IsAboutFiveStars()
        {
            var cfg = Cfg(3, Stakes.Title, rivalry: 100, history: true, moment: true);
            var q = MatchQualityScorer.Score(cfg, GreatLog(crowd: 92), avgPopularity: 90);
            TestContext.WriteLine($"{q.DisplayStars} raw {q.Stars:0.00} hype {q.Hype.Total:0.00} perf {q.Performance:0.00} | {q.Notes}");
            Assert.That(q.DisplayStars, Is.GreaterThanOrEqualTo(4.5));
            Assert.That(q.Notes, Does.Contain("callback finisher"));
            Assert.That(q.Notes, Does.Contain("trait callback"));
            Assert.That(q.FinishPayoff, Is.EqualTo(Balance.FinishPayoffMax).Within(1e-9));
        }

        [Test]
        public void Sanity4_SameButSuddenSquashFinish_LosesAtLeastHalfAStar()
        {
            var cfg = Cfg(3, Stakes.Title, rivalry: 100, history: true, moment: true);
            var great = MatchQualityScorer.Score(cfg, GreatLog(crowd: 92), 90);
            var squash = MatchQualityScorer.Score(cfg, SquashLog(crowd: 92), 90);
            TestContext.WriteLine($"great {great.Stars:0.00} squash {squash.Stars:0.00} ({squash.DisplayStars}) | {squash.Notes}");
            Assert.That(great.Stars - squash.Stars, Is.GreaterThanOrEqualTo(0.5));
            Assert.That(great.DisplayStars - squash.DisplayStars, Is.GreaterThanOrEqualTo(0.5));
            Assert.That(squash.Hype.Total, Is.EqualTo(great.Hype.Total)); // same hype: the drop is all in-match
        }

        [Test]
        public void AnOrdinaryMatchWithAStory_BeatsItsBilling_ButABigOneGainsNothing()
        {
            var small = DecentLog(crowd: 50); var plain = MatchQualityScorer.Score(Cfg(1), small, 40);
            small.Story = MatchStory.War;
            var told = MatchQualityScorer.Score(Cfg(1), small, 40);
            Assert.That(told.Stars - plain.Stars, Is.GreaterThan(0.2));
            Assert.That(told.Beyond, Is.LessThanOrEqualTo(Balance.BeyondMax));

            var big = GreatLog(crowd: 92); big.Story = MatchStory.War;
            Assert.That(MatchQualityScorer.Score(Cfg(3, Stakes.Title, rivalry: 100, history: true, moment: true), big, 90).Beyond, Is.EqualTo(0));
        }

        [Test]
        public void StealingTheShow_NeedsAGoodMatch_AndIsNotSaidAgainTooSoon()
        {
            var r = new QualityReport { Beyond = Balance.BeyondMax, Stars = Balance.StoleTheShowStars };
            Assert.That(r.StoleTheShow, Is.True);
            Assert.That(new QualityReport { Beyond = Balance.BeyondMax, Stars = 2.5 }.StoleTheShow, Is.False);
            r.Quiet = true;
            Assert.That(r.StoleTheShow, Is.False);
            var cfg = Cfg(1); cfg.StoleOneLately = true;
            Assert.That(MatchQualityScorer.Score(cfg, DecentLog(crowd: 50), 40).Quiet, Is.True);
        }

        // ------------------------------------------------------------------ formula pieces

        [Test]
        public void Hype_FollowsTheFormulaExactly()
        {
            var cfg = Cfg(2, Stakes.TournamentLate, rivalry: 50, moment: true);
            var h = MatchQualityScorer.ComputeHype(cfg, 60);
            Assert.That(h.Rivalry, Is.EqualTo(0.7 * 0.5).Within(1e-9));
            Assert.That(h.Stakes, Is.EqualTo(0.4).Within(1e-9));
            Assert.That(h.Crowd, Is.EqualTo(0.5 * (Balance.BaseCrowd[2] / 100.0) * 0.6).Within(1e-9));
            Assert.That(h.CareerMoment, Is.EqualTo(0.4).Within(1e-9));
            Assert.That(h.Total, Is.EqualTo(h.Rivalry + h.Stakes + h.Crowd + h.CareerMoment).Within(1e-9));

            var max = MatchQualityScorer.ComputeHype(Cfg(3, Stakes.Grudge, 100, true, true), 100);
            Assert.That(max.Total, Is.LessThanOrEqualTo(Balance.HypeMax));
            Assert.That(MatchQualityScorer.ComputeHype(Cfg(0), 0).Total, Is.EqualTo(0));
        }

        [Test]
        public void NearFallScore_DiminishesAfterThree_AndPenalizesSpam()
        {
            double prev = 0;
            for (int n = 1; n <= 3; n++) { double s = MatchQualityScorer.NearFallScore(n); Assert.That(s - prev, Is.EqualTo(Balance.NearFallValue).Within(1e-9)); prev = s; }
            double fourth = MatchQualityScorer.NearFallScore(4) - MatchQualityScorer.NearFallScore(3);
            Assert.That(fourth, Is.GreaterThan(0).And.LessThan(Balance.NearFallValue));
            Assert.That(MatchQualityScorer.NearFallScore(6), Is.LessThan(MatchQualityScorer.NearFallScore(4)));
        }

        [Test]
        public void RoundToHalf_RoundsToNearestHalf()
        {
            Assert.That(MatchQualityScorer.RoundToHalf(2.74), Is.EqualTo(2.5));
            Assert.That(MatchQualityScorer.RoundToHalf(2.75), Is.EqualTo(3.0));
            Assert.That(MatchQualityScorer.RoundToHalf(4.76), Is.EqualTo(5.0));
        }

        [Test]
        public void EveryReportFieldIsFilled_AndWithinItsRange()
        {
            var cfg = Cfg(2, Stakes.Title, 40, true);
            var r = new MatchSimulator(cfg).RunToEnd();
            var q = MatchQualityScorer.Score(cfg, r, 55);
            Assert.That(q.InternalLogic, Is.InRange(0, Balance.InternalLogicMax));
            Assert.That(q.Shape, Is.InRange(0, Balance.ShapeMax));
            Assert.That(q.CrowdInvestment, Is.InRange(0, Balance.CrowdInvestmentMax));
            Assert.That(q.FinishPayoff, Is.InRange(0, Balance.FinishPayoffMax));
            Assert.That(q.Novelty, Is.InRange(0, Balance.NoveltyMax));
            Assert.That(q.Performance, Is.EqualTo(Math.Min(Balance.PerformanceMax, q.InternalLogic + q.Shape + q.CrowdInvestment + q.FinishPayoff + q.Novelty)).Within(1e-9));
            Assert.That(q.Stars, Is.EqualTo(Math.Max(1, Math.Min(5, q.Hype.Total + q.Performance + q.Beyond + MatchQualityScorer.CharismaStars(cfg)))).Within(1e-9));
            Assert.That(q.DisplayStars, Is.EqualTo(MatchQualityScorer.RoundToHalf(q.Stars)));
            Assert.That(q.Notes, Is.Not.Empty);
        }

        [Test]
        public void TraitIgnored_GlassCannonInALongMatchWithNoPayoff_Costs()
        {
            var cfg = Cfg(2);
            var b = new MatchLogBuilder { Crowd = 40 };
            b.Trade(Balance.GlassCannonExpectedPayoffTicks + 5, 0, 2, 3, restEvery: 3);
            b.NearFall(0, 2);
            var log = b.Finish(0, 2).Result;
            double plain = MatchQualityScorer.Score(cfg, log, 50).InternalLogic;
            cfg.TeamB[0].Traits.Add(Trait.GlassCannon);
            var q = MatchQualityScorer.Score(cfg, log, 50);
            Assert.That(q.Notes, Does.Contain("trait ignored"));
            Assert.That(q.InternalLogic, Is.LessThan(plain).Or.EqualTo(0));
        }

        [Test]
        public void SellingDebt_RecomputedFromTheLog_MatchesTheSim()
        {
            for (int i = 0; i < 150; i++)
            {
                var a = WrestlerSnapshot.Uniform("A", 50 + i % 40, (Archetype)(i % 4));
                if (i % 3 == 0) a.Traits.Add(Trait.Veteran);
                var cfg = i % 5 == 0
                    ? MatchConfig.Tag(a, WrestlerSnapshot.Uniform("A2", 60), WrestlerSnapshot.Uniform("B1", 60), WrestlerSnapshot.Uniform("B2", 55), 2, 300 + i)
                    : MatchConfig.Singles(a, WrestlerSnapshot.Uniform("B", 60, (Archetype)((i + 1) % 4)), i % 4, 300 + i);
                var r = new MatchSimulator(cfg).RunToEnd();
                Assert.That(MatchQualityScorer.RecomputeSellingDebt(cfg, r.Events), Is.EqualTo(r.FinalSellingDebt).Within(1e-6), "seed " + cfg.Seed);
            }
        }

        // ------------------------------------------------------------------ distribution over real sims

        [Test]
        public void SellingCounts_InRealMatches_AndABigTitleMatchCanReachFourAndAHalf()
        {
            var logic = new List<double>(); var stars = new List<double>();
            for (int i = 0; i < 300; i++)
            {
                var cfg = Cfg(3, Stakes.Title, rivalry: 100, history: true, moment: true); cfg.Seed = 81000 + i;
                var q = MatchQualityScorer.Score(cfg, new MatchSimulator(cfg).RunToEnd(), 90);
                logic.Add(q.InternalLogic); stars.Add(q.DisplayStars);
            }
            TestContext.WriteLine($"logic {logic.Average():0.00}, scoring nothing {logic.Count(x => x <= 0)}/300, 4.5 and up {stars.Count(s => s >= 4.5)}");
            Assert.That(logic.Average(), Is.GreaterThan(0.08), "the selling part of the rating is not dead weight");
            Assert.That(stars.Count(s => s >= 4.5), Is.InRange(6, 120), "the best nights stand out");
        }

        [Test]
        public void Distribution_OverRealSims_FiveStarsIsRare_MedianSensible()
        {
            var rng = new Random(2024);
            var stars = new List<double>();
            for (int i = 0; i < 1000; i++)
            {
                int tier = rng.Next(4);
                var a = WrestlerSnapshot.Uniform("A", 40 + rng.Next(50), (Archetype)rng.Next(4));
                var b = WrestlerSnapshot.Uniform("B", 40 + rng.Next(50), (Archetype)rng.Next(4));
                var cfg = MatchConfig.Singles(a, b, tier, 70000 + i, (Stakes)rng.Next(5));
                cfg.RivalryMeter = rng.NextDouble() < 0.3 ? rng.Next(101) : 0;
                cfg.HasHistory = cfg.RivalryMeter > 0;
                cfg.CareerMomentFlag = rng.NextDouble() < 0.15;
                bool hot = i % 10 == 0; // a slice of max-hype main events: even those rarely hit 5
                if (hot) { cfg.Tier = 3; cfg.Stakes = Stakes.Title; cfg.RivalryMeter = 100; cfg.HasHistory = true; cfg.CareerMomentFlag = true; a.Traits.Add(Trait.ComebackKid); }
                var r = new MatchSimulator(cfg).RunToEnd();
                stars.Add(MatchQualityScorer.Score(cfg, r, hot ? 90 : 20 + rng.Next(70)).DisplayStars);
            }
            stars.Sort();
            double fiveRate = stars.Count(s => s >= 5.0) / (double)stars.Count;
            double median = stars[stars.Count / 2];
            TestContext.WriteLine($"median {median} 5-star {fiveRate:P1} min {stars[0]} max {stars[stars.Count - 1]}");
            Assert.That(fiveRate, Is.LessThan(0.03));
            Assert.That(median, Is.InRange(1.5, 3.5));
            Assert.That(stars.Distinct().Count(), Is.GreaterThanOrEqualTo(4), "quality should actually vary");
        }
    }
}
