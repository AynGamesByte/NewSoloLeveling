using UnityEngine;

namespace SoloLeveling.Combat
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(30)]
    [RequireComponent(typeof(CharacterController), typeof(Health))]
    public sealed class BrainrotKnockback : MonoBehaviour
    {
        [Min(0)] public float distance = 1.8f;
        [Min(.01f)] public float duration = .21f;
        [Tooltip("Short hold after the push so chasing does not immediately erase the impact.")]
        [Min(0)] public float settleDuration = .16f;
        [Min(0)] public float maximumDistance = 3.6f;
        [Min(0)] public float maxGroundDrop = .5f;
        public LayerMask environmentMask = 1 << 10;

        public bool IsActive => active && isActiveAndEnabled && controller && controller.enabled && health && !health.IsDead
            && (!combat || !combat.HasAttackArmor);
        public bool BlocksActions => IsActive && Time.time < actionsBlockedUntil;

        CharacterController controller;
        Health health;
        CharacterCombat combat;
        Vector3 direction, observedPosition;
        float travelDistance, appliedDistance, elapsed;
        float actionsBlockedUntil;
        bool active;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            health = GetComponent<Health>();
            combat = GetComponent<CharacterCombat>();
            health.Died += ResetRecoil;
        }

        void OnEnable() => ResetRecoil();
        void OnDisable() => ResetRecoil();
        void OnDestroy() { if (health) health.Died -= ResetRecoil; }

        // Called only after confirmed positive, unguarded damage by the combat feedback bridge.
        public void Kick(Vector3 awayFromAttacker, float intensity = 1, bool stopActions = true)
        {
            if (!isActiveAndEnabled || !controller || !controller.enabled || !health || health.IsDead ||
                (combat && combat.HasAttackArmor) ||
                !Finite(intensity) || intensity <= 0 || !Finite(awayFromAttacker.x) || !Finite(awayFromAttacker.z)) return;
            awayFromAttacker.y = 0;
            if (awayFromAttacker.sqrMagnitude < .00001f) return;
            if (Teleported()) ResetRecoil();
            float requested = Mathf.Clamp(distance * intensity, 0, Mathf.Max(0, maximumDistance));
            if (requested <= .00001f) return;
            // Refresh the strongest remaining push; repeated hits never add unbounded queued travel.
            travelDistance = Mathf.Min(Mathf.Max(0, maximumDistance), Mathf.Max(requested, travelDistance - appliedDistance));
            direction = awayFromAttacker.normalized;
            appliedDistance = elapsed = 0;
            observedPosition = transform.position;
            active = true;
            // Small repeated visual pushes may refresh movement, but never the
            // independent action lock created by the first meaningful impact.
            if (stopActions) actionsBlockedUntil = Time.time + Mathf.Max(.01f, duration) + Mathf.Max(0, settleDuration);
        }

        void LateUpdate()
        {
            if (!IsActive || Teleported()) { ResetRecoil(); return; }
            float dt = Time.deltaTime;
            if (dt <= 0) { observedPosition = transform.position; return; }
            elapsed += dt;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(.01f, duration));
            float eased = 1 - (1 - t) * (1 - t) * (1 - t);
            float step = Mathf.Max(0, travelDistance * eased - appliedDistance);
            // Hit-stop can make a frame's delta smaller than the controller's movement
            // threshold. Accumulate that travel instead of mistaking a skipped Move for a wall.
            if (step < Mathf.Max(.0001f, controller.minMoveDistance))
            {
                if (t < 1) { observedPosition = transform.position; return; }
                // The final sub-threshold remainder is not a wall. Finish the
                // travel but retain the settle hold instead of resuming chase early.
                appliedDistance = travelDistance;
                step = 0;
            }
            if (step > 0)
            {
                if (!SupportedAhead(step)) { ResetRecoil(); return; }
                Vector3 before = transform.position;
                CollisionFlags flags = controller.Move(direction * step);
                appliedDistance += step;
                Vector3 moved = transform.position - before; moved.y = 0;
                if ((flags & CollisionFlags.Sides) != 0 || Vector3.Dot(moved, direction) < step * .2f)
                { ResetRecoil(); return; }
            }
            observedPosition = transform.position;
            // Keep IsActive through this short settle: both AI chase and attack
            // forward travel already respect it, without adding another hit stun.
            if (elapsed >= Mathf.Max(.01f, duration) + Mathf.Max(0, settleDuration)) ResetRecoil();
        }

        bool SupportedAhead(float step)
        {
            float feet = controller.bounds.min.y;
            float rise = controller.stepOffset + .1f;
            for (int i = 1; i <= 3; i++)
            {
                Vector3 origin = transform.position + direction * (step * i / 3 + controller.radius * .65f);
                origin.y = feet + rise;
                if (!Physics.Raycast(origin, Vector3.down, out var ground, rise + Mathf.Max(0, maxGroundDrop),
                    environmentMask, QueryTriggerInteraction.Ignore) ||
                    ground.normal.y < Mathf.Cos(controller.slopeLimit * Mathf.Deg2Rad)) return false;
            }
            return true;
        }

        bool Teleported() => active && (transform.position - observedPosition).sqrMagnitude >
            Mathf.Max(1, maximumDistance * 2) * Mathf.Max(1, maximumDistance * 2);

        // Also called explicitly by respawn/reset, including a short teleport of a living actor.
        public void ResetRecoil()
        {
            active = false;
            actionsBlockedUntil = 0;
            travelDistance = appliedDistance = elapsed = 0;
            observedPosition = transform.position;
        }

        static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
