using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.Presentation
{
    /// <summary>
    /// UI Toolkit built entirely from code: one runtime UIDocument with a PanelSettings created via
    /// ScriptableObject.CreateInstance, plus small helpers for labels, buttons, bars and panels with
    /// inline styles. No UXML/USS assets, no uGUI, no TextMeshPro.
    /// </summary>
    public static class UiKit
    {
        public static readonly Color Ink = new Color(0.06f, 0.05f, 0.09f);
        public static readonly Color PanelBg = new Color(0.08f, 0.07f, 0.12f, 0.92f);
        public static readonly Color Gold = new Color(1f, 0.82f, 0.18f);
        public static readonly Color TeamA = new Color(0.95f, 0.30f, 0.25f);
        public static readonly Color TeamB = new Color(0.25f, 0.55f, 0.98f);
        public static readonly Color Muted = new Color(0.65f, 0.65f, 0.72f);
        public static readonly Color ButtonBg = new Color(0.20f, 0.18f, 0.28f);
        public static readonly Color ButtonHot = new Color(0.85f, 0.25f, 0.20f);

        static UIDocument _doc;

        public static VisualElement Root
        {
            get { Ensure(); return _doc.rootVisualElement; }
        }

        static void Ensure()
        {
            if (_doc != null) return;
            var go = new GameObject("RingsideUI");
            go.SetActive(false);
            var ps = ScriptableObject.CreateInstance<PanelSettings>();
            ps.name = "RingsideRuntimePanel";
            ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            ps.referenceResolution = new Vector2Int(1920, 1080);
            ps.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            ps.match = 0.5f;
            ps.sortingOrder = 100;
            ps.clearColor = false;
            ps.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Ringside/RingsideTheme");
            _doc = go.AddComponent<UIDocument>();
            _doc.panelSettings = ps;
            go.SetActive(true);
            EnsureEventSystem();

            var root = _doc.rootVisualElement;
            Ringside.UI.PadNav.Guard(root);
            Fill(root);
            root.pickingMode = PickingMode.Ignore;
            Ringside.UI.UiKit.UseFont(root, Ringside.UI.UiKit.FontRole.Body); // the same faces as every other screen
            root.style.color = Color.white;
        }

        /// <summary>
        /// UI Toolkit routes pointer input through an EventSystem + InputSystemUIInputModule when one exists.
        /// Created by type name so this compiles without hard references to uGUI.
        /// </summary>
        static void EnsureEventSystem()
        {
            try
            {
                var esType = Type.GetType("UnityEngine.EventSystems.EventSystem, UnityEngine.UI");
                var moduleType = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
                if (esType == null || moduleType == null)
                {
                    Debug.LogWarning("[Ringside] uGUI or the Input System package is missing: UI clicks use UI Toolkit's own input.");
                    return;
                }
                var existing = UnityEngine.Object.FindAnyObjectByType(esType) as Component;
                if (existing != null)
                {
                    // A scene EventSystem with the legacy StandaloneInputModule reads UnityEngine.Input, which throws with
                    // "Input System Package (New)" only, so no pointer event ever reaches the UI. Swap in the Input System module.
                    var go0 = existing.gameObject;
                    foreach (var m in go0.GetComponents<Component>())
                        if (m != null && m.GetType().Name == "StandaloneInputModule") UnityEngine.Object.DestroyImmediate(m);
                    if (go0.GetComponent(moduleType) == null) go0.AddComponent(moduleType);
                    return;
                }
                var go = new GameObject("EventSystem");
                go.AddComponent(esType);
                go.AddComponent(moduleType);
                UnityEngine.Object.DontDestroyOnLoad(go);
            }
            catch (Exception e) { Debug.LogWarning("[Ringside] Could not create an EventSystem: " + e.Message); }
        }

        // ------------------------------------------------------------------ element helpers

        public static VisualElement Fill(VisualElement ve)
        {
            ve.style.position = Position.Absolute;
            ve.style.left = 0; ve.style.top = 0; ve.style.right = 0; ve.style.bottom = 0;
            return ve;
        }

        /// <summary>Full-screen layer on top of everything added before it.</summary>
        public static VisualElement Overlay(string name, Color? background = null, bool blocksInput = false)
        {
            var ve = new VisualElement { name = name };
            Fill(ve);
            ve.pickingMode = blocksInput ? PickingMode.Position : PickingMode.Ignore;
            if (background.HasValue) ve.style.backgroundColor = background.Value;
            Root.Add(ve);
            return ve;
        }

        public static Label Label(string text, int size = 22, Color? color = null, bool bold = false)
        {
            var l = new Label(text);
            l.style.fontSize = size;
            l.style.color = color ?? Color.white;
            Ringside.UI.UiKit.UseFont(l, bold ? Ringside.UI.UiKit.FontRole.Bold : Ringside.UI.UiKit.FontRole.Body);
            l.style.marginBottom = 0; l.style.marginTop = 0; l.style.paddingLeft = 0; l.style.paddingRight = 0;
            l.style.whiteSpace = WhiteSpace.Normal;
            l.pickingMode = PickingMode.Ignore;
            return l;
        }

        /// <summary>A label in the game's display face, for names, scores and calls. Sizes are nominal: set them with <see cref="Ringside.UI.UiKit.DisplaySize"/> afterwards.</summary>
        public static Label Title(string text, int size, Color? color = null)
        {
            var l = Label(text, Ringside.UI.UiKit.DisplaySize(size), color);
            Ringside.UI.UiKit.UseFont(l, Ringside.UI.UiKit.FontRole.Display);
            l.style.letterSpacing = 1f;
            return l;
        }

        /// <summary>An ink edge round letters drawn over the picture.</summary>
        public static void Outline(Label l, float width = 1.5f)
        {
            l.style.unityTextOutlineColor = Ink;
            l.style.unityTextOutlineWidth = width;
        }

        public static Button Button(string text, Action onClick, Color? bg = null, int size = 22, float minWidth = 0)
        {
            var b = new Button(onClick) { text = text };
            var c = bg ?? ButtonBg;
            b.style.color = Color.white;
            if (size >= 22) { Ringside.UI.UiKit.UseFont(b, Ringside.UI.UiKit.FontRole.Display); b.style.fontSize = Ringside.UI.UiKit.DisplaySize(size); b.style.letterSpacing = 1f; }
            else { Ringside.UI.UiKit.UseFont(b, Ringside.UI.UiKit.FontRole.Bold); b.style.fontSize = size; }
            b.style.backgroundColor = c;
            Border(b, 3, Ink); Radius(b, 10);
            b.style.paddingLeft = 16; b.style.paddingRight = 16; b.style.paddingTop = 8; b.style.paddingBottom = 8;
            b.style.marginLeft = 5; b.style.marginRight = 5; b.style.marginTop = 4; b.style.marginBottom = 4;
            if (minWidth > 0) b.style.minWidth = minWidth;
            b.RegisterCallback<MouseEnterEvent>(_ => { if (b.enabledSelf) b.style.backgroundColor = Color.Lerp(c, Color.white, 0.2f); });
            b.RegisterCallback<MouseLeaveEvent>(_ => b.style.backgroundColor = c);
            b.RegisterCallback<PointerDownEvent>(_ => b.style.scale = new Scale(new Vector3(Balance.UiButtonPressScaleX, Balance.UiButtonPressScaleY, 1)), TrickleDown.TrickleDown);
            b.RegisterCallback<PointerUpEvent>(_ => b.style.scale = new Scale(Vector3.one));
            b.RegisterCallback<PointerLeaveEvent>(_ => b.style.scale = new Scale(Vector3.one));
            // Controller / keyboard focus ring.
            b.RegisterCallback<FocusInEvent>(_ => { if (Ringside.UI.UiKit.KeyboardNav) Border(b, 4, Ringside.UI.UiKit.Focus); });
            b.RegisterCallback<FocusOutEvent>(_ => Border(b, 3, Ink));
            return b;
        }

        public static void SetButtonColor(Button b, Color c) => b.style.backgroundColor = c;

        public static VisualElement Box(Color bg, float radius = 12, float padding = 12)
        {
            var ve = new VisualElement();
            ve.style.backgroundColor = bg;
            Radius(ve, radius);
            Padding(ve, padding);
            ve.pickingMode = PickingMode.Ignore;
            return ve;
        }

        public static VisualElement Row(Justify justify = Justify.FlexStart, Align align = Align.Center)
        {
            var ve = new VisualElement();
            ve.style.flexDirection = FlexDirection.Row;
            ve.style.justifyContent = justify;
            ve.style.alignItems = align;
            ve.pickingMode = PickingMode.Ignore;
            return ve;
        }

        public static VisualElement Column(Align align = Align.Stretch)
        {
            var ve = new VisualElement();
            ve.style.flexDirection = FlexDirection.Column;
            ve.style.alignItems = align;
            ve.pickingMode = PickingMode.Ignore;
            return ve;
        }

        /// <summary>A horizontal bar; returns the track, fill via out. Set with <see cref="SetBar"/>.</summary>
        public static VisualElement Bar(float width, float height, Color fillColor, out VisualElement fill, Color? track = null)
        {
            var t = new VisualElement();
            t.style.width = width; t.style.height = height;
            t.style.backgroundColor = track ?? new Color(0.15f, 0.14f, 0.2f);
            Border(t, 3, Ink); Radius(t, height / 2f);
            t.style.overflow = Overflow.Hidden;
            t.pickingMode = PickingMode.Ignore;
            fill = new VisualElement();
            fill.style.height = Length.Percent(100);
            fill.style.width = Length.Percent(50);
            fill.style.backgroundColor = fillColor;
            fill.pickingMode = PickingMode.Ignore;
            t.Add(fill);
            return t;
        }

        public static void SetBar(VisualElement fill, float fraction) => fill.style.width = Length.Percent(Mathf.Clamp01(fraction) * 100f);

        /// <summary>Chip/pill label (traits).</summary>
        public static VisualElement Chip(string text, Color bg, int size = 16)
        {
            var b = Box(bg, 14, 4);
            b.style.paddingLeft = 10; b.style.paddingRight = 10;
            b.style.marginRight = 6; b.style.marginBottom = 6;
            Border(b, 2, Ink);
            b.Add(Label(text, size, Color.white, true));
            return b;
        }

        /// <summary>Five stars drawn as boxes (font-independent): full, half or empty.</summary>
        public static VisualElement Stars(double stars, float size = 40)
        {
            var row = Row(Justify.Center);
            for (int i = 0; i < 5; i++)
            {
                double f = Math.Max(0, Math.Min(1, stars - i));
                var slot = new VisualElement();
                slot.style.width = size; slot.style.height = size;
                slot.style.marginLeft = size * 0.12f; slot.style.marginRight = size * 0.12f;
                slot.style.backgroundColor = new Color(0.25f, 0.23f, 0.3f);
                slot.style.rotate = new Rotate(45);
                Border(slot, 3, Ink);
                slot.style.overflow = Overflow.Hidden;
                var fill = new VisualElement();
                fill.style.height = Length.Percent(100);
                fill.style.width = Length.Percent(f >= 0.75 ? 100 : f >= 0.25 ? 50 : 0);
                fill.style.backgroundColor = Gold;
                slot.Add(fill);
                row.Add(slot);
            }
            return row;
        }

        public static void Border(VisualElement ve, float w, Color c)
        {
            ve.style.borderTopWidth = w; ve.style.borderBottomWidth = w; ve.style.borderLeftWidth = w; ve.style.borderRightWidth = w;
            ve.style.borderTopColor = c; ve.style.borderBottomColor = c; ve.style.borderLeftColor = c; ve.style.borderRightColor = c;
        }

        public static void Radius(VisualElement ve, float r)
        {
            ve.style.borderTopLeftRadius = r; ve.style.borderTopRightRadius = r; ve.style.borderBottomLeftRadius = r; ve.style.borderBottomRightRadius = r;
        }

        public static void Padding(VisualElement ve, float p)
        {
            ve.style.paddingLeft = p; ve.style.paddingRight = p; ve.style.paddingTop = p; ve.style.paddingBottom = p;
        }

        /// <summary>Pop-in scale animation for banners (UI tween, not a body).</summary>
        public static void Pop(VisualElement ve, float seconds = 0.25f)
        {
            Tween.Kill(ve);
            Tween.Value(seconds, t =>
            {
                float s = Mathf.LerpUnclamped(0.4f, 1f, Tween.EaseOutBack(t));
                ve.style.scale = new Scale(new Vector3(s, s, 1));
                ve.style.opacity = Mathf.Clamp01(t * 3f);
            }, null, ve);
        }

        public static void FadeOut(VisualElement ve, float seconds, Action done = null)
        {
            Tween.Kill(ve);
            Tween.Value(seconds, t => ve.style.opacity = 1f - t, done, ve);
        }
    }
}
