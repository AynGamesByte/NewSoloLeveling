using System.Collections.Generic;
using UnityEngine;

namespace SoloLeveling.Brainrots
{
    public sealed class BrainrotPickup : MonoBehaviour
    {
        static readonly List<BrainrotPickup> active = new List<BrainrotPickup>();
        public static IReadOnlyList<BrainrotPickup> Active => active;
        public Transform visualAnchor;
        public TextMesh label;
        public BrainrotInfoView infoView;
        [Min(1)] public float lifetime = 120;
        public BrainrotInstance Item { get; private set; }
        public BrainrotDatabase Database { get; private set; }
        public float RemainingSeconds => Mathf.Max(0, expires - Time.time);
        GameObject visual;
        float expires;
        bool claimed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetRegistry() => active.Clear();
        void OnEnable() { if (!active.Contains(this)) active.Add(this); }
        void OnDisable() => active.Remove(this);
        void Update() { if (Item != null && Time.time >= expires) Destroy(gameObject); }

        public void Initialize(BrainrotDatabase database, BrainrotInstance item)
        {
            Database = database; Item = item; claimed = false;
            expires = Time.time + Mathf.Max(1, lifetime);
            if (visual) Destroy(visual);
            visual = BrainrotVisual.Create(database, item, visualAnchor ? visualAnchor : transform, 1.35f, 1.5f);
            if (infoView)
            {
                var economy = FindFirstObjectByType<BrainrotEconomy>();
                infoView.Bind(economy, database.GetBrainrot(item.definitionId), item.modId, this);
            }
            if (label) label.text = BrainrotVisual.Title(database, item) + "\nУдерживай E — забрать";
        }

        public bool TryCollect(BrainrotEconomy economy, int preferredSlot = -1)
        {
            if (claimed || Item == null || !economy) return false;
            claimed = true;
            if (!economy.TryAcquireAt(Item, preferredSlot)) { claimed = false; return false; }
            var definition = Database.GetBrainrot(Item.definitionId);
            if (definition && definition.pickupSfx)
                AudioSource.PlayClipAtPoint(definition.pickupSfx, transform.position, definition.pickupSfxVolume);
            active.Remove(this); gameObject.SetActive(false); Destroy(gameObject);
            return true;
        }

        public static BrainrotPickup Spawn(BrainrotPickup prefab, BrainrotDatabase database, BrainrotInstance item, Vector3 position)
        {
            if (!prefab || !database || item == null || !database.GetBrainrot(item.definitionId)) return null;
            if (Physics.Raycast(position + Vector3.up * 3, Vector3.down, out var hit, 12, 1 << 10, QueryTriggerInteraction.Ignore))
                position.y = hit.point.y + .08f;
            var pickup = Instantiate(prefab, position, Quaternion.identity);
            pickup.Initialize(database, item);
            return pickup;
        }
    }
}
