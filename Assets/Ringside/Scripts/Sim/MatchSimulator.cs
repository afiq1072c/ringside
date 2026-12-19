using System;
using System.Collections.Generic;

namespace Ringside.Sim
{
    /// <summary>
    /// Deterministic, seeded, tick-based match simulator. PURE C#: no UnityEngine anywhere.
    ///
    /// One engine for singles (1v1) and tag (2v2). Each Step() resolves exactly one tick = one
    /// interaction (or a tag). Outcomes emerge from ~150-210 small rolls; no single roll decides
    /// a match. Every tick emits events; presentation subscribes and never touches sim state.
    ///
    /// Wrestler slots: 0,1 = team A; 2,3 = team B. Singles uses slots 0 and 2.
    /// Usage: var sim = new MatchSimulator(config); sim.OnMove += ...; while (!sim.IsOver) sim.Step();
    /// or: MatchResult r = new MatchSimulator(config).RunToEnd();
    /// </summary>
    public sealed class MatchSimulator
    {
        // ------------------------------------------------------------------ events
        public event Action<MatchEvent> OnEvent;            // every event, in order
        public event Action<int> OnTick;
        public event Action<MatchEvent> OnInteraction;
        public event Action<int, double> OnMomentumChange;  // slot, new momentum
        public event Action<MatchEvent> OnNearFall;
        public event Action<MatchEvent> OnFinisher;
        public event Action<MatchEvent> OnKickout;
        public event Action<MatchEvent> OnTag;
        public event Action<MatchEvent> OnHotTag;
        public event Action<MatchEvent> OnPin;              // pinfall or submission win
        public event Action<MatchResult> OnMatchEnd;
        public event Action<double> OnCrowdIntensity;
        public event Action<string, int> OnMove;            // moveName, hitFrame
        // Outside-the-ring action (Fire Pro style). Also visible as MatchEvents through OnEvent.
        public event Action<int, RingLocation> OnLocationChange; // slot, new location (every change, incl. tags)
        public event Action<int> OnRefCount;                // the ref's count, once per outside tick (1..OutsideCountMax)
        public event Action<MatchEvent> OnOutsideSpot;      // RollOut, Dive, FloorBrawl, BarricadeWhip, ApronSpot, ReturnToRing

        // ------------------------------------------------------------------ state
        readonly MatchConfig _cfg;
        readonly Random _rng; // System.Random, seeded. NEVER UnityEngine.Random.
        readonly WrestlerSnapshot[] _w = new WrestlerSnapshot[4];
        readonly double[] _m = new double[4];
        readonly int[] _legal = { 0, 2 };
        readonly int[] _lowTicks = new int[4];
        readonly int[] _lastSignature = { -999, -999, -999, -999 };
        readonly int[] _lastTagTick = { -999, -999 };
        readonly int[] _pepTalksLeft = { Balance.PepTalkUses, Balance.PepTalkUses };
        readonly int[] _callFinishUntil = { -1, -1 };
        readonly Tactics[] _tactics = { Tactics.Balanced, Tactics.Balanced };
        readonly double _cap;
        readonly double _edgeScale;
        readonly int _targetTicks;
        readonly double _chemistry0, _chemistry1;
        readonly HashSet<long> _finisherKickouts = new HashSet<long>();
        readonly Dictionary<long, int> _traitLastFired = new Dictionary<long, int>();
        readonly Queue<double> _volWindow = new Queue<double>();
        readonly List<(int tick, int team, string kind, int arg)> _scheduled = new List<(int, int, string, int)>();
        readonly MatchResult _result = new MatchResult();
        readonly RingLocation[] _loc = new RingLocation[4];

        int _tick;
        int _streakSide = -1, _streakLen, _maxStreak;
        bool _breakerOn; int _breakerFavors = -1, _breakerReleaseCount;
        int _nearFallWindow, _lastNearFallTick = -999, _lastProximityTick = -999;
        double _debt;
        Phase _phase = Phase.Opening;
        int _lastLeader = -1; double _maxDeficitSinceLeadChange;
        bool _over;
        // Outside sequence state: _outsider rolled out, _chaser hit them; the count runs while _outside.
        bool _outside; int _count, _outsider = -1, _chaser = -1, _outsideSeqs, _lastOutsideEnd = -999;

        public bool IsOver => _over;
        public int CurrentTick => _tick;
        public int TargetTicks => _targetTicks;
        public Phase CurrentPhase => _phase;
        public double Momentum(int slot) => _m[slot];
        public int LegalSlot(int team) => _legal[team];
        public WrestlerSnapshot Wrestler(int slot) => _w[slot];
        public int PepTalksLeft(int team) => _pepTalksLeft[team];
        public double CurrentCrowd { get; private set; }
        public MatchConfig Config => _cfg;
        public MatchResult Result => _result;
        /// <summary>Where the wrestler in <paramref name="slot"/> is right now. Waiting tag partners are on the Apron.</summary>
        public RingLocation Location(int slot) => _loc[slot];
        /// <summary>The referee's outside count (0 when both legal wrestlers are in the ring). Never above Balance.OutsideCountMax.</summary>
        public int RefCount => _count;
        /// <summary>True while an outside sequence is running (from the RollOut to the last ReturnToRing).</summary>
        public bool OutsideActive => _outside;

        public MatchSimulator(MatchConfig cfg)
        {
            cfg.Validate();
            _cfg = cfg;
            _rng = new Random(cfg.Seed);
            _w[0] = cfg.TeamA[0]; _w[2] = cfg.TeamB[0];
            if (cfg.IsTag) { _w[1] = cfg.TeamA[1]; _w[3] = cfg.TeamB[1]; _loc[1] = RingLocation.Apron; _loc[3] = RingLocation.Apron; }
            for (int i = 0; i < 4; i++) _m[i] = Balance.MomentumStart;
            _cap = Balance.TierStatCap[cfg.Tier];
            _edgeScale = Balance.TickEdgeScale * Balance.TierTickEdgeMultiplier[cfg.Tier];
            _targetTicks = _rng.Next(Balance.TargetTicksMin, Balance.TargetTicksMax + 1);
            _chemistry0 = TeamChemistry(0); _chemistry1 = TeamChemistry(1);
            _result.Seed = cfg.Seed;
        }

