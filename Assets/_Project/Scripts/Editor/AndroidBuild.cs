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

        /// <summary>For the build server: writes where it is asked to and reports failure in the exit code.</summary>
        public static void BuildForCi()
        {
            var args = System.Environment.GetCommandLineArgs();
            var at = System.Array.IndexOf(args, "-customBuildPath");
            var path = at >= 0 && at + 1 < args.Length ? args[at + 1] : OutputPath;
            EditorApplication.Exit(Build(BuildOptions.Development, path) ? 0 : 1);
        }

        private static bool Build(BuildOptions options, string outputPath = OutputPath)
        {
            ProjectSetup.Run();
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
            EditorUserBuildSettings.buildAppBundle = false;

            AddressableAssetSettings.BuildPlayerContent(out var addressables);
            if (!string.IsNullOrEmpty(addressables.Error))
            {
                Debug.LogError($"[Ganimi Kava] Addressables build failed: {addressables.Error}");
                return false;
            }

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.BootScenePath },
                locationPathName = outputPath,
                options = options,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android
            });

            var built = report.summary.result == BuildResult.Succeeded;
            if (built) Debug.Log($"[Ganimi Kava] APK built: {Path.GetFullPath(outputPath)}");
            else Debug.LogError($"[Ganimi Kava] Build {report.summary.result}: {report.summary.totalErrors} error(s).");
            return built;
        }
    }
}
