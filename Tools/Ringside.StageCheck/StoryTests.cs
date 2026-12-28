using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Ringside.Presentation;
using Ringside.Sim;

namespace Ringside.StageCheck
{
    /// <summary>The surprises and the attack at the bell as the real director stages them.</summary>
    public class StoryTests
    {
        static MatchConfig Find(int from, Func<MatchResult, bool> which, out MatchResult found)
        {
            for (int seed = from; seed < from + 4000; seed++)
            {
                var cfg = StageRunner.Config(seed);
                if (!MatchStories.CanTell(cfg)) continue;
                var r = new MatchSimulator(cfg).RunToEnd();
                if (which(r)) { found = r; return cfg; }
            }
            throw new InvalidOperationException("no such match");
        }

        [Test]
        public void SurprisesPlayWithoutFaults()
        {
            StageRunner.LoadArt();
            var errors = new List<string>();
            var jumps = new List<Jump>();
            void Watch(string name, int from, Func<MatchResult, bool> which, string banner)
            {
                var cfg = Find(from, which, out var r);
                StageLog.Lines.Clear();
                jumps.AddRange(StageRunner.Play(cfg, false, errors, out _));
                var b = StageLog.Lines.FirstOrDefault(l => l.Kind == "banner" && l.Text.IndexOf(banner, StringComparison.OrdinalIgnoreCase) >= 0);
                TestContext.Progress.WriteLine($"{name,-11} seed {cfg.Seed,4} {r.Story,-10} tier {cfg.Tier}  '{b.Text}' at {b.At:0.0} s of {StageRunner.WatchedSeconds:0}");
                Assert.That(b.Text, Is.Not.Null, name + " has no banner");
            }
            for (int k = 0; k < 2; k++)
            {
                int from = 1 + k * 1500;
                Watch("ambush", from, r => r.Story == MatchStory.Ambush, "BEFORE THE BELL");
                Watch("double down", from, r => r.Surprise == MatchSurprise.DoubleDown, "BOTH DOWN");
                Watch("stolen", from, r => r.Surprise == MatchSurprise.Stolen && r.Events.Any(e => e.Type == MatchEventType.Finisher && r.Events.Any(s => s.Type == MatchEventType.Surprise && s.Tick == e.Tick)), "own finisher");
                Watch("at one", from, r => r.Surprise == MatchSurprise.AtOne, "AT ONE");
                Watch("limb", from, r => r.Surprise == MatchSurprise.LimbGives, "GIVES OUT");
                Watch("at nine", from, r => r.Surprise == MatchSurprise.BackAtNine, "AT NINE");
                Watch("early", from, r => r.Surprise == MatchSurprise.EarlyTry, "!");
                Watch("flash pin", from, r => r.Surprise == MatchSurprise.FlashPin, "WINNER");
            }
            Assert.That(errors, Is.Empty);
            var far = jumps.Where(j => Math.Max(Math.Abs(j.Dx), Math.Abs(j.Dy)) >= 24f).ToList();
            Assert.That(far, Is.Empty, $"{far.Count} teleports, first: {far.FirstOrDefault()}");
        }

        /// <summary>The ambush is an attack before the bell, a man whose arm or leg is worked on is seen nursing it, and the camera is mostly on the two of them.</summary>
        [Test]
        public void TheStoriesAreSeen_AndTheCameraIsClose()
        {
            StageRunner.LoadArt();
            var errors = new List<string>();
            const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
            object Get(object o, string f) => o.GetType().GetField(f, any).GetValue(o);
            var seen = new Dictionary<string, int>();
            int frames = 0, close = 0; bool struckFirst = false;
            void Watch(MatchStory story, bool entrances)
            {
                seen.Clear(); struckFirst = false; frames = close = 0;
                StageRunner.OnFrame = (d, f) =>
                {
                    foreach (var v in (System.Collections.IEnumerable)Get(d, "_views"))
                    {
                        if (v == null) continue;
                        string s = ((Ringside.Animation.PoseAnimator)Get(v, "Anim")).Pixel.CurrentSprite ?? "";
                        seen[s] = seen.TryGetValue(s, out int n) ? n + 1 : 1;
                        if (s == "ambush-strike" && !(bool)Get(d, "_bellRung")) struckFirst = true;
                    }
                    frames++;
                    if (((CameraRig)Get(d, "_cam")).View.Scale > 6) close++;
                };
                try { StageRunner.Play(Find(1, r => r.Story == story, out _), entrances, errors, out _); }
                finally { StageRunner.OnFrame = null; }
            }
            foreach (bool entrances in new[] { false, true })
            {
                Watch(MatchStory.Ambush, entrances);
                Assert.That(struckFirst, Is.True, "entrances " + entrances);
            }
            Watch(MatchStory.Limb, false);
            int nursing = seen.Where(k => k.Key.StartsWith("hurt-arm") || k.Key.StartsWith("hurt-leg") || k.Key.StartsWith("hurt-back-hold") || k.Key.StartsWith("hurt-neck") || k.Key.StartsWith("limp")).Sum(k => k.Value);
            TestContext.Progress.WriteLine($"limb story: nursing it {nursing / 60.0:0} s, camera close {100.0 * close / frames:0}%");
            Assert.That(nursing, Is.GreaterThan(5 * 60));
            Assert.That(close / (double)frames, Is.GreaterThan(0.6));
            Assert.That(errors, Is.Empty);
        }

