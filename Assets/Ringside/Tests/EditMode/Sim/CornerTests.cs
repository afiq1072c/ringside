using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Ringside.Sim;

namespace Ringside.Tests
{
    /// <summary>
    /// The corner (docs/CORNER_DESIGN.md): every shout is charge-limited and gated by context, stances have a cooldown,
    /// the effects are bounded (no corner input guarantees a win; the odds move only a little), and replays reproduce
    /// every kind exactly.
    /// </summary>
    public class CornerTests
    {
        static string LogString(MatchResult r)
        {
            var sb = new StringBuilder();
            foreach (var e in r.Events) sb.AppendLine(e.ToString());
            return sb.ToString();
        }

        static MatchConfig Singles(int i, int statA = 60, int statB = 60, int tier = -1) =>
            MatchConfig.Singles(WrestlerSnapshot.Uniform("A", statA, (Archetype)(i % 4)), WrestlerSnapshot.Uniform("B", statB, (Archetype)((i / 4) % 4)),
                                tier < 0 ? i % 4 : tier, 70000 + i);

        static MatchConfig Tag(int i) =>
            MatchConfig.Tag(WrestlerSnapshot.Uniform("A1", 55 + i % 20), WrestlerSnapshot.Uniform("A2", 60, Archetype.HighFlyer),
                            WrestlerSnapshot.Uniform("B1", 60, Archetype.Technician), WrestlerSnapshot.Uniform("B2", 50 + i % 25), i % 4, 80000 + i);

        /// <summary>The greediest corner: every shout the moment it is allowed (Fire up! when in trouble), one stance from the bell.</summary>
        static void Greedy(MatchSimulator s, int team, Tactics stance)
        {
            if (s.CurrentTick == 0 && stance != Tactics.Balanced) s.SetTactics(team, stance);
            if (s.CanPepTalk(team) && s.InTrouble(team)) s.PepTalk(team);
            if (s.CanCallFinish(team)) s.CallTheFinish(team);
            if (s.CanBrace(team)) s.Brace(team);
            if (s.CanWorkPart(team)) s.WorkPart(team);
        }

        static MatchResult RunGreedy(MatchConfig cfg, int team, Tactics stance)
        {
            var s = new MatchSimulator(cfg);
            while (!s.IsOver) { Greedy(s, team, stance); s.Step(); }
            return s.Result;
        }

        static int Count(MatchResult r, string kind) => r.Events.Count(e => e.Type == MatchEventType.Intervention && e.Detail == kind);

        [Test]
        public void Shouts_AreChargeLimited_EvenWhenSpammedEveryTick()
        {
            for (int i = 0; i < 40; i++)
            {
                var s = new MatchSimulator(i % 5 == 4 ? Tag(i) : Singles(i));
                while (!s.IsOver)
                {
                    s.PepTalk(0); s.CallTheFinish(0); s.Brace(0); s.WorkPart(0);
                    s.Step();
                }
                var r = s.Result;
                Assert.That(Count(r, MatchSimulator.KindPepTalk), Is.LessThanOrEqualTo(Balance.PepTalkUses));
                Assert.That(Count(r, MatchSimulator.KindCallFinish), Is.LessThanOrEqualTo(Balance.CallFinishUses));
                Assert.That(Count(r, MatchSimulator.KindBrace), Is.LessThanOrEqualTo(Balance.BraceUses));
                Assert.That(Count(r, MatchSimulator.KindWorkPart), Is.LessThanOrEqualTo(Balance.WorkPartUses));
                Assert.That(s.PepTalksLeft(1), Is.EqualTo(Balance.PepTalkUses), "the other corner is untouched");
                Assert.That(r.Events.Where(e => e.Type == MatchEventType.Intervention).All(e => MatchSimulator.TeamOf(e.Actor) == 0), Is.True);
            }
        }

        [Test]
        public void Shouts_OnlyApplyInTheirContext()
        {
            int finishCalls = 0, braces = 0, works = 0;
            for (int i = 0; i < 80; i++)
            {
                var s = new MatchSimulator(Singles(i));
                while (!s.IsOver)
                {
                    bool window = s.FinishWindowOpen, building = s.OpponentBuilding(0), heat = s.HeatTeam == 0;
                    int before = s.Result.Events.Count;
                    // Ask for every shout every tick; the sim decides at the start of the next tick.
                    if (s.CallFinishLeft(0) > 0) s.CallTheFinish(0);
                    if (s.BraceLeft(0) > 0) s.Brace(0);
                    if (s.WorkPartLeft(0) > 0) s.WorkPart(0);
                    s.Step();
                    foreach (var e in s.Result.Events.Skip(before).Where(e => e.Type == MatchEventType.Intervention))
                    {
                        // Context is checked when the shout lands (start of this tick), so compare with the state the sim saw.
                        if (e.Detail == MatchSimulator.KindCallFinish) { finishCalls++; Assert.That(window || s.FinishWindowOpen, Is.True, "finish call outside the window"); }
                        if (e.Detail == MatchSimulator.KindBrace) { braces++; Assert.That(building || s.CurrentBeat >= MatchBeat.NearFall, Is.True, "brace with no threat"); }
                        if (e.Detail == MatchSimulator.KindWorkPart) { works++; Assert.That(heat, Is.True, "work the part without the heat"); Assert.That(e.BodyPart, Is.Not.EqualTo(BodyPart.None)); }
                    }
                }
                Assert.That(s.ActiveTicksLeft(0, MatchSimulator.KindCallFinish), Is.LessThanOrEqualTo(Balance.CallFinishDurationTicks));
            }
            TestContext.WriteLine($"finish calls {finishCalls}, braces {braces}, work-the-part {works} in 80 matches");
            Assert.That(finishCalls, Is.GreaterThan(60), "the finish call is available in almost every match");
            Assert.That(braces, Is.GreaterThan(10));
            Assert.That(works, Is.GreaterThan(10));
        }

