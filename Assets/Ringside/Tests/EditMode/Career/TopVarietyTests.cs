using System.Linq;
using NUnit.Framework;
using Ringside.Career;
using Ringside.Sim;

namespace Ringside.Tests.Career
{
    public class TopVarietyTests
    {
        [Test]
        public void AtTheTop_NobodyIsScouted_AndOldRivalsReturnAboutTwiceAYear()
        {
            int sellOuts = 0, atTop = 0;
            for (int seed = 1; seed <= 8; seed++)
            {
                var cm = CareerManager.NewCareer(CareerTestUtil.Options(seed));
                for (int w = 0; w < 300; w++)
                {
                    int tier = cm.Player.Tier, n = cm.Save.MatchHistory.Count;
                    bool champion = !string.IsNullOrEmpty(cm.Save.CurrentTitleId);
                    cm.QuickWeek();
                    Assert.That(cm.WeeksAtTop > 0, Is.LessThanOrEqualTo(cm.Player.Tier == Balance.MaxTier));
                    foreach (var m in cm.Save.MatchHistory.Skip(n))
                    {
                        if (m.Tier < Balance.MaxTier && !champion) continue;
                        atTop++;
                        if (tier == Balance.MaxTier) Assert.That(m.Label, Is.Not.EqualTo("A scout is watching").And.Not.EqualTo("Main event try-out"), "seed " + seed + " week " + m.Week);
                        if (m.Label == "Sell-out night") sellOuts++;
                    }
                }
                var rematches = cm.Save.MatchHistory.Where(m => m.Label == "Old rival rematch").Select(m => m.Week).ToList();
                for (int i = 1; i < rematches.Count; i++)
                    Assert.That(rematches[i] - rematches[i - 1], Is.GreaterThanOrEqualTo(Balance.OldRivalGapWeeks - Balance.OfferExpiryMaxWeeks), "seed " + seed);
            }
            Assert.That(atTop, Is.GreaterThan(300));
            Assert.That(sellOuts, Is.GreaterThan(10));
        }
    }
}
