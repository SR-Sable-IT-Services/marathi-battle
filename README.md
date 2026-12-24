# Ganimi Kava (गनिमी कावा)

3D Maratha ambush action-strategy game for Android. Quantum Stack Apps.

## First open
1. Install Git LFS once: `git lfs install`
2. In Unity Hub install **Unity 6.3 LTS** with **Android Build Support** (SDK, NDK, OpenJDK).
3. Clone the repo, add the folder in Unity Hub and open it. If asked
   to enable the new Input System, choose **Yes**.
4. Menu **Ganimi Kava > Setup > Run Project Setup** (also creates placeholder characters and Addressables).
5. **Edit > Project Settings > UI Toolkit > Enable Advanced Text Generator**. Restart Unity.
6. **Window > General > Test Runner > EditMode > Run All**. All tests should pass.
7. Open `Assets/_Project/Scenes/Boot.unity` and press **Play**.
   - **Main menu:** Campaign > The First Ambush > pick difficulty > Start. **Settings** has language, camera, graphics,
     button layout and the text test. **Esc** pauses a level.
   - Turn sound on: menu music, a tap on buttons, the horn and battle music at the ambush, rockfall, victory.
   - **Daily mission**, **Upgrades** and **Achievements** are on the main menu; win a level and check they change.
   - **Scout:** drag to look; the red line is the enemy route. Press **Make the plan**.
   - **Plan:** tap the spots to cycle squads and traps within the budget, then **Begin**.
   - Move **WASD**, sprint **Shift**, crouch **C**, dodge **Space**, drag to look. On-screen controls also work.
   - Attack **J**, aim/shoot **K** (hold, then release), special **Q**, horn **H**, trap **T**, squad orders **1-4**
     (hold, attack, flank, retreat).
   - The line on the ground is what each enemy sees; the dot is white, yellow (suspicious) or red (alarmed).
     Crouch in the yellow grass: the top left should show "hidden".
   - **Win:** strike while they are unaware, beat at least 3 of the convoy, then reach the green circle
     (order retreat so your men follow). Check the result screen and **Play again**.
   - In Settings, **अक्षर चाचणी** (Text test): see which column shows Marathi correctly.
8. Phone: **File > Build Profiles > Android > Switch Platform**, then **Ganimi Kava > Build > Android APK**
   (`Builds/GanimiKava.apk`). Repeat the text test there, and try moving and looking with two fingers.
   - For performance, use **Ganimi Kava > Build > Android APK (development)**: the frame rate shows at the bottom.
     Play a night, a monsoon and an elephant level and note the lowest number.
9. Commit what Unity generated (`git add -A`) and push.

## Tests without Unity
`dotnet test tools/dotnet-tests/Tests/Tests.csproj`

Docs are in `docs/`. Adding real characters: `docs/MIXAMO.md`.
