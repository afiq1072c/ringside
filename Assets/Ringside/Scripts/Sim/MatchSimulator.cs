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
    public sealed partial class MatchSimulator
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
        readonly WrestlerStyle[] _styles = new WrestlerStyle[4];
        readonly double[] _m = new double[4];
        readonly int[] _legal = { 0, 2 };
        readonly int[] _lowTicks = new int[4];
        readonly int[] _lastSignature = { -999, -999, -999, -999 };
        readonly int[] _lastTagTick = { -999, -999 };
        readonly double _cap;
        readonly double _edgeScale;
        int _targetTicks;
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
        int _nearFallWindow, _lastNearFallTick = -999;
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
        public double CurrentCrowd { get; private set; }
        public MatchConfig Config => _cfg;
        public MatchResult Result => _result;
        /// <summary>Where the wrestler in <paramref name="slot"/> is right now. Waiting tag partners are on the Apron.</summary>
        public RingLocation Location(int slot) => _loc[slot];
        /// <summary>The referee's outside count (0 when both legal wrestlers are in the ring). Above Balance.OutsideCountMax only when a man is counted out.</summary>
        public int RefCount => _count;
        /// <summary>True while an outside sequence is running (from the RollOut to the last ReturnToRing).</summary>
        public bool OutsideActive => _outside;

        public MatchSimulator(MatchConfig cfg) : this(cfg, MatchStories.For(cfg)) { }

        /// <summary>The match with its story already chosen (MatchStories tries stories out with this).</summary>
        internal MatchSimulator(MatchConfig cfg, StoryPick pick)
        {
            cfg.Validate();
            _cfg = cfg;
            _pick = pick; _shape = pick.Shape;
            _rng = new Random(pick.Dice);
            _result.Story = pick.Story;
            _w[0] = cfg.TeamA[0]; _w[2] = cfg.TeamB[0];
            if (cfg.IsTag) { _w[1] = cfg.TeamA[1]; _w[3] = cfg.TeamB[1]; _loc[1] = RingLocation.Apron; _loc[3] = RingLocation.Apron; }
            for (int i = 0; i < 4; i++) _m[i] = Balance.MomentumStart;
            _cap = Balance.TierStatCap[cfg.Tier];
            _edgeScale = Balance.TickEdgeScale * Balance.TierTickEdgeMultiplier[cfg.Tier];
            _style = Balance.TierStyles[cfg.Tier];
            for (int i = 0; i < 4; i++) if (_w[i] != null) _styles[i] = WrestlerStyle.For(_w[i]);
            _baseTargetTicks = _rng.Next(_style.TargetTicksMin, _style.TargetTicksMax + 1);
            SetFallLength();
            _chainsTarget = _rng.Next(_style.ChainsMin, _style.ChainsMax + 1);
            if (_shape.Chains >= 0) _chainsTarget = _shape.Chains;
            if (Hardcore) _chainsTarget = 0; // no lock-up: they go straight at each other
            _result.Billing = MatchBillingRules.Infer(cfg);
            _result.NearFallCap = MatchBillingRules.NearFallCap(cfg);
            SetFallNearFalls();
            SetUpPlans();
            _chemistry0 = TeamChemistry(0); _chemistry1 = TeamChemistry(1);
            _result.Seed = cfg.Seed;
            // its own dice, so everything up to the first finisher plays out the same either way
            _teaseDone = !cfg.Tutorial && new Random(cfg.Seed ^ 0x5F17A3).NextDouble() < Balance.NoTeaseChance;
            if (_shape.NoComeback) _teaseDone = true;
            _firstMayWin = _teaseDone;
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
            if (_tick == 1) AnnouncePlans();
            if (_restartFor >= 0) StartNextFall();

            if (_tick == 1) PlanIrregularFinish();
            ApplyScheduledInterventions();
            if (IronMan) CheckUrgency();
            var before = (double[])_m.Clone();

            if (_cfg.Tutorial && _tick == Balance.TutorialFinishTick && CanWinTick(0)) TutorialFinish();
            else if (_cfg.Tutorial && _tick == Balance.TutorialNearFallTick) TutorialNearFall();
            else if (_cfg.Tutorial && _tick > Balance.TutorialFinishTick && !_over) TutorialFinish();
            else if (StoryTick()) { /* MatchSimulator.Stories.cs: the jump at the bell, or this match's surprise */ }
            else if (IrregularTick()) { /* MatchSimulator.Irregular.cs: on the way to a count-out or a disqualification */ }
            else if (!_cfg.Tutorial && !_teaseDone && FallTick >= _maxTicks - Balance.ForcedTeaseTicksBeforeCeiling) ForcedTease();
            else if (Falls && FallTick >= _maxTicks) ForceFinish();
            else if (_outside) ResolveOutsideTick();
            else if (_cfg.IsTag && (TagStoryTick() || TryTag())) { /* the tag (or near-tag) was this tick's interaction */ }
            else ResolveInteraction();

            if (!_over && _restartFor < 0) // a fall just scored: nothing more happens until the next bell
            {
                UpdateBeatClock();
                SayStory();
                ApplyDecayAndApronRecovery();
                if (!Falls && FallTick >= _maxTicks && _irregularStep < 0) ForceFinish();
            }
            if (!_over) CheckIronManClock();

            EmitMomentumChanges(before);
            UpdateCrowd(before);
            if (!_over) UpdatePhase();
            for (int s = 0; s < 4; s++) if (_w[s] != null) _result.MomentumSeries[s].Add(_m[s]);
            if (_nearFallWindow > 0) _nearFallWindow--;
        }

        // ------------------------------------------------------------------ interaction

        /// <summary>One in-ring tick: a forearm in a strike exchange, a chain link in the feeling-out beat, or a regular exchange.</summary>
        void ResolveInteraction()
        {
            if (!_exchangeOn && ShouldStartExchange(out int starter, out bool cutOff)) StartExchange(starter, cutOff);
            if (_exchangeOn) { ResolveExchangeTick(); return; }
            if (_beat == MatchBeat.FeelingOut && _brashPending < 0 && !Hardcore) { ResolveChainTick(); return; } // hardcore opens brawling
            ResolveRegular();
        }

        void ResolveRegular()
        {
            int a = _legal[0], b = _legal[1];
            bool forced = _streakLen >= Balance.MaxConsecutiveTicks;
            SeqSync();
            if (_brashPending < 0 && _hotRun == 0 && RecipeTick(forced)) return;
            int atkTeam;
            MoveDef move = null;
            if (forced) atkTeam = Other(_streakSide);
            else if (_brashPending >= 0)
            {
                // One brash shot after a clean break: a shove or forearm from a Powerhouse, a taunt from a Showman.
                atkTeam = TeamOf(_brashPending);
                move = _w[_brashPending].Archetype == Archetype.Showman ? MoveCatalog.Taunt : MoveCatalog.Punch;
            }
            else if (_hotRun > 0 && CanWinTick(_hotTeam)) atkTeam = _hotTeam; // the hot man clears house
            else if (ArmedInitiative(out int armedTeam)) atkTeam = armedTeam; // the man with the chair comes forward
            else if (SeqTransit(out int transitTeam)) atkTeam = transitTeam; // he meets the runner coming off the ropes
            else
            {
                // 1) Initiative: Speed-weighted, plus streak-breaker and structure biases (shine, heat, hope spot, comeback).
                double pA = 0.5 + _edgeScale * Balance.InitiativeSpeedWeight * CapEdge(_w[a].Speed - _w[b].Speed, _cap)
                            + BreakerBias(0) + TutorialBias(0) + StructureInitiativeBias(0) + CornerInitiativeBias(0) + SeqInitiativeBias(0);
                atkTeam = Roll() < pA ? 0 : 1;
            }
            _brashPending = -1;
            int atk = _legal[atkTeam], def = _legal[Other(atkTeam)];

            // 2) Finisher attempt?
            if (!forced && move == null && TryFinisher(atkTeam, atk, def)) return;
            _settingTable = false;
            if (!forced && move == null) move = PickHardcoreMove(atk, def);

            // 3) Pick a move and resolve it: attacker stat vs defender Toughness, capped, plus breaker bias.
            //    In an exchange the man in control works the position (MatchSimulator.Sequences.cs).
            bool hopeMove = _hopeActive && atkTeam != _heatTeam;
            if (move == null) move = PickSeqLink(atk, atkTeam, hopeMove)?.Move ?? PickMove(atk, atkTeam, hopeMove);
            else if (_pos != RingPosition.Neutral) { _pos = RingPosition.Neutral; _posCtrl = -1; _exOpen = false; }
            RingPosition from = _pos;
            RingPosition leaves = DefaultLeaves(move, from);
            bool callback = move.IsBig && _countered[atk] == move.Name;
            double edge = CapEdge(Stat(_w[atk], move.Stat) - _w[def].Toughness, _cap);
            double pHit = 0.62 + _edgeScale * edge * 2.0 + BreakerBias(atkTeam) + TutorialBias(atkTeam) + StructureHitBias(atkTeam) + PlanHitBias(atkTeam) + StatHitBias(atkTeam, atk, def)
                          + _styles[atk].Edge - _styles[def].Edge;
            if (_tactics[atkTeam] == Tactics.Aggressive && move.IsBig) pHit -= 0.04;
            if (move.IsBig) pHit -= _style.BotchChance;
            bool hot = HotRun(atkTeam);
            if (hot) { pHit += Balance.HotTagRunHitBonus; _hotRun--; }
            if (callback) pHit += Balance.SeqCallbackBonus;
            bool springboard = move.Stat == MoveStat.Speed && _w[atk].Has(Trait.SpringboardArtist);
            if (springboard) pHit += Balance.SpringboardArtistHitBonus;
            double hitRoll = forced ? -1 : Roll();
            bool hit = forced || hitRoll < pHit;
            var plan = hit ? null : PlanCounter(atk, def, move, chain: false);

            OpenLink();
            int linkStart = _result.Events.Count;
            if (hit) Stamp(from, leaves, atkTeam);
            else if (plan.Depth > 0) Stamp(from, plan.Leaves, plan.CtrlTeam);
            else Stamp(from, RingPosition.Neutral, -1);
            Emit(new MatchEvent { Type = MatchEventType.Move, Actor = atk, Target = def, MoveName = move.Name, HitFrame = move.HitFrame, Hit = hit, Detail = callback ? "callback" : "" });
            OnMove?.Invoke(move.Name, move.HitFrame);
            if (callback) { _countered[atk] = null; if (hit) _result.Callbacks++; }
            CallPlan(atkTeam, atk, def, move, hit);
            CallStatEdge(atkTeam, atk, def, hit);
            CallHabit(atk, def, move, hit);

            int tickWinnerTeam;
            if (hit)
            {
                tickWinnerTeam = atkTeam;
                double gain = MomentumGain(atk, def, move);
                double loss = move.Kind == MoveKind.Taunt ? 0 : gain * Balance.DefenderLossFraction * (_w[def].Has(Trait.GlassCannon) ? Balance.GlassCannonTakeMultiplier : 1.0);
                if (_w[atk].Has(Trait.GlassCannon) && move.IsBig) loss *= Balance.GlassCannonDealMultiplier;
                if (springboard) FireTrait(atk, Trait.SpringboardArtist);
                loss = StartingTraitLoss(atk, def, move, gain, loss);
                loss *= StanceLossScale(atkTeam);
                Shift(atk, gain); Shift(def, -loss);
                var part = WorkBodyPart(atkTeam, def, move);
                Emit(new MatchEvent { Type = MatchEventType.Interaction, Actor = atk, Target = def, MoveName = move.Name, HitFrame = move.HitFrame, Hit = true, Value = gain, BodyPart = part });

                ApplyDebt(atk, move, true);
                if (Hardcore) AfterHardcoreHit(atk, def, move);

                bool signature = move.IsBig && move == MoveCatalog.Signature(_w[atk].Archetype);
                bool peak = signature && _beat == MatchBeat.Comeback && atkTeam == _comebackTeam && !_comebackPeaked;
                if (signature && (peak || _m[atk] >= Balance.SignatureMomentum) && _tick - _lastSignature[atk] >= Balance.SignatureCooldownTicks)
                {
                    _lastSignature[atk] = _tick;
                    Emit(new MatchEvent { Type = MatchEventType.Signature, Actor = atk, Target = def, MoveName = move.Name, Detail = SignatureMoves.NameFor(_w[atk]) });
                }

                bool covered;
                if (TryFightingSpirit(atk, def, move)) covered = true;
                else if (peak)
                {
                    // The comeback peaks with its signature: the first cover since the fire-up (a clear two).
                    _comebackPeaked = true;
                    covered = _nearFalls + (LateNearFallsOwed ? 0 : 1) < NearFallsAllowed && Roll() < Balance.ComebackPeakNearFallChance;
                    if (covered) EmitNearFall(atk, def, move.Name, Balance.CountTwo, finisher: false);
                }
                else covered = TryNearFall(atk, def, move) || TryHopeSpotRollUp(atkTeam, atk, def, move);
                // The hit roll, rescaled, is a fresh uniform given "hit": the roll-out decision reuses it, so
                // matches without an outside sequence keep exactly the RNG stream (and replays) they had before.
                if (!forced && !covered) TryRollOut(atk, def, move, hitRoll / Math.Min(1.0, pHit));
                SeqHitDone(atkTeam, leaves, covered || _outside, linkStart);
            }
            else if (plan.Depth > 0)
            {
                if (Hardcore) AfterHardcoreMiss();
                int lander = EmitCounterChain(atk, def, move, plan, chain: false);
                tickWinnerTeam = TeamOf(lander);
                bool covered = plan.Quick && TryNearFall(lander, lander == atk ? def : atk, plan.Moves[plan.Depth - 1]);
                if (covered) MarkEnds(linkStart);
                Unstamp();
                SeqAfter(plan.Leaves, plan.CtrlTeam, covered);
            }
            else
            {
                tickWinnerTeam = Other(atkTeam);
                if (Hardcore) AfterHardcoreMiss();
                double gain = Clamp(Math.Round(move.Value * Balance.CounterGainFraction), Balance.MomentumShiftMin, Balance.MomentumShiftMax);
                double selfLoss = gain * 0.5;
                if (move.IsBig && move.Kind != MoveKind.Taunt && _w[atk].Has(Trait.Daredevil)) selfLoss *= Balance.DaredevilMissPenaltyMultiplier;
                if (_w[def].Has(Trait.CounterWrestler))
                {
                    gain = Clamp(Math.Round(move.Value * Balance.CounterGainFraction * Balance.CounterWrestlerGainMultiplier), Balance.MomentumShiftMin, Balance.MomentumShiftMax);
                    FireTrait(def, Trait.CounterWrestler);
                }
                Shift(def, gain); Shift(atk, -selfLoss);
                var type = move.IsBig && Roll() < Balance.ReversalChanceOnBigMiss ? MatchEventType.Reversal : MatchEventType.Counter;
                Emit(new MatchEvent { Type = MatchEventType.Interaction, Actor = atk, Target = def, MoveName = move.Name, HitFrame = move.HitFrame, Hit = false, Value = gain });
                Emit(new MatchEvent { Type = type, Actor = def, Target = atk, MoveName = move.Name, Value = gain });
                Turn(Other(atkTeam));
                ApplyDebt(atk, move, false);
                if (move.IsBig) _countered[atk] = move.Name;
                Unstamp();
                SeqAfter(RingPosition.Neutral, -1, false);
            }
            RecordTickWinner(tickWinnerTeam);
            AdvanceStructure(tickWinnerTeam, forced);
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

        /// <summary>
        /// Starting-trait picks that change what a landed hit costs the defender (Brute Force, Juggernaut,
        /// Mic Worker). Pure arithmetic: no rolls, so matches without these traits replay exactly as before.
        /// </summary>
        double StartingTraitLoss(int atk, int def, MoveDef move, double gain, double loss)
        {
            if (move.Kind == MoveKind.Taunt)
            {
                if (_w[atk].Has(Trait.MicWorker))
                {
                    loss = gain * Balance.DefenderLossFraction * Balance.MicWorkerTauntLossFraction;
                    FireTrait(atk, Trait.MicWorker);
                }
                return loss;
            }
            if (move.Stat == MoveStat.Power && _w[atk].Has(Trait.BruteForce)) { loss *= Balance.BruteForceLossMultiplier; FireTrait(atk, Trait.BruteForce); }
            if (_w[def].Has(Trait.Juggernaut) && _m[def] >= _m[atk]) { loss *= Balance.JuggernautTakeMultiplier; FireTrait(def, Trait.Juggernaut); }
            return loss;
        }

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
            EmitNearFall(atk, def, move.Name, Balance.CountTwo, finisher: false);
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
            if (move.IsBig && move.Kind != MoveKind.Taunt && _w[atk].Has(Trait.Daredevil)) { g *= Balance.DaredevilBigGainMultiplier; FireTrait(atk, Trait.Daredevil); }
            // Selling: after the heat, the worked-over wrestler's offense carries less (the arm, the leg, the back).
            if (_beat >= MatchBeat.Comeback) g *= 1 - Math.Min(PartCap(Other(TeamOf(atk)), Balance.BodyPartSellMax), _partDamage[atk] * Balance.BodyPartSellPerPoint);
            return Clamp(Math.Round(g), Balance.MomentumShiftMin, Balance.MomentumShiftMax);
        }

        /// <summary>
        /// Weighted pick from the archetype's moves (regular + chain links), scaled by the beat's row of the
        /// phase move-mix table (Balance.PhaseMoveMix) or the hope-spot mix, the tier's early-strike style,
        /// selling debt and tactics. One roll.
        /// </summary>
        MoveDef PickMove(int atk, int team, bool hopeSpot)
        {
            var arch = _w[atk].Archetype;
            var mix = hopeSpot ? Balance.HopeSpotMoveMix : Balance.PhaseMoveMix[(int)_beat];
            bool combo = _comboLeft > 0 && team == _comebackTeam && _beat == MatchBeat.Comeback;
            var regular = MoveCatalog.Weights(arch);
            var chain = MoveCatalog.ChainWeights(arch);
            int n = regular.Length + chain.Length;
            var w = new double[n];
            var sig = MoveCatalog.Signature(arch);
            double total = 0;
            for (int i = 0; i < n; i++)
            {
                var mv = i < regular.Length ? MoveCatalog.Regular[i] : MoveCatalog.ChainLinks[i - regular.Length];
                double x = (i < regular.Length ? regular[i] : chain[i - regular.Length]) * KindMultiplier(mix, mv, hopeSpot);
                if (mv.IsBig) x *= mix.Big;
                if (_beat == MatchBeat.Comeback && mv == sig) x *= Balance.ComebackSignatureMultiplier;
                if (combo && mv.Kind != MoveKind.Strike) x = 0;                                   // the fire-up flurry
                if (_debt > Balance.DebtRestHoldTrigger && mv.Kind == MoveKind.RestHold) x *= Balance.DebtRestHoldWeightMultiplier; // sell the damage
                if (_tactics[team] == Tactics.Aggressive && mv.IsBig) x *= 1.5;
                if (_tactics[team] == Tactics.Defensive && mv.Kind == MoveKind.RestHold) x *= 1.8;
                x *= Freshness(atk, mv) * ChoiceWeight(atk, team, mv) * StyleLean(atk, mv);
                if (Desperate(team)) x *= mv.Kind == MoveKind.RestHold || mv.Kind == MoveKind.Taunt ? 0 : mv.IsBig ? Balance.IronManUrgencyBigMoves : 1; // no time to waste
                if (HotRun(team) && !HotMove(mv)) x = 0;
                w[i] = x; total += x;
            }
            if (combo) _comboLeft--;
            double r = Roll() * total;
            for (int i = 0; i < n; i++)
            {
                r -= w[i];
                if (r <= 0 && w[i] > 0) return i < regular.Length ? MoveCatalog.Regular[i] : MoveCatalog.ChainLinks[i - regular.Length];
            }
            for (int i = n - 1; i >= 0; i--) if (w[i] > 0) return i < regular.Length ? MoveCatalog.Regular[i] : MoveCatalog.ChainLinks[i - regular.Length];
            return MoveCatalog.Punch;
        }

        double KindMultiplier(MoveMix mix, MoveDef mv, bool hopeSpot)
        {
            switch (mv.Kind)
            {
                case MoveKind.Strike:
                    if (hopeSpot) return mix.Strike;
                    if (_beat == MatchBeat.FeelingOut) return _style.EarlyStrikeMultiplier;
                    if (_beat == MatchBeat.Shine) return mix.Strike * _style.ShineStrikeMultiplier;
                    return mix.Strike;
                case MoveKind.RestHold: return mix.RestHold;
                case MoveKind.Slam: return mix.Slam;
                case MoveKind.Aerial: return mix.Aerial;
                case MoveKind.Taunt: return mix.Taunt;
                case MoveKind.Chain: return mix.Chain;
                default: return 1.0;
            }
        }

        // ------------------------------------------------------------------ near-falls and finishers

        /// <summary>
        /// A cover after a big hit. Rationed by the billing's cap; escalating counts: a clear two in the late heat,
        /// a two then 2.9s in the near-fall stretch. None in the opening, and none in the comeback before its
        /// signature (that cover is rolled in ResolveRegular).
        /// </summary>
        bool TryNearFall(int atk, int def, MoveDef move)
        {
            if (TryDesperateCover(atk, def, move)) return true;
            if (!move.IsBig || _nearFalls >= NearFallsAllowed) return false;
            bool owed = LateNearFallsOwed && LateStretch;
            if (_tick - _lastNearFallTick < (owed ? Math.Min(Balance.NearFallOwedCooldownTicks, _style.NearFallCooldownTicks) : _style.NearFallCooldownTicks)) return false;
            double chance; string count;
            switch (_beat)
            {
                case MatchBeat.Heat:
                    // The controller's first cover after a big move: leaves room for the comeback peak and the stretch.
                    if (FallTick < _targetTicks * _shape.HeatNearFallFrom || TeamOf(atk) != _heatTeam || _nearFalls + 2 >= _nearFallCap) return false;
                    chance = Balance.NearFallChance; count = Balance.CountTwo;
                    break;
                case MatchBeat.NearFall:
                case MatchBeat.Finish:
                    chance = Balance.NearFallChanceStretch * (FallTick >= _targetTicks ? 1.5 : 1.0);
                    if (owed) chance = Balance.NearFallChanceOwed;
                    count = _stretchNearFalls > 0 ? Balance.CountClose : Balance.CountTwo;
                    break;
                default: return false;
            }
            if (!owed && _m[atk] < Balance.NearFallMomentumThreshold) return false;
            if (Roll() >= chance) return false;
            if (TrySurprisePin(atk, def, move)) return true;
            EmitNearFall(atk, def, move.Name, count, finisher: false);
            return true;
        }

        /// <summary>Detail of a Pin that didn't need the finisher.</summary>
        public const string SurprisePin = "surprise";

        /// <summary>The cover after a big move that nobody saw coming: this one is the three. Same rules as a finisher (after the
        /// tease, out of a turn, never early), only in a one-fall match, and rare in a main event.</summary>
        bool TrySurprisePin(int atk, int def, MoveDef move)
        {
            int team = TeamOf(atk);
            if (_cfg.Tutorial || Falls || !_teaseDone || _outside || FallTick < _minTicks || LateNearFallsOwed) return false;
            if (_beat < MatchBeat.NearFall || _tick - _lastTurnTick[team] > Balance.FinishAfterTurnTicks) return false;
            if (Roll() >= Balance.SurprisePinChance[(int)_result.Billing]) return false;
            Pop(1.0);
            EndMatch(team, atk, def, FinishType.Pinfall, move.Name, BodyPart.None, forced: false, surprise: true);
            return true;
        }

        /// <summary>A hope spot's quick roll-up for a one-count (once a match, only while it leaves room in the cap).</summary>
        bool TryHopeSpotRollUp(int atkTeam, int atk, int def, MoveDef move)
        {
            if (!_hopeActive || atkTeam == _heatTeam || _rollUpUsed || _cfg.Tier == 0 || _nearFalls + 2 >= _nearFallCap) return false;
            if (_tick - _lastNearFallTick < _style.NearFallCooldownTicks) return false;
            if (Roll() >= Balance.HopeSpotRollUpChance) return false;
            _rollUpUsed = true;
            EmitNearFall(atk, def, move.Name, Balance.CountOne, finisher: false);
            return true;
        }

        /// <summary>NearFall + Kickout with the count in Detail ("1", "2", "2.9"); counts toward the cap.</summary>
        void EmitNearFall(int atk, int def, string moveName, string count, bool finisher, string kickoutDetail = null)
        {
            if (!finisher && _beat >= MatchBeat.NearFall && Due(MatchSurprise.AtOne))
            {
                count = Balance.CountOne;
                Shift(def, Balance.DefiantKickoutGain);
                Surprised(def, atk, SurpriseAtOne, move: moveName);
                Turn(TeamOf(def));
            }
            _nearFalls++;
            if (_beat >= MatchBeat.NearFall) _stretchNearFalls++;
            if (LateStretch) _lateNearFalls++;
            _lastNearFallTick = _tick; _nearFallWindow = Balance.NearFallWindowTicks;
            Pop(count == Balance.CountOne ? Balance.CrowdNearFallLevelOne : count == Balance.CountTwo ? Balance.CrowdNearFallLevelTwo : Balance.CrowdNearFallLevelClose);
            if (!finisher) Shift(def, -Balance.NearFallDefenderDrop);
            Emit(new MatchEvent { Type = MatchEventType.NearFall, Actor = atk, Target = def, MoveName = moveName, Value = finisher ? 1 : 0, Detail = count });
            if (!finisher && _w[atk].Has(Trait.GlassCannon)) FireTrait(atk, Trait.GlassCannon);
            Shift(def, Balance.KickoutMomentumGain);
            if (finisher) Shift(atk, -Balance.KickoutAttackerDrop);
            Emit(new MatchEvent { Type = MatchEventType.Kickout, Actor = def, Target = atk, Value = finisher ? 1 : 0, Detail = kickoutDetail ?? count });
        }

        int FinishWindowStart => (int)(_targetTicks * _shape.Stretch);

        /// <summary>A main event still short of the near-falls its last stretch promises.</summary>
        bool LateNearFallsOwed => _result.Billing == MatchBilling.MainEvent && !Falls && !_cfg.Tutorial
            && _lateNearFalls < Balance.MainEventLateNearFalls && FallTick <= _targetTicks + Balance.NearFallOwedOverrunTicks;

        /// <summary>The part of a main event that has to deliver them (it starts this late so they are not all spent before the end).</summary>
        bool LateStretch => _beat >= MatchBeat.NearFall && FallTick >= _targetTicks * _shape.LateStretch;

        /// <summary>Near-falls that may be used now: a main event keeps the ones it owes its last stretch.</summary>
        int NearFallsAllowed => LateNearFallsOwed && !LateStretch ? _nearFallCap - Balance.MainEventLateNearFalls : _nearFallCap;

        /// <summary>Momentum needed to attempt a finisher. Drops past the target length (fatigue: someone has to go home).</summary>
        double FinisherThreshold => FallTick <= _targetTicks ? Balance.FinisherMomentumThreshold
            : Math.Max(Balance.FinisherThresholdFloor, Balance.FinisherMomentumThreshold - (FallTick - _targetTicks) * Balance.FinisherThresholdFatiguePerTick);

        /// <summary>May the defender kick out of (or reach the ropes in) this finisher? Rationed: tier style, cap, once per pair.</summary>
        bool CanKickOutOfFinisher(int atk, int def) =>
            !_style.ProtectedFinisher && _finisherKickoutsUsed < _style.FinisherKickoutsMax
            && _nearFalls < _nearFallCap && !_finisherKickouts.Contains(PairKey(atk, def));

        /// <summary>
        /// Finishers only come in the near-fall stretch (or past the target length). In most
        /// matches the first attempt is a tease (always blocked or escaped). After it, or without one, an attempt must come straight out of the
        /// team's reversal, cut-off or counter (within FinishAfterTurnTicks), and before MinMatchTicks only if a
        /// kickout is still allowed (nothing ends a match early).
        /// </summary>
        bool TryFinisher(int atkTeam, int atk, int def)
        {
            // every near-fall is used up: the match has peaked, so go home rather than trade moves with nothing at stake
            bool spent = _teaseDone && FallTick >= _minTicks && (_nearFalls >= _nearFallCap || (_lateNearFalls >= Balance.MainEventLateNearFalls && _result.Billing == MatchBilling.MainEvent));
            bool urgent = Desperate(atkTeam); // he throws it the moment he can, whatever the story was doing
            if (_m[atk] <= FinisherThreshold - (urgent ? Balance.IronManUrgencyThreshold : 0)) return false;
            if (_beat < MatchBeat.NearFall && FallTick <= _targetTicks && !urgent) return false;
            if (_teaseDone)
            {
                if (_tick - _lastFailedFinisherTick < Balance.FinisherBreatherTicks && !urgent) return false;
                if (LateNearFallsOwed && (_firstMayWin || !CanKickOutOfFinisher(atk, def))) return false;
                if (_tick - _lastTurnTick[atkTeam] > Balance.FinishAfterTurnTicks && !urgent) return false;
                if (FallTick < _minTicks && !urgent && (_firstMayWin || !CanKickOutOfFinisher(atk, def))) return false;
            }
            double chance = FallTick >= FinishWindowStart ? Balance.FinisherChanceFinishWindow : Balance.FinisherChanceEarly;
            if (spent) chance = Math.Max(chance, Balance.FinisherChanceSpent);
            if (urgent) chance = Math.Max(chance, Balance.IronManUrgencyFinisherChance);
            if (FallTick > _targetTicks) chance += (FallTick - _targetTicks) * Balance.FinisherChanceFatiguePerTick;
            if (_tick <= _callFinishUntil[atkTeam]) chance += Balance.CallFinishChanceBonus;
            if (_tick <= _braceUntil[Other(atkTeam)]) chance *= Balance.BraceFinisherChanceMultiplier;
            if (atkTeam == _heatTeam) chance += Math.Min(PartCap(atkTeam, Balance.BodyPartAttemptMax), _partDamage[def] * Balance.BodyPartAttemptPerPoint);
            if (_w[def].Has(Trait.RingGeneral)) { chance *= 1 - Balance.RingGeneralFinisherChanceReduction; FireTrait(def, Trait.RingGeneral); }
            if (Roll() >= chance) return false;
            ExecuteFinisher(atkTeam, atk, def, forced: false);
            return true;
        }

        /// <summary>No tease yet this close to the 7:00 ceiling: the momentum leader goes for it and it's escaped.</summary>
        void ForcedTease()
        {
            int a = _legal[0], b = _legal[1];
            int atkTeam = _streakLen >= Balance.MaxConsecutiveTicks ? _streakSide : _m[a] >= _m[b] ? 0 : 1;
            ExecuteFinisher(atkTeam, _legal[atkTeam], _legal[Other(atkTeam)], forced: false);
        }

        /// <summary>The finish this attacker goes for: their own, or a hold on the body part they have worked (how readily depends on
        /// their style: a Technician nearly always, the others now and then). At every level.</summary>
        (string name, FinishType type, BodyPart part) FinishFor(int atk, int def)
        {
            var w = _w[atk];
            if (w.FinisherType == FinishType.Pinfall && !_cfg.Tutorial && !Hardcore
                && TeamOf(atk) == _heatTeam && _targetPart != BodyPart.None && _partDamage[def] >= Balance.SubmissionFinishMinDamage
                && (_shape.HoldFinish || Roll() < _styles[atk].HoldFinish + HabitHoldFinish(atk)))
                return (SubmissionName(_targetPart, _w[def].FinisherName), FinishType.Submission, _targetPart);
            return (w.FinisherName, w.FinisherType, TeamOf(atk) == _heatTeam ? _targetPart : BodyPart.None);
        }

        /// <summary>The hold for a worked body part, never the finisher of the one caught in it.</summary>
        static string SubmissionName(BodyPart p, string theirs)
        {
            string Pick(string first, string other) => first == theirs ? other : first;
            switch (p)
            {
                case BodyPart.Arm: return Pick("Cross Armbreaker", "Juji Armbar");
                case BodyPart.Leg: return Pick("Ankle Lock", "Figure Four");
                case BodyPart.Back: return Pick("Boston Crab", "Half Crab");
                default: return Pick("Crossface", "Sleeper Hold");
            }
        }

        void ExecuteFinisher(int atkTeam, int atk, int def, bool forced, bool scripted = false)
        {
            if (_outside) ReturnAll(); // pins and submissions only ever happen in the ring
            var (name, ftype, part) = FinishFor(atk, def);
            bool stolen = Due(MatchSurprise.Stolen) && _teaseDone && !forced && !_cfg.IsTag && _w[def].FinisherName != _w[atk].FinisherName;
            if (stolen) (name, ftype, part) = (_w[def].FinisherName, _w[def].FinisherType, BodyPart.None);
            Emit(new MatchEvent { Type = MatchEventType.Move, Actor = atk, Target = def, MoveName = MoveCatalog.FinisherMoveId, HitFrame = MoveCatalog.Finisher.HitFrame, Hit = true, Detail = name });

            // he won with it last time: tonight it is seen coming
            bool scouted = _pick.Scouted && !_scoutedDone && !forced && !stolen && atkTeam == _cfg.LastWinnerTeam && name == _cfg.LastFinishName;
            _scoutedDone |= scouted;
            if (stolen) Surprised(atk, def, SurpriseStolen, move: name);
            bool clean = _firstMayWin && !forced; // the first attempt of a match without a tease: countered, or it is over.
            // Both men counter it equally often: a tease mostly cost the stronger man his first try, so without one the odds must not tip his way.
            _firstMayWin = false;
            if (!forced && (!_teaseDone || scouted))
            {
                // Rule of three, part one: in a match with a tease the first finisher attempt is always blocked or escaped.
                _teaseDone = true; _result.FinisherTeases++;
                SpoilFinisher(atkTeam, atk, def);
                Emit(new MatchEvent { Type = MatchEventType.FinisherTease, Actor = atk, Target = def, MoveName = name, Detail = TeaseFlavour(def) });
                if (scouted) Beat(def, atk, BeatScouted);
                Pop(Balance.CrowdPopFinisherTease);
                Turn(Other(atkTeam));
                RecordTickWinner(Other(atkTeam));
                return;
            }

            if (!forced && !stolen)
            {
                double edge = CapEdge(_w[def].StatAverage - _w[atk].StatAverage, _cap);
                double pCounter = Balance.FinisherCounterBase + _edgeScale * edge * (clean ? 0.0 : 2.0) + BreakerBias(Other(atkTeam)) + CornerCounterBias(atkTeam);
                if (Desperate(atkTeam)) pCounter += Balance.IronManUrgencyCounter; // rushed, and seen coming
                if (atkTeam == _heatTeam) pCounter -= Math.Min(PartCap(atkTeam, Balance.BodyPartCounterMax), _partDamage[def] * Balance.BodyPartCounterPerPoint);
                if (Roll() < pCounter)
                {
                    SpoilFinisher(atkTeam, atk, def);
                    Emit(new MatchEvent { Type = MatchEventType.Reversal, Actor = def, Target = atk, MoveName = name, Detail = "finisher countered" });
                    Turn(Other(atkTeam));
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
                    Emit(new MatchEvent { Type = MatchEventType.DoubleTeam, Actor = atk, Target = def, MoveName = "Double-Team " + name });
                }
            }

            if (Hardcore) HardcoreFinisher(atk, def);
            double drop = Balance.FinisherDefenderDrop * (_w[def].Has(Trait.GlassCannon) ? Balance.GlassCannonTakeMultiplier : 1.0);
            Shift(def, -drop);
            ApplyDebt(atk, MoveCatalog.Finisher, true);
            Pop(1.0);
            Emit(new MatchEvent { Type = MatchEventType.Interaction, Actor = atk, Target = def, MoveName = MoveCatalog.FinisherMoveId, HitFrame = MoveCatalog.Finisher.HitFrame, Hit = true, Value = drop, BodyPart = part });
            Emit(new MatchEvent { Type = MatchEventType.Finisher, Actor = atk, Target = def, MoveName = name, Value = drop, BodyPart = part });
            if (_w[atk].Has(Trait.GlassCannon)) FireTrait(atk, Trait.GlassCannon);

            double threshold = Balance.PinThreshold + pinBonus;
            if (FallTick > FinishWindowStart) threshold += (FallTick - FinishWindowStart) * Balance.PinThresholdFatiguePerTick;
            if (atkTeam == _heatTeam) threshold += Math.Min(PartCap(atkTeam, Balance.BodyPartPinMax), _partDamage[def] * Balance.BodyPartPinPerPoint);
            double baseThreshold = threshold;
            bool subSpecialist = ftype == FinishType.Submission && _w[atk].Has(Trait.SubmissionSpecialist);
            if (subSpecialist) threshold += Balance.SubmissionSpecialistThresholdBonus;
            double ironWillThreshold = threshold;
            if (_w[def].Has(Trait.IronWill)) ironWillThreshold -= Balance.IronWillPinThresholdReduction;
            bool tooEarly = (Balance.NoPinsBeforeMinTicks && FallTick < _minTicks) || (LateNearFallsOwed && !clean && CanKickOutOfFinisher(atk, def));
            bool canKickOut = CanKickOutOfFinisher(atk, def) && !clean;
            // A landed finisher wins unless the defender is still strong AND a kickout is still in the budget
            // (protected finishers, the near-fall cap and "the first after a 2.9 wins" all end the match).
            bool pins = forced || (!tooEarly && (_m[def] < ironWillThreshold || !canKickOut));

            if (subSpecialist && !forced)
                FireTrait(atk, Trait.SubmissionSpecialist, mattered: pins && !tooEarly && _m[def] >= baseThreshold - (_w[def].Has(Trait.IronWill) ? Balance.IronWillPinThresholdReduction : 0) && canKickOut);
            // no save on a double-team finish: both of the other side's men are already busy
            if (pins && !forced && !scripted && pinBonus == 0 && TryPinSave(atkTeam, atk, def, ftype, name)) return;
            if (pins && !forced && ftype == FinishType.Pinfall && Due(MatchSurprise.LimbGives) && _nearFalls < _nearFallCap + 1 && FallTick < _maxTicks - 12 && WorkedPart(atk) != BodyPart.None)
            {
                // it was over: the finisher landed clean, and then the leg (the arm, the back) would not carry him to the cover
                Surprised(atk, def, SurpriseLimb, part: WorkedPart(atk), move: name);
                pins = false;
            }
            if (pins)
            {
                if (_fallsWon[atkTeam] + 1 < FallsToWin)
                {
                    ScoreFall(atkTeam, atk, def, ftype, name, part);
                    return;
                }
                EndMatch(atkTeam, atk, def, ftype, name, part, forced && !scripted);
                _result.TutorialScripted = scripted;
                RecordTickWinner(atkTeam);
                return;
            }

            // Kickout: the 2.9.
            if (!tooEarly && _w[def].Has(Trait.IronWill) && _m[def] < threshold) FireTrait(def, Trait.IronWill, mattered: true);
            _finisherKickouts.Add(PairKey(atk, def));
            _finisherKickoutsUsed++;
            _lastFailedFinisherTick = _tick;
            EmitNearFall(atk, def, name, Balance.CountClose, finisher: true, kickoutDetail: ftype == FinishType.Submission ? "ropes" : Balance.CountClose);
            Turn(Other(atkTeam));
            RecordTickWinner(Other(atkTeam));
        }

        bool _saveTried;
        public const string PinSaveCutOff = "cutoff";

        /// <summary>A finish that would have ended a tag match (or a fall of it): once a match the partner may run in.
        /// True = he broke it up and the match goes on. Only tag matches roll, so singles replay as before.</summary>
        bool TryPinSave(int atkTeam, int atk, int def, FinishType ft, string finishName)
        {
            if (!_cfg.IsTag || _saveTried || Roll() >= Balance.PinSaveChance) return false;
            _saveTried = true;
            int saver = PartnerOf(def), stopper = PartnerOf(atk);
            bool stopped = Roll() < Balance.PinSaveCutOffChance;
            Emit(new MatchEvent { Type = MatchEventType.PinSave, Actor = saver, Target = atk, Value = stopper, MoveName = finishName,
                                  Detail = stopped ? PinSaveCutOff : ft == FinishType.Submission ? "submission" : "pin" });
            Pop(Balance.CrowdNearFallLevelClose);
            if (stopped) return false;
            _lastFailedFinisherTick = _tick;
            _lastNearFallTick = _tick; _nearFallWindow = Balance.NearFallWindowTicks;
            Shift(def, Balance.KickoutMomentumGain);
            Shift(atk, -Balance.KickoutAttackerDrop);
            // the tick is still the attacker's (their finisher landed); the pinned man has to earn the next turn himself
            RecordTickWinner(atkTeam);
            return true;
        }

        static int PartnerOf(int slot) => slot ^ 1; // 0<->1, 2<->3

        /// <summary>The finisher's Move event becomes a whiff; the defender surges.</summary>
        void SpoilFinisher(int atkTeam, int atk, int def)
        {
            _lastFailedFinisherTick = _tick;
            _result.Events[_result.Events.Count - 1].Hit = false;
            OnMove?.Invoke(MoveCatalog.FinisherMoveId, MoveCatalog.Finisher.HitFrame);
            Shift(def, Balance.FinisherCounterSwing); Shift(atk, -Balance.FinisherCounterSwing);
            Emit(new MatchEvent { Type = MatchEventType.Interaction, Actor = atk, Target = def, MoveName = MoveCatalog.FinisherMoveId, HitFrame = MoveCatalog.Finisher.HitFrame, Hit = false });
            SeqFinisherBlock(atk, def);
        }

        string TeaseFlavour(int def)
        {
            var w = _w[def];
            if (w.Archetype == Archetype.Technician) return "countered";
            return w.Speed >= w.Power ? "escaped" : "blocked";
        }

        void ForceFinish()
        {
            // 7:00 ceiling: no draws. Whoever has more momentum hits the finisher.
            int a = _legal[0], b = _legal[1];
            int team = _m[a] > _m[b] ? 0 : _m[b] > _m[a] ? 1 : (Roll() < 0.5 ? 0 : 1);
            if (Falls && !CanWinTick(team)) team = Other(team);
            if (_outside) ReturnAll();
            ExecuteFinisher(team, _legal[team], _legal[Other(team)], forced: true);
        }

        void EndMatch(int team, int winner, int loser, FinishType ft, string finishName, BodyPart part, bool forced, bool surprise = false)
        {
            _over = true;
            _result.FinishName = finishName; _result.SurpriseFinish = surprise;
            _result.Falls[team] = ++_fallsWon[team];
            _result.WinningTeam = team; _result.WinnerSlot = winner; _result.LoserSlot = loser;
            _result.FinishType = ft; _result.Ticks = _tick; _result.DurationSeconds = _tick * Balance.SecondsPerTick;
            _result.ForcedFinish = forced;
            _result.FinalSellingDebt = _debt;
            var pin = new MatchEvent { Type = MatchEventTypes.EndOf(ft), Actor = winner, Target = loser, MoveName = finishName,
                                       Detail = surprise ? SurprisePin : _finisherKickouts.Contains(PairKey(winner, loser)) ? "callback" : "", BodyPart = part };
            Emit(pin);
            OnPin?.Invoke(pin);
        }

        // ------------------------------------------------------------------ tags

        int _hotTeam = -1, _hotRun;

        /// <summary>The man off a hot tag gets his run: the next few moves are his, and they are not holds.</summary>
        bool HotRun(int team) => _hotRun > 0 && team == _hotTeam;

        static bool HotMove(MoveDef m) => m.Kind != MoveKind.RestHold && m.Kind != MoveKind.Taunt
            && m != MoveCatalog.SideHeadlock && m != MoveCatalog.Wristlock && m != MoveCatalog.Waistlock;

        bool TryTag()
        {
            int first = Roll() < 0.5 ? 0 : 1;
            for (int k = 0; k < 2; k++)
            {
                int team = k == 0 ? first : Other(first);
                int legal = _legal[team];
                if (_tick - _lastTagTick[team] < Balance.MinTicksBetweenTags || _beat == MatchBeat.FeelingOut || _exchangeOn || !CanWinTick(team) || Isolated(team)) continue;
                // The heat cuts the wrestler in peril off from his corner: the only way out is the hot tag (TagStoryTick).
                if (_beat == MatchBeat.Heat && team != _heatTeam) continue;
                double seek = _cfg.Strategy[team] == TagStrategy.SaveHotTag ? Balance.SaveHotTagSeekMomentum : Balance.TagSeekMomentum;
                // In the heat the controllers make quick tags to keep a fresh man on the one in peril.
                bool quickTag = _beat == MatchBeat.Heat && team == _heatTeam;
                // Both corners get used: the shining team swaps once, and the side in control tags early in its heat.
                bool shineTag = _beat == MatchBeat.Shine && team == _shineTeam && !_teamTagged[team];
                bool dueTag = quickTag && !_teamTagged[team] && FallTick >= HeatMark(Balance.TagHeelTagAt);
                if (_m[legal] >= seek && !quickTag && !shineTag) continue;
                double chem = team == 0 ? _chemistry0 : _chemistry1;
                double chance = dueTag ? 1.0
                              : shineTag && _m[legal] >= seek ? Balance.TagShineChance
                              : quickTag && _m[legal] >= seek ? Balance.HeatQuickTagChance
                              : Balance.TagChanceBase + chem * Balance.TagChancePerChemistry
                              + (_cfg.Strategy[team] == TagStrategy.StartStrong ? Balance.StartStrongTagChanceBonus : 0);
                if (Roll() >= chance) continue;
                DoTag(team, hot: false);
                return true;
            }
            return false;
        }

        void DoTag(int team, bool hot)
        {
            int legal = _legal[team];
            int partner = team == 0 ? 1 - legal : 5 - legal; // 0<->1, 2<->3
            _legal[team] = partner; _lastTagTick[team] = _tick; _teamTagged[team] = true;
            Emit(new MatchEvent { Type = MatchEventType.Tag, Actor = legal, Target = partner });
            OnMove?.Invoke("Tag", 0);
            SetLocation(legal, RingLocation.Apron, "tag");
            SetLocation(partner, RingLocation.InRing, "tag");
            if (hot)
            {
                _hotDone = true; _hotTeam = team; _hotRun = _hotFails ? 0 : Balance.HotTagRunMoves;
                if (!_hotFails) Shift(partner, Balance.HotTagSurge);
                Pop(1.0);
                Emit(new MatchEvent { Type = MatchEventType.HotTag, Actor = partner, Target = legal, Value = Balance.HotTagSurge, Detail = _hotFails ? HotTagStopped : "" });
                if (_w[partner].Has(Trait.Mentor) || _w[legal].Has(Trait.Mentor)) FireTrait(_w[partner].Has(Trait.Mentor) ? partner : legal, Trait.Mentor);
                if (_hotFails)
                {
                    // Now and then they are ready for him: the fresh man is cut off too, and the fire-up has to be earned.
                    _hotFailTick = _tick;
                    CutOff(Other(team), "hot tag");
                }
                else
                {
                    FireUp(team); // the tag-team comeback: the hot tag IS the fire-up
                    if (_secondSpell) { _isoTeam = Other(team); _isoStart = _tick; }
                }
            }
            RecordTickWinner(team);
        }

        // The tag story: the side that shone is cut off from its corner, is stopped short of the tag one to three
        // times, then makes the hot tag. How it goes is rolled at the cut-off, so no two matches read the same: the
        // hot tag may come late or be snuffed out, and sometimes the other side gets cut off in turn.
        /// <summary>HotTag event Detail when the fresh man is cut off before he can turn the match.</summary>
        public const string HotTagStopped = "stopped";
        static readonly string[] TagCutReasons = { "drag", "apron", "referee", "hold" };

        readonly bool[] _teamTagged = new bool[2];
        int _heatStart, _nearTags, _nearTagPlan, _reasonsUsed, _hotFailTick, _isoTeam = -1, _isoStart;
        bool _hotDone, _hotLate, _hotFails, _secondSpell, _isoCut;

        void PlanTagStory()
        {
            double r = Roll();
            _nearTagPlan = r < Balance.TagOneNearTagChance ? 1 : r < 1 - Balance.TagThreeNearTagChance ? 2 : 3;
            _hotLate = Roll() < Balance.TagHotLateChance;
            _hotFails = Roll() < Balance.TagHotFailChance;
            _secondSpell = Roll() < Balance.TagSecondSpellChance;
            _nearTags = 0; _hotDone = false; _isoTeam = -1; _isoCut = false;
        }

        /// <summary>When the hot tag comes: the comeback window (or later), and never before the heat has had its time.</summary>
        double HotTagAt => Math.Max(_targetTicks * (_hotLate ? Balance.TagLateHotFraction : Balance.ComebackStartFraction),
                                    _heatStart + _targetTicks * Balance.TagMinHeatFraction);

        /// <summary>A point <paramref name="f"/> of the way from the cut-off to the hot tag, in fall ticks.</summary>
        double HeatMark(double f) => _heatStart + (HotTagAt - _heatStart) * f;

        /// <summary>The other side's isolation spell after the hot tag: no tags for them while it runs.</summary>
        bool Isolated(int team) => team == _isoTeam && _tick - _isoStart < Balance.TagSecondSpellTicks;

        bool TagStoryTick()
        {
            if (_exchangeOn) return false;
            if (_isoTeam >= 0 && Isolated(_isoTeam) && !_isoCut && _tick - _isoStart >= Balance.TagSecondSpellTicks / 2 && CanWinTick(Other(_isoTeam)))
            {
                _isoCut = true;
                NearTag(_isoTeam, Other(_isoTeam), 1);
                return true;
            }
            if (_beat != MatchBeat.Heat || _hotDone) return false;
            int heel = _heatTeam, face = Other(heel);
            if (_nearTags < _nearTagPlan && FallTick >= HeatMark(Balance.TagNearTagsAt[_nearTagPlan - 1][_nearTags]) && CanWinTick(heel))
            {
                NearTag(face, heel, ++_nearTags);
                return true;
            }
            if (FallTick >= HotTagAt && CanWinTick(face)) { DoTag(face, hot: true); return true; }
            return false;
        }

        /// <summary>The man in peril goes for his corner and is stopped: how, is in Detail (never the same way twice running).</summary>
        void NearTag(int face, int heel, int number)
        {
            int victim = _legal[face], by = _legal[heel];
            if (_reasonsUsed == (1 << TagCutReasons.Length) - 1) _reasonsUsed = 0;
            int pick = _rng.Next(TagCutReasons.Length);
            while ((_reasonsUsed & (1 << pick)) != 0) pick = (pick + 1) % TagCutReasons.Length;
            _reasonsUsed |= 1 << pick;
            if (_hopeActive) { _hopeActive = false; _lastHopeEnd = _tick; }
            _pos = RingPosition.Neutral; _posCtrl = -1; _exOpen = false;
            Shift(by, Balance.TagNearTagShift); Shift(victim, -Balance.TagNearTagShift);
            Emit(new MatchEvent { Type = MatchEventType.NearTag, Actor = victim, Target = by, Value = number, Detail = TagCutReasons[pick] });
            Pop(Balance.CrowdPopNearTag);
            Turn(heel);
            RecordTickWinner(heel);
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
        // back in together, weighted to counts 7-9 and forced at Balance.OutsideCountMax. The rare match that does
        // end in a count-out is scripted in MatchSimulator.Irregular.cs. No finishers, near-falls, pins or tags happen while outside.

        /// <summary>A hardcore match spills to the floor in the first exchanges, whatever the move.</summary>
        bool OpeningBrawlDue => Hardcore && _outsideSeqs == 0 && _tick >= Balance.HardcoreBrawlTick;

        /// <param name="u">A uniform [0,1) draw for the decision (the rescaled hit roll; no extra RNG draw).</param>
        void TryRollOut(int atk, int def, MoveDef move, double u)
        {
            if (_cfg.Tutorial || _outside || _over) return;
            bool opener = OpeningBrawlDue;
            if (!opener && (!move.IsBig || _phase == Phase.Opening)) return;
            if (_nearFallWindow > 0 || _lastNearFallTick == _tick) return;
            if (FallTick >= FinishWindowStart || FallTick > _maxTicks - Balance.OutsideNoStartBeforeCeilingTicks) return;
            if (_outsideSeqs >= (Hardcore ? Balance.HardcoreOutsideMaxSequences : _cfg.Showdown ? Balance.OutsideMaxSequencesShowdown : Balance.OutsideMaxSequencesPerMatch)
                || _tick - _lastOutsideEnd < (Hardcore ? Balance.HardcoreOutsideCooldownTicks : Balance.OutsideCooldownTicks)) return;

            double p = Balance.OutsideRollOutChance * Balance.OutsideTierMultiplier[_cfg.Tier];
            if (_m[def] < Balance.OutsideLowMomentum) p *= Balance.OutsideLowMomentumMultiplier;
            if (_w[def].Stamina < Balance.OutsideLowStamina) p *= Balance.OutsideLowStaminaMultiplier;
            var style = _w[atk].Archetype;
            if (style == Archetype.Powerhouse || style == Archetype.Showman) p *= Balance.OutsideBrawlerMultiplier;
            else if (style == Archetype.Technician) p *= Balance.OutsideTechnicianMultiplier;
            if (_cfg.Stakes == Stakes.Grudge) p *= Balance.OutsideGrudgeMultiplier;
            if (Hardcore) p *= Balance.HardcoreOutsideMultiplier;
            if (_cfg.RivalryMeter >= Balance.OutsideHotRivalryMeter) p *= Balance.OutsideHotRivalryMultiplier;
            if (!Hardcore && _outsideSeqs > 0) p *= Balance.OutsideSecondTripMultiplier;
            if (!opener && u >= p) return;

            Shift(def, Balance.OutsideRollOutRecovery);
            RollOutOf(def, atk);
        }

        void RollOutOf(int def, int atk)
        {
            _outside = true; _count = 0; _outsider = def; _chaser = atk;
            _result.OutsideSequences = ++_outsideSeqs;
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
            if (!Hardcore && _outsideSeqs > 1) { SecondTripTick(); return; }

            var table = Hardcore ? Balance.HardcoreReturnChanceByCount : Balance.OutsideReturnChanceByCount; // hardcore lingers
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
                ApronSpot(forced);
            else
            {
                int team = OutsideInitiative(forced);
                int atk = _legal[team];
                var move = OutsideCatalog.FloorStrike; var type = MatchEventType.FloorBrawl; double hitBase = Balance.OutsideBrawlHitBase;
                if (FloorChair(atk, _legal[Other(team)])) { move = MoveCatalog.ChairShot; hitBase = Balance.OutsideBrawlHitBase; }
                else if (_count >= 2)
                {
                    double pb = Balance.OutsideBarricadeChance * (_w[atk].Archetype == Archetype.Powerhouse ? Balance.OutsideBarricadePowerhouseMultiplier : 1.0);
                    if (Roll() < pb) { move = OutsideCatalog.BarricadeWhip; type = MatchEventType.BarricadeWhip; hitBase = Balance.OutsideBarricadeHitBase; }
                }
                ResolveSpot(team, atk, _legal[Other(team)], move, type, hitBase, forced);
                if (move == MoveCatalog.ChairShot && _lastSpotHit) AfterHardcoreHit(atk, _legal[Other(team)], move);
            }
            if (returning) ReturnAll();
        }

        /// <summary>
        /// Back on the floor a second time: no brawl and no long count. Straight into a dive or the guard rail, then a fight on
        /// the apron on the way in.
        /// </summary>
        void SecondTripTick()
        {
            int o = _outsider, c = _chaser;
            bool forced = _streakLen >= Balance.MaxConsecutiveTicks;
            if (_count < Balance.OutsideSecondTripCount)
            {
                bool flies = _w[c].Archetype == Archetype.HighFlyer || _w[c].Speed >= Balance.OutsideDiveMinSpeed;
                if (flies && !forced) { ResolveSpot(TeamOf(c), c, o, OutsideCatalog.Plancha, MatchEventType.Dive, Balance.OutsideDiveHitBase, forced: false); return; }
                SetLocation(c, RingLocation.Floor, "follow");
                int side = OutsideInitiative(forced);
                ResolveSpot(side, _legal[side], _legal[Other(side)], OutsideCatalog.BarricadeWhip, MatchEventType.BarricadeWhip, Balance.OutsideBarricadeHitBase, forced);
                return;
            }
            ApronSpot(forced);
            ReturnAll();
        }

        void ApronSpot(bool forced)
        {
            for (int t = 0; t < 2; t++) { _loc[_legal[t]] = RingLocation.Apron; LocationChanged(_legal[t], "apron"); }
            int team = OutsideInitiative(forced);
            ResolveSpot(team, _legal[team], _legal[Other(team)], OutsideCatalog.ApronSuplex, MatchEventType.ApronSpot, Balance.OutsideApronHitBase, forced);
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
        void ResolveSpot(int atkTeam, int atk, int def, MoveDef move, MatchEventType type, double hitBase, bool forced, string detail = "")
        {
            double edge = CapEdge(Stat(_w[atk], move.Stat) - _w[def].Toughness, _cap);
            double pHit = hitBase + _edgeScale * edge * 2.0 + BreakerBias(atkTeam);
            bool hit = forced || Roll() < pHit;
            _lastSpotHit = hit;
            Emit(new MatchEvent { Type = MatchEventType.Move, Actor = atk, Target = def, MoveName = move.Name, HitFrame = move.HitFrame, Hit = hit });
            OnMove?.Invoke(move.Name, move.HitFrame);

            double value;
            if (hit)
            {
                value = MomentumGain(atk, def, move);
                double loss = value * Balance.DefenderLossFraction * (_w[def].Has(Trait.GlassCannon) ? Balance.GlassCannonTakeMultiplier : 1.0);
                loss = StartingTraitLoss(atk, def, move, value, loss);
                Shift(atk, value); Shift(def, -loss);
            }
            else
            {
                value = Clamp(Math.Round(move.Value * Balance.CounterGainFraction), Balance.MomentumShiftMin, Balance.MomentumShiftMax);
                Shift(def, value); Shift(atk, -value * 0.5);
                if (type == MatchEventType.Dive) Shift(atk, -Balance.OutsideDiveMissSelfDamage);
            }
            if (type == MatchEventType.Dive) { _loc[atk] = RingLocation.Floor; LocationChanged(atk, "dive"); }
            OutsideEvent(new MatchEvent { Type = type, Actor = atk, Target = def, MoveName = move.Name, HitFrame = move.HitFrame, Hit = hit, Value = value, Detail = detail });
            if (Balance.OutsideBigSpotsPopCrowd && type != MatchEventType.FloorBrawl && (hit || type == MatchEventType.Dive)) Pop(1.0);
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
                ReturnOne(s, s == first ? second : first, _count >= Balance.CommentaryBeatCountFrom ? "beat the count" : "");
            }
            _outside = false; _count = 0; _outsider = -1; _chaser = -1; _lastOutsideEnd = _tick;
        }

        void ReturnOne(int slot, int other, string detail)
        {
            _loc[slot] = RingLocation.InRing;
            OutsideEvent(new MatchEvent { Type = MatchEventType.ReturnToRing, Actor = slot, Target = other, Value = _count, Detail = detail });
            LocationChanged(slot, "return");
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

        int _winnerTick = -1;

        void RecordTickWinner(int team)
        {
            // The 7:00 ceiling can finish a match on a tick that already had its winner: one tick counts once.
            if (_over && _winnerTick == _tick) return;
            _winnerTick = _tick;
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
            double proximity = Proximity();
            CurrentCrowd = CrowdIntensityModel.Compute(_cfg.Tier, volatility, proximity, _cfg.RivalryMeter / 100.0);
            _result.CrowdSeries.Add(CurrentCrowd);
            Emit(new MatchEvent { Type = MatchEventType.CrowdIntensity, Value = CurrentCrowd });
            OnCrowdIntensity?.Invoke(CurrentCrowd);
        }

        /// <summary>Phase is the coarse view of the beat (see MatchBeat); NearFallWindow while a near-fall plays out.</summary>
        void UpdatePhase()
        {
            Phase p;
            if (_beat <= MatchBeat.Shine) p = Phase.Opening;
            else if (_nearFallWindow > 0) p = Phase.NearFallWindow;
            else if (_beat >= MatchBeat.NearFall) p = Phase.FinishWindow;
            else if (_beat == MatchBeat.Comeback) p = Phase.Comeback;
            else p = Phase.Control;
            if (p != _phase)
            {
                _phase = p;
                Emit(new MatchEvent { Type = MatchEventType.PhaseChange, Detail = p.ToString() });
            }
        }

        // ------------------------------------------------------------------ interventions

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
            SeqStamp(e);
            if (e.Type == MatchEventType.Move && e.Actor >= 0 && e.Actor < 4) RememberMove(e.Actor, e.MoveName);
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
                case MatchEventType.TimeLimit:
                case MatchEventType.CountOut:
                case MatchEventType.Disqualification:
                    Emit(new MatchEvent { Type = MatchEventType.MatchEnd, Actor = e.Actor, Target = e.Target, Value = _result.WinningTeam });
                    OnMatchEnd?.Invoke(_result);
                    break;
            }
        }
    }
}
