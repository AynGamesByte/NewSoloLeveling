using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SoloLeveling.Combat.Editor
{
    public static class BrainrotReadabilitySetup
    {
        [MenuItem("Tools/Brainrots/Apply Readable Attacks And Ground Slam")]
        public static void Apply()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var spawner = UnityEngine.Object.FindFirstObjectByType<BrainrotSpawner>();
            var feedback = UnityEngine.Object.FindFirstObjectByType<CombatFeedback>();
            var balance = AssetDatabase.LoadAssetAtPath<BrainrotBalanceData>(BrainrotContentSetup.Configs + "/BrainrotBalance.asset");
            var weapon = AssetDatabase.LoadAssetAtPath<WeaponData>(BrainrotContentSetup.Configs + "/BrainrotAttacks.asset");
            var paths = AssetDatabase.FindAssets("t:Prefab", new[] { BrainrotContentSetup.Prefabs }).Select(AssetDatabase.GUIDToAssetPath).ToArray();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/Game/Scenes/ForestTest.unity"
                || !spawner || spawner.zones.Length != 3 || spawner.zones.Any(z => !z) || !feedback || !balance || !weapon
                || weapon.heavy == null || paths.Length != 70 || paths.Any(p => !AssetDatabase.LoadAssetAtPath<GameObject>(p).GetComponent<BrainrotEnemy>()))
                throw new InvalidOperationException("Expected ForestTest, existing three forest bands, balance, attacks and seventy brainrot prefabs.");
            bool saveScene = !scene.isDirty;
            // Preflight and update the existing game-owned clips in place, retaining references.
            BrainrotAttackSetup.AuthorReadableAttacks();
            Undo.RecordObject(balance, "Increase level-based ground slam radius");
            balance.baseSlamRadius = 5; balance.maximumSlamRadius = 8; balance.maximumSlamRadiusLevel = 100;
            EditorUtility.SetDirty(balance); AssetDatabase.SaveAssetIfDirty(balance);
            Undo.RecordObject(weapon, "Make slam a jumpable ground pulse");
            weapon.heavy.areaRadius = 5; weapon.heavy.groundWaveHeight = .35f;
            weapon.heavy.uninterruptible = true;
            EditorUtility.SetDirty(weapon); AssetDatabase.SaveAssetIfDirty(weapon);
            foreach (var path in paths)
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    root.GetComponent<BrainrotEnemy>().seriesChance = .65f;
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            Undo.RecordObjects(spawner.zones, "Keep single brainrots at each spawn point");
            foreach (var zone in spawner.zones)
            {
                zone.maximumGroupSize = 1; zone.pairChance = zone.tripleChance = 0;
                EditorUtility.SetDirty(zone);
            }
            Undo.RecordObject(feedback, "Configure nearby slam camera falloff");
            feedback.slamOutsideCameraRatio = .45f; feedback.slamCameraFalloffDistance = 12;
            EditorUtility.SetDirty(feedback);
            EditorSceneManager.MarkSceneDirty(scene);
            if (saveScene) EditorSceneManager.SaveScene(scene);
            Debug.Log("Readable brainrot poses, frequent series, single spawn points and level-scaled jumpable ground slam applied. Existing density and streaming retained.");
        }
    }
}
