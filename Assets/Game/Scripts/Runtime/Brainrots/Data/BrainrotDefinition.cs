using UnityEngine;

namespace SoloLeveling.Brainrots
{
    [CreateAssetMenu(menuName = "Brainrots/Definition")]
    public sealed class BrainrotDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        public BrainrotRarity rarity;
        public Sprite icon;
        [Min(0)] public double baseIncomePerSec = 1;
        [Min(1)] public double incomeGrowth = 1.15;
        [Min(0)] public double baseUpgradeCost = 10;
        [Min(1)] public double upgradeCostGrowth = 1.25;
        [Tooltip("A display prefab containing no combat or spawning behaviour.")]
        public GameObject visualPrefab;
        public AudioClip pickupSfx;
        [Range(0, 1)] public float pickupSfxVolume = 1;
        [Header("Source provenance (no Addressables dependency)")]
        public string sourceVisualName;
        public string iconAddressKey;
        public string visualPrefabAddressKey;
        public string pickupSfxAddressKey;

        public double GetIncomePerSec(int level) => BrainrotEconomyMath.Progression(baseIncomePerSec, incomeGrowth, level);
        public double GetUpgradeCostForNextLevel(int currentLevel)
            => BrainrotEconomyMath.Progression(baseUpgradeCost, upgradeCostGrowth, currentLevel);

        void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(id)) id = name.Trim();
            baseIncomePerSec = BrainrotEconomyMath.NonNegative(baseIncomePerSec);
            baseUpgradeCost = BrainrotEconomyMath.NonNegative(baseUpgradeCost);
            if (double.IsNaN(incomeGrowth) || incomeGrowth < 1) incomeGrowth = 1;
            if (double.IsNaN(upgradeCostGrowth) || upgradeCostGrowth < 1) upgradeCostGrowth = 1;
        }
    }
}
