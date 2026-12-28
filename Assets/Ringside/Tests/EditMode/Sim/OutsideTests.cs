using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Ringside.Sim;
using Ringside.Sim.Commentary;

namespace Ringside.Tests
{
    /// <summary>Fire Pro-style outside-the-ring action: roll-outs, dives, floor brawls, the ref's count (always beaten in a normal match), returns.</summary>
    public class OutsideTests
    {
        static MatchConfig Cfg(int i)
        {
            var a = WrestlerSnapshot.Uniform("A", 40 + (i * 37) % 51, (Archetype)(i % 4));
            var b = WrestlerSnapshot.Uniform("B", 40 + (i * 53) % 51, (Archetype)((i / 4) % 4));
            var c = MatchConfig.Singles(a, b, i % 4, 70000 + i);
            if (i % 10 == 0) c.Stakes = Stakes.Grudge;
            c.CleanFinish = true; // the normal count; a man counted out is in IrregularFinishTests
            return c;
        }

        static MatchConfig TagCfg(int i)
        {
            var c = MatchConfig.Tag(WrestlerSnapshot.Uniform("A1", 60, Archetype.Powerhouse), WrestlerSnapshot.Uniform("A2", 60, Archetype.HighFlyer),
                                    WrestlerSnapshot.Uniform("B1", 60, Archetype.Showman), WrestlerSnapshot.Uniform("B2", 55 + i % 20), i % 4, 80000 + i);
            return c;
        }

        static IEnumerable<MatchConfig> Configs(int n)
        {
            for (int i = 0; i < n; i++) yield return i % 5 == 4 ? TagCfg(i) : Cfg(i);
        }

        static string FullLog(MatchResult r)
        {
            var sb = new StringBuilder();
            foreach (var e in r.Events) sb.Append(e).Append(' ').Append(e.ActorLocation).Append('/').Append(e.TargetLocation).Append(" c").Append(e.RefCount).AppendLine();
            return sb.ToString();
        }

        /// <summary>First seeds (from 0) whose match has at least one outside sequence.</summary>
        static List<MatchConfig> WithOutside(int want, Func<MatchResult, bool> extra = null)
        {
            var list = new List<MatchConfig>();
            for (int i = 0; i < 2000 && list.Count < want; i++)
            {
                var cfg = Cfg(i);
                var r = new MatchSimulator(cfg).RunToEnd();
                if (r.OutsideSequences > 0 && (extra == null || extra(r))) list.Add(cfg);
            }
            return list;
        }

        [Test]
        public void Determinism_WithOutsideSpots_IdenticalLogIncludingLocationsAndCount()
        {
            var cfgs = WithOutside(10);
            Assert.That(cfgs.Count, Is.EqualTo(10));
            foreach (var cfg in cfgs)
            {
                var r1 = new MatchSimulator(cfg).RunToEnd();
                var r2 = new MatchSimulator(cfg.WithSeed(cfg.Seed)).RunToEnd();
                Assert.That(r1.Events.Any(e => MatchEventTypes.IsOutsideSpot(e.Type)), Is.True);
                Assert.That(FullLog(r2), Is.EqualTo(FullLog(r1)), $"seed {cfg.Seed}");
                Assert.That(r2.OutsideSequences, Is.EqualTo(r1.OutsideSequences));
            }
        }

        [Test]
        public void PinsSubmissionsFinishersAndNearFalls_OnlyEverHappenInTheRing()
        {
            int matchesWithOutside = 0;
            foreach (var cfg in Configs(500))
            {
                var sim = new MatchSimulator(cfg);
                var inRingOnly = new HashSet<MatchEventType>
                {
                    MatchEventType.Pin, MatchEventType.Submission, MatchEventType.Finisher, MatchEventType.NearFall,
                    MatchEventType.Kickout, MatchEventType.Tag, MatchEventType.HotTag, MatchEventType.Interaction,
                };
                sim.OnEvent += e =>
                {
                    if (!inRingOnly.Contains(e.Type)) return;
                    Assert.That(sim.OutsideActive, Is.False, $"seed {cfg.Seed}: {e} while outside");
                    Assert.That(sim.RefCount, Is.EqualTo(0), e.ToString());
                    if (e.Type == MatchEventType.Tag || e.Type == MatchEventType.HotTag) return; // the outgoing partner heads to the apron
                    Assert.That(e.ActorLocation, Is.EqualTo(RingLocation.InRing), $"seed {cfg.Seed}: {e}");
                    Assert.That(e.TargetLocation, Is.EqualTo(RingLocation.InRing), $"seed {cfg.Seed}: {e}");
                };
                var r = sim.RunToEnd();
                if (r.OutsideSequences > 0) matchesWithOutside++;
                var end = r.Events.Last(e => e.Type == MatchEventType.Pin || e.Type == MatchEventType.Submission);
                Assert.That(sim.Location(end.Actor), Is.EqualTo(RingLocation.InRing));
                Assert.That(sim.Location(end.Target), Is.EqualTo(RingLocation.InRing));
            }
            Assert.That(matchesWithOutside, Is.GreaterThan(100), "the check above must actually cover outside matches");
        }

