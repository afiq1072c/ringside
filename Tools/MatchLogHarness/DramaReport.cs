using System;
using System.Collections.Generic;
using System.Linq;
using Ringside.Animation;
using Ringside.Sim;

namespace Ringside.Tools
{
    /// <summary>
    /// The end of a match as the audience sees it (FightCut + FightPacer, 1x): near-falls in the last two minutes, and how much
    /// happens between a finisher that failed and the next one.
    /// </summary>
    static class DramaReport
    {
        static readonly Archetype[] Types = { Archetype.Powerhouse, Archetype.Technician, Archetype.HighFlyer, Archetype.Showman };

        public static void Run(int n)
        {
            Console.WriteLine($"== the last two minutes ({n} singles per row, 1x) ==");
            foreach (var stakes in new[] { Stakes.Title, Stakes.Standard })
                for (int tier = 0; tier < 4; tier++)
                {
                    double scale = stakes == Stakes.Title ? Balance.PaceScaleTitle : Balance.PaceScaleNormal;
                    int short2 = 0, forced = 0, quick = 0, retries = 0, dog = 0, first = 0; double near = 0, ticks = 0, seconds = 0, gapSeconds = 0; var gaps = new List<int>();
                    for (int i = 0; i < n; i++)
                    {
                        var fav = WrestlerSnapshot.Uniform("Fav", i % 3 == 0 ? 60 : 90, Types[i % 4]); var und = WrestlerSnapshot.Uniform("Dog", i % 3 == 0 ? 60 : 40, Types[i / 4 % 4]);
                        var cfg = i % 2 == 1 ? MatchConfig.Singles(und, fav, tier, 7000 + i, stakes) : MatchConfig.Singles(fav, und, tier, 7000 + i, stakes);
                        var r = new MatchSimulator(cfg).RunToEnd();
                        if (r.ForcedFinish) forced++;
                        if (!r.SurpriseFinish && r.Events.Count(e => e.Type == MatchEventType.Move && e.MoveName == MoveCatalog.FinisherMoveId) == 1) first++;
                        if (i % 3 != 0 && r.WinningTeam == (i % 2 == 1 ? 0 : 1)) dog++;
                        ticks += r.Ticks;
                        var cut = FightCut.Build(cfg, t => MatchPacing.ClockSeconds(t, scale));
                        var pacer = new FightPacer(cut, MatchPacing.ClockSeconds(cut.Ticks, scale) * Balance.PlayRate1x);
                        double time = 0, failedAt = -1; int moves = 0; var at = new List<double>();
                        for (int t = 1; t <= cut.Ticks; t++)
                        {
                            if (!cut.Shows(t)) continue;
                            var ev = cut.EventsAt(t);
                            bool fin = ev.Any(e => e.Type == MatchEventType.Move && e.MoveName == MoveCatalog.FinisherMoveId);
                            if (fin && failedAt >= 0) { retries++; gaps.Add(moves); gapSeconds += time - failedAt; if (moves < 2) quick++; }
                            else if (!fin && FightCut.MainOf(ev) != null) moves++;
                            if (ev.Any(e => e.Type == MatchEventType.NearFall)) at.Add(time);
                            time += pacer.HoldAfter(t, 0) / Balance.PlayRate1x;
                            if (fin) { failedAt = time; moves = 0; }
                        }
                        int last = at.Count(x => x >= time - 120);
                        near += last; if (last < 2) short2++; seconds += time;
                    }
                    Console.WriteLine($"{stakes,-8} tier {tier}: {seconds / n:0} s, near-falls in the last 2 min {near / n:0.00} (under two in {100.0 * short2 / n:0}%), next finisher after a failed one: {gaps.Average():0.0} moves and {gapSeconds / retries:0.0} s later (under two moves {100.0 * quick / retries:0}%), underdog {100.0 * dog / (n - (n + 2) / 3):0.0}%, ticks {ticks / n:0}, won by the first finisher {100.0 * first / n:0}%, forced {100.0 * forced / n:0.0}%");
                }
        }
    }
}
