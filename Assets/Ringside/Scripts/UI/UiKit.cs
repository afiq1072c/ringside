using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>
    /// Tiny helper for code-built UI Toolkit screens in the Ringside cartoon style:
    /// bold flat colors, thick dark outlines, chunky type. Not a UI framework: just shorthand.
    /// Runtime panels here have NO theme stylesheet, so every element is styled inline
    /// (font, borders, hover) and only plain controls are used (Label, Button, ScrollView, TextField).
    /// All Labels/Buttons have rich text OFF: text from the sim/career is shown verbatim.
    /// </summary>
    public static class UiKit
    {
        public static readonly Color Ink = new Color(0.10f, 0.07f, 0.13f);
        public static readonly Color Paper = new Color(1.00f, 0.97f, 0.92f);
        public static readonly Color Red = new Color(0.88f, 0.20f, 0.17f);
        public static readonly Color Yellow = new Color(1.00f, 0.79f, 0.24f);
        public static readonly Color Blue = new Color(0.20f, 0.45f, 0.90f);
        public static readonly Color Green = new Color(0.25f, 0.70f, 0.35f);
        public static readonly Color Orange = new Color(0.96f, 0.52f, 0.16f);
        public static readonly Color Purple = new Color(0.52f, 0.28f, 0.78f);
        public static readonly Color Teal = new Color(0.12f, 0.66f, 0.68f);
        public static readonly Color Muted = new Color(0.40f, 0.36f, 0.45f);
        public static readonly Color Night = new Color(0.08f, 0.06f, 0.11f, 0.96f);
        public static readonly Color Backdrop = new Color(0.16f, 0.12f, 0.22f);
        public static readonly Color PaperDim = new Color(0.93f, 0.89f, 0.83f);

        static PanelSettings _panelSettings;
        static Font _font;

        public static Font Font
        {
            get
            {
                if (_font == null)
                {
                    try { _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch (Exception) { }
                }
                return _font;
            }
        }

        /// <summary>Creates (once) runtime PanelSettings and a UIDocument on the given GameObject.
        /// The panel sorts BELOW the match presentation panel (Ringside.Presentation.UiKit, sortingOrder 100).</summary>
        public static UIDocument CreateDocument(GameObject host, int sortOrder = 10)
        {
            if (_panelSettings == null)
            {
                _panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
                _panelSettings.name = "RingsideManagerPanel";
                _panelSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                _panelSettings.referenceResolution = new Vector2Int(Balance.UiReferenceWidth, Balance.UiReferenceHeight);
                _panelSettings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
                _panelSettings.match = 0.5f;
                _panelSettings.sortingOrder = 0;
                _panelSettings.clearColor = false;
                _panelSettings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Ringside/RingsideTheme");
            }
            // Add the document while the host is inactive so it enables once, already wired to the panel settings.
            bool wasActive = host.activeSelf;
            host.SetActive(false);
            var doc = host.AddComponent<UIDocument>();
            doc.panelSettings = _panelSettings;
            doc.sortingOrder = sortOrder;
            host.SetActive(wasActive);
            var root = doc.rootVisualElement;
            if (root != null)
            {
                if (Font != null) root.style.unityFontDefinition = new StyleFontDefinition(FontDefinition.FromFont(Font));
                root.style.color = Ink;
            }
            return doc;
        }

        public static VisualElement Fill(VisualElement e)
        {
            e.style.position = Position.Absolute;
            e.style.left = 0; e.style.right = 0; e.style.top = 0; e.style.bottom = 0;
            return e;
        }

        public static Label Text(string text, int size = 18, Color? color = null, bool bold = false)
        {
            var l = new Label(text ?? "");
            l.enableRichText = false;
            l.style.fontSize = size;
            l.style.color = color ?? Ink;
            l.style.whiteSpace = WhiteSpace.Normal;
            if (bold) l.style.unityFontStyleAndWeight = FontStyle.Bold;
            return l;
        }

        public static Label Title(string text, int size = 44, Color? color = null)
        {
            var l = Text(text, size, color, true);
            l.style.unityTextAlign = TextAnchor.MiddleLeft;
            l.style.marginBottom = 8;
            return l;
        }

        /// <summary>Big cartoon headline: thick ink outline around bright fill.</summary>
        public static Label Headline(string text, int size = 64, Color? color = null)
        {
            var l = Title(text, size, color ?? Yellow);
            l.style.unityTextOutlineColor = Ink;
            l.style.unityTextOutlineWidth = 3;
            return l;
        }

        public static VisualElement Card(Color? bg = null, float pad = 16)
        {
            var c = new VisualElement();
            c.style.backgroundColor = bg ?? Paper;
            Border(c, 4, Ink);
            Radius(c, 10);
            Pad(c, pad);
            c.style.marginBottom = 10;
            return c;
        }

        public static VisualElement Row(float gap = 8)
        {
            var r = new VisualElement();
            r.style.flexDirection = FlexDirection.Row;
            r.style.flexWrap = Wrap.Wrap;
            r.style.alignItems = Align.Center;
            return r;
        }

        public static VisualElement Column()
        {
            var c = new VisualElement();
            c.style.flexDirection = FlexDirection.Column;
            return c;
        }

        public static VisualElement Spacer(float h = 10)
        {
            var s = new VisualElement();
            s.style.height = h; s.style.flexShrink = 0;
            return s;
        }

        public static VisualElement Grow()
        {
            var s = new VisualElement();
            s.style.flexGrow = 1;
            return s;
        }

        public static Button Button(string text, Action onClick, Color? bg = null, Color? fg = null, int size = 18)
        {
            var b = new Button(onClick) { text = text ?? "" };
            b.enableRichText = false;
            b.style.fontSize = size;
            b.style.unityFontStyleAndWeight = FontStyle.Bold;
            var baseBg = bg ?? Yellow;
            b.style.backgroundColor = baseBg;
            b.style.color = fg ?? Ink;
            Border(b, 3, Ink);
            Radius(b, 8);
            b.style.paddingLeft = 14; b.style.paddingRight = 14; b.style.paddingTop = 8; b.style.paddingBottom = 8;
            b.style.marginRight = 8; b.style.marginBottom = 8; b.style.marginLeft = 0; b.style.marginTop = 0;
            b.style.minHeight = 44;
            b.style.whiteSpace = WhiteSpace.Normal;
            b.userData = baseBg;
            b.RegisterCallback<PointerEnterEvent>(_ => { if (b.enabledSelf) b.style.backgroundColor = Lighten(b.userData is Color c ? c : baseBg, 0.18f); });
            b.RegisterCallback<PointerLeaveEvent>(_ => b.style.backgroundColor = b.userData is Color c ? c : baseBg);
            b.RegisterCallback<PointerDownEvent>(_ => b.style.scale = new Scale(new Vector3(0.96f, 0.96f, 1)), TrickleDown.TrickleDown);
            b.RegisterCallback<PointerUpEvent>(_ => b.style.scale = new Scale(Vector3.one));
            b.RegisterCallback<PointerLeaveEvent>(_ => b.style.scale = new Scale(Vector3.one));
            return b;
        }

        /// <summary>Change a kit button's base color (keeps hover working).</summary>
        public static void SetButtonColor(Button b, Color c)
        {
            b.userData = c;
            b.style.backgroundColor = c;
        }

        /// <summary>Disabled look without theme styles.</summary>
        public static void SetEnabled(Button b, bool enabled)
        {
            b.SetEnabled(enabled);
            b.style.opacity = enabled ? 1f : 0.45f;
        }

        public static Color Lighten(Color c, float t) => Color.Lerp(c, Color.white, t);

        /// <summary>Horizontal bar 0..1 with a label. Used for stats, momentum, progress.</summary>
        public static VisualElement Bar(string label, float value01, Color fill, float width = 260, string valueText = null)
        {
            var row = Row();
            row.style.flexWrap = Wrap.NoWrap;
            row.style.marginBottom = 4;
            if (!string.IsNullOrEmpty(label)) { var l = Text(label, 15, null, true); l.style.width = 120; row.Add(l); }
            row.Add(Track(value01, fill, width, 16));
            if (valueText != null) { var v = Text(valueText, 14); v.style.marginLeft = 8; row.Add(v); }
            return row;
        }

        /// <summary>Bare bar track (no label).</summary>
        public static VisualElement Track(float value01, Color fill, float width, float height)
        {
            var track = new VisualElement();
            track.style.width = width; track.style.height = height;
            track.style.flexShrink = 0;
            track.style.backgroundColor = new Color(0, 0, 0, 0.12f);
            Border(track, 2, Ink);
            Radius(track, 4);
            track.style.overflow = Overflow.Hidden;
            var f = new VisualElement();
            f.style.width = Length.Percent(Mathf.Clamp01(value01) * 100f);
            f.style.height = Length.Percent(100);
            f.style.backgroundColor = fill;
            track.Add(f);
            return track;
        }

        public static Label Chip(string text, Color bg, Color? fg = null)
        {
            var c = Text(text, 13, fg ?? Ink, true);
            c.style.backgroundColor = bg;
            Border(c, 2, Ink);
            Radius(c, 6);
            c.style.paddingLeft = 6; c.style.paddingRight = 6; c.style.paddingTop = 2; c.style.paddingBottom = 2;
            c.style.marginRight = 6; c.style.marginBottom = 4;
            return c;
        }

        /// <summary>Vertical list. No theme: the scrollbars are hidden, the mouse wheel scrolls, the viewport clips.</summary>
        public static ScrollView Scroll()
        {
            var s = new ScrollView(ScrollViewMode.Vertical);
            s.style.flexGrow = 1;
            s.style.flexShrink = 1;
            s.style.minHeight = 0;
            s.style.overflow = Overflow.Hidden;
            s.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            s.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            s.verticalScroller.style.display = DisplayStyle.None;
            s.horizontalScroller.style.display = DisplayStyle.None;
            s.mouseWheelScrollSize = Balance.UiWheelScroll;
            // Without a theme stylesheet the internal layout must be set by hand (these mirror the default USS):
            // the viewport fills the view and clips; the content keeps its natural height so there is something to scroll.
            var viewportRow = s.contentViewport.parent;
            if (viewportRow != null && viewportRow != s)
            {
                viewportRow.style.flexDirection = FlexDirection.Row;
                viewportRow.style.flexGrow = 1;
                viewportRow.style.flexShrink = 1;
                viewportRow.style.minHeight = 0;
            }
            s.contentViewport.style.flexGrow = 1;
            s.contentViewport.style.flexShrink = 1;
            s.contentViewport.style.minHeight = 0;
            s.contentViewport.style.overflow = Overflow.Hidden;
            s.contentContainer.style.flexGrow = 0;
            s.contentContainer.style.flexShrink = 0;
            return s;
        }

        /// <summary>Plain text field styled by hand (no theme).</summary>
        public static TextField Field(string value, int maxLength = 32)
        {
            var f = new TextField { value = value ?? "", maxLength = maxLength };
            f.style.fontSize = 22;
            f.style.minHeight = 44;
            f.style.minWidth = 320;
            f.style.backgroundColor = Color.white;
            f.style.color = Ink;
            Border(f, 3, Ink);
            Radius(f, 8);
            f.style.paddingLeft = 10; f.style.paddingRight = 10;
            f.style.justifyContent = Justify.Center;
            return f;
        }

        /// <summary>Section heading inside a card or column.</summary>
        public static Label Section(string text, Color? color = null)
        {
            var l = Text(text.ToUpperInvariant(), 17, color ?? Muted, true);
            l.style.marginTop = 6; l.style.marginBottom = 4;
            l.style.letterSpacing = 1.5f;
            return l;
        }

        /// <summary>"Label: value" line.</summary>
        public static VisualElement KeyValue(string key, string value, Color? valueColor = null, int size = 16)
        {
            var r = Row();
            r.style.flexWrap = Wrap.NoWrap;
            r.style.marginBottom = 2;
            var k = Text(key, size, Muted, true); k.style.width = 150; k.style.flexShrink = 0;
            r.Add(k);
            var v = Text(value, size, valueColor ?? Ink); v.style.flexShrink = 1;
            r.Add(v);
            return r;
        }

        /// <summary>Full-screen dim layer with a centered card (modal). Add it to the router's modal layer.</summary>
        public static VisualElement Modal(out VisualElement card, float maxWidth = 760, Color? cardColor = null)
        {
            var overlay = Fill(new VisualElement());
            overlay.style.backgroundColor = new Color(0.03f, 0.02f, 0.05f, 0.72f);
            overlay.style.justifyContent = Justify.Center;
            overlay.style.alignItems = Align.Center;
            overlay.pickingMode = PickingMode.Position;
            card = Card(cardColor ?? Paper, 22);
            card.style.maxWidth = maxWidth;
            card.style.width = Length.Percent(90);
            card.style.maxHeight = Length.Percent(92);
            Border(card, 5, Ink);
            overlay.Add(card);
            return overlay;
        }

        /// <summary>Five font-independent stars (diamonds): full, half or empty.</summary>
        public static VisualElement StarRow(double stars, float size = 22)
        {
            var row = Row();
            row.style.flexWrap = Wrap.NoWrap;
            for (int i = 0; i < 5; i++)
            {
                double f = Math.Max(0, Math.Min(1, stars - i));
                var slot = new VisualElement();
                slot.style.width = size; slot.style.height = size;
                slot.style.marginLeft = size * 0.18f; slot.style.marginRight = size * 0.18f;
                slot.style.backgroundColor = new Color(0.82f, 0.78f, 0.72f);
                slot.style.rotate = new Rotate(45);
                Border(slot, 2, Ink);
                slot.style.overflow = Overflow.Hidden;
                var fill = new VisualElement();
                fill.style.height = Length.Percent(100);
                fill.style.width = Length.Percent(f >= 0.75 ? 100 : f >= 0.25 ? 50 : 0);
                fill.style.backgroundColor = Yellow;
                slot.Add(fill);
                row.Add(slot);
            }
            return row;
        }

        public static void Border(VisualElement e, float w, Color c)
        {
            e.style.borderTopWidth = w; e.style.borderBottomWidth = w; e.style.borderLeftWidth = w; e.style.borderRightWidth = w;
            e.style.borderTopColor = c; e.style.borderBottomColor = c; e.style.borderLeftColor = c; e.style.borderRightColor = c;
        }

        public static void Radius(VisualElement e, float r)
        {
            e.style.borderTopLeftRadius = r; e.style.borderTopRightRadius = r; e.style.borderBottomLeftRadius = r; e.style.borderBottomRightRadius = r;
        }

        public static void Pad(VisualElement e, float p)
        {
            e.style.paddingLeft = p; e.style.paddingRight = p; e.style.paddingTop = p; e.style.paddingBottom = p;
        }

        /// <summary>Stars as text without star glyphs (the runtime font may not have them).</summary>
        public static string Stars(double stars) => stars.ToString("0.0") + " stars";
    }
}
