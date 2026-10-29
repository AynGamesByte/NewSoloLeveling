using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static class ForestWeaponHoldersBuilder
    {
        const string ScenePath = "Assets/Game/Scenes/ForestTest.unity";

        [MenuItem("Tools/Combat/Add Weapon Holders to Forest Player")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode before adding scene holders.");
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            var player = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<PlayerController>(true)).Single();
            var switcher = player.GetComponent<WeaponSwitcher>();
            if (switcher.UsesSceneHolders)
            {
                Focus(switcher.sceneHolders[0].rightHolder.transform);
                Debug.Log("Forest player already has scene holders. Existing transforms were preserved.");
                return;
            }
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save the current ForestTest scene.");
            string backup = "Library/ForestTest.beforeSceneWeaponHolders." + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".unity";
            File.Copy(ScenePath, backup);
            var report = new StringBuilder("ForestTest: plain hand holders, local position/rotation zero\nBackup: " + backup + "\n");
            var detection = player.GetComponent<HitDetection>();
            var model = player.GetComponent<CombatAnimationController>().animator.transform;
            var entries = new WeaponSceneHolders[switcher.weapons.Length];
            for (int index = 0; index < entries.Length; index++)
            {
                var loadout = switcher.weapons[index];
                var entry = new WeaponSceneHolders { hitRadius = loadout.rightHandVisual.hitRadius };
                entry.rightHolder = CreateHolder(loadout.name, switcher.rightHand, loadout.rightHandVisual, loadout.rightMeshName, model, switcher.trailMaterial,
                    out entry.rightModel, out entry.bladeBase, out entry.bladeTip, out entry.trail);
                if (loadout.leftHandVisual)
                {
                    entry.leftHolder = CreateHolder(loadout.name, switcher.leftHand, loadout.leftHandVisual, loadout.leftMeshName, model, switcher.trailMaterial,
                        out _, out entry.secondaryBase, out entry.secondaryTip, out entry.secondaryTrail);
                }
                entry.rightHolder.SetActive(index == switcher.startingWeapon);
                if (entry.leftHolder) entry.leftHolder.SetActive(index == switcher.startingWeapon);
                entries[index] = entry;
                report.AppendLine((index + 1) + " " + loadout.name + ": " + AnimationUtility.CalculateTransformPath(entry.rightHolder.transform, player.transform));
                VerifyZero(entry.rightHolder.transform);
                VerifyZero(entry.rightModel);
                if (entry.leftHolder)
                {
                    VerifyZero(entry.leftHolder.transform);
                    VerifyZero(entry.leftHolder.transform.GetChild(0));
                }
            }
            var oldWeapon = switcher.initialWeaponRoot;
            switcher.sceneHolders = entries; switcher.initialWeaponRoot = null;
            var selected = entries[Mathf.Clamp(switcher.startingWeapon, 0, entries.Length - 1)];
            detection.bladeBase = selected.bladeBase; detection.bladeTip = selected.bladeTip; detection.trail = selected.trail;
            detection.secondaryBase = selected.secondaryBase; detection.secondaryTip = selected.secondaryTip; detection.secondaryTrail = selected.secondaryTrail;
            detection.bladeRadius = selected.hitRadius * Mathf.Abs(selected.rightModel.lossyScale.x);
            if (oldWeapon) Object.DestroyImmediate(oldWeapon);
            EditorUtility.SetDirty(switcher); EditorUtility.SetDirty(detection);
            PrefabUtility.RecordPrefabInstancePropertyModifications(switcher);
            PrefabUtility.RecordPrefabInstancePropertyModifications(detection);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save ForestTest weapon holders.");
            foreach (var window in Resources.FindObjectsOfTypeAll<WeaponGripFittingWindow>()) window.Close();
            Focus(entries[0].rightHolder.transform);
            report.AppendLine("All holders and model roots have local Position=(0,0,0), Rotation=(0,0,0). Holder Scale=(1,1,1).\nRESULT: PASS");
            File.WriteAllText("Library/CombatWeapons.scene-holders.txt", report.ToString());
        }

        static GameObject CreateHolder(string name, Transform hand, WeaponVisualData visual, string meshName, Transform characterModel, Material trailMaterial,
            out Transform model, out Transform bladeBase, out Transform bladeTip, out TrailRenderer trail)
        {
            var holder = new GameObject("WeaponHolder_" + name);
            holder.transform.SetParent(hand, false);
            var geometry = (GameObject)PrefabUtility.InstantiatePrefab(visual.model, holder.transform);
            PrefabUtility.UnpackPrefabInstance(geometry, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            geometry.name = name + "_Model"; model = geometry.transform;
            model.localPosition = Vector3.zero; model.localRotation = Quaternion.identity;
            // Only compensate FBX bone units. The holder and model have no grip offsets.
            model.localScale = Vector3.one * (Mathf.Abs(characterModel.lossyScale.x) / Mathf.Abs(hand.lossyScale.x));
            foreach (var renderer in geometry.GetComponentsInChildren<Renderer>(true))
            {
                if (!string.IsNullOrEmpty(meshName) && !renderer.name.Contains(meshName)) { Object.DestroyImmediate(renderer.gameObject); continue; }
                if (!visual.materialOverride) continue;
                renderer.sharedMaterials = Enumerable.Repeat(visual.materialOverride, renderer.sharedMaterials.Length).ToArray();
            }
            foreach (var collider in geometry.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
            bladeBase = new GameObject("Blade Base").transform; bladeBase.SetParent(model, false); bladeBase.localPosition = visual.damageBasePoint;
            bladeTip = new GameObject("Blade Tip").transform; bladeTip.SetParent(model, false); bladeTip.localPosition = visual.tipPoint;
            trail = bladeTip.gameObject.AddComponent<TrailRenderer>();
            trail.time = .13f; trail.startWidth = .1f; trail.endWidth = 0; trail.minVertexDistance = .06f;
            trail.sharedMaterial = trailMaterial; trail.startColor = new Color(.45f, .8f, 1, .75f); trail.endColor = new Color(.45f, .8f, 1, 0); trail.emitting = false;
            return holder;
        }

        static void VerifyZero(Transform item)
        {
            if (item.localPosition != Vector3.zero || Quaternion.Angle(item.localRotation, Quaternion.identity) > .001f)
                throw new InvalidOperationException(item.name + " must start with zero local position and rotation.");
        }

        static void Focus(Transform holder)
        {
            Selection.activeGameObject = holder.gameObject;
            EditorGUIUtility.PingObject(holder.gameObject);
            Tools.current = Tool.Move; Tools.pivotMode = PivotMode.Pivot;
            var view = SceneView.lastActiveSceneView ? SceneView.lastActiveSceneView : EditorWindow.GetWindow<SceneView>();
            view.rotation = Quaternion.Euler(12, 200, 0);
            view.Frame(new Bounds(holder.GetComponentInParent<PlayerController>().transform.position + Vector3.up * 1.1f, Vector3.one * 3.4f), true);
            view.Focus();
        }
    }
}
