using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace SoloLeveling.Combat
{
    // Editable hierarchies are authored in the Editor, never built at runtime.
    public sealed class CharacterProgressionUI : MonoBehaviour
    {
        public CharacterCombat player;
        public GameObject panel;
        public UnityEngine.UI.Text summary, strengthValue, dexterityValue, postureValue, vitalityValue, equipment;
        public UnityEngine.UI.Button strengthButton, dexterityButton, postureButton, vitalityButton, closeButton;
        [Header("Optional styled progression view")]
        public RobloxProgressionView styledView;
        public CharacterRebirthUI rebirthUI;
        public bool openFromWorldOnly;
        [Header("Prototype progression test")]
        public bool enableTestProgression;
        public UnityEngine.UI.Button testProgressionButton;
        public bool IsOpen => panel && panel.activeSelf;
        CharacterStats stats;
        CharacterProgression progression;
        PlayerController input;
        bool started, bound;
        CursorLockMode previousCursor;
        bool previousCursorVisible;

        void Start()
        {
            started = true;
            Bind();
            if (panel) panel.SetActive(false);
        }
        void OnEnable() { if (started) Bind(); }
        void OnDisable()
        {
            SetOpen(false);
            if (!bound) return;
            stats.Changed -= Refresh;
            progression.Changed -= Refresh;
            strengthButton.onClick.RemoveListener(SpendStrength);
            dexterityButton.onClick.RemoveListener(SpendDexterity);
            postureButton.onClick.RemoveListener(SpendPosture);
            vitalityButton.onClick.RemoveListener(SpendVitality);
            closeButton.onClick.RemoveListener(Close);
            if (testProgressionButton) testProgressionButton.onClick.RemoveListener(GrantTestLevels);
            bound = false;
        }
        void Bind()
        {
            if (bound || !player || !panel || (styledView ? !styledView.Ready : !summary || !strengthValue || !dexterityValue || !postureValue
                || !vitalityValue || !equipment) || !strengthButton
                || !dexterityButton || !postureButton || !vitalityButton || !closeButton) return;
            stats = player.GetComponent<CharacterStats>();
            progression = player.GetComponent<CharacterProgression>();
            input = player.GetComponent<PlayerController>();
            if (!stats || !progression) return;
            stats.Changed += Refresh;
            progression.Changed += Refresh;
            strengthButton.onClick.AddListener(SpendStrength);
            dexterityButton.onClick.AddListener(SpendDexterity);
            postureButton.onClick.AddListener(SpendPosture);
            vitalityButton.onClick.AddListener(SpendVitality);
            closeButton.onClick.AddListener(Close);
            if (testProgressionButton) testProgressionButton.onClick.AddListener(GrantTestLevels);
            bound = true;
            Refresh();
        }
        void Update()
        {
            if (!bound || Keyboard.current == null) return;
            if (enableTestProgression && Keyboard.current.f8Key.wasPressedThisFrame) GrantTestLevels();
            if (!openFromWorldOnly && Keyboard.current.cKey.wasPressedThisFrame) SetOpen(!IsOpen);
            else if (IsOpen && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
        }
        public void SetOpen(bool open)
        {
            if (!panel || open == IsOpen || (open && !bound)) return;
            if (open)
            {
                if (rebirthUI && rebirthUI.IsOpen) rebirthUI.SetOpen(false);
                previousCursor = Cursor.lockState;
                previousCursorVisible = Cursor.visible;
                panel.SetActive(true);
                if (input) input.SetUIInputBlocked(true);
                Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
                Refresh();
                if (EventSystem.current) EventSystem.current.SetSelectedGameObject(
                    strengthButton.interactable ? strengthButton.gameObject : closeButton.gameObject);
            }
            else
            {
                panel.SetActive(false);
                if (input) input.SetUIInputBlocked(false);
                Cursor.lockState = previousCursor; Cursor.visible = previousCursorVisible;
                if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            }
        }
        void Close() => SetOpen(false);
        void SpendStrength() => Spend(CharacterAttribute.Strength);
        void SpendDexterity() => Spend(CharacterAttribute.Dexterity);
        void SpendPosture() => Spend(CharacterAttribute.Posture);
        void SpendVitality() => Spend(CharacterAttribute.Vitality);
        void Spend(CharacterAttribute attribute)
        {
            if (progression.TrySpendPoint(attribute) && styledView) styledView.PlayUpgrade(attribute);
        }
        public void GrantTestLevels()
        {
            if (!Application.isPlaying || !enableTestProgression || !bound || !progression) return;
            // Reuse normal XP/points events. Limit work to ten calls and never narrow an
            // out-of-range long XP cost to int or silently spend the granted points.
            for (int i = 0; i < 10 && !progression.IsMaxLevel; i++)
            {
                long remaining = progression.ExperienceToNextLevel - progression.Experience;
                if (remaining <= 0 || remaining > int.MaxValue) break;
                int before = progression.Level;
                progression.AddExperience((int)remaining);
                if (progression.Level <= before) break;
            }
            Refresh();
        }
        void Refresh()
        {
            if (!bound) return;
            if (styledView) styledView.Present(player, stats, progression, input);
            else
            {
                summary.text = $"LEVEL {progression.Level}    XP {progression.Experience}/{progression.ExperienceToNextLevel}\nPOINTS AVAILABLE  {progression.UnspentPoints}";
                strengthValue.text = $"STRENGTH     {stats.Strength}  / DAMAGE";
                dexterityValue.text = $"DEXTERITY    {stats.Dexterity}  / SPEED";
                postureValue.text = $"POSTURE      {stats.Posture}";
                vitalityValue.text = $"VITALITY     {stats.Vitality}";
                var weapon = player.weapon;
                equipment.text = $"MAX HP {stats.MaximumHealth:0}    MAX POSTURE {stats.MaximumPosture:0}\n"
                    + (input ? $"RUN {input.EffectiveRunSpeed:0.0}{(input.BaseSpeedModeEnabled ? " BASE [T]" : "")}   DODGE x{stats.DodgeSpeedMultiplier:0.00}\n" : "")
                    + (weapon ? $"WEAPON REQUIRES STR {weapon.requiredStrength:0} / DEX {weapon.requiredDexterity:0}\n"
                        + $"DAMAGE x{player.WeaponDamageMultiplier:0.00}    ATTACK SPEED x{player.EffectiveAttackSpeed:0.00}"
                        + (weapon.MeetsRequirements(player.Strength, player.Dexterity) ? "" : "\nREQUIREMENTS NOT MET — PENALTIES ACTIVE") : "");
            }
            bool available = progression.UnspentPoints > 0;
            strengthButton.interactable = available && stats.Strength < int.MaxValue;
            dexterityButton.interactable = available && stats.Dexterity < int.MaxValue;
            postureButton.interactable = available && stats.Posture < int.MaxValue;
            vitalityButton.interactable = available && stats.Vitality < int.MaxValue;
            if (styledView && IsOpen && EventSystem.current)
            {
                var focused = EventSystem.current.currentSelectedGameObject;
                var selected = focused ? focused.GetComponent<UnityEngine.UI.Selectable>() : null;
                if (!focused || selected && !selected.IsInteractable()) EventSystem.current.SetSelectedGameObject(closeButton.gameObject);
            }
            if (testProgressionButton)
            {
                testProgressionButton.gameObject.SetActive(enableTestProgression);
                long remaining = progression.ExperienceToNextLevel - progression.Experience;
                testProgressionButton.interactable = enableTestProgression && !progression.IsMaxLevel
                    && remaining > 0 && remaining <= int.MaxValue;
            }
        }
    }
}
