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
