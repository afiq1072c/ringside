using System;
using Ringside.Sim;
using UnityEngine;
using UnityEngine.UIElements;
using UIK = Ringside.UI.UiKit;

namespace Ringside.Presentation
{
    /// <summary>What the corner panel shows this frame. Built by MatchDirector from the simulator's corner queries.</summary>
    public struct CornerState
    {
        public bool Visible, Enabled;
        public int FireUpLeft; public bool FireUpCan, FireUpHot; public int RallyTicks;
        public int FinishLeft; public bool FinishCan, FinishWindowOpen; public int FinishActive, FinishWindowSeconds;
        public int BraceLeft; public bool BraceCan; public int BraceActive;
        public int WorkLeft; public bool WorkCan, HeatIsMine; public int WorkActive; public BodyPart Part;
        public Tactics Stance; public bool StanceCan; public int StanceCooldown;
    }

    /// <summary>
    /// The corner (docs/CORNER_DESIGN.md), bottom-left, about 400x200: four contextual shouts in a 2x2 grid and a
    /// 3-way stance toggle with a one-line effect. Each shout is a real Button (the autoplay bot finds buttons by text)
    /// with a key cap, charge pips and a status line. A shout lights and pulses when it is relevant, shows a draining
    /// bar while its effect is live, and says why when it is not available yet. Optional: a match never needs it.
    /// Also owns the corner's speech bubble and the "what changed" floaters under the momentum bars.
    /// </summary>
    public sealed class CornerPanel
    {
        public const string FireUpText = "FIRE UP!", FinishText = "GO FOR THE FINISH!", BraceText = "WATCH THE COUNTER!";
        public static readonly string[] StanceText = { "BALANCED", "AGGRESSIVE", "DEFENSIVE" }; // indexed by (int)Tactics
        public static readonly string[] StanceLine =
        {
            "Let them wrestle their match.",
            "More big moves. Hits harder, leaves openings.",
            "Rest holds. Absorbs damage, less offense.",
        };
        static readonly Tactics[] StanceOrder = { Tactics.Aggressive, Tactics.Balanced, Tactics.Defensive };

        public static readonly Color FireUpColor = new Color(0.18f, 0.55f, 0.30f);
        public static readonly Color FinishColor = new Color(0.80f, 0.22f, 0.18f);
        public static readonly Color BraceColor = new Color(0.20f, 0.42f, 0.78f);
        public static readonly Color WorkColor = new Color(0.85f, 0.48f, 0.14f);
        public static readonly Color Paper = new Color(1.00f, 0.97f, 0.92f);
        static readonly Color Dim = new Color(0.16f, 0.15f, 0.21f);

        public Action OnFireUp, OnFinish, OnBrace, OnWork;
        public Action<Tactics> OnStance;

        public VisualElement Root => _panel;

        sealed class Shout
        {
            public Button Button;
            public Label Status;
            public VisualElement Glow, Live, LiveFill, Pips;
            public Color Color;
            public int Charges = -1, Max;
            public string Text, StatusText;
            public bool Enabled = true, Hot;
            public string Key;
        }

        readonly VisualElement _panel, _bubble, _layer;
        readonly Label _bubbleText, _bubbleSub, _stanceLine, _stanceKey;
        readonly Shout _fire, _finish, _brace, _work;
        readonly Button[] _stance = new Button[3];
        Tactics _shownStance = (Tactics)(-1);
        bool _visible = true, _hiddenForEntrance;
        int _stanceCooldownShown = -1;

