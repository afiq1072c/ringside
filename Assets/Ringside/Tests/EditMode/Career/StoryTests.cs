using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Ringside.Animation.Pixel;
using Ringside.Career;
using Ringside.Sim;

namespace Ringside.Tests.Career
{
    /// <summary>The one story: its words and shots, how it is timed, and that it reaches every kind of career.</summary>
    public class StoryTests
    {
        static IEnumerable<StorySequence> All()
        {
            foreach (var c in StoryScript.Order) { yield return StoryScript.Build(c, "Alexandria Montgomery", true); yield return StoryScript.Build(c, "Jo", false); }
        }

        [Test]
        public void EveryShot_HasAPicture_AndCleanWords()
        {
            foreach (var q in All())
            {
                Assert.IsNotEmpty(q.Title); Assert.Greater(q.Shots.Count, 0);
                foreach (var s in q.Shots)
                {
                    Assert.IsTrue(StoryScenes.Has(s.Scene), q.Chapter + ": no picture called " + s.Scene);
                    Assert.Greater(s.Seconds, 1f, q.Chapter + "/" + s.Scene);
                    float end = 0f;
                    foreach (var l in s.Lines)
                    {
                        Assert.IsFalse((l.Text + l.Speaker).Contains("{"), l.Text);
                        Assert.IsFalse(l.Text.Contains("\u2014") || l.Text.Contains("..") && !l.Text.Contains("..."), l.Text);
                        Assert.GreaterOrEqual(l.At, end, "one line at a time: " + l.Text);
                        end = l.At + l.Hold;
                        Assert.LessOrEqual(end, s.Seconds + 0.01f, "said before the shot ends: " + l.Text);
                        Assert.LessOrEqual(l.Text.Length, 110, "fits under the picture: " + l.Text);
                    }
                }
            }
        }

        [Test]
        public void EveryScene_Draws()
        {
            foreach (var n in StoryScenes.Names)
            {
                var s = StoryScenes.Build(n, new CineCast());
                foreach (float t in new[] { 0f, 1.7f, 4f, 9f }) Assert.IsNotNull(CineStage.Render(s, t), n);
            }
        }

        [Test]
        public void Timeline_RunsThroughEveryShot_AndNextAlwaysMovesOn()
        {
            foreach (var q in All())
            {
                var seen = new HashSet<int>(); int shot = 0;
                for (float t = 0f; t < q.Seconds; t += 0.05f)
                {
                    var m = StoryTimeline.Sample(q, t);
                    Assert.GreaterOrEqual(m.Shot, shot); shot = m.Shot; seen.Add(shot);
                    Assert.That(m.Mix, Is.InRange(0f, 1f)); Assert.That(m.Dark, Is.InRange(0f, 1f));
                    StoryTimeline.Camera(q.Shots[m.Shot], m.Local, false, out var u, out var v, out var w, out var h);
                    Assert.IsTrue(u - w / 2 >= -0.001f && u + w / 2 <= 1.001f && v - h / 2 >= -0.001f && v + h / 2 <= 1.001f, "the camera stays on the picture");
                    Assert.Greater(StoryTimeline.NextBeat(q, t), t);
                }
                Assert.AreEqual(q.Shots.Count, seen.Count);
                Assert.AreEqual(1f, StoryTimeline.Sample(q, 0f).Dark + (q.Shots[0].Cut == StoryCut.Black ? 0f : 1f), 0.001f, "opens from black");
            }
        }

        /// <summary>Plays a career the way the game does and returns every chapter with its week.</summary>
        static List<(StoryChapter chapter, int week)> Told(CareerManager cm, int weeks)
        {
            var told = new List<(StoryChapter, int)>();
            void Tell(List<StoryChapter> l) { foreach (var c in l) { told.Add((c, cm.Week)); cm.MarkStory(c); } }
            for (int w = 0; w < weeks && !cm.StorySeen(StoryChapter.BootsAgain); w++)
            {
                bool show = false;
                if (cm.PendingMatch != null) { Tell(cm.StoryBeforeMatch(cm.PendingMatch)); show = cm.PendingMatch.IsShowdown; }
                cm.QuickWeek();
                if (show && cm.StoryRunning) Tell(new List<StoryChapter> { StoryChapter.Ringside });
                if (cm.PendingMatch == null) Tell(cm.StoryAfterWeek());
            }
            return told;
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Story_IsToldInOrder_WonOrLost(bool winsTheLastOne)
        {
            foreach (int seed in new[] { 11, 2024, 515, 77, 4001 })
            {
                var o = CareerTestUtil.Options(seed);
                o.InteractiveMatches = true;
                CareerManager cm = null;
                int n = 0;
                o.SimOverride = cfg => CareerTestUtil.Result(cfg, cm?.PendingMatch != null && cm.PendingMatch.IsShowdown ? winsTheLastOne : ++n % 5 != 0);
                cm = CareerManager.NewCareer(o);
                var told = Told(cm, 2500);
                TestContext.WriteLine(seed + ": " + string.Join(", ", told.Select(x => x.chapter + "@" + x.week)));
                var order = told.Select(x => x.chapter).ToList();
                Assert.AreEqual(order.Count, order.Distinct().Count(), "nothing twice");
                Assert.AreEqual(StoryChapter.Boots, order[0]);
                Assert.AreEqual(StoryChapter.LearnToFall, order[1]);
                foreach (var c in new[] { StoryChapter.GoodSuit, StoryChapter.EmptyChair, StoryChapter.OneMoreMatch, StoryChapter.Greenwich, StoryChapter.PhoneCall, StoryChapter.LastNight, StoryChapter.Ringside })
                    CollectionAssert.Contains(order, c, "seed " + seed);
                CollectionAssert.AreEqual(order.OrderBy(c => (int)c).ToList(), order, "in order");
            }
        }

        [Test]
        public void Retiring_TellsTheLastChapter_AboutTheOneWhoRetired()
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(9));
            cm.Save.Generation = 1;
            cm.Save.HallOfFame.Add(new HallOfFameEntry { Name = "Old Hand", Generation = 0 });
            CollectionAssert.AreEqual(new[] { StoryChapter.BootsAgain }, cm.StoryAfterWeek());
            Assert.AreEqual("Old Hand", cm.StoryName(StoryChapter.BootsAgain));
            cm.MarkStory(StoryChapter.BootsAgain);
            Assert.AreEqual(0, cm.StoryAfterWeek().Count);
            Assert.IsNull(cm.StoryNext());
        }

