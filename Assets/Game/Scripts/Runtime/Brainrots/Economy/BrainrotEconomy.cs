using System;
using System.Collections.Generic;
using SoloLeveling.Combat;
using UnityEngine;

namespace SoloLeveling.Brainrots
{
    [Serializable]
    public sealed class BrainrotSlotState
    {
        public string slotId;
        public BrainrotInstance current;
    }

    // Owns only collected brainrots and their economy. Enemy levels, spawning and combat are separate.
    [DisallowMultipleComponent]
    public sealed class BrainrotEconomy : MonoBehaviour
    {
        public BrainrotDatabase database;
        public string[] slotIds = Array.Empty<string>();
        public bool persistenceEnabled = true;
        public string SaveKey = "NewSoloLeveling.Brainrots.v1";
        [Header("Passive experience")]
        public bool experienceMode = true;
        public BrainrotExperienceBalance experienceBalance;
        [SerializeField, Range(1, 5)] int capacity = 1;
        [Header("EscapeWave carry upgrade balance")]
        [Min(0)] public double capacityBaseCost = 250000;
        [Min(1)] public double capacityCostGrowth = 5;
        [Range(1, 5)] public int maximumCapacity = 5;

        readonly List<BrainrotInstance> inventory = new List<BrainrotInstance>();
        readonly List<BrainrotSlotState> slots = new List<BrainrotSlotState>();
        readonly HashSet<string> discovered = new HashSet<string>(StringComparer.Ordinal);
        readonly HashSet<BrainrotRarity> claimedRewards = new HashSet<BrainrotRarity>();
        long money, gems;
        double storedExperience;
        string pendingLegacyJson;
        bool collectingExperience;
        bool initialized, saveBlocked;
        float tickTimer, saveTimer;

        public int Capacity => experienceMode ? 5 : Mathf.Clamp(capacity, 1, Mathf.Clamp(maximumCapacity, 1, 5));
        public long Money => money;
        public long Gems => gems;
        public IReadOnlyList<BrainrotInstance> Inventory { get { EnsureInitialized(); return inventory; } }
        public int CarriedCount
        {
            get
            {
                EnsureInitialized();
                int count = 0;
                for (int i = 0; i < inventory.Count; i++) if (inventory[i] != null) count++;
                return count;
            }
        }
        public int FirstFreeInventorySlot
        {
            get
            {
                EnsureInitialized();
                for (int i = 0; i < inventory.Count; i++) if (inventory[i] == null) return i;
                return inventory.Count < Capacity ? inventory.Count : -1;
            }
        }
        public double StoredExperience => storedExperience;
        public double ExperiencePerSecond
        {
            get
            {
                EnsureInitialized();
                double total = 0;
                for (int i = 0; i < slots.Count; i++)
                    if (slots[i].current != null) total += ExperienceRate(slots[i].current);
                return Math.Min(int.MaxValue, total);
            }
        }
        public string LegacyBackupKey => SaveKey + ".LegacyV1";
        public IReadOnlyList<BrainrotSlotState> Slots { get { EnsureInitialized(); return slots; } }
        public int DiscoveredCount => discovered.Count;
        public long CapacityUpgradeCost => experienceMode || Capacity >= Mathf.Clamp(maximumCapacity, 1, 5)
            ? 0 : Ceiling(capacityBaseCost * Math.Pow(capacityCostGrowth, Capacity - 1));
        public event Action Changed;

        void Awake() { EnsureInitialized(); if (persistenceEnabled) Load(); }
        void Update()
        {
            tickTimer += Time.deltaTime;
            saveTimer += Time.unscaledDeltaTime;
            if (tickTimer >= .25f) { float elapsed = tickTimer; tickTimer = 0; TickIncome(elapsed); }
            if (saveTimer >= 10) { saveTimer = 0; Save(); }
        }
        void OnApplicationPause(bool paused) { if (paused && initialized) Save(); }
        void OnApplicationQuit() { if (initialized) Save(); }
        void OnDisable() { if (Application.isPlaying && initialized) Save(); }

        void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;
            if (database) database.Warmup();
            if (experienceMode) while (inventory.Count < 5) inventory.Add(null);
            if (slotIds == null) return;
            foreach (string raw in slotIds)
            {
                string id = Key(raw);
                if (id.Length > 0 && FindSlot(id) == null) slots.Add(new BrainrotSlotState { slotId = id });
            }
        }

