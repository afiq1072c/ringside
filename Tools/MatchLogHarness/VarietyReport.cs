using System;
using System.Collections.Generic;
using System.Linq;
using Ringside.Sim;

namespace Ringside.Tools
{
    /// <summary>
    /// Do two matches between the same two wrestlers feel different? The same pair meets again and again (only the seed changes)
    /// and the matches are compared by what the audience sees: when the big turns come, in which order, and how it opens and ends.
    /// </summary>
    public static class VarietyReport
    {
        static readonly (Archetype a, Archetype b)[] Pairs =
        {
            (Archetype.Powerhouse, Archetype.HighFlyer), (Archetype.Technician, Archetype.Showman), (Archetype.Powerhouse, Archetype.Powerhouse),
        };

        sealed class Seen { public string Shape, Order, Opening, Ending; public double CutOff, FireUp, Seconds; public MatchResult Result; }

        public static void Run(int n)
        {
            for (int tier = 0; tier < 4; tier++)
                foreach (bool title in new[] { false, true })
                {
                    var all = new List<Seen>();
                    double same = 0, sameOrder = 0, sameOpen = 0, dist = 0; int pairs = 0;
                    foreach (var (a, b) in Pairs)
                    {
                        var set = new List<Seen>();
                        for (int i = 0; i < n / Pairs.Length; i++)
                            set.Add(Look(MatchConfig.Singles(WrestlerSnapshot.Uniform("Ace", 62, a), WrestlerSnapshot.Uniform("Bo", 60, b), tier, 40000 + i * 7, title ? Stakes.Title : Stakes.Standard), title, i > 0 ? set[i - 1] : null));
                        for (int i = 0; i + 1 < set.Count; i++)
                        {
                            pairs++;
                            if (set[i].Shape == set[i + 1].Shape) same++;
                            if (set[i].Order == set[i + 1].Order) sameOrder++;
                            if (set[i].Opening == set[i + 1].Opening) sameOpen++;
                            dist += Distance(set[i].Shape, set[i + 1].Shape) / (double)Math.Max(set[i].Shape.Length, set[i + 1].Shape.Length);
                        }
                        all.AddRange(set);
                    }
                    Console.WriteLine($"Tier {tier} {(title ? "title   " : "standard")}: rematch same turns in the same order {sameOrder * 100 / pairs:0}%, same opening {sameOpen * 100 / pairs:0}%, timelines differ by {dist * 100 / pairs:0}%"
                        + $" | cut-off at {Stat(all.Where(s => s.CutOff > 0).Select(s => s.CutOff))}, fire-up at {Stat(all.Where(s => s.FireUp > 0).Select(s => s.FireUp))}, length {Stat(all.Select(s => s.Seconds / 60))} min");
                    Console.WriteLine("   commonest orders: " + string.Join("  ", all.GroupBy(s => s.Order).OrderByDescending(g => g.Count()).Take(4).Select(g => $"{g.Key} {g.Count() * 100.0 / all.Count:0}%")));
                    Console.WriteLine("   endings: " + string.Join("  ", all.GroupBy(s => s.Ending).OrderByDescending(g => g.Count()).Take(8).Select(g => $"{g.Key} {g.Count() * 100.0 / all.Count:0}%")));
                }
        }

        /// <summary>Each story on its own: does it get told, how it scores, how long it lasts, and does the surprise come up?</summary>
        public static void Stories(int n)
        {
            Archetype[] arch = { Archetype.Powerhouse, Archetype.Technician, Archetype.HighFlyer, Archetype.Showman };
            foreach (bool title in new[] { false, true })
            {
                int same = 0, total = 0, plain = 0; double starsPlain = 0;
                var by = new Dictionary<MatchStory, List<(MatchResult r, double stars, double min, MatchConfig c)>>();
                var sur = new Dictionary<MatchSurprise, int>();
                for (int i = 0; i < n; i++)
                {
                    int tier = i % 4, gap = i / 4 % 5 * 5 - 10;
                    var cfg = MatchConfig.Singles(WrestlerSnapshot.Uniform("Ace", 60 + gap / 2, arch[i % 3]), WrestlerSnapshot.Uniform("Bo", 60 - gap / 2, arch[i / 3 % 4]), tier, 90000 + i * 13, title ? Stakes.Title : Stakes.Standard);
                    cfg.TeamA[0].FinisherName = "Ace Driver"; cfg.TeamB[0].FinisherName = "Bo Bomb";
                    var p = new MatchSimulator(cfg).RunToEnd();
                    starsPlain += Quality.MatchQualityScorer.Score(cfg, p, 50).Stars;
                    cfg.Story = MatchStory.Auto;
                    var r = new MatchSimulator(cfg).RunToEnd();
                    total++; if (r.WinningTeam == p.WinningTeam) same++;
                    if (r.Story == MatchStory.Plain) plain++;
                    if (!by.TryGetValue(r.Story, out var l)) by[r.Story] = l = new List<(MatchResult, double, double, MatchConfig)>();
                    l.Add((r, Quality.MatchQualityScorer.Score(cfg, r, 50).Stars, MatchPacing.ClockSeconds(r.Ticks, MatchPacing.ClockScaleFor(title, cfg)) / 60, cfg));
                    sur[r.Surprise] = sur.TryGetValue(r.Surprise, out var k) ? k + 1 : 1;
                }
                Console.WriteLine($"{(title ? "TITLE" : "STANDARD")}: same winner as the plain match {same * 100.0 / total:0.0}%, told plain {plain * 100.0 / total:0.0}%, stars {by.Values.SelectMany(x => x).Average(x => x.stars):0.00} (plain {starsPlain / total:0.00}), length {by.Values.SelectMany(x => x).Average(x => x.min):0.00} min");
                foreach (var kv in by.OrderBy(k => k.Key))
                    Console.WriteLine($"   {kv.Key,-11} {kv.Value.Count * 100.0 / total,4:0}%  stars {kv.Value.Average(x => x.stars):0.00}  {kv.Value.Average(x => x.min):0.0} min  turns {kv.Value.Average(x => x.r.Events.Count(e => e.Type == MatchEventType.CutOff && e.Detail != "hope spot")):0.0}  fire-ups {kv.Value.Average(x => x.r.Events.Count(e => e.Type == MatchEventType.FireUp)):0.0}  hope spots {kv.Value.Average(x => x.r.HopeSpots):0.0}  near-falls {kv.Value.Average(x => x.r.Events.Count(e => e.Type == MatchEventType.NearFall)):0.0}  holds {kv.Value.Count(x => x.r.FinishType == FinishType.Submission) * 100 / kv.Value.Count}%  irregular {kv.Value.Count(x => x.r.FinishType > FinishType.TimeLimit) * 100 / kv.Value.Count}%  forced {kv.Value.Count(x => x.r.ForcedFinish)}");
                Console.WriteLine("   surprises: " + string.Join("  ", sur.OrderBy(k => k.Key).Select(k => $"{k.Key} {k.Value * 100.0 / total:0.0}%")));
            }
        }

