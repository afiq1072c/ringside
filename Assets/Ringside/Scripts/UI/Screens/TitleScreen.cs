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
                rope.style.opacity = 0.35f;
                ropes.Add(rope);
            }
            root.Add(ropes);

            var col = UiKit.Column();
            col.style.alignItems = Align.Center;
            root.Add(col);

            var logo = UiKit.Headline("RINGSIDE", 150, UiKit.Yellow);
            logo.style.unityTextOutlineWidth = 6;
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

            var ver = UiKit.Text("Balance v" + Balance.Version, 13, UiKit.PaperDim);
            ver.style.position = Position.Absolute; ver.style.right = 16; ver.style.bottom = 10;
            root.Add(ver);
        }

        static Button Big(string text, System.Action a, Color bg, Color fg)
        {
            var b = UiKit.Button(text, a, bg, fg, 26);
            b.style.marginRight = 0;
            b.style.minHeight = 60;
            UiKit.Border(b, 4, UiKit.Ink);
            return b;
        }
    }
}
