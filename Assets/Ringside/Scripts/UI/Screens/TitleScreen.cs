using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>Title: Start Game / Continue / Load / Hall of Fame / Settings.</summary>
    public sealed class TitleScreen : UiScreen
    {
        protected override void Build(VisualElement root)
        {
            root.style.alignItems = Align.Center;
            root.style.justifyContent = Justify.SpaceBetween;

            // The arena still, drifting slowly under a dark wash (same shot the boot intro ends on).
            var still = new StillView(Cinematics.TitleArena, new Shot(1.0f, 0.50f, 0.50f, 1.05f, 0.50f, 0.50f));
            if (still.HasImage)
            {
                _still = still;
                root.Add(still);
                root.Add(Cinematics.Dim(Balance.UiTitleStillDim));
            }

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
            col.style.marginTop = 16;
            root.Add(col);

            var logo = UiKit.Headline(Ringside.Career.GameTitle.Logo, 110, UiKit.Yellow);
            logo.style.unityTextOutlineWidth = 3;
            logo.style.letterSpacing = 8;
            logo.style.marginBottom = 0;
            _logo = logo;
            logo.style.unityTextAlign = TextAnchor.MiddleCenter;
            col.Add(logo);
            var tag = UiKit.Text("Manage one wrestler. Rise. Fall. Rise again.", 22, UiKit.Paper, true);
            tag.style.unityTextAlign = TextAnchor.MiddleCenter;
            tag.style.unityTextOutlineColor = UiKit.Ink;
            tag.style.unityTextOutlineWidth = 1f;
            col.Add(tag);
            // On its own dark strip: thin small text over the arena picture cannot be read.
            _tip = UiKit.Text("", 17, UiKit.Paper, true);
            _tip.style.unityTextAlign = TextAnchor.MiddleCenter;
            _tip.style.backgroundColor = new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.88f);
            _tip.style.paddingLeft = 14; _tip.style.paddingRight = 14; _tip.style.paddingTop = 6; _tip.style.paddingBottom = 6;
            _tip.style.marginTop = 10;
            UiKit.Radius(_tip, 8);
            _tip.pickingMode = PickingMode.Ignore;
            col.Add(_tip);

            // Along the bottom edge, so the wrestlers behind stay in view. Clear of the controller hint strip.
            var menu = UiKit.Row();
            menu.style.justifyContent = Justify.Center;
            menu.style.marginBottom = 22;
            root.Add(menu);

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
                var go = Big("CONTINUE  ·  " + latest.Name, () => App.LoadSlot(slot), UiKit.Red, UiKit.Paper);
                go.tooltip = UiFormat.Week(latest.Week);
                menu.Add(go);
            }
            menu.Add(Big("START GAME", App.StartGame, latest != null && latest.Ok ? UiKit.Yellow : UiKit.Red, latest != null && latest.Ok ? UiKit.Ink : UiKit.Paper));
            menu.Add(Big("LOAD", App.ShowLoad, UiKit.Paper, UiKit.Ink));
            menu.Add(Big("HALL OF FAME", App.ShowGlobalHallOfFame, UiKit.Paper, UiKit.Ink));
            menu.Add(Big("SETTINGS", () => App.ShowSettings(App.ShowTitle), UiKit.Paper, UiKit.Ink));
            menu.Add(Big("QUIT", Application.Quit, UiKit.PaperDim, UiKit.Muted));

            _menu = menu;
            NextTip();

            var credits = UiKit.Button("Credits", () => App.ShowCredits(App.ShowTitle), UiKit.PaperDim, null, 14);
            credits.style.position = Position.Absolute; credits.style.right = 16; credits.style.top = 12;
            root.Add(credits);

            var ver = UiKit.Text("v" + Balance.Version, 13, UiKit.PaperDim);
            ver.style.position = Position.Absolute; ver.style.left = 16; ver.style.top = 12;
            root.Add(ver);
        }

        Label _logo, _tip;
        VisualElement _menu, _spotA, _spotB;
        StillView _still;
        int _tipIndex = -1;
        bool _logoReady;

        static readonly string[] Tips =
        {
            "TIP: Walk up to people and things to use them. Your locker holds your story and your stats.",
            "TIP: Offers never show odds. The fight poster backstage does, on the way to the ring.",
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
            b.style.marginRight = 8; b.style.marginBottom = 0;
            b.style.minHeight = 52;
            UiKit.SetButtonBorder(b, UiKit.Ink, 4);
            return b;
        }
    }
}
