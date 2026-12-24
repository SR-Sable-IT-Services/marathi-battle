# Progress

## Done
- Step 2 logic (content loading, validation, difficulty scaling, save/migration): 36 tests pass with
  `dotnet test tools/dotnet-tests/Tests/Tests.csproj`. Not run in Unity.

## In progress
- Steps 1 and 2 wait for the first open on the laptop.

## Next
- Open the project (README steps), run setup and all edit-mode tests, press Play, report errors.
- Commit the files Unity generates: `.meta` files, `ProjectSettings/`, `Packages/`, `Assets/_Project/Data`, `Scenes`.
- Step 3: player controller.

## Open issues
- RISK: TextMeshPro (named in the brief) has no Devanagari shaping in Unity 6.3 as far as we could find, so
  Marathi matras and conjuncts may render wrong. Test on a phone at the start of step 3 before building UI.
- `Scripts/Services` (except Addressables) compile-checked against Unity 2021.3 reference DLLs only.
- "Events" content and UI strings have no format yet (backend phase / step 9).
- Assumed: the tutorial is in addition to the 15 levels. Confirm before step 10.
- UNTESTED in Unity: package resolution, editor patch 6000.3.31f1, setup menu, APK build, everything in
  `Scripts/Services` and `Scripts/Editor`, the settings tests, loading content on Android.
- Content numbers are first guesses, not balanced.
- Hero names, abilities and story text need a Marathi and history review.
