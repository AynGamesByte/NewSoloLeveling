# Goal
CURRENT SHADER COMPLETE: User wants atlas colors + assignable stud normal, constant world-sized studs when scaling cubes, similar to screenshot. Added Assets/Game/Shaders/AtlasWorldStuds.shader; palette UV0 independent of box-projected normal. ObjectLocked metric local coords account for matrix axis lengths; optional true World. StudSize metres, StudsAcrossTexture, strength, offset, metallic/smoothness.
- Actual Editor initially verified ForestTest clean through MCP, then local HTTP8080 server died (Unity remains open). Focused reconnect failed. Start-Process existing MCP exe was blocked by policy; DO NOT circumvent server-launch block. Told user. Instead legitimate Editor authoring script uses autoimport/request callback, no server launch.
- New Assets/Game/Scripts/Editor/AtlasWorldStudsSetup.cs builds only new Materials/WorldStuds/AtlasWorldStuds.mat with existing Imphenzia palette + Soft studs normal(singlecell), leaves original BrainrotAtlas/materials/scene alone. Request trigger Library/WorldStuds/Request.txt, InitializeOnLoadMethod consumes it after compile. Menu Tools/Materials/Create Atlas World Studs Example And Preview.
- Actual Unity PreviewRenderUtility Render(true) created Captures/AtlasWorldStuds/ScaleAndRotation.png, visually inspected: studs stable2/m across6 cubes incl x4/y3/rotated/mirrored/World. Final compiler0errors, SRP Batcher code0 PASS, all4 passes present, instancing enabled. Initial batching code1 occurred before final import/compile readiness; after Editor focus/reimport passes without shader changes. Report Captures/AtlasWorldStuds/Validation.txt.
- Docs/AtlasWorldStuds.md explains UV0 atlas, parameters, NormalMap/Repeat/mips, onecellvs8grid normal; protected3 SHA256 (BrainrotAtlas/ForestTest/PrismStuds) unchanged. No WebGL build/wholeConsoleclean claim (MCP errors existing). Existing Stud.png importer(Default,sRGB) untouched; example uses already-correct Soft studs normal. No commits/packages/scenes edited. No pending authoring request.

PRIOR COMPLETE: Four AI difficulty presets requested; user chose Normal (softer than current) as default. Implemented embedded serializable Easy/Normal/Hard/Nightmare in existing BrainrotCombatTuning; shared asset saved Normal via verified live MCP. Hard identity preserves polished baseline. No animation/player stats/level unlock changes.
- AI now uses effective pauses, combo length/chance/gaps/recovery, special weights/cooldowns, reactions, group caps/contact spacing. Easy1attack/1attacker; Normal1–2/1; Hard/Nightmare1–3/2. All10 moves remain available on every preset.
- Actual DifficultyExercise22PASS: Library/BrainrotDifficulty/PlayMode.txt, four6-enemy crowds16s each, level1vs100 move-weight and stat preservation. Starts11/14/23/23,maxattackers1/1/2/2,maxseries1/2/3/3. Run via Library/BrainrotDifficulty/Run.cs.txt.
- Added NUnit profile progression/Hard identity test; EditMode16/16 succeeded,jobf67e14566ca34c21bc7defdbe5abeb06. Full73 AI regressionPASS (crowd explicitly Hard,39starts/24s,max2,8variants). No core/player code edits this task; previous161 not rerun.
- Source compiled, final Console0errors/0warnings. Protected24 files (21clips/controller/weapon/ForestTest) unchanged via SHA256; Library/BrainrotDifficulty/ProtectedBefore.json. Docs/BrainrotDifficulty.md details defaults/Inspector/level effects/validation. Final ForestTest clean EditMode/backgroundfalse. No WebGL build, commits, packages, player menu or save changes.
- Level DOES NOT gate moves or tactical weights. Does change HP/damage/posture/size/reward, normal stagger threshold10; size expands contact footprint and Heavy radius5–8 by level100 (CharacterCombat.CurrentAreaRadius). Explain distinction in final.

