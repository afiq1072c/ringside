using System.Linq;
using NUnit.Framework;
using Ringside.Sim;

namespace Ringside.Tests
{
    /// <summary>The tag partner breaking up a winning pin or hold.</summary>
    public class PinSaveTests
    {
        static MatchConfig Tag(int i) => MatchConfig.Tag(
            WrestlerSnapshot.Uniform("A", 45 + (i * 37) % 46, (Archetype)(i % 4)), WrestlerSnapshot.Uniform("A2", 60),
            WrestlerSnapshot.Uniform("B", 45 + (i * 53) % 46, (Archetype)((i / 4) % 4)), WrestlerSnapshot.Uniform("B2", 60), i % 4, 70000 + i);

        [Test]
        public void Saves_AreARareBigMoment_OnceAMatch_AndTheMatchGoesOn()
        {
            const int n = 600;
            int saved = 0, cutOff = 0;
            for (int i = 0; i < n; i++)
            {
                var r = new MatchSimulator(Tag(i)).RunToEnd();
                var saves = r.Events.Where(e => e.Type == MatchEventType.PinSave).ToList();
                Assert.That(saves.Count, Is.LessThanOrEqualTo(1), $"seed {i}");
                if (saves.Count == 0) continue;
                var s = saves[0];
                int pinnerTeam = MatchSimulator.TeamOf(s.Target);
                Assert.That(MatchSimulator.TeamOf(s.Actor), Is.Not.EqualTo(pinnerTeam), $"seed {i}: the save comes from the other side");
                Assert.That(MatchSimulator.TeamOf((int)s.Value), Is.EqualTo(pinnerTeam), $"seed {i}");
                Assert.That((int)s.Value, Is.Not.EqualTo(s.Target), $"seed {i}: the pinner's partner does the cutting off");
                bool finishedThatTick = r.Events.Any(e => e.Tick == s.Tick && (e.Type == MatchEventType.Pin || e.Type == MatchEventType.Submission));
                if (s.Detail == MatchSimulator.PinSaveCutOff) { cutOff++; Assert.That(finishedThatTick, $"seed {i}: a stopped save still ends it"); }
                else { saved++; Assert.That(finishedThatTick, Is.False, $"seed {i}"); Assert.That(r.Ticks, Is.GreaterThan(s.Tick), $"seed {i}"); }
            }
            TestContext.WriteLine($"saved {saved}/{n}, cut off {cutOff}/{n}");
            Assert.That(saved, Is.InRange(n / 10, n * 3 / 10));
            Assert.That(cutOff, Is.InRange(n / 40, n / 5));
        }

        [Test]
        public void Singles_NeverHaveASave()
        {
            for (int i = 0; i < 100; i++)
            {
                var c = MatchConfig.Singles(WrestlerSnapshot.Uniform("A", 60), WrestlerSnapshot.Uniform("B", 60), i % 4, i);
                Assert.That(new MatchSimulator(c).RunToEnd().Events.Any(e => e.Type == MatchEventType.PinSave), Is.False);
            }
        }
    }
}
