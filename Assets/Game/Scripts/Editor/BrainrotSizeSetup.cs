using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SoloLeveling.Combat.Editor
{
    public static partial class BrainrotAttackSetup
    {
        [MenuItem("Tools/Brainrots/Author Level Size")]
        public static void ApplySizeTuning()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Use Edit Mode.");
            var paths = AssetDatabase.FindAssets("t:Prefab", new[] { BrainrotContentSetup.Prefabs })
                .Select(AssetDatabase.GUIDToAssetPath).ToArray();
            if (paths.Length != 70 || paths.Any(path => {
                var root = AssetDatabase.LoadAssetAtPath<GameObject>(path).transform;
                return !root.Find("Visual/Motion/Impact/Model") && !root.Find("Visual/Motion/Model");
            }))
                throw new InvalidOperationException("Expected all seventy authored brainrot model roots.");
            foreach (var path in paths)
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var enemy = root.GetComponent<BrainrotEnemy>();
                    enemy.levelSizing = true; enemy.CaptureSizeBaseline(); enemy.ApplySize();
                    if (enemy.balance) EditorUtility.SetDirty(enemy.balance);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Authored original-scale baselines and level-driven size on seventy brainrots.");
        }
    }
}
