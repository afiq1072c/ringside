using System;
using System.Collections.Generic;
using Ringside.World;

namespace Ringside.Career
{
    /// <summary>
    /// The season: one goal with a date on it, on the hub from the first week, so an ordinary show is a step towards
    /// something. Meeting it pays; missing it is noticed. A year goal at the top (CareerManager.Goals) takes its place
    /// while it runs. Tunables: Balance.Stakes.cs.
    /// </summary>
    public sealed partial class CareerManager
    {
        public SeasonState Season => _s.Season ?? (_s.Season = new SeasonState()); // saves from before seasons

        /// <summary>What this season asks, in words.</summary>
        public string SeasonTask()
        {
            var g = Season;
            switch (g.Kind)
            {
                case "dojo": return "Graduate from the dojo";
                case "wins": return "Win " + g.Target + " matches";
                case "stars": return "Have " + g.Target + " matches rated " + Balance.SeasonStars.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " stars or better";
                case "name": return "Gain " + g.Target + " popularity";
                case "title": return string.IsNullOrEmpty(_s.CurrentTitleId) ? "Win a title match" : "Defend your title";
                default: return "";
            }
        }

        public int SeasonWeeksLeft => Math.Max(0, Season.EndWeek - _s.Week);

        void StartSeason()
        {
            var g = Season;
            var p = _s.Player;
            g.Active = true;
            g.Number++;
            g.Progress = 0;
            g.HadChance = false;
            g.Tier = p.Tier;
            g.StartPopularity = p.TierPopularity[p.Tier];
            g.EndWeek = _s.Week + Balance.SeasonWeeks;
            if (_s.YoungLion.Active) { g.Kind = "dojo"; g.Target = 1; g.EndWeek = _s.Week + Balance.YoungLionMaxWeeks; }
            else
            {
                bool belt = !string.IsNullOrEmpty(_s.CurrentTitleId) || IsContender();
                // A new champion or contender is asked about the belt first; after that it takes its turn.
                if (belt && g.Kind != "title") g.Kind = "title";
                else
                {
                    var open = new List<string> { "wins", "stars", "name" };
                    open.Remove(g.Kind);
                    if (p.Tier == 0) open.Remove("stars"); // a backyard match almost never rates that high
                    if (p.TierPopularity[p.Tier] + Balance.SeasonPopularityGain > 100) open.Remove("name");
                    if (open.Count == 0) open.Add("wins");
                    g.Kind = open[CareerRng.Hash(_s.Seed, _s.Week, CareerRng.StreamEvents, 79) % open.Count];
                }
                g.Target = g.Kind == "title" ? 1 : g.Kind == "stars" ? Balance.SeasonStarMatches : g.Kind == "wins" ? Balance.SeasonWins : Balance.SeasonPopularityGain;
            }
            Log("SEASON", "Season " + g.Number + ": " + SeasonTask() + " by week " + (g.EndWeek + 1) + ".");
        }

        void SeasonWeek()
        {
            var g = Season;
            var p = _s.Player;
            if (_s.Excursion.Active || _s.FinalRun.Active || _s.Goal.Active) { g.Active = false; return; } // nothing owed
            if (!g.Active) { StartSeason(); return; }

            var m = _ctx.Match;
            if (m != null)
                switch (g.Kind)
                {
                    case "wins": if (m.Won) g.Progress++; break;
                    case "stars": if (m.Stars >= Balance.SeasonStars) g.Progress++; break;
                    case "title": if (m.Stakes == Ringside.Sim.Stakes.Title) { g.HadChance = true; if (m.Won) g.Progress++; } break;
                }
            if (g.Kind == "dojo") g.Progress = _s.YoungLion.Graduated ? 1 : 0;
            // Popularity belongs to a level: moving up settles it, falling starts it over.
            if (g.Kind == "name") g.Progress = p.Tier > g.Tier ? g.Target : p.Tier < g.Tier ? 0 : Math.Max(0, p.TierPopularity[p.Tier] - g.StartPopularity);

            if (g.Progress >= g.Target)
            {
                g.Active = false;
                g.Met++;
                p.Legacy += Balance.SeasonRewardLegacy;
                p.Money += Balance.TierPay[p.Tier] * Balance.SeasonRewardPayWeeks;
                AddPopularity(Balance.SeasonRewardPopularity);
                Log("SEASON_MET", "Season " + g.Number + " goal met: " + (g.Kind == "title" ? "Win a title match" : SeasonTask()) + ".");
                StartSeason();
            }
            else if (_s.Week + 1 >= g.EndWeek)
            {
                g.Active = false;
                g.Missed++;
                if (g.Kind != "dojo" && (g.Kind != "title" || g.HadChance))
                {
                    AddPopularity(-Balance.SeasonMissPopularity);
                    AddConfidence(-Balance.SeasonMissConfidence);
                    Log("SEASON_MISSED", "Season " + g.Number + " goal missed (" + g.Progress + " of " + g.Target + "). The office noticed.");
                }
                StartSeason();
            }
        }
    }
}
