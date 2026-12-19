using System;
using System.IO;

namespace Ringside.Tools
{
    /// <summary>
    /// Headless career-log harness. Milestone 0: prints the header only.
    /// Milestone 2 runs a full 500-week career and writes lines in the format
    ///   Week N | Tier T | EVENT_TYPE | Detail
    /// Usage: dotnet run --project Tools/CareerLogHarness -- [weeks] [seed]
    /// </summary>
    public static class Program
    {
        public static int Main(string[] args)
        {
            int weeks = args.Length > 0 ? int.Parse(args[0]) : 500;
            int seed = args.Length > 1 ? int.Parse(args[1]) : 12345;
            var outDir = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "output");
            Directory.CreateDirectory(outDir);
            var path = Path.GetFullPath(Path.Combine(outDir, "career_log.txt"));
            using (var w = new StreamWriter(path))
            {
                void Log(string s) { Console.WriteLine(s); w.WriteLine(s); }
                Log($"RINGSIDE career log | Balance v{Balance.Version} | weeks={weeks} seed={seed}");
                Log("Week 0 | Tier 0 | HARNESS | Scaffold only: career sim arrives in Milestone 2");
            }
            Console.WriteLine($"Log written to {path}");
            return 0;
        }
    }
}
