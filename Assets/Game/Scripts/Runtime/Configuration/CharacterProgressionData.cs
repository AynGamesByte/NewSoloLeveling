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
        public const int DefaultDexterityPointsForMaximumSpeed = 100;
        public const float DefaultMaximumAttackSpeedMultiplier = 2.15f;
        public const float DefaultMaximumDodgeSpeedMultiplier = 1.5f;
        public const float DefaultMaximumDodgeDistanceMultiplier = 2;
        public const float DefaultMaximumJumpSpeedMultiplier = 1.25f;
        public const float DefaultMaximumLocomotionSpeedMultiplier = 1.8f;
        public const int DefaultFirstLevelExperience = 100;
        public const int DefaultExperienceIncreasePerLevel = 50;
        public const int DefaultPointsPerLevel = 1;

        [Header("Prototype attribute balance")]
        [Min(0)] public int startingAttribute = DefaultStartingAttribute;
        [Min(0)] public float vitalityHealthPerPoint = DefaultVitalityHealthPerPoint;
        [Min(0)] public float postureCapacityPerPoint = DefaultPostureCapacityPerPoint;
        [Min(0)] public float dexterityDeflectPerPoint = DefaultDexterityDeflectPerPoint;

        [Header("Dexterity action speed")]
        [Tooltip("Allocated Dexterity above startingAttribute needed to reach speed and dodge-distance caps. Running has its own base and maximum in PlayerController.")]
        [Min(1)] public int dexterityPointsForMaximumSpeed = DefaultDexterityPointsForMaximumSpeed;
        [Min(1)] public float maximumAttackSpeedMultiplier = DefaultMaximumAttackSpeedMultiplier;
        [Min(1)] public float maximumDodgeSpeedMultiplier = DefaultMaximumDodgeSpeedMultiplier;
        [Tooltip("Maximum player dodge distance relative to the weapon's base distance. Never exceeds twice the base.")]
        [Range(1, 2)] public float maximumDodgeDistanceMultiplier = DefaultMaximumDodgeDistanceMultiplier;
        [Min(1)] public float maximumJumpSpeedMultiplier = DefaultMaximumJumpSpeedMultiplier;
        [Min(1)] public float maximumLocomotionSpeedMultiplier = DefaultMaximumLocomotionSpeedMultiplier;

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
            dexterityPointsForMaximumSpeed = Mathf.Max(1, dexterityPointsForMaximumSpeed);
            maximumAttackSpeedMultiplier = Mathf.Max(1, maximumAttackSpeedMultiplier);
            maximumDodgeSpeedMultiplier = Mathf.Max(1, maximumDodgeSpeedMultiplier);
            maximumDodgeDistanceMultiplier = Mathf.Clamp(maximumDodgeDistanceMultiplier, 1, 2);
            maximumJumpSpeedMultiplier = Mathf.Max(1, maximumJumpSpeedMultiplier);
            maximumLocomotionSpeedMultiplier = Mathf.Max(1, maximumLocomotionSpeedMultiplier);
            firstLevelExperience = Mathf.Max(1, firstLevelExperience);
            experienceIncreasePerLevel = Mathf.Max(0, experienceIncreasePerLevel);
            pointsPerLevel = Mathf.Max(1, pointsPerLevel);
        }
    }
}
