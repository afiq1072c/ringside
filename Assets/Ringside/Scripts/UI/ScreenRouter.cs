using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>One full-screen page of the manager UI. Rebuilt from scratch when shown or refreshed.</summary>
    public abstract class UiScreen
    {
        protected GameRoot App;
        public VisualElement Root { get; private set; }

        internal void Attach(GameRoot app) { App = app; }

        internal VisualElement BuildRoot()
        {
            Root = UiKit.Fill(new VisualElement());
            Root.style.backgroundColor = UiKit.Backdrop;
            Build(Root);
            return Root;
        }

        protected abstract void Build(VisualElement root);

        /// <summary>Called right after the router shows this screen (entry animations). Default: the first list's cards stagger in.</summary>
        public virtual void OnShown()
        {
            var list = Root?.Q<ScrollView>();
            if (list != null) Motion.Stagger(list.contentContainer);
        }

        /// <summary>Esc: the screen's "back" (return true if handled).</summary>
        public virtual bool OnBack() => false;

        /// <summary>Rebuild in place (after a week, a setting change...).</summary>
        public void Refresh()
        {
            if (Root == null) return;
            // Keep each list's scroll position across the rebuild: pressing a button (train, book, a toggle)
            // rebuilds the page, and it shouldn't jump back to the top. A tab switch asks for a reset instead.
            var offsets = new List<Vector2>();
            if (!_resetScroll) Root.Query<ScrollView>().ForEach(sv => offsets.Add(sv.scrollOffset));
            _resetScroll = false;
            // Keyboard players: remember which button had the focus, so a rebuild doesn't lose their place.
            var focused = UiKit.KeyboardNav ? Root.panel?.focusController.focusedElement as Button : null;
            int focusIndex = focused != null ? Root.Query<Button>().ToList().IndexOf(focused) : -1;
            string focusText = focused?.text;
            Root.Clear();
            Build(Root);
            if (focusIndex >= 0)
            {
                var buttons = Root.Query<Button>().ToList();
                var again = focusIndex < buttons.Count && buttons[focusIndex].text == focusText ? buttons[focusIndex] : buttons.Find(b => b.text == focusText);
                again?.schedule.Execute(() => again.Focus()).StartingIn(30);
            }
            if (offsets.Count == 0) return;
            var views = Root.Query<ScrollView>().ToList();
            for (int i = 0; i < views.Count && i < offsets.Count; i++)
            {
                var sv = views[i];
                var off = offsets[i];
                if (off.sqrMagnitude < 0.5f) continue;
                sv.scrollOffset = off; // content may not be laid out yet: apply again once it is
                EventCallback<GeometryChangedEvent> once = null;
                once = _ => { sv.scrollOffset = off; sv.contentContainer.UnregisterCallback(once); };
                sv.contentContainer.RegisterCallback(once);
            }
        }

        bool _resetScroll;

        /// <summary>The next Refresh starts its lists at the top (new tab or page).</summary>
        protected void ResetScrollOnNextRefresh() => _resetScroll = true;
    }

    /// <summary>
    /// Swaps full-screen pages and stacks modal cards above them, all inside the manager UIDocument.
    /// Every change is animated (Balance.UiScreen* / UiModal*): the old page fades and slides out, the new one
    /// slides in; modals pop in over a fading backdrop and shrink away. Interrupted transitions jump to their end
    /// state, so a page or modal is never left invisible or unpickable. Also hosts runtime tooltips (any element's
    /// .tooltip, shown on hover) and the floater layer used by feedback effects.
    /// The whole layer is hidden while a match (or the Tale of the Tape / highlights) is on screen.
    /// </summary>
    public sealed class ScreenRouter
    {
        readonly GameRoot _app;
        readonly VisualElement _screenLayer, _modalLayer, _fxLayer, _tipLayer, _root;
        readonly List<VisualElement> _modals = new List<VisualElement>();
        public UiScreen Current { get; private set; }

        Tween _inTween;
        readonly List<Tween> _outTweens = new List<Tween>();

        public ScreenRouter(GameRoot app, VisualElement documentRoot)
        {
            _app = app;
            _root = documentRoot;
            _root.pickingMode = PickingMode.Ignore;
            _screenLayer = UiKit.Fill(new VisualElement { name = "Screens" });
            _screenLayer.style.backgroundColor = UiKit.Backdrop;
            _modalLayer = UiKit.Fill(new VisualElement { name = "Modals" });
            _modalLayer.pickingMode = PickingMode.Ignore;
            _fxLayer = UiKit.Fill(new VisualElement { name = "Fx" });
            _fxLayer.pickingMode = PickingMode.Ignore;
            _tipLayer = UiKit.Fill(new VisualElement { name = "Tooltips" });
            _tipLayer.pickingMode = PickingMode.Ignore;
            _root.Add(_screenLayer);
            _root.Add(_modalLayer);
            _root.Add(_fxLayer);
            _root.Add(_tipLayer);
            InstallTooltips();
            _root.RegisterCallback<PointerDownEvent>(_ => UiKit.KeyboardNav = false, TrickleDown.TrickleDown);
            // Enter must never press a button hidden behind an open card.
            _root.RegisterCallback<NavigationSubmitEvent>(e =>
            {
                var top = TopModal;
                if (top != null && e.target is VisualElement t && !top.Contains(t)) e.StopImmediatePropagation();
            }, TrickleDown.TrickleDown);
        }

        /// <summary>Tab / arrows were pressed: if the focus isn't on the top card (or page), put it on its first button.</summary>
        public void EnsureFocus()
        {
            var scope = TopModal ?? Current?.Root;
            if (scope == null || scope.panel == null) return;
            var focused = scope.panel.focusController.focusedElement as VisualElement;
            if (focused != null && scope.Contains(focused)) return;
            var first = scope.Q<Button>(PadNav.DefaultFocusName)
                        ?? scope.Query<Button>().Where(b => b.enabledInHierarchy && b.resolvedStyle.display != DisplayStyle.None).First();
            first?.Focus();
        }

        public T Show<T>(T screen) where T : UiScreen
        {
            CloseAllModals();
            HideTip();
            // Finish whatever was still animating: nothing is left half-faded.
            _inTween?.Complete();
            foreach (var t in _outTweens) t.Complete();
            _outTweens.Clear();

            var old = new List<VisualElement>(_screenLayer.Children());
            foreach (var o in old) ReleaseCaptures(o);
            foreach (var o in old)
            {
                var el = o;
                el.pickingMode = PickingMode.Ignore;
                el.SetEnabled(false);
                var tw = Motion.Run(el, Balance.UiScreenOutMs, t =>
                {
                    el.style.opacity = 1f - t;
                    Motion.SetTranslate(el, -Balance.UiScreenSlidePx * 0.5f * t, 0);
                }, () => el.RemoveFromHierarchy(), Motion.InCubic);
                if (!tw.Done) _outTweens.Add(tw);
            }

            screen.Attach(_app);
            Current = screen;
            VisualElement root;
            try { root = screen.BuildRoot(); }
            catch (Exception e)
            {
                Debug.LogException(e);
                root = UiKit.Fill(new VisualElement());
                root.style.backgroundColor = UiKit.Backdrop;
                root.Add(UiKit.Text("Screen failed to build: " + e.Message, 20, UiKit.Red, true));
            }
            _screenLayer.Add(root);
            Motion.LockInput(Balance.UiInputLockMs);
            if (old.Count > 0) UiSound.Play(UiSfx.Whoosh, 0.6f);
            _inTween = Motion.Run(root, Balance.UiScreenInMs, t =>
            {
                root.style.opacity = t;
                Motion.SetTranslate(root, Balance.UiScreenSlidePx * (1f - t), 0);
            }, () => { root.style.opacity = 1f; Motion.SetTranslate(root, 0, 0); }, Motion.OutCubic, old.Count > 0 ? Balance.UiScreenOutMs * 0.5f : 0f);
            try { screen.OnShown(); } catch (Exception e) { Debug.LogException(e); }
            return screen;
        }

        /// <summary>
        /// Release any pointer the leaving screen still holds. A screen that changes on pointer DOWN (the intro's
        /// click-to-skip) leaves its button holding the pointer; once disabled it never sees the pointer up, so the
        /// capture would stick and every later click would go to the dead button.
        /// </summary>
        static void ReleaseCaptures(VisualElement screenRoot)
        {
            var panel = screenRoot?.panel;
            if (panel == null) return;
            try
            {
                for (int id = 0; id < PointerId.maxPointers; id++)
                {
                    if (PointerCaptureHelper.GetCapturingElement(panel, id) is VisualElement c && (c == screenRoot || screenRoot.Contains(c)))
                        c.ReleasePointer(id);
                }
            }
            catch (Exception e) { Debug.LogWarning("[Ringside] pointer release: " + e.Message); }
        }

        public void RefreshCurrent()
        {
            try { Current?.Refresh(); }
            catch (Exception e) { Debug.LogException(e); }
        }

        /// <summary>Show a modal (from UiKit.Modal). Pops in; returns it so callers can close it.</summary>
        public VisualElement PushModal(VisualElement modal, bool quiet = false)
        {
            HideTip();
            _modals.Add(modal);
            _modalLayer.Add(modal);
            (modal.panel?.focusController.focusedElement as VisualElement)?.Blur(); // nothing behind the card stays focused
            if (UiKit.KeyboardNav) modal.schedule.Execute(EnsureFocus).StartingIn(60);
            var card = modal.Q(className: UiKit.ModalCardClass);
            if (quiet) return modal; // a film fades itself in, without the click of a card
            UiSound.Play(UiSfx.Open, 0.7f);
            Motion.LockInput(Balance.UiInputLockMs);
            Motion.Run(modal, Balance.UiModalInMs, t =>
            {
                modal.style.opacity = Mathf.Clamp01(t * 1.6f);
                if (card != null)
                {
                    Motion.SetScale(card, Mathf.LerpUnclamped(Balance.UiModalStartScale, 1f, t));
                    Motion.SetTranslate(card, 0, 18f * (1f - t));
                }
            }, () =>
            {
                modal.style.opacity = 1f;
                if (card != null) { Motion.SetScale(card, 1f); Motion.SetTranslate(card, 0, 0); }
            }, Motion.OutBack);
            return modal;
        }

        /// <summary>Close a modal: it stops taking input at once (a blocker covers it) and shrinks away.</summary>
        public void CloseModal(VisualElement modal, bool quiet = false)
        {
            if (modal == null) return;
            bool wasOpen = _modals.Remove(modal);
            _dismiss.Remove(modal);
            if (!wasOpen || modal.panel == null) { modal.RemoveFromHierarchy(); return; }
            HideTip();
            var blocker = UiKit.Fill(new VisualElement { name = "ClosingBlocker" });
            blocker.pickingMode = PickingMode.Position;
            modal.Add(blocker);
            modal.SetEnabled(false);
            var card = modal.Q(className: UiKit.ModalCardClass);
            if (!quiet) UiSound.Play(UiSfx.Close, 0.5f);
            Motion.Run(modal, quiet ? Balance.UiModalOutMs * 4f : Balance.UiModalOutMs, t =>
            {
                modal.style.opacity = 1f - t;
                if (card != null) Motion.SetScale(card, Mathf.Lerp(1f, 0.95f, t));
            }, () => modal.RemoveFromHierarchy(), Motion.InCubic);
        }

        public void CloseAllModals()
        {
            foreach (var m in _modals) m.RemoveFromHierarchy();
            _modals.Clear();
            _dismiss.Clear();
        }

        readonly Dictionary<VisualElement, Action> _dismiss = new Dictionary<VisualElement, Action>();

        /// <summary>What Esc does on this modal (usually: close it, same as its "Go back" button).</summary>
        public void SetDismiss(VisualElement modal, Action onEsc) { if (modal != null) _dismiss[modal] = onEsc; }

        /// <summary>Esc: dismiss the top modal if it allows it, otherwise the screen's back action.</summary>
        public bool HandleBack()
        {
            if (Motion.InputLocked) return false;
            var top = TopModal;
            if (top != null)
            {
                if (_dismiss.TryGetValue(top, out var a)) { a?.Invoke(); return true; }
                return false;
            }
            try { return Current != null && Current.OnBack(); }
            catch (Exception e) { Debug.LogException(e); return false; }
        }

        /// <summary>Esc closes the top card. A question that must be answered has nothing to go back to.</summary>
        public bool CanDismiss => TopModal != null && _dismiss.TryGetValue(TopModal, out var esc) && esc != null;

        /// <summary>The top modal, or null.</summary>
        public VisualElement TopModal => _modals.Count > 0 ? _modals[_modals.Count - 1] : null;

        /// <summary>Layer above modals for floaters, bursts and confetti (never pickable).</summary>
        public VisualElement FxLayer => _fxLayer;

        // ------------------------------------------------------------------ runtime tooltips

        Label _tip;
        VisualElement _tipOwner;
        IVisualElementScheduledItem _tipShow;

        void InstallTooltips()
        {
            _root.RegisterCallback<PointerOverEvent>(e =>
            {
                var owner = FindTooltipOwner(e.target as VisualElement);
                if (owner == _tipOwner) return;
                HideTip();
                if (owner == null) return;
                _tipOwner = owner;
                var pos = e.position;
                _tipShow = _tipLayer.schedule.Execute(() => ShowTip(owner, pos)).StartingIn(380);
            }, TrickleDown.TrickleDown);
            _root.RegisterCallback<PointerDownEvent>(_ => HideTip(), TrickleDown.TrickleDown);
            _root.RegisterCallback<PointerLeaveEvent>(_ => HideTip());
        }

        static VisualElement FindTooltipOwner(VisualElement e)
        {
            for (var p = e; p != null; p = p.parent)
                if (!string.IsNullOrEmpty(p.tooltip)) return p;
            return null;
        }

        void ShowTip(VisualElement owner, Vector2 pointer)
        {
            if (owner.panel == null || _tipOwner != owner) return;
            if (_tip == null)
            {
                _tip = UiKit.Text("", 15, UiKit.Paper);
                _tip.pickingMode = PickingMode.Ignore;
                _tip.style.position = Position.Absolute;
                _tip.style.maxWidth = 380;
                _tip.style.backgroundColor = new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.95f);
                UiKit.Border(_tip, 2, UiKit.Yellow);
                UiKit.Radius(_tip, 8);
                UiKit.Pad(_tip, 10);
            }
            _tip.text = owner.tooltip;
            var local = _tipLayer.WorldToLocal(new Vector2(owner.worldBound.xMin, owner.worldBound.yMax));
            float w = _tipLayer.layout.width;
            _tip.style.left = Mathf.Clamp(local.x, 8, Mathf.Max(8, w - 390));
            _tip.style.top = local.y + 6;
            if (_tip.parent != _tipLayer) _tipLayer.Add(_tip);
            Motion.FadeSlideIn(_tip, 0, -6, 140f);
        }

        void HideTip()
        {
            _tipShow?.Pause();
            _tipShow = null;
            _tipOwner = null;
            _tip?.RemoveFromHierarchy();
        }

        public bool HasModal => _modals.Count > 0;

        /// <summary>Hide everything (a match is on screen) or show it again.</summary>
        public bool Visible { get; private set; } = true;

        public void SetVisible(bool visible)
        {
            if (visible != Visible) Curtain.Dip(_app.transform); // menus <-> match is a hard cut: dip through black
            Visible = visible;
            _root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (!visible) HideTip();
        }

        /// <summary>Simple message box with buttons. Each button closes the box, then runs its action.</summary>
        public VisualElement Message(string title, string body, params (string label, Action action, Color color)[] buttons)
        {
            var modal = UiKit.Modal(out var card, 680);
            card.Add(UiKit.Title(title, 38));
            if (!string.IsNullOrEmpty(body)) card.Add(UiKit.Text(body, 18));
            var row = UiKit.Row(); row.style.marginTop = 14;
            if (buttons == null || buttons.Length == 0) buttons = new[] { ("OK", (Action)null, UiKit.Yellow) };
            Action cancel = null;
            foreach (var (label, action, color) in buttons)
            {
                var a = action;
                Action click = () => { CloseModal(modal); a?.Invoke(); };
                if (a == null) cancel = click;
                var button = UiKit.Button(label, click, color);
                if (a == null && buttons.Length > 1) button.name = PadNav.DefaultFocusName;
                row.Add(button);
            }
            card.Add(row);
            PushModal(modal);
            if (cancel != null) SetDismiss(modal, cancel);
            return modal;
        }

        /// <summary>"Are you sure?" confirmation.</summary>
        public void Confirm(string title, string body, string yes, Action onYes, string no = "Go back")
        {
            Message(title, body, (yes, onYes, UiKit.Red), (no, null, UiKit.Paper));
        }
    }

    /// <summary>
    /// A short dip through black over everything (manager UI and match HUD), for the cuts between them. Call it as the
    /// new picture is put up: it starts black and clears. Never takes input. Skipped with Reduce motion.
    /// </summary>
    public static class Curtain
    {
        static VisualElement _black;
        static IVisualElementScheduledItem _fade;

        public static void Dip(Transform parent)
        {
            if (Motion.Reduced || parent == null) return;
            try
            {
                if (_black == null || _black.panel == null) _black = Make(parent);
                if (_black == null) return;
                var black = _black;
                _fade?.Pause();
                black.style.display = DisplayStyle.Flex;
                black.style.opacity = 1f;
                _fade = Cinematics.Loop(black, t =>
                {
                    float k = Mathf.Clamp01(t * 1000f / Balance.UiCurtainMs);
                    black.style.opacity = 1f - k * k; // holds dark a beat, then clears
                    if (k < 1f) return true;
                    black.style.display = DisplayStyle.None;
                    return false;
                });
            }
            catch (Exception e) { Debug.LogWarning("[Ringside] curtain: " + e.Message); }
        }

        /// <summary>Goes black first and does <paramref name="work"/> behind it, so a slow job never shows as a frozen picture.</summary>
        public static void Behind(Transform parent, Action work)
        {
            bool shown = false;
            try
            {
                Dip(parent);
                if (_black?.panel != null && !Motion.Reduced && parent != null)
                {
                    _fade?.Pause();
                    int frames = 0;
                    _fade = Cinematics.Loop(_black, _ =>
                    {
                        if (++frames <= 2) return true; // the black is on the screen by then
                        _fade = null;
                        try { work(); }
                        finally { Dip(parent); } // lifts from now, not from before the work
                        return false;
                    });
                    shown = _fade != null;
                }
            }
            catch (Exception e) { Debug.LogWarning("[Ringside] curtain: " + e.Message); }
            if (!shown) work();
        }

        static VisualElement Make(Transform parent)
        {
            var settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.name = "RingsideCurtainPanel";
            settings.sortingOrder = 200; // above the match HUD's panel (100)
            settings.clearColor = false;
            settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Ringside/RingsideTheme");
            var go = new GameObject("Curtain");
            go.transform.SetParent(parent, false);
            go.SetActive(false);
            var doc = go.AddComponent<UIDocument>();
            doc.panelSettings = settings;
            go.SetActive(true);
            var root = doc.rootVisualElement;
            if (root == null) return null;
            root.pickingMode = PickingMode.Ignore;
            var black = UiKit.Fill(new VisualElement { pickingMode = PickingMode.Ignore });
            black.style.backgroundColor = Color.black;
            root.Add(black);
            return black;
        }
    }
}
