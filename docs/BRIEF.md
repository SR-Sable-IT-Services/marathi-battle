# Ganimi Kava: project brief

Real-time 3D Maratha guerrilla-ambush action-strategy game for Android (Unity).
Studio: Quantum Stack Apps. Sister game of Swarajya Quest (Flutter quiz): reuse its lessons, not its code.

## Concept
The player is a Maratha commander in the Sahyadri ghats. Enemy convoys (Mughal / Adilshahi) march through
narrow passes. The player controls a hero in third person, hides Mavla squads in cover, springs the ambush,
fights, loots and withdraws before reinforcements arrive. Modern mobile action controls and camera feel
(PUBG-style), with juicy feedback: slow-mo on ambush, camera punch, dust, arrows, rockfalls.

## Core principle: nothing hardcoded
Levels, waves, characters, units, weapons, enemies, traps, difficulty, balance, economy, chapters, story text,
events, UI text and asset references are data. Now: JSON in StreamingAssets. Later: the same data from a
backend with zero gameplay-code changes. Do not build the backend now.

## Level flow (real-time)
1. Scout: free-roam/pan the valley; scouts reveal enemy route, composition, timing.
2. Plan: limited budget; place squads in hiding spots and set traps. Cover meter shows detection risk.
3. Stealth: convoy enters; move the hero, crouch in tall grass; enemy scouts with vision cones may find hidden units.
4. Strike: horn (tutari) button triggers the ambush (slow-mo + camera punch). Hero fights; squads follow tap
   orders (hold, attack, flank, retreat, trigger trap).
5. Withdraw: reach escape routes before the reinforcement timer ends; units left behind are lost.
6. Result: stars for loot, enemy losses, own losses, stealth; hons + XP; per difficulty.

## Hero control and combat
- Virtual joystick + buttons: attack, dodge/roll, sprint, crouch/hide, aim/throw, special, squad orders.
- Melee combos (talwar, dandpatta), bow and throwing weapons, hit reactions, light knockback, health, stamina.
- Aim-assist (strength set by difficulty), smooth third-person Cinemachine camera, optional kill-cam.
- Settings: control layout editor, sensitivity, aim assist, graphics presets, 30/60 fps, music/SFX volume,
  haptics, language.

## Enemy AI
Patrol, vision cones, noise, alert states (unaware, suspicious, alarmed, reinforcements), search, flank, call
for help. Types: infantry, heavy cavalry, war elephants (panic near fire), artillery (slow, valuable loot),
scouts (detect hidden units), supply carts (loot).

## Characters and units (data-driven)
- One JSON entry each: id, names (mr/en), role, model/addressable key, animation set key, weapons, stats
  (health, speed, damage, range, stamina), special ability (id + params), unlock rule, upgrade curve.
- New hero = JSON entry + asset; no code change.
- v1 heroes: 2-3 historical commanders (e.g. Tanaji: rally; Baji Prabhu: hold the pass), portrayed carefully and
  respectfully. Squads: Mavla spearmen, archers, gofan/slingers, light cavalry.
- Traps: rockslide, rolling logs, fire on dry grass, cut rope bridge, smoke.
- Conditions: day, night (torches reveal units), fog, monsoon rain (slower, muddy).

## Animation and assets
- Humanoid rigs; Mixamo animations retargeted; one shared Animator controller with per-character override
  controllers selected by data.
- Low-poly stylised CC0 packs (Kenney etc.) + primitives first; all swappable later.
- All characters, animations, weapons, VFX, audio and environments load through Addressables by key from data.
  Now: local groups. Later: same keys from a remote catalog.
- Record every asset's source and licence in Assets/ThirdParty/CREDITS.md. Only clearly licensed assets.

## Difficulty
- Easy / Normal / Hard per level; Hard unlocks after Normal clear.
- Scales: enemy count, accuracy, reaction time, vision range, alert speed, reinforcement timer, damage taken,
  budget, aim-assist strength.
- All numbers in DifficultyProfile JSON (mirrored by a ScriptableObject for editor use).
- Stars and rewards per difficulty; Hard gives bonus hons + exclusive badge.

## Campaign (v1)
Tutorial + 3 chapters, 15 levels, each with a short bilingual story card based on real history (careful wording;
"is said to" when unsure).
- Ch 1: early raids in the Maval.
- Ch 2: Umberkhind (1661) showpiece ambush; Pavan Khind (1660) hold-the-pass variant.
- Ch 3: night raids (e.g. Lal Mahal 1663) and supply-line raids.
Chapter map with stars per level and replay.

## Meta
Hons currency, XP + Maratha ranks, hero/unit/trap upgrades, achievements, daily challenge (seeded level
variant), day streak. All rules and numbers in JSON.

## Language
Marathi is the default, English toggle. Unity Localization; bundled Noto Sans Devanagari (OFL). Every text key
has mr + en (tested).

## Architecture (backend-ready)
- Interfaces, local now and remote later: IContentSource (LocalJsonContentSource), IRemoteConfig, IAnalytics
  (debug log), IAdService (no-op), ISaveSync (local), IAssetProvider (Addressables).
- Content pipeline: manifest.json (schemaVersion, contentVersion, file list), typed loaders, validation (schema,
  references, mr+en text, value ranges), in-memory registry. Invalid content is rejected with clear errors.
- Generic LevelBuilder spawns terrain, paths, cover spots, waves, traps from level JSON. No per-level scenes/code.
- Level state machine: Scout, Plan, Stealth, Strike, Withdraw, Result.
- Event bus for sound, analytics, UI. Pooling for projectiles/VFX. NavMesh for AI.
- Save: versioned JSON in persistentDataPath, keyed by content ids.
- Analytics events (logged locally): level_start, level_complete, level_fail (spotted/overrun/timeout),
  ambush_triggered, unit_placed, trap_used, unit_lost, withdraw_success, difficulty_selected, upgrade_bought,
  hons_spent, rank_up, achievement_unlocked, daily_complete, language_changed, tutorial_step, content_error.

## Tech
Unity 6 LTS, URP, C#, new Input System (touch), Cinemachine, TextMeshPro, Unity Localization, Addressables,
NavMesh, Unity Test Framework. Android: IL2CPP, ARMv7 + ARM64 both (arm64-only crashed on 32-bit phones in the
last project), target 60 fps on mid-range phones, landscape.

## Tests
Edit-mode tests for content validation, difficulty scaling math, economy, save/load + migration, level state
machine. Keep the project compiling cleanly.

## Environment note
The Unity Editor cannot run in the AI coding environment. So: C# scripts plus Editor menu items that generate
prefabs, ScriptableObjects, Addressables groups and test scenes; short numbered steps for anything needing the
Editor; the owner tests on a laptop and reports. Always say clearly what is untested.

## Backend (plan now, build later)
See BACKEND_PLAN.md. No login, IAP, multiplayer or iOS in v1.
