using System;
using System.Collections.Generic;
using System.Globalization;
using SoloLeveling.Combat;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace SoloLeveling.Brainrots
{
    // All static visuals and references are authored in the Editor.
    [DefaultExecutionOrder(50)]
    public sealed class BrainrotEconomyUI : MonoBehaviour
    {
        public BrainrotEconomy economy;
        public BrainrotWorldController world;
        public PlayerController playerInput;
        public CharacterProgressionUI progressionUI;
        public GameObject panel, inventoryPage, collectionPage, confirmation;
        public TMP_Text currency, capacityLabel, interactionHint, messageLabel, inventorySummary, slotSummary, collectionSummary, confirmationLabel;
        public UnityEngine.UI.Button openButton, closeButton, inventoryTab, collectionTab, collectAllButton, capacityButton;
        public UnityEngine.UI.Button placeButton, takeButton, upgradeButton, collectButton, sellInventoryButton, sellSlotButton, dropButton;
        public UnityEngine.UI.Button confirmButton, cancelButton;
        public UnityEngine.UI.Button[] rewardButtons;
        public TMP_Text[] rewardLabels;
        public RectTransform inventoryContent, slotContent, collectionContent;
        public BrainrotListRow rowPrefab;

        public int SelectedInventoryIndex { get; private set; }
        public bool IsOpen => panel && panel.activeSelf;
        readonly List<BrainrotListRow> inventoryRows = new List<BrainrotListRow>();
        readonly List<BrainrotListRow> slotRows = new List<BrainrotListRow>();
        readonly List<BrainrotListRow> indexRows = new List<BrainrotListRow>();
        readonly List<UnityEngine.Events.UnityAction> rewardActions = new List<UnityEngine.Events.UnityAction>();
        string selectedSlot, pendingSaleId, interactionText = "";
        bool bound, collectionSelected, pendingSlotSale;
        int indexDiscoveryCount = -1;
        float messageUntil;
        CursorLockMode previousCursor;
        bool previousCursorVisible;

        void Start()
        {
            if (panel) panel.SetActive(false);
            if (confirmation) confirmation.SetActive(false);
            Bind();
        }

        void OnEnable() { if (bound && economy) economy.Changed += Refresh; }
        void OnDisable()
        {
            SetOpen(false);
            if (bound && economy) economy.Changed -= Refresh;
        }
        void OnDestroy()
        {
            if (!bound) return;
            Listen(false);
        }

        void Bind()
        {
            if (bound || !economy || !panel || !rowPrefab) return;
            if (!playerInput) playerInput = FindFirstObjectByType<PlayerController>();
            if (!progressionUI) progressionUI = FindFirstObjectByType<CharacterProgressionUI>();
            bound = true;
            economy.Changed += Refresh;
            Listen(true);
            Refresh();
        }

        void Listen(bool add)
        {
            Listener(openButton, Toggle, add); Listener(closeButton, Close, add);
            Listener(inventoryTab, ShowInventory, add); Listener(collectionTab, ShowCollection, add);
            Listener(collectAllButton, CollectAll, add); Listener(capacityButton, UpgradeCapacity, add);
            Listener(placeButton, Place, add); Listener(takeButton, Take, add);
            Listener(upgradeButton, Upgrade, add); Listener(collectButton, Collect, add);
            Listener(sellInventoryButton, SellInventory, add); Listener(sellSlotButton, SellSlot, add);
            Listener(dropButton, Drop, add); Listener(confirmButton, ConfirmSale, add); Listener(cancelButton, CancelSale, add);
            if (rewardButtons == null) return;
            if (add)
            {
                for (int i = 0; i < rewardButtons.Length; i++)
                {
                    int index = i;
                    UnityEngine.Events.UnityAction action = () => ClaimReward(index);
                    rewardActions.Add(action);
                    Listener(rewardButtons[i], action, true);
                }
            }
            else
                for (int i = 0; i < rewardButtons.Length && i < rewardActions.Count; i++)
                    Listener(rewardButtons[i], rewardActions[i], false);
        }

        static void Listener(UnityEngine.UI.Button button, UnityEngine.Events.UnityAction action, bool add)
        {
            if (!button) return;
            if (add) button.onClick.AddListener(action);
            else button.onClick.RemoveListener(action);
        }

        void Update()
        {
            if (!bound) return;
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.bKey.wasPressedThisFrame) Toggle();
                else if (IsOpen && keyboard.escapeKey.wasPressedThisFrame)
                {
                    if (confirmation && confirmation.activeSelf) CancelSale(); else Close();
                }
            }
            if (IsOpen && progressionUI && progressionUI.IsOpen)
            {
                progressionUI.SetOpen(false);
                if (playerInput) playerInput.SetUIInputBlocked(true);
                Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            }
            if (messageUntil > 0 && Time.unscaledTime >= messageUntil)
            {
                messageUntil = 0;
                if (messageLabel) messageLabel.text = "";
                if (interactionHint) interactionHint.text = interactionText;
            }
        }

        public void SetOpen(bool open)
        {
            if (!panel || open == IsOpen || open && !bound) return;
            if (open)
            {
                if (progressionUI && progressionUI.IsOpen) progressionUI.SetOpen(false);
                previousCursor = Cursor.lockState; previousCursorVisible = Cursor.visible;
                panel.SetActive(true);
                if (playerInput) playerInput.SetUIInputBlocked(true);
                Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
                Refresh();
                if (EventSystem.current && closeButton) EventSystem.current.SetSelectedGameObject(closeButton.gameObject);
            }
            else
            {
                CancelSale(); panel.SetActive(false);
                bool anotherOpen = progressionUI && progressionUI.IsOpen;
                if (playerInput) playerInput.SetUIInputBlocked(anotherOpen);
                Cursor.lockState = anotherOpen ? CursorLockMode.None : previousCursor;
                Cursor.visible = anotherOpen || previousCursorVisible;
                if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            }
        }

        public void SetContextSlot(string slotId)
        {
            selectedSlot = economy ? economy.GetSlot(slotId)?.slotId ?? slotId?.Trim().ToLowerInvariant() : slotId;
            ShowInventory();
            SetOpen(true);
            Refresh();
        }

        public void ShowMessage(string text)
        {
            messageUntil = Time.unscaledTime + 3.5f;
            if (messageLabel) messageLabel.text = text;
            if (interactionHint) interactionHint.text = text;
        }

        public void SetInteractionPrompt(string text)
        {
            interactionText = text ?? "";
            if (interactionHint && messageUntil <= 0 && interactionHint.text != interactionText) interactionHint.text = interactionText;
        }

        void Toggle() => SetOpen(!IsOpen);
        void Close() => SetOpen(false);
        void ShowInventory() { collectionSelected = false; RefreshPages(); }
        void ShowCollection() { collectionSelected = true; RefreshPages(); Refresh(); }
        void RefreshPages()
        {
            CancelSale();
            if (inventoryPage) inventoryPage.SetActive(!collectionSelected);
            if (collectionPage) collectionPage.SetActive(collectionSelected);
            if (inventoryTab) inventoryTab.interactable = collectionSelected;
            if (collectionTab) collectionTab.interactable = !collectionSelected;
        }

        bool BaseAllowed => world && world.CanManageBase;
        BrainrotInstance SelectedItem => economy != null && SelectedInventoryIndex >= 0 && SelectedInventoryIndex < economy.Inventory.Count
            ? economy.Inventory[SelectedInventoryIndex] : null;
        BrainrotInstance SlotItem => economy != null ? economy.GetSlot(selectedSlot)?.current : null;

        public void Refresh()
        {
            if (!economy || !economy.database) return;
            if (currency) currency.text = "$ " + Number(economy.Money) + "    КРИСТАЛЛЫ " + Number(economy.Gems);
            if (capacityLabel) capacityLabel.text = "РЮКЗАК " + economy.Inventory.Count + " / " + economy.Capacity;
            if (!IsOpen) return;
            RefreshPagesWithoutClosingConfirmation();
            SelectedInventoryIndex = Mathf.Clamp(SelectedInventoryIndex, 0, Mathf.Max(0, economy.Inventory.Count - 1));
            if (string.IsNullOrEmpty(selectedSlot) && economy.Slots.Count > 0) selectedSlot = economy.Slots[0].slotId;
            if (collectionSelected) RefreshCollection();
            else { RefreshInventory(); RefreshSlots(); RefreshDetails(); }
            if (collectAllButton) collectAllButton.interactable = BaseAllowed;
            if (capacityButton)
            {
                bool maximum = economy.Capacity >= economy.maximumCapacity;
                capacityButton.interactable = BaseAllowed && !maximum && economy.Money >= economy.CapacityUpgradeCost;
                SetButtonText(capacityButton, maximum ? "РЮКЗАК: МАКСИМУМ" : "+ МЕСТО · $ " + Number(economy.CapacityUpgradeCost));
            }
        }

        void RefreshPagesWithoutClosingConfirmation()
        {
            if (inventoryPage) inventoryPage.SetActive(!collectionSelected);
            if (collectionPage) collectionPage.SetActive(collectionSelected);
        }

        void EnsureRows(List<BrainrotListRow> rows, RectTransform content, int count, Action<BrainrotListRow> click)
        {
            if (!content || !rowPrefab) return;
            while (rows.Count < count)
            {
                var row = Instantiate(rowPrefab, content, false);
                row.Index = rows.Count; row.Clicked += click; rows.Add(row);
            }
            for (int i = 0; i < rows.Count; i++) rows[i].gameObject.SetActive(i < count);
        }

        void RefreshInventory()
        {
            EnsureRows(inventoryRows, inventoryContent, economy.Inventory.Count, SelectInventory);
            for (int i = 0; i < economy.Inventory.Count && i < inventoryRows.Count; i++)
            {
                var instance = economy.Inventory[i]; var def = economy.database.GetBrainrot(instance.definitionId);
                inventoryRows[i].Present(Name(instance), "УР. " + instance.level + " · " + RarityName(def ? def.rarity : 0) + " · $ " + Number(Income(instance)) + "/с",
                    def ? def.icon : null, i == SelectedInventoryIndex);
            }
        }

        void RefreshSlots()
        {
            EnsureRows(slotRows, slotContent, economy.Slots.Count, SelectSlot);
            for (int i = 0; i < economy.Slots.Count && i < slotRows.Count; i++)
            {
                var state = economy.Slots[i]; var instance = state.current;
                var def = instance == null ? null : economy.database.GetBrainrot(instance.definitionId);
                slotRows[i].Present(SlotName(state.slotId), instance == null ? "Пусто · выберите брейнрота" : Name(instance) + " · $ " + Number(instance.storedMoney),
                    def ? def.icon : null, state.slotId == selectedSlot);
            }
        }

        void RefreshDetails()
        {
            var inventory = SelectedItem; var placed = SlotItem;
            if (inventorySummary) inventorySummary.text = inventory == null ? "РЮКЗАК ПУСТ\nПобедите брейнрота и подберите добычу."
                : "В РЮКЗАКЕ\n" + Details(inventory);
            if (slotSummary) slotSummary.text = SlotName(selectedSlot) + "\n" + (placed == null ? "Пустой загон\nУстановите выбранного брейнрота для дохода."
                : Details(placed) + "\nНАКОПЛЕНО  $ " + Number(placed.storedMoney))
                + (BaseAllowed ? "" : "\n<color=#FFD557>Для управления вернитесь на базу.</color>");
            if (placeButton) placeButton.interactable = BaseAllowed && inventory != null && economy.GetSlot(selectedSlot) != null;
            if (takeButton) takeButton.interactable = BaseAllowed && placed != null && economy.Inventory.Count < economy.Capacity;
            long upgradeCost = UpgradeCost(placed);
            if (upgradeButton)
            {
                upgradeButton.interactable = BaseAllowed && placed != null && placed.level < int.MaxValue && economy.Money >= upgradeCost;
                SetButtonText(upgradeButton, "УЛУЧШИТЬ · $ " + Number(upgradeCost));
            }
            if (collectButton) collectButton.interactable = BaseAllowed && placed != null && placed.storedMoney >= 1;
            if (sellInventoryButton) sellInventoryButton.interactable = BaseAllowed && inventory != null;
            if (sellSlotButton) sellSlotButton.interactable = BaseAllowed && placed != null;
            if (dropButton) dropButton.interactable = world && inventory != null;
        }

        void RefreshCollection()
        {
            var definitions = economy.database.brainrots;
            if (collectionSummary) collectionSummary.text = "ОТКРЫТО " + economy.DiscoveredCount + " / " + definitions.Count
                + " · Сохраняйте находки на базе и собирайте редкости.";
            if (indexDiscoveryCount != economy.DiscoveredCount || indexRows.Count != definitions.Count)
            {
                EnsureRows(indexRows, collectionContent, definitions.Count, SelectIndex);
                for (int i = 0; i < definitions.Count && i < indexRows.Count; i++)
                {
                    var def = definitions[i]; if (!def) continue;
                    bool discovered = economy.IsDiscovered(def.id);
                    indexRows[i].Present(discovered ? def.displayName : "НЕ ОТКРЫТО", RarityName(def.rarity)
                        + (discovered ? " · $ " + Number(def.baseIncomePerSec) + "/с" : " · Найдите и сохраните на базе"),
                        discovered ? def.icon : null, false, discovered);
                }
                indexDiscoveryCount = economy.DiscoveredCount;
            }
            for (int i = 0; rewardButtons != null && i < rewardButtons.Length; i++)
            {
                var rarity = (BrainrotRarity)i;
                int found = economy.GetDiscoveredCount(rarity), total = economy.GetTotalCount(rarity);
                bool claimed = economy.HasClaimedRarityReward(rarity);
                if (rewardButtons[i]) rewardButtons[i].interactable = !claimed && total > 0 && found >= total;
                if (rewardLabels != null && i < rewardLabels.Length && rewardLabels[i])
                    rewardLabels[i].text = RarityName(rarity) + " · " + found + "/" + total + "\n"
                        + (claimed ? "НАГРАДА ПОЛУЧЕНА" : "ПОЛУЧИТЬ " + RewardAmount(i) + " КРИСТАЛЛОВ");
            }
        }

        void SelectInventory(BrainrotListRow row) { SelectedInventoryIndex = row.Index; CancelSale(); Refresh(); }
        void SelectSlot(BrainrotListRow row)
        {
            if (row.Index < economy.Slots.Count) selectedSlot = economy.Slots[row.Index].slotId;
            CancelSale(); Refresh();
        }
        void SelectIndex(BrainrotListRow row) { }
        void Place() { if (BaseAllowed) Result(economy.TryPlace(selectedSlot, SelectedInventoryIndex), "Брейнрот установлен."); }
        void Take() { if (BaseAllowed) Result(economy.TryTake(selectedSlot), "Брейнрот в рюкзаке."); }
        void Upgrade() { if (BaseAllowed) Result(economy.TryUpgrade(selectedSlot), "Уровень повышен."); }
        void Collect() { if (BaseAllowed) ShowMessage("Собрано $ " + Number(economy.Collect(selectedSlot))); }
        void CollectAll() { if (BaseAllowed) ShowMessage("Собрано $ " + Number(economy.CollectAll())); }
        void UpgradeCapacity() { if (BaseAllowed) Result(economy.TryUpgradeCapacity(), "Вместимость рюкзака увеличена."); }
        void Drop() { if (world) Result(world.DropSelected(SelectedInventoryIndex), "Брейнрот оставлен рядом."); }
        void ClaimReward(int index) { Result(economy.TryClaimRarityReward((BrainrotRarity)index), "Награда за коллекцию получена."); }
        void Result(bool success, string text) { ShowMessage(success ? text : "Действие недоступно. Проверьте деньги и место в рюкзаке."); Refresh(); }
        void SellInventory() => RequestSale(false);
        void SellSlot() => RequestSale(true);
        void RequestSale(bool slot)
        {
            if (!BaseAllowed || !confirmation) return;
            var instance = slot ? SlotItem : SelectedItem; if (instance == null) return;
            pendingSlotSale = slot; pendingSaleId = instance.instanceId;
            if (confirmationLabel) confirmationLabel.text = "ПРОДАТЬ БРЕЙНРОТА?\n" + Name(instance) + " · УР. " + instance.level
                + "\n$ " + Number(BrainrotSellPricing.GetSellPrice(economy.database, instance))
                + "\nПродажа удалит этот экземпляр.";
            confirmation.SetActive(true);
            if (EventSystem.current && cancelButton) EventSystem.current.SetSelectedGameObject(cancelButton.gameObject);
        }
        void ConfirmSale()
        {
            var instance = pendingSlotSale ? SlotItem : SelectedItem;
            bool valid = BaseAllowed && instance != null && instance.instanceId == pendingSaleId;
            bool success = valid && (pendingSlotSale ? economy.TrySellSlot(selectedSlot) : economy.TrySellInventory(SelectedInventoryIndex));
            CancelSale(); Result(success, "Брейнрот продан.");
        }
        void CancelSale()
        {
            pendingSaleId = null;
            bool wasOpen = confirmation && confirmation.activeSelf;
            if (confirmation) confirmation.SetActive(false);
            if (wasOpen && IsOpen && EventSystem.current && closeButton) EventSystem.current.SetSelectedGameObject(closeButton.gameObject);
        }

        string Name(BrainrotInstance instance)
        {
            if (instance == null) return "";
            var def = economy.database.GetBrainrot(instance.definitionId);
            var mod = economy.database.GetMod(instance.modId);
            return (mod ? mod.displayName + " · " : "") + (def ? def.displayName : instance.definitionId);
        }
        string Details(BrainrotInstance instance) => Name(instance) + "\nУР. " + instance.level + "  ·  $ " + Number(Income(instance))
            + "/с\nПРОДАЖА  $ " + Number(BrainrotSellPricing.GetSellPrice(economy.database, instance));
        double Income(BrainrotInstance instance)
        {
            var def = instance == null ? null : economy.database.GetBrainrot(instance.definitionId);
            return def ? BrainrotModRuntime.ApplyIncomeMultiplier(def.GetIncomePerSec(instance.level), economy.database.GetMod(instance.modId)) : 0;
        }
        long UpgradeCost(BrainrotInstance instance)
        {
            var def = instance == null ? null : economy.database.GetBrainrot(instance.definitionId);
            return def ? BrainrotEconomyMath.Ceiling(def.GetUpgradeCostForNextLevel(instance.level)) : 0;
        }
        static void SetButtonText(UnityEngine.UI.Button button, string text)
        { var label = button.GetComponentInChildren<TMP_Text>(true); if (label && label.text != text) label.text = text; }
        static int RewardAmount(int rarity) => rarity == 0 ? 1 : rarity == 1 ? 3 : rarity == 2 ? 5 : rarity == 3 ? 7 : rarity == 4 ? 10 : rarity == 5 ? 15 : 30;
        public static string RarityName(BrainrotRarity rarity)
        {
            switch ((int)rarity)
            {
                case 0: return "ОБЫЧНЫЕ"; case 1: return "НЕОБЫЧНЫЕ"; case 2: return "РЕДКИЕ"; case 3: return "ЭПИЧЕСКИЕ";
                case 4: return "ЛЕГЕНДАРНЫЕ"; case 5: return "МИФИЧЕСКИЕ"; case 6: return "КОСМИЧЕСКИЕ"; default: return rarity.ToString();
            }
        }
        static string SlotName(string id)
        {
            if (string.IsNullOrEmpty(id)) return "ВЫБЕРИТЕ ЗАГОН";
            string[] names = { "ЛЕС", "ХВОЙНЫЙ ЛЕС", "ОСЕНЬ", "ЗИМА", "МЁРТВЫЙ ЛЕС", "ВУЛКАН", "ПУСТЫНЯ", "КРИСТАЛЛЫ" };
            for (int i = 0; i < names.Length; i++) if (id.StartsWith("Pen_" + (i + 1).ToString("00"), StringComparison.OrdinalIgnoreCase)) return names[i];
            return id;
        }
        public static string Number(double value)
        {
            if (double.IsNaN(value) || value < 0) value = 0;
            if (value >= 1e15) return (value / 1e15).ToString("0.##", CultureInfo.InvariantCulture) + "Qa";
            if (value >= 1e12) return (value / 1e12).ToString("0.##", CultureInfo.InvariantCulture) + "T";
            if (value >= 1e9) return (value / 1e9).ToString("0.##", CultureInfo.InvariantCulture) + "B";
            if (value >= 1e6) return (value / 1e6).ToString("0.##", CultureInfo.InvariantCulture) + "M";
            if (value >= 1e3) return (value / 1e3).ToString("0.##", CultureInfo.InvariantCulture) + "K";
            return value.ToString(value < 10 ? "0.##" : "0", CultureInfo.InvariantCulture);
        }
    }
}
