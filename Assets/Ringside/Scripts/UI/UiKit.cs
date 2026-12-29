using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>
    /// Tiny helper for code-built UI Toolkit screens in the Ringside style: bold flat colors on a dark
    /// backdrop, paper cards with a thick ink outline and a darker "shadow" bottom edge, a modern body face
    /// (Outfit) and a blocky pixel display face (Jersey 10) for headlines and big buttons. Not a UI framework: shorthand.
    /// Everything is styled inline; the theme stylesheet only supplies control internals (text field, scroller).
    /// All Labels/Buttons have rich text OFF: text from the sim/career is shown verbatim.
    /// Buttons animate (hover lift, press squash, keyboard focus ring) and ignore clicks while a screen transition runs.
    /// </summary>
    public static class UiKit
    {
        public static readonly Color Ink = new Color(0.10f, 0.07f, 0.13f);
        public static readonly Color Paper = new Color(1.00f, 0.97f, 0.92f);
        public static readonly Color Red = new Color(0.90f, 0.22f, 0.20f);
        public static readonly Color Yellow = new Color(1.00f, 0.80f, 0.26f);
        public static readonly Color Blue = new Color(0.22f, 0.47f, 0.92f);
        public static readonly Color Green = new Color(0.27f, 0.72f, 0.40f);
        public static readonly Color Orange = new Color(0.97f, 0.55f, 0.18f);
        public static readonly Color Purple = new Color(0.54f, 0.31f, 0.80f);
        public static readonly Color Teal = new Color(0.13f, 0.66f, 0.68f);
        public static readonly Color Muted = new Color(0.42f, 0.38f, 0.47f);
        public static readonly Color Night = new Color(0.06f, 0.04f, 0.09f, 0.97f);
        public static readonly Color Backdrop = new Color(0.13f, 0.10f, 0.19f);
        public static readonly Color BackdropHi = new Color(0.19f, 0.15f, 0.27f);
        public static readonly Color PaperDim = new Color(0.92f, 0.88f, 0.82f);
        public static readonly Color Disabled = new Color(0.70f, 0.67f, 0.70f);
        public static readonly Color Focus = new Color(0.35f, 0.80f, 1.00f);

        /// <summary>True while the player is moving around with Tab / arrows (focus rings show); a mouse press clears it.</summary>
        public static bool KeyboardNav;

        static PanelSettings _panelSettings;
        static Font _font;

        /// <summary>The built-in fallback face (always available).</summary>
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

        // ------------------------------------------------------------------ fonts

        public enum FontRole { Body, Semi, Bold, Display }

        static bool _fontsTried;
        static readonly StyleFontDefinition[] _defs = new StyleFontDefinition[4];
        static readonly bool[] _hasDef = new bool[4];

        /// <summary>The project keeps statics between play sessions, but the font assets made below die with each one.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetFonts()
        {
            _fontsTried = false;
            Array.Clear(_hasDef, 0, _hasDef.Length);
            Array.Clear(_defs, 0, _defs.Length);
        }

        /// <summary>Outfit (body: regular / semibold / bold) and Jersey 10 (display), both SIL OFL, from Resources/Ringside/Fonts.
        /// Each becomes a dynamic SDF FontAsset; missing glyphs fall back to the body face, then LegacyRuntime.</summary>
        static void LoadFonts()
        {
            if (_fontsTried) return;
            _fontsTried = true;
            FontAsset legacy = null;
            try { if (Font != null) legacy = FontAsset.CreateFontAsset(Font); } catch (Exception e) { Debug.LogWarning("[Ringside] fallback font asset: " + e.Message); }
            var body = MakeAsset("Outfit-Regular");
            var semi = MakeAsset("Outfit-SemiBold");
            var bold = MakeAsset("Outfit-Bold");
            var display = MakeAsset("Jersey10-Regular");
            AddFallbacks(body, legacy);
            AddFallbacks(semi, body, legacy);
            AddFallbacks(bold, body, legacy);
            AddFallbacks(display, bold, body, legacy);
            if (body != null && bold != null)
            {
                // FontStyle.Bold anywhere (theme, other code) picks the real bold face, not a faux-bold.
                try
                {
                    var table = body.fontWeightTable;
                    if (table != null && table.Length > 7) { table[7].regularTypeface = bold; table[6].regularTypeface = semi ?? bold; }
                }
                catch (Exception e) { Debug.LogWarning("[Ringside] font weight table: " + e.Message); }
            }
            Set(FontRole.Body, body ?? legacy);
            Set(FontRole.Semi, semi ?? body ?? legacy);
            Set(FontRole.Bold, bold ?? body ?? legacy);
            Set(FontRole.Display, display ?? bold ?? legacy);
        }

        static FontAsset MakeAsset(string file)
        {
            try
            {
                var f = Resources.Load<Font>("Ringside/Fonts/" + file);
                if (f == null) { Debug.LogWarning("[Ringside] font missing: " + file + " (falling back to the built-in font)"); return null; }
                var a = FontAsset.CreateFontAsset(f);
                if (a != null) a.name = file;
                return a;
            }
            catch (Exception e) { Debug.LogWarning("[Ringside] font " + file + " failed: " + e.Message); return null; }
        }

        static void AddFallbacks(FontAsset a, params FontAsset[] fallbacks)
        {
            if (a == null) return;
            try
            {
                if (a.fallbackFontAssetTable == null) a.fallbackFontAssetTable = new List<FontAsset>();
                foreach (var f in fallbacks) if (f != null && f != a) a.fallbackFontAssetTable.Add(f);
            }
            catch (Exception e) { Debug.LogWarning("[Ringside] font fallback: " + e.Message); }
        }

        static void Set(FontRole r, FontAsset a)
        {
            if (a == null) return;
            _defs[(int)r] = new StyleFontDefinition(FontDefinition.FromSDFFont(a));
            _hasDef[(int)r] = true;
        }

        /// <summary>Apply a font role to an element (Bold/Semi use the real weights, so the style weight stays Normal).</summary>
        public static void UseFont(VisualElement e, FontRole role)
        {
            LoadFonts();
            if (_hasDef[(int)role])
            {
                e.style.unityFontDefinition = _defs[(int)role];
                e.style.unityFontStyleAndWeight = FontStyle.Normal;
            }
            else
            {
                if (Font != null) e.style.unityFontDefinition = new StyleFontDefinition(FontDefinition.FromFont(Font));
                e.style.unityFontStyleAndWeight = role == FontRole.Body ? FontStyle.Normal : FontStyle.Bold;
            }
        }

        /// <summary>Display-face size for a nominal size (the condensed face reads smaller).</summary>
        public static int DisplaySize(int size) => Mathf.RoundToInt(size * Balance.UiDisplayFontScale);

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
            host.AddComponent<PadGuard>();
            doc.sortingOrder = sortOrder;
            host.SetActive(wasActive);
            var root = doc.rootVisualElement;
            if (root != null)
            {
                UseFont(root, FontRole.Body);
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
            l.style.fontSize = Mathf.Max(size, Balance.UiMinTextSize);
            l.style.color = color ?? Ink;
            l.style.whiteSpace = WhiteSpace.Normal;
            UseFont(l, bold ? FontRole.Bold : FontRole.Body);
            return l;
        }

        /// <summary>Takes away the space Unity's own theme puts around every label: several lines close together grow too tall by it.</summary>
        public static T Tight<T>(T words) where T : VisualElement
        {
            words.style.marginTop = words.style.marginBottom = words.style.paddingTop = words.style.paddingBottom = 0;
            return words;
        }

        /// <summary>Title in the display face.</summary>
        public static Label Title(string text, int size = 44, Color? color = null)
        {
            var l = Text(text, DisplaySize(size), color, false);
            UseFont(l, FontRole.Display);
            l.style.unityTextAlign = TextAnchor.MiddleLeft;
            l.style.marginBottom = Balance.UiSpaceS;
            l.style.letterSpacing = 1f;
            return l;
        }

        /// <summary>Big cartoon headline: display face, thick ink outline around a bright fill.</summary>
        public static Label Headline(string text, int size = 64, Color? color = null)
        {
            var l = Title(text, size, color ?? Yellow);
            l.style.unityTextOutlineColor = Ink;
            l.style.unityTextOutlineWidth = size >= 80 ? 2.5f : 1.5f;
            return l;
        }

        /// <summary>Paper card: ink outline, rounded, with a thicker darker bottom edge as its "shadow".</summary>
        public static VisualElement Card(Color? bg = null, float pad = 16)
        {
            var c = new VisualElement();
            var col = bg ?? Paper;
            c.style.backgroundColor = col;
            Border(c, Balance.UiCardBorder, Ink);
            c.style.borderBottomWidth = Balance.UiCardShadow;
            Radius(c, Balance.UiCardRadius);
            Pad(c, pad);
            c.style.paddingBottom = pad + 2;
            c.style.marginBottom = Balance.UiSpaceM;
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

        sealed class ButtonState
        {
            public Color Base;
            public Color Border = Ink;
            public bool Hover, Down, Focus, Disabled;
        }

        /// <summary>
        /// Kit button: real Button with its text (the QA bot finds buttons by text). Hover lifts and lightens,
        /// press squashes, keyboard focus shows a ring; clicks during a screen transition are ignored.
        /// Size 22+ uses the display face.
        /// </summary>
        public static Button Button(string text, Action onClick, Color? bg = null, Color? fg = null, int size = 18)
        {
            Button b = null;
            b = new Button(() =>
            {
                if (Motion.InputLocked) return;
                UiSound.Play(UiSfx.Click);
                onClick?.Invoke();
            }) { text = text ?? "" };
            b.enableRichText = false;
            var st = new ButtonState { Base = bg ?? Yellow };
            b.userData = st;
            if (size >= 22) { UseFont(b, FontRole.Display); b.style.fontSize = DisplaySize(size); b.style.letterSpacing = 1f; }
            else { UseFont(b, FontRole.Bold); b.style.fontSize = size; }
            b.style.color = fg ?? Ink;
            b.style.backgroundColor = st.Base;
            Border(b, 3, Ink);
            b.style.borderBottomWidth = 5;
            Radius(b, 10);
            b.style.paddingLeft = 16; b.style.paddingRight = 16; b.style.paddingTop = 7; b.style.paddingBottom = 7;
            b.style.marginRight = Balance.UiSpaceS; b.style.marginBottom = Balance.UiSpaceS; b.style.marginLeft = 0; b.style.marginTop = 0;
            b.style.minHeight = 44;
            b.style.whiteSpace = WhiteSpace.Normal;
            b.style.unityTextAlign = TextAnchor.MiddleCenter;
            if (!Motion.Reduced)
            {
                b.style.transitionProperty = new List<StylePropertyName> { "translate", "scale", "background-color", "border-top-color" };
                b.style.transitionDuration = new List<TimeValue> { new TimeValue(Balance.UiButtonTransitionMs, TimeUnit.Millisecond) };
                b.style.transitionTimingFunction = new List<EasingFunction> { new EasingFunction(EasingMode.EaseOutCubic) };
            }
            b.RegisterCallback<PointerEnterEvent>(_ => { st.Hover = true; ApplyButton(b); if (!st.Disabled) UiSound.Play(UiSfx.Hover, 0.5f); });
            b.RegisterCallback<PointerLeaveEvent>(_ => { st.Hover = false; st.Down = false; ApplyButton(b); });
            b.RegisterCallback<PointerDownEvent>(_ => { st.Down = true; ApplyButton(b); }, TrickleDown.TrickleDown);
            b.RegisterCallback<PointerUpEvent>(_ => { st.Down = false; ApplyButton(b); });
            b.RegisterCallback<PointerCancelEvent>(_ => { st.Down = false; ApplyButton(b); });
            b.RegisterCallback<FocusInEvent>(_ =>
            {
                st.Focus = KeyboardNav;
                ApplyButton(b);
                if (KeyboardNav) b.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(b);
            });
            b.RegisterCallback<FocusOutEvent>(_ => { st.Focus = false; ApplyButton(b); });
            return b;
        }

        static void ApplyButton(Button b)
        {
            if (!(b.userData is ButtonState st)) return;
            bool live = !st.Disabled && b.enabledSelf;
            var bg = !live ? Disabled : st.Down ? Color.Lerp(st.Base, Ink, 0.12f) : st.Hover ? Lighten(st.Base, 0.2f) : st.Base;
            b.style.backgroundColor = bg;
            float lift = live && st.Hover && !st.Down ? -Balance.UiButtonLiftPx : live && st.Down ? 1f : 0f;
            b.style.translate = new Translate(0, lift);
            b.style.scale = new Scale(live && st.Down ? new Vector3(Balance.UiButtonPressScaleX, Balance.UiButtonPressScaleY, 1) : st.Focus ? new Vector3(1.04f, 1.04f, 1) : Vector3.one);
            var edge = st.Focus ? Focus : st.Border;
            b.style.borderTopColor = edge; b.style.borderLeftColor = edge; b.style.borderRightColor = edge; b.style.borderBottomColor = edge;
        }

        /// <summary>Change a kit button's base color (keeps hover working).</summary>
        public static void SetButtonColor(Button b, Color c)
        {
            if (b.userData is ButtonState st) { st.Base = c; ApplyButton(b); }
            else b.style.backgroundColor = c;
        }

        /// <summary>Change a kit button's outline color and width (keeps hover / focus working).</summary>
        public static void SetButtonBorder(Button b, Color c, float width)
        {
            Border(b, width, c);
            b.style.borderBottomWidth = width + 2;
            if (b.userData is ButtonState st) { st.Border = c; ApplyButton(b); }
        }

        /// <summary>Clearly disabled: grey fill, faded, no hover; enabled again restores the base color.</summary>
        public static void SetEnabled(Button b, bool enabled)
        {
            b.SetEnabled(enabled);
            if (b.userData is ButtonState st) { st.Disabled = !enabled; ApplyButton(b); }
            b.style.opacity = enabled ? 1f : 0.55f;
        }

        public static Color Lighten(Color c, float t) => Color.Lerp(c, Color.white, t);

        /// <summary>Horizontal bar 0..1 with a label. Used for stats, momentum, progress.
        /// The fill is named "fill" and the number "value" (so callers can animate them).</summary>
        public static VisualElement Bar(string label, float value01, Color fill, float width = 260, string valueText = null)
        {
            var row = Row();
            row.style.flexWrap = Wrap.NoWrap;
            row.style.marginBottom = 5;
            if (!string.IsNullOrEmpty(label)) { var l = Text(label, 15, null, false); UseFont(l, FontRole.Semi); l.style.width = 120; l.style.flexShrink = 0; row.Add(l); }
            var track = Track(value01, fill, width, 16);
            track.style.flexShrink = 1;
            row.Add(track);
            if (valueText != null)
            {
                var v = Text(valueText, 15, null, true);
                v.name = "value";
                v.style.marginLeft = Balance.UiSpaceS;
                v.style.minWidth = 52;
                v.style.unityTextAlign = TextAnchor.MiddleRight;
                v.style.flexShrink = 0;
                row.Add(v);
            }
            return row;
        }

        /// <summary>Bare bar track (no label). Fill child is named "fill".</summary>
        public static VisualElement Track(float value01, Color fill, float width, float height)
        {
            var track = new VisualElement();
            track.style.width = width; track.style.height = height;
            track.style.maxWidth = Length.Percent(100);
            track.style.flexShrink = 0;
            track.style.backgroundColor = new Color(0, 0, 0, 0.12f);
            Border(track, 2, Ink);
            Radius(track, Mathf.Min(8, height / 2));
            track.style.overflow = Overflow.Hidden;
            var f = new VisualElement { name = "fill" };
            f.style.width = Length.Percent(Mathf.Clamp01(value01) * 100f);
            f.style.height = Length.Percent(100);
            f.style.backgroundColor = fill;
            // A light top highlight gives the fill a little depth.
            var hi = new VisualElement { pickingMode = PickingMode.Ignore };
            hi.style.position = Position.Absolute; hi.style.left = 0; hi.style.right = 0; hi.style.top = 0;
            hi.style.height = Length.Percent(35);
            hi.style.backgroundColor = new Color(1, 1, 1, 0.22f);
            f.Add(hi);
            track.Add(f);
            return track;
        }

        public static Label Chip(string text, Color bg, Color? fg = null)
        {
            var c = Text(text, 15, fg ?? Ink, true);
            c.style.backgroundColor = bg;
            Border(c, 2, Ink);
            Radius(c, 9);
            c.style.paddingLeft = 8; c.style.paddingRight = 8; c.style.paddingTop = 2; c.style.paddingBottom = 2;
            c.style.marginRight = 6; c.style.marginBottom = 4;
            c.style.whiteSpace = WhiteSpace.NoWrap;
            c.style.flexShrink = 0;
            return c;
        }

        /// <summary>Vertical list with a slim scrollbar (auto), wheel scrolling and a clipped viewport.</summary>
        public static ScrollView Scroll()
        {
            var s = new ScrollView(ScrollViewMode.Vertical);
            s.style.flexGrow = 1;
            s.style.flexShrink = 1;
            s.style.minHeight = 0;
            s.style.overflow = Overflow.Hidden;
            s.verticalScrollerVisibility = ScrollerVisibility.Auto;
            s.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            s.horizontalScroller.style.display = DisplayStyle.None;
            s.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
            s.mouseWheelScrollSize = Balance.UiWheelScroll;
            var vs = s.verticalScroller;
            vs.style.width = 10;
            vs.style.marginLeft = 4;
            vs.style.opacity = 0.6f;
            vs.style.borderLeftWidth = 0; vs.style.borderRightWidth = 0;
            // The scroller's arrow buttons are noise at this size.
            if (vs.lowButton != null) vs.lowButton.style.display = DisplayStyle.None;
            if (vs.highButton != null) vs.highButton.style.display = DisplayStyle.None;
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
            UseFont(f, FontRole.Semi);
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
            var l = Text(text.ToUpperInvariant(), 15, color ?? Muted, false);
            UseFont(l, FontRole.Semi);
            l.style.marginTop = 4; l.style.marginBottom = 6;
            l.style.letterSpacing = 2f;
            return l;
        }

        /// <summary>"Label: value" line.</summary>
        public static VisualElement KeyValue(string key, string value, Color? valueColor = null, int size = 16)
        {
            var r = Row();
            r.style.flexWrap = Wrap.NoWrap;
            r.style.marginBottom = 2;
            var k = Text(key, size, Muted, false); UseFont(k, FontRole.Semi); k.style.width = 150; k.style.flexShrink = 0;
            r.Add(k);
            var v = Text(value, size, valueColor ?? Ink); v.style.flexShrink = 1;
            r.Add(v);
            return r;
        }

        public const string ModalCardClass = "rs-modal-card";

        /// <summary>Full-screen dim layer with a centered card (modal). Add it to the router's modal layer.</summary>
        public static VisualElement Modal(out VisualElement card, float maxWidth = 760, Color? cardColor = null)
        {
            var overlay = Fill(new VisualElement());
            overlay.style.backgroundColor = new Color(0.03f, 0.02f, 0.05f, 0.72f);
            overlay.style.justifyContent = Justify.Center;
            overlay.style.alignItems = Align.Center;
            overlay.pickingMode = PickingMode.Position;
            card = Card(cardColor ?? Paper, 22);
            card.name = "ModalCard";
            card.AddToClassList(ModalCardClass);
            card.style.maxWidth = maxWidth;
            card.style.width = Length.Percent(90);
            card.style.maxHeight = Length.Percent(92);
            Border(card, 4, Ink);
            card.style.borderBottomWidth = 9;
            overlay.Add(card);
            return overlay;
        }

        /// <summary>Five font-independent stars (diamonds): full, half or empty.</summary>
        public static VisualElement StarRow(double stars, float size = 22)
        {
            var row = Row();
            row.style.flexWrap = Wrap.NoWrap;
            // A dark strip behind them: yellow stars on a yellow card (a won match) looked empty.
            row.style.backgroundColor = Ink;
            row.style.alignSelf = Align.FlexStart;
            row.style.paddingLeft = size * 0.2f; row.style.paddingRight = size * 0.2f;
            row.style.paddingTop = size * 0.28f; row.style.paddingBottom = size * 0.28f;
            Radius(row, 6);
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
