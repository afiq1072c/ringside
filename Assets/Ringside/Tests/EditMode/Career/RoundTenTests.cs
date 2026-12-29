using System.Linq;
using NUnit.Framework;
using Ringside.Animation;
using Ringside.Career;
using Ringside.Sim;

namespace Ringside.Tests.Career
{
    public class RoundTenTests
    {
        [Test]
        public void NoOpponentHasThePlayersFinisher_AndALosingNewcomerGetsNoTitleMatch()
        {
            int matches = 0;
            for (int seed = 1; seed <= 16; seed++)
            {
                var o = CareerTestUtil.Options(seed);
                o.InteractiveMatches = true;
                var cm = CareerManager.NewCareer(o);
                for (int w = 0; w < 200; w++)
                {
                    if (cm.PendingMatch == null) cm.QuickWeek();
                    var pm = cm.PendingMatch;
                    if (pm == null) continue;
                    matches++;
                    var me = cm.Player.FinisherName;
                    foreach (var other in pm.Config.TeamB) Assert.That(other.FinisherName, Is.Not.EqualTo(me), "seed " + seed + " week " + w);
                    // (winning the Invitational still earns its shot, whatever the record)
                    if (cm.Player.Tier == 0 && pm.IsTitleMatch && cm.Player.TitlesWon == 0 && cm.Save.Generation == 0 && !cm.Save.History.Exists(e => e.Type == "TOURNAMENT_WIN"))
                        Assert.That(cm.Player.Wins + 1, Is.GreaterThanOrEqualTo(cm.Player.Losses), "seed " + seed + " week " + w + " " + pm.Label);
                    cm.SimulatePendingMatch();
                }
            }
            Assert.That(matches, Is.GreaterThan(500));
        }

        [Test]
        public void EveryHoldFinisherHasAHoldToShow()
        {
            foreach (var name in PresetWrestlers.HoldFinishers)
                Assert.That(ExtraMoves.HoldNamed(name), Is.Not.Null, name);
        }
    }
}
