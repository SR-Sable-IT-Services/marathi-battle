using System.Collections.Generic;
using System.Threading.Tasks;

namespace GanimiKava.Core
{
    /// <summary>Where content JSON comes from. Local now, remote later.</summary>
    public interface IContentSource
    {
        /// <param name="relativePath">Path under the content root, with forward slashes.</param>
        Task<string> ReadTextAsync(string relativePath);
    }

    public interface IRemoteConfig
    {
        float GetFloat(string key, float fallback);
        bool GetBool(string key, bool fallback);
        string GetString(string key, string fallback);
    }

    public interface IAnalytics
    {
        void Log(string eventName, IReadOnlyDictionary<string, object> parameters = null);
    }

    public interface IAdService
    {
        bool IsRewardedReady { get; }
        Task<bool> ShowRewardedAsync(string placement);
        void ShowInterstitial(string placement);
        void SetBannerVisible(bool visible);
    }

    /// <summary>Cloud copy of the save. Unused in v1.</summary>
    public interface ISaveSync
    {
        Task<string> PullAsync();
        Task PushAsync(string saveJson);
    }

    public interface IAssetProvider
    {
        Task<T> LoadAsync<T>(string key) where T : class;
        /// <summary>Whether a key has been registered, for assets that are optional.</summary>
        Task<bool> ExistsAsync(string key);
        void Release(object asset);
    }
}
