using System;
using System.Collections.Generic;
using Ringside.Career;
using Ringside.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>
    /// Plays the story (words and shots: Career/Story/StoryScript, timing: StoryTimeline, pictures: StoryScenes) as a
    /// film: a wide strip, slow camera, cuts, dissolves and fades, the words in the bar below, no voices. It runs by
    /// itself; click, Space or Enter goes to the next line, Esc or Skip ends the scene. The whole thing is one quiet
    /// modal, so whatever comes next is already waiting under the black.
    /// </summary>
    public static class StoryPlayer
    {
        /// <summary>Seconds of the fade from the title screen, the black after it, and the fade at a chapter's end.</summary>
        const float TitleFade = 2.6f, TitleHold = 0.9f, EndFade = 1.2f;
        const float HintSeconds = 5f;
        /// <summary>A question can't be answered this soon after it appears: a press meant for the last line must not choose.</summary>
        const float AskGuard = 0.45f;

        static readonly Color White = Color.white, Red = new Color(1f, 0.42f, 0.42f);

        /// <summary>The autoplayer tests careers, not films.</summary>
        public static bool Off => PlayerPrefs.GetInt(Autoplayer.FlagKey, 0) == 1 || UnityEngine.Object.FindAnyObjectByType<Autoplayer>() != null;

        /// <summary>START GAME: the title fades slowly to black, the music with it, and the story opens. Then <paramref name="done"/>.</summary>
        public static void FromTitle(GameRoot app, Action done)
        {
            if (Off) { done?.Invoke(); return; }
            Run(app, new List<StorySequence> { StoryScript.Build(StoryChapter.Prologue, "") }, TitleFade, TitleHold, done);
        }

        /// <summary>Chapters of the running career, one after the other, each marked as told. Calls next at the end (at once when there are none).</summary>
        public static void Play(GameRoot app, List<StoryChapter> chapters, bool won, Action next)
        {
            if (chapters == null || chapters.Count == 0) { next?.Invoke(); return; }
            var career = app.Career;
            var films = new List<StorySequence>();
            foreach (var c in chapters)
            {
                films.Add(StoryScript.Build(c, career.StoryName(c), won));
                career.MarkStory(c, won);
            }
            app.TipsQuiet = true; // no tip straight after a chapter
            if (career.PendingMatch == null) app.Autosave();
            if (Off) { next?.Invoke(); return; }
            Run(app, films, 0f, 0f, next, veteran: career.StoryVeteran);
        }

        /// <summary>After the ending: what became of everybody, and the credits. Its own film, so skipping the ending does not lose it.</summary>
        public static void Epilogue(GameRoot app, bool retired, Action next)
        {
            if (Off) { next?.Invoke(); return; }
            app.TipsQuiet = true;
            Run(app, new List<StorySequence> { StoryScript.Epilogue(app.Career.Player.Name, retired) }, 0f, 0f, next);
        }

        /// <summary>After the bell of the final match, still in the ring: do the boots stay there? The answer is handed on once the
        /// film is over (0 = they stay), so until then the career, and its wrestler in these pictures, is as it was.</summary>
        public static void FinalBell(GameRoot app, bool won, Action<int> answered)
        {
            app.TipsQuiet = true;
            string name = app.Career.Player.Name;
            var film = StoryScript.FinalBell(name, won);
            var ask = new Question();
            // "Not done yet" stands first, where the outline starts: retiring can't be taken back.
            for (int i = StoryScript.FinalAnswers.Length - 1; i >= 0; i--) ask.Answers.Add((StoryScript.FinalAnswers[i].label, "", StoryScript.FinalAnswers[i].means, true));
            int answer = 1;
            ask.Pick = i => { answer = StoryScript.FinalAnswers.Length - 1 - i; StoryScript.FinalReply(film, answer, name); };
            Run(app, new List<StorySequence> { film }, 0f, 0f, () => answered(answer), null, ask);
        }

        /// <summary>The goodbye of a wrestler who has just retired: the boots in the ring (unless that was just seen), and for the
        /// first of them the story's last chapter.</summary>
        public static void Goodbye(GameRoot app, HallOfFameEntry who, bool seenInTheRing, Action next)
        {
            var career = app.Career;
            var films = new List<StorySequence>();
            if (!seenInTheRing) films.Add(StoryScript.Farewell(who.Name));
            foreach (var c in career.StoryAfterWeek())
            {
                films.Add(StoryScript.Build(c, career.StoryName(c)));
                career.MarkStory(c);
            }
            app.TipsQuiet = true;
            app.Autosave();
            if (Off || films.Count == 0) { next?.Invoke(); return; }
            Run(app, films, 0f, 0f, next, veteran: who);
        }

        /// <summary>A short scene between two chapters. When it asks something, the answer is applied as it is given; either way it is marked as told.</summary>
        public static void Beat(GameRoot app, StoryBeat beat, Action next)
        {
            if (beat == null) { next?.Invoke(); return; }
            var career = app.Career;
            string name = career.Player.Name, friend = career.StoryFriend(beat);
            void Told(int answer) { career.MarkBeat(beat, answer); app.Autosave(); }
            if (Off) { Told(beat.Answers.Length == 0 ? -1 : career.CanAnswer(beat.Answers[0]) ? 0 : 1); next?.Invoke(); return; }
            app.TipsQuiet = true;
            var film = StoryScript.BuildBeat(beat, name, friend);
            if (beat.Answers.Length == 0) { Told(-1); Run(app, new List<StorySequence> { film }, 0f, 0f, next, friend); return; }
            var ask = new Question();
            foreach (var a in beat.Answers) ask.Answers.Add((StoryScript.AnswerLabel(a, name, friend), career.AnswerEffects(a), career.AnswerPrice(a), career.CanAnswer(a)));
            ask.Pick = i => { Told(i); StoryScript.Reply(film, beat.Answers[i], name, friend); };
            Run(app, new List<StorySequence> { film }, 0f, 0f, next, friend, ask);
        }

        /// <summary>The question at the end of a scene: what can be answered, what each answer does (shown only once it is given), its price if it has one, and whether that can be paid.</summary>
        sealed class Question
        {
            public readonly List<(string label, string effects, string price, bool can)> Answers = new List<(string, string, string, bool)>();
            public Action<int> Pick;
        }

        /// <summary>A chapter again, from the locker's story card.</summary>
        public static void Again(GameRoot app, StoryChapter c)
        {
            var career = app.Career;
            bool won = c == StoryChapter.Ringside ? career.Save.ShowdownResult >= 0 : career.Story.FirstMatchWon;
            var films = new List<StorySequence> { StoryScript.Build(c, career.StoryName(c), won) };
            if (c == StoryChapter.Ringside) films.Add(StoryScript.Epilogue(career.StoryName(c)));
            Run(app, films, 0.8f, 0.2f, Music.PlayHub, veteran: career.StoryVeteran);
        }

        // ------------------------------------------------------------------ the film

        static void Run(GameRoot app, List<StorySequence> films, float fadeOut, float hold, Action done, string friend = null, Question ask = null, HallOfFameEntry veteran = null)
        {
            Cinematics.Veteran = veteran;
            Cinematics.FoeName = null; // the Rival of these scenes is Grant Sterling, not last week's opponent
            Cinematics.FriendName = friend;
            var root = UiKit.Fill(new VisualElement { name = "Story", pickingMode = PickingMode.Position });
            root.AddToClassList(PadNav.OwnPadClass);
            root.style.backgroundColor = Color.black;
            root.style.overflow = Overflow.Hidden;
            root.style.opacity = fadeOut > 0f ? 0f : 1f;

            var strip = new VisualElement { name = "Picture", pickingMode = PickingMode.Ignore };
            strip.style.position = Position.Absolute; strip.style.left = 0; strip.style.right = 0;
            strip.style.top = Length.Percent(StoryTimeline.TopShare * 100f); strip.style.height = Length.Percent(StoryTimeline.PictureShare * 100f);
            strip.style.overflow = Overflow.Hidden;
            root.Add(strip);
            var views = UiKit.Fill(new VisualElement { pickingMode = PickingMode.Ignore });
            strip.Add(views);
            var dark = UiKit.Fill(new VisualElement { pickingMode = PickingMode.Ignore });
            dark.style.backgroundColor = Color.black;
            strip.Add(dark);

            var caption = UiKit.Headline("", 46, White);
            caption.style.position = Position.Absolute; caption.style.left = 70; caption.style.bottom = 24;
            caption.style.letterSpacing = 10; caption.style.unityTextOutlineWidth = 0; caption.style.opacity = 0f;
            caption.pickingMode = PickingMode.Ignore;
            strip.Add(caption);

            var words = new VisualElement { pickingMode = PickingMode.Ignore };
            words.style.position = Position.Absolute; words.style.left = 50; words.style.right = 50; words.style.bottom = 0;
            words.style.top = Length.Percent((StoryTimeline.TopShare + StoryTimeline.PictureShare) * 100f);
            words.style.alignItems = Align.Center; words.style.paddingTop = 8;
            root.Add(words);
            var who = UiKit.Text("", 21, Red, true);
            who.style.letterSpacing = 4; who.style.unityTextAlign = TextAnchor.MiddleCenter; who.style.height = 28;
            words.Add(who);
            var line = UiKit.Text("", 36, White);
            line.style.unityTextAlign = TextAnchor.UpperCenter; line.style.whiteSpace = WhiteSpace.Normal;
            words.Add(line);

            var hint = UiKit.Text("CLICK / SPACE: NEXT     ESC: SKIP", 14, new Color(1f, 1f, 1f, 0.7f), true);
            hint.style.position = Position.Absolute; hint.style.left = 22; hint.style.bottom = 10; hint.style.letterSpacing = 3;
            hint.pickingMode = PickingMode.Ignore;
            root.Add(hint);

            var sound = new Sound(app.transform);
            bool finished = false;
            Action finish = () =>
            {
                if (finished) return;
                finished = true;
                sound.End();
                Cinematics.Veteran = null;
                Curtain.Dip(app.transform);
                try { done?.Invoke(); } // under the black, so the next screen is there when it lifts
                catch (Exception e) { Debug.LogException(e); }
                app.Router.CloseModal(root, true);
            };
            float last = -1f, lead = fadeOut + hold, t = 0f, hintUntil = lead + HintSeconds, now = 0f;
            bool asking = false;
            float askedAt = 0f, answeredAt = -1f;
            int aim = -1; // the answer with the outline
            // A scene that asks can be skipped up to its question, not past it: the answer is the player's.
            Action leave = () => { if (ask == null) finish(); else if (!asking) t = 1e6f; };
            var choice = new VisualElement { name = "Choice", pickingMode = PickingMode.Ignore };
            choice.style.position = Position.Absolute; choice.style.left = 0; choice.style.right = 0; choice.style.bottom = 26;
            choice.style.flexDirection = FlexDirection.Row; choice.style.justifyContent = Justify.Center; choice.style.alignItems = Align.Stretch;
            root.Add(choice); // in the black under the picture, where the answers hide no boots
            Button skip = null;
            Action<int> pick = i =>
            {
                if (!asking || i < 0 || now < askedAt + AskGuard) return;
                answeredAt = now;
                string effects = ask.Answers[i].effects; var answered = ask;
                asking = false; ask = null;
                skip.style.display = DisplayStyle.Flex;
                root.AddToClassList(PadNav.OwnPadClass);
                app.Router.SetDismiss(root, leave);
                who.style.display = DisplayStyle.Flex; who.style.height = 28; words.style.paddingTop = 8; line.style.fontSize = 36;
                choice.Clear();
                answered.Pick(i);
                if (effects.Length == 0) return;
                var did = UiKit.Text(effects, 22, UiKit.Yellow, true); // what it did, while the reply is said
                did.style.backgroundColor = new Color(0f, 0f, 0f, 0.6f); did.style.paddingLeft = did.style.paddingRight = 14; did.style.paddingTop = did.style.paddingBottom = 4;
                UiKit.Tight(did);
                choice.Add(did);
            };

            skip = UiKit.Button("Skip", leave, new Color(0f, 0f, 0f, 0.55f), UiKit.Paper, 15);
            skip.style.position = Position.Absolute; skip.style.right = 18; skip.style.bottom = 8; skip.style.marginRight = 0;
            UiKit.SetButtonBorder(skip, UiKit.Paper, 2);
            root.Add(skip);

            root.RegisterCallback<PointerMoveEvent>(e => { if (e.deltaPosition.sqrMagnitude > 4f) hintUntil = Mathf.Max(hintUntil, now + 2.5f); });
            int film = 0, shot = -1, sfxShot = -1;
            var open = new Dictionary<int, StillView>();
            if (fadeOut > 0f) Music.Stop(fadeOut); // Start Game: the menu theme fades out with the title, into silence and black

            Interstitials.OnAttach(root, () =>
            {
                app.Router.SetDismiss(root, leave);
                Cinematics.Loop(root, clock =>
                {
                    if (finished) return false;
                    float dt = last < 0f ? 0f : Mathf.Min(0.1f, clock - last);
                    last = clock; now += dt;
                    var press = now > 0.35f ? ShowdownCutscene.ReadInput() : ShowdownCutscene.Press.None;
                    if (press == ShowdownCutscene.Press.Skip) { leave(); if (finished) return false; }
                    if (press == ShowdownCutscene.Press.Next && now < answeredAt + 0.2f) press = ShowdownCutscene.Press.None; // the press that answered
                    // Enter and Space choose the outlined answer (the pad's A comes through PadNav; the mouse clicks).
                    var kb = UnityEngine.InputSystem.Keyboard.current;
                    if (asking && kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
                    {
                        press = ShowdownCutscene.Press.None;
                        pick(aim);
                    }
                    // The arrows too, rather than trust the panel to have heard them. There are two answers, so a side is a place
                    // to be, not a step to take: when the panel does move the outline, this changes nothing.
                    if (asking && kb != null)
                    {
                        if (kb.rightArrowKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame) Aim(choice, true);
                        else if (kb.leftArrowKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame) Aim(choice, false);
                    }
                    float h = asking ? 0f : Mathf.Clamp01((hintUntil - now) / 0.6f);
                    hint.style.opacity = h; skip.style.opacity = h;

                    if (now < lead)
                    {
                        float k = Mathf.Clamp01(now / Mathf.Max(0.01f, fadeOut));
                        root.style.opacity = k * k * (3f - 2f * k);
                        dark.style.opacity = 1f;
                        return true;
                    }
                    root.style.opacity = 1f;

                    var q = films[film];
                    if (asking) { }
                    else if (press == ShowdownCutscene.Press.Next) t = StoryTimeline.NextBeat(q, t);
                    else t += dt;
                    if (ask != null && t >= q.Seconds - EndFade)
                    {
                        t = q.Seconds - EndFade; // the picture waits
                        if (!asking)
                        {
                            asking = true; askedAt = now;
                            skip.style.display = DisplayStyle.None; // there is nothing to skip, and the pad must not land on it
                            app.Router.SetDismiss(root, null); // Esc has nothing to do here, and the hint must not offer it
                            var said = q.Shots[q.Shots.Count - 1].Lines;
                            // Room for the answers: smaller words, and no empty line where nobody is named.
                            who.style.display = said.Count > 0 && said[said.Count - 1].Speaker.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                            who.style.height = 24; words.style.paddingTop = 0; line.style.fontSize = 30; UiKit.Tight(line); UiKit.Tight(who);
                            root.RemoveFromClassList(PadNav.OwnPadClass); // the pad moves between the answers
                            Ask(choice, ask, pick, i => aim = i);
                        }
                    }
                    if (t >= q.Seconds)
                    {
                        if (++film >= films.Count) { finish(); return false; }
                        foreach (var v in open.Values) v.RemoveFromHierarchy();
                        open.Clear(); shot = sfxShot = -1; t = 0f;
                        q = films[film];
                    }

                    var m = StoryTimeline.Sample(q, t);
                    for (; shot < m.Shot; shot++) sound.Enter(q.Shots[shot + 1], shot < 0);
                    var s = q.Shots[m.Shot];
                    if (s.Sfx != null && sfxShot != m.Shot && m.Local >= s.SfxAt) { sfxShot = m.Shot; if (m.Local < s.SfxAt + 1f) sound.Play(s.Sfx); }
                    sound.Tick(dt);

                    Show(views, open, q, m.Shot, m.Local, m.Mix);
                    if (m.Under >= 0) Show(views, open, q, m.Under, m.UnderLocal, 1f);
                    foreach (var i in new List<int>(open.Keys))
                        if (i != m.Shot && i != m.Under) { open[i].RemoveFromHierarchy(); open.Remove(i); }
                    dark.style.opacity = Mathf.Max(m.Dark, 1f - Mathf.Clamp01((q.Seconds - t) / EndFade));

                    float ca = StoryTimeline.CaptionAlpha(s, m.Local);
                    caption.style.opacity = ca;
                    if (ca > 0f && caption.text != s.Caption)
                    {
                        // A chapter's name in the middle of its card, any other title in the corner of the picture.
                        bool card = s.Scene == StoryScript.CardScene;
                        caption.text = s.Caption;
                        caption.style.left = card ? 0 : 70; caption.style.right = card ? 0 : StyleKeyword.Auto;
                        caption.style.bottom = card ? Length.Percent(36f) : 24;
                        caption.style.fontSize = card ? 72 : 46;
                        caption.style.unityTextAlign = card ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
                    }

                    var l = StoryTimeline.LineAt(s, m.Local, out float la);
                    if (asking && s.Lines.Count > 0) { l = s.Lines[s.Lines.Count - 1]; la = 1f; } // the last thing said stays up
                    who.style.opacity = la; line.style.opacity = la;
                    if (l != null && line.text != l.Text)
                    {
                        line.text = l.Text; who.text = l.Speaker;
                        line.style.unityFontStyleAndWeight = l.Speaker.Length == 0 ? FontStyle.Italic : FontStyle.Normal; // the telling, not the talking
                    }
                    return true;
                });
            });
            app.Router.PushModal(root, true);
        }

        /// <summary>Puts the outline on the last answer that can be given, or on the first.</summary>
        static void Aim(VisualElement row, bool last)
        {
            var can = row.Query<Button>().Where(b => b.enabledSelf).ToList();
            if (can.Count == 0) return;
            UiKit.KeyboardNav = true;
            can[last ? can.Count - 1 : 0].Focus();
        }

        static void Ask(VisualElement row, Question ask, Action<int> pick, Action<int> aim)
        {
            Button first = null;
            for (int i = 0; i < ask.Answers.Count; i++)
            {
                int n = i; var a = ask.Answers[i];
                var b = UiKit.Button("", () => pick(n), UiKit.Ink, UiKit.Paper, 20);
                b.style.width = 470; b.style.marginLeft = b.style.marginRight = 12; b.style.paddingTop = b.style.paddingBottom = 6;
                b.style.flexDirection = FlexDirection.Column; b.style.alignItems = Align.Center; b.style.justifyContent = Justify.Center;
                UiKit.SetButtonBorder(b, UiKit.Paper, 4);
                var say = UiKit.Text(a.label, 23, UiKit.Paper, true); say.style.whiteSpace = WhiteSpace.Normal; say.style.unityTextAlign = TextAnchor.MiddleCenter;
                var does = UiKit.Text(a.price, 16, UiKit.Yellow); does.style.whiteSpace = WhiteSpace.Normal; does.style.unityTextAlign = TextAnchor.MiddleCenter;
                say.pickingMode = does.pickingMode = PickingMode.Ignore;
                UiKit.Tight(say); UiKit.Tight(does); // low boxes: they stand over the picture
                b.Add(say); if (a.price.Length > 0) b.Add(does);
                b.SetEnabled(a.can);
                // One answer always has the outline, whatever the player holds; the mouse takes it along.
                b.RegisterCallback<FocusInEvent>(_ => aim(n));
                b.RegisterCallback<PointerEnterEvent>(_ => { if (a.can) { UiKit.KeyboardNav = true; b.Focus(); } });
                row.Add(b);
                if (first == null && a.can) first = b;
            }
            var focus = first;
            row.schedule.Execute(() => { UiKit.KeyboardNav = true; focus?.Focus(); }).ExecuteLater(60);
        }

        static void Show(VisualElement host, Dictionary<int, StillView> open, StorySequence q, int i, float local, float alpha)
        {
            var s = q.Shots[i];
            if (!open.TryGetValue(i, out var view))
            {
                open[i] = view = new StillView(s.Scene, new Shot(s.Zoom0, s.U0, s.V0, s.Zoom1, s.U1, s.V1), false);
                host.Add(view); // later shots lie over earlier ones
            }
            view.Set(Motion.Reduced ? 0.5f : StoryTimeline.Travel(s, local));
            view.style.opacity = alpha;
        }

        /// <summary>The film's own sound: a bed under the shot (wind, rain) and the one-shots. Music and crowd are the game's.</summary>
        sealed class Sound
        {
            readonly GameObject _go;
            readonly AudioSource _bed, _one;
            string _bedName = "", _wanted = "";
            float _gain, _oneGain = 1f;
            bool _oneOut, _crowd;

            public Sound(Transform parent)
            {
                _go = new GameObject("StorySound");
                _go.transform.SetParent(parent, false);
                _bed = _go.AddComponent<AudioSource>(); _one = _go.AddComponent<AudioSource>();
                foreach (var a in new[] { _bed, _one }) { a.playOnAwake = false; a.spatialBlend = 0f; a.ignoreListenerPause = true; a.volume = 0f; }
                _bed.loop = true;
            }

            static AudioClip Clip(string name) => Resources.Load<AudioClip>("Ringside/Audio/" + name);

            public void Enter(StoryShot s, bool first)
            {
                if (s.Music != null)
                {
                    if (s.Music.Length == 0) Music.Stop(s.Cut == StoryCut.Cut ? 0.25f : 1.5f);
                    else Music.Play(s.Music, 1f, 1.2f);
                }
                else if (first) Music.Stop(1.2f);
                if (s.Bed != null)
                {
                    bool crowd = s.Bed == "crowd";
                    if (crowd && !_crowd) Music.PlayCrowdBed(0.6f, 0.8f); else if (!crowd && _crowd) Music.StopCrowdBed(s.Cut == StoryCut.Cut ? 0.15f : 1f);
                    _crowd = crowd;
                    _wanted = crowd || s.Bed.Length == 0 ? "" : "story_" + s.Bed;
                }
                _oneOut = s.Cut == StoryCut.Cut; // a hard cut takes the last sound with it (the phone stops)
            }

            public void Play(string name)
            {
                var clip = Clip(name);
                if (clip == null) return;
                _one.Stop(); _one.clip = clip; _oneGain = 1f; _oneOut = false; _one.volume = AudioLevels.Sfx; _one.Play();
            }

            public void Tick(float dt)
            {
                if (_oneOut) _oneGain = Mathf.MoveTowards(_oneGain, 0f, dt / 0.15f);
                _one.volume = _oneGain * AudioLevels.Sfx;
                bool same = _bedName == _wanted;
                _gain = Mathf.MoveTowards(_gain, same && _bedName.Length > 0 ? 1f : 0f, dt / 0.9f);
                if (!same && _gain <= 0f)
                {
                    _bed.Stop(); _bedName = _wanted;
                    _bed.clip = _bedName.Length > 0 ? Clip(_bedName) : null;
                    if (_bed.clip != null) _bed.Play();
                }
                _bed.volume = _gain * AudioLevels.Sfx;
            }

            public void End()
            {
                if (_crowd) Music.StopCrowdBed(0.8f);
                Music.Stop(1.2f); // the caller starts what comes next
                UnityEngine.Object.Destroy(_go);
            }
        }
    }
}
