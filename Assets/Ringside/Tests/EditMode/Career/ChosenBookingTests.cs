using System.Linq;
using NUnit.Framework;
using Ringside.Career;
using Ringside.Sim;

namespace Ringside.Tests.Career
{
    public class ChosenBookingTests
    {
        /// <summary>Plays up to 40 weeks by hand: train on even weeks (if asked to), otherwise take the booking on the table.</summary>
        static CareerManager ByHand(bool train)
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(5));
            for (int i = 0; i < 40; i++)
            {
                var offer = cm.Offers.FirstOrDefault(o => o.Kind == OfferKind.Booking);
                if (offer != null && (!train || cm.Week % 2 == 1) && !cm.IsInjured) cm.AcceptOffer(offer.Id);
                else if (train && !cm.IsInjured) cm.Train(StatType.Power);
                else cm.Rest();
                while (cm.Events.Count > 0) cm.ResolveEvent(cm.Events[0].Id, cm.Events[0].SafeOptionIndex);
                if (cm.PendingFall != null) break;
            }
            return cm;
        }

        [Test]
        public void APickedBooking_PaysOff_OnlyWhenInTraining()
        {
            Assert.That(CareerTestUtil.HasLog(ByHand(true), "PICKED"), Is.True);
            Assert.That(CareerTestUtil.HasLog(ByHand(false), "PICKED"), Is.False, "never trained: nothing extra");
        }

        [Test]
        public void AQuickWeek_GetsNoPickReward()
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(5));
            for (int i = 0; i < 80; i++) cm.QuickWeek();
            Assert.That(CareerTestUtil.HasLog(cm, "PICKED"), Is.False);
        }
    }
}
