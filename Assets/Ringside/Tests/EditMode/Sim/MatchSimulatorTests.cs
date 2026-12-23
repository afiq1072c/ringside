using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Ringside.Quality;
using Ringside.Sim;

namespace Ringside.Tests
{
    /// <summary>Full match-sim suite: calibration, streak breaker, duration, determinism, tags, crowd, OnMove, interventions, tutorial.</summary>
    public class MatchSimulatorTests
    {
        static string LogString(MatchResult r)
        {
            var sb = new StringBuilder();
            foreach (var e in r.Events) sb.AppendLine(e.ToString());
            return sb.ToString();
        }

        static MatchConfig RandomSingles(int i)
        {
            var a = WrestlerSnapshot.Uniform("A", 40 + (i * 37) % 51, (Archetype)(i % 4));
            var b = WrestlerSnapshot.Uniform("B", 40 + (i * 53) % 51, (Archetype)((i / 4) % 4));
            if (i % 7 == 0) a.Traits.Add(Trait.ComebackKid);
            if (i % 11 == 0) b.Traits.Add(Trait.GlassCannon);
            if (i % 13 == 0) b.Traits.Add(Trait.IronWill);
            var c = MatchConfig.Singles(a, b, i % 4, 10000 + i);
            c.RivalryMeter = i % 5 == 0 ? 60 : 0;
            return c;
        }

        static MatchConfig TagCfg(int i)
        {
            var c = MatchConfig.Tag(WrestlerSnapshot.Uniform("A1", 55 + i % 20), WrestlerSnapshot.Uniform("A2", 60, Archetype.HighFlyer),
                                    WrestlerSnapshot.Uniform("B1", 60, Archetype.Technician), WrestlerSnapshot.Uniform("B2", 50 + i % 25), i % 4, 30000 + i);
            c.Strategy[0] = i % 2 == 0 ? TagStrategy.SaveHotTag : TagStrategy.StartStrong;
            c.FinishChoice[1] = i % 3 == 0 ? TagFinishChoice.DoubleTeam : TagFinishChoice.OwnFinisher;
            return c;
        }

        // ------------------------------------------------------------------ calibration

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void UnderdogWinRate_90vs40_TracksTheFormula(int tier)
        {
            const int n = 1000;
            int under = 0;
            for (int i = 0; i < n; i++)
            {
                var fav = WrestlerSnapshot.Uniform("Fav", 90); var dog = WrestlerSnapshot.Uniform("Dog", 40);
                bool swap = i % 2 == 1; // dog on both sides: no first-mover bias
                var cfg = swap ? MatchConfig.Singles(dog, fav, tier, 1000 + i) : MatchConfig.Singles(fav, dog, tier, 1000 + i);
                var r = new MatchSimulator(cfg).RunToEnd();
                if (r.WinningTeam == (swap ? 0 : 1)) under++;
            }
            double rate = under / (double)n;
            double formula = 1.0 - MatchSimulator.FormulaWinProb(90, 40, tier);
            TestContext.WriteLine($"Tier {tier}: underdog {rate:P1} vs formula {formula:P1}");
            Assert.That(rate, Is.EqualTo(formula).Within(0.05));
        }

        [Test]
        public void FormulaWinProb_IsCappedPerTier()
        {
            for (int t = 0; t < 4; t++)
            {
                Assert.That(MatchSimulator.FormulaWinProb(100, 1, t), Is.EqualTo(0.5 + Balance.TierStatCap[t]).Within(1e-9));
                Assert.That(MatchSimulator.FormulaWinProb(60, 60, t), Is.EqualTo(0.5).Within(1e-9));
            }
        }

        // ------------------------------------------------------------------ streak breaker

