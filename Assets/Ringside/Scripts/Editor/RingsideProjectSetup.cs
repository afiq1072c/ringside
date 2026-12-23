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
    ///  2. Creates the game scene Assets/Ringside/Scenes/Ringside.unity (GameRoot) and puts it FIRST in Build Settings
    ///     (same as Ringside > Create Game Scene). The old Main.unity scaffold scene is no longer created.
    ///  3. Adds the RINGSIDE_DOTWEEN scripting define if DOTween is imported (camera/UI tweens only).
    /// Runs automatically the first time the project opens (when Ringside.unity is missing),
    /// and can be re-run from the menu: Ringside > Run Project Setup.
    /// </summary>
    [InitializeOnLoad]
    public static class RingsideProjectSetup
    {
        const string SettingsDir = "Assets/Ringside/Settings";
        const string RendererPath = SettingsDir + "/Ringside2DRenderer.asset";
        const string PipelinePath = SettingsDir + "/RingsideURP.asset";
        const string ScenePath = GameSceneMenu.ScenePath;
        const string DotweenDefine = "RINGSIDE_DOTWEEN";

        static RingsideProjectSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (!File.Exists(ScenePath)) Run();
                else { SyncName(); SyncDotweenDefine(); }
            };
        }

        [MenuItem("Ringside/Run Project Setup")]
        public static void Run()
        {
            SetupUrp2D();
            CreateScene();
            SyncDotweenDefine();
            PlayerSettings.productName = Ringside.Career.GameTitle.Name;
            AssetDatabase.SaveAssets();
            Debug.Log("[Ringside] Project setup complete. " + ScenePath + " is open and first in Build Settings: press Play.");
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
            if (File.Exists(ScenePath))
            {
                // Make sure it's first in Build Settings even if it was created before.
                var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
                scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            GameSceneMenu.Create();
        }

        /// <summary>A project set up before the game was renamed takes the new name; the game then moves its saves.</summary>
        static void SyncName()
        {
            if (PlayerSettings.productName == Ringside.Career.GameTitle.Name) return;
            PlayerSettings.productName = Ringside.Career.GameTitle.Name;
            AssetDatabase.SaveAssets();
        }

        static void SyncDotweenDefine()
        {
            bool hasDotween = Type.GetType("DG.Tweening.DOTween, DOTween") != null;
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
