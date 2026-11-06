using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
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
        [MenuItem("Tools/Combat/Check Freeflow Combat")]
        public static void RunFreeflow()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (EditorApplication.isPlaying || scene.isDirty || scene.path != "Assets/Game/Scenes/ForestTest.unity")
                throw new InvalidOperationException("Open saved ForestTest in Edit Mode.");
            SessionState.SetBool("CombatPrototype.Freeflow", true); SessionState.SetBool(Pending, true);
            EditorApplication.EnterPlaymode();
        }
        static IEnumerator FreeflowChecks()
        {
            Directory.CreateDirectory("Captures/Freeflow");
            var input = Object.FindFirstObjectByType<PlayerController>(); var player = input.GetComponent<CharacterCombat>();
            var spawner = Object.FindFirstObjectByType<BrainrotSpawner>(); var switcher = player.GetComponent<WeaponSwitcher>();
            var camera = input.cameraRig; var lens = camera.GetComponent<Camera>();
            bool inputBefore = input.enabled, spawnBefore = spawner.enabled, cameraBefore = camera.enabled;
            Vector3 cameraPosition = camera.transform.position; Quaternion cameraRotation = camera.transform.rotation;
            float hpMaximum = player.Health.maximum; int weaponBefore = switcher.CurrentIndex;
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var strength = typeof(CharacterStats).GetField("strength", flags);
            var dexterity = typeof(CharacterStats).GetField("dexterity", flags);
            int strBefore = player.Stats.Strength, dexBefore = player.Stats.Dexterity;
            var move = typeof(PlayerController).GetMethod("Move", flags);
            var lockField = typeof(PlayerController).GetField("<LockTarget>k__BackingField", flags);
            var aiTarget = typeof(BrainrotEnemy).GetField("target", flags);
            var actors = new List<GameObject>();
            GameObject wall = null;
            input.enabled = spawner.enabled = camera.enabled = false;
            foreach (var old in Object.FindObjectsByType<BrainrotEnemy>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.Destroy(old.gameObject);
            originalKeyboard = Keyboard.current; originalMouse = Mouse.current;
            testKeyboard = InputSystem.AddDevice<Keyboard>("Freeflow Keyboard"); testMouse = InputSystem.AddDevice<Mouse>("Freeflow Mouse");
            InputSystem.QueueStateEvent(testKeyboard, new KeyboardState()); InputSystem.QueueStateEvent(testMouse, new MouseState());
            strength.SetValue(player.Stats, 110); dexterity.SetValue(player.Stats, 10);
            player.Health.SetMaximum(10000, true);
            yield return .2f;
            Func<Vector3, CharacterCombat> spawn = position =>
            {
                var actor = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(BrainrotContentSetup.Prefabs + "/Common/Pipi Kiwi.prefab"));
                actors.Add(actor); var ai = actor.GetComponent<BrainrotEnemy>(); ai.enabled = false; ai.ApplyLevel(1); ai.corpseLifetime = 300;
                ai.GetComponent<BrainrotKnockback>().enabled = false;
                ai.Combat.Health.SetMaximum(10000, true); ai.Combat.autoRespawn = false;
                ai.Combat.outgoingDamageMultiplier = 1; ai.Combat.outgoingPostureMultiplier = 0;
                Place(ai.Combat, position, Quaternion.LookRotation(new Vector3(5, position.y, 29) - position));
                return ai.Combat;
            };
            Action resetPlayer = () =>
            {
                input.enabled = false; player.Respawn();
                Place(player, new Vector3(5, .04f, 29), Quaternion.identity);
                camera.transform.SetPositionAndRotation(new Vector3(5, 3.7f, 22), Quaternion.LookRotation(new Vector3(0, -2.4f, 12)));
            };
            try
            {
                resetPlayer(); yield return .1f;
                Check(player.assistRange == 7 && player.assistMaxTravel == 3 && player.assistMaxTurn == 180
                    && player.playerBlockChipFraction == .1f, "Scene has editable7m selection,3m approach and10 percent held-guard chip");
                var authored = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Characters/Player.prefab").GetComponent<CharacterCombat>();
                Check(authored.assistRange == player.assistRange && authored.assistMaxTravel == player.assistMaxTravel
                    && authored.playerBlockChipFraction == player.playerBlockChipFraction, "Player prefab retains the freeflow tuning");
                var center = spawn(new Vector3(5, .04f, 34.5f)); var side = spawn(new Vector3(7.8f, .04f, 30));
                yield return .1f;
                Check(input.SelectAttackTarget(7) == center, "A centered visible enemy wins over a closer screen-edge enemy");
                Check(input.SelectAttackTarget(7) == input.SelectAttackTarget(7), "Unchanged intent produces deterministic target selection");
                lockField.SetValue(input, side);
                Check(input.SelectAttackTarget(7, center) == side, "A valid explicit lock takes priority over automatic selection");
                lockField.SetValue(input, null);
                Check(input.SelectAttackTarget(7, side) == side, "A valid parry-followup target takes priority without requiring lock");
                Place(side, new Vector3(5, .04f, 40), Quaternion.identity);
                Check(input.SelectAttackTarget(7, side) == center, "An out-of-range preferred target falls back to another valid enemy");
                Place(side, new Vector3(7.8f, .04f, 30), Quaternion.identity);
                move.Invoke(input, new object[] { Vector3.right, false });
                Check(input.SelectAttackTarget(7) == side, "Deliberate lateral movement selects the opponent in that direction");
                move.Invoke(input, new object[] { Vector3.zero, false });
                side.gameObject.SetActive(false);
                wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.layer = 10;
                wall.transform.position = new Vector3(5, 1.3f, 32); wall.transform.localScale = new Vector3(3, 2.6f, .25f); Physics.SyncTransforms();
                Check(!input.SelectAttackTarget(7), "Automatic selection cannot target through an environmental wall");
                Object.Destroy(wall); wall = null; yield return null;
                Place(center, new Vector3(5, 3, 32), Quaternion.identity);
                Check(!input.SelectAttackTarget(7), "Enemies on another vertical floor are excluded");
                Place(center, new Vector3(5, .04f, 27), Quaternion.identity);
                Check(input.SelectAttackTarget(7) == center, "A close opponent behind the player is available without manual lock");
                center.Health.Damage(99999);
                Check(!input.SelectAttackTarget(7), "Dead opponents are excluded immediately");

                // Real Animator, actual collision and approach, all authored weapons.
                center.Respawn(); center.Posture.ResetPosture();
                for (int weapon = 0; weapon < switcher.weapons.Length; weapon++)
                {
                    resetPlayer(); center.Respawn(); Check(switcher.Select(weapon), "Select freeflow weapon " + weapon);
                    Place(center, new Vector3(5, .04f, 35), Quaternion.Euler(0, 180, 0));
                    float hp = center.Health.Current, radius = player.hitDetection.ContactRadius, extension = player.hitDetection.tipExtension;
                    input.enabled = true; Cursor.lockState = CursorLockMode.None; yield return .1f;
                    Check(player.TryAttack(false) && player.AssistedTarget == center && player.PlannedAssistTravel > 2.5f,
                        "Weapon " + weapon + " starts a normal swing with bounded approach to a6m target");
                    float until = Time.time + 3; bool windupDamage = false;
                    while (player.IsAttacking && Time.time < until)
                    {
                        windupDamage |= player.AttackNormalizedTime < player.CurrentAttack.activeStart && center.Health.Current < hp;
                        yield return null;
                    }
                    Check(center.Health.Current < hp && !windupDamage && player.AssistTravelled > 2.5f
                        && player.AssistTravelled <= 3.02f && player.hitDetection.ContactRadius == radius && player.hitDetection.tipExtension == extension,
                        "Weapon " + weapon + " reaches6m via real movement and active contact within unchanged hit volume");
                }

                resetPlayer(); switcher.Select(0); center.Respawn();
                Place(center, new Vector3(7.5f, .04f, 29), Quaternion.Euler(0, -90, 0));
                input.enabled = true; Cursor.lockState = CursorLockMode.None; yield return .1f;
                Check(player.TryAttack(false) && player.AssistedTarget == center && Vector3.Dot(player.transform.forward, Vector3.right) > .99f,
                    "An attack turns sharply toward a close side opponent without moving the camera");
                while (player.IsAttacking) yield return null;

                // One buffered combo reselects after the previous enemy dies.
                resetPlayer(); center.Respawn(); side.gameObject.SetActive(true); side.Respawn();
                Place(center, new Vector3(5, .04f, 31), Quaternion.Euler(0, 180, 0));
                Place(side, new Vector3(8, .04f, 32), Quaternion.Euler(0, -135, 0));
                input.enabled = true; Cursor.lockState = CursorLockMode.None; yield return .1f;
                player.TryAttack(false); uint sequence = player.AttackSequence;
                while (player.IsAttacking && player.AttackNormalizedTime < player.CurrentAttack.comboInputFrom) yield return null;
                center.Health.Damage(99999); player.TryAttack(false);
                float comboUntil = Time.time + 3;
                while (player.IsAttacking && player.AttackSequence == sequence && Time.time < comboUntil) yield return null;
                Check(player.AttackSequence > sequence && player.AssistedTarget == side,
                    "A buffered combo automatically switches from a dead opponent to the next visible target");
                ScreenCapture.CaptureScreenshot("Captures/Freeflow/Crowd_Switch.png"); yield return null;
                while (player.IsAttacking) yield return null;
                side.gameObject.SetActive(false);

                // Approach cancellation must leave control with the player.
                resetPlayer(); center.Respawn(); Place(center, new Vector3(5, .04f, 35), Quaternion.Euler(0, 180, 0));
                input.enabled = true; Cursor.lockState = CursorLockMode.None; yield return .1f; player.TryAttack(false);
                move.Invoke(input, new object[] { Vector3.back, false }); input.enabled = false; yield return null;
                Check(player.PlannedAssistTravel == 0, "Opposing input cancels the automatic approach immediately");
                resetPlayer(); input.enabled = true; input.SetUIInputBlocked(true); player.TryAttack(false);
                Check(player.PlannedAssistTravel == 0 && !player.AssistedTarget, "UI blocking prevents automatic targeting and approach");
                input.SetUIInputBlocked(false); yield return null;

                // Guard tests deliver genuine ReceiveHit events with controlled direction/time.
                resetPlayer(); center.Respawn(); center.outgoingPostureMultiplier = 1;
                Place(center, new Vector3(5, .04f, 27), Quaternion.identity); yield return .1f;
                center.TryAttack(false);
                Check(input.SelectGuardThreat(8) == center, "An incoming rear attack is recognized during its windup");
                player.TryAttack(false); Check(player.IsAttacking, "Guard-cancel fixture begins an actual player attack");
                uint cancels = player.GuardCancelSequence; Quaternion viewBefore = camera.transform.rotation;
                player.SetGuard(true);
                Check(!player.IsAttacking && player.IsGuarding && player.GuardCancelSequence == cancels + 1
                    && Vector3.Dot(player.transform.forward, Vector3.back) > .99f && Quaternion.Angle(viewBefore, camera.transform.rotation) < .001f,
                    "A fresh block cancels immediately and turns the body toward the rear attacker without spinning the camera");
                float health = player.Health.Current;
                var poke = new AttackDefinition { healthDamage = 20, postureDamage = 8 };
                Check(player.ReceiveHit(center, poke, player.AimPoint) == HitResult.Deflected && player.Health.Current == health,
                    "A timed rear parry deflects and takes zero HP damage");
                Quaternion guardFacing = player.transform.rotation;
                Place(center, new Vector3(7, .04f, 29), Quaternion.Euler(0, -90, 0)); yield return .25f;
                health = player.Health.Current; float pressure = player.Posture.Current;
                float expected = poke.healthDamage * center.WeaponDamageMultiplier * center.outgoingDamageMultiplier
                    * Mathf.Max(player.playerBlockChipFraction, player.weapon.blockChipFraction);
                var blocked = player.ReceiveHit(center, poke, player.AimPoint);
                Check(blocked == HitResult.Blocked
                    && Mathf.Abs(health - player.Health.Current - expected) < .01f && player.Posture.Current > pressure
                    && Quaternion.Angle(guardFacing, player.transform.rotation) < .001f,
                    "Held guard blocks a side strike with10 percent chip and posture pressure without tracking the source"
                    + " (result=" + blocked + ", HP=" + (health - player.Health.Current) + "/" + expected
                    + ", posture=" + pressure + "/" + player.Posture.Current + ", turn=" + Quaternion.Angle(guardFacing, player.transform.rotation) + ")");
                player.SetGuard(true);
                Check(!player.DeflectReady, "Holding block never rearms the parry window");
                player.SetGuard(false); player.SetGuard(true);
                Check(!player.DeflectReady, "Rapid release and repress preserves the anti-spam rearm requirement");

                // Fresh timing is directional visually even when the strike starts after the press.
                resetPlayer(); center.Respawn(); Place(center, new Vector3(5, .04f, 27), Quaternion.identity); yield return .1f;
                player.SetGuard(true); health = player.Health.Current;
                Check(player.ReceiveHit(center, poke, player.AimPoint) == HitResult.Deflected && player.Health.Current == health
                    && Vector3.Dot(player.transform.forward, Vector3.back) > .99f,
                    "A strike arriving during the fresh parry window turns to its actual source at contact");

                // Target assignment and windup direction prevent unrelated attacks stealing facing.
                resetPlayer(); center.Respawn(); Place(center, new Vector3(5, .04f, 27), Quaternion.identity); yield return .1f;
                side.gameObject.SetActive(true); side.Respawn(); Place(side, new Vector3(7, .04f, 27), Quaternion.identity);
                aiTarget.SetValue(center.GetComponent<BrainrotEnemy>(), side); center.TryAttack(false);
                Check(!input.SelectGuardThreat(8), "An enemy attacking a different actor cannot steal defensive facing");
                aiTarget.SetValue(center.GetComponent<BrainrotEnemy>(), player);
                Check(input.SelectGuardThreat(8) == center, "The same incoming attack is eligible when it targets the player");
                center.SetGuard(true); center.SetGuard(false); center.Respawn();
                Place(center, new Vector3(5, .04f, 27), Quaternion.Euler(0, 180, 0)); center.TryAttack(false);
                Check(!input.SelectGuardThreat(8), "An ordinary attack facing away is not an incoming threat");
                center.Respawn(); Place(center, new Vector3(5, .04f, 35), Quaternion.Euler(0, 180, 0)); center.TryAttack(false);
                Check(!input.SelectGuardThreat(8), "An out-of-reach ordinary swing does not turn the player");
                center.Respawn(); Place(center, new Vector3(5, .04f, 27), Quaternion.identity); yield return .1f;
                center.SetGuard(true); yield return center.deflectWindow + .05f;
                Place(player, new Vector3(5, .04f, 25), Quaternion.identity);
                Check(center.ReceiveHit(player, poke, center.AimPoint) == HitResult.Hit,
                    "NPC guard remains directional and does not inherit the player's360 degree protection");
                center.SetGuard(false); side.gameObject.SetActive(false);

                // Exercise the actual LMB / RMB input path once, rather than only public methods.
                resetPlayer(); center.Respawn(); Place(center, new Vector3(5, .04f, 35), Quaternion.Euler(0, 180, 0));
                input.enabled = true; drivingInput = true; yield return .1f;
                InputSystem.QueueStateEvent(testMouse, new MouseState().WithButton(MouseButton.Left)); yield return .05f;
                Check(player.IsAttacking && player.AssistedTarget == center, "A real LMB press acquires a target without TAB");
                InputSystem.QueueStateEvent(testMouse, new MouseState());
                while (player.IsAttacking) yield return null;
                resetPlayer(); center.Respawn(); Place(center, new Vector3(5, .04f, 27), Quaternion.identity);
                center.TryAttack(false); input.enabled = true;
                InputSystem.QueueStateEvent(testMouse, new MouseState().WithButton(MouseButton.Right)); yield return .05f;
                Check(player.IsGuarding && Vector3.Dot(player.transform.forward, Vector3.back) > .99f,
                    "A real RMB press turns toward the incoming rear attack");
                ScreenCapture.CaptureScreenshot("Captures/Freeflow/Rear_Guard.png"); yield return null;
                InputSystem.QueueStateEvent(testMouse, new MouseState());
            }
            finally
            {
                drivingInput = false; input.enabled = false; player.SetGuard(false); player.Respawn();
                strength.SetValue(player.Stats, strBefore); dexterity.SetValue(player.Stats, dexBefore);
                player.Health.SetMaximum(hpMaximum, true); switcher.Select(weaponBefore);
                foreach (var actor in actors) if (actor) Object.Destroy(actor);
                if (wall) Object.Destroy(wall);
                camera.transform.SetPositionAndRotation(cameraPosition, cameraRotation); camera.enabled = cameraBefore;
                spawner.enabled = spawnBefore; input.enabled = inputBefore;
            }
        }
    }
}
