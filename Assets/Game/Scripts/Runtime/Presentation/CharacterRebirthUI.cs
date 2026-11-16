using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace SoloLeveling.Combat
{
    // The editable prefab owns all visuals. This component only binds state and player actions.
    public sealed class CharacterRebirthUI : MonoBehaviour
    {
        public CharacterProgression progression;
        public CharacterProgressionUI progressionUI;
        public PlayerController playerInput;
        public bool openFromWorldOnly;
        public GameObject panel, confirmation;
        public UnityEngine.UI.Button openButton, closeButton, rebirthButton, confirmButton, cancelButton;
        public TMP_Text currentCount, nextCount, currentMultiplier, nextMultiplier, levelRequirement, status, actionLabel, hudLabel;
        public UnityEngine.UI.Image levelFill;
        public bool IsOpen => panel && panel.activeSelf;
        bool bound, started;
        CursorLockMode previousCursor;
        bool previousCursorVisible;

        void Start()
        {
            started = true;
            if (panel) panel.SetActive(false);
            if (confirmation) confirmation.SetActive(false);
            Bind();
        }
        void OnEnable() { if (started) Bind(); }
        void OnDisable()
        {
            SetOpen(false);
            if (!bound) return;
            if (progression) progression.Changed -= Refresh;
            if (openButton) openButton.onClick.RemoveListener(Toggle);
            closeButton.onClick.RemoveListener(Close);
            rebirthButton.onClick.RemoveListener(RequestRebirth);
            confirmButton.onClick.RemoveListener(ConfirmRebirth);
            cancelButton.onClick.RemoveListener(CancelRebirth);
            bound = false;
        }
        void Bind()
        {
            if (bound || !progression || !panel || !confirmation || !closeButton
                || !rebirthButton || !confirmButton || !cancelButton) return;
            progression.Changed += Refresh;
            if (openButton && !openFromWorldOnly) openButton.onClick.AddListener(Toggle);
            closeButton.onClick.AddListener(Close);
            rebirthButton.onClick.AddListener(RequestRebirth);
            confirmButton.onClick.AddListener(ConfirmRebirth);
            cancelButton.onClick.AddListener(CancelRebirth);
            bound = true;
            Refresh();
        }
        void Update()
        {
            if (!bound || Keyboard.current == null) return;
            if (!openFromWorldOnly && Keyboard.current.gKey.wasPressedThisFrame) Toggle();
            else if (IsOpen && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (confirmation.activeSelf) CancelRebirth();
                else Close();
            }
        }
        public void SetOpen(bool open)
        {
            if (!panel || open == IsOpen || open && !bound) return;
            if (open)
            {
                // Close the existing screen before taking ownership of its cursor/input lock.
                if (progressionUI && progressionUI.IsOpen) progressionUI.SetOpen(false);
                else if (playerInput && playerInput.UIInputBlocked) return;
                previousCursor = Cursor.lockState;
                previousCursorVisible = Cursor.visible;
                confirmation.SetActive(false);
                panel.SetActive(true);
                if (playerInput) playerInput.SetUIInputBlocked(true);
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                Refresh();
                Focus(rebirthButton.interactable ? rebirthButton : closeButton);
            }
            else
            {
                confirmation.SetActive(false);
                panel.SetActive(false);
                if (playerInput) playerInput.SetUIInputBlocked(false);
                Cursor.lockState = previousCursor;
                Cursor.visible = previousCursorVisible;
                if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            }
        }
        void Toggle() => SetOpen(!IsOpen);
        void Close() => SetOpen(false);
        void RequestRebirth()
        {
            if (!IsOpen || !progression.CanRebirth) return;
            confirmation.SetActive(true);
            Focus(cancelButton);
        }
        void CancelRebirth()
        {
            confirmation.SetActive(false);
            Focus(rebirthButton.interactable ? rebirthButton : closeButton);
        }
        void ConfirmRebirth()
        {
            if (!IsOpen || !confirmation.activeSelf) return;
            bool success = progression.TryRebirth();
            confirmation.SetActive(false);
            Refresh();
            if (success && status) status.text = "Перерождение выполнено.";
            Focus(closeButton);
        }
        void Refresh()
        {
            if (!bound) return;
            bool available = progression.CanRebirth;
            if (currentCount) currentCount.text = "Сейчас";
            if (nextCount) nextCount.text = "После";
            if (currentMultiplier) currentMultiplier.text = Multiplier(progression.ExperienceMultiplier) + " XP";
            if (nextMultiplier) nextMultiplier.text = Multiplier(progression.ExperienceMultiplier + .5) + " XP";
            if (levelRequirement) levelRequirement.text = "УРОВЕНЬ " + progression.Level + " / " + CharacterProgression.RebirthRequiredLevel;
            if (levelFill) levelFill.fillAmount = Mathf.Clamp01((float)progression.Level / CharacterProgression.RebirthRequiredLevel);
            rebirthButton.interactable = available;
            confirmButton.interactable = available;
            if (actionLabel) actionLabel.text = "ПЕРЕРОДИТЬСЯ";
            if (status) status.text = "После перерождения уровень будет сброшен.";
            if (hudLabel) hudLabel.text = "ПЕРЕРОЖДЕНИЕ\n" + Multiplier(progression.ExperienceMultiplier) + " XP  ·  "
                + (available ? "ДОСТУПНО!" : progression.Level + " / 20 ур.");
            if (!available && confirmation.activeSelf) CancelRebirth();
        }
        static string Multiplier(double value) => "×" + value.ToString("0.0", CultureInfo.InvariantCulture);
        static void Focus(UnityEngine.UI.Button button)
        {
            if (EventSystem.current && button) EventSystem.current.SetSelectedGameObject(button.gameObject);
        }
    }
}
