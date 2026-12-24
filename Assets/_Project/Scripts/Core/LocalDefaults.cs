using System.Threading.Tasks;

namespace GanimiKava.Core
{
    public sealed class DefaultRemoteConfig : IRemoteConfig
    {
        public float GetFloat(string key, float fallback) => fallback;
        public bool GetBool(string key, bool fallback) => fallback;
        public string GetString(string key, string fallback) => fallback;
    }

    public sealed class NoAdService : IAdService
    {
        public bool IsRewardedReady => false;
        public Task<bool> ShowRewardedAsync(string placement) => Task.FromResult(false);
        public void ShowInterstitial(string placement) { }
        public void SetBannerVisible(bool visible) { }
    }

    public sealed class NoSaveSync : ISaveSync
    {
        public Task<string> PullAsync() => Task.FromResult<string>(null);
        public Task PushAsync(string saveJson) => Task.CompletedTask;
    }
}
