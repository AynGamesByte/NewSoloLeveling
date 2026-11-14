using System;
using SoloLeveling.Combat;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SoloLeveling.Brainrots
{
    [DefaultExecutionOrder(50)]
    public sealed class BrainrotHotbarUI : MonoBehaviour
    {
        public BrainrotEconomy economy;
        public PlayerController playerInput;
        public BrainrotHotbarSlot[] slots;
        public RectTransform prompt;
        public CanvasGroup promptGroup;
        public TMP_Text promptAction, message;
        public UnityEngine.UI.Image holdProgress;
        public Vector3 promptWorldOffset = new Vector3(0, 1.2f, 0);
        public int SelectedIndex { get; private set; }
        public event Action<int> SelectionChanged;
        Transform promptTarget;
        RectTransform canvasRect;
        Camera view;
        bool bound;
        float messageUntil;

        void Start()
        {
            var canvas = GetComponentInParent<Canvas>();
            if (canvas) canvasRect = canvas.transform as RectTransform;
            view = Camera.main;
            Bind(); HidePrompt();
            if (message) message.text = "";
        }
        void OnEnable() { if (canvasRect) Bind(); }
        void OnDisable()
        {
            if (bound && economy) economy.Changed -= Refresh;
            bound = false; HidePrompt();
        }
        void Bind()
        {
            if (bound || !economy) return;
            economy.Changed += Refresh; bound = true; Refresh();
        }
        public void Select(int index)
        {
            int next = Mathf.Clamp(index, 0, 4);
            if (next == SelectedIndex) return;
            SelectedIndex = next; Refresh(); SelectionChanged?.Invoke(next);
        }
        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && (!playerInput || !playerInput.UIInputBlocked))
            {
                if (keyboard.zKey.wasPressedThisFrame) Select((SelectedIndex + 4) % 5);
                else if (keyboard.xKey.wasPressedThisFrame) Select((SelectedIndex + 1) % 5);
            }
            if (messageUntil > 0 && Time.unscaledTime >= messageUntil)
            { messageUntil = 0; if (message) message.text = ""; }
        }
        void LateUpdate()
        {
            if (!prompt || !promptTarget || !view || !canvasRect) return;
            Vector3 point = view.WorldToScreenPoint(promptTarget.position + promptWorldOffset);
            if (promptGroup) promptGroup.alpha = point.z > 0 ? 1 : 0;
            if (point.z <= 0) return;
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, point, null, out local)) return;
            float width = prompt.rect.width * .5f + 12;
            float height = prompt.rect.height * .5f + 12;
            local.x = Mathf.Clamp(local.x, -canvasRect.rect.width * .5f + width, canvasRect.rect.width * .5f - width);
            local.y = Mathf.Clamp(local.y, -canvasRect.rect.height * .5f + height, canvasRect.rect.height * .5f - height);
            prompt.anchoredPosition = local;
        }
        void Refresh()
        {
            if (!economy || slots == null) return;
            for (int i = 0; i < slots.Length; i++)
            {
                if (!slots[i]) continue;
                var item = i < economy.Inventory.Count ? economy.Inventory[i] : null;
                var definition = item != null && economy.database ? economy.database.GetBrainrot(item.definitionId) : null;
                slots[i].Present(definition, i == SelectedIndex);
            }
        }
        public void ShowPrompt(Transform target, string action, float progress, bool interactable = true)
        {
            if (!target || !prompt) { HidePrompt(); return; }
            promptTarget = target;
            if (!prompt.gameObject.activeSelf) prompt.gameObject.SetActive(true);
            if (promptAction && promptAction.text != action) promptAction.text = action;
            if (promptAction) promptAction.color = interactable ? Color.white : new Color(.75f, .77f, .8f);
            if (holdProgress) holdProgress.fillAmount = interactable ? Mathf.Clamp01(progress) : 0;
            if (promptGroup) promptGroup.alpha = 1;
        }
        public void HidePrompt()
        {
            promptTarget = null;
            if (prompt) prompt.gameObject.SetActive(false);
        }
        public void ShowMessage(string text)
        {
            if (message) message.text = text;
            messageUntil = Time.unscaledTime + 2.5f;
        }
    }
}
