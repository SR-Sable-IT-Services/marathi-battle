# Content schema

Formats are defined, with examples, in step 2. Conventions agreed so far:

- Location: `Assets/StreamingAssets/content/`, listed in `manifest.json` (`schemaVersion`, `contentVersion`, files).
- Ids: lowercase snake_case, permanent (saves and analytics use them).
- Player-facing text: text keys, each with `mr` and `en`. Marathi is the default.
- Assets: referenced by Addressables key, never by file path.
- All tuning numbers live in data and are range-checked.
