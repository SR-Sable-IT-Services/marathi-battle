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
        private HeroCamera cameraRig;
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
            var events = new EventBus();
            events.Subscribe<AmbushSprung>(e => services.Analytics.Log(AnalyticsEvents.AmbushTriggered,
                new Dictionary<string, object> { { "surprise", e.Surprise } }));
            events.Subscribe<TrapSprung>(e => services.Analytics.Log(AnalyticsEvents.TrapUsed,
                new Dictionary<string, object> { { "trap", e.TrapId } }));
            events.Subscribe<UnitFell>(e =>
            {
                if (e.Friendly) services.Analytics.Log(AnalyticsEvents.UnitLost,
                    new Dictionary<string, object> { { "unit", e.UnitId } });
            });
            field.Init(content, content.Difficulties[DifficultyId], events);

            cameraRig = new GameObject("CameraPivot").AddComponent<HeroCamera>();
            cameraRig.Init(content.Camera, input, settings.sensitivity, level.heroSpawn.rotationY);
            hero = SpawnHero(cameraRig.transform);
            cameraRig.Follow(hero);

            var root = GameUI.CreateRoot(gameObject);
            controls = new TouchControls(root, content, settings, input);
            hud = new Hud(root, content, ToggleLanguage);
            combat.Attach(controls, hud);
            SpawnCharacters();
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

        // The hero's model, the convoy, the squads and the traps, all from content.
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

                director = new GameObject("EnemyDirector").AddComponent<EnemyDirector>();
                director.Init(field, spawner, level);

                var commander = new GameObject("SquadCommander").AddComponent<SquadCommander>();
                var ambush = gameObject.AddComponent<AmbushDirector>();
                ambush.Init(field, input, hero.transform, cameraRig, commander, director, PlaceTraps(), hud);
                await commander.Init(field, spawner, level, ambush.Ambush);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[Ganimi Kava] {e.Message} Run 'Ganimi Kava > Setup > Run Project Setup'.");
            }
        }

        // Each of the level's traps goes in the first free spot that takes it.
        private List<TrapDevice> PlaceTraps()
        {
            var placed = new List<TrapDevice>();
            var used = new HashSet<string>();
            foreach (var id in level.trapIds)
            {
                var trap = services.Content.Traps[id];
                foreach (var spot in level.trapSpots)
                {
                    if (!spot.allowedTypes.Contains(trap.type) || !used.Add(spot.id)) continue;
                    var device = new GameObject(id).AddComponent<TrapDevice>();
                    device.transform.position = Playground.ToVector(spot.position);
                    device.Init(field, trap);
                    Playground.Shape(PrimitiveType.Cube, "Marker", device.transform.position + Vector3.up * 0.15f,
                        new Vector3(0.8f, 0.3f, 0.8f), new Color(0.5f, 0.1f, 0.1f), false).transform.SetParent(device.transform);
                    placed.Add(device);
                    break;
                }
            }
            return placed;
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

        // For testing in the Editor: WASD, Shift sprint, C crouch, Space dodge, J attack, K aim/shoot, Q special, H horn, T trap, 1-4 orders; drag with the mouse to look.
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
            if (keys.hKey.wasPressedThisFrame) input.HornPressed = true;
            if (keys.tKey.wasPressedThisFrame) input.TrapPressed = true;
            if (keys.digit1Key.wasPressedThisFrame) input.Order = SquadOrder.Hold;
            if (keys.digit2Key.wasPressedThisFrame) input.Order = SquadOrder.Attack;
            if (keys.digit3Key.wasPressedThisFrame) input.Order = SquadOrder.Flank;
            if (keys.digit4Key.wasPressedThisFrame) input.Order = SquadOrder.Retreat;
            if (keys.kKey.wasPressedThisFrame) input.Aiming = true;
            if (keys.kKey.wasReleasedThisFrame)
            {
                input.Aiming = false;
                input.ShootReleased = true;
            }
        }
    }
}
