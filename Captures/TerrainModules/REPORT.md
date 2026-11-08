# CubeBiomes ? modular terrain conversion, 2026-11-08

The active level now uses semantic Nature prefab instances instead of individually placed palette cubes.

## Backups
- Assets/Game/Scenes/Backups/ForestTest_BeforeTerrainModules_20261108_131950.unity
- Backups/CubeBiomes_BeforeTerrainModules_20261108_131951.zip ? 1,029 entries, CRC verified.

## Reused library
- User-authored Forest/Borders/Border_001.prefab, Border_002.prefab, Border_003.prefab are the three source forms. Their GUIDs are unchanged.
- Source cap angles now match body angles. Cap bounds cover the complete solid support with at least a 5% overall width/depth margin; small overlap prevents visible seams.
- 15 actual Prefab Variants reference these sources for Conifer, Autumn, Winter, Dead and Volcanic palettes.
- 18 functional terrain prefabs cover terraces, slopes and zone ground (three for each biome). Terrain_* assets reside beside the existing Borders prefabs.
- Four reusable scenery prefabs added under NaturalProps: SpringPool, LeafCarpet, LavaVein, LavaPool. Their 11 scene instances replace the final 16 loose scenery cubes.

## Scene result
- 515 standalone Landform cubes replaced with 210 module instances; one additional Border_001 instance closes the gap left when a forest backing section was extracted into an asset. Final Landform module count: 211.
- Six zone ground slabs now use terrain prefabs as well.
- Active CubeBiomes_World has zero outermost palette-cube prefab instances. Cube children within the module prefabs remain editable, retain the atlas and have their original nested palette links.
- Existing library-based gates, rocks, vegetation and landmarks remain prefab instances.
- Source scales and broad layout retained through nonuniform module scales and Y rotations. Lower terraces and slope physical bodies retain the original world-space collider geometry. Cliff profiles use the user's detailed forms.
- Removed the former separate scene strata groups: those details now live within the reusable cliff assets.
- Shifted a conifer cliff and gateway shoulder enough to clear a spawn's immediate area. Closed the extracted forest boundary gap with an existing module. Main route and side routes remain clear.
- Hidden historical versions of the level and the user's external module demonstration objects retained.

## Checks actually executed
- Unity compilation: no Console errors.
- 36 terrain library assets audited, 15 linked variants, 30 aligned overhanging caps: PASS.
- All three user-source GUIDs compared with backup: preserved.
- 2,436 route body probes, 345 discovery-route probes, 744 boundary rays, 32 spawn positions plus 256 nearby probes: PASS.
- Native CharacterController: 5,163 moves / 2,514.9m; all 18 discovery approaches both ways: PASS.
- 25 slopes: 2,030 moves / 826.1m, both directions: PASS. Winter west shoulder retains its existing +6m usable lane.
- Environment still uses one shared atlas material; no runtime environment scripts added.
- Play Mode: frames 68657 -> 134919; nine CharacterControllers; enemies and HUD visible. Console: zero errors and warnings.
- Player/camera/spawner component and transform snapshot matches before the conversion and after exiting Play Mode. runInBackground restored, scene saved and clean in Edit Mode.
- Reviewed matching gameplay-camera captures and Forest/Winter module library views. Gallery has 18 Before/After camera pairs and six library renders showing two orientations of each main form.

## Editing
- Open ForestTest and edit the module instances under CubeBiomes_World/<biome>/Spatial_Rework/Landform.
- Edit Border_001..003 for shared geometry; edit a biome Prefab Variant for regional palette changes.
- Terrain_*_04_Terrace and Terrain_*_05_Slope use unit physical bodies, so their roots can scale to fit the desired dimensions. Their cap orientation is inherited from the same root.
- New authoring code: Assets/Game/Scripts/Editor/BiomeTerrainModules.cs. Preparation and conversion have guards; do not rerun old blockout/rework generators over manual scene work.

Prefab organization improves editing and reuse. Cube children still exist at runtime; no FPS or draw-call reduction is claimed. No build or broad gameplay regression was run.
