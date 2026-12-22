using System.Collections.Generic;
using Ringside.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>
    /// Controller play. Moves the focus between the buttons of whatever is on top (pause menu, results, The Fall,
    /// a card, the page), presses them with A, and draws the hint strip along the bottom. Unity's own pad navigation
    /// is switched off (see <see cref="Guard"/>) so a press is never handled twice.
    /// Screens that read the pad themselves (cutscenes, the intro) are tagged <see cref="OwnPadClass"/> and left alone.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class PadNav : MonoBehaviour
    {
        public const string OwnPadClass = "ringside-own-pad";
        /// <summary>Name this on a card's safe button ("Go back"): a controller starts there, not on the risky one.</summary>
        public const string DefaultFocusName = "default-focus";

        /// <summary>The frame a pad button press was used on a menu, so the match under it doesn't act on it too.</summary>
        public static int ConsumedFrame { get; private set; } = -1;

        static bool _sending;

        GameRoot _app;
        Label _hints;
        int _dirX, _dirY;
        float _nextRepeat;
        // Where the highlight was, so a card that rebuilds itself (a volume button) doesn't lose the player's place.
        Place _lastPlace;
        int _lastIndex;
        string _lastText;
        bool _wasPad;

        public void Init(GameRoot app)
        {
            _app = app;
            var go = new GameObject("PadHints");
            go.transform.SetParent(transform, false);
            var doc = UiKit.CreateDocument(go, 150);
            var root = doc.rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            _hints = UiKit.Text("", 13, UiKit.Paper, true);
            _hints.pickingMode = PickingMode.Ignore;
            _hints.style.position = Position.Absolute;
            _hints.style.bottom = 2;
            _hints.style.alignSelf = Align.Center;
            _hints.style.backgroundColor = new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.88f);
            _hints.style.paddingLeft = 10; _hints.style.paddingRight = 10;
            UiKit.Radius(_hints, 6);
            _hints.style.display = DisplayStyle.None;
            var row = UiKit.Fill(new VisualElement { pickingMode = PickingMode.Ignore });
            row.style.justifyContent = Justify.FlexEnd;
            row.style.alignItems = Align.Center;
            _hints.style.position = Position.Relative;
            row.Add(_hints);
            root.Add(row);
        }

        /// <summary>Stop the built-in pad navigation on a panel: PadNav does it instead. Keyboard navigation is untouched.</summary>
        public static void Guard(VisualElement root)
        {
            root.RegisterCallback<NavigationMoveEvent>(e => Block(e, root), TrickleDown.TrickleDown);
            root.RegisterCallback<NavigationSubmitEvent>(e => Block(e, root), TrickleDown.TrickleDown);
            root.RegisterCallback<NavigationCancelEvent>(e => Block(e, root), TrickleDown.TrickleDown);
        }

        static void Block(EventBase e, VisualElement root)
        {
            // On the hub the arrows are read in Update, so the panel's own arrow moves would be a second step.
            if (_hubKeys && e is NavigationMoveEvent m && (m.direction == NavigationMoveEvent.Direction.Up || m.direction == NavigationMoveEvent.Direction.Down ||
                                                          m.direction == NavigationMoveEvent.Direction.Left || m.direction == NavigationMoveEvent.Direction.Right))
            {
                var keys = Keyboard.current;
                if (keys != null && keys.anyKey.isPressed)
                {
                    e.StopImmediatePropagation();
                    root.focusController?.IgnoreEvent(e);
                    return;
                }
            }
            var pad = Gamepad.current;
            if (_sending || pad == null || !InputHints.PadUsed(pad)) return;
            var kb = Keyboard.current;
            if (kb != null && kb.anyKey.isPressed) return;
            e.StopImmediatePropagation();
            root.focusController?.IgnoreEvent(e);
        }

        enum Place { None, Own, Pause, Overlay, Fall, Modal, Hub, Page, Match }

        static bool _hubKeys;

        /// <summary>
        /// The keyboard's arrows on the hub: buttons only, and whatever gets the outline is scrolled into view. The panel's
        /// own moves can land on a scroll bar, which shows no outline.
        /// </summary>
        void HubArrows(VisualElement scope)
        {
            var kb = Keyboard.current;
            if (kb == null || scope == null || Motion.InputLocked) return;
            int dx = kb.rightArrowKey.wasPressedThisFrame ? 1 : kb.leftArrowKey.wasPressedThisFrame ? -1 : 0;
            int dy = kb.downArrowKey.wasPressedThisFrame ? 1 : kb.upArrowKey.wasPressedThisFrame ? -1 : 0;
            if (dx == 0 && dy == 0) return;
            UiKit.KeyboardNav = true;
            var items = Buttons(scope);
            if (items.Count == 0) return;
            var focused = scope.panel?.focusController.focusedElement as VisualElement;
            int at = focused != null ? items.IndexOf(focused as Button) : -1;
            if (at < 0) { Focus(Preferred(items, Place.Hub)); return; }
            int to = Step(items, at, dx, dy, Place.Hub);
            if (to != at) Focus(items[to]);
        }

        static int Step(List<Button> items, int at, int dx, int dy, Place place)
        {
            var boxes = new List<NavBox>(items.Count);
            foreach (var b in items) { var r = b.worldBound; boxes.Add(new NavBox(r.x, r.y, r.width, r.height)); }
            // Down from the hub's header goes into the middle column, not past it to the feed's last button.
            if (place == Place.Hub && dy > 0 && (Within(items[at], HubScreen.TopBarName) || Within(items[at], HubScreen.BannerName)))
            {
                var column = new List<int>();
                for (int i = 0; i < items.Count; i++)
                    if (Within(items[i], HubScreen.PageName) || Within(items[i], HubScreen.BannerName)) column.Add(i);
                int into = SpatialNav.Enter(boxes, at, column);
                if (into >= 0) return into;
            }
            return SpatialNav.Pick(boxes, at, dx, dy);
        }

        static bool Within(VisualElement e, string name)
        {
            for (; e != null; e = e.parent)
                if (e.name == name) return true;
            return false;
        }

        void Update()
        {
            InputHints.Tick();
            var scope = FindScope(out var place);
            var pad = Gamepad.current;
            if (InputHints.PadActive) UiKit.KeyboardNav = true;
            DrawHints(place);
            // Picking up the pad after the mouse: drop the old focus so the ring is drawn afresh.
            if (InputHints.PadActive && !_wasPad) (scope?.panel?.focusController.focusedElement as VisualElement)?.Blur();
            _wasPad = InputHints.PadActive;
            _hubKeys = place == Place.Hub;
            if (_hubKeys) HubArrows(scope);
            if (pad == null || !InputHints.PadActive || place == Place.Own || Motion.InputLocked) return;

            if (scope != null)
            {
                var items = Buttons(scope);
                var focused = scope.panel?.focusController.focusedElement as VisualElement;
                int at = focused != null ? items.IndexOf(focused as Button) : -1;

                var (dx, dy) = Direction(pad);
                bool move = false;
                if (dx == 0 && dy == 0) { _dirX = _dirY = 0; }
                else if (dx != _dirX || dy != _dirY) { _dirX = dx; _dirY = dy; _nextRepeat = Time.unscaledTime + 0.35f; move = true; }
                else if (Time.unscaledTime >= _nextRepeat) { _nextRepeat = Time.unscaledTime + 0.12f; move = true; }

                if (items.Count > 0)
                {
                    if (at >= 0) { _lastPlace = place; _lastIndex = at; _lastText = items[at].text; }
                    if (at < 0) Focus(Preferred(items, place)); // a new page or card: put the highlight on it
                    else if (move)
                    {
                        int to = Step(items, at, dx, dy, place);
                        if (to != at) { Focus(items[to]); UiSound.Play(UiSfx.Hover, 0.5f); }
                    }
                    if (at >= 0 && pad.buttonSouth.wasPressedThisFrame)
                    {
                        ConsumedFrame = Time.frameCount;
                        Press(items[at]);
                        return;
                    }
                }

                // The right stick scrolls the list: some pages are mostly text.
                float stick = pad.rightStick.ReadValue().y;
                if (Mathf.Abs(stick) > 0.3f)
                {
                    var list = scope.Q<ScrollView>();
                    if (list != null) list.scrollOffset += new Vector2(0f, -stick * 900f * Time.unscaledDeltaTime);
                }
            }

            switch (place)
            {
                case Place.Fall:
                    if (pad.buttonEast.wasPressedThisFrame) FallEventScreen.Open.Back();
                    break;
                case Place.Modal:
                case Place.Page:
                case Place.Hub:
                    if (pad.buttonEast.wasPressedThisFrame) { _app.Router.HandleBack(); break; }
                    if (place != Place.Hub || !(_app.Router.Current is HubScreen hub)) break;
                    if (pad.startButton.wasPressedThisFrame) _app.ShowGameMenu();
                    else if (pad.buttonWest.wasPressedThisFrame && !_app.Busy) _app.DoQuickWeek();
                    else if (pad.leftShoulder.wasPressedThisFrame) hub.StepTab(-1);
                    else if (pad.rightShoulder.wasPressedThisFrame) hub.StepTab(1);
                    break;
            }
        }

        /// <summary>The element whose buttons the pad is on: the topmost thing that takes input.</summary>
        VisualElement FindScope(out Place place)
        {
            var match = Ringside.Presentation.UiKit.Root;
            for (int i = match.childCount - 1; i >= 0; i--)
            {
                var layer = match[i];
                if (layer.pickingMode != PickingMode.Position || !Shown(layer)) continue;
                place = layer.name == "MatchPause" ? Place.Pause : Place.Overlay;
                return layer;
            }
            var fall = FallEventScreen.Open;
            if (fall != null && fall.Top != null) { place = Place.Fall; return fall.Top; }
            var router = _app.Router;
            if (router == null || !router.Visible)
            {
                place = match.Q("MatchHud") != null ? Place.Match : Place.None;
                return null;
            }
            var scope = router.TopModal ?? router.Current?.Root;
            if (scope == null) { place = Place.None; return null; }
            if (scope.ClassListContains(OwnPadClass) || scope.Q(className: OwnPadClass) != null) { place = Place.Own; return null; }
            place = router.TopModal != null ? Place.Modal : router.Current is HubScreen ? Place.Hub : Place.Page;
            return scope;
        }

        static bool Shown(VisualElement e) => e.resolvedStyle.display != DisplayStyle.None && e.resolvedStyle.visibility != Visibility.Hidden;

        static List<Button> Buttons(VisualElement scope)
        {
            var list = new List<Button>();
            scope.Query<Button>().ForEach(b =>
            {
                if (!b.enabledInHierarchy || !b.focusable) return;
                for (VisualElement p = b; p != null && p != scope; p = p.parent)
                    if (!Shown(p)) return;
                var r = b.worldBound;
                if (r.width > 1f && r.height > 1f) list.Add(b);
            });
            return list;
        }

        Button Preferred(List<Button> items, Place place)
        {
            var safe = items.Find(b => b.name == DefaultFocusName);
            if (safe != null) return safe;
            if (place == _lastPlace && _lastIndex < items.Count && items[_lastIndex].text == _lastText) return items[_lastIndex];
            return items[0];
        }

        static void Focus(Button b)
        {
            b.Focus();
            b.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(b);
        }

        static void Press(Button b)
        {
            _sending = true;
            try
            {
                using (var e = NavigationSubmitEvent.GetPooled()) { e.target = b; b.SendEvent(e); }
            }
            finally { _sending = false; }
        }

        (int, int) Direction(Gamepad pad)
        {
            var v = pad.dpad.ReadValue();
            if (v.sqrMagnitude < 0.25f) v = pad.leftStick.ReadValue();
            if (v.sqrMagnitude < 0.25f) return (0, 0);
            return Mathf.Abs(v.x) > Mathf.Abs(v.y) ? (v.x > 0 ? 1 : -1, 0) : (0, v.y > 0 ? -1 : 1);
        }

        void DrawHints(Place place)
        {
            if (_hints == null) return;
            bool pad = InputHints.PadActive;
            string text = "";
            if (pad || UiKit.KeyboardNav)
                switch (place)
                {
                    case Place.Hub: text = pad ? "A  select    X  quick week    LB / RB  tabs    START  menu" : "ENTER  select    SPACE  quick week    1-5  tabs    ESC  menu"; break;
                    case Place.Page:
                    case Place.Modal: text = pad ? "A  select    B  back    RIGHT STICK  scroll" : "ENTER  select    ESC  back"; break;
                    // A Fall must be answered: there is only something to go back from once an answer is picked.
                    case Place.Fall:
                        bool back = FallEventScreen.Open != null && FallEventScreen.Open.Confirming;
                        text = pad ? "A  select" + (back ? "    B  back" : "") : "ENTER  select" + (back ? "    ESC  back" : "");
                        break;
                    case Place.Overlay: text = pad ? "A  select" : "ENTER  select"; break;
                    case Place.Pause: text = pad ? "A  select    B / START  resume" : "ENTER  select    ESC  resume"; break;
                    case Place.Match: text = pad ? "A  skip entrance    LB / RB  speed    Y  skip to result    START  pause" : ""; break;
                }
            if (_hints.text != text) _hints.text = text;
            var show = text.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            if (_hints.style.display != show) _hints.style.display = show;
        }
    }
}
