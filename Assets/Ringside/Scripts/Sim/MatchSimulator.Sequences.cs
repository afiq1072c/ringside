using System;
using System.Collections.Generic;

namespace Ringside.Sim
{
    /// <summary>
    /// Sequential wrestling (docs/sequential_wrestling_research.md): exchanges as chains of links through ring
    /// positions, named counters (and counters of counters, capped by beat), chain recipes, mirror sequences, quick
    /// strikes, finisher blocks and callbacks. Numbers in Balance.Sequences.cs, tables in SequenceCatalog.
    ///
    /// Every tick still has ONE tick winner and ONE Interaction event (the move that finally landed), so the log-
    /// rebuilt tick winners, the selling-debt mirror and the streak guarantee are unchanged. A countered link reads
    /// Move(attempt, miss) → Move(counter, CounterOf, Depth 1) [→ Move(counter of the counter, Depth 2) ...] →
    /// Interaction(the last counter, hit) → Counter event per depth.
    /// </summary>
    public sealed partial class MatchSimulator
    {
        // ------------------------------------------------------------------ state
        RingPosition _pos = RingPosition.Neutral;
        int _posCtrl = -1;              // team in control of _pos (-1 = nobody)
        int _seqTick = -99, _seqMark;   // last tick a regular exchange link was played; event count at its end
        bool _exOpen; int _exId, _exLink;
        RecipeDef _recipe; int _recStep, _recATeam;
        // feeling-out chain
        RingPosition _chainPos = RingPosition.Tied;
        RecipeDef _chainRecipe; int _chainRecStep, _chainRecATeam;
        bool _chainStandoff;
        int[] _quickLeft;
        readonly string[] _countered = new string[4];

        // stamping: Move / Interaction / Counter events emitted while _stampOn carry the exchange context
        bool _stampOn; RingPosition _stFrom, _stTo; int _stCtrlTeam = -1, _stRecipe; bool _stMirror, _stEnds;

        /// <summary>Position the pair is in (for the presentation and tests).</summary>
        public RingPosition Position => _pos;

        void SeqStamp(MatchEvent e)
        {
            if (!_stampOn) return;
            switch (e.Type)
            {
                case MatchEventType.Move: case MatchEventType.Interaction: case MatchEventType.Counter: case MatchEventType.Reversal: break;
                default: return;
            }
            e.Exchange = _exId; e.Link = Math.Max(0, _exLink - 1);
            e.From = _stFrom; e.To = _stTo;
            e.Controller = _stCtrlTeam >= 0 ? _legal[_stCtrlTeam] : -1;
            e.Recipe = _stRecipe; e.Mirror = _stMirror; e.EndsExchange = _stEnds;
        }

        void Stamp(RingPosition from, RingPosition to, int ctrlTeam, int recipe = 0, bool mirror = false)
        {
            _stampOn = true; _stFrom = from; _stTo = to; _stCtrlTeam = ctrlTeam; _stRecipe = recipe; _stMirror = mirror;
            _stEnds = to == RingPosition.Neutral || to == RingPosition.Down;
        }

        void Unstamp() => _stampOn = false;

        /// <summary>Mark the events of this tick's link as ending the exchange (a cover, a roll-out).</summary>
        void MarkEnds(int fromIndex)
        {
            for (int i = fromIndex; i < _result.Events.Count; i++) if (_result.Events[i].Exchange == _exId) _result.Events[i].EndsExchange = true;
        }

        int QuickLeft(int slot)
        {
            if (_quickLeft == null)
            {
                _quickLeft = new int[4];
                for (int s = 0; s < 4; s++)
                {
                    if (_w[s] == null) continue;
                    int h = 0; foreach (char c in _w[s].Name ?? "") h = (h * 31 + c) & 0x7fffffff;
                    _quickLeft[s] = Balance.SeqQuickStrikesMin + h % Balance.SeqQuickStrikesSpan;
                }
            }
            return _quickLeft[slot];
        }

        // ------------------------------------------------------------------ exchange flow

