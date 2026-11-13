using System.Collections.Generic;
using UnityEngine;

namespace SoloLeveling.Combat
{
    [DisallowMultipleComponent]
    public sealed class BrainrotSpawnZone : MonoBehaviour
    {
        public BrainrotEnemy[] prefabs;
        public Transform[] spawnPoints;
        [Min(0)] public int population = 12;
        [Header("Biome window")]
        [Tooltip("Ordered biome shared by all of its local level bands. Used when the spawner enables whole-biome streaming.")]
        [Min(0)] public int biomeIndex;
        // Null uses legacy distance streaming; true fills the entire biome; false keeps it outside the window.
        internal bool? BiomeWindowInterest { get; set; }
        [Header("Local encounters")]
        [Range(1, 3)] public int maximumGroupSize = 1;
        [Range(0, 1)] public float pairChance;
        [Range(0, 1)] public float tripleChance;
        [Min(.5f)] public float groupSpacing = 3;
        [Tooltip("Only instantiate encounters near the player. Zero disables distance gating.")]
        [Min(0)] public float spawnActivationDistance = 65;
        [Min(1)] public int minimumLevel = 1;
        [Min(1)] public int maximumLevel = 5;
        [Header("Region progression")]
        [Tooltip("Overall region ceiling, shared by its local level bands.")]
        [Min(1)] public int regionMaximumLevel = 20;
        [Range(.01f, 1)] public float minimumOrdinaryExperienceScale = .05f;
        [Header("Optional empowered residents")]
        public bool allowEmpowered;
        [Range(0, 1)] public float empoweredPopulationFraction = .5f;
        [Min(0)] public int empoweredUnlockOffset = 5;
        [Range(.1f, 1)] public float empoweredMinimumPlayerLevelRatio = .7f;
        [Tooltip("No new residents inside this horizontal radius around the player, including initial fill and replacements.")]
        [Min(0)] public float minimumPlayerDistance = 8;
        public LayerMask groundMask = 1 << 10;
        public LayerMask clearanceMask = (1 << 10) | (1 << 9);

        struct Resident
        {
            public BrainrotEnemy enemy;
            public Encounter encounter;
            public int slot;
            public bool empowered;
        }
        sealed class Encounter
        {
            public Transform point;
            public int capacity, spawnedMask, firstPoint, endPoint;
            public float spacing, distance;
        }
        readonly List<Resident> residents = new List<Resident>();
        readonly List<Encounter> encounters = new List<Encounter>();
        readonly List<Transform> validPoints = new List<Transform>();
        readonly List<int> groupSizes = new List<int>();
        Transform[] plannedPoints;
        int plannedLimit = -1, plannedGroupSize, plannedPointCount;

        public int PlannedPopulation
        {
            get
            {
                EnsureEncounters();
                int count = 0;
                for (int i = 0; i < encounters.Count; i++) count += encounters[i].capacity;
                return count;
            }
        }

        public int RegionMaximumLevel => Mathf.Clamp(Mathf.Max(minimumLevel, Mathf.Max(maximumLevel, regionMaximumLevel)), 1, 10000);
        public int EmpoweredQuota => allowEmpowered ? Mathf.FloorToInt(
            PlannedPopulation * Mathf.Clamp01(empoweredPopulationFraction)) : 0;

        public int EmpoweredCount
        {
            get
            {
                PruneResidents();
                int count = 0;
                for (int i = 0; i < residents.Count; i++) if (residents[i].empowered) count++;
                return count;
            }
        }

        public int ActiveCount
        {
            get
            {
                PruneResidents();
                return residents.Count;
            }
        }

        // Sleeping residents still own their slots and retain their spawn/health snapshot.
        public int SleepingCount
        {
            get
            {
                PruneResidents();
                int count = 0;
                for (int i = 0; i < residents.Count; i++) if (residents[i].enemy.SimulationSuspended) count++;
                return count;
            }
        }
        public int AwakeCount => ActiveCount - SleepingCount;

        public Transform GetResidentPoint(BrainrotEnemy enemy)
        {
            for (int i = 0; i < residents.Count; i++) if (residents[i].enemy == enemy) return residents[i].encounter.point;
            return null;
        }

        public int GetPlannedGroupSize(Transform point)
        {
            EnsureEncounters();
            for (int i = 0; i < encounters.Count; i++) if (encounters[i].point == point) return encounters[i].capacity;
            return 0;
        }

