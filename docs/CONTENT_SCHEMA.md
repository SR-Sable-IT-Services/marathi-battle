# Content schema (schemaVersion 1)

All files live in `Assets/StreamingAssets/content/`. The code truth is `Scripts/Content/Models.cs` (shape) and
`ContentValidator.cs` (references and ranges).

## Rules
- Every field is required unless listed as optional. Unknown fields are errors.
- Ids: lowercase snake_case, permanent. Text keys may also use dots.
- `*Key` fields ending a name or story are text keys (need `mr` and `en`); `assetKey`, `animationSetKey`,
  `environmentAssetKey` are Addressables keys, format `folder/name` (see Asset keys and art).
- Positions are `[x, y, z]` in metres. Enum values are camelCase strings.
- One error anywhere rejects all content; every error found is logged.
- Lists cannot contain `null`.
- List files are `{"items": [...]}`; `level`, `economy`, `daily` hold a single object.
- Check content: menu **Ganimi Kava > Content > Validate**.

## manifest.json
File `type`: strings, difficulty, weapons, abilities, units, traps, conditions, upgradeCurves, ranks, economy, achievements, daily, chapters, level, player, camera, controls, animation, combat, ai, behaviors, ambush, options. Bump `contentVersion` on every content release.

```json
{
  "schemaVersion": 1,
  "contentVersion": 1,
  "files": [
    {
      "type": "difficulty",
      "path": "difficulty.json"
    },
    {
      "type": "weapons",
      "path": "weapons.json"
    }
  ]
}
```

## strings
Marathi is the default language.

```json
{
  "items": [
    {
      "id": "difficulty.easy.name",
      "mr": "सोपे",
      "en": "Easy"
    }
  ]
}
```

## difficulty
Optional: `unlockAfter` (profile id), `badgeId`. `aimAssist` 0..1; the rest are multipliers.

```json
{
  "id": "hard",
  "nameKey": "difficulty.hard.name",
  "order": 3,
  "enemyCountMultiplier": 1.35,
  "accuracyMultiplier": 1.25,
  "reactionTimeMultiplier": 0.7,
  "visionRangeMultiplier": 1.15,
  "alertSpeedMultiplier": 1.4,
  "reinforcementTimeMultiplier": 0.8,
  "damageTakenMultiplier": 1.3,
  "budgetMultiplier": 0.85,
  "aimAssist": 0.2,
  "honsMultiplier": 1.5,
  "unlockAfter": "normal",
  "badgeId": "hard_clear"
}
```

## weapons
`type`: melee, bow, thrown. `projectileSpeed` and `ammo` are required unless melee.

```json
{
  "id": "bow",
  "nameKey": "weapon.bow.name",
  "type": "bow",
  "damage": 18,
  "range": 35,
  "cooldown": 1.4,
  "staminaCost": 8,
  "comboHits": 1,
  "assetKey": "weapons/bow",
  "projectileSpeed": 40,
  "ammo": 20
}
```

## abilities
`effect`: rally (needs `radius`, `damageMultiplier`, `durationSeconds`) or holdGround (needs `damageTakenMultiplier`,
`durationSeconds`). A new effect needs code. Heroes need at least one melee weapon.

```json
{
  "id": "rally",
  "nameKey": "ability.rally.name",
  "descriptionKey": "ability.rally.desc",
  "effect": "rally",
  "cooldown": 45,
  "parameters": {
    "radius": 12,
    "damageMultiplier": 1.25,
    "durationSeconds": 8
  }
}
```

## units (hero)
`role`: hero, squad, enemy. `category`: commander, spearman, archer, slinger, lightCavalry, infantry, heavyCavalry, elephant, artillery, scout, supplyCart. `stats.damage` and `stats.range` multiply the weapon's values.
Optional: `abilityId`, `upgradeCurveId`, `loot`. Heroes and squads need `unlock` (`type`: default, levelClear or rank with `targetId`; purchase with `costHons`).

