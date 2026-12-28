using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Ringside.Career;
using Ringside.Sim;
using Ringside.Sim.Commentary;
using Ringside.Tests.Career;

namespace Ringside.Tests.Sim
{
    /// <summary>
    /// Every singles match tells one of nine stories and may hold one surprise, so two matches between the same men differ.
    /// Who wins is never the story's doing.
    /// </summary>
    public class MatchStoryTests
    {
        static MatchConfig Cfg(int i, MatchStory story = MatchStory.Auto, Stakes stakes = Stakes.Standard)
        {
            var a = WrestlerSnapshot.Uniform("A", 40 + (i * 37) % 51, (Archetype)(i % 4));
            var b = WrestlerSnapshot.Uniform("B", 40 + (i * 53) % 51, (Archetype)((i / 4) % 4));
            a.FinisherName = "Junkyard Driver"; b.FinisherName = "Neon Lights";
            var c = MatchConfig.Singles(a, b, i % 4, 60000 + i, stakes);
            c.Story = story;
            return c;
        }

        static MatchResult Run(MatchConfig c) => new MatchSimulator(c).RunToEnd();
        static List<string> Lines(MatchResult r) => r.Events.Select(e => e.ToString()).ToList();
        static int Count(MatchResult r, MatchEventType t) => r.Events.Count(e => e.Type == t);

        [Test]
        public void TheSameManWins_WhateverTheStory()
        {
            for (int i = 0; i < 1200; i++)
            {
                var stakes = i % 3 == 0 ? Stakes.Title : Stakes.Standard;
                var plain = Run(Cfg(i, MatchStory.Plain, stakes)); var told = Run(Cfg(i, MatchStory.Auto, stakes));
                Assert.That(told.WinningTeam, Is.EqualTo(plain.WinningTeam), $"match {i}: {told.Story}, {told.Surprise}");
                Assert.That(told.Ticks, Is.LessThanOrEqualTo(Balance.MaxMatchTicks));
            }
        }

        [Test]
        public void AMatchReplaysExactly()
        {
            for (int i = 0; i < 60; i++) Assert.That(Lines(Run(Cfg(i))), Is.EqualTo(Lines(Run(Cfg(i)))), $"match {i}");
        }

        [Test]
        public void EveryStoryAndEverySurpriseIsSeen_AndTitleMatchesAreNeverThrownAway()
        {
            var stories = new HashSet<MatchStory>(); var surprises = new HashSet<MatchSurprise>();
            for (int i = 0; i < 900; i++)
            {
                var r = Run(Cfg(i)); stories.Add(r.Story); surprises.Add(r.Surprise);
                if (i >= 400) continue;
                var t = Run(Cfg(i, MatchStory.Auto, Stakes.Title));
                Assert.That(t.Story, Is.Not.EqualTo(MatchStory.Squash).And.Not.EqualTo(MatchStory.Sprint), $"title {i}");
                Assert.That(t.Surprise, Is.Not.EqualTo(MatchSurprise.FlashPin), $"title {i}");
            }
            foreach (MatchStory s in Enum.GetValues(typeof(MatchStory)))
                if (s > MatchStory.Auto) Assert.That(stories, Does.Contain(s));
            foreach (MatchSurprise s in Enum.GetValues(typeof(MatchSurprise))) Assert.That(surprises, Does.Contain(s));
        }