        void EnsureEncounters()
        {
            int pointCount = spawnPoints == null ? 0 : spawnPoints.Length;
            int size = Mathf.Clamp(maximumGroupSize, 1, 3);
            if (plannedLimit == population && plannedPoints == spawnPoints && plannedGroupSize == size && plannedPointCount == pointCount) return;
            // Inspector setup is expected before the first spawn. Never remap living residents.
            if (residents.Count > 0) return;
            plannedLimit = population; plannedPoints = spawnPoints; plannedGroupSize = size; plannedPointCount = pointCount;
            encounters.Clear(); validPoints.Clear(); groupSizes.Clear();
            if (spawnPoints != null)
                for (int i = 0; i < spawnPoints.Length; i++)
                    if (spawnPoints[i] && !validPoints.Contains(spawnPoints[i])) validPoints.Add(spawnPoints[i]);
            int remaining = Mathf.Min(Mathf.Max(0, population), validPoints.Count * size);
            while (remaining > 0 && groupSizes.Count < validPoints.Count)
            {
                float roll = Random.value;
                int members = size >= 3 && roll < Mathf.Clamp01(tripleChance) ? 3
                    : size >= 2 && roll < Mathf.Clamp01(pairChance + (size >= 3 ? tripleChance : 0)) ? 2 : 1;
                members = Mathf.Min(members, remaining);
                groupSizes.Add(members); remaining -= members;
            }
            // High-density setups with very few points still respect the per-point cap.
            for (int i = 0; remaining > 0 && i < groupSizes.Count; i++)
            {
                int extra = Mathf.Min(size - groupSizes[i], remaining);
                groupSizes[i] += extra; remaining -= extra;
            }
            // Spread encounters through the authored point order instead of spending the
            // whole population budget at the entrance during nearest-first warm-up.
            for (int i = 0; i < groupSizes.Count; i++)
            {
                int first = i * validPoints.Count / groupSizes.Count;
                int end = (i + 1) * validPoints.Count / groupSizes.Count;
                encounters.Add(new Encounter { point = validPoints[Random.Range(first, end)],
                    capacity = groupSizes[i], spacing = Mathf.Max(.5f, groupSpacing), firstPoint = first, endPoint = end });
            }
        }

        bool Nearby(Encounter encounter, CharacterCombat player)
        {
            if (NearbyPoint(encounter.point, player)) return true;
            // A first-time encounter can use another authored home in its band.
            // Established encounters retain their home while waiting for the player to leave.
            if (encounter.spawnedMask != 0) return false;
            for (int i = encounter.firstPoint; i < encounter.endPoint; i++)
                if (NearbyPoint(validPoints[i], player)) return true;
            return false;
        }

        bool NearbyPoint(Transform point, CharacterCombat player)
        {
            if (!point) return false;
            if (player && HorizontalDistanceSquared(point.position, player.transform.position)
                < minimumPlayerDistance * minimumPlayerDistance) return false;
            if (BiomeWindowInterest.HasValue) return BiomeWindowInterest.Value;
            return !player || spawnActivationDistance <= 0 ||
                HorizontalDistanceSquared(point.position, player.transform.position) <= spawnActivationDistance * spawnActivationDistance;
        }

        bool SlotFree(Encounter encounter, int slot, bool includeRefills)
        {
            if (!includeRefills && (encounter.spawnedMask & (1 << slot)) != 0) return false;
            for (int i = 0; i < residents.Count; i++)
                if (residents[i].encounter == encounter && residents[i].slot == slot) return false;
            return true;
        }

        public int NearbyVacancyCount(CharacterCombat player, bool includeRefills = true)
        {
            PruneResidents(); EnsureEncounters();
            int count = 0;
            for (int i = 0; i < encounters.Count; i++)
                if (Nearby(encounters[i], player))
                    for (int slot = 0; slot < encounters[i].capacity; slot++)
                        if (SlotFree(encounters[i], slot, includeRefills)) count++;
            return Mathf.Min(count, Mathf.Max(0, population - residents.Count));
        }

        public bool TryGetNextSpawnDistance(CharacterCombat player, bool includeRefills, out float distance)
        {
            PruneResidents(); EnsureEncounters();
            distance = float.PositiveInfinity;
            if (residents.Count >= population) return false;
            for (int i = 0; i < encounters.Count; i++)
            {
                var encounter = encounters[i];
                if (!Nearby(encounter, player)) continue;
                for (int slot = 0; slot < encounter.capacity; slot++)
                {
                    if (!SlotFree(encounter, slot, includeRefills)) continue;
                    distance = Mathf.Min(distance, player ? HorizontalDistanceSquared(encounter.point.position, player.transform.position) : i);
                    break;
                }
            }
            return !float.IsPositiveInfinity(distance);
        }