        /// <summary>The story's last fight looks like no other: closer all night, the hall dark until somebody has won, no longer than a big match.</summary>
        [Test]
        public void TheLastFightIsSeenCloser_InADarkHall()
        {
            StageRunner.LoadArt();
            var errors = new List<string>();
            const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
            (double Wide, double Close, double Seconds, int Trips) Watch(int seed, bool final)
            {
                int frames = 0, wide = 0, close = 0, dark = 0;
                StageRunner.OnFrame = (d, f) =>
                {
                    int scale = ((CameraRig)d.GetType().GetField("_cam", any).GetValue(d)).View.Scale;
                    frames++; if (scale <= 6) wide++; if (scale >= 10) close++; if (PixelArenaView.Dark) dark++;
                };
                var c = StageRunner.MakeFinal(StageRunner.Config(seed)); c.Showdown = final;
                try { StageRunner.Play(c, false, errors, out _); }
                finally { StageRunner.OnFrame = null; }
                Assert.That(PixelArenaView.Dark, Is.False, "the lights are up at the end");
                Assert.That(dark / (double)frames, final ? Is.GreaterThan(0.9) : Is.EqualTo(0.0));
                var r = new MatchSimulator(c).RunToEnd();
                TestContext.Progress.WriteLine($"{(final ? "final " : "grudge")} seed {seed,3} {r.Story,-10} {r.Surprise,-10} {StageRunner.WatchedSeconds,4:0} s, wide {100.0 * wide / frames:0}%, close {100.0 * close / frames:0}%, outside {r.OutsideSequences}");
                return (wide / (double)frames, close / (double)frames, StageRunner.WatchedSeconds, r.OutsideSequences);
            }
            var finals = new List<(double Wide, double Close, double Seconds, int Trips)>(); var others = new List<(double Wide, double Close, double Seconds, int Trips)>();
            foreach (int seed in new[] { 4, 7, 11, 13, 19, 23 }) { finals.Add(Watch(seed, true)); others.Add(Watch(seed, false)); }
            Assert.That(errors, Is.Empty);
            Assert.That(finals.Average(x => x.Close), Is.GreaterThan(0.5).And.GreaterThan(others.Average(x => x.Close) * 1.6));
            Assert.That(finals.Average(x => x.Wide), Is.LessThan(0.12));
            Assert.That(finals.Average(x => x.Seconds), Is.InRange(270, 420));
        }

