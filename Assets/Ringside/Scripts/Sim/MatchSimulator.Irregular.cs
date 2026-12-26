using System;

namespace Ringside.Sim
{
    /// <summary>
    /// The rare finishes that are not a pin or a submission: a man counted out on the floor, or a man who swings a chair and
    /// is disqualified. They change HOW a match ends, never WHO wins: when a match is picked for one, the same match is run
    /// to its normal end first, and the scripted finish goes to the same winner at about the same time. The pick has its own
    /// dice, so every other match replays exactly as before. Numbers and the off switch: Balance.Irregular.cs.
    /// </summary>
    public sealed partial class MatchSimulator
    {
        const int IrregularSalt = 0x2C0A7D;

        FinishType? _irregular;      // the finish this match is heading for (null = a normal one)
        int _irregularFrom, _irregularStep = -1, _irregularWinner;

        /// <summary>Plain singles matches only: a title, a grudge or a big night is never settled on a technicality.</summary>
        public static bool MayEndIrregularly(MatchConfig c) =>
            Balance.IrregularFinishes && !c.CleanFinish && !c.Tutorial && !c.IsTag && !c.CareerMomentFlag
            && c.Stipulation == MatchStipulation.Standard && c.Stakes != Stakes.Title && c.Stakes != Stakes.Grudge && c.Stakes != Stakes.TournamentLate;

        /// <summary>Is this the one? Known before the bell.</summary>
        internal static bool WillEndIrregularly(MatchConfig c, out Random dice)
        {
            dice = new Random(c.Seed ^ IrregularSalt);
            return MayEndIrregularly(c) && dice.NextDouble() < Balance.IrregularFinishChance;
        }

        /// <summary>At the bell, once the scheduled interventions are known.</summary>
        void PlanIrregularFinish()
        {
            if (!WillEndIrregularly(_cfg, out var dice)) return;
            bool chair = dice.NextDouble() < Balance.DisqualificationShare;

            var plain = _cfg.WithSeed(_cfg.Seed);
            plain.CleanFinish = true;
            var twin = new MatchSimulator(plain, _pick);
            twin._scheduled.AddRange(_scheduled);
            var end = twin.RunToEnd();

            _irregularWinner = end.WinningTeam;
            // the player's man (slot 0) never picks up a chair unasked: when he loses this way he is counted out
            _irregular = chair && end.WinningTeam == 0 ? FinishType.Disqualification : FinishType.CountOut;
            _irregularFrom = end.Ticks - (_irregular == FinishType.CountOut ? Balance.CountOutLeadTicks : Balance.DisqualificationLeadTicks);
        }

        /// <summary>One tick of the scripted finish. False = not yet (or not this match): wrestle on.</summary>
        bool IrregularTick()
        {
            if (_irregular == null) return false;
            if (_irregularStep < 0 && !CanStartIrregular()) return false;
            _irregularStep++;
            int w = _legal[_irregularWinner], l = _legal[Other(_irregularWinner)];
            if (_irregular == FinishType.CountOut) CountOutTick(w, l); else DisqualificationTick(w, l);
            return true;
        }

        bool CanStartIrregular()
        {
            int first = _irregular == FinishType.CountOut ? _irregularWinner : Other(_irregularWinner);
            int length = _irregular == FinishType.CountOut ? Balance.CountOutLimit : 2; // ticks after this one
            return _tick >= _irregularFrom && FallTick + length >= _minTicks && _beat >= MatchBeat.Comeback && !_outside && !_exchangeOn && _nearFallWindow == 0
                && FallTick + length < _maxTicks
                && !(_streakSide == first && _streakLen > Balance.MaxConsecutiveTicks - 3);
        }

        /// <summary>He is knocked out of the ring, they fight on the floor, and only one of them gets back in.</summary>
        void CountOutTick(int w, int l)
        {
            if (_irregularStep == 0) { IrregularHit(w, l, BigShot(w)); RollOutOf(l, w); return; }

            LeftOutsideTick(w, l, _irregularStep);
            if (_count >= Balance.CountOutLimit) EndMatch(_irregularWinner, w, l, FinishType.CountOut, "", BodyPart.None, forced: false);
        }

