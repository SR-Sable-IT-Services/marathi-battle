using System.Collections.Generic;
using GanimiKava.Core;
using GanimiKava.Gameplay;
using GanimiKava.Services;
using GanimiKava.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GanimiKava.Player
{
    /// <summary>Temporary playable scene for step 3: the tutorial level's cover with a controllable hero.</summary>
    public sealed class Sandbox : MonoBehaviour
    {
        private const string LevelId = "tutorial_01";

        private readonly PlayerInputState input = new PlayerInputState();
        private GameServices services;
        private Content.Level level;
        private HeroController hero;
        private TouchControls controls;
        private Hud hud;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            GameBootstrap.Ready -= Begin;
            GameBootstrap.Ready += Begin;
        }

        private static void Begin(GameServices ready) => new GameObject("Sandbox").AddComponent<Sandbox>().Build(ready);

        private void Build(GameServices ready)
        {
            services = ready;
            var content = services.Content;
            var settings = services.Save.Data.settings;
            level = content.Levels[LevelId];
            Application.targetFrameRate = settings.targetFps;

            Playground.Build(level);

            var cameraRig = new GameObject("CameraPivot").AddComponent<HeroCamera>();
            cameraRig.Init(content.Camera, input, settings.sensitivity, level.heroSpawn.rotationY);
            hero = SpawnHero(cameraRig.transform);
            cameraRig.Follow(hero);

            var root = GameUI.CreateRoot(gameObject);
            controls = new TouchControls(root, content, settings, input);
            hud = new Hud(root, content, ToggleLanguage);
            Refresh();
            StartCoroutine(ClearAtEndOfFrame());
        }

        private HeroController SpawnHero(Transform cameraPivot)
        {
            var content = services.Content;
            var unit = content.Units[level.heroIds[0]];
            var body = new GameObject(unit.id) { tag = "Player" };
            body.transform.SetPositionAndRotation(Playground.ToVector(level.heroSpawn.position),
                Quaternion.Euler(0f, level.heroSpawn.rotationY, 0f));

            var visual = Playground.Shape(PrimitiveType.Capsule, "Visual", Vector3.zero, Vector3.one, new Color(0.85f, 0.35f, 0.08f), false);
            visual.transform.SetParent(body.transform, false);
            // A nose, so the facing direction is visible.
            var nose = Playground.Shape(PrimitiveType.Cube, "Nose", Vector3.zero, new Vector3(0.3f, 0.12f, 0.5f), Color.white, false);
            nose.transform.SetParent(visual.transform, false);
            nose.transform.localPosition = new Vector3(0f, 0.5f, 0.6f);

            var controller = body.AddComponent<HeroController>();
            var speed = content.Conditions[level.conditionId].moveSpeedMultiplier;
            controller.Init(content.Player, new HeroMovement(content.Player, unit.stats, speed), input, visual.transform, cameraPivot);
            return controller;
        }

        private void ToggleLanguage()
        {
            var settings = services.Save.Data.settings;
            settings.language = settings.language == Content.ContentRegistry.Marathi
                ? Content.ContentRegistry.English
                : Content.ContentRegistry.Marathi;
            services.Save.Save();
            services.Analytics.Log(AnalyticsEvents.LanguageChanged,
                new Dictionary<string, object> { { "language", settings.language } });
            Refresh();
        }

        private void Refresh()
        {
            var language = services.Save.Data.settings.language;
            controls.Refresh(services.Content, language);
            hud.Refresh(language);
        }

        private void Update() => ReadKeyboard();

        private void LateUpdate()
        {
            var position = hero.transform.position;
            var concealment = Concealment.At(position.x, position.z, hero.Movement.Crouching, hero.Moving,
                level.coverSpots, services.Content.Player.movingConcealmentMultiplier);
            hud.Show(hero.Movement.Stamina.Current / hero.Movement.Stamina.Max, concealment);
        }

        // Every script has read this frame's presses by then.
        private System.Collections.IEnumerator ClearAtEndOfFrame()
        {
            var end = new WaitForEndOfFrame();
            while (true)
            {
                yield return end;
                input.ClearFrame();
            }
        }

        // For testing in the Editor: WASD, Shift sprint, C crouch, Space dodge; drag with the mouse to look.
        private void ReadKeyboard()
        {
            var keys = Keyboard.current;
            if (keys == null) return;
            input.KeyX = (keys.dKey.isPressed ? 1f : 0f) - (keys.aKey.isPressed ? 1f : 0f);
            input.KeyY = (keys.wKey.isPressed ? 1f : 0f) - (keys.sKey.isPressed ? 1f : 0f);
            input.KeySprint = keys.leftShiftKey.isPressed;
            if (keys.cKey.wasPressedThisFrame) input.CrouchPressed = true;
            if (keys.spaceKey.wasPressedThisFrame) input.DodgePressed = true;
        }
    }
}
