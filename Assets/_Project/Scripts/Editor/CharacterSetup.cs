using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GanimiKava.Content;
using GanimiKava.Services;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.Animations;
using UnityEngine;

namespace GanimiKava.EditorTools
{
    /// <summary>
    /// Creates the shared Animator, one override controller per animation set, a placeholder for every asset key
    /// without real art, and the Addressables entries. Safe to run again after adding art or content.
    ///
    /// Real art, by convention:
    ///   Art/Keys/{assetKey}.prefab or .fbx        replaces that key's placeholder
    ///   Art/Animations/{set name}/{slot}.fbx      fills one animation of anims/{set name}
    ///   Audio/{sound id}.wav, .ogg or .mp3        replaces that sound of feedback.json
    /// </summary>
    public static class CharacterSetup
    {
        private const string Root = "Assets/_Project";
        private const string RealArt = Root + "/Art/Keys/";
        private const string Animations = Root + "/Art/Animations/";
        private const string Placeholders = Root + "/Prefabs/Placeholders/";
        private const string AnimationData = Root + "/Data/Animation/";
        private const string Materials = Root + "/Data/Materials/";
        private const string BaseControllerPath = AnimationData + "Character.controller";

        public static readonly string[] Slots = { "idle", "walk", "run", "sprint", "crouch_idle", "crouch_walk", "dodge",
            "attack_1", "attack_2", "attack_3", "attack_4", "shoot", "hit", "death" };

        [MenuItem("Ganimi Kava/Content/Build Characters and Addressables")]
        public static void Run()
        {
            var content = ContentMenu.Load();
            if (content == null) return;

            var baseClips = Slots.ToDictionary(slot => slot, PlaceholderClip);
            var controller = BuildController(content.Animation, baseClips);
            var settings = AddressableAssetSettingsDefaultObject.GetSettings(true);
            var references = AssetKeys.Collect(content);

            foreach (var reference in references)
            {
                var path = reference.Kind == AssetKind.AnimationSet
                    ? OverrideController(reference.Key, controller, baseClips)
                    : RealAsset(reference.Key) ?? Placeholder(reference, content);
                Register(settings, path, reference.Key, reference.Kind.ToString());
            }

            foreach (var sound in content.Feedback.sounds)
                foreach (var extension in new[] { ".wav", ".ogg", ".mp3" })
                {
                    var file = Root + "/Audio/" + sound.id + extension;
                    if (File.Exists(file)) Register(settings, file, "audio/" + sound.id, "Audio");
                }

            settings.SetDirty(AddressableAssetSettings.ModificationEvent.BatchModification, null, true);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Ganimi Kava] {references.Count} asset keys are registered in Addressables.");
        }

        private static void Register(AddressableAssetSettings settings, string path, string key, string groupName)
        {
            var group = settings.FindGroup(groupName) ?? settings.CreateGroup(groupName, false, false, false, null,
                typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
            var entry = settings.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(path), group);
            entry.SetAddress(key);
        }

        private static string RealAsset(string key)
        {
            foreach (var extension in new[] { ".prefab", ".fbx" })
                if (File.Exists(RealArt + key + extension)) return RealArt + key + extension;
            return null;
        }

