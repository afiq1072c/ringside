using NUnit.Framework;
using Ringside.Career;
using Ringside.Sim;

namespace Ringside.Tests.Career
{
    public class SpendTests
    {
        [Test]
        public void MoneyBuysRecoveryAndBetterTraining_WithoutTakingAWeek()
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(5));
            cm.Player.Money = 0;
            cm.Player.Wear = 50;
            Assert.That(cm.HirePhysio(), Is.False);
            Assert.That(cm.HireCoach(), Is.False);

            cm.Player.Money = 100000;
            int week = cm.Week, normal = cm.ProjectTraining(StatType.Power, 1);
            Assert.That(cm.HirePhysio(), Is.True);
            Assert.That(cm.Player.Wear, Is.EqualTo(50 - Balance.PhysioWearRelief));
            Assert.That(cm.HirePhysio(), Is.False, "once every few weeks");
            Assert.That(cm.HireCoach(), Is.True);
            Assert.That(cm.HireCoach(), Is.False, "one coach at a time");
            Assert.That(cm.ProjectTraining(StatType.Power, 1), Is.GreaterThan(normal));
            Assert.That(CareerManager.TrainCap(cm.Save), Is.EqualTo(Balance.TrainStatCap[0] + Balance.CoachCapBonus));
            Assert.That(cm.Week, Is.EqualTo(week));
            Assert.That(cm.Player.Money, Is.LessThan(100000));
        }
        [Test]
        public void TheBigBuys_AreBoughtOnce_AndDoWhatTheySay()
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(5));
            cm.Player.Money = 1000;
            Assert.That(cm.Buy(Purchase.GymKit), Is.False);

            cm.Player.Money = 200000;
            int week = cm.Week, normal = cm.ProjectTraining(StatType.Power, 1);
            foreach (Purchase what in System.Enum.GetValues(typeof(Purchase)))
            {
                Assert.That(cm.PurchaseEffect(what).Length, Is.LessThan(60));
                Assert.That(cm.Buy(what), Is.True, what.ToString());
                Assert.That(cm.Owns(what), Is.True);
                Assert.That(cm.Buy(what), Is.False, "once");
            }
            Assert.That(cm.Player.Money, Is.EqualTo(200000 - Balance.GymKitCost - Balance.IceBathCost - Balance.EntranceCost));
            Assert.That(cm.ProjectTraining(StatType.Power, 1), Is.GreaterThan(normal));
            Assert.That(cm.Week, Is.EqualTo(week), "shopping takes no week");
        }
        [Test]
        public void TheSchool_OpensAtTheTop_GrowsInSteps_AndSendsOutGraduates()
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(5));
            cm.Player.Money = 2000000;
            Assert.That(cm.BuySchool(), Is.False, "nobody knows your name yet");
            cm.Player.HighestTier = Balance.MaxTier;
            for (int step = 1; step <= CareerManager.SchoolSteps; step++)
            {
                Assert.That(CareerManager.SchoolStepEffect(step).Length, Is.LessThan(64));
                Assert.That(cm.BuySchool(), Is.True);
                Assert.That(cm.SchoolLevel, Is.EqualTo(step));
            }
            Assert.That(cm.BuySchool(), Is.False);
            int before = cm.Player.Money;
            for (int w = 0; w < 120; w++)
            {
                while (cm.PendingFall == null && cm.Events.Count > 0) cm.ResolveEvent(cm.Events[0].Id, 0);
                cm.QuickWeek();
            }
            Assert.That(cm.SchoolGraduates.Count, Is.EqualTo(2));
            Assert.That(CareerTestUtil.HasLog(cm, "SCHOOL", "graduates"), Is.True);
        }

        [Test]
        public void SeasonGoals_NeverAskTheSameThingTwiceRunning()
        {
            for (int seed = 1; seed <= 12; seed++)
            {
                var cm = CareerManager.NewCareer(CareerTestUtil.Options(seed));
                string last = "";
                for (int w = 0; w < 150; w++)
                {
                    int number = cm.Season.Number;
                    while (cm.PendingFall == null && cm.Events.Count > 0) cm.ResolveEvent(cm.Events[0].Id, 0);
                    cm.QuickWeek();
                    if (cm.Season.Number == number) continue;
                    if (cm.Season.Number == number + 1) Assert.That(cm.Season.Kind, Is.Not.EqualTo(last), "seed " + seed + " week " + cm.Week);
                    last = cm.Season.Kind;
                }
            }
        }
    }
}
