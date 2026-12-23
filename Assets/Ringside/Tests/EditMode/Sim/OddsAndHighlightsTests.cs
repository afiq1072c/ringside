using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Ringside.Sim;

namespace Ringside.Tests
{
    public class MonteCarloOddsTests
    {
        static IEnumerable<MatchConfig> Configs()
        {
            yield return MatchConfig.Singles(WrestlerSnapshot.Uniform("A", 70), WrestlerSnapshot.Uniform("B", 50), 2, 11);
            yield return MatchConfig.Singles(WrestlerSnapshot.Uniform("A", 40), WrestlerSnapshot.Uniform("B", 90), 0, 12);
            yield return MatchConfig.Singles(WrestlerSnapshot.Uniform("A", 60, Archetype.HighFlyer), WrestlerSnapshot.Uniform("B", 60, Archetype.Powerhouse), 3, 13);
            yield return MatchConfig.Tag(WrestlerSnapshot.Uniform("A1", 65), WrestlerSnapshot.Uniform("A2", 55), WrestlerSnapshot.Uniform("B1", 60), WrestlerSnapshot.Uniform("B2", 60), 1, 14);
        }

        [Test]
        public void TwoHundredRuns_AgreeWithTwoThousandRunReference()
        {
            foreach (var cfg in Configs())
            {
                double quick = MonteCarloOdds.WinRateA(cfg, 200, seedBase: 1);
                double reference = MonteCarloOdds.WinRateA(cfg, 2000, seedBase: 50000); // disjoint seeds
                TestContext.WriteLine($"T{cfg.Tier} {(cfg.IsTag ? "tag" : "singles")}: 200-run {quick:P1} vs 2000-run {reference:P1}");
                // Sampling noise of a 200-run estimate is about +/-3.5 points (1 sigma) near 50%, so a flat 5-point
                // tolerance fails on plain luck about 1 time in 6 whenever the sim changes. Use a 3-sigma binomial bound.
                double p = reference;
                double sigma = System.Math.Sqrt(p * (1 - p) / 200.0 + p * (1 - p) / 2000.0);
                Assert.That(quick, Is.EqualTo(reference).Within(System.Math.Max(0.05, 3 * sigma)));
            }
        }

        [Test]
        public void Odds_AreDeterministic_AndLeaveTheConfigUntouched()
        {
            var cfg = Configs().First();
            int seed = cfg.Seed;
            double a = MonteCarloOdds.WinRateA(cfg);
            double b = MonteCarloOdds.WinRateA(cfg);
            Assert.That(b, Is.EqualTo(a));
            Assert.That(cfg.Seed, Is.EqualTo(seed));
            Assert.That(a, Is.GreaterThan(0.5), "the 70-stat wrestler is favored");
            var even = MatchConfig.Singles(WrestlerSnapshot.Uniform("A", 60), WrestlerSnapshot.Uniform("B", 60), 1, 3);
            Assert.That(MonteCarloOdds.WinRateA(even, 400), Is.InRange(0.4, 0.6));
        }
    }

    public class HighlightSelectorTests
    {
        static readonly HashSet<MatchEventType> Finishers = new HashSet<MatchEventType> { MatchEventType.Finisher, MatchEventType.Pin, MatchEventType.CountOut, MatchEventType.Disqualification, MatchEventType.Submission };

        [Test]
        public void RealMatches_FiveToEightHighlights_Chronological_OnePerTick_IncludingTheFinish()
        {
            int inRange = 0, n = 200;
            for (int i = 0; i < n; i++)
            {
                var cfg = MatchConfig.Singles(WrestlerSnapshot.Uniform("A", 50 + i % 30), WrestlerSnapshot.Uniform("B", 60), i % 4, 777 + i);
                var r = new MatchSimulator(cfg).RunToEnd();
                var hl = HighlightSelector.Select(r);
                if (hl.Count >= 5 && hl.Count <= 8) inRange++;
                Assert.That(hl.Count, Is.LessThanOrEqualTo(Balance.HighlightMax));
                Assert.That(hl, Is.Ordered);
                Assert.That(hl.Select(ix => r.Events[ix].Tick).Distinct().Count(), Is.EqualTo(hl.Count));
                Assert.That(hl.Any(ix => r.Events[ix].Tick == r.Ticks && Finishers.Contains(r.Events[ix].Type)), Is.True, "the finish is always in the reel");
                // Every finisher moment and every near-fall moment is in before any lower-priority moment.
                var ranked = HighlightSelector.Rank(r);
                var chosen = new HashSet<int>(hl);
                var cut = ranked.Where(c => !chosen.Contains(c.EventIndex)).ToList();
                if (cut.Count > 0)
                {
                    var worstChosen = ranked.Where(c => chosen.Contains(c.EventIndex)).Max(c => c.Category);
                    Assert.That(cut.Min(c => c.Category), Is.GreaterThanOrEqualTo(worstChosen));
                }
            }
            Assert.That(inRange, Is.GreaterThanOrEqualTo(n * 95 / 100));
        }

