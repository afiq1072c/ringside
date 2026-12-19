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

        /// <summary>Rebuild in place (after a week, a setting change...).</summary>
        public void Refresh()
        {
            if (Root == null) return;
            Root.Clear();
            Build(Root);
        }
    }

    /// <summary>
    /// Swaps full-screen pages and stacks modal cards above them, all inside the manager UIDocument.
    /// The whole layer is hidden while a match (or the Tale of the Tape / highlights) is on screen.
    /// </summary>
    public sealed class ScreenRouter
    {
        readonly GameRoot _app;
        readonly VisualElement _screenLayer, _bannerLayer, _modalLayer, _root;
        readonly List<VisualElement> _modals = new List<VisualElement>();
        public UiScreen Current { get; private set; }

        public ScreenRouter(GameRoot app, VisualElement documentRoot)
        {
            _app = app;
            _root = documentRoot;
            _root.pickingMode = PickingMode.Ignore;
            _screenLayer = UiKit.Fill(new VisualElement { name = "Screens" });
            _bannerLayer = UiKit.Fill(new VisualElement { name = "Banners" });
            _bannerLayer.pickingMode = PickingMode.Ignore;
            _modalLayer = UiKit.Fill(new VisualElement { name = "Modals" });
            _modalLayer.pickingMode = PickingMode.Ignore;
            _root.Add(_screenLayer);
            _root.Add(_bannerLayer);
            _root.Add(_modalLayer);
        }

        public T Show<T>(T screen) where T : UiScreen
        {
            CloseAllModals();
            _screenLayer.Clear();
            screen.Attach(_app);
            Current = screen;
            try { _screenLayer.Add(screen.BuildRoot()); }
            catch (Exception e)
            {
                Debug.LogException(e);
                _screenLayer.Add(UiKit.Text("Screen failed to build: " + e.Message, 20, UiKit.Red, true));
            }
            return screen;
        }

        public void RefreshCurrent()
        {
            try { Current?.Refresh(); }
            catch (Exception e) { Debug.LogException(e); }
        }

        /// <summary>Show a modal (from UiKit.Modal). Returns it so callers can close it.</summary>
        public VisualElement PushModal(VisualElement modal)
        {
            _modals.Add(modal);
            _modalLayer.Add(modal);
            return modal;
        }

        public void CloseModal(VisualElement modal)
        {
            if (modal == null) return;
            _modals.Remove(modal);
            modal.RemoveFromHierarchy();
        }

        public void CloseAllModals()
        {
            foreach (var m in _modals) m.RemoveFromHierarchy();
            _modals.Clear();
        }

        public bool HasModal => _modals.Count > 0;

        public VisualElement BannerLayer => _bannerLayer;

        /// <summary>Hide everything (a match is on screen) or show it again.</summary>
        public bool Visible { get; private set; } = true;

        public void SetVisible(bool visible)
        {
            Visible = visible;
            _root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>Simple message box with buttons. Each button closes the box, then runs its action.</summary>
        public VisualElement Message(string title, string body, params (string label, Action action, Color color)[] buttons)
        {
            var modal = UiKit.Modal(out var card, 680);
            card.Add(UiKit.Title(title, 36));
            if (!string.IsNullOrEmpty(body)) card.Add(UiKit.Text(body, 18));
            var row = UiKit.Row(); row.style.marginTop = 14;
            if (buttons == null || buttons.Length == 0) buttons = new[] { ("OK", (Action)null, UiKit.Yellow) };
            foreach (var (label, action, color) in buttons)
            {
                var a = action;
                row.Add(UiKit.Button(label, () => { CloseModal(modal); a?.Invoke(); }, color));
            }
            card.Add(row);
            return PushModal(modal);
        }

        /// <summary>"Are you sure?" confirmation.</summary>
        public void Confirm(string title, string body, string yes, Action onYes, string no = "Go back")
        {
            Message(title, body, (yes, onYes, UiKit.Red), (no, null, UiKit.Paper));
        }
    }
}
