using System;
using Ringside.Sim;
using Ringside.World;

namespace Ringside.Career
{
    /// <summary>
    /// Weekly-show variety: instead of a plain "Weekly show" the card is sometimes a #1 contender match, a non-title
    /// match for the champion, a champion's challenge or a revenge match. Singles only (the sim has no three-way).
    /// Never the same special twice in a row. Tunables: Balance.Weekly.cs.
    /// </summary>
    public sealed partial class CareerManager
    {
        PendingMatch PlanWeekly(Random rng, PromotionDef pd)
        {
            var p = _s.Player;
            string last = _s.MatchHistory.Count > 0 ? _s.MatchHistory[_s.MatchHistory.Count - 1].Label : "";
            var top = p.Tier >= 1 ? _s.World.TopTitle(pd.Id) : null;
            string partnerId = _s.Partner.Active ? _s.Partner.NpcId : "";
            var recent = RecentOpponentIds(Balance.OpponentRecentAvoid);

            // Champion: a match with the belt not on the line.
            if (!string.IsNullOrEmpty(_s.CurrentTitleId) && last != Balance.LabelNonTitle && rng.NextDouble() < Balance.WeeklyNonTitleChance)
                return PlanSingles(rng, pd, PickOpponent(rng, pd.Id), Stakes.Standard, MatchKind.Singles, Balance.LabelNonTitle);

            if (top != null && string.IsNullOrEmpty(_s.CurrentTitleId))
            {
                // Close to the top: a match for the next shot.
                if (last != Balance.LabelContender && p.TierPopularity[p.Tier] >= Balance.ContenderPopularity[p.Tier] - Balance.WeeklyContenderPopularityMargin
                    && rng.NextDouble() < Balance.WeeklyContenderChance)
                {
                    _s.World.RefreshContenders(top);
                    foreach (var id in top.Contenders)
                    {
                        var n = _s.World.Npc(id);
                        if (n == null || n.Retired || n.InjuredWeeks > 0 || n.Id == partnerId || n.Id == _s.Rival.NpcId || recent.Contains(n.Id)) continue;
                        return PlanSingles(rng, pd, n, Stakes.Standard, MatchKind.Singles, Balance.LabelContender);
                    }
                }
                // The champion takes a challenger on, belt at home.
                var champ = _s.World.Npc(top.ChampionId);
                if (champ != null && last != Balance.LabelChallenge && !champ.Retired && champ.InjuredWeeks <= 0 && champ.Id != partnerId
                    && !recent.Contains(champ.Id) && rng.NextDouble() < Balance.WeeklyChallengeChance)
                    return PlanSingles(rng, pd, champ, Stakes.Standard, MatchKind.Singles, Balance.LabelChallenge);
            }

            var opp = PickOpponent(rng, pd.Id);
            var r = Rivalry(opp.Id);
            bool lostLast = r != null && r.History.Count > 0 && !r.History[r.History.Count - 1].PlayerWon;
            string label = lostLast && last != Balance.LabelRevenge && rng.NextDouble() < Balance.WeeklyRevengeChance ? Balance.LabelRevenge : "";
            return PlanSingles(rng, pd, opp, Stakes.Standard, MatchKind.Singles, label);
        }
    }
}
