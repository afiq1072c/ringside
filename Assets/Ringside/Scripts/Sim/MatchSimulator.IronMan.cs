namespace Ringside.Sim
{
    /// <summary>
    /// Iron man: falls are scored as in any falls match (MatchSimulator.Falls.cs) until the time limit. Then the side
    /// with more falls wins; if they are level it is sudden death and the next fall wins. Numbers in
    /// Balance.Stipulations.cs.
    /// </summary>
    public sealed partial class MatchSimulator
    {
        bool IronMan => _cfg.Stipulation == MatchStipulation.IronMan;

        bool _overtime; int _overtimeTarget;
        readonly int[] _lastScorer = { 0, 2 }, _lastVictim = { 2, 0 };

        /// <summary>Iron man: ticks left on the clock (0 once it has run out; 0 in other matches).</summary>
        public int TicksRemaining => IronMan ? System.Math.Max(0, Balance.IronManTicks - _tick) : 0;
        public bool InOvertime => _overtime;

        void CheckIronManClock()
        {
            if (!IronMan || _overtime || _tick < Balance.IronManTicks) return;
            if (_fallsWon[0] == _fallsWon[1])
            {
                _overtime = true; _overtimeTarget = _fallsWon[0] + 1;
                Pop(1.0);
                Emit(new MatchEvent { Type = MatchEventType.Overtime, Value = _fallsWon[0] });
                return;
            }
            int team = _fallsWon[0] > _fallsWon[1] ? 0 : 1;
            if (_outside) ReturnAll();
            _over = true;
            _restartFor = -1;
            _result.WinningTeam = team; _result.WinnerSlot = _legal[team]; _result.LoserSlot = _legal[Other(team)]; // the two in the ring at the bell
            _result.FinishType = FinishType.TimeLimit; _result.Ticks = _tick; _result.DurationSeconds = _tick * Balance.SecondsPerTick;
            _result.FinalSellingDebt = _debt;
            var end = new MatchEvent { Type = MatchEventType.TimeLimit, Actor = _result.WinnerSlot, Target = _result.LoserSlot, Value = _fallsWon[team] };
            Emit(end);
            OnPin?.Invoke(end);
        }
    }
}