        [Test]
        public void RefCount_NeverExceedsTheMax_AndWrestlersAlwaysReturn()
        {
            int sequences = 0, lateReturns = 0, returns = 0;
            foreach (var cfg in Configs(600))
            {
                var r = new MatchSimulator(cfg).RunToEnd();
                Assert.That(r.MaxRefCount, Is.LessThanOrEqualTo(Balance.OutsideCountMax));
                Assert.That(Balance.OutsideCountMax, Is.LessThan(Balance.CountOutLimit), "a normal match never gets as far as a count-out");
                Assert.That(r.WinnerSlot, Is.Not.EqualTo(r.LoserSlot));

                int expected = 0, backIn = 0; bool outside = false; int rollTick = -1;
                foreach (var e in r.Events)
                {
                    Assert.That(e.RefCount, Is.InRange(0, Balance.OutsideCountMax), e.ToString());
                    switch (e.Type)
                    {
                        case MatchEventType.RollOut:
                            Assert.That(outside, Is.False, "nested roll-out");
                            outside = true; expected = 1; backIn = 0; rollTick = e.Tick; sequences++;
                            break;
                        case MatchEventType.RefCount:
                            Assert.That(outside, Is.True, e.ToString());
                            Assert.That((int)e.Value, Is.EqualTo(expected), $"seed {cfg.Seed}: the count goes up one per tick");
                            Assert.That(e.Tick, Is.EqualTo(rollTick + expected));
                            expected++;
                            break;
                        case MatchEventType.ReturnToRing:
                            Assert.That(outside, Is.True);
                            Assert.That((int)e.Value, Is.InRange(1, Balance.OutsideCountMax));
                            if (++backIn == 2) outside = false; // both legal wrestlers are back in: the sequence is over
                            if (backIn == 1) { returns++; if (e.Value >= 7) lateReturns++; }
                            break;
                        case MatchEventType.Pin:
                        case MatchEventType.Submission:
                            Assert.That(outside, Is.False, $"seed {cfg.Seed}: the match ended with someone outside");
                            break;
                    }
                }
                Assert.That(outside, Is.False, $"seed {cfg.Seed}: a sequence never ended");
                Assert.That(r.OutsideSequences, Is.LessThanOrEqualTo(Balance.OutsideMaxSequencesPerMatch));
            }
            Assert.That(sequences, Is.GreaterThan(100));
            TestContext.WriteLine($"{sequences} sequences, {returns} returns, {lateReturns / (double)returns:P0} at counts 7-9");
            Assert.That(lateReturns / (double)returns, Is.GreaterThan(0.6), "returns are weighted to the 7-9 count");
        }

