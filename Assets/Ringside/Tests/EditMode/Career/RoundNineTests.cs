using System.Linq;
using NUnit.Framework;
using Ringside.Career;

namespace Ringside.Tests.Career
{
    public class RoundNineTests
    {
        [Test]
        public void NoStarGoalInTheBackyard_AndNoCupInTheFarewell()
        {
            int farewells = 0;
            for (int seed = 1; seed <= 12; seed++)
            {
                var cm = CareerManager.NewCareer(CareerTestUtil.Options(seed));
                for (int w = 0; w < 300; w++)
                {
                    var start = cm.GetAvailableActions().FirstOrDefault(a => a.Type == CareerActionType.StartFinalRun);
                    if (w > 150 && start != null && cm.PendingFall == null) { cm.Perform(start); farewells++; }
                    else cm.QuickWeek();
                    if (cm.Season.Active && cm.Season.Tier == 0) Assert.That(cm.Season.Kind, Is.Not.EqualTo("stars"));
                    if (cm.Save.FinalRun.Active)
                    {
                        Assert.That(cm.Save.Tournament.Active, Is.False, "seed " + seed);
                        Assert.That(cm.Save.Offers.Any(o => o.Booking == BookingKind.TournamentSlot), Is.False);
                    }
                }
            }
            Assert.That(farewells, Is.GreaterThan(3));
        }

        [Test]
        public void ATitleOfferNamesWhoeverHoldsTheBelt()
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(3));
            var t = cm.World.Titles.First(x => !x.IsTag && !x.Vacant);
            cm.Save.Offers.Add(new Offer { Id = "x", Kind = OfferKind.Booking, Booking = BookingKind.TitleShot, PromotionId = t.PromotionId, OpponentId = "nobody", OpponentName = "Old Champ", ExpiresWeek = 99 });
            cm.QuickWeek();
            var o = cm.Save.Offers.FirstOrDefault(x => x.Id == "x");
            if (o == null) Assert.Inconclusive("the offer was taken this week");
            var now = cm.World.TopTitle(t.PromotionId);
            Assert.That(o.OpponentName, Is.EqualTo(now.Vacant ? "Top contender" : now.ChampionName));
        }
    }
}
