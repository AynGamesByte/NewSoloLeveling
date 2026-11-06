using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    [InitializeOnLoad]
    public static class CombatWeaponCatalogBuilder
    {
        public static readonly string[] WeaponNames = { "Trident", "DualAxes", "DualGreatShield", "Gauntlets", "GreatSword", "Lance", "Oathkeeper", "Requiem" };
        const string CommandPath = "Library/CombatWeapons.command";
        static double nextPoll;

        static CombatWeaponCatalogBuilder() { EditorApplication.update += Poll; }

        static void Poll()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.timeSinceStartup < nextPoll) return;
            nextPoll = EditorApplication.timeSinceStartup + .5;
            if (!File.Exists(CommandPath)) return;
            string command = File.ReadAllText(CommandPath).Trim(); File.Delete(CommandPath);
            try
            {
                if (command == "inspect") Inspect();
                else if (command == "build") Build();
                else if (command == "check") CombatPlayModeChecks.Run();
                else if (command == "check-forest") CombatPlayModeChecks.RunForestWeapons();
                else if (command == "refresh") AssetDatabase.Refresh();
                else if (command == "open-fitting") WeaponGripFittingWindow.Open();
                else if (command == "check-fitting") WeaponGripFittingChecks.Run();
                else if (command == "forest-holders") ForestWeaponHoldersBuilder.Build();
                else throw new ArgumentException(command);
                File.WriteAllText("Library/CombatWeapons.status.txt", command + " OK");
            }
            catch (Exception ex)
            {
                File.WriteAllText("Library/CombatWeapons.status.txt", ex.ToString()); Debug.LogException(ex);
            }
        }

        static readonly string[][] Sources =
        {
            new[] { "idle", "WalkWeaponSide", "run", "M1 1", "Spear Heavy", "blocking", "parrying top", "parried top", "parried left" },
            new[] { "Idle", "walk", "run", "M1 - 1", "NEWEST M2", "block", "Success1", "Flinch", "Parried 2" },
            new[] { "GreatShield Idle", "GreatSheild Walk", "GreatShield Run", "GreatShield M1 - 1", "Shield Heavy", "GreatShield Block Idle", "Parry1", "Flinch", "GreatShield Parried" },
            new[] { "idle", "walk", "walk", "M1 - 1", "Gauntlet Heavy", "blocking idle", "parry 1", "Gauntlets_Parried", "Parried 2" },
            new[] { "Idle", "WalkWeaponShouldered", "RunWeaponShouldered", "M1", "Greatsword Heavy", "Blocking", "Parry", "Parried", "Parried" },
            new[] { "Rapier Idle", "Rapier Walk", "Rapier Run", "M1 - 1", "Rapier Heavy", "Rapier Block", "Parry Hit", "Parried", "Parried" },
            new[] { "Idle", "@Walk", "Run", "Sword 1", "Sword 5", "Block", "Block Hit 1", "Block Hit 2", "@PostureBroken" },
            new[] { "Idle", "Walk", "Run", "M1_1", "M2", "Blocking", "Parry", "Parried", "Parried 2" }
        };
        static readonly string[] Roles = { "Idle", "Walk", "Run", "LightAttack", "HeavyAttack", "Block", "GuardReaction", "HitReaction", "PostureBroken" };
        const string LoadoutFolder = "Assets/Game/Configs/Loadouts";

        [MenuItem("Tools/Combat/Add or Update All Player Weapons")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode before updating weapons.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save the open scene before updating weapon assets.");
            Directory.CreateDirectory(LoadoutFolder);
            foreach (string name in WeaponNames) Directory.CreateDirectory("Assets/Game/Animations/Clips/" + name);
            AssetDatabase.Refresh();
            var rig = CombatRigImportChecks.LoadRig();
            var avatar = rig.model.GetComponent<Animator>().avatar;
            foreach (string name in WeaponNames)
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath("Assets/Game/Art/Animations/" + name + ".fbx");
                if (importer.avatarSetup == ModelImporterAvatarSetup.CopyFromOther && importer.sourceAvatar == avatar) continue;
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther; importer.sourceAvatar = avatar;
                importer.preserveHierarchy = true; importer.optimizeGameObjects = false;
                importer.SaveAndReimport();
            }
            var baseline = CombatAnimationImport.Prepare(rig);
            var baseController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(CombatProjectPaths.Controller);
            if (!baseController) throw new InvalidOperationException("Build CombatTest once before preparing weapon overrides.");
            var report = new StringBuilder("R15 Generic Avatar shared by all eight animation imports.\n");
            var loadouts = new WeaponLoadoutData[WeaponNames.Length];
            for (int i = 0; i < WeaponNames.Length; i++)
            {
                string name = WeaponNames[i];
                var sourceClips = AssetDatabase.LoadAllAssetsAtPath("Assets/Game/Art/Animations/" + name + ".fbx").OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToArray();
                foreach (var source in sourceClips) { var copy = CombatAnimationImport.Adapt(source, rig.model); Object.DestroyImmediate(copy); }
                report.AppendLine($"{i + 1}: {name}, {sourceClips.Length} source clips validated");
                var clips = new Dictionary<string, AnimationClip>();
                for (int role = 0; role < Roles.Length; role++)
                {
                    string selection = Sources[i][role];
                    if (selection.StartsWith("@")) clips[Roles[role]] = baseline[selection.Substring(1)];
                    else if (i == 0) clips[Roles[role]] = baseline[Roles[role]];
                    else
                    {
                        var source = sourceClips.SingleOrDefault(c => CombatSceneBuilder.Meaning(c.name) == CombatSceneBuilder.Meaning(selection));
                        if (!source) throw new InvalidOperationException(name + ": missing " + selection);
                        clips[Roles[role]] = CombatAnimationImport.Save(source, rig.model, Roles[role], role <= 2 || Roles[role] == "Block", "Assets/Game/Animations/Clips/" + name);
                    }
                    report.AppendLine("  " + Roles[role] + " = " + selection);
                }
                var loadout = LoadOrCreate<WeaponLoadoutData>(LoadoutFolder + "/" + name + ".asset");
                loadout.displayName = new[] { "Trident", "Dual Axes", "Dual Great Shield", "Gauntlets", "Great Sword", "Lance", "Oathkeeper", "Requiem" }[i];
                string weaponPath = "Assets/Game/Configs/Weapons/Player" + name + ".asset";
                bool newWeapon = !AssetDatabase.LoadAssetAtPath<WeaponData>(weaponPath);
                loadout.weapon = LoadOrCreate<WeaponData>(weaponPath);
                if (newWeapon) loadout.weapon.dodge.distance = PlayerSpeedSetup.PlayerDodgeBaseDistance;
                loadout.weapon.light.clip = clips["LightAttack"]; loadout.weapon.heavy.clip = clips["HeavyAttack"];
                if (i != 0 && newWeapon)
                {
                    loadout.weapon.light.playbackSpeed = 1.05f;
                    loadout.weapon.heavy.playbackSpeed = Mathf.Clamp(clips["HeavyAttack"].length / 1.4f, .8f, 2.5f);
                }
                var controller = LoadOrCreateOverride("Assets/Game/Animations/Controllers/" + name + ".overrideController", baseController);
                var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>(); controller.GetOverrides(overrides);
                for (int key = 0; key < overrides.Count; key++)
                {
                    string role = baseline.FirstOrDefault(pair => pair.Value == overrides[key].Key).Key;
                    if (role != null && clips.TryGetValue(role, out var replacement)) overrides[key] = new KeyValuePair<AnimationClip, AnimationClip>(overrides[key].Key, replacement);
                }
                controller.ApplyOverrides(overrides); loadout.controller = controller;
                loadout.guardReaction = clips["GuardReaction"]; loadout.hitReaction = clips["HitReaction"];
                ConfigureVisuals(loadout, i);
                loadouts[i] = loadout;
                EditorUtility.SetDirty(loadout); EditorUtility.SetDirty(loadout.weapon); EditorUtility.SetDirty(controller);
            }
            CombatMovesetBuilder.Build();
            AssetDatabase.SaveAssets();
            var prefab = PrefabUtility.LoadPrefabContents(CombatProjectPaths.PlayerPrefab);
            try { ConfigurePlayer(prefab.GetComponent<PlayerController>(), loadouts); PrefabUtility.SaveAsPrefabAsset(prefab, CombatProjectPaths.PlayerPrefab); }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                foreach (string path in new[] { CombatSceneBuilder.ScenePath, "Assets/Game/Scenes/ForestTest.unity" })
                {
                    var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                    foreach (var player in scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<PlayerController>(true))) ConfigurePlayer(player, loadouts);
                    foreach (var ui in scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<CombatUI>(true))) AddWeaponLabel(ui);
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save " + path);
                    report.AppendLine("Updated " + path);
                }
            }
            finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }
            File.WriteAllText("Library/CombatWeapons.build.txt", report.ToString());
            Debug.Log("Eight player weapons prepared. Use 1-8 in CombatTest or ForestTest.");
        }

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) { asset = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(asset, path); }
            return asset;
        }
        static AnimatorOverrideController LoadOrCreateOverride(string path, RuntimeAnimatorController source)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path);
            if (!controller) { controller = new AnimatorOverrideController(source); AssetDatabase.CreateAsset(controller, path); }
            else controller.runtimeAnimatorController = source;
            return controller;
        }

        static void ConfigureVisuals(WeaponLoadoutData loadout, int index)
        {
            if (index == 0) { loadout.rightHandVisual = CombatRigImportChecks.LoadRig().weaponVisual; return; }
            string[] models = { "Trident", "Axe", "GreatShield", "Gauntless", "GreatSword", "Lance", "OathKeeper", "Requiem" };
            var visual = LoadOrCreate<WeaponVisualData>(CombatProjectPaths.WeaponVisuals + "/" + WeaponNames[index] + "Right.asset");
            bool isNew = !visual.model;
            if (isNew)
            {
                visual.model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Art/Weapons/Updated/" + models[index] + ".obj");
                visual.materialOverride = AssetDatabase.LoadAssetAtPath<Material>(CombatProjectPaths.Material("TridentBlueMetal"));
                visual.gripEulerAngles = Vector3.zero;
                switch (index)
                {
                    case 1: visual.gripPoint = new Vector3(0, 1.1f, 0); visual.damageBasePoint = new Vector3(0, -.4f, 0); visual.tipPoint = new Vector3(0, -2.026f, .5f); visual.gripEulerAngles = new Vector3(0, 0, 180); break;
                    case 2: visual.gripPoint = new Vector3(-.35f, .2f, 0); visual.damageBasePoint = new Vector3(0, -.8f, 0); visual.tipPoint = new Vector3(0, 2.3f, 0); visual.hitRadius = 1; break;
                    case 3: visual.gripPoint = new Vector3(-2.1f, -.3f, 0); visual.damageBasePoint = new Vector3(-2.1f, 0, 0); visual.tipPoint = new Vector3(-2.1f, 1.5f, 0); visual.scaleMultiplier = .6f; break;
                    case 4: visual.gripPoint = new Vector3(0, 0, 2.9f); visual.damageBasePoint = new Vector3(0, 0, .8f); visual.tipPoint = new Vector3(0, 0, -4.12f); visual.gripEulerAngles = new Vector3(0, -90, 90); break;
                    case 5: visual.gripPoint = new Vector3(0, 1.2f, 0); visual.damageBasePoint = new Vector3(0, -1, 0); visual.tipPoint = new Vector3(0, -3.84f, 0); visual.gripEulerAngles = new Vector3(0, 0, 180); break;
                    case 6: visual.gripPoint = Vector3.zero; visual.damageBasePoint = new Vector3(0, -1.4f, 0); visual.tipPoint = new Vector3(0, -6.69f, 0); visual.gripEulerAngles = new Vector3(0, 0, 180); break;
                    case 7: visual.gripPoint = new Vector3(0, -1.85f, 0); visual.damageBasePoint = Vector3.zero; visual.tipPoint = new Vector3(0, 2.97f, 0); break;
                }
            }
            loadout.rightHandVisual = visual; EditorUtility.SetDirty(visual);
            if (index >= 1 && index <= 3)
            {
                var left = LoadOrCreate<WeaponVisualData>(CombatProjectPaths.WeaponVisuals + "/" + WeaponNames[index] + "Left.asset");
                if (!left.model)
                {
                    EditorUtility.CopySerialized(visual, left); left.name = WeaponNames[index] + "Left";
                    if (index == 3) { left.gripPoint.x = 2.13f; left.damageBasePoint.x = left.tipPoint.x = 2.13f; }
                }
                loadout.leftHandVisual = left; EditorUtility.SetDirty(left);
                if (index == 3) { loadout.rightMeshName = "Rightfist"; loadout.leftMeshName = "Leftfist"; }
            }
        }

        public static void ConfigurePlayer(PlayerController player, WeaponLoadoutData[] loadouts = null)
        {
            if (loadouts == null) loadouts = WeaponNames.Select(name => AssetDatabase.LoadAssetAtPath<WeaponLoadoutData>(LoadoutFolder + "/" + name + ".asset")).ToArray();
            if (loadouts.Any(item => !item)) return;
            var switcher = player.GetComponent<WeaponSwitcher>();
            if (!switcher) switcher = player.gameObject.AddComponent<WeaponSwitcher>();
            var animation = player.GetComponent<CombatAnimationController>();
            var detection = player.GetComponent<HitDetection>();
            detection.tipExtension = 2.5f;
            PlayerSpeedSetup.ConfigureFreeflow(player.GetComponent<CharacterCombat>());
            switcher.weapons = loadouts;
            switcher.rightHand = animation.animator.GetComponentsInChildren<Transform>(true).Single(t => t.name == "RightHand");
            switcher.leftHand = animation.animator.GetComponentsInChildren<Transform>(true).Single(t => t.name == "LeftHand");
            if (!switcher.UsesSceneHolders) switcher.initialWeaponRoot = detection.bladeBase.parent.gameObject;
            switcher.trailMaterial = detection.trail.sharedMaterial;
            EditorUtility.SetDirty(switcher);
            if (PrefabUtility.IsPartOfPrefabInstance(switcher)) PrefabUtility.RecordPrefabInstancePropertyModifications(switcher);
        }

        public static void AddWeaponLabel(CombatUI ui)
        {
            if (!ui.weaponLabel)
            {
                var label = new GameObject("Weapon selection", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
                label.transform.SetParent(ui.transform, false);
                label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); label.fontSize = 15; label.alignment = TextAnchor.MiddleLeft;
                label.color = new Color(.7f, .88f, 1); label.raycastTarget = false;
                var rect = label.rectTransform; rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
                rect.pivot = new Vector2(0, 1); rect.anchoredPosition = new Vector2(30, -105); rect.sizeDelta = new Vector2(610, 78);
                ui.weaponLabel = label;
            }
            ui.weaponLabel.text = "WEAPON  [1]  Trident\n1 Trident   2 Dual Axes   3 Dual Great Shield   4 Gauntlets\n5 Great Sword   6 Lance   7 Oathkeeper   8 Requiem";
            EditorUtility.SetDirty(ui);
        }

        [MenuItem("Tools/Combat/Inspect All Weapon Animations")]
        public static void Inspect()
        {
            var report = new StringBuilder();
            foreach (var name in WeaponNames)
            {
                string path = "Assets/Game/Art/Animations/" + name + ".fbx";
                report.AppendLine("WEAPON " + name);
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var root = model.GetComponentsInChildren<Transform>(true).Single(t => t.name == "HumanoidRootPart");
                report.AppendLine($"ROOT {root.parent.name} position={root.parent.localPosition:F5} motion={root.localPosition:F5}");
                foreach (var clip in AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")))
                {
                    report.AppendLine($"CLIP {clip.name} duration={clip.length:F3} curves={AnimationUtility.GetCurveBindings(clip).Length} paths={string.Join(",", AnimationUtility.GetCurveBindings(clip).Select(b => b.path).Distinct().Take(3))}");
                    try
                    {
                        var adapted = CombatAnimationImport.Adapt(clip, AssetDatabase.LoadAssetAtPath<GameObject>(CombatProjectPaths.Model));
                        UnityEngine.Object.DestroyImmediate(adapted);
                    }
                    catch (Exception ex) { report.AppendLine("ADAPT " + ex.Message.Split('\n')[0]); }
                }
            }
            foreach (string path in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Game/Art/Weapons/Updated" }).Select(AssetDatabase.GUIDToAssetPath))
            {
                report.AppendLine("MODEL " + path);
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                report.AppendLine($"MODEL TRANSFORM position={model.transform.localPosition} rotation={model.transform.localEulerAngles} scale={model.transform.localScale}");
                foreach (var filter in model.GetComponentsInChildren<MeshFilter>(true)) report.AppendLine($"MESH {filter.name} position={filter.transform.localPosition} rotation={filter.transform.localEulerAngles} scale={filter.transform.localScale} bounds={filter.sharedMesh.bounds}");
            }
            File.WriteAllText("Library/CombatWeapons.inspection.txt", report.ToString());
        }
    }
}
