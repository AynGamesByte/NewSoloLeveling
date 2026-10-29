using UnityEngine;

namespace SoloLeveling.Combat
{
    [CreateAssetMenu(menuName = "Combat/Character Progression", fileName = "CharacterProgression")]
    public sealed class CharacterProgressionData : ScriptableObject
    {
        // Prototype balance only. At the reference attribute, authored resource maxima are unchanged.
        public const int DefaultStartingAttribute = 10;
        public const float DefaultVitalityHealthPerPoint = 10;
        public const float DefaultPostureCapacityPerPoint = 5;
        public const float DefaultDexterityDeflectPerPoint = .02f;
        public const int DefaultFirstLevelExperience = 100;
        public const int DefaultExperienceIncreasePerLevel = 50;
        public const int DefaultPointsPerLevel = 1;

        [Header("Prototype attribute balance")]
        [Min(0)] public int startingAttribute = DefaultStartingAttribute;
        [Min(0)] public float vitalityHealthPerPoint = DefaultVitalityHealthPerPoint;
        [Min(0)] public float postureCapacityPerPoint = DefaultPostureCapacityPerPoint;
        [Min(0)] public float dexterityDeflectPerPoint = DefaultDexterityDeflectPerPoint;

        [Header("Prototype level balance")]
        [Min(1)] public int firstLevelExperience = DefaultFirstLevelExperience;
        [Min(0)] public int experienceIncreasePerLevel = DefaultExperienceIncreasePerLevel;
        [Min(1)] public int pointsPerLevel = DefaultPointsPerLevel;

        public long ExperienceForLevel(int level) => Mathf.Max(1, firstLevelExperience)
            + (long)Mathf.Max(0, experienceIncreasePerLevel) * (Mathf.Max(1, level) - 1);

        void OnValidate()
        {
            startingAttribute = Mathf.Max(0, startingAttribute);
            vitalityHealthPerPoint = Mathf.Max(0, vitalityHealthPerPoint);
            postureCapacityPerPoint = Mathf.Max(0, postureCapacityPerPoint);
            dexterityDeflectPerPoint = Mathf.Max(0, dexterityDeflectPerPoint);
            firstLevelExperience = Mathf.Max(1, firstLevelExperience);
            experienceIncreasePerLevel = Mathf.Max(0, experienceIncreasePerLevel);
            pointsPerLevel = Mathf.Max(1, pointsPerLevel);
        }
    }
}
