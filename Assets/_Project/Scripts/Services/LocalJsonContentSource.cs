using System.IO;
using System.Threading.Tasks;
using GanimiKava.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace GanimiKava.Services
{
    /// <summary>Reads the JSON shipped in StreamingAssets. On Android it is inside the APK, so File APIs cannot be used.</summary>
    public sealed class LocalJsonContentSource : IContentSource
    {
        private readonly string root = Application.streamingAssetsPath + "/content/";

        public Task<string> ReadTextAsync(string relativePath)
        {
            var path = root + relativePath;
            var url = path.Contains("://") ? path : new System.Uri(path).AbsoluteUri;
            var request = UnityWebRequest.Get(url);
            var completion = new TaskCompletionSource<string>();

            request.SendWebRequest().completed += _ =>
            {
                if (request.result == UnityWebRequest.Result.Success) completion.SetResult(request.downloadHandler.text);
                else completion.SetException(new IOException($"{request.error} ({url})"));
                request.Dispose();
            };

            return completion.Task;
        }
    }
}