        /// <summary>Start of a regular tick: the exchange continues only if last tick was one of its links and nothing
        /// (a cover, a cut-off, a fire-up, a tag, a hope spot) broke it since.</summary>
        void SeqSync()
        {
            bool broken = _seqTick != _tick - 1;
            for (int i = _seqMark; !broken && i < _result.Events.Count; i++)
            {
                switch (_result.Events[i].Type)
                {
                    // momentum swinging to the man already on top (his move WAS the cut-off) doesn't break his sequence
                    case MatchEventType.CutOff: case MatchEventType.FireUp: case MatchEventType.HopeSpot:
                        int who = _result.Events[i].Actor;
                        broken = _posCtrl < 0 || who < 0 || TeamOf(who) != _posCtrl; break;
                    case MatchEventType.FightingSpirit:
                    case MatchEventType.NearFall: case MatchEventType.FinisherTease: case MatchEventType.Finisher: case MatchEventType.Tag:
                    case MatchEventType.HotTag: case MatchEventType.RollOut: case MatchEventType.StrikeExchange:
                        broken = true; break;
                }
            }
            if (broken) SeqReset();
        }

        void SeqReset()
        {
            _pos = RingPosition.Neutral; _posCtrl = -1; _exOpen = false;
            _recipe = null;
        }

        /// <summary>The man in control of a set-up position (the other running the ropes, stuck in the corner or caught in a
        /// hold) acts next, so a gut kick or a waistlock always pays off unless the other man counters it.</summary>
        bool SeqTransit(out int team)
        {
            team = _posCtrl;
            return _posCtrl >= 0 && _pos != RingPosition.Neutral && _pos != RingPosition.Down && _pos != RingPosition.Tied;
        }

        double SeqInitiativeBias(int team)
        {
            if (_pos == RingPosition.Neutral || _posCtrl < 0) return 0;
            return team == _posCtrl ? Balance.SeqControlBias : -Balance.SeqControlBias;
        }

        void OpenLink()
        {
            if (!_exOpen) { _exOpen = true; _exId++; _exLink = 0; _result.Exchanges++; }
            _exLink++; _result.ExchangeLinks++;
        }

        /// <summary>After a link: the pair is in <paramref name="leaves"/>, controlled by <paramref name="ctrlTeam"/>.</summary>
        void SeqAfter(RingPosition leaves, int ctrlTeam, bool covered)
        {
            _seqTick = _tick;
            _seqMark = _result.Events.Count;
            if (covered || leaves == RingPosition.Neutral) { _pos = RingPosition.Neutral; _posCtrl = -1; _exOpen = false; return; }
            if (leaves == RingPosition.Down)
            {
                // A knockdown ends the exchange; the man standing may follow up on the mat (a new exchange from Down).
                if (_recipe != null) { _pos = RingPosition.Down; _posCtrl = ctrlTeam; return; } // the recipe carries on from the mat
                _exOpen = false;
                if (Roll() < Balance.SeqDownFollowChance * (ctrlTeam >= 0 ? _styles[_legal[ctrlTeam]].MatWork : 1.0)) { _pos = RingPosition.Down; _posCtrl = ctrlTeam; }
                else { _pos = RingPosition.Neutral; _posCtrl = -1; }
                return;
            }
            _pos = leaves; _posCtrl = ctrlTeam;
        }

        static RingPosition DefaultLeaves(MoveDef m, RingPosition from)
        {
            var l = SequenceCatalog.Link(m, from) ?? SequenceCatalog.Link(m, RingPosition.Neutral);
            if (l != null) return l.Leaves;
            // standalone chain moves still end where the move itself puts them: a throw on the mat, a wristlock held on
            if (m == MoveCatalog.ArmDrag || m == MoveCatalog.HipToss || m == MoveCatalog.ShoulderBlock) return RingPosition.Down;
            if (m == MoveCatalog.Wristlock) return RingPosition.Wristlock;
            return m.IsBig || m.Kind == MoveKind.Slam || m.Kind == MoveKind.Aerial || m.Kind == MoveKind.Finisher ? RingPosition.Down : RingPosition.Neutral;
        }

        static int ArchIndex(WrestlerSnapshot w) => (int)w.Archetype;

