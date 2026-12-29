using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ringside.EditorTools
{
    /// <summary>
    /// Ringside > Build Windows Game (or "build" in Temp/ringside-cmd.txt): a standalone copy in Builds/Windows/ that
    /// plays without Unity. The result goes to Temp/ringside-build.txt. It shares the editor's saves:
    /// both use the same persistent data folder (same company and product name).
    /// </summary>
    public static class BuildMenu
    {
        const string Report = "Temp/ringside-build.txt";

        /// <summary>Old files that were removed from the game but may still sit in a project copy. They must not ship.</summary>
        static readonly string[] Leftovers =
        {
            "Assets/Ringside/Resources/Ringside/Voice",
            "Assets/Ringside/Resources/Ringside/Cinematics",
            "Assets/Ringside/Resources/Ringside/Music/training_oldschool_workout.mp3",
            "Assets/Ringside/Resources/Ringside/Music/sting_rock_power.mp3",
            "Assets/Ringside/Resources/Ringside/Music/menu_hiphop_power.mp3",
            "Assets/Ringside/Resources/Ringside/Music/fight_action_rock_trailer.mp3",
        };

        [MenuItem("Ringside/Build Windows Game")]
        public static void Build() => BuildTo("Windows");

        /// <summary>Builds into Builds/&lt;folder&gt;/, so a new copy can be made while the last one is being played.</summary>
        public static void BuildTo(string folder, bool unlinked = false)
        {
            string Exe = "Builds/" + folder + "/Red Boots.exe";
            var moved = new List<(string from, string to)>();
            var lines = new List<string>();
            var ids = new Dictionary<string, string>();
            try
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop play mode first.");
                if (!File.Exists(GameSceneMenu.ScenePath)) GameSceneMenu.Create();

                SetAside(moved, lines);
                IncludeShader("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                PlayerSettings.productName = Ringside.Career.GameTitle.Name;
                PlayerSettings.resizableWindow = true;
                KeepQuiet(lines);
                if (unlinked) TakeIds(ids, lines);

                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { GameSceneMenu.ScenePath },
                    locationPathName = Exe,
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.None,
                });
                var s = report.summary;
                lines.Add($"{s.result}: {s.totalErrors} errors, {s.totalWarnings} warnings, {s.totalSize / (1024 * 1024)} MB, {s.totalTime.TotalSeconds:0} s");
                if (s.result == BuildResult.Succeeded) lines.Add("Game: " + Path.GetFullPath(Exe));
                else foreach (var m in report.steps.SelectMany(x => x.messages).Where(m => m.type == LogType.Error)) lines.Add(m.content);
            }
            catch (Exception e) { lines.Add("Failed: " + e.Message); }
            finally
            {
                PutBack(moved);
                PutIdsBack(ids);
                Directory.CreateDirectory("Temp");
                File.WriteAllLines(Report, lines);
                Debug.Log("[Ringside] build: " + string.Join("\n", lines));
            }
        }

        static void SetAside(List<(string, string)> moved, List<string> lines)
        {
            const string hold = "ringside-not-shipped";
            foreach (var path in Leftovers)
            {
                if (!File.Exists(path) && !Directory.Exists(path)) continue;
                Directory.CreateDirectory(hold);
                foreach (var p in new[] { path, path + ".meta" })
                {
                    var to = Path.Combine(hold, Path.GetFileName(p));
                    if (Directory.Exists(p)) Directory.Move(p, to);
                    else if (File.Exists(p)) File.Move(p, to);
                    else continue;
                    moved.Add((p, to));
                }
                lines.Add("Left out of the build: " + path);
            }
            if (moved.Count > 0) AssetDatabase.Refresh();
        }

        static void PutBack(List<(string from, string to)> moved)
        {
            foreach (var (from, to) in moved)
            {
                if (Directory.Exists(to)) Directory.Move(to, from);
                else if (File.Exists(to)) File.Move(to, from);
            }
            if (moved.Count > 0) AssetDatabase.Refresh();
        }

        /// <summary>The game sends nothing anywhere (the credits say so): Unity's own statistics are switched off in the project
        /// before every build. The settings have no public names for all of them, so they are set as stored.</summary>
        static void KeepQuiet(List<string> lines)
        {
            SwitchOff("ProjectSettings/ProjectSettings.asset", lines, "submitAnalytics");
            SwitchOff("ProjectSettings/UnityConnectSettings.asset", lines, "m_Enabled",
                "UnityAnalyticsSettings.m_Enabled", "UnityAnalyticsSettings.m_InitializeOnStartup", "UnityAnalyticsSettings.m_TestMode",
                "PerformanceReportingSettings.m_Enabled", "InsightsSettings.m_Enabled");
            // Unity 6.2 and later: kept with the build profile.
            var engine = Type.GetType("UnityEditor.EngineDiagnostics.EngineDiagnosticsSettings, UnityEditor.CoreModule")?.GetProperty("enabled");
            if (engine == null) lines.Add("Statistics: no engine diagnostics setting");
            else
            {
                bool was = (bool)engine.GetValue(null);
                engine.SetValue(null, false);
                lines.Add("Statistics: engine diagnostics " + (was ? "were on" : "were off") + ", now " + ((bool)engine.GetValue(null) ? "still on" : "off"));
            }
            // The old analytics module sends hardware statistics whatever the settings say; the game uses none of it.
            if (File.ReadAllText("Packages/manifest.json").Contains("com.unity.modules.unityanalytics")) lines.Add("Statistics: the analytics module is still in Packages/manifest.json");
        }

        const string Project = "ProjectSettings/ProjectSettings.asset";

        /// <summary>For the length of a build the project doesn't know its Unity Cloud project, so the game has nobody to report to.</summary>
        static void TakeIds(Dictionary<string, string> ids, List<string> lines)
        {
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath(Project)[0]);
            foreach (var name in new[] { "cloudProjectId", "organizationId" })
            {
                var p = settings.FindProperty(name);
                if (p == null || p.stringValue.Length == 0) continue;
                ids[name] = p.stringValue;
                p.stringValue = "";
            }
            settings.ApplyModifiedPropertiesWithoutUndo();
            lines.Add("Statistics: built without " + (ids.Count == 0 ? "ids: there were none" : string.Join(" and ", ids.Keys)));
        }

        static void PutIdsBack(Dictionary<string, string> ids)
        {
            if (ids.Count == 0) return;
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath(Project)[0]);
            foreach (var id in ids) settings.FindProperty(id.Key).stringValue = id.Value;
            settings.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        static void SwitchOff(string asset, List<string> lines, params string[] names)
        {
            var found = AssetDatabase.LoadAllAssetsAtPath(asset);
            if (found.Length == 0 || found[0] == null) { lines.Add("Statistics: no " + asset); return; }
            var settings = new SerializedObject(found[0]);
            foreach (var name in names)
            {
                var p = settings.FindProperty(name);
                if (p == null) { lines.Add("Statistics: no setting " + name); continue; }
                bool on = p.propertyType == SerializedPropertyType.Boolean ? p.boolValue : p.intValue != 0;
                if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = false; else p.intValue = 0;
                lines.Add("Statistics: " + name + (on ? " was on, now off" : " is off"));
            }
            settings.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        /// <summary>A shader found only by name is left out of a build unless the project always includes it.</summary>
        static void IncludeShader(string name)
        {
            var shader = Shader.Find(name);
            if (shader == null) return;
            var settings = new SerializedObject(GraphicsSettings.GetGraphicsSettings());
            var list = settings.FindProperty("m_AlwaysIncludedShaders");
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == shader) return;
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
