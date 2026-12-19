using System;
using System.Collections.Generic;
using Ringside.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.Presentation
{
    /// <summary>
    /// In-match HUD (UI Toolkit, code-built): per-team momentum bars, match clock, crowd meter,
    /// scrolling commentary feed, banner for big moments, impact flash, speed controls + Skip, and the
    /// optional interventions (Pep Talk, Call the Finish, Tactics). Never required to finish a match.
    /// </summary>
    public sealed class MatchHud
    {
        public Action<float> OnSpeed;
        public Action OnSkip, OnPepTalk, OnCallFinish, OnTactics, OnSkipEntrance;

        readonly VisualElement _root, _feed, _flash, _banner, _controls, _interventions, _speedBar;
        readonly Label _nameA, _nameB, _clock, _title, _bannerText, _bannerSub, _mode;
        readonly VisualElement _momA, _momB, _crowdFill;
        readonly Button _pep, _finish, _tactics, _skip, _skipEntrance;
        readonly VisualElement _card, _cardAccent;
        readonly Label _cardName, _cardLine2, _cardLine3;
        readonly Dictionary<float, Button> _speedButtons = new Dictionary<float, Button>();
        readonly List<Label> _lines = new List<Label>();
        float _bannerUntil;
        bool _speedVisible = true;

        public VisualElement Root => _root;

        public MatchHud()
        {
            _root = UiKit.Overlay("MatchHud");

            // Flash (under everything else in the HUD)
            _flash = UiKit.Fill(new VisualElement { name = "Flash" });
            _flash.style.backgroundColor = Color.white;
            _flash.style.opacity = 0;
            _flash.pickingMode = PickingMode.Ignore;
            _root.Add(_flash);

            // ---- top bar
            var top = UiKit.Row(Justify.SpaceBetween, Align.FlexStart);
            top.style.position = Position.Absolute;
            top.style.left = 24; top.style.right = 24; top.style.top = 12;
            _root.Add(top);

            var left = UiKit.Column(Align.FlexStart);
            _nameA = UiKit.Label("A", 26, Color.white, true);
            OutlineText(_nameA);
            left.Add(_nameA);
            left.Add(UiKit.Bar(520, 22, UiKit.TeamA, out _momA));
            top.Add(left);

            var mid = UiKit.Column(Align.Center);
            var clockBox = UiKit.Box(UiKit.PanelBg, 10, 6);
            clockBox.style.alignItems = Align.Center;
            UiKit.Border(clockBox, 3, UiKit.Ink);
            _title = UiKit.Label("", 18, UiKit.Gold, true);
            _clock = UiKit.Label("00:00", 32, Color.white, true);
            clockBox.Add(_title); clockBox.Add(_clock);
            var crowdRow = UiKit.Row(Justify.Center);
            crowdRow.Add(UiKit.Label("CROWD ", 14, UiKit.Muted, true));
            crowdRow.Add(UiKit.Bar(150, 14, new Color(1f, 0.6f, 0.2f), out _crowdFill));
            clockBox.Add(crowdRow);
            mid.Add(clockBox);

            // ---- speed bar (top, under the clock): 1x 2x 3x | Skip. Keys 1/2/3 and S.
            _speedBar = UiKit.Row(Justify.Center);
            _speedBar.style.marginTop = 6;
            _speedBar.style.flexWrap = Wrap.NoWrap;
            _speedBar.style.backgroundColor = new Color(0.05f, 0.04f, 0.08f, 0.78f);
            UiKit.Border(_speedBar, 3, UiKit.Ink);
            _speedBar.style.paddingLeft = 6; _speedBar.style.paddingRight = 6; _speedBar.style.paddingTop = 2; _speedBar.style.paddingBottom = 2;
            foreach (var s in MatchSpeeds.Options)
            {
                float sp = s;
                var b = UiKit.Button(MatchSpeeds.Label(sp), () => OnSpeed?.Invoke(sp), UiKit.ButtonBg, 20, 66);
                b.tooltip = MatchSpeeds.Label(sp) + " speed  [" + (System.Array.IndexOf(MatchSpeeds.Options, sp) + 1) + "]";
                _speedButtons[sp] = b;
                _speedBar.Add(b);
            }
            _skip = UiKit.Button("Skip  [S]", () => OnSkip?.Invoke(), new Color(0.45f, 0.18f, 0.5f), 20, 120);
            _skip.tooltip = "Skip to the result";
            _speedBar.Add(_skip);
            mid.Add(_speedBar);

            _mode = UiKit.Label("", 22, UiKit.Gold, true);
            _mode.style.marginTop = 6;
            mid.Add(_mode);
            top.Add(mid);

            var right = UiKit.Column(Align.FlexEnd);
            _nameB = UiKit.Label("B", 26, Color.white, true);
            OutlineText(_nameB);
            right.Add(_nameB);
            var barB = UiKit.Bar(520, 22, UiKit.TeamB, out _momB);
            barB.style.flexDirection = FlexDirection.RowReverse; // fills from the right
            right.Add(barB);
            top.Add(right);

            // ---- banner
            _banner = UiKit.Column(Align.Center);
            _banner.style.position = Position.Absolute;
            _banner.style.left = 0; _banner.style.right = 0; _banner.style.top = 205; // below the clock and the speed bar
            _bannerText = UiKit.Label("", 84, Color.white, true);
            _bannerText.style.unityTextAlign = TextAnchor.MiddleCenter;
            _bannerText.style.unityTextOutlineColor = UiKit.Ink;
            _bannerText.style.unityTextOutlineWidth = 4;
            _bannerSub = UiKit.Label("", 34, UiKit.Gold, true);
            _bannerSub.style.unityTextAlign = TextAnchor.MiddleCenter;
            _bannerSub.style.unityTextOutlineColor = UiKit.Ink;
            _bannerSub.style.unityTextOutlineWidth = 2;
            _banner.Add(_bannerText); _banner.Add(_bannerSub);
            _banner.style.opacity = 0;
            _root.Add(_banner);

            // ---- commentary feed
            _feed = UiKit.Box(new Color(0.05f, 0.04f, 0.08f, 0.78f), 10, 10);
            _feed.style.position = Position.Absolute;
            _feed.style.bottom = 12; _feed.style.left = 460; _feed.style.right = 460;
            _feed.style.minHeight = 128; _feed.style.maxHeight = 150;
            _feed.style.overflow = Overflow.Hidden;
            _feed.style.justifyContent = Justify.FlexEnd;
            UiKit.Border(_feed, 3, UiKit.Ink);
            _root.Add(_feed);

            // ---- interventions (bottom-left)
            _interventions = UiKit.Column(Align.Stretch);
            _interventions.style.position = Position.Absolute;
            _interventions.style.left = 16; _interventions.style.bottom = 12; _interventions.style.width = 400;
            _interventions.Add(UiKit.Label("CORNER (optional)", 16, UiKit.Muted, true));
            _pep = UiKit.Button("Pep Talk", () => OnPepTalk?.Invoke(), new Color(0.2f, 0.55f, 0.3f), 22);
            _finish = UiKit.Button("Call the Finish", () => OnCallFinish?.Invoke(), UiKit.ButtonHot, 22);
            _tactics = UiKit.Button("Tactics: Balanced", () => OnTactics?.Invoke(), UiKit.ButtonBg, 22);
            _interventions.Add(_pep); _interventions.Add(_finish); _interventions.Add(_tactics);
            _root.Add(_interventions);

            // ---- skip entrance (bottom-right; the speed bar and Skip live in the top bar)
            _controls = UiKit.Column(Align.FlexEnd);
            _controls.style.position = Position.Absolute;
            _controls.style.right = 16; _controls.style.bottom = 12; _controls.style.width = 400;
            _skipEntrance = UiKit.Button("Skip entrance  [Space]", () => OnSkipEntrance?.Invoke(), new Color(0.2f, 0.42f, 0.7f), 22, 300);
            _skipEntrance.style.display = DisplayStyle.None;
            _controls.Insert(0, _skipEntrance);
            _root.Add(_controls);

            // ---- entrance lower-third (bottom-left, above the corner buttons)
            _card = UiKit.Row(Justify.FlexStart, Align.Stretch);
            _card.style.position = Position.Absolute;
            _card.style.left = 16; _card.style.bottom = 176;
            _card.style.backgroundColor = new Color(0.04f, 0.03f, 0.07f, 0.9f);
            UiKit.Border(_card, 3, UiKit.Ink);
            _cardAccent = new VisualElement();
            _cardAccent.style.width = 14;
            _cardAccent.style.backgroundColor = UiKit.Gold;
            _card.Add(_cardAccent);
            var cardText = UiKit.Column(Align.FlexStart);
            cardText.style.paddingLeft = 14; cardText.style.paddingRight = 22; cardText.style.paddingTop = 8; cardText.style.paddingBottom = 10;
            _cardName = UiKit.Label("", 40, Color.white, true);
            _cardLine2 = UiKit.Label("", 22, UiKit.Gold, true);
            _cardLine3 = UiKit.Label("", 20, UiKit.Muted, false);
            cardText.Add(_cardName); cardText.Add(_cardLine2); cardText.Add(_cardLine3);
            _card.Add(cardText);
            _card.style.display = DisplayStyle.None;
            _card.pickingMode = PickingMode.Ignore;
            _root.Add(_card);
        }

        static void OutlineText(Label l)
        {
            l.style.unityTextOutlineColor = UiKit.Ink;
            l.style.unityTextOutlineWidth = 2;
        }

        /// <summary>Entrance name card (lower-third): name, archetype/hometown, record/popularity.</summary>
        public void ShowEntranceCard(string name, string line2, string line3, Color accent)
        {
            _cardName.text = name ?? "";
            _cardLine2.text = line2 ?? "";
            _cardLine3.text = line3 ?? "";
            _cardLine3.style.display = string.IsNullOrEmpty(line3) ? DisplayStyle.None : DisplayStyle.Flex;
            _cardAccent.style.backgroundColor = accent;
            _card.style.display = DisplayStyle.Flex;
            UiKit.Pop(_card, 0.2f);
        }

        public void HideEntranceCard()
        {
            Tween.Kill(_card);
            _card.style.display = DisplayStyle.None;
        }

        /// <summary>Entrance mode: the Skip entrance button replaces the speed row's neighbours (speed stays).</summary>
        public void SetEntranceMode(bool on)
        {
            _skipEntrance.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            _skip.style.display = on ? DisplayStyle.None : DisplayStyle.Flex;
            if (!on) HideEntranceCard();
        }

        public void SetNames(string a, string b) { _nameA.text = a; _nameB.text = b; }
        public void SetTitle(string t) => _title.text = t ?? "";
        public void SetMode(string mode) => _mode.text = mode ?? "";
        public void SetMomentum(double a, double b) { UiKit.SetBar(_momA, (float)a / 100f); UiKit.SetBar(_momB, (float)b / 100f); }
        public void SetCrowd(double crowd) => UiKit.SetBar(_crowdFill, (float)crowd / 100f);

        public void SetClock(double seconds)
        {
            int s = Mathf.Max(0, (int)seconds);
            _clock.text = $"{s / 60:00}:{s % 60:00}";
        }

        public void SetSkipLabel(string text) => _skip.text = text;

        public void SetSpeed(float speed)
        {
            foreach (var kv in _speedButtons) UiKit.SetButtonColor(kv.Value, Mathf.Approximately(kv.Key, speed) ? UiKit.ButtonHot : UiKit.ButtonBg);
        }

        public void ShowControls(bool speed, bool interventions)
        {
            _speedVisible = speed;
            foreach (var b in _speedButtons.Values) b.style.display = speed ? DisplayStyle.Flex : DisplayStyle.None;
            _interventions.style.display = interventions ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void SetInterventions(int pepLeft, bool canCallFinish, Tactics tactics, bool enabled)
        {
            _pep.text = $"Pep Talk ({pepLeft} left)  [P]";
            _pep.SetEnabled(enabled && pepLeft > 0);
            _finish.text = canCallFinish ? "Call the Finish!  [F]" : "Call the Finish (wait...)";
            _finish.SetEnabled(enabled && canCallFinish);
            _tactics.text = $"Tactics: {tactics}  [T]";
            _tactics.SetEnabled(enabled);
        }

        public void AddCommentary(string line, Color? color = null)
        {
            if (string.IsNullOrEmpty(line)) return;
            var l = UiKit.Label(line, 22, color ?? Color.white, false);
            l.style.marginTop = 2;
            _feed.Add(l);
            _lines.Add(l);
            while (_lines.Count > Balance.CommentaryFeedLines) { _feed.Remove(_lines[0]); _lines.RemoveAt(0); }
            for (int i = 0; i < _lines.Count; i++)
                _lines[i].style.opacity = Mathf.Lerp(0.35f, 1f, (i + 1f) / _lines.Count);
            UiKit.Pop(l, 0.18f);
        }

        public void ClearCommentary()
        {
            foreach (var l in _lines) _feed.Remove(l);
            _lines.Clear();
        }

        /// <summary>Big center text (FINISHER!, 1... 2..., KICKOUT!). Hides after realSeconds.</summary>
        public void Banner(string text, string sub, Color color, float realSeconds)
        {
            _bannerText.text = text ?? "";
            _bannerText.style.color = color;
            _bannerSub.text = sub ?? "";
            _bannerUntil = Time.unscaledTime + realSeconds;
            UiKit.Pop(_banner, 0.22f);
        }

        public void HideBanner() { Tween.Kill(_banner); _banner.style.opacity = 0; _bannerUntil = 0; }

        public void Flash(float alpha, float realSeconds)
        {
            Tween.Kill(_flash);
            Tween.Value(realSeconds, t => _flash.style.opacity = alpha * (1f - t), null, _flash);
        }

        /// <summary>Call every frame (banner timeout, speed keys).</summary>
        public void Tick()
        {
            UpdateKeys();
            if (_bannerUntil > 0 && Time.unscaledTime > _bannerUntil)
            {
                _bannerUntil = 0;
                UiKit.FadeOut(_banner, 0.25f);
            }
        }

        /// <summary>Keys 1/2/3 = speed, S = skip (New Input System), whenever the matching button is on screen.</summary>
        void UpdateKeys()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null || _root.panel == null || _root.resolvedStyle.display == DisplayStyle.None) return;
            if (_speedVisible)
            {
                if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) OnSpeed?.Invoke(MatchSpeeds.FromDigit(1));
                else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) OnSpeed?.Invoke(MatchSpeeds.FromDigit(2));
                else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) OnSpeed?.Invoke(MatchSpeeds.FromDigit(3));
            }
            if (kb.sKey.wasPressedThisFrame && _skip.resolvedStyle.display != DisplayStyle.None && _skip.enabledInHierarchy) OnSkip?.Invoke();
        }

        public void SetVisible(bool v) => _root.style.display = v ? DisplayStyle.Flex : DisplayStyle.None;

        public void Destroy() => _root.RemoveFromHierarchy();
    }
}
