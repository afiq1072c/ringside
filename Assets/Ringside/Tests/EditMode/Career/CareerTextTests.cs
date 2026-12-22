using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Ringside.Career;

namespace Ringside.Tests.Career
{
    public class CareerTextTests
    {
        [Test]
        public void EventLines_DoNotComeRoundSoon_AndReadCleanly()
        {
            for (int seed = 1; seed <= 6; seed++)
            {
                var o = CareerTestUtil.Options(seed);
                var seen = new List<string>();
                o.EventPolicy = e => { if (e.Kind == CareerEventKind.Flavor || e.Kind == CareerEventKind.PromoterDinner) seen.Add(e.Text); return e.SafeOptionIndex; };
                var cm = CareerManager.NewCareer(o);
                for (int w = 0; w < 300; w++) cm.QuickWeek();
                Assert.That(seen.Count, Is.GreaterThan(30));
                foreach (var t in seen)
                {
                    Assert.That(t, Does.Not.Contain("{"));
                    Assert.That(t, Does.Not.Contain("\"\""), "an empty quote");
                }
                // the same template cannot return within a handful of events of its own kind
                var gaps = seen.Select((t, i) => (t, i)).GroupBy(x => x.t).SelectMany(g => g.Zip(g.Skip(1), (a, b) => b.i - a.i)).ToList();
                Assert.That(gaps.Count == 0 || gaps.Min() > 8, Is.True, "a line repeated after " + (gaps.Count == 0 ? 0 : gaps.Min()));
                foreach (var n in cm.Save.World.News) Assert.That(n.Headline, Does.Not.Contain("the vacancy's"));
            }
        }
    }
}
