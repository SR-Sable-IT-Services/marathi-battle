# Changelog

## Unreleased
- Playability: jointed figures with walk, attack and fall animation; valley around each level; orders to one squad
  at a time; Purandar slope made easier; GitHub Actions build. Fixed a missing assembly reference.
- Juice: horn, combat and trap sounds, two music loops, hit, rockfall, fire, smoke and rain effects, vibration,
  kill-cam (can be turned off), development APK with a frame-rate readout.
- Performance: enemies look a few times a second; level scenery shares materials and is batched.
- Meta: ranks, unlocks, hero/squad/trap upgrades, six achievements, daily mission with streak, hero choice on
  some missions, rewards shown on the result screen.
- Campaign: tutorial with on-screen hints and `tutorial_step` events, 15 levels in three chapters with Marathi and
  English story cards, looping camp patrols; a pass is also won when no enemy is left.
- Menus: main menu, chapter map with stars, story card with difficulty choice, pause, settings with button layout
  editor, graphics presets and frame rate. The Marathi text test moved into Settings.
- Level flow: scout view with route and composition, budgeted planning by tapping spots, stealth, strike,
  withdraw and result with stars, rewards, saving and replay; hold-the-pass and raid rules; lighting and fog per
  condition; night torches.
- Ambush: horn with slow-motion, camera punch and surprise stun; squad orders hold/attack/flank/retreat; five
  one-use traps including fire that frightens elephants and blinding smoke.
- Enemy AI: vision cones with cover and night torches, hearing, suspicious/alarmed/searching states, calls for
  help, flanking, fleeing carts, fire fear, convoy waves, reinforcement timer. Replaces the training enemies.
- Combat: health, sword combos, bow with aim-assist and ammo, hit stun, knockback, falling and getting up, rally
  and hold-the-pass abilities, pooled arrows, attack/shoot/special buttons, training enemies.
- Characters: spawn any unit from data through Addressables, shared Animator + override controllers, placeholder
  generator, Mixamo import rules and guide, squads shown in cover, asset key checks.
- Player controller: move, sprint, dodge, crouch/hide, stamina, over-the-shoulder camera, touch controls, keyboard
  for the Editor, Marathi/English toggle, Marathi text test, player/camera/control data, event bus, font.
- Fixed: loader crashed on `null` list entries; damaged save values could crash the game.
- Added level modes, trap spots, difficulty ScriptableObject mirror, robustness tests.
- Content system: JSON format v1 with starter content and one tutorial level, loader, validator, registry,
  difficulty scaling, service interfaces and local versions, save with backup and migration, tests, dotnet test harness,
  Validate menu, temporary start-up readout.
- Project skeleton: folders, .gitignore, Git LFS rules, package manifest, setup and APK build menus,
  project-settings tests, docs.
