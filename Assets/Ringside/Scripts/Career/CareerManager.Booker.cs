using System;
using System.Collections.Generic;
using Ringside.Sim;
using Ringside.World;

namespace Ringside.Career
{
    /// <summary>
    /// The office does not let the weeks run flat: after a quiet stretch it books something with stakes, built from what
    /// the game already has. A score to settle (a grudge match on the hottest rivalry), an invitational cup, a
    /// best-of-three contender series, or the rival taking the belt and owing you a shot. Never the same idea twice
    /// running. Tunables: Balance.Booker.cs.
    /// </summary>
    public sealed partial class CareerManager
    {
        enum Idea { Score, Cup, Series, RivalRun }

        BookerState Booker => _s.Booker ?? (_s.Booker = new BookerState()); // saves from before the booker

        /// <summary>Called for every log line: these are the nights a career is remembered by.</summary>
        void NoteBigNight(string type, string detail)
        {
            bool big = type == "TITLE_WIN" || type == "TITLE_LOSS" || type == "TITLE_VACATED" || type == "TITLE_HANDOVER" || type == "TIER_UP" || type == "TIER_DOWN"
                       || type == "FALL_CHOICE" || type == "TOURNAMENT_WIN" || type == "SHOWDOWN" || type == "GRADUATION"
                       || (type == "GRUDGE" && detail.StartsWith("Grudge Match ")) || (type == "TOURNAMENT" && detail.StartsWith("Entered"));
            if (big) Booker.LastBigWeek = _s.Week;
        }

        /// <summary>This week's booking from the office, or null for an ordinary week.</summary>
        PendingMatch PlanBooker(Random rng, PromotionDef pd)
        {
            var b = Booker;
            if (_s.FinalRun.Active || IsInjured) return null;
            if (!string.IsNullOrEmpty(b.SeriesOpponentId)) return PlanSeries(rng, pd);
            if (_s.Week - b.LastBigWeek < Balance.BookerQuietWeeks) return null;

            var ideas = new List<Idea> { Idea.Score, Idea.Cup, Idea.Series, Idea.RivalRun };
            ideas.Remove((Idea)b.LastIdea);
            while (ideas.Count > 0)
            {
                int i = rng.Next(ideas.Count);
                var idea = ideas[i]; ideas.RemoveAt(i);
                var pm = TryIdea(idea, rng, pd);
                if (pm == null) continue;
                b.LastIdea = (int)idea;
                b.LastBigWeek = _s.Week;
                return pm;
            }
            return null;
        }