        BrainrotSlotState FindSlot(string id)
        {
            for (int i = 0; i < slots.Count; i++) if (slots[i].slotId == id) return slots[i];
            return null;
        }
        public BrainrotSlotState GetSlot(string id) { EnsureInitialized(); return FindSlot(Key(id)); }

        public bool TryAcquire(BrainrotInstance instance)
            => TryAcquireAt(instance, -1);

        public bool TryAcquireAt(BrainrotInstance instance, int preferredIndex)
        {
            EnsureInitialized();
            if (!Valid(instance) || Owns(instance.instanceId)) return false;
            int index = preferredIndex >= 0 && preferredIndex < inventory.Count && inventory[preferredIndex] == null
                ? preferredIndex : FirstFreeInventorySlot;
            if (index < 0) return false;
            if (index < inventory.Count) inventory[index] = instance;
            else inventory.Add(instance);
            Commit();
            return true;
        }

        public bool TryPlace(string slotId, int inventoryIndex)
        {
            var slot = GetSlot(slotId);
            if (slot == null || inventoryIndex < 0 || inventoryIndex >= inventory.Count) return false;
            var incoming = inventory[inventoryIndex];
            if (!Valid(incoming)) return false;
            var outgoing = slot.current;
            slot.current = incoming;
            if (outgoing == null && !experienceMode) inventory.RemoveAt(inventoryIndex);
            else inventory[inventoryIndex] = outgoing;
            if (!experienceMode)
            {
                discovered.Add(Key(incoming.definitionId));
                for (int i = 0; i <= (int)BrainrotRarity.Cosmic; i++) TryClaimRewardInternal((BrainrotRarity)i);
            }
            Commit();
            return true;
        }

        public bool TryTake(string slotId)
            => TryTakeAt(slotId, FirstFreeInventorySlot);

        public bool TryTakeAt(string slotId, int inventoryIndex)
        {
            var slot = GetSlot(slotId);
            if (slot == null || slot.current == null || inventoryIndex < 0 || inventoryIndex >= Capacity) return false;
            if (inventoryIndex < inventory.Count && inventory[inventoryIndex] != null) return false;
            if (inventoryIndex < inventory.Count) inventory[inventoryIndex] = slot.current;
            else if (inventoryIndex == inventory.Count) inventory.Add(slot.current);
            else return false;
            slot.current = null;
            Commit();
            return true;
        }

        public bool TryRemoveInventory(int index, out BrainrotInstance instance)
        {
            EnsureInitialized();
            instance = null;
            if (index < 0 || index >= inventory.Count || inventory[index] == null) return false;
            instance = inventory[index];
            if (experienceMode) inventory[index] = null;
            else inventory.RemoveAt(index);
            Commit();
            return true;
        }

        public double GetIncomePerSecond(BrainrotInstance instance)
        {
            if (instance == null || !database) return 0;
            if (experienceMode) return ExperienceRate(instance);
            var definition = database.GetBrainrot(instance.definitionId);
            if (!definition) return 0;
            double value = BrainrotModRuntime.ApplyIncomeMultiplier(definition.GetIncomePerSec(instance.level),
                database.GetMod(instance.modId));
            return Positive(value);
        }

        double ExperienceRate(BrainrotInstance instance)
            => instance == null || !database ? 0 : GetExperiencePerSecond(database.GetBrainrot(instance.definitionId), instance.modId);

        public double GetExperiencePerSecond(BrainrotDefinition definition, string modId = null)
        {
            var mod = database ? database.GetMod(modId) : null;
            return experienceBalance ? experienceBalance.GetRate(definition, mod)
                : BrainrotExperienceBalance.DefaultRate(definition, mod);
        }

        public long CollectExperience(CharacterProgression progression)
        {
            if (!experienceMode || !progression || progression.IsMaxLevel || collectingExperience) return 0;
            int amount = (int)Math.Floor(Math.Min(int.MaxValue, storedExperience));
            if (amount <= 0) return 0;
            collectingExperience = true;
            storedExperience -= amount;
            try { progression.AddExperience(amount); }
            finally
            {
                try { Commit(); }
                finally { collectingExperience = false; }
            }
            return amount;
        }

