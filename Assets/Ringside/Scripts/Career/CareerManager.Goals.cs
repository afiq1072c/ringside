using System;
using System.Collections.Generic;
using Ringside.Sim;
using Ringside.World;

namespace Ringside.Career
{
    /// <summary>
    /// A year at the top with a point to it. Once a year at the top tier the player may name a goal. The goal leans the
    /// bookings its way (more title shots, more feuds, special rules, tag matches), pays out when it is met, and costs
    /// nothing when it is missed or ignored.
    /// </summary>
    public sealed partial class CareerManager
    {
        bool Chasing(string kind) => _s.Goal.Active && _s.Goal.Kind == kind;

        public static string GoalTitle(string kind)
        {
            switch (kind)
            {
                case "champion": return "Year of the Belt";
                case "classics": return "Year of the Classics";
                case "feud": return "Year of Bad Blood";
                case "rules": return "Year of No Easy Nights";
                case "tag": return "Year of the Team";
                case "stable": return "Year of the Faction";
                default: return "";
            }
        }

        public static string GoalTask(string kind)
        {
            switch (kind)
            {
                case "champion": return "Win " + Balance.GoalTitleWins + " title matches";
                case "classics": return "Have " + Balance.GoalClassics + " matches rated " + Balance.GoalClassicStars.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " stars or better";
                case "feud": return "Beat wrestlers you have bad blood with " + Balance.GoalFeudWins + " times";
                case "rules": return "Win " + Balance.GoalRulesWins + " matches with special rules";
                case "tag": return "Win " + Balance.GoalTagWins + " tag matches";
                case "stable": return "Win " + Balance.GoalStableWins + " matches against your rival faction or with a stablemate";
                default: return "";
            }
        }

        static string GoalPreview(string kind)
        {
            switch (kind)
            {
                case "champion": return GoalTask(kind) + ". More title chances.";
                case "classics": return GoalTask(kind) + ". More old enemies across the ring.";
                case "feud": return GoalTask(kind) + ". Your rivals are booked far more often.";
                case "rules": return GoalTask(kind) + ". Weekly cards turn hardcore or two out of three falls.";
                case "tag": return GoalTask(kind) + ". Far more tag matches.";
                default: return GoalTask(kind) + ". The feud boils over.";
            }
        }

        void GoalWeek()
        {
            var g = _s.Goal;
            if (g.Active)
            {
                if (_s.Week < g.EndWeek) return;
                g.Active = false;
                Log("GOAL_END", "The year closes on " + GoalTitle(g.Kind) + ": " + g.Progress + " of " + g.Target + ".");
            }
            if (_s.Player.Tier < Balance.MaxTier || _s.Week < g.NextOfferWeek) return;
            if (_s.YoungLion.Active || _s.Excursion.Active || _s.FinalRun.Active || HasEventOfKind(CareerEventKind.YearGoal) || _s.Events.Count >= Balance.MaxPendingEvents) return;

            g.NextOfferWeek = _s.Week + Balance.GoalYearWeeks;
            var kinds = new List<string> { "champion", "classics", "feud", "rules", "tag" };
            if (_s.Stable.Active) kinds.Add("stable");
            kinds.Remove(g.Kind); // never the same year twice running
            var rng = CareerRng.For(_s.Seed, _s.Week, CareerRng.StreamEvents, 71);
            var picks = new List<string>();
            while (picks.Count < 2) { int i = rng.Next(kinds.Count); picks.Add(kinds[i]); kinds.RemoveAt(i); }
            AddEvent(CareerEventKind.YearGoal, "What Is This Year For?", Flavor.Compose("goal.offer", CareerSlots()),
                new[] { Opt(GoalTitle(picks[0]), GoalPreview(picks[0])), Opt(GoalTitle(picks[1]), GoalPreview(picks[1])), Opt("Just wrestle", "No goal this year. Nothing changes.") },
                2, string.Join(",", picks));
            _s.Events[_s.Events.Count - 1].ExpiresWeek = _s.Week + Balance.GoalOfferWeeks;
        }

