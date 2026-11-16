# Current task — Compact rebirth window COMPLETE
- Latest user explicitly retains attributes after rebirth. TryRebirth now resets only level1/XP0/fraction0; all four attributes, derived values and allocated/unspent points persist. Count/XP multiplier still increase.
- UI follows user's example: Сейчас -> После multiplier cards, one level requirement on progress bar, plain warning После перерождения уровень будет сброшен, button always Переродиться (disabled below20). Removed bonus text, reset/keep plates and repeated level instructions; window1120x540, confirmation likewise concise.
- Targeted prefab edits via Editor, authoring source/docs/tests updated. Visual inspected Library/RebirthWork/SimplifiedWindow.png. Existing station E access unchanged. PlayerPrefs restored exactly after preview; scene clean, Edit Mode.

# Previous task — Station access COMPLETE
- ForestTest windows now open only by hold E at RebirthReactor/UpgradeEngine, using their existing InteractionAnchor children. Radius3.4, hold.45s; shared BrainrotWorldController nearest-target/progress/one-press latch reused.
- New CharacterServiceStation.cs on those two scene objects, explicit serviceStations array on existing world controller. Editor CharacterRebirthSetup.Apply now binds both, hides rebirth HUD shortcut, sets both UI openFromWorldOnly flags, updates hints. G/C opening disabled in ForestTest; Esc/cross close. Test-scene C mode retained.
- Live checks passed: short hold/release/out-of-range, both windows, repeat press required after close, target switch resets hold, opening preserves economy/character, existing portal hold/arrival still works. Simulated C/G presses passed actual Update handlers without opening; simulated E passed world Update and opened rebirth after49 frames at.0091887 delta.
- Game View inspected station prompt and upgrade window. Final short labels: Перерождение/Прокачка; TMP measured233.53 vs243 available for rebirth. No visual hierarchy rebuild or world-object movement.
- Final ForestTest saved clean, Edit Mode, Console errors0. Original progression/economy PlayerPrefs restored exactly after tests; no build or broad suite rerun for this routing change.

# Previous task — Rebirth COMPLETE
- Fixed level20 requirement each cycle; HUD button/G; explicit confirm/cancel; input/cursor handoff with C window.
- CharacterProgression owns count, exact half-XP multiplier1+count*.5, reset level1/XP0/unspent0. CharacterStats resets four values to config startingAttribute10. Derived maxima refresh without healing/resurrection.
- Separate PlayerPrefs NewSoloLeveling.CharacterProgression.v1 saves level/XP/half/unspent/stats/count; enabled on scene player only. Supersedes historical no-character-persistence limitation below.
- New editable RebirthInterface.prefab, CharacterRebirthUI.cs, CharacterRebirthSetup.cs. Existing theme reused; scene task delta135 additions/0 removals. Other systems unchanged.
- 47 targeted EditMode tests succeeded, job9852001c1001405eb8048d6d50a756f0. Live: threshold19/20, cancel, two rebirths, base10XP->20 atx2, fractionalXP, freshAwake load, economy/weapon unchanged, C/G input handoff/frame latch.
- GameView1490x838 final window/confirmation inspected. Evidence Library/RebirthWork/Validation.txt, FinalWindow.png, FinalConfirmation.png, task-start scene backup.
- Final Play stopped, ForestTest clean, Console errors0. Original progression/economy keys restored exactly; isolated test key removed. No WebGL build/browser test. No commits/branches/pushes.

# Historical work below (earlier connection and persistence notes may be superseded)

