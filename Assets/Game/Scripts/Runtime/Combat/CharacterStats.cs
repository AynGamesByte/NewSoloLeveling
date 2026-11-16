using System;
using UnityEngine;

namespace SoloLeveling.Combat
{
    public enum CharacterAttribute { Strength, Dexterity, Posture, Vitality }

    [DisallowMultipleComponent]
    [RequireComponent(typeof(Health), typeof(Posture))]
    public sealed class CharacterStats : MonoBehaviour
    {
        [SerializeField] CharacterProgressionData progressionData;
        [SerializeField, Min(0)] int strength = 10;
        [SerializeField, Min(0)] int dexterity = 10;
        [SerializeField, Min(0)] int posture = 10;
        [SerializeField, Min(0)] int vitality = 10;
        [SerializeField, Min(1)] float baseHealth = 120;
        [SerializeField, Min(1)] float basePosture = 100;

        public CharacterProgressionData Config => progressionData;
        public int Strength => strength;
        public int Dexterity => dexterity;
        public int Posture => posture;
        public int Vitality => vitality;
        public float BaseHealth => baseHealth;
        public float BasePosture => basePosture;
        public bool IsInitialized { get; private set; }
        public event Action Changed;

        int ReferenceAttribute => progressionData ? Mathf.Max(0, progressionData.startingAttribute)
            : CharacterProgressionData.DefaultStartingAttribute;
        public float MaximumHealth => Mathf.Max(1, baseHealth + ((float)vitality - ReferenceAttribute)
            * (progressionData ? Mathf.Max(0, progressionData.vitalityHealthPerPoint)
                : CharacterProgressionData.DefaultVitalityHealthPerPoint));
        public float MaximumPosture => Mathf.Max(1, basePosture + ((float)posture - ReferenceAttribute)
            * (progressionData ? Mathf.Max(0, progressionData.postureCapacityPerPoint)
                : CharacterProgressionData.DefaultPostureCapacityPerPoint));
        public float DeflectPostureMultiplier => Mathf.Max(.1f, 1 + ((float)dexterity - ReferenceAttribute)
            * (progressionData ? Mathf.Max(0, progressionData.dexterityDeflectPerPoint)
                : CharacterProgressionData.DefaultDexterityDeflectPerPoint));

        // Cast before subtraction so extreme valid integer attributes cannot overflow.
        // Consumers opt in: NPCs keep their authored action speed unless explicitly wired.
        public float ActionSpeedProgress => Mathf.Clamp01(((float)dexterity - ReferenceAttribute)
            / (progressionData ? Mathf.Max(1, progressionData.dexterityPointsForMaximumSpeed)
                : CharacterProgressionData.DefaultDexterityPointsForMaximumSpeed));
        public float AttackSpeedMultiplier => ActionSpeed(progressionData ? progressionData.maximumAttackSpeedMultiplier
            : CharacterProgressionData.DefaultMaximumAttackSpeedMultiplier);
        public float DodgeSpeedMultiplier => ActionSpeed(progressionData ? progressionData.maximumDodgeSpeedMultiplier
            : CharacterProgressionData.DefaultMaximumDodgeSpeedMultiplier);
        public float DodgeDistanceMultiplier => Mathf.Lerp(1, Mathf.Clamp(progressionData ? progressionData.maximumDodgeDistanceMultiplier
            : CharacterProgressionData.DefaultMaximumDodgeDistanceMultiplier, 1, 2), ActionSpeedProgress);
        public float JumpSpeedMultiplier => ActionSpeed(progressionData ? progressionData.maximumJumpSpeedMultiplier
            : CharacterProgressionData.DefaultMaximumJumpSpeedMultiplier);
        public float LocomotionSpeedMultiplier => ActionSpeed(progressionData ? progressionData.maximumLocomotionSpeedMultiplier
            : CharacterProgressionData.DefaultMaximumLocomotionSpeedMultiplier);