```json
{
  "id": "tanaji",
  "nameKey": "unit.tanaji.name",
  "role": "hero",
  "category": "commander",
  "assetKey": "units/tanaji",
  "animationSetKey": "anims/humanoid",
  "weaponIds": [
    "talwar",
    "bow"
  ],
  "stats": {
    "health": 220,
    "speed": 5.0,
    "damage": 1.0,
    "range": 1.0,
    "stamina": 100
  },
  "abilityId": "rally",
  "unlock": {
    "type": "default"
  },
  "upgradeCurveId": "hero"
}
```

## units (squad)
Squads also need `planCost` and `squadSize`.

```json
{
  "id": "mavla_spearmen",
  "nameKey": "unit.mavla_spearmen.name",
  "role": "squad",
  "category": "spearman",
  "assetKey": "units/mavla_spearmen",
  "animationSetKey": "anims/humanoid",
  "weaponIds": [
    "spear"
  ],
  "stats": {
    "health": 100,
    "speed": 4.2,
    "damage": 1.0,
    "range": 1.0,
    "stamina": 60
  },
  "unlock": {
    "type": "default"
  },
  "upgradeCurveId": "squad",
  "planCost": 30,
  "squadSize": 5
}
```

## units (enemy)
Enemies need `perception`; `loot` is loot points.

```json
{
  "id": "enemy_scout",
  "nameKey": "unit.enemy_scout.name",
  "role": "enemy",
  "category": "scout",
  "assetKey": "units/enemy_scout",
  "animationSetKey": "anims/humanoid",
  "weaponIds": [
    "bow"
  ],
  "stats": {
    "health": 60,
    "speed": 4.5,
    "damage": 1.0,
    "range": 1.0,
    "stamina": 60
  },
  "perception": {
    "visionRange": 28,
    "visionAngle": 130,
    "reactionSeconds": 0.6,
    "accuracy": 0.55,
    "detectsHidden": true
  },
  "loot": 2
}
```

## traps
`type`: rockslide, rollingLogs, grassFire, bridgeCut, smoke. One use each; they hurt enemies only. `damage` is per
second for grassFire. grassFire and smoke last `durationSeconds`; `delaySeconds` is the warning before any trap strikes.

```json
{
  "id": "rockslide",
  "nameKey": "trap.rockslide.name",
  "type": "rockslide",
  "planCost": 40,
  "damage": 150,
  "radius": 6,
  "durationSeconds": 2,
  "assetKey": "traps/rockslide",
  "delaySeconds": 0.8,
  "knockbackMetres": 1.5
}
```

## conditions


```json
{
  "id": "day",
  "nameKey": "condition.day.name",
  "visionRangeMultiplier": 1,
  "moveSpeedMultiplier": 1,
  "torchesRevealUnits": false,
  "environmentAssetKey": "environment/day",
  "sunColor": "#fff4d6",
  "sunIntensity": 1.1,
  "ambientColor": "#8a8578",
  "fogColor": "#c9bfa8",
  "fogDensity": 0.004
}
```

## upgradeCurves
Multipliers are totals at that level, not added per level.

```json
{
  "id": "hero",
  "levels": [
    {
      "costHons": 200,
      "healthMultiplier": 1.1,
      "damageMultiplier": 1.08,
      "staminaMultiplier": 1.1
    },
    {
      "costHons": 450,
      "healthMultiplier": 1.2,
      "damageMultiplier": 1.16,
      "staminaMultiplier": 1.2
    },
    {
      "costHons": 900,
      "healthMultiplier": 1.3,
      "damageMultiplier": 1.25,
      "staminaMultiplier": 1.3
    }
  ]
}
```

## ranks
One rank must need 0 xp.

```json
{
  "id": "naik",
  "nameKey": "rank.naik.name",
  "xpRequired": 150
}
```

## economy


```json
{
  "startingHons": 100,
  "honsPerStar": 40,
  "honsPerLootPoint": 1,
  "xpPerStar": 25
}
```

