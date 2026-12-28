using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Ringside.Sim;
using Ringside.Sim.Commentary;

namespace Ringside.Tests
{
    /// <summary>The booth never says something about the match that is not so.</summary>
    public class BoothClaimsTests
    {
        static readonly Archetype[] Types = (Archetype[])Enum.GetValues(typeof(Archetype));

        static MatchConfig Cfg(int i, MatchStory story, int tier)
        {
            var c = MatchConfig.Singles(WrestlerSnapshot.Uniform("Ada", 50, Types[i % 4]), WrestlerSnapshot.Uniform("Bo", 50, Types[i / 4 % 4]), tier, 4000 + i);
            c.Story = story; c.CareerMatches = i % 3 * 80;
            return c;
        }

        /// <summary>Everything the booth could say about these matches, as (match, event, line).</summary>
        static IEnumerable<(CommentaryBank Bank, MatchEvent E, string Line)> Said(MatchStory story, int matches, int tier)
        {
            for (int i = 0; i < matches; i++)
            {
                var cfg = Cfg(i, story, tier);
                var bank = new CommentaryBank(i); var ctx = new MatchCommentaryContext { Config = cfg, Story = story };
                foreach (var tick in new MatchSimulator(cfg).RunToEnd().Events.GroupBy(e => e.Tick))
                {
                    foreach (var e in tick) bank.NoteHit(e);
                    foreach (var e in tick) { string l = bank.ForEvent(e, ctx); if (l != "") yield return (bank, e, l); }
                }
            }
        }

        [Test]
        public void EveryListedClaimIsInItsPool_AndEveryPoolHasPlentyThatAreAlwaysTrue()
        {
            var pools = Pools();
            foreach (var c in CommentaryBank.Claims)
                Assert.That(pools.ContainsKey(c.Pool) && pools[c.Pool].Any(l => l.IndexOf(c.Words, StringComparison.Ordinal) >= 0), Is.True, c.Pool + ": " + c.Words);
            var bank = new CommentaryBank(1); bank.Composer.Opened = 0;
            foreach (var pool in CommentaryBank.Claims.Select(c => c.Pool).Distinct())
            {
                int free = pools[pool].Take(bank.Composer.OpenCount(pool)).Count(l => CommentaryBank.ClaimsOf(pool, l) == CommentaryBank.Claim.None);
                Assert.That(free, Is.GreaterThanOrEqualTo(2), pool + " has too few lines that are always true in a new career");
            }
        }

        static Dictionary<string, List<string>> Pools()
        {
            var f = typeof(TemplateComposer).GetField("_templates", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            return (Dictionary<string, List<string>>)f.GetValue(new CommentaryBank(1).Composer);
        }

        [Test]
        public void NobodyTurnsASquashAround()
        {
            var beaten = new HashSet<CommentaryBank>(); int lines = 0;
            foreach (var (bank, e, line) in Said(MatchStory.Squash, 60, 1))
            {
                lines++;
                if (e.Type == MatchEventType.StoryBeat) beaten.Add(bank);
                if (beaten.Contains(bank) && e.Type != MatchEventType.CutOff)
                    foreach (var w in new[] { "turns it around", "momentum shifts", "takes over", "taking over", "has the upper hand" })
                        Assert.That(line, Does.Not.Contain(w));
            }
            Assert.That(lines, Is.GreaterThan(500)); Assert.That(beaten.Count, Is.GreaterThan(40));
        }

        [Test]
        public void AClinicIsNeverFast_AndASprintIs()
        {
            var fast = new[] { "hundred miles", "full speed!", "off to the races", "hits the gas", "another gear", "pick up the pace", "pace quickens", "really moving", "to a sprint", "tempo" };
            int slow = 0, quick = 0;
            foreach (var (_, e, line) in Said(MatchStory.Clinic, 80, 3))
                if (e.Type == MatchEventType.Move || e.Type == MatchEventType.Counter)
                {
                    Assert.That(fast.Any(line.Contains), Is.False, line);
                    if (line.Contains("no hurry") || line.Contains("piece by piece") || line.Contains("grip by grip") || line.Contains("Patient work")) slow++;
                }
            foreach (var (_, e, line) in Said(MatchStory.Sprint, 80, 3)) if (fast.Any(line.Contains)) quick++;
            Assert.That(slow, Is.GreaterThan(3)); Assert.That(quick, Is.GreaterThan(10));
        }

        [Test]
        public void StrangersInTheBackyard_HaveNoHistoryAndNoBalcony()
        {
            foreach (var (_, _, line) in Said(MatchStory.Auto, 120, 0))
                foreach (var w in new[] { "know each other", "each other's game", "both seen this before", "exact habit", "back row", "cheap seats", "whole building", "Big match", "on the shirts", "lot of matches" })
                    Assert.That(line, Does.Not.Contain(w));
        }

        [Test]
        public void AClinicIsMostlyHolds()
        {
            double Holds(MatchStory story, out double seconds)
            {
                int holds = 0, all = 0; double held = 0; const int n = 40;
                for (int i = 0; i < n; i++)
                {
                    var cfg = Cfg(i, story, 1 + i % 3);
                    var cut = FightCut.Build(cfg, t => MatchPacing.ClockSeconds(t, MatchPacing.ClockScaleFor(false, cfg)));
                    var pacer = new FightPacer(cut, MatchPacing.ClockSeconds(cut.Ticks, MatchPacing.ClockScaleFor(false, cfg)) * Balance.PlayRate1x);
                    for (int t = 1; t <= cut.Ticks; t++)
                    {
                        if (!cut.Shows(t)) continue;
                        double beat = pacer.BeatFor(t); pacer.HoldAfter(t, 0);
                        var main = FightCut.MainOf(cut.EventsAt(t)); var mv = main != null ? MoveCatalog.ByName(main.MoveName) : null;
                        if (mv == null || cut.BeatAt(t) >= MatchBeat.Comeback) continue;
                        all++;
                        if (main.Hit && mv.Kind == MoveKind.RestHold) { holds++; held += beat; }
                    }
                }
                seconds = held / n;
                return holds / (double)n;
            }
            double clinic = Holds(MatchStory.Clinic, out double c), classic = Holds(MatchStory.Classic, out double k);
            TestContext.Progress.WriteLine($"holds shown before the comeback: clinic {clinic:0.0} ({c:0} s), classic {classic:0.0} ({k:0} s)");
            Assert.That(clinic, Is.GreaterThan(classic * 1.5));
            Assert.That(c, Is.GreaterThan(k * 2.5));
        }
    }
}