        [Test]
        public void Stance_HasACooldown_AndIsReadBack()
        {
            var s = new MatchSimulator(Singles(3));
            var stances = new[] { Tactics.Aggressive, Tactics.Defensive, Tactics.Balanced };
            int k = 0;
            while (!s.IsOver) { s.SetTactics(0, stances[k++ % 3]); s.Step(); }
            var ticks = s.Result.Events.Where(e => e.Type == MatchEventType.Intervention && e.Detail == MatchSimulator.KindTactics).Select(e => e.Tick).ToList();
            Assert.That(ticks.Count, Is.GreaterThan(5));
            for (int i = 1; i < ticks.Count; i++) Assert.That(ticks[i] - ticks[i - 1], Is.GreaterThanOrEqualTo(Balance.TacticsCooldownTicks));
            var last = s.Result.Events.Last(e => e.Type == MatchEventType.Intervention && e.Detail == MatchSimulator.KindTactics);
            Assert.That(s.TacticsOf(0), Is.EqualTo((Tactics)(int)last.Value));
        }

        [Test]
        public void Replay_ReproducesEveryCornerKind()
        {
            int kinds = 0;
            for (int i = 0; i < 16; i++)
            {
                var cfg = i % 4 == 3 ? Tag(i) : Singles(i);
                var live = RunGreedy(cfg, i % 2, i % 3 == 0 ? Tactics.Aggressive : Tactics.Defensive);
                var recorded = live.Events.Where(e => e.Type == MatchEventType.Intervention).ToList();
                kinds = System.Math.Max(kinds, recorded.Select(e => e.Detail).Distinct().Count());
                var replay = new MatchSimulator(cfg);
                foreach (var e in recorded) replay.ScheduleIntervention(e.Tick, MatchSimulator.TeamOf(e.Actor), e.Detail, (int)e.Value);
                Assert.That(LogString(replay.RunToEnd()), Is.EqualTo(LogString(live)), "seed " + cfg.Seed);
            }
            Assert.That(kinds, Is.GreaterThanOrEqualTo(4), "the greedy corner used most kinds in at least one match");
        }

        [Test]
        public void Corner_IsBounded_AndNeverGuaranteesAWin()
        {
            const int n = 600;
            foreach (var stance in new[] { Tactics.Balanced, Tactics.Aggressive, Tactics.Defensive })
            {
                // Underdog 40 vs 90 at Tier 0 (cap 30%): the corner works for the underdog, who sits on either side.
                int baseWins = 0, cornerWins = 0, evenWins = 0;
                for (int i = 0; i < n; i++)
                {
                    bool swap = i % 2 == 1;
                    int dogTeam = swap ? 0 : 1;
                    var cfg = swap ? MatchConfig.Singles(WrestlerSnapshot.Uniform("Dog", 40), WrestlerSnapshot.Uniform("Fav", 90), 0, 90000 + i)
                                   : MatchConfig.Singles(WrestlerSnapshot.Uniform("Fav", 90), WrestlerSnapshot.Uniform("Dog", 40), 0, 90000 + i);
                    if (new MatchSimulator(cfg).RunToEnd().WinningTeam == dogTeam) baseWins++;
                    if (RunGreedy(cfg, dogTeam, stance).WinningTeam == dogTeam) cornerWins++;
                    var even = Singles(i, 60, 60, i % 4);
                    if (RunGreedy(even, i % 2, stance).WinningTeam == i % 2) evenWins++;
                }
                double b = baseWins / (double)n, c = cornerWins / (double)n, ev = evenWins / (double)n;
                TestContext.WriteLine($"{stance}: underdog {b:P1} -> {c:P1} with the corner; even match {ev:P1}");
                Assert.That(c - b, Is.LessThanOrEqualTo(Balance.CornerMaxWinShift), "the corner moves the odds a little, not a lot");
                Assert.That(c, Is.LessThan(0.5), "the corner never turns a 40 into the favorite against a 90");
                Assert.That(ev, Is.InRange(0.5 - Balance.CornerMaxWinShift, 0.5 + Balance.CornerMaxWinShift));
            }
        }

        [Test]
        public void NoInput_MatchesAreUntouchedByTheCornerCode()
        {
            // With no input nothing is scheduled, so every corner query is idle and the log is reproducible.
            for (int i = 0; i < 20; i++)
            {
                var cfg = Singles(i);
                var a = new MatchSimulator(cfg);
                while (!a.IsOver)
                {
                    // Reading the corner state every tick (as the HUD does) must not change anything.
                    a.CanPepTalk(0); a.CanCallFinish(0); a.CanBrace(0); a.CanWorkPart(0); a.CanSetTactics(0); a.InTrouble(0); a.TicksToFinishWindow.ToString();
                    a.Step();
                }
                Assert.That(LogString(a.Result), Is.EqualTo(LogString(new MatchSimulator(cfg).RunToEnd())));
                Assert.That(a.Result.Events.Any(e => e.Type == MatchEventType.Intervention), Is.False);
            }
        }
    }
}