        bool StrikeOnly(int team) => team == _comebackTeam && _beat == MatchBeat.Comeback;

        /// <summary>
        /// The link the attacker plays from the current position (null = a standalone move from PickMove). A free
        /// attacker opens an exchange with a positional opener (headlock, whip, gut kick) some of the time; the man in
        /// control keeps working the position, enders only once the exchange is long enough.
        /// </summary>
        LinkDef PickSeqLink(int atk, int team, bool hopeSpot)
        {
            if (_pos != RingPosition.Neutral && _posCtrl != team) { _pos = RingPosition.Neutral; _posCtrl = -1; _exOpen = false; } // he escaped
            bool opener = _pos == RingPosition.Neutral;
            if (opener && Roll() >= Balance.SeqOpenerChance * _styles[atk].SetUps) return null;
            var mix = hopeSpot ? Balance.HopeSpotMoveMix : Balance.PhaseMoveMix[(int)_beat];
            bool combo = _comboLeft > 0 && team == _comebackTeam && _beat == MatchBeat.Comeback;
            bool endersOnly = _exOpen && _exLink >= Balance.SeqMaxLinks;
            var list = SequenceCatalog.From(_pos);
            int ai = ArchIndex(_w[atk]);
            double total = 0, fresh = 0;
            var w = new double[list.Count];
            for (int i = 0; i < list.Count; i++)
            {
                var l = list[i]; var mv = l.Move;
                if (l.MinBeat > _beat) continue;
                if (HotRun(team) && !HotMove(mv)) continue;
                if (opener && (l.Leaves == RingPosition.Neutral || l.Leaves == RingPosition.Down)) continue;
                // a strike flurry can't finish a hold, so it doesn't set one up (the corner has punches)
                if (opener && (combo || StrikeOnly(team)) && l.Leaves != RingPosition.Corner) continue;
                if (endersOnly && !l.Ender) continue;
                if ((combo || StrikeOnly(team)) && mv.Kind != MoveKind.Strike) continue;
                if (_beat >= MatchBeat.Comeback && mv.Kind == MoveKind.RestHold) continue; // no rest holds once the comeback starts
                if (mv.Kind == MoveKind.RestHold && Desperate(team)) continue; // iron man: no time for holds
                double x = l.W[ai] * SetUpMultiplier(mv, KindMultiplier(mix, mv, hopeSpot)) * Freshness(atk, mv) * ChoiceWeight(atk, team, mv) * StyleLean(atk, mv);
                if (mv.IsBig) x *= mix.Big;
                if (_debt > Balance.DebtRestHoldTrigger && mv.Kind == MoveKind.RestHold) x *= Balance.DebtRestHoldWeightMultiplier;
                w[i] = x; total += x; fresh += x / UsedUp(atk, mv);
            }
            if (opener && total > 0 && total < fresh * Balance.WornOutShare && Roll() >= total / (fresh * Balance.WornOutShare)) return null; // he has opened with them all: a move of its own instead
            if (total <= 0)
            {
                if (!opener) { _pos = RingPosition.Neutral; _posCtrl = -1; _exOpen = false; }
                return null;
            }
            if (combo) _comboLeft--;
            double r = Roll() * total;
            for (int i = 0; i < list.Count; i++) { r -= w[i]; if (r <= 0 && w[i] > 0) return list[i]; }
            for (int i = list.Count - 1; i >= 0; i--) if (w[i] > 0) return list[i];
            return null;
        }

        // ------------------------------------------------------------------ variety

        /// <summary>The whips and the waistlock stay on the menu when the beat has dropped chain wrestling; without them the
        /// gut kick is the only way into a late-match sequence and it is all anyone does.</summary>
        static double SetUpMultiplier(MoveDef mv, double mix)
        {
            if (mv == MoveCatalog.IrishWhip || mv == MoveCatalog.CornerWhip || mv == MoveCatalog.Waistlock) return Math.Max(mix, Balance.SeqSetUpFloor);
            if (mv == MoveCatalog.GutKick) return Math.Min(mix, Balance.SeqGutKickCeiling);
            return mix;
        }