        public CornerPanel(VisualElement hudRoot)
        {
            _layer = hudRoot;
            _panel = new VisualElement { name = "Corner" };
            _panel.pickingMode = PickingMode.Ignore; // only the buttons take the pointer
            _panel.style.position = Position.Absolute;
            _panel.style.left = 16; _panel.style.bottom = 12; _panel.style.width = 440;
            _panel.style.backgroundColor = new Color(0.05f, 0.04f, 0.08f, 0.86f);
            UiKit.Border(_panel, 3, UiKit.Ink); UiKit.Radius(_panel, 12);
            _panel.style.paddingLeft = 8; _panel.style.paddingRight = 8; _panel.style.paddingTop = 4; _panel.style.paddingBottom = 8;

            // header: YOUR CORNER ........ optional
            var head = UiKit.Row(Justify.SpaceBetween, Align.Center);
            var title = UiKit.Label("YOUR CORNER", 24, UiKit.Gold, false);
            UIK.UseFont(title, UIK.FontRole.Display);
            var opt = UiKit.Label("optional", 14, UiKit.Muted, false);
            UIK.UseFont(opt, UIK.FontRole.Body);
            head.Add(title); head.Add(opt);
            _panel.Add(head);

            // 2x2 shouts
            var grid = new VisualElement();
            grid.pickingMode = PickingMode.Ignore;
            grid.style.flexDirection = FlexDirection.Row;
            grid.style.flexWrap = Wrap.Wrap;
            grid.style.justifyContent = Justify.SpaceBetween;
            _fire = MakeShout(grid, FireUpText, "P", FireUpColor, Balance.PepTalkUses, () => OnFireUp?.Invoke());
            _finish = MakeShout(grid, FinishText, "F", FinishColor, Balance.CallFinishUses, () => OnFinish?.Invoke());
            _brace = MakeShout(grid, BraceText, "C", BraceColor, Balance.BraceUses, () => OnBrace?.Invoke());
            _work = MakeShout(grid, "WORK THE BODY!", "W", WorkColor, Balance.WorkPartUses, () => OnWork?.Invoke());
            _panel.Add(grid);

            // stance: [AGGRESSIVE][BALANCED][DEFENSIVE] [T]
            var stanceRow = UiKit.Row(Justify.SpaceBetween, Align.Center);
            stanceRow.style.marginTop = 4;
            var seg = UiKit.Row(Justify.FlexStart, Align.Center);
            seg.style.backgroundColor = UiKit.Ink;
            UiKit.Radius(seg, 9);
            UiKit.Border(seg, 2, UiKit.Ink);
            for (int i = 0; i < 3; i++)
            {
                var t = StanceOrder[i];
                var b = new Button(() => OnStance?.Invoke(t)) { text = StanceText[(int)t] };
                UIK.UseFont(b, UIK.FontRole.Display);
                b.style.fontSize = 21;
                b.style.color = Color.white;
                b.style.backgroundColor = Dim;
                b.style.width = 124; b.style.height = 32;
                b.style.marginLeft = i == 0 ? 0 : 2; b.style.marginRight = 0; b.style.marginTop = 0; b.style.marginBottom = 0;
                b.style.paddingLeft = 2; b.style.paddingRight = 2; b.style.paddingTop = 0; b.style.paddingBottom = 0;
                UiKit.Border(b, 0, UiKit.Ink);
                float l = i == 0 ? 7 : 0, r = i == 2 ? 7 : 0;
                b.style.borderTopLeftRadius = l; b.style.borderBottomLeftRadius = l;
                b.style.borderTopRightRadius = r; b.style.borderBottomRightRadius = r;
                b.tooltip = StanceLine[(int)t];
                b.focusable = false;
                b.RegisterCallback<ClickEvent>(_ => Ringside.UI.UiSound.Play(Ringside.UI.UiSfx.Click));
                _stance[i] = b;
                seg.Add(b);
            }
            stanceRow.Add(seg);
            _stanceKey = KeyCap("T");
            _stanceKey.style.position = Position.Relative;
            stanceRow.Add(_stanceKey);
            _panel.Add(stanceRow);
            _stanceLine = UiKit.Label("", 15, UiKit.Muted, false);
            UIK.UseFont(_stanceLine, UIK.FontRole.Body);
            _stanceLine.style.marginTop = 2; _stanceLine.style.marginLeft = 2;
            _panel.Add(_stanceLine);
            hudRoot.Add(_panel);

            // speech bubble from the corner (above the panel, tail pointing down at it)
            _bubble = new VisualElement { name = "CornerBubble" };
            _bubble.style.position = Position.Absolute;
            _bubble.style.left = 28; _bubble.style.bottom = 236;
            _bubble.style.backgroundColor = Paper;
            UiKit.Border(_bubble, 3, UiKit.Ink); UiKit.Radius(_bubble, 14);
            _bubble.style.paddingLeft = 14; _bubble.style.paddingRight = 16; _bubble.style.paddingTop = 4; _bubble.style.paddingBottom = 6;
            _bubble.pickingMode = PickingMode.Ignore;
            _bubbleText = UiKit.Label("", 34, UiKit.Ink, false);
            UIK.UseFont(_bubbleText, UIK.FontRole.Display);
            _bubbleSub = UiKit.Label("", 14, new Color(0.35f, 0.32f, 0.40f), false);
            UIK.UseFont(_bubbleSub, UIK.FontRole.Semi);
            _bubble.Add(_bubbleText); _bubble.Add(_bubbleSub);
            var tail = new VisualElement();
            tail.style.position = Position.Absolute;
            tail.style.left = 26; tail.style.bottom = -11;
            tail.style.width = 18; tail.style.height = 18;
            tail.style.backgroundColor = Paper;
            tail.style.rotate = new Rotate(45);
            tail.style.borderRightWidth = 3; tail.style.borderBottomWidth = 3;
            tail.style.borderRightColor = UiKit.Ink; tail.style.borderBottomColor = UiKit.Ink;
            tail.pickingMode = PickingMode.Ignore;
            _bubble.Add(tail);
            _bubble.style.opacity = 0;
            hudRoot.Add(_bubble);
        }

