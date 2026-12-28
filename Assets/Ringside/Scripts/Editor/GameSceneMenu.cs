using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Ringside.EditorTools
{
    /// <summary>
    /// Ringside > Create Game Scene: builds and saves Assets/Ringside/Scenes/Ringside.unity (camera, global 2D light,
    /// one GameRoot) and puts it FIRST in Build Settings. Press Play: title screen → new career → tutorial match → locker room.
    /// </summary>
    public static class GameSceneMenu
    {
        public const string ScenePath = "Assets/Ringside/Scenes/Ringside.unity";

        [MenuItem("Ringside/Create Game Scene", priority = 0)]
        public static void CreateFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Create();
            Debug.Log("[Ringside] Created " + ScenePath + " (first in Build Settings). Press Play.");
        }

        /// <summary>Builds and saves the game scene (no prompts), leaves it open.</summary>
        public static void Create()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = Balance.CameraOrthoSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.16f, 0.12f, 0.22f);
            camGo.transform.position = new Vector3(0, 0, -10);
            camGo.AddComponent<AudioListener>();

            var lightGo = new GameObject("Global Light 2D");
            var light = lightGo.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;

            var root = new GameObject("Ringside");
            root.AddComponent<Ringside.UI.GameRoot>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AutoplayMenu.SetPlayMaximized();
        }

        [MenuItem("Ringside/Open Game Scene", priority = 1)]
        public static void Open()
        {
            if (!File.Exists(ScenePath)) { CreateFromMenu(); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }
    }
}