        static string Stat(IEnumerable<double> x)
        {
            var l = x.ToList(); if (l.Count == 0) return "-";
            double m = l.Average();
            return $"{m:0.00}±{Math.Sqrt(l.Average(v => (v - m) * (v - m))):0.00}";
        }

        static Seen Look(MatchConfig cfg, bool big, Seen last)
        {
            cfg.Story = MatchStory.Auto;
            if (last != null) { cfg.LastStoryBetween = cfg.LastStorySeen = last.Result.Story; cfg.LastWinnerTeam = last.Result.WinningTeam; cfg.LastFinishName = last.Result.FinishName; }
            double Real(int ticks) => MatchPacing.ClockSeconds(ticks, MatchPacing.ClockScaleFor(big, cfg));
            var cut = FightCut.Build(cfg, Real);
            var r = new MatchSimulator(cfg).RunToEnd();
            var s = new Seen { Result = r, Seconds = Real(r.Ticks) };
            var bins = new char[12]; for (int i = 0; i < bins.Length; i++) bins[i] = '.';
            var order = new List<char>();
            int tries = 0;
            foreach (var e in r.Events)
            {
                char c = Letter(e);
                if (e.Type == MatchEventType.Move && e.MoveName == MoveCatalog.FinisherMoveId) tries++;
                if (e.Type == MatchEventType.CutOff && s.CutOff == 0) s.CutOff = e.Tick / (double)r.Ticks;
                if (e.Type == MatchEventType.FireUp && s.FireUp == 0) s.FireUp = e.Tick / (double)r.Ticks;
                if (c == '\0') continue;
                if (order.Count == 0 || order[order.Count - 1] != c) order.Add(c);
                int b = Math.Min(bins.Length - 1, e.Tick * bins.Length / (r.Ticks + 1));
                if (bins[b] == '.' || char.IsLower(bins[b])) bins[b] = c;
            }
            s.Shape = new string(bins); s.Order = new string(order.ToArray());
            var open = new List<string>();
            for (int t = 1; t <= cut.Ticks && open.Count < 4; t++) if (cut.Shows(t)) { var m = FightCut.MainOf(cut.EventsAt(t)); if (m != null) open.Add(m.MoveName + (m.Actor < 2 ? "A" : "B")); }
            s.Opening = string.Join(",", open);
            s.Ending = r.FinishType + (r.SurpriseFinish ? " surprise" : "") + (r.FinishType <= FinishType.Submission && !r.SurpriseFinish ? " on try " + Math.Min(3, tries) : "");
            return s;
        }

        /// <summary>The turns an audience remembers: C control taken, h hope spot, F fire-up, N near-fall, T finisher escaped, O out of the ring, P fighting spirit, X a surprise, A jumped at the bell.</summary>
        static char Letter(MatchEvent e)
        {
            switch (e.Type)
            {
                case MatchEventType.CutOff: return e.Detail == "hope spot" ? '\0' : 'C';
                case MatchEventType.FireUp: return 'F';
                case MatchEventType.NearFall: return 'N';
                case MatchEventType.FinisherTease: return 'T';
                case MatchEventType.Reversal: return e.Detail == "finisher countered" ? 'T' : '\0';
                case MatchEventType.RollOut: return 'O';
                case MatchEventType.StrikeExchange: return e.Detail == "start" ? 'S' : '\0';
                case MatchEventType.FightingSpirit: return 'P';
                case MatchEventType.Surprise: return 'X';
                case MatchEventType.StoryBeat: return e.Detail == MatchSimulator.BeatAmbush ? 'A' : '\0';
                default: return '\0';
            }
        }

        static int Distance(string a, string b)
        {
            int d = 0; for (int i = 0; i < Math.Min(a.Length, b.Length); i++) if (a[i] != b[i]) d++;
            return d + Math.Abs(a.Length - b.Length);
        }
    }
}
