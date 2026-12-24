# Progress

## Done
- Engine-free logic of steps 2-12 and the playability work: 118 tests pass with `dotnet test tools/dotnet-tests/Tests/Tests.csproj`.

## In progress
- Build server: `.github/workflows/build.yml` is written but GitHub ends every run with `startup_failure`, even a
  one-line workflow, so it is an account/organisation setting or billing. Then it needs Unity secrets (docs/CI.md).
- All code compiles against Unity 6000.3.31f1 and its packages (checked outside the editor, Editor and Android).
  Nothing has been run.
- Steps 1-12 wait for the first open on the laptop.
- Step 4: spawning, Animator, Addressables generator and Mixamo import rules written. No art yet (placeholders).

## Next
- README "First open" steps; Marathi text test and movement feel on a phone; report errors.
- Commit the files Unity generates (`.meta`, `ProjectSettings/`, `Packages/`, `Assets/AddressableAssetsData`,
  `Assets/_Project/Data`, `Prefabs`, `Scenes`).
- Add Mixamo characters (docs/MIXAMO.md) and CC0 art once LFS budget allows.
- Step 12 on the laptop and a phone: listen, watch, build the development APK, note the fps.
- Step 13: release prep.

## Open issues
- Sounds are made in code and effects are plain particles: stand-ins until recordings and art exist.
- Performance is not measured. Sensing interval, shared materials and batching are untested guesses.
- None of the 16 levels has been played. Enemy numbers, budgets, timers and positions are first guesses.
- Story cards: main claims compared with web sources (docs/HISTORY.md); a historian and a Marathi reader should still review.
- Hons, XP, prices and streak bonuses are untuned. The daily date is the phone's clock.
- The damaged-content test now takes about 2 minutes.
- Graphics presets change the URP asset at runtime; in the Editor that change stays after Play.
- Loot counts when an enemy falls. Monsoon changes light, fog and speed.
- Terrain art keys in levels are not loaded; levels, figures and hills are built from shapes in code.
- AI numbers (sight, hearing, timers) are untuned.
- Step 5 numbers (damage, timing, assist) are untuned. Feel can only be judged in Unity.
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
