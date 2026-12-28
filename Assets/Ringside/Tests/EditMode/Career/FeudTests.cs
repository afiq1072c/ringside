using System.Linq;
using NUnit.Framework;
using Ringside.Career;
using Ringside.Sim;

namespace Ringside.Tests.Career
{
    public class FeudTests
    {
        static void Advance(CareerManager cm)
        {
            foreach (var c in cm.StoryAfterWeek()) cm.MarkStory(c);
            var beat = cm.StoryBeatNow();
            if (beat != null) cm.MarkBeat(beat, beat.Answers.Length == 0 ? -1 : 0);
            while (cm.PendingFall == null && cm.Events.Count > 0) cm.ResolveEvent(cm.Events[0].Id, cm.Events[0].Options.Count - 1);
            cm.QuickWeek();
        }

        /// <summary>A hand-played career: story scenes are seen as they come, every choice takes the last option.</summary>
        static CareerManager Play(int seed, int weeks)
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(seed));
            for (int i = 0; i < weeks; i++)
            {
                Advance(cm);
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
        public void ABeatenExile_StaysGone_EvenAsPartOfAnEnemyStable()
        {
            var exiled = 0;
            for (int seed = 1; seed <= 40 && exiled < 3; seed++)
            {
                var cm = CareerManager.NewCareer(CareerTestUtil.Options(seed));
                string gone = null, company = null;
                for (int i = 0; i < 120; i++)
                {
                    foreach (var c in cm.StoryAfterWeek()) cm.MarkStory(c);
                    var beat = cm.StoryBeatNow();
                    if (beat != null) cm.MarkBeat(beat, beat.Answers.Length == 0 ? -1 : 0);
                    while (cm.PendingFall == null && cm.Events.Count > 0) cm.ResolveEvent(cm.Events[0].Id, cm.Events[0].Options.Count - 1);
                    bool wasOn = cm.Save.Feud.Active && cm.Save.Feud.Stakes == 2;
                    string who = cm.Save.Feud.OpponentId, at = cm.Save.HomePromotionId;
                    int wins = cm.Save.Feud.Wins;
                    // Put the foe in the enemy stable, which drags its members along wherever the player works.
                    var stable = cm.Save.Stable;
                    if (wasOn && !stable.RivalIds.Contains(who)) { stable.Active = true; stable.Standing = 80; stable.JoinedWeek = cm.Save.Week; stable.RivalIds.Add(who); }
                    cm.QuickWeek();
                    if (gone == null && wasOn && !cm.Save.Feud.Active && cm.Save.Feud.Wins > wins) { gone = who; company = at; exiled++; }
                    // Only while the player stays put: follow them elsewhere and a later feud can send them back.
                    if (gone != null && cm.Save.HomePromotionId != company) break;
                    if (gone != null) Assert.That(cm.Save.World.Npc(gone).PromotionId, Is.Not.EqualTo(company), "seed " + seed + " week " + cm.Save.Week);
                }
            }
            Assert.That(exiled, Is.GreaterThan(0), "some career wins a loser-leaves match");
        }

        [Test]
        public void AStableWar_AndTheMic_DoNotRepeatThemselves()
        {
            for (int seed = 1; seed <= 12; seed++)
            {
                var cm = Play(seed, 120);
                var tags = cm.Save.MatchHistory.Where(m => m.Kind == MatchKind.Tag && !m.Label.Contains("Title")).ToList();
                foreach (var m in tags)
                    Assert.That(tags.Count(o => o.OpponentId == m.OpponentId && o.Week >= m.Week && o.Week < m.Week + Balance.OpponentMeetingsWindow),
                        Is.LessThanOrEqualTo(Balance.OpponentMeetingsLimit + 1), "seed " + seed + " " + m.OpponentId);
                var calls = CareerTestUtil.Logs(cm, "RIVALRY").Where(e => e.Detail.StartsWith("You called out")).ToList();
                foreach (var c in calls)
                {
                    string name = c.Detail.Substring(0, c.Detail.IndexOf(" on the mic"));
                    Assert.That(calls.Count(o => o.Detail.StartsWith(name + " on the mic") && o.Week >= c.Week && o.Week < c.Week + Balance.CalloutLogWeeks && !o.Detail.Contains(Balance.RivalryMax + " of")),
                        Is.LessThanOrEqualTo(1), "seed " + seed + " " + name);
                }
            }
        }

        [Test]
        public void ARivalFollowsYouUp_InsteadOfTheFeudGoingCold()
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(1));
            for (int i = 0; i < 100 && !cm.Save.Feud.Active; i++) Advance(cm);
            Assert.That(cm.Save.Feud.Active, Is.True);
            string foe = cm.Save.Feud.OpponentId;
            var next = PresetWrestlers.PromotionsAt(cm.Save.Player.Tier + 1)[0];
            cm.Save.Player.Tier = next.Tier;
            cm.Save.HomePromotionId = next.Id;
            // a deal with the new company, or an old one that ends this week sends the player down again
            cm.Save.Contract = new Contract { Active = true, PromotionId = next.Id, Tier = next.Tier, WeeksTotal = 30, WeeksRemaining = 30, StartWeek = cm.Week };
            Advance(cm);
            Assert.That(cm.Save.World.Npc(foe).PromotionId, Is.EqualTo(cm.Save.HomePromotionId));
            Assert.That(CareerTestUtil.HasLog(cm, "FEUD", "goes cold"), Is.False);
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
