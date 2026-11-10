using System;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace SoloLeveling.Combat.Editor
{
    public static partial class BrainrotBattlegroundSetup
    {
        [MenuItem("Tools/Brainrots/Inspect Selected Contact Poses")]
        public static void InspectSelectedContactPoses()
        {
            string path = AssetDatabase.GetAssetPath(Selection.activeObject);
            if (string.IsNullOrEmpty(path) || !path.StartsWith(BrainrotContentSetup.Prefabs + "/", StringComparison.Ordinal)
                || !path.EndsWith(".prefab", StringComparison.Ordinal))
                path = BrainrotContentSetup.Prefabs + "/Common/NoobiniPizzanini.prefab";
            Debug.Log(DescribeContactPoses(path));
        }

        // Samples only an isolated prefab contents scene; no source asset or open scene is saved.
        // Raw marker positions expose geometry risks without silently flattening the animation.
        public static string DescribeContactPoses(string prefabPath)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Inspect authored brainrot poses in Edit Mode.");
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var enemy = root.GetComponent<BrainrotEnemy>();
                var combat = root.GetComponent<CharacterCombat>();
                var animation = root.GetComponent<CombatAnimationController>();
                if (!enemy || !combat || !combat.weapon || !animation || !animation.animator
                    || !combat.hitDetection || !combat.hitDetection.bladeBase || !combat.hitDetection.bladeTip)
                    throw new InvalidOperationException("Expected the existing brainrot combat/animation assignments.");
                float size = enemy.levelSizing && enemy.balance ? enemy.balance.SizeAt(enemy.level) : 1;
                var report = new StringBuilder("Brainrot raw contact pose inspection: " + prefabPath + "\n");
                report.AppendLine("Actor-local metres; raw Motion markers, extended tip uses level footprint. Area attacks use their configured radial contact instead.");
                for (int variant = -1; variant < combat.weapon.LightAttackCount; variant++)
                {
                    var attack = variant < 0 ? combat.weapon.heavy : combat.weapon.LightAttack(variant);
                    if (attack == null || !attack.clip) continue;
                    for (int window = 0; window < attack.ContactWindowCount; window++)
                    {
                        Vector2 interval = attack.ContactWindow(window);
                        float minBaseY = float.PositiveInfinity, minTipY = float.PositiveInfinity;
                        float minForward = float.PositiveInfinity, maxForward = float.NegativeInfinity;
                        float maxLateral = 0;
                        for (int sample = 0; sample <= 16; sample++)
                        {
                            float t = Mathf.Lerp(interval.x, interval.y, sample / 16f);
                            attack.clip.SampleAnimation(animation.animator.gameObject, t * attack.clip.length);
                            Vector3 start = root.transform.InverseTransformPoint(combat.hitDetection.bladeBase.position);
                            Vector3 tip = root.transform.InverseTransformPoint(combat.hitDetection.bladeTip.position);
                            tip.x = start.x + (tip.x - start.x) * size;
                            tip.z = start.z + (tip.z - start.z) * size;
                            minBaseY = Mathf.Min(minBaseY, start.y); minTipY = Mathf.Min(minTipY, tip.y);
                            minForward = Mathf.Min(minForward, tip.z); maxForward = Mathf.Max(maxForward, tip.z);
                            maxLateral = Mathf.Max(maxLateral, Mathf.Abs(tip.x));
                        }
                        report.AppendFormat(System.Globalization.CultureInfo.InvariantCulture,
                            "{0}[{1}] {2:F2}-{3:F2}: baseY>={4:F2}, tipY>={5:F2}, tipZ={6:F2}..{7:F2}, |tipX|<={8:F2}{9}{10}\n",
                            attack.animatorState, window, interval.x, interval.y, minBaseY, minTipY,
                            minForward, maxForward, maxLateral, minTipY < 0 ? " [raw tip below actor feet]" : "",
                            attack.areaRadius > 0 ? " [radial contact]" : "");
                    }
                }
                return report.ToString();
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