        public void RefreshSimulationInterest(CharacterCombat player, float wakeDistance, float sleepDistance)
        {
            PruneResidents();
            float wake = Mathf.Max(0, wakeDistance);
            float sleep = Mathf.Max(wake + 1, sleepDistance);
            for (int i = 0; i < residents.Count; i++)
            {
                var enemy = residents[i].enemy;
                if (BiomeWindowInterest.HasValue)
                {
                    if (BiomeWindowInterest.Value) enemy.SetSimulationSuspended(false);
                    else if (enemy.CanSuspendSimulation) enemy.SetSimulationSuspended(true);
                    continue;
                }
                float distance = player ? HorizontalDistanceSquared(enemy.transform.position, player.transform.position) : 0;
                if (!player || spawnActivationDistance <= 0 || distance <= wake * wake)
                {
                    if (enemy.SimulationSuspended) enemy.SetSimulationSuspended(false);
                }
                else if (!enemy.SimulationSuspended && distance >= sleep * sleep && enemy.CanSuspendSimulation)
                    enemy.SetSimulationSuspended(true);
            }
        }

        static float HorizontalDistanceSquared(Vector3 a, Vector3 b)
        {
            Vector3 delta = a - b; delta.y = 0; return delta.sqrMagnitude;
        }

        void PruneResidents()
        {
            for (int i = residents.Count - 1; i >= 0; i--)
                if (!residents[i].enemy || residents[i].enemy.Combat.Health.IsDead)
                    residents.RemoveAt(i);
        }

        static int PlayerLevel(CharacterCombat player) => player && player.Progression ? Mathf.Max(1, player.Progression.Level) : 1;

        public bool EmpoweredUnlocked(CharacterCombat player)
            => allowEmpowered && EmpoweredQuota > 0 && RegionMaximumLevel < 10000
                && (long)PlayerLevel(player) > (long)RegionMaximumLevel + Mathf.Max(0, empoweredUnlockOffset);

        public void GetLevelRange(CharacterCombat player, bool empowered, out int minimum, out int maximum)
        {
            minimum = Mathf.Clamp(minimumLevel, 1, 10000);
            maximum = Mathf.Clamp(maximumLevel, minimum, 10000);
            if (!empowered || !EmpoweredUnlocked(player)) return;
            maximum = Mathf.Clamp(PlayerLevel(player), RegionMaximumLevel + 1, 10000);
            minimum = Mathf.Clamp(Mathf.CeilToInt(maximum * Mathf.Clamp(empoweredMinimumPlayerLevelRatio, .1f, 1)),
                RegionMaximumLevel + 1, maximum);
        }

        public float OrdinaryExperienceScale(CharacterCombat player)
        {
            int playerLevel = PlayerLevel(player);
            if (playerLevel <= RegionMaximumLevel) return 1;
            float ratio = RegionMaximumLevel / (float)playerLevel;
            return Mathf.Clamp(ratio * ratio, Mathf.Clamp(minimumOrdinaryExperienceScale, .01f, 1), 1);
        }

        public bool TrySpawn(CharacterCombat player, out BrainrotEnemy spawned) => TrySpawn(player, true, out spawned);

