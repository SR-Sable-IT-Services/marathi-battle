using System.Collections.Generic;
using GanimiKava.AI;
using GanimiKava.Combat;
using GanimiKava.Core;
using GanimiKava.Gameplay;
using GanimiKava.Services;
using GanimiKava.UI;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

namespace GanimiKava.Player
{
    /// <summary>Temporary playable scene for step 3: the tutorial level's cover with a controllable hero.</summary>
    public sealed class Sandbox : MonoBehaviour
    {
        private const string LevelId = "tutorial_01";
        private const string DifficultyId = "normal";

        private readonly PlayerInputState input = new PlayerInputState();
        private GameServices services;
        private Content.Level level;
        private HeroController hero;
        private TouchControls controls;
        private Hud hud;
        private HeroCombat combat;
        private Battlefield field;
        private EnemyDirector director;
        private float noiseTimer;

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
            var surface = new GameObject("NavMesh").AddComponent<NavMeshSurface>();
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            field = new GameObject("Battlefield").AddComponent<Battlefield>();
            field.Init(content, content.Difficulties[DifficultyId], new EventBus());

            var cameraRig = new GameObject("CameraPivot").AddComponent<HeroCamera>();
            cameraRig.Init(content.Camera, input, settings.sensitivity, level.heroSpawn.rotationY);
            hero = SpawnHero(cameraRig.transform);
            cameraRig.Follow(hero);
            SpawnCharacters();

            var root = GameUI.CreateRoot(gameObject);
            controls = new TouchControls(root, content, settings, input);
            hud = new Hud(root, content, ToggleLanguage);
            combat.Attach(controls, hud);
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

            // Shown until the real model arrives, and kept if it cannot be loaded.
            var visual = new GameObject("Stand-in");
            visual.transform.SetParent(body.transform, false);
            visual.AddComponent<PlaceholderBody>();
            var capsule = Playground.Shape(PrimitiveType.Capsule, "Body", Vector3.zero, new Vector3(0.7f, 0.9f, 0.7f), new Color(0.85f, 0.35f, 0.08f), false);
            capsule.transform.SetParent(visual.transform, false);
            capsule.transform.localPosition = new Vector3(0f, 0.9f, 0f);

            var controller = body.AddComponent<HeroController>();
            var speed = content.Conditions[level.conditionId].moveSpeedMultiplier;
            var movement = new HeroMovement(content.Player, unit.stats, speed);
            controller.Init(content.Player, movement, input, visual.transform, cameraPivot);

            var combatant = body.AddComponent<Combatant>();
            combatant.Init(field, unit, false);
            controller.Combatant = combatant;
            var weapons = body.AddComponent<WeaponUser>();
            weapons.Init(field, movement.Stamina.TrySpend);
            weapons.AssistStrength = services.Save.Data.settings.aimAssist ? field.Difficulty.aimAssist : 0f;
            combat = body.AddComponent<HeroCombat>();
            combat.Init(field, controller, input, Playground.ToVector(level.heroSpawn.position));
            return controller;
        }

        // The hero's model, plus the level's squads waiting in cover, all from their content entries.
        private async void SpawnCharacters()
        {
            try
            {
                var content = services.Content;
                var spawner = new CharacterSpawner(services.Assets, content.Animation);

                var model = await spawner.SpawnAsync(content.Units[level.heroIds[0]], hero.transform);
                if (model == null) return;
                Destroy(hero.transform.Find("Stand-in").gameObject);
                hero.SetModel(model.transform, model);
                hero.Combatant.SetAnimator(model);
                hero.GetComponent<WeaponUser>().SetAnimator(model);

                for (var i = 0; i < level.squadIds.Count && i < level.coverSpots.Count; i++)
                {
                    var unit = content.Units[level.squadIds[i]];
                    var centre = Playground.ToVector(level.coverSpots[i].position);
                    for (var n = 0; n < unit.squadSize; n++)
                    {
                        var place = new GameObject($"{unit.id}_{n}");
                        place.transform.position = centre + new Vector3((n - unit.squadSize / 2f) * 0.9f, 0f, 0f);
                        // So that enemy arrows can hit them.
                        var collider = place.AddComponent<CapsuleCollider>();
                        collider.height = 1.8f;
                        collider.radius = 0.35f;
                        collider.center = Vector3.up * 0.9f;
                        var ally = place.AddComponent<Combatant>();
                        ally.Init(field, unit, true);
                        // Waiting in cover, so as hidden as the spot allows.
                        ally.Concealment = level.coverSpots[i].concealment;
                        ally.SetAnimator(await spawner.SpawnAsync(unit, place.transform));
                    }
                }

                director = new GameObject("EnemyDirector").AddComponent<EnemyDirector>();
                director.Init(field, spawner, level);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[Ganimi Kava] {e.Message} Run 'Ganimi Kava > Setup > Run Project Setup'.");
            }
        }

        // Footsteps, a few times a second.
        private void HeroNoise()
        {
            noiseTimer -= Time.deltaTime;
            if (noiseTimer > 0f || !hero.Moving) return;
            noiseTimer = 0.3f;
            var ai = services.Content.Ai;
            var radius = hero.Sprinting ? ai.noiseSprint : hero.Movement.Crouching ? ai.noiseCrouch : ai.noiseWalk;
            field.MakeNoise(hero.transform.position, radius);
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
            controls.Refresh(language);
            hud.Refresh(language);
        }

        private void Update() => ReadKeyboard();

        private void LateUpdate()
        {
            var position = hero.transform.position;
            var concealment = Concealment.At(position.x, position.z, hero.Movement.Crouching, hero.Moving,
                level.coverSpots, services.Content.Player.movingConcealmentMultiplier);
            hud.Show(hero.Movement.Stamina.Current / hero.Movement.Stamina.Max, concealment);
            hero.Combatant.Concealment = concealment;
            HeroNoise();
            if (director != null)
                hud.ShowAlarm(director.Reinforcements.Started, director.Reinforcements.Left);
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

        // For testing in the Editor: WASD, Shift sprint, C crouch, Space dodge, J attack, K aim/shoot, Q special; drag with the mouse to look.
        private void ReadKeyboard()
        {
            var keys = Keyboard.current;
            if (keys == null) return;
            input.KeyX = (keys.dKey.isPressed ? 1f : 0f) - (keys.aKey.isPressed ? 1f : 0f);
            input.KeyY = (keys.wKey.isPressed ? 1f : 0f) - (keys.sKey.isPressed ? 1f : 0f);
            input.KeySprint = keys.leftShiftKey.isPressed;
            if (keys.cKey.wasPressedThisFrame) input.CrouchPressed = true;
            if (keys.spaceKey.wasPressedThisFrame) input.DodgePressed = true;
            if (keys.jKey.wasPressedThisFrame) input.AttackPressed = true;
            if (keys.qKey.wasPressedThisFrame) input.SpecialPressed = true;
            if (keys.kKey.wasPressedThisFrame) input.Aiming = true;
            if (keys.kKey.wasReleasedThisFrame)
            {
                input.Aiming = false;
                input.ShootReleased = true;
            }
        }
    }
}
