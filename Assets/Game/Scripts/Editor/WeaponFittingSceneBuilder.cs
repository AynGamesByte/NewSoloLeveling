using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static class WeaponFittingSceneBuilder
    {
        [MenuItem("Tools/Combat/Legacy Trident Fitting/Open")]
        public static void Open() => EditorSceneManager.OpenScene(CombatProjectPaths.FittingScene);

        [MenuItem("Tools/Combat/Legacy Trident Fitting/Rebuild")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            var sourcePose = AssetDatabase.LoadAllAssetsAtPath(CombatProjectPaths.FittingAnimation).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
            if (!sourcePose) throw new InvalidOperationException("BASE_ANIM is a fitting-only asset; restore it to rebuild the fitting scene.");
            var rig = CombatRigImportChecks.LoadRig();
            CombatRigImportChecks.ValidateBindings(rig.model, new[] { sourcePose });
            string controllerPath = CombatProjectPaths.FittingRoot + "/WeaponFitting.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (!controller) controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            var stateMachine = controller.layers[0].stateMachine;
            foreach (var state in stateMachine.states) stateMachine.RemoveState(state.state);
            stateMachine.defaultState = stateMachine.AddState("FittingPose"); stateMachine.defaultState.motion = sourcePose;
            EditorUtility.SetDirty(controller); AssetDatabase.SaveAssetIfDirty(controller);
            var previous = SceneManager.GetActiveScene();
            var existing = SceneManager.GetSceneByPath(CombatProjectPaths.FittingScene);
            if (existing.IsValid() && existing.isDirty) EditorSceneManager.SaveScene(existing);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(scene);
            if (existing.IsValid()) EditorSceneManager.CloseScene(existing, true);
            try
            {
                int index = 0;
                foreach (string variant in new[] { "TridentOriginal", "TridentUpdated" })
                {
                    var actor = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CombatProjectPaths.PlayerPrefab));
                    PrefabUtility.UnpackPrefabInstance(actor, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    actor.name = variant + " - fitting only"; actor.tag = "EditorOnly";
                    actor.transform.SetPositionAndRotation(new Vector3(index++ * 7, 0, 0), Quaternion.identity);
                    var fittingRig = Object.Instantiate(rig); fittingRig.weaponVisual = AssetDatabase.LoadAssetAtPath<WeaponVisualData>(CombatProjectPaths.WeaponVisuals + "/" + variant + ".asset");
                    CombatWeaponBuilder.Configure(actor, fittingRig); Object.DestroyImmediate(fittingRig);
                    var animation = actor.GetComponent<CombatAnimationController>(); var animator = animation.animator;
                    animator.runtimeAnimatorController = controller; animator.applyRootMotion = false;
                    sourcePose.SampleAnimation(animator.gameObject, 0);
                    foreach (var trail in actor.GetComponentsInChildren<TrailRenderer>()) { trail.Clear(); Object.DestroyImmediate(trail); }
                    foreach (var type in new[] { typeof(PlayerController), typeof(EnemyAI), typeof(CharacterCombat), typeof(Posture), typeof(Health), typeof(HitDetection), typeof(CombatAnimationController) })
                        if (actor.GetComponent(type)) Object.DestroyImmediate(actor.GetComponent(type));
                    Object.DestroyImmediate(actor.GetComponent<CharacterController>());
                }
                var camera = new GameObject("Fitting Camera").AddComponent<Camera>(); camera.orthographic = true; camera.orthographicSize = 3.5f;
                camera.transform.SetPositionAndRotation(new Vector3(4.4f, 1.2f, 10), Quaternion.Euler(0, 180, 0));
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.12f, .17f, .22f); camera.gameObject.AddComponent<AudioListener>();
                var light = new GameObject("Fitting Light").AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.8f;
                light.transform.rotation = Quaternion.Euler(35, -30, 0);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene, CombatProjectPaths.FittingScene)) throw new InvalidOperationException("Could not save fitting scene.");
            }
            finally
            {
                if (previous.IsValid()) SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [MenuItem("Tools/Combat/Legacy Trident Fitting/Save Selected Grip")]
        public static void SaveSelectedGrip()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Adjust the saved fitting pose in Edit Mode.");
            if (SceneManager.GetActiveScene().path != CombatProjectPaths.FittingScene || !Selection.activeTransform)
                throw new InvalidOperationException("Open WeaponFitting and select a weapon or its socket.");
            var selected = Selection.activeTransform;
            var socket = selected;
            while (socket && socket.name != CombatWeaponBuilder.SocketName) socket = socket.parent;
            if (!socket) socket = selected.root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == CombatWeaponBuilder.SocketName);
            if (!socket) throw new InvalidOperationException("Selected object has no weapon socket.");
            string variant = socket.root.name.StartsWith("TridentOriginal") ? "TridentOriginal" : "TridentUpdated";
            var data = AssetDatabase.LoadAssetAtPath<WeaponVisualData>(CombatProjectPaths.WeaponVisuals + "/" + variant + ".asset");
            Undo.RecordObject(data, "Save weapon grip");
            data.gripOffset = Vector3.Scale(socket.localPosition, socket.parent.lossyScale);
            data.gripEulerAngles = socket.localEulerAngles;
            EditorUtility.SetDirty(data); AssetDatabase.SaveAssetIfDirty(data);
            Debug.Log("Saved " + variant + ". Open CombatTest and use Update Weapon From TridentRig to apply.");
        }
    }
}
