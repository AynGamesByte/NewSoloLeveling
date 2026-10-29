using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static class CombatRigImportChecks
    {
        public const string RigPath = CombatProjectPaths.Rig;
        public static CombatRigData LoadRig()
        {
            var rig = AssetDatabase.LoadAssetAtPath<CombatRigData>(RigPath);
            if (rig) return rig;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(CombatProjectPaths.Model);
            if (!model) throw new InvalidOperationException("Model not found: " + CombatProjectPaths.Model);
            var clips = AssetDatabase.LoadAllAssetsAtPath(CombatProjectPaths.Animations).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToArray();
            AnimationClip Clip(string name) => clips.SingleOrDefault(c => CombatSceneBuilder.Meaning(c.name) == CombatSceneBuilder.Meaning(name)) ?? throw new InvalidOperationException("Trident clip not found: " + name);
            rig = ScriptableObject.CreateInstance<CombatRigData>();
            rig.model = model; rig.idle = Clip("idle"); rig.walk = Clip("WalkWeaponSide"); rig.run = Clip("run");
            rig.weaponVisual = AssetDatabase.LoadAssetAtPath<WeaponVisualData>(CombatProjectPaths.WeaponVisuals + "/TridentUpdated.asset");
            rig.lightAttack = Clip("M1 1"); rig.heavyAttack = Clip("Spear Heavy"); rig.block = Clip("blocking");
            rig.deflectReaction = Clip("parrying top"); rig.hitReaction = Clip("parried top"); rig.postureBroken = Clip("parried left");
            AssetDatabase.CreateAsset(rig, RigPath);
            return rig;
        }

        public static void ValidateBindings(GameObject model, IEnumerable<AnimationClip> clips)
        {
            foreach (var clip in clips.Where(c => c).Distinct())
            {
                if (clip.humanMotion || clip.legacy) throw new InvalidOperationException("Expected a Generic Mecanim clip: " + clip.name);
                var missing = AnimationUtility.GetCurveBindings(clip)
                    .Where(b => b.type == typeof(Transform) && b.path.Length > 0 && !model.transform.Find(b.path))
                    .Select(b => b.path).Distinct().ToArray();
                if (missing.Length > 0)
                    throw new InvalidOperationException($"{clip.name}: {missing.Length} bone paths do not exist on {model.name}. Check Preserve Hierarchy / armature names.\n" + string.Join("\n", missing.Take(8)));
            }
        }

        [MenuItem("Tools/Combat/Validate Trident Import")]
        public static void ValidateImport()
        {
            var rig = LoadRig();
            var clips = AssetDatabase.LoadAllAssetsAtPath(CombatProjectPaths.Animations).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToArray();
            foreach (var clip in clips) { var adapted = CombatAnimationImport.Adapt(clip, rig.model); Object.DestroyImmediate(adapted); }
            var output = new StringBuilder($"Model: {AssetDatabase.GetAssetPath(rig.model)}\nAnimation source: {CombatProjectPaths.Animations}\nAll {clips.Length} clips are compatible after import preparation.\n");
            var instance = Object.Instantiate(rig.model);
            try
            {
                var root = instance.GetComponentsInChildren<Transform>().Single(t => t.name == "HumanoidRootPart");
                var hand = instance.GetComponentsInChildren<Transform>().Single(t => t.name == "RightHand");
                foreach (var clip in new[] { rig.idle, rig.walk, rig.run, rig.lightAttack, rig.heavyAttack, rig.block })
                {
                    var adapted = CombatAnimationImport.Adapt(clip, rig.model);
                    output.AppendLine("CLIP " + clip.name + " length=" + clip.length);
                    for (int frame = 0; frame <= 10; frame++)
                    {
                        float t = frame / 10f; adapted.SampleAnimation(instance, t * adapted.length);
                        output.AppendLine($"  {t:F1} root={root.position} handDelta={hand.position - root.position} handEuler={hand.eulerAngles} handY={hand.up} handZ={hand.forward}");
                    }
                    Object.DestroyImmediate(adapted);
                }
            }
            finally { Object.DestroyImmediate(instance); }
            File.WriteAllText("Library/CombatPrototype.trident-import.txt", output.ToString());
            Debug.Log("Trident import paths verified. See Library/CombatPrototype.trident-import.txt");
        }
    }
}
