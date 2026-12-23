using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Ringside.Quality;
using Ringside.Sim;
using Ringside.Sim.Commentary;

namespace Ringside.Tools
{
    /// <summary>
    /// Match tuning harness. "Tuning happens via logs, not vibes."
    ///   dotnet run --project Tools/MatchLogHarness -c Release              stats + logs 10
    ///   ... -- stats        underdog win rate per tier vs formula, duration, forced finishes, near-falls
    ///   ... -- diag         per-match event rates (finishers, near-falls, tags, hot tags...)
    ///   ... -- quality [hot] 5-Star distribution over 1000 matches (hot = max-hype configs)
    ///   ... -- logs [n]     n readable match logs to Tools/MatchLogHarness/output/match_XX.txt
    ///   ... -- styles [n]   how different the four types look (moves on screen, a guess from the first 30 s), who beats whom, how matches end
    ///   ... -- stars [n]    star ratings by billing and tier, and what each part of the formula gave
    ///   ... -- variety [n]  how different two matches between the same two wrestlers are
    ///   ... -- stories [n]  each match story: how often, how it scores, and which surprises come up
    ///   ... -- drama [n]    near-falls in the last two minutes, and what happens between a failed finisher and the next
    ///   ... -- pace [n]     real-time length of a normal singles match at 1x (before/after MatchPacing) and the clock
    /// </summary>
    public static class Program
    {
        public static int Main(string[] args)
        {
            string mode = args.Length > 0 ? args[0] : "default";
            switch (mode)
            {
                case "stats": Stats(); break;
                case "diag": Diag(); break;
                case "probe": Probe(); break;
                case "structure": Structure(); break;
                case "seq": Sequences(); break;
                case "seqpbp": SequencePbp(args.Length > 1 ? int.Parse(args[1]) : 2, args.Length > 2 ? int.Parse(args[2]) : 7); break;
                case "pace": Pace(args.Length > 1 && int.TryParse(args[1], out var pn) ? pn : 1000); break;
                case "pbp": PlayByPlay(args.Length > 1 ? int.Parse(args[1]) : 1, args.Length > 2 ? int.Parse(args[2]) : 1); break;
                case "styles": StyleReport.Run(args.Length > 1 && int.TryParse(args[1], out var sn) ? sn : 1200); break;
                case "variety": VarietyReport.Run(args.Length > 1 && int.TryParse(args[1], out var vn) ? vn : 900); break;
                case "stories": VarietyReport.Stories(args.Length > 1 && int.TryParse(args[1], out var tn) ? tn : 4000); break;
                case "drama": DramaReport.Run(args.Length > 1 && int.TryParse(args[1], out var dn) ? dn : 1500); break;
                case "quality": QualityDist(args.Length > 1 && args[1] == "hot"); break;
                case "stars": StarReport.Run(args.Length > 1 && int.TryParse(args[1], out var qn) ? qn : 1000); break;
                case "logs": Logs(args.Length > 1 && int.TryParse(args[1], out var n) ? n : 10); break;
                default: Stats(); Logs(10); break;
            }
            return 0;
        }

        // ================================================================== stats

        static void Stats()
        {
            Console.WriteLine($"== stats (Balance v{Balance.Version}) ==");
            for (int tier = 0; tier < 4; tier++)
            {
                int under = 0, n = 4000, forced = 0, maxStreak = 0; double ticks = 0, nf = 0;
                for (int i = 0; i < n; i++)
                {
                    var fav = WrestlerSnapshot.Uniform("Fav", 90); var dog = WrestlerSnapshot.Uniform("Dog", 40);
                    bool swap = i % 2 == 1;
                    var cfg = swap ? MatchConfig.Singles(dog, fav, tier, 1000 + i) : MatchConfig.Singles(fav, dog, tier, 1000 + i);
                    var r = new MatchSimulator(cfg).RunToEnd();
                    int dogTeam = swap ? 0 : 1;
                    if (r.WinningTeam == dogTeam) under++;
                    if (r.ForcedFinish) forced++;
                    maxStreak = Math.Max(maxStreak, r.MaxConsecutiveTicksBySide);
                    ticks += r.Ticks; nf += r.Events.Count(e => e.Type == MatchEventType.NearFall);
                }
                double formula = 1 - MatchSimulator.FormulaWinProb(90, 40, tier);
                Console.WriteLine($"Tier {tier}: underdog {under * 100.0 / n:0.0}% (formula {formula * 100:0.0}%) avgTicks {ticks / n:0} forced {forced * 100.0 / n:0.00}% maxStreak {maxStreak} nearFalls/match {nf / n:0.00}");
            }
            for (int tier = 0; tier < 4; tier++)
            {
                int a = 0; int n = 6000;
                for (int i = 0; i < n; i++) { var r = new MatchSimulator(MatchConfig.Singles(WrestlerSnapshot.Uniform("A", 60), WrestlerSnapshot.Uniform("B", 60), tier, 5000 + i)).RunToEnd(); if (r.WinningTeam == 0) a++; }
                Console.WriteLine($"Tier {tier} even match: A wins {a * 100.0 / n:0.0}%");
            }
        }

