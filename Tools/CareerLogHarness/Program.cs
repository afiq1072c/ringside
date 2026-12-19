using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Ringside.Career;

namespace Ringside.Tools
{
    /// <summary>
    /// Headless career-log harness: runs a full career with the quick-week policy (but sometimes taking the
    /// interesting fall options, and accepting torch-pass decisions per a seeded policy) and writes
    ///   Week N | Tier T | EVENT_TYPE | Detail
    /// to Tools/CareerLogHarness/output/career_log.txt, then prints a tuning summary.
    /// Usage: dotnet run --project Tools/CareerLogHarness -- [weeks=500] [seed=12345] [difficulty=Standard]
    /// </summary>
    public static class Program
    {
        public static int Main(string[] args)
        {
            int weeks = args.Length > 0 ? int.Parse(args[0]) : 500;
            int seed = args.Length > 1 ? int.Parse(args[1]) : 12345;
            var diff = args.Length > 2 ? (Difficulty)Enum.Parse(typeof(Difficulty), args[2], true) : Difficulty.Standard;
            var outDir = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "output");
            Directory.CreateDirectory(outDir);
            var path = Path.GetFullPath(Path.Combine(outDir, "career_log.txt"));

            var policy = new Random(seed ^ 0x5eed);
            var opts = new CareerOptions
            {
                Seed = seed, Difficulty = diff, Name = "Danny Kade", Archetype = Ringside.Sim.Archetype.Powerhouse, Hometown = "Scranton",
                // Mostly the safe option; sometimes the interesting one. Torch: pass / decline / last run.
                FallPolicy = fe => fe.Type == FallCycleType.TorchPass
                    ? (policy.NextDouble() < 0.5 ? 0 : (policy.NextDouble() < 0.5 ? 1 : 2))
                    : (policy.NextDouble() < 0.35 ? 1 + policy.Next(fe.Options.Count - 1) : fe.SafeOptionIndex),
                EventPolicy = e => e.Kind == CareerEventKind.FinalMatchDecision ? (policy.NextDouble() < 0.6 ? 0 : 1)
                    : e.Kind == CareerEventKind.VeteranTrait ? 0
                    : e.Kind == CareerEventKind.RivalHandshake ? (policy.NextDouble() < 0.3 ? 0 : 1)
                    : e.SafeOptionIndex,
            };

            var sw = Stopwatch.StartNew();
            var cm = CareerManager.NewCareer(opts);
            var weeksPerTier = new int[4];
            var firstClimb = new List<string>();
            var reClimb = new List<string>();
            int zeroActionWeeks = 0, firstT3 = -1, generation = 0, minActions = int.MaxValue;
            int[] enteredTierWeek = { 0, 0, 0, 0 };
            int lastTier = 0, lastEnter = 0;

            using (var w = new StreamWriter(path))
            {
                void Write(string s) { w.WriteLine(s); }
                Write($"RINGSIDE career log | Balance v{Ringside.Balance.Version}/career v{Ringside.Balance.CareerVersion} | weeks={weeks} seed={seed} difficulty={diff}");
                foreach (var e in cm.Save.History) Write(e.ToString());
                cm.OnLog += e => { if (!(e.Type == "EVENT" && e.Detail.StartsWith("Fan Mail"))) Write(e.ToString()); };

                for (int i = 0; i < weeks; i++)
                {
                    int acts = cm.GetAvailableActions().Count;
                    minActions = Math.Min(minActions, acts);
                    if (acts == 0) { zeroActionWeeks++; Write($"Week {cm.Week} | Tier {cm.Player.Tier} | ERROR | zero actions"); }
                    var p = cm.Player;
                    weeksPerTier[p.Tier]++;
                    bool[] beenBefore = p.BeenThere.ToArray();
                    int gen = cm.Save.Generation;
                    cm.QuickWeek();
                    if (cm.PendingTierIntro != null) cm.AcknowledgeTierIntro();
                    cm.ClearMissedEvents();
                    cm.Milestones.ClearToasts();
                    var np = cm.Player;
                    if (cm.Save.Generation != gen) { generation++; lastTier = 0; lastEnter = cm.Week; continue; }
                    if (np.Tier != lastTier)
                    {
                        if (np.Tier > lastTier)
                        {
                            int took = cm.Week - lastEnter;
                            string line = $"T{lastTier}->T{np.Tier}: {took} wks (gen {generation}, wk {cm.Week})";
                            if (beenBefore[np.Tier]) reClimb.Add(line); else firstClimb.Add(line);
                            if (np.Tier == 3 && firstT3 < 0) firstT3 = cm.Week;
                        }
                        lastTier = np.Tier; lastEnter = cm.Week;
                    }
                }
            }
            sw.Stop();

