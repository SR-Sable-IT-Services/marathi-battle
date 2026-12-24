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

        private readonly ContentRegistry content;

        public CharacterSpawner(IAssetProvider assets, AnimationTuning tuning, ContentRegistry content)
        {
            this.content = content;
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

            var figure = model.GetComponent<FigureBody>();
            if (figure != null)
            {
                figure.Build(unit, FirstWeapon(content, unit), tuning.figure);
                var posed = model.AddComponent<CharacterAnimator>();
                posed.Init(figure);
                return posed;
            }

            var animator = model.GetComponentInChildren<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;

            var driver = model.AddComponent<CharacterAnimator>();
            driver.Init(animator, tuning);
            return driver;
        }

        public static Weapon FirstWeapon(ContentRegistry content, Unit unit) =>
            unit.weaponIds.Count > 0 ? content.Weapons[unit.weaponIds[0]] : null;
    }
}
