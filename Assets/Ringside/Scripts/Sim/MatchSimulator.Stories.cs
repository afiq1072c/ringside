using System;

namespace Ringside.Sim
{
    /// <summary>
    /// Plays the story chosen in MatchStories: how many comebacks there are and what becomes of each, who jumps whom at the bell,
    /// and the one surprise a match may have. A plain match never comes through here.
    /// </summary>
    public sealed partial class MatchSimulator
    {
        readonly StoryPick _pick;
        readonly StoryShape _shape;
        int _act;
        bool _surpriseDone, _scoutedDone;
        int _scareStep = -1, _scareWinner;

        // ---- Detail of a StoryBeat (Actor does it to Target)
        public const string BeatHolds = "holds", BeatAmbush = "ambush", BeatRematch = "rematch", BeatScouted = "scouted", BeatSquash = "squash", BeatClinic = "clinic",
                            BeatSprint = "sprint", BeatLimb = "limb", BeatDomination = "domination", BeatWar = "war";
        // ---- Detail of a CutOff that a story adds
        /// <summary>The first comeback is crushed: there is a lot of match left.</summary>
        public const string CutFalseDawn = "false dawn";
        /// <summary>The man who came back takes over: the other one is in trouble now.</summary>
        public const string CutTakesOver = "takes over";
        // ---- Detail of a Surprise
        public const string SurpriseDoubleDown = "doubledown", SurpriseStolen = "stolen", SurpriseAtOne = "atone", SurpriseLimb = "limb",
                            SurpriseNine = "nine", SurpriseEarly = "early", SurpriseFlash = "flash";
        public const string FlashPinMove = "Roll-Up";

        public MatchStory Story => _pick.Story;

        /// <summary>The comeback under way (or the finish) is the real one, not one that will be crushed.</summary>
        public bool LastTurn => LastAct && !_shape.NoComeback;

        double ComebackFrom => _shape.Acts[_act].Start;
        double ComebackForcedAt => _shape.Acts[_act].Force;
        bool LastAct => _act >= _shape.Acts.Length - 1;
        /// <summary>From here this comeback can be stopped.</summary>
        double ComebackEnd => LastAct ? _shape.Stretch : _shape.Acts[_act].End;
        int HopeSpotsAllowed => _shape.HopeSpots >= 0 ? _shape.HopeSpots : _style.MaxHopeSpots;

        void Beat(int actor, int target, string what)
        {
            Emit(new MatchEvent { Type = MatchEventType.StoryBeat, Actor = actor, Target = target, Detail = what, MoveName = what == BeatRematch || what == BeatScouted ? _cfg.LastFinishName : "",
                                  BodyPart = what == BeatLimb ? _targetPart : BodyPart.None });
        }

        void Surprised(int actor, int target, string what, double value = 0, BodyPart part = BodyPart.None, string move = "")
        {
            _surpriseDone = true;
            _result.Surprise = _pick.Surprise;
            Emit(new MatchEvent { Type = MatchEventType.Surprise, Actor = actor, Target = target, Detail = what, Value = value, BodyPart = part, MoveName = move });
            Pop(Balance.CrowdPopSurprise);
        }

        bool Due(MatchSurprise s) => _pick.Surprise == s && !_surpriseDone;

