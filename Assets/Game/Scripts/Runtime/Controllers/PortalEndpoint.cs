using System.Collections.Generic;
using UnityEngine;

namespace SoloLeveling.Combat
{
    // Scene-authored pairs share the existing hold-E interaction and its one-press latch.
    public sealed class PortalEndpoint : MonoBehaviour
    {
        static readonly List<PortalEndpoint> active = new List<PortalEndpoint>();
        public static IReadOnlyList<PortalEndpoint> Active => active;
        public PortalEndpoint destination;
        public Transform interactionAnchor;
        public Transform arrivalPoint;
        public string actionLabel = "В хаб";
        [Min(.5f)] public float interactionDistance = 3.4f;
        public Vector3 InteractionPosition => interactionAnchor ? interactionAnchor.position : transform.position;
        public bool IsLinked => destination && destination != this && destination.isActiveAndEnabled && destination.arrivalPoint;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetRegistry() => active.Clear();
        void OnEnable() { if (!active.Contains(this)) active.Add(this); }
        void OnDisable() => active.Remove(this);

        public bool CanTeleport(PlayerController player)
        {
            if (!isActiveAndEnabled || !IsLinked || !player || !player.isActiveAndEnabled || player.UIInputBlocked
                || (player.transform.position - InteractionPosition).sqrMagnitude > interactionDistance * interactionDistance)
                return false;
            var combat = player.GetComponent<CharacterCombat>();
            return combat && combat.CanAct && !combat.IsAttacking && !combat.IsDodging;
        }

        public bool TryTeleport(PlayerController player)
        {
            if (!CanTeleport(player)) return false;
            var controller = player.GetComponent<CharacterController>();
            if (!controller || !controller.enabled) return false;
            var arrival = destination.arrivalPoint;
            var position = arrival.position;
            if (!Finite(position.x) || !Finite(position.y) || !Finite(position.z)) return false;
            var combat = player.GetComponent<CharacterCombat>();
            combat.SetGuard(false);
            combat.ClearAttackBuffer();
            controller.enabled = false;
            try { player.transform.SetPositionAndRotation(position, arrival.rotation); }
            finally { controller.enabled = true; }
            player.ResetMotion();
            if (player.cameraRig) player.cameraRig.SnapToPlayer();
            return true;
        }

        static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
