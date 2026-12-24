# Build server (GitHub Actions)

`.github/workflows/build.yml` runs on every push that touches the game: rule tests, then the Android APK, then
Unity's edit-mode tests. The APK appears under **Releases > test-build** and as the run's `GanimiKava-apk` artifact.

## One-time setup (only the owner can do this)
1. On a computer, install Unity Hub, sign in with your Unity account and add a free **Personal** licence
   (Preferences > Licenses > Add).
2. Find the licence file `Unity_lic.ulf`:
   - Windows: `C:\ProgramData\Unity\Unity_lic.ulf`
   - Mac: `/Library/Application Support/Unity/Unity_lic.ulf`
   - Linux: `~/.local/share/unity3d/Unity/Unity_lic.ulf`
3. On GitHub: repository **Settings > Secrets and variables > Actions > New repository secret**, three times:
   - `UNITY_LICENSE`: the whole text of the `.ulf` file
   - `UNITY_EMAIL`: your Unity account email
   - `UNITY_PASSWORD`: your Unity account password
4. **Actions** tab > **build** > **Run workflow**.

Never put these values in a file, a commit or a chat.

## Notes
- A private repository has a monthly allowance of free Actions minutes; one APK build may use 40-90 of them.
- The APK is a debug-signed development build (shows fps). Uninstall the old one before installing a new one.
