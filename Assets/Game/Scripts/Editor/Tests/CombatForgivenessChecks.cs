using System.Collections;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static partial class CombatPlayModeChecks
    {
        [MenuItem("Tools/Combat/Check Full Weapon and Air Contacts")]
        public static void RunForgiveness()
        {
            SessionState.SetBool("CombatPrototype.Forgiveness", true);
            RunForestWeapons();
        }

        static float WeaponGap(HitDetection detection, Collider body, bool tipOnly = false)
        {
            float gap = float.PositiveInfinity;
            for (int i = tipOnly ? 24 : 0; i <= 24; i++)
            {
                var point = Vector3.Lerp(detection.bladeBase.position, detection.bladeTip.position, i / 24f);
                gap = Mathf.Min(gap, Vector3.Distance(point, body.ClosestPoint(point)));
            }
            return gap;
        }

        static IEnumerator Forgiveness()
        {
            yield return .4f;
            var input = Object.FindFirstObjectByType<PlayerController>();
            var ai = Object.FindFirstObjectByType<EnemyAI>();
            var p = input.GetComponent<CharacterCombat>(); var e = ai.GetComponent<CharacterCombat>();
            var switcher = p.GetComponent<WeaponSwitcher>();
            input.enabled = false; ai.enabled = false;
            e.Health.maximum = 10000; e.Posture.maximum = 10000;
            Check(!Physics.GetIgnoreLayerCollision(9, 9), "Actor collision is restored in Play Mode");
            ResetMoveset(p, e, 1.7f); switcher.Select(0); yield return .1f;
            var detection = p.hitDetection;
            Check(Mathf.Abs(detection.ContactRadius - detection.bladeRadius - .04f) < .0001f, "Contact tolerance adds exactly four centimetres");
            Check(Vector3.Distance(detection.bladeBase.position, detection.bladeTip.position) > 3.1f, "Trident damage segment includes its entire shaft and head");
            p.GetComponent<CharacterController>().Move(Vector3.forward * 4);
            Check(p.transform.position.z < 1.1f, "Actor bodies block a direct move through an enemy");

            // Isolate the tolerance with real actor colliders. The target is two cm
            // outside the original capsule, then beyond the expanded capsule.
            var savedBase = detection.bladeBase.localPosition; var savedTip = detection.bladeTip.localPosition;
            int toleranceMisses = 0;
            for (int outside = 0; outside < 2; outside++)
            {
                ResetMoveset(p, e, 10); yield return .1f; p.TryAttack(false);
                detection.bladeBase.position = new Vector3(0, 1, 0); detection.bladeTip.position = new Vector3(0, 1, 3);
                // Measure the actual queried surface: CharacterController.bounds is
                // wider than the surface returned by ClosestPoint in this project.
                var probe = new Vector3(0, 1, 1.5f);
                Place(e, new Vector3(1, .04f, 1.5f), Quaternion.identity);
                float queriedRadius = 1 - Vector3.Distance(probe, e.GetComponent<CharacterController>().ClosestPoint(probe));
                float offset = queriedRadius + detection.bladeRadius + (outside == 0 ? .02f : .1f);
                Place(e, new Vector3(offset, .04f, 1.5f), Quaternion.identity);
                detection.BeginSwing(); detection.Sample(p, false);
                Check(Mathf.Approximately(e.Health.Current, e.Health.maximum), "No contact damage when the active gate is closed");
                report.AppendLine("TOLERANCE outside=" + outside + " gap=" + WeaponGap(detection, e.GetComponent<CharacterController>()) + " radius=" + detection.ContactRadius + " bounds=" + e.GetComponent<CharacterController>().bounds + " overlaps=" + Physics.OverlapCapsule(detection.bladeBase.position,detection.bladeTip.position,detection.ContactRadius,detection.targetMask,QueryTriggerInteraction.Ignore).Length + " obstructed=" + detection.Obstructed(p,e));
                detection.Sample(p, true);
                bool valid = outside == 0 ? e.Health.Current < e.Health.maximum : Mathf.Approximately(e.Health.Current, e.Health.maximum);
                if (valid) Check(true, outside == 0 ? "The small tolerance catches a near miss beside the weapon" : "Targets beyond the small tolerance still miss");
                else toleranceMisses++;
                detection.EndSwing(); detection.bladeBase.localPosition = savedBase; detection.bladeTip.localPosition = savedTip;
            }

            int shaftHits = 0;
            foreach (float distance in new[] { .95f, 1.2f, 1.7f })
            {
                ResetMoveset(p, e, distance); yield return .15f; p.TryAttack(false);
                bool shaftHit = false, registeredHit = false;
                while (p.IsAttacking)
                {
                    if (!registeredHit && e.Health.Current < e.Health.maximum)
                    {
                        shaftHit = WeaponGap(detection, e.GetComponent<CharacterController>(), true) > detection.ContactRadius;
                        registeredHit = true;
                    }
                    yield return null;
                }
                Check(Mathf.Approximately(e.Health.maximum - e.Health.Current, p.weapon.light.healthDamage), "Trident ground strike connects once at distance " + distance);
                if (shaftHit) shaftHits++;
            }

            EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
            originalKeyboard = Keyboard.current; originalMouse = Mouse.current;
            testKeyboard = InputSystem.AddDevice<Keyboard>("AirContactChecks"); testMouse = InputSystem.AddDevice<Mouse>("AirContactChecksMouse");
            drivingInput = true; input.enabled = true;
            InputSystem.QueueStateEvent(testKeyboard, new KeyboardState()); InputSystem.QueueStateEvent(testMouse, new MouseState());
            int airHits = 0; int candidateMisses = 0;
            foreach (float distance in new[] { 1f, 1.7f, 2.2f })
            foreach (float delay in new[] { .05f, .16f, .28f, .4f })
            {
                ResetMoveset(p, e, distance); yield return .15f;
                input.RequestJump(); yield return delay;
                Check(input.Airborne && p.TryAttack(false, true), "A real jump starts AirAttack at delay " + delay + ", distance " + distance);
                bool windupDamage = false, shaftHit = false, crossedActive = false, crossedStrike = false, registeredHit = false;
                float closest = 100, closestTime = -1, first = -1, last = -1;
                var poses = new StringBuilder();
                while (p.IsAttacking)
                {
                    float t = p.AttackNormalizedTime;
                    float gap = WeaponGap(detection, e.GetComponent<CharacterController>());
                    float tipGap = WeaponGap(detection, e.GetComponent<CharacterController>(), true);
                    if (gap < closest) { closest = gap; closestTime = t; }
                    bool contact = gap <= detection.ContactRadius;
                    if (contact) { if (first < 0) first = t; last = t; }
                    crossedActive |= contact && p.Phase == AttackPhase.Active;
                    crossedStrike |= contact && t >= .25f && t <= .85f;
                    if (!registeredHit && e.Health.Current < e.Health.maximum)
                    {
                        windupDamage |= t < p.weapon.airLight.activeStart - .025f;
                        shaftHit |= tipGap > detection.ContactRadius + .05f;
                        registeredHit = true;
                    }
                    if (poses.Length < 2500) poses.AppendLine(t.ToString("F3") + " gap=" + gap.ToString("F3") + " tip=" + tipGap.ToString("F3") + " y=" + p.transform.position.y.ToString("F2"));
                    yield return null;
                }
                float damage = e.Health.maximum - e.Health.Current;
                report.AppendLine("AIR distance=" + distance + " delay=" + delay + " damage=" + damage + " minGap=" + closest + " at=" + closestTime + " contact=" + first + ".." + last + " active=" + crossedActive + " shaft=" + shaftHit);
                Check(!windupDamage, "AirAttack windup does not damage the target");
                Check(Mathf.Approximately(damage, 0) || Mathf.Approximately(damage, p.weapon.airLight.healthDamage), "AirAttack never damages a target twice");
                if (crossedActive) Check(damage > 0, "A visible weapon contact inside the active window deals damage");
                if (crossedStrike && damage == 0) { candidateMisses++; report.AppendLine("MISSED VISIBLE STRIKE\n" + poses); }
                if (damage > 0) airHits++;
                if (shaftHit) shaftHits++;
                while (!input.Grounded) yield return null;
            }
            Check(airHits >= 6, "Trident AirAttack connects at multiple real jump heights and distances (" + airHits + "/12)");
            Check(shaftHits > 0, "The shaft damages targets even when the weapon tip passes beyond them");
            Check(candidateMisses == 0, "No visible strike contact is lost outside the configured air window (" + candidateMisses + " missed)");
            Check(toleranceMisses == 0, "Contact tolerance probes pass (" + toleranceMisses + " missed)");
            input.enabled = false; drivingInput = false;
        }
    }
}