## achievements
`stat`: levelsCleared, enemiesDefeated, lootCollected, unspottedClears, trapsUsed.

```json
{
  "id": "first_victory",
  "nameKey": "achievement.first_victory.name",
  "descriptionKey": "achievement.first_victory.desc",
  "stat": "levelsCleared",
  "target": 1,
  "rewardHons": 50
}
```

## daily
`streakBonusHons` is indexed by streak day; the last value repeats.

```json
{
  "levelPool": [
    "tutorial_01",
    "torna_road",
    "rajgad_supplies",
    "belsar_camp",
    "purandar_slope",
    "javli_forest",
    "javli_1659",
    "panhala_siege",
    "pavan_khind",
    "umberkhind_scouts",
    "umberkhind",
    "pune_supplies",
    "lal_mahal",
    "katraj_torches",
    "monsoon_convoy",
    "kondhana_road"
  ],
  "rewardHons": 60,
  "streakBonusHons": [
    0,
    10,
    20,
    30,
    50
  ],
  "conditionIds": [
    "day",
    "night",
    "fog",
    "monsoon"
  ],
  "enemyMultipliers": [
    1.0,
    1.15,
    1.3
  ]
}
```

## chapters
A level's `chapterId` and the chapter's `levelIds` must agree.

```json
{
  "id": "tutorial",
  "nameKey": "chapter.tutorial.name",
  "order": 0,
  "levelIds": [
    "tutorial_01"
  ]
}
```

## level
`mode`: ambush, holdPass, raid. `holdSeconds` is required for holdPass. Every trap in `trapIds` needs a `trapSpots`
entry whose `allowedTypes` includes its type. `reinforcements` are waves (may be empty) that arrive when the alarm timer runs out. `winEnemyLosses` is the share of the convoy that must fall for an escape to win. Cover and trap spot ids must
be unique within a level. A path with `"loop": true` is walked round and round (camp guards); otherwise walkers leave at its end.
`tutorial` (optional) is a list of hints; `trigger`: planOpened, unitPlaced, began, moved, crouched, ambushSprung,
attacked, ordered (retreat), won. Exactly 3 `starGoals`, each a different type: lootCollected,
enemyLosses, unitsSurvived, stealth; `threshold` 0..1. Cover `type`: bush, rock, ridge, treeLine, tallGrass;
`concealment` 0..1.

