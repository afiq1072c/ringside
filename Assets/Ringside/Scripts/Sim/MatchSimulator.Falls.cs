using System;

namespace Ringside.Sim
{
    /// <summary>
    /// Falls. A one-fall match is a single fall that ends the match. In a two-out-of-three falls match each fall has its
    /// own clock and its own shape: fall 1 is the normal opening, fall 2 starts with the winner of fall 1 pressing the
    /// advantage (straight into the heat), and the deciding fall runs the whole story again from a fresh shine.
    /// Damage to body parts carries over; momentum, near-fall rations and the beats start again.
    /// Numbers in Balance.Stipulations.cs.
    /// </summary>
    public sealed partial class MatchSimulator
    {
        int _baseTargetTicks, _fallStart, _minTicks, _maxTicks, _hopeSpotsThisFall;
        int _fall = 1, _restartFor = -1, _lastFallLoser = -1;
        readonly int[] _fallsWon = new int[2];

        /// <summary>The fall being wrestled (1, 2 or 3).</summary>
        public int CurrentFall => _fall;
        /// <summary>Falls <paramref name="team"/> has won so far.</summary>
        public int FallsWon(int team) => _fallsWon[team];
        /// <summary>Falls needed to win this match.</summary>
        public int FallsToWin => _cfg.Stipulation == MatchStipulation.TwoOutOfThreeFalls ? 2 : IronMan ? (_overtime ? _overtimeTarget : int.MaxValue) : 1;

        /// <summary>Ticks since this fall's bell: every beat, finisher and time limit reads this, not the match clock.</summary>
        int FallTick => _tick - _fallStart;

        /// <summary>A match that can go past one fall.</summary>
        bool Falls => _cfg.Stipulation == MatchStipulation.TwoOutOfThreeFalls || IronMan;

        void SetFallNearFalls()
        {
            int i = Math.Min(_fall, Balance.TwoFallsNearFallCap.Length) - 1;
            _nearFallCap = !Falls ? _result.NearFallCap : Math.Min(_result.NearFallCap, IronMan ? Balance.IronManNearFallCap : Balance.TwoFallsNearFallCap[i]);
        }

        void SetFallLength()
        {
            // iron man falls vary (a quick pin, then a long war), so the score at the limit isn't the same every night
            double f = !Falls ? 1.0 : IronMan ? (_fall == 1 ? Balance.IronManFirstFallLength : Balance.IronManFallLength) * (1 + Balance.IronManFallVariance * (2 * Roll() - 1))
                     : Balance.TwoFallsLength[_fall - 1];
            f *= _shape.Length;
            _targetTicks = (int)Math.Round(_baseTargetTicks * f);
            _minTicks = (int)Math.Round(Balance.MinMatchTicks * Math.Min(1.0, f));
            // the ceiling is a backstop: looser than the target, so a fall seldom ends on it
            _maxTicks = (int)Math.Round(Balance.MaxMatchTicks * (!Falls ? 1.0 : IronMan ? f * 1.25 : Balance.TwoFallsLength[2]));
        }

        /// <summary>The second fall of three, or any iron man fall: the side behind digs in (positive for them, negative
        /// for the leader).</summary>
        double SecondWindBias(int team, double bias)
        {
            if (IronMan ? _fallsWon[0] == _fallsWon[1] : _fall != 2) return 0;
            if (IronMan && _tick >= Balance.IronManTicks * Balance.IronManDesperation)
                bias *= Desperate(_fallsWon[0] < _fallsWon[1] ? 0 : 1) ? Balance.IronManUrgencyWind : 2; // chasing the clock
            return _fallsWon[team] < _fallsWon[Other(team)] ? bias : -bias;
        }

        void ScoreFall(int team, int winner, int loser, FinishType ft, string finishName, BodyPart part)
        {
            _result.Falls[team] = ++_fallsWon[team];
            _lastScorer[team] = winner; _lastVictim[team] = loser;
            Pop(1.0);
            Emit(new MatchEvent { Type = MatchEventType.Fall, Actor = winner, Target = loser, MoveName = finishName, Value = _fall,
                                  Detail = ft == FinishType.Submission ? "submission" : "pinfall", BodyPart = part });
            RecordTickWinner(team);
            _restartFor = team;
            _lastFallLoser = loser;
        }

        /// <summary>The bell for the next fall, at the start of its first tick.</summary>
        void StartNextFall()
        {
            int winTeam = _restartFor, loseTeam = Other(winTeam);
            _restartFor = -1;
            _fall++;
            _fallStart = _tick - 1;
            SetFallLength();
            SetFallNearFalls();

            // Both get their breath back; the man who won the fall comes out a step ahead.
            for (int s = 0; s < 4; s++) if (_w[s] != null) _m[s] = Balance.MomentumStart;
            Shift(_legal[winTeam], Balance.FallWinnerMomentumBonus);
            _debt *= Balance.FallRestDebtFactor;
            for (int s = 0; s < 4; s++) _partDamage[s] *= Balance.FallRestDamageFactor;
            _lastLeader = -1; _maxDeficitSinceLeadChange = 0;

            // Structure starts again.
            _hopeActive = false; _hopeLeft = 0; _lastHopeEnd = -999; _hopeSpotsThisFall = 0;
            _heatTeam = -1; _nearTags = 0; _hotDone = false; _isoTeam = -1; _armed = -1; _comebackTeam = -1; _comboLeft = 0; _comebackPeaked = false;
            _nearFalls = 0; _stretchNearFalls = 0; _lateNearFalls = 0; _stretchStartTick = -1; _rollUpUsed = false; _finisherKickoutsUsed = 0;
            _exchangeOn = false; _exchangePending = false; _exchangesDone = 0; _spiritTeam = -1; _spiritUntil = -1;
            _nearFallWindow = 0; _brashPending = -1;
            _chainOpen = false; _hotRun = 0; _chainEndNext = false; _ropes = false; _holder = -1;
            _chainPos = RingPosition.Tied; _chainRecipe = null; _chainStandoff = false;
            SeqReset(); _seqTick = -99;
            Array.Clear(_countered, 0, _countered.Length);

            Emit(new MatchEvent { Type = MatchEventType.FallStart, Actor = _lastFallLoser < 0 ? -1 : _legal[winTeam], Target = _legal[loseTeam], Value = _fall });

            if (_fall == 2) CutOff(winTeam, "fall"); // press the advantage: the heat starts at the bell
            else { _beat = MatchBeat.Shine; _shineTeam = winTeam; } // the decider: whoever levelled it comes out firing
        }
    }
}
