using System.Collections.Generic;
using UnityEngine;

namespace SoloLeveling.Combat
{
    // One dispatcher serves the scene; each zone owns its fill and refill schedule.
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
        [Header("Whole biome streaming")]
        public bool useBiomeWindow;
        [Tooltip("World Z at the beginning of biome zero. The hub before it shares the first biome's window.")]
        public float firstBiomeStartZ = 13;
        [Min(1)] public float biomeLength = 250;
        [Header("Initial nearby fill")]
        [Tooltip("Minimum quick-fill allowance per zone. Never-visited encounter slots always fill quickly as the player advances.")]
        [Min(0)] public int startupPopulation = 8;
        [Min(.05f)] public float startupSpawnInterval = .2f;
        struct Request
        {
            public BrainrotSpawnZone zone;
            public bool includeRefills;
        }
        sealed class ZoneSchedule
        {
            public float nextReview, nextSpawn, retryAfter;
            public int spawnedTotal;
        }
        readonly List<Request> requests = new List<Request>();
        readonly Dictionary<BrainrotSpawnZone, ZoneSchedule> schedules = new Dictionary<BrainrotSpawnZone, ZoneSchedule>();
        float nextInterest;
        public int QueuedCount => requests.Count;
        public int SpawnedTotal { get; private set; }
        public int CurrentBiomeIndex { get; private set; }

        void OnEnable() { nextInterest = Time.time; }
        void OnDisable()
        {
            requests.Clear(); schedules.Clear();
            if (zones != null)
                for (int i = 0; i < zones.Length; i++)
                    if (zones[i]) zones[i].BiomeWindowInterest = null;
        }

        void Update()
        {
            if (Time.time >= nextInterest || useBiomeWindow && PlayerBiomeIndex() != CurrentBiomeIndex)
            {
                RefreshInterest();
                QueueNearbyVacancies(false);
                nextInterest = Time.time + Mathf.Max(.1f, interestReviewInterval);
            }
            if (zones != null)
                for (int i = 0; i < zones.Length; i++)
                {
                    var zone = zones[i];
                    if (!zone || !zone.isActiveAndEnabled || !InBiomeWindow(zone) || !schedules.TryGetValue(zone, out var schedule)
                        || Time.time < schedule.nextReview) continue;
                    QueueNearbyVacancies(zone, true);
                    schedule.nextReview = Time.time + Mathf.Max(1, populationReviewInterval);
                }
            if (requests.Count == 0) return;
            // Re-evaluate distance when consuming the queue: movement must not spend
            // this tick on an old request on the other side of the forest.
            PruneRequests();
            int nearest = -1;
            float nearestDistance = float.PositiveInfinity;
            for (int i = 0; i < requests.Count; i++)
            {
                var request = requests[i];
                var schedule = schedules[request.zone];
                if (Time.time < schedule.nextSpawn || Time.time < schedule.retryAfter) continue;
                if (request.zone.TryGetNextSpawnDistance(player, request.includeRefills, out float distance)
                    && distance < nearestDistance) { nearestDistance = distance; nearest = i; }
            }
            if (nearest < 0) return;
            var selected = requests[nearest]; requests.RemoveAt(nearest);
            var selectedSchedule = schedules[selected.zone];
            // One attempt per frame, including the fast initial fill. Never catch up
            // in a loop after a slow frame, pause, or teleport.
            if (selected.zone.TrySpawn(player, selected.includeRefills, out _))
            { selectedSchedule.spawnedTotal++; SpawnedTotal++; }
            else selectedSchedule.retryAfter = Time.time + Mathf.Min(5, Mathf.Max(1, populationReviewInterval));
            // New encounter slots must keep filling quickly as the player advances.
            // A lifetime warmup count otherwise makes the queue trail behind a fast runner.
            bool warmingUp = !selected.includeRefills || selectedSchedule.spawnedTotal < Mathf.Max(0, startupPopulation);
            // Fill the entire selected window over successive frames, including distant homes.
            // Defeated residents keep the ordinary review and replacement intervals.
            selectedSchedule.nextSpawn = useBiomeWindow && !selected.includeRefills ? Time.time
                : Time.time + (warmingUp ? Mathf.Max(.05f, startupSpawnInterval) : Mathf.Max(.1f, spawnInterval));
        }

        public void ReconcilePopulation()
        {
            RefreshInterest();
            requests.Clear();
            QueueNearbyVacancies(true);
            if (zones == null) return;
            for (int i = 0; i < zones.Length; i++)
                if (zones[i] && zones[i].isActiveAndEnabled && InBiomeWindow(zones[i]) && schedules.TryGetValue(zones[i], out var schedule))
                    schedule.nextReview = Time.time + Mathf.Max(1, populationReviewInterval);
        }

        void RefreshInterest()
        {
            if (zones == null) return;
            CurrentBiomeIndex = PlayerBiomeIndex();
            for (int i = 0; i < zones.Length; i++)
                if (zones[i] && zones[i].isActiveAndEnabled)
                {
                    zones[i].BiomeWindowInterest = useBiomeWindow ? (bool?)InBiomeWindow(zones[i]) : null;
                    zones[i].RefreshSimulationInterest(player, wakeDistance, sleepDistance);
                }
        }

        int PlayerBiomeIndex() => player ? BiomeIndexAt(player.transform.position.z) : 0;

        int BiomeIndexAt(float worldZ)
        {
            int last = 0;
            if (zones != null)
                for (int i = 0; i < zones.Length; i++)
                    if (zones[i]) last = Mathf.Max(last, zones[i].biomeIndex);
            return Mathf.Clamp(Mathf.FloorToInt((worldZ - firstBiomeStartZ) / Mathf.Max(1, biomeLength)), 0, last);
        }

        bool InBiomeWindow(BrainrotSpawnZone zone)
            => !useBiomeWindow || Mathf.Abs(zone.biomeIndex - CurrentBiomeIndex) <= 1;

        void QueueNearbyVacancies(bool includeRefills)
        {
            if (zones == null) return;
            PruneRequests();
            for (int i = 0; i < zones.Length; i++)
            {
                var zone = zones[i];
                if (!zone || !zone.isActiveAndEnabled || !InBiomeWindow(zone)) continue;
                QueueNearbyVacancies(zone, includeRefills);
            }
        }

        void QueueNearbyVacancies(BrainrotSpawnZone zone, bool includeRefills)
        {
            int initialQueued = 0, refillQueued = 0;
            for (int i = 0; i < requests.Count; i++)
                if (requests[i].zone == zone)
                { if (requests[i].includeRefills) refillQueued++; else initialQueued++; }
            int initialVacancies = zone.NearbyVacancyCount(player, false);
            int refills = includeRefills ? zone.NearbyVacancyCount(player) - initialVacancies : 0;
            if ((initialVacancies > 0 || refills > 0) && !schedules.ContainsKey(zone))
                schedules.Add(zone, new ZoneSchedule { nextReview = Time.time + Mathf.Max(1, populationReviewInterval) });
            for (int i = initialQueued; i < initialVacancies; i++)
                requests.Add(new Request { zone = zone, includeRefills = false });
            for (int i = refillQueued; i < refills; i++)
                requests.Add(new Request { zone = zone, includeRefills = true });
        }

        void PruneRequests()
        {
            for (int i = requests.Count - 1; i >= 0; i--)
            {
                var request = requests[i];
                if (!request.zone || !request.zone.isActiveAndEnabled || !InBiomeWindow(request.zone) ||
                    !request.zone.TryGetNextSpawnDistance(player, request.includeRefills, out _)) requests.RemoveAt(i);
            }
        }
    }
}