        [Test]
        public void OldSaves_JoinTheStoryWhereTheyAre()
        {
            CareerManager Loaded(Action<CareerSave> edit)
            {
                var s = CareerManager.NewCareer(CareerTestUtil.Options(3)).Save;
                s.Story = new StoryState(); edit(s);
                return CareerManager.Load(CareerTestUtil.Clone(s), CareerTestUtil.Options(3));
            }
            var fresh = Loaded(s => { });
            Assert.AreEqual(StoryChapter.Boots, fresh.StoryNext());
            var mid = Loaded(s => { s.Player.Matches = 40; s.Player.Tier = 2; s.Week = 90; });
            Assert.IsTrue(mid.StorySeen(StoryChapter.LearnToFall));
            CollectionAssert.AreEqual(new[] { StoryChapter.GoodSuit }, mid.StoryAfterWeek());
            var done = Loaded(s => { s.Player.Matches = 200; s.Player.Tier = 3; s.Week = 300; s.ShowdownPlayed = true; });
            Assert.AreEqual(0, done.StoryAfterWeek().Count);
            Assert.AreEqual(StoryChapter.BootsAgain, done.StoryNext());
        }

        [Test]
        public void Chapters_OpenWithTheirNameOnACard()
        {
            foreach (var q in All())
            {
                bool card = q.Chapter != StoryChapter.Prologue && q.Chapter != StoryChapter.LastNight && q.Chapter != StoryChapter.Ringside;
                Assert.AreEqual(card, q.Shots[0].Scene == StoryScript.CardScene, q.Title);
                if (card) Assert.Greater(StoryTimeline.CaptionAlpha(q.Shots[0], StoryScript.CardSeconds / 2f), 0.99f);
            }
        }

        [Test]
        public void Notes_FillTheWeeksBetweenChapters()
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(21));
            Assert.IsNull(cm.StoryNoteNow(out _), "nothing before the first match");
            foreach (var c in StoryScript.Order)
            {
                cm.MarkStory(c);
                if (c == StoryChapter.Prologue || c == StoryChapter.Boots || c == StoryChapter.LastNight || c == StoryChapter.BootsAgain) continue;
                Assert.IsNull(cm.StoryNoteNow(out _), "the chapter gets its own week");
                int start = cm.Save.Week, fresh = 0; var said = new HashSet<string>();
                for (int w = 1; w <= 30; w++)
                {
                    cm.Save.Week = start + w;
                    var n = cm.StoryNoteNow(out bool isNew);
                    Assert.IsTrue(n.HasValue, c.ToString());
                    if (isNew) fresh++;
                    said.Add(n.Value.Text);
                    Assert.IsFalse((n.Value.From + n.Value.Text).Contains("{")); Assert.IsFalse(n.Value.Text.Contains("\u2014"));
                    Assert.LessOrEqual(n.Value.Text.Length, 110);
                }
                Assert.AreEqual(said.Count, fresh, "each line arrives once: " + c);
                Assert.GreaterOrEqual(fresh, 3);
                Assert.GreaterOrEqual(StoryNotes.BoothAfter(c, "Jo").Count, Balance.StoryBoothLines);
            }
        }

        [Test]
        public void Ringside_LosesTheBoots_OnlyWhileTheyAreNotSpeaking()
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(5));
            var pm = new PendingMatch { Config = new MatchConfig() };
            Assert.IsNull(cm.StoryCornerFor(pm));
            int kites = 0;
            foreach (var c in StoryScript.Order)
            {
                if (c == StoryChapter.Prologue) continue;
                cm.MarkStory(c);
                if (c == StoryChapter.LastNight) continue;
                var k = cm.StoryCornerFor(pm);
                Assert.AreEqual(c != StoryChapter.EmptyChair, k.Boots, c.ToString());
                Assert.GreaterOrEqual(k.Kites, kites); kites = k.Kites;
            }
            pm.Config.Venue = ArenaVenue.Dojo;
            Assert.IsNull(cm.StoryCornerFor(pm));
        }
    }
}