        [Test]
        public void TheStoriesAreReallyDifferentMatches()
        {
            int[] fireUps = new int[11], fought = new int[11], ticks = new int[11];
            const int N = 80;
            for (int i = 0; i < N; i++)
                for (var s = MatchStory.Classic; s <= MatchStory.Squash; s++)
                {
                    var r = Run(Cfg(i, s));
                    if (r.Story != s) continue; // told the plain way
                    int k = (int)s; fought[k]++; ticks[k] += r.Ticks; fireUps[k] += Count(r, MatchEventType.FireUp);
                    if (s == MatchStory.Ambush) Assert.That(r.Events.Any(e => e.Type == MatchEventType.StoryBeat && e.Detail == MatchSimulator.BeatAmbush && e.Tick == 1), Is.True, $"ambush {i}");
                    if (s == MatchStory.Squash) Assert.That(Count(r, MatchEventType.FireUp), Is.EqualTo(0), $"squash {i}");
                }
            double Up(MatchStory s) => fireUps[(int)s] / (double)fought[(int)s];
            double Long(MatchStory s) => ticks[(int)s] / (double)fought[(int)s];
            for (var s = MatchStory.Classic; s <= MatchStory.Squash; s++) Assert.That(fought[(int)s], Is.GreaterThan(N * 8 / 10), s.ToString());
            Assert.That(Up(MatchStory.War), Is.GreaterThan(Up(MatchStory.Domination) + 0.5));
            Assert.That(Up(MatchStory.FalseDawn), Is.GreaterThan(Up(MatchStory.Classic) + 0.5));
            Assert.That(Long(MatchStory.Sprint), Is.LessThan(Long(MatchStory.Classic) * 0.85));
            Assert.That(Long(MatchStory.Squash), Is.LessThan(Long(MatchStory.Classic) * 0.85));
        }

        [Test]
        public void SomeComebacksAreNeverStopped_AndThoseMenWin()
        {
            int held = 0;
            for (int i = 0; i < 500; i++)
            {
                var r = Run(Cfg(i));
                int at = r.Events.FindIndex(e => e.Type == MatchEventType.StoryBeat && e.Detail == MatchSimulator.BeatHolds);
                if (at < 0) continue;
                held++;
                Assert.That(r.Events[at].Actor / 2, Is.EqualTo(r.WinningTeam), $"match {i}");
                Assert.That(r.Events.Skip(at).Any(e => e.Type == MatchEventType.CutOff), Is.False, $"match {i}");
            }
            Assert.That(held, Is.GreaterThan(60));
        }

        [Test]
        public void TheBoothKeepsLinesForLaterInACareer()
        {
            HashSet<string> Said(int careerMatches)
            {
                var said = new HashSet<string>();
                for (int i = 0; i < 40; i++)
                {
                    var cfg = Cfg(i); cfg.CareerMatches = careerMatches;
                    var bank = new CommentaryBank(i); var ctx = new MatchCommentaryContext { Config = cfg };
                    foreach (var e in Run(cfg).Events) if (e.Type == MatchEventType.HopeSpot) said.Add(bank.ForEvent(e, ctx).Replace("A", "").Replace("B", ""));
                }
                return said;
            }
            Assert.That(Said(Balance.CommentaryLaterMatches * 2).Except(Said(0)).Count(), Is.GreaterThan(12), "calls never heard in the first matches");
        }

        [Test]
        public void ARematchNeverTellsTheStoryOfTheLastOne()
        {
            for (int i = 0; i < 400; i++)
            {
                var first = Run(Cfg(i));
                var c = Cfg(i + 5000);
                c.TeamA = Cfg(i).TeamA; c.TeamB = Cfg(i).TeamB; c.Tier = i % 4;
                c.LastStoryBetween = first.Story; c.LastWinnerTeam = first.WinningTeam; c.LastFinishName = "Junkyard Driver";
                var again = Run(c);
                if (again.Story != MatchStory.Plain) Assert.That(again.Story, Is.Not.EqualTo(first.Story), $"pair {i}");
            }
        }

        [Test]
        public void TagTutorialAndSpecialRulesMatchesStayPlain()
        {
            var tag = MatchConfig.Tag(WrestlerSnapshot.Uniform("A1", 60), WrestlerSnapshot.Uniform("A2", 60), WrestlerSnapshot.Uniform("B1", 60), WrestlerSnapshot.Uniform("B2", 60), 1, 5);
            var tutorial = Cfg(1); tutorial.Tutorial = true;
            var falls = Cfg(1); falls.Stipulation = MatchStipulation.TwoOutOfThreeFalls;
            foreach (var c in new[] { tag, tutorial, falls })
            {
                c.Story = MatchStory.Auto;
                Assert.That(MatchStories.CanTell(c), Is.False);
                Assert.That(Run(c).Story, Is.EqualTo(MatchStory.Plain));
            }
        }

