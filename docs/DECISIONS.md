# Decisions

| Decision | Reason |
|---|---|
| Unity 6.3 LTS (6000.3) | Mature LTS; 6.7 LTS is only weeks old (Dec 2026). |
| Settings applied by an Editor script, not hand-written ProjectSettings assets | Unity generates valid files for its own version; rerunnable. |
| Application id `com.quantumstackapps.ganimikava` | Studio + game name. Change before first store upload if wanted; fixed afterwards. |
| Min Android API 25 | Lowest level Unity 6.3 supports. |
| IL2CPP, ARMv7 + ARM64 | arm64-only crashed on 32-bit phones in the last project. |
| Package versions pinned from packages.unity.com (2026-12-24); URP, uGUI, Test Framework follow the editor | URP/uGUI/Test Framework numbers not confirmed against Unity docs. |
| Core, Content, Meta have no UnityEngine references | They compile and test without the Editor. |
| Content is accepted whole or not at all; unknown fields are errors | Catches typos; no half-loaded game. |
| 3 stars per level, chosen from 4 goal types | Keeps the usual 3-star map while covering loot, losses and stealth. |
| Own JSON text table, mr default; Unity Localization wired in step 9 | Text must come from the same data/backend as everything else. |
| `stats.damage`/`range` are multipliers on weapon values | One place holds weapon numbers. |
| Levels have a `mode` (ambush, holdPass, raid) and `trapSpots` | Pavan Khind and night raids are not plain ambushes; traps need places. |
| UI built with UI Toolkit from code, Advanced Text Generator on | TextMeshPro has no Devanagari shaping; differs from the brief. Confirm with the on-phone text test. |
| Input goes through `PlayerInputState` | Touch, keyboard and future layouts stay separate from gameplay. |
| Step 3 playground uses placeholder shapes from the tutorial level | Feel can be tested before art and LevelBuilder. |
| Every asset key gets a generated placeholder unless real art sits at `Art/Keys/<key>` | Game runs with no art; adding art needs no code. |
| One Animator controller rebuilt by script, one override per animation set | Same parameters for every character; blend points come from data. |
| Combat rules are engine-free; `Scripts/Combat` only applies them in the scene | Timing and damage can be tested without Unity. |
| Hit detection by reach and arc, arrows by sphere cast | Predictable on phones; no physics-driven melee. |
| Enemy decisions live in `EnemyBrain` (engine-free); `Scripts/AI` supplies senses and moves | Stealth rules can be tested exactly. |
| NavMesh is built at runtime from colliders | Levels come from data, so there is no baked scene. |
| Orders apply to all squads together | Quick to use on a phone; per-squad selection can be added later. |
| Traps hurt enemies only | Keeps the first version forgiving. |
| Being spotted springs the ambush without the surprise bonus | Rewards waiting for the right moment. |
| Each level plays in its own runtime scene | Replaying just unloads it. |
| An escape wins only if `winEnemyLosses` of the convoy fell | Stops winning by running away. |
| Escape closes `escapeGraceSeconds` after reinforcements arrive | The new arrivals get a chance to matter. |
| Menus and levels are each a runtime scene, switched by `AppRunner` | No hand-built scenes; leaving clears everything. |
| Settings buttons step through values instead of sliders | Simple to use on a phone and to build from code. |
| A level opens when the previous one is cleared on any difficulty | Easy players can finish the story. |
| 15 campaign levels plus a separate tutorial | The brief reads either way. |
| Story cards say which part is history and that the mission is imagined | Careful wording about real people. |
| A level's first hero is playable even while locked | Story missions keep their hero. |
| Daily wins record no stars and open nothing | The daily is a variant, not the campaign level. |
| Upgrades make copies of units and traps | Content stays as loaded. |
| Placeholder sounds are synthesised from feedback.json | No audio files needed (LFS budget); a recording with the same id replaces one. |
| Effects use Unity's particle system, built in code | No effect art yet. |
| Newtonsoft JSON for content | JsonUtility cannot read dictionaries or report missing fields well. |
| Unity `.meta` files are generated on the laptop and committed | GUIDs must come from the Editor that imports the assets. |