        /// <summary>
        /// Watch time of a normal (non-tutorial, Standard-stakes singles) match at 1x, bell to result, entrances excluded.
        /// "before" = the old director (2.0 s wait after every tick + scripted sequences); "after" = MatchPacing beats
        /// with overruns paid back. Sequence lengths are MatchPacing.EstimatedSequenceSeconds (Balance.Est*).
        /// </summary>
        static void Pace(int n)
        {
            Console.WriteLine($"== pace (1x, {n} Standard singles per tier) ==");
            double allBefore = 0, allAfter = 0, allClock = 0; int all = 0;
            for (int tier = 0; tier < 4; tier++)
            {
                var rng = new Random(9000 + tier);
                double before = 0, after = 0, clock = 0, ticks = 0, minA = double.MaxValue, maxA = 0;
                for (int i = 0; i < n; i++)
                {
                    WrestlerSnapshot W(string name)
                    {
                        int b = Balance.OpponentStatBase[tier], sp = Balance.OpponentStatSpread[tier];
                        int S() => Math.Max(Balance.StatMin, Math.Min(Balance.StatMax, b + rng.Next(-sp, sp + 1)));
                        return new WrestlerSnapshot { Name = name, Archetype = (Archetype)rng.Next(4), Power = S(), Speed = S(), Toughness = S(), Charisma = S(), Stamina = S() };
                    }
                    var r = new MatchSimulator(MatchConfig.Singles(W("A"), W("B"), tier, 20000 + tier * 7919 + i)).RunToEnd();
                    var (b0, a0) = MatchPacing.EstimateMatchSeconds(r);
                    before += b0; after += a0; clock += MatchPacing.ClockSeconds(r.Ticks); ticks += r.Ticks;
                    minA = Math.Min(minA, a0); maxA = Math.Max(maxA, a0);
                }
                Console.WriteLine($"Tier {tier}: avgTicks {ticks / n:0}  before {Fmt(before / n)}  after {Fmt(after / n)} (range {Fmt(minA)}-{Fmt(maxA)})  clock at the bell {Fmt(clock / n)}");
                allBefore += before; allAfter += after; allClock += clock; all += n;
            }
            Console.WriteLine($"All tiers: before {Fmt(allBefore / all)}  after {Fmt(allAfter / all)}  clock {Fmt(allClock / all)}");
        }

        static string Fmt(double seconds) => MatchPacing.FormatClock(seconds);

        /// <summary>Match-structure stats per tier over 1000 seeded singles (docs/match_structure_research.md).</summary>
        static void Structure()
        {
            Console.WriteLine($"== structure (Balance v{Balance.Version}) ==");
            for (int tier = 0; tier < 4; tier++)
            {
                int n = 1000, under = 0, forced = 0, capBreaks = 0, firstWins = 0, lockup1 = 0, subs = 0;
                double early = 0, earlyPunch = 0, nf = 0, ticks = 0, teases = 0, hope = 0, chains = 0, exch = 0, spirit = 0, fire = 0, cut = 0, close = 0;
                for (int i = 0; i < n; i++)
                {
                    var fav = WrestlerSnapshot.Uniform("Fav", 90, (Archetype)(i % 4)); var dog = WrestlerSnapshot.Uniform("Dog", 40, (Archetype)((i / 4) % 4));
                    bool swap = i % 2 == 1;
                    var cfg = swap ? MatchConfig.Singles(dog, fav, tier, 1000 + i) : MatchConfig.Singles(fav, dog, tier, 1000 + i);
                    var r = new MatchSimulator(cfg).RunToEnd();
                    if (r.WinningTeam == (swap ? 0 : 1)) under++;
                    if (r.ForcedFinish) forced++;
                    ticks += r.Ticks;
                    int nfs = r.Events.Count(e => e.Type == MatchEventType.NearFall);
                    nf += nfs; if (nfs > r.NearFallCap) capBreaks++;
                    close += r.Events.Count(e => e.Type == MatchEventType.NearFall && e.Detail == Balance.CountClose);
                    teases += r.FinisherTeases; hope += r.HopeSpots; chains += r.Chains; exch += r.StrikeExchanges;
                    spirit += r.Events.Count(e => e.Type == MatchEventType.FightingSpirit);
                    fire += r.Events.Count(e => e.Type == MatchEventType.FireUp);
                    cut += r.Events.Count(e => e.Type == MatchEventType.CutOff);
                    if (r.FinishType == FinishType.Submission) subs++;
                    var first = r.Events.FirstOrDefault(e => e.Type == MatchEventType.Move && e.Tick == 1);
                    if (first != null && first.MoveName == MoveCatalog.LockUp.Name) lockup1++;
                    var firstFin = r.Events.FirstOrDefault(e => e.Type == MatchEventType.Finisher || e.Type == MatchEventType.FinisherTease);
                    if (firstFin != null && firstFin.Type == MatchEventType.Finisher && r.Events.Any(e => (e.Type == MatchEventType.Pin || e.Type == MatchEventType.Submission) && e.Tick == firstFin.Tick)) firstWins++;
                    int cutoffTick = (int)(r.Ticks * 0.15);
                    foreach (var e in r.Events.Where(e => e.Type == MatchEventType.Move && e.Tick <= cutoffTick)) { early++; if (e.MoveName == MoveCatalog.Punch.Name) earlyPunch++; }
                }
                double formula = 1 - MatchSimulator.FormulaWinProb(90, 40, tier);
                Console.WriteLine($"T{tier}: underdog {under * 100.0 / n:0.0}% (formula {formula * 100:0.0}%) | punch first15% {earlyPunch / early * 100:0.0}% | nearFalls {nf / n:0.00} (2.9s {close / n:0.00}) capBreaks {capBreaks} | ticks {ticks / n:0.0} forced {forced} | teases {teases / n:0.00} firstWins {firstWins} | hope {hope / n:0.00} cutoffs {cut / n:0.00} fireups {fire / n:0.00} chains {chains / n:0.00} exch {exch / n:0.00} spirit {spirit / n:0.00} subs {subs} | lockup@1 {lockup1}");
            }
        }

