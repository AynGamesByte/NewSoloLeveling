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
        [MenuItem("Tools/Combat/Check Weapon Contacts and Disengagement")]
        public static void RunContacts()
        {
            SessionState.SetBool("CombatPrototype.Contacts", true);
            RunForestWeapons();
        }

        static IEnumerator Contacts()
        {
            yield return .4f;
            var input = Object.FindFirstObjectByType<PlayerController>();
            var ai = Object.FindFirstObjectByType<EnemyAI>();
            var p = input.GetComponent<CharacterCombat>(); var e = ai.GetComponent<CharacterCombat>();
            var switcher = p.GetComponent<WeaponSwitcher>();
            input.enabled = false; ai.enabled = false;
            e.Health.maximum = 10000; e.Posture.maximum = 10000;
            Check(!Physics.GetIgnoreLayerCollision(p.gameObject.layer, e.gameObject.layer), "Actor bodies physically collide with each other");
            Check(!Physics.GetIgnoreLayerCollision(p.gameObject.layer, 10), "Actor bodies still collide with the environment");
            Check(typeof(HitDetection).GetField("useAssistVolume") == null, "The body-centred assist box has been removed");
            int missed = 0;

            for (int index = 0; index < switcher.weapons.Length; index++)
            {
                for (int heavy = 0; heavy < 2; heavy++)
                {
                    ResetMoveset(p, e, index == 3 ? 1.15f : 1.7f); switcher.Select(index); yield return .15f;
                    string label = switcher.CurrentName + (heavy == 1 ? " heavy" : " light");
                    Check(p.hitDetection.bladeBase.IsChildOf(switcher.rightHand) && p.hitDetection.bladeTip.IsChildOf(switcher.rightHand), label + ": contacts follow the weapon in the right hand");
                    Check(p.TryAttack(heavy == 1), label + ": attack starts");
                    float health = e.Health.Current; bool outsideWindow = false;
                    float closest = 100, at = -1;
                    var snapshots = new System.Text.StringBuilder();
                    while (p.IsAttacking)
                    {
                        if (p.AttackNormalizedTime < p.CurrentAttack.activeStart - .03f && e.Health.Current < health) outsideWindow = true;
                        if (p.Phase == AttackPhase.Active)
                        {
                            var d = p.hitDetection;
                            for (int j = 0; j <= 20; j++)
                            {
                                var point = Vector3.Lerp(d.bladeBase.position, d.bladeTip.position, j / 20f);
                                float gap = Vector3.Distance(point, e.GetComponent<CharacterController>().ClosestPoint(point));
                                if (gap < closest) { closest = gap; at = p.AttackNormalizedTime; }
                            }
                            if (snapshots.Length < 4000) snapshots.AppendLine(p.AttackNormalizedTime.ToString("F3") + " " + p.transform.position.ToString("F2") + " " + d.bladeBase.position.ToString("F2") + " -> " + d.bladeTip.position.ToString("F2"));
                        }
                        yield return null;
                    }
                    report.AppendLine(label + " damage=" + (health - e.Health.Current));
                    Check(!outsideWindow, label + ": windup deals no damage");
                    bool correct = Mathf.Approximately(health - e.Health.Current, (heavy == 1 ? p.weapon.heavy : p.weapon.light).healthDamage);
                    if (!correct) { missed++; report.AppendLine("CONTACT MISS " + label + " gap=" + closest + " at=" + at + "\n" + snapshots); }
                    else Check(true, label + ": real animated weapon contact hits exactly once");
                }
            }

            // Leave the old assist box overlapping the target while both weapon traces are elsewhere.
            ResetMoveset(p, e, 1.2f); switcher.Select(0); yield return .15f;
            var detection = p.hitDetection;
            var baseLocal = detection.bladeBase.localPosition; var tipLocal = detection.bladeTip.localPosition;
            p.TryAttack(false); detection.bladeBase.position = new Vector3(3, 1, 0); detection.bladeTip.position = new Vector3(3, 1, 1);
            detection.BeginSwing(); detection.Sample(p, true);
            Check(Mathf.Approximately(e.Health.Current, e.Health.maximum), "A target inside the former assist box takes no damage without weapon contact");
            detection.EndSwing(); detection.bladeBase.localPosition = baseLocal; detection.bladeTip.localPosition = tipLocal;

            // A slow frame crosses the end of windup and the start of the active window.
            // Its early, non-active motion passes through the target; its active tail does not.
            ResetMoveset(p, e, 1.1f); yield return .1f; p.TryAttack(false);
            detection.bladeBase.position = new Vector3(0, 1, 0); detection.bladeTip.position = new Vector3(0, 1, .4f); detection.BeginSwing();
            detection.bladeBase.position = new Vector3(0, 1, 3); detection.bladeTip.position = new Vector3(0, 1, 3.4f);
            detection.Sample(p, true, .8f, 1);
            Check(Mathf.Approximately(e.Health.Current, e.Health.maximum), "A partial active frame excludes the swept windup path");
            detection.EndSwing(); detection.bladeBase.localPosition = baseLocal; detection.bladeTip.localPosition = tipLocal;

            // The second hand is an independent damaging trace, with the same one-hit-per-swing limit.
            for (int index = 1; index <= 3; index++)
            {
                ResetMoveset(p, e, 10); switcher.Select(index); yield return .15f; p.TryAttack(false);
                detection.BeginSwing();
                var point = Vector3.Lerp(detection.secondaryBase.position, detection.secondaryTip.position, .65f);
                Place(e, point - Vector3.up * 1.05f, Quaternion.identity);
                float health = e.Health.Current;
                detection.Sample(p, true); detection.Sample(p, true);
                Check(Mathf.Approximately(health - e.Health.Current, p.weapon.light.healthDamage), switcher.CurrentName + ": left weapon hits once across repeated contact samples");
            }

            ResetMoveset(p, e, 10); switcher.Select(0); yield return .15f;
            // A full pole can legitimately hit with its rear end. Keep these negative
            // probes outside the actual weapon's reach; shaft contacts are tested separately.
            Place(e, new Vector3(0, .04f, -3.6f - detection.tipExtension), Quaternion.identity); p.TryAttack(false);
            while (p.IsAttacking) yield return null;
            Check(Mathf.Approximately(e.Health.Current, e.Health.maximum), "Player's strike misses a rear target outside the full weapon's reach");
            ResetMoveset(p, e, 1.7f); yield return .15f;
            e.TryAttack(false);
            // Move behind the sentinel during its windup, after its facing direction is committed.
            while (e.IsAttacking && e.AttackNormalizedTime < .12f) yield return null;
            Place(p, e.transform.position - e.transform.forward * 3.6f, Quaternion.identity);
            while (e.IsAttacking) yield return null;
            Check(Mathf.Approximately(p.Health.Current, p.Health.maximum), "Enemy's strike misses a player who moved behind it beyond weapon reach");

            for (int heavy = 0; heavy < 2; heavy++)
            {
                ResetMoveset(p, e, 1.7f); yield return .15f;
                e.TryAttack(heavy == 1);
                while (e.IsAttacking) yield return null;
                Check(Mathf.Approximately(p.Health.Current, p.Health.maximum - (heavy == 1 ? e.weapon.heavy : e.weapon.light).healthDamage),
                    "Enemy " + (heavy == 1 ? "heavy" : "light") + " attack connects once through its real weapon");
            }
            ResetMoveset(p, e, 1.7f); yield return .15f; e.TryAttack(true);
            while (e.IsAttacking && e.AttackNormalizedTime < .67f) yield return null;
            Check(p.TryDodge(Vector3.right), "A lateral dodge starts during the enemy's heavy windup");
            while (p.IsDodging || e.IsAttacking) yield return null;
            Check(p.transform.position.x > 3.2f && Mathf.Approximately(p.Health.Current, p.Health.maximum),
                "A real lateral dodge escapes the committed heavy strike");

            ResetMoveset(p, e, 1.7f); yield return .1f;
            var controller = p.GetComponent<CharacterController>();
            controller.Move(Vector3.forward * 3.5f);
            Check(p.transform.position.z > .5f && p.transform.position.z < 1.1f &&
                Vector3.Distance(p.transform.position, e.transform.position) > .7f,
                "A frontal move stops against the enemy's physical capsule");

            // Verify input, facing and range release together, with the real camera and controller.
            ResetMoveset(p, e, 4); switcher.Select(0); yield return .15f;
            EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
            originalKeyboard = Keyboard.current; originalMouse = Mouse.current;
            testKeyboard = InputSystem.AddDevice<Keyboard>("ContactChecks"); testMouse = InputSystem.AddDevice<Mouse>("ContactChecksMouse");
            input.enabled = true; drivingInput = true;
            InputSystem.QueueStateEvent(testKeyboard, new KeyboardState()); InputSystem.QueueStateEvent(testMouse, new MouseState()); yield return .1f;
            InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.Tab)); yield return .1f;
            Check(input.LockTarget == e, "Tab acquires the nearby living target");
            InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.S)); yield return .35f;
            Check(Vector3.Dot(p.transform.forward, (e.transform.position - p.transform.position).normalized) > .9f, "Walking backward with a target keeps combat facing");
            InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.S, Key.LeftShift)); yield return .4f;
            Check(input.LockTarget == e && Vector3.Dot(p.transform.forward, Vector3.back) > .9f, "Sprinting away faces the run direction while the target remains nearby");
            float expires = Time.time + 4;
            while (input.LockTarget && Time.time < expires) yield return null;
            Check(!input.LockTarget && Vector3.Distance(p.transform.position, e.transform.position) >= input.cameraRig.lockBreakDistance, "Running beyond the lock range releases the target");
            InputSystem.QueueStateEvent(testKeyboard, new KeyboardState()); yield return .15f;
            ResetMoveset(p, e, 10); yield return .15f;
            InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.Space)); yield return null;
            InputSystem.QueueStateEvent(testKeyboard, new KeyboardState()); yield return .22f;
            Check(input.Airborne && p.transform.position.y > .3f, "Space still performs the physical jump");
            var animator = p.Animation.animator;
            var clips = animator.IsInTransition(0) ? animator.GetNextAnimatorClipInfo(0) : animator.GetCurrentAnimatorClipInfo(0);
            Check(clips.Any(c => c.clip.name == "Idle") && animator.GetCurrentAnimatorStateInfo(0).IsName("Jump"), "Airborne locomotion uses the original standard idle fallback");
            while (!input.Grounded) yield return null;
            input.enabled = false; drivingInput = false;

            ResetMoveset(p, e, 10); switcher.Select(3); yield return .15f;
            var hands = new[] { switcher.rightHand, switcher.leftHand };
            var holders = new[] { switcher.sceneHolders[3].rightHolder.transform, switcher.sceneHolders[3].leftHolder.transform };
            var visuals = new[] { switcher.weapons[3].rightHandVisual, switcher.weapons[3].leftHandVisual };
            p.TryAttack(false); bool attached = true;
            while (p.IsAttacking)
            {
                for (int i = 0; i < 2; i++) attached &= Vector3.Distance(holders[i].GetChild(0).TransformPoint(visuals[i].gripPoint), hands[i].position) < .025f;
                yield return null;
            }
            Check(attached, "Both Gauntlets keep their grip point on their own palm throughout an attack");
            switcher.Select(0);
            Check(missed == 0, "All weapon light/heavy contacts connect at their tested reach (misses=" + missed + ")");
        }
    }
}
