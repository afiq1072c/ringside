using NUnit.Framework;
using Ringside.Career;
using Ringside.Sim;

namespace Ringside.Tests.Career
{
    public class StipulationBookingTests
    {
        [Test]
        public void TwoOutOfThreeFalls_IsBookedOnlyForBigMatches_AndShowsOnTheOffer()
        {
            int falls = 0, offers = 0;
            for (int seed = 1; seed <= 8; seed++)
            {
                var o = CareerTestUtil.Options(seed);
                o.InteractiveMatches = true;
                var cm = CareerManager.NewCareer(o);
                for (int w = 0; w < 500; w++)
                {
                    foreach (var offer in cm.Offers)
                        if (offer.Stipulation != MatchStipulation.Standard) { offers++; Assert.That(offer.Tier, Is.GreaterThanOrEqualTo(Balance.TwoFallsMinTier)); }
                    cm.QuickWeek();
                    var pm = cm.PendingMatch;
                    if (pm == null) continue;
                    if (pm.Config.Stipulation != MatchStipulation.Standard)
                    {
                        falls++;
                        Assert.That(pm.Config.Tier, Is.GreaterThanOrEqualTo(Balance.TwoFallsMinTier));
                        Assert.That(pm.IsTitleMatch || pm.IsGrudge, Is.True, pm.Label);
                        Assert.That(pm.IsFinalMatch || pm.IsShowdown || pm.IsTutorialMatch || pm.IsTag, Is.False, pm.Label);
                    }
                    cm.CompleteMatch(CareerTestUtil.Result(pm.Config, w % 3 != 0));
                }
            }
            Assert.That(falls, Is.GreaterThan(0));
            Assert.That(offers, Is.GreaterThan(0));
        }
    }
}
