using System.Collections;
using System.Collections.Generic;
using GanimiKava.AI;
using GanimiKava.Combat;
using GanimiKava.Content;
using GanimiKava.Core;
using GanimiKava.Gameplay;
using GanimiKava.Meta;
using GanimiKava.Services;
using GanimiKava.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace GanimiKava.Player
{
    /// <summary>Plays one level from content, from scouting to the result, in its own scene.</summary>
    public sealed class LevelRunner : MonoBehaviour
    {
        private readonly PlayerInputState input = new PlayerInputState();
        private GameServices services;
        private ContentRegistry content;
        private Level level;
        private DifficultyProfile difficulty;
        private Battlefield field;
        private LevelFlow flow;
        private PlanState plan;
        private Tally tally;
        private HeroController hero;
        private HeroCombat combat;
        private HeroCamera cameraRig;
        private OverheadCamera overhead;
        private VisualElement root, play;
        private TouchControls controls;
        private Hud hud;
        private FlowScreens screens;
        private CharacterSpawner spawner;
        private EnemyDirector enemies;
        private SquadCommander squads;
        private AmbushDirector ambush;
        private readonly List<GameObject> routes = new List<GameObject>();
        private float noiseTimer, started;
        private bool arrived, ended, alive, paused;
        private PlayRequest request;
        private string levelId, difficultyId;
        private Unit heroUnit;
        private int trapsUsed;
        private KillCam killCam;
        private Transform rain;
        private Label frameRate;
        private float frameTime = 1f / 60f;
        private Page pausePage;
        private TutorialGuide tutorial;

        public void Build(GameServices ready, PlayRequest asked)
        {
            services = ready;
            content = services.Content;
            request = asked;
            levelId = asked.levelId;
            difficultyId = asked.difficultyId;
            level = content.Levels[levelId];
            difficulty = content.Difficulties[difficultyId];
            if (asked.daily != null)
            {
                level = level.WithCondition(asked.daily.conditionId);
                difficulty = difficulty.WithEnemies(asked.daily.enemyMultiplier);
            }
            var data = services.Save.Data;
            heroUnit = Progression.Upgraded(content, data, content.Units[asked.heroId ?? level.heroIds[0]]);
            var settings = services.Save.Data.settings;

            LevelBuilder.Build(level, content.Conditions[level.conditionId], content.Scenery);
            field = new GameObject("Battlefield").AddComponent<Battlefield>();
            field.Init(content, difficulty, Listen());
            flow = new LevelFlow(level, content.Ambush);
            tutorial = new TutorialGuide(level.tutorial);
            plan = new PlanState(level, content, difficulty,
                id => Progression.IsUnlocked(content, data, content.Units[id]));
            tally = LevelScore.Totals(level, content, difficulty);
            spawner = new CharacterSpawner(services.Assets, content.Animation, content);

            cameraRig = new GameObject("CameraPivot").AddComponent<HeroCamera>();
            cameraRig.Init(content.Camera, input, settings.sensitivity, level.heroSpawn.rotationY);
            SpawnHero(cameraRig.transform);
            cameraRig.Follow(hero);
            overhead = new GameObject("OverheadCamera").AddComponent<OverheadCamera>();
            overhead.Init(content.Camera);

            root = GameUI.CreateRoot(gameObject);
            play = new VisualElement { pickingMode = PickingMode.Ignore };
            play.style.position = Position.Absolute;
            play.style.left = play.style.right = play.style.top = play.style.bottom = 0;
            root.Add(play);
            controls = new TouchControls(play, content, settings, input);
            hud = new Hud(play, content, Pause);
            combat.Attach(controls, hud);
            screens = new FlowScreens(root) { Dragged = overhead.Pan };

            killCam = gameObject.AddComponent<KillCam>();
            killCam.Init(content.Feedback.killCam, cameraRig, content.Camera.fieldOfView);
            LevelFeedback.Listen(field.Events, field, hero.transform, settings, killCam);
            AudioDirector.Instance.Music(SoundId.MusicCalm);
            if (content.Conditions[level.conditionId].rain)
                rain = Effects.Area(content.Feedback, EffectId.Rain, Vector3.up * 14f, 30f, 0f).transform;
            // Development builds only, for checking performance on a phone.
            if (Debug.isDebugBuild)
            {
                frameRate = GameUI.Label(root, 26);
                frameRate.style.position = Position.Absolute;
                frameRate.style.bottom = 4;
                frameRate.style.left = Length.Percent(48);
            }

            ActionView(false);
            DrawRoutes();
            alive = true;
            Refresh();
            LoadHeroModel();
            StartCoroutine(ClearAtEndOfFrame());
        }

        private void OnDestroy() => Time.timeScale = 1f;

        private EventBus Listen()
        {
            var events = new EventBus();
            events.Subscribe<AmbushSprung>(e =>
            {
                Log(AnalyticsEvents.AmbushTriggered, "surprise", e.Surprise);
                tally.Surprise = e.Surprise;
                flow.Spring(e.Surprise);
                Teach(TutorialTrigger.AmbushSprung);
            });
            events.Subscribe<TrapSprung>(e =>
            {
                trapsUsed++;
                Log(AnalyticsEvents.TrapUsed, "trap", e.TrapId);
            });
            events.Subscribe<UnitFell>(e =>
            {
                if (e.Friendly) Log(AnalyticsEvents.UnitLost, "unit", e.UnitId);
            });
            events.Subscribe<ReinforcementsArrived>(_ => arrived = true);
            return events;
        }

        private void Log(string name, string key = null, object value = null)
        {
            var parameters = new Dictionary<string, object> { { "level", levelId }, { "difficulty", difficultyId } };
            if (key != null) parameters[key] = value;
            services.Analytics.Log(name, parameters);
        }

        private void Teach(TutorialTrigger trigger)
        {
            var done = tutorial.Notify(trigger);
            if (done != null) Log(AnalyticsEvents.TutorialStep, "step", done.id);
        }

        // The current tutorial hint, or else the usual line.
        private string Hint(string otherwise) => tutorial.Current != null ? Say(tutorial.Current.textKey) : otherwise;

        private void SpawnHero(Transform cameraPivot)
        {
            var unit = heroUnit;
            var body = new GameObject(unit.id) { tag = "Player" };
            body.transform.SetPositionAndRotation(LevelBuilder.ToVector(level.heroSpawn.position),
                Quaternion.Euler(0f, level.heroSpawn.rotationY, 0f));

            // Shown until the real model arrives, and kept if it cannot be loaded.
            var visual = new GameObject("Stand-in");
            visual.transform.SetParent(body.transform, false);
            var figure = visual.AddComponent<FigureBody>();
            figure.Build(unit, CharacterSpawner.FirstWeapon(content, unit), content.Animation.figure);
            var standIn = visual.AddComponent<CharacterAnimator>();
            standIn.Init(figure);

            hero = body.AddComponent<HeroController>();
            var speed = content.Conditions[level.conditionId].moveSpeedMultiplier;
            var movement = new HeroMovement(content.Player, unit.stats, speed);
            hero.Init(content.Player, movement, input, visual.transform, cameraPivot);
            hero.SetModel(visual.transform, standIn);

            var combatant = body.AddComponent<Combatant>();
            combatant.Init(field, unit, false);
            hero.Combatant = combatant;
            var weapons = body.AddComponent<WeaponUser>();
            weapons.Init(field, movement.Stamina.TrySpend);
            weapons.AssistStrength = services.Save.Data.settings.aimAssist ? difficulty.aimAssist : 0f;
            combat = body.AddComponent<HeroCombat>();
            combat.Init(field, hero, input);
            combatant.SetAnimator(standIn);
            weapons.SetAnimator(standIn);
        }

        private async void LoadHeroModel()
        {
            try
            {
                var model = await spawner.SpawnAsync(heroUnit, hero.transform);
                if (this == null || model == null) return;
                Destroy(hero.transform.Find("Stand-in").gameObject);
                hero.SetModel(model.transform, model);
                hero.Combatant.SetAnimator(model);
                hero.GetComponent<WeaponUser>().SetAnimator(model);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[Ganimi Kava] {e.Message} Run 'Ganimi Kava > Setup > Run Project Setup'.");
            }
        }

        // Hero control, HUD and the over-the-shoulder camera; off while scouting and planning.
        private void ActionView(bool on)
        {
            play.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            hero.enabled = on;
            combat.enabled = on;
            cameraRig.SetView(on);
            overhead.gameObject.SetActive(!on);
        }

        private string Say(string key) => content.Text(key, services.Save.Data.settings.language);

        private void Refresh()
        {
            var language = services.Save.Data.settings.language;
            controls.Refresh(language);
            hud.Refresh(language);
            if (flow.Phase == LevelPhase.Scout) ShowScout();
            else if (flow.Phase == LevelPhase.Plan) ShowPlan();
        }

        private void ShowScout()
        {
            var lines = new List<string> { Say("flow.scout_hint") };
            var number = 1;
            foreach (var wave in level.waves)
            {
                var parts = new List<string>();
                foreach (var group in wave.groups)
                    parts.Add($"{Say(content.Units[group.unitId].nameKey)} ×{DifficultyScaler.EnemyCount(group.count, difficulty)}");
                lines.Add($"{Say("flow.wave")} {number++} ({wave.delaySeconds:0} {Say("flow.after")}): {string.Join(", ", parts)}");
            }
            screens.Objective(Hint(Say(level.nameKey)));
            screens.ShowBriefing(Say("flow.scout"), lines, Say("flow.to_plan"), () =>
            {
                flow.FinishScout();
                Teach(TutorialTrigger.PlanOpened);
                ShowPlan();
            }, Say("pause.button"), Pause);
        }

        private void ShowPlan()
        {
            screens.Objective(Hint(Say(level.nameKey)));
            screens.ShowBriefing(Say("flow.plan"),
                new[] { Say("flow.plan_hint"), $"{Say("flow.budget")}: {plan.Left} / {plan.Budget}" },
                Say("flow.start"), StartStealth, Say("pause.button"), Pause);
            foreach (var spot in level.coverSpots)
                SpotButton(spot.id, $"{Say(CoverKey(spot.type))} {Mathf.RoundToInt(spot.concealment * 100f)}%");
            foreach (var spot in level.trapSpots) SpotButton(spot.id, Say("flow.trap_spot"));
        }

        private void SpotButton(string spotId, string title)
        {
            var choice = plan.At(spotId);
            var name = choice == null ? Say("flow.empty")
                : content.Traps.TryGetValue(choice, out var trap) ? $"{Say(trap.nameKey)} ({trap.planCost})"
                : $"{Say(content.Units[choice].nameKey)} ({content.Units[choice].planCost})";
            screens.Spot(spotId, $"{title}\n{name}", choice != null, () =>
            {
                if (plan.Cycle(spotId) != null)
                {
                    Log(AnalyticsEvents.UnitPlaced, "item", plan.At(spotId));
                    Teach(TutorialTrigger.UnitPlaced);
                }
                ShowPlan();
            });
        }

        private static string CoverKey(CoverType type) =>
            type == CoverType.TallGrass ? "cover.tall_grass"
            : type == CoverType.TreeLine ? "cover.tree_line"
            : $"cover.{type.ToString().ToLowerInvariant()}";

        private async void StartStealth()
        {
            if (!flow.StartStealth()) return;
            try
            {
                screens.Clear();
                foreach (var route in routes) Destroy(route);
                ActionView(true);
                started = Time.time;
                Log(AnalyticsEvents.LevelStart);
                Teach(TutorialTrigger.Began);

                enemies = new GameObject("EnemyDirector").AddComponent<EnemyDirector>();
                squads = new GameObject("SquadCommander").AddComponent<SquadCommander>();
                ambush = gameObject.AddComponent<AmbushDirector>();
                ambush.Init(field, input, hero.transform, cameraRig, squads, enemies, PlaceTraps(), hud);
                ambush.ExtraSlow = () => killCam.TimeScale;
                ambush.ShowSelection = (index, nameKey) =>
                    controls.Rename(ControlAction.OrderSquad, nameKey == null ? null : $"{index + 1}\n{Say(nameKey)}");
                // Only worth a button when there is more than one squad to choose between.
                if (plan.Choices.Count < 2) controls.Hide(ControlAction.OrderSquad);
                enemies.Init(field, spawner, level);
                await squads.Init(field, spawner, level, ambush.Ambush, plan.Choices,
                    id => Progression.Upgraded(content, services.Save.Data, content.Units[id]));
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
            }
        }

        private List<TrapDevice> PlaceTraps()
        {
            var placed = new List<TrapDevice>();
            foreach (var spot in level.trapSpots)
            {
                var id = plan.At(spot.id);
                if (id == null) continue;
                var device = new GameObject(id).AddComponent<TrapDevice>();
                device.transform.position = LevelBuilder.ToVector(spot.position);
                device.Init(field, Progression.Upgraded(content, services.Save.Data, content.Traps[id]));
                LevelBuilder.Shape(PrimitiveType.Cube, "Marker", device.transform.position + Vector3.up * 0.15f,
                    new Vector3(0.8f, 0.3f, 0.8f), new Color(0.5f, 0.1f, 0.1f), false).transform.SetParent(device.transform);
                placed.Add(device);
            }
            return placed;
        }

        private void DrawRoutes()
        {
            // Borrowed from a primitive, so the shader is sure to be in the build.
            var sample = LevelBuilder.Shape(PrimitiveType.Cube, "Sample", Vector3.zero, Vector3.one, Color.red, false);
            var material = sample.GetComponent<Renderer>().material;
            DestroyImmediate(sample);

            foreach (var path in level.paths)
            {
                var line = new GameObject("Route");
                var renderer = line.AddComponent<LineRenderer>();
                renderer.sharedMaterial = material;
                renderer.widthMultiplier = 0.8f;
                renderer.positionCount = path.points.Count;
                renderer.loop = path.loop;
                for (var i = 0; i < path.points.Count; i++)
                    renderer.SetPosition(i, LevelBuilder.ToVector(path.points[i]) + Vector3.up * 0.3f);
                routes.Add(line);
            }
        }

        private void Update()
        {
            if (!alive || ended) return;
            // Escape is also the Android back button.
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (paused) Resume();
                else Pause();
            }
            if (paused) return;
            ReadKeyboard();
            if (flow.Phase == LevelPhase.Scout || flow.Phase == LevelPhase.Plan) return;

            if (squads.Orders.AllRetreating) flow.Withdraw();
            if (hero.Moving) Teach(TutorialTrigger.Moved);
            if (hero.Movement.Crouching) Teach(TutorialTrigger.Crouched);
            if (input.AttackPressed) Teach(TutorialTrigger.Attacked);
            if (input.Order == SquadOrder.Retreat) Teach(TutorialTrigger.Ordered);
            flow.Tick(Time.deltaTime, Facts());
            if (flow.Phase == LevelPhase.Result) StartCoroutine(Finish());
        }

        private FlowFacts Facts() => new FlowFacts
        {
            HeroAlive = hero.Combatant.Fighter.Alive,
            HeroInEscape = InEscape(hero.transform.position),
            SquadsOut = squads.AllOut(InEscape),
            ReinforcementsArrived = arrived,
            EnemyLosses = tally.EnemiesTotal > 0 ? (float)enemies.Defeated / tally.EnemiesTotal : 0f,
            ConvoyGone = enemies.ConvoyGone,
            Leaked = enemies.Leaked
        };

        private bool InEscape(Vector3 position)
        {
            foreach (var zone in level.escapeZones)
            {
                var to = position - LevelBuilder.ToVector(zone.position);
                to.y = 0f;
                if (to.magnitude <= zone.radius) return true;
            }
            return false;
        }

        private void LateUpdate()
        {
            // Rain falls around wherever the player is looking from.
            if (rain != null && Camera.main != null)
            {
                var eye = Camera.main.transform;
                var centre = eye.position + eye.forward * 15f;
                rain.position = new Vector3(centre.x, 14f, centre.z);
            }
            if (frameRate != null)
            {
                frameTime = Mathf.Lerp(frameTime, Time.unscaledDeltaTime, 0.05f);
                frameRate.text = $"{1f / Mathf.Max(0.0001f, frameTime):0} fps";
            }
            if (!alive || ended || paused) return;
            if (flow.Phase == LevelPhase.Plan) PlaceSpotButtons();
            if (flow.Phase == LevelPhase.Scout || flow.Phase == LevelPhase.Plan) return;

            var position = hero.transform.position;
            var concealment = Concealment.At(position.x, position.z, hero.Movement.Crouching, hero.Moving,
                level.coverSpots, content.Player.movingConcealmentMultiplier);
            hud.Show(hero.Movement.Stamina.Current / hero.Movement.Stamina.Max, concealment);
            hero.Combatant.Concealment = concealment;
            HeroNoise();

            var tuning = content.Ambush;
            var left = arrived ? Mathf.Max(0f, tuning.escapeGraceSeconds - flow.Closing) : enemies.Reinforcements.Left;
            hud.ShowAlarm(enemies.Reinforcements.Started, left);
            screens.Objective(Hint(Objective()));
        }

        private string Objective()
        {
            if (flow.Waiting > 0f)
                return $"{Say("flow.waiting")} {Mathf.CeilToInt(content.Ambush.escapeWaitSeconds - flow.Waiting)}";
            switch (flow.Phase)
            {
                case LevelPhase.Stealth: return Say("flow.stealth");
                case LevelPhase.Strike: return Say(level.mode == LevelMode.HoldPass ? "flow.hold" : "flow.strike");
                case LevelPhase.Withdraw: return Say("flow.withdraw");
                default: return "";
            }
        }

        private void PlaceSpotButtons()
        {
            var camera = Camera.main;
            if (camera == null) return;
            foreach (var spot in level.coverSpots) Pin(spot.id, spot.position, camera);
            foreach (var spot in level.trapSpots) Pin(spot.id, spot.position, camera);
        }

        private void Pin(string id, float[] position, Camera camera)
        {
            if (root.panel == null) return;
            screens.MoveSpot(id, RuntimePanelUtils.CameraTransformWorldToPanel(root.panel, LevelBuilder.ToVector(position), camera));
        }

        // A moment to see what happened, then the result.
        private IEnumerator Finish()
        {
            ended = true;
            AudioDirector.Instance.Music(SoundId.MusicCalm);
            AudioDirector.Instance.Play(flow.Won ? SoundId.Victory : SoundId.Defeat);
            ambush.enabled = false;
            hero.enabled = false;
            combat.enabled = false;
            Time.timeScale = 1f;
            var gains = Record(out var stars);
            if (flow.Won) Teach(TutorialTrigger.Won);

            // A kill-cam on the last enemy plays out during this wait.
            for (var waited = 0f; waited < content.Combat.resultDelaySeconds; waited += Time.unscaledDeltaTime)
            {
                Time.timeScale = killCam.TimeScale;
                yield return null;
            }
            killCam.Stop();
            Time.timeScale = 0f;
            play.style.display = DisplayStyle.None;
            screens.Objective("");

            var lines = new List<string>();
            if (flow.Won)
            {
                if (request.daily == null) lines.Add($"{Say("result.stars")}: {stars} / 3");
                lines.Add($"{Say("result.hons")}: +{gains.hons}");
                if (gains.dailyHons > 0) lines.Add($"{Say("result.daily_bonus")}: +{gains.dailyHons}");
                lines.Add($"{Say("result.xp")}: +{gains.xp}");
            }
            else lines.Add(Say($"result.{flow.Reason.ToString().ToLowerInvariant()}"));
            lines.Add($"{Say("result.enemies")}: {tally.EnemiesDefeated} / {tally.EnemiesTotal}");
            lines.Add($"{Say("result.loot")}: {tally.Loot} / {tally.LootTotal}");
            lines.Add($"{Say("result.squad")}: {tally.SquadSurvived} / {tally.SquadStarted}");
            if (gains.newRank != null) lines.Add($"{Say("result.rank_up")}: {Say(gains.newRank.nameKey)}");
            foreach (var achievement in gains.achievements)
                lines.Add($"{Say("result.achievement")}: {Say(achievement.nameKey)} (+{achievement.rewardHons})");
            screens.ShowResult(Say(flow.Won ? "result.victory" : "result.defeat"), lines,
                Say("result.retry"), () => AppRunner.Play(request), Say("result.map"), AppRunner.OpenMap);
        }

        private Gains Record(out int stars)
        {
            tally.Loot = enemies.Loot;
            tally.EnemiesDefeated = enemies.Defeated;
            tally.SquadStarted = squads.Started;
            // Whoever is not in an escape zone when the level ends is left behind.
            tally.SquadSurvived = squads.Survivors(level.mode == LevelMode.HoldPass ? null : (System.Predicate<Vector3>)InEscape);

            stars = flow.Won ? LevelScore.Stars(level.starGoals, tally) : 0;
            var reward = flow.Won ? LevelScore.Rewards(level, content.Economy, difficulty, stars, tally.Loot) : null;
            var gains = Rewards.Apply(content, services.Save.Data, new LevelReport
            {
                levelId = levelId, difficultyId = difficultyId, won = flow.Won, surprise = tally.Surprise,
                stars = stars, hons = reward?.hons ?? 0, xp = reward?.xp ?? 0, enemiesDefeated = tally.EnemiesDefeated,
                loot = tally.Loot, trapsUsed = trapsUsed, dailyDate = request.daily?.date
            });
            services.Save.Save();

            if (gains.newRank != null) Log(AnalyticsEvents.RankUp, "rank", gains.newRank.id);
            foreach (var achievement in gains.achievements)
                Log(AnalyticsEvents.AchievementUnlocked, "achievement", achievement.id);
            if (!flow.Won)
            {
                Log(AnalyticsEvents.LevelFail, "reason", flow.Reason.ToString());
                return gains;
            }

            if (level.mode != LevelMode.HoldPass) Log(AnalyticsEvents.WithdrawSuccess, "survivors", tally.SquadSurvived);
            Log(AnalyticsEvents.LevelComplete, "stars", stars);
            if (request.daily != null) Log(AnalyticsEvents.DailyComplete, "streak", services.Save.Data.daily.streak);
            Debug.Log($"[Ganimi Kava] {levelId} won in {Time.time - started:0}s");
            return gains;
        }

        // Footsteps, a few times a second.
        private void HeroNoise()
        {
            noiseTimer -= Time.deltaTime;
            if (noiseTimer > 0f || !hero.Moving) return;
            noiseTimer = 0.3f;
            var ai = content.Ai;
            var radius = hero.Sprinting ? ai.noiseSprint : hero.Movement.Crouching ? ai.noiseCrouch : ai.noiseWalk;
            field.MakeNoise(hero.transform.position, radius);
        }

        private void Pause()
        {
            if (paused || ended) return;
            paused = true;
            killCam.Stop();
            Time.timeScale = 0f;
            Freeze(true);
            ShowPauseMenu();
        }

        private void ShowPauseMenu()
        {
            pausePage = new Page(root, Say("pause.title"));
            pausePage.Add(Say("pause.resume"), Resume);
            pausePage.Add(Say("pause.restart"), () => AppRunner.Play(request));
            pausePage.Add(Say("menu.settings"), () =>
            {
                pausePage.Close();
                pausePage = null;
                SettingsMenu.Show(root, services, false, () =>
                {
                    ApplySettings();
                    ShowPauseMenu();
                });
            });
            pausePage.Add(Say("pause.quit"), AppRunner.OpenMap);
        }

        private void Resume()
        {
            // Null while the settings page is up; its Back button returns to the pause menu.
            if (pausePage == null) return;
            pausePage.Close();
            pausePage = null;
            paused = false;
            Time.timeScale = 1f;
            Freeze(false);
        }

        // Stops the scripts that act on button presses or set the game speed.
        private void Freeze(bool frozen)
        {
            var action = flow.Phase != LevelPhase.Scout && flow.Phase != LevelPhase.Plan;
            hero.enabled = !frozen && action;
            combat.enabled = !frozen && action;
            if (ambush != null) ambush.enabled = !frozen;
        }

        private void ApplySettings()
        {
            var settings = services.Save.Data.settings;
            cameraRig.Sensitivity = settings.sensitivity;
            hero.GetComponent<WeaponUser>().AssistStrength = settings.aimAssist ? difficulty.aimAssist : 0f;
            Refresh();
        }

        // A call or a switch to another app pauses the game.
        private void OnApplicationPause(bool away)
        {
            if (away && alive) Pause();
        }

        // Every script has read this frame's presses by then.
        private IEnumerator ClearAtEndOfFrame()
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
            if (keys.tabKey.wasPressedThisFrame) input.SquadPressed = true;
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
