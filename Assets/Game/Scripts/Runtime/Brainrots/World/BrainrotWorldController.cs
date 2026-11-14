using SoloLeveling.Combat;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SoloLeveling.Brainrots
{
    [DefaultExecutionOrder(20)]
    public sealed class BrainrotWorldController : MonoBehaviour
    {
        public BrainrotEconomy economy;
        public BrainrotEconomyUI ui; // Retained for the disabled legacy window's serialized references.
        public BrainrotHotbarUI hotbar;
        public PlayerController player;
        public BrainrotPickup pickupPrefab;
        public BrainrotBaseSlot[] baseSlots;
        public Transform baseCenter;
        public Transform[] carryAnchors;
        public Transform heldAnchor;
        public BrainrotInfoView heldInfo;
        [Min(1)] public float interactionDistance = 3.4f;
        [Min(.1f)] public float holdSeconds = .45f;
        [Min(1)] public float baseManagementRadius = 24;
        public bool CanManageBase => player && baseCenter && (player.transform.position - baseCenter.position).sqrMagnitude <= baseManagementRadius * baseManagementRadius;
        public bool CanManageSlot(string id) => CanManageBase && economy && economy.GetSlot(id) != null;
        public float HoldProgress => Mathf.Clamp01(held / Mathf.Max(.1f, holdSeconds));
        public int SelectedIndex => hotbar ? hotbar.SelectedIndex : 0;
        public BrainrotInstance SelectedItem => economy && SelectedIndex >= 0 && SelectedIndex < economy.Inventory.Count ? economy.Inventory[SelectedIndex] : null;
        GameObject carriedVisual;
        string carriedId;
        BrainrotPickup nearestPickup;
        BrainrotBaseSlot nearestSlot;
        Object holdTarget;
        float held;
        bool consumedPress;
        Health health;

        void Start()
        {
            BindBaseSlots();
            if (economy) { economy.Changed += RefreshCarry; RefreshCarry(); }
            if (hotbar) hotbar.SelectionChanged += Selected;
            if (player) { health = player.GetComponent<Health>(); if (health) health.Died += DropAll; }
        }
        void BindBaseSlots()
        {
            if (!economy || economy.slotIds == null) return;
            bool missing = baseSlots == null || baseSlots.Length != economy.slotIds.Length;
            if (!missing)
                for (int i = 0; i < baseSlots.Length; i++)
                    if (!baseSlots[i] || !string.Equals(baseSlots[i].slotId, economy.slotIds[i], System.StringComparison.OrdinalIgnoreCase))
                    { missing = true; break; }
            if (missing)
            {
                // Applying a base prefab can replace component IDs and strip external scene references.
                // Recover its existing slots by persistent save ID; never rebuild or move the scenery.
                var candidates = FindObjectsByType<BrainrotBaseSlot>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                baseSlots = new BrainrotBaseSlot[economy.slotIds.Length];
                for (int i = 0; i < baseSlots.Length; i++)
                {
                    foreach (var candidate in candidates)
                    {
                        if (candidate.gameObject.scene != gameObject.scene
                            || !string.Equals(candidate.slotId, economy.slotIds[i], System.StringComparison.OrdinalIgnoreCase)) continue;
                        if (baseSlots[i])
                        {
                            baseSlots[i] = null;
                            Debug.LogWarning("Multiple brainrot pens use the same slot ID: " + economy.slotIds[i], this);
                            break;
                        }
                        baseSlots[i] = candidate;
                    }
                    if (!baseSlots[i]) Debug.LogWarning("Brainrot pen binding is missing: " + economy.slotIds[i], this);
                }
            }
            foreach (var slot in baseSlots) if (slot) slot.Bind(economy);
        }
        void OnDestroy()
        {
            if (economy) economy.Changed -= RefreshCarry;
            if (hotbar) hotbar.SelectionChanged -= Selected;
            if (health) health.Died -= DropAll;
        }
        void Selected(int index) { held = 0; holdTarget = null; RefreshCarry(); }
        void RefreshCarry()
        {
            var item = SelectedItem;
            string id = item != null ? item.instanceId : null;
            if (id != carriedId)
            {
                carriedId = id;
                if (carriedVisual) Destroy(carriedVisual);
                if (item != null && heldAnchor)
                    carriedVisual = BrainrotVisual.Create(economy.database, item, heldAnchor, 1.05f, 1.2f);
                if (heldInfo)
                {
                    heldInfo.gameObject.SetActive(item != null);
                    if (item != null) heldInfo.Bind(economy, economy.database.GetBrainrot(item.definitionId), item.modId);
                }
            }
            if (heldInfo && item == null) heldInfo.gameObject.SetActive(false);
        }
        void Update()
        {
            var keyboard = Keyboard.current;
            AdvanceInteractionHold(Time.deltaTime, keyboard != null && keyboard.eKey.isPressed);
        }

        // Shared by keyboard input and focused integration checks: range and one-press rules cannot be bypassed.
        public bool AdvanceInteractionHold(float seconds, bool keyHeld)
        {
            if (!keyHeld) { consumedPress = false; held = 0; }
            if (!player || !economy || !hotbar || player.UIInputBlocked || health && health.IsDead)
            { ResetTarget(); return false; }
            FindNearest();
            Object target = nearestPickup ? (Object)nearestPickup : nearestSlot;
            if (target != holdTarget) { holdTarget = target; held = 0; }
            if (!target) { hotbar.HidePrompt(); return false; }
            string action;
            bool allowed;
            Transform displayTarget;
            if (nearestPickup)
            {
                action = "Взять"; allowed = economy.CarriedCount < economy.Capacity;
                displayTarget = nearestPickup.transform;
            }
            else
            {
                var placed = economy.GetSlot(nearestSlot.slotId)?.current;
                action = placed != null ? SelectedItem != null ? "Поменять" : "Забрать" : "Установить";
                allowed = CanManageSlot(nearestSlot.slotId) && (placed != null || SelectedItem != null);
                displayTarget = nearestSlot.visualAnchor;
                if (placed == null && SelectedItem == null) { hotbar.HidePrompt(); held = 0; return false; }
            }
            if (keyHeld && !consumedPress && allowed && !float.IsNaN(seconds) && !float.IsInfinity(seconds))
                held += Mathf.Max(0, seconds);
            hotbar.ShowPrompt(displayTarget, allowed ? action : "Нет места", HoldProgress, allowed);
            if (!keyHeld || consumedPress || !allowed || held < holdSeconds) return false;
            consumedPress = true; held = 0;
            bool success = nearestPickup ? CollectPickup(nearestPickup) : InteractSlot(nearestSlot);
            if (!success) hotbar.ShowMessage("Не удалось выполнить действие. Подойди ближе или освободи слот.");
            return success;
        }
        void ResetTarget()
        {
            held = 0; holdTarget = null; nearestPickup = null; nearestSlot = null;
            if (hotbar) hotbar.HidePrompt();
        }
        void FindNearest()
        {
            nearestPickup = null; nearestSlot = null;
            float best = interactionDistance * interactionDistance;
            Vector3 origin = player.transform.position;
            var pickups = BrainrotPickup.Active;
            for (int i = 0; i < pickups.Count; i++)
            {
                var pickup = pickups[i];
                if (!pickup || pickup.Item == null || !pickup.isActiveAndEnabled) continue;
                float distance = (pickup.transform.position - origin).sqrMagnitude;
                if (distance < best) { best = distance; nearestPickup = pickup; }
            }
            if (baseSlots == null || !CanManageBase) return;
            for (int i = 0; i < baseSlots.Length; i++)
            {
                var slot = baseSlots[i];
                if (!slot || !slot.isActiveAndEnabled || !slot.interactionAnchor) continue;
                if (economy.GetSlot(slot.slotId)?.current == null && SelectedItem == null) continue;
                float distance = (slot.interactionAnchor.position - origin).sqrMagnitude;
                if (distance < best) { best = distance; nearestSlot = slot; nearestPickup = null; }
            }
        }
        bool CollectPickup(BrainrotPickup pickup)
        {
            var item = pickup.Item;
            if (!pickup.TryCollect(economy, SelectedIndex)) return false;
            for (int i = 0; i < economy.Inventory.Count; i++)
                if (economy.Inventory[i] == item) { hotbar.Select(i); break; }
            hotbar.ShowMessage("Брейнрот взят");
            return true;
        }
        bool InteractSlot(BrainrotBaseSlot slot)
        {
            if (!slot || !CanManageSlot(slot.slotId)) return false;
            bool carrying = SelectedItem != null;
            bool occupied = economy.GetSlot(slot.slotId)?.current != null;
            bool success = carrying ? economy.TryPlace(slot.slotId, SelectedIndex) : economy.TryTakeAt(slot.slotId, SelectedIndex);
            if (success) hotbar.ShowMessage(carrying ? occupied ? "Брейнроты поменяны" : "Брейнрот установлен" : "Брейнрот взят из загона");
            return success;
        }
        public bool DropSelected(int index)
        {
            if (!player || !economy || !pickupPrefab || index < 0 || index >= economy.Inventory.Count || economy.Inventory[index] == null) return false;
            var pickup = BrainrotPickup.Spawn(pickupPrefab, economy.database, economy.Inventory[index], player.transform.position + player.transform.forward * 1.7f);
            if (!pickup) return false;
            if (economy.TryRemoveInventory(index, out _)) return true;
            Destroy(pickup.gameObject); return false;
        }
        void DropAll()
        {
            ResetTarget();
            if (!economy) return;
            for (int i = 0; i < economy.Inventory.Count; i++)
                if (economy.Inventory[i] != null) DropSelected(i);
        }
    }
}
