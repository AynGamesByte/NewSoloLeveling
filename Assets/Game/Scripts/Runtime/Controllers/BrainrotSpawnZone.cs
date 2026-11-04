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
        [Min(1)] public int minimumLevel = 1;
        [Min(1)] public int maximumLevel = 5;
        [Min(0)] public float minimumPlayerDistance = 8;
        public LayerMask groundMask = 1 << 10;
        public LayerMask clearanceMask = (1 << 10) | (1 << 9);

        struct Resident
        {
            public BrainrotEnemy enemy;
            public Transform point;
        }
        readonly List<Resident> residents = new List<Resident>();

        public int ActiveCount
        {
            get
            {
                for (int i = residents.Count - 1; i >= 0; i--)
                    if (!residents[i].enemy || residents[i].enemy.Combat.Health.IsDead)
                        residents.RemoveAt(i);
                return residents.Count;
            }
        }

        public bool TrySpawn(CharacterCombat player, out BrainrotEnemy spawned)
        {
            spawned = null;
            if (!isActiveAndEnabled || ActiveCount >= population || prefabs == null || prefabs.Length == 0 ||
                spawnPoints == null || spawnPoints.Length == 0) return false;
            int prefabStart = Random.Range(0, prefabs.Length);
            BrainrotEnemy prefab = null;
            for (int i = 0; i < prefabs.Length; i++)
                if (prefabs[(prefabStart + i) % prefabs.Length]) { prefab = prefabs[(prefabStart + i) % prefabs.Length]; break; }
            if (!prefab) return false;
            var capsule = prefab.GetComponent<CharacterController>();
            float radius = capsule ? capsule.radius : .5f;
            float height = capsule ? capsule.height : 2;
            int start = Random.Range(0, spawnPoints.Length);
            for (int i = 0; i < spawnPoints.Length; i++)
            {
                Transform point = spawnPoints[(start + i) % spawnPoints.Length];
                if (!point || Reserved(point)) continue;
                if (!Physics.Raycast(point.position + Vector3.up * 3, Vector3.down, out var ground, 8,
                    groundMask, QueryTriggerInteraction.Ignore) || ground.normal.y < .7f) continue;
                Vector3 position = ground.point + Vector3.up * .06f;
                if (player && (position - player.transform.position).sqrMagnitude < minimumPlayerDistance * minimumPlayerDistance) continue;
                if (Physics.CheckCapsule(position + Vector3.up * (radius + .08f),
                    position + Vector3.up * Mathf.Max(radius + .08f, height - radius), radius,
                    clearanceMask, QueryTriggerInteraction.Ignore)) continue;
                spawned = Instantiate(prefab, position, point.rotation, transform);
                spawned.name = prefab.name;
                spawned.ApplyLevel(Random.Range(Mathf.Max(1, minimumLevel), Mathf.Max(minimumLevel, maximumLevel) + 1));
                spawned.SetHome(position);
                residents.Add(new Resident { enemy = spawned, point = point });
                return true;
            }
            // A blocked/full point set is retried at the next population review, never in a frame loop.
            return false;
        }

        bool Reserved(Transform point)
        {
            for (int i = 0; i < residents.Count; i++) if (residents[i].point == point) return true;
            return false;
        }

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
            minimumLevel = Mathf.Clamp(minimumLevel, 1, 10000);
            maximumLevel = Mathf.Clamp(maximumLevel, minimumLevel, 10000);
        }
    }
}
