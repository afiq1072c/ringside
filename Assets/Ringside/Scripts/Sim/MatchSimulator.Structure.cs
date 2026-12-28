using System;

namespace Ringside.Sim
{
    /// <summary>
    /// The layout of a match (docs/match_structure_research.md): feeling out (lock-up chains), shine, cut-off,
    /// heat with hope spots, fire-up comeback, near-fall stretch, finish. Tier 3 adds forearm StrikeExchanges and
    /// FightingSpirit no-sells. All numbers live in Balance.Structure.cs.
    ///
    /// Every tick still has exactly one tick winner (the streak breaker, MaxConsecutiveTicks and the log-rebuilt
    /// tick winners are unchanged): chain links, forearms and structure beats all go through RecordTickWinner.
    /// Structure only adds BIASES to the same capped rolls, so stats still shift probabilities within the tier cap.
    /// </summary>
    public sealed partial class MatchSimulator
    {
        // ------------------------------------------------------------------ structure state
        readonly TierStyle _style;
        int _nearFallCap;                       // this fall's ration
        readonly int _chainsTarget;
        MatchBeat _beat = MatchBeat.FeelingOut;
        /// <summary>The beat the match is in (finer than CurrentPhase).</summary>
        public MatchBeat CurrentBeat => _beat;
        /// <summary>Near-falls this match may have (billing + tier) and how many it has had.</summary>
        public int NearFallCap => _nearFallCap;
        public int NearFalls => _nearFalls;
        /// <summary>The heat's target body part (None before the cut-off) and the damage done to <paramref name="slot"/>.</summary>
        public BodyPart TargetBodyPart => _targetPart;
        public double BodyPartDamage(int slot) => _partDamage[slot];
        /// <summary>The part of this man that has been worked on enough to see him nurse it (None = he is fine).</summary>
        public BodyPart HurtPart(int slot) => _legWork[slot] >= Balance.HurtShowsDamagePlan ? BodyPart.Leg : _partDamage[slot] < (_pick.Story == MatchStory.Limb ? Balance.HurtShowsDamageLimb : Balance.HurtShowsDamage) ? BodyPart.None : _worked[slot];

        // feeling out
        int _chainsDone, _chainLinksLeft, _holder = -1, _brashPending = -1;
        bool _chainOpen, _chainEndNext, _ropes;
        readonly int[] _feelOutWins = new int[2];
        int _shineTeam = -1;
        // heat
        int _heatTeam = -1;
        bool _hopeActive; int _hopeLeft, _lastHopeEnd = -999;
        BodyPart _targetPart;
        readonly double[] _partDamage = new double[4];
        /// <summary>What a "Work the leg" plan has done to a leg, whoever is on top: for the eye only, it never moves the odds.</summary>
        readonly double[] _legWork = new double[4];
        // comeback
        int _comebackTeam = -1, _comboLeft;
        bool _comebackPeaked;
        // near-falls and finishers
        int _nearFalls, _stretchNearFalls, _lateNearFalls, _stretchStartTick = -1, _finisherKickoutsUsed;
        bool _rollUpUsed, _teaseDone, _firstMayWin;
        int _lastFailedFinisherTick = -999;
        readonly int[] _lastTurnTick = { -999, -999 };
        // tier 3
        bool _exchangeOn, _exchangeIsCutOff, _exchangePending;
        int _exchangeStriker = -1, _exchangeCount, _exchangesDone;
        readonly bool[] _spiritUsed = new bool[4];
        int _spiritTeam = -1, _spiritUntil = -1;
        // crowd: the near-fall-proximity input, as a level that fades
        int _lastProximityTick = -999;
        double _proxLevel;

        // ------------------------------------------------------------------ biases

