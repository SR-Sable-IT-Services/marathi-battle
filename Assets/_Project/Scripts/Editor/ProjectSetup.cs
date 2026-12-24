using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GanimiKava.EditorTools
{
    /// <summary>One-click project configuration. Safe to run more than once.</summary>
    public static class ProjectSetup
    {
        public const string RenderingFolder = "Assets/_Project/Data/Rendering";
        public const string PipelinePath = RenderingFolder + "/URP_Mobile.asset";
        public const string RendererPath = RenderingFolder + "/URP_Mobile_Renderer.asset";
        public const string BootScenePath = "Assets/_Project/Scenes/Boot.unity";
        public const string ApplicationId = "com.quantumstackapps.ganimikava";

        [MenuItem("Ganimi Kava/Setup/Run Project Setup")]
        public static void Run()
        {
            ApplyPlayerSettings();
            CreatePipeline();
            CreateBootScene();
            CharacterSetup.Run();
            AssetDatabase.SaveAssets();
            Debug.Log("[Ganimi Kava] Project setup finished. Restart the editor once so the input setting applies.");
        }

        private static void ApplyPlayerSettings()
        {
            var android = NamedBuildTarget.Android;

            PlayerSettings.companyName = "Quantum Stack Apps";
            PlayerSettings.productName = "Ganimi Kava";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetApplicationIdentifier(android, ApplicationId);
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            // Both ABIs: arm64-only builds do not run on 32-bit phones.
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            UseNewInputSystem();
            UseAdvancedText();
        }

        // Needed for Devanagari shaping. The setting has no public API in this Unity version.
        private static void UseAdvancedText()
        {
            var property = System.Type.GetType("UnityEditor.UIElements.UIToolkitProjectSettings, UnityEditor.UIElementsModule")
                ?.GetProperty("enableAdvancedText",
                    BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (property == null)
                Debug.LogWarning("[Ganimi Kava] Turn on Project Settings > UI Toolkit > Enable Advanced Text Generator.");
            else property.SetValue(null, true);
        }

        // There is no public API for "Active Input Handling"; 1 = Input System package only.
        private static void UseNewInputSystem()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets.Length == 0) return;

            var settings = new SerializedObject(assets[0]);
            var handler = settings.FindProperty("activeInputHandler");
            if (handler == null)
            {
                Debug.LogWarning("[Ganimi Kava] Set Project Settings > Player > Active Input Handling to 'Input System Package'.");
                return;
            }

            handler.intValue = 1;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreatePipeline()
        {
            Directory.CreateDirectory(RenderingFolder);
            AssetDatabase.Refresh();

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, RendererPath);

                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                pipeline.supportsHDR = false;
                pipeline.msaaSampleCount = 2;
                pipeline.shadowDistance = 40f;
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;

            var current = QualitySettings.GetQualityLevel();
            for (var i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(current, true);
        }

        private static void CreateBootScene()
        {
            if (!File.Exists(BootScenePath))
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

                var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, BootScenePath);
            }

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(BootScenePath, true) };
        }
    }
}