        // ------------------------------------------------------------------ public helpers

        public static int TeamOf(int slot) => slot < 2 ? 0 : 1;
        public static int Other(int team) => 1 - team;

        /// <summary>The hard-rule formula: winProb = base + clamp(statDiff * k, -cap, +cap), k = cap / 50.</summary>
        public static double FormulaWinProb(double statA, double statB, int tier)
        {
            double cap = Balance.TierStatCap[tier];
            return Balance.WinProbBase + CapEdge(statA - statB, cap);
        }

        static double CapEdge(double diff, double cap)
        {
            double k = cap / Balance.StatGapForFullCap;
            double e = diff * k;
            return e > cap ? cap : e < -cap ? -cap : e;
        }

        // ------------------------------------------------------------------ interventions (optional, never required)

        /// <summary>Queue an intervention for the next tick. Recorded in the log, so replays reproduce it.</summary>
        public void PepTalk(int team) => _scheduled.Add((_tick + 1, team, "PepTalk", 0));
        public void CallTheFinish(int team) => _scheduled.Add((_tick + 1, team, "CallFinish", 0));
        public void SetTactics(int team, Tactics t) => _scheduled.Add((_tick + 1, team, "Tactics", (int)t));
        /// <summary>For replays: schedule an intervention at an exact tick.</summary>
        public void ScheduleIntervention(int tick, int team, string kind, int arg) => _scheduled.Add((tick, team, kind, arg));

        public bool CanCallFinish(int team) => _phase == Phase.FinishWindow || _tick >= (int)(_targetTicks * Balance.FinishWindowStartFraction);

        // ------------------------------------------------------------------ main loop

        public MatchResult RunToEnd()
        {
            while (!_over) Step();
            return _result;
        }

        public void Step()
        {
            if (_over) return;
            _tick++;
            Emit(new MatchEvent { Type = MatchEventType.Tick });
            OnTick?.Invoke(_tick);

            ApplyScheduledInterventions();
            var before = (double[])_m.Clone();

            if (_cfg.Tutorial && _tick == Balance.TutorialFinishTick && CanWinTick(0)) TutorialFinish();
            else if (_cfg.Tutorial && _tick == Balance.TutorialNearFallTick) TutorialNearFall();
            else if (_cfg.Tutorial && _tick > Balance.TutorialFinishTick && !_over) TutorialFinish();
            else if (_outside) ResolveOutsideTick();
            else if (_cfg.IsTag && TryTag()) { /* the tag was this tick's interaction */ }
            else ResolveInteraction();

            if (!_over)
            {
                ApplyDecayAndApronRecovery();
                if (_tick >= Balance.MaxMatchTicks) ForceFinish();
            }

            EmitMomentumChanges(before);
            UpdateCrowd(before);
            if (!_over) UpdatePhase();
            for (int s = 0; s < 4; s++) if (_w[s] != null) _result.MomentumSeries[s].Add(_m[s]);
            if (_nearFallWindow > 0) _nearFallWindow--;
        }

        // ------------------------------------------------------------------ interaction

        void ResolveInteraction()
        {
            int a = _legal[0], b = _legal[1];
            // 1) Initiative: Speed-weighted, plus streak-breaker bias.
            double pA = 0.5 + _edgeScale * Balance.InitiativeSpeedWeight * CapEdge(_w[a].Speed - _w[b].Speed, _cap)
                        + BreakerBias(0) + TutorialBias(0);
            bool forced = _streakLen >= Balance.MaxConsecutiveTicks;
            int atkTeam = forced ? Other(_streakSide) : (Roll() < pA ? 0 : 1);
            int atk = _legal[atkTeam], def = _legal[Other(atkTeam)];

            // 2) Finisher attempt?
            if (!forced && TryFinisher(atkTeam, atk, def)) return;

            // 3) Pick a move and resolve it: attacker stat vs defender Toughness, capped, plus breaker bias.
            var move = PickMove(atk, atkTeam);
            double edge = CapEdge(Stat(_w[atk], move.Stat) - _w[def].Toughness, _cap);
            double pHit = 0.62 + _edgeScale * edge * 2.0 + BreakerBias(atkTeam) + TutorialBias(atkTeam);
            if (_tactics[atkTeam] == Tactics.Aggressive && move.IsBig) pHit -= 0.04;
            double hitRoll = forced ? -1 : Roll();
            bool hit = forced || hitRoll < pHit;

            Emit(new MatchEvent { Type = MatchEventType.Move, Actor = atk, Target = def, MoveName = move.Name, HitFrame = move.HitFrame, Hit = hit });
            OnMove?.Invoke(move.Name, move.HitFrame);

            int tickWinnerTeam;
            if (hit)
            {
                tickWinnerTeam = atkTeam;
                double gain = MomentumGain(atk, def, move);
                double loss = move.Kind == MoveKind.Taunt ? 0 : gain * Balance.DefenderLossFraction * (_w[def].Has(Trait.GlassCannon) ? Balance.GlassCannonTakeMultiplier : 1.0);
                if (_w[atk].Has(Trait.GlassCannon) && move.IsBig) loss *= Balance.GlassCannonDealMultiplier;
                Shift(atk, gain); Shift(def, -loss);
                Emit(new MatchEvent { Type = MatchEventType.Interaction, Actor = atk, Target = def, MoveName = move.Name, HitFrame = move.HitFrame, Hit = true, Value = gain });

                ApplyDebt(atk, move, true);

                if (move.IsBig && _m[atk] >= Balance.SignatureMomentum && move == MoveCatalog.Signature(_w[atk].Archetype) && _tick - _lastSignature[atk] >= Balance.SignatureCooldownTicks)
                {
                    _lastSignature[atk] = _tick;
                    Emit(new MatchEvent { Type = MatchEventType.Signature, Actor = atk, Target = def, MoveName = move.Name });
                }

                TryNearFall(atk, def, move);
                // The hit roll, rescaled, is a fresh uniform given "hit": the roll-out decision reuses it, so
                // matches without an outside sequence keep exactly the RNG stream (and replays) they had before.
                if (!forced) TryRollOut(atk, def, move, hitRoll / Math.Min(1.0, pHit));
            }
            else
            {
                tickWinnerTeam = Other(atkTeam);
                double gain = Clamp(Math.Round(move.Value * Balance.CounterGainFraction), Balance.MomentumShiftMin, Balance.MomentumShiftMax);
                Shift(def, gain); Shift(atk, -gain * 0.5);
                var type = move.IsBig && Roll() < Balance.ReversalChanceOnBigMiss ? MatchEventType.Reversal : MatchEventType.Counter;
                Emit(new MatchEvent { Type = MatchEventType.Interaction, Actor = atk, Target = def, MoveName = move.Name, HitFrame = move.HitFrame, Hit = false, Value = gain });
                Emit(new MatchEvent { Type = type, Actor = def, Target = atk, MoveName = move.Name, Value = gain });
                ApplyDebt(atk, move, false);
            }
            RecordTickWinner(tickWinnerTeam);
        }