        /// <summary>Sequential-wrestling stats per tier (docs/sequential_wrestling_research.md).</summary>
        static void Sequences()
        {
            Console.WriteLine($"== sequences (Balance v{Balance.Version}) ==");
            for (int tier = 0; tier < 4; tier++)
            {
                int n = 1000;
                double ex = 0, links = 0, named = 0, chains = 0, rs = 0, rc = 0, mirror = 0, quick = 0, blocks = 0, callbacks = 0, recipeEx = 0, multi = 0;
                int maxDepth = 0;
                var depthHist = new int[5];
                for (int i = 0; i < n; i++)
                {
                    var a = WrestlerSnapshot.Uniform("A" + i, 50 + i % 40, (Archetype)(i % 4)); var b = WrestlerSnapshot.Uniform("B" + i, 50 + (i * 7) % 40, (Archetype)((i / 4) % 4));
                    var r = new MatchSimulator(MatchConfig.Singles(a, b, tier, 5000 + i)).RunToEnd();
                    ex += r.Exchanges; links += r.ExchangeLinks; named += r.NamedCounters; chains += r.CounterChains;
                    rs += r.RecipesStarted; rc += r.RecipesCompleted; mirror += r.MirrorSequences; quick += r.QuickStrikes;
                    blocks += r.FinisherBlocks; callbacks += r.Callbacks; maxDepth = Math.Max(maxDepth, r.MaxCounterDepth);
                    foreach (var g in r.Events.Where(e => e.Exchange > 0).GroupBy(e => e.Exchange))
                    {
                        int l = g.Select(e => e.Tick).Distinct().Count();
                        if (l >= 2) multi++;
                        if (g.Any(e => e.Recipe > 0)) recipeEx++;
                    }
                    foreach (var e in r.Events.Where(e => e.Type == MatchEventType.Move && e.Depth > 0)) depthHist[Math.Min(4, e.Depth)]++;
                }
                Console.WriteLine($"T{tier}: exchanges {ex / n:0.0} links/exchange {links / ex:0.00} multi-link {multi / ex * 100:0}% | named counters {named / n:0.0}/match chains {chains / n:0.00} maxDepth {maxDepth} (depth1 {depthHist[1]} d2 {depthHist[2]} d3 {depthHist[3]}) | recipes {rs / n:0.00} started {rc / n:0.00} whole, {recipeEx / ex * 100:0.0}% of exchanges, mirror {mirror / n:0.00} | quick strikes {quick / n:0.00} finisher blocks {blocks / n:0.00} callbacks {callbacks / n:0.00}");
            }
        }

