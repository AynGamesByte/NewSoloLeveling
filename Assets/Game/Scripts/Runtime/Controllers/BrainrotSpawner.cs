using System.Collections.Generic;
using UnityEngine;

namespace SoloLeveling.Combat
{
    // One scheduler serves every zone in this scene, including the initial population.
    [DisallowMultipleComponent]
    public sealed class BrainrotSpawner : MonoBehaviour
    {
        public BrainrotSpawnZone[] zones;
        public CharacterCombat player;
        [Min(1)] public float populationReviewInterval = 30;
        [Min(.1f)] public float spawnInterval = 2;
        readonly Queue<BrainrotSpawnZone> requests = new Queue<BrainrotSpawnZone>();
        readonly Dictionary<BrainrotSpawnZone, int> pending = new Dictionary<BrainrotSpawnZone, int>();
        float nextReview, nextSpawn;
        public int QueuedCount => requests.Count;
        public int SpawnedTotal { get; private set; }

        void OnEnable() { nextReview = nextSpawn = Time.time; }
        void OnDisable() { requests.Clear(); pending.Clear(); }

        void Update()
        {
            if (Time.time >= nextReview)
            {
                ReconcilePopulation();
                nextReview = Time.time + Mathf.Max(1, populationReviewInterval);
            }
            if (requests.Count == 0 || Time.time < nextSpawn) return;
            // Never catch up with a burst after a slow frame or a pause.
            nextSpawn = Time.time + Mathf.Max(.1f, spawnInterval);
            var zone = requests.Dequeue();
            if (zone && pending.TryGetValue(zone, out int count)) pending[zone] = Mathf.Max(0, count - 1);
            if (zone && zone.isActiveAndEnabled && zone.TrySpawn(player, out _)) SpawnedTotal++;
        }

        public void ReconcilePopulation()
        {
            if (zones == null) return;
            // Round robin gives every zone a slot before another zone receives its second slot.
            bool added;
            do
            {
                added = false;
                for (int i = 0; i < zones.Length; i++)
                {
                    var zone = zones[i];
                    if (!zone || !zone.isActiveAndEnabled) continue;
                    pending.TryGetValue(zone, out int count);
                    int pointCount = zone.spawnPoints == null ? 0 : zone.spawnPoints.Length;
                    int target = Mathf.Min(Mathf.Max(0, zone.population), pointCount);
                    if (zone.ActiveCount + count >= target) continue;
                    requests.Enqueue(zone);
                    pending[zone] = count + 1;
                    added = true;
                }
            } while (added);
        }
    }
}