        private static AnimationClip PlaceholderClip(string slot)
        {
            var path = AnimationData + "Clips/" + slot + ".anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip != null) return clip;

            EnsureFolder(path);
            clip = new AnimationClip { name = slot };
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        // Rebuilt every time so blend points always match animation.json.
        private static AnimatorController BuildController(AnimationTuning tuning, Dictionary<string, AnimationClip> clips)
        {
            EnsureFolder(BaseControllerPath);
            AssetDatabase.DeleteAsset(BaseControllerPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(BaseControllerPath);
            controller.AddParameter(CharacterAnimator.Speed, AnimatorControllerParameterType.Float);
            controller.AddParameter(CharacterAnimator.Crouch, AnimatorControllerParameterType.Bool);
            controller.AddParameter(CharacterAnimator.Dodge, AnimatorControllerParameterType.Trigger);

            var standing = controller.CreateBlendTreeInController("Locomotion", out BlendTree walkTree);
            walkTree.blendParameter = CharacterAnimator.Speed;
            walkTree.useAutomaticThresholds = false;
            walkTree.AddChild(clips["idle"], 0f);
            walkTree.AddChild(clips["walk"], tuning.walkBlend);
            walkTree.AddChild(clips["run"], tuning.runBlend);
            walkTree.AddChild(clips["sprint"], tuning.sprintBlend);

            var crouching = controller.CreateBlendTreeInController("Crouching", out BlendTree crouchTree);
            crouchTree.blendParameter = CharacterAnimator.Speed;
            crouchTree.useAutomaticThresholds = false;
            crouchTree.AddChild(clips["crouch_idle"], 0f);
            crouchTree.AddChild(clips["crouch_walk"], tuning.crouchWalkBlend);

            controller.AddParameter(CharacterAnimator.Attack, AnimatorControllerParameterType.Trigger);
            controller.AddParameter(CharacterAnimator.ComboStep, AnimatorControllerParameterType.Int);
            controller.AddParameter(CharacterAnimator.Shoot, AnimatorControllerParameterType.Trigger);
            controller.AddParameter(CharacterAnimator.Hit, AnimatorControllerParameterType.Trigger);
            controller.AddParameter(CharacterAnimator.Fallen, AnimatorControllerParameterType.Bool);

            var machine = controller.layers[0].stateMachine;
            machine.defaultState = standing;
            Switch(standing.AddTransition(crouching), AnimatorConditionMode.If, CharacterAnimator.Crouch, tuning);
            Switch(crouching.AddTransition(standing), AnimatorConditionMode.IfNot, CharacterAnimator.Crouch, tuning);

            var dodge = machine.AddState("Dodge");
            dodge.motion = clips["dodge"];
            Switch(machine.AddAnyStateTransition(dodge), AnimatorConditionMode.If, CharacterAnimator.Dodge, tuning);
            var recover = dodge.AddTransition(standing);
            recover.hasExitTime = true;
            recover.exitTime = 0.9f;
            recover.duration = tuning.transitionSeconds;

            for (var step = 0; step < 4; step++)
            {
                var swing = OneShot(machine, standing, $"Attack{step + 1}", clips[$"attack_{step + 1}"], CharacterAnimator.Attack, tuning);
                swing.AddCondition(AnimatorConditionMode.Equals, step, CharacterAnimator.ComboStep);
            }
            OneShot(machine, standing, "Shoot", clips["shoot"], CharacterAnimator.Shoot, tuning);
            OneShot(machine, standing, "Hit", clips["hit"], CharacterAnimator.Hit, tuning);

            var death = machine.AddState("Death");
            death.motion = clips["death"];
            var fall = machine.AddAnyStateTransition(death);
            Switch(fall, AnimatorConditionMode.If, CharacterAnimator.Fallen, tuning);
            fall.canTransitionToSelf = false;
            Switch(death.AddTransition(standing), AnimatorConditionMode.IfNot, CharacterAnimator.Fallen, tuning);

            return controller;
        }

        /// <summary>A state entered by a trigger from anywhere, which returns to standing when it finishes.</summary>
        private static AnimatorStateTransition OneShot(AnimatorStateMachine machine, AnimatorState standing, string name,
            AnimationClip clip, string trigger, AnimationTuning tuning)
        {
            var state = machine.AddState(name);
            state.motion = clip;
            var enter = machine.AddAnyStateTransition(state);
            Switch(enter, AnimatorConditionMode.If, trigger, tuning);
            var leave = state.AddTransition(standing);
            leave.hasExitTime = true;
            leave.exitTime = 0.9f;
            leave.duration = tuning.transitionSeconds;
            return enter;
        }

        private static void Switch(AnimatorStateTransition transition, AnimatorConditionMode mode, string parameter,
            AnimationTuning tuning)
        {
            transition.hasExitTime = false;
            transition.duration = tuning.transitionSeconds;
            transition.AddCondition(mode, 0f, parameter);
        }

        private static string OverrideController(string key, AnimatorController controller,
            Dictionary<string, AnimationClip> baseClips)
        {
            var setName = key.Substring(key.LastIndexOf('/') + 1);
            var path = AnimationData + setName + ".overrideController";
            var overrides = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path);
            if (overrides == null)
            {
                overrides = new AnimatorOverrideController();
                AssetDatabase.CreateAsset(overrides, path);
            }

            overrides.runtimeAnimatorController = controller;
            foreach (var slot in Slots)
            {
                var clip = AssetDatabase.LoadAllAssetsAtPath($"{Animations}{setName}/{slot}.fbx")
                    .OfType<AnimationClip>()
                    .FirstOrDefault(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal));
                overrides[baseClips[slot].name] = clip;
            }

            EditorUtility.SetDirty(overrides);
            return path;
        }