```json
{
  "id": "tutorial_01",
  "mode": "ambush",
  "chapterId": "tutorial",
  "nameKey": "level.tutorial_01.name",
  "storyKey": "level.tutorial_01.story",
  "conditionId": "day",
  "heroIds": [
    "tanaji"
  ],
  "squadIds": [
    "mavla_spearmen",
    "mavla_archers"
  ],
  "trapIds": [
    "rockslide",
    "grass_fire",
    "smoke"
  ],
  "planBudget": 110,
  "reinforcementSeconds": 120,
  "heroSpawn": {
    "position": [
      -18,
      0,
      -20
    ],
    "rotationY": 45
  },
  "terrain": [
    {
      "assetKey": "terrain/pass_straight",
      "position": [
        0,
        0,
        0
      ],
      "rotationY": 0,
      "scale": 1
    }
  ],
  "paths": [
    {
      "id": "pass_road",
      "points": [
        [
          0,
          0,
          60
        ],
        [
          2,
          0,
          20
        ],
        [
          -2,
          0,
          -10
        ],
        [
          0,
          0,
          -60
        ]
      ]
    }
  ],
  "coverSpots": [
    {
      "id": "west_bushes",
      "type": "bush",
      "position": [
        -10,
        0,
        0
      ],
      "radius": 3,
      "concealment": 0.7
    },
    {
      "id": "east_rocks",
      "type": "rock",
      "position": [
        11,
        0,
        8
      ],
      "radius": 3,
      "concealment": 0.8
    },
    {
      "id": "west_ridge",
      "type": "ridge",
      "position": [
        -16,
        0,
        18
      ],
      "radius": 5,
      "concealment": 0.6
    },
    {
      "id": "south_grass",
      "type": "tallGrass",
      "position": [
        -12,
        0,
        -15
      ],
      "radius": 4,
      "concealment": 0.85
    }
  ],
  "trapSpots": [
    {
      "id": "east_slope",
      "position": [
        1,
        0,
        -6
      ],
      "allowedTypes": [
        "rockslide",
        "rollingLogs"
      ]
    },
    {
      "id": "dry_grass",
      "position": [
        -1,
        0,
        12
      ],
      "allowedTypes": [
        "grassFire"
      ]
    },
    {
      "id": "road_bend",
      "position": [
        1,
        0,
        26
      ],
      "allowedTypes": [
        "smoke"
      ]
    }
  ],
  "waves": [
    {
      "delaySeconds": 5,
      "pathId": "pass_road",
      "groups": [
        {
          "unitId": "enemy_scout",
          "count": 1
        }
      ]
    },
    {
      "delaySeconds": 20,
      "pathId": "pass_road",
      "groups": [
        {
          "unitId": "enemy_infantry",
          "count": 8
        },
        {
          "unitId": "supply_cart",
          "count": 1
        }
      ]
    }
  ],
  "escapeZones": [
    {
      "position": [
        -30,
        0,
        -25
      ],
      "radius": 6
    }
  ],
  "starGoals": [
    {
      "type": "lootCollected",
      "threshold": 0.5
    },
    {
      "type": "unitsSurvived",
      "threshold": 0.7
    },
    {
      "type": "stealth",
      "threshold": 1
    }
  ],
  "reward": {
    "hons": 80,
    "xp": 60
  },
  "reinforcements": [
    {
      "delaySeconds": 0,
      "pathId": "pass_road",
      "groups": [
        {
          "unitId": "enemy_cavalry",
          "count": 2
        },
        {
          "unitId": "enemy_infantry",
          "count": 4
        }
      ]
    }
  ],
  "winEnemyLosses": 0.3,
  "tutorial": [
    {
      "id": "scout",
      "textKey": "tutorial.scout",
      "trigger": "planOpened"
    },
    {
      "id": "place",
      "textKey": "tutorial.place",
      "trigger": "unitPlaced"
    },
    {
      "id": "begin",
      "textKey": "tutorial.begin",
      "trigger": "began"
    },
    {
      "id": "move",
      "textKey": "tutorial.move",
      "trigger": "moved"
    },
    {
      "id": "crouch",
      "textKey": "tutorial.crouch",
      "trigger": "crouched"
    },
    {
      "id": "horn",
      "textKey": "tutorial.horn",
      "trigger": "ambushSprung"
    },
    {
      "id": "attack",
      "textKey": "tutorial.attack",
      "trigger": "attacked"
    },
    {
      "id": "retreat",
      "textKey": "tutorial.retreat",
      "trigger": "ordered"
    },
    {
      "id": "escape",
      "textKey": "tutorial.escape",
      "trigger": "won"
    }
  ]
}
```

## player.json
Hero movement tuning: speeds are multipliers on the unit's `stats.speed`; times in seconds, lengths in metres.

```json
{
  "sprintMultiplier": 1.6,
  "crouchMultiplier": 0.5,
  "turnDegreesPerSecond": 720,
  "sprintStaminaPerSecond": 12,
  "staminaRegenPerSecond": 18,
  "staminaRegenDelaySeconds": 0.8,
  "minStaminaToSprint": 10,
  "dodgeStaminaCost": 25,
  "dodgeDistance": 3.5,
  "dodgeSeconds": 0.4,
  "dodgeCooldownSeconds": 0.6,
  "movingConcealmentMultiplier": 0.6,
  "gravity": 20,
  "standingHeight": 1.8,
  "crouchingHeight": 1.1,
  "bodyRadius": 0.35,
  "joystickDeadZone": 0.15
}
```

