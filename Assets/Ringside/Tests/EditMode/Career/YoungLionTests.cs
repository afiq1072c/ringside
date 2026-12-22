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
            double first = 0, last = 0;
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
                var dojo = cm.Save.MatchHistory.Where(m => m.Label == Balance.LabelYoungLion || m.Label == Balance.LabelClassmate || m.Label == Balance.LabelGraduation).ToList();
                first += dojo.First().Stars; last += dojo.Last().Stars;
                Assert.That(cm.Rivalry(cm.Save.YoungLion.ClassmateId), Is.Not.Null, "the classmate leaves the dojo a rival");
                wins += cm.Save.YoungLion.Wins; matches += cm.Save.YoungLion.Matches;
                Assert.That(cm.Save.YoungLion.Graduated, Is.True);
                for (int w = 0; w < 4; w++) cm.QuickWeek();
                Assert.That(cm.Save.MatchHistory.Last().Label, Is.Not.EqualTo(Balance.LabelYoungLion));
            }
            weeks.Sort();
            TestContext.WriteLine($"graduation week p10/p50/p90 {weeks[4]}/{weeks[20]}/{weeks[36]}, dojo win rate {(double)wins / matches:P0}");
            Assert.That((double)wins / matches, Is.InRange(0.15, 0.55), "losing is the normal result against the seniors");
            Assert.That(last, Is.GreaterThan(first + 0.5 * 40), "the last dojo night is clearly better than the first");
            Assert.That(weeks[20], Is.InRange(Balance.YoungLionMatches - 1, Balance.YoungLionMaxWeeks));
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