        Shout MakeShout(VisualElement parent, string text, string key, Color color, int max, Action onClick)
        {
            var s = new Shout { Color = color, Max = max, Text = text, Key = key };
            var b = new Button(onClick) { text = text };
            UIK.UseFont(b, UIK.FontRole.Display);
            b.style.fontSize = 23;
            b.style.color = Color.white;
            b.style.backgroundColor = color;
            b.style.width = 208; b.style.height = 54;
            b.style.marginLeft = 0; b.style.marginRight = 0; b.style.marginTop = 4; b.style.marginBottom = 0;
            b.style.paddingLeft = 34; b.style.paddingRight = 6; b.style.paddingTop = 0; b.style.paddingBottom = 12;
            b.style.unityTextAlign = TextAnchor.MiddleLeft;
            b.style.whiteSpace = WhiteSpace.NoWrap;
            b.style.overflow = Overflow.Hidden;
            UiKit.Border(b, 3, UiKit.Ink); UiKit.Radius(b, 9);
            b.focusable = false;
            b.tooltip = text + "  [" + key + "]";
            b.RegisterCallback<ClickEvent>(_ => Ringside.UI.UiSound.Play(Ringside.UI.UiSfx.Click));

            var cap = KeyCap(key);
            cap.style.left = 6; cap.style.top = 9;
            b.Add(cap);

            s.Pips = UiKit.Row(Justify.FlexEnd, Align.Center);
            s.Pips.style.position = Position.Absolute;
            s.Pips.style.right = 7; s.Pips.style.bottom = 6;
            s.Pips.pickingMode = PickingMode.Ignore;
            for (int i = 0; i < max; i++)
            {
                var p = new VisualElement();
                p.style.width = 9; p.style.height = 9; p.style.marginLeft = 3;
                UiKit.Radius(p, 5); UiKit.Border(p, 2, UiKit.Ink);
                p.pickingMode = PickingMode.Ignore;
                s.Pips.Add(p);
            }
            b.Add(s.Pips);

            s.Status = UiKit.Label("", 13, new Color(1f, 1f, 1f, 0.85f), false);
            UIK.UseFont(s.Status, UIK.FontRole.Semi);
            s.Status.style.position = Position.Absolute;
            s.Status.style.left = 34; s.Status.style.bottom = 3;
            s.Status.style.whiteSpace = WhiteSpace.NoWrap;
            b.Add(s.Status);

            // live effect: a bar draining along the bottom edge
            s.Live = new VisualElement();
            s.Live.style.position = Position.Absolute;
            s.Live.style.left = 0; s.Live.style.right = 0; s.Live.style.bottom = 0; s.Live.style.height = 4;
            s.Live.style.backgroundColor = new Color(0, 0, 0, 0.35f);
            s.Live.pickingMode = PickingMode.Ignore;
            s.LiveFill = new VisualElement();
            s.LiveFill.style.height = Length.Percent(100);
            s.LiveFill.style.backgroundColor = UiKit.Gold;
            s.LiveFill.pickingMode = PickingMode.Ignore;
            s.Live.Add(s.LiveFill);
            s.Live.style.display = DisplayStyle.None;
            b.Add(s.Live);

            // "ready" glow: its own outline (the button's border stays free for the tutorial's highlight)
            s.Glow = new VisualElement();
            s.Glow.style.position = Position.Absolute;
            s.Glow.style.left = 0; s.Glow.style.right = 0; s.Glow.style.top = 0; s.Glow.style.bottom = 0;
            UiKit.Border(s.Glow, 3, UiKit.Gold); UiKit.Radius(s.Glow, 6);
            s.Glow.pickingMode = PickingMode.Ignore;
            s.Glow.style.opacity = 0;
            b.Add(s.Glow);

            s.Button = b;
            parent.Add(b);
            return s;
        }

