using System;
using System.Collections.Generic;
using Ringside.Career;
using Ringside.Data;
using Ringside.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>The trophy case: matches, timeline, record, rivalries and the Hall of Fame.</summary>
    public sealed partial class BookScreen
    {
        void HistoryPage(VisualElement page)
        {
            var bar = UiKit.Row();
            SubButton(bar, HistorySub.Matches, "Matches (" + S.MatchHistory.Count + ")");
            SubButton(bar, HistorySub.Timeline, "Timeline (" + S.History.Count + ")");
            SubButton(bar, HistorySub.Record, "Record");
            SubButton(bar, HistorySub.Rivalries, "Rivalries");
            SubButton(bar, HistorySub.HallOfFame, "Hall of Fame");
            page.Add(bar);
            switch (_sub)
            {
                case HistorySub.Record: RecordPage(page); break;
                case HistorySub.Rivalries: RivalriesPage(page); break;
                case HistorySub.HallOfFame: HallOfFamePage(page); break;
                default: MatchLog(page); break;
            }
        }

        void SubButton(VisualElement bar, HistorySub sub, string label)
        {
            bar.Add(UiKit.Button(label, () => { _sub = sub; _historyPage = 0; ResetScrollOnNextRefresh(); Refresh(); }, _sub == sub ? UiKit.Yellow : UiKit.Paper));
        }

        void MatchLog(VisualElement page)
        {
            bool timeline = _sub == HistorySub.Timeline;
            int total = timeline ? S.History.Count : S.MatchHistory.Count;
            int size = Balance.UiHistoryPageSize;
            int pages = Math.Max(1, (total + size - 1) / size);
            _historyPage = Mathf.Clamp(_historyPage, 0, pages - 1);
            int hi = total - 1 - _historyPage * size, lo = Math.Max(0, hi - size + 1);

            if (S.Milestones.Count > 0 && _historyPage == 0)
            {
                var mc = UiKit.Card(UiKit.Yellow, 12);
                mc.Add(UiKit.Section("Milestones", UiKit.Red));
                foreach (var m in S.Milestones) mc.Add(UiKit.Text(UiFormat.Week(m.Week) + " · " + UiFormat.MilestoneTitle(m.Type) + ": " + m.Detail, 15));
                page.Add(mc);
            }

            if (total == 0) page.Add(Notice(timeline ? "Nothing logged yet." : "No matches yet.", UiKit.Paper));
            for (int i = hi; i >= lo; i--)
            {
                if (timeline) page.Add(LogRow(S.History[i]));
                else page.Add(MatchRow(S.MatchHistory[i]));
            }
            if (pages > 1)
            {
                var pr = UiKit.Row();
                var prev = UiKit.Button("Newer", () => { _historyPage--; Refresh(); }, UiKit.Paper);
                if (_historyPage == 0) UiKit.SetEnabled(prev, false);
                pr.Add(prev);
                pr.Add(UiKit.Text("Page " + (_historyPage + 1) + " / " + pages, 15, UiKit.Paper, true));
                var next = UiKit.Button("Older", () => { _historyPage++; Refresh(); }, UiKit.Paper);
                if (_historyPage >= pages - 1) UiKit.SetEnabled(next, false);
                pr.Add(next);
                page.Add(pr);
            }
        }

        static VisualElement Notice(string text, Color bg)
        {
            var c = UiKit.Card(bg, 14);
            c.Add(UiKit.Text(text, 17, null, true));
            return c;
        }

        static Color TypeColor(string type)
        {
            if (type == null) return UiKit.Muted;
            if (type.Contains("TITLE") || type.Contains("MILESTONE")) return UiKit.Red;
            if (type.Contains("FALL") || type.Contains("INJUR")) return UiKit.Red;
            if (type.Contains("MATCH")) return UiKit.Blue;
            if (type.Contains("RIVAL")) return UiKit.Purple;
            if (type.Contains("OFFER") || type.Contains("CONTRACT")) return UiKit.Green;
            return UiKit.Muted;
        }

        VisualElement LogRow(CareerLogEntry e)
        {
            var r = UiKit.Row();
            r.style.flexWrap = Wrap.NoWrap; r.style.alignItems = Align.FlexStart;
            r.style.backgroundColor = UiKit.Paper; UiKit.Border(r, 2, UiKit.Ink); UiKit.Radius(r, 6);
            r.style.marginBottom = 4; UiKit.Pad(r, 6);
            var w = UiKit.Text(UiFormat.Week(e.Week), 13, UiKit.Muted, true); w.style.width = 80; w.style.flexShrink = 0;
            r.Add(w);
            var t = UiKit.Chip("T" + e.Tier, UiFormat.TierColor(e.Tier)); t.style.flexShrink = 0;
            r.Add(t);
            var ty = UiKit.Text(e.Type.Replace('_', ' '), 13, TypeColor(e.Type), true); ty.style.width = 140; ty.style.flexShrink = 0;
            r.Add(ty);
            var d = UiKit.Text(e.Detail, 14); d.style.flexShrink = 1;
            r.Add(d);
            return r;
        }

        VisualElement MatchRow(MatchRecord m)
        {
            var c = UiKit.Card(m.Won ? UiKit.Paper : UiKit.PaperDim, 10);
            var r = UiKit.Row(); r.style.flexWrap = Wrap.NoWrap;
            var res = UiKit.Chip(m.Won ? "WIN" : "LOSS", m.Won ? UiKit.Green : UiKit.Red, UiKit.Paper);
            res.style.flexShrink = 0;
            r.Add(res);
            var mid = UiKit.Column(); mid.style.flexShrink = 1; mid.style.flexGrow = 1; mid.style.minWidth = 0; mid.style.marginRight = 8;
            mid.Add(UiKit.Text("vs " + m.OpponentName + (m.TitleChanged ? "  ·  TITLE CHANGE" : "") + (m.Tutorial ? "  ·  tutorial" : ""), 18, null, true));
            mid.Add(UiKit.Text(UiFormat.Week(m.Week) + " · " + UiFormat.TierName(m.Tier) + " · " + (string.IsNullOrEmpty(m.Label) ? UiFormat.StakesName(m.Stakes) : m.Label) + " · " + UiFormat.FinishName(m.Finish) +
                               (m.Interventions.Count > 0 ? " · " + m.Interventions.Count + " corner call" + (m.Interventions.Count == 1 ? "" : "s") : ""), 14, UiKit.Muted));
            r.Add(mid);
            var stars = UiKit.StarRow(m.DisplayStars, 16); stars.style.flexShrink = 0;
            r.Add(stars);
            var watch = UiKit.Button("Watch highlights", () => App.WatchHighlights(m), UiKit.Blue, UiKit.Paper, 15);
            watch.style.marginLeft = 12; watch.style.flexShrink = 0;
            r.Add(watch);
            c.Add(r);
            return c;
        }

        // ================================================================== RIVALRY HISTORY

        void RivalriesPage(VisualElement page)
        {
            var list = new List<RivalryRecord>(S.Rivalries);
            list.Sort((a, b) => b.Meter != a.Meter ? b.Meter.CompareTo(a.Meter) : b.Meetings.CompareTo(a.Meetings));
            if (list.Count == 0) page.Add(Notice("No rivalries yet. Wrestle the same people enough and they'll start to hate you.", UiKit.Paper));
            foreach (var r in list)
            {
                var c = UiKit.Card(r.GrudgeAvailable ? UiKit.Yellow : UiKit.Paper, 14);
                var head = UiKit.Row();
                head.Add(Face(r.OpponentName));
                head.Add(UiKit.Text(r.OpponentName, 24, null, true));
                if (r.GrudgeAvailable) head.Add(UiKit.Chip("GRUDGE MATCH AVAILABLE", UiKit.Red, UiKit.Paper));
                if (r.GrudgesResolved > 0) head.Add(UiKit.Chip("Grudge settled" + (r.GrudgesResolved > 1 ? " x" + r.GrudgesResolved : ""), UiKit.Ink, UiKit.Paper));
                if (r.FromBetrayal) head.Add(UiKit.Chip("BETRAYAL", UiKit.Purple, UiKit.Paper));
                if (r.HasHistory) head.Add(UiKit.Chip("History", UiKit.PaperDim));
                head.Add(UiKit.Grow());
                head.Add(UiKit.Text("Head-to-head " + UiFormat.Record(r.PlayerWins, r.PlayerLosses), 18, null, true));
                c.Add(head);
                c.Add(UiKit.Bar("Heat", r.Meter / 100f, r.Meter >= 100 ? UiKit.Red : UiKit.Orange, 360, r.Meter + "/100"));
                c.Add(UiKit.Text(r.Meetings + " meeting" + (r.Meetings == 1 ? "" : "s") + (r.LastWeek > 0 ? " · last met " + UiFormat.Week(r.LastWeek) : ""), 14, UiKit.Muted));
                var br = UiKit.Row();
                var best = Match(r.BestMatchIndex);
                if (best != null) br.Add(UiKit.Button("Best match: " + UiKit.Stars(best.DisplayStars) + " (" + UiFormat.Week(best.Week) + ")", () => App.WatchHighlights(best), UiKit.Blue, UiKit.Paper, 14));
                var last = Match(r.LastMatchIndex);
                if (last != null) br.Add(UiKit.Button("Last match: " + (last.Won ? "W" : "L") + ", " + UiKit.Stars(last.DisplayStars), () => App.WatchHighlights(last), UiKit.Paper, null, 14));
                c.Add(br);
                if (r.History.Count > 0)
                {
                    var hr = UiKit.Row();
                    int from = Math.Max(0, r.History.Count - 12);
                    for (int i = from; i < r.History.Count; i++)
                    {
                        var h = r.History[i];
                        hr.Add(UiKit.Chip((h.PlayerWon ? "W " : "L ") + h.Stars.ToString("0.0") + (h.Stakes != Stakes.Standard ? " " + h.Stakes : ""), h.PlayerWon ? UiKit.Green : UiKit.Red, UiKit.Paper));
                    }
                    c.Add(hr);
                }
                page.Add(c);
            }
        }

        /// <summary>An opponent's head, as they look in the ring.</summary>
        VisualElement Face(string name)
        {
            var archetype = C.World.Roster.Find(n => n.Name == name)?.Archetype ?? Archetype.Technician;
            var face = WrestlerPortrait.Head(WrestlerLook.FromName(name, archetype), archetype, name, 62);
            face.style.marginRight = 10;
            return face;
        }

        MatchRecord Match(int index) => index >= 0 && index < S.MatchHistory.Count ? S.MatchHistory[index] : null;

        // ================================================================== HALL OF FAME (this save)

        void HallOfFamePage(VisualElement page)
        {
            if (S.HallOfFame.Count == 0)
                page.Add(Notice("Nobody here yet. The third fall offers to pass the torch: retire into the Hall of Fame and start a rookie with a legacy bonus.", UiKit.Paper));
            foreach (var e in S.HallOfFame) page.Add(HallOfFameScreen.EntryCard(e, null));
            var p = C.Player;
            var lc = UiKit.Card(UiKit.Paper, 14);
            lc.Add(UiKit.Section("Current legacy"));
            lc.Add(UiKit.Text(p.Name + ": legacy " + p.Legacy + ", " + p.TitlesWon + " titles, best match " + UiKit.Stars(p.BestStars) + ".", 16));
            page.Add(lc);
        }
    }
}
