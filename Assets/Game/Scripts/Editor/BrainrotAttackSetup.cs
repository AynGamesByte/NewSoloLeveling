using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace SoloLeveling.Combat.Editor
{
    // Focused extension of the existing shared brainrot controller and Transform clips.
    // Current light attack, locomotion, reactions, prefabs and damage balance are preserved.
    public static partial class BrainrotAttackSetup
    {
        const float PivotHeight = .85f;

        [MenuItem("Tools/Brainrots/Author Attack Variations and Slam")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Author brainrot attacks in Edit Mode.");
            var weapon = AssetDatabase.LoadAssetAtPath<WeaponData>(BrainrotContentSetup.Configs + "/BrainrotAttacks.asset");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(BrainrotContentSetup.ControllerPath);
            if (!weapon || weapon.light == null || !weapon.light.clip || weapon.heavy == null || !weapon.heavy.clip || !controller)
                throw new InvalidOperationException("Create the existing brainrot content before authoring attack variations.");
            var machine = controller.layers[0].stateMachine;
            var locomotion = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == "Locomotion");
            if (!locomotion || !AssetDatabase.GetAssetPath(weapon.heavy.clip).StartsWith(BrainrotContentSetup.Clips + "/", StringComparison.Ordinal))
                throw new InvalidOperationException("Expected the existing Locomotion state and a game-owned brainrot heavy clip.");
            ValidateParameter(controller, "AttackSpeed");
            ValidateParameter(controller, "DodgeSpeed");

            var right = SideAttack("RightAttack", 1, 1.02f);
            var left = SideAttack("LeftAttack", -1, .98f);
            var aerial = MotionClip("AirAttack", 1.15f,
                new[] { 0f, .1f, .24f, .4f, .53f, .6f, .64f, .68f, .73f, .82f, 1f },
                new[] { 0f, -.1f, .65f, 1.5f, 1.5f, 1.12f, .48f, .02f, -.06f, .08f, 0f },
                new[] { 0f, -.06f, -.1f, 0f, .08f, .2f, .45f, .7f, .55f, .08f, 0f },
                new[] { 0f, -18f, -24f, -16f, -6f, 20f, 46f, 52f, 24f, 8f, 0f },
                new float[11], new[] { 0f, -4f, -7f, -3f, 0f, 2f, 3f, 2f, 0f, 0f, 0f },
                new[] { 1f, .8f, 1.15f, 1.08f, 1.03f, 1.15f, 1.12f, .75f, .86f, 1.08f, 1f });
            var slam = MotionClip("HeavyAttack", 1.85f,
                new[] { 0f, .1f, .2f, .34f, .43f, .56f, .61f, .67f, .7f, .74f, .83f, 1f },
                new[] { 0f, -.14f, .8f, 2.2f, 2.45f, 2.45f, 2.4f, 1.2f, -.22f, -.16f, .08f, 0f },
                new float[12],
                new[] { 0f, -14f, -8f, 0f, 0f, 12f, 22f, -18f, -82f, -76f, -20f, 0f },
                new[] { 0f, 0f, 100f, 600f, 720f, 720f, 720f, 720f, 720f, 720f, 720f, 720f },
                new[] { 0f, -3f, 0f, 3f, 0f, 0f, 2f, 0f, 0f, 0f, 0f, 0f },
                new[] { 1f, .78f, 1.16f, 1.05f, 1f, 1f, 1.02f, 1.12f, .7f, .78f, 1.1f, 1f },
                destination: weapon.heavy.clip, linearYaw: true);

            var back = DodgeClip("DodgeBackward", 0, -1);
            var dodgeLeft = DodgeClip("DodgeLeft", -1, 0);
            var dodgeRight = DodgeClip("DodgeRight", 1, 0);
            var forward = DodgeClip("DodgeForward", 0, 1);
            State(machine, locomotion, "RightAttack", right, "AttackSpeed");
            State(machine, locomotion, "LeftAttack", left, "AttackSpeed");
            State(machine, locomotion, "AirAttack", aerial, "AttackSpeed");
            State(machine, locomotion, "HeavyAttack", slam, "AttackSpeed");
            State(machine, locomotion, "DodgeBackward", back, "DodgeSpeed");
            State(machine, locomotion, "DodgeLeft", dodgeLeft, "DodgeSpeed");
            State(machine, locomotion, "DodgeRight", dodgeRight, "DodgeSpeed");
            State(machine, locomotion, "DodgeForward", forward, "DodgeSpeed");

            Undo.RecordObject(weapon, "Author brainrot attack variations");
            weapon.lightCombo = new[] {
                Variant(ExistingVariant(weapon, "RightAttack"), right, "RightAttack", .42f, .57f, .6f),
                Variant(ExistingVariant(weapon, "LeftAttack"), left, "LeftAttack", .42f, .57f, .6f),
                Variant(ExistingVariant(weapon, "AirAttack"), aerial, "AirAttack", .64f, .71f, 1.4f) };
            weapon.light.forwardTravel = .6f;
            weapon.heavy.clip = slam;
            weapon.heavy.animatorState = "HeavyAttack";
            weapon.heavy.activeStart = .7f;
            weapon.heavy.activeEnd = .74f;
            weapon.heavy.comboAcceptFrom = .94f;
            weapon.heavy.forwardTravel = 0;
            weapon.heavy.uninterruptible = true;
            if (weapon.dodge == null) weapon.dodge = new DodgeDefinition();
            weapon.dodge.forward = forward;
            weapon.dodge.backward = back;
            weapon.dodge.left = dodgeLeft;
            weapon.dodge.right = dodgeRight;
            weapon.dodge.duration = .26f;
            weapon.dodge.distance = 1.4f;
            weapon.dodge.cooldown = 3.2f;
            weapon.dodge.invulnerableStart = .12f;
            weapon.dodge.invulnerableEnd = .65f;
            EditorUtility.SetDirty(weapon);
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            ApplyAiTuning();
            Debug.Log("Brainrot shared controller now has current/right/left/aerial attacks, dodge states and an armored spin/hang/slam.");
        }

        public static void ApplyAiTuning()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Tune enemy prefabs in Edit Mode.");
            var paths = AssetDatabase.FindAssets("t:Prefab", new[] { BrainrotContentSetup.Prefabs })
                .Select(AssetDatabase.GUIDToAssetPath).ToArray();
            foreach (var path in paths)
                if (!AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<BrainrotEnemy>())
                    throw new InvalidOperationException("Brainrot component missing: " + path);
            foreach (var path in paths)
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var enemy = root.GetComponent<BrainrotEnemy>();
                    enemy.attackInterval = new Vector2(.35f, .75f);
                    enemy.initialAttackDelay = new Vector2(.12f, .35f);
                    enemy.slamCooldown = 5.5f; enemy.slamChance = .23f;
                    enemy.aerialChance = enemy.reactiveDodgeChance = .18f;
                    enemy.reactiveDodgeCooldown = 3.5f;
                    enemy.dodgeReactionDelay = new Vector2(.08f, .16f);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            ApplyFlowTuning();
        }

        [MenuItem("Tools/Brainrots/Author Combat Rhythm and Styles")]
        public static void ApplyFlowTuning()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Author combat rhythm in Edit Mode.");
            var paths = AssetDatabase.FindAssets("t:Prefab", new[] { BrainrotContentSetup.Prefabs })
                .Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path, StringComparer.Ordinal).ToArray();
            if (paths.Length == 0) throw new InvalidOperationException("No existing brainrot prefabs found.");
            // Preflight every target before saving any prefab. Keep models, clips and stats intact.
            foreach (var path in paths)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!prefab || !prefab.GetComponent<BrainrotEnemy>())
                    throw new InvalidOperationException("Brainrot component missing: " + path);
            }
            foreach (var path in paths)
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var enemy = root.GetComponent<BrainrotEnemy>();
                    enemy.combatStyle = StyleForName(root.name);
                    enemy.seriesChance = .28f;
                    enemy.seriesGap = new Vector2(.1f, .18f);
                    enemy.seriesRecovery = new Vector2(.55f, .85f);
                    enemy.coordinateGroup = true;
                    enemy.maxConcurrentAttackers = 2;
                    enemy.supportSpacing = .65f;
                    enemy.repositionSpeed = 1.35f;
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            Debug.Log("Authored short series, coordinated pressure and editable combat styles on " + paths.Length + " brainrots.");
        }

        static BrainrotCombatStyle StyleForName(string name)
        {
            // Stable across platforms and Editor sessions; string.GetHashCode is not.
            uint hash = 2166136261;
            for (int i = 0; i < name.Length; i++) hash = unchecked((hash ^ name[i]) * 16777619);
            return (BrainrotCombatStyle)(hash % 4);
        }

        static AttackDefinition ExistingVariant(WeaponData weapon, string state)
            => weapon.lightCombo?.FirstOrDefault(a => a != null && a.animatorState == state) ?? weapon.light;

        static AttackDefinition Variant(AttackDefinition basis, AnimationClip clip, string state, float start, float end, float travel)
            => new AttackDefinition {
                clip = clip, animatorState = state, playbackSpeed = basis.playbackSpeed,
                activeStart = start, activeEnd = end, comboInputFrom = 0, comboAcceptFrom = .9f,
                healthDamage = basis.healthDamage, postureDamage = basis.postureDamage,
                forwardTravel = travel, areaRadius = 0, telegraphColor = basis.telegraphColor };

        static AnimationClip SideAttack(string name, float side, float duration)
            => MotionClip(name, duration, new[] { 0f, .12f, .31f, .42f, .49f, .58f, .78f, 1f },
                new[] { 0f, -.04f, -.08f, .08f, .05f, 0f, 0f, 0f },
                new[] { 0f, -.08f, -.17f, .1f, .38f, .33f, .04f, 0f },
                new[] { 0f, -12f, -24f, 18f, 34f, 22f, 4f, 0f },
                new[] { 0f, -10f, -38f, -18f, 34f, 42f, 8f, 0f }.Select(v => v * side).ToArray(),
                new[] { 0f, -2f, -10f, -4f, 13f, 9f, 0f, 0f }.Select(v => v * side).ToArray(),
                new[] { 1f, .98f, .92f, 1.08f, 1.04f, .98f, 1f, 1f },
                new[] { 0f, -.06f, -.14f, .15f, .24f, .08f, 0f, 0f }.Select(v => v * side).ToArray());

        static AnimationClip DodgeClip(string name, float horizontal, float forward)
            => MotionClip(name, .26f, new[] { 0f, .15f, .4f, .75f, 1f },
                new[] { 0f, -.08f, .09f, .02f, 0f },
                new[] { 0f, .025f, .08f, .03f, 0f }.Select(v => v * forward).ToArray(),
                new[] { 0f, 8f, 16f, 6f, 0f }.Select(v => v * forward).ToArray(),
                new float[5], new[] { 0f, -8f, -19f, -6f, 0f }.Select(v => v * horizontal).ToArray(),
                new[] { 1f, .78f, 1.14f, 1.02f, 1f },
                new[] { 0f, .025f, .08f, .03f, 0f }.Select(v => v * horizontal).ToArray());

        static AnimationClip MotionClip(string name, float duration, float[] time, float[] height, float[] forward,
            float[] pitch, float[] yaw, float[] roll, float[] stretch, float[] horizontal = null,
            AnimationClip destination = null, bool linearYaw = false)
        {
            string path = BrainrotContentSetup.Clips + "/Brainrot_" + name + ".anim";
            var clip = destination ? destination : AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            bool create = !clip;
            if (create) clip = new AnimationClip { name = "Brainrot " + name, frameRate = 60 };
            Undo.RecordObject(clip, "Author " + name + " motion");
            SetCurve(clip, "m_LocalPosition.x", time, horizontal ?? new float[time.Length], duration);
            SetCurve(clip, "m_LocalPosition.y", time, height.Select(v => v + PivotHeight).ToArray(), duration);
            SetCurve(clip, "m_LocalPosition.z", time, forward, duration);
            SetCurve(clip, "localEulerAnglesRaw.x", time, pitch, duration);
            SetCurve(clip, "localEulerAnglesRaw.y", time, yaw, duration, linearYaw);
            SetCurve(clip, "localEulerAnglesRaw.z", time, roll, duration);
            SetCurve(clip, "m_LocalScale.y", time, stretch, duration);
            var width = stretch.Select(v => 1 / Mathf.Sqrt(v)).ToArray();
            SetCurve(clip, "m_LocalScale.x", time, width, duration);
            SetCurve(clip, "m_LocalScale.z", time, width, duration);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.startTime = 0;
            settings.stopTime = duration;
            settings.loopTime = false;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            if (create) AssetDatabase.CreateAsset(clip, path);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static void SetCurve(AnimationClip clip, string property, float[] time, float[] values, float duration, bool linear = false)
        {
            if (values.Length != time.Length) throw new ArgumentException("Motion curve key count mismatch: " + property);
            var curve = new AnimationCurve(time.Select((t, i) => new Keyframe(t * duration, values[i])).ToArray());
            for (int i = 0; i < time.Length; i++)
            {
                var tangent = linear ? AnimationUtility.TangentMode.Linear : AnimationUtility.TangentMode.ClampedAuto;
                AnimationUtility.SetKeyLeftTangentMode(curve, i, tangent);
                AnimationUtility.SetKeyRightTangentMode(curve, i, tangent);
            }
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("Motion", typeof(Transform), property), curve);
        }

        static void ValidateParameter(AnimatorController controller, string name)
        {
            var existing = controller.parameters.FirstOrDefault(p => p.name == name);
            if (existing != null && existing.type != AnimatorControllerParameterType.Float)
                throw new InvalidOperationException("Existing controller parameter must remain Float: " + name);
            if (existing == null) controller.AddParameter(name, AnimatorControllerParameterType.Float);
        }

        static void State(AnimatorStateMachine machine, AnimatorState locomotion, string name, AnimationClip clip, string speedParameter)
        {
            var state = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == name);
            if (!state) state = machine.AddState(name);
            state.motion = clip;
            state.speedParameter = speedParameter;
            state.speedParameterActive = true;
            bool hasExit = state.transitions.Any(t => t.destinationState == locomotion && t.conditions.Any(c => c.parameter == "Action"
                && c.mode == AnimatorConditionMode.IfNot));
            if (!hasExit)
            {
                var exit = state.AddTransition(locomotion);
                exit.hasExitTime = false; exit.duration = .06f;
                exit.AddCondition(AnimatorConditionMode.IfNot, 0, "Action");
            }
            EditorUtility.SetDirty(state);
        }
    }
}