        readonly string[] _lastMoveBy = new string[4];
        readonly string[] _recentMoves = new string[3];
        int _recentAt;

        void RememberMove(int slot, string move)
        {
            _lastMoveBy[slot] = move;
            _usedBy[slot].TryGetValue(move, out int used);
            _usedBy[slot][move] = used + 1;
            _recentMoves[_recentAt] = move; _recentAt = (_recentAt + 1) % _recentMoves.Length;
        }

        /// <summary>Weight scale that keeps a man from doing the same thing over and over.</summary>
        double Freshness(int slot, MoveDef mv)
        {
            double used = UsedUp(slot, mv);
            if (_lastMoveBy[slot] == mv.Name) return used * Balance.RepeatOwnMoveWeight;
            return used * (Array.IndexOf(_recentMoves, mv.Name) >= 0 ? Balance.RepeatRecentMoveWeight : 1.0);
        }

        readonly Dictionary<string, int>[] _usedBy = { new Dictionary<string, int>(), new Dictionary<string, int>(), new Dictionary<string, int>(), new Dictionary<string, int>() };

        /// <summary>Every time he has done a move in this match makes the next one less likely.</summary>
        double UsedUp(int slot, MoveDef mv)
        {
            if (!_usedBy[slot].TryGetValue(mv.Name, out int n)) return 1.0;
            return Math.Max(Balance.RepeatMatchFloor, Math.Pow(Balance.RepeatMatchWeight, n));
        }

        // ------------------------------------------------------------------ counters

        /// <summary>A planned counter chain: who counters, with what, and where it leaves the pair.</summary>
        sealed class CounterPlan
        {
            public readonly List<int> Slots = new List<int>();
            public readonly List<MoveDef> Moves = new List<MoveDef>();
            public RingPosition Leaves = RingPosition.Neutral;
            public int CtrlTeam = -1;
            public bool Quick;
            public int Depth => Moves.Count;
        }

        CounterDef PickCounterRow(MoveDef against, int counterer, bool chain)
        {
            var rows = SequenceCatalog.CountersFor(against);
            if (rows.Count == 0) return null;
            int ai = ArchIndex(_w[counterer]);
            bool strikeOnly = StrikeOnly(TeamOf(counterer));
            double total = 0, fresh = 0;
            var w = new double[rows.Count];
            for (int i = 0; i < rows.Count; i++)
            {
                var c = rows[i];
                if (c.MinBeat > _beat || (chain && !c.Chain)) continue;
                if (!chain && _beat == MatchBeat.FeelingOut && c.Counter.IsBig) continue;
                if (strikeOnly && c.Counter.Kind != MoveKind.Strike) continue;
                double x = c.W[ai] * StyleLean(counterer, c.Counter);
                fresh += x; w[i] = x * UsedUp(counterer, c.Counter); total += w[i];
            }
            if (total <= 0) return null;
            double r = Roll() * Math.Max(total, fresh * Balance.WornOutShare); // he has used them all: a plain block instead
            for (int i = 0; i < rows.Count; i++) { r -= w[i]; if (r <= 0 && w[i] > 0) return rows[i]; }
            return null;
        }