        /// <summary>Which team won each tick, rebuilt from the log alone.</summary>
        static Dictionary<int, int> TickWinners(MatchResult r)
        {
            var winners = new Dictionary<int, int>();
            foreach (var g in r.Events.GroupBy(e => e.Tick))
            {
                var evs = g.ToList();
                var tag = evs.FirstOrDefault(e => e.Type == MatchEventType.Tag);
                var finisherKickout = evs.FirstOrDefault(e => e.Type == MatchEventType.Kickout && e.Value >= 1);
                var inter = evs.FirstOrDefault(e => e.Type == MatchEventType.Interaction);
                var spot = evs.FirstOrDefault(e => MatchEventTypes.IsOutsideSpot(e.Type)); // outside-the-ring exchange
                var nearTag = evs.FirstOrDefault(e => e.Type == MatchEventType.NearTag);     // the heel drags him back
                if (nearTag != null) winners[g.Key] = MatchSimulator.TeamOf(nearTag.Target);
                else if (tag != null) winners[g.Key] = MatchSimulator.TeamOf(tag.Actor);
                else if (finisherKickout != null) winners[g.Key] = MatchSimulator.TeamOf(finisherKickout.Actor);
                else if (inter != null) winners[g.Key] = MatchSimulator.TeamOf(inter.Hit ? inter.Actor : inter.Target);
                else if (spot != null) winners[g.Key] = MatchSimulator.TeamOf(spot.Hit ? spot.Actor : spot.Target);
            }
            return winners;
        }

        [Test]
        public void NoSteamroll_MaxEightConsecutiveTicks_BreakerEngagesAtSixAndResetsAfterThree()
        {
            int engagedSeen = 0, resetSeen = 0;
            for (int i = 0; i < 600; i++)
            {
                var cfg = i % 6 == 5 ? TagCfg(i) : RandomSingles(i);
                if (i % 3 == 0) { cfg.TeamA[0].Power = 100; cfg.TeamA[0].Speed = 100; cfg.TeamB[0].Toughness = 1; cfg.Tier = 0; } // lopsided
                cfg.CleanFinish = true; // while a man is counted out nobody wins the tick
                var r = new MatchSimulator(cfg).RunToEnd();
                Assert.That(r.MaxConsecutiveTicksBySide, Is.LessThanOrEqualTo(Balance.MaxConsecutiveTicks));

                // Replay the breaker rules over the tick winners and compare to the StreakBreaker events.
                var winners = TickWinners(r);
                var expected = new List<string>();
                int side = -1, len = 0, favors = -1, release = 0, maxLen = 0; bool on = false;
                for (int t = 1; t <= r.Ticks; t++)
                {
                    Assert.That(winners.ContainsKey(t), Is.True, $"seed {cfg.Seed}: no tick winner at {t}");
                    int w = winners[t];
                    if (w == side) len++; else { side = w; len = 1; }
                    maxLen = Math.Max(maxLen, len);
                    if (on) { if (w == favors && ++release >= Balance.StreakBreakerReleaseAfter) { on = false; expected.Add($"{t} reset"); } }
                    else if (len >= Balance.StreakBreakerEngageAt) { on = true; favors = 1 - w; release = 0; expected.Add($"{t} engaged"); }
                }
                var actual = r.Events.Where(e => e.Type == MatchEventType.StreakBreaker).Select(e => $"{e.Tick} {e.Detail}").ToList();
                Assert.That(actual, Is.EqualTo(expected), $"seed {cfg.Seed}");
                Assert.That(maxLen, Is.LessThanOrEqualTo(Balance.MaxConsecutiveTicks));
                Assert.That(maxLen, Is.EqualTo(r.MaxConsecutiveTicksBySide));
                engagedSeen += actual.Count(a => a.EndsWith("engaged"));
                resetSeen += actual.Count(a => a.EndsWith("reset"));
            }
            Assert.That(engagedSeen, Is.GreaterThan(0));
            Assert.That(resetSeen, Is.GreaterThan(0));
        }

        // ------------------------------------------------------------------ duration

