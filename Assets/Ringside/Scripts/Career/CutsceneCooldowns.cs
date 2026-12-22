using System;
using System.Collections.Generic;
using Ringside.Sim;

namespace Ringside.Career
{
    /// <summary>The week a career last saw one kind of cutscene.</summary>
    [Serializable]
    public sealed class SceneStamp
    {
        public string Moment = "";
        public int Week;
    }

    /// <summary>
    /// Keeps cutscenes rare: a moment that has played stays away for <see cref="Balance.CutsceneCooldownWeeks"/>, at
    /// most one plays after a week, and a story chapter or a bigger cutscene takes its place.
    /// </summary>
    public static class CutsceneCooldowns
    {
        /// <summary>Scenes that are different takes on one moment share a cooldown.</summary>
        public static string Moment(string scene)
        {
            if (scene == null) return "";
            foreach (var family in new[] { "rival", "title_loss", "injury", "breakthrough" })
                if (scene == family || scene.StartsWith(family + "_", StringComparison.Ordinal)) return family;
            return scene;
        }

        public static bool Ready(List<SceneStamp> seen, string scene, int week)
        {
            var moment = Moment(scene);
            var last = seen.Find(s => s.Moment == moment);
            // A week before the stamp means the calendar started over (a new generation).
            return last == null || week < last.Week || week - last.Week >= Balance.CutsceneCooldownWeeks;
        }

        public static void Note(List<SceneStamp> seen, string scene, int week)
        {
            var moment = Moment(scene);
            var last = seen.Find(s => s.Moment == moment);
            if (last == null) seen.Add(last = new SceneStamp { Moment = moment });
            last.Week = week;
        }

        /// <summary>
        /// The one scene to play after a week, from the candidates in order of importance (-1: none). When the week is
        /// already <paramref name="taken"/> by a story chapter or a bigger cutscene only the farewell still plays.
        /// </summary>
        public static int Pick(List<SceneStamp> seen, IReadOnlyList<string> scenes, int week, bool taken)
        {
            for (int i = 0; i < scenes.Count; i++)
                if ((!taken || scenes[i] == "farewell") && Ready(seen, scenes[i], week)) return i;
            return -1;
        }
    }
}
