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

        [MenuItem("Ganimi Kava/Content/Validate")]
        public static void Validate()
        {
            var result = new ContentLoader(new FileSource()).LoadAsync().GetAwaiter().GetResult();
            foreach (var error in result.Errors) Debug.LogError($"[content] {error}");
            if (result.Success) Debug.Log("[content] All content is valid.");
        }
    }
}