        /// <summary>Play-by-play of the exchanges: one line per link, with position flow and counters.</summary>
        static void SequencePbp(int tier, int seed)
        {
            var a = WrestlerSnapshot.Uniform("Kenji Arata", 62, Archetype.Technician); a.FinisherName = "Rising Sun Driver"; a.Speed = 70;
            var b = WrestlerSnapshot.Uniform("Big Sal", 58, Archetype.Powerhouse); b.FinisherName = "Sal-Slam"; b.Power = 75;
            var r = new MatchSimulator(MatchConfig.Singles(a, b, tier, seed)).RunToEnd();
            string N(int s) => s < 0 ? "" : s < 2 ? a.Name : b.Name;
            Console.WriteLine($"T{tier} seed {seed}: exchanges {r.Exchanges}, links {r.ExchangeLinks}, named counters {r.NamedCounters}, recipes {r.RecipesStarted}/{r.RecipesCompleted}");
            int lastEx = -1;
            foreach (var e in r.Events)
            {
                if (e.Type == MatchEventType.Move)
                {
                    if (e.Exchange != lastEx) { Console.WriteLine(e.Exchange > 0 ? $"-- exchange {e.Exchange}{(e.Recipe > 0 ? " (recipe " + e.Recipe + (e.Mirror ? ", mirror" : "") + ")" : "")}" : "--"); lastEx = e.Exchange; }
                    string name = e.MoveName == MoveCatalog.FinisherMoveId ? e.Detail : e.MoveName;
                    string ctr = e.Depth > 0 ? $"{new string(' ', e.Depth * 2)}↳ counter: " : "";
                    Console.WriteLine($"t{e.Tick:000} {ctr}{N(e.Actor)} {name}{(e.Hit ? "" : " ✗")}   [{e.From}→{e.To}{(e.EndsExchange ? ", stop" : "")}]{(string.IsNullOrEmpty(e.Detail) || e.MoveName == MoveCatalog.FinisherMoveId ? "" : " (" + e.Detail + ")")}");
                }
                else if (MatchEventTypes.IsStructure(e.Type) || e.Type == MatchEventType.NearFall || e.Type == MatchEventType.Pin)
                    Console.WriteLine($"t{e.Tick:000}     {e.Type} {N(e.Actor)}{(string.IsNullOrEmpty(e.Detail) ? "" : " (" + e.Detail + ")")}");
            }
        }

        static void PlayByPlay(int tier, int seed)
        {
            var a = WrestlerSnapshot.Uniform("Kenji Arata", 62, Archetype.Technician); a.FinisherName = "Rising Sun Driver"; a.Speed = 70;
            var b = WrestlerSnapshot.Uniform("Big Sal", 58, Archetype.Powerhouse); b.FinisherName = "Sal-Slam"; b.Power = 75;
            var cfg = MatchConfig.Singles(a, b, tier, seed);
            var r = new MatchSimulator(cfg).RunToEnd();
            string N(int s) => s < 0 ? "" : s < 2 ? a.Name : b.Name;
            var skip = new HashSet<MatchEventType> { MatchEventType.Tick, MatchEventType.MomentumChange, MatchEventType.CrowdIntensity, MatchEventType.Interaction, MatchEventType.Move, MatchEventType.StreakBreaker, MatchEventType.LocationChange };
            var lines = new List<(int tick, string text)>();
            foreach (var e in r.Events)
            {
                string t;
                if (e.Type == MatchEventType.Move) t = $"{N(e.Actor)} {(e.MoveName == MoveCatalog.FinisherMoveId ? e.Detail : e.MoveName)}{(e.Hit ? "" : " (reversed/blocked)")}";
                else if (skip.Contains(e.Type)) continue;
                else t = $"  {e.Type} {N(e.Actor)}{(e.Target >= 0 ? " -> " + N(e.Target) : "")}{(string.IsNullOrEmpty(e.MoveName) ? "" : " " + e.MoveName)}{(string.IsNullOrEmpty(e.Detail) ? "" : " (" + e.Detail + ")")}{(e.BodyPart != BodyPart.None ? " [" + e.BodyPart + "]" : "")}";
                lines.Add((e.Tick, t));
            }
            var moves = r.Events.Where(e => e.Type == MatchEventType.Move || MatchEventTypes.IsStructure(e.Type) || e.Type == MatchEventType.PhaseChange).ToList();
            Console.WriteLine($"T{tier} seed {seed}: {a.Name} (Technician) vs {b.Name} (Powerhouse), billing {r.Billing}, near-fall cap {r.NearFallCap}");
            int shown = 0;
            foreach (var e in r.Events)
            {
                if (shown >= 30) break;
                if (e.Type == MatchEventType.Move) { Console.WriteLine($"t{e.Tick:000} {N(e.Actor)}: {(e.MoveName == MoveCatalog.FinisherMoveId ? e.Detail : e.MoveName)}{(e.Hit ? "" : " -> reversed")}"); shown++; }
                else if (MatchEventTypes.IsStructure(e.Type) || e.Type == MatchEventType.Counter || e.Type == MatchEventType.NearFall || e.Type == MatchEventType.Kickout || e.Type == MatchEventType.PhaseChange)
                { Console.WriteLine($"t{e.Tick:000}     {e.Type} {N(e.Actor)}{(string.IsNullOrEmpty(e.Detail) ? "" : " (" + e.Detail + ")")}{(e.BodyPart != BodyPart.None ? " [" + e.BodyPart + "]" : "")}"); shown++; }
            }
            Console.WriteLine("   ...");
            int from = Math.Max(0, r.Ticks - 12);
            foreach (var e in r.Events.Where(e => e.Tick > from))
            {
                if (e.Type == MatchEventType.Move) Console.WriteLine($"t{e.Tick:000} {N(e.Actor)}: {(e.MoveName == MoveCatalog.FinisherMoveId ? e.Detail : e.MoveName)}{(e.Hit ? "" : " -> reversed")}");
                else if (!skip.Contains(e.Type)) Console.WriteLine($"t{e.Tick:000}     {e.Type} {N(e.Actor)}{(string.IsNullOrEmpty(e.MoveName) || e.Type == MatchEventType.Counter ? "" : " " + e.MoveName)}{(string.IsNullOrEmpty(e.Detail) ? "" : " (" + e.Detail + ")")}{(e.BodyPart != BodyPart.None ? " [" + e.BodyPart + "]" : "")}");
            }
            Console.WriteLine("Beats: " + string.Join(", ", r.Events.Where(e => MatchEventTypes.IsStructure(e.Type) || e.Type == MatchEventType.NearFall)
                .Select(e => $"t{e.Tick} {e.Type}{(e.Type == MatchEventType.NearFall ? "(" + e.Detail + ")" : "")} {N(e.Actor)}{(string.IsNullOrEmpty(e.Detail) || e.Type == MatchEventType.NearFall ? "" : " " + e.Detail)}{(e.BodyPart != BodyPart.None ? " [" + e.BodyPart + "]" : "")}")));
            Console.WriteLine($"Winner {(r.WinningTeam == 0 ? a.Name : b.Name)} by {r.FinishType} at t{r.Ticks}; near-falls {r.Events.Count(e => e.Type == MatchEventType.NearFall)}, hope spots {r.HopeSpots}, teases {r.FinisherTeases}");
        }

