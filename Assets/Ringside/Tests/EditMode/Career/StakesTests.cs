using System.Linq;
using NUnit.Framework;
using Ringside.Career;
using Ringside.Sim;

namespace Ringside.Tests.Career
{
    public class StakesTests
    {
        static CareerManager Play(int seed, bool careless, int weeks)
        {
            var o = CareerTestUtil.Options(seed);
            o.QualityOverride = null;
            var cm = CareerManager.NewCareer(o);
            for (int i = 0; i < weeks; i++)
            {
                if (!careless || cm.PendingFall != null) { cm.QuickWeek(); continue; }
                // Never trains, never rests: takes whatever is offered.
                var offer = cm.GetAvailableActions().FirstOrDefault(a => a.Type == CareerActionType.AcceptOffer);
                if (offer != null) cm.Perform(offer); else cm.Presence();
            }
            return cm;
        }

        [Test]
        public void CarelessPlayCosts_AndCarefulPlayStillGetsThere()
        {
            const int careers = 16;
            int carefulTop = 0, carelessTop = 0, sentDown = 0;
            for (int seed = 1; seed <= careers; seed++)
            {
                var careful = Play(seed, false, 200);
                var careless = Play(seed, true, 200);
                if (careful.Player.HighestTier == Balance.MaxTier) carefulTop++;
                if (careless.Player.HighestTier == Balance.MaxTier) carelessTop++;
                sentDown += careless.Save.History.Count(e => e.Detail.Contains("Go and win somewhere smaller"));
                Assert.That(careless.GetAvailableActions(), Is.Not.Empty, "never a dead end");
            }
            TestContext.WriteLine($"reached the top: careful {carefulTop}, careless {carelessTop} of {careers}; sent down {sentDown}");
            Assert.That(carefulTop, Is.GreaterThanOrEqualTo(careers * 3 / 4));
            Assert.That(carelessTop, Is.LessThanOrEqualTo(careers / 2));
            Assert.That(sentDown, Is.GreaterThan(0));
        }

        [Test]
        public void ASeasonGoalWithADeadlineRunsFromTheFirstWeek()
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(3));
            Assert.That(cm.Season.Active, Is.True);
            Assert.That(cm.SeasonTask(), Is.Not.Empty);
            Assert.That(cm.SeasonWeeksLeft, Is.EqualTo(Balance.SeasonWeeks));
            for (int i = 0; i < 100; i++)
            {
                cm.QuickWeek();
                if (cm.Season.Active) Assert.That(cm.SeasonWeeksLeft, Is.InRange(1, Balance.SeasonWeeks));
            }
            Assert.That(cm.Season.Met + cm.Season.Missed, Is.GreaterThan(3));
        }
    }
}
