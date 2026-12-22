using System;
using Ringside.Sim;
using Ringside.World;

namespace Ringside.Career
{
    /// <summary>
    /// YOUNG LION: an optional first phase. The rookie wrestles seniors on the undercard with no offers and no titles.
    /// Losses are expected and cost nothing. A classmate in the same class is the first rival, and beating them in the
    /// graduation match (or enough weeks) graduates them into the normal career with a popularity head start. Older saves have the
    /// phase switched off. Tunables: Balance.YoungLion.cs.
    /// </summary>
    public sealed partial class CareerManager
    {
        public bool IsYoungLion => _s.YoungLion.Active;

        PendingMatch PlanYoungLion(Random rng, PromotionDef pd)
        {
            var y = _s.YoungLion;
            int at = Math.Min(y.Matches, Balance.YoungLionMatches - 1);
            bool classNight = Balance.YoungLionSeniorBonus[at] == 0;
            var opp = classNight ? Classmate(rng, pd) : PickSenior(rng, pd);
            if (classNight)
            {
                // The classmate has been training too: measured against the player as they are tonight.
                int edge = Balance.YoungLionClassmateEdge[at];
                int Near(int mine) => Math.Max(Balance.StatMin, Math.Min(Balance.StatMax, mine + edge));
                var p = _s.Player;
                opp.Power = Near(p.Power); opp.Speed = Near(p.Speed); opp.Toughness = Near(p.Toughness); opp.Charisma = Near(p.Charisma); opp.Stamina = Near(p.Stamina);
            }
            bool last = y.Matches >= Balance.YoungLionMatches - 1;
            var pm = PlanSingles(rng, pd, opp, Stakes.Standard, MatchKind.Singles, last ? Balance.LabelGraduation : classNight ? Balance.LabelClassmate : Balance.LabelYoungLion);
            pm.IsYoungLion = true;
            pm.Config.Venue = ArenaVenue.Dojo;
            pm.ArenaName = pm.Config.ArenaName = Balance.YoungLionArena;
            if (!classNight)
            {
                var s = pm.Config.TeamB[0];
                int bonus = Balance.YoungLionSeniorBonus[at];
                int Up(int v) => Math.Max(Balance.StatMin, Math.Min(Balance.StatMax, v + bonus));
                s.Power = Up(s.Power); s.Speed = Up(s.Speed); s.Toughness = Up(s.Toughness); s.Charisma = Up(s.Charisma); s.Stamina = Up(s.Stamina);
            }
            return pm;
        }

        /// <summary>The other rookie in the class, made the first time they are needed.</summary>
        NpcWrestler Classmate(Random rng, PromotionDef pd)
        {
            var y = _s.YoungLion;
            var n = _s.World.Npc(y.ClassmateId);
            if (n != null) return n;
            n = _s.World.AddNpc(WorldState.FromTemplate(PresetWrestlers.Generate(rng, pd.Tier), pd.Tier, pd.Id, false), rng);
            n.Age = _s.Player.Age;
            y.ClassmateId = n.Id;
            Log("DOJO", n.Name + " is in the same class, and wants the same spot.");
            return n;
        }

        /// <summary>A senior from the home roster; never The Rival (they come later), and not the same one twice in a row.</summary>
        NpcWrestler PickSenior(Random rng, PromotionDef pd)
        {
            var recent = RecentOpponentIds(Balance.OpponentRecentAvoid);
            var pool = _s.World.Available(pd.Id);
            pool.RemoveAll(n => n.Id == _s.Rival.NpcId || n.Id == _s.YoungLion.ClassmateId);
            var fresh = pool.FindAll(n => !recent.Contains(n.Id));
            if (fresh.Count > 0) return fresh[rng.Next(fresh.Count)];
            return pool.Count > 0 ? pool[rng.Next(pool.Count)] : PickOpponent(rng, pd.Id);
        }

        void AfterYoungLionMatch(PendingMatch pm, bool won, double stars)
        {
            var y = _s.YoungLion;
            y.Matches++;
            if (won) y.Wins++;
            y.TotalStars += stars;
            y.Respect += stars;
            var p = _s.Player;
            foreach (StatType st in Enum.GetValues(typeof(StatType)))
                p.SetStat(st, Math.Max(p.Stat(st), Math.Min(Balance.ArchetypeCap(0, (int)p.Archetype, (int)st), p.Stat(st) + Balance.YoungLionStatGrowth)));
            if (won && pm.OpponentId == y.ClassmateId) y.ClassmateWins++;
            // Out on a win over the classmate; a loss there means one more try, until the dojo calls time.
            if (y.Matches >= Balance.YoungLionMatches && (won || y.Matches >= Balance.YoungLionMatches + 2)) Graduate();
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
            var mate = _s.World.Npc(y.ClassmateId);
            if (mate != null)
            {
                var r = GetOrCreateRivalry(mate.Id, mate.Name);
                r.HasHistory = true;
                r.Meetings = Math.Max(r.Meetings, y.ClassmateWins + 1);
                r.LastWeek = _s.Week;
                AddRivalry(r, Balance.YoungLionClassmateHeat);
            }
            Log("GRADUATION", _s.Player.Name + " is a Young Lion no longer: " + y.Wins + "-" + (y.Matches - y.Wins) + ", "
                + avg.ToString("0.0") + " stars a match. The dojo sends them out with their respect.");
            OfferExcursion();
        }
    }
}
