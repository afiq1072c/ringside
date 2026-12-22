using System.Collections.Generic;
using NUnit.Framework;
using Ringside.Career;

namespace Ringside.Tests.Career
{
    public class StableTests
    {
        static CareerManager Join(int seed)
        {
            var o = CareerTestUtil.Options(seed, 4.0);
            o.EventPolicy = e => e.Kind == CareerEventKind.StableInvite || e.Kind == CareerEventKind.StableChallenge ? 0 : e.SafeOptionIndex;
            return CareerManager.NewCareer(o);
        }

        [Test]
        public void LongCareers_JoinLeadAndGetThrownOut_WithoutBreaking()
        {
            var seen = new Dictionary<string, int> { ["STABLE_JOIN"] = 0, ["STABLE_LEAD"] = 0, ["STABLE_OUT"] = 0, ["STABLE_WAR"] = 0 };
            for (int seed = 1; seed <= 12; seed++)
            {
                var cm = Join(seed);
                int logged = 0;
                for (int w = 0; w < 700; w++)
                {
                    cm.QuickWeek();
                    var st = cm.Save.Stable;
                    for (; logged < cm.Save.History.Count; logged++)
                        if (seen.ContainsKey(cm.Save.History[logged].Type)) seen[cm.Save.History[logged].Type]++;
                    if (!st.Active) continue;
                    Assert.That(st.MemberIds, Is.Not.Empty, "seed " + seed + " week " + w);
                    Assert.That(st.MemberIds, Is.Unique);
                    Assert.That(st.MemberIds, Has.None.EqualTo(cm.Save.Rival.NpcId));
                    foreach (var id in st.RivalIds) Assert.That(st.MemberIds, Has.None.EqualTo(id));
                    Assert.That(st.PlayerLeads ? st.LeaderId == "" : st.MemberIds.Contains(st.LeaderId), Is.True, "seed " + seed + " leader");
                }
                var json = CareerTestUtil.Json.Serialize(cm.Save);
                Assert.That(CareerTestUtil.Json.Serialize(CareerTestUtil.Json.Deserialize(json)), Is.EqualTo(json));
            }
            foreach (var kv in seen) TestContext.WriteLine(kv.Key + ": " + kv.Value);
            foreach (var kv in seen) Assert.That(kv.Value, Is.GreaterThan(0), kv.Key + " never happened");
        }

        [Test]
        public void WalkingOut_EndsTheStable_AndMakesAnEnemy()
        {
            var cm = Join(3);
            CareerTestUtil.RunUntil(cm, c => c.Save.Stable.Active, 700);
            var st = cm.Save.Stable;
            Assert.That(st.Active, Is.True, "never joined");
            cm.LeaveStable();
            Assert.That(st.Active, Is.False);
            Assert.That(cm.Rivalry(st.LeaderId).FromBetrayal, Is.True);
            Assert.That(cm.Save.Partner.Active && st.MemberIds.Contains(cm.Save.Partner.NpcId), Is.False);
        }
    }
}