        /// <summary>A feud goes to the floor once. A second time is rare, short, and never the same brawl under the same long count.</summary>
        [Test]
        public void ASecondTripIsRareAndDifferent_AndTheShowdownHasOneAtMost()
        {
            int twice = 0, surprised = 0; const int n = 320;
            for (int i = 0; i < n; i++)
            {
                var cfg = Cfg(i); cfg.Tier = i % 4; cfg.Stakes = Stakes.Grudge; cfg.RivalryMeter = 85; cfg.Story = MatchStory.Auto;
                bool last = i % 5 == 0;
                if (last) { cfg.Tier = 3; cfg.Showdown = cfg.CareerMomentFlag = true; }
                var r = new MatchSimulator(cfg).RunToEnd();
                var trips = r.Events.Where(e => e.Type == MatchEventType.RollOut).Select(e => e.Tick).ToList();
                if (last)
                {
                    Assert.That(trips.Count, Is.LessThanOrEqualTo(1), $"seed {cfg.Seed}");
                    Assert.That(r.Story == MatchStory.War || r.Story == MatchStory.FalseDawn || r.Story == MatchStory.Domination || r.Story == MatchStory.Ambush, Is.True, $"seed {cfg.Seed}: {r.Story}");
                    if (r.Surprise != MatchSurprise.None) surprised++;
                    continue;
                }
                if (trips.Count < 2) continue;
                twice++;
                var second = r.Events.Where(e => e.Tick > trips[1]).TakeWhile(e => e.Type != MatchEventType.ReturnToRing).ToList();
                Assert.That(second.Any(e => e.Type == MatchEventType.FloorBrawl), Is.False, $"seed {cfg.Seed}");
                Assert.That(second.Any(e => e.Type == MatchEventType.Dive || e.Type == MatchEventType.BarricadeWhip), Is.True, $"seed {cfg.Seed}");
                Assert.That(second.Any(e => e.Type == MatchEventType.ApronSpot), Is.True, $"seed {cfg.Seed}");
                Assert.That(second.Where(e => e.Type == MatchEventType.RefCount).Max(e => e.Value), Is.EqualTo(Balance.OutsideSecondTripCount));
            }
            double share = twice / (n * 0.8);
            TestContext.WriteLine($"grudge matches outside twice: {share:P0}, showdowns with a surprise: {surprised / (n * 0.2):P0}");
            Assert.That(surprised / (n * 0.2), Is.GreaterThan(0.6));
            Assert.That(share, Is.InRange(0.02, 0.2));
        }

        [Test]
        public void Location_IsInRingAfterReturnToRing_AndFloorAfterRollOut()
        {
            int checkedReturns = 0;
            foreach (var cfg in WithOutside(30))
            {
                var sim = new MatchSimulator(cfg);
                var changes = new List<(int slot, RingLocation loc)>();
                sim.OnLocationChange += (s, l) => changes.Add((s, l));
                sim.OnOutsideSpot += e =>
                {
                    if (e.Type == MatchEventType.RollOut)
                    {
                        Assert.That(sim.Location(e.Actor), Is.EqualTo(RingLocation.Floor));
                        Assert.That(e.ActorLocation, Is.EqualTo(RingLocation.Floor));
                        Assert.That(e.TargetLocation, Is.EqualTo(RingLocation.InRing));
                    }
                    if (e.Type == MatchEventType.ReturnToRing)
                    {
                        Assert.That(sim.Location(e.Actor), Is.EqualTo(RingLocation.InRing));
                        Assert.That(e.ActorLocation, Is.EqualTo(RingLocation.InRing));
                        checkedReturns++;
                    }
                    if (e.Type == MatchEventType.Dive)
                    {
                        Assert.That(e.ActorLocation, Is.EqualTo(RingLocation.Floor), "the diver lands on the floor");
                        Assert.That(e.TargetLocation, Is.EqualTo(RingLocation.Floor));
                    }
                    if (e.Type == MatchEventType.FloorBrawl || e.Type == MatchEventType.BarricadeWhip)
                    {
                        Assert.That(e.ActorLocation, Is.EqualTo(RingLocation.Floor));
                        Assert.That(e.TargetLocation, Is.EqualTo(RingLocation.Floor));
                    }
                    if (e.Type == MatchEventType.ApronSpot)
                    {
                        Assert.That(e.ActorLocation, Is.EqualTo(RingLocation.Apron));
                        Assert.That(e.TargetLocation, Is.EqualTo(RingLocation.Apron));
                    }
                };
                var r = sim.RunToEnd();
                // LocationChange events mirror the callback one-for-one.
                var logged = r.Events.Where(e => e.Type == MatchEventType.LocationChange).Select(e => (e.Actor, (RingLocation)(int)e.Value)).ToList();
                Assert.That(logged, Is.EqualTo(changes));
                Assert.That(sim.Location(0), Is.EqualTo(RingLocation.InRing));
                Assert.That(sim.Location(2), Is.EqualTo(RingLocation.InRing));
            }
            Assert.That(checkedReturns, Is.GreaterThanOrEqualTo(60));
        }