        void ChooseGoal(CareerEvent e, int idx)
        {
            var picks = e.SubjectId.Split(',');
            if (idx < 0 || idx >= picks.Length) return;
            var g = _s.Goal;
            g.Active = true;
            g.Kind = picks[idx];
            g.Progress = 0;
            g.Target = g.Kind == "champion" ? Balance.GoalTitleWins : g.Kind == "classics" ? Balance.GoalClassics : g.Kind == "feud" ? Balance.GoalFeudWins
                     : g.Kind == "rules" ? Balance.GoalRulesWins : g.Kind == "tag" ? Balance.GoalTagWins : Balance.GoalStableWins;
            g.EndWeek = _s.Week + Balance.GoalYearWeeks;
            g.NextOfferWeek = g.EndWeek;
            Log("GOAL", GoalTitle(g.Kind) + ": " + GoalTask(g.Kind) + ".");
        }

        /// <summary>Count this match towards the year. <paramref name="badBlood"/> = the two had history before the bell.</summary>
        void GoalAfterMatch(PendingMatch pm, bool won, double stars, bool badBlood)
        {
            var g = _s.Goal;
            if (!g.Active) return;
            bool counts;
            switch (g.Kind)
            {
                case "champion": counts = won && pm.IsTitleMatch; break;
                case "classics": counts = stars >= Balance.GoalClassicStars; break;
                case "feud": counts = won && badBlood; break;
                case "rules": counts = won && pm.Config.Stipulation != MatchStipulation.Standard; break;
                case "tag": counts = won && pm.IsTag; break;
                case "stable": counts = won && _s.Stable.Active && (_s.Stable.RivalIds.Contains(pm.OpponentId) || (pm.IsTag && _s.Stable.MemberIds.Contains(_s.Partner.NpcId))); break;
                default: counts = false; break;
            }
            if (!counts || ++g.Progress < g.Target) return;

            g.Active = false;
            g.Completed++;
            var slots = CareerSlots();
            slots["goal"] = GoalTitle(g.Kind);
            _s.Player.Legacy += Balance.GoalLegacy;
            AddPopularity(Balance.GoalPopularity);
            AddConfidence(Balance.GoalConfidence);
            AddNotable("goal:" + g.Kind + ":" + (_s.Week / Balance.GoalYearWeeks + 1));
            Log("GOAL_DONE", Flavor.Compose("goal.done", slots));
            _s.World.AddNews(new NewsItem { Week = _s.Week, Tier = _s.Player.Tier, Kind = "goal", Headline = _s.Player.Name + " completes a " + GoalTitle(g.Kind) });
        }

        /// <summary>With the stable gone, a faction year can't be finished: drop it and offer another.</summary>
        void CancelStableGoal()
        {
            var g = _s.Goal;
            bool offered = _s.Events.RemoveAll(e => e.Kind == CareerEventKind.YearGoal && e.SubjectId.Contains("stable")) > 0;
            bool chasing = Chasing("stable");
            if (chasing)
            {
                g.Active = false;
                Log("GOAL_END", "No faction, no " + GoalTitle("stable") + ".");
            }
            if (offered || chasing) g.NextOfferWeek = _s.Week;
        }

        /// <summary>A year chasing hard matches turns some plain weekly shows into something else.</summary>
        void LeanRules(PendingMatch pm)
        {
            if (!Chasing("rules") || pm.IsTutorialMatch || pm.IsTitleMatch || pm.IsShowdown || pm.IsFinalMatch || pm.IsDreamMatch || pm.IsTag
                || pm.Config.Stipulation != MatchStipulation.Standard) return;
            double roll = RuleRoll(73);
            if (roll < Balance.GoalRulesHardcoreChance) SetStipulation(pm, MatchStipulation.Hardcore);
            else if (roll < Balance.GoalRulesHardcoreChance + Balance.GoalRulesTwoFallsChance) SetStipulation(pm, MatchStipulation.TwoOutOfThreeFalls);
        }
    }
}
