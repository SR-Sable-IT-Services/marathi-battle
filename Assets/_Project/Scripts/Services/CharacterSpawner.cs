using System.Threading.Tasks;
using GanimiKava.Content;
using GanimiKava.Core;
using UnityEngine;

namespace GanimiKava.Services
{
    /// <summary>Builds any unit's model and animations from its content entry.</summary>
    public sealed class CharacterSpawner
    {
        private readonly IAssetProvider assets;
        private readonly AnimationTuning tuning;

        public CharacterSpawner(IAssetProvider assets, AnimationTuning tuning)
        {
            this.assets = assets;
            this.tuning = tuning;
        }

        /// <summary>Returns null if the parent was destroyed while loading. Throws if a key has no asset.</summary>
        public async Task<CharacterAnimator> SpawnAsync(Unit unit, Transform parent)
        {
            var prefab = await assets.LoadAsync<GameObject>(unit.assetKey);
            var controller = await assets.LoadAsync<RuntimeAnimatorController>(unit.animationSetKey);
            if (parent == null) return null;

            var model = Object.Instantiate(prefab, parent, false);
            model.name = "Model";

            var animator = model.GetComponentInChildren<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;

            var driver = model.AddComponent<CharacterAnimator>();
            driver.Init(animator, tuning);
            return driver;
        }
    }
}