        [Test]
        public void Duration_150To210Ticks_FiveToSevenMinutes()
        {
            int forced = 0, n = 1000;
            for (int i = 0; i < n; i++)
            {
                var r = new MatchSimulator(i % 5 == 4 ? TagCfg(i) : RandomSingles(i)).RunToEnd();
                Assert.That(r.Ticks, Is.InRange(Balance.MinMatchTicks, Balance.MaxMatchTicks));
                Assert.That(r.DurationSeconds, Is.InRange(300.0, 420.0));
                Assert.That(r.DurationSeconds, Is.EqualTo(r.Ticks * Balance.SecondsPerTick));
                if (r.ForcedFinish) forced++;
            }
            TestContext.WriteLine($"forced finishes {forced}/{n}");
            Assert.That(forced / (double)n, Is.LessThan(0.03), "matches should end naturally, not at the 7:00 ceiling");
        }

        [Test]
        public void EveryMatchHasExactlyOneFinish()
        {
            for (int i = 0; i < 200; i++)
            {
                var r = new MatchSimulator(RandomSingles(i)).RunToEnd();
                var end = r.Events.Where(e => MatchEventTypes.IsFinish(e.Type)).ToList();
                Assert.That(end.Count, Is.EqualTo(1));
                Assert.That(r.Events[r.Events.Count - 1].Type, Is.Not.EqualTo(end[0].Type)); // MatchEnd follows
                Assert.That(r.Events.Count(e => e.Type == MatchEventType.MatchEnd), Is.EqualTo(1));
                Assert.That(MatchSimulator.TeamOf(end[0].Actor), Is.EqualTo(r.WinningTeam));
            }
        }

        // ------------------------------------------------------------------ determinism

        [Test]
        public void Determinism_SameConfigAndSeed_IdenticalLog()
        {
            for (int i = 0; i < 20; i++)
            {
                var cfg = i % 2 == 0 ? RandomSingles(i) : TagCfg(i);
                string a = LogString(new MatchSimulator(cfg).RunToEnd());
                string b = LogString(new MatchSimulator(cfg).RunToEnd());
                Assert.That(b, Is.EqualTo(a));
                string c = LogString(new MatchSimulator(cfg.WithSeed(cfg.Seed + 1)).RunToEnd());
                Assert.That(c, Is.Not.EqualTo(a));
            }
        }

        // ------------------------------------------------------------------ tag matches

        [Test]
        public void TagSmoke_TagsAndHotTagsHappen_MatchesComplete()
        {
            int n = 200, tags = 0, hot = 0, doubleTeam = 0;
            for (int i = 0; i < n; i++)
            {
                var r = new MatchSimulator(TagCfg(i)).RunToEnd();
                tags += r.Events.Count(e => e.Type == MatchEventType.Tag);
                hot += r.Events.Count(e => e.Type == MatchEventType.HotTag);
                doubleTeam += r.Events.Count(e => e.Type == MatchEventType.DoubleTeam);
                Assert.That(r.WinningTeam, Is.EqualTo(0).Or.EqualTo(1));
                Assert.That(r.Ticks, Is.InRange(Balance.MinMatchTicks, Balance.MaxMatchTicks));
                // Every HotTag follows a Tag on the same tick bringing in the same wrestler.
                foreach (var h in r.Events.Where(e => e.Type == MatchEventType.HotTag))
                    Assert.That(r.Events.Any(e => e.Type == MatchEventType.Tag && e.Tick == h.Tick && e.Target == h.Actor), Is.True);
            }
            TestContext.WriteLine($"per match: tags {tags / (double)n:0.00} hot tags {hot / (double)n:0.00} double-teams {doubleTeam / (double)n:0.00}");
            Assert.That(tags / (double)n, Is.GreaterThan(1.0));
            Assert.That(hot / (double)n, Is.InRange(0.3, 1.5));
            Assert.That(doubleTeam, Is.GreaterThan(0));
        }

        // ------------------------------------------------------------------ crowd channel

        [Test]
        public void Crowd_OneSeriesValuePerTick_MatchesEmittedEvents_InRange()
        {
            var cfg = RandomSingles(3);
            var sim = new MatchSimulator(cfg);
            var heard = new List<double>();
            sim.OnCrowdIntensity += c => heard.Add(c);
            var r = sim.RunToEnd();
            Assert.That(r.CrowdSeries.Count, Is.EqualTo(r.Ticks));
            Assert.That(heard, Is.EqualTo(r.CrowdSeries));
            var evs = r.Events.Where(e => e.Type == MatchEventType.CrowdIntensity).Select(e => e.Value).ToList();
            Assert.That(evs, Is.EqualTo(r.CrowdSeries));
            Assert.That(r.CrowdSeries.All(c => c >= 0 && c <= 100), Is.True);
        }

