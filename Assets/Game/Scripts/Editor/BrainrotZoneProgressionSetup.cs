using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SoloLeveling.Combat.Editor
{
    public static class BrainrotZoneProgressionSetup
    {
        [MenuItem("Tools/Brainrots/Apply Validated Freeflow Pressure")]
        public static void ApplyPressure()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before authoring the existing roster.");
            var paths = AssetDatabase.FindAssets("t:Prefab", new[] { BrainrotContentSetup.Prefabs }).Select(AssetDatabase.GUIDToAssetPath).ToArray();
            if (paths.Length != 70 || paths.Any(p => !AssetDatabase.LoadAssetAtPath<GameObject>(p).GetComponent<BrainrotEnemy>()))
                throw new InvalidOperationException("Expected seventy existing brainrot prefabs.");
            foreach (var path in paths)
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    ConfigurePressure(root.GetComponent<BrainrotEnemy>());
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            Debug.Log("Validated freeflow pressure applied to the existing four styles; HP, damage, models, scenes and spawn configuration preserved.");
        }

        public static void ConfigurePressure(BrainrotEnemy enemy)
        {
            enemy.freeflowPressure = true;
            enemy.AttackCommitFraction = enemy.combatStyle == BrainrotCombatStyle.Heavy ? .55f : .65f;
            enemy.maximumWindupAdvance = 1.5f; enemy.minimumContactSpacing = .55f;
        }

        [MenuItem("Tools/Brainrots/Author Hybrid Forest Progression")]
        public static void Apply()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty || scene.path != "Assets/Game/Scenes/ForestTest.unity")
                throw new InvalidOperationException("Open clean ForestTest in Edit Mode.");
            var spawner = UnityEngine.Object.FindFirstObjectByType<BrainrotSpawner>();
            var balance = AssetDatabase.LoadAssetAtPath<BrainrotBalanceData>("Assets/Game/Configs/Brainrots/BrainrotBalance.asset");
            var paths = AssetDatabase.FindAssets("t:Prefab", new[] { BrainrotContentSetup.Prefabs }).Select(AssetDatabase.GUIDToAssetPath).ToArray();
            if (!spawner || !balance || paths.Length != 70 || spawner.zones == null || spawner.zones.Length == 0)
                throw new InvalidOperationException("Expected the existing forest scheduler, balance and seventy enemy prefabs.");
            var points = spawner.zones.Where(z => z).SelectMany(z => z.spawnPoints).Where(p => p).Distinct().OrderBy(p => p.position.z).ToArray();
            var groups = new[] { points.Where(p => p.position.z <= 100).ToArray(), points.Where(p => p.position.z > 100 && p.position.z < 195).ToArray(), points.Where(p => p.position.z >= 195).ToArray() };
            if (points.Length != 32 || groups.Any(g => g.Length < 4) || paths.Any(p => !AssetDatabase.LoadAssetAtPath<GameObject>(p).GetComponent<BrainrotEnemy>()))
                throw new InvalidOperationException("Existing forest points or brainrot components differ from the intended targeted setup.");
            var prefabs = spawner.zones[0].prefabs;
            var ui = UnityEngine.Object.FindFirstObjectByType<CombatUI>();
            Font font = ui && ui.enemyStatus ? ui.enemyStatus.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Undo.RecordObject(balance, "Tune hybrid zone balance");
            balance.baseHealth = BrainrotBalanceData.DefaultBaseHealth; balance.healthPerLevel = BrainrotBalanceData.DefaultHealthPerLevel;
            balance.quadraticHealthGrowth = 0; balance.damageGrowthPerLevel = .012f;
            balance.empoweredHealthMultiplier = 2.1f; balance.empoweredDamageMultiplier = 1.15f;
            balance.empoweredPostureMultiplier = 1.1f; balance.empoweredExperienceMultiplier = 2.5f;
            EditorUtility.SetDirty(balance);
            foreach (var path in paths)
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var enemy = root.GetComponent<BrainrotEnemy>();
                    ConfigurePressure(enemy);
                    if (!enemy.empoweredMarker)
                    {
                        var marker = new GameObject("Empowered Badge", typeof(RectTransform), typeof(Canvas), typeof(BrainrotEmpoweredBillboard));
                        marker.transform.SetParent(root.transform, false);
                        marker.transform.localPosition = Vector3.up * (root.GetComponent<CharacterController>().height + .25f);
                        marker.transform.localScale = Vector3.one * .008f;
                        var rect = marker.GetComponent<RectTransform>(); rect.sizeDelta = new Vector2(200, 36);
                        var canvas = marker.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace;
                        canvas.overrideSorting = true; canvas.sortingOrder = 6;
                        var label = new GameObject("Label", typeof(RectTransform), typeof(UnityEngine.UI.Text), typeof(UnityEngine.UI.Shadow));
                        label.transform.SetParent(marker.transform, false);
                        var labelRect = label.GetComponent<RectTransform>(); labelRect.anchorMin = Vector2.zero; labelRect.anchorMax = Vector2.one;
                        labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
                        var text = label.GetComponent<UnityEngine.UI.Text>(); text.font = font; text.fontSize = 24; text.fontStyle = FontStyle.Bold;
                        text.text = "EMPOWERED"; text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false;
                        text.color = new Color(1, .78f, .22f);
                        label.GetComponent<UnityEngine.UI.Shadow>().effectColor = new Color(0, 0, 0, .9f);
                        marker.SetActive(false); enemy.empoweredMarker = marker;
                    }
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            var zones = new BrainrotSpawnZone[3];
            int[] minimum = { 1, 6, 13 }, maximum = { 5, 12, 20 };
            string[] names = { "Forest - Edge Lv1-5", "Forest - Middle Lv6-12", "Forest - Depths Lv13-20" };
            for (int i = 0; i < 3; i++)
            {
                var zone = i == 0 ? spawner.zones[0] : spawner.transform.Find(names[i])?.GetComponent<BrainrotSpawnZone>();
                if (!zone)
                {
                    var node = new GameObject(names[i]); Undo.RegisterCreatedObjectUndo(node, "Add forest spawn band");
                    node.transform.SetParent(spawner.transform, false); zone = node.AddComponent<BrainrotSpawnZone>();
                }
                Undo.RecordObject(zone, "Configure forest level band");
                zone.name = names[i]; zone.minimumLevel = minimum[i]; zone.maximumLevel = maximum[i]; zone.regionMaximumLevel = 20;
                zone.population = 8; zone.prefabs = prefabs; zone.spawnPoints = groups[i];
                ConfigureCrowd(zone);
                zone.minimumPlayerDistance = 8; zone.allowEmpowered = i == 2; zone.empoweredPopulationFraction = .5f;
                zone.empoweredUnlockOffset = 5; zone.empoweredMinimumPlayerLevelRatio = .7f; zone.minimumOrdinaryExperienceScale = .05f;
                EditorUtility.SetDirty(zone); zones[i] = zone;
            }
            Undo.RecordObject(spawner, "Use forest progression bands"); spawner.zones = zones; ConfigureStreaming(spawner); EditorUtility.SetDirty(spawner);
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            Debug.Log("Authored three forest bands, twenty-four planned residents with up to four deep empowered slots, and editable enemy badges.");
        }

        // Targeted tuning deliberately leaves the scene unsaved, preserving any unrelated edits.
        [MenuItem("Tools/Brainrots/Apply Nearby Groups And Recoil")]
        public static void ApplyCrowdTuning()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var spawner = UnityEngine.Object.FindFirstObjectByType<BrainrotSpawner>();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/Game/Scenes/ForestTest.unity"
                || !spawner || spawner.zones == null || spawner.zones.Length != 3 || spawner.zones.Any(z => !z))
                throw new InvalidOperationException("Expected ForestTest in Edit Mode with its three existing spawn bands.");
            var paths = AssetDatabase.FindAssets("t:Prefab", new[] { BrainrotContentSetup.Prefabs }).Select(AssetDatabase.GUIDToAssetPath).ToArray();
            var attacks = AssetDatabase.LoadAssetAtPath<WeaponData>(BrainrotContentSetup.Configs + "/BrainrotAttacks.asset");
            if (!attacks || attacks.LightAttackCount < 3 || paths.Length != 70 || paths.Any(p => !AssetDatabase.LoadAssetAtPath<GameObject>(p).GetComponent<BrainrotKnockback>()))
                throw new InvalidOperationException("Expected seventy existing enemy prefabs with physical recoil.");
            Undo.RecordObject(attacks, "Match enemy lunge to wider stopping distance");
            for (int i = 0; i < 3; i++) attacks.LightAttack(i).forwardTravel = .6f;
            EditorUtility.SetDirty(attacks); AssetDatabase.SaveAssetIfDirty(attacks);
            Undo.RecordObjects(spawner.zones, "Increase forest encounter density");
            Undo.RecordObject(spawner, "Configure nearby forest population");
            foreach (var zone in spawner.zones)
            {
                zone.population = 8;
                ConfigureCrowd(zone);
                EditorUtility.SetDirty(zone);
            }
            ConfigureStreaming(spawner);
            EditorUtility.SetDirty(spawner);
            foreach (var path in paths)
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var enemy = root.GetComponent<BrainrotEnemy>();
                    var recoil = root.GetComponent<BrainrotKnockback>();
                    enemy.attackDistance = 2.15f; enemy.supportSpacing = .8f;
                    recoil.distance = 1.8f; recoil.duration = .21f; recoil.maximumDistance = 3.6f;
                    recoil.settleDuration = .16f;
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("Updated nearby groups and seventy enemy recoil/spacing presets. Scene left unsaved to preserve existing edits.");
        }

        static void ConfigureCrowd(BrainrotSpawnZone zone)
        {
            zone.maximumGroupSize = 1; zone.pairChance = 0; zone.tripleChance = 0;
            zone.groupSpacing = 3; zone.spawnActivationDistance = 65;
        }

        static void ConfigureStreaming(BrainrotSpawner spawner)
        {
            spawner.populationReviewInterval = 30; spawner.spawnInterval = 2;
            spawner.interestReviewInterval = 1; spawner.wakeDistance = 75; spawner.sleepDistance = 100;
            spawner.startupSpawnInterval = .2f; spawner.startupPopulation = 8;
        }
    }
}
