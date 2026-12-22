using System.Linq;
using NUnit.Framework;
using Ringside.Sim;

namespace Ringside.Tests
{
    /// <summary>The shape every tag match and every hardcore match has, over many seeds.</summary>
    public class MatchShapeTests
    {
        static MatchConfig Tag(int seed) => MatchConfig.Tag(
            WrestlerSnapshot.Uniform("A", 45 + seed % 37, (Archetype)(seed % 4)), WrestlerSnapshot.Uniform("B", 45 + seed % 29, (Archetype)(seed / 4 % 4)),
            WrestlerSnapshot.Uniform("C", 45 + seed % 31, (Archetype)(seed / 2 % 4)), WrestlerSnapshot.Uniform("D", 45 + seed % 23, (Archetype)(seed / 3 % 4)),
            seed % 4, seed);

        [Test]
        public void Tag_EveryMatchHasAHotTag_AndTheStoryVaries()
        {
            const int n = 1200;
            int bothTag = 0, hot = 0, stopped = 0, secondSpell = 0;
            var nearCounts = new int[4];
            var reasons = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < n; i++)
            {
                var r = new MatchSimulator(Tag(i)).RunToEnd();
                var tags = r.Events.Where(e => e.Type == MatchEventType.Tag).ToList();
                var hots = r.Events.Where(e => e.Type == MatchEventType.HotTag).ToList();
                if (tags.Any(t => t.Actor < 2) && tags.Any(t => t.Actor >= 2)) bothTag++;
                Assert.That(hots.Count, Is.LessThanOrEqualTo(1), $"seed {i}");
                if (hots.Count == 0) continue;
                hot++;
                if (hots[0].Detail == MatchSimulator.HotTagStopped) stopped++;
                int face = MatchSimulator.TeamOf(hots[0].Actor);
                var near = r.Events.Where(e => e.Type == MatchEventType.NearTag).ToList();
                var first = near.Where(e => MatchSimulator.TeamOf(e.Actor) == face && e.Tick < hots[0].Tick).ToList();
                Assert.That(first.Count, Is.LessThanOrEqualTo(3), $"seed {i}");
                Assert.That(first.Select(e => e.Detail).Distinct().Count(), Is.EqualTo(first.Count), $"seed {i}: a different reason each time");
                nearCounts[first.Count]++;
                if (near.Any(e => MatchSimulator.TeamOf(e.Actor) != face)) secondSpell++;
                foreach (var e in near) reasons.Add(e.Detail);
            }
            TestContext.WriteLine($"both teams tag {bothTag}, hot tag {hot} (stopped {stopped}), near-tags 1/2/3 {nearCounts[1]}/{nearCounts[2]}/{nearCounts[3]}, second spell {secondSpell} of {n}");
            Assert.That(bothTag, Is.GreaterThan(n * 98 / 100));
            Assert.That(hot, Is.GreaterThan(n * 99 / 100));
            for (int k = 1; k <= 3; k++) Assert.That(nearCounts[k], Is.GreaterThan(n / 10), $"{k} near-tags");
            Assert.That(stopped, Is.InRange(n / 10, n / 3));
            Assert.That(secondSpell, Is.InRange(n / 10, n / 2));
            Assert.That(reasons.Count, Is.EqualTo(4));
        }

        /// <summary>The finisher that ended it went through the table or onto a chair.</summary>
        static bool WeaponDecided(MatchResult r)
        {
            var last = r.Events.LastOrDefault(e => e.Type == MatchEventType.Finisher);
            return last != null && r.Events.Any(e => e.Tick == last.Tick && e.Type == MatchEventType.Weapon && e.Detail.StartsWith("finish"));
        }

        [Test]
        public void Hardcore_BrawlsOutsideEarly_AndUsuallyFinishesWithAWeapon()
        {
            const int n = 600;
            int early = 0, weaponFinish = 0, fetched = 0;
            for (int i = 0; i < n; i++)
            {
                var c = MatchConfig.Singles(WrestlerSnapshot.Uniform("A", 45 + i % 37, (Archetype)(i % 4)),
                                            WrestlerSnapshot.Uniform("B", 45 + i % 29, (Archetype)(i / 4 % 4)), i % 4, i);
                c.Stipulation = MatchStipulation.Hardcore;
                var r = new MatchSimulator(c).RunToEnd();
                if (r.Events.Any(e => e.Type == MatchEventType.RollOut && e.Tick <= 25)) early++;
                if (WeaponDecided(r)) weaponFinish++;
                if (r.Events.Any(e => e.Type == MatchEventType.Weapon && e.Detail == "fetch")) fetched++;
                Assert.That(r.Chains, Is.EqualTo(0), $"seed {i}: no lock-up");
            }
            TestContext.WriteLine($"early {early}, weapon finish {weaponFinish}, fetched {fetched} of {n}");
            Assert.That(early, Is.GreaterThan(n * 95 / 100));
            Assert.That(weaponFinish, Is.InRange(n / 2, n * 4 / 5), "about a third end some other way");
            Assert.That(fetched, Is.GreaterThan(n / 2));
        }
    }
}