        /// <summary>Initiative bias for <paramref name="team"/> from the beat (positive = favored).</summary>
        double StructureInitiativeBias(int team)
        {
            int fav = -1; double b = 0;
            double T = _targetTicks;
            switch (_beat)
            {
                case MatchBeat.Shine:
                    if (FallTick >= T * _shape.ShineEnd) { fav = Other(_shineTeam); b = Balance.CutOffInitiativeBias; }
                    else { fav = _shineTeam; b = Balance.ShineInitiativeBias; }
                    break;
                case MatchBeat.Heat:
                    if (_hopeActive && _hopeLeft > 0) { fav = Other(_heatTeam); b = Balance.HopeSpotInitiativeBias; }
                    else if (_hopeActive) { fav = _heatTeam; b = Balance.HopeSpotCutOffBias; }
                    else { fav = _heatTeam; b = Balance.HeatInitiativeBias; }
                    break;
                case MatchBeat.Comeback:
                    if (FallTick >= T * ComebackEnd) { fav = _heatTeam; b = Balance.CutOffInitiativeBias; }
                    else { fav = _comebackTeam; b = Balance.ComebackInitiativeBias; }
                    break;
            }
            if (_spiritTeam >= 0 && _tick <= _spiritUntil) { fav = _spiritTeam; b = Balance.ComebackInitiativeBias; }
            double second = SecondWindBias(team, Balance.SecondWindInitiativeBias);
            if (fav < 0) return second;
            return (team == fav ? b : -b) + second;
        }

        /// <summary>Hit-roll bias for the attacking <paramref name="team"/> (the side in control lands more).</summary>
        double StructureHitBias(int team)
        {
            int fav = -1; double b = 0;
            switch (_beat)
            {
                case MatchBeat.Heat:
                    if (_hopeActive && _hopeLeft > 0) { fav = Other(_heatTeam); b = Balance.HopeSpotHitBias; }
                    else { fav = _heatTeam; b = Balance.HeatHitBias; }
                    break;
                case MatchBeat.Comeback:
                    if (FallTick < _targetTicks * ComebackEnd) { fav = _comebackTeam; b = Balance.ComebackHitBias; }
                    break;
            }
            double second = SecondWindBias(team, Balance.SecondWindHitBias);
            if (fav < 0) return second;
            return (team == fav ? b : -b) + second;
        }

        /// <summary>A reversal, counter, cut-off, fire-up, escape or no-sell: the team just turned it around.</summary>
        void Turn(int team) => _lastTurnTick[team] = _tick;

        // ------------------------------------------------------------------ crowd pops

        double Proximity()
        {
            if (_nearFallWindow > 0) return _proxLevel;
            return _proxLevel * Math.Max(0, 1.0 - (_tick - _lastProximityTick) / (double)Balance.CrowdNearFallFadeTicks);
        }

        /// <summary>Lift the crowd channel's near-fall-proximity input to <paramref name="level"/> (0..1); it fades after.</summary>
        void Pop(double level)
        {
            double cur = Proximity();
            _proxLevel = Math.Max(level, cur);
            _lastProximityTick = _tick;
        }

        // ------------------------------------------------------------------ feeling out: chain wrestling

        void ResolveChainTick()
        {
            bool forced = _streakLen >= Balance.MaxConsecutiveTicks;
            if (!_chainOpen) LockUpTick(forced);
            else if (_chainEndNext) ChainEndTick(forced);
            else ChainLinkTick(forced);
        }

        /// <summary>Collar-and-elbow tie-up: Power vs Power. The winner drives the other back and holds the initiative.</summary>
        void LockUpTick(bool forced)
        {
            int a = _legal[0], b = _legal[1];
            double pA = 0.5 + _edgeScale * Balance.ChainEdgeWeight * CapEdge(_w[a].Power - _w[b].Power, _cap) + BreakerBias(0) + TutorialBias(0);
            int win = forced ? Other(_streakSide) : Roll() < pA ? 0 : 1;
            int w = _legal[win], l = _legal[Other(win)];
            _exOpen = false; _exLink = 0;
            ChainStartStamp(win);
            ChainHit(w, l, MoveCatalog.LockUp, MoveCatalog.LockUp.Value);
            Unstamp();
            _holder = w; _chainOpen = true; _result.Chains++;
            _chainLinksLeft = _rng.Next(_style.ChainLinksMin, _style.ChainLinksMax + 1);
            _chainEndNext = _chainLinksLeft <= 0;
            if (!_chainEndNext) ChainStart(w);
            Pop(Balance.CrowdPopLockUp);
            ChainTickWon(win);
        }