        static void Diag()
        {
            int n = 1000; double fin = 0, fko = 0, nf = 0, rev = 0, sig = 0, cb = 0; int forced = 0; var hist = new int[8];
            for (int i = 0; i < n; i++)
            {
                var r = new MatchSimulator(MatchConfig.Singles(WrestlerSnapshot.Uniform("A", 60 + i % 30), WrestlerSnapshot.Uniform("B", 55), i % 4, 9000 + i)).RunToEnd();
                fin += r.Events.Count(e => e.Type == MatchEventType.Finisher);
                fko += r.Events.Count(e => e.Type == MatchEventType.Kickout && e.Value == 1);
                nf += r.Events.Count(e => e.Type == MatchEventType.NearFall);
                rev += r.Events.Count(e => e.Type == MatchEventType.Reversal);
                sig += r.Events.Count(e => e.Type == MatchEventType.Signature);
                cb += r.Events.Count(e => e.Type == MatchEventType.Comeback);
                if (r.ForcedFinish) forced++;
                hist[Math.Min(7, (r.Ticks - 150) / 10)]++;
            }
            Console.WriteLine($"per match: finishers {fin / n:0.00} finisherKickouts {fko / n:0.00} nearFalls {nf / n:0.00} reversals {rev / n:0.00} signatures {sig / n:0.00} comebacks {cb / n:0.00} forced {forced}/{n}");
            Console.WriteLine("end tick hist (150-159,160-..): " + string.Join(" ", hist));
            double tg = 0, ht = 0, dt = 0; int tf = 0, tn = 300;
            for (int i = 0; i < tn; i++)
            {
                var c = MatchConfig.Tag(WrestlerSnapshot.Uniform("A1", 60), WrestlerSnapshot.Uniform("A2", 60), WrestlerSnapshot.Uniform("B1", 60), WrestlerSnapshot.Uniform("B2", 60), 2, 77 + i);
                c.Strategy[0] = i % 2 == 0 ? TagStrategy.SaveHotTag : TagStrategy.StartStrong; c.FinishChoice[1] = TagFinishChoice.DoubleTeam;
                var r = new MatchSimulator(c).RunToEnd();
                tg += r.Events.Count(e => e.Type == MatchEventType.Tag); ht += r.Events.Count(e => e.Type == MatchEventType.HotTag); dt += r.Events.Count(e => e.Type == MatchEventType.DoubleTeam); if (r.ForcedFinish) tf++;
            }
            Console.WriteLine($"tag per match: tags {tg / tn:0.00} hot {ht / tn:0.00} doubleTeam {dt / tn:0.00} forced {tf}/{tn}");
        }

