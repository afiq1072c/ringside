using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>
    /// Boot intro (once per launch, before the title; Settings "Play intro"): the walk to the curtain, the entrance
    /// through the pyro, then the arena, each a slow Ken Burns move with crossfades, embers off the pyro and camera
    /// flashes in the crowd; the RINGSIDE logo slams in on the last shot. Any key, click, Esc or the Skip button
    /// goes straight to the title. Reduce motion: no moves or particles, just the crossfades.
    /// </summary>
    public sealed class IntroScreen : UiScreen
    {
        static bool _played;

        /// <summary>Statics survive "enter play mode without domain reload": reset them each run.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _played = false;

        public static bool PlayedThisLaunch => _played;
        public static void MarkPlayed() => _played = true;

        sealed class Cut
        {
            public VisualElement Layer;
            public StillView View;
            public float Start, Length;
        }

        Cut[] _cuts;
        Label _logo, _hint;
        VisualElement _flash, _frame;
        Button _skip;
        bool _done, _slammed, _musicStarted;
        readonly bool[] _whooshed = new bool[8];
        float _end;

        protected override void Build(VisualElement root)
        {
            root.style.backgroundColor = Color.black;
            root.AddToClassList(PadNav.OwnPadClass);
            root.pickingMode = PickingMode.Position;
            root.style.overflow = Overflow.Hidden;
            _frame = UiKit.Fill(new VisualElement { name = "IntroFrame", pickingMode = PickingMode.Ignore });
            root.Add(_frame);

            float x = Balance.UiIntroCrossfadeMs / 1000f;
            float a = Balance.UiIntroShotAMs / 1000f, b = Balance.UiIntroShotBMs / 1000f, c = Balance.UiIntroShotCMs / 1000f;
            _cuts = new[]
            {
                // Down the corridor toward the light: push in, drifting up to the curtain.
                MakeCut(Cinematics.WalkToCurtain, new Shot(1.20f, 0.50f, 0.44f, 1.34f, 0.50f, 0.36f), 0f, a, null),
                // Through the pyro: pull back from the wrestler's back to the stage, embers off both columns.
                MakeCut(Cinematics.IntroEntrance, new Shot(1.30f, 0.56f, 0.62f, 1.16f, 0.50f, 0.54f), a - x, b,
                    new PixelParticles(ParticleKind.Embers, new Rect(0, 0, 1, 1), new Vector2(0.07f, 0.62f), new Vector2(0.93f, 0.62f))),
                // The arena: slow drift down onto the ring, flashes popping in the stands.
                MakeCut(Cinematics.TitleArena, new Shot(1.28f, 0.50f, 0.40f, 1.14f, 0.50f, 0.50f), a + b - 2f * x, c,
                    new PixelParticles(ParticleKind.Flashes, new Rect(0.04f, 0.30f, 0.92f, 0.42f))),
            };
            _end = a + b + c - 2f * x;

            // Letterbox.
            _frame.Add(Bar(true));
            _frame.Add(Bar(false));

            var col = UiKit.Fill(new VisualElement { pickingMode = PickingMode.Ignore });
            col.style.justifyContent = Justify.Center;
            col.style.alignItems = Align.Center;
            _logo = UiKit.Headline(Ringside.Career.GameTitle.Logo, Balance.UiIntroLogoSize, UiKit.Yellow);
            _logo.style.unityTextOutlineWidth = 3;
            _logo.style.letterSpacing = 8;
            _logo.style.unityTextAlign = TextAnchor.MiddleCenter;
            _logo.pickingMode = PickingMode.Ignore;
            _logo.style.opacity = 0f;
            col.Add(_logo);
            _frame.Add(col);

            _flash = UiKit.Fill(new VisualElement { name = "IntroFlash", pickingMode = PickingMode.Ignore });
            _flash.style.backgroundColor = Color.white;
            _flash.style.opacity = 0f;
            _frame.Add(_flash);

            _hint = UiKit.Text("PRESS ANY KEY TO SKIP", 18, UiKit.Paper, true);
            _hint.style.letterSpacing = 5;
            _hint.style.position = Position.Absolute;
            _hint.style.left = 0; _hint.style.right = 0;
            _hint.style.bottom = Length.Percent(Balance.UiIntroLetterboxPct * 0.5f - 1.2f);
            _hint.style.unityTextAlign = TextAnchor.MiddleCenter;
            _hint.pickingMode = PickingMode.Ignore;
            _hint.style.opacity = 0f;
            root.Add(_hint);

            _skip = UiKit.Button("Skip", Finish, new Color(0f, 0f, 0f, 0.55f), UiKit.Paper, 15);
            _skip.style.position = Position.Absolute;
            _skip.style.right = 18; _skip.style.bottom = 12;
            _skip.style.marginRight = 0;
            UiKit.SetButtonBorder(_skip, UiKit.Paper, 2);
            root.Add(_skip);

            // A click anywhere skips. On pointer UP, so no button is left holding the pointer when the title appears
            // (the Skip button's own click lands here too and is harmless: Finish runs once).
            root.RegisterCallback<PointerUpEvent>(_ => Finish());
        }

        Cut MakeCut(string still, Shot shot, float start, float length, PixelParticles fx)
        {
            var layer = UiKit.Fill(new VisualElement { pickingMode = PickingMode.Ignore });
            layer.style.opacity = 0f;
            var view = new StillView(still, shot);
            layer.Add(view);
            if (fx != null && !Motion.Reduced && !view.Staged)
            {
                fx.Map = view.ToLocal; // emitters ride on the image (the pyro), not the screen
                layer.Add(fx);
            }
            _frame.Add(layer);
            return new Cut { Layer = layer, View = view, Start = start, Length = length };
        }

        static VisualElement Bar(bool top)
        {
            var bar = new VisualElement { pickingMode = PickingMode.Ignore };
            bar.style.position = Position.Absolute;
            bar.style.left = 0; bar.style.right = 0;
            if (top) bar.style.top = 0; else bar.style.bottom = 0;
            bar.style.height = Length.Percent(Balance.UiIntroLetterboxPct);
            bar.style.backgroundColor = Color.black;
            return bar;
        }

        public override void OnShown()
        {
            // Silence and a murmuring crowd first; the music joins just before the logo slams (see MusicLeadSeconds).
            Ringside.Presentation.Music.Stop(0.3f);
            Ringside.Presentation.Music.PlayCrowdBed(0.5f, 1.8f);
            if (Root == null) return;
            bool reduced = Motion.Reduced;
            float x = Balance.UiIntroCrossfadeMs / 1000f;
            float logoAt = _cuts[2].Start + Balance.UiIntroLogoDelayMs / 1000f;
            float slam = Balance.UiIntroLogoSlamMs / 1000f;
            float hintAt = Balance.UiIntroHintDelayMs / 1000f;
            foreach (var c in _cuts) c.View.Set(reduced ? 0.5f : 0f);

            float musicAt = logoAt + slam - Balance.UiIntroMusicLeadSeconds;
            Cinematics.Loop(Root, t =>
            {
                if (_done) return false;
                // The song's first hit is MusicLeadSeconds after it starts, so that hit lands with the logo.
                if (!_musicStarted && t >= musicAt)
                {
                    _musicStarted = true;
                    Ringside.Presentation.Music.Play(Ringside.Presentation.Music.MenuTitle, 1f, 0.05f); // the title carries the same song on
                    Ringside.Presentation.Music.StopCrowdBed(1.2f);
                }
                // A whoosh on each cut (the shot change).
                for (int i = 1; i < _cuts.Length; i++)
                    if (t >= _cuts[i].Start && !_whooshed[i]) { _whooshed[i] = true; UiSound.Play(UiSfx.Whoosh, 0.5f); }
                if (AnyInput()) { Finish(); return false; }

                for (int i = 0; i < _cuts.Length; i++)
                {
                    var c = _cuts[i];
                    float lt = t - c.Start;
                    // Each cut fades in over the one below it (the first from black); the stack order does the crossfade.
                    float fadeIn = i == 0 ? 0.5f : x;
                    c.Layer.style.opacity = Mathf.Clamp01(lt / fadeIn);
                    c.Layer.style.display = lt > -0.05f && (i == _cuts.Length - 1 || t < _cuts[i + 1].Start + x + 0.05f) ? DisplayStyle.Flex : DisplayStyle.None;
                    if (!reduced && lt >= 0f) c.View.Set(Mathf.Clamp01(lt / c.Length));
                }

                // Logo slam (reduced: simple fade), white flash and a jolt on impact.
                float lp = (t - logoAt) / slam;
                if (lp >= 0f)
                {
                    if (reduced) _logo.style.opacity = Mathf.Clamp01(lp);
                    else
                    {
                        float e = Motion.OutBack(Mathf.Clamp01(lp));
                        Motion.SetScale(_logo, Mathf.LerpUnclamped(Balance.UiIntroLogoFromScale, 1f, e));
                        _logo.style.opacity = Mathf.Clamp01(lp * 2.5f);
                    }
                    if (lp >= 1f && !_slammed)
                    {
                        _slammed = true;
                        UiSound.Play(UiSfx.Fanfare, 0.8f);
                        if (!reduced)
                        {
                            Motion.Shake(_frame, Balance.UiIntroShakeMs, Balance.UiIntroShakePx);
                            Cinematics.Loop(_flash, ft => { _flash.style.opacity = Mathf.Clamp01(0.65f * (1f - ft / 0.28f)); return ft < 0.28f; });
                        }
                    }
                }
                else Motion.SetScale(_logo, reduced ? 1f : Balance.UiIntroLogoFromScale);

                // "Press any key" blinks in after a moment.
                if (t > hintAt)
                {
                    float blink = reduced ? 1f : 0.55f + 0.45f * Mathf.Cos((t - hintAt) * Mathf.PI * 2f * Balance.UiIntroHintBlinkHz);
                    _hint.style.opacity = Mathf.Clamp01((t - hintAt) / 0.4f) * blink;
                }

                // Last beat: fade to black, then the title (which opens on the same arena).
                if (t >= _end)
                {
                    float o = (t - _end) / (Balance.UiIntroOutMs / 1000f);
                    _frame.style.opacity = 1f - Mathf.Clamp01(o);
                    _hint.style.opacity = 0f;
                    if (o >= 1f) { Finish(); return false; }
                }
                return true;
            });
        }

        static bool AnyInput()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.anyKey.wasPressedThisFrame) return true;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null && (mouse.leftButton.wasReleasedThisFrame || mouse.rightButton.wasReleasedThisFrame)) return true;
            var pad = UnityEngine.InputSystem.Gamepad.current;
            if (pad != null && (pad.startButton.wasPressedThisFrame || pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame)) return true;
            return false;
        }

        public override bool OnBack() { Finish(); return true; }

        void Finish()
        {
            if (_done) return;
            _done = true;
            Ringside.Presentation.Music.StopCrowdBed(0.6f);
            if (_skip != null) _skip.SetEnabled(false);
            App.ShowTitle();
        }
    }
}
