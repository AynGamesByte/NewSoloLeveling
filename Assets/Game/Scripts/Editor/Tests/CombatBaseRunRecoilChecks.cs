using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static partial class CombatPlayModeChecks
    {
        [MenuItem("Tools/Combat/Check Base Run Toggle And Stronger Recoil")]
        public static void RunBaseRunRecoil()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (EditorApplication.isPlaying || scene.isDirty || scene.path != "Assets/Game/Scenes/ForestTest.unity")
                throw new InvalidOperationException("Open clean ForestTest in Edit Mode.");
            SessionState.SetBool("CombatPrototype.BaseRunRecoil", true); SessionState.SetBool(Pending, true);
            EditorApplication.EnterPlaymode();
        }
        static IEnumerator BaseRunRecoilChecks()
        {
            System.IO.Directory.CreateDirectory("Captures/BaseRunRecoil");
            var input = Object.FindFirstObjectByType<PlayerController>(); var player = input.GetComponent<CharacterCombat>();
            var spawner = Object.FindFirstObjectByType<BrainrotSpawner>();
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var dexterity = typeof(CharacterStats).GetField("dexterity", flags);
            var move = typeof(PlayerController).GetMethod("Move", flags); var late = typeof(PlayerController).GetMethod("LateUpdate", flags);
            int dexBefore = player.Stats.Dexterity;
            bool inputBefore = input.enabled, spawnBefore = spawner.enabled, baseBefore = input.BaseSpeedModeEnabled;
            BrainrotEnemy actor = null; GameObject wall = null, ledge = null;
            spawner.enabled = false;
            foreach (var old in Object.FindObjectsByType<BrainrotEnemy>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.Destroy(old.gameObject);
            originalKeyboard = Keyboard.current; originalMouse = Mouse.current;
            testKeyboard = InputSystem.AddDevice<Keyboard>("Base Run Keyboard"); testMouse = InputSystem.AddDevice<Mouse>("Base Run Mouse");
            InputSystem.QueueStateEvent(testKeyboard, new KeyboardState()); InputSystem.QueueStateEvent(testMouse, new MouseState());
            drivingInput = true; input.enabled = true;
            dexterity.SetValue(player.Stats, 110);
            if (input.BaseSpeedModeEnabled) input.ToggleBaseSpeedMode();
            player.Respawn(); Place(player, new Vector3(5, .04f, 29), Quaternion.identity); yield return .2f;
            try
            {
                float attackSpeed = player.EffectiveAttackSpeed, dodgeSpeed = player.EffectiveDodgeSpeed, jumpSpeed = player.Stats.JumpSpeedMultiplier;
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.W)); yield return .08f;
                Check(input.ActualPlanarVelocity.magnitude > 24, "Default mode still runs at the progressed25m/s");
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.W, Key.T)); yield return .06f;
                Check(input.BaseSpeedModeEnabled && Mathf.Abs(input.ActualPlanarVelocity.magnitude - 7.2f) < .15f,
                    "A real T press immediately limits movement to base running7.2m/s");
                Check(player.EffectiveAttackSpeed == attackSpeed && player.EffectiveDodgeSpeed == dodgeSpeed && player.Stats.JumpSpeedMultiplier == jumpSpeed,
                    "Base running preserves attack, dodge and jump speed upgrades");
                Check(Mathf.Abs(player.Animation.animator.GetFloat("LocomotionSpeed") - 1) < .02f,
                    "Base running uses the base run animation cadence");
                ScreenCapture.CaptureScreenshot("Captures/BaseRunRecoil/Base_Mode.png");
                yield return .08f;
                Check(input.BaseSpeedModeEnabled, "Holding T does not repeatedly toggle the mode");
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.W, Key.H)); yield return .06f;
                Check(input.BaseSpeedModeEnabled && input.EffectiveRunSpeed == 7.2f, "H no longer switches the player into walking");
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.W)); yield return .04f;
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.W, Key.T)); yield return .06f;
                Check(!input.BaseSpeedModeEnabled && input.ActualPlanarVelocity.magnitude > 24, "A second T press restores progressed running");
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState()); yield return .06f;
                Check(input.ActualPlanarVelocity.sqrMagnitude < .001f, "The speed toggle introduces no stopping inertia");
                input.SetUIInputBlocked(true); InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.T)); yield return .06f;
                Check(!input.BaseSpeedModeEnabled, "Blocked UI input cannot toggle movement mode");
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState()); input.SetUIInputBlocked(false); yield return .06f;
                input.enabled = false; player.Respawn(); Place(player, new Vector3(5, .04f, 29), Quaternion.identity); yield return null;
                move.Invoke(input, new object[] { Vector3.forward, true }); late.Invoke(input, null);
                Check(player.TryAttack(false), "Running attack starts before a mid-windup mode change");
                input.ToggleBaseSpeedMode(); Vector3 before = player.transform.position;
                move.Invoke(input, new object[] { Vector3.forward, true });
                Vector3 delta = player.transform.position - before; delta.y = 0;
                Check(delta.magnitude / Mathf.Max(.0001f, Time.deltaTime) <= 7.3f,
                    "T also caps retained attack-entry movement immediately");
                player.SetGuard(true); Check(player.IsGuarding && !player.IsAttacking, "Immediate guard cancellation is preserved");
                player.Respawn(); Check(input.BaseSpeedModeEnabled, "Respawn preserves the selected base running preference");

                var paths = AssetDatabase.FindAssets("t:Prefab", new[] { BrainrotContentSetup.Prefabs });
                Check(paths.Length == 70 && paths.All(g =>
                {
                    var k = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)).GetComponent<BrainrotKnockback>();
                    return k && k.distance == 1.8f && k.maximumDistance == 3.6f && k.settleDuration == .16f;
                }), "Seventy authored enemy presets have the stronger bounded recoil");
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BrainrotContentSetup.Prefabs + "/Common/Pipi Kiwi.prefab");
                actor = Object.Instantiate(prefab).GetComponent<BrainrotEnemy>(); actor.ApplyLevel(20); actor.wanderRadius = 0;
                Place(actor.Combat, new Vector3(5, .06f, 35), Quaternion.Euler(0, 180, 0)); actor.SetHome(actor.transform.position);
                Place(player, new Vector3(5, .04f, 32), Quaternion.identity); yield return .12f;
                typeof(BrainrotEnemy).GetField("nextAttack", flags).SetValue(actor, Time.time + 100);
                var recoil = actor.GetComponent<BrainrotKnockback>(); before = actor.transform.position;
                actor.Combat.ReceiveHit(player, new AttackDefinition { healthDamage = 1, postureDamage = 0 }, actor.Combat.AimPoint);
                Check(recoil.IsActive, "Actual nonlethal damage starts physical recoil");
                float started = Time.time, peak = 0; bool held = false, noAttack = true;
                while (recoil.IsActive && Time.time - started < 1)
                {
                    peak = Mathf.Max(peak, Vector3.Dot(actor.transform.position - before, Vector3.forward));
                    held |= Time.time - started > recoil.duration + .03f; noAttack &= !actor.Combat.IsAttacking;
                    yield return null;
                }
                peak = Mathf.Max(peak, Vector3.Dot(actor.transform.position - before, Vector3.forward));
                Check(peak > 1.55f && peak <= 1.9f && held && noAttack,
                    "Normal hit visibly pushes about1.8m and holds chase briefly (actual=" + peak + ")");
                Check(actor.Target == player, "Stronger recoil preserves the ongoing fight");
                actor.enabled = false; actor.Combat.Respawn();
                Place(actor.Combat, new Vector3(5, .06f, 35), Quaternion.Euler(0, 180, 0)); yield return .1f;
                before = actor.transform.position;
                actor.Combat.ReceiveHit(player, player.weapon.heavy, actor.Combat.AimPoint);
                while (recoil.IsActive) yield return null;
                float heavy = Vector3.Dot(actor.transform.position - before, Vector3.forward);
                Check(!actor.Combat.Health.IsDead && heavy > 2.45f && heavy <= 2.8f, "Heavy nonlethal hit pushes about2.7m (actual=" + heavy + ")");
                ScreenCapture.CaptureScreenshot("Captures/BaseRunRecoil/Heavy_Push.png"); yield return .1f;

                actor.Combat.Respawn(); Place(actor.Combat, new Vector3(5, .06f, 35), Quaternion.identity); yield return .1f;
                var capsule = actor.GetComponent<CharacterController>(); wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.layer = 10;
                wall.transform.position = actor.transform.position + new Vector3(0, 1, capsule.radius + .45f);
                wall.transform.localScale = new Vector3(4, 3, .2f); Physics.SyncTransforms(); recoil.Kick(Vector3.forward, 2); yield return .45f;
                Check(capsule.bounds.max.z <= wall.GetComponent<Collider>().bounds.min.z + .08f, "The larger push cannot pass through a wall");
                Object.Destroy(wall); wall = null; yield return null;
                ledge = GameObject.CreatePrimitive(PrimitiveType.Cube); ledge.layer = 10; ledge.transform.position = new Vector3(1000, -.5f, 0);
                ledge.transform.localScale = new Vector3(2, 1, 3); Place(actor.Combat, new Vector3(1000.4f, .04f, 0), Quaternion.identity);
                Physics.SyncTransforms(); recoil.Kick(Vector3.right, 2); yield return .45f;
                Check(actor.transform.position.x < 1000.85f && !recoil.IsActive, "Ground probes stop the larger push before an unsupported ledge");
                Object.Destroy(ledge); ledge = null;
                actor.Combat.Respawn(); Place(actor.Combat, new Vector3(5, .06f, 35), Quaternion.Euler(0, 180, 0)); yield return .1f;
                Check(actor.Combat.TryAttack(true), "Armored AoE starts after recoil reset");
                recoil.Kick(Vector3.forward, 2);
                Check(actor.Combat.HasAttackArmor && !recoil.IsActive, "The stronger push still respects uninterruptible AoE armor");
            }
            finally
            {
                if (actor) Object.Destroy(actor.gameObject); if (wall) Object.Destroy(wall); if (ledge) Object.Destroy(ledge);
                dexterity.SetValue(player.Stats, dexBefore);
                if (input.BaseSpeedModeEnabled != baseBefore) input.ToggleBaseSpeedMode();
                input.SetUIInputBlocked(false); player.Respawn(); input.enabled = inputBefore; spawner.enabled = spawnBefore;
            }
            yield return .1f;
        }
    }
}