            var s = cm.Save;
            var lines = File.ReadAllLines(path);
            Console.WriteLine($"Log written to {path} ({lines.Length} lines, {sw.Elapsed.TotalSeconds:0.0}s)");
            Console.WriteLine("=== SUMMARY ===");
            Console.WriteLine($"Weeks: {weeks}  seed {seed}  difficulty {diff}  generations: {s.Generation + 1}");
            Console.WriteLine($"Time per tier (weeks): T0 {weeksPerTier[0]}  T1 {weeksPerTier[1]}  T2 {weeksPerTier[2]}  T3 {weeksPerTier[3]}");
            Console.WriteLine($"First reached Tier 3: week {firstT3}");
            Console.WriteLine("First climbs: " + string.Join("; ", firstClimb));
            Console.WriteLine("Re-climbs:    " + string.Join("; ", reClimb));
            var falls = lines.Where(l => l.Contains("| FALL_CHOICE |")).ToList();
            var byType = falls.Select(l => l.Contains("THE KNEE") ? "Injury" : l.Contains("THE HEADLINE") ? "Scandal" : "TorchPass").GroupBy(x => x).Select(g => g.Key + "=" + g.Count());
            Console.WriteLine($"Falls: {falls.Count}  by cycle type: {string.Join(", ", byType)}  (all-time counter: {s.FallCycleCount})");
            foreach (var f in falls) Console.WriteLine("   " + f);
            int titleWins = lines.Count(l => l.Contains("| TITLE_WIN |"));
            int defenses = lines.Count(l => l.Contains("| TITLE_DEFENSE |"));
            int matches = s.MatchHistory.Count;
            double avgStars = matches > 0 ? s.MatchHistory.Average(m => m.Stars) : 0;
            int wins = s.MatchHistory.Count(m => m.Won);
            Console.WriteLine($"Matches: {matches} ({wins}-{matches - wins})  avg stars {avgStars:0.00}  titles won {titleWins}  defenses {defenses}");
            Console.WriteLine($"Tournaments won: {lines.Count(l => l.Contains("| TOURNAMENT_WIN |"))}  grudges: {lines.Count(l => l.Contains("| GRUDGE |") && l.Contains("settled"))}  marked man: {lines.Count(l => l.Contains("| MARKED_MAN |") && l.Contains("marked man."))}  releases: {lines.Count(l => l.Contains("| RELEASE |"))}  injuries: {lines.Count(l => l.Contains("| INJURY |"))}");
            Console.WriteLine($"Rival: {s.Rival.Name} Tier {s.Rival.Tier}, titles {s.Rival.Titles}  | Hall of Fame: {string.Join(", ", s.HallOfFame.Select(h => h.Name + " (legacy " + h.Legacy + ")"))}");
            Console.WriteLine($"Milestones: {string.Join(", ", s.Milestones.Select(m => m.Type + "@" + m.Week))}");
            Console.WriteLine($"Min actions in any week: {minActions}  zero-action weeks: {zeroActionWeeks}");
            return zeroActionWeeks == 0 ? 0 : 1;
        }
    }
}
