using System;
using System.Linq;
using NUnit.Framework;
using Ringside.Career;

namespace Ringside.Tests.Career
{
    public class HubTipsTests
    {
        [Test]
        public void EveryTip_IsOneShortSentence()
        {
            foreach (TipPlace place in Enum.GetValues(typeof(TipPlace)))
                for (int matches = 0; matches < HubTips.Matches; matches++)
                    foreach (int wear in new[] { 0, Balance.UiWearWarn })
                        foreach (bool lion in new[] { false, true })
                        {
                            string tip = HubTips.For(place, matches, wear, 2, lion);
                            Assert.That(tip, Is.Not.Null.And.EndsWith("."));
                            Assert.That(tip.Count(c => c == '.' || c == '!' || c == '?'), Is.EqualTo(1), tip);
                            Assert.That(tip.Length, Is.LessThanOrEqualTo(90), tip);
                        }
        }

        [Test]
        public void Tips_StopAfterTheFirstMatches_AndNeedSomethingToPointAt()
        {
            Assert.That(HubTips.For(TipPlace.Career, HubTips.Matches, 0, 2, false), Is.Null);
            Assert.That(HubTips.For(TipPlace.Booking, 1, 0, 0, false), Is.Null);
        }
    }
}
