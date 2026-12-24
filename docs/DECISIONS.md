# Decisions

| Decision | Reason |
|---|---|
| Unity 6.3 LTS (6000.3) | Mature LTS; 6.7 LTS is only weeks old (Dec 2026). |
| Settings applied by an Editor script, not hand-written ProjectSettings assets | Unity generates valid files for its own version; rerunnable. |
| Application id `com.quantumstackapps.ganimikava` | Studio + game name. Change before first store upload if wanted; fixed afterwards. |
| Min Android API 25 | Lowest level Unity 6.3 supports. |
| IL2CPP, ARMv7 + ARM64 | arm64-only crashed on 32-bit phones in the last project. |
| Package versions pinned from packages.unity.com (2026-12-24); URP, uGUI, Test Framework follow the editor | URP/uGUI/Test Framework numbers not confirmed against Unity docs. |
| Newtonsoft JSON for content | JsonUtility cannot read dictionaries or report missing fields well. |
| Unity `.meta` files are generated on the laptop and committed | GUIDs must come from the Editor that imports the assets. |