        public void TickIncome(float seconds)
        {
            EnsureInitialized();
            if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds <= 0) return;
            if (experienceMode)
            {
                double before = storedExperience;
                storedExperience = Math.Min(int.MaxValue, storedExperience + ExperiencePerSecond * seconds);
                if (storedExperience != before) Changed?.Invoke();
                return;
            }
            bool changed = false;
            for (int i = 0; i < slots.Count; i++)
            {
                var instance = slots[i].current;
                if (instance == null) continue;
                double income = GetIncomePerSecond(instance) * seconds;
                if (income <= 0 || double.IsNaN(income)) continue;
                double before = instance.storedMoney;
                instance.storedMoney = Math.Min(long.MaxValue, Positive(before) + income);
                changed |= instance.storedMoney != before;
            }
            if (changed) Changed?.Invoke();
        }

        public long Collect(string slotId)
        {
            if (experienceMode) return 0;
            var slot = GetSlot(slotId);
            long amount = CollectInternal(slot);
            if (amount > 0) Commit();
            return amount;
        }
        long CollectInternal(BrainrotSlotState slot)
        {
            if (slot == null || slot.current == null) return 0;
            long amount = Math.Min(Floor(slot.current.storedMoney), long.MaxValue - money);
            if (amount <= 0) return 0;
            slot.current.storedMoney = Math.Max(0, slot.current.storedMoney - amount);
            money += amount;
            return amount;
        }
        public long CollectAll()
        {
            if (experienceMode) return 0;
            EnsureInitialized();
            long amount = 0;
            for (int i = 0; i < slots.Count; i++) amount += CollectInternal(slots[i]);
            if (amount > 0) Commit();
            return amount;
        }

        public long GetUpgradeCost(string slotId)
        {
            if (experienceMode) return 0;
            var current = GetSlot(slotId)?.current;
            var definition = current != null && database ? database.GetBrainrot(current.definitionId) : null;
            return definition ? Ceiling(definition.GetUpgradeCostForNextLevel(current.level)) : 0;
        }
        public bool TryUpgrade(string slotId)
        {
            if (experienceMode) return false;
            var current = GetSlot(slotId)?.current;
            if (!Valid(current) || current.level == int.MaxValue) return false;
            long cost = GetUpgradeCost(slotId);
            if (money < cost) return false;
            money -= cost;
            current.level++;
            Commit();
            return true;
        }

        public bool TryUpgradeCapacity()
        {
            if (experienceMode) return false;
            EnsureInitialized();
            if (Capacity >= Mathf.Clamp(maximumCapacity, 1, 5)) return false;
            long cost = CapacityUpgradeCost;
            if (money < cost) return false;
            money -= cost;
            capacity = Capacity + 1;
            Commit();
            return true;
        }

        public bool TrySellSlot(string slotId)
        {
            if (experienceMode) return false;
            var slot = GetSlot(slotId);
            if (slot == null || !Valid(slot.current)) return false;
            long price = BrainrotSellPricing.GetSellPrice(database, slot.current);
            if (price < 0 || price > long.MaxValue - money) return false;
            money += price;
            slot.current = null;
            Commit();
            return true;
        }
        public bool TrySellInventory(int index)
        {
            if (experienceMode) return false;
            EnsureInitialized();
            if (index < 0 || index >= inventory.Count || !Valid(inventory[index])) return false;
            long price = BrainrotSellPricing.GetSellPrice(database, inventory[index]);
            if (price < 0 || price > long.MaxValue - money) return false;
            money += price;
            inventory.RemoveAt(index);
            Commit();
            return true;
        }

        public bool IsDiscovered(string definitionId) => discovered.Contains(Key(definitionId));
        public bool HasClaimedRarityReward(BrainrotRarity rarity) => claimedRewards.Contains(rarity);
        public int GetTotalCount(BrainrotRarity rarity) => CountRarity(rarity, false);
        public int GetDiscoveredCount(BrainrotRarity rarity) => CountRarity(rarity, true);
        int CountRarity(BrainrotRarity rarity, bool onlyDiscovered)
        {
            if (!database) return 0;
            int count = 0;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var definition in database.brainrots)
                if (definition && definition.rarity == rarity && seen.Add(Key(definition.id))
                    && (!onlyDiscovered || IsDiscovered(definition.id))) count++;
            return count;
        }
        public bool TryClaimRarityReward(BrainrotRarity rarity)
        {
            if (experienceMode) return false;
            EnsureInitialized();
            if (!TryClaimRewardInternal(rarity)) return false;
            Commit();
            return true;
        }
        bool TryClaimRewardInternal(BrainrotRarity rarity)
        {
            int total = GetTotalCount(rarity);
            if (claimedRewards.Contains(rarity) || total == 0 || GetDiscoveredCount(rarity) != total) return false;
            int reward = GetRarityReward(rarity);
            if (reward <= 0 || gems > long.MaxValue - reward) return false;
            claimedRewards.Add(rarity);
            gems += reward;
            return true;
        }
        public static int GetRarityReward(BrainrotRarity rarity)
        {
            switch (rarity)
            {
                case BrainrotRarity.Common: return 1;
                case BrainrotRarity.Uncommon: return 3;
                case BrainrotRarity.Rare: return 5;
                case BrainrotRarity.Epic: return 7;
                case BrainrotRarity.Legendary: return 10;
                case BrainrotRarity.Mythical: return 15;
                case BrainrotRarity.Cosmic: return 30;
                default: return 0;
            }
        }

        bool Valid(BrainrotInstance instance)
        {
            return instance != null && !string.IsNullOrWhiteSpace(instance.instanceId)
                && database && database.GetBrainrot(instance.definitionId)
                && (string.IsNullOrWhiteSpace(instance.modId) || database.GetMod(instance.modId))
                && instance.level > 0 && Finite(instance.storedMoney) && instance.storedMoney >= 0;
        }
        bool Owns(string id)
        {
            for (int i = 0; i < inventory.Count; i++)
                if (string.Equals(inventory[i]?.instanceId, id, StringComparison.OrdinalIgnoreCase)) return true;
            for (int i = 0; i < slots.Count; i++)
                if (string.Equals(slots[i].current?.instanceId, id, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
        void Commit() { Save(); Changed?.Invoke(); }

        [Serializable]
        sealed class SaveData
        {
            public int version;
            public double storedExperience;
            public long money, gems;
            public int capacity;
            public List<BrainrotInstance> inventory;
            public List<BrainrotSlotState> slots;
            public List<string> discovered;
            public List<BrainrotRarity> claimedRewards;
        }
        public string ExportJson()
        {
            EnsureInitialized();
            // JsonUtility materializes null inline classes inside the lists it serializes.
            // Serialize a detached copy so empty live slots cannot become occupied placeholders.
            var savedInventory = new List<BrainrotInstance>(inventory.Count);
            foreach (var instance in inventory) savedInventory.Add(CopyForSave(instance));
            var savedSlots = new List<BrainrotSlotState>(slots.Count);
            foreach (var slot in slots)
                savedSlots.Add(new BrainrotSlotState { slotId = slot.slotId, current = CopyForSave(slot.current) });
            return JsonUtility.ToJson(new SaveData
            {
                version = 2, storedExperience = storedExperience, money = money, gems = gems, capacity = Capacity,
                inventory = savedInventory, slots = savedSlots, discovered = new List<string>(discovered),
                claimedRewards = new List<BrainrotRarity>(claimedRewards)
            });
        }
        static BrainrotInstance CopyForSave(BrainrotInstance instance) => instance == null ? null : new BrainrotInstance
        {
            instanceId = instance.instanceId, definitionId = instance.definitionId, modId = instance.modId,
            level = instance.level, storedMoney = instance.storedMoney
        };
        public bool ImportJson(string json)
        {
            EnsureInitialized();
            SaveData data;
            try { data = JsonUtility.FromJson<SaveData>(json); }
            catch (ArgumentException) { return false; }
            if (data == null || (data.version != 1 && data.version != 2) || data.inventory == null || data.slots == null
                || data.discovered == null || data.claimedRewards == null || data.money < 0 || data.gems < 0
                || data.capacity < 1 || data.capacity > 5 || data.inventory.Count > data.capacity
                || !Finite(data.storedExperience) || data.storedExperience < 0) return false;
            var identities = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < data.inventory.Count; i++)
            {
                var instance = data.inventory[i];
                if (data.version == 2 && IsEmptySlotPayload(instance)) { data.inventory[i] = null; continue; }
                if (!Valid(instance) || !identities.Add(instance.instanceId)) return false;
            }
            var slotKeys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var slot in data.slots)
            {
                if (slot == null || Key(slot.slotId).Length == 0 || !slotKeys.Add(Key(slot.slotId))) return false;
                // JsonUtility writes null inline classes as an empty object with their default fields.
                // Only that exact empty-slot representation is null; partial/invalid owned data still fails.
                if (IsEmptySlotPayload(slot.current)) slot.current = null;
                else if (!Valid(slot.current) || !identities.Add(slot.current.instanceId)) return false;
            }
            foreach (string id in data.discovered)
                if (!database || !database.GetBrainrot(id)) return false;
            foreach (var rarity in data.claimedRewards)
                if (!Enum.IsDefined(typeof(BrainrotRarity), rarity)) return false;

            money = data.money; gems = data.gems;
            capacity = Math.Max(data.capacity, data.inventory.Count);
            inventory.Clear(); inventory.AddRange(data.inventory);
            if (experienceMode) while (inventory.Count < 5) inventory.Add(null);
            storedExperience = experienceMode && data.version == 2 ? Math.Min(int.MaxValue, data.storedExperience) : 0;
            foreach (var slot in slots) slot.current = null;
            foreach (var saved in data.slots)
            {
                string id = Key(saved.slotId);
                var slot = FindSlot(id);
                if (slot == null) { slot = new BrainrotSlotState { slotId = id }; slots.Add(slot); }
                slot.current = saved.current;
            }
            if (experienceMode && data.version == 1)
            {
                // Old money never becomes experience. Preserve the full original JSON before the next write.
                foreach (var instance in inventory) if (instance != null) instance.storedMoney = 0;
                foreach (var slot in slots) if (slot.current != null) slot.current.storedMoney = 0;
                pendingLegacyJson = json;
            }
            discovered.Clear();
            foreach (string id in data.discovered) discovered.Add(Key(id));
            claimedRewards.Clear();
            foreach (var rarity in data.claimedRewards) claimedRewards.Add(rarity);
            saveBlocked = false;
            Changed?.Invoke();
            return true;
        }
        public bool Save()
        {
            if (!persistenceEnabled || saveBlocked || string.IsNullOrWhiteSpace(SaveKey)) return false;
            try
            {
                string json = ExportJson();
                if (pendingLegacyJson != null)
                {
                    string backup = LegacyBackupKey;
                    if (PlayerPrefs.HasKey(backup) && PlayerPrefs.GetString(backup) != pendingLegacyJson)
                        backup += "." + Guid.NewGuid().ToString("N");
                    PlayerPrefs.SetString(backup, pendingLegacyJson);
                    PlayerPrefs.Save();
                }
                PlayerPrefs.SetString(SaveKey, json);
                PlayerPrefs.Save();
                pendingLegacyJson = null;
                return true;
            }
            catch (Exception error)
            {
                Debug.LogWarning("Brainrot economy could not save: " + error.Message, this);
                return false;
            }
        }
        public bool Load()
        {
            EnsureInitialized();
            if (!persistenceEnabled || string.IsNullOrWhiteSpace(SaveKey) || !PlayerPrefs.HasKey(SaveKey)) return false;
            if (ImportJson(PlayerPrefs.GetString(SaveKey))) return true;
            // Keep an invalid or newer save intact until a valid save is explicitly imported.
            saveBlocked = true;
            Debug.LogWarning("Brainrot save was not loaded; its data is preserved under " + SaveKey, this);
            return false;
        }

        static string Key(string value) => string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim().ToLowerInvariant();
        static bool IsEmptySlotPayload(BrainrotInstance instance) => instance == null
            || string.IsNullOrEmpty(instance.instanceId) && string.IsNullOrEmpty(instance.definitionId)
                && string.IsNullOrEmpty(instance.modId) && instance.level >= 0 && instance.level <= 1
                && instance.storedMoney == 0;
        static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
        static double Positive(double value) => double.IsNaN(value) || value <= 0 ? 0 : Math.Min(long.MaxValue, value);
        static long Floor(double value) => value <= 0 || double.IsNaN(value) ? 0
            : value >= long.MaxValue ? long.MaxValue : (long)Math.Floor(value);
        static long Ceiling(double value) => value <= 0 || double.IsNaN(value) ? 0
            : value >= long.MaxValue ? long.MaxValue : (long)Math.Ceiling(value);
    }
}
