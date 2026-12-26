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
                var beat = cm.StoryBeatNow();
                if (beat != null) cm.MarkBeat(beat, beat.Answers.Length == 0 ? -1 : 0);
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
        public void TheStakesAreAlwaysNamed_BeforeTheBlowOff()
        {
            for (int seed = 1; seed <= 5; seed++)
            {
                var cm = Play(seed, 100);
                int blowOffs = CareerTestUtil.Logs(cm, "FEUD").Count(e => e.Detail.StartsWith("Tonight it ends"));
                int named = cm.Save.History.Count(e => e.Type == "EVENT_CHOICE" && e.Detail.StartsWith("Name the stakes"));
                Assert.That(named, Is.GreaterThanOrEqualTo(blowOffs), "seed " + seed);
            }
        }

        [Test]
        public void NoShowIsPlain_AndRefusalsAreRemembered()
        {
            var cm = Play(2, 120); // takes the last option every time: walks away, stays on their own
            Assert.That(cm.Save.MatchHistory.Any(m => m.Label == "Weekly show"), Is.False);
            Assert.That(CareerTestUtil.HasLog(cm, "SHOW"), Is.True, "what rode on a show gets paid");
        }

        [Test]
        public void TheDoubledArticle_IsGone()
        {
            var cm = Play(3, 150);
            Assert.That(cm.Save.History.Any(e => e.Detail.Contains("the The ")), Is.False);
        }
    }
}
