using System;
using System.Collections.Generic;
using Ringside.Career;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>
    /// THE SHOWDOWN cutscenes (words from Career/ShowdownScript.cs, pacing from Balance.Showdown*): the pre-match sequence
    /// (arena, the Rival's taunt, his manager, your corner, your reply, the face-off card) over pixel stills with Ken Burns
    /// moves, and the one-card ending (win / loss). Never blocks: click, Space or Enter jumps to the next beat (and completes
    /// the typing), Esc or the Skip button ends it at once. Reduce motion: no camera moves, particles or shakes.
    /// The song is started by the caller (Music.PlayShowdown) and keeps playing through the entrances.
    /// </summary>
    public static class ShowdownCutscene
    {
        static readonly Color PlayerColor = UiKit.Yellow, RivalColor = new Color(0.72f, 0.5f, 1f);

        sealed class BeatView
        {
            public ShowdownBeat Data;
            public VisualElement Layer, Card;
            public StillView View;
            public Label Text;
            public string Full = "";
            public float Start, Length;
        }

        // ------------------------------------------------------------------ pre-match

        public static VisualElement Intro(GameRoot app, ShowdownIntro data, Action done)
        {
            var root = UiKit.Fill(new VisualElement { name = "ShowdownIntro" });
            root.AddToClassList(PadNav.OwnPadClass);
            root.style.backgroundColor = Color.black;
            root.pickingMode = PickingMode.Position;
            root.style.overflow = Overflow.Hidden;
            var frame = UiKit.Fill(new VisualElement { pickingMode = PickingMode.Ignore });
            root.Add(frame);
            var cardLayer = UiKit.Fill(new VisualElement { pickingMode = PickingMode.Ignore });

            var beats = new List<BeatView>();
            float cursor = 0f, x = Balance.ShowdownCrossfadeSeconds;
            foreach (var b in data.Beats)
            {
                float len = b.Kind == ShowdownBeatKind.Arena ? Balance.ShowdownArenaBeatSeconds
                    : b.Kind == ShowdownBeatKind.FaceOff ? Balance.ShowdownFaceOffBeatSeconds : Balance.ShowdownDialogueBeatSeconds;
                var bv = MakeBeat(b, data, cursor, len);
                beats.Add(bv);
                frame.Add(bv.Layer);
                cardLayer.Add(bv.Card);
                cursor += len - x;
            }
            float total = cursor + x;
            frame.Add(cardLayer);
            frame.Add(Bar(true)); frame.Add(Bar(false));
            var flash = UiKit.Fill(new VisualElement { pickingMode = PickingMode.Ignore });
            flash.style.backgroundColor = Color.white;
            flash.style.opacity = 0f;
            root.Add(flash);

            var hint = UiKit.Text("CLICK / SPACE: NEXT     ESC: SKIP", 14, new Color(1f, 1f, 1f, 0.7f), true);
            hint.style.position = Position.Absolute; hint.style.left = 22; hint.style.bottom = 10; hint.pickingMode = PickingMode.Ignore;
            hint.style.letterSpacing = 3;
            root.Add(hint);

            bool finished = false;
            Action finish = () =>
            {
                if (finished) return;
                finished = true;
                app.Router.CloseModal(root);
                done?.Invoke();
            };
            var skip = UiKit.Button("Skip", finish, new Color(0f, 0f, 0f, 0.55f), UiKit.Paper, 15);
            skip.style.position = Position.Absolute; skip.style.right = 18; skip.style.bottom = 8; skip.style.marginRight = 0;
            UiKit.SetButtonBorder(skip, UiKit.Paper, 2);
            root.Add(skip);

            float clock = 0f, last = -1f, openedAt = -1f;
            bool vsShook = false;
            int lastBeat = -1;
            Interstitials.OnAttach(root, () =>
            {
                app.Router.SetDismiss(root, finish);
                Cinematics.Loop(root, t =>
                {
                    if (finished) return false;
                    if (openedAt < 0f) openedAt = t;
                    float dt = last < 0f ? 0f : Mathf.Min(0.1f, t - last);
                    last = t;
                    clock += dt;

                    if (t - openedAt > 0.35f)
                    {
                        var inp = ReadInput();
                        if (inp == Press.Skip) { finish(); return false; }
                        if (inp == Press.Next)
                        {
                            int cur = Current(beats, clock);
                            var bv = beats[cur];
                            if (bv.Text != null && Typed(bv, clock) < bv.Full.Length) clock = bv.Start + 0.3f + bv.Full.Length / Balance.ShowdownTypeCharsPerSecond; // finish the line first
                            else if (cur + 1 >= beats.Count) { finish(); return false; }
                            else clock = beats[cur + 1].Start + 0.02f;
                        }
                    }
                    if (clock >= total) { finish(); return false; }

                    bool reduced = Motion.Reduced;
                    int c = Current(beats, clock);
                    if (c != lastBeat)
                    {
                        // Sound on each cut; the rival's lines arrive with a low rumble.
                        if (lastBeat >= 0) UiSound.Play(beats[c].Data.Kind == ShowdownBeatKind.RivalTaunt ? UiSfx.Rumble : UiSfx.Whoosh, 0.5f);
                        lastBeat = c;
                    }
                    for (int i = 0; i < beats.Count; i++)
                    {
                        var bv = beats[i];
                        float lt = clock - bv.Start;
                        float fade = i == 0 ? 0.5f : x;
                        bv.Layer.style.opacity = Mathf.Clamp01(lt / fade);
                        bool show = lt > -0.05f && (i == beats.Count - 1 || clock < beats[i + 1].Start + x + 0.05f);
                        bv.Layer.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
                        if (!reduced && lt >= 0f && bv.View != null) bv.View.Set(Mathf.Clamp01(lt / bv.Length));
                        // Card: in just after the cut, out at the end (the last one stays until the match).
                        float ci = Mathf.Clamp01((lt - 0.2f) / 0.25f);
                        float co = i == beats.Count - 1 ? 1f : Mathf.Clamp01((bv.Length - lt) / 0.3f);
                        bv.Card.style.opacity = i == c || lt < bv.Length ? ci * co : 0f;
                        bv.Card.style.display = lt > 0f && lt < bv.Length + 0.05f ? DisplayStyle.Flex : DisplayStyle.None;
                        if (bv.Text != null && i == c) bv.Text.text = bv.Full.Substring(0, Typed(bv, clock));
                        if (!reduced && bv.Data.Kind != ShowdownBeatKind.FaceOff) Motion.SetTranslate(bv.Card, 0f, 14f * (1f - Motion.OutCubic(Mathf.Clamp01((lt - 0.2f) / 0.35f))));
                    }
                    var fo = beats[beats.Count - 1];
                    if (!vsShook && clock - fo.Start > 0.5f)
                    {
                        vsShook = true;
                        UiSound.Play(UiSfx.Fanfare, 0.7f);
                        if (!reduced)
                        {
                            Motion.Shake(frame, Balance.UiIntroShakeMs, Balance.UiIntroShakePx);
                            Cinematics.Loop(flash, ft => { flash.style.opacity = Mathf.Clamp01(0.6f * (1f - ft / 0.3f)); return ft < 0.3f; });
                        }
                    }
                    // The two sides of the face-off come in from opposite edges and meet at the VS.
                    if (!reduced)
                    {
                        float k = 1f - Motion.OutCubic(Mathf.Clamp01((clock - fo.Start - 0.1f) / 0.45f));
                        var l = fo.Card.Q("SideLeft");
                        var r = fo.Card.Q("SideRight");
                        if (l != null) Motion.SetTranslate(l, -700f * k, 0f);
                        if (r != null) Motion.SetTranslate(r, 700f * k, 0f);
                    }
                    return true;
                });
            });
            return root;
        }

        static int Typed(BeatView bv, float clock)
        {
            if (Motion.Reduced) return bv.Full.Length;
            int n = Mathf.FloorToInt((clock - bv.Start - 0.3f) * Balance.ShowdownTypeCharsPerSecond);
            return Mathf.Clamp(n, 0, bv.Full.Length);
        }

        static int Current(List<BeatView> beats, float clock)
        {
            int cur = 0;
            for (int i = 0; i < beats.Count; i++) if (clock >= beats[i].Start) cur = i;
            return cur;
        }

        static BeatView MakeBeat(ShowdownBeat b, ShowdownIntro intro, float start, float length)
        {
            string still; Shot shot; PixelParticles fx = null;
            float dim = 0.28f;
            switch (b.Kind)
            {
                case ShowdownBeatKind.Arena:
                    still = Cinematics.Tier3; shot = new Shot(1.0f, 0.5f, 0.5f, 1.3f, 0.5f, 0.55f);
                    fx = new PixelParticles(ParticleKind.Flashes, new Rect(0.04f, 0.2f, 0.92f, 0.4f)); break;
                case ShowdownBeatKind.RivalTaunt:
                    still = "rival_taunt"; shot = new Shot(1.15f, 0.5f, 0.55f, 1.55f, 0.28f, 0.52f);
                    fx = new PixelParticles(ParticleKind.Embers, new Rect(0, 0, 1, 1), new Vector2(0.07f, 0.62f), new Vector2(0.93f, 0.62f)); break;
                case ShowdownBeatKind.RivalManager:
                    still = Cinematics.Tier3; shot = new Shot(1.5f, 0.8f, 0.4f, 1.25f, 0.25f, 0.4f); dim = 0.4f; break;
                case ShowdownBeatKind.Corner:
                    still = Cinematics.TitleArena; shot = new Shot(1.2f, 0.25f, 0.62f, 1.4f, 0.4f, 0.55f); break;
                case ShowdownBeatKind.PlayerReply:
                    still = Cinematics.WalkToCurtain; shot = new Shot(1.15f, 0.5f, 0.5f, 1.45f, 0.5f, 0.38f); break;
                default:
                    still = Cinematics.TitleArena; shot = new Shot(1.45f, 0.5f, 0.5f, 1.15f, 0.5f, 0.45f); dim = 0.62f; break;
            }
            if (intro.Story)
            {
                // The people of the story, at the camera distances their scenes are drawn for.
                if (b.Kind == ShowdownBeatKind.RivalTaunt) { still = "story_grant_ready"; shot = new Shot(1.2f, 0.5f, 0.5f, 1.5f, 0.5f, 0.42f); fx = null; }
                else if (b.Kind == ShowdownBeatKind.RivalManager) { still = "story_crane_close"; shot = new Shot(1.45f, 0.5f, 0.45f, 1.85f, 0.5f, 0.4f); dim = 0.1f; }
                else if (b.Kind == ShowdownBeatKind.Corner) { still = "story_two_chairs"; shot = new Shot(1.35f, 0.5f, 0.6f, 1.1f, 0.5f, 0.55f); dim = 0.1f; }
            }
            var layer = UiKit.Fill(new VisualElement { pickingMode = PickingMode.Ignore });
            layer.style.opacity = 0f;
            var view = new StillView(still, shot);
            layer.Add(view);
            if (fx != null && !Motion.Reduced && !view.Staged) { fx.Map = view.ToLocal; if (b.Kind == ShowdownBeatKind.Arena) fx.Map = null; layer.Add(fx); }
            layer.Add(Cinematics.Dim(dim));

            var bv = new BeatView { Data = b, Layer = layer, View = view, Start = start, Length = length, Full = b.Line ?? "" };
            bv.Card = b.Kind == ShowdownBeatKind.FaceOff ? FaceOffCard(b, intro) : DialogueCard(b, bv);
            bv.Card.style.opacity = 0f;
            return bv;
        }

        static VisualElement DialogueCard(ShowdownBeat b, BeatView bv)
        {
            bool arena = b.Kind == ShowdownBeatKind.Arena;
            Color accent = b.Kind == ShowdownBeatKind.PlayerReply || b.Kind == ShowdownBeatKind.Corner ? PlayerColor : arena ? UiKit.Paper : RivalColor;
            var wrap = UiKit.Fill(new VisualElement { pickingMode = PickingMode.Ignore });
            wrap.style.justifyContent = arena ? Justify.Center : Justify.FlexEnd;
            wrap.style.alignItems = Align.Center;
            wrap.style.paddingBottom = Length.Percent(arena ? 0 : Balance.ShowdownLetterboxPct + 3f);
            wrap.style.paddingLeft = wrap.style.paddingRight = 40;

            if (arena)
            {
                var title = UiKit.Headline("THE SHOWDOWN", 120, UiKit.Yellow);
                title.style.unityTextOutlineWidth = 3; title.style.letterSpacing = 8;
                title.style.unityTextAlign = TextAnchor.MiddleCenter;
                wrap.Add(title);
            }
            var panel = new VisualElement { pickingMode = PickingMode.Ignore };
            panel.style.maxWidth = 1080; panel.style.width = Length.Percent(92);
            panel.style.backgroundColor = new Color(0.03f, 0.02f, 0.06f, 0.82f);
            panel.style.borderLeftWidth = 10; panel.style.borderLeftColor = accent;
            panel.style.paddingLeft = 24; panel.style.paddingRight = 24; panel.style.paddingTop = 14; panel.style.paddingBottom = 16;
            panel.style.marginTop = arena ? 18 : 0;
            if (!string.IsNullOrEmpty(b.Caption))
            {
                var cap = UiKit.Text(b.Caption, 15, accent, true); cap.style.letterSpacing = 4; panel.Add(cap);
            }
            if (!string.IsNullOrEmpty(b.Speaker) && b.Kind != ShowdownBeatKind.Corner)
            {
                var sp = UiKit.Title(b.Speaker.ToUpperInvariant(), 40, accent);
                sp.style.unityTextOutlineColor = UiKit.Ink; sp.style.unityTextOutlineWidth = 1.5f; panel.Add(sp);
            }
            bool quote = !arena;
            var line = UiKit.Text("", 30, UiKit.Paper, false);
            line.style.minHeight = 36 * 2;
            panel.Add(line);
            bv.Text = line;
            if (quote) bv.Full = "\u201C" + bv.Full + "\u201D";
            wrap.Add(panel);
            return wrap;
        }

        static VisualElement FaceOffCard(ShowdownBeat b, ShowdownIntro d)
        {
            var wrap = UiKit.Fill(new VisualElement { pickingMode = PickingMode.Ignore });
            wrap.style.justifyContent = Justify.Center; wrap.style.alignItems = Align.Center;

            var stakes = UiKit.Headline(b.Caption ?? "", 40, UiKit.Paper);
            stakes.style.unityTextAlign = TextAnchor.MiddleCenter; stakes.style.letterSpacing = 6;
            wrap.Add(stakes);

            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.style.flexDirection = FlexDirection.Row; row.style.alignItems = Align.Center; row.style.justifyContent = Justify.Center;
            row.style.marginTop = 16; row.style.marginBottom = 16;
            row.Add(Side(d.PlayerName, d.PlayerRecord, PlayerColor, true));
            var vs = UiKit.Headline("VS", 130, UiKit.Red);
            vs.style.unityTextOutlineWidth = 3; vs.style.marginLeft = 30; vs.style.marginRight = 30;
            row.Add(vs);
            row.Add(Side(d.RivalName, d.RivalRecord, RivalColor, false));
            wrap.Add(row);

            var h2h = UiKit.Headline(b.Line ?? "", 34, UiKit.Yellow);
            h2h.style.unityTextAlign = TextAnchor.MiddleCenter; h2h.style.letterSpacing = 5;
            wrap.Add(h2h);
            var go = UiKit.Text("THE BELL IS NEXT", 16, new Color(1f, 1f, 1f, 0.75f), true);
            go.style.letterSpacing = 6; go.style.marginTop = 10;
            wrap.Add(go);
            return wrap;
        }

        static VisualElement Side(string name, string record, Color c, bool left)
        {
            var col = new VisualElement { name = left ? "SideLeft" : "SideRight", pickingMode = PickingMode.Ignore };
            col.style.width = 440; col.style.alignItems = left ? Align.FlexEnd : Align.FlexStart;
            col.style.backgroundColor = new Color(0.03f, 0.02f, 0.06f, 0.7f);
            col.style.paddingLeft = col.style.paddingRight = 20; col.style.paddingTop = col.style.paddingBottom = 16;
            if (left) col.style.borderRightWidth = 10; else col.style.borderLeftWidth = 10;
            if (left) col.style.borderRightColor = c; else col.style.borderLeftColor = c;
            var n = UiKit.Headline((name ?? "").ToUpperInvariant(), 40, c);
            n.style.unityTextAlign = left ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            col.Add(n);
            var r = UiKit.Text("RECORD  " + record, 24, UiKit.Paper, true);
            r.style.letterSpacing = 3;
            col.Add(r);
            return col;
        }

        static VisualElement Bar(bool top)
        {
            var bar = new VisualElement { pickingMode = PickingMode.Ignore };
            bar.style.position = Position.Absolute; bar.style.left = 0; bar.style.right = 0;
            if (top) bar.style.top = 0; else bar.style.bottom = 0;
            bar.style.height = Length.Percent(Balance.ShowdownLetterboxPct * 0.6f);
            bar.style.backgroundColor = Color.black;
            return bar;
        }

        // ------------------------------------------------------------------ post-match

        /// <summary>One card after the match: win (triumphant still, confetti) or loss (the Rival stands tall).</summary>
        public static VisualElement Ending(GameRoot app, ShowdownEnding e, Action done)
        {
            var root = UiKit.Fill(new VisualElement { name = "ShowdownEnding" });
            root.AddToClassList(PadNav.OwnPadClass);
            root.style.backgroundColor = Color.black;
            root.pickingMode = PickingMode.Position;
            root.style.overflow = Overflow.Hidden;
            var view = new StillView(e.Won ? Cinematics.TitleWinRaise : Cinematics.TheFall,
                e.Won ? new Shot(1.0f, 0.5f, 0.55f, 1.25f, 0.5f, 0.5f) : new Shot(1.0f, 0.5f, 0.6f, 1.3f, 0.45f, 0.62f));
            root.Add(view);
            // A win opens on their knees, then dissolves to the belt held high.
            StillView kneel = null;
            if (e.Won && !Motion.Reduced)
            {
                kneel = new StillView(Cinematics.TitleWinKneel, new Shot(1.05f, 0.5f, 0.52f, 1.22f, 0.5f, 0.45f));
                if (kneel.HasImage) root.Add(kneel); else kneel = null;
            }
            root.Add(Cinematics.Dim(e.Won ? 0.25f : 0.5f));
            var col = UiKit.Fill(new VisualElement { pickingMode = PickingMode.Ignore });
            col.style.justifyContent = Justify.FlexEnd; col.style.alignItems = Align.Center;
            col.style.paddingBottom = 70;
            var head = UiKit.Headline(e.Headline, 104, e.Won ? UiKit.Yellow : RivalColor);
            head.style.unityTextOutlineWidth = 3; head.style.letterSpacing = 6; head.style.unityTextAlign = TextAnchor.MiddleCenter;
            col.Add(head);
            var panel = new VisualElement { pickingMode = PickingMode.Ignore };
            panel.style.maxWidth = 1000; panel.style.width = Length.Percent(90);
            panel.style.backgroundColor = new Color(0.03f, 0.02f, 0.06f, 0.82f);
            panel.style.borderLeftWidth = 10; panel.style.borderLeftColor = e.Won ? UiKit.Yellow : RivalColor;
            panel.style.paddingLeft = 24; panel.style.paddingRight = 24; panel.style.paddingTop = 14; panel.style.paddingBottom = 16;
            panel.Add(UiKit.Text("\u201C" + e.Line + "\u201D", 28, UiKit.Paper));
            var foot = UiKit.Text(e.Footer, 20, new Color(1f, 1f, 1f, 0.75f)); foot.style.marginTop = 10;
            panel.Add(foot);
            col.Add(panel);
            root.Add(col);

            bool finished = false;
            Action finish = () => { if (finished) return; finished = true; app.Router.CloseModal(root); done?.Invoke(); };
            var cont = UiKit.Button("Continue", finish, UiKit.Yellow, null, 22);
            cont.style.position = Position.Absolute; cont.style.right = 28; cont.style.bottom = 18; cont.style.marginRight = 0;
            root.Add(cont);

            Interstitials.OnAttach(root, () =>
            {
                app.Router.SetDismiss(root, finish);
                if (e.Won) { UiSound.Play(UiSfx.Fanfare, 0.8f); if (!Motion.Reduced) Motion.Confetti(root, Balance.UiConfettiPieces, Balance.UiConfettiSeconds); }
                else UiSound.Play(UiSfx.Rumble, 0.6f);
                float opened = -1f;
                Cinematics.Loop(root, t =>
                {
                    if (finished) return false;
                    if (opened < 0f) opened = t;
                    if (!Motion.Reduced) view.Set(Mathf.Clamp01(t / Balance.ShowdownEndingSeconds));
                    if (kneel != null)
                    {
                        kneel.Set(Mathf.Clamp01(t / 2.8f));
                        kneel.style.opacity = 1f - Mathf.Clamp01((t - 2.2f) / 0.6f);
                    }
                    if (!Motion.Reduced) Motion.SetScale(head, Mathf.LerpUnclamped(e.Won ? 2.2f : 0.6f, 1f, Motion.OutBack(Mathf.Clamp01(t / 0.45f))));
                    head.style.opacity = Mathf.Clamp01(t * 3f);
                    panel.style.opacity = Mathf.Clamp01((t - 0.5f) * 2f);
                    if (t - opened > 0.8f)
                    {
                        var p = ReadInput();
                        if (p != Press.None) { finish(); return false; }
                    }
                    return true;
                });
            });
            return root;
        }

        // ------------------------------------------------------------------ input (New Input System only)

        internal enum Press { None, Next, Skip }

        internal static Press ReadInput()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null)
            {
                if (kb.escapeKey.wasPressedThisFrame) return Press.Skip;
                if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) return Press.Next;
            }
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) return Press.Next;
            var pad = UnityEngine.InputSystem.Gamepad.current;
            if (pad != null)
            {
                if (pad.buttonEast.wasPressedThisFrame || pad.startButton.wasPressedThisFrame) return Press.Skip;
                if (pad.buttonSouth.wasPressedThisFrame) return Press.Next;
            }
            return Press.None;
        }
    }
}
