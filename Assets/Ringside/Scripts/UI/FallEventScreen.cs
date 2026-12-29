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
        /// <summary>Shown on the first fall only, under the prose.</summary>
        public string FirstFallExplainer = "Every great career has a fall. This isn't a game over, it's the second act: you keep your stats, your name and your legacy, and the climb back is faster and different.";
        public List<(string label, string preview)> Options = new List<(string, string)>();
    }

    /// <summary>
    /// The Fall: a full-screen dramatic moment, never a menu. The wrestler alone in the picture with the title beside
    /// them; below it a talk box like the rooms use, with the prose and the answers and what each one costs. A music
    /// sting, and an "Are you sure?" in the same box before anything happens.
    /// </summary>
    public sealed class FallEventScreen : MonoBehaviour
    {
        UIDocument _doc;
        AudioSource _audio;
        Action<int> _onChosen;
        FallScreenModel _model;
        VisualElement _root, _box;
        // The keys are read here: the outline is ours to move, so it cannot sit on the room behind.
        readonly List<(Button button, Action act)> _choices = new List<(Button, Action)>(), _confirms = new List<(Button, Action)>();
        int _aim, _asked;
        float _shownAt, _confirmAt;

        /// <summary>The "Are you sure?" box is up.</summary>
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
            _root.style.backgroundColor = Color.black; // nothing of the room behind
            _root.style.overflow = Overflow.Hidden;
            root.Add(_root);

            // The locker room fills the screen above the box, so the box never lies on the wrestler: a slow push-in on
            // somebody sitting there, head to boots.
            var frame = new VisualElement { pickingMode = PickingMode.Ignore };
            frame.style.position = Position.Absolute;
            frame.style.left = 0; frame.style.right = 0; frame.style.top = Length.Percent(7); frame.style.bottom = Length.Percent(BoxPercent);
            _root.Add(frame);
            var still = new StillView(Cinematics.TheFall, new Shot(1f, 0.50f, 0.735f, 1.05f, 0.505f, 0.74f)) { AsShot = true };
            if (still.HasImage)
            {
                frame.Add(still);
                if (!still.Staged) frame.Add(new PixelParticles(ParticleKind.Rain, new Rect(0, 0, 1, 1)));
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

            // The title stands on the lockers beside the wrestler.
            var beside = UiKit.Column();
            beside.pickingMode = PickingMode.Ignore;
            beside.style.position = Position.Absolute;
            beside.style.left = Length.Percent(4); beside.style.width = Length.Percent(36); beside.style.top = 0; beside.style.bottom = 0;
            beside.style.justifyContent = Justify.Center;
            frame.Add(beside);
            var title = UiKit.Headline(_model.Title, 80, UiKit.Yellow);
            title.style.unityTextOutlineColor = new Color(0.35f, 0.02f, 0.08f);
            beside.Add(title);
            var framing = UiKit.Text("\u201C" + _model.FramingLine + "\u201D", 20, UiKit.Yellow);
            framing.style.unityFontStyleAndWeight = FontStyle.Italic;
            Backing(framing);
            beside.Add(framing);

            _box = Box("", _model.Prose, _model.IsFirstFall ? _model.FirstFallExplainer : "", out var answers);
            for (int i = 0; i < _model.Options.Count; i++)
            {
                int idx = i;
                Answer(answers, _choices, _model.Options[i].label, _model.Options[i].preview, UiKit.Paper, UiKit.Ink, () => BuildConfirm(idx));
            }
            _root.Add(_box);
            // Long answers make the box taller: the picture always ends where the box begins.
            _box.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                float top = _box.layout.y, all = _root.layout.height;
                if (top > 0f && all > top) frame.style.bottom = all - top - 2f;
            });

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
            framing.style.opacity = _box.style.opacity = Motion.Reduced ? 1f : 0f;
            Motion.Run(title, Balance.UiCelebrateSlamMs, t =>
            {
                Motion.SetScale(title, Mathf.LerpUnclamped(1.8f, 1f, t));
                title.style.opacity = Mathf.Clamp01(t * 2f);
            }, () =>
            {
                Motion.Shake(_root, Balance.UiFallShakeMs, Balance.UiFallShakePx);
                Motion.FadeSlideIn(framing, 0, 16, 500f, 150f);
                Motion.FadeSlideIn(_box, 0, 26, 420f, 450f);
            }, Motion.OutCubic, words);
            _root.schedule.Execute(() => Aim(_choices, 0)).StartingIn(50);
        }

        /// <summary>A dark backing for white words, which are lost over the picture's pale parts.</summary>
        static void Backing(VisualElement words)
        {
            words.style.backgroundColor = new Color(0f, 0f, 0f, 0.68f);
            words.style.alignSelf = Align.FlexStart;
            words.style.paddingLeft = 16; words.style.paddingRight = 16; words.style.paddingTop = 6; words.style.paddingBottom = 6;
            UiKit.Radius(words, 8);
        }

        /// <summary>How much of the screen, from the bottom, the box and the lower bar take.</summary>
        const float BoxPercent = 40f;

        /// <summary>The rooms' talk box: words on the left, answers on the right, standing on the lower bar.</summary>
        static VisualElement Box(string head, string text, string more, out VisualElement answers)
        {
            var box = UiKit.Card(new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.95f), 14);
            UiKit.Border(box, 3, UiKit.Paper);
            box.style.flexDirection = FlexDirection.Row;
            box.style.position = Position.Absolute;
            box.style.left = Length.Percent(4); box.style.right = Length.Percent(4); box.style.bottom = Length.Percent(7.5f);
            box.style.marginLeft = box.style.marginRight = box.style.marginTop = box.style.marginBottom = 0;
            box.style.minHeight = Length.Percent(BoxPercent - 9f);
            var words = UiKit.Column();
            words.style.width = Length.Percent(38); words.style.flexShrink = 0; words.style.paddingRight = 18;
            if (head.Length > 0) words.Add(UiKit.Title(head, 34, UiKit.Yellow));
            words.Add(UiKit.Text(text, 21, UiKit.Paper));
            if (more.Length > 0)
            {
                var extra = UiKit.Text(more, 17, UiKit.Yellow);
                extra.style.marginTop = 10;
                words.Add(extra);
            }
            box.Add(words);
            answers = UiKit.Column();
            answers.style.flexGrow = 1; answers.style.flexShrink = 1; answers.style.flexBasis = 0;
            answers.style.justifyContent = Justify.Center;
            box.Add(answers);
            return box;
        }

        static void Answer(VisualElement answers, List<(Button button, Action act)> into, string label, string detail, Color back, Color ink, Action act)
        {
            var row = UiKit.Row();
            row.style.flexWrap = Wrap.NoWrap;
            var number = UiKit.Text((into.Count + 1).ToString(), 15, UiKit.Yellow, true);
            number.style.width = 18; number.style.flexShrink = 0;
            row.Add(number);
            var b = UiKit.Button("", act, back, ink, 18);
            b.style.flexGrow = 1; b.style.flexShrink = 1; b.style.alignItems = Align.Stretch;
            b.style.flexDirection = FlexDirection.Column;
            b.style.unityTextAlign = TextAnchor.MiddleLeft;
            b.style.minHeight = 40; b.style.paddingTop = b.style.paddingBottom = 4; b.style.marginBottom = 5;
            var name = UiKit.Text(label, 18, ink, true);
            name.pickingMode = PickingMode.Ignore;
            Tight(name);
            b.Add(name);
            if (detail.Length > 0)
            {
                var more = UiKit.Text(detail, 14, ink);
                more.pickingMode = PickingMode.Ignore;
                Tight(more);
                b.Add(more);
            }
            row.Add(b);
            answers.Add(row);
            into.Add((b, act));
        }

        /// <summary>The theme's own space above and below a label makes three answers too tall.</summary>
        static void Tight(VisualElement words) => words.style.marginTop = words.style.marginBottom = words.style.paddingTop = words.style.paddingBottom = 0;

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
            // The same box asks again, so the picture stays in view.
            var card = Box("Are you sure?", _model.Options[idx].label + ". " + _model.Options[idx].preview, "", out var answers);
            Answer(answers, _confirms, "Go back", "", UiKit.Paper, UiKit.Ink, Back);
            _confirms[0].button.name = PadNav.DefaultFocusName;
            Answer(answers, _confirms, "Yes, this is the story", "", UiKit.Red, UiKit.Paper, () => { var cb = _onChosen; Destroy(gameObject); cb?.Invoke(idx); });
            card.style.minHeight = _box.layout.height; // the picture above stays as it is
            overlay.Add(card);
            root.Add(overlay);
            _box.style.visibility = Visibility.Hidden;
            _asked = idx;
            _confirmAt = Time.unscaledTime;
            UiSound.Play(UiSfx.Open, 0.7f);
            overlay.schedule.Execute(() => Aim(_confirms, 0)); // on the safe answer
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
            if (Time.unscaledTime - _shownAt <= 1f || Time.unscaledTime - _confirmAt < 0.2f) return;
            for (int i = 0; i < items.Count && i < 9; i++)
                if (kb[UnityEngine.InputSystem.Key.Digit1 + i].wasPressedThisFrame) { items[i].act(); return; }
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
                items[Mathf.Clamp(_aim, 0, items.Count - 1)].act();
        }

        /// <summary>Close the "Are you sure?" box, if it is up.</summary>
        public void Back()
        {
            var root = _doc != null ? _doc.rootVisualElement : null;
            if (root == null || root.childCount <= 1) return;
            root[root.childCount - 1].RemoveFromHierarchy();
            _box.style.visibility = Visibility.Visible;
            _box.schedule.Execute(() => Aim(_choices, _asked)).StartingIn(50); // hidden things can't take the focus, so once it is back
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
