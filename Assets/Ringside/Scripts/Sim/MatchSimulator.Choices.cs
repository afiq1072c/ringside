using System;
namespace Ringside.Sim
{
    /// <summary>
    /// The player's choices inside the match: the game plan (a fit-scaled lean on the hit roll plus a heavier share
    /// of the plan's moves) and favored moves. No plan and no favorites = no change and no extra rolls.
    /// </summary>
    public sealed partial class MatchSimulator
    {
        readonly double[] _planFit = new double[2];
        readonly bool[] _planCalled = new bool[2];
        bool _gasCalled, _crowdCalled;
        readonly bool[,] _habitCalled = new bool[4, 3];

        GamePlan PlanOf(int team) => team == 0 ? _cfg.PlanA : _cfg.PlanB;

        /// <summary>How well <paramref name="team"/>'s plan suits this opposition (-1..1; 0 with no plan).</summary>
        public double PlanFit(int team) => _planFit[team];

        void SetUpPlans()
        {
            _planFit[0] = GamePlans.Fit(_cfg.PlanA, _cfg.TeamA, _cfg.TeamB);
            _planFit[1] = GamePlans.Fit(_cfg.PlanB, _cfg.TeamB, _cfg.TeamA);
        }

        void AnnouncePlans()
        {
            for (int t = 0; t < 2; t++)
                if (PlanOf(t) != GamePlan.None) EmitPlan(t, _legal[t], _legal[Other(t)], "start");
        }

        void EmitPlan(int team, int actor, int target, string detail) =>
            Emit(new MatchEvent { Type = MatchEventType.GamePlan, Actor = actor, Target = target, Value = (int)PlanOf(team), Detail = detail });

        static double Lean(double fit) => fit * (fit > 0 ? Balance.PlanGoodHitBias : Balance.PlanBadHitBias);

        /// <summary>The attacker's plan helps or hurts the hit; a right defensive read works the other way.</summary>
        double PlanHitBias(int atkTeam) => Lean(_planFit[atkTeam]) - Lean(_planFit[Other(atkTeam)]) + PlanTiming(atkTeam);

        /// <summary>
        /// What Stamina and Charisma buy (Power, Speed and Toughness already decide moves and initiative): the fresher
        /// man takes over late, and the more charismatic one is carried by the crowd when he is behind.
        /// </summary>
        double StatHitBias(int atkTeam, int atk, int def)
        {
            double bias = 0;
            if (FallTick > _targetTicks * Balance.StaminaLateStart)
                bias += _edgeScale * Balance.StaminaLateWeight * CapEdge(Engine(atk) - Engine(def), _cap);
            if (_m[def] - _m[atk] >= Balance.CrowdBehindMomentumGap)
                bias += _edgeScale * Balance.CrowdBehindWeight * CapEdge(Draw(atk) - Draw(def), _cap);
            return bias;
        }

        // Measured against a wrestler's own average: an all-round better man already wins through the capped formula,
        // so only a strength in this stat adds to it.
        double Engine(int slot) => Math.Max(0, _w[slot].Stamina - _w[slot].StatAverage);
        double Draw(int slot) => Math.Max(0, _w[slot].Charisma - _w[slot].StatAverage);

        /// <summary>Once a match each, the booth names the edge the player can see: fresh legs late, or the crowd's help.</summary>
        void CallStatEdge(int team, int atk, int def, bool hit)
        {
            if (!hit) return;
            if (!_gasCalled && FallTick > _targetTicks * Balance.StaminaLateStart && Engine(atk) - Engine(def) >= Balance.StatCallGap)
            {
                _gasCalled = true;
                Emit(new MatchEvent { Type = MatchEventType.StatEdge, Actor = atk, Target = def, Detail = "gas" });
            }
            else if (!_crowdCalled && _m[def] - _m[atk] >= Balance.CrowdBehindMomentumGap && Draw(atk) - Draw(def) >= Balance.StatCallGap)
            {
                _crowdCalled = true;
                Emit(new MatchEvent { Type = MatchEventType.StatEdge, Actor = atk, Target = def, Detail = "crowd" });
            }
        }

