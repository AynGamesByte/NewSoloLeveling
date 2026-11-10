using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace NewSoloLeveling.Tests.Editor
{
    public sealed class BrainrotBattlegroundConfigurationTests
    {
        const string Root = "Assets/Game/";
        static readonly string[] Attacks = { "LightAttack", "RightAttack", "LeftAttack", "AirAttack",
            "TornadoAttack", "BullRush", "SweepAttack", "FrenzyAttack", "BodySlam" };

        [Test]
        public void EveryBrainrotSharesUnifiedMovesetControllerAndTuning()
        {
            var paths = AssetDatabase.FindAssets("t:Prefab", new[] { Root + "Prefabs/Characters/Brainrots" });
            Assert.That(paths.Length, Is.EqualTo(70));
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Root + "Animations/Controllers/Brainrot.controller");
            var weapon = AssetDatabase.LoadAssetAtPath<ScriptableObject>(Root + "Configs/Brainrots/BrainrotAttacks.asset");
            var tuning = AssetDatabase.LoadAssetAtPath<ScriptableObject>(Root + "Configs/Brainrots/BrainrotBattlegroundTuning.asset");
            Assert.That(tuning, Is.Not.Null);
            foreach (string guid in paths)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                var animator = prefab.GetComponentInChildren<Animator>(true);
                Assert.That(animator.runtimeAnimatorController, Is.EqualTo(controller), prefab.name);
                Assert.That(animator.applyRootMotion, Is.False, prefab.name);
                using (var ai = Data(prefab, "BrainrotEnemy"))
                using (var combat = Data(prefab, "CharacterCombat"))
                {
                    Assert.That(ai.FindProperty("tuning").objectReferenceValue, Is.EqualTo(tuning), prefab.name);
                    Assert.That(ai.FindProperty("combatStyle"), Is.Null, "Legacy four-style logic must be removed");
                    Assert.That(ai.FindProperty("maxConcurrentAttackers").intValue, Is.InRange(1, 2));
                    Assert.That(combat.FindProperty("weapon").objectReferenceValue, Is.EqualTo(weapon));
                }
            }
        }

        [Test]
        public void AllTenAttacksHaveAnimatorStatesAndDefensibleContactWindows()
        {
            var weapon = AssetDatabase.LoadAssetAtPath<ScriptableObject>(Root + "Configs/Brainrots/BrainrotAttacks.asset");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Root + "Animations/Controllers/Brainrot.controller");
            var states = controller.layers[0].stateMachine.states.Select(s => s.state).ToArray();
            using (var data = new SerializedObject(weapon))
            {
                var combo = data.FindProperty("lightCombo");
                Assert.That(combo.arraySize, Is.EqualTo(8));
                for (int i = 0; i < Attacks.Length; i++)
                {
                    var attack = i == 0 ? data.FindProperty("light") : combo.GetArrayElementAtIndex(i - 1);
                    string name = attack.FindPropertyRelative("animatorState").stringValue;
                    Assert.That(name, Is.EqualTo(Attacks[i]));
                    var clip = attack.FindPropertyRelative("clip").objectReferenceValue as AnimationClip;
                    Assert.That(clip, Is.Not.Null, name);
                    Assert.That(states.Any(s => s.name == name && s.motion == clip), Is.True, name);
                    Assert.That(clip.isLooping, Is.False, name + " must terminate");
                    float start = attack.FindPropertyRelative("activeStart").floatValue;
                    float end = attack.FindPropertyRelative("activeEnd").floatValue;
                    Assert.That(start * clip.length, Is.GreaterThanOrEqualTo(.25f), name + " preparation");
                    Assert.That(end, Is.GreaterThan(start).And.LessThan(.95f), name);
                    var windows = attack.FindPropertyRelative("activeWindows");
                    Assert.That(windows.arraySize, Is.EqualTo(i == 4 || i == 7 ? 3 : 0), name);
                    float previous = 0;
                    for (int w = 0; w < windows.arraySize; w++)
                    {
                        Vector2 window = windows.GetArrayElementAtIndex(w).vector2Value;
                        Assert.That(window.x, Is.GreaterThan(previous));
                        Assert.That(window.y, Is.GreaterThan(window.x).And.LessThan(.95f));
                        if (w > 0) Assert.That((window.x - windows.GetArrayElementAtIndex(w - 1).vector2Value.x) * clip.length,
                            Is.GreaterThanOrEqualTo(.25f), name + " response interval");
                        previous = window.y;
                    }
                }
                Assert.That(data.FindProperty("heavy.uninterruptible").boolValue, Is.True);
                Assert.That(data.FindProperty("heavy.groundWaveHeight").floatValue, Is.InRange(.2f, .6f));
                Assert.That(combo.GetArrayElementAtIndex(5).FindPropertyRelative("groundWaveHeight").floatValue, Is.InRange(.2f, .6f));
                Assert.That(data.FindProperty("dodge.distance").floatValue, Is.GreaterThanOrEqualTo(2.5f));
                Assert.That(data.FindProperty("dodge.duration").floatValue, Is.InRange(.15f, .4f));
            }
        }

        [Test]
        public void SharedMotionIsExaggeratedWholeModelAnimationWithRecoverablePoses()
        {
            var all = AssetDatabase.FindAssets("t:AnimationClip", new[] { Root + "Animations/Clips/Brainrots" })
                .Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<AnimationClip>).ToArray();
            Assert.That(all.Length, Is.EqualTo(21));
            foreach (var clip in all)
            {
                var bindings = AnimationUtility.GetCurveBindings(clip);
                Assert.That(bindings.All(b => b.path == "Motion" && b.type == typeof(Transform)), Is.True, clip.name);
                Assert.That(bindings.Length, Is.GreaterThanOrEqualTo(9), clip.name);
                if (clip.isLooping) continue;
                foreach (var binding in bindings.Where(b => b.propertyName.StartsWith("m_LocalScale.")))
                {
                    var curve = AnimationUtility.GetEditorCurve(clip, binding);
                    Assert.That(curve.Evaluate(clip.length), Is.EqualTo(1).Within(.01f), clip.name + " must restore scale");
                }
            }
            foreach (string name in new[] { "AirAttack", "HeavyAttack", "BodySlam" })
            {
                var clip = all.Single(c => c.name.EndsWith("_" + name));
                var height = AnimationUtility.GetEditorCurve(clip,
                    EditorCurveBinding.FloatCurve("Motion", typeof(Transform), "m_LocalPosition.y"));
                // Keep a distinct jump silhouette without losing the entire body
                // above the ordinary gameplay camera during the anticipation.
                float minimum = name == "AirAttack" ? 1.8f : name == "HeavyAttack" ? 2.3f : 2.5f;
                float maximum = name == "AirAttack" ? 3 : name == "HeavyAttack" ? 3.5f : 4;
                Assert.That(height.keys.Max(k => k.value) - .85f, Is.InRange(minimum, maximum), name + " visible jump height");
            }
        }

        [Test]
        public void FourDifficultiesProgressInPressureAndHardPreservesThePolishedBaseline()
        {
            var source = AssetDatabase.LoadAssetAtPath<ScriptableObject>(Root + "Configs/Brainrots/BrainrotBattlegroundTuning.asset");
            var copy = Object.Instantiate(source);
            try
            {
                var type = copy.GetType();
                float Value(string property) => (float)type.GetProperty(property).GetValue(copy);
                int Count(string property) => (int)type.GetProperty(property).GetValue(copy);
                var previousPause = float.PositiveInfinity;
                float previousCooldown = float.PositiveInfinity, previousReaction = -1;
                using (var data = new SerializedObject(copy))
                {
                    for (int difficulty = 0; difficulty < 4; difficulty++)
                    {
                        data.FindProperty("difficulty").enumValueIndex = difficulty;
                        data.ApplyModifiedPropertiesWithoutUndo();
                        Vector2 pause = (Vector2)type.GetProperty("EffectiveAttackPause").GetValue(copy);
                        float cooldown = (float)type.GetMethod("Cooldown").Invoke(copy, new object[] { 5 });
                        float reaction = Value("EffectiveReactiveDashChance");
                        Assert.That(pause.x, Is.LessThan(previousPause), "Attack pauses must shorten with difficulty");
                        Assert.That(cooldown, Is.LessThan(previousCooldown), "Special cooldowns must shorten with difficulty");
                        Assert.That(reaction, Is.GreaterThan(previousReaction), "Defensive reactions must increase with difficulty");
                        Assert.That(Value("EffectiveContactSpacing"), Is.GreaterThanOrEqualTo(.28f), "Keep a defendable group interval");
                        Assert.That(Count("EffectiveMaximumAttackers"), Is.EqualTo(difficulty < 2 ? 1 : 2));
                        Assert.That(Count("EffectiveMaximumComboLength"), Is.EqualTo(Mathf.Min(difficulty + 1, 3)));
                        if (difficulty == 2)
                        {
                            Assert.That(pause, Is.EqualTo(data.FindProperty("attackPause").vector2Value));
                            Assert.That(cooldown, Is.EqualTo(data.FindProperty("bullRushCooldown").floatValue));
                            Assert.That(reaction, Is.EqualTo(data.FindProperty("reactiveDashChance").floatValue));
                        }
                        previousPause = pause.x; previousCooldown = cooldown; previousReaction = reaction;
                    }
                }
            }
            finally { Object.DestroyImmediate(copy); }
        }

        static SerializedObject Data(GameObject prefab, string type)
            => new SerializedObject(prefab.GetComponents<MonoBehaviour>().Single(m => m && m.GetType().Name == type));
    }
}
