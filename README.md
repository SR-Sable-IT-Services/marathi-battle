# Ganimi Kava (गनिमी कावा)

3D Maratha ambush action-strategy game for Android. Quantum Stack Apps.

## First open
1. Install Git LFS once: `git lfs install`
2. In Unity Hub install **Unity 6.3 LTS** with **Android Build Support** (SDK, NDK, OpenJDK).
3. Clone the repo and add the folder in Unity Hub. Open it and wait for packages to import.
   If asked to enable the new Input System, choose **Yes**.
4. Menu **Ganimi Kava > Setup > Run Project Setup**, then restart Unity.
5. **Window > General > Test Runner > EditMode > Run All**. All tests should pass.
6. Open `Assets/_Project/Scenes/Boot.unity` and press **Play**. You should see a flat ground and
   "Ganimi Kava content v1 OK" with counts.
7. Phone build: **File > Build Profiles > Android > Switch Platform**, then **Ganimi Kava > Build > Android APK**.
   Output: `Builds/GanimiKava.apk`.
8. Commit what Unity generated (`git add -A`) and push.

## Tests without Unity
`dotnet test tools/dotnet-tests/Tests/Tests.csproj`

Docs are in `docs/`.
