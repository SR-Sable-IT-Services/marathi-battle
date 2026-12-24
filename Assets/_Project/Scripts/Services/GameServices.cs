using GanimiKava.Content;
using GanimiKava.Core;
using GanimiKava.Meta;

namespace GanimiKava.Services
{
    /// <summary>The one place that picks implementations. Swap them here when the backend arrives.</summary>
    public sealed class GameServices
    {
        public IContentSource ContentSource = new LocalJsonContentSource();
        public IRemoteConfig RemoteConfig = new DefaultRemoteConfig();
        public IAnalytics Analytics = new DebugLogAnalytics();
        public IAdService Ads = new NoAdService();
        public ISaveSync SaveSync = new NoSaveSync();
        public IAssetProvider Assets = new AddressableAssetProvider();

        public ContentRegistry Content;
        public SaveManager Save;
    }
}
