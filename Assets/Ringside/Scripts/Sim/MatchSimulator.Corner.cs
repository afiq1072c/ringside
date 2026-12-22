using System;

namespace Ringside.Sim
{
    /// <summary>
    /// The corner: optional shouts and a stance from the player's corner (docs/CORNER_DESIGN.md). Never required:
    /// a match with no input plays exactly as before (no extra RNG rolls anywhere). Every effect is a small, time-boxed
    /// bias on the same capped rolls, every shout has limited charges, and the sim enforces both, so no input can
    /// guarantee a win.
    ///
    /// Kinds (the strings are stored in replays and career records):
    ///   "PepTalk"    FIRE UP!            +momentum (more when behind) and a short rally (initiative) window. 2 uses.
    ///   "CallFinish" GO FOR THE FINISH!  +finisher-attempt chance and a harder-to-counter finisher for a few ticks. 1 use.
    ///   "Brace"      WATCH THE COUNTER!  the opponent's finisher comes less often and is easier to counter for a few ticks. 1 use.
    ///   "WorkPart"   WORK THE [PART]!    the heat's body-part damage x2 for a few ticks, and the part's payoff caps x1.5. 1 use.
    ///   "Tactics"    stance (arg = Tactics). Free, with a cooldown.
    /// Each is queued for the next tick and applied at the start of it; applied ones emit an Intervention event,
    /// which is what replays and career records store.
    /// </summary>
    public sealed partial class MatchSimulator
    {
        public const string KindPepTalk = "PepTalk", KindCallFinish = "CallFinish", KindBrace = "Brace", KindWorkPart = "WorkPart", KindTactics = "Tactics";

        readonly int[] _pepTalksLeft = { Balance.PepTalkUses, Balance.PepTalkUses };
        readonly int[] _callFinishLeft = { Balance.CallFinishUses, Balance.CallFinishUses };
        readonly int[] _braceLeft = { Balance.BraceUses, Balance.BraceUses };
        readonly int[] _workPartLeft = { Balance.WorkPartUses, Balance.WorkPartUses };
        readonly int[] _callFinishUntil = { -1, -1 };
        readonly int[] _rallyUntil = { -1, -1 };
        readonly int[] _braceUntil = { -1, -1 };
        readonly int[] _workPartUntil = { -1, -1 };
        readonly bool[] _partFocus = new bool[2];
        readonly int[] _lastTacticsTick = { -999, -999 };
        readonly Tactics[] _tactics = { Tactics.Balanced, Tactics.Balanced };

        // ------------------------------------------------------------------ queries (the HUD reads these every frame)

        public int PepTalksLeft(int team) => _pepTalksLeft[team];
        public int CallFinishLeft(int team) => _callFinishLeft[team];
        public int BraceLeft(int team) => _braceLeft[team];
        public int WorkPartLeft(int team) => _workPartLeft[team];
        public Tactics TacticsOf(int team) => _tactics[team];
        /// <summary>The team in control of the heat (-1 before the cut-off).</summary>
        public int HeatTeam => _heatTeam;

        /// <summary>Ticks of an active effect left for <paramref name="team"/> (0 = not active). Kinds: CallFinish, PepTalk (rally), Brace, WorkPart.</summary>
        public int ActiveTicksLeft(int team, string kind)
        {
            int until = kind == KindCallFinish ? _callFinishUntil[team] : kind == KindPepTalk ? _rallyUntil[team]
                      : kind == KindBrace ? _braceUntil[team] : kind == KindWorkPart ? _workPartUntil[team] : -1;
            return Math.Max(0, until - _tick);
        }

        /// <summary>True once the finish window is open (the call itself also needs a use left: <see cref="CanCallFinish"/>).</summary>
        public bool FinishWindowOpen => _phase == Phase.FinishWindow || FallTick >= FinishWindowStart;
        /// <summary>Ticks until the finish window opens (0 once open).</summary>
        public int TicksToFinishWindow => FinishWindowOpen ? 0 : Math.Max(0, FinishWindowStart - FallTick);

