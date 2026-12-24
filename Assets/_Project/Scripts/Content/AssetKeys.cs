using System.Collections.Generic;
using System.Linq;

namespace GanimiKava.Content
{
    public enum AssetKind { Character, AnimationSet, Weapon, Trap, Terrain, Environment }

    public readonly struct AssetReference
    {
        public readonly string Key;
        public readonly AssetKind Kind;

        public AssetReference(string key, AssetKind kind)
        {
            Key = key;
            Kind = kind;
        }
    }

    public static class AssetKeys
    {
        /// <summary>Every asset the content asks for, once each.</summary>
        public static List<AssetReference> Collect(ContentRegistry content)
        {
            var all = content.Units.Values.Select(u => (u.assetKey, AssetKind.Character))
                .Concat(content.Units.Values.Select(u => (u.animationSetKey, AssetKind.AnimationSet)))
                .Concat(content.Weapons.Values.Select(w => (w.assetKey, AssetKind.Weapon)))
                .Concat(content.Traps.Values.Select(t => (t.assetKey, AssetKind.Trap)))
                .Concat(content.Conditions.Values.Select(c => (c.environmentAssetKey, AssetKind.Environment)))
                .Concat(content.Levels.Values.SelectMany(l => l.terrain).Select(p => (p.assetKey, AssetKind.Terrain)));

            return all.Where(x => x.Item1 != null).Distinct()
                .Select(x => new AssetReference(x.Item1, x.Item2)).ToList();
        }
    }
}