## camera.json
Over-the-shoulder camera. Angles in degrees; look speed is per screen unit dragged.

```json
{
  "distance": 4,
  "shoulderOffset": 0.6,
  "armLength": 0.4,
  "pivotHeight": 1.6,
  "crouchPivotHeight": 1.0,
  "fieldOfView": 60,
  "yawDegreesPerPixel": 0.18,
  "pitchDegreesPerPixel": 0.12,
  "minPitch": -30,
  "maxPitch": 60,
  "damping": 0.1,
  "collisionRadius": 0.2,
  "overheadHeight": 48,
  "overheadPitch": 65,
  "panMetresPerPixel": 0.08
}
```

## controls
Exactly one control per `action`: move, sprint, crouch, dodge, attack, shoot, special, horn, orderHold, orderAttack, orderFlank, orderRetreat, trap. `corner`: bottomLeft, bottomRight, topCentre (x from the middle, y from the top). `x`, `y`, `size` in
1920x1080 units. The saved control layout overrides these.

```json
{
  "id": "move",
  "action": "move",
  "textKey": "control.move",
  "corner": "bottomLeft",
  "x": 90,
  "y": 80,
  "size": 340
}
```

## animation.json
Blend points are movement speed / the unit's base speed.

```json
{
  "walkBlend": 0.45,
  "runBlend": 1.0,
  "sprintBlend": 1.6,
  "crouchWalkBlend": 0.5,
  "transitionSeconds": 0.15,
  "dampSeconds": 0.1
}
```

## combat.json
Angles in degrees, times in seconds. A weapon's `cooldown` is the length of one swing or the gap between shots.

```json
{
  "meleeArcDegrees": 120,
  "hitAtFraction": 0.45,
  "comboWindowSeconds": 0.35,
  "comboDamageStep": 0.15,
  "finisherRecoverySeconds": 0.3,
  "attackMoveMultiplier": 0.3,
  "hitStunSeconds": 0.25,
  "knockbackMetres": 0.4,
  "finisherKnockbackMetres": 1.4,
  "knockbackSeconds": 0.15,
  "aimAssistDegrees": 14,
  "meleeAssistDegrees": 100,
  "meleeAssistRangeMultiplier": 1.5,
  "projectileRadius": 0.12,
  "projectileGravity": 4,
  "projectileLifetimeSeconds": 4,
  "resultDelaySeconds": 3
}
```

## ai.json
Senses and timing shared by all enemies. Distances in metres, times in seconds; noise values are how far a sound carries.

```json
{
  "suspiciousAt": 0.35,
  "awarenessDecayPerSecond": 0.2,
  "distanceFalloff": 0.6,
  "closeSenseRadius": 2.0,
  "hiddenSightMultiplier": 0.5,
  "torchRadius": 8,
  "eyeHeight": 1.6,
  "noiseSprint": 11,
  "noiseWalk": 4,
  "noiseCrouch": 1,
  "noiseAttack": 14,
  "noiseImpact": 7,
  "loseSightSeconds": 3,
  "searchSeconds": 9,
  "searchRadius": 5,
  "callForHelpRadius": 25,
  "callDelaySeconds": 1.5,
  "flankMetres": 7,
  "fireFearRadius": 10,
  "fleeMetres": 18,
  "rangedRangeFraction": 0.6,
  "maxSpreadDegrees": 10,
  "patrolSpeedFraction": 0.5,
  "searchSpeedFraction": 0.75,
  "arriveMetres": 1.5,
  "attackPauseSeconds": 0.4
}
```

## behaviors
What a kind of enemy does once alarmed. Enemy units name one in `behaviorId`.

```json
{
  "id": "flanker",
  "fights": true,
  "flanks": true,
  "flees": false,
  "fearsFire": false,
  "callsForHelp": true
}
```