        [Test]
        public void Crowd_RisesWithVolatilityAndNearFalls()
        {
            for (int tier = 0; tier < 4; tier++)
            {
                Assert.That(CrowdIntensityModel.Compute(tier, 1, 0, 0), Is.GreaterThan(CrowdIntensityModel.Compute(tier, 0, 0, 0)));
                Assert.That(CrowdIntensityModel.Compute(tier, 0, 1, 0), Is.GreaterThan(CrowdIntensityModel.Compute(tier, 0, 0, 0)));
                Assert.That(CrowdIntensityModel.Compute(tier, 0, 0, 1), Is.GreaterThan(CrowdIntensityModel.Compute(tier, 0, 0, 0)));
            }
            // In real matches: crowd on near-fall ticks beats the match average; volatile ticks beat quiet ones.
            double nfSum = 0, allSum = 0; int nfN = 0, allN = 0;
            double volSum = 0, quietSum = 0; int volN = 0, quietN = 0;
            for (int i = 0; i < 200; i++)
            {
                var cfg = RandomSingles(i); cfg.Tier = 2;
                var r = new MatchSimulator(cfg).RunToEnd();
                var nfTicks = new HashSet<int>(r.Events.Where(e => e.Type == MatchEventType.NearFall).Select(e => e.Tick));
                for (int t = 1; t <= r.Ticks; t++)
                {
                    double c = r.CrowdSeries[t - 1];
                    allSum += c; allN++;
                    if (nfTicks.Contains(t)) { nfSum += c; nfN++; }
                    if (t > 10 && !nfTicks.Any(x => t - x >= 0 && t - x < Balance.CrowdNearFallFadeTicks + Balance.NearFallWindowTicks))
                    {
                        double vol = 0;
                        for (int k = t - 9; k <= t; k++) vol += Math.Abs(r.MomentumSeries[0][k - 1] - (k >= 2 ? r.MomentumSeries[0][k - 2] : 50));
                        if (vol >= 40) { volSum += c; volN++; } else if (vol <= 15) { quietSum += c; quietN++; }
                    }
                }
            }
            Assert.That(nfSum / nfN, Is.GreaterThan(allSum / allN + 5));
            Assert.That(volN, Is.GreaterThan(0)); Assert.That(quietN, Is.GreaterThan(0));
            Assert.That(volSum / volN, Is.GreaterThan(quietSum / quietN));
        }

        [Test]
        public void Crowd_QualityConsumesTheSimsChannel_NotItsOwn()
        {
            var cfg = RandomSingles(5); cfg.Tier = 2;
            var r = new MatchSimulator(cfg).RunToEnd();
            var copy = new MatchResult
            {
                WinningTeam = r.WinningTeam, WinnerSlot = r.WinnerSlot, LoserSlot = r.LoserSlot, FinishType = r.FinishType, Ticks = r.Ticks,
                DurationSeconds = r.DurationSeconds, Seed = r.Seed, Events = r.Events, MomentumSeries = r.MomentumSeries,
                CrowdSeries = r.CrowdSeries.Select(c => c * 0.25).ToList(),
            };
            var q1 = MatchQualityScorer.Score(cfg, r, 50);
            var q2 = MatchQualityScorer.Score(cfg, copy, 50);
            Assert.That(q2.CrowdInvestment, Is.LessThan(q1.CrowdInvestment));
            Assert.That(q2.InternalLogic, Is.EqualTo(q1.InternalLogic));
            Assert.That(q2.Shape, Is.EqualTo(q1.Shape));
            Assert.That(q2.FinishPayoff, Is.EqualTo(q1.FinishPayoff));
            Assert.That(q2.Novelty, Is.EqualTo(q1.Novelty));
        }