        /// <summary>
        /// Selling debt: big hits add MoveDef.Debt, rest holds relieve it, quiet ticks bleed it off.
        /// Mirrored exactly by MatchQualityScorer.RecomputeSellingDebt (which reads the event log).
        /// </summary>
        void ApplyDebt(int atk, MoveDef move, bool hit)
        {
            if (hit && move.Kind == MoveKind.RestHold) _debt = Math.Max(0, _debt - Balance.RestHoldDebtRelief);
            else if (hit && move.Debt > 0) _debt += move.Debt * (_w[atk].Has(Trait.Veteran) ? Balance.VeteranDebtMultiplier : 1.0);
            else _debt = Math.Max(0, _debt - Balance.DebtDecayPerQuietTick);
        }

        public double SellingDebt => _debt;

        // ------------------------------------------------------------------ tutorial

        double TutorialBias(int team)
        {
            if (!_cfg.Tutorial) return 0;
            if (_tick < Balance.TutorialComebackStartTick) return team == 1 ? Balance.TutorialEarlyBiasB : -Balance.TutorialEarlyBiasB;
            return team == 0 ? Balance.TutorialLateBiasA : -Balance.TutorialLateBiasA;
        }

        /// <summary>True if <paramref name="team"/> may win this tick without breaking the MaxConsecutiveTicks guarantee.</summary>
        bool CanWinTick(int team) => !(_streakSide == team && _streakLen >= Balance.MaxConsecutiveTicks);

        /// <summary>Forced near-fall (tick 80): team A's big move gets a two count, if the streak guarantee allows.</summary>
        void TutorialNearFall()
        {
            int atkTeam = CanWinTick(0) ? 0 : 1;
            int atk = _legal[atkTeam], def = _legal[Other(atkTeam)];
            var move = MoveCatalog.Signature(_w[atk].Archetype);
            Emit(new MatchEvent { Type = MatchEventType.Move, Actor = atk, Target = def, MoveName = move.Name, HitFrame = move.HitFrame, Hit = true, Detail = "tutorial" });
            OnMove?.Invoke(move.Name, move.HitFrame);
            double gain = move.Value;
            Shift(atk, gain); Shift(def, -gain * Balance.DefenderLossFraction);
            if (_m[atk] < Balance.NearFallMomentumThreshold) Shift(atk, Balance.NearFallMomentumThreshold - _m[atk]);
            Emit(new MatchEvent { Type = MatchEventType.Interaction, Actor = atk, Target = def, MoveName = move.Name, HitFrame = move.HitFrame, Hit = true, Value = gain });
            ApplyDebt(atk, move, true);
            _lastNearFallTick = _tick; _lastProximityTick = _tick; _nearFallWindow = Balance.NearFallWindowTicks;
            Shift(def, -Balance.NearFallDefenderDrop);
            Emit(new MatchEvent { Type = MatchEventType.NearFall, Actor = atk, Target = def, MoveName = move.Name, Value = 0, Detail = "tutorial" });
            Shift(def, Balance.KickoutMomentumGain);
            Emit(new MatchEvent { Type = MatchEventType.Kickout, Actor = def, Target = atk, Value = 0, Detail = "two count" });
            RecordTickWinner(atkTeam);
        }

        /// <summary>Forced finish (tick 140, or the first tick after it the streak guarantee allows): team A wins.</summary>
        void TutorialFinish()
        {
            if (!CanWinTick(0)) { ResolveInteraction(); return; }
            int atk = _legal[0];
            if (_m[atk] < Balance.TutorialFinishMomentum) Shift(atk, Balance.TutorialFinishMomentum - _m[atk]);
            ExecuteFinisher(0, atk, _legal[1], forced: true, scripted: true);
        }

        double MomentumGain(int atk, int def, MoveDef move)
        {
            double g = move.Value + (Roll() < 0.5 ? 0 : 1) - (Roll() < 0.3 ? 1 : 0);
            if (_m[atk] < _m[def]) g += (_m[def] - _m[atk]) * Balance.RubberBandPerPointBehind; // rubber band
            if (move.Kind == MoveKind.Taunt && _w[atk].Has(Trait.Showman)) { g *= Balance.ShowmanTauntMultiplier; FireTrait(atk, Trait.Showman); }
            if (_w[atk].Has(Trait.ComebackKid) && _m[atk] < Balance.ComebackKidThreshold) { g *= Balance.ComebackKidGainMultiplier; FireTrait(atk, Trait.ComebackKid); }
            if (_w[atk].Has(Trait.OldLion) && _m[atk] < Balance.OldLionThreshold) { g *= Balance.OldLionGainMultiplier; FireTrait(atk, Trait.OldLion); }
            if (_w[atk].Has(Trait.CrowdFavorite) && CurrentCrowd >= Balance.CrowdFavoriteCrowdThreshold) { g += Balance.CrowdFavoriteGainBonus; FireTrait(atk, Trait.CrowdFavorite); }
            return Clamp(Math.Round(g), Balance.MomentumShiftMin, Balance.MomentumShiftMax);
        }

        int _picks;

