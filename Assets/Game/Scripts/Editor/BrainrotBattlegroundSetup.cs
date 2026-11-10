using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace SoloLeveling.Combat.Editor
{
    // Editor-only authoring. Runtime still uses one Animator and the existing combat clock.
    // Reapplying updates the existing clip assets in place, preserving their GUIDs.
    public static partial class BrainrotBattlegroundSetup
    {
        public const string TuningPath = BrainrotContentSetup.Configs + "/BrainrotBattlegroundTuning.asset";
        const float PivotHeight = .85f;
        static readonly string[] AttackNames = { "LightAttack", "RightAttack", "LeftAttack", "AirAttack",
            "TornadoAttack", "BullRush", "SweepAttack", "FrenzyAttack", "BodySlam" };

        [MenuItem("Tools/Brainrots/Apply Anime Battleground Combat")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Author brainrot combat assets in Edit Mode.");
            var weapon = AssetDatabase.LoadAssetAtPath<WeaponData>(BrainrotContentSetup.Configs + "/BrainrotAttacks.asset");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(BrainrotContentSetup.ControllerPath);
            var paths = AssetDatabase.FindAssets("t:Prefab", new[] { BrainrotContentSetup.Prefabs })
                .Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p, StringComparer.Ordinal).ToArray();
            if (!weapon || !controller || controller.layers.Length == 0 || paths.Length != 70)
                throw new InvalidOperationException("Expected the existing shared Brainrot weapon/controller and 70 game-owned prefabs.");
            var locomotion = controller.layers[0].stateMachine.states.Select(s => s.state).FirstOrDefault(s => s.name == "Locomotion");
            if (!locomotion || !(locomotion.motion is BlendTree blend) || blend.children.Length != 3)
                throw new InvalidOperationException("Expected the existing Idle/Walk/Run BlendTree before authoring any assets.");
            foreach (string path in paths)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!prefab || !prefab.GetComponent<BrainrotEnemy>() || !prefab.GetComponent<CharacterCombat>()
                    || !prefab.GetComponent<CombatAnimationController>() || !prefab.GetComponent<CombatAnimationController>().animator
                    || !prefab.transform.Find("Visual/Motion"))
                    throw new InvalidOperationException("Unexpected brainrot prefab structure: " + path);
            }
            ValidateOwnedClips();
            var tuning = AssetDatabase.LoadAssetAtPath<BrainrotCombatTuning>(TuningPath);
            if (!tuning)
            {
                tuning = ScriptableObject.CreateInstance<BrainrotCombatTuning>();
                AssetDatabase.CreateAsset(tuning, TuningPath);
            }
            var clips = AuthorClips(tuning);
            ConfigureWeapon(weapon, clips, tuning);
            ConfigureController(controller, clips);
            foreach (string path in paths)
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var enemy = root.GetComponent<BrainrotEnemy>();
                    enemy.tuning = tuning;
                    enemy.freeflowPressure = true;
                    enemy.coordinateGroup = true;
                    enemy.maxConcurrentAttackers = 2;
                    enemy.reactiveDodgeChance = .4f;
                    var combat = root.GetComponent<CharacterCombat>();
                    combat.weapon = weapon;
                    var animation = root.GetComponent<CombatAnimationController>();
                    if (!animation.animator) throw new InvalidOperationException("Missing assigned Animator: " + path);
                    animation.animator.runtimeAnimatorController = controller;
                    animation.animator.applyRootMotion = false;
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            foreach (var clip in clips.Values) AssetDatabase.SaveAssetIfDirty(clip);
            AssetDatabase.SaveAssetIfDirty(weapon);
            AssetDatabase.SaveAssetIfDirty(controller);
            AssetDatabase.SaveAssetIfDirty(tuning);
            Debug.Log("Brainrot battleground combat: 70 prefabs share one AI tuning, one controller, 21 whole-model clips and 10 attacks. Existing scenes and model imports unchanged.");
        }

        [MenuItem("Tools/Brainrots/Reauthor Motion From Battleground Tuning")]
        public static void ReauthorMotion()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Author brainrot motion in Edit Mode.");
            var tuning = AssetDatabase.LoadAssetAtPath<BrainrotCombatTuning>(TuningPath);
            if (!tuning) throw new InvalidOperationException("Apply Anime Battleground Combat once before reauthoring motion.");
            ValidateOwnedClips();
            var clips = AuthorClips(tuning);
            foreach (var clip in clips.Values) AssetDatabase.SaveAssetIfDirty(clip);
            Debug.Log("Reauthored shared brainrot motion from amplitude, squash, stretch and jump settings. Attack rules and prefabs retained.");
        }

        [MenuItem("Tools/Brainrots/Reauthor Idle Walk Run Only")]
        public static void ReauthorLocomotion()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Author brainrot locomotion in Edit Mode.");
            var tuning = AssetDatabase.LoadAssetAtPath<BrainrotCombatTuning>(TuningPath);
            if (!tuning) throw new InvalidOperationException("Missing shared brainrot tuning.");
            ValidateOwnedClips();
            var clips = AuthorLocomotionClips(tuning);
            foreach (var clip in clips.Values) AssetDatabase.SaveAssetIfDirty(clip);
            Debug.Log("Updated shared Idle/Walk/Run with calm crowd motion.");
        }

        [MenuItem("Tools/Brainrots/Apply Combat Readability Polish")]
        public static void ReauthorCombat()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Author combat motion in Edit Mode.");
            var tuning = AssetDatabase.LoadAssetAtPath<BrainrotCombatTuning>(TuningPath);
            var weapon = AssetDatabase.LoadAssetAtPath<WeaponData>(BrainrotContentSetup.Configs + "/BrainrotAttacks.asset");
            if (!tuning || !weapon || weapon.LightAttackCount != 9) throw new InvalidOperationException("Expected shared authored combat data.");
            ValidateOwnedClips();
            var clips = AuthorCombatClips(tuning);
            foreach (var clip in clips.Values) AssetDatabase.SaveAssetIfDirty(clip);
            Undo.RecordObject(weapon, "Polish dash and rush contact timing");
            var rush = weapon.LightAttack(5);
            rush.activeStart = .46f; rush.activeEnd = .74f; rush.comboAcceptFrom = .96f;
            weapon.dodge.distance = tuning.dashDistance; weapon.dodge.duration = tuning.dashDuration;
            weapon.dodge.cooldown = Mathf.Max(tuning.dashDuration, tuning.dashCooldown);
            EditorUtility.SetDirty(weapon); AssetDatabase.SaveAssetIfDirty(weapon);
            Debug.Log("Polished shared combat clips and rush timing. Calm locomotion and all prefab assignments retained.");
        }

        static void ValidateOwnedClips()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:AnimationClip", new[] { BrainrotContentSetup.Clips }))
            {
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AssetDatabase.GUIDToAssetPath(guid));
                if (clip && AnimationUtility.GetCurveBindings(clip).Any(b => b.path != "Motion" || b.type != typeof(Transform)))
                    throw new InvalidOperationException("Expected whole-model Transform curves only: " + AssetDatabase.GetAssetPath(clip));
            }
        }

        static void ConfigureWeapon(WeaponData weapon, Dictionary<string, AnimationClip> clips, BrainrotCombatTuning tuning)
        {
            Undo.RecordObject(weapon, "Author unified brainrot moveset");
            var existing = new Dictionary<string, AttackDefinition>();
            if (weapon.light != null) existing[weapon.light.animatorState] = weapon.light;
            if (weapon.lightCombo != null)
                foreach (var attack in weapon.lightCombo)
                    if (attack != null) existing[attack.animatorState] = attack;
            Func<string, AttackDefinition> find = name => existing.TryGetValue(name, out var value) ? value : new AttackDefinition();
            var all = new AttackDefinition[AttackNames.Length];
            for (int i = 0; i < all.Length; i++)
            {
                string name = AttackNames[i];
                all[i] = find(name);
                all[i].clip = clips[name]; all[i].animatorState = name;
                all[i].playbackSpeed = 1; all[i].comboInputFrom = 0;
                all[i].uninterruptible = false; all[i].groundWaveHeight = 0;
                all[i].areaRadius = 0; all[i].activeWindows = Array.Empty<Vector2>();
                all[i].healthDamage = 5; all[i].postureDamage = 12;
                all[i].forwardTravel = .8f;
                all[i].telegraphColor = new Color(1, .72f, .16f);
            }
            Window(all[0], .34f, .44f, .80f);
            Window(all[1], .38f, .49f, .81f);
            Window(all[2], .43f, .54f, .83f);
            Window(all[3], .64f, .72f, .89f); all[3].forwardTravel = 1.4f;
            Window(all[4], .34f, .74f, .91f);
            all[4].activeWindows = new[] { new Vector2(.34f, .40f), new Vector2(.51f, .57f), new Vector2(.68f, .74f) };
            all[4].areaRadius = 2.2f; all[4].healthDamage = 3; all[4].postureDamage = 8;
            all[4].forwardTravel = 0;
            Window(all[5], .46f, .74f, .96f);
            all[5].areaRadius = 1; all[5].healthDamage = 9; all[5].postureDamage = 20;
            all[5].forwardTravel = 0; all[5].telegraphColor = new Color(1, .35f, .09f);
            Window(all[6], .46f, .56f, .83f);
            all[6].areaRadius = 3.1f; all[6].groundWaveHeight = .45f;
            all[6].healthDamage = 6; all[6].postureDamage = 16; all[6].forwardTravel = 0;
            all[6].telegraphColor = new Color(1, .5f, .08f);
            Window(all[7], .28f, .77f, .94f);
            all[7].activeWindows = new[] { new Vector2(.28f, .34f), new Vector2(.49f, .55f), new Vector2(.70f, .77f) };
            all[7].healthDamage = 3; all[7].postureDamage = 9; all[7].forwardTravel = 0;
            Window(all[8], .67f, .73f, .96f);
            all[8].areaRadius = 2.5f; all[8].healthDamage = 9; all[8].postureDamage = 20;
            all[8].forwardTravel = 0; all[8].telegraphColor = new Color(1, .35f, .08f);
            weapon.light = all[0]; weapon.lightCombo = all.Skip(1).ToArray();
            var heavy = weapon.heavy ?? new AttackDefinition();
            heavy.clip = clips["HeavyAttack"]; heavy.animatorState = "HeavyAttack";
            heavy.playbackSpeed = 1; heavy.comboInputFrom = 0;
            Window(heavy, .72f, .76f, .94f);
            heavy.healthDamage = 10; heavy.postureDamage = 22; heavy.forwardTravel = 0;
            heavy.areaRadius = 5; heavy.groundWaveHeight = .35f; heavy.uninterruptible = true;
            heavy.activeWindows = Array.Empty<Vector2>(); heavy.telegraphColor = new Color(1, .25f, .05f);
            weapon.heavy = heavy;
            if (weapon.dodge == null) weapon.dodge = new DodgeDefinition();
            weapon.dodge.forward = clips["DodgeForward"]; weapon.dodge.backward = clips["DodgeBackward"];
            weapon.dodge.left = clips["DodgeLeft"]; weapon.dodge.right = clips["DodgeRight"];
            weapon.dodge.distance = tuning.dashDistance; weapon.dodge.duration = tuning.dashDuration;
            weapon.dodge.cooldown = Mathf.Max(tuning.dashDuration, tuning.dashCooldown);
            weapon.dodge.invulnerableStart = .12f; weapon.dodge.invulnerableEnd = .62f;
            EditorUtility.SetDirty(weapon);
        }

        static void Window(AttackDefinition attack, float start, float end, float combo)
        { attack.activeStart = start; attack.activeEnd = end; attack.comboAcceptFrom = combo; }

        static void ConfigureController(AnimatorController controller, Dictionary<string, AnimationClip> clips)
        {
            var machine = controller.layers[0].stateMachine;
            var locomotion = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == "Locomotion");
            if (!locomotion || !(locomotion.motion is BlendTree blend))
                throw new InvalidOperationException("Expected existing brainrot Locomotion BlendTree.");
            Undo.RecordObject(controller, "Author unified brainrot Animator states");
            Undo.RecordObject(blend, "Retain brainrot locomotion blending");
            var children = blend.children;
            foreach (var pair in new[] { new KeyValuePair<string, int>("Idle", 0), new KeyValuePair<string, int>("Walk", 1), new KeyValuePair<string, int>("Run", 2) })
            {
                if (children.Length <= pair.Value) throw new InvalidOperationException("Expected Idle/Walk/Run children.");
                children[pair.Value].motion = clips[pair.Key];
            }
            blend.children = children;
            foreach (var pair in clips)
            {
                if (pair.Key == "Idle" || pair.Key == "Walk" || pair.Key == "Run") continue;
                var state = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == pair.Key);
                if (!state) state = machine.AddState(pair.Key);
                Undo.RecordObject(state, "Author brainrot " + pair.Key);
                state.motion = pair.Value; state.writeDefaultValues = true;
                bool dash = pair.Key.StartsWith("Dodge", StringComparison.Ordinal);
                bool attack = AttackNames.Contains(pair.Key) || pair.Key == "HeavyAttack";
                state.speedParameterActive = attack || dash;
                if (attack || dash) state.speedParameter = dash ? "DodgeSpeed" : "AttackSpeed";
                if (!state.transitions.Any(t => t.destinationState == locomotion && t.conditions.Any(c => c.parameter == "Action"
                        && c.mode == AnimatorConditionMode.IfNot)))
                {
                    var exit = state.AddTransition(locomotion);
                    exit.hasExitTime = false; exit.duration = .055f;
                    exit.AddCondition(AnimatorConditionMode.IfNot, 0, "Action");
                }
                EditorUtility.SetDirty(state);
            }
            EditorUtility.SetDirty(blend); EditorUtility.SetDirty(controller);
        }

        struct Pose
        {
            public float t, x, y, z, pitch, yaw, roll, stretch;
        }

        static Pose P(float t, float y = 0, float z = 0, float pitch = 0, float yaw = 0,
            float roll = 0, float stretch = 1, float x = 0)
            => new Pose { t = t, x = x, y = y, z = z, pitch = pitch, yaw = yaw, roll = roll, stretch = stretch };

        static AnimationClip Clip(BrainrotCombatTuning tuning, string name, float duration, bool loop, params Pose[] poses)
        {
            string path = BrainrotContentSetup.Clips + "/Brainrot_" + name + ".anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            bool create = !clip;
            if (create) clip = new AnimationClip { name = "Brainrot_" + name, frameRate = 60 };
            Undo.RecordObject(clip, "Author exaggerated brainrot " + name);
            float amplitude = Mathf.Clamp(tuning.animationAmplitude, .5f, 2);
            float jump = Mathf.Max(.1f, tuning.jumpHeightMultiplier);
            Curve(clip, "m_LocalPosition.x", duration, poses, p => p.x * amplitude);
            Curve(clip, "m_LocalPosition.y", duration, poses, p => PivotHeight + p.y * amplitude * (p.y > .5f ? jump : 1));
            Curve(clip, "m_LocalPosition.z", duration, poses, p => p.z * amplitude);
            Curve(clip, "localEulerAnglesRaw.x", duration, poses, p => p.pitch * amplitude);
            // Preserve whole turns at the clip boundary: changing amplitude must not leave a permanent yaw offset.
            Curve(clip, "localEulerAnglesRaw.y", duration, poses, p => Mathf.Abs(p.yaw) >= 360 ? p.yaw : p.yaw * amplitude, true);
            Curve(clip, "localEulerAnglesRaw.z", duration, poses, p => p.roll * amplitude);
            Func<Pose, float> height = p => Mathf.Clamp(p.stretch <= 1
                ? Mathf.LerpUnclamped(1, tuning.squashHeight, (1 - p.stretch) / .38f)
                : Mathf.LerpUnclamped(1, tuning.stretchHeight, (p.stretch - 1) / .4f), .3f, 1.8f);
            Curve(clip, "m_LocalScale.y", duration, poses, height);
            Curve(clip, "m_LocalScale.x", duration, poses, p => 1 / Mathf.Sqrt(height(p)));
            Curve(clip, "m_LocalScale.z", duration, poses, p => 1 / Mathf.Sqrt(height(p)));
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.startTime = 0; settings.stopTime = duration; settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            if (create) AssetDatabase.CreateAsset(clip, path);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static void Curve(AnimationClip clip, string property, float duration, Pose[] poses, Func<Pose, float> value, bool linear = false)
        {
            var keys = new Keyframe[poses.Length];
            for (int i = 0; i < keys.Length; i++) keys[i] = new Keyframe(poses[i].t * duration, value(poses[i]));
            var curve = new AnimationCurve(keys);
            for (int i = 0; i < keys.Length; i++)
            {
                var mode = linear ? AnimationUtility.TangentMode.Linear : AnimationUtility.TangentMode.ClampedAuto;
                AnimationUtility.SetKeyLeftTangentMode(curve, i, mode);
                AnimationUtility.SetKeyRightTangentMode(curve, i, mode);
            }
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("Motion", typeof(Transform), property), curve);
        }
    }
}
