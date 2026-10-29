using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace SoloLeveling.Combat.Editor
{
    // Updates moveset assets in place. Does not rebuild actors, weapon holders or scenes.
    public static class CombatMovesetBuilder
    {
        const string ClipRoot = "Assets/Game/Animations/Clips/";
        static readonly string[] ActionRoles = { "LightAttack2", "LightAttack3", "LightAttack4", "LightAttack5",
            "AirLightAttack", "AirHeavyAttack", "DodgeForward", "DodgeBackward", "DodgeLeft", "DodgeRight" };
        static readonly Dictionary<string, AnimationClip[]> Sources = new Dictionary<string, AnimationClip[]>();

        [MenuItem("Tools/Combat/Update Combos, Dodges and Air Attacks")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
            Sources.Clear();
            foreach (string weapon in CombatWeaponCatalogBuilder.WeaponNames)
                Sources[weapon] = AssetDatabase.LoadAllAssetsAtPath("Assets/Game/Art/Animations/" + weapon + ".fbx")
                    .OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToArray();
            var rig = CombatRigImportChecks.LoadRig();
            var report = new StringBuilder("Weapon animation resolution\nNative clips are preferred; fallbacks are listed explicitly.\n\n");
            var profiles = new Dictionary<string, Dictionary<string, AnimationClip>>();
            foreach (string name in CombatWeaponCatalogBuilder.WeaponNames)
            {
                var loadout = AssetDatabase.LoadAssetAtPath<WeaponLoadoutData>("Assets/Game/Configs/Loadouts/" + name + ".asset");
                if (!loadout || !loadout.weapon) throw new InvalidOperationException("Missing loadout: " + name);
                Directory.CreateDirectory(ClipRoot + name);
                var weapon = loadout.weapon;
                report.AppendLine(name);
                var motions = new Dictionary<string, AnimationClip>();
                if (weapon.lightCombo == null || weapon.lightCombo.Length != 4) weapon.lightCombo = new AttackDefinition[4];
                for (int step = 2; step <= 5; step++)
                {
                    string sourceName = name == "GreatSword" ? "M" + step : name == "Oathkeeper" ? "Sword " + step :
                        name == "DualGreatShield" ? "GreatShield M1 - " + step : "M1 " + step;
                    string role = "LightAttack" + step;
                    motions[role] = Save(Find(name, sourceName), rig.model, name, role, false, report);
                    var attack = weapon.lightCombo[step - 2] ?? CopyAttack(weapon.light);
                    attack.clip = motions[role]; attack.animatorState = role;
                    weapon.lightCombo[step - 2] = attack;
                }
                weapon.light.animatorState = "LightAttack";
                report.AppendLine("  LightAttack = existing " + AssetDatabase.GetAssetPath(weapon.light.clip));

                var air = First(name, "aerial", "Jump Attack", "GreatShield Air Attack", "AirAttack", "Air Attack") ?? Find("Trident", "aerial");
                var airHeavy = First(name, "SentinelAirSlam", "DaggersAirSlam", "AegisAirSlam", "FistsAirSlam", "TitanBladeAirSlam", "DuelistsAirSlam") ?? air;
                motions["AirLightAttack"] = Save(air, rig.model, name, "AirLightAttack", false, report);
                motions["AirHeavyAttack"] = Save(airHeavy, rig.model, name, "AirHeavyAttack", false, report);
                if (weapon.airLight == null || !weapon.airLight.clip) weapon.airLight = CopyAttack(weapon.light);
                if (weapon.airHeavy == null || !weapon.airHeavy.clip) weapon.airHeavy = CopyAttack(weapon.heavy);
                ConfigureAir(weapon.airLight, motions["AirLightAttack"], "AirLightAttack");
                ConfigureAir(weapon.airHeavy, motions["AirHeavyAttack"], "AirHeavyAttack");

                string dodgeFamily = name == "Gauntlets" ? "DualGreatShield" : "Trident";
                var forward = First(name, "FrontDash", "front dash", "Dash") ?? First(dodgeFamily, "FrontDash", "front dash");
                var backward = First(name, "BackDash", "back dah", "back dash") ??
                    (name == "Gauntlets" ? Find("DualGreatShield", "BackDash") : Find("DualAxes", "back dah"));
                var left = First(name, "SideDash_Left", "left dash", "dash left") ?? First(dodgeFamily, "SideDash_Left", "left dash");
                var right = First(name, "SideDash_Right", "right dash", "dash right") ?? First(dodgeFamily, "SideDash_Right", "right dash");
                motions["DodgeForward"] = Save(forward, rig.model, name, "DodgeForward", false, report);
                motions["DodgeBackward"] = Save(backward, rig.model, name, "DodgeBackward", false, report);
                motions["DodgeLeft"] = Save(left, rig.model, name, "DodgeLeft", false, report);
                motions["DodgeRight"] = Save(right, rig.model, name, "DodgeRight", false, report);
                weapon.dodge = weapon.dodge ?? new DodgeDefinition();
                weapon.dodge.forward = motions["DodgeForward"]; weapon.dodge.backward = motions["DodgeBackward"];
                weapon.dodge.left = motions["DodgeLeft"]; weapon.dodge.right = motions["DodgeRight"];
                ConfigureContactWindows(name, weapon);

                // The source has no Gauntlets run; walking at sprint speed caused visible sliding.
                if (name == "Gauntlets") motions["Run"] = Save(Find("DualAxes", "run"), rig.model, name, "Run", true, report);
                report.AppendLine("  Jump = original idle fallback (no authored takeoff)");
                report.AppendLine();
                profiles[name] = motions;
                EditorUtility.SetDirty(weapon);
            }

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(CombatProjectPaths.Controller);
            EnsureControllerLayout(controller);
            foreach (string name in CombatWeaponCatalogBuilder.WeaponNames)
            {
                var loadout = AssetDatabase.LoadAssetAtPath<WeaponLoadoutData>("Assets/Game/Configs/Loadouts/" + name + ".asset");
                var overrides = loadout.controller as AnimatorOverrideController;
                if (!overrides) throw new InvalidOperationException("Expected existing override controller: " + name);
                var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>(); overrides.GetOverrides(pairs);
                for (int i = 0; i < pairs.Count; i++)
                {
                    string role = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(pairs[i].Key));
                    if (profiles[name].TryGetValue(role, out var replacement))
                        pairs[i] = new KeyValuePair<AnimationClip, AnimationClip>(pairs[i].Key, replacement);
                }
                overrides.ApplyOverrides(pairs); EditorUtility.SetDirty(overrides);
            }
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Tools/CombatUpgrade");
            File.WriteAllText("Tools/CombatUpgrade/AnimationResolution.txt", report.ToString());
            Debug.Log("Combat movesets updated: 8 five-hit chains, directional dodges and air attacks. Original jump fallback and existing holders preserved.");
        }

        public static void EnsureControllerLayout(AnimatorController controller)
        {
            if (!controller) throw new InvalidOperationException("Missing base combat controller.");
            if (!controller.parameters.Any(p => p.name == "DodgeSpeed"))
            {
                controller.AddParameter("DodgeSpeed", AnimatorControllerParameterType.Float);
                var parameters = controller.parameters; parameters[parameters.Length - 1].defaultFloat = 1; controller.parameters = parameters;
            }
            var machine = controller.layers[0].stateMachine;
            var locomotion = machine.states.Single(s => s.state.name == "Locomotion").state;
            for (int i = 0; i < ActionRoles.Length; i++)
            {
                string role = ActionRoles[i];
                var state = machine.states.FirstOrDefault(s => s.state.name == role).state;
                if (!state)
                {
                    state = machine.AddState(role, new Vector3(800 + i % 2 * 260, 60 + i / 2 * 100));
                    var exit = state.AddTransition(locomotion); exit.hasExitTime = false; exit.duration = .08f;
                    exit.AddCondition(AnimatorConditionMode.IfNot, 0, "Action");
                }
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipRoot + "Trident/" + role + ".anim");
                if (clip) state.motion = clip;
                state.speedParameterActive = true; state.speedParameter = role.StartsWith("Dodge") ? "DodgeSpeed" : "AttackSpeed";
                state.tag = role.StartsWith("Dodge") ? "Dodge" : "Attack";
            }
            var jump = machine.states.FirstOrDefault(s => s.state.name == "Jump").state;
            var jumpClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipRoot + "Trident/Idle.anim");
            if (jump && jumpClip) jump.motion = jumpClip;
            EditorUtility.SetDirty(controller);
        }

        static AnimationClip Find(string owner, string name) => First(owner, name) ??
            throw new InvalidOperationException(owner + " is missing " + name);
        static AnimationClip First(string owner, params string[] names)
        {
            foreach (string name in names)
            {
                var clip = Sources[owner].FirstOrDefault(c => CombatSceneBuilder.Meaning(c.name) == CombatSceneBuilder.Meaning(name));
                if (clip) return clip;
            }
            return null;
        }
        static string Describe(AnimationClip clip) => Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(clip)) + " / " + clip.name.Substring(clip.name.LastIndexOf('|') + 1);
        static AnimationClip Save(AnimationClip source, GameObject rig, string owner, string role, bool loop, StringBuilder report)
        {
            var clip = CombatAnimationImport.Save(source, rig, role, loop, ClipRoot + owner);
            MakeInPlace(clip, rig);
            EditorUtility.SetDirty(clip);
            report.AppendLine("  " + role + " = " + Describe(source));
            return clip;
        }
        static void MakeInPlace(AnimationClip clip, GameObject rig)
        {
            var motionRoot = rig.GetComponentsInChildren<Transform>(true).Single(t => t.name == "HumanoidRootPart");
            var root = motionRoot.parent;
            string motionPath = AnimationUtility.CalculateTransformPath(motionRoot, rig.transform), rootPath = AnimationUtility.CalculateTransformPath(root, rig.transform);
            foreach (var binding in AnimationUtility.GetCurveBindings(clip))
            {
                if (binding.type != typeof(Transform) || !binding.propertyName.StartsWith("m_LocalPosition.") || (binding.path != motionPath && binding.path != rootPath)) continue;
                int axis = binding.propertyName.EndsWith("x") ? 0 : binding.propertyName.EndsWith("y") ? 1 : 2;
                float value = (binding.path == motionPath ? motionRoot : root).localPosition[axis];
                AnimationUtility.SetEditorCurve(clip, binding, AnimationCurve.Constant(0, clip.length, value));
            }
        }
        static AttackDefinition CopyAttack(AttackDefinition source) => new AttackDefinition
        {
            playbackSpeed = source.playbackSpeed, activeStart = source.activeStart, activeEnd = source.activeEnd,
            comboInputFrom = 0, comboAcceptFrom = source.comboAcceptFrom, healthDamage = source.healthDamage,
            postureDamage = source.postureDamage, forwardTravel = source.forwardTravel, telegraphColor = source.telegraphColor
        };
        static void ConfigureAir(AttackDefinition attack, AnimationClip clip, string state)
        {
            attack.clip = clip; attack.animatorState = state; attack.forwardTravel = Mathf.Min(attack.forwardTravel, .15f);
        }
        // The imported clips have different windup lengths. These windows cover their
        // visible strikes; a shared .25-.57 window used to be hidden by the assist box.
        public static void ConfigureContactWindows(string name, WeaponData weapon)
        {
            float[] windows;
            switch (name)
            {
                case "Trident": windows = new[] { .25f,.57f, .38f,.57f, .28f,.48f, .23f,.44f, .20f,.42f, .755f,.83f, .38f,.62f }; break;
                case "DualAxes": windows = new[] { .25f,.48f, .14f,.40f, .25f,.48f, .25f,.48f, .42f,.73f, .43f,.67f, .38f,.67f }; break;
                case "DualGreatShield": windows = new[] { .22f,.48f, .07f,.31f, .05f,.24f, .05f,.26f, .04f,.25f, .22f,.48f, .25f,.65f }; break;
                case "Gauntlets": windows = new[] { .12f,.34f, .12f,.46f, .04f,.24f, .08f,.42f, .22f,.60f, .12f,.34f, .65f,.95f }; break;
                case "GreatSword": windows = new[] { .42f,.61f, .42f,.61f, .38f,.64f, .20f,.61f, .42f,.66f, .28f,.53f, .42f,.78f }; break;
                case "Lance": windows = new[] { .23f,.43f, .48f,.73f, .67f,.86f, .21f,.42f, .23f,.65f, .15f,.36f, .54f,.76f }; break;
                case "Oathkeeper": windows = new[] { .21f,.40f, .22f,.41f, .09f,.27f, .07f,.26f, .30f,.49f, .30f,.49f, .36f,.60f }; break;
                case "Requiem": windows = new[] { .52f,.74f, .48f,.69f, .53f,.75f, .54f,.75f, .44f,.67f, .49f,.71f, .37f,.61f }; break;
                default: return;
            }
            for (int i = 0; i < 7; i++)
            {
                var attack = i < 5 ? weapon.LightAttack(i) : i == 5 ? weapon.heavy : weapon.airLight;
                if (attack == null) continue;
                attack.activeStart = windows[i * 2]; attack.activeEnd = windows[i * 2 + 1];
                attack.comboAcceptFrom = Mathf.Max(attack.comboAcceptFrom, attack.activeEnd + .03f);
            }
            // An air slam can use a different clip from the light aerial strike.
            // Keep its authored window unless both actions use the same take.
            if (weapon.airHeavy != null && weapon.airLight != null && weapon.airHeavy.clip == weapon.airLight.clip)
            { weapon.airHeavy.activeStart = weapon.airLight.activeStart; weapon.airHeavy.activeEnd = weapon.airLight.activeEnd; }
            EditorUtility.SetDirty(weapon);
        }
    }
}
