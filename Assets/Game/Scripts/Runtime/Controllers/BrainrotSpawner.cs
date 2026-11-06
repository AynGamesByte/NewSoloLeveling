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
        [Header("Nearby streaming")]
        [Min(.1f)] public float interestReviewInterval = 1;
        [Min(1)] public float wakeDistance = 75;
        [Min(1)] public float sleepDistance = 100;
        [Header("Initial nearby fill")]
        [Min(0)] public int startupPopulation = 8;
        [Min(.05f)] public float startupSpawnInterval = .2f;
        struct Request
        {
            public BrainrotSpawnZone zone;
            public bool includeRefills;
        }
        readonly List<Request> requests = new List<Request>();
        readonly Dictionary<BrainrotSpawnZone, float> retryAfter = new Dictionary<BrainrotSpawnZone, float>();
        float nextReview, nextInterest, nextSpawn;
        public int QueuedCount => requests.Count;
        public int SpawnedTotal { get; private set; }

        void OnEnable() { nextReview = nextInterest = nextSpawn = Time.time; }
        void OnDisable() { requests.Clear(); retryAfter.Clear(); }

        void Update()
        {
            if (Time.time >= nextReview)
            {
                ReconcilePopulation();
                nextReview = Time.time + Mathf.Max(1, populationReviewInterval);
            }
            if (Time.time >= nextInterest)
            {
                RefreshInterest();
                QueueNearbyVacancies(false);
                nextInterest = Time.time + Mathf.Max(.1f, interestReviewInterval);
            }
            if (requests.Count == 0 || Time.time < nextSpawn) return;
            // Re-evaluate distance when consuming the queue: movement must not spend
            // this tick on an old request on the other side of the forest.
            PruneRequests();
            int nearest = -1;
            float nearestDistance = float.PositiveInfinity;
            for (int i = 0; i < requests.Count; i++)
            {
                var request = requests[i];
                if (retryAfter.TryGetValue(request.zone, out float retry) && Time.time < retry) continue;
                if (request.zone.TryGetNextSpawnDistance(player, request.includeRefills, out float distance)
                    && distance < nearestDistance) { nearestDistance = distance; nearest = i; }
            }
            if (nearest < 0) return;
            var selected = requests[nearest]; requests.RemoveAt(nearest);
            // One attempt per frame, including the fast initial fill. Never catch up
            // in a loop after a slow frame, pause, or teleport.
            if (selected.zone.TrySpawn(player, selected.includeRefills, out _)) SpawnedTotal++;
            else retryAfter[selected.zone] = Time.time + Mathf.Min(5, Mathf.Max(1, populationReviewInterval));
            bool warmingUp = SpawnedTotal < Mathf.Max(0, startupPopulation);
            nextSpawn = Time.time + (warmingUp ? Mathf.Max(.05f, startupSpawnInterval) : Mathf.Max(.1f, spawnInterval));
        }

        public void ReconcilePopulation()
        {
            requests.Clear();
            QueueNearbyVacancies(true);
        }

        void RefreshInterest()
        {
            if (zones == null) return;
            for (int i = 0; i < zones.Length; i++)
                if (zones[i] && zones[i].isActiveAndEnabled)
                    zones[i].RefreshSimulationInterest(player, wakeDistance, sleepDistance);
        }

        void QueueNearbyVacancies(bool includeRefills)
        {
            if (zones == null) return;
            PruneRequests();
            for (int i = 0; i < zones.Length; i++)
            {
                var zone = zones[i];
                if (!zone || !zone.isActiveAndEnabled) continue;
                int initialQueued = 0, refillQueued = 0;
                for (int j = 0; j < requests.Count; j++)
                    if (requests[j].zone == zone)
                    { if (requests[j].includeRefills) refillQueued++; else initialQueued++; }
                int initialVacancies = zone.NearbyVacancyCount(player, false);
                for (int j = initialQueued; j < initialVacancies; j++)
                    requests.Add(new Request { zone = zone, includeRefills = false });
                if (!includeRefills) continue;
                int refills = zone.NearbyVacancyCount(player) - initialVacancies;
                for (int j = refillQueued; j < refills; j++)
                    requests.Add(new Request { zone = zone, includeRefills = true });
            }
        }

        void PruneRequests()
        {
            for (int i = requests.Count - 1; i >= 0; i--)
            {
                var request = requests[i];
                if (!request.zone || !request.zone.isActiveAndEnabled ||
                    !request.zone.TryGetNextSpawnDistance(player, request.includeRefills, out _)) requests.RemoveAt(i);
            }
        }
    }
}
