using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ringside.EditorTools
{
    /// <summary>
    /// QA menu: Ringside > Autoplay Test plays the real game by itself (see Ringside.UI.Autoplayer) and writes
    /// Temp/ringside-autoplay/log.txt + screenshots. Long run = more weeks. Stop Play ends any run.
    /// </summary>
    [InitializeOnLoad]
    public static class AutoplayMenu
    {
        // Remote QA hook: a tool can drop Temp/ringside-cmd.txt containing "refresh", "autoplay <steps>" or "stop".
        // Polled from EditorApplication.update (runs while the editor is in the background too).
        static readonly string CmdPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Temp", "ringside-cmd.txt"));
        static double _next;

        static AutoplayMenu() { EditorApplication.update += Poll; }

        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < _next) return;
            _next = EditorApplication.timeSinceStartup + 1.0;
            if (!System.IO.File.Exists(CmdPath)) return;
            string cmd;
            try { cmd = System.IO.File.ReadAllText(CmdPath).Trim(); System.IO.File.Delete(CmdPath); }
            catch (System.Exception) { return; }
            Debug.Log("[Ringside] remote command: " + cmd);
            var parts = cmd.Split(' ');
            switch (parts[0])
            {
                case "refresh": Refresh(); UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation(); break;
                case "stop": Stop(); break;
                case "autoplay": PlayerPrefs.SetInt(Ringside.UI.Autoplayer.WatchKey, 0); Run(parts.Length > 1 && int.TryParse(parts[1], out var n) ? n : 90); break;
                case "autoplay-watch": PlayerPrefs.SetInt(Ringside.UI.Autoplayer.WatchKey, 1); Run(parts.Length > 1 && int.TryParse(parts[1], out var w) ? w : 120); break;
                case "play": PlayGame(); break;
            }
        }

        [MenuItem("Ringside/Autoplay Test (short)", priority = 40)]
        public static void Short() => Run(90);

        [MenuItem("Ringside/Autoplay Test (long)", priority = 41)]
        public static void Long() => Run(400);

        [MenuItem("Ringside/Stop Play", priority = 42)]
        public static void Stop() { if (EditorApplication.isPlaying) EditorApplication.isPlaying = false; }

        [MenuItem("Ringside/Refresh Scripts", priority = 43)]
        public static void Refresh() => AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

        [MenuItem("Ringside/Play Game (maximized)", priority = 2)]
        public static void PlayGame()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling) return;
            OpenGameScene();
            SetPlayMaximized();
            EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
        }

        static void OpenGameScene()
        {
            if (!System.IO.File.Exists(GameSceneMenu.ScenePath)) GameSceneMenu.Create();
            if (EditorSceneManager.GetActiveScene().path != GameSceneMenu.ScenePath)
            {
                EditorSceneManager.SaveOpenScenes();
                EditorSceneManager.OpenScene(GameSceneMenu.ScenePath);
            }
        }

        /// <summary>Game view "Play Maximized": the game fills the editor instead of a small docked panel.</summary>
        public static void SetPlayMaximized()
        {
            try
            {
                var gvType = System.Type.GetType("UnityEditor.GameView,UnityEditor");
                if (gvType == null) return;
                var gv = EditorWindow.GetWindow(gvType, false, null, false);
                if (gv == null) return;
                var prop = gvType.GetProperty("enterPlayModeBehavior", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                if (prop != null)
                {
                    var val = System.Enum.Parse(prop.PropertyType, "PlayMaximized");
                    prop.SetValue(gv, val);
                    return;
                }
                var legacy = gvType.GetProperty("maximizeOnPlay", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                legacy?.SetValue(gv, true);
            }
            catch (System.Exception e) { Debug.LogWarning("[Ringside] Could not set Play Maximized: " + e.Message); }
        }

        static void Run(int steps)
        {
            SetPlayMaximized();
            if (EditorApplication.isPlaying) { EditorApplication.isPlaying = false; }
            if (EditorApplication.isCompiling) { Debug.LogWarning("[Ringside] Scripts are compiling; try again in a moment."); return; }
            if (!System.IO.File.Exists(GameSceneMenu.ScenePath)) GameSceneMenu.Create();
            var active = EditorSceneManager.GetActiveScene();
            if (active.path != GameSceneMenu.ScenePath)
            {
                EditorSceneManager.SaveOpenScenes();
                EditorSceneManager.OpenScene(GameSceneMenu.ScenePath);
            }
            PlayerPrefs.SetInt(Ringside.UI.Autoplayer.FlagKey, 1);
            PlayerPrefs.SetInt(Ringside.UI.Autoplayer.StepsKey, steps);
            PlayerPrefs.Save();
            EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
        }
    }
}
