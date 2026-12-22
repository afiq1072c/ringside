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

        /// <summary>False when repeats are off and this career has seen the scene; marks it seen otherwise.</summary>
        public static bool ShouldPlay(GameRoot app, string scene)
        {
            var settings = app.Settings;
            if (settings == null) return true;
            string key = app.Slot + ":" + scene;
            bool seen = settings.SeenCutscenes.Contains(key);
            if (seen) return settings.RepeatCutscenes;
            settings.SeenCutscenes.Add(key);
            settings.Save();
            return true;
        }

        static string Between(string text, string before, string after)
        {
            int a = before.Length == 0 ? 0 : text.IndexOf(before, StringComparison.Ordinal);
            if (a < 0) return null;
            a += before.Length;
            int b = text.IndexOf(after, a, StringComparison.Ordinal);
            return b > a ? text.Substring(a, b - a) : null;
        }

        static int Total(Sim.WrestlerSnapshot w) => w.Power + w.Speed + w.Toughness + w.Charisma + w.Stamina;

        /// <summary>
        /// Queue this week's moments from the career log, the match that was just wrestled and the numbers before the
        /// week ran. The biggest moments win when there are more than <see cref="MaxPerWeek"/>.
        /// </summary>
        public static void AddSteps(GameRoot app, List<Action<Action>> steps, List<CareerLogEntry> log, MatchRecord match, WeekSnapshot before)
        {
            var career = app.Career;
            if (career == null || log == null || before == null) return;
            var p = career.Player;
            int week = career.Week;

            Cinematics.FoeName = null;
            Cinematics.FriendName = null;
            var team = match?.Config?.TeamB;
            if (team != null && team.Count > 0) { Cinematics.FoeName = team[0].Name; Cinematics.FoeArchetype = team[0].Archetype; }

            var found = new List<(int weight, string scene, string caption)>();
            void Add(int weight, string scene, string caption)
            {
                if (!found.Exists(f => f.weight == weight)) found.Add((weight, scene, caption));
            }
            // Moments that come round again take turns between their stagings.
            string Turn(params string[] scenes) => scenes[week % scenes.Length];
            void Rival(string caption) => Add(50, Turn("rival_face_off", "rival_ambush", "rival_ring"), caption);

            if (match != null)
            {
                if (match.Won && p.Wins == 1) Add(65, "first_win", "YOUR FIRST WIN");
                var mine = match.Config?.TeamA;
                if (match.Won && mine != null && mine.Count > 0 && team != null && team.Count > 0 && Total(team[0]) - Total(mine[0]) >= 25)
                    Add(55, "upset", "NOBODY SAW THAT COMING");
                if (!match.Won && p.LosingStreak >= 3 && p.LosingStreak % 3 == 0) Add(35, "slump", p.LosingStreak + " IN A ROW");
            }
            var stats = (StatType[])Enum.GetValues(typeof(StatType));
            for (int i = 0; i < stats.Length && i < before.Stats.Length; i++)
                if (p.Stat(stats[i]) / 10 > before.Stats[i] / 10)
                    Add(10, Turn("breakthrough", "breakthrough_dojo"), "BREAKTHROUGH: " + UiFormat.StatName(stats[i]).ToUpperInvariant());
            if (week / 52 > before.Week / 52) Add(30, "anniversary", week / 52 == 1 ? "ONE YEAR IN" : (week / 52) + " YEARS IN");

            foreach (var e in log)
            {
                var d = e.Detail ?? "";
                switch (e.Type)
                {
                    case "FINAL_MATCH": Add(100, "farewell", "THANK YOU"); break;
                    case "TITLE_LOSS": Add(90, Turn("title_loss", "title_loss_alone"), "AND THE BELT IS GONE"); break;
                    case "INJURY": Add(85, Turn("injury", "injury_locker"), "SOMETHING GAVE"); break;
                    case "BETRAYAL":
                        Cinematics.FriendName = Between(d, "", " turns on you");
                        Add(80, "tag_split", "WITH FRIENDS LIKE THESE");
                        break;
                    case "TIER_DOWN": Add(75, "tier_down", "BACK DOWN THE ROAD"); break;
                    case "RELEASE": Add(74, "released", "LET GO"); break;
                    case "EXCURSION": if (d.Contains("leaves on excursion")) Add(72, "depart", "NEXT STOP: OVERSEAS"); break;
                    case "DREAM_BUILDUP": Add(70, "dream_announce", "THE MATCH EVERYONE WANTS"); break;
                    case "EARNED_SHOT": Add(60, "contender", "NUMBER ONE CONTENDER"); break;
                    case "TITLE_DEFENSE": Add(48, "title_defense", "AND STILL"); break;
                    case "PARTNER":
                                    if (d.StartsWith("Teaming with ", StringComparison.Ordinal))
                        {
                            Cinematics.FriendName = d.Substring("Teaming with ".Length);
                            Add(45, "tag_formed", "A NEW TEAM");
                        }
                        break;
                    case "MENTOR": if (d.StartsWith("Took ", StringComparison.Ordinal)) Add(42, "mentor", "THE STUDENT ARRIVES"); break;
                    case "RECOVERED": Add(40, "cleared", "CLEARED TO WRESTLE"); break;
                    case "MARKED_MAN": if (d.Contains("straight wins")) Add(38, "marked", "A MARKED MAN"); break;
                    case "RIVALRY": if (!d.StartsWith("Clean handshake", StringComparison.Ordinal)) Rival("THIS ISN'T OVER"); break;
                    case "GRUDGE": if (d.StartsWith("Rivalry with", StringComparison.Ordinal)) Rival("ONE SCORE TO SETTLE"); break;
                }
            }

            found.Sort((a, b) => b.weight.CompareTo(a.weight));
            int queued = 0;
            foreach (var f in found)
            {
                if (queued >= MaxPerWeek) break;
                if (!ShouldPlay(app, f.scene)) continue;
                queued++;
                var shot = One(f.scene, f.caption);
                steps.Add(next => app.Router.PushModal(Modal(app, shot, next)));
            }
        }
    }
}
