using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ringside.Career;
using Ringside.Data;
using Ringside.Presentation;
using Ringside.Sim;
using UnityEngine;

namespace Ringside.UI
{
    /// <summary>
    /// A built game started with "-testrun" times its own frames on the title, in a walking room and in a match, writes
    /// them to the log and quits. It keeps its careers in a folder of their own and saves no settings, so the player's
    /// game is never touched. Without the flag nothing here runs.
    /// </summary>
    public sealed class TestRun : MonoBehaviour
    {
        public const string Flag = "-testrun";
        static bool? _on;
        /// <summary>"-testsaves": the whole game as it is, played by hand, with careers and settings kept away from the player's.</summary>
        public const string SavesFlag = "-testsaves";
        static bool? _away;
        public static bool Away => On || (_away ?? (_away = !Application.isEditor && Array.IndexOf(Environment.GetCommandLineArgs(), SavesFlag) >= 0).Value);
        public static bool On => _on ?? (_on = !Application.isEditor && Array.IndexOf(Environment.GetCommandLineArgs(), Flag) >= 0).Value;

        public void Begin(GameRoot app)
        {
            Application.runInBackground = true;
            StartCoroutine(Go(app));
        }

        IEnumerator Go(GameRoot app)
        {
            yield return new WaitForSecondsRealtime(1f);
            yield return Time_("title", 12f);
            app.OpenTestCareer(CareerManager.NewCareer(new CareerOptions { Seed = 7, InteractiveMatches = true }));
            yield return new WaitForSecondsRealtime(3f);
            yield return Time_("room", 10f);

            var men = PlaceholderRoster.All();
            app.Router.SetVisible(false);
            MatchDirector.Play(MatchConfig.Singles(men[0], men[1], 2, 7, Stakes.Title), new MatchPresentationOptions { AvgPopularity = 50, ArenaName = "Test", IsTitle = true }, _ => { });
            yield return new WaitForSecondsRealtime(15f); // the entrance
            yield return Time_("match", 40f);
            Debug.Log("[Ringside] testrun done");
            Application.Quit();
        }

        static IEnumerator Time_(string what, float seconds)
        {
            var ms = new List<float>();
            yield return null;
            int gc = GC.CollectionCount(0);
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float took = Time.unscaledDeltaTime * 1000f;
                ms.Add(took);
                if (took > 45f) Debug.Log($"[Ringside] testrun {what} slow frame: {took:0} ms, {t:0.0} s in, {GC.CollectionCount(0) - gc} collections; before it: {Hitch.LastFrame()}");
                gc = GC.CollectionCount(0);
                yield return null;
            }
            ms.Sort();
            float At(double p) => ms[Math.Min(ms.Count - 1, (int)(ms.Count * p))];
            Debug.Log($"[Ringside] testrun {what}: {1000f / ms.Average():0} fps | ms median {At(0.5):0.0} p99 {At(0.99):0.0} worst {ms[ms.Count - 1]:0.0} | over 20 ms {ms.Count(m => m > 20f) * 100f / ms.Count:0.0}% | {Screen.width}x{Screen.height} vsync {QualitySettings.vSyncCount} target {Application.targetFrameRate}");
        }
    }
}
