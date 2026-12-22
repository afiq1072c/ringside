using System.Linq;
using NUnit.Framework;
using Ringside.Career;
using Ringside.Sim;

namespace Ringside.Tests.Career
{
    public class VenueBookingTests
    {
        static PendingMatch NextMatch(CareerManager cm)
        {
            for (int w = 0; w < 20 && cm.PendingMatch == null; w++) cm.QuickWeek();
            return cm.PendingMatch;
        }

        [Test]
        public void DojoAndExcursionMatches_UseTheirOwnVenues()
        {
            var o = CareerTestUtil.Options(3);
            o.InteractiveMatches = true;
            o.YoungLion = true;
            var cm = CareerManager.NewCareer(o);
            var pm = NextMatch(cm);
            Assert.That(pm.IsYoungLion, Is.True);
            Assert.That(pm.Config.Venue, Is.EqualTo(ArenaVenue.Dojo));

            while (cm.IsYoungLion) { if (cm.PendingMatch != null) cm.CompleteMatch(CareerTestUtil.Result(cm.PendingMatch.Config, false)); else cm.QuickWeek(); }
            var offer = cm.Events.First(e => e.Kind == CareerEventKind.ExcursionOffer);
            cm.ResolveEvent(offer.Id, 0);
            pm = NextMatch(cm);
            Assert.That(pm.IsExcursion, Is.True);
            Assert.That(pm.Config.Venue, Is.EqualTo(ArenaVenue.Overseas));
        }

        [Test]
        public void HomeMatches_AreInTheTierArena()
        {
            var o = CareerTestUtil.Options(3);
            o.InteractiveMatches = true;
            var cm = CareerManager.NewCareer(o);
            Assert.That(NextMatch(cm).Config.Venue, Is.EqualTo(ArenaVenue.ByTier));
        }
    }
}
