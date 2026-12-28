using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>View model for the full-screen Fall presentation (filled from the career's fall event).</summary>
    public sealed class FallScreenModel
    {
        public string Title = "THE KNEE";
        public string Prose = "";
        public string FramingLine = "This is where legends are made.";
        public bool IsFirstFall;
        /// <summary>Shown on the first fall only: the fall is the design, not a punishment.</summary>
        public string FirstFallExplainer = "Every great career has a fall. This isn't a game over, it's the second act: you keep your stats, your name and your legacy, and the climb back is faster and different.";
        public List<(string label, string preview)> Options = new List<(string, string)>();
    }

    /// <summary>
    /// The Fall: a full-screen dramatic moment, never a menu. Title, prose, options with
    /// CONSEQUENCE PREVIEWS, the "this is the story" framing line, a music sting, and an
    /// "Are you sure?" confirmation before anything happens.
    /// </summary>
    public sealed class FallEventScreen : MonoBehaviour
    {
        UIDocument _doc;
        AudioSource _audio;
        Action<int> _onChosen;
        FallScreenModel _model;
        VisualElement _root;
        // The keys are read here: the outline is ours to move, so it cannot sit on the room behind.
        readonly List<(Button button, Action act)> _choices = new List<(Button, Action)>(), _confirms = new List<(Button, Action)>();
        int _aim;
        float _shownAt;

        /// <summary>The "Are you sure?" card is up.</summary>
        public bool Confirming => _doc != null && _doc.rootVisualElement != null && _doc.rootVisualElement.childCount > 1;

        public static FallEventScreen Show(Transform parent, FallScreenModel model, Action<int> onChosen)
        {
            var go = new GameObject("FallEventScreen");
            go.transform.SetParent(parent, false);
            var s = go.AddComponent<FallEventScreen>();
            Open = s;
            s._model = model; s._onChosen = onChosen;
            s._doc = UiKit.CreateDocument(go, 50);
            s._audio = go.AddComponent<AudioSource>();
            s._audio.clip = ProceduralAudio.Sting(); // AUDIO SWAP POINT: replace with an authored music sting
            s._audio.volume = 0.6f * Ringside.Presentation.AudioLevels.Sfx;
            s._audio.Play();
            UiSound.Play(UiSfx.Rumble);
            // Near-silence for the fall: the song drops away so the sting and the choice carry the moment.
            Ringside.Presentation.Music.Duck(Balance.UiFallMusicDuck);
            s.BuildChoose();
            return s;
        }

        void BuildChoose()
        {
            var root = _doc.rootVisualElement;
            root.Clear();
            _choices.Clear();
            _shownAt = Time.unscaledTime;
            _root = UiKit.Fill(new VisualElement());
            Deafen(_root);
            _root.style.backgroundColor = UiKit.Night;
            _root.style.justifyContent = Justify.Center;
            _root.style.alignItems = Align.Center;
            _root.style.overflow = Overflow.Hidden;
            root.Add(_root);

            // The locker room in the rain: a slow push-in on the still, rain streaking down over it, under the tint.
            var still = new StillView(Cinematics.TheFall, new Shot(1.20f, 0.56f, 0.50f, 1.34f, 0.60f, 0.42f));
            if (still.HasImage)
            {
                _root.Add(still);
                if (!still.Staged) _root.Add(new PixelParticles(ParticleKind.Rain, new Rect(0, 0, 1, 1)));
                still.Play(Balance.UiFallStillPushSeconds * 1000f, Motion.Linear);
            }

            // Red / purple tint that slowly breathes between the two.
            var tint = UiKit.Fill(new VisualElement { pickingMode = PickingMode.Ignore });
            tint.style.backgroundColor = new Color(0.55f, 0.06f, 0.16f, 0.32f);
            _root.Add(tint);
            // First beat: only the still and the rain. The colour, then the words, arrive after it.
            float words = Balance.UiFallFadeMs * 0.55f + Balance.UiFallHoldMs;
            Motion.Run(tint, 700f, t => tint.style.opacity = t, () => tint.style.opacity = 1f, Motion.InOutSine, words - 500f);
            // Cinematic letterbox bars.
            var topBar = LetterBar(true);
            var botBar = LetterBar(false);
            _root.Add(topBar);
            _root.Add(botBar);

            // Between the letterbox bars (the key hints sit in the lower one). Nothing is squeezed to fit: the choices
            // stand side by side, and a window too small even for that scrolls.
            var page = UiKit.Scroll();
            page.style.position = Position.Absolute;
            page.style.left = 0; page.style.right = 0; page.style.top = Length.Percent(7); page.style.bottom = Length.Percent(7);
            page.contentContainer.style.minHeight = Length.Percent(100);
            page.contentContainer.style.justifyContent = Justify.Center;
            page.contentContainer.style.alignItems = Align.Center;
            _root.Add(page);

            var col = UiKit.Column();
            col.style.maxWidth = 1180; col.style.width = Length.Percent(90);
            col.style.flexShrink = 0;
            page.Add(col);

            var title = UiKit.Headline(_model.Title, 80, UiKit.Yellow);
            title.style.unityTextAlign = TextAnchor.MiddleCenter;
            title.style.unityTextOutlineColor = new Color(0.35f, 0.02f, 0.08f);
            col.Add(title);

            var prose = UiKit.Text(_model.Prose, 22, UiKit.Paper);
            prose.style.unityTextAlign = TextAnchor.MiddleCenter;
            prose.style.marginBottom = 18;
            Backing(prose);
            col.Add(prose);

            var reveal = new List<VisualElement>();
            if (_model.IsFirstFall)
            {
                var ex = UiKit.Card(UiKit.Yellow, 14);
                ex.Add(UiKit.Text("This is the point, not a punishment.", 20, null, true));
                ex.Add(UiKit.Text(_model.FirstFallExplainer, 17));
                col.Add(ex);
                reveal.Add(ex);
            }

            var choices = UiKit.Row();
            choices.style.flexWrap = Wrap.NoWrap;
            choices.style.alignItems = Align.Stretch;
            choices.style.flexShrink = 0;
            col.Add(choices);
            for (int i = 0; i < _model.Options.Count; i++)
            {
                int idx = i;
                var (label, preview) = _model.Options[i];
                var card = UiKit.Card(UiKit.Paper, 14);
                Action ask = () => BuildConfirm(idx);
                var b = UiKit.Button(label, ask, i == 0 ? UiKit.Yellow : UiKit.Paper, null, 22);
                _choices.Add((b, ask));
                card.Add(b);
                card.Add(UiKit.Text(preview, 17, UiKit.Muted));
                card.style.flexGrow = 1; card.style.flexShrink = 1; card.style.flexBasis = 0; // equal widths
                card.style.marginRight = 8; card.style.marginLeft = 8;
                choices.Add(card);
                reveal.Add(card);
            }

            var framing = UiKit.Text("\u201C" + _model.FramingLine + "\u201D", 20, UiKit.Yellow);
            framing.style.unityFontStyleAndWeight = FontStyle.Italic;
            framing.style.unityTextAlign = TextAnchor.MiddleCenter;
            framing.style.marginTop = 10;
            Backing(framing);
            col.Add(framing);
            reveal.Add(framing);

            // The drama: slow fade to dark, the tint swells, the title slams down and the screen shakes,
            // then the choices rise in one by one. Everything ends fully visible.
            float fade = Balance.UiFallFadeMs;
            Motion.Run(_root, fade, t => _root.style.opacity = t, () => _root.style.opacity = 1f, Motion.InOutSine);
            Motion.Run(topBar, fade * 0.6f, t => { topBar.style.height = Length.Percent(Mathf.Lerp(50, 7, t)); botBar.style.height = Length.Percent(Mathf.Lerp(50, 7, t)); },
                () => { topBar.style.height = Length.Percent(7); botBar.style.height = Length.Percent(7); }, Motion.InOutSine, fade * 0.25f);
            if (!Motion.Reduced)
            {
                float phase = 0;
                tint.schedule.Execute(() =>
                {
                    phase += 0.016f * 0.35f * Mathf.PI * 2f;
                    float k = 0.5f + 0.5f * Mathf.Sin(phase);
                    tint.style.backgroundColor = Color.Lerp(new Color(0.55f, 0.06f, 0.16f, 0.30f), new Color(0.36f, 0.10f, 0.52f, 0.34f), k);
                }).Every(16);
            }
            prose.style.opacity = Motion.Reduced ? 1f : 0f;
            foreach (var r in reveal) r.style.opacity = Motion.Reduced ? 1f : 0f;
            Motion.Run(title, Balance.UiCelebrateSlamMs, t =>
            {
                Motion.SetScale(title, Mathf.LerpUnclamped(1.8f, 1f, t));
                title.style.opacity = Mathf.Clamp01(t * 2f);
            }, () =>
            {
                Motion.Shake(_root, Balance.UiFallShakeMs, Balance.UiFallShakePx);
                Motion.FadeSlideIn(prose, 0, 16, 500f, 150f);
                for (int i = 0; i < reveal.Count; i++) Motion.FadeSlideIn(reveal[i], 0, 26, 420f, 450f + i * 140f);
            }, Motion.OutCubic, words);
            _root.schedule.Execute(() => Aim(_choices, 0)).StartingIn(50);
        }

        /// <summary>A dark backing for white words, which are lost over the picture's pale parts.</summary>
        static void Backing(VisualElement words)
        {
            words.style.backgroundColor = new Color(0f, 0f, 0f, 0.68f);
            words.style.alignSelf = Align.Center;
            words.style.paddingLeft = 16; words.style.paddingRight = 16; words.style.paddingTop = 6; words.style.paddingBottom = 6;
            UiKit.Radius(words, 8);
        }

        /// <summary>The panel's own keyboard moves and presses are not wanted here: <see cref="Update"/> does both.</summary>
        static void Deafen(VisualElement layer)
        {
            layer.RegisterCallback<NavigationMoveEvent>(e => { e.StopImmediatePropagation(); layer.focusController?.IgnoreEvent(e); }, TrickleDown.TrickleDown);
            layer.RegisterCallback<NavigationSubmitEvent>(e =>
            {
                var kb = UnityEngine.InputSystem.Keyboard.current;
                if (kb == null || !kb.anyKey.isPressed) return; // the pad's A, sent by PadNav
                e.StopImmediatePropagation();
                layer.focusController?.IgnoreEvent(e);
            }, TrickleDown.TrickleDown);
        }

        void Aim(List<(Button button, Action act)> items, int to)
        {
            if (items.Count == 0) return;
            _aim = Mathf.Clamp(to, 0, items.Count - 1);
            UiKit.KeyboardNav = true;
            var b = items[_aim].button;
            b.Blur(); // focusing what already has the focus would not draw the outline
            b.Focus();
            b.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(b);
        }

        static VisualElement LetterBar(bool top)
        {
            var bar = new VisualElement { pickingMode = PickingMode.Ignore };
            bar.style.position = Position.Absolute;
            bar.style.left = 0; bar.style.right = 0;
            if (top) bar.style.top = 0; else bar.style.bottom = 0;
            bar.style.height = Length.Percent(7);
            bar.style.backgroundColor = Color.black;
            return bar;
        }

        void BuildConfirm(int idx)
        {
            var root = _doc.rootVisualElement;
            if (Confirming) return;
            _confirms.Clear();
            var overlay = UiKit.Fill(new VisualElement());
            Deafen(overlay);
            overlay.style.backgroundColor = new Color(0, 0, 0, 0.6f);
            overlay.style.justifyContent = Justify.Center;
            overlay.style.alignItems = Align.Center;
            var card = UiKit.Card(UiKit.Paper, 22);
            card.style.maxWidth = 640;
            UiKit.Border(card, 4, UiKit.Ink);
            card.style.borderBottomWidth = 9;
            card.Add(UiKit.Title("Are you sure?", 40));
            card.Add(UiKit.Text(_model.Options[idx].label, 22, null, true));
            card.Add(UiKit.Text(_model.Options[idx].preview, 18, UiKit.Muted));
            var row = UiKit.Row(); row.style.marginTop = 14;
            Action yes = () => { var cb = _onChosen; Destroy(gameObject); cb?.Invoke(idx); };
            var yesButton = UiKit.Button("Yes, this is the story", yes, UiKit.Red, UiKit.Paper);
            row.Add(yesButton);
            var goBack = UiKit.Button("Go back", Back, UiKit.Paper);
            goBack.name = PadNav.DefaultFocusName;
            row.Add(goBack);
            _confirms.Add((yesButton, yes));
            _confirms.Add((goBack, Back));
            card.Add(row);
            overlay.Add(card);
            root.Add(overlay);
            UiSound.Play(UiSfx.Open, 0.7f);
            Motion.Run(overlay, Balance.UiModalInMs, t =>
            {
                overlay.style.opacity = Mathf.Clamp01(t * 1.6f);
                Motion.SetScale(card, Mathf.LerpUnclamped(Balance.UiModalStartScale, 1f, t));
            }, () => { overlay.style.opacity = 1f; Motion.SetScale(card, 1f); }, Motion.OutBack);
            overlay.schedule.Execute(() => Aim(_confirms, 1)); // on the safe answer
        }

        /// <summary>The Fall screen on show, if any (cheap check for keyboard shortcuts).</summary>
        public static FallEventScreen Open { get; private set; }

        void OnDestroy() { if (Open == this) Open = null; Ringside.Presentation.Music.Duck(1f); }

        void Update()
        {
            // Esc on the confirmation = Go back (the fall itself can't be dismissed: it's this week's action).
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null) return;
            if (kb.escapeKey.wasPressedThisFrame) { Back(); return; }
            var items = Confirming ? _confirms : _choices;
            if (items.Count == 0) return;
            int step = kb.rightArrowKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame ? 1 :
                       kb.leftArrowKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame ? -1 : 0;
            if (step != 0) { Aim(items, _aim + step); return; }
            // Not in the first moment: the press that brought the Fall on must not answer it.
            if (Time.unscaledTime - _shownAt > 1f && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
                items[Mathf.Clamp(_aim, 0, items.Count - 1)].act();
        }

        /// <summary>Close the "Are you sure?" card, if it is up.</summary>
        public void Back()
        {
            var root = _doc != null ? _doc.rootVisualElement : null;
            if (root == null || root.childCount <= 1) return;
            root[root.childCount - 1].RemoveFromHierarchy();
            Aim(_choices, 0);
        }

        /// <summary>The layer taking input: the confirmation when it is up, else the choices.</summary>
        public VisualElement Top
        {
            get { var root = _doc != null ? _doc.rootVisualElement : null; return root != null && root.childCount > 0 ? root[root.childCount - 1] : null; }
        }
    }

    /// <summary>Placeholder audio built in code so the game is audible before real clips exist. AUDIO SWAP POINT.</summary>
    public static class ProceduralAudio
    {
        public static AudioClip Sting()
        {
            const int rate = 44100; float len = 2.2f; int n = (int)(rate * len);
            var data = new float[n];
            float[] notes = { 196f, 233.08f, 293.66f }; // low minor triad, rising
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float env = Mathf.Exp(-t * 1.4f) * Mathf.Clamp01(t * 20f);
                float s = 0;
                for (int k = 0; k < notes.Length; k++)
                    if (t > k * 0.18f) s += Mathf.Sin(2 * Mathf.PI * notes[k] * t) * 0.3f + Mathf.Sin(2 * Mathf.PI * notes[k] * 2 * t) * 0.08f;
                data[i] = s * env;
            }
            var clip = AudioClip.Create("FallSting", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static AudioClip Blip(float freq = 880f, float len = 0.12f)
        {
            const int rate = 44100; int n = (int)(rate * len);
            var data = new float[n];
            for (int i = 0; i < n; i++) { float t = i / (float)rate; data[i] = Mathf.Sin(2 * Mathf.PI * freq * t) * Mathf.Exp(-t * 25f) * 0.4f; }
            var clip = AudioClip.Create("Blip", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
