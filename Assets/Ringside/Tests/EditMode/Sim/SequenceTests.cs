using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Ringside.Sim;

namespace Ringside.Tests
{
    /// <summary>Sequential wrestling (docs/sequential_wrestling_research.md): the position graph, named counters, recipes.</summary>
    public class SequenceTests
    {
        static MatchConfig Singles(int i, int? tier = null)
        {
            var a = WrestlerSnapshot.Uniform("A" + i, 45 + (i * 13) % 50, (Archetype)(i % 4));
            var b = WrestlerSnapshot.Uniform("B" + i, 45 + (i * 29) % 50, (Archetype)((i / 4) % 4));
            return MatchConfig.Singles(a, b, tier ?? i % 4, 770000 + i);
        }

        static IEnumerable<MatchResult> Matches(int n)
        {
            for (int i = 0; i < n; i++) yield return new MatchSimulator(Singles(i)).RunToEnd();
        }

        [Test]
        public void Catalog_EveryRecipeStepIsALegalLinkOrCounter()
        {
            foreach (var r in SequenceCatalog.Recipes)
            {
                var pos = r.Start;
                foreach (var st in r.Steps)
                {
                    var link = SequenceCatalog.Link(st.Move, pos);
                    Assert.That(link, Is.Not.Null, $"recipe {r.Id}: {st.Move.Name} is not legal from {pos}");
                    pos = link.Leaves;
                    if (st.Counter != null)
                    {
                        var c = SequenceCatalog.Counter(st.Move, st.Counter);
                        Assert.That(c, Is.Not.Null, $"recipe {r.Id}: {st.Counter.Name} does not counter {st.Move.Name}");
                        pos = c.Leaves;
                        if (st.Counter2 != null)
                        {
                            var c2 = SequenceCatalog.Counter(st.Counter, st.Counter2);
                            Assert.That(c2, Is.Not.Null, $"recipe {r.Id}: {st.Counter2.Name} does not counter {st.Counter.Name}");
                            pos = c2.Leaves;
                        }
                    }
                    if (pos == RingPosition.Neutral && r.Chain) pos = RingPosition.Tied;
                }
            }
        }

        [Test]
        public void Catalog_EveryLinkAndCounterMoveHasAnAnimation()
        {
            var lib = Ringside.Animation.AnimationDatabase.Default().Moves;
            foreach (var l in SequenceCatalog.Links) Assert.That(lib.HasMove(l.Move.Name), Is.True, l.Move.Name);
            foreach (var c in SequenceCatalog.Counters) Assert.That(lib.HasMove(c.Counter.Name), Is.True, c.Counter.Name);
        }

        [Test]
        public void Graph_EveryLinkPlayedIsLegalFromItsPosition()
        {
            foreach (var r in Matches(300))
            {
                foreach (var e in r.Events.Where(e => e.Type == MatchEventType.Move && e.Exchange > 0 && e.Depth == 0 && e.From != RingPosition.Neutral))
                {
                    var mv = MoveCatalog.ByName(e.MoveName);
                    Assert.That(mv, Is.Not.Null, e.ToString());
                    if (mv == MoveCatalog.CleanBreak || mv == MoveCatalog.Standoff) continue; // the chain's end, from wherever it got to
                    Assert.That(SequenceCatalog.Link(mv, e.From), Is.Not.Null, $"{e.MoveName} played from {e.From}: {e}");
                }
                foreach (var e in r.Events.Where(e => e.Type == MatchEventType.Move && e.Depth > 0))
                {
                    var mv = MoveCatalog.ByName(e.MoveName);
                    Assert.That(mv, Is.Not.Null, e.ToString());
                    if (e.CounterOf == MoveCatalog.FinisherMoveId || e.Detail == "quick strike") continue;
                    Assert.That(SequenceCatalog.Counter(MoveCatalog.ByName(e.CounterOf), mv), Is.Not.Null, $"{e.MoveName} does not counter {e.CounterOf}");
                }
            }
        }

