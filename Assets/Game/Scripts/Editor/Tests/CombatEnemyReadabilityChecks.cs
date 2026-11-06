using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static partial class CombatPlayModeChecks
    {
        [MenuItem("Tools/Combat/Check Enemy Readability And Jumpable Slam")]
        public static void RunEnemyReadability()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (EditorApplication.isPlaying || scene.isDirty || scene.path != "Assets/Game/Scenes/ForestTest.unity")
                throw new InvalidOperationException("Open clean ForestTest in Edit Mode.");
            SessionState.SetBool("CombatPrototype.EnemyReadability", true); SessionState.SetBool(Pending, true);
            EditorApplication.EnterPlaymode();
        }
        static IEnumerator EnemyReadabilityChecks()
        {
            System.IO.Directory.CreateDirectory("Captures/EnemyReadability");
            var input = Object.FindFirstObjectByType<PlayerController>(); var player = input.GetComponent<CharacterCombat>();
            var spawner = Object.FindFirstObjectByType<BrainrotSpawner>(); var feedback = Object.FindFirstObjectByType<CombatFeedback>();
            var camera = input.cameraRig; var lens = camera.GetComponent<Camera>();
            bool inputBefore = input.enabled, spawnBefore = spawner.enabled;
            var randomBefore = UnityEngine.Random.state;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BrainrotContentSetup.Prefabs + "/Common/Pipi Kiwi.prefab").GetComponent<BrainrotEnemy>();
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var pitchField = typeof(CameraController).GetField("pitch", flags); var yawField = typeof(CameraController).GetField("yaw", flags);
            object pitchBefore = pitchField.GetValue(camera), yawBefore = yawField.GetValue(camera);
            var move = typeof(PlayerController).GetMethod("Move", flags); var late = typeof(PlayerController).GetMethod("LateUpdate", flags);
            BrainrotEnemy actor = null; GameObject fixture = null;
            input.enabled = spawner.enabled = false;
            originalMouse = Mouse.current; testMouse = InputSystem.AddDevice<Mouse>("Readability Mouse"); testMouse.MakeCurrent();
            // Focus/cursor acquisition can leave a large physical mouse delta before
            // the fixture's synthetic mouse is installed. Test the standard gameplay view.
            pitchField.SetValue(camera, 19f); yawField.SetValue(camera, 0f);
            foreach (var old in Object.FindObjectsByType<BrainrotEnemy>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.Destroy(old.gameObject);
            player.Respawn(); yield return .15f;
            try
            {
                Check(spawner.zones.Sum(z => z.population) == 24 && spawner.zones.SelectMany(z => z.spawnPoints).Distinct().Count() == 32,
                    "Twenty-four planned forest residents and thirty-two authored points are preserved");
                Check(spawner.zones.All(z => z.maximumGroupSize == 1 && z.pairChance == 0 && z.tripleChance == 0
                    && z.spawnPoints.All(p => z.GetPlannedGroupSize(p) <= 1)), "Every production encounter is a single brainrot");
                fixture = new GameObject("Temporary single-point checks"); var zone = fixture.AddComponent<BrainrotSpawnZone>();
                zone.prefabs = new[] { prefab }; zone.population = 3; zone.maximumGroupSize = 1; zone.spawnActivationDistance = 0; zone.minimumPlayerDistance = 0;
                zone.minimumLevel = zone.maximumLevel = 1;
                zone.spawnPoints = new[] { new Vector3(5, .06f, 33), new Vector3(-3, .06f, 47), new Vector3(13, .06f, 68) }
                    .Select(p => { var t = new GameObject("Point").transform; t.SetParent(fixture.transform); t.position = p; return t; }).ToArray();
                for (int i = 0; i < 3; i++) { Check(zone.TrySpawn(player, out var one), "Actual single spawn " + i); one.enabled = false; }
                Check(zone.GetComponentsInChildren<BrainrotEnemy>().Select(a => zone.GetResidentPoint(a)).Distinct().Count() == 3,
                    "Actual residents use different points without pairs or triples");
                Object.Destroy(fixture); fixture = null; yield return .1f;
                actor = Object.Instantiate(prefab); actor.enabled = false;
                var enemy = actor.Combat; var motion = actor.transform.Find("Visual/Motion"); var telegraph = actor.GetComponent<BrainrotTelegraph>();
                var balance = actor.balance;
                Check(balance.SlamRadiusAt(1) == 5 && balance.SlamRadiusAt(50) > 6 && balance.SlamRadiusAt(100) == 8
                    && balance.SlamRadiusAt(int.MaxValue) == 8, "Ground slam radius grows from5 to8 with a finite cap");
                var allPrefabs = AssetDatabase.FindAssets("t:Prefab", new[] { BrainrotContentSetup.Prefabs })
                    .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)).GetComponent<BrainrotEnemy>()).ToArray();
                Check(allPrefabs.Length == 70 && allPrefabs.All(a => a.seriesChance == .65f), "Seventy enemies have the higher series probability");
                foreach (BrainrotCombatStyle style in Enum.GetValues(typeof(BrainrotCombatStyle)))
                { actor.combatStyle = style; Check(actor.EffectiveSeriesChance >= .51f && actor.EffectiveSeriesChance <= .76f, "Frequent but bounded series for " + style); }
                Action<float, int> reset = (distance, level) =>
                {
                    player.Respawn(); enemy.Respawn(); actor.ApplyLevel(level);
                    Place(enemy, new Vector3(5, .06f, 35), Quaternion.Euler(0, 180, 0));
                    Place(player, new Vector3(5, .04f, 35 - distance), Quaternion.identity); actor.SetHome(enemy.transform.position);
                };
                foreach (int level in new[] { 1, 100 })
                for (int variant = 0; variant < 4; variant++)
                {
                    reset(2.15f, level); yield return .12f;
                    float hp = player.Health.Current;
                    Check(enemy.TryAttackVariant(variant), "Readable normal attack starts " + level + "/" + variant);
                    while (enemy.IsAttacking && enemy.AttackNormalizedTime < .28f) yield return null;
                    if (variant == 1 && level == 1)
                    { ScreenCapture.CaptureScreenshot("Captures/EnemyReadability/Side_Preparation.png"); yield return null; }
                    while (enemy.IsAttacking) yield return null;
                    Check(player.Health.Current < hp, "Exaggerated clip retains actual contact " + level + "/" + variant);
                }

                reset(4.5f, 1); yield return .5f;
                float baseFov = lens.fieldOfView, insidePeak = 0, insideHp = player.Health.Current;
                int count = feedback.SlamCameraCount; Quaternion basis = camera.LookRotation;
                Check(enemy.TryAttack(true) && enemy.HasAttackArmor, "Larger slam starts with uninterruptible armor");
                while (enemy.AttackNormalizedTime < .4f) yield return null;
                Check(Mathf.Abs(telegraph.dangerArea.localScale.x - enemy.CurrentAreaRadius) < .01f && enemy.CurrentAreaRadius == 5,
                    "Visible base ring matches the actual five-metre damaging radius");
                enemy.ReceiveHit(player, new AttackDefinition { healthDamage = 1, postureDamage = 0 }, enemy.AimPoint);
                enemy.Interrupt(.4f, true);
                Check(enemy.HasAttackArmor && enemy.IsAttacking && !actor.GetComponent<BrainrotKnockback>().IsActive,
                    "Damage and forced interruption still cannot cancel or push the AoE");
                while (enemy.AttackNormalizedTime < .54f) yield return null;
                Check(motion.localPosition.y > 2.5f && insideHp == player.Health.Current, "Slam visibly holds at the top before releasing damage");
                ScreenCapture.CaptureScreenshot("Captures/EnemyReadability/Slam_Hold.png"); yield return null;
                var modelBounds = actor.GetComponentsInChildren<Renderer>().Where(r => r is MeshRenderer || r is SkinnedMeshRenderer)
                    .Where(r => r.transform.IsChildOf(actor.transform.Find("Visual/Motion/Impact/Model"))).Select(r => r.bounds).ToArray();
                if (modelBounds.Length > 0)
                {
                    var bounds = modelBounds[0]; foreach (var item in modelBounds) bounds.Encapsulate(item);
                    float viewTop = lens.WorldToViewportPoint(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z)).y;
                    Check(viewTop < 1, "The held baseline enemy silhouette remains below the top of the gameplay view (viewport="
                        + viewTop + ", top=" + bounds.max.y + ", camera=" + camera.transform.position + ", FOV=" + lens.fieldOfView + ")");
                }
                bool captured = false;
                while (enemy.IsAttacking)
                {
                    insidePeak = Mathf.Max(insidePeak, Mathf.Abs(lens.fieldOfView - baseFov));
                    if (!captured && player.Health.Current < insideHp)
                    { ScreenCapture.CaptureScreenshot("Captures/EnemyReadability/Slam_Contact.png"); captured = true; }
                    yield return null;
                }
                Check(player.Health.Current < insideHp && feedback.SlamCameraCount == count + 1 && feedback.LastSlamCameraInside,
                    "Grounded player inside the larger ring takes one landing with one strong camera event");
                Check(insidePeak > 2 && feedback.LastSlamCameraStrength > .95f, "Inside AoE produces a strong actual camera punch");
                Check(Quaternion.Angle(basis, camera.LookRotation) < .02f, "Slam camera leaves the movement/orbit input basis unchanged");
                CombatFeedback.Slam(enemy.transform.position, 5, enemy);
                Check(feedback.SlamCameraCount == count + 1, "Repeated callbacks for the same attack do not stack landing impulses");

                reset(6, 1); yield return .6f;
                float outsideHp = player.Health.Current, outsidePeak = 0; baseFov = lens.fieldOfView; count = feedback.SlamCameraCount;
                enemy.TryAttack(true);
                while (enemy.IsAttacking) { outsidePeak = Mathf.Max(outsidePeak, Mathf.Abs(lens.fieldOfView - baseFov)); yield return null; }
                Check(player.Health.Current == outsideHp && feedback.SlamCameraCount == count + 1 && !feedback.LastSlamCameraInside,
                    "Escaping the ring avoids damage but retains a nearby landing camera event");
                Check(outsidePeak > .5f && insidePeak > outsidePeak * 1.5f && feedback.LastSlamCameraStrength > .25f,
                    "Nearby outside camera response is visible and distinctly weaker than inside");
                Check(Time.timeScale == 1, "A missed ground pulse does not add hitstop");

                reset(3.5f, 1); yield return .5f;
                float jumpHp = player.Health.Current; bool jumped = false; count = feedback.SlamCameraCount;
                enemy.TryAttack(true);
                while (enemy.IsAttacking)
                {
                    if (!jumped && enemy.AttackNormalizedTime >= .56f) { input.RequestJump(); jumped = true; }
                    move.Invoke(input, new object[] { Vector3.zero, false }); late.Invoke(input, null);
                    yield return null;
                }
                Check(jumped && player.Health.Current == jumpHp && input.Grounded,
                    "A correctly timed real jump clears the pulse and landing later inside the ring causes no delayed damage");
                Check(feedback.SlamCameraCount == count + 1 && feedback.LastSlamCameraInside && feedback.LastSlamCameraStrength > .95f,
                    "A successful jump inside the ring still feels the full landing camera impact");

                reset(3.5f, 1); yield return .4f;
                jumpHp = player.Health.Current; jumped = false; enemy.TryAttack(true);
                while (enemy.IsAttacking)
                {
                    if (!jumped && enemy.AttackNormalizedTime >= .69f) { input.RequestJump(); jumped = true; }
                    move.Invoke(input, new object[] { Vector3.zero, false }); late.Invoke(input, null);
                    yield return null;
                }
                Check(player.Health.Current < jumpHp, "Jumping too late does not grant blanket airborne invulnerability");

                reset(7, 100); yield return .4f;
                float highHp = player.Health.Current; enemy.TryAttack(true);
                while (enemy.AttackNormalizedTime < .3f) yield return null;
                Check(enemy.CurrentAreaRadius == 8 && Mathf.Abs(telegraph.dangerArea.localScale.x - 8) < .01f,
                    "High-level slam has an eight-metre ring matching its real collision");
                while (enemy.IsAttacking) yield return null;
                Check(player.Health.Current < highHp, "The high-level ground pulse reaches beyond the old base radius");
                Place(player, enemy.transform.position + Vector3.back * 25, Quaternion.identity); yield return .6f;
                count = feedback.SlamCameraCount; CombatFeedback.Slam(enemy.transform.position, 8);
                Check(feedback.SlamCameraCount == count && feedback.LastSlamCameraStrength == 0, "Distant forest slams do not shake an unrelated camera");

                reset(2.15f, 20); actor.seriesChance = 1; actor.slamChance = actor.aerialChance = 0; actor.coordinateGroup = false;
                actor.attackInterval = new Vector2(.1f, .1f); actor.initialAttackDelay = new Vector2(.05f, .05f); actor.wanderRadius = 0;
                actor.enabled = true; bool second = false, recovery = false; uint sequence = enemy.AttackSequence;
                float until = Time.time + 6;
                while (Time.time < until)
                {
                    second |= actor.SeriesStep == 2;
                    if (second && actor.SeriesRecoveryUntil > Time.time) { recovery = true; break; }
                    yield return null;
                }
                Check(second && recovery && enemy.AttackSequence >= sequence + 2, "Live AI performs a two-hit series and then a distinct end recovery");
                actor.enabled = false;
            }
            finally
            {
                if (actor) Object.Destroy(actor.gameObject); if (fixture) Object.Destroy(fixture);
                pitchField.SetValue(camera, pitchBefore); yawField.SetValue(camera, yawBefore);
                player.Respawn(); input.enabled = inputBefore; spawner.enabled = spawnBefore; UnityEngine.Random.state = randomBefore;
            }
            yield return .1f;
        }
    }
}