        /// <summary>Only the simulator calls CrowdIntensityModel.Compute (one channel, four consumers).</summary>
        [Test]
        public void Crowd_OnlyTheSimulatorComputesIt()
        {
            string scripts = FindScriptsFolder();
            if (scripts == null) { Assert.Ignore("Assets/Ringside/Scripts not found from the working directory."); return; }
            var callers = Directory.GetFiles(scripts, "*.cs", SearchOption.AllDirectories)
                .Where(f => File.ReadAllText(f).Contains("CrowdIntensityModel.Compute("))
                .Select(Path.GetFileName).ToList();
            Assert.That(callers, Is.EquivalentTo(new[] { "MatchSimulator.cs" }), "crowd intensity must be computed once, by the sim");
        }

        static string FindScriptsFolder()
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
            {
                var d = new DirectoryInfo(start);
                while (d != null)
                {
                    var p = Path.Combine(d.FullName, "Assets", "Ringside", "Scripts");
                    if (Directory.Exists(p)) return p;
                    d = d.Parent;
                }
            }
            return null;
        }

        // ------------------------------------------------------------------ OnMove / presentation contract

        [Test]
        public void OnMove_EveryMoveHasCatalogNameAndHitFrame_EveryHitHasAPrecedingMove()
        {
            for (int i = 0; i < 100; i++)
            {
                var cfg = i % 4 == 3 ? TagCfg(i) : RandomSingles(i);
                var sim = new MatchSimulator(cfg);
                var calls = new List<(string name, int frame)>();
                sim.OnMove += (name, frame) => calls.Add((name, frame));
                var r = sim.RunToEnd();

                var moves = r.Events.Where(e => e.Type == MatchEventType.Move).ToList();
                foreach (var m in moves)
                {
                    var def = MoveCatalog.ByName(m.MoveName) ?? OutsideCatalog.ByName(m.MoveName);
                    Assert.That(def, Is.Not.Null, m.ToString());
                    Assert.That(m.HitFrame, Is.EqualTo(def.HitFrame), m.ToString());
                }
                foreach (var c in calls)
                {
                    if (c.name == "Tag") { Assert.That(c.frame, Is.EqualTo(0)); continue; } // tags have no strike frame
                    var def = MoveCatalog.ByName(c.name) ?? OutsideCatalog.ByName(c.name);
                    Assert.That(def, Is.Not.Null, c.name);
                    Assert.That(c.frame, Is.EqualTo(def.HitFrame));
                }
                int tags = r.Events.Count(e => e.Type == MatchEventType.Tag);
                Assert.That(calls.Count, Is.EqualTo(moves.Count + tags), "one OnMove per Move event (plus one per tag)");

                foreach (var hit in r.Events.Where(e => e.Type == MatchEventType.Interaction && e.Hit))
                {
                    bool preceded = r.Events.Any(e => e.Type == MatchEventType.Move && e.Tick == hit.Tick && e.Index < hit.Index && e.Actor == hit.Actor && e.MoveName == hit.MoveName);
                    Assert.That(preceded, Is.True, "hit without a Move: " + hit);
                }
            }
        }

        // ------------------------------------------------------------------ interventions & replay

        [Test]
        public void PepTalk_ConsumesUses_AndIsCappedAtTwo()
        {
            var sim = new MatchSimulator(RandomSingles(8));
            Assert.That(sim.PepTalksLeft(0), Is.EqualTo(Balance.PepTalkUses));
            for (int t = 0; t < 20; t++) sim.Step();
            sim.PepTalk(0); sim.Step();
            Assert.That(sim.PepTalksLeft(0), Is.EqualTo(Balance.PepTalkUses - 1));
            sim.PepTalk(0); sim.Step();
            sim.PepTalk(0); sim.Step();
            Assert.That(sim.PepTalksLeft(0), Is.EqualTo(0));
            Assert.That(sim.PepTalksLeft(1), Is.EqualTo(Balance.PepTalkUses));
            var r = sim.RunToEnd();
            Assert.That(r.Events.Count(e => e.Type == MatchEventType.Intervention && e.Detail == "PepTalk"), Is.EqualTo(Balance.PepTalkUses));
        }