        /// <summary>One count of a man being left on the floor: a short fight out there, then the other man goes back in alone.</summary>
        void LeftOutsideTick(int w, int l, int count)
        {
            _count = count;
            _result.MaxRefCount = Math.Max(_result.MaxRefCount, _count);
            bool alone = _count > Balance.CountOutReturnAt;
            Emit(new MatchEvent { Type = MatchEventType.RefCount, Actor = alone ? l : -1, Value = _count, Detail = alone ? CountedAlone : "" });
            OnRefCount?.Invoke(_count);
            if (_count == 1) { _loc[w] = RingLocation.Floor; LocationChanged(w, "follow"); }

            if (_count < Balance.CountOutReturnAt)
            {
                if (_count == 2) FloorShot(l, w, whip: false); // he fights back once
                else FloorShot(w, l, whip: _count == Balance.CountOutReturnAt - 1);
            }
            else if (_count == Balance.CountOutReturnAt) ReturnOne(w, l, CountedAlone);
        }

        /// <summary>Detail of the whip that leaves him lying there, of the other man's return, and of each RefCount (Actor = the man
        /// down) from then on.</summary>
        public const string CountedAlone = "alone";

        /// <summary>He is losing and he loses his head: a big shot, out for a chair, and the referee sees all of it.</summary>
        void DisqualificationTick(int w, int l)
        {
            switch (_irregularStep)
            {
                case 0: IrregularHit(l, w, BigShot(l)); break;
                case 1:
                    Emit(new MatchEvent { Type = MatchEventType.Weapon, Actor = l, Target = w, Detail = "fetch" });
                    IrregularHit(l, w, MoveCatalog.Taunt);
                    break;
                default:
                    Emit(new MatchEvent { Type = MatchEventType.Weapon, Actor = l, Target = w, Detail = "chair" });
                    IrregularHit(l, w, MoveCatalog.ChairShot);
                    Pop(1.0);
                    EndMatch(_irregularWinner, w, l, FinishType.Disqualification, "", BodyPart.None, forced: false);
                    break;
            }
        }

        MoveDef BigShot(int slot) => _w[slot].Speed > _w[slot].Power ? MoveCatalog.Dropkick : MoveCatalog.Clothesline;

        /// <summary>A landed move that is part of the script: the same events and bookkeeping as any other hit.</summary>
        void IrregularHit(int atk, int def, MoveDef move)
        {
            bool taunt = move.Kind == MoveKind.Taunt;
            _exOpen = false;
            OpenLink();
            Stamp(RingPosition.Neutral, taunt ? RingPosition.Neutral : RingPosition.Down, taunt ? -1 : TeamOf(atk));
            Emit(new MatchEvent { Type = MatchEventType.Move, Actor = atk, Target = def, MoveName = move.Name, HitFrame = move.HitFrame, Hit = true });
            OnMove?.Invoke(move.Name, move.HitFrame);
            double gain = MomentumGain(atk, def, move);
            Shift(atk, gain);
            if (!taunt) Shift(def, -gain * Balance.DefenderLossFraction);
            Emit(new MatchEvent { Type = MatchEventType.Interaction, Actor = atk, Target = def, MoveName = move.Name, HitFrame = move.HitFrame, Hit = true, Value = gain });
            ApplyDebt(atk, move, true);
            Unstamp();
            _exOpen = false;
            RecordTickWinner(TeamOf(atk));
        }

        void FloorShot(int atk, int def, bool whip) =>
            ResolveSpot(TeamOf(atk), atk, def, whip ? OutsideCatalog.BarricadeWhip : OutsideCatalog.FloorStrike,
                        whip ? MatchEventType.BarricadeWhip : MatchEventType.FloorBrawl, 1.0, forced: true, detail: whip ? CountedAlone : "");
    }
}
