using System;
using System.Collections.Generic;
using Ringside.Career;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>
    /// The short cutscenes at the big career moments (debut, first win, excursion, rivals, the contender's shot, a lost
    /// belt, injury, the drop down the card, the farewell), acted by the match's own wrestlers. Each is one captioned
    /// shot that a click, Space or Enter skips. Promotions, title wins and the rest open their celebration cards instead.
    /// </summary>
    public static class CareerScenes
    {
        /// <summary>At most this many moment cutscenes after one week.</summary>
        const int MaxPerWeek = 2;
        const float Seconds = 4.5f;

        static (string still, Shot move, float seconds, string caption) One(string scene, string caption, float seconds = Seconds)
            => (scene, new Shot(1.12f, 0.50f, 0.50f, 1.24f, 0.50f, 0.50f), seconds, caption);

        /// <summary>A full-screen modal that plays one scene, closes itself and calls next.</summary>
        static VisualElement Modal(GameRoot app, (string still, Shot move, float seconds, string caption) shot, Action next)
        {
            var overlay = UiKit.Fill(new VisualElement { name = "CareerScene", pickingMode = PickingMode.Position });
            overlay.style.backgroundColor = UnityEngine.Color.black;
            overlay.style.overflow = Overflow.Hidden;
            var shots = new List<(string still, Shot move, float seconds, string caption)> { shot };
            Interstitials.OnAttach(overlay, () => Celebrations.PlayShots(overlay, shots, () =>
            {
                app.Router.CloseModal(overlay);
                next?.Invoke();
            }));
            return overlay;
        }

        /// <summary>Before the first bell of a career.</summary>
        public static void Debut(GameRoot app, string name, Action next)
            => app.Router.PushModal(Modal(app, One("debut", (name ?? "").ToUpperInvariant() + ": THE DEBUT"), next));

        /// <summary>Queue this week's moments from the career log and the match that was just wrestled.</summary>
        public static void AddSteps(GameRoot app, List<Action<Action>> steps, List<CareerLogEntry> log, MatchRecord match)
        {
            var career = app.Career;
            if (career == null || log == null) return;

            Cinematics.FoeName = null;
            var team = match?.Config?.TeamB;
            if (team != null && team.Count > 0) { Cinematics.FoeName = team[0].Name; Cinematics.FoeArchetype = team[0].Archetype; }

            var scenes = new List<(string still, Shot move, float seconds, string caption)>();
            var seen = new HashSet<string>();
            void Add(string scene, string caption)
            {
                if (seen.Add(scene)) scenes.Add(One(scene, caption));
            }

            if (match != null && match.Won && career.Player.Wins == 1) Add("first_win", "YOUR FIRST WIN");
            foreach (var e in log)
            {
                var d = e.Detail ?? "";
                switch (e.Type)
                {
                    case "FINAL_MATCH": Add("farewell", "THANK YOU"); break;
                    case "TITLE_LOSS": Add("title_loss", "AND THE BELT IS GONE"); break;
                    case "INJURY": Add("injury", "SOMETHING GAVE"); break;
                    case "TIER_DOWN": Add("tier_down", "BACK DOWN THE ROAD"); break;
                    case "EARNED_SHOT": Add("contender", "NUMBER ONE CONTENDER"); break;
                    case "EXCURSION": if (d.Contains("leaves on excursion")) Add("depart", "NEXT STOP: OVERSEAS"); break;
                    case "RIVALRY": if (!d.StartsWith("Clean handshake", StringComparison.Ordinal)) Add("rival_face_off", "THIS ISN'T OVER"); break;
                    case "GRUDGE": if (d.StartsWith("Rivalry with", StringComparison.Ordinal)) Add("rival_face_off", "ONE SCORE TO SETTLE"); break;
                }
            }

            for (int i = 0; i < scenes.Count && i < MaxPerWeek; i++)
            {
                var shot = scenes[i];
                steps.Add(next => app.Router.PushModal(Modal(app, shot, next)));
            }
        }
    }
}
