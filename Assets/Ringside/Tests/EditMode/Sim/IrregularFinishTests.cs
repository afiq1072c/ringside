using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Ringside.Career;
using Ringside.Quality;
using Ringside.Sim;
using Ringside.Tests.Career;

namespace Ringside.Tests.Sim
{
    /// <summary>
    /// Rare count-outs and disqualifications: about 1 match in 25 over a career, never in a title match, and the same man
    /// wins as would have won by pin or submission.
    /// </summary>
    public class IrregularFinishTests
    {
        static MatchConfig Cfg(int i, Stakes stakes = Stakes.Standard)
        {
            var a = WrestlerSnapshot.Uniform("A", 40 + (i * 37) % 51, (Archetype)(i % 4));
            var b = WrestlerSnapshot.Uniform("B", 40 + (i * 53) % 51, (Archetype)((i / 4) % 4));
            return MatchConfig.Singles(a, b, i % 4, 30000 + i, stakes);
        }

        static bool Irregular(MatchResult r) => r.FinishType == FinishType.CountOut || r.FinishType == FinishType.Disqualification;

        static MatchResult Plain(MatchConfig cfg)
        {
            var c = cfg.WithSeed(cfg.Seed);
            c.CleanFinish = true;
            return new MatchSimulator(c).RunToEnd();
        }

        static List<(MatchConfig cfg, MatchResult r)> Some(FinishType type, int want)
        {
            var list = new List<(MatchConfig, MatchResult)>();
            for (int i = 0; i < 6000 && list.Count < want; i++)
            {
                var r = new MatchSimulator(Cfg(i)).RunToEnd();
                if (r.FinishType == type) list.Add((Cfg(i), r));
            }
            Assert.That(list.Count, Is.EqualTo(want), "not enough " + type);
            return list;
        }

        [Test]
        public void TheSameManWins_AtAboutTheSameTime_AndEveryOtherMatchIsUntouched()
        {
            int odd = 0;
            for (int i = 0; i < 2000; i++)
            {
                var r = new MatchSimulator(Cfg(i)).RunToEnd(); var plain = Plain(Cfg(i));
                Assert.That(r.WinningTeam, Is.EqualTo(plain.WinningTeam), $"seed {i}");
                if (!Irregular(r)) { Assert.That(r.Events.Select(e => e.ToString()), Is.EqualTo(plain.Events.Select(e => e.ToString())), $"seed {i}"); continue; }
                odd++;
                Assert.That(r.Ticks, Is.InRange(Balance.MinMatchTicks, Balance.MaxMatchTicks));
                Assert.That(r.Ticks - plain.Ticks, Is.InRange(-Balance.CountOutLeadTicks, Balance.CountOutLimit), $"seed {i}");
            }
            Assert.That(odd, Is.GreaterThan(40));
        }

        [Test]
        public void NeverInATitleGrudgeTagOrBigMatch()
        {
            for (int i = 0; i < 1500; i++)
            {
                Assert.That(Irregular(new MatchSimulator(Cfg(i, Stakes.Title)).RunToEnd()), Is.False, $"title {i}");
                if (i >= 500) continue;
                Assert.That(Irregular(new MatchSimulator(Cfg(i, Stakes.Grudge)).RunToEnd()), Is.False, $"grudge {i}");
                Assert.That(Irregular(new MatchSimulator(Cfg(i, Stakes.TournamentLate)).RunToEnd()), Is.False, $"tournament {i}");
                var moment = Cfg(i); moment.CareerMomentFlag = true;
                Assert.That(Irregular(new MatchSimulator(moment).RunToEnd()), Is.False, $"career moment {i}");
                var tag = MatchConfig.Tag(WrestlerSnapshot.Uniform("A1", 60), WrestlerSnapshot.Uniform("A2", 60), WrestlerSnapshot.Uniform("B1", 60), WrestlerSnapshot.Uniform("B2", 60), i % 4, i);
                Assert.That(Irregular(new MatchSimulator(tag).RunToEnd()), Is.False, $"tag {i}");
            }
        }