        /// <summary>The holder picks a chain link; the other man may reverse it (Stamina vs holds, Speed vs takedowns).</summary>
        void ChainLinkTick(bool forced)
        {
            if (_chainRecipe != null && ChainRecipeTick(forced)) return;
            int hTeam = TeamOf(_holder), h = _holder, d = _legal[Other(hTeam)];
            var link = PickChainSeqLink(h);
            var mv = link.Move;
            RingPosition from = _chainPos;
            _exLink++; _result.ExchangeLinks++;
            bool hold = link.Leaves == RingPosition.Headlock || link.Leaves == RingPosition.Wristlock || link.Leaves == RingPosition.Behind;
            int defStat = hold ? _w[d].Stamina : _w[d].Speed;
            double pRev = Balance.ChainReverseBase + _edgeScale * Balance.ChainEdgeWeight * CapEdge(defStat - Stat(_w[h], mv.Stat), _cap)
                          + BreakerBias(Other(hTeam)) + TutorialBias(Other(hTeam));
            bool reversed = forced ? Other(_streakSide) != hTeam : Roll() < pRev;
            int winTeam;
            CounterPlan plan = reversed ? PlanCounter(h, d, mv, chain: true) : null;
            if (!reversed)
            {
                Stamp(from, link.Leaves, hTeam); _stEnds = false;
                ChainHit(h, d, mv, mv.Value);
                Unstamp();
                _chainPos = link.Ender ? RingPosition.Tied : link.Leaves;
                winTeam = hTeam;
                if (Roll() < Balance.ChainRopesChance) { _ropes = true; _chainEndNext = true; }
            }
            else if (plan.Depth > 0)
            {
                // A named counter keeps the chain going: push off, headscissors, wristlock reversal, drop toe hold.
                Stamp(from, plan.Leaves, plan.CtrlTeam); _stEnds = false;
                Emit(new MatchEvent { Type = MatchEventType.Move, Actor = h, Target = d, MoveName = mv.Name, HitFrame = mv.HitFrame, Hit = false });
                OnMove?.Invoke(mv.Name, mv.HitFrame);
                int lander = EmitCounterChain(h, d, mv, plan, chain: true);
                Unstamp();
                _holder = _legal[plan.CtrlTeam];
                _chainPos = plan.Leaves == RingPosition.Neutral || plan.Leaves == RingPosition.Down ? RingPosition.Tied : plan.Leaves;
                winTeam = TeamOf(lander);
            }
            else
            {
                _chainPos = RingPosition.Tied;
                // A reversal keeps the chain going with the roles swapped: headlock, shoulder block, leapfrog, arm drag.
                Emit(new MatchEvent { Type = MatchEventType.Move, Actor = h, Target = d, MoveName = mv.Name, HitFrame = mv.HitFrame, Hit = false });
                OnMove?.Invoke(mv.Name, mv.HitFrame);
                double g = Clamp(Math.Round(mv.Value * Balance.CounterGainFraction), Balance.MomentumShiftMin, Balance.MomentumShiftMax);
                Shift(d, g); Shift(h, -g * 0.5);
                Emit(new MatchEvent { Type = MatchEventType.Interaction, Actor = h, Target = d, MoveName = mv.Name, HitFrame = mv.HitFrame, Hit = false, Value = g });
                Emit(new MatchEvent { Type = MatchEventType.Counter, Actor = d, Target = h, MoveName = mv.Name, Value = g, Detail = "chain" });
                ApplyDebt(h, mv, false);
                Turn(Other(hTeam));
                _holder = d;
                winTeam = Other(hTeam);
            }
            if (--_chainLinksLeft <= 0 || FallTick >= _targetTicks * _shape.FeelingOutMax) _chainEndNext = true;
            ChainTickWon(winTeam);
        }

