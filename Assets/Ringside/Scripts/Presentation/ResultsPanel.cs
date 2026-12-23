using System;
using Ringside.Quality;
using Ringside.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.Presentation
{
    /// <summary>End-of-match panel: winner, finish, Match Quality stars with one sentence on why, and Watch Highlights / Replay Match / Continue.</summary>
    public static class ResultsPanel
    {
        static VisualElement _current;

        public static bool IsOpen => _current != null;

        public static void Show(MatchSummary s, Action onHighlights, Action onReplay, Action onContinue)
        {
            Hide();
            var cfg = s.Config; var r = s.Result; var q = s.Quality ?? new QualityReport();
            var overlay = UiKit.Overlay("ResultsPanel", new Color(0, 0, 0, 0.55f), blocksInput: true);
            overlay.style.alignItems = Align.Center;
            overlay.style.justifyContent = Justify.Center;
            _current = overlay;

            var panel = UiKit.Box(UiKit.PanelBg, 22, 34);
            UiKit.Border(panel, 5, UiKit.Ink);
            panel.style.width = 980;
            panel.style.alignItems = Align.Center;
            overlay.Add(panel);

            var winners = r.WinningTeam == 0 ? cfg.TeamA : cfg.TeamB;
            string winnerName = winners.Count == 2 ? winners[0].Name + " & " + winners[1].Name : winners[0].Name;
            string scorer = NameOf(cfg, r.WinnerSlot), loser = NameOf(cfg, r.LoserSlot);
            var scorerSnap = Snap(cfg, r.WinnerSlot);
            string finish = r.FinishType == FinishType.Submission ? "by submission" : "by pinfall";
            string how = scorerSnap != null ? $"{scorer} beat {loser} {finish} {(r.SurpriseFinish ? "out of nowhere" : "with the " + (string.IsNullOrEmpty(r.FinishName) ? scorerSnap.FinisherName : r.FinishName))}" : finish;
            if (r.FinishType == FinishType.TimeLimit) how = $"{winnerName} won on falls when time ran out";
            if (r.FinishType == FinishType.CountOut) how = $"{winnerName} won by count-out. {loser} was still on the floor at ten";
            if (r.FinishType == FinishType.Disqualification) how = $"{winnerName} won by disqualification. {loser} used a chair";

            panel.Add(UiKit.Label("WINNER", 26, UiKit.Muted, true));
            var w = UiKit.Label(winnerName.ToUpperInvariant(), 64, r.WinningTeam == 0 ? UiKit.TeamA : UiKit.TeamB, true);
            w.style.unityTextAlign = TextAnchor.MiddleCenter;
            panel.Add(w);
            var hl = UiKit.Label(how + "  (" + MatchPacing.FormatClock(MatchPacing.ClockSeconds(r.Ticks)) + ")", 26, Color.white);
            hl.style.unityTextAlign = TextAnchor.MiddleCenter;
            panel.Add(hl);
            if (cfg.Stipulation == MatchStipulation.TwoOutOfThreeFalls || cfg.Stipulation == MatchStipulation.IronMan)
                panel.Add(UiKit.Label((cfg.Stipulation == MatchStipulation.IronMan ? "Iron man: " : "Two out of three falls: ") + r.Falls[r.WinningTeam] + " - " + r.Falls[1 - r.WinningTeam], 26, UiKit.Gold, true));

            string debrief = GamePlans.Debrief(cfg);
            if (debrief.Length > 0)
            {
                var d = UiKit.Label(debrief, 22, UiKit.Gold);
                d.style.unityTextAlign = TextAnchor.MiddleCenter;
                d.style.whiteSpace = WhiteSpace.Normal;
                d.style.maxWidth = 900; d.style.marginTop = 10;
                panel.Add(d);
            }

            var stars = UiKit.Stars(q.DisplayStars, 54);
            stars.style.marginTop = 22; stars.style.marginBottom = 8;
            panel.Add(stars);
            panel.Add(UiKit.Label($"{q.DisplayStars:0.0} STARS", 34, UiKit.Gold, true));

            var why = UiKit.Label(QualitySentence.For(q), 24, Color.white);
            why.style.marginTop = 14; why.style.maxWidth = 820;
            why.style.whiteSpace = WhiteSpace.Normal;
            why.style.unityTextAlign = TextAnchor.MiddleCenter;
            panel.Add(why);

            var buttons = UiKit.Row(Justify.Center);
            buttons.style.marginTop = 26;
            buttons.Add(UiKit.Button("Watch Highlights", onHighlights, new Color(0.2f, 0.4f, 0.75f), 26));
            buttons.Add(UiKit.Button("Replay Match", onReplay, UiKit.ButtonBg, 26));
            var next = UiKit.Button("Continue", onContinue, new Color(0.2f, 0.55f, 0.3f), 26);
            next.name = Ringside.UI.PadNav.DefaultFocusName;
            buttons.Add(next);
            panel.Add(buttons);
            UiKit.Pop(panel, 0.3f);
        }

        static WrestlerSnapshot Snap(MatchConfig cfg, int slot)
        {
            var team = slot < 2 ? cfg.TeamA : cfg.TeamB;
            int i = slot % 2;
            return i < team.Count ? team[i] : null;
        }

        static string NameOf(MatchConfig cfg, int slot) => Snap(cfg, slot)?.Name ?? "";

        public static void Hide()
        {
            _current?.RemoveFromHierarchy();
            _current = null;
        }

        /// <summary>A centered stars card (highlights outro). Remove it when done.</summary>
        public static VisualElement StarsCard(double stars, string title)
        {
            var overlay = UiKit.Overlay("StarsCard", new Color(0, 0, 0, 0.45f));
            overlay.style.alignItems = Align.Center;
            overlay.style.justifyContent = Justify.Center;
            var box = UiKit.Box(UiKit.PanelBg, 20, 30);
            box.style.alignItems = Align.Center;
            UiKit.Border(box, 5, UiKit.Ink);
            box.Add(UiKit.Label(title, 30, UiKit.Muted, true));
            var s = UiKit.Stars(stars, 64);
            s.style.marginTop = 18; s.style.marginBottom = 12;
            box.Add(s);
            box.Add(UiKit.Label($"{stars:0.0} STARS", 44, UiKit.Gold, true));
            overlay.Add(box);
            UiKit.Pop(box, 0.35f);
            return overlay;
        }
    }
}
