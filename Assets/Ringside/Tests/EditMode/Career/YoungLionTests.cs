using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Ringside.Career;

namespace Ringside.Tests.Career
{
    public class YoungLionTests
    {
        static CareerManager Dojo(int seed)
        {
            var o = CareerTestUtil.Options(seed);
            o.QualityOverride = null; // the real scorer: graduation depends on it
            o.YoungLion = true;
            return CareerManager.NewCareer(o);
        }

        [Test]
        public void TheDojo_HasNoOffers_LossesCostNothing_AndAlwaysGraduates()
        {
            var weeks = new List<int>();
            int wins = 0, matches = 0;
            for (int seed = 1; seed <= 40; seed++)
            {
                var cm = Dojo(seed);
                Assert.That(cm.Offers, Is.Empty);
                while (cm.IsYoungLion)
                {
                    int pop = cm.Player.TierPopularity[0];
                    cm.QuickWeek();
                    Assert.That(cm.Week, Is.LessThanOrEqualTo(Balance.YoungLionMaxWeeks));
                    if (!cm.IsYoungLion) break;
                    Assert.That(cm.Offers, Is.Empty);
                    Assert.That(cm.Player.TierPopularity[0], Is.GreaterThanOrEqualTo(pop - 1), "a dojo loss costs no popularity");
                    Assert.That(cm.Player.Tier, Is.EqualTo(0));
                }
                weeks.Add(cm.Week);
                wins += cm.Save.YoungLion.Wins; matches += cm.Save.YoungLion.Matches;
                Assert.That(cm.Save.YoungLion.Graduated, Is.True);
                for (int w = 0; w < 4; w++) cm.QuickWeek();
                Assert.That(cm.Save.MatchHistory.Last().Label, Is.Not.EqualTo(Balance.LabelYoungLion));
            }
            weeks.Sort();
            TestContext.WriteLine($"graduation week p10/p50/p90 {weeks[4]}/{weeks[20]}/{weeks[36]}, dojo win rate {(double)wins / matches:P0}");
            Assert.That((double)wins / matches, Is.InRange(0.15, 0.42), "losing is the normal result");
            Assert.That(weeks[20], Is.InRange(Balance.YoungLionMinMatches, 32));
        }

        [Test]
        public void ACareerWithoutTheDojo_IsUntouched()
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(7));
            Assert.That(cm.IsYoungLion, Is.False);
            Assert.That(cm.Save.YoungLion.Graduated, Is.False);
            Assert.That(cm.Offers, Is.Not.Empty);
        }
    }
}
