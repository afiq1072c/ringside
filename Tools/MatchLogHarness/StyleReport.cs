using System;
using System.Collections.Generic;
using System.Linq;
using Ringside.Animation;
using Ringside.Career;
using Ringside.Sim;

namespace Ringside.Tools
{
    /// <summary>
    /// How different the four wrestler types look and what that does to the results. "On screen" is after FightCut, with the
    /// animation the match view would pick, so it is what the audience sees. The guess is a naive Bayes reader of one man's
    /// moves: 25% is a coin toss between the four types, 100% means you could always name the type.
    /// </summary>
    static class StyleReport
    {
        static readonly Archetype[] Types = { Archetype.Powerhouse, Archetype.Technician, Archetype.HighFlyer, Archetype.Showman };

        static WrestlerSnapshot Man(string name, Archetype a, int stat, bool profile)
        {
            var w = WrestlerSnapshot.Uniform(name, stat, a);
            if (!profile) return w;
            // the career presets' shape: strong where the type is strong, weak where it is weak, same average
            switch (a)
            {
                case Archetype.Powerhouse: w.Power += 14; w.Toughness += 8; w.Speed -= 14; w.Charisma -= 8; break;
                case Archetype.Technician: w.Stamina += 12; w.Toughness += 4; w.Speed += 2; w.Power -= 6; w.Charisma -= 12; break;
                case Archetype.HighFlyer: w.Speed += 16; w.Stamina += 2; w.Power -= 12; w.Toughness -= 6; break;
                default: w.Charisma += 16; w.Speed += 2; w.Toughness -= 10; w.Stamina -= 8; break;
            }
            return w;
        }

        sealed class Seen { public Archetype Type; public List<string> At30 = new List<string>(), At60 = new List<string>(), All = new List<string>(); public int Whips, Shown; public double Seconds; }

        static List<Seen> Watch(MatchConfig cfg)
        {
            var cut = FightCut.Build(cfg, t => MatchPacing.ClockSeconds(t, Balance.PaceScaleNormal));
            var pacer = new FightPacer(cut, MatchPacing.ClockSeconds(cut.Ticks, Balance.PaceScaleNormal) * Balance.PlayRate1x);
            var men = new[] { new Seen { Type = cfg.TeamA[0].Archetype }, null, new Seen { Type = cfg.TeamB[0].Archetype }, null };
            double time = 0;
            for (int t = 1; t <= cut.Ticks; t++)
            {
                if (!cut.Shows(t)) continue;
                foreach (var e in cut.EventsAt(t))
                {
                    if (e.Type != MatchEventType.Move || e.Actor < 0 || men[e.Actor] == null || e.MoveName == MoveCatalog.FinisherMoveId) continue;
                    var m = men[e.Actor];
                    string shown = MoveVariants.Pick(e.MoveName, m.Type, t, e.Actor);
                    m.All.Add(shown); m.Shown++;
                    if (FightCut.IsWhip(e.MoveName)) m.Whips++;
                    if (time <= 30) m.At30.Add(shown);
                    if (time <= 60) m.At60.Add(shown);
                }
                time += pacer.HoldAfter(t, 0) / Balance.PlayRate1x;
            }
            men[0].Seconds = men[2].Seconds = time;
            return new List<Seen> { men[0], men[2] };
        }

        static double Guess(List<Seen> train, List<Seen> test, Func<Seen, List<string>> moves)
        {
            var vocab = new HashSet<string>(train.SelectMany(moves));
            var counts = Types.ToDictionary(a => a, a => train.Where(s => s.Type == a).SelectMany(moves).GroupBy(m => m).ToDictionary(g => g.Key, g => g.Count()));
            var totals = Types.ToDictionary(a => a, a => counts[a].Values.Sum());
            int right = 0;
            foreach (var s in test)
            {
                var best = Types.OrderByDescending(a => moves(s).Sum(m => Math.Log(((counts[a].TryGetValue(m, out int c) ? c : 0) + 0.5) / (totals[a] + 0.5 * vocab.Count)))).First();
                if (best == s.Type) right++;
            }
            return right * 100.0 / test.Count;
        }

