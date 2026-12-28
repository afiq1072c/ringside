using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Ringside.Career;
using Ringside.Sim;

namespace Ringside.Tools
{
    /// <summary>
    /// Long-run career balance harness. Runs many full careers headless (archetype x difficulty x seed, each with a
    /// seeded player policy) and aggregates: tier climb times, time per tier, fall cycles, offer mix per tier, contract
    /// churn, Rival Showdown timing, stuck/dead careers. Prints a report and writes Tools/CareerBalanceHarness/output/report.txt.
    ///   dotnet run --project Tools/CareerBalanceHarness -c Release -- [careers=144] [weeks=600] [seedBase=1000]
    /// </summary>
    public static class Program
    {
        static readonly int[] Finishes = new int[Enum.GetValues(typeof(FinishType)).Length]; static int TitlesOnATechnicality;

        sealed class Run
        {
            public Archetype Arch; public Difficulty Diff; public int Seed; public int Weeks;
            public int[] FirstReach = { 0, -1, -1, -1 };
            public int[] WeeksAtTier = new int[4];
            public List<int> ClimbDurations = new List<int>();      // every up-climb: weeks since entering the lower tier
            public List<int> ReClimbDurations = new List<int>();
            public List<int>[] FirstByTier = { new List<int>(), new List<int>(), new List<int>(), new List<int>() };
            public List<int>[] ReByTier = { new List<int>(), new List<int>(), new List<int>(), new List<int>() };
            public int Stolen; public Dictionary<string, List<double>> StarsByLabel = new Dictionary<string, List<double>>(); public double[][] StarsByTier = { new double[0], new double[0], new double[0], new double[0] }; public List<double>[] StarList = { new List<double>(), new List<double>(), new List<double>(), new List<double>() }; public int SameOppConsecutive, SameOppIn5, MatchCount; public double UniqueOppIn10Sum; public int UniqueOppIn10N; public int SameLabelConsecutive; public List<double> Stars = new List<double>(); public List<string> RecentOpp = new List<string>(); public string PrevLabel = ""; public Dictionary<string,int> LabelCounts = new Dictionary<string,int>();
            public int DreamOffers, DreamBuilds, DreamPlayed, DreamWon, DreamFellThrough; public List<int> DreamWeeks = new List<int>(); public int T3Matches, T3Featured; public List<int> FeaturedGaps = new List<int>(); public int LastFeatured = -1;
            public int[] TitleWinsByTier = new int[4]; public int[] InjuryCountByTier = new int[4], InjuryWeeksByTier = new int[4]; public int SameWeekUpDown;
            public int Falls, FallsInjury, FallsScandal, FallsTorch, FirstFallWeek = -1, TierDowns, Releases, ContractBreaks, ContractExpiries;
            public int ShowdownBooked = -1, ShowdownPlayed = -1, ShowdownWon = -1, ShowdownTierAtBooking = -1;
            public int Generations = 1, ZeroActionWeeks, Matches, Wins, Injuries, TitleWins, TitleDefenses, Retired;
            public int[] OffersByTier = new int[4], ContractOffersByTier = new int[4], SafetyNetByTier = new int[4], OfferExpiredByTier = new int[4];
            public int LongestStallWeeks;   // longest stretch without any tier change after first Tier 1
            public double AvgStars; public string StuckInfo = "";
        }

        public static int Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "trace") { Trace(int.Parse(args[1]), (Archetype)Enum.Parse(typeof(Archetype), args[2]), (Difficulty)Enum.Parse(typeof(Difficulty), args[3]), int.Parse(args[4])); return 0; }
            int careers = args.Length > 0 ? int.Parse(args[0]) : 144;
            int weeks = args.Length > 1 ? int.Parse(args[1]) : 600;
            int seedBase = args.Length > 2 ? int.Parse(args[2]) : 1000;
            var archs = (Archetype[])Enum.GetValues(typeof(Archetype));
            var diffs = (Difficulty[])Enum.GetValues(typeof(Difficulty));
            var runs = new List<Run>();
            var sw = Stopwatch.StartNew();
            for (int i = 0; i < careers; i++)
                runs.Add(RunCareer(archs[i % archs.Length], diffs[(i / archs.Length) % diffs.Length], seedBase + i, weeks));
            sw.Stop();

