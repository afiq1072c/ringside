using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Ringside.Presentation;
using Ringside.Sim;

namespace Ringside.StageCheck
{
    /// <summary>How a match reads to someone watching at 1x: real length, moves a minute, how many of them are Irish whips.</summary>
    public class PaceTests
    {
        public sealed class Watch { public string Kind; public double Seconds, Moves, Whips, Lines; public List<double> At = new List<double>(); }

        static Watch Play(string kind, MatchConfig cfg, List<string> errors)
        {
            StageLog.Lines.Clear();
            StageRunner.Play(cfg, false, errors, out int frames);
            var moves = StageLog.Lines.Where(l => l.Kind == "move").ToList();
            double secs = StageRunner.WatchedSeconds;
            double bell = frames / 60.0 - secs;
            return new Watch
            {
                Kind = kind, Seconds = secs, Moves = moves.Count, Whips = moves.Count(m => m.Text.StartsWith("IRISH WHIP", StringComparison.OrdinalIgnoreCase)),
                Lines = StageLog.Lines.Count(l => l.Kind == "say"), At = moves.Select(m => (m.At - bell) / secs).ToList(),
            };
        }

        static MatchConfig Cfg(string kind, int seed)
        {
            var c = StageRunner.Config(kind.StartsWith("tag") ? seed * 3 : seed * 3 + 1);
            c.Stipulation = MatchStipulation.Standard; c.Stakes = kind.EndsWith("big") ? Stakes.Title : Stakes.Standard;
            return c;
        }

        [Test]
        public void MovesPerMinuteAndLength()
        {
            StageRunner.LoadArt();
            var errors = new List<string>();
            foreach (var kind in new[] { "singles", "singles big", "tag", "tag big" })
            {
                var w = Enumerable.Range(1, 12).Select(s => Play(kind, Cfg(kind, s), errors)).ToList();
                double min = w.Sum(x => x.Seconds) / 60.0;
                var parts = new double[5];
                foreach (var x in w) foreach (var a in x.At) parts[Math.Max(0, Math.Min(4, (int)(a * 5)))]++;
                TestContext.Progress.WriteLine($"{kind,-12} length {w.Average(x => x.Seconds):0} s ({w.Min(x => x.Seconds):0}-{w.Max(x => x.Seconds):0}), moves/min {w.Sum(x => x.Moves) / min:0.0}, whips {100 * w.Sum(x => x.Whips) / w.Sum(x => x.Moves):0}%, lines/min {w.Sum(x => x.Lines) / min:0.0}, moves/min by fifth {string.Join(" ", parts.Select(p => (p / (min / 5)).ToString("0")))}");
            }
            Assert.That(errors, Is.Empty);
        }

        [Test, Explicit]
        public void Script()
        {
            StageRunner.LoadArt();
            StageLog.Lines.Clear();
            StageRunner.Play(int.Parse(Environment.GetEnvironmentVariable("STAGE_SEED") ?? "1"), false, new List<string>(), out _);
            foreach (var l in StageLog.Lines) TestContext.Progress.WriteLine($"{l.At,6:0.0} {l.Kind,-6} {l.Text}");
        }
    }
}
