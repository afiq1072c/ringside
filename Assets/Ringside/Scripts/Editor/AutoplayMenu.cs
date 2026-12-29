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

        // Set while a remote run is in play mode, so it keeps going with another window in front.
        const string BackgroundKey = "Ringside.BackgroundRun";
        const string OldModeKey = "Ringside.OldInteractionMode";

        static AutoplayMenu()
        {
            EditorApplication.update += Poll;
            EditorApplication.update += KeepTicking;
            EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.EnteredEditMode) EndBackgroundRun(); };
        }

        static void KeepTicking()
        {
            if (!SessionState.GetBool(BackgroundKey, false) || !EditorApplication.isPlaying) return;
            Application.runInBackground = true; // this play session only; the player setting is untouched
            EditorApplication.QueuePlayerLoopUpdate();
        }

        /// <summary>The editor throttles itself when unfocused; turn that off (an editor preference) for the run.</summary>
        static void BeginBackgroundRun()
        {
            if (!SessionState.GetBool(BackgroundKey, false)) SessionState.SetInt(OldModeKey, EditorPrefs.GetInt("InteractionMode", 0));
            SessionState.SetBool(BackgroundKey, true);
            SetInteractionMode(1); // No Throttling
            Debug.Log("[Ringside] background run; editor focused: " + UnityEditorInternal.InternalEditorUtility.isApplicationActive);
        }

        static void EndBackgroundRun()
        {
            if (!SessionState.GetBool(BackgroundKey, false) || SessionState.GetBool(StartingKey, false)) return;
            SessionState.SetBool(BackgroundKey, false);
            SetInteractionMode(SessionState.GetInt(OldModeKey, 0));
        }

        const string StartingKey = "Ringside.BackgroundStarting";

        static void SetInteractionMode(int mode)
        {
            EditorPrefs.SetInt("InteractionMode", mode);
            var apply = typeof(EditorApplication).GetMethod("UpdateInteractionModeSettings",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            apply?.Invoke(null, null);
        }

        /// <summary>"res 1280x720": pick that fixed size in the Game view (added to the list if it isn't there).</summary>
        static void SetGameViewSize(string size)
        {
            var wh = size.Split('x');
            if (wh.Length != 2 || !int.TryParse(wh[0], out int w) || !int.TryParse(wh[1], out int h)) { Debug.LogWarning("[Ringside] res wants WIDTHxHEIGHT"); return; }
            try
            {
                const System.Reflection.BindingFlags Any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static |
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.FlattenHierarchy;
                var asm = typeof(EditorWindow).Assembly;
                var sizes = asm.GetType("UnityEditor.GameViewSizes");
                var instance = sizes.GetProperty("instance", Any).GetValue(null);
                var group = sizes.GetProperty("currentGroup", Any).GetValue(instance);
                var gt = group.GetType();
                int total = (int)gt.GetMethod("GetTotalCount", Any).Invoke(group, null);
                var get = gt.GetMethod("GetGameViewSize", Any);
                var sizeType = asm.GetType("UnityEditor.GameViewSize");
                var kind = asm.GetType("UnityEditor.GameViewSizeType");
                var fixedKind = System.Enum.Parse(kind, "FixedResolution");
                int index = -1;
                for (int i = 0; i < total && index < 0; i++)
                {
                    var g = get.Invoke(group, new object[] { i });
                    if ((int)sizeType.GetProperty("width", Any).GetValue(g) == w && (int)sizeType.GetProperty("height", Any).GetValue(g) == h &&
                        sizeType.GetProperty("sizeType", Any).GetValue(g).Equals(fixedKind)) index = i;
                }
                if (index < 0)
                {
                    var made = System.Activator.CreateInstance(sizeType, new[] { fixedKind, w, h, "Ringside " + size });
                    gt.GetMethod("AddCustomSize", Any).Invoke(group, new[] { made });
                    index = total;
                }
                var viewType = asm.GetType("UnityEditor.GameView");
                var view = EditorWindow.GetWindow(viewType, false, null, false);
                viewType.GetProperty("selectedSizeIndex", Any).SetValue(view, index);
                view.Repaint();
                Debug.Log("[Ringside] game view size " + size);
            }
            catch (System.Exception e) { Debug.LogWarning("[Ringside] could not set the game view size: " + e.Message); }
        }

        /// <summary>Copies the career saves beside the project before a playtest starts new careers.</summary>
        static void BackupSaves()
        {
            string from = System.IO.Path.Combine(Application.persistentDataPath, "Ringside", "saves");
            string to = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "ringside-save-backup", System.DateTime.Now.ToString("yyyyMMdd-HHmmss")));
            if (!System.IO.Directory.Exists(from)) { Debug.Log("[Ringside] no saves to back up at " + from); return; }
            System.IO.Directory.CreateDirectory(to);
            int n = 0;
            foreach (var f in System.IO.Directory.GetFiles(from)) { System.IO.File.Copy(f, System.IO.Path.Combine(to, System.IO.Path.GetFileName(f)), true); n++; }
            Debug.Log("[Ringside] backed up " + n + " save files to " + to);
        }

        static void StartPlaying()
        {
            SessionState.SetBool(StartingKey, false);
            Application.runInBackground = true;
            EditorApplication.isPlaying = true;
        }

        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < _next) return;
            _next = EditorApplication.timeSinceStartup + 1.0;
            if (!System.IO.File.Exists(CmdPath)) return;
            string cmd;
            try { cmd = System.IO.File.ReadAllText(CmdPath).Trim(); System.IO.File.Delete(CmdPath); }
            catch (System.Exception) { return; }
            Debug.Log("[Ringside] remote command: " + cmd);
            foreach (var line in cmd.Split('\n'))
            {
                if (line.Trim().Length > 0) Execute(line.Trim());
            }
        }

        static void Execute(string cmd)
        {
            var parts = cmd.Split(' ');
            switch (parts[0])
            {
                case "res": SetGameViewSize(parts.Length > 1 ? parts[1] : ""); break;
                case "click": case "advance": case "key": case "hold": case "walk": case "page": case "use": case "list": case "burst": case "timescale": case "fps": case "weeks": case "money": case "fall": case "match": case "scene":
                    if (EditorApplication.isPlaying) Ringside.UI.QaHook.Do(cmd);
                    else Debug.LogWarning("[Ringside] not in play mode: " + cmd);
                    break;
                case "profile": // "profile SECONDS": what the slow frames spend their time on, in Temp/ringside-slow.txt
                    if (EditorApplication.isPlaying) SlowFrames.Begin(parts.Length > 1 && float.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var secs) ? secs : 60f);
                    else Debug.LogWarning("[Ringside] not in play mode: " + cmd);
                    break;
                case "refresh": Refresh(); UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation(); break;
                case "build": BuildMenu.BuildTo(parts.Length > 1 ? parts[1] : "Windows", parts.Length > 2 && parts[2] == "unlinked"); break; // "unlinked": without the Unity Cloud project's id
                case "run-build": // "run-build [FOLDER] [test|safe]": start a built game, its log where the hook can read it; "test" times it and quits, "safe" plays on as usual; both away from the real careers
                    System.Diagnostics.Process.Start(System.IO.Path.GetFullPath("Builds/" + (parts.Length > 1 ? parts[1] : "Windows") + "/Red Boots.exe"),
                        (parts.Length <= 2 ? "" : parts[2] == "test" ? Ringside.UI.TestRun.Flag + " " : parts[2] == "safe" ? Ringside.UI.TestRun.SavesFlag + " " : "") + "-logFile \"" + System.IO.Path.GetFullPath("Temp/redboots-player.log") + "\"");
                    break;
                case "stop": Stop(); break;
                case "remote": PlayerPrefs.SetInt(Ringside.UI.Autoplayer.RemoteKey, 1); Run(10); break;
                case "backup-saves": BackupSaves(); break;
                case "autoplay": PlayerPrefs.SetInt(Ringside.UI.Autoplayer.RemoteKey, 0); PlayerPrefs.SetInt(Ringside.UI.Autoplayer.WatchKey, 0); Run(parts.Length > 1 && int.TryParse(parts[1], out var n) ? n : 90); break;
                case "autoplay-watch": PlayerPrefs.SetInt(Ringside.UI.Autoplayer.RemoteKey, 0); PlayerPrefs.SetInt(Ringside.UI.Autoplayer.WatchKey, 1); Run(parts.Length > 1 && int.TryParse(parts[1], out var w) ? w : 120); break;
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
            PlayerPrefs.SetInt(Ringside.UI.Autoplayer.RemoteKey, 0);
            OpenGameScene();
            SetPlayMaximized();
            SessionState.SetBool(StartingKey, true);
            BeginBackgroundRun();
            StartPlaying();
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
            // StartingKey stops a run that is only now leaving play mode from undoing the background settings.
            SessionState.SetBool(StartingKey, true);
            BeginBackgroundRun();
            if (EditorApplication.isPlaying) EditorApplication.delayCall += StartPlaying; else StartPlaying();
        }
    }
}
