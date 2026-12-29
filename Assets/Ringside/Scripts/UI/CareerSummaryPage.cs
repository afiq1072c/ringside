using System;
using Ringside.Career;
using Ringside.Data;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>A whole career on one page, after the last night: the wrestler, the numbers, the belts and the matches to remember.</summary>
    public static class CareerSummaryPage
    {
        const int MaxBelts = 3;

        public static VisualElement Build(GameRoot app, CareerSummary sum, Action next)
        {
            var who = sum.Who;
            var look = who.HasLook ? WrestlerLook.FromChoice(who.Look, who.LookVariant) : WrestlerLook.Of(app.Career.Player);
            var modal = UiKit.Modal(out var card, 1080);
            // Behind the page the boots are still in the ring.
            Cinematics.Veteran = who;
            var ring = Cinematics.Backdrop("story_boots_left", new Shot(1.05f, 0.5f, 0.6f, 1.2f, 0.5f, 0.66f), 20f, 0.45f);
            Cinematics.Veteran = null;
            if (ring != null) { modal.style.backgroundColor = Color.black; modal.Insert(0, ring); }

            var page = UiKit.Row(24);
            page.style.flexWrap = Wrap.NoWrap; page.style.alignItems = Align.FlexEnd; page.style.flexShrink = 0;
            var body = WrestlerPortrait.Body(look, who.Archetype, who.Name, 230, 400);
            page.Add(body);
            var text = UiKit.Column();
            text.style.flexGrow = 1; text.style.flexShrink = 1; text.style.minWidth = 0;
            page.Add(text);
            card.Add(page);

            text.Add(UiKit.Tight(UiKit.Text("HALL OF FAME", 18, UiKit.Red, true)));
            var name = UiKit.Headline(who.Name.ToUpperInvariant(), who.Name.Length > 16 ? 44 : 56);
            text.Add(UiKit.Tight(name));
            text.Add(UiKit.Tight(UiKit.Text(UiFormat.ArchetypeName(who.Archetype) + " · " + sum.Time + (who.Age >= 30 ? " · retired at " + who.Age : "") + " · reached " + UiFormat.TierName(who.PeakTier), 17, UiKit.Muted, true)));

            var numbers = UiKit.Row(12);
            numbers.style.marginTop = 10; numbers.style.marginBottom = 6;
            numbers.Add(Number(UiFormat.Record(who.Wins, sum.Losses), "WON AND LOST"));
            numbers.Add(Number(who.Titles.ToString(), who.Titles == 1 ? "TITLE" : "TITLES"));
            numbers.Add(Number(who.BestStars > 0 ? who.BestStars.ToString("0.0") : "-", "STARS, BEST MATCH"));
            numbers.Add(Number(who.Legacy.ToString(), "LEGACY"));
            text.Add(numbers);

            if (sum.Belts.Count > 0) text.Add(UiKit.Section("The belts", UiKit.Red));
            for (int i = 0; i < sum.Belts.Count && i < MaxBelts; i++)
            {
                var b = sum.Belts[i];
                Line(text, b.Name, (b.Reigns > 1 ? b.Reigns + " reigns, " : "") + UiFormat.Count(b.Weeks, "week", "weeks") + ", " + UiFormat.Count(b.Defenses, "defence", "defences"));
            }
            if (sum.Belts.Count > MaxBelts) text.Add(UiKit.Text("And " + UiFormat.Count(sum.Belts.Count - MaxBelts, "other belt", "other belts") + ".", 15, UiKit.Muted));

            if (sum.Last != null)
            {
                text.Add(UiKit.Section("The matches", UiKit.Red));
                Line(text, "First", Result(sum.First));
                if (sum.Best != sum.First && sum.Best != sum.Last) Line(text, "Best", Result(sum.Best) + ", " + UiKit.Stars(sum.Best.DisplayStars));
                if (sum.OldFoe.Length > 0) Line(text, "Most often", sum.OldFoe + ", " + UiFormat.Count(sum.FoeWins + sum.FoeLosses, "match", "matches") + ", " + UiFormat.Record(sum.FoeWins, sum.FoeLosses));
                Line(text, "Last", Result(sum.Last));
            }

            var word = UiKit.Text(sum.LastWord, 21, UiKit.Ink, true);
            word.style.unityFontStyleAndWeight = FontStyle.BoldAndItalic; word.style.whiteSpace = WhiteSpace.Normal;
            word.style.marginTop = 12;
            text.Add(word);

            Action go = () => { app.Router.CloseModal(modal); next?.Invoke(); };
            var row = UiKit.Row(); row.style.marginTop = 12; row.style.justifyContent = Justify.FlexEnd; row.style.flexShrink = 0;
            row.Add(UiKit.Button("Continue", go, UiKit.Yellow, null, 20));
            card.Add(row);
            Interstitials.OnAttach(modal, () =>
            {
                app.Router.SetDismiss(modal, go);
                Ringside.Presentation.Music.PlayHub(); // the film took its own music with it
                Motion.Run(card, 500f, t => card.style.opacity = t, null, Motion.OutCubic, 0f);
            });
            return modal;
        }

        static string Result(MatchRecord m) => (m.Won ? "beat " : "lost to ") + m.OpponentName + ", " + UiFormat.Week(m.Week).ToLowerInvariant();

        static VisualElement Number(string big, string small)
        {
            var box = UiKit.Card(UiKit.Yellow, 8);
            box.style.alignItems = Align.Center; box.style.flexGrow = 1; box.style.flexBasis = 0; box.style.marginBottom = 0;
            box.Add(UiKit.Tight(UiKit.Text(big, 30, null, true)));
            box.Add(UiKit.Tight(UiKit.Text(small, 12, UiKit.Ink, true)));
            return box;
        }

        static void Line(VisualElement to, string what, string rest)
        {
            var row = UiKit.Row(); row.style.flexWrap = Wrap.NoWrap; row.style.marginBottom = 0;
            var a = UiKit.Text(what, 16, null, true); a.style.flexShrink = 0; a.style.marginRight = 10; UiKit.Tight(a);
            var b = UiKit.Text(rest, 16, UiKit.Muted); b.style.flexShrink = 1; b.style.minWidth = 0; UiKit.Tight(b);
            row.Add(a); row.Add(b);
            to.Add(row);
        }
    }
}
