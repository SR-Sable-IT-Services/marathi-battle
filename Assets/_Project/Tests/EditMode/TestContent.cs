using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using GanimiKava.Content;
using GanimiKava.Core;

namespace GanimiKava.Tests
{
    /// <summary>The shipped content, held in memory so a test can break one thing and reload.</summary>
    internal sealed class TestContent : IContentSource
    {
        private readonly Dictionary<string, string> overrides = new Dictionary<string, string>();
        private readonly string root = FindRoot();

        public string Read(string path) =>
            overrides.TryGetValue(path, out var text) ? text : File.ReadAllText(Path.Combine(root, path));

        public void Set(string path, string text) => overrides[path] = text;

        public void Replace(string path, string find, string replacement)
        {
            var text = Read(path);
            NUnit.Framework.StringAssert.Contains(find, text);
            var at = text.IndexOf(find, System.StringComparison.Ordinal);
            Set(path, text.Substring(0, at) + replacement + text.Substring(at + find.Length));
        }

        public Task<string> ReadTextAsync(string relativePath) => Task.FromResult(Read(relativePath));

        public ContentLoadResult Load() => new ContentLoader(this).LoadAsync().GetAwaiter().GetResult();

        private static string FindRoot()
        {
            for (var folder = new DirectoryInfo(Directory.GetCurrentDirectory()); folder != null; folder = folder.Parent)
            {
                var candidate = Path.Combine(folder.FullName, "Assets", "StreamingAssets", "content");
                if (Directory.Exists(candidate)) return candidate;
            }
            throw new DirectoryNotFoundException("Assets/StreamingAssets/content not found.");
        }
    }
}
