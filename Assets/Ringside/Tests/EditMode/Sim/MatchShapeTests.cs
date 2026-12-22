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
        public void Tag_BothTeamsTag_OneHotTag_AfterNearTags()
        {
            const int n = 1200;
            int bothTag = 0, hot = 0, nearTwice = 0;
            for (int i = 0; i < n; i++)
            {
                var r = new MatchSimulator(Tag(i)).RunToEnd();
                var tags = r.Events.Where(e => e.Type == MatchEventType.Tag).ToList();
                var hots = r.Events.Where(e => e.Type == MatchEventType.HotTag).ToList();
                var near = r.Events.Where(e => e.Type == MatchEventType.NearTag).ToList();
                if (tags.Any(t => t.Actor < 2) && tags.Any(t => t.Actor >= 2)) bothTag++;
                Assert.That(hots.Count, Is.LessThanOrEqualTo(1), $"seed {i}");
                if (hots.Count == 0) continue;
                hot++;
                if (near.Count >= 2) nearTwice++;
                foreach (var e in near)
                {
                    Assert.That(e.Tick, Is.LessThan(hots[0].Tick), $"seed {i}");
                    Assert.That(MatchSimulator.TeamOf(e.Actor), Is.EqualTo(MatchSimulator.TeamOf(hots[0].Actor)), $"seed {i}: the same side is in peril");
                }
            }
            TestContext.WriteLine($"both teams tag {bothTag}, hot tag {hot}, two near-tags {nearTwice} of {n}");
            Assert.That(bothTag, Is.GreaterThan(n * 98 / 100));
            Assert.That(hot, Is.GreaterThan(n * 99 / 100));
            Assert.That(nearTwice, Is.GreaterThan(n * 95 / 100));
        }

        [Test]
        public void Hardcore_BrawlsOutsideEarly_AndFinishesWithAWeapon()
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
                if (r.Events.Any(e => e.Type == MatchEventType.Weapon && e.Detail.StartsWith("finish"))) weaponFinish++;
                if (r.Events.Any(e => e.Type == MatchEventType.Weapon && e.Detail == "fetch")) fetched++;
                Assert.That(r.Chains, Is.EqualTo(0), $"seed {i}: no lock-up");
            }
            TestContext.WriteLine($"early {early}, weapon finish {weaponFinish}, fetched {fetched} of {n}");
            Assert.That(early, Is.GreaterThan(n * 95 / 100));
            Assert.That(weaponFinish, Is.GreaterThan(n * 98 / 100));
            Assert.That(fetched, Is.GreaterThan(n / 2));
        }
    }
}