            var sb = new StringBuilder();
            void P(string s = "") { sb.AppendLine(s); }
            P($"CAREER BALANCE REPORT | Balance v{Ringside.Balance.Version}/career v{Ringside.Balance.CareerVersion} | {careers} careers x {weeks} weeks | {sw.Elapsed.TotalSeconds:0.0}s");
            Report(runs, P);
            Console.Write(sb.ToString());
            var outDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "output"));
            Directory.CreateDirectory(outDir);
            File.WriteAllText(Path.Combine(outDir, "report.txt"), sb.ToString());
            return runs.Any(r => r.ZeroActionWeeks > 0) ? 1 : 0;
        }

        static void Trace(int seed, Archetype a, Difficulty d, int weeks) { RunCareer(a, d, seed, weeks, true); }

        static Run RunCareer(Archetype arch, Difficulty diff, int seed, int weeks, bool trace = false)
        {
            var policy = new Random(seed ^ 0x5eed);
            double interesting = 0.15 + 0.5 * policy.NextDouble();   // how often this player takes the non-safe fall option
            var opts = new CareerOptions
            {
                SimOverride = cfg => { var r = new MatchSimulator(cfg).RunToEnd(); Finishes[(int)r.FinishType]++; if (cfg.Stakes == Stakes.Title && r.FinishType >= FinishType.CountOut) TitlesOnATechnicality++; return r; },
                Seed = seed, Difficulty = diff, Name = "Test " + seed, Archetype = arch, Hometown = "Scranton",
                FallPolicy = fe => fe.Type == FallCycleType.TorchPass
                    ? (policy.NextDouble() < 0.5 ? 0 : (policy.NextDouble() < 0.5 ? 1 : 2))
                    : (policy.NextDouble() < interesting ? 1 + policy.Next(fe.Options.Count - 1) : fe.SafeOptionIndex),
                EventPolicy = e => e.Kind == CareerEventKind.FinalMatchDecision ? (policy.NextDouble() < 0.6 ? 0 : 1)
                    : e.Kind == CareerEventKind.VeteranTrait ? 0
                    : e.Kind == CareerEventKind.RivalHandshake ? (policy.NextDouble() < 0.3 ? 0 : 1)
                    : e.SafeOptionIndex,
            };
            var r = new Run { Arch = arch, Diff = diff, Seed = seed, Weeks = weeks };
            var cm = CareerManager.NewCareer(opts);
            int lastChange = 0;
            cm.OnLog += e =>
            {
                string d = e.Detail ?? "";
                if (trace && (e.Type == "FALL" || e.Type == "FALL_CHOICE" || e.Type == "FALL_WARNING" || e.Type == "TIER_UP" || e.Type == "TIER_DOWN" || e.Type == "SHOWDOWN" || e.Type == "RELEASE" || e.Type == "MENTOR" || e.Type == "FINAL_RUN" || e.Type == "FINAL_MATCH" || e.Type == "INJURY" || e.Type == "REHAB")) Console.WriteLine(e);
                int t = Math.Max(0, Math.Min(3, e.Tier));
                switch (e.Type)
                {
                    case "OFFER":
                        if (d.StartsWith("DREAM MATCH")) r.DreamOffers++;
                        r.OffersByTier[t]++;
                        if (d.StartsWith("Contract:") || d.StartsWith("Re-sign")) r.ContractOffersByTier[t]++;
                        if (d.Contains("[safety net]")) r.SafetyNetByTier[t]++;
                        break;
                    case "MATCH":
                    {
                        var mm = System.Text.RegularExpressions.Regex.Match(d, @"^[WL] vs (.+?)(?: \(tag w/ .*?\))? \| (.+?) \| ([0-9.]+)★");
                        if (mm.Success)
                        {
                            string opp = mm.Groups[1].Value, lab = mm.Groups[2].Value;
                            if (lab.StartsWith("Title defense")) lab = "Title defense"; else if (lab.StartsWith("Title shot")) lab = "Title shot";
                            else if (lab.StartsWith("Tag title shot")) lab = "Tag title shot"; else if (lab.StartsWith("Tag match")) lab = "Tag match";
                            else if (lab.Contains("block match")) lab = "Tournament block"; else if (lab.Contains("quarterfinal") || lab.Contains("semifinal") || lab.EndsWith(" final") || lab.EndsWith("Final")) lab = "Tournament knockout";
                            r.MatchCount++;
                            r.StarList[t].Add(double.Parse(mm.Groups[3].Value, System.Globalization.CultureInfo.InvariantCulture));
                            if (!r.StarsByLabel.TryGetValue(lab, out var sl)) r.StarsByLabel[lab] = sl = new List<double>();
                            sl.Add(double.Parse(mm.Groups[3].Value, System.Globalization.CultureInfo.InvariantCulture));
                            r.Stars.Add(double.Parse(mm.Groups[3].Value, System.Globalization.CultureInfo.InvariantCulture));
                            if (r.RecentOpp.Count > 0 && r.RecentOpp[r.RecentOpp.Count - 1] == opp) r.SameOppConsecutive++;
                            if (r.RecentOpp.Skip(Math.Max(0, r.RecentOpp.Count - 5)).Contains(opp)) r.SameOppIn5++;
                            r.RecentOpp.Add(opp);
                            if (r.RecentOpp.Count >= 10) { r.UniqueOppIn10Sum += r.RecentOpp.Skip(r.RecentOpp.Count - 10).Distinct().Count(); r.UniqueOppIn10N++; }
                            if (lab == r.PrevLabel) r.SameLabelConsecutive++;
                            r.PrevLabel = lab;
                            r.LabelCounts[lab] = (r.LabelCounts.TryGetValue(lab, out var c0) ? c0 : 0) + 1;
                        }
                    }
                        if (t == 3)
                        {
                            r.T3Matches++;
                            if (!d.Contains("| Weekly show"))
                            {
                                r.T3Featured++;
                                if (r.LastFeatured >= 0) r.FeaturedGaps.Add(e.Week - r.LastFeatured);
                                r.LastFeatured = e.Week;
                            }
                        }
                        break;
                    case "DREAM_BUILDUP": r.DreamBuilds++; break;
                    case "DREAM_MATCH":
                        if (d.Contains("fell through")) r.DreamFellThrough++;
                        else { r.DreamPlayed++; r.DreamWeeks.Add(e.Week); if (d.Contains("won vs")) r.DreamWon++; }
                        break;
                    case "OFFER_EXPIRED": r.OfferExpiredByTier[t]++; break;
                    case "FALL_CHOICE":
                        r.Falls++;
                        if (r.FirstFallWeek < 0) r.FirstFallWeek = e.Week;
                        if (d.Contains("THE KNEE")) r.FallsInjury++; else if (d.Contains("THE HEADLINE")) r.FallsScandal++; else r.FallsTorch++;
                        break;
                    case "TIER_UP":
                    {
                        var m = System.Text.RegularExpressions.Regex.Match(d, @"Tier (\d) -> (\d) .*after (\d+) weeks \[(first climb|re-climb)");
                        if (!m.Success) break;
                        int nt = int.Parse(m.Groups[2].Value), took = int.Parse(m.Groups[3].Value);
                        if (m.Groups[4].Value == "re-climb") { r.ReClimbDurations.Add(took); r.ReByTier[nt].Add(took); }
                        else { r.ClimbDurations.Add(took); r.FirstByTier[nt].Add(took); if (cm.Save.Generation == 0 && r.FirstReach[nt] < 0) r.FirstReach[nt] = e.Week; }
                        r.LongestStallWeeks = Math.Max(r.LongestStallWeeks, e.Week - lastChange); lastChange = e.Week;
                        break;
                    }
                    case "TIER_DOWN": r.TierDowns++; r.LongestStallWeeks = Math.Max(r.LongestStallWeeks, e.Week - lastChange); lastChange = e.Week; break;
                    case "RELEASE": r.Releases++; break;
                    case "CONTRACT_BREAK": r.ContractBreaks++; break;
                    case "CONTRACT_EXPIRY": r.ContractExpiries++; break;
                    case "INJURY": { r.Injuries++; r.InjuryCountByTier[t]++; var m = System.Text.RegularExpressions.Regex.Match(d, @"out (\d+) weeks"); if (m.Success) r.InjuryWeeksByTier[t] += int.Parse(m.Groups[1].Value); break; }
                    case "TITLE_WIN": r.TitleWins++; r.TitleWinsByTier[t]++; break;
                    case "TITLE_DEFENSE": r.TitleDefenses++; break;
                    case "SHOWDOWN":
                        if (d.Contains("is booked") && r.ShowdownBooked < 0) { r.ShowdownBooked = e.Week; r.ShowdownTierAtBooking = e.Tier; }
                        else if (d.Contains("won vs")) { r.ShowdownPlayed = e.Week; r.ShowdownWon = 1; }
                        else if (d.Contains("lost vs") || d.Contains("lost to")) { r.ShowdownPlayed = e.Week; r.ShowdownWon = 0; }
                        break;
                }
            };
            for (int i = 0; i < weeks; i++)
            {
                if (cm.GetAvailableActions().Count == 0) r.ZeroActionWeeks++;
                r.WeeksAtTier[cm.Player.Tier]++;
                int g0 = cm.Save.Generation;
                cm.QuickWeek();
                if (cm.PendingTierIntro != null) cm.AcknowledgeTierIntro();
                cm.ClearMissedEvents(); cm.Milestones.ClearToasts();
                if (cm.Save.Generation != g0) { r.Retired++; lastChange = cm.Week; }
            }
            r.LongestStallWeeks = Math.Max(r.LongestStallWeeks, cm.Week - lastChange);
            { var tp = cm.GetTierProgress(); r.StuckInfo = $"tier {cm.Player.Tier} pop {tp.Popularity}/{tp.PopularityRequired} prestige {tp.Prestige:0}/{tp.PrestigeRequired:0} honor {tp.HasHonor} fraction {tp.Fraction:0.00} gen {cm.Save.Generation} age {cm.Player.Age}"; }
            r.Generations = cm.Save.Generation + 1;
            r.Matches = cm.Save.MatchHistory.Count; r.Wins = cm.Save.MatchHistory.Count(m => m.Won);
            r.Stolen = cm.Save.MatchHistory.Count(m => m.StoleTheShow);
            r.AvgStars = r.Matches > 0 ? cm.Save.MatchHistory.Average(m => m.Stars) : 0;
            return r;
        }

        // ------------------------------------------------------------------ reporting
        static string Pct(IEnumerable<double> xs, params double[] ps)
        {
            var a = xs.OrderBy(x => x).ToArray();
            if (a.Length == 0) return "n/a";
            return string.Join(" / ", ps.Select(p => a[Math.Min(a.Length - 1, (int)(p * a.Length))].ToString("0")));
        }

        static void Report(List<Run> runs, Action<string> P)
        {
            int n = runs.Count;
            P(""); P("== First-climb week (per career, gen 0): p10 / p50 / p90, never-reached count ==");
            for (int t = 1; t <= 3; t++)
                P($"  Tier {t}: {Pct(runs.Where(r => r.FirstReach[t] >= 0).Select(r => (double)r.FirstReach[t]), .1, .5, .9)}   never: {runs.Count(r => r.FirstReach[t] < 0)}/{n}");
            P(""); P("== Time share per tier (% of all career weeks) ==");
            double tw = runs.Sum(r => r.WeeksAtTier.Sum());
            P("  " + string.Join("  ", Enumerable.Range(0, 4).Select(t => $"T{t} {runs.Sum(r => r.WeeksAtTier[t]) * 100.0 / tw:0.0}%")));
            P(""); P("== Climb durations in weeks (first climbs): p10 / p50 / p90 ==");
            P("  " + Pct(runs.SelectMany(r => r.ClimbDurations).Select(x => (double)x), .1, .5, .9) + $"  (n={runs.Sum(r => r.ClimbDurations.Count)})");
            P("  re-climbs after a fall: " + Pct(runs.SelectMany(r => r.ReClimbDurations).Select(x => (double)x), .1, .5, .9) + $"  (n={runs.Sum(r => r.ReClimbDurations.Count)})");
            for (int t = 1; t <= 3; t++) P($"  into T{t}: first {Pct(runs.SelectMany(r => r.FirstByTier[t]).Select(x => (double)x), .1, .5, .9)} (n={runs.Sum(r => r.FirstByTier[t].Count)})   re-climb {Pct(runs.SelectMany(r => r.ReByTier[t]).Select(x => (double)x), .1, .5, .9)} (n={runs.Sum(r => r.ReByTier[t].Count)})");
            P($"  longest stall without a tier change: {Pct(runs.Select(r => (double)r.LongestStallWeeks), .5, .9, .99)} (p50/p90/p99)");
            P(""); P("== Falls ==");
            P($"  careers with >=1 fall: {runs.Count(r => r.Falls > 0)}/{n}   falls per 100 weeks: {runs.Sum(r => r.Falls) * 100.0 / runs.Sum(r => r.Weeks):0.00}   total {runs.Sum(r => r.Falls)} (knee {runs.Sum(r => r.FallsInjury)}, headline {runs.Sum(r => r.FallsScandal)}, torch {runs.Sum(r => r.FallsTorch)})");
            P($"  first fall week p10/p50/p90: {Pct(runs.Where(r => r.FirstFallWeek >= 0).Select(r => (double)r.FirstFallWeek), .1, .5, .9)}   generations (retirements): avg {runs.Average(r => r.Generations):0.00}, careers that retired {runs.Count(r => r.Retired > 0)}/{n}");
            P($"  tier-downs total {runs.Sum(r => r.TierDowns)}, releases {runs.Sum(r => r.Releases)}, contract breaks {runs.Sum(r => r.ContractBreaks)}, expiries {runs.Sum(r => r.ContractExpiries)}");
            P(""); P("== Offers per 100 weeks at each tier (all / contract+re-sign / safety-net share / expired) ==");
            for (int t = 0; t < 4; t++)
            {
                double w = runs.Sum(r => r.WeeksAtTier[t]); if (w <= 0) { P($"  T{t}: no weeks"); continue; }
                P($"  T{t}: {runs.Sum(r => r.OffersByTier[t]) * 100 / w:0.0} / {runs.Sum(r => r.ContractOffersByTier[t]) * 100 / w:0.0} / {runs.Sum(r => r.SafetyNetByTier[t]) * 100.0 / Math.Max(1, runs.Sum(r => r.OffersByTier[t])):0}% / {runs.Sum(r => r.OfferExpiredByTier[t]) * 100 / w:0.0}");
            }
            P(""); P("== The Showdown (gen 0 and later; first one per career) ==");
            var booked = runs.Where(r => r.ShowdownBooked >= 0).ToList();
            P($"  booked in {booked.Count}/{n} careers; played {runs.Count(r => r.ShowdownPlayed >= 0)}; won {runs.Count(r => r.ShowdownWon == 1)}");
            P($"  booked-week p10/p50/p90: {Pct(booked.Select(r => (double)r.ShowdownBooked), .1, .5, .9)}   at tier: " + string.Join(", ", booked.GroupBy(r => r.ShowdownTierAtBooking).OrderBy(g => g.Key).Select(g => $"T{g.Key}={g.Count()}")));
            P($"  weeks from first Tier 3 to Showdown: {Pct(booked.Where(r => r.FirstReach[3] >= 0).Select(r => (double)(r.ShowdownBooked - r.FirstReach[3])), .1, .5, .9)}");
            foreach (var r in runs.Where(r => r.FirstReach[3] < 0 || r.LongestStallWeeks > 250)) P($"  STUCK seed {r.Seed} {r.Arch} {r.Diff}: first reach T1/T2/T3 {r.FirstReach[1]}/{r.FirstReach[2]}/{r.FirstReach[3]} longest stall {r.LongestStallWeeks} | end {r.StuckInfo}");
            P(""); P("== Results ==");
            P($"  win rate {runs.Sum(r => r.Wins) * 100.0 / Math.Max(1, runs.Sum(r => r.Matches)):0.0}%  avg stars {runs.Average(r => r.AvgStars):0.00}  titles won/career {runs.Average(r => r.TitleWins):0.0}  defenses {runs.Average(r => r.TitleDefenses):0.0}  injuries/career {runs.Average(r => r.Injuries):0.0}");
            P("  finishes: " + string.Join(", ", Finishes.Select((n, k) => $"{(FinishType)k} {n * 100.0 / Math.Max(1, Finishes.Sum()):0.0}%")) + $"  (title matches by count-out or DQ: {TitlesOnATechnicality})");
            P($"  Tier 3 matches that are not a plain weekly show: {runs.Sum(r => r.T3Featured) * 100.0 / Math.Max(1, runs.Sum(r => r.T3Matches)):0}%   weeks between featured matches p50/p90/p99: {Pct(runs.SelectMany(r => r.FeaturedGaps).Select(x => (double)x), .5, .9, .99)}");
            {
                int tm = runs.Sum(r => r.MatchCount);
                P("");
                P("== Match variety ==");
                P($"  same opponent as the previous match: {runs.Sum(r => r.SameOppConsecutive) * 100.0 / tm:0.0}%   opponent seen in the last 5 matches: {runs.Sum(r => r.SameOppIn5) * 100.0 / tm:0.0}%   distinct opponents per 10 matches: {runs.Sum(r => r.UniqueOppIn10Sum) / Math.Max(1, runs.Sum(r => r.UniqueOppIn10N)):0.0}");
                P($"  same match type as the previous match: {runs.Sum(r => r.SameLabelConsecutive) * 100.0 / tm:0.0}%");
                var labels = runs.SelectMany(r => r.LabelCounts).GroupBy(kv => kv.Key).Select(g => (g.Key, g.Sum(kv => kv.Value))).OrderByDescending(x => x.Item2).Take(8);
                P("  match types: " + string.Join(", ", labels.Select(l => $"{l.Key} {l.Item2 * 100.0 / tm:0}%")));
                var all = runs.SelectMany(r => r.Stars).ToList();
                P("  star ratings: avg " + all.Average().ToString("0.00") + "  share per band: " + string.Join("  ", new[] { (0.0, 1.0), (1.0, 2.0), (2.0, 3.0), (3.0, 4.0), (4.0, 5.01) }.Select(b => $"{b.Item1:0}-{Math.Min(5, b.Item2):0}: {all.Count(x => x >= b.Item1 && x < b.Item2) * 100.0 / all.Count:0}%")));
                var sorted = all.OrderBy(x => x).ToArray();
                P($"  stars p5/p25/p50/p75/p95: {sorted[(int)(sorted.Length * .05)]:0.0} / {sorted[(int)(sorted.Length * .25)]:0.0} / {sorted[sorted.Length / 2]:0.0} / {sorted[(int)(sorted.Length * .75)]:0.0} / {sorted[(int)(sorted.Length * .95)]:0.0}  stddev {Math.Sqrt(all.Average(x => (x - all.Average()) * (x - all.Average()))):0.00}");
                P("  avg stars (p10-p90) by tier: " + string.Join("   ", Enumerable.Range(0, 4).Select(t => { var l = runs.SelectMany(r => r.StarList[t]).OrderBy(x => x).ToArray(); return l.Length == 0 ? $"T{t} n/a" : $"T{t} {l.Average():0.00} ({l[(int)(l.Length * .1)]:0.0}-{l[(int)(l.Length * .9)]:0.0})"; })));
                P($"  stole the show: {runs.Sum(r => r.Stolen) * 100.0 / runs.Sum(r => r.Matches):0.0}% of matches");
                P("  avg stars by match type: " + string.Join(", ", runs.SelectMany(r => r.StarsByLabel).GroupBy(kv => kv.Key).Select(g => (g.Key, l: g.SelectMany(kv => kv.Value).ToList())).Where(x => x.l.Count > tm / 100).OrderByDescending(x => x.l.Average()).Select(x => $"{x.Key} {x.l.Average():0.00}" + (x.Key == "Weekly show" || x.Key == "Tag match" ? $" (sd {Math.Sqrt(x.l.Average(v => (v - x.l.Average()) * (v - x.l.Average()))):0.00}, 3+ stars {x.l.Count(v => v >= 3.0) * 100 / x.l.Count}%)" : ""))));
                P("  (the line below is the share outside the 2-3 band)");
                P("  stars by tier at match time not tracked; 5-star share " + (all.Count(x => x >= 4.5) * 100.0 / all.Count).ToString("0.0") + "%, under 1.5: " + (all.Count(x => x < 1.5) * 100.0 / all.Count).ToString("0.0") + "%");
            }
            P($"  Dream matches: offers {runs.Sum(r => r.DreamOffers)}, accepted {runs.Sum(r => r.DreamBuilds)}, played {runs.Sum(r => r.DreamPlayed)} (won {runs.Sum(r => r.DreamWon)}), fell through {runs.Sum(r => r.DreamFellThrough)}; per career {runs.Average(r => r.DreamPlayed):0.00}, careers with >=1: {runs.Count(r => r.DreamPlayed > 0)}/{n}");
            P("  title wins per career by tier: " + string.Join("  ", Enumerable.Range(0, 4).Select(t => $"T{t} {runs.Average(r => r.TitleWinsByTier[t]):0.0}")));
            P("  injuries per 100 weeks / share of weeks lost, by tier: " + string.Join("   ", Enumerable.Range(0, 4).Select(t => { double w = Math.Max(1, runs.Sum(r => r.WeeksAtTier[t])); return $"T{t} {runs.Sum(r => r.InjuryCountByTier[t]) * 100 / w:0.0} / {runs.Sum(r => r.InjuryWeeksByTier[t]) * 100 / w:0.0}%"; })));
            P($"  zero-action weeks: {runs.Sum(r => r.ZeroActionWeeks)}");
            P(""); P("== By archetype / difficulty: median week of first Tier 3, careers never reaching T3, showdowns booked ==");
            foreach (var g in runs.GroupBy(r => r.Arch))
                P($"  {g.Key,-10} T3 p50 {Pct(g.Where(r => r.FirstReach[3] >= 0).Select(r => (double)r.FirstReach[3]), .5)}  never {g.Count(r => r.FirstReach[3] < 0)}/{g.Count()}  showdown {g.Count(r => r.ShowdownBooked >= 0)}/{g.Count()}  falls/100w {g.Sum(r => r.Falls) * 100.0 / g.Sum(r => r.Weeks):0.00}");
            foreach (var g in runs.GroupBy(r => r.Diff))
                P($"  {g.Key,-10} T3 p50 {Pct(g.Where(r => r.FirstReach[3] >= 0).Select(r => (double)r.FirstReach[3]), .5)}  never {g.Count(r => r.FirstReach[3] < 0)}/{g.Count()}  showdown {g.Count(r => r.ShowdownBooked >= 0)}/{g.Count()}  falls/100w {g.Sum(r => r.Falls) * 100.0 / g.Sum(r => r.Weeks):0.00}");
        }
    }
}