﻿# Current task ? portals (IN PROGRESS)
- User wants six hub gates to teleport on hold E into their respective biome middles, with matching copied return portals to the hub.
- New Runtime/Controllers/PortalEndpoint.cs links scene-authored pairs; existing BrainrotWorldController handles range/nearest selection/hold/release latch and reuses hotbar prompt. CameraController.SnapToPlayer resets follow/yaw after travel. Health, XP, carried inventory preserved.
- New Editor/PortalSetup.cs, menu Tools/Portals/Connect Hub And Biomes: preflights sources, clear flat sites near z=138+250*i, hub arrivals; backs up current scene to Library/PortalWork, clones actual scene gate instances, links twelve endpoints, validates arrivals, saves ForestTest. Requires clean scene in Edit Mode. Not executed yet.
- Runtime/Editor compiled with Unity csc and existing Bee responses, isolated outputs Library/PortalWork. Only pre-existing TMP obsolete warning.
- BLOCKER: Unity PID12848 open on intended project but MCP namespace absent; HTTP MCP127.0.0.1:8080/mcp connection refused. Automatic review rejected Start-Process of cached installed MCP server. Do not circumvent. User told to start server/connect Editor; async question pending.
- No live Editor inspection, scene edits, placement or gameplay tests yet. Existing scene25added/4removed lines untouched; initial economy/config/UI/docs/ProjectSettings changes preserved.
- Next after connection: initialize HTTP MCP via Python urllib; inspect active scene/dirty/editor state/Console once; execute PortalSetup.Apply via menu; inspect placements/Game View; verify six round trips, partial hold/release latch. Preserve player save if entering Play.

# Goal — COMPLETE
Polished brainrot interaction per latest user request. Hold E for pickup/place/swap/take, fixed five bottom slots, world info labels, shared passive XP collection point. Old B window/upgrades/sale/collection disabled. Our combat and spawns preserved.

# Delivered
- Runtime World: redesigned BrainrotWorldController, updated Pickup/BaseSlot/LootOnDeath, new BrainrotExperienceCollector.
- Runtime UI: BrainrotHotbarUI/Slot, BrainrotInfoView. Editable prefabs under Assets/Game/Prefabs/UI/Brainrots, including WordlUI_BR_INFO.prefab inspired by EscapeWave source. Native TMP labels, no Canvas per enemy.
- Economy: fixed five nullable positions, CarriedCount/FirstFreeInventorySlot/TryAcquireAt/TryTakeAt; holes never compact. Shared StoredExperience, bounded whole-XP transfer into existing CharacterProgression, fractions retained. Legacy features early-return in experience mode.
- XP balance asset Assets/Game/Configs/Brainrots/BrainrotExperienceBalance.asset: .02*log10(1+sourceIncome), floor .01, base cap .15 XP/sec, mutation cap2. Common .01-.031, Cosmic .084-.090 before mutation. No economic-level scaling.
- Save schema2 supports five holes/shared XP; v1 migration preserves item IDs, backs up original JSON to SaveKey.LegacyV1 before write, never converts old money to XP. Main key remains NewSoloLeveling.Brainrots.v1.
- New editor BrainrotPolishSetup + BrainrotPolishUIAuthoring; tools menu Apply Hold E And Passive XP. Old B hierarchy preserved inactive. 70 enemy prefabs gain info child/link only; existing eight pens reused, no expansion.
- New gold/cyan non-colliding collection platform at (22.87,.08,-9.81), radius1.6. Stand there to claim all whole XP automatically. Fractional bank visible.
- Selected item held beside left hand, label at .6 world scale; other carried slots retained without all five physical models. Z/X select; numeric1-8 weapons unchanged. E hold .45s with progress plaque and one action per press.

# Validation
- UnityMCP verified NewSoloLeveling@2ea2681444326941, Unity6000.3.6f1, URP/WebGL. Initial user play session saved old economy and stopped for authoring.
-14 EditMode tests passed:10 XP/slots/migration plus4 existing combat configuration. Job3ce7c4944abe48ce86ea031859f15d04.
- Play24 original enemies, live header/loot header; actual AdvanceInteractionHold path checks partial hold, pickup, place, atomic swap, take into selected empty, release latch, range/selection resets, stable ownership/save roundtrip.
- XPbank10 ->10 actual player XP; outside platform gets0, second claim0. Also tested real collector Update:2XP awarded without calling collection directly.
- Existing fields across70 enemy prefabs unchanged versus this task's backup; only info links/children added. No combat/spawner/ProjectSettings/Packages changes.
- Game Views inspected1476x830 for pickup plaque/five slots/carry/base bank. Reduced held label and bank caption; moved bank caption aside to prevent overlap. Source world info appearance preserved through outlined font/colors.
- User PlayerPrefs verified byte-identical after tests. Persistence and runInBackground restored. Final Play stopped, ForestTest saved clean, Console errors0. WebGL build/browser not run.

