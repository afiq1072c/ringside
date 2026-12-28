using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>Toasts: slide in from the right (top right), stay a few seconds, slide back out.</summary>
    public sealed class Toasts : MonoBehaviour
    {
        VisualElement _stack;
        readonly List<(VisualElement el, float until)> _live = new List<(VisualElement, float)>();

        public static Toasts Create(Transform parent)
        {
            var go = new GameObject("Toasts");
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Toasts>();
            var doc = UiKit.CreateDocument(go, 100);
            t._stack = new VisualElement();
            t._stack.style.position = Position.Absolute;
            t._stack.style.right = 20; t._stack.style.top = 20; t._stack.style.width = 380;
            t._stack.pickingMode = PickingMode.Ignore;
            doc.rootVisualElement.Add(t._stack);
            doc.rootVisualElement.pickingMode = PickingMode.Ignore;
            return t;
        }

        public void Show(string title, string body, float seconds = Balance.UiToastSeconds) => Show(title, body, UiKit.Yellow, seconds);

        public void Show(string title, string body, Color accent, float seconds = Balance.UiToastSeconds)
        {
            var card = UiKit.Card(UiKit.Paper, 12);
            card.style.borderLeftWidth = 10;
            card.style.borderLeftColor = accent;
            var t = UiKit.Text(title, 19, null, true);
            card.Add(t);
            if (!string.IsNullOrEmpty(body)) card.Add(UiKit.Text(body, 15, UiKit.Muted));
            card.pickingMode = PickingMode.Ignore;
            _stack.Add(card);
            _live.Add((card, Time.unscaledTime + seconds));
            Motion.Run(card, Balance.UiToastInMs, k =>
            {
                card.style.opacity = Mathf.Clamp01(k * 2f);
                Motion.SetTranslate(card, Balance.UiToastSlidePx * (1f - k), 0);
            }, () => { card.style.opacity = 1f; Motion.SetTranslate(card, 0, 0); }, Motion.OutBack);
        }

        /// <summary>Remove every toast at once (a match or replay is starting; menu toasts must not sit over its HUD).</summary>
        public void Clear()
        {
            foreach (var (el, _) in _live) { el.RemoveFromHierarchy(); }
            _live.Clear();
        }

        void Update()
        {
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var (el, until) = _live[i];
                if (Time.unscaledTime < until) continue;
                _live.RemoveAt(i);
                var e = el;
                Motion.Run(e, Balance.UiToastOutMs, k =>
                {
                    e.style.opacity = 1f - k;
                    Motion.SetTranslate(e, Balance.UiToastSlidePx * k, 0);
                }, () => e.RemoveFromHierarchy(), Motion.InCubic);
            }
        }
    }
}
