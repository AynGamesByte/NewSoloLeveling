using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace NewSoloLeveling.Tests.Editor
{
    // Keep the runtime in its existing predefined assembly.
    public sealed class CharacterRebirthTests
    {
        readonly List<Object> fixtures = new List<Object>();
        Component progression, stats;
        ScriptableObject config;
        string saveKey;
        const BindingFlags Fields = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        [SetUp]
        public void SetUp()
        {
            saveKey = "NewSoloLeveling.Tests.Rebirth." + Guid.NewGuid().ToString("N");
            config = ScriptableObject.CreateInstance(RuntimeType("CharacterProgressionData"));
            fixtures.Add(config);
            progression = CreateProgression();
            stats = progression.GetComponent(RuntimeType("CharacterStats"));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var fixture in fixtures) if (fixture) Object.DestroyImmediate(fixture);
            fixtures.Clear();
            PlayerPrefs.DeleteKey(saveKey);
        }

        [Test]
        public void RebirthRequiresLevelTwentyForEveryCycleAndPreservesCharacterGrowth()
        {
            Call(progression, "AddExperience", 9450); // Exact level 19.
            Assert.That(Property<int>(progression, "Level"), Is.EqualTo(19));
            string before = Call<string>(progression, "ExportJson");
            Assert.That(Property<bool>(progression, "CanRebirth"), Is.False);
            Assert.That(Call<bool>(progression, "TryRebirth"), Is.False);
            Assert.That(Call<string>(progression, "ExportJson"), Is.EqualTo(before));

            Call(progression, "AddExperience", 1031); // Level 20 with an XP remainder.
            for (int i = 0; i < 4; i++) Assert.That(Spend(i), Is.True);
            Assert.That(Property<float>(stats, "MaximumHealth"), Is.EqualTo(130));
            Assert.That(Property<float>(stats, "MaximumPosture"), Is.EqualTo(105));
            Assert.That(Property<bool>(progression, "CanRebirth"), Is.True);
            float attackSpeed = Property<float>(stats, "AttackSpeedMultiplier");
            Assert.That(Call<bool>(progression, "TryRebirth"), Is.True);
            AssertReset(1, 15);
            Assert.That(Field<float>(stats.GetComponent(RuntimeType("Health")), "maximum"), Is.EqualTo(130));
            Assert.That(Field<float>(stats.GetComponent(RuntimeType("Posture")), "maximum"), Is.EqualTo(105));
            Assert.That(Property<float>(stats, "AttackSpeedMultiplier"), Is.EqualTo(attackSpeed));

            Assert.That(Call<bool>(progression, "TryRebirth"), Is.False);
            Call(progression, "AddExperience", 6300); // 9450 after the x1.5 bonus: level 19 again.
            Assert.That(Property<int>(progression, "Level"), Is.EqualTo(19));
            Assert.That(Call<bool>(progression, "TryRebirth"), Is.False);
            Call(progression, "AddExperience", 667);
            Assert.That(Property<int>(progression, "Level"), Is.EqualTo(20));
            Assert.That(Call<bool>(progression, "TryRebirth"), Is.True);
            AssertReset(2, 34);
        }

        [TestCase(0, 1d)]
        [TestCase(1, 1.5d)]
        [TestCase(2, 2d)]
        [TestCase(5, 3.5d)]
        [TestCase(10, 6d)]
        public void PermanentMultiplierMatchesSpecificationAndAppliesOnce(int count, double multiplier)
        {
            Set(progression, "rebirthCount", count);
            Assert.That(Property<double>(progression, "ExperienceMultiplier"), Is.EqualTo(multiplier));
            Call(progression, "AddExperience", 10);
            Assert.That(Property<long>(progression, "Experience"), Is.EqualTo((long)(10 * multiplier)));
        }

        [Test]
        public void HalfExperienceIsRetainedAcrossSmallRewardsLevelsAndSaveRoundTrip()
        {
            Set(progression, "rebirthCount", 1);
            Call(progression, "AddExperience", 1);
            Assert.That(Property<long>(progression, "Experience"), Is.EqualTo(1));
            Assert.That(Property<double>(progression, "ExperienceFraction"), Is.EqualTo(.5));
            Call(progression, "ConfigurePersistence", true, saveKey);
            Assert.That(Call<bool>(progression, "SaveProgress"), Is.True);
            Component restored = CreateProgression();
            Call(restored, "ConfigurePersistence", true, saveKey);
            Assert.That(Call<bool>(restored, "LoadProgress"), Is.True);
            Call(restored, "AddExperience", 1);
            Assert.That(Property<long>(restored, "Experience"), Is.EqualTo(3));
            Assert.That(Property<double>(restored, "ExperienceFraction"), Is.Zero);
            Call(restored, "AddExperience", 65); // 100.5 total: one level with half an XP left.
            Assert.That(Property<int>(restored, "Level"), Is.EqualTo(2));
            Assert.That(Property<long>(restored, "Experience"), Is.Zero);
            Assert.That(Property<double>(restored, "ExperienceFraction"), Is.EqualTo(.5));
        }

        [Test]
        public void PlayerPrefsRoundTripPreservesRebirthAndSubsequentAllocatedProgress()
        {
            Call(progression, "AddExperience", 10450);
            Assert.That(Call<bool>(progression, "TryRebirth"), Is.True);
            Call(progression, "AddExperience", 201);
            Assert.That(Spend(0), Is.True);
            Call(progression, "ConfigurePersistence", true, saveKey);
            Assert.That(Call<bool>(progression, "SaveProgress"), Is.True);
            string expected = Call<string>(progression, "ExportJson");

            Component restored = CreateProgression();
            Call(restored, "ConfigurePersistence", true, saveKey);
            Assert.That(Call<bool>(restored, "LoadProgress"), Is.True);
            Assert.That(Call<string>(restored, "ExportJson"), Is.EqualTo(expected));
            Assert.That(Property<int>(restored, "RebirthCount"), Is.EqualTo(1));
            Assert.That(Property<int>(restored.GetComponent(RuntimeType("CharacterStats")), "Strength"), Is.EqualTo(11));
            Assert.That(Property<double>(restored, "ExperienceMultiplier"), Is.EqualTo(1.5));
        }

        [Test]
        public void InvalidOrNewerSaveIsRejectedAtomicallyAndPreservedOnDisk()
        {
            Call(progression, "AddExperience", 251);
            string expected = Call<string>(progression, "ExportJson");
            foreach (string invalid in new[] { "{}", "{", expected.Replace("\"version\":1", "\"version\":2"),
                expected.Replace("\"rebirthCount\":0", "\"rebirthCount\":-1"),
                expected.Replace("\"experienceHalf\":0", "\"experienceHalf\":2"),
                expected.Replace("\"experience\":1", "\"experience\":9999999999") })
            {
                Assert.That(Call<bool>(progression, "ImportJson", invalid), Is.False, invalid);
                Assert.That(Call<string>(progression, "ExportJson"), Is.EqualTo(expected));
            }
            const string newer = "{\"version\":2,\"level\":20,\"rebirthCount\":5}";
            PlayerPrefs.SetString(saveKey, newer);
            Call(progression, "ConfigurePersistence", true, saveKey);
            LogAssert.Expect(LogType.Warning, "Character progression save was not loaded; its data is preserved under " + saveKey);
            Assert.That(Call<bool>(progression, "LoadProgress"), Is.False);
            Assert.That(Call<bool>(progression, "SaveProgress"), Is.False);
            Assert.That(PlayerPrefs.GetString(saveKey), Is.EqualTo(newer));
        }

        [Test]
        public void RebirthDoesNotChangeEconomyInventoryBankOrOtherSaveKeys()
        {
            var economy = progression.gameObject.AddComponent(Type.GetType("SoloLeveling.Brainrots.BrainrotEconomy, Assembly-CSharp", true));
            Set(economy, "persistenceEnabled", false);
            Set(economy, "SaveKey", saveKey);
            Set(economy, "money", 87654321L);
            Set(economy, "storedExperience", 12.75d);
            string before = Call<string>(economy, "ExportJson");
            PlayerPrefs.SetString(saveKey, before);
            Call(progression, "AddExperience", 10450);
            Assert.That(Call<bool>(progression, "TryRebirth"), Is.True);
            Assert.That(Call<string>(economy, "ExportJson"), Is.EqualTo(before));
            Assert.That(PlayerPrefs.GetString(saveKey), Is.EqualTo(before));
        }

        [Test]
        public void RebirthPreservesAllocatedAndUnspentPointsAndObserversSeeCommittedState()
        {
            Set(config, "startingAttribute", 7);
            Call(progression, "AddExperience", 10450);
            Assert.That(Spend(0), Is.True);
            bool observed = false;
            Action observer = () =>
            {
                observed = true;
                Assert.That(Property<int>(progression, "Level"), Is.EqualTo(1));
                Assert.That(Property<int>(progression, "RebirthCount"), Is.EqualTo(1));
                Assert.That(Call<bool>(progression, "TryRebirth"), Is.False);
            };
            progression.GetType().GetEvent("Changed").AddEventHandler(progression, observer);
            Assert.That(Call<bool>(progression, "TryRebirth"), Is.True);
            Assert.That(observed, Is.True);
            foreach (string attribute in new[] { "Strength", "Dexterity", "Posture", "Vitality" })
                Assert.That(Property<int>(stats, attribute), Is.EqualTo(attribute == "Strength" ? 11 : 10));
            Assert.That(Property<long>(progression, "UnspentPoints"), Is.EqualTo(18));
        }

        [Test]
        public void SpendingPointsKeepsEligibilityVisibleButRejectsReentrantRebirth()
        {
            Call(progression, "AddExperience", 10450);
            bool observed = false;
            Action observer = () =>
            {
                observed = true;
                Assert.That(Property<bool>(progression, "CanRebirth"), Is.True);
                Assert.That(Call<bool>(progression, "TryRebirth"), Is.False);
            };
            progression.GetType().GetEvent("Changed").AddEventHandler(progression, observer);
            Assert.That(Spend(0), Is.True);
            progression.GetType().GetEvent("Changed").RemoveEventHandler(progression, observer);
            Assert.That(observed, Is.True);
            Assert.That(Property<bool>(progression, "CanRebirth"), Is.True);
            Assert.That(Call<bool>(progression, "TryRebirth"), Is.True);
        }

        [Test]
        public void LargestRewardAndRebirthCountDoNotOverflowOrLoopPerLevel()
        {
            Set(config, "firstLevelExperience", 1);
            Set(config, "experienceIncreasePerLevel", 0);
            Set(progression, "rebirthCount", int.MaxValue);
            Call(progression, "AddExperience", int.MaxValue);
            Assert.That(Property<int>(progression, "Level"), Is.EqualTo(int.MaxValue));
            Assert.That(Property<long>(progression, "UnspentPoints"), Is.EqualTo(int.MaxValue - 1L));
            Assert.That(Property<long>(progression, "Experience"), Is.Zero);
            Assert.That(Property<double>(progression, "ExperienceFraction"), Is.Zero);
            Assert.That(Property<bool>(progression, "CanRebirth"), Is.False);
            Assert.That(Call<bool>(progression, "TryRebirth"), Is.False);
        }

        Component CreateProgression()
        {
            var actor = new GameObject("Rebirth test fixture");
            actor.SetActive(false); fixtures.Add(actor);
            var value = actor.AddComponent(RuntimeType("CharacterProgression"));
            Component attributes = actor.GetComponent(RuntimeType("CharacterStats"));
            Call(attributes, "Configure", config, 10, 10, 10, 10, 120f, 100f);
            Call(actor.GetComponent(RuntimeType("Health")), "Restore");
            Call(attributes, "Initialize");
            return value;
        }

        void AssertReset(int count, long points)
        {
            Assert.That(Property<int>(progression, "Level"), Is.EqualTo(1));
            Assert.That(Property<long>(progression, "Experience"), Is.Zero);
            Assert.That(Property<double>(progression, "ExperienceFraction"), Is.Zero);
            Assert.That(Property<long>(progression, "UnspentPoints"), Is.EqualTo(points));
            Assert.That(Property<int>(progression, "RebirthCount"), Is.EqualTo(count));
            foreach (string attribute in new[] { "Strength", "Dexterity", "Posture", "Vitality" })
                Assert.That(Property<int>(stats, attribute), Is.EqualTo(11));
        }

        bool Spend(int attribute) => Call<bool>(progression, "TrySpendPoint", Enum.ToObject(RuntimeType("CharacterAttribute"), attribute));
        static Type RuntimeType(string name) => Type.GetType("SoloLeveling.Combat." + name + ", Assembly-CSharp", true);
        static T Field<T>(object owner, string field) => (T)owner.GetType().GetField(field, Fields).GetValue(owner);
        static void Set(object owner, string field, object value) => owner.GetType().GetField(field, Fields).SetValue(owner, value);
        static T Property<T>(object owner, string property) => (T)owner.GetType().GetProperty(property).GetValue(owner);
        static object Call(object owner, string method, params object[] args) => owner.GetType().GetMethod(method).Invoke(owner, args);
        static T Call<T>(object owner, string method, params object[] args) => (T)Call(owner, method, args);
    }
}
