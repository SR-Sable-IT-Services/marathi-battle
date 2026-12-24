# Progress

## Done
- Engine-free logic of steps 2-10: 97 tests pass with `dotnet test tools/dotnet-tests/Tests/Tests.csproj`.

## In progress
- Steps 1-10 wait for the first open on the laptop.
- Step 4: spawning, Animator, Addressables generator and Mixamo import rules written. No art yet (placeholders).

## Next
- README "First open" steps; Marathi text test and movement feel on a phone; report errors.
- Commit the files Unity generates (`.meta`, `ProjectSettings/`, `Packages/`, `Assets/AddressableAssetsData`,
  `Assets/_Project/Data`, `Prefabs`, `Scenes`).
- Add Mixamo characters (docs/MIXAMO.md) and CC0 art once LFS budget allows.
- Step 11: hons, XP and ranks, upgrades, unlocks, achievements, daily challenge, streak.

## Open issues
- None of the 16 levels has been played. Enemy numbers, budgets, timers and positions are first guesses.
- Story cards were written from memory and not checked against sources; dates, wording and Marathi need review.
- Locked units (cavalry, Baji Prabhu) can still appear in levels; unlock rules arrive with step 11.
- The damaged-content test now takes about 2 minutes.
- Music, sound and vibration settings are saved but do nothing until step 12.
- Graphics presets change the URP asset at runtime; in the Editor that change stays after Play.
- Orders go to all squads at once. 
- Loot counts when an enemy falls. Monsoon changes light, fog and speed; rain effects are step 12.
- Terrain art keys in levels are not loaded yet; levels are built from placeholder shapes.
- No horn sound or effects yet (step 12); traps and smoke are flat placeholder shapes.
- AI numbers (sight, hearing, timers) are untuned.
- Step 5 numbers (damage, timing, assist) are untuned. Feel can only be judged in Unity.
- No kill-cam or hit effects yet (step 12). Squads stand still until step 7.
- BLOCKER for art/audio: the repository's Git LFS budget is exceeded, so LFS files cannot be pushed. Raise the
  budget on GitHub before step 4. Fonts are in plain Git meanwhile.
- RISK: TextMeshPro (named in the brief) has no Devanagari shaping in Unity 6.3 as far as we could find, so
  Marathi matras and conjuncts may render wrong. Test on a phone at the start of step 3 before building UI.
- `Services`, `UI`, `Player` compile against Unity 2021.3 reference DLLs with hand-written stand-ins for
  Cinemachine, Input System, Addressables and the text-generator switch. Not proof they compile in Unity 6.3.
- Untested in play: touch and multi-touch, UI Toolkit input with the new Input System, camera collision,
  drag direction and speed, IL2CPP stripping.
- "Events" content and UI strings have no format yet (backend phase / step 9).
- Assumed: the tutorial is in addition to the 15 levels. Confirm before step 10.
- Step 4 Editor code compiled only against 2021.1 `UnityEditor.dll` with a hand-written Addressables stand-in.
- UNTESTED in Unity: Addressables generation and loading, Animator generation, Mixamo import rules,
- UNTESTED in Unity: package resolution, editor patch 6000.3.31f1, setup menu, APK build, everything in
  `Scripts/Services` and `Scripts/Editor`, the settings tests, loading content on Android.
- Content numbers are first guesses, not balanced.
- Hero names, abilities and story text need a Marathi and history review.
