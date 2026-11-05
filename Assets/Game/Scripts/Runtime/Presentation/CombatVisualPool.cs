using System.Collections.Generic;
using UnityEngine;

namespace SoloLeveling.Combat
{
    // Owned by the existing CombatFeedback. Fixed warm pools, no Instantiate during combat.
    internal sealed class CombatVisualPool
    {
        sealed class Slot
        {
            public GameObject root;
            public ParticleSystem[] particles;
            public float starts, ends;
            public bool busy, playing;
        }
        readonly Dictionary<GameObject, Slot[]> pools = new Dictionary<GameObject, Slot[]>();
        readonly Transform parent;
        public int ActiveCount { get; private set; }
        public int Capacity { get; private set; }

        public CombatVisualPool(CombatVisualProfile profile, Transform owner)
        {
            // Retire serialized instances left behind by an Editor script reload before
            // warming the new managed cache. Normal enable/disable keeps the existing pool.
            var retired = owner.Find("Purchased VFX Pool");
            if (retired)
            {
                retired.name = "Retired VFX Pool";
                retired.gameObject.SetActive(false);
                Object.Destroy(retired.gameObject);
            }
            parent = new GameObject("Purchased VFX Pool").transform;
            parent.SetParent(owner, false);
            foreach (var accent in profile.accents)
                foreach (var layer in accent.layers)
                {
                    if (!layer.prefab || pools.ContainsKey(layer.prefab)) continue;
                    var slots = new Slot[Mathf.Clamp(layer.poolSize, 1, 12)];
                    for (int i = 0; i < slots.Length; i++)
                    {
                        var root = Object.Instantiate(layer.prefab, parent);
                        var particles = root.GetComponentsInChildren<ParticleSystem>(true);
                        foreach (var ps in particles) ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                        root.SetActive(false);
                        slots[i] = new Slot { root = root, particles = particles };
                    }
                    pools.Add(layer.prefab, slots); Capacity += slots.Length;
                }
        }

        public void Play(CombatVisualProfile.Layer layer, Vector3 point, Quaternion orientation, float scale)
        {
            if (!layer.prefab || !pools.TryGetValue(layer.prefab, out var slots)) return;
            Slot slot = slots[0];
            foreach (var candidate in slots)
            {
                if (!candidate.busy) { slot = candidate; break; }
                if (candidate.ends < slot.ends) slot = candidate;
            }
            Clear(slot);
            slot.root.transform.SetPositionAndRotation(point + orientation * layer.offset,
                orientation * Quaternion.Euler(layer.rotation));
            slot.root.transform.localScale = Vector3.one * Mathf.Clamp(scale * layer.size, .05f, 6);
            slot.starts = Time.unscaledTime + Mathf.Max(0, layer.delay);
            slot.ends = slot.starts + Mathf.Clamp(layer.lifetime, .05f, 3);
            slot.busy = true;
            if (layer.delay <= 0) Start(slot);
        }

        static void Start(Slot slot)
        {
            slot.root.SetActive(true);
            foreach (var ps in slot.particles) ps.Play(false);
            slot.playing = true;
        }

        public void Tick()
        {
            ActiveCount = 0;
            float now = Time.unscaledTime;
            foreach (var slots in pools.Values)
                foreach (var slot in slots)
                {
                    if (!slot.busy) continue;
                    if (now >= slot.ends) { Clear(slot); continue; }
                    if (!slot.playing && now >= slot.starts) Start(slot);
                    ActiveCount++;
                }
        }

        static void Clear(Slot slot)
        {
            if (slot.playing)
                foreach (var ps in slot.particles) ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            slot.root.SetActive(false);
            slot.busy = slot.playing = false;
        }

        public void Clear()
        {
            foreach (var slots in pools.Values) foreach (var slot in slots) Clear(slot);
            ActiveCount = 0;
        }
    }
}