        MoveDef PickMove(int atk, int team)
        {
            _picks++;
            var weights = MoveCatalog.Weights(_w[atk].Archetype);
            var w = new double[weights.Length];
            for (int i = 0; i < w.Length; i++)
            {
                var mv = MoveCatalog.Regular[i];
                double x = weights[i];
                if (_phase == Phase.Opening && mv.IsBig) x *= 0.35;        // build slowly
                if (_phase == Phase.Opening && mv.Kind == MoveKind.RestHold) x *= Balance.OpeningGrappleWeight;   // feel each other out
                if (_phase == Phase.Opening && mv.Kind == MoveKind.Strike) x *= Balance.OpeningStrikeWeight;      // not a slugfest from the bell
                if (_phase == Phase.FinishWindow && mv.IsBig) x *= 1.6;     // escalate late
                if (_debt > Balance.DebtRestHoldTrigger && mv.Kind == MoveKind.RestHold) x *= Balance.DebtRestHoldWeightMultiplier; // sell the damage
                if (_tactics[team] == Tactics.Aggressive && mv.IsBig) x *= 1.5;
                if (_tactics[team] == Tactics.Defensive && mv.Kind == MoveKind.RestHold) x *= 1.8;
                w[i] = x;
            }
            double total = 0; foreach (var x in w) total += x;
            double r = Roll() * total;
            // Real matches open with a collar-and-elbow tie-up, not punches.
            if (_picks <= Balance.OpeningLockupExchanges) return MoveCatalog.Grapple;
            for (int i = 0; i < w.Length; i++) { r -= w[i]; if (r <= 0) return MoveCatalog.Regular[i]; }
            return MoveCatalog.Regular[w.Length - 1];
        }

        // ------------------------------------------------------------------ near-falls and finishers

        void TryNearFall(int atk, int def, MoveDef move)
        {
            if (!move.IsBig || _phase == Phase.Opening) return;
            if (_m[atk] < Balance.NearFallMomentumThreshold) return;
            if (_tick - _lastNearFallTick < Balance.NearFallCooldownTicks) return;
            double chance = Balance.NearFallChance * (_tick >= FinishWindowStart ? 1.5 : 1.0);
            if (Roll() >= chance) return;

            _lastNearFallTick = _tick; _lastProximityTick = _tick; _nearFallWindow = Balance.NearFallWindowTicks;
            Shift(def, -Balance.NearFallDefenderDrop);
            Emit(new MatchEvent { Type = MatchEventType.NearFall, Actor = atk, Target = def, MoveName = move.Name, Value = 0 });
            if (_w[atk].Has(Trait.GlassCannon)) FireTrait(atk, Trait.GlassCannon);
            Shift(def, Balance.KickoutMomentumGain);
            Emit(new MatchEvent { Type = MatchEventType.Kickout, Actor = def, Target = atk, Value = 0, Detail = "two count" });
        }

        int FinishWindowStart => (int)(_targetTicks * Balance.FinishWindowStartFraction);

        /// <summary>Momentum needed to attempt a finisher. Drops past the target length (fatigue: someone has to go home).</summary>
        double FinisherThreshold => _tick <= _targetTicks ? Balance.FinisherMomentumThreshold
            : Math.Max(Balance.FinisherThresholdFloor, Balance.FinisherMomentumThreshold - (_tick - _targetTicks) * Balance.FinisherThresholdFatiguePerTick);

        bool TryFinisher(int atkTeam, int atk, int def)
        {
            if (_m[atk] <= FinisherThreshold || _phase == Phase.Opening) return false;
            double chance = _tick >= FinishWindowStart ? Balance.FinisherChanceFinishWindow : Balance.FinisherChanceEarly;
            if (_tick > _targetTicks) chance += (_tick - _targetTicks) * Balance.FinisherChanceFatiguePerTick;
            if (_tick <= _callFinishUntil[atkTeam]) chance += Balance.CallFinishChanceBonus;
            if (_w[def].Has(Trait.RingGeneral)) { chance *= 1 - Balance.RingGeneralFinisherChanceReduction; FireTrait(def, Trait.RingGeneral); }
            if (Roll() >= chance) return false;
            ExecuteFinisher(atkTeam, atk, def, forced: false);
            return true;
        }

        void ExecuteFinisher(int atkTeam, int atk, int def, bool forced, bool scripted = false)
        {
            if (_outside) ReturnAll(); // pins and submissions only ever happen in the ring
            var w = _w[atk];
            Emit(new MatchEvent { Type = MatchEventType.Move, Actor = atk, Target = def, MoveName = MoveCatalog.FinisherMoveId, HitFrame = MoveCatalog.Finisher.HitFrame, Hit = true, Detail = w.FinisherName });

            if (!forced)
            {
                double edge = CapEdge(_w[def].StatAverage - w.StatAverage, _cap);
                double pCounter = Balance.FinisherCounterBase + _edgeScale * edge * 2.0 + BreakerBias(Other(atkTeam));
                if (Roll() < pCounter)
                {
                    // Spoiled finisher: the Move event above becomes a whiff.
                    _result.Events[_result.Events.Count - 1].Hit = false;
                    OnMove?.Invoke(MoveCatalog.FinisherMoveId, MoveCatalog.Finisher.HitFrame);
                    Shift(def, Balance.FinisherCounterSwing); Shift(atk, -Balance.FinisherCounterSwing);
                    Emit(new MatchEvent { Type = MatchEventType.Interaction, Actor = atk, Target = def, MoveName = MoveCatalog.FinisherMoveId, HitFrame = MoveCatalog.Finisher.HitFrame, Hit = false });
                    Emit(new MatchEvent { Type = MatchEventType.Reversal, Actor = def, Target = atk, MoveName = w.FinisherName, Detail = "finisher countered" });
                    RecordTickWinner(Other(atkTeam));
                    return;
                }
            }
            OnMove?.Invoke(MoveCatalog.FinisherMoveId, MoveCatalog.Finisher.HitFrame);

            double pinBonus = 0;
            if (_cfg.IsTag && _cfg.FinishChoice[atkTeam] == TagFinishChoice.DoubleTeam)
            {
                double chem = atkTeam == 0 ? _chemistry0 : _chemistry1;
                if (Roll() < Balance.DoubleTeamBaseChance + chem * Balance.DoubleTeamChancePerChemistry)
                {
                    pinBonus = Balance.DoubleTeamPinBonus;
                    Emit(new MatchEvent { Type = MatchEventType.DoubleTeam, Actor = atk, Target = def, MoveName = "Double-Team " + w.FinisherName });
                }
            }

            double drop = Balance.FinisherDefenderDrop * (_w[def].Has(Trait.GlassCannon) ? Balance.GlassCannonTakeMultiplier : 1.0);
            Shift(def, -drop);
            ApplyDebt(atk, MoveCatalog.Finisher, true);
            _lastProximityTick = _tick;
            Emit(new MatchEvent { Type = MatchEventType.Interaction, Actor = atk, Target = def, MoveName = MoveCatalog.FinisherMoveId, HitFrame = MoveCatalog.Finisher.HitFrame, Hit = true, Value = drop });
            Emit(new MatchEvent { Type = MatchEventType.Finisher, Actor = atk, Target = def, MoveName = w.FinisherName, Value = drop });
            if (w.Has(Trait.GlassCannon)) FireTrait(atk, Trait.GlassCannon);

            double threshold = Balance.PinThreshold + pinBonus;
            if (_tick > FinishWindowStart) threshold += (_tick - FinishWindowStart) * Balance.PinThresholdFatiguePerTick;
            double ironWillThreshold = threshold;
            if (_w[def].Has(Trait.IronWill)) ironWillThreshold -= Balance.IronWillPinThresholdReduction;
            bool tooEarly = Balance.NoPinsBeforeMinTicks && _tick < Balance.MinMatchTicks;
            bool pins = forced || (!tooEarly && _m[def] < ironWillThreshold);

            if (pins)
            {
                EndMatch(atkTeam, atk, def, w.FinisherType, forced && !scripted);
                _result.TutorialScripted = scripted;
                RecordTickWinner(atkTeam);
                return;
            }

            // Kickout: near-fall drama.
            if (!tooEarly && _w[def].Has(Trait.IronWill) && _m[def] < threshold) FireTrait(def, Trait.IronWill, mattered: true);
            _finisherKickouts.Add(PairKey(atk, def));
            _lastNearFallTick = _tick; _nearFallWindow = Balance.NearFallWindowTicks;
            Emit(new MatchEvent { Type = MatchEventType.NearFall, Actor = atk, Target = def, MoveName = w.FinisherName, Value = 1 });
            Shift(def, Balance.KickoutMomentumGain); Shift(atk, -Balance.KickoutAttackerDrop);
            Emit(new MatchEvent { Type = MatchEventType.Kickout, Actor = def, Target = atk, Value = 1, Detail = w.FinisherType == FinishType.Submission ? "reaches the ropes" : "kicks out of the finisher" });
            RecordTickWinner(Other(atkTeam));
        }

