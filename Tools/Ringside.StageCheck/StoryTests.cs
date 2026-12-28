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
    }
}