        /// <summary>A clinic is told in holds that last: the two are locked up for seconds at a time, and longer in all than in an ordinary match.</summary>
        [Test]
        public void AClinicIsSeenInItsHolds()
        {
            StageRunner.LoadArt();
            var errors = new List<string>();
            const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
            object Get(object o, string f) => o.GetType().GetField(f, any).GetValue(o);
            (double Share, double Longest) Watch(MatchStory story, int from)
            {
                int frames = 0, held = 0, run = 0, best = 0;
                StageRunner.OnFrame = (d, f) =>
                {
                    frames++;
                    if (Get(d, "_lock") != null) { held++; run++; best = Math.Max(best, run); } else run = 0;
                };
                try { StageRunner.Play(Find(from, r => r.Story == story, out _), false, errors, out _); }
                finally { StageRunner.OnFrame = null; }
                return (held / (double)frames, best / 60.0);
            }
            double clinic = 0, classic = 0;
            for (int i = 0; i < 3; i++)
            {
                var c = Watch(MatchStory.Clinic, 1 + i * 400); var k = Watch(MatchStory.Classic, 1 + i * 400);
                TestContext.Progress.WriteLine($"locked up: clinic {100 * c.Share:0}% (longest {c.Longest:0.0} s), classic {100 * k.Share:0}% (longest {k.Longest:0.0} s)");
                clinic += c.Share; classic += k.Share;
                Assert.That(c.Longest, Is.GreaterThan(4.0));
            }
            Assert.That(clinic, Is.GreaterThan(classic * 1.5));
            Assert.That(errors, Is.Empty);
        }

        /// <summary>Limb work must be seen every time, not only when the winner happens to do it: the moves that go for the part, and the man holding it.</summary>
        [Test]
        public void LimbWorkIsSeen_InTheStoryAndInTheLegPlan()
        {
            StageRunner.LoadArt();
            var errors = new List<string>();
            const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
            string Label(string seq) => Ringside.Animation.MoveCaptions.For(seq);
            foreach (bool plan in new[] { true, false })
            {
                var nursed = new List<double>(); var moves = new List<int>(); var which = new List<string>(); var what = new Dictionary<string, int>();
                for (int i = 0; i < 8; i++)
                {
                    MatchConfig cfg;
                    if (plan)
                    {
                        cfg = StageRunner.Config(i * 3 + 1);
                        cfg.Stipulation = MatchStipulation.Standard; cfg.PlanA = GamePlan.WorkLeg;
                        cfg.TeamA[0].Archetype = (Archetype)(i % 4);
                        if (i % 2 == 0) cfg.Stakes = Stakes.Title;
                    }
                    else cfg = Find(1 + i * 60, r => r.Story == MatchStory.Limb, out _);
                    int nursing = 0; MatchDirector director = null; var parts = new HashSet<BodyPart>();
                    StageRunner.OnFrame = (d, f) =>
                    {
                        director = d;
                        foreach (var v in (System.Collections.IEnumerable)d.GetType().GetField("_views", any).GetValue(d))
                        {
                            if (v == null) continue;
                            var anim = (Ringside.Animation.PoseAnimator)v.GetType().GetField("Anim", any).GetValue(v);
                            string s = anim.Pixel.CurrentSprite ?? "";
                            if (anim.Hurts != BodyPart.None) parts.Add(anim.Hurts);
                            if (s.StartsWith("hurt-arm") || s.StartsWith("hurt-leg") || s.StartsWith("hurt-back-hold") || s.StartsWith("limp") || s.StartsWith("arm-walk") || s.StartsWith("back-walk")) nursing++;
                        }
                    };
                    try { StageRunner.Play(cfg, false, errors, out _); } finally { StageRunner.OnFrame = null; }
                    int n = 0;
                    foreach (int slot in plan ? new[] { 0 } : new[] { 0, 2 })
                        foreach (var k in director.Shown.By(slot))
                            if (Ringside.Animation.ExtraMoves.Names.Any(s => Label(s) == k.Key && parts.Contains(Ringside.Animation.ExtraMoves.Works(s))))
                            { n += k.Value; what[k.Key] = what.TryGetValue(k.Key, out int c) ? c + k.Value : k.Value; }
                    nursed.Add(nursing / 60.0); which.Add(string.Join("+", parts)); moves.Add(n);
                }
                TestContext.Progress.WriteLine($"{(plan ? "work the leg" : "limb story  ")}: holding it {string.Join("/", nursed.Select(x => x.ToString("0")))} s, moves at it {string.Join("/", moves)} ({string.Join("/", which)}): {string.Join(", ", what.OrderByDescending(k => k.Value).Select(k => k.Key + " " + k.Value))}");
                Assert.That(nursed.Min(), Is.GreaterThan(30), plan ? "plan" : "story");
                Assert.That(moves.Average(), Is.GreaterThan(4), plan ? "plan" : "story");
                Assert.That(moves.Min(), Is.GreaterThanOrEqualTo(1), plan ? "plan" : "story");
            }
            Assert.That(errors, Is.Empty);
        }
    }
}
