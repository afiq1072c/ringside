using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>Title: New Career / Continue / Load / Hall of Fame / Settings.</summary>
    public sealed class TitleScreen : UiScreen
    {
        protected override void Build(VisualElement root)
        {
            root.style.alignItems = Align.Center;
            root.style.justifyContent = Justify.Center;

            // The arena still, drifting slowly under a dark wash (same shot the boot intro ends on).
            var still = new StillView(Cinematics.TitleArena, new Shot(1.22f, 0.46f, 0.42f, 1.30f, 0.58f, 0.50f));
            if (still.HasImage)
            {
                _still = still;
                root.Add(still);
                root.Add(Cinematics.Dim(Balance.UiTitleStillDim));
            }

            // Ring ropes: three bold stripes behind the logo.
            var ropes = UiKit.Fill(new VisualElement());
            ropes.pickingMode = PickingMode.Ignore;
            ropes.style.justifyContent = Justify.Center;
            Color[] ropeColors = { UiKit.Red, UiKit.Paper, UiKit.Blue };
            foreach (var c in ropeColors)
            {
                var rope = new VisualElement();
                rope.style.height = 14; rope.style.marginTop = 70;
                rope.style.backgroundColor = c;
                UiKit.Border(rope, 4, UiKit.Ink);
                rope.style.opacity = _still != null ? 0.2f : 0.35f;
                ropes.Add(rope);
            }
            root.Add(ropes);

            // Two soft spotlights drifting across the backdrop (stacked translucent discs fake the falloff).
            var spots = UiKit.Fill(new VisualElement { pickingMode = PickingMode.Ignore });
            spots.style.overflow = Overflow.Hidden;
            root.Insert(_still != null ? 2 : 0, spots);
            _spotA = Spotlight(new Color(1f, 0.92f, 0.65f));
            _spotB = Spotlight(new Color(0.65f, 0.75f, 1f));
            spots.Add(_spotA);
            spots.Add(_spotB);

            var col = UiKit.Column();
            col.style.alignItems = Align.Center;
            root.Add(col);

            var logo = UiKit.Headline("RINGSIDE", 132, UiKit.Yellow);
            logo.style.unityTextOutlineWidth = 6;
            logo.style.letterSpacing = 8;
            _logo = logo;
            logo.style.unityTextAlign = TextAnchor.MiddleCenter;
            col.Add(logo);
            var tag = UiKit.Text("Manage one wrestler. Rise. Fall. Rise again.", 26, UiKit.Paper, true);
            tag.style.unityTextAlign = TextAnchor.MiddleCenter;
            tag.style.marginBottom = 30;
            col.Add(tag);

            var menu = UiKit.Column();
            menu.style.width = 460;
            col.Add(menu);

            SaveSummary latest = null;
            if (App.Saves != null)
            {
                var slots = App.Saves.ListSlots();
                foreach (var s in slots) if (s.Slot == App.Settings.LastSlot) { latest = s; break; }
                if (latest == null && slots.Count > 0) latest = slots[0];
            }
            if (latest != null && latest.Ok)
            {
                var slot = latest.Slot;
                menu.Add(Big("CONTINUE  ·  " + latest.Name + ", " + UiFormat.Week(latest.Week), () => App.LoadSlot(slot), UiKit.Red, UiKit.Paper));
            }
            menu.Add(Big("NEW CAREER", App.ShowNewCareer, latest != null && latest.Ok ? UiKit.Yellow : UiKit.Red, latest != null && latest.Ok ? UiKit.Ink : UiKit.Paper));
            menu.Add(Big("LOAD", App.ShowLoad, UiKit.Paper, UiKit.Ink));
            menu.Add(Big("HALL OF FAME", App.ShowGlobalHallOfFame, UiKit.Paper, UiKit.Ink));
            menu.Add(Big("SETTINGS", () => App.ShowSettings(App.ShowTitle), UiKit.Paper, UiKit.Ink));
            menu.Add(Big("QUIT", Application.Quit, UiKit.PaperDim, UiKit.Muted));

            _menu = menu;
            _tip = UiKit.Text("", 15, UiKit.PaperDim);
            _tip.style.position = Position.Absolute; _tip.style.left = 0; _tip.style.right = 0; _tip.style.bottom = 14;
            _tip.style.unityTextAlign = TextAnchor.MiddleCenter;
            _tip.pickingMode = PickingMode.Ignore;
            root.Add(_tip);
            NextTip();

            var credits = UiKit.Button("Credits", () => App.ShowCredits(App.ShowTitle), UiKit.PaperDim, null, 14);
            credits.style.position = Position.Absolute; credits.style.left = 16; credits.style.bottom = 10;
            root.Add(credits);

            var ver = UiKit.Text("v" + Balance.Version, 13, UiKit.PaperDim);
            ver.style.position = Position.Absolute; ver.style.right = 16; ver.style.bottom = 10;
            root.Add(ver);
        }

        Label _logo, _tip;
        VisualElement _menu, _spotA, _spotB;
        StillView _still;
        int _tipIndex = -1;
        bool _logoReady;

        static readonly string[] Tips =
        {
            "TIP: Space plays a quick week from the career hub. Keys 1-5 switch tabs, arrows move between buttons.",
            "TIP: Offers never show odds. The Tale of the Tape does, after you book.",
            "TIP: Every career has a fall. It's the second act, not a game over.",
            "TIP: Finishers only land when momentum is high. Watch the bars.",
            "TIP: Coming back after a fall? The road is shorter the second time.",
            "TIP: Esc closes cards and goes back. Hover anything with a number for details.",
        };

        public override void OnShown()
        {
            if (_menu != null)
            {
                Motion.Run(_logo, 700f, t => { Motion.SetScale(_logo, Mathf.LerpUnclamped(0.6f, 1f, t)); _logo.style.opacity = t; }, () => _logoReady = true, Motion.OutBack);
                int i = 0;
                foreach (var b in _menu.Children()) Motion.FadeSlideIn(b, 0, 26, 320f, 250f + 70f * i++);
            }
            _still?.Drift(Balance.UiTitleStillDriftSeconds);
            if (Motion.Reduced || Root == null) return;
            float start = Time.realtimeSinceStartup;
            Root.schedule.Execute(() =>
            {
                float t = Time.realtimeSinceStartup - start;
                if (_logo != null && _logoReady)
                    Motion.SetScale(_logo, 1f + Balance.UiTitlePulseScale * Mathf.Sin(t * Mathf.PI * 2f * Balance.UiTitlePulseHz));
                float w = Root.layout.width, h = Root.layout.height;
                if (float.IsNaN(w) || w <= 0) return;
                float a = t * Mathf.PI * 2f * Balance.UiSpotlightDriftHz;
                Place(_spotA, w * (0.25f + 0.2f * Mathf.Sin(a)), h * (0.35f + 0.12f * Mathf.Cos(a * 1.3f)));
                Place(_spotB, w * (0.75f + 0.2f * Mathf.Sin(a * 0.8f + 2f)), h * (0.55f + 0.15f * Mathf.Sin(a * 1.1f + 1f)));
            }).Every(16);
            Root.schedule.Execute(NextTip).Every(6000).StartingIn(6000);
        }

        void NextTip()
        {
            if (_tip == null) return;
            _tipIndex = (_tipIndex + 1) % Tips.Length;
            _tip.text = Tips[_tipIndex];
            Motion.FadeSlideIn(_tip, 0, 8, 400f);
        }

        static void Place(VisualElement spot, float x, float y)
        {
            if (spot == null) return;
            spot.style.left = x - 300; spot.style.top = y - 300;
        }

        static VisualElement Spotlight(Color c)
        {
            var spot = new VisualElement { pickingMode = PickingMode.Ignore };
            spot.style.position = Position.Absolute;
            spot.style.width = 600; spot.style.height = 600;
            spot.style.left = -300; spot.style.top = -300;
            float[] sizes = { 600, 440, 300, 180 };
            foreach (var sz in sizes)
            {
                var d = new VisualElement { pickingMode = PickingMode.Ignore };
                d.style.position = Position.Absolute;
                d.style.width = sz; d.style.height = sz;
                d.style.left = (600 - sz) / 2; d.style.top = (600 - sz) / 2;
                d.style.backgroundColor = new Color(c.r, c.g, c.b, 0.035f);
                UiKit.Radius(d, sz / 2);
                spot.Add(d);
            }
            return spot;
        }

        static Button Big(string text, System.Action a, Color bg, Color fg)
        {
            var b = UiKit.Button(text, a, bg, fg, 26);
            b.style.marginRight = 0;
            b.style.minHeight = 52;
            UiKit.SetButtonBorder(b, UiKit.Ink, 4);
            return b;
        }
    }
}