        /// <summary>The chain ends: a Clean Break at the ropes (the man in trouble got there) or a Standoff in the middle.</summary>
        void ChainEndTick(bool forced)
        {
            int hTeam = TeamOf(_holder);
            bool standoff = _chainStandoff || (!_ropes && Roll() < _style.StandoffChance);
            _chainStandoff = false; _chainRecipe = null;
            int actor = standoff ? _holder : _legal[Other(hTeam)];
            if (forced && TeamOf(actor) == _streakSide) actor = _legal[Other(TeamOf(actor))];
            int target = _legal[Other(TeamOf(actor))];
            _exLink++; _result.ExchangeLinks++;
            Stamp(_chainPos, RingPosition.Neutral, -1);
            if (standoff)
            {
                ChainHit(actor, target, MoveCatalog.Standoff, 0);
                Pop(Balance.CrowdPopStandoff);
            }
            else
            {
                ChainHit(actor, target, MoveCatalog.CleanBreak, Balance.CleanBreakGain);
                // The man who had to let go may sneak one brash shot in (rare, so it pops).
                var arch = _w[target].Archetype;
                if ((arch == Archetype.Powerhouse || arch == Archetype.Showman) && Roll() < _style.BrashShotChance) _brashPending = target;
            }
            Unstamp();
            _chainOpen = false; _chainEndNext = false; _ropes = false; _holder = -1; _chainsDone++;
            _chainPos = RingPosition.Tied; _exOpen = false;
            ChainTickWon(TeamOf(actor));
        }

        MoveDef PickChainLink(int slot)
        {
            var weights = MoveCatalog.ChainWeights(_w[slot].Archetype);
            double total = 0; foreach (var x in weights) total += x;
            double r = Roll() * total;
            for (int i = 0; i < weights.Length; i++) { r -= weights[i]; if (r <= 0) return MoveCatalog.ChainLinks[i]; }
            return MoveCatalog.ChainLinks[weights.Length - 1];
        }

        /// <summary>A landed chain move: Move + Interaction, small fixed momentum (no extra rolls), no selling debt.</summary>
        void ChainHit(int atk, int def, MoveDef mv, double gain)
        {
            Emit(new MatchEvent { Type = MatchEventType.Move, Actor = atk, Target = def, MoveName = mv.Name, HitFrame = mv.HitFrame, Hit = true });
            OnMove?.Invoke(mv.Name, mv.HitFrame);
            Shift(atk, gain); Shift(def, -gain * Balance.DefenderLossFraction);
            Emit(new MatchEvent { Type = MatchEventType.Interaction, Actor = atk, Target = def, MoveName = mv.Name, HitFrame = mv.HitFrame, Hit = true, Value = gain });
            ApplyDebt(atk, mv, true);
        }

        void ChainTickWon(int team)
        {
            _feelOutWins[team]++;
            RecordTickWinner(team);
        }

        // ------------------------------------------------------------------ beats

