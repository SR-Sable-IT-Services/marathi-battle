using System.Collections.Generic;
using System.Linq;
using GanimiKava.Content;
using NUnit.Framework;
using UnityEditor.AddressableAssets;

namespace GanimiKava.Tests
{
    /// <summary>Unity only. Run "Ganimi Kava > Setup > Run Project Setup" first.</summary>
    public class AddressablesTests
    {
        [Test]
        public void EveryAssetKeyInContentIsAddressable()
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            Assert.IsNotNull(settings, "Addressables is not set up");

            var addresses = new HashSet<string>(settings.groups.Where(g => g != null).SelectMany(g => g.entries).Select(e => e.address));
            var missing = AssetKeys.Collect(new TestContent().Load().Registry).Where(r => !addresses.Contains(r.Key))
                .Select(r => r.Key).ToList();
            Assert.IsEmpty(missing, string.Join(", ", missing));
        }
    }
}
