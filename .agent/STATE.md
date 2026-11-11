# Goal
Integrate the latest bright PrismSimulatorHub into ForestTest at the user's blue entry apron. Compact rectangle80x64, all zones, physical exit into the existing forest. Current work is local only; no Git history operations.

# Current state
- Live MCP verified: NewSoloLeveling@2ea2681444326941,Unity6000.3.6f1,ForestTest clean at start,EditMode. Native mcp__unityMCP tools now available; use execute_custom_tool execute_code parameters{action:"execute",code:...} and native camera/read_console. Python helpers below remain usable.
- Built new root PrismHub_Compact_80x64 at world(0,0,-24), boundsX±40,Z[-56,8],floorTop0. Scene currently DIRTY due our authoring, NOT SAVED YET. Existing sourcePrism/Starlight scenes/prefabs untouched.
- Forest gateway is world(0,0,13),clearwidth13.8m. Bridge now connects hubNorthZ8 through existinggate. Old Training platform±13 atorigin preserved inactive; its borders blockednewroute. Old Forest_Level/MyForestNew alreadyinactive beforetask, leftunchanged. CubeBiomes_World active.
- Player moved to arrival rootlocal(0,-26), worldZ-50,groundderivedY+.08. Existing maincamera shiftedsameDelta. TrainingSentinel relocated(-8,.08,25) beyondforestgate,sameentity/behavior.
- Local Volume atHub uses existing PrismAtmosphere sharedprofile,priority20,box80x24x64,blend8 vsForestglobalpriority10. No global lighting edits.
- SourcePrism sourceprefabs retainlinks. All8activeprojection+8reserveplots,6portals,shopNPC,premium3,champion3,upgrade,rebirth,crystal/arrival.

# Ownership / relevant files
- Agent /root/compact_hub_layout (level_designer) DONE: only new Assets/Game/Scripts/Editor/CompactPrismLayout.cs partialPrismHubBuilder. API CreateCompactPrismLayout(parent),GetCompactPrismWalkTargets(layoutRoot). NoEditorcalls,assetwrites or originalfilechanges. Do not spawn QA agents.
- Rootnew Assets/Game/Scripts/Editor/ForestCompactHubBuilder.cs:scene-only foundation/rectperimeter/bridge/signs/localvolume,sourcepalette mesh+materialread-only;Apply requirescleanForest andrefusesduplicatehub;Undo singleintegration.
- Rootnew ForestCompactHubReview.cs:nativeCC reachabilitygrid+walktests,8Editorcamera captures,ValidateAndSave menu. Capture just requested. No newruntime scripts/packages/shaders.
- Layout: shop(-28,-23)yaw225,premium(28,-23)135,upgrade(13,-24)150,rebirth(27,-9)90,champion(-30,-5)-90,crystal(-10.5,-8),arrival(0,-26). Portals3x2 atx-31/-21/-11,z9/23. Training right atx12.5/19.5/26.5/33.5,activez3/10(backtoback),reservez20.5/27.5. Centralx±3clear.
- Agentdisabled stalePersonalTrainingCollection bakedwalls/floors/text oninstance, keptnestedstation/projectionbakes,reenabled collection-ownedsource label renderers; all prefab assets unchanged.

# Evidence / preservation
- Library/CompactForestHub/ForestTest.Before.unity copy ofclean sourcebeforeedits. ProtectedSource.json SHA256 allPrismCarnival files+Prism/Starlightscenes; verifyatfinish.
- Sourcepreview Captures/PrismSimulatorHub/01_Spawn_GameCamera.png viewed. BeforeSceneView.png currentForestapron matchesuserimage.
- Createdtemporary native screenshot Assets/Screenshots/screenshot-20261111-002130.png then copied to Captures/CompactForestHub/BeforeSceneView.png and removed onlythatownPNG/meta.
- Sources compiled,Console0errors beforeBuild. Build actualMCPsuccess hubchildren8,sceneDirtytrue. LocalNavMesh notrebaked; playerusesCC, physicalroutevalidation planned.

# Next
1.View Captures/CompactForestHub/01_Arrival.png,02_RectangularOverview.png,03_TopLayout.png; fix ownedlayout/geometry ifneeded (preserve sourceassets).
2.Run ForestCompactHubBuilder.ValidateWalking(); inspect Captures/CompactForestHub/Walking.txt. Grid usesactualplayerCC dimensions,Env layer10,Actor9 ignoredonlyfortemporaryprobe; tests allWalkTarget +Forest out/back. Onfailidentifybadcollider/anchor,adjustscenetoactuallypass.
3.Save validated Forest via SaveValidatedScene (rerunsvalidation;avoidrepeatifpassed canEditorSceneManager.SaveScene directly). Capture finalviews once aftermeaningfuliteration.
4.PlayMode briefactualGameView/spawn/exitifpossible, restoreGPpause/user settings (priorGPauto pause onlostfocus); no network/Gameplaycode changes. Sourceoriginalscenesremainread-only.
5.Verify sourcehashes, originalforestrootsunchanged exceptexplicittraining/player/camera positions+newroot. No missing scripts/errors. Docs/gallery report withclickablepreview. Finish savedForestEditMode andreportlimits (noWebGLbuild).

# Tools
- Python C:/Users/user/AppData/Local/uv/cache/archive-v0/-tqKc23fq0hhIKWS/Scripts/python.exe Library/visual_mcp.py code Library/...cs.txt; read mcpforunity://editor/state. HTTP127.0.0.1:8080/mcp.
- Library/StarlightHub/hub_mcp.py console/refresh/tool JSONargs.
- Native manage_camera screenshotcapture_source scene_view emitsassetunderAssets/Screenshots; cleanupowncaptureaftercopy. Prefer editorcapturehelper writesCaptures directly.
- After newfiles ForceSynchronousImport AssetDatabase.Refresh once; allowdomainreconnectbefore adaptivefollowups. NeverlaunchblockedMCPserverhelper; currentserverhealthy.

# Prior completed work (do not regress)
Shared70Brainrot AI/21clips,calmIdle/Walk/Run,polishedBull2x3.2m retreats/dash3.6m,4difficultyprofilesNormaldefault. Lastparryfixruntime CharacterCombat/BrainrotEnemy/BrainrotTelegraph:closingframegrace,newpressafterblock,successrecovery,accurateHeavy/Bullcue;26+73+161PASS. Docs/ParryReliability.md.
AtlasWorldStuds.shader and examplematerial +Editorpreview completed separately; don'talter.