PRIOR FOLLOW-UP COMPLETE: Polished all animations/combos on actual Pipi Kiwi; Bull Rush double retreat readable; calm Idle/Walk/Run preserved.
- Actual Play Mode review: all21 clips and6 real AI combos on Pipi Kiwi; gameplay+side cameras, VFX off. Replay/contact sheets/CSV: Library/BrainrotPolish/{Before,After}/index.html.
- Changed dash3.6m/.26s, 43–48degree lean instead of 80degree flips. Bull two3.2m/.26s retreats, .12s pauses, planted aim, 1.2s charge (.46–.74 contact), one skid recovery.
- Air/Heavy/Body apex2.6/3.15/3.7m; Sweep/Body landings lifted out of floor; Heavy distinct stomp. Worker /root/polish_motion finished source and Docs/BrainrotPolishReview.md. Root owns all Editor calls.
- NPC-only TryEnemyComboAttack branches eligible recovery. Ordinary approach clearance1.75m; Body travel delayed to descent; Bull separates after hit. Group spacing/parry retained.
- After initially failed only DashBack->Air hit: upright clearance stopped diving body too far away. Fixed and applied airLandingClearance1.25m, airTravel4.6m, real selection reach. Final After49PASS; EditMode15/15; fullAI73PASS (38 starts/24s, all10 variants,max2); player161PASS. All current code compiled, Console0errors/0warnings.
- New editor-only BrainrotPresentationChecks.cs integrates replay and miss/parry assertions into existing harness. Full check now evades only after actual rush heading lock.
- Quiet/player hashes Library/BrainrotPolish/ProtectedBefore.json: all13 matched. No quiet3/player asset edits. Shared CharacterCombat added NPC-only recovery-branch API, existing player161 regressions passed.
- Helpers: Library/BrainrotPolish/RunAfter.cs.txt; Library/BrainrotBattleground/{RunPlay,RunPlayerChecks}.cs.txt. Final reports copied Library/BrainrotPolish/{FullCombat,PlayerRegression}.txt; Docs/BrainrotPolishReview.md updated. Finished ForestTest clean EditMode, runInBackground false, Console checked. No build/all70 visual review claimed. Existing ForestTest git diff and BrainrotAtlas changes preserved; scene file timestamp predates Before capture. No Git commits/branches.

PRIOR COMPLETE: Full shared AI/animation overhaul for all 70 Brainrots: unified AI, 10 attacks, 21 shared clips, long safe Dash, mandatory two-retreat Bull Rush, 1–3 combos, max 2 attackers, readable contact windows.

Follow-up COMPLETE: user requested calmer ambient movement. Only Idle/Walk/Run assets regenerated; cycles 2.2/1.1/.6s, roll max1/4/6deg, scaleY .995–1.008/.98–1.025/.97–1.045. Source AuthorLocomotionClips separated, menu Reauthor Idle Walk Run Only. Combat/AI untouched:22 protected SHA256 hashes matched. Compiled and observed actual ForestTest Play Mode (4 wandering actors with small deformation); GameView Library/BrainrotCalm/GameView.png. No broad test rerun needed for curve-only follow-up.

# Current work ownership
- Root: WeaponData windows;CharacterCombat/HitDetection integration;telegraph/VFX;tests;all Unity operations.
- /root/brainrot_ai:BrainrotEnemy + new BrainrotCombatTuning,style references in old editor tools/checks. No Editor calls.
- /root/brainrot_animation:BrainrotBattlegroundSetup/Motion/Diagnostics;Docs/BrainrotBattlegroundCombat.md. No Editor calls.
- Indices0Light,1Right,2Left,3Air,4Tornado,5BullRush,6Sweep,7Frenzy,8BodySlam;Heavy=-2 via weapon.heavy.
- Optional AttackDefinition.activeWindows;ContactWindowCount/ContactWindow. AI MoveAttack(t,previous) handles physical movement;MoveDash(delta) validates AND moves (no double move). TryEnemyDash supports independent retreat legs.

