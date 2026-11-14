using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SoloLeveling.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SoloLeveling.Brainrots.Editor
{
    // A targeted authoring pass: add economic links; leave all spawn/AI/combat fields intact.
    public static class BrainrotEconomySetup
    {
        public const string ScenePath = "Assets/Game/Scenes/ForestTest.unity";
        public const string PickupPath = "Assets/Game/Prefabs/Brainrots/BrainrotPickup.prefab";
        const string DatabasePath = "Assets/Game/Configs/Brainrots/EscapeWave/BrainrotDatabase.asset";
        const string BackupRoot = "Library/BrainrotEconomyMigration/Before";

        [MenuItem("Tools/Brainrots/Economy/Configure ForestTest")]
        public static void Apply()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || scene.path != ScenePath || scene.isDirty)
                throw new InvalidOperationException("Open the clean saved ForestTest scene in Edit Mode first.");
            var database = AssetDatabase.LoadAssetAtPath<BrainrotDatabase>(DatabasePath);
            if (!database) throw new InvalidOperationException("Import the EscapeWave catalog first.");
            database.Warmup();
            var player = Object.FindFirstObjectByType<PlayerController>();
            var collection = GameObject.Find("PrismHub_Compact_80x64/CompactPrism_Hub_Layout/CompactPersonalTrainingCollection/BiomePens_4x2");
            if (!player || !collection) throw new InvalidOperationException("Existing player or biome pen collection is missing.");
            var pens = collection.GetComponentsInChildren<Transform>(true)
                .Where(t => t.name.StartsWith("Pen_0", StringComparison.Ordinal)).OrderBy(t => t.name).ToArray();
            if (pens.Length != 8) throw new InvalidOperationException("Expected the eight existing biome pens.");
            if (Object.FindFirstObjectByType<BrainrotEconomy>())
                throw new InvalidOperationException("Economy is already configured. Preserve existing scene edits.");
            var combatPaths = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Game/Prefabs/Characters/Brainrots" })
                .Select(AssetDatabase.GUIDToAssetPath).ToArray();
            foreach (var path in combatPaths)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var enemy = prefab.GetComponent<BrainrotEnemy>();
                if (enemy && !database.GetByVisualName(prefab.name))
                    throw new InvalidOperationException("No catalog match for " + path);
            }
            Backup(ScenePath);
            foreach (var path in combatPaths) Backup(path);

            var pickup = CreatePickup();
            var root = new GameObject("Brainrot Economy");
            Undo.RegisterCreatedObjectUndo(root, "Configure brainrot economy");
            root.SetActive(false);
            var economy = root.AddComponent<BrainrotEconomy>();
            economy.database = database;
            economy.slotIds = pens.Select(p => p.name).ToArray();
            var slots = new List<BrainrotBaseSlot>();
            foreach (var pen in pens)
            {
                var slot = Undo.AddComponent<BrainrotBaseSlot>(pen.gameObject);
                slot.economy = economy; slot.slotId = pen.name;
                slot.visualAnchor = pen.GetComponentsInChildren<Transform>(true).First(t => t.name == "FutureOccupantAnchor");
                slot.interactionAnchor = pen.GetComponentsInChildren<Transform>(true).First(t => t.name == "EntranceAnchor");
                slot.label = MakeLabel(pen, "Brainrot income label", new Vector3(0, 3.35f, 0), .03f);
                slot.label.text = "СВОБОДНЫЙ ЗАГОН\nУдерживай E — установить";
                slots.Add(slot);
            }
            var world = Undo.AddComponent<BrainrotWorldController>(player.gameObject);
            world.economy = economy; world.player = player; world.pickupPrefab = pickup;
            world.baseSlots = slots.ToArray();
            var center = new GameObject("Base economy access center").transform;
            center.SetParent(root.transform, false);
            center.position = pens.Aggregate(Vector3.zero, (sum, t) => sum + t.position) / pens.Length;
            world.baseCenter = center;
            world.carryAnchors = new Transform[5];
            for (int i = 0; i < world.carryAnchors.Length; i++)
            {
                var anchor = new GameObject("Brainrot carry " + (i + 1)).transform;
                Undo.RegisterCreatedObjectUndo(anchor.gameObject, "Add brainrot carry anchor");
                anchor.SetParent(player.transform, false);
                anchor.localPosition = new Vector3((i % 3 - 1) * .68f, 1.65f + i / 3 * .75f, -.8f);
                world.carryAnchors[i] = anchor;
            }
            BrainrotEconomyUIAuthoring.Apply(economy);
            var ui = Object.FindFirstObjectByType<BrainrotEconomyUI>();
            if (!ui) throw new InvalidOperationException("Brainrot UI authoring failed.");
            world.ui = ui; ui.world = world; ui.playerInput = player;
            root.SetActive(true);

            foreach (var path in combatPaths)
            {
                var prefab = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    if (!prefab.GetComponent<BrainrotEnemy>()) continue;
                    var loot = prefab.GetComponent<BrainrotLootOnDeath>() ?? prefab.AddComponent<BrainrotLootOnDeath>();
                    loot.database = database; loot.definition = database.GetByVisualName(prefab.name); loot.pickupPrefab = pickup;
                    PrefabUtility.SaveAsPrefabAsset(prefab, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(prefab); }
            }
            EditorUtility.SetDirty(economy); EditorUtility.SetDirty(world); EditorUtility.SetDirty(ui);
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Brainrot economy authored: " + database.brainrots.Count + " definitions, " + combatPaths.Length + " enemy loot links, 8 existing pens. Spawning and combat tuning preserved.");
        }

        static void Backup(string path)
        {
            string target = BackupRoot + "/" + path;
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            if (!File.Exists(target)) File.Copy(path, target);
        }
        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = path.Substring(0, path.LastIndexOf('/'));
            EnsureFolder(parent); AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
        static BrainrotPickup CreatePickup()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PickupPath);
            if (existing) return existing.GetComponent<BrainrotPickup>();
            EnsureFolder("Assets/Game/Prefabs/Brainrots");
            var root = new GameObject("BrainrotPickup");
            try
            {
                var pickup = root.AddComponent<BrainrotPickup>();
                var anchor = new GameObject("Visual").transform;
                anchor.SetParent(root.transform, false); pickup.visualAnchor = anchor;
                pickup.label = MakeLabel(root.transform, "Pickup label", new Vector3(0, 1.65f, 0), .025f);
                return PrefabUtility.SaveAsPrefabAsset(root, PickupPath).GetComponent<BrainrotPickup>();
            }
            finally { Object.DestroyImmediate(root); }
        }
        static TextMesh MakeLabel(Transform parent, string name, Vector3 position, float characterSize)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false); go.transform.localPosition = position;
            var text = go.AddComponent<TextMesh>();
            text.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Prefabs/Hub/StarlightGarden/Fonts/HubSigns_RobotoMedium.ttf");
            text.fontSize = text.font && !text.font.dynamic ? text.font.fontSize : 44;
            text.characterSize = characterSize;
            text.anchor = TextAnchor.MiddleCenter; text.alignment = TextAlignment.Center;
            text.color = new Color(.93f, .97f, 1);
            if (text.font) go.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
            go.AddComponent<BrainrotWorldLabel>().text = text;
            return text;
        }
    }
}
