using System;
using UnityEngine;

namespace SoloLeveling.Combat
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterStats))]
    public sealed class CharacterProgression : MonoBehaviour
    {
        public const int RebirthRequiredLevel = 20;
        public const string DefaultSaveKey = "NewSoloLeveling.CharacterProgression.v1";

        [SerializeField, Min(1)] int level = 1;
        [SerializeField, Min(0)] long experience;
        [SerializeField, Min(0)] long unspentPoints;
        [SerializeField, Min(0)] int rebirthCount;
        // Multipliers advance in halves, so integer half-units retain every fractional reward exactly.
        [SerializeField, Range(0, 1)] int experienceHalf;
        [Header("Player progression persistence")]
        [SerializeField] bool persistenceEnabled;
        [SerializeField] string saveKey = DefaultSaveKey;
        CharacterStats stats;
        bool spendingPoint, rebirthing, saveBlocked;

        public int Level => level;
        public long Experience => experience;
        public long UnspentPoints => unspentPoints;
        public int RebirthCount => rebirthCount;
        public double ExperienceMultiplier => 1d + rebirthCount * .5d;
        public double ExperienceFraction => experienceHalf * .5d;
        public bool CanRebirth => level >= RebirthRequiredLevel && rebirthCount < int.MaxValue;
        public bool PersistenceEnabled => persistenceEnabled;
        public string SaveKey => saveKey;
        // This is only the integer representation limit, not a designed gameplay level cap.
        public bool IsMaxLevel => level == int.MaxValue;
        public long ExperienceToNextLevel => IsMaxLevel ? 0 : ExperienceForLevel(level);
        public event Action Changed;
        // A single notification carries the final level even when one reward crosses many levels.
        public event Action<int> LevelUp;

        CharacterStats Stats => stats ? stats : stats = GetComponent<CharacterStats>();
        CharacterProgressionData Config => Stats.Config;
        void Awake()
        {
            stats = GetComponent<CharacterStats>();
            // All Awakes finish before CharacterStats.Start initializes the resource maxima.
            if (Application.isPlaying) LoadProgress();
        }
        void OnApplicationPause(bool paused) { if (paused) SaveAutomatically(); }
        void OnApplicationQuit() => SaveAutomatically();
        void OnDisable() => SaveAutomatically();

        public void AddExperience(int amount)
        {
            if (amount <= 0 || IsMaxLevel || rebirthing) return;
            // int.MaxValue * (int.MaxValue + 2) still fits in long. Avoid floating-point rounding
            // and apply the permanent bonus once here for kills, base collection and future sources.
            long halfUnits = (long)amount * (rebirthCount + 2L) + experienceHalf;
            long reward = halfUnits / 2;
            experienceHalf = (int)(halfUnits % 2);
            long available = experience > long.MaxValue - reward ? long.MaxValue : experience + reward;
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
            if (IsMaxLevel) experienceHalf = 0;
            long pointsPerLevel = Config ? Mathf.Max(1, Config.pointsPerLevel)
                : CharacterProgressionData.DefaultPointsPerLevel;
            long points = gained * pointsPerLevel;
            unspentPoints = unspentPoints > long.MaxValue - points ? long.MaxValue : unspentPoints + points;
            int reachedLevel = level;
            SaveAutomatically();
            Changed?.Invoke();
            if (gained > 0) LevelUp?.Invoke(reachedLevel);
        }

        public bool TrySpendPoint(CharacterAttribute attribute)
        {
            if (spendingPoint || rebirthing || unspentPoints <= 0 || !Stats.CanIncrease(attribute)) return false;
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
            finally { spendingPoint = false; SaveAutomatically(); }
        }

        public bool TryRebirth()
        {
            if (!CanRebirth || spendingPoint || rebirthing) return false;
            rebirthing = true;
            try
            {
                level = 1;
                experience = 0;
                experienceHalf = 0;
                rebirthCount++;
            }
            finally
            {
                rebirthing = false;
                SaveAutomatically();
            }
            Changed?.Invoke();
            return true;
        }

        // Persistence is opt-in on authored players; transient actors and NPCs never share a save.
        public void ConfigurePersistence(bool enabled, string key = DefaultSaveKey)
        {
            if (enabled && string.IsNullOrWhiteSpace(key)) throw new ArgumentException("A save key is required.", nameof(key));
            if (saveKey != key) saveBlocked = false;
            persistenceEnabled = enabled;
            saveKey = key;
        }

        [Serializable]
        sealed class SaveData
        {
            public int version;
            public int level;
            public long experience;
            public int experienceHalf;
            public long unspentPoints;
            public int rebirthCount;
            public int strength, dexterity, posture, vitality;
        }

        public string ExportJson() => JsonUtility.ToJson(new SaveData
        {
            version = 1, level = level, experience = experience, experienceHalf = experienceHalf,
            unspentPoints = unspentPoints, rebirthCount = rebirthCount,
            strength = Stats.Strength, dexterity = Stats.Dexterity, posture = Stats.Posture, vitality = Stats.Vitality
        });

        public bool ImportJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json) || spendingPoint || rebirthing) return false;
            SaveData data;
            try { data = JsonUtility.FromJson<SaveData>(json); }
            catch (ArgumentException) { return false; }
            if (data == null || data.version != 1 || data.level < 1 || data.experience < 0
                || data.experienceHalf < 0 || data.experienceHalf > 1 || data.unspentPoints < 0 || data.rebirthCount < 0
                || data.strength < 0 || data.dexterity < 0 || data.posture < 0 || data.vitality < 0
                || (data.level == int.MaxValue ? data.experience != 0 || data.experienceHalf != 0
                    : data.experience >= ExperienceForLevel(data.level))) return false;
            level = data.level; experience = data.experience; experienceHalf = data.experienceHalf;
            unspentPoints = data.unspentPoints; rebirthCount = data.rebirthCount;
            saveBlocked = false;
            Stats.RestoreAttributes(data.strength, data.dexterity, data.posture, data.vitality);
            Changed?.Invoke();
            return true;
        }

        public bool SaveProgress()
        {
            if (!persistenceEnabled || saveBlocked || string.IsNullOrWhiteSpace(saveKey)) return false;
            try
            {
                PlayerPrefs.SetString(saveKey, ExportJson());
                PlayerPrefs.Save();
                return true;
            }
            catch (Exception error)
            {
                Debug.LogWarning("Character progression could not save: " + error.Message, this);
                return false;
            }
        }

        public bool LoadProgress()
        {
            if (!persistenceEnabled || string.IsNullOrWhiteSpace(saveKey) || !PlayerPrefs.HasKey(saveKey)) return false;
            if (ImportJson(PlayerPrefs.GetString(saveKey))) return true;
            // Match the economy's policy: never overwrite malformed or newer saves with defaults.
            saveBlocked = true;
            Debug.LogWarning("Character progression save was not loaded; its data is preserved under " + saveKey, this);
            return false;
        }

        void SaveAutomatically() { if (Application.isPlaying) SaveProgress(); }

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