        float ActionSpeed(float maximum) => Mathf.Lerp(1, Mathf.Max(1, maximum), ActionSpeedProgress);

        Health health;
        SoloLeveling.Combat.Posture postureResource;

        void Awake() => CacheResources();
        void Start() => Initialize();

        // Start runs after every component's Awake, including Health's initial Restore.
        // Calling Initialize again never fills resources or resets combat state.
        public void Initialize()
        {
            if (IsInitialized) return;
            CacheResources();
            IsInitialized = true;
            ApplyMaximums(true);
            Changed?.Invoke();
        }

        public void Configure(CharacterProgressionData data, int initialStrength = 10, int initialDexterity = 10,
            int initialPosture = 10, int initialVitality = 10, float baseHealth = 120, float basePosture = 100)
        {
            if (IsInitialized) throw new InvalidOperationException("Configure attributes before character initialization.");
            if (initialStrength < 0 || initialDexterity < 0 || initialPosture < 0 || initialVitality < 0)
                throw new ArgumentOutOfRangeException(nameof(initialStrength), "Attributes must be nonnegative.");
            if (baseHealth < 1 || float.IsNaN(baseHealth) || float.IsInfinity(baseHealth))
                throw new ArgumentOutOfRangeException(nameof(baseHealth));
            if (basePosture < 1 || float.IsNaN(basePosture) || float.IsInfinity(basePosture))
                throw new ArgumentOutOfRangeException(nameof(basePosture));
            progressionData = data;
            strength = initialStrength; dexterity = initialDexterity;
            posture = initialPosture; vitality = initialVitality;
            this.baseHealth = baseHealth; this.basePosture = basePosture;
        }

        public int Get(CharacterAttribute attribute)
        {
            switch (attribute)
            {
                case CharacterAttribute.Strength: return strength;
                case CharacterAttribute.Dexterity: return dexterity;
                case CharacterAttribute.Posture: return posture;
                case CharacterAttribute.Vitality: return vitality;
                default: throw new ArgumentOutOfRangeException(nameof(attribute));
            }
        }

        internal bool CanIncrease(CharacterAttribute attribute)
        {
            switch (attribute)
            {
                case CharacterAttribute.Strength: return strength < int.MaxValue;
                case CharacterAttribute.Dexterity: return dexterity < int.MaxValue;
                case CharacterAttribute.Posture: return posture < int.MaxValue;
                case CharacterAttribute.Vitality: return vitality < int.MaxValue;
                default: return false;
            }
        }

        internal bool TryIncrease(CharacterAttribute attribute)
        {
            if (!CanIncrease(attribute)) return false;
            switch (attribute)
            {
                case CharacterAttribute.Strength: strength++; break;
                case CharacterAttribute.Dexterity: dexterity++; break;
                case CharacterAttribute.Posture: posture++; break;
                case CharacterAttribute.Vitality: vitality++; break;
            }
            // Before Start only the starting values change; initial resource setup still happens once in Start.
            if (IsInitialized) ApplyMaximums(false);
            Changed?.Invoke();
            return true;
        }

        internal void ResetAttributes() => RestoreAttributes(ReferenceAttribute, ReferenceAttribute,
            ReferenceAttribute, ReferenceAttribute);

        internal void RestoreAttributes(int newStrength, int newDexterity, int newPosture, int newVitality)
        {
            strength = newStrength; dexterity = newDexterity;
            posture = newPosture; vitality = newVitality;
            if (IsInitialized) ApplyMaximums(false);
            Changed?.Invoke();
        }

        void CacheResources()
        {
            if (!health) health = GetComponent<Health>();
            if (!postureResource) postureResource = GetComponent<SoloLeveling.Combat.Posture>();
        }

        void ApplyMaximums(bool initialFill)
        {
            health.SetMaximum(MaximumHealth, initialFill);
            postureResource.SetMaximum(MaximumPosture);
        }
    }
}
