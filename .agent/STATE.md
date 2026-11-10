# Goal
COMPLETE: second vivid Roblox Simulator hub, separate scene; visuals only. Previous StarlightHub and its assets unchanged.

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
