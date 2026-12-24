# Plan

One module at a time, commit after each. Local app first (steps 1-13), backend later.
A step is ticked only after it works in Unity. Checked against BRIEF.md on 2026-12-24.

- [ ] 1. Project setup (written, not verified in Unity): Unity 6 URP, packages, folders, .gitignore, Git LFS, docs
- [ ] 2. Content system (written; engine-free tests pass; not verified in Unity): JSON formats, manifest, loader,
      validation, registry, service interfaces, save + migration, difficulty math + ScriptableObject mirror
- [ ] 3. Player controller (written; movement tests pass; not verified in Unity)
  - first: Marathi rendering test on a phone (TextMeshPro vs UI Toolkit Advanced Text Generator), bundle
    Noto Sans Devanagari (OFL)
  - third-person move/sprint/dodge/crouch, stamina, Cinemachine camera, touch joystick + buttons, event bus
- [ ] 4. Characters and animation (system written, not verified in Unity; real art waits for LFS budget): Humanoid + Mixamo steps, shared Animator + override controllers, data-driven
      spawning, Addressables groups made by an Editor script, check asset keys resolve, CC0 art + CREDITS.md
- [ ] 5. Combat (written; rules tested; not verified in Unity): talwar/dandpatta combos, bow and thrown weapons, hit reactions, knockback, health, aim-assist,
      hero special abilities, object pooling
- [ ] 6. Enemy AI (written; decisions tested; not verified in Unity): NavMesh, patrol, vision cones, noise, alert states, search, flank, call for help,
      reinforcements; infantry, scouts, cavalry, elephants (fear fire), artillery, supply carts
- [ ] 7. (written; rules tested; not verified in Unity) Squad orders (hold, attack, flank, retreat, trigger trap), tutari ambush trigger, 5 traps, slow-mo,
      camera punch
- [ ] 8. (written; rules tested; not verified in Unity) LevelBuilder + flow from JSON
  - state machine Scout > Plan > Stealth > Strike > Withdraw > Result, with tests
  - scout camera, budget placement, cover/detection meter, loot, escape zones, units left behind are lost
  - level modes (ambush, hold the pass, raid); day, night torches, fog, monsoon
  - results, fail reasons (spotted/overrun/timeout), stars per difficulty, Hard unlock, level analytics events
- [ ] 9. (written; rules tested; not verified in Unity) UI: menu, chapter map, level + difficulty select, story cards, HUD, pause, results; settings (control
      layout editor, sensitivity, aim assist, graphics presets, 30/60 fps, music/SFX, haptics, language);
      UI strings in JSON, mr default + en
- [ ] 10. (written; checked by tests; not played; history not reviewed) Content: tutorial (tutorial_step events) + 15 levels x 3 difficulties, Chapters 1-3, bilingual story
      cards, history and Marathi review (web check done: docs/HISTORY.md)
- [ ] 11. (written; rules tested; not verified in Unity) Meta: hons, XP + ranks, hero/unit/trap upgrades, achievements, daily challenge, day streak,
      economy tests
- [ ] 12. (code written; nothing seen, heard or measured; APK not built) Juice + performance: VFX, sound, music, haptics, kill-cam, 60 fps pass, ARMv7 + ARM64 APK on a
      32-bit and a 64-bit phone
- [ ] 13. Release prep for local-only v1: icon, splash, signing key, privacy policy, store listing, full
      device test
- [ ] Backend phase (BACKEND_PLAN.md)
