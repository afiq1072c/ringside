using System;
using Ringside.Sim;
using Ringside.World;

namespace Ringside.Career
{
    /// <summary>
    /// YOUNG LION: an optional first phase. The rookie wrestles seniors on the undercard with no offers and no titles.
    /// Losses are expected and cost nothing; what earns the dojo's respect is how good the match was. Enough respect
    /// (or enough weeks) graduates them into the normal career with a popularity head start. Older saves have the
    /// phase switched off. Tunables: Balance.YoungLion.cs.
    /// </summary>
    public sealed partial class CareerManager
    {
        public bool IsYoungLion => _s.YoungLion.Active;

        PendingMatch PlanYoungLion(Random rng, PromotionDef pd)
        {
            var opp = PickSenior(rng, pd);
            var pm = PlanSingles(rng, pd, opp, Stakes.Standard, MatchKind.Singles, Balance.LabelYoungLion);
            pm.IsYoungLion = true;
            pm.Config.Venue = ArenaVenue.Dojo;
            pm.ArenaName = pm.Config.ArenaName = Balance.YoungLionArena;
            var s = pm.Config.TeamB[0];
            int Up(int v) => Math.Max(Balance.StatMin, Math.Min(Balance.StatMax, v + Balance.YoungLionSeniorStatBonus));
            s.Power = Up(s.Power); s.Speed = Up(s.Speed); s.Toughness = Up(s.Toughness); s.Charisma = Up(s.Charisma); s.Stamina = Up(s.Stamina);
            return pm;
        }

        /// <summary>A senior from the home roster; never The Rival (they come later), and not the same one twice in a row.</summary>
        NpcWrestler PickSenior(Random rng, PromotionDef pd)
        {
            var recent = RecentOpponentIds(Balance.OpponentRecentAvoid);
            var pool = _s.World.Available(pd.Id);
            pool.RemoveAll(n => n.Id == _s.Rival.NpcId);
            var fresh = pool.FindAll(n => !recent.Contains(n.Id));
            if (fresh.Count > 0) return fresh[rng.Next(fresh.Count)];
            return pool.Count > 0 ? pool[rng.Next(pool.Count)] : PickOpponent(rng, pd.Id);
        }

        void AfterYoungLionMatch(bool won, double stars)
        {
            var y = _s.YoungLion;
            y.Matches++;
            if (won) y.Wins++;
            y.TotalStars += stars;
            y.Respect += stars * Balance.YoungLionRespectPerStar + (won ? Balance.YoungLionRespectForAWin : 0);
            if (y.Matches >= Balance.YoungLionMinMatches && y.Respect >= Balance.YoungLionRespectToGraduate) Graduate();
        }

        /// <summary>Weeks without matches (injury, rest) still count: the dojo does not keep anyone forever.</summary>
        void YoungLionClock()
        {
            if (_s.YoungLion.Active && _s.Week + 1 >= Balance.YoungLionMaxWeeks) Graduate();
        }

        void Graduate()
        {
            var y = _s.YoungLion;
            y.Active = false; y.Graduated = true;
            double avg = y.Matches > 0 ? y.TotalStars / y.Matches : 0;
            int pop = (int)Math.Round(Math.Max(0, Math.Min(Balance.YoungLionPopularityMax, (avg - Balance.YoungLionStarsFloor) * Balance.YoungLionPopularityPerStar)));
            AddPopularity(pop);
            AddConfidence(Balance.YoungLionGraduationConfidence);
            AddNotable("younglion:graduated");
            Log("GRADUATION", _s.Player.Name + " is a Young Lion no longer: " + y.Wins + "-" + (y.Matches - y.Wins) + ", "
                + avg.ToString("0.0") + " stars a match. The dojo sends them out with their respect.");
            OfferExcursion();
        }
    }
}
