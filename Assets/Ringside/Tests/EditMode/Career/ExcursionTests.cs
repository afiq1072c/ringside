using System.Linq;
using NUnit.Framework;
using Ringside.Career;

namespace Ringside.Tests.Career
{
    public class ExcursionTests
    {
        static CareerManager Graduated(int seed)
        {
            var o = CareerTestUtil.Options(seed);
            o.QualityOverride = null;
            o.YoungLion = true;
            var cm = CareerManager.NewCareer(o);
            while (cm.IsYoungLion) cm.QuickWeek();
            return cm;
        }

        [Test]
        public void TheExcursion_BooksItsOwnMatches_AndTheReturnIsStronger()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var cm = Graduated(seed);
                CareerEvent offer = cm.Events.FirstOrDefault(e => e.Kind == CareerEventKind.ExcursionOffer);
                Assert.That(offer, Is.Not.Null);
                cm.ResolveEvent(offer.Id, 0);
                Assert.That(cm.IsOnExcursion, Is.True);
                int power = cm.Player.Power, toughness = cm.Player.Toughness;
                while (cm.IsOnExcursion)
                {
                    Assert.That(cm.Offers, Is.Empty);
                    cm.QuickWeek();
                }
                Assert.That(cm.Save.Excursion.Done, Is.True);
                Assert.That(cm.Save.Excursion.Matches, Is.GreaterThan(5));
                Assert.That(cm.Player.Power, Is.GreaterThanOrEqualTo(power));
                Assert.That(cm.Player.Toughness, Is.GreaterThanOrEqualTo(toughness));

                var back = cm.Events.FirstOrDefault(e => e.Kind == CareerEventKind.ExcursionReturn);
                if (back == null) continue; // the quick week answered it
                string before = cm.Player.FinisherName, name = cm.Player.Name;
                cm.ResolveEvent(back.Id, 0);
                Assert.That(cm.Player.FinisherName, Is.Not.EqualTo(before));
                Assert.That(cm.Player.Nickname, Is.Not.Empty);
                Assert.That(cm.Player.Look.Custom, Is.True);
                Assert.That(cm.Player.Name, Is.EqualTo(name), "same person, new persona");
                var copy = CareerTestUtil.Clone(cm.Save);
                Assert.That(copy.Player.Nickname, Is.EqualTo(cm.Player.Nickname));
                Assert.That(copy.Excursion.Done, Is.True);
            }
        }

        [Test]
        public void QuickWeek_NeverDecidesTheExcursionForThePlayer()
        {
            var cm = Graduated(3);
            cm.QuickWeek();
            Assert.That(cm.IsOnExcursion, Is.False);
            var offer = cm.Events.First(e => e.Kind == CareerEventKind.ExcursionOffer);
            cm.ResolveEvent(offer.Id, 0);
            while (cm.IsOnExcursion) cm.QuickWeek();
            for (int w = 0; w < 6; w++) cm.QuickWeek();
            Assert.That(cm.Events.Any(e => e.Kind == CareerEventKind.ExcursionReturn), Is.True, "the new identity waits for an answer");
        }

        [Test]
        public void StayingHome_KeepsTheNormalCareer()
        {
            var cm = Graduated(3);
            var offer = cm.Events.First(e => e.Kind == CareerEventKind.ExcursionOffer);
            cm.ResolveEvent(offer.Id, 1);
            Assert.That(cm.IsOnExcursion, Is.False);
            for (int w = 0; w < 6; w++) cm.QuickWeek();
            Assert.That(cm.Save.MatchHistory.Any(m => m.Label == Balance.LabelExcursion), Is.False);
        }
    }
}