        [Test]
        public void Priority_FinishersThenNearFallsThenHotTagsThenSwingsThenOpening()
        {
            var b = new MatchLogBuilder();
            b.Exchange(0, 2, MoveCatalog.Punch, true, 2);                // t1 opening
            b.Exchange(0, 2, MoveCatalog.Slam, true, 15);                // t2 big swing
            b.Exchange(2, 0, MoveCatalog.Punch, true, 2).HotTag(3, 2);   // t3 hot tag
            b.NearFall(0, 3);                                            // t4 near-fall
            b.Exchange(0, 3, MoveCatalog.Punch, true, 2);                // t5 nothing
            b.Finish(0, 3);                                              // t6 finish
            var r = b.Result;
            int[] Ticks(int max) => HighlightSelector.Select(r, max).Select(ix => r.Events[ix].Tick).ToArray();
            Assert.That(Ticks(1), Is.EqualTo(new[] { 6 }));
            Assert.That(Ticks(2), Is.EqualTo(new[] { 4, 6 }));
            Assert.That(Ticks(3), Is.EqualTo(new[] { 3, 4, 6 }));
            Assert.That(Ticks(4), Is.EqualTo(new[] { 2, 3, 4, 6 }));
            Assert.That(Ticks(5), Is.EqualTo(new[] { 1, 2, 3, 4, 6 }));
            Assert.That(Ticks(8), Is.EqualTo(new[] { 1, 2, 3, 4, 6 }));
            // The finish highlight starts at the finisher (the first event of the moment).
            Assert.That(r.Events[HighlightSelector.Select(r, 1)[0]].Type, Is.EqualTo(MatchEventType.Finisher));
            // Swings point at the move that caused them.
            Assert.That(r.Events[HighlightSelector.Select(r, 4)[0]].Type, Is.EqualTo(MatchEventType.Move));
        }

        [Test]
        public void ManyNearFalls_FinisherKickoutsRankFirst_BiggestSwingsBeatSmallOnes()
        {
            var b = new MatchLogBuilder();
            for (int i = 0; i < 6; i++) { b.Trade(4, 0, 2, 2); b.NearFall(i % 2 == 0 ? 0 : 2, i % 2 == 0 ? 2 : 0, finisher: i == 3); }
            b.Exchange(0, 2, MoveCatalog.Slam, true, 9);
            b.Exchange(0, 2, MoveCatalog.Slam, true, 20);
            b.Finish(0, 2);
            var r = b.Result;
            var top2 = HighlightSelector.Select(r, 2).Select(ix => r.Events[ix]).ToList();
            // A kicked-out finisher is a finisher moment: it outranks every plain near-fall.
            Assert.That(top2.Any(e => r.Events.Any(x => x.Tick == e.Tick && x.Type == MatchEventType.NearFall && x.Value >= 1)), Is.True);
            var eight = HighlightSelector.Select(r, 8).Select(ix => r.Events[ix]).ToList();
            Assert.That(eight.Count(e => r.Events.Any(x => x.Tick == e.Tick && x.Type == MatchEventType.NearFall)), Is.EqualTo(6), "all six near-falls make the reel");
            var ranked = HighlightSelector.Rank(r).Where(c => c.Category == HighlightSelector.Category.Swing).ToList();
            Assert.That(ranked.Select(c => c.Weight), Is.Ordered.Descending);
        }

        [Test]
        public void EmptyLog_NoHighlights()
        {
            Assert.That(HighlightSelector.Select(new MatchResult()), Is.Empty);
        }
    }
}