# Current verified Editor
- Started installed Unity6000.3.6f1 hidden(native exe);project C:/Users/user/NewSoloLeveling. MCP autostart successful at127.0.0.1:8080/mcp.
- Live execute_code health:ForestTest clean,EditMode,correctproject,roots Player/TrainingSentinel/Brainrot Spawns. Initial console4 existing URP _GrabTexture import errors.
- Python C:/Users/user/AppData/Local/uv/cache/archive-v0/-tqKc23fq0hhIKWS/Scripts/python.exe;Library/visual_mcp.py code/read;Library/StarlightHub/hub_mcp.py console/refresh.
- Root task files Library/BrainrotBattleground:Health.cs.txt,editor.log,PlayMode.txt(test output pending).
- Initial Git clean. Editor startup dirtied BrainrotAtlas.mat shader→studs (unrelated;preserve until provenance understood).

# Current progress / next
- Root authored multiwindows,fast actor area sweep,NPC floorclamp contact proxies,compact AoE radius,NPC short blends,dashVFX,window-aware warnings.
- Authored NUnit BrainrotBattlegroundConfigurationTests + isolated PlayMode BrainrotBattlegroundChecks;not yet compiled/run.
- Animation source ready Apply():21clips(existingGUIDspreserved),sharedcontroller/config/all70prefabs;not yet invoked.
- AI completed by root after agent stopped. Styles fully removed,editor/tests migrated. Apply() ran successfully over70prefabs;ForestTest remained clean.
- EditMode NUnit15/15 passed:BrainrotBattlegroundConfigurationTests + existing CombatConfigurationTests. Library/BrainrotBattleground/EditMode.json.
- Full actualPlayMode scenario72PASS,0FAIL:all10attacks,3Tornado contacts,Frenzy,parrycancel,no delayedhits,jumpHeavy/Sweep,4Dash3.4m,Bull2x3m + charge>7m,cliff/wall refusal,max2crowd37starts/24s. FullCombat-PASS.txt.
- Found intermittent submillimetre tail step falsely obstructed:SafeTravel directionepsilonfixed1e-10;defer tinyNPCdashmoves untilCCcanrepresent them. Added focusedregression and returnfromoutsideleashcase.
- 20authoredposePNGs rendered and6inspected;2actualGameViewcrowdshots inspected,Crowd_0/1.png. No VFX neededforposegallery.
- Editorcrashedonce atnative ExitPlayMode/RestoreSceneBackups;editor.log retained. Restoreoriginalscene now delayCall aftertransition;restartedinstalledEditorhidden PID14432,log editor-restarted.log. Await realMCPhealth/retest.
- FINAL: current source compiled; EditMode 15/15 PASS; final full AI PlayMode 72 PASS, 0 FAIL, 36 attacks/24s, 9 variants, max2 attackers; focused tiny-step/Bull/leash PASS; existing player regression161 PASS. Reports in Library/BrainrotBattleground.
- FINAL Editor: ForestTest clean, EditMode, not compiling, runInBackground restored false; Console0errors/0warnings. No changes to original scenes, Packages or ProjectSettings.
- After crash preserved new Assets/_Recovery/0 (2).unity via native recovery dialog Yes; existing backups untouched. Temporary BrainrotMcpRecovery.cs/.meta removed, full AssetDatabase.Refresh fixed stale compile graph. Live MCP healthy after restart. Delayed scene restore and subsequent Play exits validated.
- Docs/BrainrotBattlegroundCombat.md documents Inspector parameters, all moves, commands, validation. No WebGL build/browser profiling. No Git commits/branches/push.
- Finish EditMode originalscene restored,no transient objects saved. No Git commits/branches/push.

# Prior completed hub task (reference only)
Second vivid Roblox Simulator hub,separate scene,visuals only.Previous StarlightHub assets unchanged.

