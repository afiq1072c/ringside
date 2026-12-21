using System;
using System.Collections.Generic;
using Ringside.Career;
using Ringside.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>
    /// The RECORD tab: one-page summary of the whole career, built only from data the save already holds.
    /// It summarises and points at the detail tabs (History for every match, Rivalries for every feud,
    /// Hall of Fame for retired wrestlers) instead of repeating them.
    /// </summary>
    public sealed partial class HubScreen
    {
        static readonly HashSet<string> TierHistoryTypes = new HashSet<string>
            { "CAREER_START", "TIER_UP", "TIER_DOWN", "FALL", "FALL_CHOICE", "COMEBACK", "RETIRE" };

        void RecordTab(VisualElement page)
        {
            var p = C.Player;
            page.Add(PageTitle("CAREER RECORD", "Your whole career on one page. Every match, feud and retired wrestler has its own tab for the detail."));

            // the save keeps every generation's matches and reigns; this page is about the wrestler you are now
            int since = 0;
            foreach (var h in S.HallOfFame) since = Math.Max(since, h.RetiredWeek);
            var matches = S.MatchHistory.FindAll(m => m.Week > since || m.Week == since && m.PlayerName == p.Name);
            var reigns = S.TitleReigns.FindAll(r => r.StartWeek >= since && (r.EndWeek < 0 || r.EndWeek > since));

            // ---- the record
            var perTier = new int[Balance.TierCount, 2];
            foreach (var m in matches)
            {
                int t = Mathf.Clamp(m.Tier, 0, Balance.TierCount - 1);
                perTier[t, m.Won ? 0 : 1]++;
            }
            int peak = p.Tier;
            for (int t = 0; t < p.BeenThere.Count && t < Balance.TierCount; t++) if (p.BeenThere[t]) peak = Math.Max(peak, t);
            var rc = UiKit.Card(UiKit.Yellow, 16);
            rc.Add(UiKit.Section("The record", UiKit.Red));
            rc.Add(UiKit.Text(UiFormat.Record(p.Wins, p.Losses) + "  (" + (p.Matches > 0 ? Mathf.RoundToInt(100f * p.Wins / p.Matches) : 0) + "% wins, " + p.Matches + " matches)", 30, null, true));
            rc.Add(UiKit.Text(UiFormat.Week(C.Week) + " · peak " + UiFormat.TierName(peak) + " · " + p.TitlesWon + " title" + (p.TitlesWon == 1 ? "" : "s") +
                              " · best match " + (p.BestStars > 0 ? UiKit.Stars(p.BestStars) : "-") + " · " + p.FallsThisWrestler + " fall" + (p.FallsThisWrestler == 1 ? "" : "s"), 16));
            var tr = UiKit.Row();
            for (int t = 0; t < Balance.TierCount; t++)
                if (perTier[t, 0] + perTier[t, 1] > 0)
                    tr.Add(UiKit.Chip(UiFormat.TierName(t) + ": " + UiFormat.Record(perTier[t, 0], perTier[t, 1]), UiFormat.TierColor(t)));
            rc.Add(tr);
            rc.Add(UiKit.Text("Streak: " + (p.WinStreak > 0 ? p.WinStreak + " wins" : p.LosingStreak > 0 ? p.LosingStreak + " losses" : "none") +
                              " · legacy " + p.Legacy + " · prestige " + p.Prestige.ToString("0.0"), 14, UiKit.Muted));
            page.Add(rc);

            // ---- title reigns
            var tc = UiKit.Card(UiKit.Paper, 14);
            tc.Add(UiKit.Section("Title reigns"));
            if (reigns.Count == 0) tc.Add(UiKit.Text("No titles yet. A title shot comes with prestige and a winning streak.", 15, UiKit.Muted));
            for (int i = reigns.Count - 1; i >= 0; i--)
            {
                var r = reigns[i];
                bool open = r.EndWeek < 0;
                int end = open ? C.Week : r.EndWeek;
                var row = UiKit.Row(); row.style.flexWrap = Wrap.NoWrap;
                row.Add(UiKit.Chip(open ? "CHAMPION" : "REIGN", open ? UiKit.Red : UiKit.PaperDim, open ? UiKit.Paper : (Color?)null));
                var txt = UiKit.Text((string.IsNullOrEmpty(r.TitleName) ? r.TitleId : r.TitleName) + (r.IsTag ? " (tag)" : ""), 17, null, true);
                txt.style.flexGrow = 1; txt.style.flexShrink = 1; txt.style.minWidth = 0;
                row.Add(txt);
                row.Add(UiKit.Text(UiFormat.Week(r.StartWeek) + " to " + (open ? "now" : UiFormat.Week(r.EndWeek)) + " · " + Math.Max(0, end - r.StartWeek) + " weeks · " +
                                   r.Defenses + " defence" + (r.Defenses == 1 ? "" : "s"), 14, UiKit.Muted));
                tc.Add(row);
            }
            page.Add(tc);

            // ---- best matches
            var bc = UiKit.Card(UiKit.Paper, 14);
            bc.Add(UiKit.Section("Best-rated matches"));
            var best = new List<MatchRecord>(matches);
            best.Sort((a, b) => b.DisplayStars.CompareTo(a.DisplayStars));
            if (best.Count == 0) bc.Add(UiKit.Text("No matches yet.", 15, UiKit.Muted));
            for (int i = 0; i < Math.Min(5, best.Count); i++)
            {
                var m = best[i];
                var row = UiKit.Row(); row.style.flexWrap = Wrap.NoWrap;
                row.Add(UiKit.StarRow(m.DisplayStars, 16));
                var txt = UiKit.Text((m.Won ? "W" : "L") + " vs " + m.OpponentName + " · " + UiFormat.Week(m.Week) + " · " + UiFormat.TierName(m.Tier) +
                                     (m.TitleChanged ? " · title change" : ""), 15);
                txt.style.flexGrow = 1; txt.style.flexShrink = 1; txt.style.minWidth = 0; txt.style.marginLeft = 10;
                row.Add(txt);
                var mm = m;
                var watch = UiKit.Button("Watch", () => App.WatchHighlights(mm), UiKit.Blue, UiKit.Paper, 14);
                watch.style.flexShrink = 0; // never squeezed or pushed out of the card by a long line of text
                row.Add(watch);
                bc.Add(row);
            }
            page.Add(bc);

            // ---- rivals faced
            var vc = UiKit.Card(UiKit.Paper, 14);
            vc.Add(UiKit.Section("Rivals faced"));
            var rivals = new List<RivalryRecord>(S.Rivalries);
            rivals.Sort((a, b) => b.Meetings.CompareTo(a.Meetings));
            if (rivals.Count == 0) vc.Add(UiKit.Text("No rivals yet.", 15, UiKit.Muted));
            for (int i = 0; i < Math.Min(6, rivals.Count); i++)
            {
                var r = rivals[i];
                var row = UiKit.Row(); row.style.flexWrap = Wrap.NoWrap;
                var nm = UiKit.Text(r.OpponentName, 17, null, true); nm.style.width = 220;
                row.Add(nm);
                row.Add(UiKit.Chip(UiFormat.Record(r.PlayerWins, r.PlayerLosses), r.PlayerWins >= r.PlayerLosses ? UiKit.Green : UiKit.Red, UiKit.Paper));
                row.Add(UiKit.Text(r.Meetings + " meeting" + (r.Meetings == 1 ? "" : "s") + " · heat " + r.Meter + (r.GrudgesResolved > 0 ? " · grudge settled" : ""), 14, UiKit.Muted));
                vc.Add(row);
            }
            if (rivals.Count > 6) vc.Add(UiKit.Text("+" + (rivals.Count - 6) + " more on the Rivalries tab (key " + ((int)HubTab.Rivalries + 1) + ").", 14, UiKit.Muted));
            page.Add(vc);

            // ---- tier history, falls included
            var hc = UiKit.Card(UiKit.Paper, 14);
            hc.Add(UiKit.Section("Tier history and falls"));
            bool any = false;
            foreach (var e in S.History)
            {
                if (e.Week < since || !TierHistoryTypes.Contains(e.Type)) continue;
                any = true;
                hc.Add(LogRow(e));
            }
            if (!any) hc.Add(UiKit.Text("Nothing yet: promotions, demotions and falls land here.", 15, UiKit.Muted));
            page.Add(hc);

            // ---- hall of fame summary
            var fc = UiKit.Card(UiKit.Yellow, 16);
            fc.Add(UiKit.Section("Hall of Fame summary", UiKit.Red));
            fc.Add(UiKit.Text("If " + p.Name + " retired today: legacy " + p.Legacy + ", peak " + UiFormat.TierName(peak) + ", " + p.TitlesWon + " title" + (p.TitlesWon == 1 ? "" : "s") +
                              ", " + UiFormat.Record(p.Wins, p.Losses) + (p.BestStars > 0 ? ", best match " + UiKit.Stars(p.BestStars) : "") + ".", 17));
            if (S.HallOfFame.Count == 0) fc.Add(UiKit.Text("Nobody has entered the hall in this career yet. The third fall offers the torch.", 14, UiKit.Muted));
            foreach (var e in S.HallOfFame)
                fc.Add(UiKit.Text("• " + e.Name + " (generation " + (e.Generation + 1) + "): legacy " + e.Legacy + ", peak " + UiFormat.TierName(e.PeakTier) + ", " + e.Titles +
                                  " title" + (e.Titles == 1 ? "" : "s") + ", " + UiFormat.Record(e.Wins, e.Matches - e.Wins) + ", retired " + UiFormat.Week(e.RetiredWeek), 15));
            page.Add(fc);
        }
    }
}
