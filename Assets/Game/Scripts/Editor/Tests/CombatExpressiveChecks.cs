using System;
using System.Collections;
using System.IO;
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
        [MenuItem("Tools/Combat/Check Guard, Landing, Size and Identity")]
        public static void RunExpressive()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (EditorApplication.isPlaying || scene.isDirty || scene.path != "Assets/Game/Scenes/ForestTest.unity")
                throw new InvalidOperationException("Open clean ForestTest in Edit Mode.");
            SessionState.SetBool("CombatPrototype.Expressive", true); SessionState.SetBool(Pending, true);
            EditorApplication.EnterPlaymode();
        }
        static IEnumerator ExpressiveChecks()
        {
            foreach (var checks in new[] { ExpressiveOnlyChecks(), CombatFlowChecks() })
            {
                try { while (checks.MoveNext()) yield return checks.Current; }
                finally { (checks as IDisposable)?.Dispose(); }
            }
        }
        static float PlayerFootHeight(CharacterCombat player)
            => player.Animation.animator.GetComponentsInChildren<Transform>(true)
                .Where(t => t.name == "LeftFoot" || t.name == "RightFoot").Min(t => t.position.y);

        static IEnumerator SizeContactChecks()
        {
            var input = Object.FindFirstObjectByType<PlayerController>(); var player = input.GetComponent<CharacterCombat>();
            var spawner = Object.FindFirstObjectByType<BrainrotSpawner>(); var switcher = player.GetComponent<WeaponSwitcher>();
            bool inputBefore = input.enabled, spawnBefore = spawner.enabled; float maximum = player.Health.maximum;
            int weaponBefore = switcher.CurrentIndex; GameObject actor = null;
            input.enabled = false; spawner.enabled = false;
            foreach (var ai in Object.FindObjectsByType<BrainrotEnemy>(FindObjectsSortMode.None)) Object.Destroy(ai.gameObject);
            player.Health.SetMaximum(2000); player.Health.Restore(); yield return .2f;
            try
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BrainrotContentSetup.Prefabs + "/Common/Pipi Kiwi.prefab");
                actor = Object.Instantiate(prefab); var ai = actor.GetComponent<BrainrotEnemy>(); ai.enabled = false; ai.corpseLifetime = 100;
                var enemy = ai.Combat;
                ai.ApplyLevel(1000);
                Check(Mathf.Abs(ai.VisualSizeMultiplier - 2) < .001f, "Levels beyond the growth curve remain capped at twice the original size");
                foreach (int level in new[] { 1, 100 })
                {
                    ai.ApplyLevel(level); enemy.outgoingDamageMultiplier = 1; enemy.outgoingPostureMultiplier = 0;
                    player.Respawn(); switcher.Select(0); yield return .1f;
                    Place(player, new Vector3(5, .04f, 29), Quaternion.identity);
                    Place(enemy, new Vector3(5, .04f, 29 + ai.MeleeDistance + .04f), Quaternion.Euler(0, 180, 0));
                    yield return .2f; float hp = player.Health.Current;
                    enemy.TryAttackVariant(0); while (enemy.IsAttacking) yield return null;
                    Check(player.Health.Current < hp, "Size " + ai.VisualSizeMultiplier + ": ordinary enemy strike reaches a player outside its full body capsule");
                    player.Respawn(); Place(player, new Vector3(5, .04f, 29), Quaternion.identity);
                    Place(enemy, new Vector3(5, .04f, 29 + ai.MeleeDistance + .04f), Quaternion.Euler(0, 180, 0));
                    yield return .2f; hp = enemy.Health.Current;
                    player.TryAttack(false); while (player.IsAttacking) yield return null;
                    Check(enemy.Health.Current < hp, "Size " + ai.VisualSizeMultiplier + ": normal player weapon hits the enlarged body without entering its capsule");
                    player.Respawn(); Place(player, new Vector3(5, .04f, 29), Quaternion.identity);
                    Place(enemy, new Vector3(5, .04f, 29 + ai.MeleeDistance + .04f), Quaternion.Euler(0, 180, 0));
                    yield return .15f; hp = player.Health.Current; enemy.TryAttack(true);
                    while (enemy.AttackNormalizedTime < .3f) yield return null;
                    var telegraph = enemy.GetComponent<BrainrotTelegraph>();
                    Check(Mathf.Abs(telegraph.dangerArea.localScale.x - enemy.CurrentAreaRadius) < .01f,
                        "Size " + ai.VisualSizeMultiplier + ": warning ring matches the actual enlarged AoE radius");
                    while (enemy.IsAttacking) yield return null;
                    Check(player.Health.Current < hp, "Size " + ai.VisualSizeMultiplier + ": AoE still reaches beyond the enlarged body clearance");
                    Check((player.transform.position - enemy.transform.position).magnitude >= enemy.GetComponent<CharacterController>().radius,
                        "Size " + ai.VisualSizeMultiplier + ": body collision keeps the player outside the enemy center");
                    if (level == 100) { ScreenCapture.CaptureScreenshot("Captures/ExpressiveCombat/Size_Maximum_Final.png"); yield return .1f; }
                }
            }
            finally
            {
                if (actor) Object.Destroy(actor); player.Respawn(); switcher.Select(weaponBefore);
                player.Health.SetMaximum(maximum); player.Health.Restore(); input.enabled = inputBefore; spawner.enabled = spawnBefore;
            }
        }

        static IEnumerator ExpressiveOnlyChecks()
        {
            Directory.CreateDirectory("Captures/ExpressiveCombat");
            var input = Object.FindFirstObjectByType<PlayerController>(); var player = input.GetComponent<CharacterCombat>();
            var switcher = player.GetComponent<WeaponSwitcher>(); var feedback = Object.FindFirstObjectByType<CombatFeedback>();
            var spawner = Object.FindFirstObjectByType<BrainrotSpawner>();
            bool inputBefore = input.enabled, spawnBefore = spawner.enabled, baseBefore = input.BaseSpeedModeEnabled;
            int weaponBefore = switcher.CurrentIndex; float maximum = player.Health.maximum;
            GameObject actor = null;
            spawner.enabled = false;
            foreach (var ai in Object.FindObjectsByType<BrainrotEnemy>(FindObjectsSortMode.None)) Object.Destroy(ai.gameObject);
            player.Respawn(); Place(player, new Vector3(5, .04f, 29), Quaternion.identity);
            originalKeyboard = Keyboard.current; originalMouse = Mouse.current;
            testKeyboard = InputSystem.AddDevice<Keyboard>("ExpressiveKeyboard"); testMouse = InputSystem.AddDevice<Mouse>("ExpressiveMouse");
            InputSystem.QueueStateEvent(testKeyboard, new KeyboardState()); InputSystem.QueueStateEvent(testMouse, new MouseState());
            drivingInput = true; input.enabled = true; player.Health.SetMaximum(2000); player.Health.Restore();
            try
            {
                yield return .25f;
                Check(!input.BaseSpeedModeEnabled, "Progressed run is the default movement mode");
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.W)); yield return .2f;
                Check(input.ActualPlanarVelocity.magnitude > input.runSpeed * .9f, "W alone moves at full run speed without Shift");
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.W, Key.T)); yield return .08f;
                Check(input.BaseSpeedModeEnabled && Mathf.Abs(input.ActualPlanarVelocity.magnitude - input.runSpeed) < .1f,
                    "A fresh T press switches to base running");
                yield return .1f;
                Check(input.BaseSpeedModeEnabled, "Holding T does not repeatedly toggle movement mode");
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.W)); yield return .05f;
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.W, Key.T)); yield return .08f;
                Check(!input.BaseSpeedModeEnabled && input.ActualPlanarVelocity.magnitude > input.runSpeed * .9f,
                    "A second fresh T press restores progressed running");
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState()); yield return .08f;
                Check(input.ActualPlanarVelocity.sqrMagnitude < .001f, "Default run still stops without inertia");

                var lower = player.Animation.animator.GetComponentsInChildren<Transform>(true).Single(t => t.name == "LowerTorso");
                float parentScale = lower.parent.lossyScale.y;
                for (int cycle = 0; cycle < 2; cycle++)
                {
                    player.Respawn(); Place(player, new Vector3(5, .04f, 29), Quaternion.identity); yield return .2f;
                    uint landing = input.LandingSequence; input.RequestJump(); float until = Time.time + 2;
                    while (input.LandingSequence == landing && Time.time < until) yield return null;
                    Check(input.LandingSequence > landing, "Jump cycle " + cycle + " reaches an actual landing");
                    float minimum = float.MaxValue; until = Time.time + .35f;
                    while (Time.time < until) { minimum = Mathf.Min(minimum, PlayerFootHeight(player) - player.transform.position.y); yield return null; }
                    Check(minimum > -.12f, "Scaled-rig landing compression keeps feet above the ground tolerance (parent scale " + parentScale + ")");
                    ScreenCapture.CaptureScreenshot("Captures/ExpressiveCombat/Landing_" + cycle + ".png");
                    player.TryDodge(Vector3.right); while (player.IsDodging) yield return null; yield return .3f;
                    Check(PlayerFootHeight(player) > player.transform.position.y - .1f && !player.IsDodging,
                        "Jump followed by dodge returns to a grounded idle pose without sinking");
                }
                Check(feedback.visualProfile.weaponAccents.Length == 8 && switcher.weapons.All(l => feedback.visualProfile.ForWeapon(l.weapon) != null),
                    "All eight existing weapons have editable presentation presets");
                Check(feedback.visualProfile.weaponAccents.Select(a => a.arcShape).Distinct().Count() >= 5,
                    "Weapon accents distinguish narrow thrusts, compact strikes and broad cuts");
                for (int w = 0; w < switcher.weapons.Length; w++)
                for (int phase = 0; phase < 3; phase++)
                {
                    player.SetGuard(false); player.Respawn(); Place(player, new Vector3(5, .04f, 29), Quaternion.identity);
                    switcher.Select(w); yield return .08f;
                    player.TryAttack(false);
                    float time = phase == 0 ? 0 : phase == 1 ? (player.CurrentAttack.activeStart + player.CurrentAttack.activeEnd) * .5f
                        : (player.CurrentAttack.activeEnd + player.CurrentAttack.comboAcceptFrom) * .5f;
                    while (player.IsAttacking && player.AttackNormalizedTime < time) yield return null;
                    uint cancellation = player.GuardCancelSequence;
                    player.SetGuard(true);
                    Check(!player.IsAttacking && player.IsGuarding && player.GuardCancelSequence == cancellation + 1
                        && player.Animation.animator.GetCurrentAnimatorStateInfo(0).IsName("Guard") && !player.Animation.animator.IsInTransition(0),
                        switcher.CurrentName + ": immediate guard cancels attack phase " + phase + " without an animation transition");
                    Check(!player.HasBufferedAttack && !player.HasBufferedDodgeAttack && !player.Animation.TryAttackTime(out _),
                        switcher.CurrentName + ": canceled swing cannot keep an attack sample or queued follow-up");
                    player.SetGuard(false);
                }
                player.Respawn(); yield return .15f;
                InputSystem.QueueStateEvent(testMouse, new MouseState().WithButton(MouseButton.Right)); yield return .65f;
                Check(player.IsGuarding && !player.DeflectReady, "Held guard never continually rearms the parry window");
                InputSystem.QueueStateEvent(testMouse, new MouseState()); yield return .2f;

                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BrainrotContentSetup.Prefabs + "/Common/Pipi Kiwi.prefab");
                actor = Object.Instantiate(prefab, new Vector3(5, .04f, 30.7f), Quaternion.Euler(0, 180, 0));
                var brainrot = actor.GetComponent<BrainrotEnemy>(); brainrot.enabled = false; brainrot.corpseLifetime = 100;
                var enemy = brainrot.Combat; enemy.experienceReward = 0;
                var model = actor.transform.Find("Visual/Motion/Impact/Model");
                brainrot.ApplyLevel(1); enemy.Animation.animator.Update(0); Physics.SyncTransforms();
                Vector3 smallScale = model.localScale; float foot = model.GetComponentsInChildren<Renderer>(true).Min(r => r.bounds.min.y);
                Check(Mathf.Abs(brainrot.VisualSizeMultiplier - 1.25f) < .001f, "Level-one brainrot is 1.25 times its original authored size");
                float last = 1.25f; bool monotonic = true;
                foreach (int level in new[] { 10, 25, 50, 100, 300 })
                { brainrot.ApplyLevel(level); monotonic &= brainrot.VisualSizeMultiplier >= last && brainrot.VisualSizeMultiplier <= 2; last = brainrot.VisualSizeMultiplier; }
                Check(monotonic && Mathf.Abs(last - 2) < .001f, "Level size grows monotonically and caps at twice the original size");
                Check(Vector3.Distance(model.localScale, smallScale * (2f / 1.25f)) < .01f, "The two-times cap is relative to the original, not the already enlarged baseline");
                Vector3 maximumScale = model.localScale; brainrot.ApplyLevel(300); Physics.SyncTransforms();
                Check(Vector3.Distance(model.localScale, maximumScale) < .001f, "Repeated level initialization cannot compound enemy scale");
                Check(Mathf.Abs(model.GetComponentsInChildren<Renderer>(true).Min(r => r.bounds.min.y) - foot) < .08f,
                    "Growing the model preserves its authored foot plane");
                enemy.outgoingDamageMultiplier = 1; enemy.outgoingPostureMultiplier = 0;
                player.Respawn(); Place(player, new Vector3(5, .04f, 29), Quaternion.identity);
                Place(enemy, new Vector3(5, .04f, 29 + brainrot.MeleeDistance), Quaternion.Euler(0, 180, 0));
                switcher.Select(0); yield return .2f;
                float hp = player.Health.Current; enemy.TryAttackVariant(0);
                while (enemy.IsAttacking) yield return null;
                Check(player.Health.Current < hp, "A maximum-size enemy's ordinary grounded attack can still hit the player");
                player.Respawn(); Place(player, new Vector3(5, .04f, 29), Quaternion.identity); yield return .15f;
                hp = enemy.Health.Current; player.TryAttack(false); while (player.IsAttacking) yield return null;
                Check(enemy.Health.Current < hp, "The player can hit a maximum-size enemy with the existing weapon contact geometry");
                ScreenCapture.CaptureScreenshot("Captures/ExpressiveCombat/Size_Maximum.png"); yield return null;

                brainrot.ApplyLevel(1); player.Respawn(); Place(player, new Vector3(5, .04f, 29), Quaternion.identity);
                Place(enemy, new Vector3(5, .04f, 30.7f), Quaternion.Euler(0, 180, 0)); yield return .2f;
                int avoided = feedback.DodgeAvoidanceCount; hp = player.Health.Current; player.TryDodge(Vector3.right);
                while (player.IsDodging && player.DodgeNormalizedTime < player.weapon.dodge.invulnerableStart + .02f) yield return null;
                var harmless = new AttackDefinition { healthDamage = 1, postureDamage = 0 };
                player.ReceiveHit(enemy, harmless, player.AimPoint); player.ReceiveHit(enemy, harmless, player.AimPoint);
                Check(feedback.DodgeAvoidanceCount == avoided + 1 && player.Health.Current == hp,
                    "Actual hostile contact during invulnerability awards one visual evade accent per dodge");
                ScreenCapture.CaptureScreenshot("Captures/ExpressiveCombat/Evade.png");
                while (player.IsDodging) yield return null;
                player.Respawn(); Place(player, new Vector3(5, .04f, 29), Quaternion.identity);
                Place(enemy, new Vector3(5, .04f, 30.7f), Quaternion.Euler(0, 180, 0)); yield return .2f;
                int cues = feedback.ThreatCueCount; enemy.TryAttackVariant(1); while (enemy.IsAttacking) yield return null;
                Check(feedback.ThreatCueCount == cues + 1, "An actual approaching strike emits one readable preparation glint");
                player.Respawn(); Place(player, new Vector3(5, .04f, 29), Quaternion.identity); yield return .2f;
                int cuts = feedback.GroundCutCount; player.TryAttack(true); while (player.IsAttacking) yield return null;
                Check(feedback.GroundCutCount == cuts + 1, "A grounded heavy swing emits purchased foliage and a short ground mark");
                yield return .6f;
                Check(Time.timeScale == 1 && feedback.ActiveVisuals == 0, "New readability accents leave time and the fixed pool idle");
            }
            finally
            {
                if (actor) Object.Destroy(actor); drivingInput = false;
                if (testKeyboard != null && testKeyboard.added) InputSystem.RemoveDevice(testKeyboard);
                if (testMouse != null && testMouse.added) InputSystem.RemoveDevice(testMouse);
                testKeyboard = null; testMouse = null;
                if (originalKeyboard != null && originalKeyboard.added) originalKeyboard.MakeCurrent();
                if (originalMouse != null && originalMouse.added) originalMouse.MakeCurrent();
                player.SetGuard(false); player.Respawn(); switcher.Select(weaponBefore);
                player.Health.SetMaximum(maximum); player.Health.Restore();
                if (input.BaseSpeedModeEnabled != baseBefore) input.ToggleBaseSpeedMode();
                input.enabled = inputBefore; spawner.enabled = spawnBefore;
            }
            yield return .2f;
        }
    }
}
