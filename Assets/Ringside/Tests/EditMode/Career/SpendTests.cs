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
    }
}
