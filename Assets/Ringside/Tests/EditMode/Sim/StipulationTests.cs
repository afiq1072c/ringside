using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Ringside.Quality;
using Ringside.Sim;

namespace Ringside.Tests
{
    /// <summary>Match stipulations: two out of three falls, hardcore, iron man.</summary>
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

        // ------------------------------------------------------------------ hardcore

        static MatchConfig Hard(int i, bool tag = false)
        {
            var c = Falls(i, tag);
            c.Stipulation = MatchStipulation.Hardcore;
            return c;
        }

        [Test]
        public void Hardcore_UsesWeapons_InMostMatches_AndOnlyAfterTheOpening()
        {
            const int n = 300;
            int chairs = 0, tables = 0, broken = 0, bled = 0;
            for (int i = 0; i < n; i++)
            {
                var r = new MatchSimulator(Hard(i, tag: i % 5 == 0)).RunToEnd();
                var w = r.Events.Where(e => e.Type == MatchEventType.Weapon).ToList();
                if (w.Any(e => e.Detail == "chair")) chairs++;
                if (w.Any(e => e.Detail == "table")) tables++;
                if (w.Any(e => e.Detail == "table broken")) broken++;
                if (r.Events.Any(e => e.Type == MatchEventType.Blood)) bled++;
                Assert.That(w.Count(e => e.Detail == "chair"), Is.LessThanOrEqualTo(Balance.HardcoreMaxChairShots), $"seed {i}");
                Assert.That(w.Count(e => e.Detail == "table"), Is.LessThanOrEqualTo(1), $"seed {i}");
                Assert.That(w.Count(e => e.Detail == "table broken"), Is.LessThanOrEqualTo(w.Count(e => e.Detail == "table")), $"seed {i}");
                if (w.Count > 0) Assert.That(w.Min(e => e.Tick), Is.GreaterThan(Balance.HardcoreEarliestWeaponTick), $"seed {i}: a few punches first");
                foreach (var b in r.Events.Where(e => e.Type == MatchEventType.Blood))
                    Assert.That(b.Value, Is.InRange(1, Balance.HardcoreMaxBlood), $"seed {i}");
                Assert.That(r.MaxConsecutiveTicksBySide, Is.LessThanOrEqualTo(Balance.MaxConsecutiveTicks), $"seed {i}");
            }
            TestContext.WriteLine($"chairs {chairs}, tables {tables}, broken {broken}, bled {bled} of {n}");
            Assert.That(chairs, Is.GreaterThan(n * 9 / 10));
            Assert.That(tables, Is.GreaterThan(n / 3));
            Assert.That(broken, Is.GreaterThan(n / 5));
            Assert.That(bled, Is.InRange(n / 2, n * 99 / 100));
        }

        [Test]
        public void Hardcore_SellingDebt_ScorerAgrees_AndOtherMatchesNeverSeeWeapons()
        {
            for (int i = 0; i < 60; i++)
            {
                var cfg = Hard(i);
                var r = new MatchSimulator(cfg).RunToEnd();
                Assert.That(MatchQualityScorer.RecomputeSellingDebt(cfg, r.Events), Is.EqualTo(r.FinalSellingDebt).Within(1e-9), $"seed {i}");
                cfg.Stipulation = MatchStipulation.Standard;
                cfg.CleanFinish = true; // (a man who gets himself disqualified does use a chair)
                var plain = new MatchSimulator(cfg).RunToEnd();
                Assert.That(plain.Events.Any(e => e.Type == MatchEventType.Weapon || e.Type == MatchEventType.Blood), Is.False, $"seed {i}");
            }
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

        static MatchConfig Iron(int i, bool tag = false)
        {
            var c = Falls(i, tag);
            c.Stipulation = MatchStipulation.IronMan;
            return c;
        }

        [Test]
        public void IronMan_RunsToTheLimit_AndMostFallsWins()
        {
            const int n = 300;
            int onTime = 0, suddenDeath = 0, falls = 0, most = 0;
            for (int i = 0; i < n; i++)
            {
                var sim = new MatchSimulator(Iron(i, tag: i % 5 == 0));
                var r = sim.RunToEnd();
                int total = r.Falls[0] + r.Falls[1];
                falls += total; most = System.Math.Max(most, total);
                Assert.That(r.Ticks, Is.GreaterThanOrEqualTo(Balance.IronManTicks), $"seed {i}: nothing ends it before the limit");
                Assert.That(r.Falls[r.WinningTeam], Is.GreaterThan(r.Falls[1 - r.WinningTeam]), $"seed {i}");
                Assert.That(r.Events.Count(e => e.Type == MatchEventType.MatchEnd), Is.EqualTo(1), $"seed {i}");
                Assert.That(r.Events.Count(e => e.Type == MatchEventType.Fall || e.Type == MatchEventType.Pin || e.Type == MatchEventType.Submission),
                    Is.EqualTo(total), $"seed {i}");
                var overtime = r.Events.FirstOrDefault(e => e.Type == MatchEventType.Overtime);
                if (overtime != null)
                {
                    suddenDeath++;
                    Assert.That(System.Math.Abs(r.Falls[0] - r.Falls[1]), Is.EqualTo(1), $"seed {i}: the next fall wins");
                    Assert.That(r.FinishType, Is.Not.EqualTo(FinishType.TimeLimit), $"seed {i}");
                }
                else
                {
                    onTime++;
                    Assert.That(r.FinishType, Is.EqualTo(FinishType.TimeLimit), $"seed {i}");
                    Assert.That(r.Ticks, Is.EqualTo(Balance.IronManTicks), $"seed {i}");
                    Assert.That(r.Events.Count(e => e.Type == MatchEventType.TimeLimit), Is.EqualTo(1), $"seed {i}");
                    Assert.That(sim.TicksRemaining, Is.Zero);
                }
                var score = MatchQualityScorer.Score(Iron(i, tag: i % 5 == 0), r, 50);
                Assert.That(score, Is.Not.Null);
            }
            TestContext.WriteLine($"on time {onTime}, sudden death {suddenDeath}, falls per match {falls / (double)n:0.0} (most {most})");
            Assert.That(falls / (double)n, Is.InRange(2.0, 5.0));
            Assert.That(onTime, Is.GreaterThan(n / 3));
            Assert.That(suddenDeath, Is.GreaterThan(0));
        }

        [Test]
        public void IronMan_SameSeed_SameMatch_AndTheBetterWrestlerUsuallyWins()
        {
            var a = new MatchSimulator(Iron(7)).RunToEnd();
            var b = new MatchSimulator(Iron(7)).RunToEnd();
            Assert.That(string.Join("\n", b.Events), Is.EqualTo(string.Join("\n", a.Events)));

            int wins = 0;
            for (int i = 0; i < 200; i++)
            {
                var c = MatchConfig.Singles(WrestlerSnapshot.Uniform("A", 85, Archetype.Powerhouse), WrestlerSnapshot.Uniform("B", 50, Archetype.Powerhouse), 2, 900 + i);
                c.Stipulation = MatchStipulation.IronMan;
                if (new MatchSimulator(c).RunToEnd().WinningTeam == 0) wins++;
            }
            TestContext.WriteLine($"85 v 50 wins {wins}/200");
            Assert.That(wins, Is.GreaterThan(140));
        }
    }
}