# Files and evidence
- Docs/BrainrotEconomy.md updated in Russian (UTF8); source catalog provenance remains Docs/BrainrotCatalogImport.md.
- Captures/BrainrotPolish: Pickup_Hold_GameView.png, Carry_GameView.png, XP_Collection_GameView.png, Validation.txt.
- Backups Library/BrainrotPolish/Before; PrefabValidation.json reports70 unchanged existing fields.
- All local; no commits, branches or pushes.

# Known existing limitation
CharacterProgression has no persistence for character level/attributes between runs. XP routes into existing progression; no unrelated progression-save system added. User informed. Source-only18 Uncommon/Rare species remain outside our unchanged spawn pools.

# Empty-slot save defect — FIXED
- Reproduced live: ExportJson changed CarriedCount from0 to5 by materializing null inline classes in the same lists passed to JsonUtility. UI correctly showed unknown empty placeholders as empty, but capacity checks saw occupied objects. Every10sec autosave or transaction could trigger it.
- ExportJson now serializes detached inventory/slot lists and copied instances. No live ownership object is exposed to serializer mutation. Existing saved placeholders normalize to null on load, with no save reset or item loss.
- Added two regressions: repeated exports preserve null holes/owned references/metadata, and actual persistence-enabled saves allow all5pickups plus reuse of a freed slot.
-12 economy testsPASS, job0230089365cd4a58aa3bd4a5c9675028. Live23sec autosave leaves0occupied/5free; Epickup works; truefull5blocks; placefreesposition and nextpickup reusesit. EvidenceLibrary/BrainrotSaveFix/LiveValidation.txt.
- Validation used unique test save key; original player save restored unchanged and test key removed. No scene/prefab/combat changes for this fix. Current code compiles, Consoleerrors0.

# Experience minimum increased — COMPLETE
Latest user requested at least1 XP/sec. Raised scale/minimum/basecap100x to2/1/15 in BrainrotExperienceBalance asset, default values and fallback. Mutation cap unchanged2. Verified all88definitions minimum1, Common1..3.112605 and Cosmic8.408294..8.986386 XP/sec beforemutation. Updated two balance expectations and documentation. Two focused balance/bank tests run; Consoleerrors0, no scene/character/save edits.

# Current XP rate format — COMPLETE
Latest user requires exactly two decimal digits, neither zero. BrainrotExperienceBalance now quantizes final rates after mutation to nearest allowed hundredth while keeping minimum at least1 (effective minimum1.11). Info labels use0.00 fixed formatting, and editable prefab/authoring sample now1.11. Actual earned XP equals displayed rate. Examples PipiCorni1.39/PipiKiwi1.69; integer zeroes remain allowed. Validated all792 definition/mutation combinations against decimal pattern. Focused tests cover illegal decimals, nearest allowed rounding, minimum, mutation cap and bank accumulation. Supersedes previous displayed minimum1.00. No saves, scene layout, spawning or combat changed.

# No modifiers — COMPLETE
- User explicitly excludes modifiers/mutations from this game. Supersedes all earlier mutation behavior above.
- Removed random modifier drops, applied tints/VFX, modifier names, XP/income/sale multipliers. XP remains species-based with two nonzero decimal digits. Removed obsolete mutation cap field and saved only the balance asset through Editor.
- Imported modifier assets and legacy modId metadata remain for compatibility; they have no gameplay effect. Old saves accept even unknown modifier IDs without losing inventory/base items or stored XP.
- 23 BrainrotEconomyTests passed (job 2bb70f96d004449baff9038f1ea471ae), including legacy saves, ignored multipliers, and absent tint/effects/title suffix.
- Live ForestTest Play Mode: actual Drop yields modId null; old diamond Pipi Kiwi has plain name, 1.69 XP/sec equal to unmodified rate, zero extra particles/property overrides. Game View inspected at Library/BrainrotNoModifiers/NoModifiers_GameView.png.
- Test startup autosave changed only the player save during the test; original key restored byte-for-byte from Library/BrainrotNoModifiers/PlayerSave.Before.json before stopping. No test objects persisted. Original scene/prefab/ProjectSettings working-tree edits preserved.
