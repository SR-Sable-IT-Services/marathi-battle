# Progress

## Done
- Steps 2 and 3 engine-free logic: 44 tests pass with `dotnet test tools/dotnet-tests/Tests/Tests.csproj`.

## In progress
- Steps 1-3 wait for the first open on the laptop.

## Next
- README "First open" steps, then the Marathi text test and movement feel on a phone.
- Commit the files Unity generates (`.meta`, `ProjectSettings/`, `Packages/`, `Assets/_Project/Data`, `Scenes`).
- Choose the UI text engine from the test result; then step 4 (characters and animation).

## Open issues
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
- UNTESTED in Unity: package resolution, editor patch 6000.3.31f1, setup menu, APK build, everything in
  `Scripts/Services` and `Scripts/Editor`, the settings tests, loading content on Android.
- Content numbers are first guesses, not balanced.
- Hero names, abilities and story text need a Marathi and history review.
