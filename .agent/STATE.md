# Goal
Visual-only anime combat using purchased Flipbook/AllIn1 and existing Feel. Latest request fulfilled: authored +10 levels button/F8, actual visual growth with progression and stronger anime accents; expanded Play Mode validation passed.

# Relevant Files
- Assets/Game/Scripts/Runtime/Presentation/CombatFeedback.cs: existing event/time-scale owner; profile and pool integration.
- CombatVisualPool.cs in same folder: 38 warmed instances, delayed release effects and reuse.
- CombatFeelTarget.cs in same folder: pilot model-only bend/recoil/death flight.
- Assets/Game/Scripts/Runtime/Controllers/CameraController.cs: bounded kick/FOV/tilt/recoil, collision.
- PlayerController.cs: movement uses unperturbed camera LookRotation.
- Assets/Game/Scripts/Runtime/Configuration/CombatVisualProfile.cs: editable layers/camera/tiers.
- Assets/Game/Scripts/Editor/CombatVisualSetup.cs: purchased derivative authoring, saved ForestTest only.
- Assets/Game/Scripts/Editor/Tests/CombatFeelChecks.cs: extended existing harness.
- Assets/Game/Configs/CombatVisualImpact.asset: Awakening/Hunter/Monarch/Overdrive; editable levelToSpectacle curve (1/11/31/61 -> 0/1/2/3).
- CharacterProgressionUI.cs / Editor/CharacterProgressionSetup.cs: editable TEST +10 LEVELS button in character panel and F8 shortcut. Normal XP/points, no auto-spend; enabled only in ForestTest.
- Assets/Game/Prefabs/Effects/AnimeImpact/, Assets/Game/Materials/Effects/AnimeImpact/, Assets/Game/Shaders/PurchasedFlipbookWeb.shader.
- ForestTest.unity and Pipi Kiwi.prefab: targeted overrides, no scene rebuild.
- Tools/CombatFeel/VisualAssetResearch.md, Tools/CombatFeel/VisualImpact_RU.md.
- Captures/CombatVisualSlice/CombatFeel-Passed.txt and screenshots.

# Established Facts
- Unity6000.3.6f1, URP17.3, WebGL OpenGLES3. Live MCP used to author and validate assets.
- CombatFeedback remains sole hitstop owner. Physical BrainrotKnockback and damage/contact windows preserved.
- Dramatic reactions enabled on all70 brainrot prefabs. Death distance/height/duration/hold/shrink/mask and compression copied from Pipi Kiwi. Existing ordinary hit preset tuning retained per prefab.
- CharacterCombat/HitDetection changes only pass presentation context/read-only blade motion.
- Slash: AllIn1 Slash Blue mesh/8 sparks. Parry: Blue Impact crossed lines/delayed ring. Contact/death: Flipbook Explosion Magic. Landing: Toon Explosion wave/streaks.
- Original Impact01 candidate too small in Game View; Contact Flash replaced with Explosion Magic, retaining GUID/material filename.
- Max32 particles/system, fixed pool, no per-hit Instantiate/materials. Derivative copies strip audio/demo behaviours and exclude GrabPass.
- AllIn1 gradient subassets retained by CopyAsset. Own Flipbook shader target4.5 changed to3.5; browser compatibility still unverified.
- Contact offset0.45m toward camera; pilot flash45ms. Landing burst also offset0.45m upward.
- Four interpolated presentation tiers; ForestTest follows player progression through editable mapping. Manual spectacleTier still usable if followPlayerProgression disabled. No hitbox growth.
- Enlarged arcs/contact, Blade Echo from Flipbook Slash02, Pressure Ring from AllIn1 ImpactRing, violet Posture Shatter from Flipbook ImpactMagic. Unlock thresholds and ground anchors on profile layers. Swing FOV widen followed by contact punch; late-flight volume-conserving stretch.
- Vendor originals, audio, Packages and ProjectSettings untouched.

# Completed / Evidence
- Last completed Play Mode Feel suite: 73 PASS and terminal RESULT: PASS; copied to Captures/CombatVisualSlice/CombatFeel-Passed.txt. Includes all70 settings, five rarity deaths, real mouse button click and F8, normal +10 levels/points, visual growth with unchanged STR/contact radius, max-tier contact/stretch and fixed pool return.
- Covers actual Animator contact/parry, camera FOV during hitstop, restored lens/control basis, pool recycling, physical recoil, wall/ledge, death once, model-only flight and reset.
- Viewed final Hit_Release, Parry_PlayMode, Defeat_Flight and Defeat_Landing screenshots. Fixed test camera; moving camera not video-reviewed.
- Interrupted reports do not count as passes. No broad suite or WebGL build performed.
- Final live MCP: intended project, ForestTest, Edit Mode, compile=false, timeScale1, four tiers/follow binding/test button enabled. Console0 errors/warnings. Scene dirty=true after Play; dirty components include R15/weapon Renderers. Authoring saved before tests; do NOT blindly save or discard this dirty scene.
- Code diff check has no whitespace errors. Unity-authored new scene components contain five standard empty m_Name trailing spaces; no manual scene YAML cleanup. Vendors/Packages/ProjectSettings unchanged. User's AGENTS.md preserved.
- Camera and asset research agents finished; no additional delegation needed.
- Progression test button agent finished two assigned UI/setup files, integrated by root through Editor. TestProgression_Button and Overdrive hit/release/parry/death/landing screenshots viewed. Parry/death/landing high-tier shots use enabled gameplay camera; no video/manual input feel assessment.
- Pure-managed pool now rebuilds on OnEnable after Editor script reload; serialized orphan pool is disabled/retired, preserving one current pool.

# MCP Access
- Unity tools absent from exposed list; existing cached HTTP server accessed through Library/visual_mcp.py.
- Python: C:/Users/user/AppData/Local/uv/cache/archive-v0/ccYbANml20O5XQJa/Scripts/python.exe.
- Helper: python Library/visual_mcp.py code Library/example.cs; JSON custom-tool args supported.
- Existing mcp-for-unity.exe restarted hidden with --transport http --http-url http://127.0.0.1:8080 --default-instance NewSoloLeveling --project-scoped-tools; no installation.
- User reconnected Editor after server restart. Real read-only code and Console calls succeeded. No need to keep health-polling.

# Next / Limits
- Manual moving-camera evaluation of the three slice events; then extend approved reaction to other enemies/weapons.
- Browser tool returned no browsers. No WebGL build, browser shader/rendering, FPS/overdraw/memory/device validation.
- Death rollout authored via CombatVisualSetup.ApplyBrainrotDeathReactions, with preflight before any saves. CombatFeelSetup also enables reactions and strong death compression for newly generated brainrots.
- Death rollout suite passed. Common and Cosmic flight screenshots viewed; final Console0 errors/warnings. Editor assembly reload was locked only for the final validation pass and explicitly unlocked afterward. No all8 weapon validation claimed.
- Before validation ensure refresh succeeds and Editor state confirms compile/reload finished. A No active instance refresh must not be treated as compilation success. Existing harness: Play, settle8s, Library/visual_resume_locked.cs; always call Library/visual_unlock.cs after terminal report. Source edits while locked are NOT compiled until unlock + successful refresh. No second runner.
- Final test issues fixed: old pilot corpse must be reinstantiated after timed Destroy; harness delays require float yields; FOV test measures the observed peak rather than a single frame near recovery. Successful73 PASS supersedes failed intermediate reports. Reload lock explicitly released.
- All work local; no commits/branches/destructive Git authorized. Preserve unrelated Assets/_Recovery from user's Editor restart.
