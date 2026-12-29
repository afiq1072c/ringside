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
            yield return StoryScript.Epilogue("Alexandria Montgomery");
            yield return StoryScript.Epilogue("Alexandria Montgomery", true);
            yield return StoryScript.Farewell("Alexandria Montgomery");
            for (int i = 0; i < 2; i++) { var q = StoryScript.FinalBell("Alexandria Montgomery", i == 0); StoryScript.FinalReply(q, i, "Alexandria Montgomery"); yield return q; }
            foreach (var b in StoryScript.Beats.Concat(StoryScript.Heirs.Select(h => StoryScript.HeirFor(h.Id, "Maximilian Featherstone", 3, h.Id.Length % 2 == 0))))
                for (int i = Math.Min(0, b.Answers.Length - 1); i < b.Answers.Length; i++)
                {
                    var q = StoryScript.BuildBeat(b, "Alexandria Montgomery", "Bartholomew Higgins");
                    if (i >= 0) StoryScript.Reply(q, b.Answers[i], "Alexandria Montgomery", "Bartholomew Higgins");
                    q.Title = b.Id; yield return q;
                }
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
        public void EverySound_IsInTheProject()
        {
            string root = System.IO.Directory.GetCurrentDirectory();
            while (root != null && !System.IO.Directory.Exists(root + "/Assets/Ringside/Resources")) root = System.IO.Path.GetDirectoryName(root);
            if (root == null) Assert.Ignore("not run inside the project");
            root += "/Assets/Ringside/Resources/Ringside/";
            foreach (var s in All().SelectMany(q => q.Shots))
            {
                if (!string.IsNullOrEmpty(s.Bed) && s.Bed != "crowd") FileAssert.Exists(root + "Audio/story_" + s.Bed + ".ogg");
                if (!string.IsNullOrEmpty(s.Sfx)) FileAssert.Exists(root + "Audio/" + s.Sfx + ".ogg");
                if (!string.IsNullOrEmpty(s.Music)) FileAssert.Exists(root + "Music/" + s.Music + ".ogg");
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

        /// <summary>The climax is not one more match: The Rival is kept back, the last night comes on time, and he goes home after it.</summary>
        [Test]
        public void TheLastNight_ComesOnTime_AndIsNotOneMoreMatch()
        {
            foreach (int seed in new[] { 11, 2024, 515, 77, 4001, 9, 31, 640, 7, 88 })
            {
                var o = CareerTestUtil.Options(seed);
                o.InteractiveMatches = true;
                CareerManager cm = null; int n = 0, phone = -1, last = -1, met = 0, metAtDome = 0, after = 0, down = 0;
                o.SimOverride = cfg => CareerTestUtil.Result(cfg, ++n % 5 != 0);
                cm = CareerManager.NewCareer(o);
                for (int w = 0; w < 1500 && (last < 0 || cm.Week < last + 60); w++)
                {
                    var pm = cm.PendingMatch;
                    if (pm != null)
                    {
                        foreach (var c in cm.StoryBeforeMatch(pm)) cm.MarkStory(c);
                        if (pm.OpponentId == cm.Rival.NpcId && !pm.IsTag)
                        {
                            Assert.IsFalse(cm.StoryBoothLines(pm).Any(l => l.Contains(cm.Rival.Name)), "he is in the ring, not in the tunnel");
                            if (last >= 0) after++;
                            else if (!pm.IsShowdown) { met++; if (cm.Player.Tier >= 3) metAtDome++; }
                        }
                        if (pm.IsShowdown) { last = cm.Week; Assert.GreaterOrEqual(phone, 0, "the phone call first"); Assert.IsTrue(cm.StoryBoothLines(pm).Any(l => l.Contains("Red Kite fell"))); }
                    }
                    bool show = pm != null && pm.IsShowdown;
                    if (phone >= 0 && last < 0 && cm.Player.Tier < 3) down++;
                    cm.QuickWeek();
                    if (show) cm.MarkStory(StoryChapter.Ringside);
                    if (cm.PendingMatch != null || cm.Save.Generation > 0) { if (cm.Save.Generation > 0) break; continue; }
                    foreach (var c in cm.StoryAfterWeek()) { cm.MarkStory(c); if (c == StoryChapter.PhoneCall) phone = cm.Week; }
                }
                TestContext.WriteLine($"{seed}: phone call week {phone}, last night {last}, met {met} times before ({metAtDome} at the Dome), {down} weeks below the Dome in between");
                Assert.Greater(last, 0);
                Assert.That(last - phone - down, Is.InRange(Balance.StoryLastNightWeeks, Balance.StoryLastNightWeeks + 4), "seed " + seed);
                Assert.AreEqual(0, metAtDome); Assert.LessOrEqual(met, Balance.StoryRivalMeetings + 2, "two, and a title match or two on the way up");
                Assert.AreEqual(0, after, "he went home");
                Assert.IsTrue(cm.World.Npc(cm.Rival.NpcId) == null || cm.Save.Generation > 0 || cm.World.Npc(cm.Rival.NpcId).Retired);
                Assert.IsFalse(cm.Save.Generation == 0 && cm.World.Titles.Any(t => t.ChampionId == cm.Rival.NpcId), "and left the belt");
            }
        }

        [Test]
        public void Crane_IsGone_AfterTheEnding()
        {
            var o = CareerTestUtil.Options(2024);
            o.InteractiveMatches = true;
            o.SimOverride = cfg => CareerTestUtil.Result(cfg, true);
            var cm = CareerManager.NewCareer(o);
            Told(cm, 2500);
            string Crane = PresetWrestlers.RivalManagerName;
            Assert.IsTrue(cm.CraneIsGone);
            Assert.AreNotEqual(Crane, cm.PromoterOf(PresetWrestlers.Promotion("apex")));
            Assert.IsFalse(cm.VibeOf(PresetWrestlers.Promotion("apex")).Contains(Crane));
            foreach (int generation in new[] { 0, 1 })
            {
                cm.Save.Generation = generation;
                if (generation == 1)
                {
                    cm.Save.Rival.ManagerName = Crane; // a later generation saved before this
                    cm = CareerManager.Load(CareerTestUtil.Json.Deserialize(CareerTestUtil.Json.Serialize(cm.Save)), o);
                    Assert.AreEqual(PresetWrestlers.LaterManagerName, cm.Rival.ManagerName);
                }
                cm.World.News.Clear();
                for (int w = 0; w < 150; w++)
                {
                    cm.QuickWeek();
                    foreach (var n in cm.World.News) Assert.IsFalse(n.Headline.Contains(Crane), n.Headline);
                    foreach (var e in cm.Save.Events) Assert.IsFalse((e.Title + e.Text).Contains(Crane), e.Text);
                    var b = cm.StoryBeatNow(); if (b != null) { Assert.IsFalse(b.Crane, b.Id); cm.MarkBeat(b, b.Answers.Length == 0 ? -1 : 1); }
                }
            }
        }

        [Test]
        public void TheGoal_KeepsUpWithTheCareer()
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(5));
            var p = cm.Save.Player;
            foreach (var c in new[] { StoryChapter.Boots, StoryChapter.LearnToFall }) cm.MarkStory(c);
            string yard = cm.StoryGoalNow(); p.Tier = 1;
            Assert.AreNotEqual(yard, cm.StoryGoalNow(), "already out of the back yards");
            cm.MarkStory(StoryChapter.GoodSuit); string tv = cm.StoryGoalNow(); p.Tier = 2;
            Assert.AreNotEqual(tv, cm.StoryGoalNow(), "already on television");
            cm.MarkStory(StoryChapter.EmptyChair); cm.MarkStory(StoryChapter.OneMoreMatch); string dome = cm.StoryGoalNow(); p.Tier = 3;
            Assert.AreNotEqual(dome, cm.StoryGoalNow(), "already at the Dome");
            cm.MarkStory(StoryChapter.Greenwich); cm.MarkStory(StoryChapter.PhoneCall);
            StringAssert.StartsWith(Balance.StoryLastNightWeeks + " weeks", cm.StoryGoalNow());
            cm.Save.Week += Balance.StoryLastNightWeeks - 1; StringAssert.StartsWith("One week", cm.StoryGoalNow());
            cm.Save.Week++; StringAssert.StartsWith("The last night", cm.StoryGoalNow());
            p.Tier = 2; StringAssert.StartsWith("Get back", cm.StoryGoalNow());
            cm.MarkStory(StoryChapter.Ringside); Assert.IsFalse(cm.StoryGoalNow().Contains("last night"));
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

        /// <summary>A career up to the bell of its final match, with the question still open.</summary>
        static CareerManager AtTheLastBell(int seed)
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(seed));
            for (int w = 0; w < 30; w++) cm.QuickWeek();
            cm.Save.FinalRun.Active = true; cm.Save.FinalRun.WeeksRemaining = 1;
            for (int w = 0; w < 60 && cm.FinalMatchQuestion == null; w++)
            {
                if (cm.PendingFall != null) { cm.ResolveEvent(cm.PendingFall.Id, cm.PendingFall.SafeOptionIndex); continue; }
                var r = cm.Perform(CareerAction.Presence());
                if (cm.FinalMatchQuestion != null) Assert.IsTrue(r.Log.Exists(e => e.Type == "FINAL_MATCH"), "the game asks in the ring in the week that says so");
            }
            Assert.IsNotNull(cm.FinalMatchQuestion, "the final match was wrestled");
            return cm;
        }

        [Test]
        public void TheAnswerInTheRing_RetiresOnTheNightItself()
        {
            var cm = AtTheLastBell(21);
            var old = cm.Player; int week = cm.Week, matches = cm.Save.MatchHistory.Count;
            cm.AnswerFinalMatch(0);
            Assert.AreEqual(week, cm.Week, "it costs no week"); Assert.AreEqual(1, cm.Save.Generation); Assert.IsNull(cm.PendingMatch);
            Assert.AreEqual(matches, cm.Save.MatchHistory.Count); Assert.AreEqual(0, cm.Player.Matches);
            Assert.IsNull(cm.FinalMatchQuestion);
            CollectionAssert.AreEqual(new[] { StoryChapter.BootsAgain }, cm.StoryAfterWeek(), "the last chapter, before the new one has wrestled");
            Assert.AreEqual(old.Name, cm.StoryVeteran.Name); Assert.IsTrue(cm.StoryVeteran.HasLook); Assert.AreEqual(old.LookVariant, cm.StoryVeteran.LookVariant);

            var sum = CareerSummary.Of(cm.Save, cm.StoryVeteran);
            Assert.AreEqual(old.Losses, sum.Losses); Assert.IsNotNull(sum.Last); Assert.AreEqual(old.Name, sum.First.PlayerName);
            Assert.AreEqual(cm.Save.MatchHistory[matches - 1], sum.Last); Assert.GreaterOrEqual(sum.Best.DisplayStars, sum.First.DisplayStars);
            StringAssert.Contains(old.Name, sum.LastWord);
            List<string> Said()
            {
                var them = Ringside.Walk.WalkTalks.People(cm, Ringside.Walk.WalkPlace.Gym).Find(p => p.Name == old.Name);
                Assert.IsNotNull(them, "the retired star is in the gym"); Assert.AreEqual(cm.Player.Matches == 0, them.Alert);
                var lines = new List<string>();
                for (var t = Ringside.Walk.WalkTalks.For(cm, new Ringside.Walk.WalkSpot { Kind = them.Kind, PersonId = them.Id, X = them.X }); t != null; t = t.Choices[0].Next)
                {
                    Assert.AreEqual(old.Name, t.Speaker); Assert.LessOrEqual(t.Text.Length, Ringside.Walk.WalkTalks.MaxText);
                    Assert.IsFalse(t.Text.Contains("{") || t.Text.EndsWith("...") || t.Text.Contains("\u2014"), t.Text); lines.Add(t.Text);
                }
                return lines;
            }
            var welcome = Said();
            Assert.AreEqual(5, welcome.Count, "a welcome on day one"); StringAssert.Contains(cm.Player.Name, welcome[0]); StringAssert.Contains(sum.First.OpponentName, welcome[2]);
            for (int w = 0; w < 5 && cm.Player.Matches == 0; w++) cm.QuickWeek();
            Assert.Greater(cm.Player.Matches, 0, "the debut follows");
            string before = "";
            for (int w = 0; w < 30 && !cm.IsYoungLion && !cm.IsOnExcursion; w++)
            {
                var line = Said(); Assert.AreEqual(1, line.Count); Assert.AreNotEqual(before, line[0], "not the same twice running");
                before = line[0]; cm.QuickWeek();
            }
        }

        /// <summary>The career that follows a retirement, with whoever is in the chair by then.</summary>
        static CareerManager Later(int seed, int generation, Func<int, bool> wins = null)
        {
            var o = CareerTestUtil.Options(seed); int n = 0;
            if (wins != null) { o.InteractiveMatches = true; o.SimOverride = cfg => CareerTestUtil.Result(cfg, wins(++n)); }
            var cm = CareerManager.NewCareer(o);
            foreach (var c in StoryScript.Order) cm.MarkStory(c);
            for (int g = 0; g < generation; g++) Retire(cm);
            return cm;
        }

        static void Retire(CareerManager cm)
        {
            int g = cm.Save.Generation; cm.Save.Player.Legacy = 40;
            cm.Save.FinalRun.Active = true; cm.Save.FinalRun.WeeksRemaining = 1;
            for (int w = 0; w < 80 && cm.FinalMatchQuestion == null; w++)
            {
                if (cm.PendingFall != null) { cm.ResolveEvent(cm.PendingFall.Id, cm.PendingFall.SafeOptionIndex); continue; }
                cm.QuickWeek();
            }
            cm.AnswerFinalMatch(0);
            Assert.AreEqual(g + 1, cm.Save.Generation);
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void LaterCareers_HaveTheirOwnStory(int generation)
        {
            var arc = generation == 1 ? new[] { StoryScript.HeirCompared, StoryScript.HeirBreak, StoryScript.HeirBack, StoryScript.HeirTop } : new[] { StoryScript.LineWall, StoryScript.LineWatched, StoryScript.LineTop };
            int finished = 0, reached = 0, belts = 0, losses = 0;
            foreach (int seed in Enumerable.Range(1, 12))
            {
                var cm = Later(seed, generation);
                string star = cm.HeirStar.Name; int start = cm.Week, quiet = 0, away = 0, top = -1, wait = 0;
                Assert.AreEqual(Balance.StoryBondStart, cm.StoryBond); Assert.IsNull(cm.StoryNext());
                var told = new List<string>(); var log = new List<string>(); var goals = new HashSet<string>();
                for (int w = 0; w < 160; w++)
                {
                    cm.QuickWeek();
                    if (cm.Save.Generation != generation) break;
                    if (cm.PendingMatch != null) continue;
                    quiet++;
                    Assert.AreEqual(0, cm.StoryAfterWeek().Count);
                    var beat = cm.StoryBeatNow();
                    if (beat != null)
                    {
                        Assert.IsTrue(beat.Heir); Assert.AreEqual(star, cm.StoryFriend(beat));
                        cm.MarkBeat(beat, beat.Answers.Length == 0 ? -1 : w % 2); quiet = 0;
                        told.Add(beat.Id); log.Add(beat.Id + "@" + (cm.Week - start));
                        if (beat.Id == StoryScript.HeirBreak) away = cm.Week;
                        if (beat.Id == StoryScript.HeirBack) { Assert.That(cm.Week - away, Is.GreaterThanOrEqualTo(Balance.HeirAwayWeeks)); if (!cm.IsOnExcursion) Assert.AreEqual(3, Talk(cm, star).Count, "a word in the gym"); }
                    }
                    var note = cm.StoryNoteNow(out bool fresh);
                    if (note != null)
                    {
                        string all = note.Value.From + note.Value.Text;
                        Assert.IsFalse(all.Contains("{") || all.Contains("\u2014"), all); Assert.LessOrEqual(note.Value.Text.Length, 110, all);
                        Assert.IsNotEmpty(note.Value.From, "nobody says I without a name");
                        if (cm.HeirStarAway) Assert.AreNotEqual(star.ToUpperInvariant(), note.Value.From, "gone");
                    }
                    if (fresh || cm.IsOnExcursion || cm.PendingFall != null || cm.IsYoungLion) quiet = 0;
                    Assert.LessOrEqual(quiet, 5, "seed " + seed + " week " + (cm.Week - start));
                    bool inGym = Ringside.Walk.WalkTalks.People(cm, Ringside.Walk.WalkPlace.Gym).Exists(p => p.Name == star);
                    if (!cm.IsOnExcursion && !cm.IsYoungLion) Assert.AreEqual(!cm.HeirStarAway, inGym);
                    string goal = cm.StoryGoalNow(); Assert.IsNotNull(goal); Assert.LessOrEqual(goal.Length, 90, goal); goals.Add(goal);
                    if (top < 0 && cm.Player.Tier >= Balance.MaxTier) top = cm.Week;
                    if (top >= 0 && !told.Contains(arc.Last()) && !cm.IsOnExcursion) wait = cm.Week - top;
                }
                TestContext.WriteLine(seed + " (" + star + " > " + cm.Player.Name + "), top at " + (top < 0 ? "never" : (top - start).ToString()) + ", then " + wait + ": " + string.Join(", ", log));
                Assert.AreEqual(told.Count, told.Distinct().Count(), "nothing twice");
                CollectionAssert.AreEqual(arc.Where(told.Contains), told.Where(arc.Contains), "in order");
                Assert.GreaterOrEqual(goals.Count, 3);
                if (top >= 0) reached++;
                if (told.Contains(arc.Last())) finished++;
                if (told.Exists(t => t.EndsWith("_belt"))) belts++;
                if (told.Exists(t => t.EndsWith("_loss"))) losses++;
            }
            Assert.GreaterOrEqual(finished, reached - 2, "who reaches the top hears the end"); Assert.GreaterOrEqual(finished, 8);
            Assert.GreaterOrEqual(losses, 11); Assert.GreaterOrEqual(belts, 9);
        }

        static List<string> Talk(CareerManager cm, string name)
        {
            var them = Ringside.Walk.WalkTalks.People(cm, Ringside.Walk.WalkPlace.Gym).Find(p => p.Name == name);
            Assert.IsNotNull(them, name + " is in the gym"); Assert.IsTrue(them.Alert);
            var lines = new List<string>();
            for (var t = Ringside.Walk.WalkTalks.For(cm, new Ringside.Walk.WalkSpot { Kind = them.Kind, PersonId = them.Id, X = them.X }); t != null; t = t.Choices[0].Next) lines.Add(t.Text);
            return lines;
        }

        [Test]
        public void TheEmptyChair_IsEmpty_AndTheThirdCareerKnowsWhy()
        {
            var cm = Later(5, 1); var s = cm.Save; string first = cm.HeirStar.Name;
            foreach (var id in new[] { StoryScript.HeirCompared, StoryScript.HeirBreak }) cm.MarkBeat(StoryScript.HeirFor(id, "", 1, false), 0);
            Assert.IsTrue(cm.HeirStarAway); Assert.AreEqual(0, cm.StoryComfort);
            var pm = new PendingMatch { Config = new MatchConfig(), OpponentId = "" };
            Assert.IsTrue(cm.StoryCornerFor(pm).Empty); Assert.IsFalse(cm.StoryBoothLines(pm).Exists(l => l.Contains(first)));
            Assert.IsNotNull(StoryRingside.Seat(cm.StoryCornerFor(pm), 2, 640, 400));
            s.FinalRun.Active = true; Assert.IsFalse(cm.HeirStarAway, "nobody misses a farewell"); s.FinalRun.Active = false;
            string second = cm.Player.Name; Retire(cm);
            Assert.AreEqual(second, cm.HeirStar.Name); Assert.IsFalse(cm.HeirStarAway); Assert.AreEqual(HeirStage.Start, cm.HeirStageNow);
            s.Player.Matches = 3; s.Player.Tier = 2;
            cm.MarkBeat(StoryScript.HeirFor(StoryScript.LineWall, "", 2, false)); s.Week += 30; s.Player.WinStreak = 1;
            var beat = cm.StoryBeatNow(); Assert.AreEqual(StoryScript.LineWatched, beat.Id);
            StringAssert.Contains(first + " told me, once", StoryScript.BuildBeat(beat, "Jo", second).Shots[0].Lines[2].Text);
        }

        [Test]
        public void NotDoneYet_InTheRing_KeepsTheWrestler()
        {
            var cm = AtTheLastBell(22); string name = cm.Player.Name; int week = cm.Week;
            cm.AnswerFinalMatch(1);
            Assert.AreEqual(name, cm.Player.Name); Assert.AreEqual(0, cm.Save.Generation); Assert.AreEqual(week, cm.Week);
            Assert.IsNull(cm.FinalMatchQuestion); Assert.IsFalse(cm.Save.FinalRun.Active);
        }

        [Test]
        public void TheAnswerInTheOffice_LeavesTheDebutForNextWeek()
        {
            var cm = AtTheLastBell(23); int matches = cm.Save.MatchHistory.Count;
            var r = cm.ResolveEvent(cm.FinalMatchQuestion.Id, 0);
            Assert.AreEqual(1, cm.Save.Generation); Assert.IsNull(r.Match); Assert.IsFalse(r.AwaitingMatch);
            Assert.AreEqual(matches, cm.Save.MatchHistory.Count);
        }

        [Test]
        public void ACareerOnOnePage_CountsOnlyItsOwn()
        {
            var s = new CareerSave { Generation = 2 };
            s.HallOfFame.Add(new HallOfFameEntry { Name = "Old Hand", Generation = 0, RetiredWeek = 100, Matches = 2, Wins = 1 });
            var second = new HallOfFameEntry { Name = "New Hand", Generation = 1, RetiredWeek = 164, Matches = 5, Wins = 3 };
            s.HallOfFame.Add(second);
            void Match(string who, string foe, int week, bool won, double stars) => s.MatchHistory.Add(new MatchRecord { PlayerName = who, OpponentName = foe, Week = week, Won = won, DisplayStars = stars });
            Match("Old Hand", "Benny", 99, true, 5); Match("New Hand", "Benny", 101, false, 1); Match("New Hand", "Carl", 110, true, 4.5);
            Match("New Hand", "Benny", 120, true, 2); Match("New Hand", "Benny", 130, true, 2); Match("New Hand", "Carl", 163, false, 3); Match("Third", "Carl", 165, true, 5);
            s.TitleReigns.Add(new TitleReign { TitleName = "Dome", StartWeek = 60, EndWeek = 100 });
            s.TitleReigns.Add(new TitleReign { TitleName = "Dome", StartWeek = 110, EndWeek = 120, Defenses = 2 });
            s.TitleReigns.Add(new TitleReign { TitleName = "Dome", StartWeek = 140, EndWeek = 164, Defenses = 1 });
            var sum = CareerSummary.Of(s, second);
            Assert.AreEqual("1 year and 12 weeks", sum.Time); Assert.AreEqual(2, sum.Losses);
            Assert.AreEqual(101, sum.First.Week); Assert.AreEqual(110, sum.Best.Week); Assert.AreEqual(163, sum.Last.Week);
            Assert.AreEqual("Benny", sum.OldFoe); Assert.AreEqual(2, sum.FoeWins); Assert.AreEqual(1, sum.FoeLosses);
            Assert.AreEqual(1, sum.Belts.Count); Assert.AreEqual(2, sum.Belts[0].Reigns); Assert.AreEqual(34, sum.Belts[0].Weeks); Assert.AreEqual(3, sum.Belts[0].Defenses);
            Assert.IsTrue(sum.LeftAsChampion);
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
            foreach (var q in All().Where(x => x.Title != "The Last Bell").Where(x => x.Title.Contains(" ") || x.Title.Length == 0 || StoryScript.Beat(x.Title) == null))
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

        // ------------------------------------------------------------------ the short scenes

        [Test]
        public void Beats_AreShort_AndSayWhatTheyDo()
        {
            foreach (var b in StoryScript.Beats)
            {
                Assert.IsTrue(b.Answers.Length == 0 || b.Answers.Length == 2, b.Id);
                var q = StoryScript.BuildBeat(b, "Jon Raze", "Benny Marsh");
                Assert.AreEqual(1, q.Shots.Count, b.Id + ": one picture");
                Assert.That(q.Shots[0].Lines.Count, Is.InRange(1, 4), b.Id);
                if (b.Answers.Length > 0) StoryScript.Reply(q, b.Answers[0], "Jon Raze", "Benny Marsh");
                Assert.That(q.Seconds, Is.InRange(11f, 30f), b.Id);
                foreach (var a in b.Answers) Assert.LessOrEqual(StoryScript.AnswerLabel(a, "Jon Raze", "Benny Marsh").Length, 44, a.Label);
            }
            Assert.GreaterOrEqual(StoryScript.Beats.Count(b => b.Crane), 6);
            Assert.AreEqual(3, StoryScript.Beats.Count(b => b.DojoMatches >= 0));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Beats_FillTheLongGaps_WithoutRepeating(bool youngLion)
        {
            // The longest wait is a property of the whole spread of careers: about one in ten runs past 18 weeks, so a
            // handful of seeds only passes by luck.
            int longWaits = 0;
            foreach (int seed in Enumerable.Range(1, 200))
            {
                var o = CareerTestUtil.Options(seed);
                o.YoungLion = youngLion;
                o.InteractiveMatches = true;
                int n = 0, dojo = 0, longest = 0, last = 0, end = 0;
                o.SimOverride = cfg => CareerTestUtil.Result(cfg, ++n % 5 != 0);
                var cm = CareerManager.NewCareer(o);
                var log = new List<string>(); var told = new List<string>();
                void Tell(IEnumerable<StoryChapter> l) { foreach (var c in l) { cm.MarkStory(c); log.Add(c.ToString().ToUpperInvariant() + "@" + cm.Week); Mark(); } }
                void Mark() { if (end == 0 && !cm.IsYoungLion) longest = Math.Max(longest, cm.Week - last); last = cm.Week; }
                for (int w = 0; w < 260 && cm.StoryRunning; w++)
                {
                    bool show = false;
                    if (cm.PendingMatch != null) { Tell(cm.StoryBeforeMatch(cm.PendingMatch)); show = cm.PendingMatch.IsShowdown; }
                    if (cm.IsOnExcursion || cm.PendingFall != null) last = cm.Week; // away, or fallen: another story for a while
                    cm.QuickWeek();
                    if (show) { Tell(new[] { StoryChapter.Ringside }); end = cm.Week; }
                    if (cm.PendingMatch != null) continue;
                    var chapters = cm.StoryAfterWeek();
                    var beat = cm.StoryBeatNow();
                    Assert.IsTrue(beat == null || chapters.Count == 0, "one thing a week");
                    Tell(chapters);
                    if (beat == null) continue;
                    if (cm.IsYoungLion) dojo++;
                    cm.MarkBeat(beat, beat.Answers.Length == 0 ? -1 : w % 2);
                    told.Add(beat.Id); log.Add(beat.Id + "@" + cm.Week); Mark();
                }
                TestContext.WriteLine(seed + ": longest gap " + longest + ", bond " + cm.StoryBond + ": " + string.Join(", ", log));
                Assert.AreEqual(told.Count, told.Distinct().Count(), "nothing twice");
                // A quick climber reaches the last chapters sooner and has room for one scene fewer.
                Assert.GreaterOrEqual(told.Count, 13, "seed " + seed);
                if (longest > 18) longWaits++;
                if (youngLion) Assert.GreaterOrEqual(dojo, 2, "seed " + seed);
            }
            Assert.LessOrEqual(longWaits, 30, "careers with a wait over 18 weeks, of 200");
        }

        [Test]
        public void TheStoryNeverStandsStill([Values(false, true)] bool slow)
        {
            var worst = new Dictionary<StoryChapter, int>(); var longest = new Dictionary<StoryChapter, int>(); var goals = new HashSet<string>(); var where = new Dictionary<StoryChapter, string>();
            foreach (int seed in new[] { 11, 2024, 515, 77, 4001, 9, 1234, 60601 })
            {
                var o = CareerTestUtil.Options(seed);
                o.InteractiveMatches = true;
                int n = 0, quiet = 0;
                if (slow) o.SimOverride = cfg => CareerTestUtil.Result(cfg, ++n % 2 == 0);
                var cm = CareerManager.NewCareer(o);
                var at = StoryChapter.Boots; int began = 0;
                void Tell(IEnumerable<StoryChapter> l) { foreach (var c in l) { cm.MarkStory(c); at = c; began = cm.Week; quiet = 0; } }
                for (int w = 0; w < 200 && !cm.StorySeen(StoryChapter.LastNight); w++)
                {
                    if (cm.PendingMatch != null) Tell(cm.StoryBeforeMatch(cm.PendingMatch));
                    cm.QuickWeek();
                    if (cm.PendingMatch != null) continue;
                    quiet++;
                    Tell(cm.StoryAfterWeek());
                    var beat = cm.StoryBeatNow();
                    if (beat != null) { cm.MarkBeat(beat, beat.Answers.Length == 0 ? -1 : w % 2); quiet = 0; }
                    cm.StoryNoteNow(out bool fresh);
                    if (fresh || cm.IsOnExcursion || cm.PendingFall != null) quiet = 0;
                    if (!worst.ContainsKey(at) || quiet > worst[at]) { worst[at] = quiet; where[at] = seed + "@" + cm.Week; }
                    string goal = cm.StoryGoalNow();
                    if (goal != null) { Assert.LessOrEqual(goal.Length, 90, goal); if (at == StoryChapter.LearnToFall) goals.Add(goal); }
                    longest[at] = Math.Max(longest.TryGetValue(at, out int x) ? x : 0, cm.Week - began);
                }
            }
            foreach (var c in worst.Keys) TestContext.WriteLine(c + ": quiet " + worst[c] + " (" + where[c] + "), stretch up to " + longest[c]);
            Assert.GreaterOrEqual(goals.Count, 4, "the goal line moves in the back yards: " + string.Join(" / ", goals));
            foreach (var c in worst.Keys) Assert.LessOrEqual(worst[c], 5, c + " " + where[c]);
        }

        [Test]
        public void AfterTheEnding_NotesLastForYears_AndTheFarewellRunIsShown()
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(21));
            var s = cm.Save;
            foreach (var c in StoryScript.Order) if (c != StoryChapter.BootsAgain) cm.MarkStory(c);
            s.Player.Tier = Balance.MaxTier; s.Player.WeekEnteredTier = s.Week; s.Player.Legacy = Balance.FinalRunMinLegacy;
            int start = s.Week, asked = 0; var said = new List<string>();
            for (int w = 1; w <= 200; w++)
            {
                s.Week = start + w;
                var note = cm.StoryNoteNow(out bool isNew);
                if (isNew) { said.Add(note.Value.Text); Assert.LessOrEqual(note.Value.Text.Length, 110); Assert.IsFalse(note.Value.Text.Contains("{")); }
                var beat = cm.StoryBeatNow();
                if (beat == null) continue;
                if (beat.Id == StoryScript.WhenToStop) { asked = w; StringAssert.DoesNotContain("promoter", cm.StoryGoalNow()); }
                cm.MarkBeat(beat, beat.Answers.Length > 0 ? 0 : -1);
            }
            Assert.That(asked, Is.InRange(Balance.StoryFarewellWeeks, Balance.StoryFarewellWeeks + Balance.StoryBeatGapAfterEnd));
            StringAssert.Contains("promoter", cm.StoryGoalNow());
            Assert.Greater(said.Count, 50);
            for (int i = 0; i < said.Count; i++) { int again = said.IndexOf(said[i], i + 1); Assert.IsTrue(again < 0 || again - i >= 30, said[i]); }
            // The run itself has a line for each of its weeks.
            s.FinalRun.Active = true; var run = new HashSet<string>();
            for (int left = Balance.FinalRunWeeks - 1; left >= 0; left--) { s.FinalRun.WeeksRemaining = left; run.Add(cm.StoryNoteNow(out _).Value.Text); }
            Assert.AreEqual(Balance.FinalRunWeeks, run.Count);
            StringAssert.Contains("farewell run", cm.StoryGoalNow());
        }

        [Test]
        public void Answers_DoExactlyWhatTheySay()
        {
            foreach (var b in StoryScript.Beats)
                for (int i = 0; i < b.Answers.Length; i++)
                {
                    var cm = CareerManager.NewCareer(CareerTestUtil.Options(3));
                    var s = cm.Save; var a = b.Answers[i]; var p = s.Player;
                    p.Tier = 2; p.Money = 100000; p.Confidence = 50; p.TierPopularity[2] = 30; p.Wear = 20; s.Story.Bond = 5;
                    var mate = s.World.Roster.First(x => x.Id != s.Rival.NpcId);
                    s.Partner = new TagPartnerState { Active = true, NpcId = mate.Id, Name = mate.Name, Trust = 40 };
                    int stat = p.Stat(a.Stat), legacy = p.Legacy;
                    string says = cm.AnswerEffects(a);
                    bool deal = a.Fees < 0f && a.PartnerTrust != 0; // before the answer: a price, never a sum
                    Assert.AreEqual(deal ? "costs $" + -(int)Math.Round(a.Fees * Balance.TierPay[2]) : "", cm.AnswerPrice(a), b.Id);
                    cm.MarkBeat(b, i);
                    Assert.AreEqual(100000 + (int)Math.Round(a.Fees * Balance.TierPay[2]), p.Money, b.Id);
                    Assert.AreEqual(a.Fees != 0f, says.Contains("$"), says);
                    Assert.AreEqual(5 + a.Bond, s.Story.Bond); Assert.AreEqual(a.Bond > 0, says.Contains("closer")); Assert.AreEqual(a.Bond < 0, says.Contains("apart"));
                    Assert.AreEqual(50 + a.Confidence, p.Confidence, b.Id); Assert.AreEqual(a.Confidence != 0, says.Contains("confidence"));
                    Assert.AreEqual(30 + a.Popularity, p.TierPopularity[2]); Assert.AreEqual(a.Popularity != 0, says.Contains("popularity"));
                    Assert.AreEqual(20 + a.Wear, p.Wear); Assert.AreEqual(stat + a.StatPoints, p.Stat(a.Stat)); Assert.AreEqual(legacy + a.Legacy, p.Legacy);
                    Assert.AreEqual(a.PartnerLeaves, !s.Partner.Active); Assert.AreEqual(a.PartnerLeaves, says.Contains("partner leaves"));
                    if (!a.PartnerLeaves) { Assert.AreEqual(a.PartnerHurtWeeks, s.Partner.InjuredWeeks); Assert.AreEqual(40 + a.PartnerTrust, s.Partner.Trust); }
                    cm.MarkBeat(b, i); // a second time changes nothing
                    Assert.AreEqual(1, s.Story.Beats.Count);
                }
        }

        [Test]
        public void ABrokeManager_IsNeverPutInDebt_AndCannotMatchCranesMoney()
        {
            foreach (var b in StoryScript.Beats)
                foreach (var a in b.Answers)
                {
                    var cm = CareerManager.NewCareer(CareerTestUtil.Options(3)); cm.Save.Player.Money = 10;
                    if (b.Id == "partner_signed" && a.Fees < 0f) { Assert.IsFalse(cm.CanAnswer(a)); StringAssert.Contains("need", cm.AnswerPrice(a)); continue; }
                    Assert.IsTrue(cm.CanAnswer(a), b.Id);
                    cm.MarkBeat(b, Array.IndexOf(b.Answers, a));
                    Assert.GreaterOrEqual(cm.Save.Player.Money, 0);
                }
        }

        [Test]
        public void Crane_NeverBuysDinner()
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(17));
            var apex = PresetWrestlers.Promotion("apex");
            Assert.AreEqual(PresetWrestlers.RivalManagerName, apex.Promoter, "it is still his company");
            Assert.AreEqual(PresetWrestlers.ApexBookerName, cm.PromoterOf(apex));
            cm.Save.HomePromotionId = "apex";
            Assert.AreEqual(PresetWrestlers.ApexBookerName, cm.CareerSlots()["promoter"]);
            for (int w = 0; w < 1500; w++) { cm.Save.HomePromotionId = "apex"; cm.Save.Player.Tier = 2; cm.QuickWeek(); if (cm.CraneIsGone) break; }
            var moments = CareerTestUtil.Logs(cm, "MOMENT");
            Assert.IsTrue(moments.Any(e => e.Detail.StartsWith("Dinner")), "somebody bought dinner");
            foreach (var e in moments) Assert.IsFalse(e.Detail.Contains(PresetWrestlers.RivalManagerName), e.Detail);
        }

        [Test]
        public void Crane_NeverRunsHisMouth()
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(17));
            for (int w = 0; w < 300; w++)
            {
                cm.QuickWeek();
                Assert.IsFalse(cm.Save.Events.Any(e => e.Kind == CareerEventKind.RivalManagerTaunt));
            }
        }
    }
}
