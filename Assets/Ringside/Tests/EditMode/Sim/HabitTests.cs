using System.Linq;
using NUnit.Framework;
using Ringside.Sim;

namespace Ringside.Tests
{
    public class HabitTests
    {
        static int Count(int[] picks, params string[] names)
        {
            int n = 0;
            for (int seed = 1; seed <= 300; seed++)
            {
                var me = WrestlerSnapshot.Uniform("Me A", 50);
                me.Habits = picks;
                var r = new MatchSimulator(MatchConfig.Singles(me, WrestlerSnapshot.Uniform("Opp B", 50), 1, seed)).RunToEnd();
                n += r.Events.Count(e => e.Type == MatchEventType.Move && e.Actor == 0 && names.Contains(e.MoveName));
            }
            return n;
        }

        [Test]
        public void APick_ShowsInWhatHeDoes()
        {
            var names = new[] { "Punch", "Forearm", "Kick", "Corner Chops" };
            Assert.That(Count(new[] { 0, 1, 0 }, names), Is.GreaterThan(Count(null, names) * 1.05));
        }

        [Test]
        public void HisOwnWay_PlaysExactlyAsNoPick()
        {
            var a = WrestlerSnapshot.Uniform("Me A", 50);
            var b = WrestlerSnapshot.Uniform("Me A", 50);
            b.Habits = new[] { 0, 0, 0 };
            var opp = WrestlerSnapshot.Uniform("Opp B", 50);
            var x = new MatchSimulator(MatchConfig.Singles(a, opp, 1, 5)).RunToEnd();
            var y = new MatchSimulator(MatchConfig.Singles(b, opp, 1, 5)).RunToEnd();
            Assert.That(y.Events.Select(e => e.Type + e.MoveName), Is.EqualTo(x.Events.Select(e => e.Type + e.MoveName)));
        }

        [Test]
        public void EveryChoice_HasANameAndSaysWhatYouWillSee()
        {
            foreach (var set in Habits.Options)
                foreach (var h in set)
                {
                    Assert.That(h.Name, Is.Not.Empty);
                    Assert.That(h.Sight, Is.Not.Empty);
                }
        }
    }
}
