# Goal — COMPLETE
Polished user's ForestTest hub layout with rich Roblox simulator VFX. Services west; base and portals east. Visuals only. Work local; no commits/branches/packages.

# Delivery
- Active saved scene Assets/Game/Scenes/ForestTest.unity, clean Edit Mode. User's unsaved original layout preserved in Library/HubPolish/ForestTest.UserLayout.unity; after reconnect copy ForestTest.Reconnected.unity.
- New editor scripts PrismFestivalVfxLibrary.cs, PrismFestivalLayoutPolish.cs, PrismFestivalReview.cs. New editable Assets/Prefabs/Hub/PrismFestivalFX library:15VFX,2decorprefabs,materials,HDRramps,6portalframe meshes,localVolume.
- 36effectgroups/99nativeParticleSystems,max2336,1420alive in final simulatedcapture. Animated portals, aura rings, lightning, ascending spirals, relic comet trails, volcanic pixel flame, star fountains. Installed AllIn1 assets read-only. No runtime gameplay scripts/economy/UI added.
- Slightly aligned user's existing modules. Collection local(9.3,0,14.25)yaw90,8active+8reserve withinfence. All6portalx12/22.5/33,z-24/-10.5,yaw180,first2open,last4sealed. Entrance sourcegateparts localZ+3 moved awayfromboulevard. Sourceprefablinks andeditablecubes retained.
- Old portal flatmembrane replaced onlyin scene with FestivalFrame_NoStaticMembrane; Closed_Seal remains separate. Existing sourceBakedGeometry disabledoninstance.
- Gallery/report Captures/PrismFestivalPolish/index.html andREADME.md:10HDRUnitycamera views,1actualGameView returningfromforest,baseline3shots,beforeafter slider. CapturesHDR fix usesDefaultHDR+RGBAFloatreadback+gammaPNG.

# Validation
- All60nativeCCroutes PASS (13175moves/1854.5m),including8trainingstands,reserves,allservices,portals,forestout/back. SeeWalking.txt. No missing scripts,allreferencedshaderssupported.
- Playobservations frame92496->391448,1384alive;finalactualGameView capturedframe340830,1400alive. User/editor returnedEditbeforefinalexit; finalframe34/0alive isNOT runtime evidence. Report accuratelydistinguishes.
- Console final errors query returned0; pre-existingnegativeBoxCollider warnings outsidehubremain. Priorfullconsoleonlywarnings. No fixesoutsidehub.
- SHA256652protectedPrism/Starlightlibrary/scenefilesunchanged,Preservation.txt. No previoushubatlaschanges.
- Application.runInBackground and PlayerSettings.runInBackground explicitlyrestoredfalse inEditMode; ProjectSettingsdiffempty. No camera/playerPlaychangespersisted.
- NewC#diffcheckclean. Fullscenediffcheck reports Unity-generated emptyvalue trailingwhitespace; doNOTmanualrewriteYAML.
- NoWebGLbrowserbuild/FPSprofilingperformed.

# Access
MCPHTTP127.0.0.1:8080/mcp verified healthy afteruserreconnected. Python C:/Users/user/AppData/Local/uv/cache/archive-v0/-tqKc23fq0hhIKWS/Scripts/python.exe Library/visual_mcp.py code Library/HubPolish/X.cs.txt; console Library/StarlightHub/hub_mcp.py console. NativeUnitytoolcatalogabsentbutbridgeworks.
Agent festival_vfx finished,onlynewlibrarysource;rootexclusiveEditor. Do not reapplyApply() overuseredits (guarded). New prefabs art-tuned independently,BuildLibrary skips existing assets. Preserve user Assets/_Recovery/0 (3).unity (appeared afterEditorrestart),notourartifact.