        /// <summary>Event-driven transitions after an in-ring tick: cut-offs, hope spots, the fire-up, the comeback's cut-off.</summary>
        void AdvanceStructure(int winTeam, bool forcedTurnover)
        {
            if (_over) return;
            double T = _targetTicks;
            switch (_beat)
            {
                case MatchBeat.Shine:
                    if (FallTick < T * _shape.ShineEnd || _exchangePending) break;
                    if (_style.StrikeExchange && _exchangesDone == 0) _exchangePending = true; // Strong Style: the cut-off is a forearm war
                    else if (winTeam != _shineTeam) CutOff(winTeam, "shine");
                    break;

                case MatchBeat.Heat:
                {
                    int def = Other(_heatTeam);
                    if (winTeam == def)
                    {
                        if (FallTick >= T * ComebackFrom && (!_cfg.IsTag || (_hotDone && _tick - _hotFailTick >= Balance.TagStoppedTicks)))
                            FireUp(def); // tag: the hot tag does it, unless they snuffed it out
                        else if (_hopeActive) { if (_hopeLeft > 0) _hopeLeft--; }
                        else if ((forcedTurnover || _tick - _lastHopeEnd >= Balance.HopeSpotMinGap) && _hopeSpotsThisFall < HopeSpotsAllowed) StartHopeSpot(def);
                    }
                    else if (_hopeActive)
                    {
                        _hopeActive = false; _lastHopeEnd = _tick;
                        CutOff(_heatTeam, "hope spot");
                    }
                    break;
                }

                case MatchBeat.Comeback:
                    if (!LastAct) { if (FallTick >= T * ComebackEnd) EndAct(winTeam); break; }
                    if (_shape.ComebackHolds && _comebackTeam == _pick.Winner)
                    {
                        if (FallTick >= T * _shape.Stretch && winTeam == _comebackTeam) ComebackHolds();
                    }
                    else if (FallTick >= T * _shape.Stretch && winTeam == _heatTeam)
                    {
                        CutOff(_heatTeam, "comeback");
                        EnterStretch();
                    }
                    break;
            }
        }

        /// <summary>Clock-driven transitions, once per tick (also covers ticks spent outside or tagging).</summary>
        void UpdateBeatClock()
        {
            double T = _targetTicks;
            if (_beat == MatchBeat.FeelingOut && !_chainOpen && _brashPending < 0 && (_chainsDone >= _chainsTarget || FallTick >= T * _shape.FeelingOutMax))
            {
                _beat = MatchBeat.Shine;
                // The side that won more of the chain wrestling gets the shine.
                _shineTeam = _shape.FirstControl >= 0 ? Other(_shape.FirstControl) : _feelOutWins[0] > _feelOutWins[1] ? 0 : _feelOutWins[1] > _feelOutWins[0] ? 1 : Math.Max(0, _streakSide);
            }
            else if (_beat == MatchBeat.Shine && FallTick >= T * Math.Min(ComebackFrom, Balance.ComebackStartFraction) && !_exchangeOn) CutOff(Other(_shineTeam), "shine");
            else if (_beat == MatchBeat.Heat && FallTick >= T * (_cfg.IsTag && !_hotDone ? Balance.FinishBeatFraction : ComebackForcedAt)) FireUp(Other(_heatTeam));
            else if (_beat == MatchBeat.Heat && _shape.NoComeback && FallTick >= T * _shape.Stretch) { _hopeActive = false; EnterStretch(); Turn(_heatTeam); }
            else if (_beat == MatchBeat.Comeback && LastAct && FallTick >= T * _shape.StretchForce) EnterStretch();
            else if (_beat == MatchBeat.NearFall && FallTick >= T * Balance.FinishBeatFraction) _beat = MatchBeat.Finish;
        }

        void EnterStretch()
        {
            _beat = MatchBeat.NearFall;
            _stretchStartTick = _tick;
        }

        /// <summary>Control flips to <paramref name="team"/>. The first one (after the shine) starts the heat and picks the target body part.</summary>
        void CutOff(int team, string why)
        {
            int actor = _legal[team], target = _legal[Other(team)];
            BodyPart part = BodyPart.None;
            if (_heatTeam < 0)
            {
                _heatTeam = team;
                _heatStart = FallTick;
                if (_cfg.IsTag) PlanTagStory();
                _beat = MatchBeat.Heat;
                _targetPart = PickBodyPart(_w[actor].Archetype);
                if (PlanOf(team) == GamePlan.WorkLeg) _targetPart = BodyPart.Leg; // rolled anyway: same RNG stream
                part = _targetPart;
            }
            else if (why == CutTakesOver) part = _targetPart;
            Emit(new MatchEvent { Type = MatchEventType.CutOff, Actor = actor, Target = target, Detail = why, BodyPart = part });
            Pop(Balance.CrowdPopCutOff);
            Turn(team);
        }

