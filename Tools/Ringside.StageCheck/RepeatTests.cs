using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Ringside.Presentation;
using Ringside.Sim;

namespace Ringside.StageCheck
{
    /// <summary>How often one wrestler shows the same move (by the label on screen) in one match.</summary>
    public class RepeatTests
    {
        [Test]
        public void NobodyDoesTheSameMoveAllNight()
        {
            StageRunner.LoadArt();
            var errors = new List<string>();
            var types = new[] { Archetype.Powerhouse, Archetype.Technician, Archetype.HighFlyer, Archetype.Showman };
            var most = types.ToDictionary(t => t, t => new List<int>());
            var what = types.ToDictionary(t => t, t => new Dictionary<string, int>());
            for (int i = 0; i < 40; i++)
            {
                var cfg = StageRunner.Config(i * 3 + 1);
                cfg.Stipulation = MatchStipulation.Standard;
                cfg.TeamA[0].Archetype = types[i % 4]; cfg.TeamB[0].Archetype = types[(i / 4 + i) % 4];
                MatchDirector director = null;
                StageRunner.OnFrame = (d, f) => director = d;
                StageRunner.Play(cfg, false, errors, out _);
                StageRunner.OnFrame = null;
                foreach (var (slot, w) in new[] { (0, cfg.TeamA[0]), (2, cfg.TeamB[0]) })
                {
                    var by = director.Shown.By(slot).Where(k => k.Key != "IRISH WHIP" && k.Key != "CORNER WHIP").OrderByDescending(k => k.Value).ToList();
                    if (by.Count == 0) continue;
                    most[w.Archetype].Add(by[0].Value);
                    foreach (var k in by.Where(k => k.Value >= 4)) what[w.Archetype][k.Key] = what[w.Archetype].TryGetValue(k.Key, out int n) ? n + 1 : 1;
                }
            }
            foreach (var t in types)
                TestContext.Progress.WriteLine($"{t,-11} most repeated move {most[t].Average():0.0}x, 4 or more in {100.0 * most[t].Count(x => x >= 4) / most[t].Count:0}% of matches: {string.Join(", ", what[t].OrderByDescending(k => k.Value).Take(6).Select(k => k.Key + " " + k.Value))}");
            var all = most.Values.SelectMany(x => x).ToList();
            Assert.That(errors, Is.Empty);
            Assert.That(all.Average(), Is.LessThan(3.1));
            Assert.That(all.Count(x => x >= 5) / (double)all.Count, Is.LessThan(0.1));
        }
    }
}
