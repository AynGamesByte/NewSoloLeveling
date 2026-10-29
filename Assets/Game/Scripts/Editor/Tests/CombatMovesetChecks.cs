using System;
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static partial class CombatPlayModeChecks
    {
        [MenuItem("Tools/Combat/Check Combos, Dodges and Air Attacks")]
        public static void RunMovesets()
        {
            SessionState.SetInt("CombatPrototype.MovesetFirst", 0);
            SessionState.SetInt("CombatPrototype.MovesetLast", 7);
            SessionState.SetBool("CombatPrototype.Movesets", true);
            RunForestWeapons();
        }

        static void ResetMoveset(CharacterCombat player, CharacterCombat enemy, float distance = 10)
        {
            Reset(player, enemy, distance);
            player.GetComponent<CharacterController>().Move(Vector3.down * .15f);
            enemy.GetComponent<CharacterController>().Move(Vector3.down * .15f);
        }

        static IEnumerator Movesets()
        {
            yield return .4f;
            var input = Object.FindFirstObjectByType<PlayerController>();
            var enemy = Object.FindFirstObjectByType<EnemyAI>();
            var p = input.GetComponent<CharacterCombat>(); var e = enemy.GetComponent<CharacterCombat>();
            var switcher = p.GetComponent<WeaponSwitcher>();
            input.enabled = false; enemy.enabled = false;
            e.Health.maximum = 10000; e.Posture.maximum = 10000;
            var authored = switcher.sceneHolders.SelectMany(h => new[] { h.rightHolder.transform, h.leftHolder ? h.leftHolder.transform : null, h.rightModel }).Where(t => t).ToArray();
            var positions = authored.Select(t => t.localPosition).ToArray();
            var rotations = authored.Select(t => t.localRotation).ToArray();
            var scales = authored.Select(t => t.localScale).ToArray();
            var rootBone = p.Animation.animator.GetComponentsInChildren<Transform>().Single(t => t.name == "HumanoidRootPart");
            var directions = new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right };
            var expectedDirections = new[] { DodgeDirection.Forward, DodgeDirection.Backward, DodgeDirection.Left, DodgeDirection.Right };

            for (int weaponIndex = 0; weaponIndex < switcher.weapons.Length; weaponIndex++)
            {
                if (weaponIndex < SessionState.GetInt("CombatPrototype.MovesetFirst", 0) || weaponIndex > SessionState.GetInt("CombatPrototype.MovesetLast", 7)) continue;
                ResetMoveset(p, e); switcher.Select(weaponIndex); yield return .12f;
                string name = switcher.CurrentName;
                Check(switcher.CurrentIndex == weaponIndex && p.weapon.LightAttackCount == 5, name + ": five light attacks are equipped");
                Check(p.weapon.airLight.clip && p.weapon.airHeavy.clip && p.weapon.airHeavy.healthDamage == p.weapon.heavy.healthDamage,
                    name + ": air attacks exist and keep light/heavy combat tuning");
                Check(p.TryAttack(false) && p.ComboIndex == 0, name + ": a fresh click begins M1 1");
                float initialHealth = e.Health.Current;
                // A second fresh press can be buffered immediately, but cannot stack a third action.
                p.TryAttack(false); p.TryAttack(false);
                Check(p.HasBufferedAttack, name + ": fast consecutive clicks queue one next action");
                int previous = 0, transitions = 0; bool queued = true, verifiedClip = false, hadBuffer = true; float expires = Time.time + 18;
                while (p.IsAttacking && Time.time < expires)
                {
                    if (hadBuffer && !p.HasBufferedAttack && p.ComboIndex == previous)
                        report.AppendLine(name + " buffer cleared: t=" + p.AttackNormalizedTime + " state=" + p.State + " focus=" + Application.isFocused + " weapon=" + switcher.CurrentIndex);
                    hadBuffer = p.HasBufferedAttack;
                    if (p.ComboIndex != previous)
                    {
                        Check(p.ComboIndex == (previous + 1) % 5, name + ": chain advances " + (previous + 1) + " -> " + (p.ComboIndex + 1));
                        previous = p.ComboIndex; transitions++; queued = false; verifiedClip = false;
                    }
                    if (!queued && transitions < 5 && p.AttackNormalizedTime >= .2f)
                    { p.TryAttack(false); p.TryAttack(false); queued = true; }
                    var animator = p.Animation.animator;
                    var clips = animator.IsInTransition(0) ? animator.GetNextAnimatorClipInfo(0) : animator.GetCurrentAnimatorClipInfo(0);
                    if (!verifiedClip && p.AttackNormalizedTime > .1f && clips.Length > 0)
                    {
                        Check(clips.Any(c => c.clip == p.CurrentAttack.clip), name + ": Animator plays the configured clip at combo step " + (p.ComboIndex + 1));
                        verifiedClip = true;
                    }
                    var relative = p.transform.InverseTransformPoint(rootBone.position);
                    if (new Vector2(relative.x, relative.z).magnitude > .35f || relative.y < .4f || relative.y > 2.1f)
                        throw new Exception(name + ": animated root left its controller: " + relative);
                    yield return null;
                }
                if (p.IsAttacking || transitions != 5)
                    report.AppendLine(name + " chain diagnostic: state=" + p.State + " normalized=" + p.AttackNormalizedTime + " transitions=" + transitions + " buffer=" + p.HasBufferedAttack + " focused=" + Application.isFocused + " canAct=" + p.CanAct);
                Check(!p.IsAttacking && transitions == 5 && !p.HasBufferedAttack, name + ": M1 1..5 wraps once and stops when clicks stop");
                // With weapon contacts and actors passing through each other, repeated forward
                // travel can carry a chain past a stationary target. Test chain sequencing in
                // free space; actual damaging contacts are covered by CombatContactChecks.
                Check(Mathf.Approximately(initialHealth, e.Health.Current), name + ": a combo cannot damage a target outside weapon reach");
                yield return .15f;
                Check(p.TryAttack(false) && p.ComboIndex == 0, name + ": a new chain after idle restarts at M1 1");
                while (p.IsAttacking) yield return null;
                yield return .1f;
                Check(!p.Animation.animator.GetBool("Action"), name + ": one click returns to locomotion without an extra swing");

                for (int direction = 0; direction < directions.Length; direction++)
                {
                    ResetMoveset(p, e); yield return .08f;
                    var start = p.transform.position;
                    Check(p.TryDodge(directions[direction]) && p.CurrentDodgeDirection == expectedDirections[direction], name + ": directional dodge " + expectedDirections[direction]);
                    Check(!p.TryAttack(false) && !p.TryDodge(Vector3.forward), name + ": dodge prevents attack overlap and repeat activation");
                    while (p.IsDodging) yield return null;
                    var travel = p.transform.position - start; travel.y = 0;
                    Check(Vector3.Dot(travel, directions[direction]) > p.weapon.dodge.distance - .15f &&
                        Vector3.Cross(travel, directions[direction]).magnitude < .12f, name + ": dodge moves the collider in the requested direction");
                }

                ResetMoveset(p, e); yield return .08f;
                Place(p, new Vector3(0, 2.5f, 0), Quaternion.identity);
                p.GetComponent<CharacterController>().Move(Vector3.down * .001f);
                Check(p.TryAttack(false, true) && p.IsAirAttack && p.CurrentAttack == p.weapon.airLight, name + ": airborne click selects the air attack");
                p.TryAttack(false, true);
                Check(!p.HasBufferedAttack, name + ": air attack cannot stack a ground combo");
                while (p.IsAttacking) yield return null;
                Check(!p.TryAttack(false, true), name + ": one air attack is allowed before landing");
            }

            ResetMoveset(p, e); switcher.Select(0); yield return .12f;
            Check(p.TryDodge(Vector3.forward), "Dodge cooldown probe starts");
            while (p.IsDodging) yield return null;
            p.GetComponent<CharacterController>().Move(Vector3.down * .05f);
            Check(!p.TryDodge(Vector3.forward), "Dodge cooldown prevents an immediate second dodge after recovery");
            yield return .25f;
            Check(p.TryDodge(Vector3.zero) && p.CurrentDodgeDirection == DodgeDirection.Backward, "Cooldown rearms and no movement input produces a backward dodge");

            ResetMoveset(p, e); yield return .12f;
            Check(p.TryDodge(Vector3.forward), "Invulnerability probe dodge starts");
            while (p.DodgeNormalizedTime < .15f) yield return null;
            float health = p.Health.Current, posture = p.Posture.Current;
            Check(p.ReceiveHit(e, e.weapon.light, p.AimPoint) == HitResult.Ignored && p.Health.Current == health && p.Posture.Current == posture,
                "A dodge's invulnerability window avoids health and posture damage");
            while (p.IsDodging && p.DodgeNormalizedTime < .8f) yield return null;
            Check(p.ReceiveHit(e, e.weapon.light, p.AimPoint) == HitResult.Hit && !p.IsDodging, "Recovery is vulnerable and a hit interrupts the dodge");

            ResetMoveset(p, e); yield return .1f;
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.name = "Dodge collision test"; wall.layer = 10;
            wall.transform.position = new Vector3(0, 1.5f, 1.8f); wall.transform.localScale = new Vector3(6, 3, .4f); Physics.SyncTransforms();
            Check(p.TryDodge(Vector3.forward), "Wall collision probe dodge starts");
            while (p.IsDodging) yield return null;
            Check(p.transform.position.z < 1.3f && p.transform.position.z > .8f, "Dodge stops at a wall instead of passing through it");
            Object.Destroy(wall); yield return null;

            ResetMoveset(p, e); yield return .1f;
            p.TryAttack(false);
            Check(!p.TryDodge(Vector3.right), "Dodge cannot cancel the start of an attack");
            while (p.IsAttacking && p.AttackNormalizedTime < p.CurrentAttack.comboAcceptFrom) yield return null;
            // PlayerController is disabled during these direct action probes, so settle its capsule explicitly.
            p.GetComponent<CharacterController>().Move(Vector3.down * .05f);
            Check(p.TryDodge(Vector3.right) && !p.IsAttacking && !p.HasBufferedAttack, "Dodge cancels late recovery and clears the attack queue");
            int selected = switcher.CurrentIndex; switcher.Select(6);
            Check(switcher.CurrentIndex == selected && switcher.PendingIndex == 6, "Weapon switching waits for the dodge to finish");
            while (p.IsDodging) yield return null;
            yield return .1f; Check(switcher.CurrentIndex == 6, "Pending weapon selection applies after the dodge");

            for (int i = 0; i < authored.Length; i++)
                Check(authored[i].localPosition == positions[i] && Quaternion.Angle(authored[i].localRotation, rotations[i]) < .001f && authored[i].localScale == scales[i],
                    "Authored weapon holder transform preserved: " + authored[i].name);

            // Verify real input routing: left Alt dodges, Space jumps, and airborne LMB uses the air clip.
            ResetMoveset(p, e); switcher.Select(0); yield return .15f;
            EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
            originalKeyboard = Keyboard.current; originalMouse = Mouse.current;
            testKeyboard = InputSystem.AddDevice<Keyboard>("MovesetChecks"); testMouse = InputSystem.AddDevice<Mouse>("MovesetChecksMouse");
            drivingInput = true; input.enabled = true; Cursor.lockState = CursorLockMode.Locked;
            typeof(CameraController).GetField("yaw", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(input.cameraRig, 0f);
            InputSystem.QueueStateEvent(testMouse, new MouseState()); InputSystem.QueueStateEvent(testKeyboard, new KeyboardState()); yield return .1f;
            Vector3 beforeInput = p.transform.position;
            InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.D, Key.LeftAlt)); yield return .1f;
            InputSystem.QueueStateEvent(testKeyboard, new KeyboardState());
            Check(p.IsDodging && p.transform.position.x > beforeInput.x + .5f, "D + left Alt performs a camera-relative right dodge");
            while (p.IsDodging) yield return null;
            yield return .25f;
            InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.Space)); yield return null;
            InputSystem.QueueStateEvent(testKeyboard, new KeyboardState()); yield return .12f;
            Check(input.Airborne && p.transform.position.y > .3f && !p.IsDodging, "Space retains the physical jump");
            InputSystem.QueueStateEvent(testMouse, new MouseState { buttons = 1 }); yield return .06f;
            InputSystem.QueueStateEvent(testMouse, new MouseState());
            Check(p.IsAirAttack && p.CurrentAttack == p.weapon.airLight, "LMB after a real jump plays the air attack");
            while (p.IsAttacking || !input.Grounded) yield return null;
            input.enabled = false; drivingInput = false;
            report.AppendLine("All eight weapon combos, fallback clips, dodge physics, input and authored holders validated in ForestTest.");
        }
    }
}