        void ForceFinish()
        {
            // 7:00 ceiling: no draws. Whoever has more momentum hits the finisher.
            int a = _legal[0], b = _legal[1];
            int team = _m[a] > _m[b] ? 0 : _m[b] > _m[a] ? 1 : (Roll() < 0.5 ? 0 : 1);
            if (_outside) ReturnAll();
            ExecuteFinisher(team, _legal[team], _legal[Other(team)], forced: true);
        }

        void EndMatch(int team, int winner, int loser, FinishType ft, bool forced)
        {
            _over = true;
            _result.WinningTeam = team; _result.WinnerSlot = winner; _result.LoserSlot = loser;
            _result.FinishType = ft; _result.Ticks = _tick; _result.DurationSeconds = _tick * Balance.SecondsPerTick;
            _result.ForcedFinish = forced;
            _result.FinalSellingDebt = _debt;
            var pin = new MatchEvent { Type = ft == FinishType.Submission ? MatchEventType.Submission : MatchEventType.Pin, Actor = winner, Target = loser, MoveName = _w[winner].FinisherName,
                                       Detail = _finisherKickouts.Contains(PairKey(winner, loser)) ? "callback" : "" };
            Emit(pin);
            OnPin?.Invoke(pin);
        }

        // ------------------------------------------------------------------ tags

        bool TryTag()
        {
            int first = Roll() < 0.5 ? 0 : 1;
            for (int k = 0; k < 2; k++)
            {
                int team = k == 0 ? first : Other(first);
                int legal = _legal[team];
                if (_tick - _lastTagTick[team] < Balance.MinTicksBetweenTags || _phase == Phase.Opening && _tick < 6) continue;
                double seek = _cfg.Strategy[team] == TagStrategy.SaveHotTag ? Balance.SaveHotTagSeekMomentum : Balance.TagSeekMomentum;
                if (_m[legal] >= seek) continue;
                double chem = team == 0 ? _chemistry0 : _chemistry1;
                double chance = Balance.TagChanceBase + chem * Balance.TagChancePerChemistry
                              + (_cfg.Strategy[team] == TagStrategy.StartStrong ? Balance.StartStrongTagChanceBonus : 0);
                if (Roll() >= chance) continue;

                int partner = team == 0 ? 1 - legal : 5 - legal; // 0<->1, 2<->3
                bool hot = _lowTicks[legal] >= Balance.HotTagMinLowTicks;
                _legal[team] = partner; _lastTagTick[team] = _tick; _lowTicks[legal] = 0;
                Emit(new MatchEvent { Type = MatchEventType.Tag, Actor = legal, Target = partner });
                OnMove?.Invoke("Tag", 0);
                SetLocation(legal, RingLocation.Apron, "tag");
                SetLocation(partner, RingLocation.InRing, "tag");
                if (hot)
                {
                    Shift(partner, Balance.HotTagSurge);
                    _lastProximityTick = _tick;
                    Emit(new MatchEvent { Type = MatchEventType.HotTag, Actor = partner, Target = legal, Value = Balance.HotTagSurge });
                    if (_w[partner].Has(Trait.Mentor) || _w[legal].Has(Trait.Mentor)) FireTrait(_w[partner].Has(Trait.Mentor) ? partner : legal, Trait.Mentor);
                }
                RecordTickWinner(team);
                return true;
            }
            return false;
        }

        double TeamChemistry(int team)
        {
            if (!_cfg.IsTag) return 0;
            var a = team == 0 ? _cfg.TeamA : _cfg.TeamB;
            double c = (a[0].Chemistry + a[1].Chemistry) / 2.0;
            if (a[0].Has(Trait.Mentor) || a[1].Has(Trait.Mentor)) c += Balance.MentorChemistryBonus;
            return Math.Min(100, c);
        }

