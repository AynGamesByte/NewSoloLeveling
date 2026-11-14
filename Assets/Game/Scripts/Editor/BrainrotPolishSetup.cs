using System;
using System.IO;
using SoloLeveling.Combat;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SoloLeveling.Brainrots.Editor
{
    // Preserve the existing map and combat. Author only the new interaction/XP presentation.
    public static class BrainrotPolishSetup
    {
        const string BalancePath = "Assets/Game/Configs/Brainrots/BrainrotExperienceBalance.asset";
        const string BackupRoot = "Library/BrainrotPolish/Before";

        [MenuItem("Tools/Brainrots/Apply Hold E And Passive XP")]
        public static void Apply()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
                || scene.path != BrainrotEconomySetup.ScenePath || scene.isDirty)
                throw new InvalidOperationException("Open the clean saved ForestTest scene in Edit Mode.");
            var economy = Object.FindFirstObjectByType<BrainrotEconomy>();
            var world = Object.FindFirstObjectByType<BrainrotWorldController>();
            if (!economy || !world || !world.player || world.baseSlots == null || world.baseSlots.Length != 8)
                throw new InvalidOperationException("The existing economy, player and eight pens are required.");
            Backup(scene.path);
            var balance = AssetDatabase.LoadAssetAtPath<BrainrotExperienceBalance>(BalancePath);
            if (!balance)
            {
                balance = ScriptableObject.CreateInstance<BrainrotExperienceBalance>();
                AssetDatabase.CreateAsset(balance, BalancePath);
            }
            Undo.RecordObject(economy, "Use passive brainrot experience");
            economy.experienceMode = true; economy.experienceBalance = balance;
            foreach (var legacy in Object.FindObjectsByType<BrainrotEconomyUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Undo.RecordObject(legacy.gameObject, "Preserve old brainrot window inactive");
                legacy.gameObject.SetActive(false);
            }
            var hotbar = BrainrotPolishUIAuthoring.Apply(economy);
            Undo.RecordObject(world, "Connect hold E interactions");
            world.hotbar = hotbar;
            world.heldAnchor = Child(world.player.transform, "Held Brainrot Anchor");
            world.heldAnchor.localPosition = new Vector3(-.8f, 1.05f, .55f);
            world.heldInfo = Info(world.heldAnchor, new Vector3(0, 1.8f, 0));
            world.heldInfo.worldScale = .6f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(world.heldInfo);
            world.heldInfo.gameObject.SetActive(false);
            foreach (var slot in world.baseSlots)
            {
                Undo.RecordObject(slot, "Connect pen information plaque");
                slot.infoView = Info(slot.visualAnchor, new Vector3(0, 3.45f, 0));
                slot.infoView.gameObject.SetActive(false);
                if (slot.label) slot.label.gameObject.SetActive(false);
                EditorUtility.SetDirty(slot);
            }
            ConfigurePickup();
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Game/Prefabs/Characters/Brainrots" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Backup(path);
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var loot = root.GetComponent<BrainrotLootOnDeath>();
                    if (!loot) throw new InvalidOperationException("Existing brainrot loot link missing: " + path);
                    loot.infoView = Info(root.transform, new Vector3(0, 3.5f, 0));
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            ConfigureCollector(economy, world, hotbar);
            EditorUtility.SetDirty(economy); EditorUtility.SetDirty(world);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            Debug.Log("Brainrot polish ready: fixed five-slot hotbar, hold E, world information and shared base XP collection. Combat/spawn configuration preserved.");
        }

        static Transform Child(Transform parent, string name)
        {
            var existing = parent.Find(name);
            if (existing) return existing;
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }
        static BrainrotInfoView Info(Transform parent, Vector3 at)
        {
            var existing = parent.Find("Brainrot Info");
            BrainrotInfoView result;
            if (existing) result = existing.GetComponent<BrainrotInfoView>();
            else
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BrainrotPolishUIAuthoring.InfoPrefabPath);
                var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                root.name = "Brainrot Info"; result = root.GetComponent<BrainrotInfoView>();
            }
            if (!result) throw new InvalidOperationException("Existing brainrot info child has incompatible content.");
            result.transform.localPosition = at;
            PrefabUtility.RecordPrefabInstancePropertyModifications(result.transform);
            return result;
        }
        static void ConfigurePickup()
        {
            string path = BrainrotEconomySetup.PickupPath;
            Backup(path);
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var pickup = root.GetComponent<BrainrotPickup>();
                pickup.infoView = Info(root.transform, new Vector3(0, 2.25f, 0));
                if (pickup.label) pickup.label.gameObject.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        static void ConfigureCollector(BrainrotEconomy economy, BrainrotWorldController world, BrainrotHotbarUI hotbar)
        {
            Transform marker = economy.transform.Find("Brainrot XP Collection");
            if (!marker)
            {
                marker = Child(economy.transform, "Brainrot XP Collection");
                marker.position = world.baseCenter.position + Vector3.up * .08f;
                // Visual floor marker only: no collision or changes to the walkable route.
                Block(marker, "XP Floor", "Cyan", Vector3.zero, new Vector3(3, .05f, 3));
                Block(marker, "Front", "Gold", new Vector3(0, .035f, -1.5f), new Vector3(3.2f, .06f, .16f));
                Block(marker, "Back", "Gold", new Vector3(0, .035f, 1.5f), new Vector3(3.2f, .06f, .16f));
                Block(marker, "Left", "Gold", new Vector3(-1.5f, .035f, 0), new Vector3(.16f, .06f, 3.2f));
                Block(marker, "Right", "Gold", new Vector3(1.5f, .035f, 0), new Vector3(.16f, .06f, 3.2f));
            }
            var collector = marker.GetComponent<BrainrotExperienceCollector>() ?? marker.gameObject.AddComponent<BrainrotExperienceCollector>();
            collector.economy = economy; collector.player = world.player.transform;
            collector.progression = world.player.GetComponent<CharacterProgression>(); collector.hotbar = hotbar;
            if (!collector.bankLabel)
            {
                var label = new GameObject("XP bank label", typeof(RectTransform), typeof(TextMeshPro));
                label.transform.SetParent(marker, false); label.transform.localPosition = new Vector3(2.8f, 2, 0);
                var theme = AssetDatabase.LoadAssetAtPath<RobloxUITheme>("Assets/Game/UI/RobloxProgression/RobloxUITheme.asset");
                var text = label.GetComponent<TextMeshPro>(); text.font = theme.font; text.fontSharedMaterial = theme.outlinedText;
                text.fontSize = 2.5f; text.alignment = TextAlignmentOptions.Center;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.rectTransform.sizeDelta = new Vector2(6, 2);
                text.text = "ОПЫТ БАЗЫ\n<color=#9BFFAA>0 XP</color>\n<size=65%>Встань на площадку</size>";
                text.raycastTarget = false; collector.bankLabel = text;
            }
        }
        static void Block(Transform parent, string name, string swatch, Vector3 position, Vector3 size)
        {
            var root = Child(parent, name); root.localPosition = position; root.localScale = size;
            root.gameObject.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(
                "Assets/Prefabs/Hub/PrismCarnival/Meshes/Cube_" + swatch + "_0.00_Stud.asset");
            var renderer = root.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Materials/Characters/Brainrots/BrainrotAtlas.mat");
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        static void Backup(string path)
        {
            string backup = BackupRoot + "/" + path;
            Directory.CreateDirectory(Path.GetDirectoryName(backup));
            if (!File.Exists(backup)) File.Copy(path, backup);
        }
    }
}