        /// <summary>Plan how the defender cuts <paramref name="move"/> off (empty plan = the generic counter).</summary>
        CounterPlan PlanCounter(int atk, int def, MoveDef move, bool chain)
        {
            var plan = new CounterPlan();
            int cap = chain ? 1 : Balance.SeqCounterDepthCap[(int)_beat];
            // The quick strike (superkick, V-trigger knee) out of nowhere: only in the near-fall stretch, a few per match.
            if (!chain && _beat >= MatchBeat.NearFall && move.IsBig && QuickLeft(def) > 0 && Roll() < Balance.SeqQuickStrikeChance)
            {
                var q = SequenceCatalog.QuickStrikeFor(_w[def]);
                plan.Slots.Add(def); plan.Moves.Add(q); plan.Leaves = RingPosition.Down; plan.CtrlTeam = TeamOf(def); plan.Quick = true;
            }
            else
            {
                if (Roll() >= Balance.SeqNamedCounterChance) return plan;
                var row = PickCounterRow(move, def, chain);
                if (row == null) return plan;
                plan.Slots.Add(def); plan.Moves.Add(row.Counter); plan.Leaves = row.Leaves;
                plan.CtrlTeam = row.CountererControls ? TeamOf(def) : TeamOf(atk);
            }
            // Counters of counters (the near-fall stretch allows the deepest chains).
            while (plan.Depth < cap)
            {
                int c = plan.Slots[plan.Depth - 1], o = c == def ? atk : def;
                if (!CanWinTick(TeamOf(o))) break;
                var row = PickCounterRow(plan.Moves[plan.Depth - 1], o, chain);
                if (row == null) break;
                double p = Balance.SeqCounterChainChance + _edgeScale * CapEdge(Stat(_w[o], row.Stat) - Stat(_w[c], row.Stat), _cap);
                if (Roll() >= p) break;
                plan.Slots.Add(o); plan.Moves.Add(row.Counter); plan.Leaves = row.Leaves;
                plan.CtrlTeam = row.CountererControls ? TeamOf(o) : TeamOf(c);
            }
            return plan;
        }

        /// <summary>Plan of a scripted recipe step: the defender counters with <paramref name="c1"/>, the attacker maybe with <paramref name="c2"/>.</summary>
        CounterPlan ScriptedPlan(int atk, int def, MoveDef move, MoveDef c1, MoveDef c2)
        {
            var plan = new CounterPlan();
            var r1 = SequenceCatalog.Counter(move, c1);
            plan.Slots.Add(def); plan.Moves.Add(c1);
            plan.Leaves = r1?.Leaves ?? RingPosition.Neutral;
            plan.CtrlTeam = r1 == null || r1.CountererControls ? TeamOf(def) : TeamOf(atk);
            if (c2 != null)
            {
                var r2 = SequenceCatalog.Counter(c1, c2);
                plan.Slots.Add(atk); plan.Moves.Add(c2);
                plan.Leaves = r2?.Leaves ?? RingPosition.Neutral;
                plan.CtrlTeam = r2 == null || r2.CountererControls ? TeamOf(atk) : TeamOf(def);
            }
            return plan;
        }

        /// <summary>
        /// Emit the counter chain after the attempt's Move: one Move per counter, ONE Interaction for the move that
        /// finally landed, a Counter (or Reversal) event per depth. Returns the slot that landed it.
        /// </summary>
        int EmitCounterChain(int atk, int def, MoveDef move, CounterPlan plan, bool chain)
        {
            double gain = Clamp(Math.Round(move.Value * Balance.CounterGainFraction), Balance.MomentumShiftMin, Balance.MomentumShiftMax);
            MoveDef prev = move;
            for (int i = 0; i < plan.Depth; i++)
            {
                int c = plan.Slots[i], o = c == def ? atk : def;
                var m = plan.Moves[i];
                Emit(new MatchEvent { Type = MatchEventType.Move, Actor = c, Target = o, MoveName = m.Name, HitFrame = m.HitFrame, Hit = true,
                                      CounterOf = prev.Name, Depth = i + 1, Detail = plan.Quick && i == 0 ? "quick strike" : "" });
                OnMove?.Invoke(m.Name, m.HitFrame);
                prev = m;
            }
            int lander = plan.Slots[plan.Depth - 1], other = lander == def ? atk : def;
            var landed = plan.Moves[plan.Depth - 1];
            Shift(lander, gain); Shift(other, -gain * 0.5);
            Emit(new MatchEvent { Type = MatchEventType.Interaction, Actor = lander, Target = other, MoveName = landed.Name, HitFrame = landed.HitFrame, Hit = true, Value = gain });
            prev = move;
            for (int i = 0; i < plan.Depth; i++)
            {
                int c = plan.Slots[i], o = c == def ? atk : def;
                var type = !chain && prev.IsBig && i == 0 && Roll() < Balance.ReversalChanceOnBigMiss ? MatchEventType.Reversal : MatchEventType.Counter;
                Emit(new MatchEvent { Type = type, Actor = c, Target = o, MoveName = prev.Name, Value = gain, Depth = i + 1, CounterOf = plan.Moves[i].Name,
                                      Detail = chain ? "chain" : plan.Quick && i == 0 ? "quick strike" : "" });
                Turn(TeamOf(c));
                prev = plan.Moves[i];
            }
            ApplyDebt(lander, landed, true);
            if (move.IsBig) _countered[atk] = move.Name;
            _result.NamedCounters += plan.Depth;
            if (plan.Depth >= 2) _result.CounterChains++;
            if (plan.Depth > _result.MaxCounterDepth) _result.MaxCounterDepth = plan.Depth;
            if (plan.Quick) { _result.QuickStrikes++; _quickLeft[def]--; }
            return lander;
        }