        // ------------------------------------------------------------------ outside the ring (Fire Pro style)
        //
        // A sequence starts when a clean big hit sends the defender rolling out (TryRollOut). Each following
        // tick: the ref's count goes up (RefCount), then exactly one outside exchange resolves with a tick
        // winner (a Dive from the ring, FloorBrawl strikes, a BarricadeWhip, or an ApronSpot on the way back
        // in), using the same capped stat edge and streak breaker as in-ring moves. Both wrestlers slide
        // back in together, weighted to counts 7-9 and forced at Balance.OutsideCountMax: the count is drama
        // only (SPEC rule 14 cut count-outs). No finishers, near-falls, pins or tags happen while outside.

        /// <param name="u">A uniform [0,1) draw for the decision (the rescaled hit roll; no extra RNG draw).</param>
        void TryRollOut(int atk, int def, MoveDef move, double u)
        {
            if (!move.IsBig || _cfg.Tutorial || _outside || _over) return;
            if (_phase == Phase.Opening || _nearFallWindow > 0 || _lastNearFallTick == _tick) return;
            if (_tick >= FinishWindowStart || _tick > Balance.MaxMatchTicks - Balance.OutsideNoStartBeforeCeilingTicks) return;
            if (_outsideSeqs >= Balance.OutsideMaxSequencesPerMatch || _tick - _lastOutsideEnd < Balance.OutsideCooldownTicks) return;

            double p = Balance.OutsideRollOutChance * Balance.OutsideTierMultiplier[_cfg.Tier];
            if (_m[def] < Balance.OutsideLowMomentum) p *= Balance.OutsideLowMomentumMultiplier;
            if (_w[def].Stamina < Balance.OutsideLowStamina) p *= Balance.OutsideLowStaminaMultiplier;
            var style = _w[atk].Archetype;
            if (style == Archetype.Powerhouse || style == Archetype.Showman) p *= Balance.OutsideBrawlerMultiplier;
            else if (style == Archetype.Technician) p *= Balance.OutsideTechnicianMultiplier;
            if (_cfg.Stakes == Stakes.Grudge) p *= Balance.OutsideGrudgeMultiplier;
            if (_cfg.RivalryMeter >= Balance.OutsideHotRivalryMeter) p *= Balance.OutsideHotRivalryMultiplier;
            if (u >= p) return;

            _outside = true; _count = 0; _outsider = def; _chaser = atk;
            _result.OutsideSequences = ++_outsideSeqs;
            Shift(def, Balance.OutsideRollOutRecovery);
            _loc[def] = RingLocation.Floor;
            OutsideEvent(new MatchEvent { Type = MatchEventType.RollOut, Actor = def, Target = atk, Value = _m[def] });
            LocationChanged(def, "rollout");
        }

        void ResolveOutsideTick()
        {
            _count = Math.Min(_count + 1, Balance.OutsideCountMax);
            if (_count > _result.MaxRefCount) _result.MaxRefCount = _count;
            Emit(new MatchEvent { Type = MatchEventType.RefCount, Value = _count });
            OnRefCount?.Invoke(_count);

            var table = Balance.OutsideReturnChanceByCount;
            bool returning = _count >= Balance.OutsideCountMax || Roll() < table[Math.Min(_count, table.Length - 1)];
            int o = _outsider, c = _chaser;
            bool forced = _streakLen >= Balance.MaxConsecutiveTicks;

            if (_loc[c] == RingLocation.InRing)
            {
                // The opponent is still in the ring: fly (high-flyers with momentum) or follow them out.
                bool canDive = (_w[c].Archetype == Archetype.HighFlyer || _w[c].Speed >= Balance.OutsideDiveMinSpeed)
                               && _m[c] >= Balance.OutsideDiveMinMomentum && !forced; // a forced tick is the other side's
                double diveChance = _w[c].Archetype == Archetype.HighFlyer ? Balance.OutsideDiveChanceHighFlyer : Balance.OutsideDiveChanceOther;
                if (canDive && Roll() < diveChance)
                {
                    ResolveSpot(TeamOf(c), c, o, OutsideCatalog.Plancha, MatchEventType.Dive, Balance.OutsideDiveHitBase, forced: false);
                    if (returning) ReturnAll();
                    return;
                }
                _loc[c] = RingLocation.Floor;
                LocationChanged(c, "follow");
            }

            if (returning && Roll() < Balance.OutsideApronChanceByTier[_cfg.Tier])
            {
                for (int t = 0; t < 2; t++) { _loc[_legal[t]] = RingLocation.Apron; LocationChanged(_legal[t], "apron"); }
                int team = OutsideInitiative(forced);
                ResolveSpot(team, _legal[team], _legal[Other(team)], OutsideCatalog.ApronSuplex, MatchEventType.ApronSpot, Balance.OutsideApronHitBase, forced);
            }
            else
            {
                int team = OutsideInitiative(forced);
                int atk = _legal[team];
                var move = OutsideCatalog.FloorStrike; var type = MatchEventType.FloorBrawl; double hitBase = Balance.OutsideBrawlHitBase;
                if (_count >= 2)
                {
                    double pb = Balance.OutsideBarricadeChance * (_w[atk].Archetype == Archetype.Powerhouse ? Balance.OutsideBarricadePowerhouseMultiplier : 1.0);
                    if (Roll() < pb) { move = OutsideCatalog.BarricadeWhip; type = MatchEventType.BarricadeWhip; hitBase = Balance.OutsideBarricadeHitBase; }
                }
                ResolveSpot(team, atk, _legal[Other(team)], move, type, hitBase, forced);
            }
            if (returning) ReturnAll();
        }

        /// <summary>Who takes the initiative outside: the same Speed-weighted roll as in the ring (forced = streak guarantee).</summary>
        int OutsideInitiative(bool forced)
        {
            if (forced) return Other(_streakSide);
            int a = _legal[0], b = _legal[1];
            double pA = 0.5 + _edgeScale * Balance.InitiativeSpeedWeight * CapEdge(_w[a].Speed - _w[b].Speed, _cap) + BreakerBias(0);
            return Roll() < pA ? 0 : 1;
        }

