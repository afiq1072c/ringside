using System;
using System.Collections.Generic;
using Ringside.Career;
using Ringside.Sim;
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
                Ringside.Presentation.Music.Duck(1f); // PlayShots turned it down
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

            // Each scene keeps who it is about: not always the man from this week's match.
            var matchFoe = Cinematics.FoeName;
            var matchArch = Cinematics.FoeArchetype;
            var found = new List<(int weight, string scene, string caption, string foe, string friend)>();
            void Add(int weight, string scene, string caption, string foe = null, string friend = null)
            {
                if (!found.Exists(f => f.weight == weight)) found.Add((weight, scene, caption, foe, friend));
            }
            // Moments that come round again take turns between their stagings.
            string Turn(params string[] scenes) => scenes[week % scenes.Length];
            void Rival(string caption, string foe) => Add(50, Turn("rival_face_off", "rival_ambush", "rival_ring"), caption, foe);

            if (match != null)
            {
                if (match.Won && p.Wins == 1 && !(career.StoryRunning && p.Matches == 1)) Add(65, "first_win", "YOUR FIRST WIN");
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
                        Add(80, "tag_split", "WITH FRIENDS LIKE THESE", friend: Between(d, "", " turns on you"));
                        break;
                    case "TIER_DOWN": Add(75, "tier_down", "BACK DOWN THE ROAD"); break;
                    case "RELEASE": Add(74, "released", "LET GO"); break;
                    case "EXCURSION": if (d.Contains("leaves on excursion")) Add(72, "depart", "NEXT STOP: OVERSEAS"); break;
                    case "DREAM_BUILDUP": Add(70, "dream_announce", "THE MATCH EVERYONE WANTS", career.Save.Dream.OpponentName); break;
                    // The belt in this scene is the champion's, not the one just beaten for the shot.
                    case "EARNED_SHOT": Add(60, "contender", "NUMBER ONE CONTENDER", career.Save.Offers.Find(o => o.Earned)?.OpponentName); break;
                    case "TITLE_DEFENSE": Add(48, "title_defense", "AND STILL"); break;
                    case "PARTNER":
                        if (d.StartsWith("Teaming with ", StringComparison.Ordinal))
                            Add(45, "tag_formed", "A NEW TEAM", friend: d.Substring("Teaming with ".Length));
                        break;
                    case "MENTOR": if (d.StartsWith("Took ", StringComparison.Ordinal)) Add(42, "mentor", "THE STUDENT ARRIVES", friend: career.Save.Protege.Name); break;
                    case "STABLE_JOIN": Add(63, "tag_formed", "STRENGTH IN NUMBERS", friend: career.WrestlerName(career.Save.Stable.LeaderId)); break;
                    case "STABLE_LEAD": Add(68, "marked", "YOUR STABLE NOW"); break;
                    case "STABLE_OUT": Add(78, "tag_split", "OUT IN THE COLD", friend: career.Save.Stable.LastTurnName); break;
                    case "STABLE_WAR": Add(52, "rival_ambush", "AFTER THE BELL"); break;
                    case "GOAL_DONE": Add(58, "dream_announce", "WHAT A YEAR"); break;
                    case "RECOVERED": Add(40, "cleared", "CLEARED TO WRESTLE"); break;
                    case "MARKED_MAN": if (d.Contains("straight wins")) Add(38, "marked", "A MARKED MAN"); break;
                    case "RIVALRY": if (!d.StartsWith("You shook hands", StringComparison.Ordinal)) Rival("THIS ISN'T OVER", Between(d, "You called out ", " on the mic")); break;
                    case "GRUDGE": if (d.StartsWith("Rivalry with", StringComparison.Ordinal)) Rival("ONE SCORE TO SETTLE", Between(d, "Rivalry with ", " hits ")); break;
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
                var cast = f;
                steps.Add(next =>
                {
                    // The cast is read as the scene is built, then handed back to this week's match for the cards after it.
                    if (!string.IsNullOrEmpty(cast.foe))
                    {
                        Cinematics.FoeName = cast.foe;
                        Cinematics.FoeArchetype = career.World.Roster.Find(n => n.Name == cast.foe)?.Archetype ?? Archetype.Technician;
                    }
                    Cinematics.FriendName = cast.friend;
                    app.Router.PushModal(Modal(app, shot, () =>
                    {
                        Cinematics.FoeName = matchFoe;
                        Cinematics.FoeArchetype = matchArch;
                        Cinematics.FriendName = null;
                        next?.Invoke();
                    }));
                });
            }
        }
    }
}
