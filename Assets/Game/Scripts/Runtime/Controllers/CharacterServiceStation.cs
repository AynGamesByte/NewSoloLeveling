using UnityEngine;

namespace SoloLeveling.Combat
{
    // Authored on the existing hub stations; the shared hold-E controller owns input and prompts.
    public sealed class CharacterServiceStation : MonoBehaviour
    {
        public Transform interactionAnchor;
        [Min(.5f)] public float interactionDistance = 3.4f;
        public CharacterRebirthUI rebirthUI;
        public CharacterProgressionUI progressionUI;
        public string ActionLabel => rebirthUI ? "Перерождение" : "Прокачка";
        public Vector3 InteractionPosition => interactionAnchor ? interactionAnchor.position : transform.position;

        public bool CanOpen(PlayerController player)
        {
            if (!isActiveAndEnabled || !player || !player.isActiveAndEnabled || player.UIInputBlocked
                || player.gameObject.scene != gameObject.scene || !rebirthUI && !progressionUI
                || (player.transform.position - InteractionPosition).sqrMagnitude > interactionDistance * interactionDistance)
                return false;
            var combat = player.GetComponent<CharacterCombat>();
            return combat && combat.CanAct && !combat.IsAttacking && !combat.IsDodging;
        }

        public bool TryOpen(PlayerController player)
        {
            if (!CanOpen(player)) return false;
            if (rebirthUI) { rebirthUI.SetOpen(true); return rebirthUI.IsOpen; }
            progressionUI.SetOpen(true);
            return progressionUI.IsOpen;
        }
    }
}