        // ------------------------------------------------------------------ regular exchange: hooks for ResolveRegular

        /// <summary>The landed link's state change (the regular hit path).</summary>
        void SeqHitDone(int atkTeam, RingPosition leaves, bool covered, int linkStart)
        {
            if (covered) MarkEnds(linkStart);
            Unstamp();
            SeqAfter(leaves, atkTeam, covered);
        }

        // ------------------------------------------------------------------ chain recipes (regular beats)

        /// <summary>One of the known sequences for this moment, weighted by the style of the man who leads it (null = none of them is his).</summary>
        RecipeDef PickRecipe(WrestlerStyle style, bool chain)
        {
            double total = 0;
            foreach (var r in SequenceCatalog.Recipes) if (r.Chain == chain && (chain || r.AllowedIn(_beat))) total += style.RecipeWeight(r.Id);
            double roll = Roll() * total;
            RecipeDef last = null;
            foreach (var r in SequenceCatalog.Recipes)
            {
                double w = r.Chain == chain && (chain || r.AllowedIn(_beat)) ? style.RecipeWeight(r.Id) : 0;
                if (w <= 0) continue;
                last = r;
                roll -= w;
                if (roll <= 0) break;
            }
            return last;
        }

        /// <summary>Plays the current (or a new) chain recipe step as this tick. False = no recipe this tick.</summary>
        bool RecipeTick(bool forced)
        {
            if (_recipe == null)
            {
                if (forced || _pos != RingPosition.Neutral || _hopeActive || _beat == MatchBeat.FeelingOut || _beat == MatchBeat.Comeback || _exchangeOn) return false;
                int a = _legal[0], b = _legal[1];
                if (Roll() >= Balance.SeqRecipeChance * (_styles[a].Sequences + _styles[b].Sequences) / 2) return false;
                // Who comes out on top is still a stat-weighted roll (the recipe only decides HOW).
                double pA = 0.5 + _edgeScale * Balance.InitiativeSpeedWeight * CapEdge(_w[a].Speed - _w[b].Speed, _cap)
                            + BreakerBias(0) + TutorialBias(0) + StructureInitiativeBias(0);
                int top = Roll() < pA ? 0 : 1;
                var pick = PickRecipe(_styles[_legal[top]], chain: false); // the man who comes out on top: his kind of sequence
                if (pick == null) return false;
                _recipe = pick; _recStep = 0; _recATeam = pick.WinnerIsA ? top : Other(top);
                _result.RecipesStarted++;
                if (pick.Mirror) _result.MirrorSequences++;
            }
            var st = _recipe.Steps[_recStep];
            int actTeam = st.AActs ? _recATeam : Other(_recATeam);
            int depth = st.Counter2 != null ? 2 : st.Counter != null ? 1 : 0;
            int winTeam = depth == 1 ? Other(actTeam) : actTeam;
            if (!CanWinTick(winTeam) || (StrikeOnly(actTeam) && st.Move.Kind != MoveKind.Strike))
            {
                SeqReset();
                return false; // the streak guarantee wins over the script: back to a regular tick
            }
            if (_recStep == 0) _exOpen = false;
            int atk = _legal[actTeam], def = _legal[Other(actTeam)];
            RingPosition from = _pos;
            bool last = _recStep == _recipe.Steps.Length - 1;
            OpenLink();
            int linkStart = _result.Events.Count;
            bool covered = false;
            RingPosition leaves; int ctrl;
            if (depth == 0)
            {
                leaves = DefaultLeaves(st.Move, from); ctrl = actTeam;
                Stamp(from, last ? (leaves == RingPosition.Neutral || leaves == RingPosition.Down ? leaves : RingPosition.Neutral) : leaves, ctrl, _recipe.Id, _recipe.Mirror);
                if (!last) _stEnds = false;
                Emit(new MatchEvent { Type = MatchEventType.Move, Actor = atk, Target = def, MoveName = st.Move.Name, HitFrame = st.Move.HitFrame, Hit = true });
                OnMove?.Invoke(st.Move.Name, st.Move.HitFrame);
                double gain = MomentumGain(atk, def, st.Move);
                double loss = st.Move.Kind == MoveKind.Taunt ? 0 : gain * Balance.DefenderLossFraction;
                Shift(atk, gain); Shift(def, -loss);
                var part = WorkBodyPart(actTeam, def, st.Move);
                Emit(new MatchEvent { Type = MatchEventType.Interaction, Actor = atk, Target = def, MoveName = st.Move.Name, HitFrame = st.Move.HitFrame, Hit = true, Value = gain, BodyPart = part });
                ApplyDebt(atk, st.Move, true);
                if (last) covered = TryNearFall(atk, def, st.Move);
            }
            else
            {
                var plan = ScriptedPlan(atk, def, st.Move, st.Counter, st.Counter2);
                leaves = plan.Leaves; ctrl = plan.CtrlTeam;
                Stamp(from, leaves, ctrl, _recipe.Id, _recipe.Mirror);
                if (!last) _stEnds = false;
                Emit(new MatchEvent { Type = MatchEventType.Move, Actor = atk, Target = def, MoveName = st.Move.Name, HitFrame = st.Move.HitFrame, Hit = false });
                OnMove?.Invoke(st.Move.Name, st.Move.HitFrame);
                int lander = EmitCounterChain(atk, def, st.Move, plan, chain: false);
                if (last && _beat >= MatchBeat.NearFall) covered = TryNearFall(lander, lander == atk ? def : atk, plan.Moves[plan.Depth - 1]);
            }
            if (covered) MarkEnds(linkStart);
            Unstamp();
            _recStep++;
            if (last || covered)
            {
                if (last) _result.RecipesCompleted++;
                _recipe = null;
                SeqAfter(last ? leaves : RingPosition.Neutral, ctrl, covered);
                if (last) { _pos = RingPosition.Neutral; _posCtrl = -1; _exOpen = false; }
            }
            else SeqAfter(leaves, ctrl, false);
            RecordTickWinner(winTeam);
            AdvanceStructure(winTeam, false);
            return true;
        }