        /// <summary>One tick that belongs to the story. False = wrestle on.</summary>
        bool StoryTick()
        {
            if (_pick.Story == MatchStory.Plain) return false;
            if (_tick == 1 && _pick.Story == MatchStory.Ambush) { AmbushTick(); return true; }
            if (_scareStep >= 0) { ScareTick(); return true; }
            if (_outside || _exchangeOn || _chainOpen || _nearFallWindow > 0) return false;
            double at = _targetTicks * _pick.SurpriseAt;
            if (Due(MatchSurprise.EarlyTry) && FallTick >= at && _beat <= MatchBeat.Heat && FallTick < at + 14) return EarlyTryTick();
            if (Due(MatchSurprise.DoubleDown) && FallTick >= at && _beat >= MatchBeat.Comeback && FallTick < _targetTicks) { DoubleDownTick(); return true; }
            if (Due(MatchSurprise.BackAtNine) && _outsideSeqs == 0 && FallTick >= at && _beat == MatchBeat.Heat && !_hopeActive && FallTick + 12 < _targetTicks * ComebackForcedAt && CanWinTick(_heatTeam) && _streakLen < Balance.MaxConsecutiveTicks - 3)
            {
                _scareWinner = _heatTeam;
                ScareTick();
                return true;
            }
            if (Due(MatchSurprise.FlashPin) && FallTick >= at && _beat == MatchBeat.Heat && _pick.Winner == Other(_heatTeam) && CanWinTick(_pick.Winner)) { FlashPinTick(); return true; }
            return false;
        }

        /// <summary>The story shows itself, once, on a quiet tick after it has become clear (for the booth).</summary>
        void SayStory()
        {
            if (_pick.Story == MatchStory.Plain || _over) return;
            if (_tick == Balance.StoryRematchLineTick && _cfg.LastWinnerTeam >= 0 && !string.IsNullOrEmpty(_cfg.LastFinishName))
                Beat(_legal[_cfg.LastWinnerTeam], _legal[Other(_cfg.LastWinnerTeam)], BeatRematch);
            if (_storyShown || _outside || _nearFallWindow > 0) return;
            double f = FallTick / (double)_targetTicks;
            int h = _heatTeam < 0 ? -1 : _legal[_heatTeam], o = _heatTeam < 0 ? -1 : _legal[Other(_heatTeam)];
            string what = null; int actor = h, target = o;
            switch (_pick.Story)
            {
                case MatchStory.Squash: if (f > 0.36 && _beat == MatchBeat.Heat && !_hopeActive) what = BeatSquash; break;
                case MatchStory.Domination: if (f > 0.50 && _beat == MatchBeat.Heat && !_hopeActive) what = BeatDomination; break;
                case MatchStory.Limb: if (f > 0.38 && _beat == MatchBeat.Heat && !_hopeActive && _partDamage[o] >= Balance.LimbGivesOutDamage) what = BeatLimb; break;
                case MatchStory.Clinic: if (f > 0.17 && _beat == MatchBeat.FeelingOut) { what = BeatClinic; actor = _legal[0]; target = _legal[1]; } break;
                case MatchStory.Sprint: if (f > 0.30) { what = BeatSprint; actor = _legal[0]; target = _legal[1]; } break;
                case MatchStory.War: if (_act >= 1 && _beat == MatchBeat.Heat && _tick - _heatSince > 5) what = BeatWar; break;
            }
            if (what == null) return;
            _storyShown = true;
            Beat(actor, target, what);
        }
        bool _storyShown; int _heatSince;

        /// <summary>No handshake, no lock-up: he is hit before the bell has stopped ringing.</summary>
        void AmbushTick()
        {
            int team = _shape.FirstControl, atk = _legal[team], def = _legal[Other(team)];
            Beat(atk, def, BeatAmbush);
            _shineTeam = Other(team);
            IrregularHit(atk, def, BigShot(atk));
            _chainsDone = _chainsTarget;
            _beat = MatchBeat.Heat;
            CutOff(team, BeatAmbush);
            Pop(Balance.CrowdPopAmbush);
        }

        /// <summary>He goes for it while everybody is still finding their seats. It never ends the match.</summary>
        bool EarlyTryTick()
        {
            int team = _pick.SurpriseSide;
            if (!CanWinTick(Other(team))) return false;
            int atk = _legal[team], def = _legal[Other(team)];
            string name = _w[atk].FinisherName;
            _exOpen = false;
            Emit(new MatchEvent { Type = MatchEventType.Move, Actor = atk, Target = def, MoveName = MoveCatalog.FinisherMoveId, HitFrame = MoveCatalog.Finisher.HitFrame, Hit = true, Detail = name });
            int failed = _lastFailedFinisherTick;
            SpoilFinisher(team, atk, def);
            _lastFailedFinisherTick = failed; // forgotten by the time it matters
            Surprised(atk, def, SurpriseEarly, move: name);
            Turn(Other(team));
            RecordTickWinner(Other(team));
            return true;
        }