        private static string Placeholder(AssetReference reference, ContentRegistry content)
        {
            var path = Placeholders + reference.Key + ".prefab";
            EnsureFolder(path);
            var root = new GameObject(Path.GetFileName(reference.Key));

            switch (reference.Kind)
            {
                case AssetKind.Character:
                    Character(root, content.Units.Values.First(u => u.assetKey == reference.Key));
                    break;
                case AssetKind.Weapon:
                    Part(root, PrimitiveType.Cube, new Vector3(0f, 0.5f, 0f), new Vector3(0.06f, 1f, 0.06f), "metal", Color.gray);
                    break;
                case AssetKind.Trap:
                    Part(root, PrimitiveType.Sphere, new Vector3(0f, 0.6f, 0f), Vector3.one * 1.2f, "trap", new Color(0.6f, 0.1f, 0.1f));
                    break;
                case AssetKind.Terrain:
                    Part(root, PrimitiveType.Cube, new Vector3(0f, 0.02f, 0f), new Vector3(8f, 0.04f, 120f), "road", new Color(0.55f, 0.45f, 0.3f));
                    break;
            }

            PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return path;
        }

        private static void Character(GameObject root, Unit unit)
        {
            root.AddComponent<PlaceholderBody>();

            var size = new Vector3(0.7f, 0.9f, 0.7f);
            if (unit.category == UnitCategory.Elephant) size = new Vector3(2.4f, 1.6f, 2.4f);
            else if (unit.category == UnitCategory.SupplyCart) size = new Vector3(1.6f, 0.7f, 1.6f);
            else if (unit.category == UnitCategory.LightCavalry || unit.category == UnitCategory.HeavyCavalry)
                size = new Vector3(1f, 1.2f, 1f);

            var color = unit.role == UnitRole.Hero ? new Color(0.85f, 0.35f, 0.08f)
                : unit.role == UnitRole.Squad ? new Color(0.9f, 0.65f, 0.2f)
                : new Color(0.2f, 0.3f, 0.55f);
            var material = unit.role.ToString().ToLowerInvariant();

            var body = Part(root, PrimitiveType.Capsule, new Vector3(0f, size.y, 0f), size, material, color);
            // A nose, so the facing direction is visible.
            var nose = Part(root, PrimitiveType.Cube, new Vector3(0f, size.y * 1.5f, size.z * 0.5f),
                new Vector3(size.x * 0.3f, 0.1f, size.z * 0.4f), "nose", Color.white);
            nose.name = "Nose";
            body.name = "Body";
        }

        private static GameObject Part(GameObject root, PrimitiveType type, Vector3 position, Vector3 scale,
            string materialName, Color color)
        {
            var part = GameObject.CreatePrimitive(type);
            UnityEngine.Object.DestroyImmediate(part.GetComponent<Collider>());
            part.transform.SetParent(root.transform, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = Material(materialName, color);
            return part;
        }

        private static Material Material(string name, Color color)
        {
            var path = Materials + "placeholder_" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;

            EnsureFolder(path);
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void EnsureFolder(string assetPath)
        {
            var folder = Path.GetDirectoryName(assetPath);
            if (Directory.Exists(folder)) return;
            Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
        }
    }
}
