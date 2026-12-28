using System;
using System.Collections.Generic;
using Ringside.Career;
using Ringside.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>One-card moments between weeks: headless match result, WHAT DID I MISS, tier intro.</summary>
    public static class Interstitials
    {
        // ------------------------------------------------------------------ match result (simple mode / quick week)

        public static VisualElement MatchResult(GameRoot app, MatchRecord rec, Action next)
        {
            var modal = UiKit.Modal(out var card, 720);
            card.style.alignItems = Align.Center;
            var head = ResultSummary(card, rec);
            var row = UiKit.Row(); row.style.marginTop = 14; row.style.justifyContent = Justify.Center;
            row.Add(UiKit.Button("Watch highlights", () =>
            {
                app.Router.CloseModal(modal);
                app.WatchHighlights(rec, () => app.Router.PushModal(MatchResult(app, rec, next)));
            }, UiKit.Blue, UiKit.Paper));
            Action cont = () => { app.Router.CloseModal(modal); next?.Invoke(); };
            row.Add(UiKit.Button("Continue", cont, UiKit.Yellow));
            card.Add(row);
            OnAttach(modal, () =>
            {
                app.Router.SetDismiss(modal, cont);
                Celebrate(modal, head, rec);
            });
            return modal;
        }

        /// <summary>WIN or LOSS, who, where, the stars and the finish. Returns the headline, for <see cref="Celebrate"/>.</summary>
        static Label ResultSummary(VisualElement card, MatchRecord rec)
        {
            var box = UiKit.Column();
            box.style.flexShrink = 0;
            box.style.alignItems = Align.Center; box.style.alignSelf = Align.Stretch;
            var head = UiKit.Headline(rec.Won ? "WIN!" : "LOSS", 72, rec.Won ? UiKit.Yellow : UiKit.Red);
            head.style.unityTextAlign = TextAnchor.MiddleCenter;
            box.Add(head);
            box.Add(Centered(rec.PlayerName + "  vs  " + rec.OpponentName, 24, UiKit.Ink, true));
            string sub = (string.IsNullOrEmpty(rec.Label) ? UiFormat.StakesName(rec.Stakes) : rec.Label) + " · " + UiFormat.TierName(rec.Tier) + " · " + UiFormat.Week(rec.Week);
            box.Add(Centered(sub, 16, UiKit.Muted, false));
            box.Add(UiKit.Spacer(10));
            var stars = UiKit.StarRow(rec.DisplayStars, 30);
            stars.name = "result-stars";
            stars.style.alignSelf = Align.Center;
            box.Add(stars);
            box.Add(Centered("Match quality: " + UiKit.Stars(rec.DisplayStars), 18, UiKit.Ink, true));
            box.Add(Centered("Finish: " + UiFormat.FinishName(rec.Finish) + " · " + Minutes(rec.Ticks), 15, UiKit.Muted, false));
            if (rec.StoleTheShow) box.Add(Centered("YOU STOLE THE SHOW!", 22, UiKit.Red, true));
            if (rec.TitleChanged) box.Add(Centered(rec.Won ? "AND NEW CHAMPION!" : "The title changes hands.", 22, UiKit.Red, true));
            card.Add(box);
            return head;
        }

        static void Celebrate(VisualElement modal, Label head, MatchRecord rec)
        {
            Motion.Run(head, Balance.UiCelebrateSlamMs, t =>
            {
                Motion.SetScale(head, Mathf.LerpUnclamped(rec.Won ? 2.0f : 0.6f, 1f, t));
                head.style.opacity = Mathf.Clamp01(t * 2f);
            }, () => { if (!rec.Won) Motion.Shake(head, 300f, 5f); }, Motion.OutBack, 120f);
            var stars = modal.Q("result-stars");
            int i = 0;
            if (stars != null) foreach (var star in stars.Children()) Motion.Pop(star, 0.2f, 320f, 380f + 110f * i++);
            if (rec.Won)
            {
                UiSound.Play(UiSfx.Fanfare, 0.6f);
                Motion.Confetti(modal, Balance.UiConfettiPieces / 2, Balance.UiConfettiSeconds * 0.8f);
            }
        }

        static string Minutes(int ticks)
        {
            double mins = MatchPacing.ClockSeconds(ticks) / 60.0; // the broadcast clock (MatchPacing)
            return mins.ToString("0.0") + " min";
        }

        // ------------------------------------------------------------------ WHAT DID I MISS

        public static VisualElement WhatDidIMiss(GameRoot app, List<MissedEvent> missed, WeekReport report, WeekKind kind, Action next, bool showResult = false)
        {
            var modal = UiKit.Modal(out var card, 980);
            card.style.height = Length.Percent(86);
            // A match that wasn't watched has no result card of its own: this card is the result, then the rest.
            var played = showResult ? report?.Match : null;
            Label head = null;
            if (played == null) card.Add(UiKit.Headline("WHAT DID I MISS", 54));
            else head = ResultSummary(card, played);
            int from = int.MaxValue, to = int.MinValue;
            foreach (var m in missed) { from = Math.Min(from, m.Week); to = Math.Max(to, m.Week); }
            string span = from == int.MaxValue ? "" : from == to ? UiFormat.Week(from) : UiFormat.Week(from) + " to " + to;
            card.Add(UiKit.Text(played != null ? "What else happened. " + span : (kind == WeekKind.Skip ? "Time off. " : "Quick week. ") + span, 18, UiKit.Muted, true));

            // The list takes only the room that is left, so the buttons never sit on its last line.
            var scroll = UiKit.Scroll();
            scroll.style.flexBasis = 0;
            scroll.contentContainer.style.paddingBottom = 12;
            card.Add(scroll);

            var career = app.Career;
            if (played == null && report != null && report.Match != null)
            {
                var m = report.Match;
                var c = UiKit.Card(m.Won ? UiKit.Yellow : UiKit.PaperDim, 12);
                c.Add(UiKit.Text((m.Won ? "WON" : "LOST") + " vs " + m.OpponentName + " · " + UiKit.Stars(m.DisplayStars), 20, null, true));
                var rec = m;
                c.Add(UiKit.Button("Watch highlights", () =>
                {
                    app.Router.CloseModal(modal);
                    app.WatchHighlights(rec, () => app.Router.PushModal(WhatDidIMiss(app, missed, report, kind, next)));
                }, UiKit.Blue, UiKit.Paper, 15));
                scroll.Add(c);
            }

            Group(scroll, "Offers that expired", missed, "offer", UiKit.Orange);
            Group(scroll, "Handled for you", missed, "event", UiKit.Teal);
            Group(scroll, "Warning signs", missed, "fall", UiKit.Red);
            Group(scroll, "The rival", missed, "rival", UiKit.Purple);
            Group(scroll, "Big news", missed, "marquee", UiKit.Red);
            Group(scroll, "Around the world", missed, "news", UiKit.Blue);
            var known = new HashSet<string> { "offer", "event", "fall", "rival", "marquee", "news" };
            var other = missed.FindAll(x => !known.Contains(x.Kind));
            if (other.Count > 0) Group(scroll, "Also", other, null, UiKit.Muted);

            if (career != null && !career.RivalWentHome)
            {
                var rv = career.Rival;
                var rc = UiKit.Card(UiKit.PaperDim, 12);
                rc.Add(UiKit.Section("Rival progress", UiKit.Purple));
                rc.Add(UiKit.Text(rv.Name + " is at " + UiFormat.TierLabel(rv.Tier) + " (" + Mathf.RoundToInt(UiFormat.RivalFraction(rv) * 100) + "% to the next tier), " +
                                  rv.Titles + " title" + (rv.Titles == 1 ? "" : "s") + ". Manager: " + rv.ManagerName + ".", 16));
                scroll.Add(rc);
            }

            var row = UiKit.Row(); row.style.marginTop = 10; row.style.flexShrink = 0;
            Action back = () => { app.Router.CloseModal(modal); next?.Invoke(); };
            if (played != null)
                row.Add(UiKit.Button("Watch highlights", () =>
                {
                    app.Router.CloseModal(modal);
                    app.WatchHighlights(played, () => app.Router.PushModal(WhatDidIMiss(app, missed, report, kind, next, true)));
                }, UiKit.Blue, UiKit.Paper));
            var done = UiKit.Button("Back to work", back, UiKit.Yellow, null, 22);
            done.name = PadNav.DefaultFocusName;
            row.Add(done);
            card.Add(row);
            OnAttach(modal, () =>
            {
                app.Router.SetDismiss(modal, back);
                Motion.Stagger(scroll.contentContainer);
                if (played != null) Celebrate(modal, head, played);
            });
            return modal;
        }

        static void Group(VisualElement parent, string title, List<MissedEvent> all, string kind, Color color)
        {
            var items = kind == null ? all : all.FindAll(m => m.Kind == kind);
            if (items.Count == 0) return;
            var c = UiKit.Card(UiKit.Paper, 12);
            c.Add(UiKit.Section(title + " (" + items.Count + ")", color));
            foreach (var m in items)
            {
                var r = UiKit.Row(); r.style.flexWrap = Wrap.NoWrap; r.style.alignItems = Align.FlexStart;
                var w = UiKit.Text(UiFormat.Week(m.Week), 14, UiKit.Muted, true); w.style.width = 80; w.style.flexShrink = 0;
                r.Add(w);
                var t = UiKit.Text(m.Text, 15); t.style.flexShrink = 1;
                r.Add(t);
                c.Add(r);
            }
            parent.Add(c);
        }

        // ------------------------------------------------------------------ TIER INTRO

        public static VisualElement TierIntro(GameRoot app, TierIntroCard intro, Action ack)
        {
            var modal = UiKit.Modal(out var card, 900, UiKit.Paper);
            // The new venue behind the card, panning slowly.
            var venue = Cinematics.Backdrop(Cinematics.TierStill(intro.Tier), new Shot(1.10f, 0.40f, 0.52f, 1.22f, 0.58f, 0.46f),
                Balance.UiCelebrateStillPanSeconds, Balance.UiTierIntroStillDim);
            if (venue != null)
            {
                modal.style.backgroundColor = Color.black;
                modal.Insert(0, venue);
            }
            UiKit.Border(card, 6, UiKit.Ink);
            var band = new VisualElement();
            band.style.backgroundColor = UiFormat.TierColor(intro.Tier);
            UiKit.Border(band, 3, UiKit.Ink);
            UiKit.Radius(band, 8);
            UiKit.Pad(band, 12);
            band.Add(UiKit.Text(("Tier " + intro.Tier + " · " + UiFormat.TierName(intro.Tier)).ToUpperInvariant(), 20, UiKit.Ink, true));
            card.Add(band);
            card.style.overflow = Overflow.Hidden;
            card.Add(UiKit.Spacer(8));
            var promo = UiKit.Headline((intro.PromotionName ?? "").ToUpperInvariant(), 52);
            card.Add(promo);
            card.Add(UiKit.Text(intro.Vibe ?? "", 22, UiKit.Ink));
            card.Add(UiKit.Spacer(10));
            if (!string.IsNullOrEmpty(intro.Champion)) card.Add(UiKit.KeyValue("Champion", intro.Champion, UiKit.Red, 20));
            card.Add(UiKit.Section("Why it matters"));
            card.Add(UiKit.Text(intro.WhyItMatters ?? "", 19));
            var row = UiKit.Row(); row.style.marginTop = 16;
            Action go = () => { app.Router.CloseModal(modal); ack?.Invoke(); };
            row.Add(UiKit.Button("Let's go", go, UiKit.Red, UiKit.Paper, 22));
            card.Add(row);
            OnAttach(modal, () =>
            {
                app.Router.SetDismiss(modal, go);
                Motion.Run(band, Balance.UiCelebrateSweepMs, t => Motion.SetTranslate(band, -900f * (1f - t), 0), null, Motion.OutCubic, 100f);
                Motion.Run(promo, Balance.UiCelebrateSlamMs, t =>
                {
                    Motion.SetScale(promo, Mathf.LerpUnclamped(1.6f, 1f, t));
                    promo.style.opacity = Mathf.Clamp01(t * 2f);
                }, () => UiSound.Play(UiSfx.Fanfare, 0.5f), Motion.OutBack, Balance.UiCelebrateSweepMs);
                UiSound.Play(UiSfx.Whoosh, 0.6f);
            });
            return modal;
        }

        /// <summary>Run once when the element joins a panel (so tweens start when it's actually on screen).</summary>
        public static void OnAttach(VisualElement e, Action a)
        {
            EventCallback<AttachToPanelEvent> cb = null;
            cb = _ =>
            {
                e.UnregisterCallback(cb);
                try { a(); } catch (Exception ex) { Debug.LogException(ex); }
            };
            e.RegisterCallback(cb);
        }

        static Label Centered(string text, int size, Color color, bool bold)
        {
            var l = UiKit.Text(text, size, color, bold);
            l.style.unityTextAlign = TextAnchor.MiddleCenter;
            return l;
        }
    }
}
