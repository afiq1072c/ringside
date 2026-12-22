using System;
using System.Linq;
using NUnit.Framework;
using Ringside.Career;
using Ringside.Sim;

namespace Ringside.Tests.Career
{
    public class CapTests
    {
        static readonly Archetype[] Types = (Archetype[])Enum.GetValues(typeof(Archetype));
        static readonly StatType[] Stats = (StatType[])Enum.GetValues(typeof(StatType));

        [Test]
        public void TypesEndDifferent_AndGiveUpTheSameAmount()
        {
            var rows = Types.Select(a => Stats.Select(s => Balance.ArchetypeCap(Balance.MaxTier, (int)a, (int)s)).ToArray()).ToArray();
            Assert.That(rows.Select(r => string.Join(",", r)).Distinct().Count(), Is.EqualTo(Types.Length));
            Assert.That(rows.Select(r => r.Sum()).Distinct().Count(), Is.EqualTo(1));
            foreach (var a in Types)
                foreach (var s in Stats)
                    Assert.That(Balance.ArchetypeCap(0, (int)a, (int)s), Is.EqualTo(Balance.TrainStatCap[0]), "the start is unchanged");
        }

        [Test]
        public void AnOldSaveAboveItsCap_KeepsTheStat_AndTrainingDoesNotLowerIt()
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(5));
            cm.Player.Stamina = 95;
            Assert.That(cm.ProjectTraining(StatType.Stamina, 4), Is.EqualTo(0));
            cm.Train(StatType.Stamina);
            Assert.That(cm.Player.Stamina, Is.EqualTo(95));
        }
    }
}
