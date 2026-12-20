using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ringside.EditorTools
{
    /// <summary>Ringside > Create Match Sandbox Scene: builds and saves Assets/Ringside/Scenes/MatchSandbox.unity (camera + MatchSandbox), opens it. Press Play to watch a match.</summary>
    public static class MatchSandboxSceneMenu
    {
        const string ScenePath = "Assets/Ringside/Scenes/MatchSandbox.unity";

        [MenuItem("Ringside/Create Match Sandbox Scene")]
        public static void Create()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = Balance.CameraOrthoSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.10f, 0.18f);
            camGo.transform.position = new Vector3(0, 0, -10);
            camGo.AddComponent<AudioListener>();

            var sandbox = new GameObject("MatchSandbox");
            sandbox.AddComponent<Ringside.Presentation.MatchSandbox>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = EditorBuildSettings.scenes.ToList();
            if (!scenes.Any(s => s.path == ScenePath))
            {
                scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }
            Debug.Log("[Ringside] Created " + ScenePath + ". Press Play to watch a match (keys: 1/2/4 speed, S skip, P fire up, F finish, C counter, W work the part, T stance, R replay, H highlights, N/G new match).");
        }

        [MenuItem("Ringside/Open Match Sandbox Scene")]
        public static void Open()
        {
            if (!File.Exists(ScenePath)) { Create(); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }
    }
}