        /// <summary>Both swing, both land. Nobody is on his feet and the referee counts.</summary>
        void DoubleDownTick()
        {
            int team = _streakLen >= Balance.MaxConsecutiveTicks ? Other(_streakSide) : Roll() < 0.5 ? 0 : 1;
            int atk = _legal[team], def = _legal[Other(team)];
            IrregularHit(atk, def, MoveCatalog.Clothesline);
            double mid = (_m[atk] + _m[def]) / 2;
            Shift(atk, (mid - _m[atk]) * 0.6); Shift(def, (mid - _m[def]) * 0.6);
            Surprised(atk, def, SurpriseDoubleDown, _rng.Next(Balance.DoubleDownCountMin, Balance.DoubleDownCountMax + 1));
            Turn(0); Turn(1);
        }

        /// <summary>He is left lying on the floor while the other man waits in the ring, and gets back in at the last moment.</summary>
        void ScareTick()
        {
            int w = _legal[_scareWinner], l = _legal[Other(_scareWinner)];
            _scareStep++;
            if (_scareStep == 0) { IrregularHit(w, l, BigShot(w)); RollOutOf(l, w); return; }
            LeftOutsideTick(w, l, _scareStep);
            if (_count < Balance.CountOutLimit - 1) return;
            Surprised(l, w, SurpriseNine, _count);
            ReturnOne(l, w, "");
            _scareStep = -1;
            _outside = false; _count = 0; _outsider = _chaser = -1; _lastOutsideEnd = _tick;
            Shift(l, Balance.KickoutMomentumGain);
            RecordTickWinner(Other(_scareWinner));
        }

        /// <summary>A roll-up out of a beating, and that is that.</summary>
        void FlashPinTick()
        {
            int team = _pick.Winner, atk = _legal[team], def = _legal[Other(team)];
            _exOpen = false;
            IrregularHit(atk, def, MoveCatalog.ArmDrag);
            Surprised(atk, def, SurpriseFlash, move: FlashPinMove);
            EndMatch(team, atk, def, FinishType.Pinfall, FlashPinMove, BodyPart.None, forced: false, surprise: true);
        }

        /// <summary>The part of this man that has been worked on enough to give out (None = he is fine).</summary>
        BodyPart WorkedPart(int slot) => _partDamage[slot] < Balance.LimbGivesOutDamage || _worked[slot] == BodyPart.Neck ? BodyPart.None : _worked[slot];
        readonly BodyPart[] _worked = new BodyPart[4];

        /// <summary>A first comeback is over: it was crushed, or its man has taken the match over.</summary>
        void EndAct(int winTeam)
        {
            bool takesOver = _shape.Acts[_act].TakesOver;
            if (!takesOver && winTeam != _heatTeam) return;
            _act++;
            _hopeSpotsThisFall = 0; _hopeActive = false; _lastHopeEnd = _tick; _comebackPeaked = false; _comboLeft = 0;
            _beat = MatchBeat.Heat; _heatSince = _tick;
            if (takesOver)
            {
                _heatTeam = _comebackTeam;
                _targetPart = PickBodyPart(_w[_legal[_heatTeam]].Archetype);
            }
            CutOff(_heatTeam, takesOver ? CutTakesOver : CutFalseDawn);
        }

        /// <summary>The comeback simply works: nobody stops him, and the closing stretch is his.</summary>
        void ComebackHolds()
        {
            Beat(_legal[_comebackTeam], _legal[_heatTeam], BeatHolds);
            EnterStretch();
            Turn(_comebackTeam);
        }
    }
}
