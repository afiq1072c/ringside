using System;
using System.Collections.Generic;
using Ringside.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.Presentation
{
    /// <summary>
    /// In-match HUD (UI Toolkit, code-built): per-team momentum bars, match clock, crowd meter,
    /// one or two lines of commentary under the action, banner for big moments, impact flash and speed controls + Skip.
    /// </summary>
    public sealed class MatchHud
    {
        public Action<float> OnSpeed;
        /// <summary>The pause menu (Esc / P), set up by the director; null in highlight reels.</summary>
        public MatchPauseMenu Pause { get => _pause; set => _pause = value; }
        MatchPauseMenu _pause;
        public Action OnSkip, OnSkipEntrance;

        readonly VisualElement _root, _feed, _flash, _banner, _controls, _speedBar;
        readonly Label _falls;
        readonly Label _nameA, _nameB, _clock, _title, _bannerText, _bannerSub, _mode;
        readonly VisualElement _momA, _momB, _crowdFill;
        readonly Button _skip, _skipEntrance;
        readonly SubmissionCue _submission;
        readonly VisualElement _card, _cardAccent;
        readonly Label _cardName, _cardLine2, _cardLine3;
        readonly Dictionary<float, Button> _speedButtons = new Dictionary<float, Button>();
        readonly List<Label> _lines = new List<Label>();
        float _bannerUntil;
        bool _speedVisible = true;
        // Move-name caption over the action (see MoveCaption).
        readonly VisualElement _caption;
        readonly Label _captionText, _captionSub;
        float _captionUntil;

        public VisualElement Root => _root;
        /// <summary>The struggle meter shown while a submission hold is on (SubmissionCue).</summary>
        public SubmissionCue Submission => _submission;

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
            left.style.flexShrink = 0;
            _nameA = UiKit.Title("A", 28, Color.white);
            OutlineText(_nameA);
            left.Add(_nameA);
            left.Add(UiKit.Bar(520, 22, UiKit.TeamA, out _momA));
            top.Add(left);

            var mid = UiKit.Column(Align.Center);
            var clockBox = UiKit.Box(UiKit.PanelBg, 10, 6);
            clockBox.style.alignItems = Align.Center;
            UiKit.Border(clockBox, 3, UiKit.Ink);
            _title = UiKit.Label("", 18, UiKit.Gold, true);
            _clock = UiKit.Title("00:00", 32, Color.white);
            _falls = UiKit.Title("", 24, UiKit.Gold);
            _falls.style.display = DisplayStyle.None;
            clockBox.Add(_title); clockBox.Add(_clock); clockBox.Add(_falls);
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
                // UiKit.Button's hover-leave resets the colour to the base one and would wipe the highlight: re-apply it after.
                b.RegisterCallback<MouseLeaveEvent>(_ => ApplySpeedColors());
                b.RegisterCallback<MouseEnterEvent>(_ => { if (Mathf.Approximately(_currentSpeed, sp)) UiKit.SetButtonColor(b, UiKit.ButtonHot); });
                _speedButtons[sp] = b;
                _speedBar.Add(b);
            }
            _skip = UiKit.Button("Skip  [S]", () => OnSkip?.Invoke(), new Color(0.45f, 0.18f, 0.5f), 20, 120);
            _skip.tooltip = "Skip to the result";
            // The label also says "Skip highlights" at times: only swap the plain one.
            _skip.schedule.Execute(() => { if (_skip.text.StartsWith("Skip  [")) _skip.text = Ringside.UI.InputHints.For("Skip  [S]", "Skip  [Y]"); }).Every(200);
            _speedBar.Add(_skip);
            mid.Add(_speedBar);

            _mode = UiKit.Title("", 22, UiKit.Gold);
            _mode.style.marginTop = 6;
            mid.Add(_mode);
            top.Add(mid);

            var right = UiKit.Column(Align.FlexEnd);
            right.style.flexShrink = 0;
            _nameB = UiKit.Title("B", 28, Color.white);
            OutlineText(_nameB);
            right.Add(_nameB);
            var barB = UiKit.Bar(520, 22, UiKit.TeamB, out _momB);
            barB.style.flexDirection = FlexDirection.RowReverse; // fills from the right
            right.Add(barB);
            top.Add(right);

            // ---- banner
            _banner = UiKit.Column(Align.Center);
            _banner.style.position = Position.Absolute;
            _banner.style.left = 0; _banner.style.right = 0; _banner.style.top = 244; // below the clock, falls score, speed bar and mode line
            _bannerText = UiKit.Title("", 88, Color.white);
            _bannerText.style.unityTextAlign = TextAnchor.MiddleCenter;
            UiKit.Outline(_bannerText, 2.5f);
            _bannerSub = UiKit.Title("", 34, UiKit.Gold);
            _bannerSub.style.unityTextAlign = TextAnchor.MiddleCenter;
            UiKit.Outline(_bannerSub);
            _banner.Add(_bannerText); _banner.Add(_bannerSub);
            _banner.style.opacity = 0;
            _root.Add(_banner);

            // ---- move-name caption: a small tag on the mat under the wrestlers (placed every frame by the director)
            _caption = UiKit.Column(Align.Center);
            _caption.style.position = Position.Absolute;
            _caption.style.translate = new Translate(Length.Percent(-50), 0);
            _caption.style.backgroundColor = new Color(0.05f, 0.04f, 0.08f, 0.82f);
            UiKit.Border(_caption, 3, UiKit.Ink);
            _caption.style.paddingLeft = 12; _caption.style.paddingRight = 12; _caption.style.paddingTop = 2; _caption.style.paddingBottom = 4;
            _captionText = UiKit.Title("", Balance.MoveCaptionFontSize, Color.white);
            _captionText.style.unityTextAlign = TextAnchor.MiddleCenter;
            _captionSub = UiKit.Label("", 18, UiKit.Muted, true);
            _captionSub.style.unityTextAlign = TextAnchor.MiddleCenter;
            _caption.Add(_captionText); _caption.Add(_captionSub);
            _caption.pickingMode = PickingMode.Ignore;
            _caption.style.opacity = 0;
            _caption.style.display = DisplayStyle.None;
            _root.Add(_caption);

            // ---- commentary feed
            // one or two lines at the bottom of the picture, each on its own strip, gone again after a few seconds
            _feed = UiKit.Column(Align.Center);
            _feed.style.position = Position.Absolute;
            _feed.style.bottom = 28; _feed.style.left = 220; _feed.style.right = 220;
            _feed.style.justifyContent = Justify.FlexEnd;
            _feed.pickingMode = PickingMode.Ignore;
            _root.Add(_feed);

            _submission = new SubmissionCue(_root);

            // ---- skip entrance (bottom-right; the speed bar and Skip live in the top bar)
            _controls = UiKit.Column(Align.FlexEnd);
            _controls.style.position = Position.Absolute;
            _controls.style.right = 16; _controls.style.bottom = 12; _controls.style.width = 400;
            _skipEntrance = UiKit.Button("Skip entrance  [Space]", () => OnSkipEntrance?.Invoke(), new Color(0.2f, 0.42f, 0.7f), 22, 300);
            _skipEntrance.style.display = DisplayStyle.None;
            Ringside.UI.InputHints.Bind(_skipEntrance, () => Ringside.UI.InputHints.For("Skip entrance  [Space]", "Skip entrance  [A]"));
            _controls.Insert(0, _skipEntrance);
            _root.Add(_controls);

            // ---- entrance lower-third (bottom-left, )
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
            _cardName = UiKit.Title("", 40, Color.white);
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
            // Long and tag-team names are cut with "..." at the momentum bar's width.
            l.style.maxWidth = 520;
            l.style.whiteSpace = WhiteSpace.NoWrap;
            l.style.overflow = Overflow.Hidden;
            l.style.textOverflow = TextOverflow.Ellipsis;
            UiKit.Outline(l);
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

        /// <summary>The falls score under the clock ("" hides it).</summary>
        public void SetFalls(string score)
        {
            _falls.text = score;
            _falls.style.display = string.IsNullOrEmpty(score) ? DisplayStyle.None : DisplayStyle.Flex;
        }

        public void SetClock(double seconds)
        {
            int s = Mathf.Max(0, (int)seconds);
            _clock.text = $"{s / 60:00}:{s % 60:00}";
        }

        public void SetSkipLabel(string text) => _skip.text = text;

        /// <summary>The match or the reel is over: the speed bar, Skip and the mode line go, so nothing stays lit behind the result card.</summary>
        public void EndPlay()
        {
            ShowControls(false);
            _skip.style.display = DisplayStyle.None; // S and Y ask the button itself
            _speedBar.style.display = DisplayStyle.None;
            SetMode("");
        }

        float _currentSpeed = -1f;

        public void SetSpeed(float speed)
        {
            _currentSpeed = speed;
            ApplySpeedColors();
        }

        void ApplySpeedColors()
        {
            foreach (var kv in _speedButtons) UiKit.SetButtonColor(kv.Value, Mathf.Approximately(kv.Key, _currentSpeed) ? UiKit.ButtonHot : UiKit.ButtonBg);
        }

        public void ShowControls(bool speed)
        {
            _speedVisible = speed;
            foreach (var b in _speedButtons.Values) b.style.display = speed ? DisplayStyle.Flex : DisplayStyle.None;
        }


        public void AddCommentary(string line, Color? color = null)
        {
            if (string.IsNullOrEmpty(line)) return;
            var l = UiKit.Label(line, 28, color ?? Color.white, true);
            l.style.unityTextAlign = TextAnchor.MiddleCenter;
            l.style.backgroundColor = new Color(0.05f, 0.04f, 0.08f, 0.82f);
            l.style.marginTop = 4;
            l.style.paddingLeft = 16; l.style.paddingRight = 16; l.style.paddingTop = 4; l.style.paddingBottom = 6;
            l.pickingMode = PickingMode.Ignore;
            _feed.Add(l);
            _lines.Add(l); _said.Add(Time.unscaledTime); _until.Add(Time.unscaledTime + Balance.CommentaryLineSeconds);
            while (_lines.Count > Balance.CommentaryFeedLines) DropLine(0);
            FadeOlderLines();
            UiKit.Pop(l, 0.18f);
        }

        readonly List<float> _said = new List<float>(), _until = new List<float>();

        void DropLine(int i) { _feed.Remove(_lines[i]); _lines.RemoveAt(i); _said.RemoveAt(i); _until.RemoveAt(i); }

        void FadeOlderLines()
        {
            for (int i = 0; i < _lines.Count; i++) _lines[i].style.opacity = i == _lines.Count - 1 ? 1f : 0.55f;
        }

        /// <summary>The next move starts: lines said before <paramref name="time"/> (unscaled) go, as soon as there was time to read them.</summary>
        public void EndCommentaryBefore(float time)
        {
            for (int i = 0; i < _lines.Count; i++)
                if (_said[i] < time) _until[i] = Mathf.Min(_until[i], _said[i] + Balance.CommentaryReadSeconds);
        }

        public void ClearCommentary() { while (_lines.Count > 0) DropLine(0); }

        /// <summary>Big center text (FINISHER!, 1... 2..., KICKOUT!). Hides after realSeconds.</summary>
        public void Banner(string text, string sub, Color color, float realSeconds)
        {
            _bannerText.text = text ?? "";
            _bannerText.style.color = color;
            _bannerSub.text = sub ?? "";
            _bannerUntil = Time.unscaledTime + realSeconds;
            UiKit.Pop(_banner, 0.22f);
        }

        /// <summary>
        /// The move-name caption ("SUPLEX", "LARIAT"): pops over the action for <paramref name="realSeconds"/>, then fades.
        /// <paramref name="sub"/> is the small second line (BLOCKED, REVERSAL) or null. Place it with <see cref="PlaceCaption"/>.
        /// </summary>
        public void MoveCaption(string text, string sub, Color accent, bool heavy, float realSeconds)
        {
            if (string.IsNullOrEmpty(text)) return;
            Tween.Kill(_caption);
            _captionText.text = text;
            _captionText.style.fontSize = Ringside.UI.UiKit.DisplaySize(heavy ? Balance.MoveCaptionFontSizeHeavy : Balance.MoveCaptionFontSize);
            _captionText.style.color = Color.white;
            _caption.style.borderBottomColor = accent;
            _caption.style.borderTopColor = accent;
            _caption.style.borderLeftColor = accent;
            _caption.style.borderRightColor = accent;
            _captionSub.text = sub ?? "";
            _captionSub.style.display = string.IsNullOrEmpty(sub) ? DisplayStyle.None : DisplayStyle.Flex;
            _captionSub.style.color = accent;
            _caption.style.display = DisplayStyle.Flex;
            _captionUntil = Time.unscaledTime + realSeconds;
            UiKit.Pop(_caption, 0.14f);
        }

        /// <summary>Anchor the caption's top centre at <paramref name="panelPos"/> (panel px), kept on screen, below the top bar and above the feed.</summary>
        public void PlaceCaption(Vector2 panelPos)
        {
            var size = _root.layout.size;
            if (float.IsNaN(size.x) || size.x <= 0f) return;
            float half = Mathf.Max(80f, _caption.layout.width * 0.5f);
            float x = Mathf.Clamp(panelPos.x, half + 12f, size.x - half - 12f);
            float h = Mathf.Max(40f, _caption.layout.height);
            float y = Mathf.Clamp(panelPos.y, Balance.MoveCaptionMinTop, Mathf.Max(Balance.MoveCaptionMinTop, size.y - Balance.MoveCaptionMinBottom - h));
            _caption.style.left = x;
            _caption.style.top = y;
        }

        public bool CaptionVisible => _captionUntil > 0f;

        public void HideCaption() { Tween.Kill(_caption); _caption.style.opacity = 0; _caption.style.display = DisplayStyle.None; _captionUntil = 0; }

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
            for (int i = _lines.Count - 1; i >= 0; i--) if (Time.unscaledTime > _until[i]) { DropLine(i); FadeOlderLines(); }
            if (_captionUntil > 0 && Time.unscaledTime > _captionUntil)
            {
                _captionUntil = 0;
                UiKit.FadeOut(_caption, Balance.MoveCaptionFadeSeconds);
            }
        }

        /// <summary>Keys 1/2/3 = speed, S = skip (New Input System), whenever the matching button is on screen.</summary>
        void UpdateKeys()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (_root.panel == null || _root.resolvedStyle.display == DisplayStyle.None) return;
            UpdatePad();
            if (kb == null) return;
            if (_pause != null && (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame)) { _pause.Toggle(); return; }
            if (MatchPauseMenu.IsOpen) return;
            if (_speedVisible)
            {
                if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) OnSpeed?.Invoke(MatchSpeeds.FromDigit(1));
                else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) OnSpeed?.Invoke(MatchSpeeds.FromDigit(2));
                else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) OnSpeed?.Invoke(MatchSpeeds.FromDigit(3));
            }
            if (kb.sKey.wasPressedThisFrame && _skip.resolvedStyle.display != DisplayStyle.None && _skip.enabledInHierarchy) OnSkip?.Invoke();
        }

        /// <summary>Controller: Start pauses (B also resumes), LB / RB change speed, Y skips to the result.</summary>
        void UpdatePad()
        {
            var pad = UnityEngine.InputSystem.Gamepad.current;
            if (pad == null || Ringside.UI.PadNav.ConsumedFrame == Time.frameCount) return;
            if (_pause != null && (pad.startButton.wasPressedThisFrame || (MatchPauseMenu.IsOpen && pad.buttonEast.wasPressedThisFrame))) { _pause.Toggle(); return; }
            if (MatchPauseMenu.IsOpen || UiKit.Root.Q("ResultsPanel") != null || UiKit.Root.Q("TaleOfTheTape") != null) return;
            if (_speedVisible)
            {
                int step = pad.rightShoulder.wasPressedThisFrame ? 1 : pad.leftShoulder.wasPressedThisFrame ? -1 : 0;
                if (step != 0)
                {
                    int at = 0;
                    for (int i = 0; i < MatchSpeeds.Options.Length; i++) if (Mathf.Approximately(MatchSpeeds.Options[i], _currentSpeed)) at = i;
                    OnSpeed?.Invoke(MatchSpeeds.Options[Mathf.Clamp(at + step, 0, MatchSpeeds.Options.Length - 1)]);
                }
            }
            if (pad.buttonNorth.wasPressedThisFrame && _skip.resolvedStyle.display != DisplayStyle.None && _skip.enabledInHierarchy) OnSkip?.Invoke();
        }

        public void SetVisible(bool v) => _root.style.display = v ? DisplayStyle.Flex : DisplayStyle.None;

        public void Destroy() { _pause?.Close(); _root.RemoveFromHierarchy(); }
    }
}