        public bool TrySpawn(CharacterCombat player, bool includeRefills, out BrainrotEnemy spawned)
        {
            spawned = null;
            PruneResidents(); EnsureEncounters();
            if (!isActiveAndEnabled || ActiveCount >= population || prefabs == null || prefabs.Length == 0 ||
                spawnPoints == null || spawnPoints.Length == 0) return false;
            int prefabStart = Random.Range(0, prefabs.Length);
            BrainrotEnemy prefab = null;
            for (int i = 0; i < prefabs.Length; i++)
                if (prefabs[(prefabStart + i) % prefabs.Length]) { prefab = prefabs[(prefabStart + i) % prefabs.Length]; break; }
            if (!prefab) return false;
            // Variant and level are chosen once for this attempt. Existing residents
            // keep their spawn snapshot when the player gains further levels.
            bool empowered = EmpoweredUnlocked(player) && EmpoweredCount < EmpoweredQuota;
            GetLevelRange(player, empowered, out int minimum, out int maximum);
            int level = Random.Range(minimum, maximum + 1);
            float rewardScale = empowered ? 1 : OrdinaryExperienceScale(player);
            prefab.GetSpawnClearance(level, out Vector3 center, out float radius, out float height);
            radius = Mathf.Max(.05f, radius);
            float halfSegment = Mathf.Max(0, height * .5f - radius);
            for (int i = 0; i < encounters.Count; i++)
                encounters[i].distance = encounters[i].point ? player ? HorizontalDistanceSquared(encounters[i].point.position, player.transform.position) : i : float.PositiveInfinity;
            encounters.Sort(CompareEncounterDistance);
            for (int i = 0; i < encounters.Count; i++)
            {
                var encounter = encounters[i];
                if (!Nearby(encounter, player)) continue;
                encounter.spacing = Mathf.Max(encounter.spacing, radius * 2 + .5f);
                int preferred = validPoints.IndexOf(encounter.point);
                int pointAttempts = encounter.spawnedMask == 0 ? encounter.endPoint - encounter.firstPoint : 1;
                for (int pointAttempt = 0; pointAttempt < pointAttempts; pointAttempt++)
                {
                    Transform point = validPoints[encounter.firstPoint +
                        (Mathf.Max(0, preferred - encounter.firstPoint) + pointAttempt) % (encounter.endPoint - encounter.firstPoint)];
                    if (!NearbyPoint(point, player)) continue;
                    for (int slot = 0; slot < encounter.capacity; slot++)
                    {
                        if (!SlotFree(encounter, slot, includeRefills)) continue;
                        // All members belong to one authored point, with individually grounded,
                        // capsule-tested homes rather than several controllers at one position.
                        Vector3 offset = slot == 0 ? Vector3.zero : slot == 1 ? Vector3.right
                            : new Vector3(-.5f, 0, .8660254f);
                        Vector3 candidate = point.position + point.rotation * (offset * encounter.spacing);
                        if (!Physics.Raycast(candidate + Vector3.up * 3, Vector3.down, out var ground, 8,
                            groundMask, QueryTriggerInteraction.Ignore) || ground.normal.y < .7f) continue;
                        Vector3 position = ground.point + Vector3.up * .06f;
                        if (player && HorizontalDistanceSquared(position, player.transform.position)
                            < minimumPlayerDistance * minimumPlayerDistance) continue;
                        Vector3 capsuleCenter = position + point.rotation * center;
                        if (Physics.CheckCapsule(capsuleCenter - Vector3.up * halfSegment,
                            capsuleCenter + Vector3.up * halfSegment, radius,
                            clearanceMask, QueryTriggerInteraction.Ignore)) continue;
                        spawned = Instantiate(prefab, position, point.rotation, transform);
                        spawned.name = prefab.name;
                        spawned.InitializeSpawn(level, empowered, rewardScale);
                        spawned.SetHome(position);
                        encounter.point = point;
                        residents.Add(new Resident { enemy = spawned, encounter = encounter, slot = slot, empowered = empowered });
                        encounter.spawnedMask |= 1 << slot;
                        return true;
                    }
                }
            }
            // A blocked/full point set is retried at the next population review, never in a frame loop.
            return false;
        }

        static int CompareEncounterDistance(Encounter a, Encounter b) => a.distance.CompareTo(b.distance);

        void OnDrawGizmosSelected()
        {
            if (spawnPoints == null) return;
            Gizmos.color = new Color(.35f, 1, .7f, .8f);
            foreach (var point in spawnPoints)
                if (point) { Gizmos.DrawWireSphere(point.position + Vector3.up * .5f, .5f); Gizmos.DrawRay(point.position, point.forward); }
        }

        void OnValidate()
        {
            population = Mathf.Max(0, population);
            maximumGroupSize = Mathf.Clamp(maximumGroupSize, 1, 3);
            pairChance = Mathf.Clamp01(pairChance); tripleChance = Mathf.Clamp01(tripleChance);
            groupSpacing = Mathf.Max(.5f, groupSpacing); spawnActivationDistance = Mathf.Max(0, spawnActivationDistance);
            minimumLevel = Mathf.Clamp(minimumLevel, 1, 10000);
            maximumLevel = Mathf.Clamp(maximumLevel, minimumLevel, 10000);
            regionMaximumLevel = Mathf.Clamp(Mathf.Max(maximumLevel, regionMaximumLevel), 1, 10000);
            minimumOrdinaryExperienceScale = Mathf.Clamp(minimumOrdinaryExperienceScale, .01f, 1);
            empoweredPopulationFraction = Mathf.Clamp01(empoweredPopulationFraction);
            empoweredUnlockOffset = Mathf.Max(0, empoweredUnlockOffset);
            empoweredMinimumPlayerLevelRatio = Mathf.Clamp(empoweredMinimumPlayerLevelRatio, .1f, 1);
        }
    }
}
