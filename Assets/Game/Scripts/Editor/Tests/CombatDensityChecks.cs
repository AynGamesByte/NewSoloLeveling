using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static partial class CombatPlayModeChecks
    {
        [MenuItem("Tools/Combat/Check Nearby Groups And Recoil")]
        public static void RunDensity()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (EditorApplication.isPlaying || scene.isDirty || scene.path != "Assets/Game/Scenes/ForestTest.unity")
                throw new InvalidOperationException("Open clean ForestTest in Edit Mode.");
            SessionState.SetBool("CombatPrototype.Density", true); SessionState.SetBool(Pending, true);
            EditorApplication.EnterPlaymode();
        }

        static IEnumerator DensityChecks()
        {
            System.IO.Directory.CreateDirectory("Captures/NearbyGroups");
            var input = Object.FindFirstObjectByType<PlayerController>();
            var player = input.GetComponent<CharacterCombat>();
            var original = Object.FindFirstObjectByType<BrainrotSpawner>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BrainrotContentSetup.Prefabs + "/Common/Pipi Kiwi.prefab").GetComponent<BrainrotEnemy>();
            bool inputBefore = input.enabled, spawnBefore = original.enabled;
            var randomBefore = UnityEngine.Random.state;
            GameObject fixture = null, wall = null, ledge = null;
            BrainrotEnemy enemy = null;
            input.enabled = false; original.enabled = false;
            foreach (var old in Object.FindObjectsByType<BrainrotEnemy>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.Destroy(old.gameObject);
            player.Respawn(); Place(player, new Vector3(0, .06f, -3), Quaternion.identity); yield return .2f;
            try
            {
                Check(original.zones.Length == 3 && original.zones.Sum(z => z.population) == 24
                    && original.zones.SelectMany(z => z.spawnPoints).Distinct().Count() == 32,
                    "Forest doubles its planned population to24 while retaining32 authored points");
                Check(original.zones.All(z => z.maximumGroupSize == 1 && z.pairChance == 0 && z.tripleChance == 0 && z.spawnActivationDistance == 65)
                    && original.zones.Last().EmpoweredQuota == 4, "Groups and nearby activation retain the hybrid empowered proportion");
                var authored = AssetDatabase.FindAssets("t:Prefab", new[] { BrainrotContentSetup.Prefabs })
                    .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
                Check(authored.Length == 70 && authored.All(a => a.GetComponent<BrainrotEnemy>().attackDistance == 2.15f
                    && a.GetComponent<BrainrotKnockback>().distance == 1.8f && a.GetComponent<BrainrotKnockback>().settleDuration == .16f),
                    "Seventy authored enemies use wider spacing and stronger bounded recoil");

                fixture = new GameObject("Temporary nearby group checks");
                var zone = fixture.AddComponent<BrainrotSpawnZone>();
                zone.population = 9; zone.prefabs = new[] { prefab }; zone.maximumGroupSize = 3;
                zone.pairChance = 0; zone.tripleChance = 1; zone.groupSpacing = 3; zone.spawnActivationDistance = 65;
                zone.spawnPoints = new Vector3[] { new Vector3(5, .06f, 33), new Vector3(-3, .06f, 47), new Vector3(-6, .06f, 114) }
                    .Select((p, i) => { var go = new GameObject("Point " + i); go.transform.SetParent(fixture.transform); go.transform.position = p; return go.transform; }).ToArray();
                Check(zone.PlannedPopulation == 9 && zone.spawnPoints.All(p => zone.GetPlannedGroupSize(p) == 3),
                    "One authored point can reserve a stable three-enemy encounter");
                Check(zone.NearbyVacancyCount(player) == 6, "Distant encounter slots remain uninstantiated");
                for (int i = 0; i < 6; i++)
                {
                    Check(zone.TrySpawn(player, out var actor), "Safe nearby grouped spawn " + i);
                    actor.wanderRadius = 0;
                    if (i == 0) Check(zone.GetResidentPoint(actor) == zone.spawnPoints[0], "Initial fill chooses the nearest encounter first");
                }
                Check(!zone.TrySpawn(player, out _) && zone.ActiveCount == 6 && zone.AwakeCount == 6,
                    "Nearby fill stops before the far encounter rather than filling the entire forest");
                var residents = zone.GetComponentsInChildren<BrainrotEnemy>();
                Check(residents.GroupBy(a => zone.GetResidentPoint(a)).All(g => g.Count() == 3),
                    "Two separate points contain actual triples");
                Check(residents.All(a => residents.All(b => a == b || Vector3.Distance(a.transform.position, b.transform.position)
                    > a.GetComponent<CharacterController>().radius + b.GetComponent<CharacterController>().radius)),
                    "Group members occupy separate capsule-safe offsets");
                foreach (var resident in residents) resident.detectionRadius = 1;
                Place(player, new Vector3(3, .04f, 24), Quaternion.identity); yield return .35f;
                ScreenCapture.CaptureScreenshot("Captures/NearbyGroups/Triple.png"); yield return .1f;
                Place(player, new Vector3(0, .06f, -3), Quaternion.identity);
                yield return .15f;
                var snapshot = residents[0]; snapshot.Combat.Health.Damage(3);
                float savedHp = snapshot.Combat.Health.Current; int savedLevel = snapshot.SpawnLevel, savedId = snapshot.GetInstanceID();
                Place(player, new Vector3(0, .06f, -100), Quaternion.identity);
                zone.RefreshSimulationInterest(player, 75, 100);
                Check(zone.ActiveCount == 6 && zone.SleepingCount == 6 && zone.AwakeCount == 0
                    && residents.All(a => !a.gameObject.activeInHierarchy), "Far idle residents sleep as whole objects without releasing population slots");
                Place(player, new Vector3(0, .06f, -3), Quaternion.identity);
                zone.RefreshSimulationInterest(player, 75, 100); yield return .1f;
                Check(zone.AwakeCount == 6 && snapshot.GetInstanceID() == savedId && snapshot.Combat.Health.Current == savedHp
                    && snapshot.SpawnLevel == savedLevel, "Waking reuses the same damaged enemy and frozen spawn level");
                typeof(BrainrotEnemy).GetField("target", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(snapshot, player);
                snapshot.SetSimulationSuspended(true);
                Check(!snapshot.SimulationSuspended && snapshot.gameObject.activeInHierarchy, "A combat target prevents streaming from suspending an engaged enemy");
                Object.Destroy(fixture); fixture = null; yield return .1f;

                fixture = new GameObject("Temporary scheduler checks");
                zone = fixture.AddComponent<BrainrotSpawnZone>(); zone.prefabs = new[] { prefab }; zone.population = 3;
                zone.maximumGroupSize = 3; zone.tripleChance = 1; zone.pairChance = 0; zone.spawnActivationDistance = 65;
                var point = new GameObject("Scheduler point").transform; point.SetParent(fixture.transform); point.position = new Vector3(5, .06f, 33);
                zone.spawnPoints = new[] { point };
                var scheduler = fixture.AddComponent<BrainrotSpawner>(); scheduler.player = player; scheduler.zones = new[] { zone };
                scheduler.startupPopulation = 3; scheduler.startupSpawnInterval = .2f; scheduler.spawnInterval = 2;
                scheduler.populationReviewInterval = 30; scheduler.interestReviewInterval = .1f;
                yield return .06f;
                Check(scheduler.SpawnedTotal == 1 && scheduler.QueuedCount == 2, "Startup creates one enemy per tick with a short warmup queue");
                scheduler.ReconcilePopulation(); scheduler.ReconcilePopulation();
                Check(scheduler.QueuedCount == 2, "Repeated reviews count pending reservations without duplicating requests");
                yield return .5f;
                Check(scheduler.SpawnedTotal == 3 && zone.ActiveCount == 3 && scheduler.QueuedCount == 0,
                    "Nearby startup fills the group without waiting30 seconds");
                var victim = zone.GetComponentInChildren<BrainrotEnemy>(); victim.Combat.Health.Damage(999999);
                yield return .35f;
                Check(zone.ActiveCount == 2 && scheduler.QueuedCount == 0, "One-second interest checks do not turn kills into instant respawns");
                scheduler.ReconcilePopulation();
                Check(scheduler.QueuedCount == 1, "Regular population review queues the natural vacancy");
                Place(player, new Vector3(0, .06f, -100), Quaternion.identity); yield return 2.1f;
                Check(scheduler.SpawnedTotal == 3 && scheduler.QueuedCount == 0,
                    "Moving away drops obsolete spawn requests without instantiating far enemies");
                Place(player, new Vector3(0, .06f, -3), Quaternion.identity);
                scheduler.ReconcilePopulation(); yield return 2.1f;
                Check(zone.ActiveCount == 3 && scheduler.SpawnedTotal == 4, "Regular staggered refill still replaces a defeated resident");
                Object.Destroy(fixture); fixture = null; yield return .1f;

                enemy = Object.Instantiate(prefab); enemy.InitializeSpawn(20, false, 1); enemy.wanderRadius = 0;
                Place(player, new Vector3(5, .04f, 29), Quaternion.identity);
                Place(enemy.Combat, new Vector3(5, .06f, 32), Quaternion.Euler(0, 180, 0)); enemy.SetHome(enemy.transform.position);
                yield return .15f;
                typeof(BrainrotEnemy).GetField("nextAttack", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(enemy, Time.time + 100);
                Vector3 before = enemy.transform.position;
                enemy.Combat.ReceiveHit(player, new AttackDefinition { healthDamage = 1, postureDamage = 0 }, enemy.Combat.AimPoint);
                var recoil = enemy.GetComponent<BrainrotKnockback>();
                Check(recoil.IsActive, "Confirmed damage immediately begins physical recoil");
                float pushed = 0, recoilUntil = Time.time + .6f;
                bool noRecoilAttack = true;
                while (recoil.IsActive && Time.time < recoilUntil)
                {
                    pushed = Mathf.Max(pushed, Vector3.Dot(enemy.transform.position - before, Vector3.forward));
                    noRecoilAttack &= !enemy.Combat.IsAttacking;
                    yield return null;
                }
                pushed = Mathf.Max(pushed, Vector3.Dot(enemy.transform.position - before, Vector3.forward));
                Check(noRecoilAttack && pushed > .65f && pushed <= recoil.maximumDistance + .05f,
                    "Confirmed damage creates a visible push and a brief settle despite active chase (actual=" + pushed + ")");
                yield return .12f;
                Check(!recoil.IsActive && enemy.Target == player, "Enemy resumes the same fight after the brief recoil");
                enemy.enabled = false; enemy.Combat.Respawn();
                Place(enemy.Combat, new Vector3(5, .06f, 32), Quaternion.identity); yield return .1f;
                var capsule = enemy.GetComponent<CharacterController>();
                wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.layer = 10;
                wall.transform.position = enemy.transform.position + new Vector3(0, 1, capsule.radius + .45f);
                wall.transform.localScale = new Vector3(4, 3, .2f); Physics.SyncTransforms();
                recoil.Kick(Vector3.forward, 2); yield return .3f;
                Check(capsule.bounds.max.z <= wall.GetComponent<Collider>().bounds.min.z + .08f, "Stronger recoil still stops at walls");
                Object.Destroy(wall); wall = null; yield return null;
                ledge = GameObject.CreatePrimitive(PrimitiveType.Cube); ledge.layer = 10;
                ledge.transform.position = new Vector3(1000, -.5f, 0); ledge.transform.localScale = new Vector3(2, 1, 3);
                Place(enemy.Combat, new Vector3(1000.4f, .04f, 0), Quaternion.identity); Physics.SyncTransforms();
                recoil.Kick(Vector3.right, 2); yield return .3f;
                Check(enemy.transform.position.x < 1000.85f && !recoil.IsActive, "Stronger recoil stops before an unsupported ledge");
                Object.Destroy(ledge); ledge = null;
                Place(enemy.Combat, new Vector3(5, .06f, 32), Quaternion.Euler(0, 180, 0));
                Place(player, new Vector3(5, .04f, 24), Quaternion.identity); yield return .1f;
                Check(enemy.Combat.TryAttack(true), "Armored AoE starts its actual animation");
                before = enemy.transform.position; recoil.Kick(Vector3.forward, 2); yield return .1f;
                Check(enemy.Combat.HasAttackArmor && !recoil.IsActive && Vector3.Distance(before, enemy.transform.position) < .05f,
                    "The uninterruptible AoE ignores physical recoil");
                while (enemy.Combat.IsAttacking) yield return null;
                Object.Destroy(enemy.gameObject); enemy = null; yield return null;

                // Actual Animator/weapon contacts at the wider AI stop distance, including the widest authored capsule.
                var widest = authored.OrderByDescending(a => { a.GetComponent<BrainrotEnemy>().GetSpawnClearance(100, out _, out float r, out _); return r; }).First().GetComponent<BrainrotEnemy>();
                foreach (var sample in new[] { prefab, widest }.Distinct())
                foreach (int level in new[] { 1, 100 })
                {
                    enemy = Object.Instantiate(sample); enemy.enabled = false; enemy.ApplyLevel(level);
                    enemy.GetComponent<BrainrotKnockback>().enabled = false;
                    for (int variant = 0; variant < 3; variant++)
                    {
                        player.Respawn(); enemy.Combat.Respawn();
                        Place(player, new Vector3(5, .04f, 29), Quaternion.identity);
                        Place(enemy.Combat, new Vector3(5, .06f, 29 + enemy.MeleeDistance), Quaternion.Euler(0, 180, 0));
                        yield return .12f;
                        float hp = player.Health.Current;
                        Check(enemy.Combat.TryAttackVariant(variant), sample.name + " Lv" + level + " attack starts " + variant);
                        while (enemy.Combat.IsAttacking) yield return null;
                        Check(player.Health.Current < hp, sample.name + " Lv" + level + " actual contact at new stop distance " + variant);
                    }
                    Object.Destroy(enemy.gameObject); enemy = null; yield return null;
                }

                enemy = Object.Instantiate(prefab); enemy.InitializeSpawn(20, false, 1);
                enemy.wanderRadius = 0; enemy.slamChance = enemy.aerialChance = enemy.seriesChance = 0;
                enemy.attackInterval = new Vector2(1.5f, 1.5f); enemy.initialAttackDelay = new Vector2(.1f, .1f);
                player.Respawn(); Place(player, new Vector3(5, .04f, 29), Quaternion.identity);
                Place(enemy.Combat, new Vector3(5, .06f, 29 + enemy.MeleeDistance), Quaternion.Euler(0, 180, 0));
                enemy.SetHome(enemy.transform.position);
                float untilAttack = Time.time + 3;
                while (!enemy.Combat.IsAttacking && Time.time < untilAttack) yield return null;
                Check(enemy.Combat.IsAttacking, "Live AI begins its normal attack at the new spacing (state=" + enemy.State
                    + ", target=" + (enemy.Target ? enemy.Target.name : "none") + ", gap=" + Vector3.Distance(player.transform.position, enemy.transform.position) + ")");
                while (enemy.Combat.IsAttacking) yield return null;
                before = enemy.transform.position;
                yield return .25f;
                float backstep = Vector3.Dot(enemy.transform.position - before, Vector3.forward);
                Check(backstep > .08f && backstep <= .7f && !enemy.Combat.IsAttacking,
                    "Natural attack recovery makes a short bounded backstep instead of accumulating forward crowding (actual=" + backstep + ")");
                Object.Destroy(enemy.gameObject); enemy = null;
            }
            finally
            {
                if (fixture) Object.Destroy(fixture);
                if (enemy) Object.Destroy(enemy.gameObject);
                if (wall) Object.Destroy(wall); if (ledge) Object.Destroy(ledge);
                player.Respawn(); input.enabled = inputBefore; original.enabled = spawnBefore;
                UnityEngine.Random.state = randomBefore;
            }
            yield return .1f;
        }
    }
}
