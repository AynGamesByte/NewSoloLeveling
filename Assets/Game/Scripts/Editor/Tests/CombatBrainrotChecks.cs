using System;
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    // Uses the existing actual-Animator Play Mode harness and its cleanup/error reporting.
    public static partial class CombatPlayModeChecks
    {
        [MenuItem("Tools/Brainrots/Run Play Mode Checks")]
        public static void RunBrainrots()
        {
            if (EditorApplication.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Brainrot checks require a clean scene in Edit Mode.");
            EditorSceneManager.OpenScene("Assets/Game/Scenes/ForestTest.unity");
            SessionState.SetBool("CombatPrototype.Brainrots", true);
            SessionState.SetBool(Pending, true);
            EditorApplication.EnterPlaymode();
        }

        static IEnumerator BrainrotChecks()
        {
            yield return .2f;
            var input = Object.FindFirstObjectByType<PlayerController>();
            var player = input.GetComponent<CharacterCombat>();
            var spawner = Object.FindFirstObjectByType<BrainrotSpawner>();
            Check(spawner && spawner.zones.Length == 3 && spawner.zones.All(z => z.spawnPoints.Length > z.population),
                "Forest has more authored spawn points than its population cap");
            Check(spawner.zones[0].prefabs.Length == 9 && spawner.spawnInterval == 2 && spawner.populationReviewInterval == 30,
                "Forest uses Common pool with 2s global spawning and 30s population reviews");
            var prefabPaths = AssetDatabase.FindAssets("t:Prefab", new[] { BrainrotContentSetup.Prefabs });
            Check(prefabPaths.Length == 70, "All 70 imported characters have separate enemy prefabs");
            Check(prefabPaths.All(g => {
                var p = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g));
                var c = p.GetComponent<CharacterCombat>();
                return c && c.weapon && c.hitDetection.bladeBase && p.GetComponent<BrainrotEnemy>().balance &&
                    p.GetComponent<CombatAnimationController>().animator.runtimeAnimatorController &&
                    p.GetComponentInChildren<MeshRenderer>().sharedMaterial.mainTexture &&
                    !c.autoRespawn && !c.allowDeathblow;
            }), "Every prefab has atlas, animation, combat, balance and zone-managed lifecycle references");
            int first = spawner.SpawnedTotal;
            Check(first == 1 && spawner.QueuedCount == 11, "Startup creates one enemy and queues the remaining population");
            yield return .9f;
            Check(spawner.SpawnedTotal == first, "Startup does not instantiate a population burst inside two seconds");
            yield return 1.2f;
            Check(spawner.SpawnedTotal == first + 1, "The next queued enemy appears after its zone's two-second interval");
            spawner.enabled = false;
            input.enabled = false;
            foreach (var existing in Object.FindObjectsByType<BrainrotEnemy>(FindObjectsSortMode.None)) Object.Destroy(existing.gameObject);
            yield return null;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BrainrotContentSetup.Prefabs + "/Common/Tim Cheese.prefab");
            var enemyObject = Object.Instantiate(prefab, new Vector3(0, .04f, 1.7f), Quaternion.Euler(0,180,0));
            var brainrot = enemyObject.GetComponent<BrainrotEnemy>();
            var enemy = brainrot.Combat;
            var dummyWeapon = Object.Instantiate(player.weapon);
            var originalPlayerWeapon = player.weapon;
            var ui = Object.FindFirstObjectByType<CombatUI>();
            string progressionBefore = JsonUtility.ToJson(player.Progression);
            GameObject queueTest = null;
            bool cameraEnabled = input.cameraRig.enabled;
            Vector3 cameraPosition = input.cameraRig.transform.position;
            Quaternion cameraRotation = input.cameraRig.transform.rotation;
            try
            {
                brainrot.enabled = false;
                brainrot.ApplyLevel(1);
                float lowHP = enemy.Health.maximum;
                int lowXP = enemy.experienceReward;
                Check(lowHP < 60 && enemy.normalHitStaggerDuration > 0, "Level-one brainrot is fragile and ordinary hits interrupt it");
                brainrot.ApplyLevel(40);
                Check(enemy.Health.maximum > lowHP * 20 && enemy.experienceReward > lowXP && enemy.normalHitStaggerDuration == 0,
                    "Level40 scales health/reward and resists ordinary hit interruption");
                Reset(player, enemy);
                yield return .15f;
                Check(enemy.TryAttack(false), "Rig-free enemy starts its actual Animator attack");
                yield return .15f;
                var tap = new AttackDefinition { healthDamage = 1, postureDamage = 1 };
                enemy.ReceiveHit(player, tap, enemy.AimPoint);
                Check(enemy.IsAttacking && !enemy.IsStaggered, "High-level windup survives a normal hit");
                Reset(player, enemy); brainrot.ApplyLevel(1);
                yield return .15f;
                enemy.ReceiveHit(player, tap, enemy.AimPoint);
                Check(enemy.IsStaggered, "The same normal hit staggers a level-one brainrot");

                Reset(player, enemy); yield return .15f;
                float hp = player.Health.Current;
                Check(enemy.TryAttack(false), "Normal lean-and-lunge attack starts");
                while (enemy.IsAttacking && enemy.AttackNormalizedTime < .3f) yield return null;
                Check(player.Health.Current == hp, "Normal windup cannot damage the player");
                while (enemy.IsAttacking) yield return null;
                Check(Mathf.Approximately(hp - player.Health.Current, enemy.weapon.light.healthDamage),
                    "The lunge contacts once during its actual Animator active interval");

                Reset(player, enemy); enemy.attackSpeedMultiplier = 2; yield return .15f;
                hp = player.Health.Current;
                float started = Time.time;
                enemy.TryAttack(false);
                while (enemy.IsAttacking) yield return null;
                Check(Time.time - started < .8f && Mathf.Approximately(hp - player.Health.Current, enemy.weapon.light.healthDamage),
                    "Doubling attack playback keeps contact on the faster Animator timeline");
                enemy.attackSpeedMultiplier = 1;

                Reset(player, enemy); yield return .2f;
                hp = player.Health.Current;
                enemy.TryAttack(false);
                while (enemy.IsAttacking && enemy.AttackNormalizedTime < .32f) yield return null;
                player.SetGuard(true);
                float expires = Time.time + .7f;
                while (enemy.IsAttacking && Time.time < expires) yield return null;
                Check(player.Health.Current == hp && enemy.Posture.Current > 0 && !enemy.IsAttacking && player.LastResult == "DEFLECT!",
                    "Player can parry the lunge, damage enemy posture and interrupt the attack");
                player.SetGuard(false);

                brainrot.ApplyLevel(40); Reset(player, enemy); yield return .15f;
                enemy.Posture.Add(enemy.Posture.maximum);
                Check(enemy.Posture.IsBroken && !enemy.CanAct && player.FindDeathblowTarget() == null,
                    "Broken brainrot is stunned and cannot be instantly deathblown");
                hp = enemy.Health.Current;
                enemy.ReceiveHit(player, tap, enemy.AimPoint);
                Check(Mathf.Approximately(hp - enemy.Health.Current, 2 * player.WeaponDamageMultiplier) && enemy.LastResult == "CRITICAL",
                    "Hits during the break deal critical double damage");
                yield return 1.2f;
                Check(enemy.Posture.IsBroken, "Posture stun lasts beyond one second");
                yield return 1f;
                Check(!enemy.Posture.IsBroken && enemy.CanAct, "Posture stun recovers within three seconds");

                brainrot.ApplyLevel(1); Reset(player, enemy, 2.6f); yield return .15f;
                hp = player.Health.Current;
                var telegraph = enemy.GetComponent<BrainrotTelegraph>();
                Check(enemy.TryAttack(true), "Spinning lift-and-slam attack starts");
                while (enemy.IsAttacking && enemy.AttackNormalizedTime < .4f) yield return null;
                Check(telegraph.dangerArea.gameObject.activeSelf && Mathf.Approximately(telegraph.dangerArea.localScale.x, enemy.CurrentAreaRadius),
                    "Slam shows the full danger radius before impact");
                Check(enemy.transform.Find("Visual/Motion").localPosition.y > 2 && player.Health.Current == hp,
                    "Slam lifts the model while the grounded root and windup stay harmless");
                input.cameraRig.enabled = false;
                input.cameraRig.transform.SetPositionAndRotation(new Vector3(5.8f, 4.6f, -6.2f), Quaternion.LookRotation(new Vector3(0,1.4f,1.5f)-new Vector3(5.8f,4.6f,-6.2f)));
                ScreenCapture.CaptureScreenshot("Captures/Brainrots/Slam_Windup.png");
                yield return null;
                while (enemy.IsAttacking) yield return null;
                Check(Mathf.Approximately(hp - player.Health.Current, enemy.weapon.heavy.healthDamage),
                    "Slam deals one AoE hit at landing");
                Check(!telegraph.dangerArea.gameObject.activeSelf, "Danger area disappears after the attack");

                Reset(player, enemy, brainrot.balance.SlamRadiusAt(brainrot.level) + 1.2f); yield return .15f;
                hp = player.Health.Current; enemy.TryAttack(true);
                while (enemy.IsAttacking) yield return null;
                Check(player.Health.Current == hp, "Player outside the marked radius takes no slam damage");

                Reset(player, enemy, 2.6f); yield return .15f;
                hp = player.Health.Current; enemy.TryAttack(true);
                while (enemy.IsAttacking && enemy.AttackNormalizedTime < .6f) yield return null;
                Place(player, enemy.transform.position - Vector3.forward * (enemy.CurrentAreaRadius + 1), Quaternion.identity);
                while (enemy.IsAttacking) yield return null;
                Check(player.Health.Current == hp, "Leaving the danger area during windup avoids the slam");

                Reset(player, enemy, 5); brainrot.SetHome(enemy.transform.position); yield return .15f;
                brainrot.enabled = true;
                yield return .7f;
                Check(brainrot.Target == player && (brainrot.State == BrainrotState.Chase || brainrot.State == BrainrotState.Attack || brainrot.State == BrainrotState.Recovery),
                    "Nearby player triggers aggro and chase");
                Place(player, new Vector3(0,.04f,-30), Quaternion.identity);
                yield return .5f;
                Check(brainrot.State == BrainrotState.Returning && !brainrot.Target, "Escaping the aggro radius sends the enemy home");
                Place(player, brainrot.transform.position - Vector3.forward * 4, Quaternion.identity);
                yield return .6f;
                Check(brainrot.Target == player, "Returning enemy can re-aggro a player who approaches inside its home range");
                brainrot.enabled = false;
                Reset(player, enemy, 1.7f); yield return .15f;
                ui.enemy = enemy;
                yield return .25f;
                Check(ui.enemyStatus.text.Contains(brainrot.displayName) && ui.enemyStatus.text.Contains("LV 1"),
                    "Forest HUD follows a nearby brainrot and shows its name and level");
                player.weapon = dummyWeapon;
                dummyWeapon.light = new AttackDefinition { healthDamage = 9999, postureDamage = 1 };
                int expectedReward = enemy.experienceReward;
                enemy.ReceiveHit(player, dummyWeapon.light, enemy.AimPoint);
                long rewardAfter = player.Progression.Experience;
                Check(enemy.Health.IsDead && rewardAfter == expectedReward, "Defeating a brainrot grants its XP to the lethal player");
                enemy.ReceiveHit(player, dummyWeapon.light, enemy.AimPoint);
                Check(player.Progression.Experience == rewardAfter, "A defeated enemy cannot award XP twice");
                yield return 3.2f;
                Check(!enemyObject, "Defeated brainrot corpse is removed instead of self-respawning");
                var uninitialized = Object.Instantiate(prefab);
                try
                {
                    var defeated = uninitialized.GetComponent<BrainrotEnemy>();
                    defeated.Combat.Health.Damage(99999);
                    defeated.ApplyLevel(40);
                    Check(defeated.Combat.Health.IsDead, "Level initialization cannot revive an enemy defeated before Start");
                }
                finally { Object.Destroy(uninitialized); }

                // Real short-interval scheduling across two independent zones; no scene asset is mutated.
                queueTest = new GameObject("Temporary multi-zone checks");
                var zones = new BrainrotSpawnZone[2];
                var forestPoints = spawner.zones.SelectMany(z => z.spawnPoints).Distinct().ToArray();
                for (int i = 0; i < 2; i++)
                {
                    var go = new GameObject("Test zone " + i); go.transform.SetParent(queueTest.transform);
                    zones[i] = go.AddComponent<BrainrotSpawnZone>(); zones[i].prefabs = new[] { prefab.GetComponent<BrainrotEnemy>() };
                    zones[i].population = 2; zones[i].minimumPlayerDistance = 0; zones[i].maximumGroupSize = 1; zones[i].spawnActivationDistance = 0;
                    zones[i].spawnPoints = new[] { forestPoints[i * 8], forestPoints[i * 8 + 3], forestPoints[i * 8 + 5] };
                }
                var scheduler = queueTest.AddComponent<BrainrotSpawner>(); scheduler.zones = zones; scheduler.player = player;
                scheduler.startupPopulation = 0; scheduler.startupSpawnInterval = .2f; scheduler.spawnInterval = .2f; scheduler.populationReviewInterval = 1;
                yield return .08f;
                Check(scheduler.SpawnedTotal >= 1 && scheduler.SpawnedTotal <= 2 && zones.All(z => z.ActiveCount <= 1)
                    && scheduler.QueuedCount == 4 - scheduler.SpawnedTotal, "Each zone starts without consuming another zone's spawn interval");
                scheduler.ReconcilePopulation();
                Check(scheduler.QueuedCount == 4 - scheduler.SpawnedTotal, "Repeated reviews count queued requests and do not duplicate deficits");
                yield return .21f;
                Check(zones[0].ActiveCount == 2 && zones[1].ActiveCount == 2, "Both zones fill on their own intervals");
                yield return .65f;
                Check(zones[0].ActiveCount == 2 && zones[1].ActiveCount == 2 && scheduler.QueuedCount == 0,
                    "Independent zones retain their own population caps");
                var victim = zones[0].GetComponentInChildren<BrainrotEnemy>(); victim.Combat.Health.Damage(99999);
                Check(zones[0].ActiveCount == 1, "A defeated enemy immediately leaves its zone's living population count");
                scheduler.ReconcilePopulation();
                Check(scheduler.QueuedCount == 1, "Population review queues only the missing resident");
                yield return .5f;
                Check(zones[0].ActiveCount == 2 && zones[1].ActiveCount == 2,
                    "Replenishment restores the deficient zone without overfilling another zone");
                scheduler.enabled = false;
                Check(scheduler.QueuedCount == 0, "Disabling the scheduler clears pending requests");
            }
            finally
            {
                if (enemyObject) Object.Destroy(enemyObject);
                if (queueTest) Object.Destroy(queueTest);
                player.weapon = originalPlayerWeapon;
                JsonUtility.FromJsonOverwrite(progressionBefore, player.Progression);
                Object.Destroy(dummyWeapon);
                input.cameraRig.transform.SetPositionAndRotation(cameraPosition, cameraRotation);
                input.cameraRig.enabled = cameraEnabled;
                input.enabled = true;
                spawner.enabled = true;
            }
        }
    }
}
