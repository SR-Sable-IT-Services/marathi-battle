using System;
using System.Threading.Tasks;
using GanimiKava.Core;
using UnityEngine.AddressableAssets;

namespace GanimiKava.Services
{
    public sealed class AddressableAssetProvider : IAssetProvider
    {
        public async Task<T> LoadAsync<T>(string key) where T : class
        {
            var handle = Addressables.LoadAssetAsync<T>(key);
            var asset = await handle.Task;
            if (asset != null) return asset;

            Addressables.Release(handle);
            throw new InvalidOperationException($"No addressable asset for key '{key}'.");
        }

        public void Release(object asset) => Addressables.Release(asset);
    }
}
