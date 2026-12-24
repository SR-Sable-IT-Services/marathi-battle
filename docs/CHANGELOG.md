# Changelog

## Unreleased
- Player controller: move, sprint, dodge, crouch/hide, stamina, over-the-shoulder camera, touch controls, keyboard
  for the Editor, Marathi/English toggle, Marathi text test, player/camera/control data, event bus, font.
- Fixed: loader crashed on `null` list entries; damaged save values could crash the game.
- Added level modes, trap spots, difficulty ScriptableObject mirror, robustness tests.
- Content system: JSON format v1 with starter content and one tutorial level, loader, validator, registry,
  difficulty scaling, service interfaces and local versions, save with backup and migration, tests, dotnet test harness,
  Validate menu, temporary start-up readout.
- Project skeleton: folders, .gitignore, Git LFS rules, package manifest, setup and APK build menus,
  project-settings tests, docs.