        PendingMatch TryIdea(Idea idea, Random rng, PromotionDef pd)
        {
            var p = _s.Player;
            var top = _s.World.TopTitle(pd.Id);
            string partnerId = _s.Partner.Active ? _s.Partner.NpcId : "";
            switch (idea)
            {
                case Idea.Score:
                {
                    RivalryRecord hot = null; NpcWrestler foe = null;
                    foreach (var r in _s.Rivalries)
                    {
                        if (r.Meter < Balance.ScoreSettleHeat || r.GrudgeAvailable || r.GrudgesResolved > 0 || SeenEnough(r.OpponentId) || InFeudWith(r.OpponentId) || (hot != null && r.Meter <= hot.Meter)) continue;
                        var n = _s.World.Npc(r.OpponentId);
                        if (n == null || n.Retired || n.InjuredWeeks > 0 || n.Id == partnerId || Stablemate(n.Id) || n.Id == _s.Rival.NpcId) continue;
                        hot = r; foe = n;
                    }
                    if (foe == null) return null;
                    Log("BOOKER", "The office books it: " + p.Name + " and " + foe.Name + " settle it tonight.");
                    var pm = PlanSingles(rng, pd, foe, Stakes.Grudge, MatchKind.Grudge, Balance.LabelScore);
                    pm.IsGrudge = true; pm.Booking = BookingKind.Grudge;
                    SetStipulation(pm, GrudgeRules(p.Tier, 81));
                    return pm;
                }
                case Idea.Cup:
                {
                    if (_s.Tournament.Active) return null;
                    string name = pd.Name + " Invitational";
                    _s.Tournament = new TournamentState { Active = true, Name = name, PromotionId = pd.Id, Tier = p.Tier };
                    Log("TOURNAMENT", "Entered " + The(name) + ": three rounds, one winner.");
                    return PlanTournamentMatch(rng, pd);
                }
                case Idea.Series:
                {
                    if (top == null || top.ChampionIsPlayer || !ProvenForBelt || !string.IsNullOrEmpty(_s.CurrentTitleId) || HasEarnedShot() || HeldBack(top.ChampionId, true)) return null;
                    _s.World.RefreshContenders(top);
                    foreach (var id in top.Contenders)
                    {
                        var n = _s.World.Npc(id);
                        // A series is up to three meetings, so it starts only with somebody barely seen lately.
                        if (n == null || n.Retired || n.InjuredWeeks > 0 || n.Id == partnerId || Stablemate(n.Id) || n.Id == _s.Rival.NpcId || SeenEnough(n.Id, 1)) continue;
                        Booker.SeriesOpponentId = n.Id;
                        Booker.SeriesWins = Booker.SeriesLosses = 0;
                        Log("BOOKER", "Best of three with " + n.Name + " for the next shot at the " + top.Name + ".");
                        return PlanSeries(rng, pd);
                    }
                    return null;
                }
                default:
                {
                    var rival = _s.World.Npc(_s.Rival.NpcId);
                    if (top == null || top.ChampionIsPlayer || !ProvenForBelt || top.ChampionId == _s.Rival.NpcId || !string.IsNullOrEmpty(_s.CurrentTitleId)
                        || rival == null || RivalHeldBack() || rival.PromotionId != pd.Id || rival.InjuredWeeks > 0 || HasEarnedShot()) return null;
                    _s.World.CrownNpc(top, _s.Week, rival.Id);
                    Log("BOOKER", rival.Name + " takes the " + top.Name + ", and says your name before the bell has stopped ringing.");
                    _s.World.AddNews(new NewsItem { Week = _s.Week, Tier = p.Tier, Kind = "title_change", Headline = rival.Name + " is the new " + top.Name });
                    var pm = PlanTitleMatch(top, rng, false, "Rival's first defence");
                    return pm;
                }
            }
        }

        PendingMatch PlanSeries(Random rng, PromotionDef pd)
        {
            var b = Booker;
            var opp = _s.World.Npc(b.SeriesOpponentId);
            if (opp == null || opp.Retired || opp.PromotionId != pd.Id || !string.IsNullOrEmpty(_s.CurrentTitleId) || Stablemate(opp.Id))
            {
                b.SeriesOpponentId = "";
                return null;
            }
            if (opp.InjuredWeeks > 0) return null;
            b.LastBigWeek = _s.Week;
            return PlanSingles(rng, pd, opp, Stakes.Standard, MatchKind.Singles, Balance.LabelSeries + ", match " + (b.SeriesWins + b.SeriesLosses + 1));
        }

        void BookerAfterMatch(PendingMatch pm, bool won)
        {
            var b = Booker;
            if (pm.Label == null || !pm.Label.StartsWith(Balance.LabelSeries) || pm.OpponentId != b.SeriesOpponentId) return;
            if (won) b.SeriesWins++; else b.SeriesLosses++;
            b.LastBigWeek = _s.Week;
            if (b.SeriesWins < Balance.ContenderSeriesWins && b.SeriesLosses < Balance.ContenderSeriesWins)
            {
                Log("BOOKER", "Contender series: " + b.SeriesWins + "-" + b.SeriesLosses + " against " + pm.OpponentName + ".");
                return;
            }
            bool took = b.SeriesWins > b.SeriesLosses;
            Log("BOOKER", "Contender series " + (took ? "won " : "lost ") + b.SeriesWins + "-" + b.SeriesLosses + " against " + pm.OpponentName + ".");
            b.SeriesOpponentId = "";
            if (took) EarnTitleShot(pm);
        }
    }
}