        static void Probe()
        {
            int n = 500; double late = 0, above = 0; var maxHist = new int[11];
            for (int i = 0; i < n; i++)
            {
                var sim = new MatchSimulator(MatchConfig.Singles(WrestlerSnapshot.Uniform("A", 60), WrestlerSnapshot.Uniform("B", 60), 2, 300 + i));
                while (!sim.IsOver) { sim.Step(); if (sim.CurrentTick > sim.TargetTicks * 0.8) { late++; double mx = Math.Max(sim.Momentum(0), sim.Momentum(2)); if (mx > 70) above++; maxHist[(int)(mx / 10)]++; } }
            }
            Console.WriteLine($"finish-window ticks with someone >70: {above / late * 100:0.0}%  hist by 10s: {string.Join(" ", maxHist)}");
        }

        // ================================================================== quality distribution

        static void QualityDist(bool hot)
        {
            var rng = new Random(42); int n = 1000; var stars = new List<double>(); var debts = new List<double>();
            double il = 0, sh = 0, cr = 0, fp = 0, nv = 0, hy = 0;
            for (int i = 0; i < n; i++)
            {
                int tier = rng.Next(4);
                var cfg = MatchConfig.Singles(WrestlerSnapshot.Uniform("A", 40 + rng.Next(50)), WrestlerSnapshot.Uniform("B", 40 + rng.Next(50)), tier, 20000 + i, (Stakes)rng.Next(5));
                double pop = hot ? 90 : 20 + rng.Next(70);
                cfg.RivalryMeter = rng.NextDouble() < 0.3 ? rng.Next(101) : 0; cfg.CareerMomentFlag = rng.NextDouble() < 0.1; cfg.HasHistory = cfg.RivalryMeter > 0;
                if (hot) { cfg.TeamA[0].Traits.Add(Trait.ComebackKid); cfg.TeamB[0].Traits.Add(Trait.IronWill); cfg.Tier = 3; cfg.Stakes = Stakes.Title; cfg.RivalryMeter = 100; cfg.CareerMomentFlag = true; cfg.HasHistory = true; }
                var r = new MatchSimulator(cfg).RunToEnd();
                var q = MatchQualityScorer.Score(cfg, r, pop);
                stars.Add(q.DisplayStars); debts.Add(r.FinalSellingDebt);
                il += q.InternalLogic; sh += q.Shape; cr += q.CrowdInvestment; fp += q.FinishPayoff; nv += q.Novelty; hy += q.Hype.Total;
            }
            stars.Sort(); debts.Sort();
            Console.WriteLine($"== quality ({(hot ? "max-hype configs" : "mixed configs")}, {n} matches) ==");
            Console.WriteLine($"avg hype {hy / n:0.00} | logic {il / n:0.00} shape {sh / n:0.00} crowd {cr / n:0.00} payoff {fp / n:0.00} novelty {nv / n:0.00}");
            Console.WriteLine($"median {stars[n / 2]} p10 {stars[n / 10]} p90 {stars[n * 9 / 10]} 5-star {stars.Count(x => x >= 5.0) * 100.0 / n:0.0}% | debt p10/50/90 {debts[n / 10]:0} {debts[n / 2]:0} {debts[n * 9 / 10]:0}");
            Console.WriteLine("histogram: " + string.Join(" ", Enumerable.Range(2, 9).Select(k => $"{k / 2.0:0.0}:{stars.Count(x => x == k / 2.0)}")));
        }

        // ================================================================== readable match logs

        static readonly string[] Names = { "\"Mad Dog\" Mulligan", "Kenji Arata", "Rosa Vega", "The Bishop", "Tommy Tidal", "Big Sal", "Jet Moreno", "Iron Mike Orr" };