        /// <summary>A slow burn or a fast start: the plan's own lean on its side's offense, by how far in we are.</summary>
        double PlanTiming(int team)
        {
            int p = (int)PlanOf(team);
            if (p == 0) return 0;
            if (FallTick < _targetTicks * Balance.PlanEarlyEnd) return Balance.PlanEarlyHitBias[p];
            return FallTick > _targetTicks * Balance.PlanLateStart ? Balance.PlanLateHitBias[p] : 0;
        }

        /// <summary>His style's taste for a move. A move the player picked for him is never held back by it.</summary>
        double StyleLean(int slot, MoveDef mv)
        {
            double x = _styles[slot].LeanOf(mv);
            var fav = _w[slot].Favorites;
            return (x < 1 && fav != null && fav.Contains(mv.Name) ? 1.0 : x) * HabitLean(slot, mv);
        }

        bool InSituation(int slot, Situation s)
        {
            if (s == Situation.Late) return FallTick > _targetTicks * Balance.HabitLateStart;
            double lead = _m[slot] - _m[_legal[Other(TeamOf(slot))]];
            return s == Situation.Ahead ? lead >= Balance.HabitMomentumGap : lead <= -Balance.HabitMomentumGap;
        }

        double HabitLean(int slot, MoveDef mv)
        {
            var picks = _w[slot].Habits;
            if (picks == null) return 1.0;
            double x = 1.0;
            for (var s = Situation.Ahead; s <= Situation.Late; s++)
                if (InSituation(slot, s)) x *= Habits.Of(picks, s).LeanOf(mv);
            return x;
        }

        double HabitHoldFinish(int slot) =>
            _w[slot].Habits != null && InSituation(slot, Situation.Late) ? Habits.Of(_w[slot].Habits, Situation.Late).HoldFinish : 0;

        /// <summary>Once a match per situation, the booth points out the habit as it lands, so the player sees his pick.</summary>
        void CallHabit(int atk, int def, MoveDef move, bool hit)
        {
            var picks = _w[atk].Habits;
            if (picks == null || !hit) return;
            for (var s = Situation.Late; s >= Situation.Ahead; s--)
            {
                if (_habitCalled[atk, (int)s] || !InSituation(atk, s) || Habits.Of(picks, s).LeanOf(move) <= 1) continue;
                _habitCalled[atk, (int)s] = true;
                Emit(new MatchEvent { Type = MatchEventType.Habit, Actor = atk, Target = def, MoveName = move.Name, Detail = s.ToString().ToLowerInvariant() });
                return;
            }
        }

        double ChoiceWeight(int slot, int team, MoveDef mv)
        {
            double x = GamePlans.Suits(PlanOf(team), mv) ? Balance.PlanMoveBoost : 1.0;
            var fav = _w[slot].Favorites;
            if (fav != null && fav.Contains(mv.Name)) x *= Balance.FavoriteMoveBoost;
            if (Story == MatchStory.Clinic && _beat < MatchBeat.Comeback)
                x *= mv.Kind == MoveKind.RestHold ? Balance.StoryClinicHolds : mv.Kind == MoveKind.Strike || mv.Kind == MoveKind.Aerial ? Balance.StoryClinicStrikes : 1.0;
            return x;
        }

        /// <summary>Once a match, when a plan move lands (or fails) late enough, the booth gets to call it.</summary>
        void CallPlan(int team, int atk, int def, MoveDef move, bool hit)
        {
            if (_planCalled[team] || PlanOf(team) == GamePlan.None || !GamePlans.Suits(PlanOf(team), move)) return;
            if (FallTick < _targetTicks * Balance.PlanCallAfterFraction) return;
            bool pays = hit && _planFit[team] >= Balance.PlanCallFit, backfires = !hit && _planFit[team] <= -Balance.PlanCallFit;
            if (!pays && !backfires) return;
            _planCalled[team] = true;
            EmitPlan(team, atk, def, pays ? "pays" : "backfires");
        }
    }
}
