using System.Collections.Generic;
using NUnit.Framework;
using Ringside.Career;
using Ringside.Sim;

namespace Ringside.Tests.Career
{
    public class StipulationBookingTests
    {
        [Test]
        public void SpecialRules_AreBookedOnlyWhereTheyBelong_AndShowOnTheOffer()
        {
            var seen = new HashSet<MatchStipulation>();
            int offers = 0;
            for (int seed = 1; seed <= 12; seed++)
            {
                var o = CareerTestUtil.Options(seed);
                o.InteractiveMatches = true;
                var cm = CareerManager.NewCareer(o);
                for (int w = 0; w < 500; w++)
                {
                    foreach (var offer in cm.Offers)
                        if (offer.Stipulation != MatchStipulation.Standard) offers++;
                    cm.QuickWeek();
                    var pm = cm.PendingMatch;
                    if (pm == null) continue;
                    var rules = pm.Config.Stipulation;
                    if (rules != MatchStipulation.Standard)
                    {
                        seen.Add(rules);
                        Assert.That(pm.IsFinalMatch || pm.IsShowdown || pm.IsTutorialMatch || pm.IsTag, Is.False, pm.Label);
                        if (rules == MatchStipulation.TwoOutOfThreeFalls)
                            Assert.That(pm.Config.Tier >= Balance.TwoFallsMinTier && (pm.IsTitleMatch || pm.IsGrudge), Is.True, pm.Label);
                        if (rules == MatchStipulation.IronMan)
                            Assert.That(pm.Config.Tier >= Balance.IronManMinTier && pm.IsTitleMatch, Is.True, pm.Label);
                        if (rules == MatchStipulation.Hardcore)
                            Assert.That(pm.IsGrudge || pm.Label == Balance.LabelRevenge, Is.True, pm.Label);
                    }
                    cm.CompleteMatch(CareerTestUtil.Result(pm.Config, w % 3 != 0));
                }
            }
            Assert.That(seen.Count, Is.EqualTo(3), "two falls, hardcore and iron man all get booked");
            Assert.That(offers, Is.GreaterThan(0));
        }
    }
}
