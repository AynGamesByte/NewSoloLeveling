using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NewSoloLeveling.Tests.Editor
{
    // Read-only asset preflight. SerializedObject keeps the runtime in its existing
    // predefined assembly; actual timing/physics remain in CombatPlayModeChecks.
    public sealed class CombatConfigurationTests
    {
        const string Weapons = "Assets/Game/Configs/Weapons/";
        const string Characters = "Assets/Game/Prefabs/Characters/";

        [TestCase("PlayerTrident")]
        [TestCase("PlayerDualAxes")]
        [TestCase("PlayerDualGreatShield")]
        [TestCase("PlayerGauntlets")]
        [TestCase("PlayerGreatSword")]
        [TestCase("PlayerLance")]
        [TestCase("PlayerOathkeeper")]
        [TestCase("PlayerRequiem")]
        [TestCase("SentinelTrident")]
        public void Weapon_HasUsableAttackAndGuardConfiguration(string assetName)
        {
            var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(Weapons + assetName + ".asset");
            Assert.That(asset, Is.Not.Null, assetName);
            using (var data = new SerializedObject(asset))
            {
                Assert.That(Value(data, "baseAttackSpeed"), Is.GreaterThan(0));
                Assert.That(Value(data, "requiredStrength"), Is.GreaterThanOrEqualTo(0));
                Assert.That(Value(data, "requiredDexterity"), Is.GreaterThanOrEqualTo(0));
                Assert.That(Value(data, "strengthDamageScaling"), Is.GreaterThanOrEqualTo(0));
                Assert.That(Value(data, "dexterityDamageScaling"), Is.GreaterThanOrEqualTo(0));
                Assert.That(Value(data, "minimumStrengthSpeed"), Is.InRange(.1f, 1f));
                Assert.That(Value(data, "minimumRequirementDamage"), Is.InRange(.1f, 1f));
                Assert.That(Value(data, "blockChipFraction"), Is.InRange(0f, 1f));
                Assert.That(Value(data, "guardHalfAngle"), Is.InRange(0f, 180f));
                Assert.That(Value(data, "deflectPostureDamage"), Is.GreaterThanOrEqualTo(0));
                CheckAttack(Property(data, "light"));
                CheckAttack(Property(data, "heavy"));
                var combo = Property(data, "lightCombo");
                for (int i = 0; i < combo.arraySize; i++) CheckAttack(combo.GetArrayElementAtIndex(i));
                // Air attacks are optional in WeaponData; validate them when assigned.
                foreach (string name in new[] { "airLight", "airHeavy" })
                {
                    var attack = Property(data, name);
                    if (attack.FindPropertyRelative("clip").objectReferenceValue) CheckAttack(attack);
                }
                var dodge = Property(data, "dodge");
                float duration = dodge.FindPropertyRelative("duration").floatValue;
                Assert.That(duration, Is.GreaterThan(0), "dodge.duration");
                Assert.That(dodge.FindPropertyRelative("cooldown").floatValue,
                    Is.GreaterThanOrEqualTo(duration), "dodge.cooldown");
                float start = dodge.FindPropertyRelative("invulnerableStart").floatValue;
                float end = dodge.FindPropertyRelative("invulnerableEnd").floatValue;
                Assert.That(start, Is.InRange(0f, 1f), "dodge.invulnerableStart");
                Assert.That(end, Is.InRange(start, 1f), "dodge.invulnerableEnd");
            }
        }

        [TestCase("Player")]
        [TestCase("TrainingSentinel")]
        public void CharacterPrefab_HasUsableParryAndPostureConfiguration(string prefabName)
        {
            // Load the asset only: no Instantiate, Awake, OnValidate or scene save.
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Characters + prefabName + ".prefab");
            Assert.That(prefab, Is.Not.Null, prefabName);
            using (var combat = ComponentData(prefab, "CharacterCombat"))
            using (var health = ComponentData(prefab, "Health"))
            using (var posture = ComponentData(prefab, "Posture"))
            {
                float window = Value(combat, "deflectWindow");
                Assert.That(window, Is.GreaterThan(0));
                Assert.That(Value(combat, "deflectCooldown"), Is.GreaterThan(window));
                Assert.That(Value(combat, "deflectReleaseToRearm"), Is.GreaterThanOrEqualTo(0));
                Assert.That(Property(combat, "weapon").objectReferenceValue, Is.Not.Null);
                Assert.That(Property(combat, "hitDetection").objectReferenceValue, Is.Not.Null);
                Assert.That(Value(health, "maximum"), Is.GreaterThan(0));
                Assert.That(Value(posture, "maximum"), Is.GreaterThan(0));
                Assert.That(Value(posture, "recoveryPerSecond"), Is.GreaterThanOrEqualTo(0));
                Assert.That(Value(posture, "recoveryDelay"), Is.GreaterThanOrEqualTo(0));
                Assert.That(Value(posture, "brokenDuration"), Is.GreaterThan(0));
                Assert.That(Value(posture, "lowHealthRecoveryFactor"), Is.InRange(0f, 1f));
            }
        }

        [Test]
        public void PlayerPrefab_HasConfiguredProgressionAndFourAttributes()
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(Characters + "Player.prefab");
            using (var stats = ComponentData(player, "CharacterStats"))
            using (var progression = ComponentData(player, "CharacterProgression"))
            {
                foreach (string attribute in new[] { "strength", "dexterity", "posture", "vitality" })
                    Assert.That(Property(stats, attribute).intValue, Is.GreaterThanOrEqualTo(0));
                var config = Property(stats, "progressionData").objectReferenceValue;
                Assert.That(config, Is.Not.Null);
                using (var balance = new SerializedObject(config))
                {
                    Assert.That(Property(balance, "firstLevelExperience").intValue, Is.GreaterThan(0));
                    Assert.That(Property(balance, "experienceIncreasePerLevel").intValue, Is.GreaterThanOrEqualTo(0));
                    Assert.That(Property(balance, "pointsPerLevel").intValue, Is.GreaterThan(0));
                }
                Assert.That(Property(progression, "level").intValue, Is.EqualTo(1));
                Assert.That(Property(progression, "experience").longValue, Is.Zero);
                Assert.That(Property(progression, "unspentPoints").longValue, Is.Zero);
            }
        }

        static void CheckAttack(SerializedProperty attack)
        {
            string path = attack.propertyPath;
            var clip = attack.FindPropertyRelative("clip").objectReferenceValue as AnimationClip;
            Assert.That(clip, Is.Not.Null, path + ".clip");
            Assert.That(clip.length, Is.GreaterThan(0), path + ".clip.length");
            Assert.That(attack.FindPropertyRelative("animatorState").stringValue,
                Is.Not.Empty, path + ".animatorState");
            Assert.That(attack.FindPropertyRelative("playbackSpeed").floatValue,
                Is.GreaterThan(0), path + ".playbackSpeed");
            float start = attack.FindPropertyRelative("activeStart").floatValue;
            float end = attack.FindPropertyRelative("activeEnd").floatValue;
            float branch = attack.FindPropertyRelative("comboAcceptFrom").floatValue;
            Assert.That(start, Is.InRange(0f, 1f), path + ".activeStart");
            Assert.That(end, Is.GreaterThan(start).And.LessThanOrEqualTo(1f), path + ".activeEnd");
            Assert.That(branch, Is.InRange(end, 1f), path + ".comboAcceptFrom");
            Assert.That(attack.FindPropertyRelative("comboInputFrom").floatValue,
                Is.InRange(0f, branch), path + ".comboInputFrom");
            Assert.That(attack.FindPropertyRelative("healthDamage").floatValue,
                Is.GreaterThanOrEqualTo(0), path + ".healthDamage");
            Assert.That(attack.FindPropertyRelative("postureDamage").floatValue,
                Is.GreaterThanOrEqualTo(0), path + ".postureDamage");
        }

        static SerializedObject ComponentData(GameObject prefab, string typeName)
        {
            var component = prefab.GetComponents<MonoBehaviour>().SingleOrDefault(item =>
                item && item.GetType().FullName == "SoloLeveling.Combat." + typeName);
            Assert.That(component, Is.Not.Null, prefab.name + ": " + typeName);
            return new SerializedObject(component);
        }

        static SerializedProperty Property(SerializedObject data, string path)
        {
            var property = data.FindProperty(path);
            Assert.That(property, Is.Not.Null, data.targetObject.name + ": " + path);
            return property;
        }

        static float Value(SerializedObject data, string path) => Property(data, path).floatValue;
    }
}