        static MatchConfig LogConfig(int i)
        {
            var rng = new Random(777 + i);
            WrestlerSnapshot W(int k)
            {
                var w = WrestlerSnapshot.Uniform(Names[(i * 3 + k) % Names.Length], 40 + rng.Next(50), (Archetype)rng.Next(4));
                w.Speed = Math.Max(1, Math.Min(100, w.Speed + rng.Next(-15, 16)));
                w.Power = Math.Max(1, Math.Min(100, w.Power + rng.Next(-15, 16)));
                w.FinisherName = new[] { "Mulligan Stew", "Rising Sun Driver", "Vega Lock", "Last Rites", "Tidal Wave", "Sal-Slam", "Jet Stream", "Orr Breaker" }[(i * 3 + k) % 8];
                w.FinisherType = w.FinisherName.EndsWith("Lock") ? FinishType.Submission : FinishType.Pinfall;
                var traits = new[] { Trait.ComebackKid, Trait.GlassCannon, Trait.CrowdFavorite, Trait.IronWill, Trait.Showman, Trait.Veteran };
                w.Traits.Add(traits[rng.Next(traits.Length)]);
                w.Popularity = 20 + rng.Next(70);
                w.Hometown = new[] { "Scranton", "Osaka", "El Paso", "Leeds" }[rng.Next(4)];
                w.Dream = "headlining the Dome"; w.Taunt = "the throat-slash";
                return w;
            }
            MatchConfig cfg;
            int kind = i % 5;
            if (kind == 3) { cfg = MatchConfig.Tag(W(0), W(1), W(2), W(3), 2, 4000 + i); cfg.Strategy[0] = TagStrategy.SaveHotTag; }
            else cfg = MatchConfig.Singles(W(0), W(1), i % 4, 4000 + i, kind == 2 ? Stakes.Title : Stakes.Standard);
            if (kind == 2) { cfg.Tier = 3; cfg.RivalryMeter = 85; cfg.HasHistory = true; cfg.CareerMomentFlag = true; cfg.CareerMomentLabel = "first title shot"; }
            if (kind == 4 && i < 5) cfg.Tutorial = true;
            return cfg;
        }

        static void Logs(int count)
        {
            string dir = Path.Combine(HarnessDir(), "output");
            Directory.CreateDirectory(dir);
            Console.WriteLine($"== logs: {count} matches -> {dir} ==");
            for (int i = 0; i < count; i++)
            {
                var cfg = LogConfig(i);
                var text = RenderMatch(cfg, out string summary);
                File.WriteAllText(Path.Combine(dir, $"match_{i + 1:00}.txt"), text);
                Console.WriteLine($"match_{i + 1:00}: {summary}");
            }
        }

        static string HarnessDir()
        {
            var d = new DirectoryInfo(AppContext.BaseDirectory);
            while (d != null && !File.Exists(Path.Combine(d.FullName, "MatchLogHarness.csproj"))) d = d.Parent;
            return d?.FullName ?? Directory.GetCurrentDirectory();
        }

