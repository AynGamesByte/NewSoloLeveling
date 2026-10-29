using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace SoloLeveling.Combat.Editor
{
    public static class CombatPrototypeEditor
    {
        [MenuItem("Tools/Combat/Inspect R15 Assets")]
        public static void Inspect()
        {
            var output = new StringBuilder();
            foreach (var path in AssetDatabase.FindAssets("t:Model", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).Where(p => p.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)))
            {
                output.AppendLine(path);
                foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (asset is Avatar avatar) output.AppendLine($"AVATAR ASSET {avatar.name} valid={avatar.isValid} human={avatar.isHuman}");
                    if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                    {
                        var bindings = AnimationUtility.GetCurveBindings(clip);
                        output.AppendLine($"CLIP {clip.name} length={clip.length:F3} loop={clip.isLooping} humanoid={clip.humanMotion} bindings={bindings.Length}");
                        output.AppendLine("CURVE ROOTS " + string.Join(", ", bindings.Select(b => b.path).Distinct().Take(8)));
                    }
                }
                var model = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                foreach (var t in model.GetComponentsInChildren<Transform>(true))
                    if (!t.name.EndsWith("_end") && (t.parent == model.transform || t.name.Contains("Hand") || t.name.Contains("Root") || t.name.Contains("Torso")))
                        output.AppendLine($"NODE {AnimationUtility.CalculateTransformPath(t, model.transform)} position={t.position} local={t.localPosition} rot={t.eulerAngles} scale={t.lossyScale}");
                foreach (var renderer in model.GetComponentsInChildren<Renderer>()) output.AppendLine($"MESH {renderer.name} bounds={renderer.bounds}");
                var animator = model.GetComponent<Animator>();
                if (animator && animator.avatar) output.AppendLine($"AVATAR {animator.avatar.name} valid={animator.avatar.isValid} human={animator.avatar.isHuman}");
                UnityEngine.Object.DestroyImmediate(model);
            }
            File.WriteAllText("Library/CombatPrototype.inspection.txt", output.ToString());
            Debug.Log("R15 inspection: Library/CombatPrototype.inspection.txt");
        }
    }
}