        BodyPart PickBodyPart(Archetype a)
        {
            var weights = _pick.Story == MatchStory.Limb ? Balance.LimbPartWeights : Balance.BodyPartWeights[(int)a]; // Arm, Leg, Back, Neck
            double total = 0; foreach (var x in weights) total += x;
            double r = Roll() * total;
            for (int i = 0; i < weights.Length; i++) { r -= weights[i]; if (r <= 0) return (BodyPart)(i + 1); }
            return BodyPart.Neck;
        }

        void StartHopeSpot(int team)
        {
            int len = _rng.Next(Balance.HopeSpotMinTicks, Balance.HopeSpotMaxTicks + 1);
            _hopeActive = true; _hopeLeft = len - 1; // this tick is the first
            _result.HopeSpots++; _hopeSpotsThisFall++;
            Emit(new MatchEvent { Type = MatchEventType.HopeSpot, Actor = _legal[team], Target = _legal[Other(team)], Value = len });
            Pop(Balance.CrowdPopHopeSpot);
            Turn(team);
        }

        /// <summary>The heat defender fires up: the comeback starts (strike flurry, no holds, no covers before the signature).</summary>
        void FireUp(int team)
        {
            int actor = _legal[team], target = _legal[Other(team)];
            _hopeActive = false;
            _comebackTeam = team;
            _beat = MatchBeat.Comeback;
            _comboLeft = _rng.Next(Balance.ComebackComboMin, Balance.ComebackComboMax + 1);
            Shift(actor, Balance.FireUpSurge);
            Emit(new MatchEvent { Type = MatchEventType.FireUp, Actor = actor, Target = target, Value = Balance.FireUpSurge,
                                  BodyPart = _partDamage[actor] > 0 ? _targetPart : BodyPart.None });
            Pop(Balance.CrowdPopFireUp);
            Turn(team);
        }

        /// <summary>The heat controller's hits on the defender work the target body part. Returns the part worked (or None).</summary>
        BodyPart WorkBodyPart(int atkTeam, int def, MoveDef move)
        {
            bool heat = _targetPart != BodyPart.None && atkTeam == _heatTeam, plan = PlanOf(atkTeam) == GamePlan.WorkLeg;
            if (!heat && !plan) return BodyPart.None;
            double dmg = move.IsBig ? Balance.BodyPartBigDamage
                       : move.Kind == MoveKind.RestHold || move.Kind == MoveKind.Chain ? Balance.BodyPartHoldDamage
                       : move.Kind == MoveKind.Strike ? Balance.BodyPartStrikeDamage : 0;
            if (dmg <= 0) return BodyPart.None;
            if (plan) _legWork[def] += dmg;
            if (!heat) return BodyPart.Leg;
            dmg *= _shape.Damage;
            if (_tick <= _workPartUntil[atkTeam]) dmg *= Balance.WorkPartDamageMultiplier;
            if (plan) dmg *= Balance.PlanLegDamageMultiplier;
            _partDamage[def] += dmg; _worked[def] = _targetPart;
            return _targetPart;
        }

        // ------------------------------------------------------------------ tier 3: fighting spirit, strike exchanges

        /// <summary>Late in a Tier 3 match a wrestler low on momentum may absorb a big move and rise (once each).</summary>
        bool TryFightingSpirit(int atk, int def, MoveDef move)
        {
            if (!_style.FightingSpirit || _beat < MatchBeat.NearFall || !move.IsBig || _spiritUsed[def]) return false;
            if (_m[def] >= Balance.FightingSpiritMomentum || Roll() >= Balance.FightingSpiritChance) return false;
            _spiritUsed[def] = true;
            Shift(def, Balance.FightingSpiritSurge);
            Emit(new MatchEvent { Type = MatchEventType.FightingSpirit, Actor = def, Target = atk, MoveName = move.Name, Value = Balance.FightingSpiritSurge });
            Pop(Balance.CrowdPopFightingSpirit);
            Turn(TeamOf(def));
            _spiritTeam = TeamOf(def); _spiritUntil = _tick + Balance.FightingSpiritBurstTicks;
            return true;
        }

