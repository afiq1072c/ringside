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
    }
}