        [Test]
        public void Counters_DepthCappedByBeat_OneInterActionPerTick()
        {
            int deep = 0;
            foreach (var r in Matches(300))
            {
                var fire = r.Events.FirstOrDefault(e => e.Type == MatchEventType.FireUp);
                int fireIdx = fire?.Index ?? int.MaxValue;
                foreach (var e in r.Events.Where(e => e.Type == MatchEventType.Move && e.Depth > 0))
                {
                    Assert.That(e.Depth, Is.LessThanOrEqualTo(Balance.SeqCounterDepthCap.Max()));
                    if (e.Index < fireIdx) Assert.That(e.Depth, Is.LessThanOrEqualTo(1), "counters of counters only in the near-fall stretch: " + e);
                    if (e.Depth >= 2) deep++;
                }
                foreach (var g in r.Events.Where(e => !(r.ForcedFinish && e.Tick == r.Ticks)).GroupBy(e => e.Tick)) // the ceiling's forced finish adds its own
                    Assert.That(g.Count(e => e.Type == MatchEventType.Interaction), Is.LessThanOrEqualTo(1), "one Interaction per tick (t" + g.Key + ")");
            }
            Assert.That(deep, Is.GreaterThan(0), "counter chains happen late");
        }

        [Test]
        public void Recipes_FrequencyInRange_MirrorEndsInStandoff_Recipe1Plays()
        {
            int n = 0, started = 0, exchanges = 0, recipe1 = 0;
            foreach (var r in Matches(400))
            {
                n++; started += r.RecipesStarted; exchanges += r.Exchanges;
                Assert.That(r.RecipesCompleted, Is.LessThanOrEqualTo(r.RecipesStarted));
                // Recipe 1: headlock, whip, lariat countered by the drop toe hold, dropkick.
                if (r.Events.Any(e => e.Recipe == 1 && e.MoveName == "Drop Toe Hold" && e.Depth == 1)) recipe1++;
                foreach (var g in r.Events.Where(e => e.Mirror && e.Exchange > 0).GroupBy(e => e.Exchange))
                {
                    var exEvents = r.Events.Where(e => e.Exchange == g.Key && e.Type == MatchEventType.Move).ToList();
                    var lastMove = exEvents.Last();
                    if (exEvents.Any(e => e.MoveName == MoveCatalog.LockUp.Name) && !exEvents.Any(e => e.MoveName == MoveCatalog.CleanBreak.Name))
                        Assert.That(lastMove.MoveName, Is.EqualTo(MoveCatalog.Standoff.Name), "a chain mirror sequence ends in a standoff");
                }
            }
            double perExchange = started / (double)exchanges;
            Assert.That(perExchange, Is.InRange(0.04, 0.30), "recipes are a seasoning, not the meal");
            Assert.That(started / (double)n, Is.InRange(3.0, 20.0));
            Assert.That(recipe1, Is.GreaterThan(10), "the headlock / whip / lariat / drop toe hold / dropkick sequence plays");
        }

        [Test]
        public void Finishers_AreBlockedBeforeTheyLand_QuickStrikesPerWrestlerCapped()
        {
            int blocks = 0, n = 0;
            foreach (var r in Matches(300))
            {
                n++; blocks += r.FinisherBlocks;
                Assert.That(r.FinisherBlocks, Is.GreaterThanOrEqualTo(r.FinisherTeases));
                for (int s = 0; s < 4; s += 2)
                {
                    int q = r.Events.Count(e => e.Type == MatchEventType.Move && e.Actor == s && e.Detail == "quick strike");
                    Assert.That(q, Is.LessThanOrEqualTo(Balance.SeqQuickStrikesMin + Balance.SeqQuickStrikesSpan - 1));
                }
                var block = r.Events.FirstOrDefault(e => e.Type == MatchEventType.Move && e.CounterOf == MoveCatalog.FinisherMoveId);
                var firstFinisher = r.Events.FirstOrDefault(e => e.Type == MatchEventType.Move && e.MoveName == MoveCatalog.FinisherMoveId);
                if (firstFinisher != null && !firstFinisher.Hit) Assert.That(block, Is.Not.Null, "a blocked finisher is answered by a named move");
            }
            Assert.That(blocks / (double)n, Is.InRange(0.6, 2.0), "about a third of the first finishers land; the rest are blocked once or twice");
        }

        [Test]
        public void Sequences_AreDeterministic()
        {
            for (int i = 0; i < 20; i++)
            {
                var a = new MatchSimulator(Singles(i)).RunToEnd();
                var b = new MatchSimulator(Singles(i)).RunToEnd();
                Assert.That(a.Events.Select(e => $"{e} {e.Exchange} {e.From} {e.To} {e.Depth} {e.CounterOf} {e.Recipe}"),
                            Is.EqualTo(b.Events.Select(e => $"{e} {e.Exchange} {e.From} {e.To} {e.Depth} {e.CounterOf} {e.Recipe}")));
            }
        }
    }
}
