using System;
using System.Collections.Generic;
using Ringside.Career;
using Ringside.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    public enum HubTab { Career, Booking, Training, Events, World, History, Rivalries, HallOfFame, Record, Saves }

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

        ScrollView _page;
        Label _weekChip, _moneyChip, _popChip;
        readonly Dictionary<StatType, VisualElement> _statBars = new Dictionary<StatType, VisualElement>();

        /// <summary>Switch tab: the page crossfades/slides and its cards stagger in.</summary>
        public void Select(HubTab tab)
        {
            if (Motion.InputLocked) return;
            bool changed = tab != Tab;
            Tab = tab;
            if (changed) ResetScrollOnNextRefresh();
            if (changed) { if (tab == HubTab.Training) Ringside.Presentation.Music.PlayTraining(); else Ringside.Presentation.Music.PlayHub(); }
            Refresh();
            if (changed)
            {
                UiSound.Play(UiSfx.Whoosh, 0.35f);
                AnimatePageIn();
            }
        }

        public override void OnShown() => AnimatePageIn();

        /// <summary>Esc with nothing else open: the game menu.</summary>
        public override bool OnBack() { App.ShowGameMenu(); return true; }

        void AnimatePageIn()
        {
            if (_page == null) return;
            Motion.FadeSlideIn(_page, 24, 0, Balance.UiScreenInMs);
            Motion.Stagger(_page.contentContainer);
        }

        /// <summary>Hub keys: 1..9 pick a tab.</summary>
        public void SelectByNumber(int n)
        {
            var tabs = (HubTab[])Enum.GetValues(typeof(HubTab));
            if (n >= 1 && n <= tabs.Length) Select(tabs[n - 1]);
        }

        protected override void Build(VisualElement root)
        {
            if (C == null) return;
            _statBars.Clear();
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
            _page = page;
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
                case HubTab.Record: RecordTab(page); break;
            }
        }

        // ------------------------------------------------------------------ top bar

        VisualElement TopBar()
        {
            var p = C.Player;
            var bar = UiKit.Row();
            bar.style.flexWrap = Wrap.NoWrap;
            bar.style.backgroundColor = UiKit.Ink;
            bar.style.paddingLeft = 18; bar.style.paddingRight = 12; bar.style.paddingTop = 10; bar.style.paddingBottom = 6;
            bar.style.borderBottomWidth = 5; bar.style.borderBottomColor = UiKit.Yellow;
            bar.style.marginBottom = Balance.UiSpaceM;
            bar.style.alignItems = Align.Center;
            bar.style.flexShrink = 0;
            bar.style.minHeight = Balance.UiHubTopBarMinHeight; // Yoga under-measures the wrapped identity column; reserve the space.

            // Identity: name on its own line (ellipsis if it's long), chips wrap below it. Never overlaps the actions.
            var who = UiKit.Column();
            who.style.flexShrink = 1; who.style.flexGrow = 1; who.style.minWidth = 220;
            who.style.marginRight = Balance.UiSpaceM;
            var nameLabel = UiKit.Title(p.Name, 30, UiKit.Yellow);
            nameLabel.style.marginBottom = 2;
            nameLabel.style.whiteSpace = WhiteSpace.NoWrap;
            nameLabel.style.overflow = Overflow.Hidden;
            nameLabel.style.textOverflow = TextOverflow.Ellipsis;
            who.Add(nameLabel);
            var sub = UiKit.Row();
            sub.style.flexWrap = Wrap.NoWrap;
            sub.Add(UiKit.Chip(UiFormat.TierLabel(p.Tier), UiFormat.TierColor(p.Tier)));
            _weekChip = UiKit.Chip(UiFormat.Week(C.Week), UiKit.Paper);
            _weekChip.tooltip = "Every action takes one week. Space = quick week.";
            sub.Add(_weekChip);
            _moneyChip = UiKit.Chip(UiFormat.Money(p.Money), UiKit.Green);
            _moneyChip.tooltip = "Your money. Training costs money; matches and contracts pay.";
            sub.Add(_moneyChip);
            _popChip = UiKit.Chip("POP " + p.CurrentPopularity(), UiKit.Orange);
            _popChip.tooltip = "Popularity at this tier (0-100). Enough of it (and prestige) gets the next tier calling.";
            sub.Add(_popChip);
            if (C.IsYoungLion) sub.Add(UiKit.Chip("YOUNG LION", UiKit.Red, UiKit.Paper));
            else if (C.IsOnExcursion) sub.Add(UiKit.Chip("ON EXCURSION", UiKit.Red, UiKit.Paper));
            if (S.SimpleMode) sub.Add(UiKit.Chip("SIMPLE MODE", UiKit.Teal));
            if (C.VeteransResolve) sub.Add(UiKit.Chip("VETERAN'S RESOLVE", UiKit.Yellow));
            who.Add(sub);
            bar.Add(who);

            var actions = UiKit.Row();
            actions.style.flexWrap = Wrap.NoWrap;
            actions.style.flexShrink = 0;
            actions.style.justifyContent = Justify.FlexEnd;
            if (S.SimpleMode)
            {
                var auto = UiKit.Button("PLAY WEEK (AUTO)", App.DoAutoWeek, UiKit.Red, UiKit.Paper, 22);
                UiKit.SetButtonBorder(auto, UiKit.Yellow, 3);
                auto.tooltip = "Simple mode: the week plays itself. Space works too.";
                actions.Add(auto);
            }
            else
            {
                var q = UiKit.Button("QUICK WEEK  [Space]", App.DoQuickWeek, UiKit.Yellow, null, 22);
                q.tooltip = "Let your manager pick a sensible move this week (matches resolve off-screen).";
                actions.Add(q);
            }
            var skip = UiKit.Row();
            skip.style.flexWrap = Wrap.NoWrap;
            var skipLabel = UiKit.Text("SKIP WEEKS", 14, UiKit.PaperDim, true);
            skipLabel.style.letterSpacing = 1.5f; skipLabel.style.marginBottom = Balance.UiSpaceS;
            skip.Add(skipLabel);
            foreach (int w in Balance.UiSkipWeekChoices)
            {
                int ww = w;
                var b = UiKit.Button(w + "w", () => App.DoSkip(ww), UiKit.PaperDim, null, 16);
                b.style.marginLeft = 6; b.style.marginRight = 0;
                b.style.paddingLeft = 10; b.style.paddingRight = 10;
                b.tooltip = "Take " + w + " weeks off: wear recovers, no matches. You'll get a WHAT DID I MISS summary.";
                skip.Add(b);
            }
            skip.style.marginRight = 12;
            actions.Add(skip);
            actions.Add(UiKit.Button("Save", () =>
            {
                if (App.Autosave()) App.Toasts.Show("Saved", UiFormat.Week(C.Week), UiKit.Green, Balance.UiShortToastSeconds);
            }, UiKit.Paper, null, 16));
            actions.Add(UiKit.Button("Settings", () => App.ShowSettings(() => App.ShowHub(Tab)), UiKit.Paper, null, 16));
            var menu = UiKit.Button("Menu", App.ShowGameMenu, UiKit.Paper, null, 16);
            menu.tooltip = "Save, settings, save slots, quit (Esc)";
            actions.Add(menu);
            bar.Add(actions);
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
            nav.style.width = 196; nav.style.flexShrink = 0;
            int events = C.Events.Count + (C.PendingFall != null ? 1 : 0);
            Add(nav, HubTab.Career, "Career");
            Add(nav, HubTab.Booking, "Booking" + (C.Offers.Count > 0 ? "  (" + C.Offers.Count + ")" : ""));
            Add(nav, HubTab.Training, "Training");
            Add(nav, HubTab.Events, "Events" + (events > 0 ? "  (" + events + ")" : ""));
            Add(nav, HubTab.World, "World");
            Add(nav, HubTab.History, "History");
            Add(nav, HubTab.Rivalries, "Rivalries");
            Add(nav, HubTab.HallOfFame, "Hall of Fame");
            Add(nav, HubTab.Record, "Record");
            Add(nav, HubTab.Saves, "Save / Load");
            return nav;
        }

        static string KeyLabel(HubTab t) => (int)t == 9 ? "0" : ((int)t + 1).ToString();

        static string TabBlurb(HubTab t)
        {
            switch (t)
            {
                case HubTab.Career: return "Your wrestler: stats, health, and the road to the next tier";
                case HubTab.Booking: return "Match and contract offers. Book one to wrestle this week";
                case HubTab.Training: return "Train stats, rest, rehab or cut a promo";
                case HubTab.Events: return "Decisions and story events waiting on you";
                case HubTab.World: return "Promotions, rivals and the wider wrestling world";
                case HubTab.History: return "Past weeks and matches";
                case HubTab.Rivalries: return "Your feuds and how they stand";
                case HubTab.HallOfFame: return "Legends of past careers";
                case HubTab.Record: return "Your whole career on one page: record, titles, best matches, rivals, tier history";
                default: return "Save, load and manage your careers";
            }
        }

        void Add(VisualElement nav, HubTab tab, string label)
        {
            bool on = Tab == tab;
            var b = UiKit.Button(label, () => Select(tab), on ? UiKit.Yellow : UiKit.Paper, null, 17);
            b.style.marginRight = 6;
            b.style.marginBottom = 6;
            b.style.minHeight = 40;
            b.style.unityTextAlign = TextAnchor.MiddleLeft;
            b.style.paddingRight = 30;
            if (on)
            {
                b.style.marginLeft = 6;
                b.style.marginRight = 0;
                b.style.borderLeftWidth = 8;
            }
            // Number-key hint (a child label: the button's own text stays the plain tab name).
            var key = UiKit.Text(KeyLabel(tab), 12, UiKit.Muted, true);
            key.pickingMode = PickingMode.Ignore;
            key.style.position = Position.Absolute;
            key.style.right = 8; key.style.top = 0; key.style.bottom = 0;
            key.style.unityTextAlign = TextAnchor.MiddleCenter;
            key.style.opacity = 0.7f;
            b.Add(key);
            b.tooltip = TabBlurb(tab) + " (key " + KeyLabel(tab) + ")";
            nav.Add(b);
        }

        VisualElement Feed()
        {
            var feed = UiKit.Card(UiKit.Paper, 12);
            feed.style.width = 310; feed.style.flexShrink = 0; feed.style.marginBottom = 0;
            feed.Add(UiKit.Section("Last week"));
            if (App.LastWeekDeltas.Count > 0)
            {
                var chips = UiKit.Row();
                chips.style.marginBottom = Balance.UiSpaceS;
                foreach (var (text, color) in App.LastWeekDeltas)
                {
                    var c = UiKit.Chip(text, color, UiKit.Paper);
                    c.style.unityTextOutlineColor = UiKit.Ink;
                    c.style.unityTextOutlineWidth = 1f;
                    chips.Add(c);
                }
                feed.Add(chips);
            }
            var lines = new List<CareerLogEntry>();
            if (App.LastReport != null && App.LastReport.Log.Count > 0) lines.AddRange(App.LastReport.Log);
            else
            {
                int from = Math.Max(0, S.History.Count - Balance.UiWeekFeedLines);
                for (int i = from; i < S.History.Count; i++) lines.Add(S.History[i]);
            }
            var scroll = UiKit.Scroll();
            feed.Add(scroll);
            if (lines.Count == 0) scroll.Add(UiKit.Text("Nothing yet. Open Training or Booking and pick this week's move, or press Space for a quick week.", 15, UiKit.Muted));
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