        /// <summary>One outside exchange: Move event, (dive: diver lands on the floor), spot event, tick winner.</summary>
        void ResolveSpot(int atkTeam, int atk, int def, MoveDef move, MatchEventType type, double hitBase, bool forced)
        {
            double edge = CapEdge(Stat(_w[atk], move.Stat) - _w[def].Toughness, _cap);
            double pHit = hitBase + _edgeScale * edge * 2.0 + BreakerBias(atkTeam);
            bool hit = forced || Roll() < pHit;
            Emit(new MatchEvent { Type = MatchEventType.Move, Actor = atk, Target = def, MoveName = move.Name, HitFrame = move.HitFrame, Hit = hit });
            OnMove?.Invoke(move.Name, move.HitFrame);

            double value;
            if (hit)
            {
                value = MomentumGain(atk, def, move);
                double loss = value * Balance.DefenderLossFraction * (_w[def].Has(Trait.GlassCannon) ? Balance.GlassCannonTakeMultiplier : 1.0);
                Shift(atk, value); Shift(def, -loss);
            }
            else
            {
                value = Clamp(Math.Round(move.Value * Balance.CounterGainFraction), Balance.MomentumShiftMin, Balance.MomentumShiftMax);
                Shift(def, value); Shift(atk, -value * 0.5);
                if (type == MatchEventType.Dive) Shift(atk, -Balance.OutsideDiveMissSelfDamage);
            }
            if (type == MatchEventType.Dive) { _loc[atk] = RingLocation.Floor; LocationChanged(atk, "dive"); }
            OutsideEvent(new MatchEvent { Type = type, Actor = atk, Target = def, MoveName = move.Name, HitFrame = move.HitFrame, Hit = hit, Value = value });
            if (Balance.OutsideBigSpotsPopCrowd && type != MatchEventType.FloorBrawl && (hit || type == MatchEventType.Dive)) _lastProximityTick = _tick;
            RecordTickWinner(hit ? atkTeam : Other(atkTeam));
        }

        /// <summary>Both legal wrestlers slide back in (the one with more momentum first). Ends the sequence; the count resets.</summary>
        void ReturnAll()
        {
            int a = _legal[0], b = _legal[1];
            int first = _m[a] >= _m[b] ? a : b, second = first == a ? b : a;
            foreach (int s in new[] { first, second })
            {
                if (_loc[s] == RingLocation.InRing) continue;
                _loc[s] = RingLocation.InRing;
                OutsideEvent(new MatchEvent { Type = MatchEventType.ReturnToRing, Actor = s, Target = s == first ? second : first, Value = _count,
                                              Detail = _count >= Balance.CommentaryBeatCountFrom ? "beat the count" : "" });
                LocationChanged(s, "return");
            }
            _outside = false; _count = 0; _outsider = -1; _chaser = -1; _lastOutsideEnd = _tick;
        }

        void OutsideEvent(MatchEvent e)
        {
            Emit(e);
            OnOutsideSpot?.Invoke(e);
        }

        /// <summary>Set the location first, then call this: emits LocationChange (Value = new location) and OnLocationChange.</summary>
        void LocationChanged(int slot, string why)
        {
            Emit(new MatchEvent { Type = MatchEventType.LocationChange, Actor = slot, Value = (int)_loc[slot], Detail = why });
            OnLocationChange?.Invoke(slot, _loc[slot]);
        }

        void SetLocation(int slot, RingLocation loc, string why)
        {
            if (_loc[slot] == loc) return;
            _loc[slot] = loc;
            LocationChanged(slot, why);
        }

        // ------------------------------------------------------------------ streak breaker (hard rule)

        void RecordTickWinner(int team)
        {
            if (team == _streakSide) _streakLen++;
            else { _streakSide = team; _streakLen = 1; }
            if (_streakLen > _maxStreak) _maxStreak = _streakLen;
            _result.MaxConsecutiveTicksBySide = _maxStreak;

            if (_breakerOn)
            {
                if (team == _breakerFavors && ++_breakerReleaseCount >= Balance.StreakBreakerReleaseAfter)
                {
                    _breakerOn = false; _breakerFavors = -1; _breakerReleaseCount = 0;
                    Emit(new MatchEvent { Type = MatchEventType.StreakBreaker, Actor = -1, Detail = "reset" });
                }
            }
            else if (_streakLen >= Balance.StreakBreakerEngageAt)
            {
                _breakerOn = true; _breakerFavors = Other(team); _breakerReleaseCount = 0;
                Emit(new MatchEvent { Type = MatchEventType.StreakBreaker, Actor = -1, Value = _breakerFavors, Detail = "engaged" });
            }
        }

        /// <summary>Bias added to a roll that favors <paramref name="team"/>. Positive if the breaker favors it.</summary>
        double BreakerBias(int team)
        {
            if (!_breakerOn) return 0;
            int over = Math.Max(0, _streakLen - Balance.StreakBreakerEngageAt);
            double bias = Balance.StreakBreakerBias + (_streakSide != _breakerFavors ? over * Balance.StreakBreakerEscalation : 0);
            return team == _breakerFavors ? bias : -bias;
        }

        public bool StreakBreakerEngaged => _breakerOn;

        // ------------------------------------------------------------------ momentum, crowd, phase

        void ApplyDecayAndApronRecovery()
        {
            bool paused = _nearFallWindow > 0;
            for (int s = 0; s < 4; s++)
            {
                if (_w[s] == null) continue;
                bool legal = s == _legal[TeamOf(s)];
                if (!legal)
                {
                    _m[s] += Math.Sign(Balance.ApronRecoveryTarget - _m[s]) * Math.Min(Balance.ApronRecoveryPerTick, Math.Abs(Balance.ApronRecoveryTarget - _m[s]));
                    continue;
                }
                if (!paused)
                {
                    double d = Balance.MomentumStart - _m[s];
                    _m[s] += Math.Sign(d) * Math.Min(Balance.MomentumDecayPerTick, Math.Abs(d));
                }
                if (_m[s] < Balance.HotTagLowMomentum) _lowTicks[s]++; // ticks spent in trouble this stint (reset on tag)
            }
        }

