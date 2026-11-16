using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NewSoloLeveling.Tests.Editor
{
    // Reflection preserves the runtime's existing predefined assembly.
    public sealed class BrainrotEconomyTests
    {
        readonly List<Object> fixtures = new List<Object>();
        Component economy;
        ScriptableObject database, definition, mutation;
        string saveKey;
        Type instanceType, rarityType;

        [SetUp]
        public void SetUp()
        {
            saveKey = "NewSoloLeveling.Tests.Brainrots." + Guid.NewGuid().ToString("N");
            instanceType = RuntimeType("BrainrotInstance");
            rarityType = RuntimeType("BrainrotRarity");
            database = CreateData("BrainrotDatabase");
            definition = CreateData("BrainrotDefinition");
            Set(definition, "id", "test-a");
            Set(definition, "baseIncomePerSec", 3d);
            Set(definition, "incomeGrowth", 1.5d);
            Set(definition, "baseUpgradeCost", 4.2d);
            Set(definition, "upgradeCostGrowth", 1.25d);
            ((IList)GetField(database, "brainrots")).Add(definition);
            mutation = CreateData("BrainrotModDefinition");
            Set(mutation, "id", "gold");
            Set(mutation, "incomeMultiplier", 2f);
            ((IList)GetField(database, "mods")).Add(mutation);
            economy = CreateEconomy();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var fixture in fixtures) if (fixture) Object.DestroyImmediate(fixture);
            fixtures.Clear();
            PlayerPrefs.DeleteKey(saveKey);
            PlayerPrefs.DeleteKey(saveKey + ".LegacyV1");
        }

        [Test]
        public void FiveFixedSlotsKeepTheirPositionsWhenPlacingAndDropping()
        {
            Assert.That(Property<int>(economy, "Capacity"), Is.EqualTo(5));
            Assert.That(Inventory(economy).Count, Is.EqualTo(5));
            Assert.That(Property<int>(economy, "CarriedCount"), Is.Zero);
            var first = Instance(""); var fourth = Instance("gold");
            Assert.That(Call<bool>(economy, "TryAcquireAt", fourth, 3), Is.True);
            Assert.That(Call<bool>(economy, "TryAcquireAt", first, 0), Is.True);
            Assert.That(Call<bool>(economy, "TryPlace", "base-a", 0), Is.True);
            Assert.That(Inventory(economy)[0], Is.Null);
            Assert.That(Inventory(economy)[3], Is.SameAs(fourth));
            Assert.That(Call<bool>(economy, "TryTakeAt", "base-a", 2), Is.True);
            Assert.That(Inventory(economy)[2], Is.SameAs(first));
            Assert.That(Inventory(economy)[3], Is.SameAs(fourth));
            object[] args = { 2, null };
            Assert.That((bool)economy.GetType().GetMethod("TryRemoveInventory").Invoke(economy, args), Is.True);
            Assert.That(args[1], Is.SameAs(first));
            Assert.That(Inventory(economy)[2], Is.Null);
            Assert.That(Inventory(economy)[3], Is.SameAs(fourth));
            Assert.That(Property<int>(economy, "CarriedCount"), Is.EqualTo(1));
            Assert.That(Property<int>(economy, "FirstFreeInventorySlot"), Is.Zero);
        }

        [Test]
        public void FullCarrySwapIsAtomicAndPreservesEachInstance()
        {
            object placed = Instance("gold");
            Set(placed, "level", 7); Set(placed, "storedMoney", 8.75d);
            Call(economy, "TryAcquire", placed);
            Call(economy, "TryPlace", "base-a", 0);
            for (int i = 0; i < 5; i++) Assert.That(Call<bool>(economy, "TryAcquire", Instance("")), Is.True);
            object carried = Inventory(economy)[4];
            Assert.That(Call<bool>(economy, "TryTake", "base-a"), Is.False);
            Assert.That(Call<bool>(economy, "TryTakeAt", "base-a", 3), Is.False);
            Assert.That(Call<bool>(economy, "TryAcquire", Instance("")), Is.False);
            Assert.That(Call<bool>(economy, "TryPlace", "base-a", 4), Is.True);
            Assert.That(Current(economy, "base-a"), Is.SameAs(carried));
            Assert.That(Inventory(economy)[4], Is.SameAs(placed));
            Assert.That(GetField(placed, "level"), Is.EqualTo(7));
            Assert.That(GetField(placed, "modId"), Is.EqualTo("gold"));
            Assert.That(GetField(placed, "storedMoney"), Is.EqualTo(8.75d));
            Assert.That(Property<int>(economy, "CarriedCount"), Is.EqualTo(5));
            Assert.That(Property<int>(economy, "FirstFreeInventorySlot"), Is.EqualTo(-1));
        }

        [Test]
        public void ExperienceIsStronglyCompressedAndIgnoresOldLevelsAndModifiers()
        {
            Set(definition, "baseIncomePerSec", 2d);
            Assert.That(Call<double>(economy, "GetExperiencePerSecond", definition, null), Is.EqualTo(1.11));
            Set(definition, "baseIncomePerSec", 3d);
            double plain = Call<double>(economy, "GetExperiencePerSecond", definition, null);
            Assert.That(plain, Is.EqualTo(1.21).Within(1e-10));
            Assert.That(Call<double>(economy, "GetExperiencePerSecond", definition, "gold"), Is.EqualTo(plain).Within(1e-10));
            object item = Instance("gold");
            Set(item, "level", 1000000);
            Assert.That(Call<double>(economy, "GetIncomePerSecond", item), Is.EqualTo(plain).Within(1e-10));
            Set(definition, "baseIncomePerSec", 1e18);
            Set(mutation, "incomeMultiplier", 100f);
            Assert.That(Call<double>(economy, "GetExperiencePerSecond", definition, "gold"), Is.EqualTo(14.99).Within(1e-10));
            var balance = CreateData("BrainrotExperienceBalance");
            Set(economy, "experienceBalance", balance);
            Assert.That(Call<double>(balance, "GetRate", definition, mutation), Is.EqualTo(14.99).Within(1e-10));
            Assert.That(Call<double>(economy, "GetExperiencePerSecond", definition, "gold"), Is.EqualTo(14.99).Within(1e-10));
            Set(definition, "baseIncomePerSec", 0d);
            Assert.That(Call<double>(economy, "GetExperiencePerSecond", definition, "gold"), Is.Zero);
        }

        [Test]
        public void OnlyPlacedBrainrotsAccumulateInOneSharedFractionalBank()
        {
            object first = Instance("gold"), second = Instance("");
            Call(economy, "TryAcquireAt", first, 0);
            Call(economy, "TryAcquireAt", second, 4);
            Call(economy, "TickIncome", 60f);
            Assert.That(Property<double>(economy, "StoredExperience"), Is.Zero);
            Call(economy, "TryPlace", "base-a", 0);
            Call(economy, "TryPlace", "base-b", 4);
            double total = 1.21 + 1.21;
            Assert.That(Property<double>(economy, "ExperiencePerSecond"), Is.EqualTo(total).Within(1e-10));
            Call(economy, "TickIncome", .25f);
            Call(economy, "TickIncome", 59.75f);
            Assert.That(Property<double>(economy, "StoredExperience"), Is.EqualTo(total * 60).Within(1e-8));
            Assert.That(GetField(first, "storedMoney"), Is.EqualTo(0d));
            Assert.That(GetField(second, "storedMoney"), Is.EqualTo(0d));
            Call(economy, "TickIncome", float.NaN);
            Call(economy, "TickIncome", float.PositiveInfinity);
            Call(economy, "TickIncome", -10f);
            Assert.That(Property<double>(economy, "StoredExperience"), Is.EqualTo(total * 60).Within(1e-8));
        }

        [TestCase(1, 1.11)]
        [TestCase(1.02, 1.11)]
        [TestCase(1.34, 1.34)]
        [TestCase(4.02, 3.99)]
        [TestCase(4.06, 4.11)]
        [TestCase(6.2, 6.21)]
        [TestCase(6.23, 6.23)]
        [TestCase(7.1, 7.11)]
        [TestCase(30, 29.99)]
        public void ExperienceRatesHaveExactlyTwoNonZeroDecimalDigits(double raw, double expected)
        {
            var balance = CreateData("BrainrotExperienceBalance");
            Set(balance, "logarithmicScale", raw);
            Set(balance, "maximumBaseRate", 30d);
            Set(economy, "experienceBalance", balance);
            Set(definition, "baseIncomePerSec", 9d); // log10(1 + 9) = 1 isolates final rate rounding.
            double rate = Call<double>(economy, "GetExperiencePerSecond", definition, null);
            Assert.That(rate, Is.EqualTo(expected).Within(1e-10));
            Assert.That(rate.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                Does.Match(@"^[0-9]+\.[1-9]{2}$"));
        }

        [Test]
        public void OldModifiersLoadWithoutCatalogEntriesAndPreserveOwnedItemsAndBank()
        {
            object carried = Instance("gold"), placed = Instance("removed-diamond");
            Assert.That(Call<bool>(economy, "TryAcquireAt", carried, 3), Is.True);
            Assert.That(Call<bool>(economy, "TryAcquireAt", placed, 1), Is.True);
            Assert.That(Call<bool>(economy, "TryPlace", "base-a", 1), Is.True);
            Call(economy, "TickIncome", 10f);
            string saved = Call<string>(economy, "ExportJson");
            ((IList)GetField(database, "mods")).Clear();
            Call(database, "InvalidateCache");

            Assert.That(Call<bool>(economy, "ImportJson", saved), Is.True);
            Assert.That(GetField(Inventory(economy)[3], "instanceId"), Is.EqualTo(GetField(carried, "instanceId")));
            Assert.That(GetField(Current(economy, "base-a"), "instanceId"), Is.EqualTo(GetField(placed, "instanceId")));
            Assert.That(GetField(Inventory(economy)[3], "modId"), Is.EqualTo("gold"), "Legacy metadata is retained without applying it.");
            Assert.That(GetField(Current(economy, "base-a"), "modId"), Is.EqualTo("removed-diamond"));
            Assert.That(Inventory(economy)[1], Is.Null);
            Assert.That(Property<double>(economy, "StoredExperience"), Is.EqualTo(12.1).Within(1e-10));
            Assert.That(Property<double>(economy, "ExperiencePerSecond"), Is.EqualTo(1.21).Within(1e-10));
        }

        [Test]
        public void OldModifiersCannotTintVisualsSpawnEffectsOrChangeTitles()
        {
            Set(definition, "displayName", "Test Brainrot");
            Set(mutation, "displayName", "Diamond");
            Set(mutation, "tintVisuals", true);
            var source = GameObject.CreatePrimitive(PrimitiveType.Cube); fixtures.Add(source);
            var effect = new GameObject("Diamond effect"); fixtures.Add(effect);
            var anchor = new GameObject("Brainrot visual anchor"); fixtures.Add(anchor);
            Set(definition, "visualPrefab", source);
            Set(mutation, "vfxPrefab", effect);
            object item = Instance("gold");
            var visualType = RuntimeType("BrainrotVisual");
            var visual = (GameObject)visualType.GetMethod("Create").Invoke(null,
                new object[] { database, item, anchor.transform, 1f, 1f });
            Assert.That(visual.transform.childCount, Is.Zero);
            var block = new MaterialPropertyBlock();
            visual.GetComponent<Renderer>().GetPropertyBlock(block);
            Assert.That(block.isEmpty, Is.True);
            Assert.That((string)visualType.GetMethod("Title").Invoke(null, new object[] { database, item }),
                Does.StartWith("Test Brainrot").And.Not.Contain("Diamond"));
        }

        [Test]
        public void StandingAtCollectorAwardsWholeExperienceOnceAndRetainsFraction()
        {
            var progression = CreateProgression();
            Set(economy, "storedExperience", 7.75d);
            Assert.That(Call<long>(economy, "CollectExperience", progression), Is.EqualTo(7));
            Assert.That(Property<long>(progression, "Experience"), Is.EqualTo(7));
            Assert.That(Property<double>(economy, "StoredExperience"), Is.EqualTo(.75d));
            Assert.That(Call<long>(economy, "CollectExperience", progression), Is.Zero);
            Assert.That(Property<long>(progression, "Experience"), Is.EqualTo(7));
            Set(economy, "storedExperience", 50d);
            Set(progression, "level", int.MaxValue);
            Assert.That(Call<long>(economy, "CollectExperience", progression), Is.Zero);
            Assert.That(Property<double>(economy, "StoredExperience"), Is.EqualTo(50d));
        }

        [Test]
        public void ExperienceBankSaturatesToOneBoundedAward()
        {
            Call(economy, "TryAcquire", Instance(""));
            Call(economy, "TryPlace", "base-a", 0);
            Call(economy, "TickIncome", float.MaxValue);
            Assert.That(Property<double>(economy, "StoredExperience"), Is.EqualTo((double)int.MaxValue));
            var progression = CreateProgression();
            Assert.That(Call<long>(economy, "CollectExperience", progression), Is.EqualTo((long)int.MaxValue));
            Assert.That(Property<double>(economy, "StoredExperience"), Is.Zero);
            Assert.That(Property<int>(progression, "Level"), Is.GreaterThan(1));
        }

        [Test]
        public void ExperienceModeDisablesMoneySalesUpgradesAndCollectionRewards()
        {
            var item = Instance("");
            Call(economy, "TryAcquire", item); Call(economy, "TryPlace", "base-a", 0);
            Call(economy, "TickIncome", 100f);
            Assert.That(Call<long>(economy, "Collect", "base-a"), Is.Zero);
            Assert.That(Call<long>(economy, "CollectAll"), Is.Zero);
            Assert.That(Call<bool>(economy, "TryUpgrade", "base-a"), Is.False);
            Assert.That(Call<bool>(economy, "TryUpgradeCapacity"), Is.False);
            Assert.That(Call<bool>(economy, "TrySellSlot", "base-a"), Is.False);
            Assert.That(Call<bool>(economy, "TryClaimRarityReward", Enum.Parse(rarityType, "Common")), Is.False);
            Assert.That(Property<long>(economy, "Money"), Is.Zero);
            Assert.That(Property<long>(economy, "Gems"), Is.Zero);
            Assert.That(Property<int>(economy, "DiscoveredCount"), Is.Zero);
            Assert.That(Current(economy, "base-a"), Is.SameAs(item));
            Assert.That(GetField(item, "level"), Is.EqualTo(1));
        }

        [Test]
        public void ExportDoesNotMaterializeEmptyLiveSlotsOrModifyOwnedInstances()
        {
            object carried = Instance("gold"), placed = Instance("");
            Set(carried, "modId", null);
            Set(carried, "level", 4);
            Set(carried, "storedMoney", 8.75d);
            Call(economy, "TryAcquireAt", carried, 3);
            Call(economy, "TryAcquireAt", placed, 1);
            Call(economy, "TryPlace", "base-a", 1);

            for (int pass = 0; pass < 3; pass++)
            {
                Assert.That(Call<string>(economy, "ExportJson"), Is.Not.Empty);
                Assert.That(Property<int>(economy, "CarriedCount"), Is.EqualTo(1));
                Assert.That(Property<int>(economy, "FirstFreeInventorySlot"), Is.Zero);
                for (int i = 0; i < 5; i++)
                    if (i != 3) Assert.That(Inventory(economy)[i], Is.Null, "Export must preserve empty live positions.");
                Assert.That(Inventory(economy)[3], Is.SameAs(carried));
                Assert.That(GetField(carried, "modId"), Is.Null);
                Assert.That(GetField(carried, "level"), Is.EqualTo(4));
                Assert.That(GetField(carried, "storedMoney"), Is.EqualTo(8.75d));
                Assert.That(Current(economy, "base-a"), Is.SameAs(placed));
                Assert.That(Current(economy, "base-b"), Is.Null, "Empty pens must also remain genuinely empty.");
            }
        }

        [Test]
        public void RepeatedRealSavesKeepAllFivePickupSlotsAndReusedPositionsAvailable()
        {
            Set(economy, "persistenceEnabled", true);
            Assert.That(Call<bool>(economy, "Save"), Is.True);
            Assert.That(Property<int>(economy, "CarriedCount"), Is.Zero);
            for (int i = 0; i < 5; i++)
            {
                object item = Instance("");
                Assert.That(Call<bool>(economy, "TryAcquireAt", item, i), Is.True,
                    "A transaction saves automatically and must leave the other positions free.");
                Assert.That(Call<bool>(economy, "Save"), Is.True);
                Assert.That(Inventory(economy)[i], Is.SameAs(item));
                Assert.That(Property<int>(economy, "CarriedCount"), Is.EqualTo(i + 1));
                Assert.That(Property<int>(economy, "FirstFreeInventorySlot"), Is.EqualTo(i < 4 ? i + 1 : -1));
            }
            Assert.That(Call<bool>(economy, "TryPlace", "base-a", 2), Is.True);
            Assert.That(Call<bool>(economy, "Save"), Is.True);
            Assert.That(Inventory(economy)[2], Is.Null);
            Assert.That(Property<int>(economy, "FirstFreeInventorySlot"), Is.EqualTo(2));
            Assert.That(Call<bool>(economy, "TryTakeAt", "base-a", 2), Is.True);
            Assert.That(Property<int>(economy, "CarriedCount"), Is.EqualTo(5));
            Assert.That(Current(economy, "base-a"), Is.Null);
            Assert.That(Current(economy, "base-b"), Is.Null);
        }

        [Test]
        public void VersionTwoSaveRestoresFiveHolesPlacedItemsAndSharedExperience()
        {
            object carried = Instance("gold"), placed = Instance("");
            Set(carried, "level", 4);
            Call(economy, "TryAcquireAt", carried, 3);
            Call(economy, "TryAcquireAt", placed, 1);
            Call(economy, "TryPlace", "base-a", 1);
            Set(economy, "storedExperience", 3.14159d);
            Set(economy, "persistenceEnabled", true);
            Assert.That(Call<bool>(economy, "Save"), Is.True);
            var restored = CreateEconomy();
            Set(restored, "persistenceEnabled", true);
            Assert.That(Call<bool>(restored, "Load"), Is.True);
            Assert.That(Inventory(restored).Count, Is.EqualTo(5));
            Assert.That(Inventory(restored)[0], Is.Null);
            Assert.That(Inventory(restored)[1], Is.Null);
            Assert.That(Inventory(restored)[4], Is.Null);
            Assert.That(GetField(Inventory(restored)[3], "instanceId"), Is.EqualTo(GetField(carried, "instanceId")));
            Assert.That(GetField(Inventory(restored)[3], "level"), Is.EqualTo(4));
            Assert.That(GetField(Current(restored, "base-a"), "instanceId"), Is.EqualTo(GetField(placed, "instanceId")));
            Assert.That(Current(restored, "base-b"), Is.Null);
            Assert.That(Property<double>(restored, "StoredExperience"), Is.EqualTo(3.14159d).Within(1e-10));
        }

        [Test]
        public void VersionOneMigrationBacksUpMoneyWithoutTurningItIntoExperience()
        {
            string legacy = "{\"version\":1,\"money\":123,\"gems\":9,\"capacity\":1,"
                + "\"inventory\":[{\"instanceId\":\"carry\",\"definitionId\":\"test-a\",\"modId\":\"gold\",\"level\":4,\"storedMoney\":88.5}],"
                + "\"slots\":[{\"slotId\":\"base-a\",\"current\":{\"instanceId\":\"placed\",\"definitionId\":\"test-a\",\"modId\":\"\",\"level\":7,\"storedMoney\":900}}],"
                + "\"discovered\":[\"test-a\"],\"claimedRewards\":[0]}";
            PlayerPrefs.SetString(saveKey, legacy);
            Set(economy, "persistenceEnabled", true);
            Assert.That(Call<bool>(economy, "Load"), Is.True);
            Assert.That(PlayerPrefs.GetString(saveKey), Is.EqualTo(legacy), "Reading migration does not overwrite data.");
            Assert.That(Property<long>(economy, "Money"), Is.EqualTo(123));
            Assert.That(Property<long>(economy, "Gems"), Is.EqualTo(9));
            Assert.That(Property<double>(economy, "StoredExperience"), Is.Zero);
            Assert.That(GetField(Inventory(economy)[0], "instanceId"), Is.EqualTo("carry"));
            Assert.That(GetField(Inventory(economy)[0], "level"), Is.EqualTo(4));
            Assert.That(GetField(Inventory(economy)[0], "storedMoney"), Is.EqualTo(0d));
            Assert.That(GetField(Current(economy, "base-a"), "level"), Is.EqualTo(7));
            Assert.That(GetField(Current(economy, "base-a"), "storedMoney"), Is.EqualTo(0d));
            Assert.That(Inventory(economy).Count, Is.EqualTo(5));
            Assert.That(Call<bool>(economy, "Save"), Is.True);
            Assert.That(PlayerPrefs.GetString(Property<string>(economy, "LegacyBackupKey")), Is.EqualTo(legacy));
            Assert.That(PlayerPrefs.GetString(saveKey), Does.Contain("\"version\":2"));
        }

        [Test]
        public void EmptyInlineSlotsRoundTripButInvalidAndDuplicateOwnershipIsAtomic()
        {
            string empty = Call<string>(economy, "ExportJson");
            Assert.That(Call<bool>(economy, "ImportJson", empty), Is.True);
            Assert.That(Inventory(economy)[0], Is.Null);
            string partial = empty.Replace("\"definitionId\":\"\"", "\"definitionId\":\"test-a\"");
            Assert.That(partial, Is.Not.EqualTo(empty));
            Assert.That(Call<bool>(economy, "ImportJson", partial), Is.False);
            Assert.That(Call<bool>(economy, "ImportJson", "{}"), Is.False);
            object item = Instance("");
            Call(economy, "TryAcquireAt", item, 2);
            string before = Call<string>(economy, "ExportJson");
            Assert.That(Call<bool>(economy, "TryAcquire", item), Is.False);
            string duplicate = "{\"version\":2,\"storedExperience\":0,\"money\":0,\"gems\":0,\"capacity\":5,"
                + "\"inventory\":[{\"instanceId\":\"dup\",\"definitionId\":\"test-a\",\"modId\":\"\",\"level\":1,\"storedMoney\":0}],"
                + "\"slots\":[{\"slotId\":\"base-a\",\"current\":{\"instanceId\":\"dup\",\"definitionId\":\"test-a\",\"modId\":\"\",\"level\":1,\"storedMoney\":0}}],"
                + "\"discovered\":[],\"claimedRewards\":[]}";
            Assert.That(Call<bool>(economy, "ImportJson", duplicate), Is.False);
            Assert.That(Call<string>(economy, "ExportJson"), Is.EqualTo(before));
        }

        Component CreateEconomy()
        {
            var gameObject = new GameObject("Brainrot economy test fixture");
            gameObject.SetActive(false); fixtures.Add(gameObject);
            var value = gameObject.AddComponent(RuntimeType("BrainrotEconomy"));
            Set(value, "persistenceEnabled", false); Set(value, "SaveKey", saveKey);
            Set(value, "database", database); Set(value, "slotIds", new[] { "base-a", "base-b" });
            return value;
        }
        Component CreateProgression()
        {
            var gameObject = new GameObject("Brainrot experience recipient");
            gameObject.SetActive(false); fixtures.Add(gameObject);
            return gameObject.AddComponent(Type.GetType("SoloLeveling.Combat.CharacterProgression, Assembly-CSharp", true));
        }
        ScriptableObject CreateData(string name)
        {
            var value = ScriptableObject.CreateInstance(RuntimeType(name)); fixtures.Add(value); return value;
        }
        object Instance(string mod) => Activator.CreateInstance(instanceType, new object[] { "test-a", mod });
        static IList Inventory(Component owner) => (IList)owner.GetType().GetProperty("Inventory").GetValue(owner);
        static object Current(Component owner, string slotId) => GetField(Call<object>(owner, "GetSlot", slotId), "current");
        static Type RuntimeType(string name) => Type.GetType("SoloLeveling.Brainrots." + name + ", Assembly-CSharp", true);
        static object GetField(object owner, string field) => owner.GetType().GetField(field,
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).GetValue(owner);
        static void Set(object owner, string field, object value) => owner.GetType().GetField(field,
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SetValue(owner, value);
        static T Property<T>(object owner, string property) => (T)owner.GetType().GetProperty(property).GetValue(owner);
        static object Call(object owner, string method, params object[] args) => owner.GetType().GetMethod(method).Invoke(owner, args);
        static T Call<T>(object owner, string method, params object[] args) => (T)Call(owner, method, args);
    }
}