        // ------------------------------------------------------------------ feeling-out chains

        /// <summary>The lock-up opens the chain's exchange.</summary>
        void ChainStartStamp(int winTeam)
        {
            _exOpen = true; _exId++; _exLink = 1; _result.Exchanges++; _result.ExchangeLinks++;
            _chainPos = RingPosition.Tied;
            Stamp(RingPosition.Neutral, RingPosition.Tied, winTeam); _stEnds = false;
        }

        /// <summary>After the lock-up: maybe play a whole chain recipe (headlock / push off / drop-down / leapfrog / arm drag...).</summary>
        void ChainStart(int holder)
        {
            _chainPos = RingPosition.Tied; _chainRecipe = null; _chainStandoff = false;
            if (Roll() >= Balance.SeqChainRecipeChance * _styles[holder].Sequences) return;
            var pick = PickRecipe(_styles[holder], chain: true);
            if (pick == null) return;
            _chainRecipe = pick; _chainRecStep = 0;
            _chainRecATeam = pick.Steps[0].AActs ? TeamOf(holder) : Other(TeamOf(holder));
            _chainLinksLeft = pick.Steps.Length; _chainEndNext = false;
            _result.RecipesStarted++;
            if (pick.Mirror) { _result.MirrorSequences++; _chainStandoff = true; }
        }

