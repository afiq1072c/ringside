using System;
using Ringside.Sim;
using Ringside.World;

namespace Ringside.Career
{
    /// <summary>
    /// THE SHOWDOWN: the climactic meeting with The Rival (rules: ShowdownRules). Any match that qualifies is flagged
    /// <see cref="PendingMatch.IsShowdown"/> so the UI can play the cutscene around it; if no natural meeting comes
    /// within Balance.ShowdownForceAfterWeeks match-weeks at Tier 3, the career books it itself. One per Rival.
    /// </summary>
    public sealed partial class CareerManager
    {
        bool _forcedShowdown;

        NpcWrestler RivalNpc() => _s.World.Npc(_s.Rival.NpcId);

        bool RivalHealthy(NpcWrestler r) => r != null && !r.Retired && r.InjuredWeeks <= 0;

        void CountShowdownWeek()
        {
            if (ShowdownRules.CountsWeek(_s.ShowdownPlayed, _s.Player.Tier, _s.Rival.Tier)) _s.ShowdownWeeksReady++;
        }

        bool ShowdownDue()
        {
            return ShowdownRules.ShouldForce(_s.ShowdownPlayed, _s.Player.Tier, _s.Rival.Tier, RivalHealthy(RivalNpc()), _s.ShowdownWeeksReady,
                _s.Fall.Stage != FallStage.None || _s.FinalRun.Active, _s.Tournament.Active);
        }

        /// <summary>The career's own booking: the title match when The Rival holds the belt, otherwise a one-time Grudge-style blow-off.</summary>
        PendingMatch PlanShowdown(Random rng, PromotionDef pd)
        {
            var rnpc = RivalNpc();
            if (rnpc == null) return null;
            _forcedShowdown = true;
            try
            {
                var t = _s.World.TopTitle(pd.Id);
                if (t != null && !t.ChampionIsPlayer && t.ChampionId == rnpc.Id)
                {
                    var tm = PlanTitleMatch(t, rng, false, "The Showdown");
                    if (tm != null) return tm;
                }
                return PlanSingles(rng, pd, rnpc, Stakes.Grudge, MatchKind.Grudge, "The Showdown");
            }
            finally { /* _forcedShowdown stays set: PlanMatch's MarkShowdown reads and clears it */ }
        }

        void MarkShowdown(PendingMatch pm)
        {
            bool forced = _forcedShowdown;
            _forcedShowdown = false;
            bool ok = ShowdownRules.Qualifies(_s.ShowdownPlayed, pm.OpponentId == _s.Rival.NpcId, pm.IsTag, pm.IsTutorialMatch, _s.Player.Tier,
                pm.IsTitleMatch, pm.IsGrudge, pm.IsFinalMatch, forced, _s.Week - _s.Player.WeekEnteredTier);
            if (!ok) return;
            pm.IsShowdown = true;
            // It is the big one: the career-moment flag (+0.4 hype) says so unless it is already the Final Match.
            if (!pm.IsFinalMatch) pm.CareerMomentLabel = "The Showdown";
            pm.Config.CareerMomentFlag = true;
            pm.Config.CareerMomentLabel = pm.CareerMomentLabel;
            pm.Hype = Ringside.Quality.MatchQualityScorer.ComputeHype(pm.Config, pm.AvgPopularity) ?? new Ringside.Quality.HypeReport();
            Log("SHOWDOWN", "The Showdown is booked: " + _s.Player.Name + " vs " + pm.OpponentName + " (" + pm.Label + ")");
        }

        void AfterShowdown(PendingMatch pm, bool won)
        {
            _s.ShowdownPlayed = true;
            _s.ShowdownResult = won ? 1 : -1;
            _s.Player.Legacy += Balance.ShowdownLegacyBonus + (won ? Balance.ShowdownLegacyWinBonus : 0);
            AddNotable("showdown:" + pm.OpponentId + (won ? ":won" : ":lost"));
            Log("SHOWDOWN", "The Showdown " + (won ? "won" : "lost") + " vs " + pm.OpponentName + ". The biggest night of the rivalry is in the books.");
        }

        /// <summary>Context for the Showdown cutscene: names, records, head-to-head, whether it ends the story.</summary>
        public ShowdownContext ShowdownContextFor(PendingMatch pm)
        {
            var p = _s.Player;
            var rnpc = RivalNpc();
            var r = Rivalry(_s.Rival.NpcId);
            var pd = PresetWrestlers.Promotion(pm != null && !string.IsNullOrEmpty(pm.PromotionId) ? pm.PromotionId : _s.HomePromotionId);
            string title = "";
            if (pm != null && pm.IsTitleMatch) { var t = _s.World.Title(pm.TitleId); if (t != null) title = t.Name; }
            return new ShowdownContext
            {
                PlayerName = p.Name, RivalName = _s.Rival.Name, RivalManager = _s.Rival.ManagerName,
                ArenaName = pm != null ? pm.ArenaName : "", PromotionName = pd != null ? pd.Name : "", TitleName = title,
                Story = StoryRunning, Tier = p.Tier, Seed = pm != null && pm.Config != null ? pm.Config.Seed : _s.Seed,
                IsTitleMatch = pm != null && pm.IsTitleMatch, IsFinalMatch = pm != null && pm.IsFinalMatch, IsGrudge = pm != null && pm.IsGrudge,
                PlayerIsChampion = pm != null && pm.PlayerIsChampion,
                H2HWins = r != null ? r.PlayerWins : 0, H2HLosses = r != null ? r.PlayerLosses : 0,
                PlayerWins = p.Wins, PlayerLosses = p.Losses,
                RivalWins = rnpc != null ? rnpc.Wins : 0, RivalLosses = rnpc != null ? rnpc.Losses : 0,
                PlayerPopularity = p.TierPopularity[Math.Max(0, Math.Min(p.TierPopularity.Count - 1, p.Tier))],
                RivalPopularity = rnpc != null ? rnpc.Popularity : 0,
            };
        }
    }
}
