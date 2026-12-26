using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Ringside.StageCheck
{
    public class StageTests
    {
        /// <summary>
        /// A step this long in one frame (px) reads as a teleport. Quick legitimate moves (a charge, a dive, a fast first
        /// stride) stay under 24 px; the faults this guards against were 40 to 160 px.
        /// </summary>
        internal const float TeleportPx = 24f;

        [Test]
        public void NobodyTeleports()
        {
            StageRunner.LoadArt();
            var errors = new List<string>();
            var all = new List<Jump>();
            long frames = 0;
            for (int seed = 1; seed <= 150; seed++) { all.AddRange(StageRunner.Play(seed, seed % 10 == 0, errors, out int f)); frames += f; }
            TestContext.Progress.WriteLine($"{frames} frames, {all.Count} jumps, {errors.Count} errors");
            foreach (var lim in new[] { 10, 12, 14, 18, 24, 30 })
                TestContext.Progress.WriteLine($"size>={lim}: {all.Count(j => Math.Max(Math.Abs(j.Dx), Math.Abs(j.Dy)) >= lim)}");
            foreach (var e in errors.Take(10)) TestContext.Progress.WriteLine(e);
            foreach (var g in all.GroupBy(j => (j.Slot == 4 ? "ref " : "") + Sig(j)).OrderByDescending(g => g.Count()).Take(40))
                TestContext.Progress.WriteLine($"--- {g.Count()} x {g.Key}\n  {g.First()}");

            Assert.That(errors, Is.Empty);
            var teleports = all.Where(j => Math.Max(Math.Abs(j.Dx), Math.Abs(j.Dy)) >= TeleportPx).ToList();
            Assert.That(teleports, Is.Empty, $"{teleports.Count} teleports, first: {teleports.FirstOrDefault()}");
        }

        [Test, Explicit]
        public void Trace()
        {
            StageRunner.LoadArt();
            var a = Environment.GetEnvironmentVariable("STAGE_TRACE").Split(':').Select(int.Parse).ToArray();
            StageRunner.Play(a[0], a[0] % 10 == 0, new List<string>(), out _, a[1], a[2]);
        }

        static string Sig(Jump j)
        {
            string Pick(string s, string key) { int i = s.IndexOf(key + "="); if (i < 0) return ""; i += key.Length + 1; int e = s.IndexOfAny(new[] { ' ', '\n' }, i); return e < 0 ? s.Substring(i) : s.Substring(i, e - i); }
            var lines = j.Detail.Split('\n');
            if (lines.Length < 3) return j.Detail;
            string S(string l) => (l.Contains("referee") ? l.Trim() : l.Trim().Split(' ')[1] + " mv=" + (Pick(l, "move").Length > 0 ? "y" : "n") + " p=" + (Pick(l, "path") == "-" ? "n" : "y") + " lock=" + Pick(l, "lock"));
            return S(lines[1]) + " -> " + S(lines[2]);
        }
    }
}