        [Test]
        public void OutsideSequences_HappenInASensibleFractionOfMatches_MoreAtBiggerTiers()
        {
            const int n = 1000;
            var perTier = new double[4]; var withAny = new int[4]; var counts = new int[4];
            int dives = 0;
            for (int i = 0; i < n; i++)
            {
                var cfg = Cfg(i);
                var r = new MatchSimulator(cfg).RunToEnd();
                perTier[cfg.Tier] += r.OutsideSequences; counts[cfg.Tier]++;
                if (r.OutsideSequences > 0) withAny[cfg.Tier]++;
                foreach (var e in r.Events.Where(e => e.Type == MatchEventType.Dive))
                {
                    dives++;
                    var w = e.Actor == 0 ? cfg.TeamA[0] : cfg.TeamB[0];
                    Assert.That(w.Archetype == Archetype.HighFlyer || w.Speed >= Balance.OutsideDiveMinSpeed, Is.True, "only high-flyers (or very fast wrestlers) dive");
                }
            }
            double total = 0; int any = 0;
            for (int t = 0; t < 4; t++)
            {
                total += perTier[t]; any += withAny[t];
                TestContext.WriteLine($"T{t}: {perTier[t] / counts[t]:0.00} sequences/match, {withAny[t] / (double)counts[t]:P0} of matches go outside");
            }
            double mean = total / n, frac = any / (double)n;
            TestContext.WriteLine($"all: {mean:0.00} sequences/match, {frac:P0} with at least one, {dives} dives");
            Assert.That(mean, Is.InRange(0.4, 1.4), "about 0-2 outside sequences per match");
            Assert.That(frac, Is.InRange(0.35, 0.85));
            Assert.That(perTier[3] / counts[3], Is.GreaterThan(perTier[0] / counts[0]), "bigger stages, more outside spots");
            Assert.That(dives, Is.GreaterThan(0));
        }

        [Test]
        public void TagMatches_PartnersWaitOnTheApron_NoTagsWhileOutside()
        {
            int outsideTags = 0;
            for (int i = 0; i < 150; i++)
            {
                var cfg = TagCfg(i);
                var sim = new MatchSimulator(cfg);
                sim.OnTick += _ =>
                {
                    for (int team = 0; team < 2; team++)
                    {
                        int legal = sim.LegalSlot(team), partner = team == 0 ? 1 - legal : 5 - legal;
                        Assert.That(sim.Location(partner), Is.EqualTo(RingLocation.Apron), $"seed {cfg.Seed}: partner {partner} off the apron");
                    }
                };
                var r = sim.RunToEnd();
                if (r.OutsideSequences > 0) outsideTags++;
            }
            Assert.That(outsideTags, Is.GreaterThan(0), "tag matches go outside too");
        }

        [Test]
        public void CrowdHighlightsAndCommentary_ReactToOutsideSpots()
        {
            var cfgs = WithOutside(5, r => r.Events.Any(e => e.Type == MatchEventType.Dive && e.Hit));
            Assert.That(cfgs.Count, Is.GreaterThan(0));
            int pops = 0;
            foreach (var cfg in cfgs)
            {
                var sim = new MatchSimulator(cfg);
                var bank = new CommentaryBank(cfg.Seed);
                var ctx = new MatchCommentaryContext { Config = cfg };
                var outsideLines = new List<string>();
                double crowdBefore = -1, crowdAfter = -1; int diveTick = -1;
                sim.OnCrowdIntensity += c => { ctx.Crowd = c; if (diveTick < 0) crowdBefore = c; else if (crowdAfter < 0) crowdAfter = c; };
                sim.OnEvent += e =>
                {
                    string l = bank.ForEvent(e, ctx);
                    if (MatchEventTypes.IsOutside(e.Type) && l.Length > 0) outsideLines.Add(l);
                    if (e.Type == MatchEventType.Dive && e.Hit && diveTick < 0) diveTick = e.Tick;
                };
                var r = sim.RunToEnd();
                Assert.That(outsideLines.Count, Is.GreaterThan(0));
                Assert.That(outsideLines.All(l => !l.Contains("{") && !string.IsNullOrWhiteSpace(l)), Is.True, string.Join("\n", outsideLines));
                if (crowdAfter > crowdBefore) pops++;

                var dive = r.Events.First(e => e.Type == MatchEventType.Dive && e.Hit);
                var ranked = HighlightSelector.Rank(r);
                Assert.That(ranked.Any(c => c.Tick == dive.Tick && c.Category <= HighlightSelector.Category.OutsideSpot), Is.True, "a dive makes the reel's candidate list");
            }
            Assert.That(pops, Is.GreaterThan(cfgs.Count / 2), "a dive pops the crowd");
        }
    }
}
