using System;
using UnityEngine;

namespace SoloLeveling.Combat
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterStats))]
    public sealed class CharacterProgression : MonoBehaviour
    {
        [SerializeField, Min(1)] int level = 1;
        [SerializeField, Min(0)] long experience;
        [SerializeField, Min(0)] long unspentPoints;
        CharacterStats stats;
        bool spendingPoint;

        public int Level => level;
        public long Experience => experience;
        public long UnspentPoints => unspentPoints;
        // This is only the integer representation limit, not a designed gameplay level cap.
        public bool IsMaxLevel => level == int.MaxValue;
        public long ExperienceToNextLevel => IsMaxLevel ? 0 : ExperienceForLevel(level);
        public event Action Changed;
        // A single notification carries the final level even when one reward crosses many levels.
        public event Action<int> LevelUp;

        CharacterStats Stats => stats ? stats : stats = GetComponent<CharacterStats>();
        CharacterProgressionData Config => Stats.Config;
        void Awake() { stats = GetComponent<CharacterStats>(); }

        public void AddExperience(int amount)
        {
            if (amount <= 0 || IsMaxLevel) return;
            long available = experience > long.MaxValue - amount ? long.MaxValue : experience + amount;
            long firstCost = ExperienceForLevel(level);
            long increase = Config ? Mathf.Max(0, Config.experienceIncreasePerLevel)
                : CharacterProgressionData.DefaultExperienceIncreasePerLevel;
            int low = 0, high = int.MaxValue - level;
            // At most 31 iterations, including the constant-cost case. No loop per level gained.
            while (low < high)
            {
                int middle = low + (int)(((long)high - low + 1) / 2);
                if (TryGetCost(available, middle, firstCost, increase, out _)) low = middle;
                else high = middle - 1;
            }
            int gained = low;
            TryGetCost(available, gained, firstCost, increase, out long spent);
            level += gained;
            experience = IsMaxLevel ? 0 : available - spent;
            long pointsPerLevel = Config ? Mathf.Max(1, Config.pointsPerLevel)
                : CharacterProgressionData.DefaultPointsPerLevel;
            long points = gained * pointsPerLevel;
            unspentPoints = unspentPoints > long.MaxValue - points ? long.MaxValue : unspentPoints + points;
            int reachedLevel = level;
            Changed?.Invoke();
            if (gained > 0) LevelUp?.Invoke(reachedLevel);
        }

        public bool TrySpendPoint(CharacterAttribute attribute)
        {
            if (spendingPoint || unspentPoints <= 0 || !Stats.CanIncrease(attribute)) return false;
            spendingPoint = true;
            try
            {
                // Commit budget before the attribute event. A throwing observer cannot undo a spent point,
                // and a reentrant observer cannot start another allocation inside this transaction.
                unspentPoints--;
                if (!Stats.TryIncrease(attribute)) { unspentPoints++; return false; }
                Changed?.Invoke();
                return true;
            }
            finally { spendingPoint = false; }
        }

        long ExperienceForLevel(int atLevel) => Config ? Config.ExperienceForLevel(atLevel)
            : CharacterProgressionData.DefaultFirstLevelExperience
                + (long)CharacterProgressionData.DefaultExperienceIncreasePerLevel * (Mathf.Max(1, atLevel) - 1);

        static bool TryGetCost(long budget, int count, long firstCost, long increase, out long cost)
        {
            cost = 0;
            if (count == 0) return true;
            // Sum the arithmetic series without allowing intermediate multiplication to overflow.
            if (firstCost > budget / count) return false;
            cost = firstCost * count;
            long triangle = (long)count * (count - 1) / 2;
            if (increase > 0 && triangle > (budget - cost) / increase) return false;
            cost += triangle * increase;
            return true;
        }
    }
}
