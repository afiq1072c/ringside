using System;
using System.Reflection;
using UnityEngine;

namespace Ringside.UI
{
    /// <summary>
    /// The game sends nothing anywhere (the credits say so). Unity's own statistics are switched off in the build
    /// (Editor/BuildMenu); this says it once more to the engine at the first moment game code runs, before it calls home.
    /// By name, so the game also compiles without the analytics module.
    /// </summary>
    static class NoStatistics
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Off()
        {
            if (Application.isEditor) return;
            var type = Type.GetType("UnityEngine.Analytics.Analytics, UnityEngine.UnityAnalyticsModule");
            if (type == null) { Debug.Log("[Ringside] statistics: no module"); return; }
            string done = "";
            foreach (var (name, value) in new[] { ("initializeOnStartup", false), ("enabled", false), ("deviceStatsEnabled", false), ("limitUserTracking", true) })
            {
                try
                {
                    var p = type.GetProperty(name, BindingFlags.Public | BindingFlags.Static);
                    p?.SetValue(null, value);
                    done += " " + name + "=" + (p == null ? "missing" : p.GetValue(null).ToString());
                }
                catch (Exception e) { done += " " + name + " failed: " + (e.InnerException ?? e).Message; }
            }
            Debug.Log("[Ringside] statistics:" + done);
        }
    }
}