        bool ShouldStartExchange(out int starterTeam, out bool cutOff)
        {
            starterTeam = -1; cutOff = false;
            if (!_style.StrikeExchange || _outside) return false;
            if (_exchangePending && _beat == MatchBeat.Shine)
            {
                starterTeam = Other(_shineTeam); cutOff = true; // the challenger fires the first forearm
                return true;
            }
            if (_exchangesDone == 1 && _beat >= MatchBeat.NearFall && _stretchStartTick >= 0 && _tick >= _stretchStartTick + Balance.StrikeExchangeStretchDelay)
            {
                int a = _legal[0], b = _legal[1];
                starterTeam = _m[a] <= _m[b] ? 0 : 1; // the one behind wants the fight
                return true;
            }
            return false;
        }

        void StartExchange(int starterTeam, bool cutOff)
        {
            if (_streakLen >= Balance.MaxConsecutiveTicks && _streakSide == starterTeam) starterTeam = Other(starterTeam);
            _exchangeOn = true; _exchangePending = false; _exchangeIsCutOff = cutOff; _exchangeCount = 0;
            _exchangeStriker = _legal[starterTeam];
            _result.StrikeExchanges++;
            Emit(new MatchEvent { Type = MatchEventType.StrikeExchange, Actor = _exchangeStriker, Target = _legal[Other(starterTeam)], Detail = "start" });
        }

        /// <summary>One forearm. From the third on, the man who took it rolls to stay up (Toughness + momentum); the first to fail drops.</summary>
        void ResolveExchangeTick()
        {
            int s = _exchangeStriker, sTeam = TeamOf(s), r = _legal[Other(sTeam)];
            var mv = MoveCatalog.Forearm;
            Emit(new MatchEvent { Type = MatchEventType.Move, Actor = s, Target = r, MoveName = mv.Name, HitFrame = mv.HitFrame, Hit = true });
            OnMove?.Invoke(mv.Name, mv.HitFrame);
            Shift(s, mv.Value); Shift(r, -mv.Value * Balance.DefenderLossFraction);
            Emit(new MatchEvent { Type = MatchEventType.Interaction, Actor = s, Target = r, MoveName = mv.Name, HitFrame = mv.HitFrame, Hit = true, Value = mv.Value });
            ApplyDebt(s, mv, true);
            _exchangeCount++;

            bool drops = false;
            if (_exchangeCount >= Balance.StrikeExchangeMax) drops = true;
            else if (_exchangeCount >= Balance.StrikeExchangeMin)
            {
                double pStay = Balance.StrikeExchangeStayBase + _edgeScale * 2.0 * CapEdge(_w[r].Toughness - _w[s].Toughness, _cap)
                               + (_m[r] - _m[s]) * Balance.StrikeExchangeMomentumWeight + BreakerBias(TeamOf(r));
                drops = Roll() >= pStay;
            }
            RecordTickWinner(sTeam);
            if (!drops) { _exchangeStriker = r; return; }

            _exchangeOn = false; _exchangesDone++;
            Shift(s, Balance.StrikeExchangeSwing); Shift(r, -Balance.StrikeExchangeSwing);
            Emit(new MatchEvent { Type = MatchEventType.StrikeExchange, Actor = s, Target = r, Value = _exchangeCount, Detail = "won" });
            Pop(Balance.CrowdPopStrikeExchange);
            Turn(sTeam);
            if (_exchangeIsCutOff && _beat == MatchBeat.Shine) CutOff(sTeam, "strike exchange");
        }
    }
}