        [Test]
        public void ACareerRemembersHowTheLastMeetingEnded()
        {
            int rematches = 0; var stories = new HashSet<MatchStory>();
            for (int c = 0; c < 4; c++)
            {
                var o = CareerTestUtil.Options(900 + c);
                o.SimOverride = cfg =>
                {
                    if (cfg.LastWinnerTeam >= 0)
                    {
                        rematches++;
                        Assert.That(cfg.LastFinishName, Is.Not.Empty);
                    }
                    var r = new MatchSimulator(cfg).RunToEnd();
                    if (r.Story != MatchStory.Plain && cfg.LastStoryBetween > MatchStory.Auto) Assert.That(r.Story, Is.Not.EqualTo(cfg.LastStoryBetween));
                    stories.Add(r.Story);
                    return r;
                };
                CareerTestUtil.RunUntil(CareerManager.NewCareer(o), _ => false, 200);
            }
            Assert.That(rematches, Is.GreaterThan(10));
            Assert.That(stories.Count, Is.GreaterThanOrEqualTo(7));
        }

        [Test]
        public void TheBoothNeverSaysHimOrHer()
        {
            var bank = new CommentaryBank(3);
            var bad = new Regex(@"\b(he|him|his|himself|she|her|hers|herself)\b", RegexOptions.IgnoreCase);
            bank.Composer.History = new List<string>(); bank.Composer.RemembersAll = true; // new lines first: every line gets its turn
            foreach (var key in CommentaryBank.EventKeys)
                for (int i = 0; i < 40 + bank.Composer.Count(key) * 4; i++)
                {
                    string line = bank.Composer.Compose(key, new Dictionary<string, string>());
                    Assert.That(bad.IsMatch(line), Is.False, key + ": " + line);
                }
        }

        [Test]
        public void ReserveLinesOpenBitByBit_AndTheBoothRemembersWhatItSaid()
        {
            var bank = new CommentaryBank(3); var c = bank.Composer;
            foreach (var key in new[] { "move.big", "land", "nearfall", "kickout", "seq.counter", "signature", "comeback" })
            {
                c.Opened = 0; int first = c.OpenCount(key);
                c.Opened = 0.5; int half = c.OpenCount(key);
                c.Opened = 7; int all = c.OpenCount(key);
                Assert.That(first, Is.GreaterThanOrEqualTo(6), key);
                Assert.That(half, Is.GreaterThan(first + 5), key);
                Assert.That(all, Is.EqualTo(c.Count(key)).And.GreaterThan(half + 5), key);
            }
            // The memory is the save's list, so a new bank (the next match, or the game started again) goes on from it.
            var heard = new List<string>();
            for (int i = 0; i < 60; i++)
            {
                var next = new TemplateComposer(i) { History = heard, RemembersAll = true, Opened = 0 };
                next.Register("k", "one", "two", "three"); next.Reserve("k", "four", "five", "six");
                string line = next.Compose("k");
                Assert.That(line, Is.EqualTo("one").Or.EqualTo("two").Or.EqualTo("three"), "the reserve is closed");
                Assert.That(heard.Count, Is.EqualTo(heard.Distinct().Count()));
            }
            Assert.That(heard.Count, Is.EqualTo(3));
            var later = new TemplateComposer(5) { History = heard, RemembersAll = true };
            later.Register("k", "one", "two", "three"); later.Reserve("k", "four", "five", "six");
            var said = Enumerable.Range(0, 12).Select(_ => later.Compose("k")).ToList();
            Assert.That(said.Distinct().Count(), Is.EqualTo(6));
        }

