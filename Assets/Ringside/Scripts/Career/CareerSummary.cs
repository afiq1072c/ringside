using System;
using System.Collections.Generic;

namespace Ringside.Career
{
    /// <summary>One belt over a whole career.</summary>
    public sealed class BeltSummary
    {
        public string Name = "";
        public int Reigns, Weeks, Defenses;
    }

    /// <summary>
    /// A finished career on one page: who, how long, what was won, and the matches to remember. Worked out from what the
    /// save already keeps (the Hall of Fame entry, the match list and the title reigns), for any retired wrestler in it.
    /// </summary>
    public sealed class CareerSummary
    {
        public HallOfFameEntry Who;
        public int Weeks, Losses;
        public readonly List<BeltSummary> Belts = new List<BeltSummary>();
        /// <summary>Null in a save that no longer has the match.</summary>
        public MatchRecord First, Best, Last;
        /// <summary>The opponent met most often (at least three times), and how it stood.</summary>
        public string OldFoe = "";
        public int FoeWins, FoeLosses;
        public bool LeftAsChampion;
        public string LastWord = "";

        /// <summary>"5 years and 12 weeks".</summary>
        public string Time
        {
            get
            {
                int y = Weeks / 52, w = Weeks % 52;
                string years = y == 0 ? "" : y == 1 ? "1 year" : y + " years", weeks = w == 0 ? "" : w == 1 ? "1 week" : w + " weeks";
                return years.Length > 0 && weeks.Length > 0 ? years + " and " + weeks : years.Length > 0 ? years : weeks.Length > 0 ? weeks : "one night";
            }
        }

        public static CareerSummary Of(CareerSave s, HallOfFameEntry who)
        {
            int since = 0;
            foreach (var h in s.HallOfFame) if (h.Generation < who.Generation) since = Math.Max(since, h.RetiredWeek);
            var r = new CareerSummary { Who = who, Weeks = Math.Max(0, who.RetiredWeek - since), Losses = Math.Max(0, who.Matches - who.Wins) };

            var met = new Dictionary<string, (int won, int lost)>();
            int most = 2;
            foreach (var m in s.MatchHistory)
            {
                if (m.PlayerName != who.Name || m.Week < since || m.Week > who.RetiredWeek) continue;
                r.First = r.First ?? m;
                r.Last = m;
                if (r.Best == null || m.DisplayStars > r.Best.DisplayStars) r.Best = m;
                if (string.IsNullOrEmpty(m.OpponentName)) continue;
                met.TryGetValue(m.OpponentName, out var n);
                met[m.OpponentName] = n = m.Won ? (n.won + 1, n.lost) : (n.won, n.lost + 1);
                if (n.won + n.lost > most) { most = n.won + n.lost; r.OldFoe = m.OpponentName; }
            }
            if (r.OldFoe.Length > 0) (r.FoeWins, r.FoeLosses) = met[r.OldFoe];

            foreach (var t in s.TitleReigns)
            {
                // A reign that ended with an earlier wrestler's career is theirs, also when it ended the week this one began.
                if (t.StartWeek < since || t.StartWeek > who.RetiredWeek || t.EndWeek >= 0 && t.EndWeek <= since && since > 0) continue;
                string name = string.IsNullOrEmpty(t.TitleName) ? t.TitleId : t.TitleName;
                var b = r.Belts.Find(x => x.Name == name);
                if (b == null) r.Belts.Add(b = new BeltSummary { Name = name });
                b.Reigns++; b.Defenses += t.Defenses;
                b.Weeks += Math.Max(0, (t.EndWeek < 0 ? who.RetiredWeek : t.EndWeek) - t.StartWeek);
                if (t.EndWeek == who.RetiredWeek) r.LeftAsChampion = true;
            }
            r.Belts.Sort((a, b) => b.Weeks.CompareTo(a.Weeks));

            r.LastWord = who.Generation == 0 ? "Theo Vance never chose his last night. " + who.Name + " did."
                : r.LeftAsChampion ? "Left the belt on the promoter's desk, still polished."
                : r.Last != null && r.Last.Won ? "Won the last one, and knew it was the last one."
                : r.Belts.Count == 0 ? "Never wore a belt. Ask anybody who was there if it mattered."
                : "Lost the last one, and the building stood up anyway.";
            return r;
        }
    }
}