        static Label KeyCap(string key)
        {
            var cap = UiKit.Label(key, 15, UiKit.Ink, false);
            UIK.UseFont(cap, UIK.FontRole.Bold);
            cap.style.position = Position.Absolute;
            cap.style.width = 24; cap.style.height = 24;
            cap.style.unityTextAlign = TextAnchor.MiddleCenter;
            cap.style.backgroundColor = Paper;
            UiKit.Border(cap, 2, UiKit.Ink); UiKit.Radius(cap, 5);
            cap.style.borderBottomWidth = 4; // a key cap's lip
            return cap;
        }

        // ------------------------------------------------------------------ per frame

        /// <summary>The entrance hides the corner (the lower-third card sits there).</summary>
        public void SetEntrance(bool on) => _hiddenForEntrance = on;

        public void Set(CornerState c)
        {
            bool vis = c.Visible && !_hiddenForEntrance;
            if (vis != _visible) { _visible = vis; _panel.style.display = vis ? DisplayStyle.Flex : DisplayStyle.None; }
            if (!vis) return;

            int t0 = Mathf.Max(0, c.FinishWindowSeconds);
            Apply(_fire, FireUpText, c.FireUpLeft, c.Enabled && c.FireUpCan, c.FireUpHot && c.FireUpCan,
                  c.RallyTicks, Balance.RallyTicks,
                  c.FireUpLeft <= 0 ? "USED" : c.RallyTicks > 0 ? "RALLYING" : c.FireUpHot ? "THEY NEED YOU" : "+MOMENTUM");
            Apply(_finish, FinishText, c.FinishLeft, c.Enabled && c.FinishCan, c.FinishCan,
                  c.FinishActive, Balance.CallFinishDurationTicks,
                  c.FinishActive > 0 ? "CALLED" : c.FinishLeft <= 0 ? "USED" : c.FinishCan ? "READY NOW" : !c.FinishWindowOpen ? $"OPENS IN {t0 / 60}:{t0 % 60:00}" : "BUILDING UP");
            Apply(_brace, BraceText, c.BraceLeft, c.Enabled && c.BraceCan, c.BraceCan,
                  c.BraceActive, Balance.BraceTicks,
                  c.BraceActive > 0 ? "ON ALERT" : c.BraceLeft <= 0 ? "USED" : c.BraceCan ? "THEY'RE BUILDING" : "WHEN THEY BUILD");
            string part = c.Part == BodyPart.None ? "BODY" : c.Part.ToString().ToUpperInvariant();
            Apply(_work, "WORK THE " + part + "!", c.WorkLeft, c.Enabled && c.WorkCan, c.WorkCan,
                  c.WorkActive, Balance.WorkPartTicks,
                  c.WorkActive > 0 ? "ON THE " + part : c.WorkLeft <= 0 ? "USED" : c.WorkCan ? "IN CONTROL" : c.Part == BodyPart.None ? "AFTER THE CUT-OFF" : c.HeatIsMine ? "LATER" : "WHEN ON TOP");

            if (c.Stance != _shownStance || c.StanceCooldown != _stanceCooldownShown)
            {
                _shownStance = c.Stance; _stanceCooldownShown = c.StanceCooldown;
                for (int i = 0; i < 3; i++)
                {
                    bool on = StanceOrder[i] == c.Stance;
                    _stance[i].style.backgroundColor = on ? UiKit.Gold : Dim;
                    _stance[i].style.color = on ? UiKit.Ink : new Color(1, 1, 1, 0.8f);
                }
                _stanceLine.text = StanceLine[(int)c.Stance] + (c.StanceCooldown > 0 ? "  (locked " + c.StanceCooldown + ")" : "");
            }
            for (int i = 0; i < 3; i++)
            {
                bool en = c.Enabled && c.StanceCan && StanceOrder[i] != c.Stance;
                if (_stance[i].enabledSelf != en) _stance[i].SetEnabled(en);
            }

            // pulse the ready glow (real time: same feel at 1x, 2x and 3x)
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f * 1.6f);
            foreach (var s in new[] { _fire, _finish, _brace, _work })
                s.Glow.style.opacity = s.Hot && s.Enabled ? Mathf.Lerp(0.35f, 1f, pulse) : 0f;
        }