        [Test]
        public void TheBoothCountsRight()
        {
            int streaks = 0, agains = 0, milestones = 0;
            var word = new[] { "zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten" };
            for (int i = 0; i < 250; i++)
            {
                var cfg = Cfg(i); cfg.CareerMatches = i % 2 == 0 ? 49 : 50;
                var bank = new CommentaryBank(i); bank.Composer.History = new List<string>(); bank.Composer.RemembersAll = true;
                var ctx = new MatchCommentaryContext { Config = cfg };
                int row = 0, by = -1; var landed = new Dictionary<string, int>();
                foreach (var e in Run(cfg).Events)
                {
                    bank.NoteHit(e);
                    if (e.Type != MatchEventType.Move || !e.Hit || e.Depth > 0 || e.Target < 0) continue;
                    var mv = MoveCatalog.ByName(e.MoveName);
                    if (mv == null || mv.Value < 2 || mv.Kind == MoveKind.Chain || mv.Kind == MoveKind.Taunt) continue;
                    row = by == e.Actor ? row + 1 : 1; by = e.Actor;
                    string move = e.Actor + e.MoveName; landed[move] = landed.TryGetValue(move, out int n) ? n + 1 : 1;
                    int before = bank.Composer.History.Count;
                    string line = bank.RoutineLine(e, ctx);
                    Assert.That(line, Is.Not.Empty.And.Not.Contains("{"));
                    string key = bank.Composer.History.Last().Split('#')[0], low = line.ToLowerInvariant();
                    string Num(int v) => v < word.Length ? word[v] : v.ToString();
                    if (key == "fact.streak") { streaks++; Assert.That(low, Does.Contain(Num(row)), line); }
                    if (key == "fact.again") { agains++; Assert.That(landed[move], Is.GreaterThanOrEqualTo(3), line); }
                    if (key == "fact.milestone") { milestones++; Assert.That(cfg.CareerMatches, Is.EqualTo(49)); Assert.That(line, Does.Contain("50")); }
                }
            }
            Assert.That(streaks, Is.GreaterThan(20)); Assert.That(agains, Is.GreaterThan(20)); Assert.That(milestones, Is.GreaterThan(20));
        }

        [Test]
        public void EverySurpriseIsCalled()
        {
            var bank = new CommentaryBank(3);
            foreach (var key in new[] { "surprise.doubledown", "surprise.stolen", "surprise.limb", "surprise.nine", "surprise.early", "surprise.flash", "finisher.stolen", "kickout.defiant", "nearfall.one" })
                Assert.That(bank.Composer.Count(key), Is.GreaterThanOrEqualTo(4), key);
        }

        [Test]
        public void AKickoutAtOne_IsNotCountedToTwo()
        {
            int seen = 0;
            for (int i = 0; i < 1500 && seen < 15; i++)
            {
                var cfg = Cfg(i); var r = Run(cfg);
                if (r.Surprise != MatchSurprise.AtOne) continue;
                seen++;
                var bank = new CommentaryBank(i); var ctx = new MatchCommentaryContext { Config = cfg };
                int tick = r.Events.Single(e => e.Type == MatchEventType.Surprise).Tick;
                foreach (var e in r.Events) bank.NoteHit(e);
                var fall = r.Events.First(e => e.Tick == tick && e.Type == MatchEventType.NearFall);
                Assert.That(bank.ForEvent(fall, ctx).ToLowerInvariant(), Does.Not.Contain("two"));
            }
            Assert.That(seen, Is.EqualTo(15));
        }

        [Test]
        public void TheHurtPart_ReadsFromTheBackRow_InTheLimbStoryAndTheLegPlan()
        {
            for (int i = 0; i < 40; i++)
            {
                var types = (Archetype[])System.Enum.GetValues(typeof(Archetype));
                foreach (bool plan in new[] { true, false })
                {
                    var cfg = MatchConfig.Singles(WrestlerSnapshot.Uniform("A", 50, types[i % 4]), WrestlerSnapshot.Uniform("B", 50, types[i / 4 % 4]), i % 4, 900 + i);
                    if (plan) cfg.PlanA = GamePlan.WorkLeg; else cfg.Story = MatchStory.Limb;
                    var sim = new MatchSimulator(cfg);
                    int ticks = 0, seen = 0;
                    while (!sim.IsOver)
                    {
                        sim.Step(); ticks++;
                        var b = sim.HurtPart(2); var a = sim.HurtPart(0); // the second team starts at slot 2
                        if (b != BodyPart.None || (!plan && a != BodyPart.None)) seen++;
                        if (plan && b != BodyPart.None) Assert.That(b, Is.EqualTo(BodyPart.Leg));
                        if (!plan) Assert.That(a != BodyPart.Neck && b != BodyPart.Neck, "seed " + (900 + i));
                    }
                    Assert.That(seen, Is.GreaterThan(ticks / 4), (plan ? "plan " : "story ") + (900 + i));
                }
            }
        }
    }
}