        [Test]
        public void Replay_WithRecordedInterventions_ReproducesTheLog()
        {
            for (int i = 0; i < 10; i++)
            {
                var cfg = i % 2 == 0 ? RandomSingles(40 + i) : TagCfg(40 + i);
                var live = new MatchSimulator(cfg);
                bool called = false;
                while (!live.IsOver)
                {
                    if (live.CurrentTick == 30) live.PepTalk(0);
                    if (live.CurrentTick == 70) live.SetTactics(1, Tactics.Aggressive);
                    if (live.CurrentTick == 90) live.PepTalk(1);
                    if (!called && live.CanCallFinish(0)) { live.CallTheFinish(0); called = true; }
                    live.Step();
                }
                var a = live.Result;
                var recorded = a.Events.Where(e => e.Type == MatchEventType.Intervention).ToList();
                Assert.That(recorded.Count, Is.GreaterThanOrEqualTo(3));

                var replay = new MatchSimulator(cfg);
                foreach (var e in recorded) replay.ScheduleIntervention(e.Tick, MatchSimulator.TeamOf(e.Actor), e.Detail, (int)e.Value);
                var b = replay.RunToEnd();
                Assert.That(LogString(b), Is.EqualTo(LogString(a)));

                // And the interventions mattered: without them the match differs.
                Assert.That(LogString(new MatchSimulator(cfg).RunToEnd()), Is.Not.EqualTo(LogString(a)));
            }
        }

        // ------------------------------------------------------------------ tutorial

        [Test]
        public void Tutorial_ForcedNearFallAt80_ForcedTeamAFinishAt140()
        {
            int exactly140 = 0, n = 200;
            for (int i = 0; i < n; i++)
            {
                var cfg = MatchConfig.Singles(WrestlerSnapshot.Uniform("Rookie", 45), WrestlerSnapshot.Uniform("Vet", 60), 0, 500 + i);
                cfg.Tutorial = true;
                var r = new MatchSimulator(cfg).RunToEnd();
                Assert.That(r.WinningTeam, Is.EqualTo(0), "tutorial: the player's wrestler wins");
                Assert.That(r.TutorialScripted, Is.True);
                Assert.That(r.ForcedFinish, Is.False);
                Assert.That(r.Ticks, Is.InRange(Balance.TutorialFinishTick, Balance.TutorialFinishTick + 3));
                if (r.Ticks == Balance.TutorialFinishTick) exactly140++;
                Assert.That(r.Events.Any(e => e.Type == MatchEventType.NearFall && e.Tick == Balance.TutorialNearFallTick), Is.True);
                Assert.That(r.Events.Any(e => e.Type == MatchEventType.Finisher && e.Tick == r.Ticks && e.Actor < 2), Is.True);
                Assert.That(r.MaxConsecutiveTicksBySide, Is.LessThanOrEqualTo(Balance.MaxConsecutiveTicks));
            }
            Assert.That(exactly140, Is.GreaterThanOrEqualTo(n * 95 / 100));
        }

        [Test]
        public void Tutorial_BiasesTowardATeamAComeback()
        {
            int aTrailedEarly = 0, n = 100;
            for (int i = 0; i < n; i++)
            {
                var cfg = MatchConfig.Singles(WrestlerSnapshot.Uniform("Rookie", 50), WrestlerSnapshot.Uniform("Vet", 50), 1, 900 + i);
                cfg.Tutorial = true;
                var r = new MatchSimulator(cfg).RunToEnd();
                double aEarly = r.MomentumSeries[0].Take(Balance.TutorialComebackStartTick).Average();
                double bEarly = r.MomentumSeries[2].Take(Balance.TutorialComebackStartTick).Average();
                if (aEarly < bEarly) aTrailedEarly++;
            }
            Assert.That(aTrailedEarly, Is.GreaterThan(n * 6 / 10));
        }
    }
}
