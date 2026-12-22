using System.Collections.Generic;
using NUnit.Framework;
using Ringside.Animation.Pixel;
using Ringside.Sim;

namespace Ringside.Tests.Animation
{
    /// <summary>The pre-match screen's pictures and measures (FightPosterArt / FightPosterLayout).</summary>
    public class FightPosterTests
    {
        static MatchConfig Config(MatchStipulation rules = MatchStipulation.Standard, Stakes stakes = Stakes.Standard) =>
            new MatchConfig { Stipulation = rules, Stakes = stakes, TeamA = { WrestlerSnapshot.Uniform("A", 50) }, TeamB = { WrestlerSnapshot.Uniform("B", 60) } };

        [Test]
        public void HeadlineNamesTheMatchType()
        {
            Assert.AreEqual("SINGLES MATCH", FightPosterLayout.Headline(Config(), null));
            Assert.AreEqual("HARDCORE GRUDGE MATCH", FightPosterLayout.Headline(Config(MatchStipulation.Hardcore, Stakes.Grudge), null));
            Assert.AreEqual("IRON MAN MATCH", FightPosterLayout.Headline(Config(MatchStipulation.IronMan), null));
            Assert.AreEqual("2 OUT OF 3 FALLS", FightPosterLayout.Headline(Config(MatchStipulation.TwoOutOfThreeFalls), null));
            Assert.AreEqual("DREAM MATCH", FightPosterLayout.Headline(Config(), "DREAM MATCH"));
        }

        [Test]
        public void LongNamesBreakAndFit()
        {
            CollectionAssert.AreEqual(new[] { "THE MAGNIFICENT", "BARTHOLOMEW KINGS" }, FightPosterLayout.NameLines(new[] { "The Magnificent Bartholomew Kings" }));
            CollectionAssert.AreEqual(new[] { "DANNY VEGA" }, FightPosterLayout.NameLines(new[] { "Danny Vega" }));
            CollectionAssert.AreEqual(new[] { "ANN", "& BO" }, FightPosterLayout.NameLines(new[] { "Ann", "Bo" }));
            foreach (var names in new[] { new[] { new string('W', 32) }, new[] { "Al" }, new[] { "The Magnificent Bartholomew Kings", "Bo" } })
            {
                var lines = FightPosterLayout.NameLines(names);
                int size = FightPosterLayout.NameSize(lines);
                foreach (var l in lines) Assert.LessOrEqual(l.Length * size * 0.42f, FightPosterLayout.NameWidth + 1, l);
                Assert.GreaterOrEqual(size, 34);
            }
        }

        [Test]
        public void TagRowsShowTheTeamAverage()
        {
            var cfg = Config();
            cfg.TeamA.Add(WrestlerSnapshot.Uniform("A2", 61));
            cfg.TeamB.Add(WrestlerSnapshot.Uniform("B2", 60));
            var rows = FightPosterLayout.Rows(cfg);
            Assert.AreEqual(5, rows.Count);
            Assert.AreEqual(("POWER", 56, 60), rows[0]);
        }

        [Test]
        public void EverythingFitsTheStage()
        {
            Assert.LessOrEqual(FightPosterLayout.RowTop + 5 * FightPosterLayout.RowHeight, FightPosterLayout.PanelTop);
            Assert.LessOrEqual(FightPosterLayout.CaptionY + FightPosterLayout.CaptionH, FightPosterLayout.RowTop, "the video screen ends above the numbers");
            Assert.GreaterOrEqual(FightPosterLayout.ScreenY, 138, "and starts under the header");
            Assert.LessOrEqual(FightPosterLayout.PlanTop + FightPosterLayout.PlanHeight, FightPosterLayout.StageHeight - 40, "room for the controller hints");
            int plans = GamePlans.All.Length * (FightPosterLayout.PlanWidth + FightPosterLayout.PlanGap);
            Assert.LessOrEqual(2 * FightPosterLayout.Margin + plans + FightPosterLayout.BellWidth, FightPosterLayout.StageWidth);
        }

        [Test]
        public void CornersKeepClearOfTheNumbers()
        {
            foreach (Archetype a in System.Enum.GetValues(typeof(Archetype)))
                foreach (var body in new[] { PixelBody.Light, PixelBody.Heavy })
                {
                    var look = new PixelLook { Archetype = a, Body = body };
                    var c = FightPosterArt.Corner(new List<PixelLook> { look, look }, Stakes.Standard, false);
                    c.OpaqueBounds(out _, out _, out var reach, out var bottom);
                    Assert.LessOrEqual(reach, FightPosterArt.Reach, a + " " + body);
                    Assert.AreEqual(FightPosterArt.StageHeight - 1, bottom, "cut off by the panel, not floating");
                }
        }

        [Test]
        public void BackdropIsOpaqueForEveryVenue()
        {
            for (int tier = 0; tier < 4; tier++) Opaque(FightPosterArt.Backdrop(tier, ArenaVenue.ByTier));
            Opaque(FightPosterArt.Backdrop(1, ArenaVenue.Dojo));
            Opaque(FightPosterArt.Backdrop(1, ArenaVenue.Overseas));
        }

        static void Opaque(PixelCanvas c) => Assert.AreEqual(c.Width * c.Height, c.CountOpaque());
    }
}