        public static void Run(int n)
        {
            Console.WriteLine($"== styles ({n} singles per block) ==");
            var seen = new List<Seen>();
            for (int i = 0; i < n; i++)
                seen.AddRange(Watch(MatchConfig.Singles(Man("A" + i % 50, Types[i % 4], 60, true), Man("B" + i % 47, Types[i / 4 % 4], 60, true), i / 16 % 4, 31000 + i)));
            foreach (var a in Types)
            {
                var mine = seen.Where(s => s.Type == a).ToList();
                double total = mine.Sum(s => s.Shown);
                var top = mine.SelectMany(s => s.All).GroupBy(m => m).OrderByDescending(g => g.Count()).Take(10).Select(g => $"{g.Key} {g.Count() / total * 100:0.0}%");
                Console.WriteLine($"{a,-10} moves/min {total / mine.Sum(s => s.Seconds) * 60:0.0}  whips {mine.Sum(s => s.Whips) / total * 100:0.0}%  " + string.Join(", ", top));
            }
            var train = seen.Where((s, i) => i / 2 % 2 == 0).ToList(); var test = seen.Where((s, i) => i / 2 % 2 == 1).ToList();
            Console.WriteLine($"type guessed from what is on screen: 30 s {Guess(train, test, s => s.At30):0}%, 60 s {Guess(train, test, s => s.At60):0}%, whole match {Guess(train, test, s => s.All):0}%  (moves per man in 30 s: {seen.Average(s => s.At30.Count):0.0})");

            foreach (bool profile in new[] { false, true })
            {
                Console.WriteLine(profile ? "row beats column, typical stats for the type:" : "row beats column, all stats equal:");
                foreach (var a in Types)
                {
                    var cells = new List<string>(); double all = 0;
                    foreach (var b in Types)
                    {
                        int won = 0;
                        for (int i = 0; i < n; i++)
                        {
                            bool swap = i % 2 == 1;
                            var x = Man("A", a, 60, profile); var y = Man("B", b, 60, profile);
                            var r = new MatchSimulator(swap ? MatchConfig.Singles(y, x, i / 2 % 4, 52000 + i) : MatchConfig.Singles(x, y, i / 2 % 4, 52000 + i)).RunToEnd();
                            if (r.WinningTeam == (swap ? 1 : 0)) won++;
                        }
                        cells.Add($"{won * 100.0 / n,5:0.0}"); all += won * 100.0 / n;
                    }
                    Console.WriteLine($"  {a,-10} {string.Join(" ", cells)}   avg {all / 4:0.0}");
                }
            }

            Console.WriteLine("how matches end (generated opponents, as in a career):");
            var rng = new Random(5);
            var byWinner = Types.ToDictionary(a => a, a => new Dictionary<string, int>());
            for (int tier = 0; tier < 4; tier++)
            {
                var ends = new Dictionary<string, int>(); double ticks = 0;
                for (int i = 0; i < n; i++)
                {
                    WrestlerSnapshot Gen()
                    {
                        var t = PresetWrestlers.Generate(rng, tier);
                        return new WrestlerSnapshot { Name = t.Name, Archetype = t.Archetype, Power = t.Power, Speed = t.Speed, Toughness = t.Toughness, Charisma = t.Charisma, Stamina = t.Stamina,
                                                      Traits = t.Traits.ToList(), FinisherName = t.Finisher, FinisherType = t.FinisherType };
                    }
                    var cfg = MatchConfig.Singles(Gen(), Gen(), tier, 71000 + tier * n + i);
                    var r = new MatchSimulator(cfg).RunToEnd();
                    var end = r.Events.Last(e => MatchEventTypes.IsFinish(e.Type));
                    bool fin = r.Events.Any(e => e.Type == MatchEventType.Finisher && e.Tick == end.Tick);
                    string how = end.Type == MatchEventType.CountOut ? "count-out" : end.Type == MatchEventType.Disqualification ? "disqualification" : end.Type == MatchEventType.Submission ? "submission" : fin ? "finisher pin" : "other pin";
                    ends[how] = ends.TryGetValue(how, out int c) ? c + 1 : 1;
                    var w = byWinner[(r.WinnerSlot < 2 ? cfg.TeamA : cfg.TeamB)[0].Archetype];
                    w[how] = w.TryGetValue(how, out c) ? c + 1 : 1;
                    ticks += r.Ticks;
                }
                Console.WriteLine($"  T{tier}: " + string.Join(", ", ends.OrderByDescending(e => e.Value).Select(e => $"{e.Key} {e.Value * 100.0 / n:0.0}%")) + $"  avg ticks {ticks / n:0}");
            }
            foreach (var a in Types) { double t = byWinner[a].Values.Sum(); Console.WriteLine($"  won by a {a}: " + string.Join(", ", byWinner[a].OrderByDescending(e => e.Value).Select(e => $"{e.Key} {e.Value / t * 100:0.0}%"))); }
        }
    }
}
