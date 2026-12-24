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
        public static void BuildApk()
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
