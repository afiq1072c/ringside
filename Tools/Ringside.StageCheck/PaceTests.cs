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
        public sealed class Watch { public string Kind; public double Seconds, Moves, Whips, Lines, Still; public int Stares; public List<double> At = new List<double>(); }

        static Watch Play(string kind, MatchConfig cfg, List<string> errors)
        {
            StageLog.Lines.Clear();
            // standing around: both men up, no move, no path, nothing scripted
            int still = 0, run = 0, stares = 0;
            StageRunner.OnFrame = (d, f) =>
            {
                bool idle = true; int seen = 0;
                foreach (var v in (System.Collections.IEnumerable)typeof(MatchDirector).GetField("_views", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(d))
                {
                    if (v == null) continue;
                    var anim = (Ringside.Animation.PoseAnimator)v.GetType().GetField("Anim").GetValue(v);
                    if (++seen > 2 && kind.StartsWith("singles")) break;
                    if (anim.Core.IsPlaying || v.GetType().GetField("Path").GetValue(v) != null) idle = false;
                }
                if (!idle) { run = 0; return; }
                still++; if (++run == 120) stares++;
            };
            StageRunner.Play(cfg, false, errors, out int frames);
            StageRunner.OnFrame = null;
            var moves = StageLog.Lines.Where(l => l.Kind == "move").ToList();
            double secs = StageRunner.WatchedSeconds;
            double bell = frames / 60.0 - secs;
            return new Watch
            {
                Kind = kind, Seconds = secs, Still = still / 60.0, Stares = stares, Moves = moves.Count, Whips = moves.Count(m => m.Text.StartsWith("IRISH WHIP", StringComparison.OrdinalIgnoreCase)),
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
                TestContext.Progress.WriteLine($"{kind,-12} length {w.Average(x => x.Seconds):0} s ({w.Min(x => x.Seconds):0}-{w.Max(x => x.Seconds):0}), moves/min {w.Sum(x => x.Moves) / min:0.0}, whips {100 * w.Sum(x => x.Whips) / w.Sum(x => x.Moves):0}%, lines/min {w.Sum(x => x.Lines) / min:0.0}, standing around {100 * w.Sum(x => x.Still) / w.Sum(x => x.Seconds):0}% ({w.Sum(x => x.Stares) / min:0.0} times a minute over 2 s), moves/min by fifth {string.Join(" ", parts.Select(p => (p / (min / 5)).ToString("0")))}");
            }
            Assert.That(errors, Is.Empty);
        }

        /// <summary>When every booth line is on screen, by the rules of MatchHud (gone after a while, or once read when the next move starts).</summary>
        public static List<(double From, double To, string Text)> LineEnds(List<(float At, string Kind, string Text)> log)
        {
            var ends = new List<(double From, double To, string Text)>();
            for (int i = 0; i < log.Count; i++)
            {
                if (log[i].Kind != "say") continue;
                double at = log[i].At, to = at + Balance.CommentaryLineSeconds;
                for (int k = i + 1; k < log.Count && log[k].At < to; k++)
                {
                    if (log[k].Kind == "clear") to = log[k].At;
                    else if (log[k].Kind == "next" && at < double.Parse(log[k].Text, System.Globalization.CultureInfo.InvariantCulture)) to = Math.Max(log[k].At, at + Balance.CommentaryReadSeconds);
                }
                ends.Add((at, to, log[i].Text));
            }
            return ends;
        }

        /// <summary>"One... only one!" does not hang over the next exchange: once a new move is labelled, lines about the old one are gone.</summary>
        [Test]
        public void OldLinesGoWhenTheNextMoveStarts()
        {
            StageRunner.LoadArt();
            var errors = new List<string>();
            int lines = 0, stale = 0;
            for (int seed = 1; seed <= 12; seed++)
            {
                StageLog.Lines.Clear();
                StageRunner.Play(seed, false, errors, out _);
                var log = StageLog.Lines.ToList();
                foreach (var l in LineEnds(log))
                {
                    lines++;
                    // (the first label after a line can still be the answer to the move it is about; the second is a new one)
                    var second = log.Where(x => x.Kind == "move" && x.At > l.From + 0.05).Skip(1).FirstOrDefault();
                    if (second.Kind != null && l.To > Math.Max(second.At, l.From + Balance.CommentaryReadSeconds) + 0.05) { stale++; TestContext.Progress.WriteLine($"seed {seed} {l.From:0.0}-{l.To:0.0} {l.Text}"); }
                }
            }
            TestContext.Progress.WriteLine($"{lines} booth lines, {stale} still up over a later move");
            Assert.That(errors, Is.Empty);
            Assert.That(stale, Is.Zero);
        }

        /// <summary>A line that names a move names the one on screen: the label up as it is said, or the one right before.</summary>
        [Test]
        public void TheBoothNamesTheMoveOnScreen()
        {
            StageRunner.LoadArt();
            var errors = new List<string>();
            var matches = new List<List<(string Kind, double At, string Text)>>();
            for (int seed = 1; seed <= 40; seed++)
            {
                StageLog.Lines.Clear();
                StageRunner.Play(seed, false, errors, out _);
                matches.Add(StageLog.Lines.Select(l => (l.Kind, (double)l.At, l.Text)).ToList());
            }
            string Label(string t) => t.Split('/')[0].Trim().ToLowerInvariant();
            var labels = matches.SelectMany(m => m).Where(l => l.Kind == "move").Select(l => Label(l.Text)).Distinct().OrderByDescending(l => l.Length).ToList();
            int named = 0;
            var wrong = new List<string>();
            for (int m = 0; m < matches.Count; m++)
                for (int i = 0; i < matches[m].Count; i++)
                {
                    var l = matches[m][i];
                    if (l.Kind != "say") continue;
                    string text = l.Text.ToLowerInvariant();
                    string said = labels.FirstOrDefault(x => System.Text.RegularExpressions.Regex.IsMatch(text, @"\b(a|an|the) " + System.Text.RegularExpressions.Regex.Escape(x) + @"\b"));
                    if (said == null) continue;
                    named++;
                    var near = matches[m].Where(x => x.Kind == "move" && x.At <= l.At + 0.35 && x.At >= l.At - 6).Select(x => Label(x.Text)).Reverse().Take(2).ToList();
                    // a finisher is called by its own name, which its banner showed as it began
                    bool banner = matches[m].Any(x => x.Kind == "banner" && x.At <= l.At && x.At >= l.At - 40 && x.Text.ToLowerInvariant().Contains(said));
                    if (!near.Contains(said) && !banner) wrong.Add($"match {m + 1} {l.At:0.0} \"{l.Text}\" on screen: {string.Join(", ", near)}");
                }
            TestContext.Progress.WriteLine($"{named} lines name a move, {wrong.Count} the wrong one");
            foreach (var w in wrong.Take(40)) TestContext.Progress.WriteLine("  " + w);
            Assert.That(errors, Is.Empty);
            Assert.That(wrong, Is.Empty);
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
