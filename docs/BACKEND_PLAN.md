# Backend plan (build after local v1)

No backend code now. Gameplay talks only to interfaces.

| Feature | Interface | v1 (local) | Later |
|---|---|---|---|
| Content | IContentSource | LocalJsonContentSource | Firestore or REST |
| Tuning, A/B tests | IRemoteConfig | shipped defaults | Remote Config |
| Assets | IAssetProvider | local Addressables | remote catalog (Firebase Hosting or Cloudflare R2) |
| Analytics, crashes | IAnalytics | debug log | Analytics + Crashlytics |
| Ads | IAdService | no-op | AdMob |
| Save | ISaveSync | local file | cloud sync |

## Phases
1. Remote content: download by `contentVersion`, validate, cache; fall back to shipped content if invalid or offline.
2. Remote Config and A/B tests.
3. Remote Addressables catalog: new heroes, skins, animations, maps without an app update.
4. React admin panel: edit levels, characters, balance, events; draft, publish, rollback.
5. Live events, analytics, Crashlytics, force-update.
6. AdMob: banner on menus only; interstitial every 2 levels, never after a defeat; rewarded for retry +1 unit,
   double loot, revive hero.
7. Possible online/multiplayer modes.

Not in v1: login, IAP, multiplayer, iOS.

## Rules that keep v1 ready
- Content ids are permanent: never reuse or rename one.
- `schemaVersion` changes only with a format change; the app rejects versions it does not understand.
- New asset types or behaviours still need an app update; new data and new assets of known types do not.
