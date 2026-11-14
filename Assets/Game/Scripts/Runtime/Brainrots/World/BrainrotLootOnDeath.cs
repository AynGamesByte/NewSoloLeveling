using SoloLeveling.Combat;
using UnityEngine;

namespace SoloLeveling.Brainrots
{
    [RequireComponent(typeof(Health), typeof(BrainrotEnemy))]
    [DisallowMultipleComponent]
    public sealed class BrainrotLootOnDeath : MonoBehaviour
    {
        public BrainrotDatabase database;
        public BrainrotDefinition definition;
        public BrainrotPickup pickupPrefab;
        public BrainrotInfoView infoView;
        [Range(0, 1)] public float mutationChance = .03f;
        Health health;
        bool dropped;
        Renderer[] bodyRenderers;
        // A separate generator keeps economic rolls out of the spawner/combat random sequence.
        static System.Random mutations = new System.Random();
        void Awake() { health = GetComponent<Health>(); }
        void OnEnable() { dropped = false; if (health) health.Died += Drop; }
        void OnDisable() { if (health) health.Died -= Drop; }
        void Start()
        {
            if (!infoView) return;
            infoView.Bind(FindFirstObjectByType<BrainrotEconomy>(), definition);
            foreach (var child in GetComponentsInChildren<Transform>(true))
                if (child.name == "Model") { bodyRenderers = child.GetComponentsInChildren<Renderer>(); break; }
            PositionInfo();
        }
        void LateUpdate() { if (infoView && !dropped) PositionInfo(); }
        void PositionInfo()
        {
            if (bodyRenderers == null || bodyRenderers.Length == 0) return;
            float top = transform.position.y;
            for (int i = 0; i < bodyRenderers.Length; i++)
                if (bodyRenderers[i]) top = Mathf.Max(top, bodyRenderers[i].bounds.max.y);
            infoView.transform.position = new Vector3(transform.position.x, top + .95f, transform.position.z);
        }
        void Drop()
        {
            if (dropped || !definition || !database || !pickupPrefab) return;
            dropped = true;
            if (infoView) infoView.gameObject.SetActive(false);
            string modId = null;
            if (database.mods.Count > 0 && mutations.NextDouble() < mutationChance)
            {
                var mod = database.mods[mutations.Next(database.mods.Count)];
                if (mod) modId = mod.id;
            }
            // Captured items begin at economic level one, as in EscapeWave. Enemy level remains untouched.
            BrainrotPickup.Spawn(pickupPrefab, database, new BrainrotInstance(definition.id, modId), transform.position);
        }
    }
}
