using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace NewSoloLeveling.Tests.Editor
{
    public sealed class BrainrotZoneSchedulingTests
    {
        GameObject fixture;
        bool backgroundBefore;

        [UnityTest]
        public IEnumerator NewZoneGetsItsOwnWarmupAndPopulationAfterPreviousZoneFills()
        {
            yield return new EnterPlayMode();
            backgroundBefore = Application.runInBackground;
            Application.runInBackground = true;
            Time.timeScale = 1;
            var schedulerType = Type.GetType("SoloLeveling.Combat.BrainrotSpawner, Assembly-CSharp", true);
            var zoneType = Type.GetType("SoloLeveling.Combat.BrainrotSpawnZone, Assembly-CSharp", true);
            var enemyType = Type.GetType("SoloLeveling.Combat.BrainrotEnemy, Assembly-CSharp", true);
            foreach (Behaviour existing in Object.FindObjectsByType(schedulerType, FindObjectsSortMode.None)) existing.enabled = false;

            fixture = new GameObject("Zone scheduling regression fixture");
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.SetParent(fixture.transform);
            floor.layer = 10;
            floor.transform.position = new Vector3(5025, -.5f, 12);
            floor.transform.localScale = new Vector3(100, 1, 80);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Game/Prefabs/Characters/Brainrots/Common/Pipi Kiwi.prefab").GetComponent(enemyType);
            var first = CreateZone(zoneType, enemyType, prefab, 5000);
            var second = CreateZone(zoneType, enemyType, prefab, 5050);
            ((Behaviour)second).enabled = false;
            var zones = Array.CreateInstance(zoneType, 2);
            zones.SetValue(first, 0); zones.SetValue(second, 1);
            var scheduler = fixture.AddComponent(schedulerType);
            Set(scheduler, "zones", zones);
            Set(scheduler, "startupPopulation", 3);
            Set(scheduler, "startupSpawnInterval", .05f);
            Set(scheduler, "spawnInterval", 2f);
            Set(scheduler, "populationReviewInterval", 1f);
            Set(scheduler, "interestReviewInterval", .1f);
            Physics.SyncTransforms();

            float deadline = Time.time + 1.5f;
            while (Count(first, "ActiveCount") < 3 && Time.time < deadline) yield return null;
            Assert.That(Count(first, "ActiveCount"), Is.EqualTo(3), "The first zone exhausts its initial-fill allowance.");
            Assert.That(Count(second, "ActiveCount"), Is.Zero);
            ((Behaviour)second).enabled = true;
            deadline = Time.time + 1.5f;
            while (Count(second, "ActiveCount") < 3 && Time.time < deadline) yield return null;
            Assert.That(Count(second, "ActiveCount"), Is.EqualTo(3),
                "A new zone must fill rapidly while the previous zone is on its two-second cooldown.");
            Assert.That(Count(first, "ActiveCount"), Is.EqualTo(3), "The previous zone retains its own residents and cap.");
            Assert.That(Count(scheduler, "SpawnedTotal"), Is.EqualTo(6));

            DefeatResident(first, enemyType);
            DefeatResident(second, enemyType);
            deadline = Time.time + .15f;
            while (Time.time < deadline) yield return null;
            Assert.That(Count(first, "ActiveCount"), Is.EqualTo(2));
            Assert.That(Count(second, "ActiveCount"), Is.EqualTo(2), "Defeated residents do not trigger instant replacement.");
            deadline = Time.time + 2.5f;
            while ((Count(first, "ActiveCount") < 3 || Count(second, "ActiveCount") < 3) && Time.time < deadline) yield return null;
            Assert.That(Count(first, "ActiveCount"), Is.EqualTo(3));
            Assert.That(Count(second, "ActiveCount"), Is.EqualTo(3), "Both zones independently replenish their own vacancy.");
            Assert.That(Count(scheduler, "SpawnedTotal"), Is.EqualTo(8));
            Assert.That(Count(scheduler, "QueuedCount"), Is.Zero);
        }

        [UnityTearDown]
        public IEnumerator ExitRuntime()
        {
            if (EditorApplication.isPlaying)
            {
                if (fixture) Object.Destroy(fixture);
                Application.runInBackground = backgroundBefore;
                yield return new ExitPlayMode();
            }
        }

        [UnityTest]
        public IEnumerator UnvisitedSlotsKeepQuickFillCadenceAfterWarmupAllowance()
        {
            yield return new EnterPlayMode();
            backgroundBefore = Application.runInBackground;
            Application.runInBackground = true;
            Time.timeScale = 1;
            var schedulerType = Type.GetType("SoloLeveling.Combat.BrainrotSpawner, Assembly-CSharp", true);
            var zoneType = Type.GetType("SoloLeveling.Combat.BrainrotSpawnZone, Assembly-CSharp", true);
            var enemyType = Type.GetType("SoloLeveling.Combat.BrainrotEnemy, Assembly-CSharp", true);
            foreach (Behaviour existing in Object.FindObjectsByType(schedulerType, FindObjectsSortMode.None)) existing.enabled = false;
            fixture = new GameObject("First encounter fill regression fixture");
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.SetParent(fixture.transform);
            floor.layer = 10;
            floor.transform.position = new Vector3(5000, -.5f, 66);
            floor.transform.localScale = new Vector3(80, 1, 180);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Game/Prefabs/Characters/Brainrots/Common/Pipi Kiwi.prefab").GetComponent(enemyType);
            var zone = CreateZone(zoneType, enemyType, prefab, 5000, 12);
            var zones = Array.CreateInstance(zoneType, 1);
            zones.SetValue(zone, 0);
            var scheduler = fixture.AddComponent(schedulerType);
            Set(scheduler, "zones", zones);
            Set(scheduler, "startupPopulation", 8);
            Set(scheduler, "startupSpawnInterval", .05f);
            Set(scheduler, "spawnInterval", 2f);
            Physics.SyncTransforms();

            float deadline = Time.time + 1.5f;
            while (Count(zone, "ActiveCount") < 12 && Time.time < deadline) yield return null;
            Assert.That(Count(zone, "ActiveCount"), Is.EqualTo(12),
                "The ninth and later first-time residents must not fall back to the two-second replacement cadence.");
            Assert.That(Count(scheduler, "QueuedCount"), Is.Zero);
            Assert.That(Count(scheduler, "SpawnedTotal"), Is.EqualTo(12));
        }

        [Test]
        public void BiomeBoundariesGroupForestBandsAndClampHubAndRouteEnds()
        {
            var schedulerType = Type.GetType("SoloLeveling.Combat.BrainrotSpawner, Assembly-CSharp", true);
            var zoneType = Type.GetType("SoloLeveling.Combat.BrainrotSpawnZone, Assembly-CSharp", true);
            var root = new GameObject("Biome boundary regression fixture");
            try
            {
                var zones = Array.CreateInstance(zoneType, 8);
                for (int i = 0; i < zones.Length; i++)
                {
                    var node = new GameObject("Band " + i);
                    node.transform.SetParent(root.transform);
                    var zone = node.AddComponent(zoneType);
                    Set(zone, "biomeIndex", Mathf.Max(0, i - 2));
                    zones.SetValue(zone, i);
                }
                var scheduler = root.AddComponent(schedulerType);
                Set(scheduler, "zones", zones);
                var locate = schedulerType.GetMethod("BiomeIndexAt", BindingFlags.NonPublic | BindingFlags.Instance);
                float[] positions = { -1000, -10.91f, 13, 262.99f, 263, 512.99f, 513, 763, 1013, 1263, 1513, 5000 };
                int[] expected = { 0, 0, 0, 0, 1, 1, 2, 3, 4, 5, 5, 5 };
                for (int i = 0; i < positions.Length; i++)
                    Assert.That(locate.Invoke(scheduler, new object[] { positions[i] }), Is.EqualTo(expected[i]), "World Z=" + positions[i]);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [UnityTest]
        public IEnumerator WholeBiomeWindowFillsAllForestBandsAndNextBiomeOnly()
        {
            yield return new EnterPlayMode();
            backgroundBefore = Application.runInBackground;
            Application.runInBackground = true;
            Time.timeScale = 1;
            var schedulerType = Type.GetType("SoloLeveling.Combat.BrainrotSpawner, Assembly-CSharp", true);
            var zoneType = Type.GetType("SoloLeveling.Combat.BrainrotSpawnZone, Assembly-CSharp", true);
            var enemyType = Type.GetType("SoloLeveling.Combat.BrainrotEnemy, Assembly-CSharp", true);
            foreach (Behaviour existing in Object.FindObjectsByType(schedulerType, FindObjectsSortMode.None)) existing.enabled = false;
            fixture = new GameObject("Whole biome window regression fixture");
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.SetParent(fixture.transform);
            floor.layer = 10;
            floor.transform.position = new Vector3(5040, -.5f, 12);
            floor.transform.localScale = new Vector3(140, 1, 80);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Game/Prefabs/Characters/Brainrots/Common/Pipi Kiwi.prefab").GetComponent(enemyType);
            var zones = Array.CreateInstance(zoneType, 5);
            for (int i = 0; i < zones.Length; i++)
            {
                var zone = CreateZone(zoneType, enemyType, prefab, 5000 + i * 20);
                Set(zone, "biomeIndex", Mathf.Max(0, i - 2));
                zones.SetValue(zone, i);
            }
            var scheduler = fixture.AddComponent(schedulerType);
            Set(scheduler, "zones", zones);
            Set(scheduler, "useBiomeWindow", true);
            Set(scheduler, "startupSpawnInterval", 10f);
            Physics.SyncTransforms();
            float deadline = Time.time + 2;
            while (Count(scheduler, "SpawnedTotal") < 12 && Time.time < deadline) yield return null;
            for (int i = 0; i < 4; i++)
            {
                Assert.That(Count((Component)zones.GetValue(i), "ActiveCount"), Is.EqualTo(3), "Forest bands and Conifer are fully populated.");
                Assert.That(Count((Component)zones.GetValue(i), "AwakeCount"), Is.EqualTo(3));
            }
            Assert.That(Count((Component)zones.GetValue(4), "ActiveCount"), Is.Zero, "Autumn stays outside the hub's two-biome window.");
            Assert.That(Count(scheduler, "QueuedCount"), Is.Zero);
        }

        [UnityTest]
        public IEnumerator PlayerExclusionBlocksInitialAndReplacementSpawnsInWholeBiomeMode()
        {
            yield return new EnterPlayMode();
            backgroundBefore = Application.runInBackground;
            Application.runInBackground = true;
            Time.timeScale = 1;
            var schedulerType = Type.GetType("SoloLeveling.Combat.BrainrotSpawner, Assembly-CSharp", true);
            var zoneType = Type.GetType("SoloLeveling.Combat.BrainrotSpawnZone, Assembly-CSharp", true);
            var enemyType = Type.GetType("SoloLeveling.Combat.BrainrotEnemy, Assembly-CSharp", true);
            var combatType = Type.GetType("SoloLeveling.Combat.CharacterCombat, Assembly-CSharp", true);
            foreach (Behaviour existing in Object.FindObjectsByType(schedulerType, FindObjectsSortMode.None)) existing.enabled = false;
            // A read-only prefab supplies a stable player-position reference without live input.
            var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Characters/Player.prefab").GetComponent(combatType);
            Vector3 origin = player.transform.position;
            fixture = new GameObject("Player exclusion regression fixture");
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.SetParent(fixture.transform);
            floor.layer = 10;
            floor.transform.position = new Vector3(origin.x + 40, -.5f, origin.z);
            floor.transform.localScale = new Vector3(180, 1, 140);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Game/Prefabs/Characters/Brainrots/Common/Pipi Kiwi.prefab").GetComponent(enemyType);
            var zone = CreateZone(zoneType, enemyType, prefab, 5000, 4);
            var points = (Transform[])zoneType.GetField("spawnPoints").GetValue(zone);
            float[] offsets = { 10, 39, 41, 70 };
            for (int i = 0; i < points.Length; i++) points[i].position = origin + Vector3.right * offsets[i];
            points[0].position += Vector3.up * 100;
            Set(zone, "minimumPlayerDistance", 40f);
            var zones = Array.CreateInstance(zoneType, 1);
            zones.SetValue(zone, 0);
            var scheduler = fixture.AddComponent(schedulerType);
            Set(scheduler, "zones", zones);
            Set(scheduler, "player", player);
            Set(scheduler, "useBiomeWindow", true);
            Physics.SyncTransforms();
            var reconcile = schedulerType.GetMethod("ReconcilePopulation");
            reconcile.Invoke(scheduler, null);
            Assert.That(Count(scheduler, "QueuedCount"), Is.EqualTo(2), "Near and vertically displaced near points must never enter the queue.");
            var spawn = zoneType.GetMethod("TrySpawn", new[] { combatType, typeof(bool), enemyType.MakeByRefType() });
            for (int i = 0; i < 2; i++)
            {
                object[] args = { player, false, null };
                Assert.That(spawn.Invoke(zone, args), Is.True);
                Vector3 delta = ((Component)args[2]).transform.position - origin;
                delta.y = 0;
                Assert.That(delta.magnitude, Is.GreaterThanOrEqualTo(40));
            }
            reconcile.Invoke(scheduler, null);
            Assert.That(Count(scheduler, "QueuedCount"), Is.Zero, "Waiting nearby homes must not create failed spawn attempts or a zone retry cooldown.");
            DefeatResident(zone, enemyType);
            object[] replacement = { player, true, null };
            Assert.That(spawn.Invoke(zone, replacement), Is.True);
            Vector3 replacementDelta = ((Component)replacement[2]).transform.position - origin;
            replacementDelta.y = 0;
            Assert.That(replacementDelta.magnitude, Is.GreaterThanOrEqualTo(40), "Replacement spawning obeys the same radius.");
            points[0].position = origin + Vector3.right * 90;
            Physics.SyncTransforms();
            reconcile.Invoke(scheduler, null);
            Assert.That(Count(scheduler, "QueuedCount"), Is.EqualTo(1), "An excluded home becomes eligible as soon as its relative distance clears the radius.");
        }

        Component CreateZone(Type zoneType, Type enemyType, Component prefab, float x, int pointCount = 3)
        {
            var node = new GameObject("Zone " + x);
            node.transform.SetParent(fixture.transform);
            var zone = node.AddComponent(zoneType);
            var prefabs = Array.CreateInstance(enemyType, 1);
            prefabs.SetValue(prefab, 0);
            Set(zone, "prefabs", prefabs);
            Set(zone, "population", pointCount);
            var points = new Transform[pointCount];
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = new GameObject("Point " + i).transform;
                points[i].SetParent(node.transform);
                points[i].position = new Vector3(x, .06f, i * 12);
            }
            Set(zone, "spawnPoints", points);
            return zone;
        }

        static void DefeatResident(Component zone, Type enemyType)
        {
            var enemy = zone.GetComponentsInChildren(enemyType).First();
            var health = enemy.GetComponents<MonoBehaviour>().Single(c => c && c.GetType().Name == "Health");
            health.GetType().GetMethod("Damage").Invoke(health, new object[] { 1000000f });
        }

        static void Set(Component component, string name, object value)
            => component.GetType().GetField(name, BindingFlags.Public | BindingFlags.Instance).SetValue(component, value);

        static int Count(Component component, string name)
            => (int)component.GetType().GetProperty(name).GetValue(component);
    }
}