## ambush.json
Slow-motion and camera kick after a surprise ambush (`slowSeconds` is real time), and how squads behave.

```json
{
  "slowScale": 0.3,
  "slowSeconds": 1.2,
  "slowEaseSeconds": 0.6,
  "surpriseStunSeconds": 2.5,
  "punchFieldOfView": -9,
  "punchSeconds": 0.7,
  "shakeMetres": 0.25,
  "squadEngageRadius": 35,
  "squadDefendRadius": 5,
  "squadFlankMetres": 10,
  "squadSpacing": 1.2,
  "escapeWaitSeconds": 8,
  "escapeGraceSeconds": 30
}
```

## options.json
The choices offered in Settings. `msaa` is 1, 2, 4 or 8.

```json
{
  "sensitivityMin": 0.4,
  "sensitivityMax": 2.0,
  "sensitivityStep": 0.2,
  "volumeStep": 0.2,
  "frameRates": [
    30,
    60
  ],
  "controlScaleMin": 0.7,
  "controlScaleMax": 1.5,
  "controlScaleStep": 0.1,
  "graphics": [
    {
      "id": "low",
      "nameKey": "graphics.low",
      "renderScale": 0.7,
      "shadowDistance": 0,
      "msaa": 1
    },
    {
      "id": "medium",
      "nameKey": "graphics.medium",
      "renderScale": 0.85,
      "shadowDistance": 30,
      "msaa": 2
    },
    {
      "id": "high",
      "nameKey": "graphics.high",
      "renderScale": 1.0,
      "shadowDistance": 60,
      "msaa": 4
    }
  ]
}
```

## Meta rules
- A unit's `unlock`: `default`, `rank` (targetId = rank), `levelClear` (targetId = level), `purchase` (costHons). A
  level's first hero is always playable in that level; other heroes and all squads must be unlocked.
- `upgradeCurveId` on a unit or a damaging trap names a curve in upgrades.json.
- daily.json: the date picks a level (from those the player has opened), a condition and an enemy multiplier.

## feedback.json
- `sounds`: one per id (horn, swing, hit, arrow, rockfall, fire, alarm, victory, defeat, tap, music_calm,
  music_battle): seconds, startHz, endHz, noise 0-1, attackSeconds, decay, volume, loop, optional `beats`.
- `effects`: one per id (hit, rock, dust, fire, smoke, rain): color, count, size, speed, lifeSeconds, gravity.
- `hearingMetres`, `haptics` (milliseconds), `killCam` (slowScale, seconds, distance, height, cooldownSeconds,
  categories).
- A recording at `Assets/_Project/Audio/{id}.wav|ogg|mp3` replaces a sound after **Build Characters and
  Addressables**.
- conditions.json `rain` turns on rain; ai.json `senseSeconds` is how often enemies look.

## scenery.json, animation.json `figure`
- scenery: valleyMarginMetres, hillHeightMetres, hillSpacingMetres, treesPerHill, rockColor, earthColor, leafColor.
- figure: colours, strideMetres, legSwingDegrees, armSwingDegrees, crouchDrop and action durations.

## Asset keys and art
Keys look like `folder/name` and one key means one kind of asset. **Ganimi Kava > Content > Build Characters and
Addressables** (also part of Project Setup) registers every key, using:
- `Assets/_Project/Art/Keys/<key>.prefab` or `.fbx` if present, else a generated placeholder.
- Animation sets: `Assets/_Project/Art/Animations/<set>/<slot>.fbx`, slots: idle, walk, run, sprint, crouch_idle,
  crouch_walk, dodge, attack_1 to attack_4, shoot, hit, death.

## Save file
`save.json` in `persistentDataPath`, with `save.json.bak`. Format: `Scripts/Meta/SaveData.cs`. To change it, raise
`SaveData.CurrentVersion` and add the upgrade step to the `migrations` passed to `SaveManager`.

## Not defined yet
Live events (backend phase). UI strings use the same `strings` format, in `strings/ui.json`.