        void Apply(Shout s, string text, int charges, bool enabled, bool hot, int live, int liveMax, string status)
        {
            if (s.Text != text) { s.Text = text; s.Button.text = text; }
            if (s.Enabled != enabled)
            {
                s.Enabled = enabled;
                s.Button.SetEnabled(enabled);
                s.Button.style.backgroundColor = enabled ? s.Color : Color.Lerp(s.Color, Dim, 0.72f);
                s.Button.style.opacity = 1f; // keep it readable (UI Toolkit dims disabled controls)
            }
            s.Hot = hot;
            if (s.Charges != charges)
            {
                s.Charges = charges;
                for (int i = 0; i < s.Pips.childCount; i++)
                    s.Pips[i].style.backgroundColor = i < charges ? UiKit.Gold : new Color(0, 0, 0, 0.35f);
            }
            if (s.StatusText != status) { s.StatusText = status; s.Status.text = status; }
            bool showLive = live > 0 && liveMax > 0;
            s.Live.style.display = showLive ? DisplayStyle.Flex : DisplayStyle.None;
            if (showLive) s.LiveFill.style.width = Length.Percent(Mathf.Clamp01(live / (float)liveMax) * 100f);
        }

        // ------------------------------------------------------------------ feedback

        /// <summary>The shout from the corner: a speech bubble that pops, holds and fades (real seconds).</summary>
        public void Say(string shout, string who)
        {
            _bubbleText.text = shout ?? "";
            _bubbleSub.text = who ?? "";
            Tween.Kill(_bubble);
            Tween.Value(1.9f, t =>
            {
                float pop = t < 0.12f ? Tween.EaseOutBack(t / 0.12f) : 1f;
                float s = Mathf.LerpUnclamped(0.5f, 1f, pop);
                _bubble.style.scale = new Scale(new Vector3(s, s, 1));
                _bubble.style.opacity = t < 0.08f ? t / 0.08f : t > 0.8f ? (1f - t) / 0.2f : 1f;
            }, () => _bubble.style.opacity = 0, _bubble);
        }

        /// <summary>A "what changed" floater under a team's momentum bar: rises and fades.</summary>
        public void Floater(int team, string text, Color color)
        {
            var l = UiKit.Label(text, 34, color, false);
            UIK.UseFont(l, UIK.FontRole.Display);
            l.style.position = Position.Absolute;
            l.style.top = 78;
            if (team == 0) l.style.left = 30; else l.style.right = 30;
            l.style.unityTextOutlineColor = UiKit.Ink;
            l.style.unityTextOutlineWidth = 3;
            l.pickingMode = PickingMode.Ignore;
            _layer.Add(l);
            Tween.Value(1.6f, t =>
            {
                l.style.translate = new Translate(0, -26f * Tween.EaseOut(t));
                l.style.opacity = t < 0.1f ? t / 0.1f : t > 0.7f ? (1f - t) / 0.3f : 1f;
            }, () => l.RemoveFromHierarchy(), l);
        }

        /// <summary>Flash a shout's button (the press landed in the sim).</summary>
        public void Flash(string kind)
        {
            var s = kind == MatchSimulator.KindPepTalk ? _fire : kind == MatchSimulator.KindCallFinish ? _finish
                  : kind == MatchSimulator.KindBrace ? _brace : kind == MatchSimulator.KindWorkPart ? _work : null;
            if (s != null) UiKit.Pop(s.Button, 0.25f);
        }

        // ------------------------------------------------------------------ keys

        /// <summary>P / F / C / W shouts and T (next stance), only while the panel is up and the action is live.</summary>
        public void UpdateKeys(UnityEngine.InputSystem.Keyboard kb)
        {
            if (kb == null || !_visible) return;
            if (kb.pKey.wasPressedThisFrame && _fire.Enabled) OnFireUp?.Invoke();
            if (kb.fKey.wasPressedThisFrame && _finish.Enabled) OnFinish?.Invoke();
            if (kb.cKey.wasPressedThisFrame && _brace.Enabled) OnBrace?.Invoke();
            if (kb.wKey.wasPressedThisFrame && _work.Enabled) OnWork?.Invoke();
            if (kb.tKey.wasPressedThisFrame && _shownStance >= 0)
            {
                int i = Array.IndexOf(StanceOrder, _shownStance);
                var next = StanceOrder[(i + 1) % 3];
                if (_stance[(i + 1) % 3].enabledSelf) OnStance?.Invoke(next);
            }
        }
    }
}
