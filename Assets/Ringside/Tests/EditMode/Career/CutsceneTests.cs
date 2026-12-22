using System.Collections.Generic;
using NUnit.Framework;
using Ringside.Career;
using Ringside.Sim;

namespace Ringside.Tests.Career
{
    public class CutsceneTests
    {
        static readonly string[] Rival = { "rival_face_off" };

        [Test]
        public void AMomentCoolsDownWhicheverTakeItUses()
        {
            var seen = new List<SceneStamp>();
            CutsceneCooldowns.Note(seen, "rival_face_off", 10);
            foreach (var take in new[] { "rival_face_off", "rival_ambush", "rival_ring" })
            {
                Assert.IsFalse(CutsceneCooldowns.Ready(seen, take, 11), take);
                Assert.IsFalse(CutsceneCooldowns.Ready(seen, take, 9 + Balance.CutsceneCooldownWeeks), take);
                Assert.IsTrue(CutsceneCooldowns.Ready(seen, take, 10 + Balance.CutsceneCooldownWeeks), take);
            }
            Assert.IsTrue(CutsceneCooldowns.Ready(seen, "injury", 11));
            Assert.IsTrue(CutsceneCooldowns.Ready(seen, "rival_face_off", 2), "a new generation starts fresh");
        }

        [Test]
        public void OneScenePerWeekAndTheNextInLineWhenTheFirstIsCooling()
        {
            var seen = new List<SceneStamp>();
            var week = new[] { "rival_ring", "breakthrough" };
            Assert.AreEqual(0, CutsceneCooldowns.Pick(seen, week, 5, false));
            CutsceneCooldowns.Note(seen, week[0], 5);
            Assert.AreEqual(1, CutsceneCooldowns.Pick(seen, week, 6, false));
            Assert.AreEqual(-1, CutsceneCooldowns.Pick(seen, Rival, 6, false));
        }

        [Test]
        public void AStoryChapterReplacesEverythingButTheFarewell()
        {
            var seen = new List<SceneStamp>();
            Assert.AreEqual(-1, CutsceneCooldowns.Pick(seen, Rival, 5, true));
            Assert.AreEqual(1, CutsceneCooldowns.Pick(seen, new[] { "title_loss", "farewell" }, 5, true));
        }

        [Test]
        public void TheMatchRecordKeepsTheLookThePlayerWore()
        {
            var options = CareerTestUtil.Options(3);
            options.Look = new LookChoice { Custom = true, Skin = 2, Primary = 0, Head = 0, Body = 3 };
            options.InteractiveMatches = true;
            var cm = CareerManager.NewCareer(options);
            cm.Train(StatType.Power);
            var pm = cm.PendingMatch;
            Assert.IsNotNull(pm);
            cm.CompleteMatch(CareerTestUtil.Result(pm.Config, true));
            var rec = CareerTestUtil.Clone(cm.Save).MatchHistory[0];
            Assert.IsTrue(rec.HasPlayerLook);

            cm.Player.Look.Primary = 4; // a new look later doesn't repaint old matches
            Assert.IsTrue(cm.TryReplayLook(rec, out var look, out _));
            Assert.AreEqual(0, look.Primary);
            Assert.AreEqual(3, look.Body);

            rec.HasPlayerLook = false; // an older save: the same wrestler's look today
            Assert.IsTrue(cm.TryReplayLook(rec, out look, out _));
            Assert.AreEqual(4, look.Primary);
            rec.PlayerName = "Somebody Else";
            Assert.IsFalse(cm.TryReplayLook(rec, out _, out _));
        }
    }
}
