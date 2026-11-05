using System;
using System.Collections;
using System.IO;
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
        [MenuItem("Tools/Combat/Check Responsive Locomotion")]
        public static void RunLocomotion()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (EditorApplication.isPlaying || scene.isDirty || scene.path != "Assets/Game/Scenes/ForestTest.unity")
                throw new InvalidOperationException("Open saved ForestTest in Edit Mode.");
            SessionState.SetBool("CombatPrototype.Locomotion", true); SessionState.SetBool(Pending, true);
            EditorApplication.EnterPlaymode();
        }
        static IEnumerator LocomotionChecks()
        {
            foreach (var checks in new[] { LocomotionOnlyChecks(), CombatFlowChecks() })
            {
                try { while (checks.MoveNext()) yield return checks.Current; }
                finally { (checks as IDisposable)?.Dispose(); }
            }
        }
        static IEnumerator LocomotionOnlyChecks()
        {
            Directory.CreateDirectory("Captures/Locomotion");
            var input = Object.FindFirstObjectByType<PlayerController>(); var player = input.GetComponent<CharacterCombat>();
            var camera = input.cameraRig; var lens = camera.GetComponent<Camera>();
            var feedback = Object.FindFirstObjectByType<CombatFeedback>(); var spawner = Object.FindFirstObjectByType<BrainrotSpawner>();
            bool spawnBefore = spawner.enabled, inputBefore = input.enabled;
            float baselineFov = lens.fieldOfView; GameObject wall = null;
            var move = typeof(PlayerController).GetMethod("Move", BindingFlags.Instance | BindingFlags.NonPublic);
            spawner.enabled = false;
            foreach (var ai in Object.FindObjectsByType<BrainrotEnemy>(FindObjectsSortMode.None)) Object.Destroy(ai.gameObject);
            player.Respawn(); Place(player, new Vector3(5, .04f, 29), Quaternion.identity);
            originalKeyboard = Keyboard.current; originalMouse = Mouse.current;
            testKeyboard = InputSystem.AddDevice<Keyboard>("ResponsiveMoveChecks"); testMouse = InputSystem.AddDevice<Mouse>("ResponsiveMoveMouse");
            InputSystem.QueueStateEvent(testKeyboard, new KeyboardState()); InputSystem.QueueStateEvent(testMouse, new MouseState());
            input.enabled = true; drivingInput = true;
            try
            {
                yield return .3f;
                Vector3 forward = camera.LookRotation * Vector3.forward; forward.y = 0; forward.Normalize();
                Vector3 right = camera.LookRotation * Vector3.right; right.y = 0; right.Normalize();
                Vector3 before = player.transform.position;
                move.Invoke(input, new object[] { forward, true });
                Vector3 step = player.transform.position - before; step.y = 0;
                Check(Vector3.Dot(step, forward) > input.runSpeed * Time.deltaTime * .85f,
                    "First movement update reaches requested sprint speed without acceleration delay");
                before = player.transform.position; move.Invoke(input, new object[] { -forward, true });
                step = player.transform.position - before; step.y = 0;
                Check(Vector3.Dot(step, -forward) > input.runSpeed * Time.deltaTime * .85f,
                    "A 180-degree reversal immediately moves in the new direction without old momentum");
                Check(Vector3.Dot(player.transform.forward, -forward) > .999f, "Free movement heading turns immediately with input");
                before = player.transform.position; move.Invoke(input, new object[] { right, true });
                step = player.transform.position - before; step.y = 0;
                Check(Vector3.Dot(step, right) > .001f && Mathf.Abs(Vector3.Dot(step, forward)) < .001f,
                    "A 90-degree turn retains no previous-axis sliding");
                before = player.transform.position; move.Invoke(input, new object[] { Vector3.zero, false });
                step = player.transform.position - before; step.y = 0;
                Check(step.sqrMagnitude < .000001f, "Releasing movement stops horizontal translation in the same update");
                before = player.transform.position; move.Invoke(input, new object[] { forward + right, true });
                step = player.transform.position - before; step.y = 0;
                Check(step.magnitude <= input.runSpeed * Time.deltaTime + .002f, "Diagonal input cannot exceed requested movement speed");

                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.W, Key.LeftShift)); yield return .3f;
                Check(input.ActualPlanarVelocity.magnitude > input.runSpeed * .9f && input.IsSprinting,
                    "Real keyboard sprint reports the controller's resolved movement");
                Check(player.Animation.MovementAccentApplied, "Sprint adds a player-only body pose");
                Check(camera.LocomotionFovOffset > 2 && camera.LocomotionDistanceOffset > .15f && camera.LocomotionLookAhead.magnitude <= .351f,
                    "Sprint camera adds bounded lens/distance/lead accents");
                Check(Quaternion.Angle(camera.LookRotation, Quaternion.LookRotation(forward)) < 65,
                    "Movement presentation does not turn the input camera heading");
                ScreenCapture.CaptureScreenshot("Captures/Locomotion/Sprint.png"); yield return null;
                camera.Impact(right, .1f, 2, .3f, .2f); yield return .05f;
                Check(lens.fieldOfView < baselineFov + camera.LocomotionFovOffset,
                    "Combat FOV punch composes with the current sprint lens");
                yield return .3f;
                Check(Mathf.Abs(lens.fieldOfView - baselineFov - camera.LocomotionFovOffset) < .05f,
                    "Impact recovery returns to the current sprint FOV");
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState()); yield return .06f;
                Check(input.ActualPlanarVelocity.sqrMagnitude < .001f && camera.LocomotionLookAhead.sqrMagnitude < .001f,
                    "Releasing real keyboard input clears actor movement and camera lead");
                yield return .45f;
                Check(Mathf.Abs(lens.fieldOfView - baselineFov) < .02f, "Stopping restores the neutral lens without FOV drift");

                player.Respawn(); Place(player, new Vector3(5, .04f, 29), Quaternion.identity); yield return .2f;
                wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.layer = 10;
                wall.transform.position = player.transform.position + forward * .8f + Vector3.up;
                wall.transform.rotation = Quaternion.LookRotation(forward); wall.transform.localScale = new Vector3(3, 2, .2f); Physics.SyncTransforms();
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.W)); yield return .5f;
                Check(input.ActualPlanarVelocity.magnitude < .05f && player.Animation.animator.GetFloat("MoveSpeed") < .02f,
                    "A blocked controller stops the run animation instead of running against a wall");
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState()); Object.Destroy(wall); wall = null; yield return .15f;
                player.Respawn(); Place(player, new Vector3(5, .04f, 29), Quaternion.identity); yield return .2f;
                uint jumps = input.JumpSequence, landings = input.LandingSequence;
                float initialY = player.transform.position.y, jumpAt = Time.time, topAt = -1, peak = initialY;
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.Space)); yield return .05f;
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState());
                float until = Time.time + 2;
                while (input.LandingSequence == landings && Time.time < until)
                {
                    peak = Mathf.Max(peak, player.transform.position.y);
                    if (input.VerticalSpeed < 0 && topAt < 0) topAt = Time.time;
                    yield return null;
                }
                Check(input.JumpSequence == jumps + 1 && input.LandingSequence == landings + 1,
                    "A fresh jump produces one takeoff and one actual landing");
                Check(peak - initialY > .9f && peak - initialY < 1.5f, "Jump retains the intended apex height");
                Check(topAt > jumpAt && Time.time - topAt < topAt - jumpAt + .05f,
                    "The descent is faster than ascent while preserving jump responsiveness");
                Check(input.LastLandingSpeed > 3 && feedback.ActiveVisuals > 0,
                    "Actual landing emits a compact purchased contact accent");
                ScreenCapture.CaptureScreenshot("Captures/Locomotion/Landing.png"); yield return .25f;

                player.Respawn(); Place(player, new Vector3(5, .04f, 29), Quaternion.identity); yield return .2f;
                var settings = player.weapon.dodge;
                float duration = settings.duration, distance = settings.distance, invStart = settings.invulnerableStart, invEnd = settings.invulnerableEnd;
                uint dodgeSequence = player.DodgeSequence;
                Check(player.TryDodge(right) && player.DodgeSequence == dodgeSequence + 1, "Directional dodge starts once with its existing authored parameters");
                player.TryAttack(false);
                Check(!player.HasBufferedDodgeAttack, "An early dodge press cannot auto-queue an attack");
                yield return .12f;
                var trails = feedback.transform.Find("Purchased VFX Pool").GetComponentsInChildren<TrailRenderer>(true);
                Check(trails.Length == 4 && trails.Any(t => t.emitting && t.positionCount > 1),
                    "Dodge reuses two pooled purchased ribbons with actual moving trail vertices");
                ScreenCapture.CaptureScreenshot("Captures/Locomotion/Dodge.png"); yield return null;
                while (player.IsDodging && (1 - player.DodgeNormalizedTime) * duration > .075f) yield return null;
                uint sequence = player.AttackSequence;
                player.TryAttack(false);
                Check(player.HasBufferedDodgeAttack && player.IsDodging && !player.IsAttacking,
                    "A fresh late dodge press is buffered without shortening the dodge");
                while (player.IsDodging) yield return null;
                Check(player.IsAttacking && player.AttackSequence == sequence + 1 && !player.HasBufferedDodgeAttack,
                    "Dodge completion consumes exactly one buffered attack");
                bool activeObserved = false, leakedMovementPose = false;
                while (player.IsAttacking)
                { if (player.Phase == AttackPhase.Active) { activeObserved = true; leakedMovementPose |= player.Animation.MovementAccentApplied; } yield return null; }
                Check(activeObserved && !leakedMovementPose, "Locomotion deformation never leaks into damaging attack frames");
                Check(settings.duration == duration && settings.distance == distance && settings.invulnerableStart == invStart && settings.invulnerableEnd == invEnd,
                    "Presentation and buffering preserve dodge duration, distance and invulnerability settings");
                player.Respawn(); Place(player, new Vector3(5, .04f, 29), Quaternion.identity); yield return .2f;
                player.TryDodge(right);
                while (player.IsDodging && (1 - player.DodgeNormalizedTime) * duration > .075f) yield return null;
                player.TryAttack(false); input.SetUIInputBlocked(true);
                Check(!player.HasBufferedDodgeAttack, "Opening UI clears a pending dodge follow-up");
                while (player.IsDodging) yield return null;
                Check(!player.IsAttacking, "A UI-canceled dodge buffer never starts an attack later");
                input.SetUIInputBlocked(false); yield return .65f;
                Check(trails.All(t => !t.emitting && t.positionCount == 0), "Pooled dodge ribbons stop emitting and clear on recycling");
                Check(feedback.VisualCapacity == 52 && feedback.ActiveVisuals == 0 && Time.timeScale == 1,
                    "Movement feedback returns the bounded pool and time scale to idle");
            }
            finally
            {
                if (wall) Object.Destroy(wall);
                drivingInput = false;
                if (testKeyboard != null && testKeyboard.added) InputSystem.RemoveDevice(testKeyboard);
                if (testMouse != null && testMouse.added) InputSystem.RemoveDevice(testMouse);
                testKeyboard = null; testMouse = null;
                if (originalKeyboard != null && originalKeyboard.added) originalKeyboard.MakeCurrent();
                if (originalMouse != null && originalMouse.added) originalMouse.MakeCurrent();
                input.SetUIInputBlocked(false); player.Respawn(); input.enabled = inputBefore; spawner.enabled = spawnBefore;
            }
            yield return .2f;
        }
    }
}
