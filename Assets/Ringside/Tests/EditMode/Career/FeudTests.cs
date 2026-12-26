using System.Linq;
using NUnit.Framework;
using Ringside.Career;
using Ringside.Sim;

namespace Ringside.Tests.Career
{
    public class FeudTests
    {
        /// <summary>A hand-played career: story scenes are seen as they come, every choice takes the last option.</summary>
        static CareerManager Play(int seed, int weeks)
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(seed));
            for (int i = 0; i < weeks; i++)
            {
                foreach (var c in cm.StoryAfterWeek()) cm.MarkStory(c);
                while (cm.PendingFall == null && cm.Events.Count > 0) cm.ResolveEvent(cm.Events[0].Id, cm.Events[0].Options.Count - 1);
                cm.QuickWeek();
                Assert.That(cm.Save.Feud.Active && cm.Save.Feud.OpponentId == cm.Rival.NpcId, Is.False, "the story's man is never drawn into a feud");
            }
            return cm;
        }

        [Test]
        public void Feuds_Open_TurnUgly_AndGetSettled()
        {
            int settled = 0, lessons = 0;
            for (int seed = 1; seed <= 5; seed++)
            {
                var cm = Play(seed, 80);
                Assert.That(CareerTestUtil.HasLog(cm, "FEUD"), Is.True, "seed " + seed);
                settled += CareerTestUtil.Logs(cm, "FEUD").Count(e => e.Detail.Contains("is over"));
                lessons += cm.Save.Feud.LessonsTaken;
                Assert.That(cm.Save.Feud.LessonsTaken, Is.LessThanOrEqualTo(Balance.FeudMaxTraits));
            }
            Assert.That(settled, Is.GreaterThanOrEqualTo(8), "about two settled feuds a career by week 80");
            Assert.That(lessons, Is.GreaterThanOrEqualTo(3), "winning them changes the wrestler");
        }

        [Test]
        public void TheDoubledArticle_IsGone()
        {
            var cm = Play(3, 150);
            Assert.That(cm.Save.History.Any(e => e.Detail.Contains("the The ")), Is.False);
        }
    }
}
