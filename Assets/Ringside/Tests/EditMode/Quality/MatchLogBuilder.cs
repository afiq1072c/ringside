using System;
using Ringside.Sim;

namespace Ringside.Tests
{
    /// <summary>
    /// Builds hand-made MatchResult event logs (one call = one tick) for Match Quality and highlight tests.
    /// Emits the same event shapes the simulator does: Tick, Move, Interaction, Counter/Reversal, NearFall,
    /// Kickout, Finisher, Pin, MomentumChange, PhaseChange, TraitFired, Signature, Comeback, Tag, HotTag,
    /// CrowdIntensity, plus one CrowdSeries entry per tick (the crowd channel value set by <see cref="Crowd"/>).
    /// </summary>
    public sealed class MatchLogBuilder
    {
        public readonly MatchResult Result = new MatchResult();
        readonly double[] _m = { 50, 50, 50, 50 };
        int _tick;
        /// <summary>Crowd channel value written for each subsequent tick.</summary>
        public double Crowd = 50;

        public int CurrentTick => _tick;
        public double Momentum(int slot) => _m[slot];

        MatchEvent Add(MatchEventType type, int actor = -1, int target = -1, double value = 0, string move = "", bool hit = false, string detail = "", int hitFrame = 0)
        {
            var e = new MatchEvent { Index = Result.Events.Count, Tick = _tick, Type = type, Actor = actor, Target = target, Value = value, MoveName = move, Hit = hit, Detail = detail, HitFrame = hitFrame };
            Result.Events.Add(e);
            return e;
        }

        void BeginTick() { _tick++; Add(MatchEventType.Tick); }

        void EndTick(double[] before)
        {
            for (int s = 0; s < 4; s++)
                if (Math.Abs(before[s] - _m[s]) > 1e-9) Add(MatchEventType.MomentumChange, s, value: _m[s]);
            Result.CrowdSeries.Add(Crowd);
            Add(MatchEventType.CrowdIntensity, value: Crowd);
            for (int s = 0; s < 4; s++) Result.MomentumSeries[s].Add(_m[s]);
        }

        void Shift(int slot, double d) => _m[slot] = Math.Max(0, Math.Min(100, _m[slot] + d));

        /// <summary>One tick: attacker tries a move. Hit: attacker +gain, defender -0.8*gain. Miss: counter (or reversal).</summary>
        public MatchLogBuilder Exchange(int atk, int def, MoveDef move, bool hit = true, double gain = 3, bool reversal = false)
        {
            BeginTick(); var before = (double[])_m.Clone();
            Add(MatchEventType.Move, atk, def, move: move.Name, hit: hit, hitFrame: move.HitFrame);
            if (hit)
            {
                Shift(atk, gain); Shift(def, -gain * 0.8);
                Add(MatchEventType.Interaction, atk, def, gain, move.Name, true, hitFrame: move.HitFrame);
            }
            else
            {
                Shift(def, gain); Shift(atk, -gain * 0.5);
                Add(MatchEventType.Interaction, atk, def, gain, move.Name, false, hitFrame: move.HitFrame);
                Add(reversal ? MatchEventType.Reversal : MatchEventType.Counter, def, atk, gain, move.Name);
            }
            EndTick(before);
            return this;
        }

        /// <summary>N ticks alternating attackers with the given swing size (rest holds every <paramref name="restEvery"/> ticks).</summary>
        public MatchLogBuilder Trade(int n, int a, int b, double gain, int restEvery = 0, MoveDef big = null)
        {
            for (int i = 0; i < n; i++)
            {
                bool rest = restEvery > 0 && i % restEvery == 0;
                var mv = rest ? MoveCatalog.Grapple : big ?? MoveCatalog.Punch;
                if (i % 2 == 0) Exchange(a, b, mv, true, gain); else Exchange(b, a, mv, true, gain);
            }
            return this;
        }

        /// <summary>Big move, cover, kickout. finisher = the attacker's finisher was kicked out of (sets up a callback).</summary>
        public MatchLogBuilder NearFall(int atk, int def, bool finisher = false, string finisherName = "Finisher")
        {
            BeginTick(); var before = (double[])_m.Clone();
            var mv = finisher ? MoveCatalog.Finisher : MoveCatalog.Slam;
            Add(MatchEventType.Move, atk, def, move: mv.Name, hit: true, hitFrame: mv.HitFrame, detail: finisher ? finisherName : "");
            Shift(atk, 6); Shift(def, finisher ? -22 : -10);
            Add(MatchEventType.Interaction, atk, def, 6, mv.Name, true, hitFrame: mv.HitFrame);
            if (finisher) Add(MatchEventType.Finisher, atk, def, 22, finisherName);
            Add(MatchEventType.NearFall, atk, def, finisher ? 1 : 0, finisher ? finisherName : mv.Name);
            Shift(def, 6);
            Add(MatchEventType.Kickout, def, atk, finisher ? 1 : 0, detail: "two count");
            EndTick(before);
            return this;
        }

        /// <summary>The finishing sequence: finisher hits, pin (or submission). Sets the result's winner fields.</summary>
        public MatchLogBuilder Finish(int winner, int loser, string finisherName = "Finisher", bool submission = false, bool callback = false)
        {
            BeginTick(); var before = (double[])_m.Clone();
            Add(MatchEventType.Move, winner, loser, move: MoveCatalog.FinisherMoveId, hit: true, hitFrame: MoveCatalog.Finisher.HitFrame, detail: finisherName);
            Shift(loser, -22);
            Add(MatchEventType.Interaction, winner, loser, 22, MoveCatalog.FinisherMoveId, true, hitFrame: MoveCatalog.Finisher.HitFrame);
            Add(MatchEventType.Finisher, winner, loser, 22, finisherName);
            Add(submission ? MatchEventType.Submission : MatchEventType.Pin, winner, loser, move: finisherName, detail: callback ? "callback" : "");
            Add(MatchEventType.MatchEnd, winner, loser, MatchSimulator.TeamOf(winner));
            EndTick(before);
            Result.WinningTeam = MatchSimulator.TeamOf(winner);
            Result.WinnerSlot = winner; Result.LoserSlot = loser;
            Result.FinishType = submission ? FinishType.Submission : FinishType.Pinfall;
            Result.Ticks = _tick; Result.DurationSeconds = _tick * Balance.SecondsPerTick;
            return this;
        }

        /// <summary>Extra events on the CURRENT tick (no new tick).</summary>
        public MatchLogBuilder Phase(Phase p) { Add(MatchEventType.PhaseChange, detail: p.ToString()); return this; }
        public MatchLogBuilder Trait(int slot, Trait t, bool mattered) { Add(MatchEventType.TraitFired, slot, value: mattered ? 1 : 0, detail: t.ToString()); return this; }
        public MatchLogBuilder Signature(int slot, int target) { Add(MatchEventType.Signature, slot, target, move: MoveCatalog.Slam.Name); return this; }
        public MatchLogBuilder Comeback(int slot, int target) { Add(MatchEventType.Comeback, slot, target, 20); return this; }
        public MatchLogBuilder HotTag(int incoming, int outgoing)
        {
            Add(MatchEventType.Tag, outgoing, incoming);
            Add(MatchEventType.HotTag, incoming, outgoing, 18);
            return this;
        }

        /// <summary>Set momentum directly on a fresh tick (a "surge" tick) so the next exchanges start from there.</summary>
        public MatchLogBuilder SetMomentum(int slot, double value)
        {
            BeginTick(); var before = (double[])_m.Clone();
            _m[slot] = value;
            EndTick(before);
            return this;
        }
    }
}
