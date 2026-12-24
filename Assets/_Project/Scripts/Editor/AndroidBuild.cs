using System.IO;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace GanimiKava.EditorTools
{
    public static class AndroidBuild
    {
        private const string OutputPath = "Builds/GanimiKava.apk";

        [MenuItem("Ganimi Kava/Build/Android APK")]
        public static void BuildApk() => Build(BuildOptions.None);

        /// <summary>Shows the frame rate on screen and allows the Profiler to connect.</summary>
        [MenuItem("Ganimi Kava/Build/Android APK (development)")]
        public static void BuildDevelopmentApk() => Build(BuildOptions.Development);

        private static void Build(BuildOptions options)
        {
            ProjectSetup.Run();
            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
            EditorUserBuildSettings.buildAppBundle = false;

            AddressableAssetSettings.BuildPlayerContent(out var addressables);
            if (!string.IsNullOrEmpty(addressables.Error))
            {
                Debug.LogError($"[Ganimi Kava] Addressables build failed: {addressables.Error}");
                return;
            }

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.BootScenePath },
                locationPathName = OutputPath,
                options = options,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android
            });

            if (report.summary.result == BuildResult.Succeeded)
                Debug.Log($"[Ganimi Kava] APK built: {Path.GetFullPath(OutputPath)}");
            else
                Debug.LogError($"[Ganimi Kava] Build {report.summary.result}: {report.summary.totalErrors} error(s).");
        }
    }
}
