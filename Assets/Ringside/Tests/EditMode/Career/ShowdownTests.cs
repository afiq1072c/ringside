using System.Linq;
using NUnit.Framework;
using Ringside.Career;
using Ringside.Sim;

namespace Ringside.Tests.Career
{
    /// <summary>THE SHOWDOWN: scheduling rules, the forced booking, one-per-rival, the script bank and save compatibility.</summary>
    public class ShowdownTests
    {
        [Test]
        public void Rules_TitleAtTier3_GrudgeAtTier3_FinalMatch()
        {
            Assert.IsTrue(ShowdownRules.Qualifies(false, true, false, false, 3, true, false, false, false), "tier 3 title match vs the rival");
            Assert.IsFalse(ShowdownRules.Qualifies(false, true, false, false, 2, true, false, false, false), "tier 2 title match alone is not enough");
            Assert.IsTrue(ShowdownRules.Qualifies(false, true, false, false, 3, false, true, false, false), "tier 3 grudge match vs the rival");
            Assert.IsFalse(ShowdownRules.Qualifies(false, true, false, false, 2, false, true, false, false), "tier 2 grudge is too early: the story ends at the Dome");
            Assert.IsTrue(ShowdownRules.Qualifies(false, true, false, false, 1, false, false, true, false), "final match vs the rival");
            Assert.IsFalse(ShowdownRules.Qualifies(false, false, false, false, 3, true, true, true, true), "not the rival");
            Assert.IsFalse(ShowdownRules.Qualifies(false, true, false, false, 3, true, false, false, false, 2), "a tier 3 title match the week you arrive is not the Showdown yet");
            Assert.IsTrue(ShowdownRules.Qualifies(false, true, false, false, 3, true, false, false, false, Balance.ShowdownMinWeeksAtTier3), "after settling in at tier 3 it counts");
            Assert.IsFalse(ShowdownRules.Qualifies(true, true, false, false, 3, true, true, true, true), "only once");
            Assert.IsFalse(ShowdownRules.Qualifies(false, true, true, false, 3, true, false, false, true), "never a tag match");
        }

        [Test]
        public void Rules_ForceOnlyWhenReadyAndCalm()
        {
            int n = Balance.ShowdownForceAfterWeeks;
            Assert.IsTrue(ShowdownRules.ShouldForce(false, 3, 3, true, n, false, false));
            Assert.IsFalse(ShowdownRules.ShouldForce(false, 3, 3, true, n - 1, false, false), "not yet");
            Assert.IsFalse(ShowdownRules.ShouldForce(false, 3, 2, true, n, false, false), "rival hasn't climbed");
            Assert.IsFalse(ShowdownRules.ShouldForce(false, 2, 3, true, n, false, false), "player not at tier 3");
            Assert.IsFalse(ShowdownRules.ShouldForce(false, 3, 3, false, n, false, false), "rival hurt");
            Assert.IsFalse(ShowdownRules.ShouldForce(false, 3, 3, true, n, true, false), "never on top of a fall");
            Assert.IsFalse(ShowdownRules.ShouldForce(false, 3, 3, true, n, false, true), "wait out the tournament");
            Assert.IsFalse(ShowdownRules.ShouldForce(true, 3, 3, true, n, false, false), "already played");
        }

        [Test]
        public void NewSave_DefaultsFalse_AndOldJsonLoads()
        {
            var s = new CareerSave();
            Assert.IsFalse(s.ShowdownPlayed);
            Assert.AreEqual(0, s.ShowdownWeeksReady);
            Assert.AreEqual(0, s.ShowdownResult);
            string json = CareerTestUtil.Json.Serialize(s);
            string old = System.Text.RegularExpressions.Regex.Replace(json, ",?\"Showdown[A-Za-z]*\":[^,}]+", "");
            Assert.IsFalse(old.Contains("Showdown"), "fields stripped to mimic an old save");
            var loaded = CareerTestUtil.Json.Deserialize(old);
            Assert.IsNotNull(loaded);
            Assert.IsFalse(loaded.ShowdownPlayed);
            Assert.AreEqual(0, loaded.ShowdownResult);
        }

