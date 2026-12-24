# Adding a Mixamo character

Do not commit art until the repository's Git LFS budget is raised (see PROGRESS.md).

1. On mixamo.com pick a character. Download **FBX for Unity (.fbx)**, pose **T-pose**.
2. Rename it to the unit id and put it at `Assets/_Project/Art/Keys/units/tanaji.fbx`.
3. Pick animations. For each download **FBX for Unity**, **Without Skin**, tick **In Place** where offered.
4. Put them in `Assets/_Project/Art/Animations/humanoid/` named exactly: `idle.fbx`, `walk.fbx`, `run.fbx`,
   `sprint.fbx`, `crouch_idle.fbx`, `crouch_walk.fbx`, `dodge.fbx`, `attack_1.fbx` to `attack_4.fbx`, `shoot.fbx`,
   `hit.fbx`, `death.fbx`.
5. Menu **Ganimi Kava > Content > Build Characters and Addressables**, then press Play.
6. Add a row to `Assets/ThirdParty/CREDITS.md` for each file (Mixamo: usable in games; do not share the raw files
   publicly, so keep the repository private).

Elephant and cart are not human: after import set **Rig > Animation Type** to Generic.
