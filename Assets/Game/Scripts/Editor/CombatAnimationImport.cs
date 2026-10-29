using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    // Generic clips bind by transform path. Adapt the old export root without
    // changing the purchased FBX or adding a runtime position correction.
    public static class CombatAnimationImport
    {
        public static AnimationClip Adapt(AnimationClip source, GameObject target)
        {
            string sourcePath = AssetDatabase.GetAssetPath(source);
            var originalModel = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
            var sourceMotionRoot = originalModel.GetComponentsInChildren<Transform>(true).Single(t => t.name == "HumanoidRootPart");
            var targetMotionRoot = target.GetComponentsInChildren<Transform>(true).Single(t => t.name == "HumanoidRootPart");
            string oldRoot = AnimationUtility.CalculateTransformPath(sourceMotionRoot.parent, originalModel.transform);
            string newRoot = AnimationUtility.CalculateTransformPath(targetMotionRoot.parent, target.transform);
            string oldMotion = AnimationUtility.CalculateTransformPath(sourceMotionRoot, originalModel.transform);
            string newMotion = AnimationUtility.CalculateTransformPath(targetMotionRoot, target.transform);
            var copy = Object.Instantiate(source); copy.hideFlags = HideFlags.None;
            var bindings = AnimationUtility.GetCurveBindings(source);
            // Some FBX exports omit the armature prefix. Map the actual curve
            // paths, rather than assuming they match the imported model root.
            string curveRoot = bindings.Select(b => b.path).FirstOrDefault(p => p == oldMotion || p.EndsWith("/HumanoidRootPart", StringComparison.Ordinal) || p == "HumanoidRootPart");
            string curveArmature = curveRoot == "HumanoidRootPart" ? "" : curveRoot != null ? curveRoot.Substring(0, curveRoot.Length - "/HumanoidRootPart".Length) : oldRoot;
            foreach (var binding in bindings) AnimationUtility.SetEditorCurve(copy, binding, null);
            foreach (var binding in bindings)
            {
                var mapped = binding;
                if (curveRoot != null && (binding.path == curveRoot || binding.path.StartsWith(curveRoot + "/", StringComparison.Ordinal)))
                    mapped.path = newMotion + binding.path.Substring(curveRoot.Length);
                else if (binding.path == curveArmature)
                    mapped.path = newRoot;
                else if (binding.path == oldRoot || binding.path.StartsWith(oldRoot + "/", StringComparison.Ordinal))
                    mapped.path = newRoot + binding.path.Substring(oldRoot.Length);
                var curve = AnimationUtility.GetEditorCurve(source, binding);
                if (binding.type == typeof(Transform) && binding.propertyName.StartsWith("m_LocalPosition.", StringComparison.Ordinal) && (mapped.path == newRoot || mapped.path == newMotion))
                {
                    var from = mapped.path == newRoot ? sourceMotionRoot.parent : sourceMotionRoot;
                    var to = mapped.path == newRoot ? targetMotionRoot.parent : targetMotionRoot;
                    int axis = binding.propertyName.EndsWith("x") ? 0 : binding.propertyName.EndsWith("y") ? 1 : 2;
                    float correction = to.localPosition[axis] - from.localPosition[axis];
                    var keys = curve.keys;
                    for (int i = 0; i < keys.Length; i++) keys[i].value += correction;
                    curve.keys = keys;
                }
                AnimationUtility.SetEditorCurve(copy, mapped, curve);
            }
            CombatRigImportChecks.ValidateBindings(target, new[] { copy });
            return copy;
        }
        public static AnimationClip Save(AnimationClip source, GameObject target, string name, bool loop, string folder = CombatProjectPaths.Clips)
        {
            var adapted = Adapt(source, target); adapted.name = name;
            var settings = AnimationUtility.GetAnimationClipSettings(adapted); settings.loopTime = loop; settings.loopBlend = loop;
            AnimationUtility.SetAnimationClipSettings(adapted, settings);
            string path = folder + "/" + name + ".anim";
            var asset = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (!asset) { asset = adapted; AssetDatabase.CreateAsset(asset, path); }
            else { EditorUtility.CopySerialized(adapted, asset); Object.DestroyImmediate(adapted); }
            EditorUtility.SetDirty(asset); AssetDatabase.SaveAssetIfDirty(asset); return asset;
        }
        public static Dictionary<string, AnimationClip> Prepare(CombatRigData rig)
        {
            Directory.CreateDirectory(CombatProjectPaths.Clips); AssetDatabase.Refresh();
            var clips = new Dictionary<string, AnimationClip>
            {
                { "Idle", Save(rig.idle, rig.model, "Idle", true) },
                { "Walk", Save(rig.walk, rig.model, "Walk", true) },
                { "Run", Save(rig.run, rig.model, "Run", true) },
                { "LightAttack", Save(rig.lightAttack, rig.model, "LightAttack", false) },
                { "HeavyAttack", Save(rig.heavyAttack, rig.model, "HeavyAttack", false) },
                { "Block", Save(rig.block, rig.model, "Guard", true) },
                { "GuardReaction", Save(rig.deflectReaction, rig.model, "Deflect", false) },
                { "HitReaction", Save(rig.hitReaction, rig.model, "HitReaction", false) },
                { "PostureBroken", Save(rig.postureBroken ? rig.postureBroken : rig.hitReaction, rig.model, "PostureBreak", false) }
            };
            clips["Jump"] = rig.jump ? Save(rig.jump, rig.model, "Jump", false) : clips["Idle"];
            return clips;
        }
    }
}
