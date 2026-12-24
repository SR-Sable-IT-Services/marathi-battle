using System.IO;
using System.Threading.Tasks;
using GanimiKava.Content;
using GanimiKava.Core;
using UnityEditor;
using UnityEngine;

namespace GanimiKava.EditorTools
{
    public static class ContentMenu
    {
        private sealed class FileSource : IContentSource
        {
            public Task<string> ReadTextAsync(string relativePath) =>
                Task.FromResult(File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "content", relativePath)));
        }

        private const string DifficultyFolder = "Assets/_Project/Data/Difficulty";

        [MenuItem("Ganimi Kava/Content/Validate")]
        public static void Validate()
        {
            if (Load() != null) Debug.Log("[content] All content is valid.");
        }

        [MenuItem("Ganimi Kava/Content/Mirror Difficulty Assets")]
        public static void MirrorDifficulty()
        {
            var content = Load();
            if (content == null) return;

            Directory.CreateDirectory(DifficultyFolder);
            AssetDatabase.Refresh();
            foreach (var profile in content.Difficulties.Values)
            {
                var path = $"{DifficultyFolder}/{profile.id}.asset";
                var asset = AssetDatabase.LoadAssetAtPath<DifficultyProfileAsset>(path);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<DifficultyProfileAsset>();
                    AssetDatabase.CreateAsset(asset, path);
                }
                asset.profile = profile;
                EditorUtility.SetDirty(asset);
            }
            AssetDatabase.SaveAssets();
        }

        internal static ContentRegistry Load()
        {
            var result = new ContentLoader(new FileSource()).LoadAsync().GetAwaiter().GetResult();
            foreach (var error in result.Errors) Debug.LogError($"[content] {error}");
            return result.Registry;
        }
    }
}
