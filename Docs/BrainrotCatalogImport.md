# EscapeWave brainrot catalog

`SoloLeveling.Brainrots.Editor.BrainrotCatalogImport.Apply()` authors the checked-in
`Assets/Game/Configs/Brainrots/EscapeWave/SourceCatalog.json` snapshot as editable
ScriptableObjects, display prefabs and direct Sprite/AudioClip references. Reruns
preserve authored definitions and only fill missing asset references. No
Addressables dependency or access to EscapeWave is required after migration.

The source has 87 definitions and eight mutations. Its economic fields are retained:
income = base income × growth^(level−1) × mutation multiplier; upgrade cost = ceil(base
cost × growth^(level−1)); sale price = floor(income × 0.5).

69 definitions reuse the current game's meshes and shared palette. Eighteen missing
species use the two imported Uncommon/Rare FBXs, with derived meshes mapped onto
the current palette. Display prefabs contain no combat, spawning or collider
components. All 87 original icons and voice clips are included. Source asset GUIDs
and metadata are preserved for imported dependencies.

Source corrections:

- Admin's `MOD_7.asset` incorrectly reused Money's `MOD_6` ID. Admin is imported as
  `MOD_7`; `sourceId` retains its original value.
- Tim Cheese exists in this game's combat roster but has no EscapeWave definition.
  `BR_LOCAL_TIM_CHEESE` uses the source's starting Common economics (income 2,
  growth 1.15, upgrade cost 10, cost growth 1.3). It has no source icon or voice clip.
- Some source particle prefabs have missing mesh/material references. Their native
  particle systems are retained, with missing meshes displayed as billboards and
  missing materials replaced by a valid mutation material. Admin's missing effect
  control script is removed from the generated display prefab through the Editor.

`SourceCatalog.json` records original definition locations, direct dependency
paths, values and unresolved source GUIDs for review. URP package references are
resolved by Unity rather than copied from another project's package cache.

The existing combat prefabs, spawners, combat levels and balance assets are not
changed by catalog import.