        [Test]
        public void Career_PlaysExactlyOneShowdown_ByTheTimeTheRivalIsAtTier3()
        {
            var o = CareerTestUtil.Options(2024);
            o.InteractiveMatches = true;
            o.SimOverride = cfg => CareerTestUtil.Result(cfg, true);
            var cm = CareerManager.NewCareer(o);
            int flagged = 0;
            for (int w = 0; w < 3000 && flagged == 0; w++)
            {
                cm.QuickWeek();
                var pm = cm.PendingMatch;
                if (pm != null && pm.IsShowdown)
                {
                    Assert.IsTrue(pm.Config.Showdown, "the match is staged as the last fight");
                    flagged++;
                    Assert.AreEqual(cm.Rival.NpcId, pm.OpponentId, "the showdown is against the Rival");
                    Assert.IsFalse(pm.IsTag);
                    Assert.IsTrue(pm.Config.CareerMomentFlag);
                    var ctx = cm.ShowdownContextFor(pm);
                    var intro = ShowdownScript.BuildIntro(ctx);
                    Assert.That(intro.Beats.Count, Is.InRange(4, 6));
                }
            }
            Assert.AreEqual(1, flagged, "a normal career reaches the showdown (player tier " + cm.Player.Tier + ", week " + cm.Week + ")");
            cm.QuickWeek(); // resolves it
            Assert.IsTrue(cm.Save.ShowdownPlayed);
            Assert.AreEqual(1, cm.Save.ShowdownResult);
            for (int w = 0; w < 400; w++)
            {
                cm.QuickWeek();
                Assert.IsFalse(cm.PendingMatch != null && cm.PendingMatch.IsShowdown, "only once per rival");
            }
            Assert.AreEqual(1, CareerTestUtil.Logs(cm, "SHOWDOWN").Count(e => e.Detail.Contains("won")));
        }

        [Test]
        public void Career_LosingTheShowdown_IsNotPunishing_AndCareerContinues()
        {
            var o = CareerTestUtil.Options(515);
            o.SimOverride = cfg => CareerTestUtil.Result(cfg, cfg.Stakes != Stakes.Grudge || cfg.RivalryMeter < 100);
            var cm = CareerManager.NewCareer(o);
            CareerTestUtil.RunUntil(cm, c => c.Save.ShowdownPlayed, 4000);
            Assert.IsTrue(cm.Save.ShowdownPlayed, "showdown happened");
            int week = cm.Week;
            Assert.GreaterOrEqual(cm.GetAvailableActions().Count, 1);
            cm.QuickWeek();
            Assert.Greater(cm.Week, week);
        }

        [Test]
        public void Script_BankHasNoUnfilledSlots_AndIsDeterministic()
        {
            foreach (bool story in new[] { true, false })
            {
                var c = new ShowdownContext
                {
                    PlayerName = "Test Kid", RivalName = "\"Golden Boy\" Grant Sterling", RivalManager = "Silas Crane", ArenaName = "Apex Arena",
                    PromotionName = "Apex", TitleName = "World Title", Story = story, Seed = 7, IsTitleMatch = true,
                };
                var a = ShowdownScript.BuildIntro(c); var b = ShowdownScript.BuildIntro(c);
                for (int i = 0; i < a.Beats.Count; i++)
                {
                    Assert.AreEqual(a.Beats[i].Line, b.Beats[i].Line);
                    StringAssert.DoesNotContain("{", a.Beats[i].Line);
                }
                foreach (bool won in new[] { true, false })
                {
                    var e = ShowdownScript.BuildEnding(c, won);
                    StringAssert.DoesNotContain("{", e.Line + e.Footer + e.Headline);
                    Assert.IsNotEmpty(e.Line);
                }
            }
            foreach (var l in ShowdownScript.AllLines()) Assert.IsNotEmpty(l);
            Assert.AreEqual("Sterling", ShowdownScript.ShortName("\"Golden Boy\" Grant Sterling"));
        }
    }
}
