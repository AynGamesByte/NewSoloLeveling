using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SoloLeveling.Combat.Editor
{
    public static class PlayerSpeedSetup
    {
        public const float PlayerDodgeBaseDistance = 5.1f;

        [MenuItem("Tools/Combat/Apply Dexterity Dodge Distance")]
        public static void ApplyDodgeDistance()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var player = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
            var stats = player ? player.GetComponent<CharacterStats>() : null;
            var switcher = player ? player.GetComponent<WeaponSwitcher>() : null;
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/Game/Scenes/ForestTest.unity"
                || !stats || !stats.Config || !switcher || switcher.weapons.Length != 8
                || switcher.weapons.Any(w => !w || !w.weapon || w.weapon.dodge == null))
                throw new InvalidOperationException("Expected ForestTest with the existing progression config and eight player dodge presets.");
            Undo.RecordObject(stats.Config, "Configure Dexterity dodge distance cap");
            stats.Config.maximumDodgeDistanceMultiplier = 2;
            EditorUtility.SetDirty(stats.Config); AssetDatabase.SaveAssetIfDirty(stats.Config);
            foreach (var loadout in switcher.weapons)
            {
                Undo.RecordObject(loadout.weapon, "Extend base player dodge distance");
                loadout.weapon.dodge.distance = PlayerDodgeBaseDistance;
                EditorUtility.SetDirty(loadout.weapon); AssetDatabase.SaveAssetIfDirty(loadout.weapon);
            }
            Debug.Log("Eight player dodge bases set to5.1m; Dexterity scales distance up to2x without changing NPC dodge presets.");
        }

        [MenuItem("Tools/Combat/Apply Freeflow Combat")]
        public static void ApplyFreeflow()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var player = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
            const string path = "Assets/Game/Prefabs/Characters/Player.prefab";
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/Game/Scenes/ForestTest.unity" || !player
                || !AssetDatabase.LoadAssetAtPath<GameObject>(path)?.GetComponent<CharacterCombat>())
                throw new InvalidOperationException("Expected ForestTest and the existing Player in Edit Mode.");
            bool saveScene = !scene.isDirty;
            var combat = player.GetComponent<CharacterCombat>();
            Undo.RecordObject(combat, "Configure freeflow targeting and guard");
            ConfigureFreeflow(combat); EditorUtility.SetDirty(combat);
            if (PrefabUtility.IsPartOfPrefabInstance(combat)) PrefabUtility.RecordPrefabInstancePropertyModifications(combat);
            var prefab = PrefabUtility.LoadPrefabContents(path);
            try
            {
                ConfigureFreeflow(prefab.GetComponent<CharacterCombat>());
                PrefabUtility.SaveAsPrefabAsset(prefab, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
            EditorSceneManager.MarkSceneDirty(scene);
            if (saveScene) EditorSceneManager.SaveScene(scene);
            Debug.Log("Freeflow configured:7m target selection,3m bounded approach,360 degree player guard with10 percent minimum chip. Pre-existing dirty scene preserved.");
        }
        public static void ConfigureFreeflow(CharacterCombat combat)
        {
            combat.attackAssist = true; combat.assistRange = 7; combat.assistMaxTravel = 3;
            combat.assistStopDistance = 1.8f; combat.assistMaxTurn = 180;
            combat.playerBlockChipFraction = .1f;
        }

        [MenuItem("Tools/Combat/Apply Extended Player Melee Reach")]
        public static void ApplyMeleeReach()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var player = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
            const string path = "Assets/Game/Prefabs/Characters/Player.prefab";
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/Game/Scenes/ForestTest.unity" || !player
                || !AssetDatabase.LoadAssetAtPath<GameObject>(path)?.GetComponent<HitDetection>())
                throw new InvalidOperationException("Expected ForestTest and the existing Player hit detection in Edit Mode.");
            bool saveScene = !scene.isDirty;
            var detection = player.GetComponent<HitDetection>();
            Undo.RecordObject(detection, "Extend player blade reach without thickening contacts");
            detection.tipExtension = 2.5f; EditorUtility.SetDirty(detection);
            if (PrefabUtility.IsPartOfPrefabInstance(detection)) PrefabUtility.RecordPrefabInstancePropertyModifications(detection);
            var prefab = PrefabUtility.LoadPrefabContents(path);
            try
            {
                prefab.GetComponent<HitDetection>().tipExtension = 2.5f;
                PrefabUtility.SaveAsPrefabAsset(prefab, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
            EditorSceneManager.MarkSceneDirty(scene);
            if (saveScene) EditorSceneManager.SaveScene(scene);
            Debug.Log("Player melee tips extended by2.5m; contact radius, height, models, VFX and NPC reach preserved. Existing dirty scene left unsaved.");
        }

        [MenuItem("Tools/Combat/Apply Base Run Toggle And Stronger Recoil")]
        public static void ApplyBaseRunAndRecoil()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var player = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
            var paths = AssetDatabase.FindAssets("t:Prefab", new[] { BrainrotContentSetup.Prefabs }).Select(AssetDatabase.GUIDToAssetPath).ToArray();
            var prefabPath = "Assets/Game/Prefabs/Characters/Player.prefab";
            var hud = UnityEngine.Object.FindFirstObjectByType<CombatUI>();
            var label = hud ? hud.GetComponentsInChildren<UnityEngine.UI.Text>(true).FirstOrDefault(t => t.name == "Controls") : null;
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/Game/Scenes/ForestTest.unity" || !player
                || !label || !AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) || paths.Length != 70
                || paths.Any(p => !AssetDatabase.LoadAssetAtPath<GameObject>(p).GetComponent<BrainrotKnockback>()))
                throw new InvalidOperationException("Expected ForestTest in Edit Mode and seventy existing recoil presets.");
            bool saveScene = !scene.isDirty;
            foreach (var path in paths)
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var recoil = root.GetComponent<BrainrotKnockback>();
                    recoil.distance = 1.8f; recoil.duration = .21f; recoil.maximumDistance = 3.6f; recoil.settleDuration = .16f;
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            // Serialize the new player mode in the existing prefab without retuning progression.
            var prefab = PrefabUtility.LoadPrefabContents(prefabPath);
            try { PrefabUtility.SaveAsPrefabAsset(prefab, prefabPath); }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
            if (label)
            {
                Undo.RecordObject(label, "Show base run toggle");
                label.text = label.text.Replace("H walk/run", "T base speed"); EditorUtility.SetDirty(label);
            }
            EditorUtility.SetDirty(player); EditorSceneManager.MarkSceneDirty(scene);
            if (saveScene) EditorSceneManager.SaveScene(scene);
            Debug.Log("T base-speed running and seventy stronger recoil presets applied; pre-existing dirty scene preserved.");
        }

        [MenuItem("Tools/Combat/Apply Dexterity Action Speed")]
        public static void Apply()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var player = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/Game/Scenes/ForestTest.unity" || !player)
                throw new InvalidOperationException("Open ForestTest in Edit Mode with its existing player.");
            var switcher = player.GetComponent<WeaponSwitcher>();
            var config = player.GetComponent<CharacterStats>().Config;
            var prefabPath = "Assets/Game/Prefabs/Characters/Player.prefab";
            if (!switcher || switcher.weapons.Length != 8 || !config || !AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath))
                throw new InvalidOperationException("Expected existing player, progression asset and eight weapon loadouts.");
            var controllers = new HashSet<AnimatorController>();
            foreach (var loadout in switcher.weapons)
            {
                RuntimeAnimatorController current = loadout.controller;
                while (current is AnimatorOverrideController overrides) current = overrides.runtimeAnimatorController;
                var controller = current as AnimatorController;
                if (!controller || !controller.layers[0].stateMachine.states.Any(s => s.state.name == "Locomotion"))
                    throw new InvalidOperationException("Expected existing player Locomotion state.");
                controllers.Add(controller);
            }
            bool saveScene = !scene.isDirty;
            Undo.RecordObject(config, "Configure Dexterity speed limits");
            config.dexterityPointsForMaximumSpeed = 100;
            config.maximumAttackSpeedMultiplier = 2.15f; config.maximumDodgeSpeedMultiplier = 1.5f;
            config.maximumJumpSpeedMultiplier = 1.25f; config.maximumLocomotionSpeedMultiplier = 1.8f;
            EditorUtility.SetDirty(config); AssetDatabase.SaveAssetIfDirty(config);
            foreach (var loadout in switcher.weapons)
            {
                Undo.RecordObject(loadout.weapon, "Separate Strength damage and Dexterity speed");
                loadout.weapon.dexterityDamageScaling = 0;
                EditorUtility.SetDirty(loadout.weapon); AssetDatabase.SaveAssetIfDirty(loadout.weapon);
            }
            foreach (var controller in controllers)
            {
                Undo.RecordObject(controller, "Enable player locomotion playback speed");
                if (!controller.parameters.Any(p => p.name == "LocomotionSpeed"))
                    controller.AddParameter(new AnimatorControllerParameter { name = "LocomotionSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1 });
                if (!controller.parameters.Any(p => p.name == "JumpPlaybackSpeed"))
                    controller.AddParameter(new AnimatorControllerParameter { name = "JumpPlaybackSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1 });
                var locomotion = controller.layers[0].stateMachine.states.First(s => s.state.name == "Locomotion").state;
                Undo.RecordObject(locomotion, "Scale locomotion speed independently of attacks");
                locomotion.speedParameter = "LocomotionSpeed"; locomotion.speedParameterActive = true;
                var jump = controller.layers[0].stateMachine.states.FirstOrDefault(s => s.state.name == "Jump").state;
                if (jump)
                {
                    Undo.RecordObject(jump, "Match jump animation to jump duration");
                    jump.speedParameter = "JumpPlaybackSpeed"; jump.speedParameterActive = true; EditorUtility.SetDirty(jump);
                }
                EditorUtility.SetDirty(locomotion); EditorUtility.SetDirty(controller); AssetDatabase.SaveAssetIfDirty(controller);
            }
            Undo.RecordObject(player, "Configure player run speed");
            Configure(player); EditorUtility.SetDirty(player);
            var prefab = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                Configure(prefab.GetComponent<PlayerController>());
                PrefabUtility.SaveAsPrefabAsset(prefab, prefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
            EditorSceneManager.MarkSceneDirty(scene);
            if (saveScene) EditorSceneManager.SaveScene(scene);
            Debug.Log("Dexterity action speed applied. Run7.2-25; attacks2.15x/dodge1.5x/jump1.25x; existing dirty scene preserved.");
        }
        static void Configure(PlayerController player)
        {
            if (!player) throw new InvalidOperationException("Existing PlayerController is missing.");
            player.runSpeed = 7.2f; player.maximumRunSpeed = 25;
            player.attackMovementFraction = .35f; player.maximumAttackMoveSpeed = 3.8f;
        }
    }
}
