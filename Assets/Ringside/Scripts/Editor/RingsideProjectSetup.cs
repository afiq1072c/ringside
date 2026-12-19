using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ringside.EditorTools
{
    /// <summary>
    /// One-time project setup so the repo needs no hand-authored binary assets:
    ///  1. Creates a URP asset with the 2D Renderer and assigns it (Graphics + Quality).
    ///  2. Creates the placeholder scene Assets/Ringside/Scenes/Main.unity and adds it to Build Settings.
    ///  3. Adds the RINGSIDE_DOTWEEN scripting define if DOTween is imported (camera/UI tweens only).
    /// Runs automatically the first time the project opens (when Main.unity is missing),
    /// and can be re-run from the menu: Ringside > Run Project Setup.
    /// </summary>
    [InitializeOnLoad]
    public static class RingsideProjectSetup
    {
        const string SettingsDir = "Assets/Ringside/Settings";
        const string RendererPath = SettingsDir + "/Ringside2DRenderer.asset";
        const string PipelinePath = SettingsDir + "/RingsideURP.asset";
        const string ScenePath = "Assets/Ringside/Scenes/Main.unity";
        const string DotweenDefine = "RINGSIDE_DOTWEEN";

        static RingsideProjectSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(ScenePath)) Run();
                else SyncDotweenDefine();
            };
        }

        [MenuItem("Ringside/Run Project Setup")]
        public static void Run()
        {
            SetupUrp2D();
            CreateScene();
            SyncDotweenDefine();
            PlayerSettings.productName = "Ringside";
            AssetDatabase.SaveAssets();
            Debug.Log("[Ringside] Project setup complete. Open Assets/Ringside/Scenes/Main.unity and press Play.");
        }

        static void SetupUrp2D()
        {
            if (GraphicsSettings.defaultRenderPipeline != null)
            {
                Debug.Log("[Ringside] A render pipeline is already assigned; leaving it as is.");
                return;
            }
            try
            {
                Directory.CreateDirectory(SettingsDir);
                var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
                if (pipeline == null)
                {
                    var renderer = ScriptableObject.CreateInstance<Renderer2DData>();
                    AssetDatabase.CreateAsset(renderer, RendererPath);
                    pipeline = UniversalRenderPipelineAsset.Create(renderer);
                    AssetDatabase.CreateAsset(pipeline, PipelinePath);
                }
                GraphicsSettings.defaultRenderPipeline = pipeline;
                for (int i = 0; i < QualitySettings.names.Length; i++)
                {
                    QualitySettings.SetQualityLevel(i, false);
                    QualitySettings.renderPipeline = pipeline;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Ringside] Automatic URP 2D setup failed (" + e.Message + "). Manual fallback: " +
                    "Assets > Create > Rendering > URP Asset (with 2D Renderer), then assign it in " +
                    "Project Settings > Graphics and Project Settings > Quality. The placeholder scene still runs without it.");
            }
        }

        static void CreateScene()
        {
            if (File.Exists(ScenePath)) return;
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.10f, 0.18f);
            camGo.transform.position = new Vector3(0, 0, -10);

            var lightGo = new GameObject("Global Light 2D");
            var light = lightGo.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;

            var boot = new GameObject("ScaffoldBootstrap");
            boot.AddComponent<Ringside.Presentation.ScaffoldBootstrap>();
            boot.AddComponent<Ringside.UI.SimSmokeTest>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        static void SyncDotweenDefine()
        {
            bool hasDotween = AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "DOTween");
            var target = NamedBuildTarget.Standalone;
            var defines = PlayerSettings.GetScriptingDefineSymbols(target)
                .Split(';').Where(d => d.Length > 0).ToList();
            bool has = defines.Contains(DotweenDefine);
            if (hasDotween == has) return;
            if (hasDotween) defines.Add(DotweenDefine); else defines.Remove(DotweenDefine);
            PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", defines));
            Debug.Log("[Ringside] " + (hasDotween ? "DOTween detected, added " : "DOTween not found, removed ") + DotweenDefine);
        }
    }
}
