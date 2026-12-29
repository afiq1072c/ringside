using System.Linq;
using NUnit.Framework;
using Ringside.Career;
using Ringside.World;

namespace Ringside.Tests.Career
{
    public class TurnoverTests
    {
        [Test]
        public void TheTopCompany_KeepsGettingNewFaces_AndKeepsWhoItNeeds()
        {
            int beaten = 0, gone = 0;
            for (int seed = 1; seed <= 6; seed++)
            {
                var cm = CareerManager.NewCareer(CareerTestUtil.Options(seed));
                var top = PresetWrestlers.PromotionsAt(Balance.MaxTier)[0];
                for (int w = 0; w < 120; w++) cm.QuickWeek();
                var before = cm.World.RosterOf(top.Id).Select(n => n.Id).ToList();
                for (int w = 0; w < 156; w++)
                {
                    cm.QuickWeek();
                    foreach (var t in cm.World.Titles.Where(t => !t.Vacant && !t.ChampionIsPlayer && t.PromotionId == top.Id))
                        Assert.That(cm.World.Npc(t.ChampionId).Retired, Is.False, "a champion never just vanishes, seed " + seed);
                }
                var after = cm.World.RosterOf(top.Id).Select(n => n.Id).ToList();
                Assert.That(after.Except(before).Count(), Is.GreaterThanOrEqualTo(4), "seed " + seed);
                Assert.That(after.Count, Is.InRange(Balance.RosterPerPromotion, Balance.TopRosterSize + 3), "seed " + seed);
                Assert.That(cm.World.Npc(cm.Save.Rival.NpcId), Is.Not.Null);
                gone += before.Except(after).Count();
                beaten += after.Except(before).Count(id => cm.Save.MatchHistory.Any(m => m.OpponentId == id && m.Won && m.Tier < Balance.MaxTier));
            }
            Assert.That(gone, Is.GreaterThan(12));
            Assert.That(beaten, Is.GreaterThan(6));
        }
    }
}