        public bool CanPepTalk(int team) => !_over && _pepTalksLeft[team] > 0 && !Pending(team, KindPepTalk);
        /// <summary>Your wrestler has (nearly) the momentum for a finisher.</summary>
        public bool FinisherReady(int team) => _m[_legal[team]] >= FinisherThreshold - Balance.CallFinishReadyMargin;
        /// <summary>Lit only when it can matter: the finish window is open, the tease is out of the way and your wrestler is (nearly) ready.</summary>
        public bool CanCallFinish(int team) => !_over && CallFinishAllowed(team) && !Pending(team, KindCallFinish);
        bool CallFinishAllowed(int team) => FinishWindowOpen && _teaseDone && FinisherReady(team) && _callFinishLeft[team] > 0 && _tick >= _callFinishUntil[team];
        /// <summary>The opponent is building to a finisher: the near-fall stretch (or past the target length) with their momentum up.</summary>
        public bool OpponentBuilding(int team) => (_beat >= MatchBeat.NearFall || FallTick > _targetTicks) && _teaseDone && FinisherReady(Other(team));
        public bool CanBrace(int team) => !_over && BraceAllowed(team) && !Pending(team, KindBrace);
        bool BraceAllowed(int team) => _braceLeft[team] > 0 && OpponentBuilding(team) && _tick >= _braceUntil[team];
        /// <summary>Your side controls the heat and has a body part picked out.</summary>
        public bool CanWorkPart(int team) => !_over && _workPartLeft[team] > 0 && _heatTeam == team && _targetPart != BodyPart.None
                                             && _beat <= MatchBeat.Comeback && _tick >= _workPartUntil[team] && !Pending(team, KindWorkPart);
        public bool CanSetTactics(int team) => !_over && _tick - _lastTacticsTick[team] >= Balance.TacticsCooldownTicks && !Pending(team, KindTactics);
        /// <summary>Ticks until a stance change is allowed again (0 = now).</summary>
        public int TacticsCooldownLeft(int team) => Math.Max(0, Balance.TacticsCooldownTicks - (_tick - _lastTacticsTick[team]));
        /// <summary>The worked-over side: the heat is on them, or they trail on momentum by 10+.</summary>
        public bool InTrouble(int team) => (_beat == MatchBeat.Heat && _heatTeam == Other(team)) || _m[_legal[team]] + 10 <= _m[_legal[Other(team)]];

        bool Pending(int team, string kind)
        {
            foreach (var s in _scheduled) if (s.tick > _tick && s.team == team && s.kind == kind) return true;
            return false;
        }

        // ------------------------------------------------------------------ input (queued for the next tick)

        /// <summary>Queue an intervention for the next tick. Recorded in the log, so replays reproduce it.</summary>
        public void PepTalk(int team) => _scheduled.Add((_tick + 1, team, KindPepTalk, 0));
        public void CallTheFinish(int team) => _scheduled.Add((_tick + 1, team, KindCallFinish, 0));
        public void Brace(int team) => _scheduled.Add((_tick + 1, team, KindBrace, 0));
        public void WorkPart(int team) => _scheduled.Add((_tick + 1, team, KindWorkPart, 0));
        public void SetTactics(int team, Tactics t) => _scheduled.Add((_tick + 1, team, KindTactics, (int)t));
        /// <summary>For replays: schedule an intervention at an exact tick.</summary>
        public void ScheduleIntervention(int tick, int team, string kind, int arg) => _scheduled.Add((tick, team, kind, arg));

        // ------------------------------------------------------------------ effects

