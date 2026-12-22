using System.Collections.Generic;
using NUnit.Framework;
using Ringside.Career;

namespace Ringside.Tests.Career
{
    public class YearGoalTests
    {
        [Test]
        public void GoalsAreOffered_Chased_AndSometimesMet()
        {
            var chosen = new Dictionary<string, int>();
            var met = new Dictionary<string, int>();
            for (int seed = 1; seed <= 16; seed++)
            {
                var o = new CareerOptions { Seed = seed, Name = "Test Kid" };
                int turn = seed;
                o.EventPolicy = e => e.Kind == CareerEventKind.YearGoal ? turn++ % 2 : e.Kind == CareerEventKind.StableInvite ? 0 : e.SafeOptionIndex;
                var cm = CareerManager.NewCareer(o);
                int logged = 0;
                for (int w = 0; w < 600; w++)
                {
                    cm.QuickWeek();
                    var g = cm.Save.Goal;
                    for (; logged < cm.Save.History.Count; logged++)
                    {
                        var type = cm.Save.History[logged].Type;
                        if (type != "GOAL" && type != "GOAL_DONE") continue;
                        var tally = type == "GOAL" ? chosen : met;
                        tally.TryGetValue(g.Kind, out int n);
                        tally[g.Kind] = n + 1;
                    }
                    if (g.Active) Assert.That(g.Progress, Is.LessThan(g.Target));
                }
                var json = CareerTestUtil.Json.Serialize(cm.Save);
                Assert.That(CareerTestUtil.Json.Serialize(CareerTestUtil.Json.Deserialize(json)), Is.EqualTo(json));
            }
            foreach (var kv in chosen)
            {
                met.TryGetValue(kv.Key, out int n);
                TestContext.WriteLine("GOALRATE " + kv.Key + ": " + n + " of " + kv.Value);
            }
            Assert.That(chosen.Count, Is.GreaterThanOrEqualTo(5));
            Assert.That(met, Is.Not.Empty);
        }

        [Test]
        public void QuickWeekLeavesTheGoalForThePlayer_AndIgnoringItIsFree()
        {
            var cm = CareerManager.NewCareer(new CareerOptions { Seed = 5, Name = "Test Kid" });
            CareerTestUtil.RunUntil(cm, c => c.Save.Events.Exists(e => e.Kind == CareerEventKind.YearGoal), 900);
            Assert.That(cm.Save.Events.Exists(e => e.Kind == CareerEventKind.YearGoal), Is.True);
            int legacy = cm.Player.Legacy;
            for (int w = 0; w < 6; w++) cm.QuickWeek();
            Assert.That(cm.Save.Goal.Active, Is.False);
            Assert.That(cm.Player.Legacy, Is.GreaterThanOrEqualTo(legacy));
        }
    }
}