        /// <summary>A recipe step in the chain. False = the streak guarantee forced the script off (a regular link plays).</summary>
        bool ChainRecipeTick(bool forced)
        {
            var r = _chainRecipe;
            var st = r.Steps[_chainRecStep];
            int actTeam = st.AActs ? _chainRecATeam : Other(_chainRecATeam);
            int winTeam = st.Counter != null && st.Counter2 == null ? Other(actTeam) : actTeam;
            if (!CanWinTick(winTeam)) { _chainRecipe = null; _chainStandoff = false; return false; }
            int atk = _legal[actTeam], def = _legal[Other(actTeam)];
            RingPosition from = _chainPos;
            _exLink++; _result.ExchangeLinks++;
            RingPosition leaves; int ctrl;
            if (st.Counter == null)
            {
                leaves = DefaultLeaves(st.Move, from); ctrl = actTeam;
                Stamp(from, leaves, ctrl, r.Id, r.Mirror); _stEnds = false;
                ChainHit(atk, def, st.Move, st.Move.Value);
                _holder = atk;
            }
            else
            {
                var plan = ScriptedPlan(atk, def, st.Move, st.Counter, st.Counter2);
                leaves = plan.Leaves; ctrl = plan.CtrlTeam;
                Stamp(from, leaves, ctrl, r.Id, r.Mirror); _stEnds = false;
                Emit(new MatchEvent { Type = MatchEventType.Move, Actor = atk, Target = def, MoveName = st.Move.Name, HitFrame = st.Move.HitFrame, Hit = false });
                OnMove?.Invoke(st.Move.Name, st.Move.HitFrame);
                EmitCounterChain(atk, def, st.Move, plan, chain: true);
                _holder = _legal[ctrl];
            }
            Unstamp();
            _chainPos = leaves == RingPosition.Neutral || leaves == RingPosition.Down ? RingPosition.Tied : leaves;
            if (++_chainRecStep >= r.Steps.Length) { _result.RecipesCompleted++; _chainRecipe = null; }
            if (--_chainLinksLeft <= 0) _chainEndNext = true;
            ChainTickWon(winTeam);
            return true;
        }

        /// <summary>The holder's chain link from the chain position (chain-legal links only).</summary>
        LinkDef PickChainSeqLink(int slot)
        {
            var list = SequenceCatalog.From(_chainPos);
            int ai = ArchIndex(_w[slot]);
            double total = 0;
            var w = new double[list.Count];
            for (int i = 0; i < list.Count; i++) if (list[i].Chain) { w[i] = list[i].W[ai] * StyleLean(slot, list[i].Move); total += w[i]; }
            if (total <= 0)
            {
                _chainPos = RingPosition.Tied;
                return PickChainSeqLink(slot);
            }
            double r = Roll() * total;
            for (int i = 0; i < list.Count; i++) { r -= w[i]; if (r <= 0 && w[i] > 0) return list[i]; }
            for (int i = list.Count - 1; i >= 0; i--) if (w[i] > 0) return list[i];
            return null;
        }

        // ------------------------------------------------------------------ finisher blocks

        /// <summary>The blocked finisher is answered by a named move: a quick strike late, else a duck or a switch behind.</summary>
        void SeqFinisherBlock(int atk, int def)
        {
            MoveDef m;
            bool quick = _beat >= MatchBeat.NearFall && QuickLeft(def) > 0 && _result.FinisherBlocks % 2 == 1;
            if (quick) { m = SequenceCatalog.QuickStrikeFor(_w[def]); _quickLeft[def]--; _result.QuickStrikes++; }
            else m = _w[def].Speed >= _w[def].Power ? MoveCatalog.Duck : MoveCatalog.Waistlock;
            _result.FinisherBlocks++;
            Emit(new MatchEvent { Type = MatchEventType.Move, Actor = def, Target = atk, MoveName = m.Name, HitFrame = m.HitFrame, Hit = true,
                                  CounterOf = MoveCatalog.FinisherMoveId, Depth = 1, Detail = quick ? "quick strike" : "finisher block" });
            OnMove?.Invoke(m.Name, m.HitFrame);
        }
    }
}
