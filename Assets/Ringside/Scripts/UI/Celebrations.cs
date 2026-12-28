using System;
using System.Collections.Generic;
using Ringside.Career;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>One celebratory moment (promotion, title, tournament, contract, milestone, comeback).</summary>
    public sealed class Celebration
    {
        public string Kicker = "";
        public string Headline = "";
        public string Sub = "";
        public string Detail = "";
        public string Flavor = "";
        public Color Accent = UiKit.Yellow;
        /// <summary>Cinematic still shown full-screen behind the card (null: plain dark backdrop).</summary>
        public string Still;
        /// <summary>Its slow camera move.</summary>
        public Shot StillShot = new Shot(1.12f, 0.44f, 0.46f, 1.24f, 0.56f, 0.52f);
        /// <summary>Full-screen shots played before the card (the moment first, the numbers second). Empty: straight to the card.</summary>
        public readonly List<(string still, Shot move, float seconds, string caption)> ColdOpen =
            new List<(string, Shot, float, string)>();
        public readonly List<(string label, int from, int to, int max, Func<int, string> format, Color color)> Counters =
            new List<(string, int, int, int, Func<int, string>, Color)>();
    }

    /// <summary>
    /// The full-screen celebration card: a star burst spinning behind, a color banner sweeping across, the
    /// headline slamming in (display face), the sub-line (new tier / title / promotion), bars filling with
    /// counting numbers, confetti and a fanfare. Continue (or Esc) moves on. Everything ends fully visible;
    /// with Reduce motion it simply appears.
    /// </summary>
    public static class Celebrations
    {
        static int _latest; // the newest card owns the music: an older one closing must not undo its duck

        /// <summary>Build celebrations from this week's career log (most important first).</summary>
        public static List<Celebration> FromLog(CareerManager c, List<CareerLogEntry> log, WeekSnapshot before)
        {
            var list = new List<Celebration>();
            if (c == null || log == null) return list;
            var p = c.Player;
            string[] order = { "TIER_UP", "GRADUATION", "PERSONA", "TITLE_WIN", "TOURNAMENT_WIN", "COMEBACK", "MILESTONE", "SIGN" };
            foreach (var type in order)
            {
                foreach (var e in log)
                {
                    if (e.Type != type) continue;
                    var cel = new Celebration();
                    SplitFlavor(e.Detail, out var main, out var flavor);
                    cel.Detail = main;
                    cel.Flavor = flavor;
                    switch (type)
                    {
                        case "TIER_UP":
                            cel.Kicker = "PROMOTION";
                            cel.Headline = "MOVING UP!";
                            cel.Sub = UiFormat.TierLabel(p.Tier).ToUpperInvariant();
                            cel.Accent = UiFormat.TierColor(p.Tier);
                            cel.Detail = CleanTierUp(main);
                            cel.Still = Cinematics.TierStill(p.Tier);
                            // Rise up over the new venue: from the crowd to the ring.
                            cel.StillShot = new Shot(1.24f, 0.42f, 0.60f, 1.10f, 0.55f, 0.46f);
                            if (p.Tier > 0)
                            {
                                // The room they are leaving, then the room they have earned.
                                cel.ColdOpen.Add((Cinematics.TierStill(p.Tier - 1), new Shot(1.22f, 0.50f, 0.50f, 1.06f, 0.50f, 0.50f),
                                    Balance.UiColdOpenShotSeconds, "LAST STOP: " + UiFormat.TierName(p.Tier - 1).ToUpperInvariant()));
                                cel.ColdOpen.Add((cel.Still, new Shot(1.05f, 0.50f, 0.52f, 1.24f, 0.50f, 0.48f),
                                    Balance.UiColdOpenShotSeconds + 0.4f, "NEXT: " + UiFormat.TierName(p.Tier).ToUpperInvariant()));
                            }
                            break;
                        case "GRADUATION":
                            cel.Kicker = "THE DOJO";
                            cel.Headline = "GRADUATED!";
                            cel.Sub = p.Name.ToUpperInvariant();
                            cel.Accent = UiKit.Yellow;
                            cel.Still = "graduation";
                            cel.StillShot = new Shot(1.20f, 0.46f, 0.56f, 1.08f, 0.52f, 0.46f);
                            cel.ColdOpen.Add((cel.Still, new Shot(1.06f, 0.50f, 0.50f, 1.22f, 0.50f, 0.50f), 5f, "THE LAST DAY AT THE DOJO"));
                            break;
                        case "PERSONA":
                            cel.Kicker = "BACK FROM ABROAD";
                            cel.Headline = "THE RETURN";
                            cel.Sub = string.IsNullOrEmpty(p.Nickname) ? p.Name.ToUpperInvariant() : p.Nickname.ToUpperInvariant();
                            cel.Accent = UiKit.Purple;
                            cel.Still = "return_home";
                            cel.StillShot = new Shot(1.10f, 0.50f, 0.46f, 1.28f, 0.50f, 0.52f);
                            cel.ColdOpen.Add((cel.Still, new Shot(1.06f, 0.50f, 0.50f, 1.22f, 0.50f, 0.50f), 5f, "HOME AGAIN"));
                            break;
                        case "TITLE_WIN":
                            cel.Kicker = "AND NEW";
                            cel.Headline = "CHAMPION!";
                            cel.Sub = TitleName(main);
                            cel.Accent = UiKit.Red;
                            cel.Still = Cinematics.TitleWinRaise;
                            // Tilt up from the confetti on the canvas to the belt held high.
                            cel.StillShot = new Shot(1.30f, 0.50f, 0.62f, 1.12f, 0.50f, 0.40f);
                            // Let it sink in on their knees, then the belt goes up.
                            cel.ColdOpen.Add((Cinematics.TitleWinKneel, new Shot(1.06f, 0.50f, 0.52f, 1.26f, 0.50f, 0.44f),
                                Balance.UiColdOpenShotSeconds + 0.4f, "THE BELL. IT'S OVER."));
                            cel.ColdOpen.Add((Cinematics.TitleWinRaise, new Shot(1.34f, 0.50f, 0.64f, 1.10f, 0.50f, 0.42f),
                                Balance.UiColdOpenShotSeconds, ""));
                            break;
                        case "TOURNAMENT_WIN":
                            cel.Kicker = "TOURNAMENT";
                            cel.Headline = "WINNER!";
                            cel.Sub = c.Save.Tournament != null && !string.IsNullOrEmpty(c.Save.Tournament.Name) ? c.Save.Tournament.Name.ToUpperInvariant() : "";
                            cel.Accent = UiKit.Yellow;
                            cel.Still = "tournament";
                            cel.StillShot = new Shot(1.12f, 0.46f, 0.56f, 1.28f, 0.50f, 0.42f);
                            cel.ColdOpen.Add((cel.Still, new Shot(1.06f, 0.50f, 0.50f, 1.24f, 0.50f, 0.50f), 4.5f, "LAST ONE STANDING"));
                            break;
                        case "COMEBACK":
                            cel.Kicker = "AGAINST THE ODDS";
                            cel.Headline = "THE COMEBACK";
                            cel.Sub = p.Name.ToUpperInvariant();
                            cel.Accent = UiKit.Orange;
                            cel.Still = "comeback";
                            cel.StillShot = new Shot(1.30f, 0.54f, 0.40f, 1.14f, 0.50f, 0.50f);
                            cel.ColdOpen.Add((cel.Still, new Shot(1.06f, 0.50f, 0.50f, 1.22f, 0.50f, 0.50f), 5f, "THEY SAID IT WAS OVER"));
                            break;
                        case "MILESTONE":
                            cel.Kicker = "MILESTONE";
                            int colon = main.IndexOf(':');
                            cel.Headline = (colon > 0 ? main.Substring(0, colon) : main).ToUpperInvariant();
                            cel.Detail = colon > 0 ? main.Substring(colon + 1).Trim() : "";
                            cel.Sub = UiFormat.Week(c.Week).ToUpperInvariant();
                            cel.Accent = UiKit.Purple;
                            break;
                        case "SIGN":
                            cel.Kicker = "CONTRACT";
                            cel.Headline = "SIGNED!";
                            cel.Sub = ContractLine(c);
                            cel.Accent = UiKit.Green;
                            cel.Still = "signed";
                            cel.StillShot = new Shot(1.10f, 0.50f, 0.50f, 1.24f, 0.50f, 0.50f);
                            cel.ColdOpen.Add((cel.Still, new Shot(1.06f, 0.50f, 0.50f, 1.20f, 0.50f, 0.50f), 4f, "ON THE DOTTED LINE"));
                            break;
                    }
                    AddCounters(cel, c, before);
                    list.Add(cel);
                }
            }
            return list;
        }

        static void AddCounters(Celebration cel, CareerManager c, WeekSnapshot b)
        {
            var p = c.Player;
            if (b == null) return;
            int popOld = b.Tier == p.Tier ? b.Pop : 0;
            cel.Counters.Add(("Popularity", popOld, p.CurrentPopularity(), 100, v => v + " / 100", UiKit.Orange));
            cel.Counters.Add(("Legacy", b.Legacy, p.Legacy, Math.Max(100, Mathf.CeilToInt(p.Legacy / 100f) * 100), v => v.ToString("N0"), UiKit.Purple));
            int maxMoney = Math.Max(1000, Mathf.CeilToInt(Math.Max(p.Money, b.Money) / 1000f) * 1000);
            cel.Counters.Add(("Money", b.Money, p.Money, maxMoney, v => UiFormat.Money(v), UiKit.Green));
        }

        static void SplitFlavor(string detail, out string main, out string flavor)
        {
            detail = detail ?? "";
            int bar = detail.IndexOf(" | ", StringComparison.Ordinal);
            if (bar >= 0) { main = detail.Substring(0, bar).Trim(); flavor = detail.Substring(bar + 3).Trim(); }
            else { main = detail.Trim(); flavor = ""; }
        }

        static string CleanTierUp(string s)
        {
            s = s.Replace("[first climb]", "· first climb").Replace("[re-climb, Been There]", "· the road back").Replace(" -> ", " → ");
            return s;
        }

        static string TitleName(string main)
        {
            // "Won the X vs Y (...)": pull X.
            const string won = "Won the ";
            if (main.StartsWith(won, StringComparison.Ordinal))
            {
                int vs = main.IndexOf(" vs ", StringComparison.Ordinal);
                if (vs > won.Length) return main.Substring(won.Length, vs - won.Length).ToUpperInvariant();
            }
            return "";
        }

        static string ContractLine(CareerManager c)
        {
            var k = c.Save.Contract;
            if (k == null || !k.Active) return "";
            var pd = PresetWrestlers.Promotion(k.PromotionId);
            return ((pd != null ? pd.Name : k.PromotionId) + " · " + UiFormat.Money(k.PayPerWeek) + "/WK").ToUpperInvariant();
        }

        // ------------------------------------------------------------------ the card

        public static VisualElement Build(GameRoot app, Celebration cel, Action next)
        {
            var overlay = UiKit.Fill(new VisualElement { name = "Celebration" });
            overlay.style.backgroundColor = new Color(0.03f, 0.02f, 0.06f, 0.88f);
            overlay.style.justifyContent = Justify.Center;
            overlay.style.alignItems = Align.Center;
            overlay.style.overflow = Overflow.Hidden;
            overlay.pickingMode = PickingMode.Position;

            // The moment's still (new venue, belt raised...) panning slowly under a dark wash.
            var backdrop = Cinematics.Backdrop(cel.Still, cel.StillShot, Balance.UiCelebrateStillPanSeconds, Balance.UiCelebrateStillDim);
            if (backdrop != null)
            {
                overlay.style.backgroundColor = Color.black;
                overlay.Add(backdrop);
            }

            // Star burst: rays around the center, slowly spinning.
            var rays = new VisualElement { pickingMode = PickingMode.Ignore };
            rays.style.position = Position.Absolute;
            rays.style.width = 10; rays.style.height = 10;
            rays.style.left = Length.Percent(50); rays.style.top = Length.Percent(42);
            for (int i = 0; i < Balance.UiCelebrateStarRays; i++)
            {
                var r = new VisualElement { pickingMode = PickingMode.Ignore };
                r.style.position = Position.Absolute;
                r.style.width = 70; r.style.height = 1400;
                r.style.left = -35; r.style.top = -700;
                r.style.backgroundColor = new Color(cel.Accent.r, cel.Accent.g, cel.Accent.b, i % 2 == 0 ? 0.16f : 0.08f);
                r.style.rotate = new Rotate(i * 360f / Balance.UiCelebrateStarRays);
                rays.Add(r);
            }
            overlay.Add(rays);

            // Banner sweep behind the headline.
            var band = new VisualElement { pickingMode = PickingMode.Ignore };
            band.style.position = Position.Absolute;
            band.style.left = -2000; band.style.right = -2000;
            band.style.top = 6; band.style.bottom = 0;
            band.style.backgroundColor = cel.Accent;
            band.style.borderTopWidth = 6; band.style.borderBottomWidth = 10;
            band.style.borderTopColor = UiKit.Ink; band.style.borderBottomColor = UiKit.Ink;
            band.style.rotate = new Rotate(-2);

            var col = UiKit.Column();
            col.style.alignItems = Align.Center;
            col.style.maxWidth = 960; col.style.width = Length.Percent(88);
            overlay.Add(col);

            var kicker = UiKit.Text(cel.Kicker, 22, UiKit.Paper, true);
            kicker.style.letterSpacing = 6;
            kicker.style.unityTextAlign = TextAnchor.MiddleCenter;
            kicker.style.backgroundColor = UiKit.Ink;
            UiKit.Radius(kicker, 8);
            kicker.style.paddingLeft = 14; kicker.style.paddingRight = 14; kicker.style.paddingTop = 3; kicker.style.paddingBottom = 3;
            col.Add(kicker);

            // The banner sits behind the headline (same wrapper) so it lines up at any screen height.
            var headWrap = new VisualElement();
            headWrap.style.alignSelf = Align.Stretch;
            headWrap.style.alignItems = Align.Center;
            headWrap.style.marginTop = 10;
            headWrap.Add(band);
            var head = UiKit.Headline(cel.Headline, 104, UiKit.Paper);
            head.style.unityTextAlign = TextAnchor.MiddleCenter;
            head.style.unityTextOutlineWidth = 2.5f;
            head.style.marginBottom = 0;
            headWrap.Add(head);
            col.Add(headWrap);

            Label sub = null;
            if (!string.IsNullOrEmpty(cel.Sub))
            {
                sub = UiKit.Title(cel.Sub, 34, UiKit.Yellow);
                sub.style.unityTextAlign = TextAnchor.MiddleCenter;
                sub.style.unityTextOutlineColor = UiKit.Ink;
                sub.style.unityTextOutlineWidth = 1.5f;
                sub.style.marginTop = 18;
                col.Add(sub);
            }

            var card = UiKit.Card(UiKit.Paper, 18);
            card.style.marginTop = 10;
            card.style.width = Length.Percent(100);
            card.style.maxWidth = 720;
            if (!string.IsNullOrEmpty(cel.Detail)) { var d = UiKit.Text(cel.Detail, 19, null, true); d.style.unityTextAlign = TextAnchor.MiddleCenter; card.Add(d); }
            if (!string.IsNullOrEmpty(cel.Flavor)) { var f = UiKit.Text(cel.Flavor, 16, UiKit.Muted); f.style.unityTextAlign = TextAnchor.MiddleCenter; f.style.marginTop = 4; card.Add(f); }
            var counters = new List<(VisualElement fill, Label value, float from, float to, int a, int b, Func<int, string> fmt)>();
            if (cel.Counters.Count > 0)
            {
                card.Add(UiKit.Spacer(8));
                foreach (var (label, from, to, max, fmt, color) in cel.Counters)
                {
                    float m = Mathf.Max(1, max);
                    var bar = UiKit.Bar(label, from / m, color, 380, fmt(from));
                    bar.style.justifyContent = Justify.Center;
                    card.Add(bar);
                    counters.Add((bar.Q("fill"), bar.Q<Label>("value"), from / m, to / m, from, to, fmt));
                }
            }
            col.Add(card);

            Action done = () => { app.Router.CloseModal(overlay); next?.Invoke(); };
            var cont = UiKit.Button("Continue", done, UiKit.Yellow, null, 26);
            cont.style.minWidth = 240;
            cont.style.marginRight = 0;
            cont.SetEnabled(false); // so Enter can't press it while it is still hidden behind the cold open
            col.Add(cont);

            // While the cold open runs, Esc (like a click) jumps to the card instead of closing it.
            Action skipCold = null;
            app.Router.SetDismiss(overlay, () => { if (skipCold != null) skipCold(); else done(); });
            int mine = ++_latest;
            bool tierUp = cel.Kicker == "PROMOTION";
            overlay.RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                if (mine != _latest) return;
                Ringside.Presentation.Music.Duck(1f);
                if (tierUp) // the fanfare is over: back to the rooms' music, in the new tier's song
                {
                    if (app.Career != null) Ringside.Presentation.Music.HubTier = app.Career.Player.Tier;
                    Ringside.Presentation.Music.PlayHub();
                }
                Ringside.Presentation.Music.StopCrowdBed();
            });

            // Motion: everything is created in its final state; the tweens below only animate towards it.
            Action reveal = () =>
            {
                cont.schedule.Execute(() => { cont.SetEnabled(true); if (UiKit.KeyboardNav) cont.Focus(); }).ExecuteLater(100);
                if (tierUp) Ringside.Presentation.Music.PlayTierUp(); // promotion: the score's own fanfare, full volume
                else Ringside.Presentation.Music.Duck(Balance.UiCelebrateMusicDuck);
                UiSound.Play(UiSfx.Fanfare);
                Motion.Run(rays, 900f, t => { Motion.SetScale(rays, Mathf.Lerp(0.2f, 1f, t)); rays.style.opacity = t; }, null, Motion.OutCubic);
                if (!Motion.Reduced)
                {
                    float angle = 0;
                    rays.schedule.Execute(() => { angle += 0.25f; rays.style.rotate = new Rotate(angle); }).Every(16);
                }
                Motion.Run(band, Balance.UiCelebrateSweepMs, t => Motion.SetTranslate(band, -2400f * (1f - t), 0), null, Motion.OutCubic);
                Motion.FadeSlideIn(kicker, 0, -20, 300f, 120f);
                Motion.Run(head, Balance.UiCelebrateSlamMs, t =>
                {
                    Motion.SetScale(head, Mathf.LerpUnclamped(2.4f, 1f, t));
                    head.style.opacity = Mathf.Clamp01(t * 2.5f);
                }, () => Motion.Shake(col, 260f, 3f), Motion.OutBack, Balance.UiCelebrateSweepMs * 0.6f);
                if (sub != null) Motion.FadeSlideIn(sub, 0, 24, 320f, Balance.UiCelebrateSweepMs + 200f);
                Motion.FadeSlideIn(card, 0, 30, 360f, Balance.UiCelebrateSweepMs + 320f);
                float countDelay = Balance.UiCelebrateSweepMs + 600f;
                for (int i = 0; i < counters.Count; i++)
                {
                    var c = counters[i];
                    if (c.fill != null) Motion.FillBar(c.fill, c.from, c.to, Balance.UiCelebrateCountMs, countDelay + i * 160f);
                    if (c.value != null) Motion.Count(c.value, c.a, c.b, Balance.UiCelebrateCountMs, c.fmt, countDelay + i * 160f);
                }
                Motion.FadeSlideIn(cont, 0, 20, 300f, Balance.UiCelebrateSweepMs + 300f);
                Motion.Confetti(overlay, Balance.UiConfettiPieces, Balance.UiConfettiSeconds);
            };
            Interstitials.OnAttach(overlay, () =>
            {
                if (cel.ColdOpen.Count == 0 || Motion.Reduced || !CareerScenes.ShouldPlay(app, cel.Still)) { reveal(); return; }
                skipCold = PlayShots(overlay, cel.ColdOpen, () => { skipCold = null; reveal(); });
            });
            return overlay;
        }

        /// <summary>
        /// Cutscene shots, full screen with letterbox and a caption, crossfading under a murmuring crowd; then a white
        /// flash into the card. Click, Space or Enter goes straight there. Returns the skip action; `then` runs once.
        /// </summary>
        public static Action PlayShots(VisualElement overlay, List<(string still, Shot move, float seconds, string caption)> shots, Action then)
        {
            var stage = UiKit.Fill(new VisualElement { name = "ColdOpen", pickingMode = PickingMode.Position });
            stage.style.backgroundColor = Color.black;
            stage.style.overflow = Overflow.Hidden;
            var layers = new List<(VisualElement layer, StillView view, float start, float length)>();
            float cursor = 0f, x = Balance.UiColdOpenCrossfadeSeconds;
            foreach (var shot in shots)
            {
                var view = new StillView(shot.still, shot.move);
                if (!view.HasImage) continue;
                var layer = UiKit.Fill(new VisualElement { pickingMode = PickingMode.Ignore });
                layer.style.opacity = 0f;
                layer.Add(view);
                if (!string.IsNullOrEmpty(shot.caption))
                {
                    var cap = UiKit.Headline(shot.caption, 40, UiKit.Paper);
                    cap.style.position = Position.Absolute;
                    cap.style.left = 0; cap.style.right = 0; cap.style.bottom = Length.Percent(12);
                    cap.style.unityTextAlign = TextAnchor.MiddleCenter;
                    cap.style.unityTextOutlineColor = UiKit.Ink;
                    cap.style.unityTextOutlineWidth = 2;
                    cap.style.letterSpacing = 6;
                    layer.Add(cap);
                }
                stage.Add(layer);
                layers.Add((layer, view, cursor, shot.seconds));
                cursor += shot.seconds - x;
            }
            float total = cursor + x;
            foreach (bool top in new[] { true, false })
            {
                var bar = new VisualElement { pickingMode = PickingMode.Ignore };
                bar.style.position = Position.Absolute; bar.style.left = 0; bar.style.right = 0;
                if (top) bar.style.top = 0; else bar.style.bottom = 0;
                bar.style.height = Length.Percent(Balance.UiIntroLetterboxPct);
                bar.style.backgroundColor = Color.black;
                stage.Add(bar);
            }
            stage.AddToClassList(PadNav.OwnPadClass);
            overlay.Add(stage);

            bool finished = false;
            Action finish = () =>
            {
                if (finished) return;
                finished = true;
                stage.RemoveFromHierarchy();
                Ringside.Presentation.Music.StopCrowdBed(0.6f);
                var flash = UiKit.Fill(new VisualElement { pickingMode = PickingMode.Ignore });
                flash.style.backgroundColor = Color.white;
                overlay.Add(flash);
                Cinematics.Loop(flash, ft =>
                {
                    flash.style.opacity = Mathf.Clamp01(0.7f * (1f - ft / 0.3f));
                    if (ft < 0.3f) return true;
                    flash.RemoveFromHierarchy();
                    return false;
                });
                then?.Invoke();
            };
            if (layers.Count == 0) { finish(); return null; }

            Ringside.Presentation.Music.Duck(Balance.UiFallMusicDuck);
            Ringside.Presentation.Music.PlayCrowdBed(0.7f, 0.4f);
            float opened = -1f;
            int lastShot = 0;
            stage.RegisterCallback<PointerUpEvent>(_ => { if (opened >= 0f) finish(); });
            Cinematics.Loop(stage, t =>
            {
                if (finished) return false;
                if (opened < 0f) opened = t;
                var kb = UnityEngine.InputSystem.Keyboard.current;
                var pad = UnityEngine.InputSystem.Gamepad.current;
                if (t - opened > 0.35f && ((kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) ||
                    (pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame || pad.startButton.wasPressedThisFrame)))) { finish(); return false; }
                for (int i = 0; i < layers.Count; i++)
                {
                    var l = layers[i];
                    float lt = t - opened - l.start;
                    l.layer.style.opacity = Mathf.Clamp01(lt / x);
                    if (lt >= 0f) l.view.Set(Mathf.Clamp01(lt / l.length));
                    if (lt >= 0f && i > lastShot) { lastShot = i; l.view.Restart(); UiSound.Play(UiSfx.Whoosh, 0.5f); }
                }
                if (t - opened >= total) { finish(); return false; }
                return true;
            });
            return finish;
        }
    }
}