        void EmitMomentumChanges(double[] before)
        {
            for (int s = 0; s < 4; s++)
            {
                if (_w[s] == null || Math.Abs(before[s] - _m[s]) < 1e-9) continue;
                Emit(new MatchEvent { Type = MatchEventType.MomentumChange, Actor = s, Value = _m[s] });
                OnMomentumChange?.Invoke(s, _m[s]);
            }
            // Comeback: a side that trailed by 20+ retakes the lead.
            int a = _legal[0], b = _legal[1];
            int leader = _m[a] > _m[b] ? 0 : _m[b] > _m[a] ? 1 : _lastLeader;
            if (_lastLeader >= 0) _maxDeficitSinceLeadChange = Math.Max(_maxDeficitSinceLeadChange, Math.Abs(_m[a] - _m[b]));
            if (leader != _lastLeader && _lastLeader >= 0)
            {
                if (_maxDeficitSinceLeadChange >= 20 && !_over)
                    Emit(new MatchEvent { Type = MatchEventType.Comeback, Actor = _legal[leader], Target = _legal[Other(leader)], Value = _maxDeficitSinceLeadChange });
                _maxDeficitSinceLeadChange = 0;
            }
            _lastLeader = leader;
        }

        void UpdateCrowd(double[] before)
        {
            double change = 0; int n = 0;
            for (int s = 0; s < 4; s++) if (_w[s] != null && s == _legal[TeamOf(s)]) { change += Math.Abs(before[s] - _m[s]); n++; }
            _volWindow.Enqueue(change / Math.Max(1, n));
            while (_volWindow.Count > Balance.CrowdVolatilityWindow) _volWindow.Dequeue();
            double avg = 0; foreach (var v in _volWindow) avg += v; avg /= _volWindow.Count;
            double volatility = avg / Balance.CrowdVolatilityFull;
            double proximity = _nearFallWindow > 0 ? 1.0 : Math.Max(0, 1.0 - (_tick - _lastProximityTick) / (double)Balance.CrowdNearFallFadeTicks);
            CurrentCrowd = CrowdIntensityModel.Compute(_cfg.Tier, volatility, proximity, _cfg.RivalryMeter / 100.0);
            _result.CrowdSeries.Add(CurrentCrowd);
            Emit(new MatchEvent { Type = MatchEventType.CrowdIntensity, Value = CurrentCrowd });
            OnCrowdIntensity?.Invoke(CurrentCrowd);
        }

        void UpdatePhase()
        {
            Phase p;
            int a = _legal[0], b = _legal[1];
            if (_tick < _targetTicks * Balance.OpeningEndFraction) p = Phase.Opening;
            else if (_nearFallWindow > 0) p = Phase.NearFallWindow;
            else if (_tick >= FinishWindowStart) p = Phase.FinishWindow;
            else
            {
                int trailing = _m[a] < _m[b] ? a : b;
                var ser = _result.MomentumSeries[trailing];
                bool rising = ser.Count >= 5 && _m[trailing] - ser[ser.Count - 5] >= 6;
                p = Math.Abs(_m[a] - _m[b]) >= Balance.ControlLeadThreshold && rising ? Phase.Comeback : Phase.Control;
            }
            if (p != _phase)
            {
                _phase = p;
                Emit(new MatchEvent { Type = MatchEventType.PhaseChange, Detail = p.ToString() });
            }
        }

        // ------------------------------------------------------------------ interventions

        void ApplyScheduledInterventions()
        {
            for (int i = 0; i < _scheduled.Count; i++)
            {
                var (tick, team, kind, arg) = _scheduled[i];
                if (tick != _tick) continue;
                bool applied = false;
                if (kind == "PepTalk" && _pepTalksLeft[team] > 0) { _pepTalksLeft[team]--; Shift(_legal[team], Balance.PepTalkMomentum); applied = true; }
                else if (kind == "CallFinish" && CanCallFinish(team)) { _callFinishUntil[team] = _tick + Balance.CallFinishDurationTicks; applied = true; }
                else if (kind == "Tactics") { _tactics[team] = (Tactics)arg; applied = true; }
                if (applied) Emit(new MatchEvent { Type = MatchEventType.Intervention, Actor = _legal[team], Value = arg, Detail = kind });
            }
        }

        // ------------------------------------------------------------------ utilities

        void FireTrait(int slot, Trait t, bool mattered = false)
        {
            long key = slot * 100L + (int)t;
            if (!mattered && _traitLastFired.TryGetValue(key, out var last) && _tick - last < 20) return;
            _traitLastFired[key] = _tick;
            Emit(new MatchEvent { Type = MatchEventType.TraitFired, Actor = slot, Detail = t.ToString(), Value = mattered ? 1 : 0 });
        }

        static long PairKey(int a, int b) => a * 10L + b;

        void Shift(int slot, double delta) => _m[slot] = Clamp(_m[slot] + delta, Balance.MomentumMin, Balance.MomentumMax);

        double Roll() => _rng.NextDouble();

        static double Clamp(double v, double lo, double hi) => v < lo ? lo : v > hi ? hi : v;

        static int Stat(WrestlerSnapshot w, MoveStat s)
        {
            switch (s)
            {
                case MoveStat.Power: return w.Power;
                case MoveStat.Speed: return w.Speed;
                case MoveStat.Toughness: return w.Toughness;
                case MoveStat.Charisma: return w.Charisma;
                default: return w.Stamina;
            }
        }

        void Emit(MatchEvent e)
        {
            e.Tick = _tick;
            e.Index = _result.Events.Count;
            e.ActorLocation = e.Actor >= 0 && e.Actor < 4 ? _loc[e.Actor] : RingLocation.InRing;
            e.TargetLocation = e.Target >= 0 && e.Target < 4 ? _loc[e.Target] : RingLocation.InRing;
            e.RefCount = _count;
            _result.Events.Add(e);
            OnEvent?.Invoke(e);
            switch (e.Type)
            {
                case MatchEventType.Interaction: OnInteraction?.Invoke(e); break;
                case MatchEventType.NearFall: OnNearFall?.Invoke(e); break;
                case MatchEventType.Finisher: OnFinisher?.Invoke(e); break;
                case MatchEventType.Kickout: OnKickout?.Invoke(e); break;
                case MatchEventType.Tag: OnTag?.Invoke(e); break;
                case MatchEventType.HotTag: OnHotTag?.Invoke(e); break;
                case MatchEventType.Pin:
                case MatchEventType.Submission:
                    Emit(new MatchEvent { Type = MatchEventType.MatchEnd, Actor = e.Actor, Target = e.Target, Value = _result.WinningTeam });
                    OnMatchEnd?.Invoke(_result);
                    break;
            }
        }
    }
}
