using System;
using System.Collections.Generic;
using Ringside.Career;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    public enum HubTab { Career, Booking, Training, Events, World, History, Rivalries, HallOfFame, Saves }

    /// <summary>
    /// The career hub: top bar (week, quick week, skip time, simple-mode auto week), the telegraphed fall
    /// warning, tab navigation, the tab page and the "this week" feed. Every action button advances one week.
    /// </summary>
    public sealed partial class HubScreen : UiScreen
    {
        public HubTab Tab { get; private set; }
        int _historyPage;
        bool _historyTimeline;

        public HubScreen(HubTab tab) { Tab = tab; }

        CareerManager C => App.Career;
        CareerSave S => App.Career.Save;

        public void Select(HubTab tab)
        {
            Tab = tab;
            Refresh();
        }

        protected override void Build(VisualElement root)
        {
            if (C == null) return;
            root.style.flexDirection = FlexDirection.Column;
            root.Add(TopBar());
            var warn = FallBanner();
            if (warn != null) root.Add(warn);

            var body = UiKit.Row();
            body.style.flexWrap = Wrap.NoWrap;
            body.style.alignItems = Align.Stretch;
            body.style.flexGrow = 1;
            body.style.minHeight = 0;
            body.style.paddingLeft = 14; body.style.paddingRight = 14; body.style.paddingBottom = 14;
            root.Add(body);

            body.Add(Nav());

            var page = UiKit.Scroll();
            page.style.marginLeft = 12; page.style.marginRight = 12;
            body.Add(page);
            try { BuildTab(page.contentContainer); }
            catch (Exception e)
            {
                Debug.LogException(e);
                page.Add(UiKit.Text("This page failed to build: " + e.Message, 18, UiKit.Red, true));
            }

            body.Add(Feed());
        }

        void BuildTab(VisualElement page)
        {
            switch (Tab)
            {
                case HubTab.Career: CareerTab(page); break;
                case HubTab.Booking: BookingTab(page); break;
                case HubTab.Training: TrainingTab(page); break;
                case HubTab.Events: EventsTab(page); break;
                case HubTab.World: WorldTab(page); break;
                case HubTab.History: HistoryTab(page); break;
                case HubTab.Rivalries: RivalriesTab(page); break;
                case HubTab.HallOfFame: HallOfFameTab(page); break;
                case HubTab.Saves: SavesTab(page); break;
            }
        }

        // ------------------------------------------------------------------ top bar

        VisualElement TopBar()
        {
            var p = C.Player;
            var bar = UiKit.Row();
            bar.style.flexWrap = Wrap.NoWrap;
            bar.style.backgroundColor = UiKit.Ink;
            bar.style.paddingLeft = 16; bar.style.paddingRight = 16; bar.style.paddingTop = 10; bar.style.paddingBottom = 4;
            bar.style.borderBottomWidth = 5; bar.style.borderBottomColor = UiKit.Yellow;
            bar.style.marginBottom = 10;

            bar.style.alignItems = Align.Center;
            bar.style.flexShrink = 0;
            var who = UiKit.Column();
            who.style.flexShrink = 0;
            var nameLabel = UiKit.Text(p.Name, 28, UiKit.Yellow, true);
            nameLabel.style.marginBottom = 4; nameLabel.style.flexShrink = 0;
            who.Add(nameLabel);
            var sub = UiKit.Row();
            sub.Add(UiKit.Chip(UiFormat.TierLabel(p.Tier), UiFormat.TierColor(p.Tier)));
            sub.Add(UiKit.Chip(UiFormat.Week(C.Week), UiKit.Paper));
            sub.Add(UiKit.Chip(UiFormat.Money(p.Money), UiKit.Green));
            if (S.SimpleMode) sub.Add(UiKit.Chip("SIMPLE MODE", UiKit.Teal));
            if (C.VeteransResolve) sub.Add(UiKit.Chip("VETERAN'S RESOLVE", UiKit.Yellow));
            who.Add(sub);
            bar.Add(who);
            bar.Add(UiKit.Grow());

            if (S.SimpleMode)
            {
                var auto = UiKit.Button("PLAY WEEK (AUTO)", App.DoAutoWeek, UiKit.Red, UiKit.Paper, 22);
                UiKit.Border(auto, 4, UiKit.Yellow);
                bar.Add(auto);
            }
            else
            {
                var q = UiKit.Button("QUICK WEEK  [Space]", App.DoQuickWeek, UiKit.Yellow, null, 20);
                bar.Add(q);
            }
            var skip = UiKit.Row();
            skip.style.flexWrap = Wrap.NoWrap;
            skip.Add(UiKit.Text("Skip:", 15, UiKit.Paper, true));
            foreach (int w in Balance.UiSkipWeekChoices)
            {
                int ww = w;
                var b = UiKit.Button(w + "w", () => App.DoSkip(ww), UiKit.PaperDim, null, 16);
                b.style.marginLeft = 6; b.style.marginRight = 0;
                skip.Add(b);
            }
            skip.style.marginRight = 12;
            bar.Add(skip);
            bar.Add(UiKit.Button("Save", () =>
            {
                if (App.Autosave()) App.Toasts.Show("Saved", UiFormat.Week(C.Week), Balance.UiShortToastSeconds);
            }, UiKit.Paper, null, 16));
            bar.Add(UiKit.Button("Settings", () => App.ShowSettings(() => App.ShowHub(Tab)), UiKit.Paper, null, 16));
            bar.Add(UiKit.Button("Menu", App.QuitToTitle, UiKit.Paper, null, 16));
            return bar;
        }

        // ------------------------------------------------------------------ the fall: telegraphed warning / pending

        VisualElement FallBanner()
        {
            var fall = C.PendingFall;
            if (fall != null)
            {
                var band = Band(UiKit.Red);
                band.Add(UiKit.Text("THE FALL IS HERE: " + fall.Title, 24, UiKit.Paper, true));
                band.Add(UiKit.Grow());
                band.Add(UiKit.Button("Face it", () => App.OpenFall(C.PendingFall), UiKit.Yellow, null, 20));
                return band;
            }
            string warn = C.FallForeshadow;
            if (string.IsNullOrEmpty(warn)) return null;
            var w = Band(UiKit.Orange);
            var col = UiKit.Column();
            col.style.flexShrink = 1;
            col.Add(UiKit.Text("WARNING SIGNS", 15, UiKit.Ink, true));
            col.Add(UiKit.Text(warn, 18, UiKit.Ink, true));
            col.Add(UiKit.Text("Something is coming. You still have this week's move:", 14, UiKit.Ink));
            w.Add(col);
            w.Add(UiKit.Grow());
            var actions = C.GetAvailableActions();
            foreach (var t in new[] { CareerActionType.Rest, CareerActionType.Rehab, CareerActionType.Presence })
            {
                var a = actions.Find(x => x.Type == t);
                if (a == null) continue;
                var b = UiKit.Button(a.Label, () => App.DoAction(a), UiKit.Paper, null, 16);
                b.tooltip = a.Description;
                w.Add(b);
            }
            w.Add(UiKit.Button("All options", () => Select(HubTab.Training), UiKit.PaperDim, null, 16));
            return w;
        }

        static VisualElement Band(Color c)
        {
            var band = UiKit.Row();
            band.style.flexWrap = Wrap.NoWrap;
            band.style.backgroundColor = c;
            UiKit.Border(band, 4, UiKit.Ink);
            UiKit.Radius(band, 10);
            band.style.marginLeft = 14; band.style.marginRight = 14; band.style.marginBottom = 10;
            band.style.paddingLeft = 14; band.style.paddingRight = 10; band.style.paddingTop = 8; band.style.paddingBottom = 2;
            return band;
        }

        // ------------------------------------------------------------------ nav + feed

        VisualElement Nav()
        {
            var nav = UiKit.Column();
            nav.style.width = 200; nav.style.flexShrink = 0;
            int events = C.Events.Count + (C.PendingFall != null ? 1 : 0);
            Add(nav, HubTab.Career, "Career");
            Add(nav, HubTab.Booking, "Booking" + (C.Offers.Count > 0 ? "  (" + C.Offers.Count + ")" : ""));
            Add(nav, HubTab.Training, "Training");
            Add(nav, HubTab.Events, "Events" + (events > 0 ? "  (" + events + ")" : ""));
            Add(nav, HubTab.World, "World");
            Add(nav, HubTab.History, "History");
            Add(nav, HubTab.Rivalries, "Rivalries");
            Add(nav, HubTab.HallOfFame, "Hall of Fame");
            Add(nav, HubTab.Saves, "Save / Load");
            return nav;
        }

        void Add(VisualElement nav, HubTab tab, string label)
        {
            bool on = Tab == tab;
            var b = UiKit.Button(label, () => Select(tab), on ? UiKit.Yellow : UiKit.Paper, null, 18);
            b.style.marginRight = 0;
            b.style.unityTextAlign = TextAnchor.MiddleLeft;
            if (on) UiKit.Border(b, 4, UiKit.Ink);
            nav.Add(b);
        }

        VisualElement Feed()
        {
            var feed = UiKit.Card(UiKit.Paper, 12);
            feed.style.width = 330; feed.style.flexShrink = 0; feed.style.marginBottom = 0;
            feed.Add(UiKit.Section("Last week"));
            var lines = new List<CareerLogEntry>();
            if (App.LastReport != null && App.LastReport.Log.Count > 0) lines.AddRange(App.LastReport.Log);
            else
            {
                int from = Math.Max(0, S.History.Count - Balance.UiWeekFeedLines);
                for (int i = from; i < S.History.Count; i++) lines.Add(S.History[i]);
            }
            var scroll = UiKit.Scroll();
            feed.Add(scroll);
            if (lines.Count == 0) scroll.Add(UiKit.Text("Nothing yet. Pick this week's move.", 15, UiKit.Muted));
            int start = Math.Max(0, lines.Count - Balance.UiWeekFeedLines * 2);
            for (int i = lines.Count - 1; i >= start; i--)
            {
                var e = lines[i];
                var item = UiKit.Column();
                item.style.marginBottom = 6;
                item.Add(UiKit.Text(e.Type.Replace('_', ' '), 12, TypeColor(e.Type), true));
                item.Add(UiKit.Text(e.Detail, 14));
                scroll.Add(item);
            }
            var last = S.MatchHistory.Count > 0 ? S.MatchHistory[S.MatchHistory.Count - 1] : null;
            if (last != null)
            {
                var m = UiKit.Card(last.Won ? UiKit.Yellow : UiKit.PaperDim, 10);
                m.style.marginTop = 8; m.style.marginBottom = 0;
                m.Add(UiKit.Text("Last match: " + (last.Won ? "WON" : "LOST") + " vs " + last.OpponentName, 15, null, true));
                m.Add(UiKit.StarRow(last.DisplayStars, 14));
                m.Add(UiKit.Button("Watch highlights", () => App.WatchHighlights(last), UiKit.Blue, UiKit.Paper, 14));
                feed.Add(m);
            }
            return feed;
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

        // ------------------------------------------------------------------ shared bits

        Button ActionButton(CareerAction a, string label, Color bg, Color? fg = null, int size = 18)
        {
            var b = UiKit.Button(label ?? a.Label, () => App.DoAction(a), bg, fg, size);
            if (!string.IsNullOrEmpty(a.Description)) b.tooltip = a.Description;
            return b;
        }

        static VisualElement PageTitle(string title, string sub = null)
        {
            var c = UiKit.Column();
            c.Add(UiKit.Headline(title, 44));
            if (!string.IsNullOrEmpty(sub)) c.Add(UiKit.Text(sub, 16, UiKit.PaperDim));
            c.style.marginBottom = 8;
            return c;
        }
    }
}