# Delivery
-New scene Assets/Game/Scenes/PrismSimulatorHub.unity, saved clean and open in Edit Mode.
-33 editable cube-built prefabs in Assets/Prefabs/Hub/PrismCarnival.
-All8requestedzones:arrivalplaza/crystal,leaderboard3statues,weaponshopNPC,premium3weapons,upgradegauntlet,rebirthreactor,6portals(4sealed),personaltrainingbase.
-8unique collectible boss projections in8individual slots;8expansionplots.Each station has trainingmat/TrainingStandAnchor,level androt-per-hit placeholders.No passivecollectors,no mechanics.
-Captures/PrismSimulatorHub/index.html:18real views(17Unitycameras+actualGameView).README.md:editing/scope. Validation.txt,PlayMode.txt,Rendering.txt,ProtectedVerification.txt.
-New editor-only PrismHubBuilder/Composition/TerrainPrefabs/TrainingPrefabs/MarketPrefabs/ChampionPrefabs/PortalPrefabs/RitualPrefabs/Review/SignBake.cs;new PrismStuds.shader.
-Palette32colors128x64 PNG,studtile64x64withmipmaps,separatefromoriginalatlas.Oneopaque material withpaletteUV0/energyUV2+onefontmaterial.
-Editable sourcecubes/TextMesh retained withdisabledRenderer; Baked_Geometry/Baked_Signs displaymeshes.Closed_Seal separatelybaked andswitchable.Own nested modules/projections remainseparateprefabs.
-Native Animation rotates/bobs crystal;24bounded meshParticleSystems. No custom runtime gameplay scripts or packages.

# Validation evidence
-21nativeCharacterController routes PASS,2915moves/380.5m;includes8trainingstandapproaches,height2.1/radius.39/step.3.
-0gameplay/missing scripts,0missingglyphs,shaderchecked,4Volumeoverrides persisted as subassets,cameraVolume layerchecked.
-49244static triangles;2sharedmaterials;207activeRenderers(includingparticles).Before signbake365renderers.
-EditorDX12 sameGameView sample:296drawcalls/281batches ->201drawcalls/186batches afterstaticfontbake. NotbrowserFPS.
-Particlehardcap309,24emitters;221alive duringstillcaptures;225alive duringPlay.One directionallight,no pointlights.
-PlayMode savedscenePASS,frames17932->27136,core rotationdelta147.4deg,AnimationisPlaying. Console0errors/0warnings.
-ReturnedEditMode,runInBackgroundrestoredfalse,scene savedclean,temporaryroots0.
-ProtectedBaseline.json SHA256:210filesmatchedafterfinalwork(previous StarlightHub scene/library,ForestTest,source ImphenziaPNG).Originalatlas andpreviousvariant untouched.
-No WebGL build/browserFPS profiling, no ProjectSettings/Packages/buildlist changes, no commits/branches.

# Important authoring details
-Streetmachines movedto(-10,0,-7)yaw-40 and(10,0,-7)yaw40 forfirstcamerareadability;camera(0,3.3,-23.2),pitch16,FOV60.
-Removedcoplanargrass/bodytopz-fighting; movedplantersoffchampionapproach andlampsoutofstatuesightlines.
-Signs nativeglyphmesh shadowsmustbakebeforefaces(transparenttext alpha order).SDRRenderTexture screenshots correctlymatchGameView; HDR readback madeincorrectlydarkPNG,notusedfinal.
-VolumecomponentsmustAddObjectToAsset whencreatedbeforeVolumeProfile asset; finalnewprofilecorrect. Do not alteroldhub/profile.
-Rebake:selectnewPrism prefabasset,Tools/Prism Simulator Hub/Rebake Selected Editable Cubes.NeverrerunRefineNewLibrary overfutureartist edits.
-New fontmeshes use existingoldhubstaticRoboto/fontmaterial read-only. No font/TMPimports.

# Live tools
-Healthy verified existing UnityMCP HTTP127.0.0.1:8080/mcp;instanceNewSoloLeveling@2ea2681444326941,Unity6000.3.6f1URP.
-Python C:/Users/user/AppData/Local/uv/cache/archive-v0/-tqKc23fq0hhIKWS/Scripts/python.exe Library/visual_mcp.py code Library/PrismHub/Command.cs.txt.
-Coreconsole helper Library/StarlightHub/hub_mcp.py console.
-Force importnewfiles AssetDatabase.Refresh(ForceSynchronousImport),allowdomainreload.
-view_image cachesoverwritten paths;freshcopies in Library/PrismHub.
-Baseline roughimages preserved in Captures/PrismSimulatorHub/Baseline;finalgallery referencesrootnumbered01..18.
