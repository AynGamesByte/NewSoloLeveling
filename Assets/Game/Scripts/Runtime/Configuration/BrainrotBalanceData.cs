using UnityEngine;

namespace SoloLeveling.Combat
{
    [CreateAssetMenu(menuName = "Combat/Brainrot Balance", fileName = "BrainrotBalance")]
    public sealed class BrainrotBalanceData : ScriptableObject
    {
        [Header("Level 1, then growth per additional level")]
        [Min(1)] public float baseHealth = 42;
        [Min(0)] public float healthPerLevel = 14;
        [Min(0)] public float quadraticHealthGrowth = .35f;
        [Min(1)] public float basePosture = 70;
        [Min(0)] public float posturePerLevel = 1.5f;
        [Min(0)] public float damageGrowthPerLevel = .14f;
        [Min(0)] public float postureDamageGrowthPerLevel = .025f;
        [Min(0)] public int baseExperience = 12;
        [Min(0)] public int experiencePerLevel = 4;
        [Header("Posture vulnerability")]
        [Range(1, 3)] public float brokenDuration = 2;
        [Min(1)] public float brokenDamageMultiplier = 2;
        [Tooltip("At this level ordinary hits stop interrupting attacks. Deflections and posture breaks still work.")]
        [Min(1)] public int staggerResistanceLevel = 10;
        [Min(0)] public float ordinaryHitStagger = .26f;

        public float HealthAt(int level)
        {
            float extra = Mathf.Max(1, level) - 1;
            return Mathf.Max(1, baseHealth + extra * healthPerLevel + extra * extra * quadraticHealthGrowth);
        }

        public float PostureAt(int level) => Mathf.Max(1, basePosture + (Mathf.Max(1, level) - 1f) * posturePerLevel);
        public float DamageAt(int level) => Mathf.Max(0, 1 + (Mathf.Max(1, level) - 1f) * damageGrowthPerLevel);
        public float PostureDamageAt(int level) => Mathf.Max(0, 1 + (Mathf.Max(1, level) - 1f) * postureDamageGrowthPerLevel);
        public int ExperienceAt(int level) => (int)System.Math.Min(int.MaxValue,
            System.Math.Max(0L, baseExperience + (long)(Mathf.Max(1, level) - 1) * experiencePerLevel));
    }
}
