using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>Milestone toasts: slide in at the top right, stay a few seconds, fade.</summary>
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

        public void Show(string title, string body, float seconds = Balance.UiToastSeconds)
        {
            var card = UiKit.Card(UiKit.Yellow, 12);
            card.Add(UiKit.Text(title, 20, null, true));
            if (!string.IsNullOrEmpty(body)) card.Add(UiKit.Text(body, 15));
            card.pickingMode = PickingMode.Ignore;
            _stack.Add(card);
            _live.Add((card, Time.unscaledTime + seconds));
        }

        void Update()
        {
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var (el, until) = _live[i];
                float left = until - Time.unscaledTime;
                el.style.opacity = Mathf.Clamp01(left / 0.6f);
                if (left <= 0) { el.RemoveFromHierarchy(); _live.RemoveAt(i); }
            }
        }
    }
}
