using UnityEngine;

namespace SoloLeveling.Combat
{
    [CreateAssetMenu(menuName = "Combat/Brainrot Balance", fileName = "BrainrotBalance")]
    public sealed class BrainrotBalanceData : ScriptableObject
    {
        public const float DefaultBaseHealth = 84;
        public const float DefaultHealthPerLevel = 1.6f;
        public const float MaximumVisualSize = 2;
        [Header("Ground slam radius by level")]
        [Min(.1f)] public float baseSlamRadius = 5;
        [Min(.1f)] public float maximumSlamRadius = 8;
        [Min(2)] public int maximumSlamRadiusLevel = 100;
        public float SlamRadiusAt(int level) => Mathf.Lerp(Mathf.Max(.1f, baseSlamRadius),
            Mathf.Max(baseSlamRadius, maximumSlamRadius), Mathf.InverseLerp(1, Mathf.Max(2, maximumSlamRadiusLevel), Mathf.Max(1, level)));
        [Header("Level 1, then growth per additional level")]
        [Min(1)] public float baseHealth = DefaultBaseHealth;
        [Min(0)] public float healthPerLevel = DefaultHealthPerLevel;
        [Min(0)] public float quadraticHealthGrowth;
        [Min(1)] public float basePosture = 70;
        [Min(0)] public float posturePerLevel = 1.5f;
        [Min(0)] public float damageGrowthPerLevel = .012f;
        [Min(0)] public float postureDamageGrowthPerLevel = .025f;
        [Min(0)] public int baseExperience = 12;
        [Min(0)] public int experiencePerLevel = 4;
        [Header("Empowered spawn variant")]
        [Range(1, 4)] public float empoweredHealthMultiplier = 2.1f;
        [Range(1, 2)] public float empoweredDamageMultiplier = 1.15f;
        [Range(1, 2)] public float empoweredPostureMultiplier = 1.1f;
        [Range(1, 5)] public float empoweredExperienceMultiplier = 2.5f;
        [Header("Posture vulnerability")]
        [Range(1, 3)] public float brokenDuration = 2;
        [Min(1)] public float brokenDamageMultiplier = 2;
        [Tooltip("At this level ordinary hits stop interrupting attacks. Deflections and posture breaks still work.")]
        [Min(1)] public int staggerResistanceLevel = 10;
        [Min(0)] public float ordinaryHitStagger = .26f;
        [Header("Visual size relative to the original authored model")]
        [Tooltip("Size keys by level. Values are joined monotonically with linear interpolation; tangents do not change size.")]
        public AnimationCurve sizeByLevel = AnimationCurve.Linear(1, 1.25f, 100, MaximumVisualSize);

        public float SizeAt(int level)
        {
            if (sizeByLevel == null || sizeByLevel.length == 0)
                return Mathf.Lerp(1.25f, MaximumVisualSize, Mathf.InverseLerp(1, 100, Mathf.Max(1, level)));
            // Enforce the requested monotonic bounds even if Inspector keys are edited
            // out of order in value. Evaluated only on explicit level initialization.
            var keys = sizeByLevel.keys;
            float previousTime = 1, previousSize = 1.25f;
            float requested = Mathf.Max(1, level);
            for (int i = 0; i < keys.Length; i++)
            {
                float time = Mathf.Max(1, keys[i].time);
                float value = float.IsNaN(keys[i].value) || float.IsInfinity(keys[i].value) ? previousSize
                    : Mathf.Clamp(keys[i].value, previousSize, MaximumVisualSize);
                if (time <= previousTime) { previousSize = value; continue; }
                if (requested <= time)
                    return Mathf.Lerp(previousSize, value, Mathf.InverseLerp(previousTime, time, requested));
                previousTime = time; previousSize = value;
            }
            return previousSize;
        }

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
