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
        /// <summary>Build celebrations from this week's career log (most important first).</summary>
        public static List<Celebration> FromLog(CareerManager c, List<CareerLogEntry> log, WeekSnapshot before)
        {
            var list = new List<Celebration>();
            if (c == null || log == null) return list;
            var p = c.Player;
            string[] order = { "TIER_UP", "TITLE_WIN", "TOURNAMENT_WIN", "COMEBACK", "MILESTONE", "SIGN" };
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
                            break;
                        case "TITLE_WIN":
                            cel.Kicker = "AND NEW";
                            cel.Headline = "CHAMPION!";
                            cel.Sub = TitleName(main);
                            cel.Accent = UiKit.Red;
                            cel.Still = Cinematics.TitleWinRaise;
                            // Tilt up from the confetti on the canvas to the belt held high.
                            cel.StillShot = new Shot(1.30f, 0.50f, 0.62f, 1.12f, 0.50f, 0.40f);
                            break;
                        case "TOURNAMENT_WIN":
                            cel.Kicker = "TOURNAMENT";
                            cel.Headline = "WINNER!";
                            cel.Sub = c.Save.Tournament != null && !string.IsNullOrEmpty(c.Save.Tournament.Name) ? c.Save.Tournament.Name.ToUpperInvariant() : "";
                            cel.Accent = UiKit.Yellow;
                            cel.Still = Cinematics.TitleWinKneel;
                            cel.StillShot = new Shot(1.12f, 0.46f, 0.56f, 1.28f, 0.50f, 0.42f);
                            break;
                        case "COMEBACK":
                            cel.Kicker = "AGAINST THE ODDS";
                            cel.Headline = "THE COMEBACK";
                            cel.Sub = p.Name.ToUpperInvariant();
                            cel.Accent = UiKit.Orange;
                            cel.Still = Cinematics.TitleWinKneel;
                            cel.StillShot = new Shot(1.30f, 0.54f, 0.40f, 1.14f, 0.50f, 0.50f);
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
            head.style.unityTextOutlineWidth = 5;
            head.style.marginBottom = 0;
            headWrap.Add(head);
            col.Add(headWrap);

            Label sub = null;
            if (!string.IsNullOrEmpty(cel.Sub))
            {
                sub = UiKit.Title(cel.Sub, 34, UiKit.Yellow);
                sub.style.unityTextAlign = TextAnchor.MiddleCenter;
                sub.style.unityTextOutlineColor = UiKit.Ink;
                sub.style.unityTextOutlineWidth = 2;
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
            col.Add(cont);

            app.Router.SetDismiss(overlay, done);
            overlay.RegisterCallback<DetachFromPanelEvent>(_ => Ringside.Presentation.Music.Duck(1f));

            // Motion: everything is created in its final state; the tweens below only animate towards it.
            overlay.RegisterCallback<AttachToPanelEvent>(_ =>
            {
                Ringside.Presentation.Music.Duck(Balance.UiCelebrateMusicDuck);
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
                }, () => Motion.Shake(col, 260f, 6f), Motion.OutBack, Balance.UiCelebrateSweepMs * 0.6f);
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
            });
            return overlay;
        }
    }
}
