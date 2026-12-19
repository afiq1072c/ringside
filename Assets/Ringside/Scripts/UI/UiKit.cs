using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>
    /// Tiny helper for code-built UI Toolkit screens in the Ringside cartoon style:
    /// bold flat colors, thick dark outlines, chunky type. Not a UI framework: just shorthand.
    /// </summary>
    public static class UiKit
    {
        public static readonly Color Ink = new Color(0.10f, 0.07f, 0.13f);
        public static readonly Color Paper = new Color(1.00f, 0.97f, 0.92f);
        public static readonly Color Red = new Color(0.88f, 0.20f, 0.17f);
        public static readonly Color Yellow = new Color(1.00f, 0.79f, 0.24f);
        public static readonly Color Blue = new Color(0.20f, 0.45f, 0.90f);
        public static readonly Color Green = new Color(0.25f, 0.70f, 0.35f);
        public static readonly Color Muted = new Color(0.40f, 0.36f, 0.45f);
        public static readonly Color Night = new Color(0.08f, 0.06f, 0.11f, 0.96f);

        static PanelSettings _panelSettings;

        /// <summary>Creates (once) runtime PanelSettings and a UIDocument on the given GameObject.</summary>
        public static UIDocument CreateDocument(GameObject host, int sortOrder = 10)
        {
            if (_panelSettings == null)
            {
                _panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
                _panelSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                _panelSettings.referenceResolution = new Vector2Int(1600, 900);
                _panelSettings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
                _panelSettings.match = 0.5f;
            }
            var doc = host.AddComponent<UIDocument>();
            doc.panelSettings = _panelSettings;
            doc.sortingOrder = sortOrder;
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
            var l = new Label(text);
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

        public static VisualElement Card(Color? bg = null, float pad = 16)
        {
            var c = new VisualElement();
            c.style.backgroundColor = bg ?? Paper;
            Border(c, 4, Ink);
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

        public static Button Button(string text, Action onClick, Color? bg = null, Color? fg = null, int size = 18)
        {
            var b = new Button(onClick) { text = text };
            b.style.fontSize = size;
            b.style.unityFontStyleAndWeight = FontStyle.Bold;
            b.style.backgroundColor = bg ?? Yellow;
            b.style.color = fg ?? Ink;
            Border(b, 3, Ink);
            b.style.paddingLeft = 14; b.style.paddingRight = 14; b.style.paddingTop = 8; b.style.paddingBottom = 8;
            b.style.marginRight = 8; b.style.marginBottom = 8;
            b.style.minHeight = 44;
            return b;
        }

        /// <summary>Horizontal bar 0..1 with a label. Used for stats, momentum, progress.</summary>
        public static VisualElement Bar(string label, float value01, Color fill, float width = 260, string valueText = null)
        {
            var row = Row();
            row.style.marginBottom = 4;
            var l = Text(label, 15, null, true); l.style.width = 120; row.Add(l);
            var track = new VisualElement();
            track.style.width = width; track.style.height = 16;
            track.style.backgroundColor = new Color(0, 0, 0, 0.12f);
            Border(track, 2, Ink);
            var f = new VisualElement();
            f.style.width = Length.Percent(Mathf.Clamp01(value01) * 100f);
            f.style.height = Length.Percent(100);
            f.style.backgroundColor = fill;
            track.Add(f); row.Add(track);
            if (valueText != null) { var v = Text(valueText, 14); v.style.marginLeft = 8; row.Add(v); }
            return row;
        }

        public static Label Chip(string text, Color bg, Color? fg = null)
        {
            var c = Text(text, 13, fg ?? Ink, true);
            c.style.backgroundColor = bg;
            Border(c, 2, Ink);
            c.style.paddingLeft = 6; c.style.paddingRight = 6; c.style.paddingTop = 2; c.style.paddingBottom = 2;
            c.style.marginRight = 6; c.style.marginBottom = 4;
            return c;
        }

        public static ScrollView Scroll()
        {
            var s = new ScrollView(ScrollViewMode.Vertical);
            s.style.flexGrow = 1;
            return s;
        }

        public static void Border(VisualElement e, float w, Color c)
        {
            e.style.borderTopWidth = w; e.style.borderBottomWidth = w; e.style.borderLeftWidth = w; e.style.borderRightWidth = w;
            e.style.borderTopColor = c; e.style.borderBottomColor = c; e.style.borderLeftColor = c; e.style.borderRightColor = c;
        }

        public static void Pad(VisualElement e, float p)
        {
            e.style.paddingLeft = p; e.style.paddingRight = p; e.style.paddingTop = p; e.style.paddingBottom = p;
        }

        public static string Stars(double stars)
        {
            int full = (int)Math.Floor(stars);
            bool half = stars - full >= 0.5;
            return new string('★', full) + (half ? "½" : "") + $" ({stars:0.0})";
        }
    }
}