        public static string RenderMatch(MatchConfig cfg, out string summary)
        {
            var sb = new StringBuilder();
            var sim = new MatchSimulator(cfg);
            var bank = new CommentaryBank(cfg.Seed);
            var ctx = new MatchCommentaryContext { Config = cfg, Tutorial = cfg.Tutorial };
            if (cfg.RivalryMeter > 0) ctx.ExtraSlots["beenThere"] = "true";
            double avgPop = cfg.TeamA.Concat(cfg.TeamB).Average(w => w.Popularity);
            var hype = MatchQualityScorer.ComputeHype(cfg, avgPop);
            double odds = MonteCarloOdds.WinRateA(cfg);

            string Team(List<WrestlerSnapshot> t) => string.Join(" & ", t.Select(w => $"{w.Name} ({w.Archetype}, avg {w.StatAverage:0}, {string.Join("/", w.Traits)})"));
            sb.AppendLine($"RINGSIDE MATCH LOG  seed {cfg.Seed}  Balance v{Balance.Version}");
            sb.AppendLine($"Tier {cfg.Tier}  {(cfg.IsTag ? "TAG" : "SINGLES")}  stakes {cfg.Stakes}  rivalry {cfg.RivalryMeter}  history {cfg.HasHistory}  moment {(cfg.CareerMomentFlag ? cfg.CareerMomentLabel : "-")}{(cfg.Tutorial ? "  TUTORIAL" : "")}");
            sb.AppendLine($"A: {Team(cfg.TeamA)}");
            sb.AppendLine($"B: {Team(cfg.TeamB)}");
            sb.AppendLine($"Tale of the Tape: hype {hype.Total:0.00} (rivalry {hype.Rivalry:0.00} stakes {hype.Stakes:0.00} crowd {hype.Crowd:0.00} moment {hype.CareerMoment:0.00})  Monte Carlo odds A {odds * 100:0}%");
            sb.AppendLine(new string('-', 110));

            var tickLines = new List<string>(); var tickEvents = new List<string>();
            sim.OnCrowdIntensity += c => ctx.Crowd = c;
            sim.OnEvent += e =>
            {
                string line = bank.ForEvent(e, ctx);
                if (!string.IsNullOrEmpty(line)) tickLines.Add(line);
                if (e.Type != MatchEventType.Tick && e.Type != MatchEventType.MomentumChange && e.Type != MatchEventType.CrowdIntensity && e.Type != MatchEventType.Interaction)
                    tickEvents.Add(ShortEvent(e, cfg));
            };
            while (!sim.IsOver)
            {
                tickLines.Clear(); tickEvents.Clear();
                sim.Step();
                if (tickLines.Count == 0) tickLines.Add("(" + bank.TickColor(sim, ctx) + ")");
                int a = sim.LegalSlot(0), b = sim.LegalSlot(1);
                sb.AppendLine($"t{sim.CurrentTick:000} {sim.CurrentPhase,-14} A {Bar(sim.Momentum(a))} {sim.Momentum(a),3:0}  B {Bar(sim.Momentum(b))} {sim.Momentum(b),3:0}  crowd {sim.CurrentCrowd,3:0} | {string.Join(" ", tickLines)}");
                if (tickEvents.Count > 0) sb.AppendLine($"       events: {string.Join(", ", tickEvents)}");
            }
            var r = sim.Result;
            var q = MatchQualityScorer.Score(cfg, r, avgPop);
            sb.AppendLine(new string('-', 110));
            string winner = cfg.IsTag ? (r.WinningTeam == 0 ? "Team A" : "Team B") : (r.WinningTeam == 0 ? cfg.TeamA[0].Name : cfg.TeamB[0].Name);
            sb.AppendLine($"RESULT: {winner} wins by {r.FinishType} at {r.Ticks} ticks ({TimeSpan.FromSeconds(r.DurationSeconds):m\\:ss}){(r.ForcedFinish ? " [FORCED]" : "")}{(r.TutorialScripted ? " [TUTORIAL FINISH]" : "")}  maxStreak {r.MaxConsecutiveTicksBySide}");
            sb.AppendLine($"QUALITY: {q.DisplayStars:0.0} stars (raw {q.Stars:0.00}) = hype {q.Hype.Total:0.00} + performance {q.Performance:0.00}");
            sb.AppendLine($"  hype: rivalry {q.Hype.Rivalry:0.00} stakes {q.Hype.Stakes:0.00} crowd {q.Hype.Crowd:0.00} moment {q.Hype.CareerMoment:0.00}");
            sb.AppendLine($"  performance: logic {q.InternalLogic:0.00}/0.6 shape {q.Shape:0.00}/0.8 crowd {q.CrowdInvestment:0.00}/0.5 payoff {q.FinishPayoff:0.00}/0.7 novelty {q.Novelty:0.00}/0.4");
            sb.AppendLine($"  notes: {q.Notes}");
            var hl = HighlightSelector.Select(r);
            sb.AppendLine("HIGHLIGHTS: " + string.Join(" | ", hl.Select(ix => $"t{r.Events[ix].Tick} {ShortEvent(r.Events[ix], cfg)}")));
            int nf = r.Events.Count(e => e.Type == MatchEventType.NearFall), hot = r.Events.Count(e => e.Type == MatchEventType.HotTag);
            summary = $"T{cfg.Tier} {(cfg.IsTag ? "tag" : "singles")} {cfg.Stakes,-8} {winner} by {r.FinishType} @t{r.Ticks} | {q.DisplayStars:0.0}* (hype {q.Hype.Total:0.00} perf {q.Performance:0.00}) nearFalls {nf}{(cfg.IsTag ? $" hotTags {hot}" : "")}{(cfg.Tutorial ? " TUTORIAL" : "")}{(r.ForcedFinish ? " FORCED" : "")}";
            return sb.ToString();
        }

        static string Bar(double m)
        {
            int n = (int)Math.Round(m / 10.0);
            return "[" + new string('#', n) + new string('.', 10 - n) + "]";
        }

        static string ShortEvent(MatchEvent e, MatchConfig cfg)
        {
            string Name(int s) { if (s < 0) return ""; var t = s < 2 ? cfg.TeamA : cfg.TeamB; return s % 2 < t.Count ? t[s % 2].Name : ""; }
            switch (e.Type)
            {
                case MatchEventType.Move: return $"{Name(e.Actor)} {(e.MoveName == MoveCatalog.FinisherMoveId ? e.Detail : e.MoveName)}{(e.Hit ? "" : " (miss)")}@{e.HitFrame}";
                case MatchEventType.PhaseChange: return $"phase->{e.Detail}";
                case MatchEventType.StreakBreaker: return $"streak breaker {e.Detail}";
                case MatchEventType.TraitFired: return $"{Name(e.Actor)} trait {e.Detail}{(e.Value >= 1 ? " (mattered)" : "")}";
                case MatchEventType.Intervention: return $"intervention {e.Detail}";
                default: return $"{e.Type} {Name(e.Actor)}{(e.Target >= 0 ? " -> " + Name(e.Target) : "")}{(string.IsNullOrEmpty(e.Detail) ? "" : " (" + e.Detail + ")")}".TrimEnd();
            }
        }
    }
}