        void ApplyScheduledInterventions()
        {
            for (int i = 0; i < _scheduled.Count; i++)
            {
                var (tick, team, kind, arg) = _scheduled[i];
                if (tick != _tick || team < 0 || team > 1) continue;
                double value = arg;
                bool applied = false;
                int me = _legal[team], opp = _legal[Other(team)];
                switch (kind)
                {
                    case KindPepTalk:
                        if (_pepTalksLeft[team] <= 0) break;
                        _pepTalksLeft[team]--;
                        double lift = Balance.PepTalkMomentum + (_m[me] < _m[opp] ? Balance.PepTalkBehindBonus : 0);
                        Shift(me, lift);
                        _rallyUntil[team] = _tick + Balance.RallyTicks;
                        value = lift; applied = true;
                        break;
                    case KindCallFinish:
                        if (!CallFinishAllowed(team)) break;
                        _callFinishLeft[team]--;
                        _callFinishUntil[team] = _tick + Balance.CallFinishDurationTicks;
                        applied = true;
                        break;
                    case KindBrace:
                        if (!BraceAllowed(team)) break;
                        _braceLeft[team]--;
                        _braceUntil[team] = _tick + Balance.BraceTicks;
                        applied = true;
                        break;
                    case KindWorkPart:
                        if (_workPartLeft[team] <= 0 || _heatTeam != team || _targetPart == BodyPart.None || _beat > MatchBeat.Comeback || _tick < _workPartUntil[team]) break;
                        _workPartLeft[team]--;
                        _workPartUntil[team] = _tick + Balance.WorkPartTicks;
                        _partFocus[team] = true;
                        value = (int)_targetPart;
                        applied = true;
                        break;
                    case KindTactics:
                        if (arg < 0 || arg > 2 || _tick - _lastTacticsTick[team] < Balance.TacticsCooldownTicks) break;
                        _tactics[team] = (Tactics)arg;
                        _lastTacticsTick[team] = _tick;
                        applied = true;
                        break;
                }
                // Value: the stance for Tactics (replays re-read it as arg), the momentum lift for PepTalk, the body part for WorkPart.
                if (applied) Emit(new MatchEvent { Type = MatchEventType.Intervention, Actor = me, Target = opp, Value = kind == KindTactics ? arg : value, Detail = kind,
                                                   BodyPart = kind == KindWorkPart ? _targetPart : BodyPart.None });
            }
        }

        /// <summary>A "Fire up!" rally: a small initiative lean for a few ticks.</summary>
        double CornerInitiativeBias(int team)
        {
            double b = 0;
            if (_tick <= _rallyUntil[team]) b += Balance.RallyInitiativeBias;
            if (_tick <= _rallyUntil[Other(team)]) b -= Balance.RallyInitiativeBias;
            return b;
        }

        /// <summary>Momentum a hit takes away, scaled by the attacker's stance (dealt) and the defender's (taken).</summary>
        double StanceLossScale(int atkTeam)
        {
            double s = 1.0;
            var a = _tactics[atkTeam]; var d = _tactics[Other(atkTeam)];
            if (a == Tactics.Aggressive) s *= Balance.AggressiveLossDealt; else if (a == Tactics.Defensive) s *= Balance.DefensiveLossDealt;
            if (d == Tactics.Aggressive) s *= Balance.AggressiveLossTaken; else if (d == Tactics.Defensive) s *= Balance.DefensiveLossTaken;
            return s;
        }

        /// <summary>A body-part cap for the side working the part: raised for the rest of the match once its corner called "Work the [part]!".</summary>
        double PartCap(int workerTeam, double cap) => _partFocus[workerTeam] ? cap * Balance.WorkPartCapMultiplier : cap;

        /// <summary>Finisher counter roll: the caller's corner set it up (harder to counter), a braced defender saw it coming (easier).</summary>
        double CornerCounterBias(int atkTeam)
        {
            double b = 0;
            if (_tick <= _callFinishUntil[atkTeam]) b -= Balance.CallFinishCounterReduction;
            if (_tick <= _braceUntil[Other(atkTeam)]) b += Balance.BraceCounterBonus;
            return b;
        }
    }
}