        [Test]
        public void CountOut_TheLoserIsOnTheFloorAtTen_AndTheWinnerIsInTheRing()
        {
            foreach (var (cfg, r) in Some(FinishType.CountOut, 30))
            {
                var end = r.Events.Single(e => e.Type == MatchEventType.CountOut);
                Assert.That(end.Actor, Is.EqualTo(r.WinnerSlot)); Assert.That(end.Target, Is.EqualTo(r.LoserSlot));
                Assert.That(end.ActorLocation, Is.EqualTo(RingLocation.InRing)); Assert.That(end.TargetLocation, Is.EqualTo(RingLocation.Floor));
                Assert.That(r.MaxRefCount, Is.EqualTo(Balance.CountOutLimit));
                var last = r.Events.FindLastIndex(e => e.Type == MatchEventType.RollOut);
                var counts = r.Events.Skip(last).Where(e => e.Type == MatchEventType.RefCount).Select(e => (int)e.Value).ToList();
                Assert.That(counts, Is.EqualTo(Enumerable.Range(1, Balance.CountOutLimit)), "one count at a time, none skipped");
                Assert.That(r.Events.Skip(last).Count(e => e.Type == MatchEventType.ReturnToRing), Is.EqualTo(1), "only the winner gets back in");
                Assert.That(r.Events.Count(e => e.Type == MatchEventType.MatchEnd), Is.EqualTo(1));
            }
        }

        [Test]
        public void Disqualification_FollowsAChairShot_AndIsNeverThePlayersDoing()
        {
            foreach (var (cfg, r) in Some(FinishType.Disqualification, 20))
            {
                Assert.That(r.LoserSlot, Is.EqualTo(2), "the player's man never picks up a chair unasked");
                var end = r.Events.Single(e => e.Type == MatchEventType.Disqualification);
                Assert.That(r.Events.Any(e => e.Tick == end.Tick && e.Type == MatchEventType.Move && e.Hit && e.Actor == r.LoserSlot && e.MoveName == MoveCatalog.ChairShot.Name), Is.True);
                Assert.That(r.Events.Any(e => e.Tick == end.Tick - 1 && e.Type == MatchEventType.Weapon && e.Detail == "fetch"), Is.True, "you see it coming");
            }
        }

        [Test]
        public void ReplaysTheSame_AndIsScoredWithoutAFinisherOrASquashPenalty()
        {
            foreach (var type in new[] { FinishType.CountOut, FinishType.Disqualification })
                foreach (var (cfg, r) in Some(type, 10))
                {
                    var again = new MatchSimulator(cfg).RunToEnd();
                    Assert.That(again.Events.Select(e => e.ToString()), Is.EqualTo(r.Events.Select(e => e.ToString())));
                    Assert.That(MatchQualityScorer.RecomputeSellingDebt(cfg, r.Events), Is.EqualTo(r.FinalSellingDebt).Within(1e-9));
                    var q = MatchQualityScorer.Score(cfg, r, 50);
                    Assert.That(q.Notes, Does.Not.Contain("squash").And.Not.Contain("no finish").And.Not.Contain("finisher +"));
                    Assert.That(HighlightSelector.Select(r).Any(i => r.Events[i].Tick == r.Ticks), Is.True, "it is in the reel");
                }
        }

        [Test]
        public void OverACareer_AboutOneMatchIn25()
        {
            int matches = 0, odd = 0, titles = 0;
            for (int c = 0; c < 12; c++)
            {
                var o = CareerTestUtil.Options(400 + c);
                o.SimOverride = cfg =>
                {
                    var r = new MatchSimulator(cfg).RunToEnd();
                    matches++;
                    if (Irregular(r)) { odd++; if (cfg.Stakes == Stakes.Title) titles++; }
                    return r;
                };
                var cm = CareerManager.NewCareer(o);
                CareerTestUtil.RunUntil(cm, _ => false, 200);
            }
            TestContext.WriteLine($"{odd} of {matches} matches: 1 in {matches / (double)odd:0.0}");
            Assert.That(titles, Is.EqualTo(0));
            Assert.That(odd / (double)matches, Is.InRange(1 / 32.0, 1 / 19.0));
        }
    }
}
