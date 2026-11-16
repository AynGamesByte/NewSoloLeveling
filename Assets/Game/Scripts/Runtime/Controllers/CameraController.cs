using UnityEngine;
using UnityEngine.InputSystem;

namespace SoloLeveling.Combat
{
    [DefaultExecutionOrder(100)]
    public sealed class CameraController : MonoBehaviour
    {
        public PlayerController player;
        [Range(.02f, .6f)] public float sensitivity = .13f;
        public float distance = 5.5f;
        public float followSmoothTime = .065f;
        public Vector2 pitchLimits = new Vector2(-15, 65);
        public float collisionRadius = .23f;
        public LayerMask obstacleMask = 1 << 10;
        public float lockRange = 15;
        public float lockBreakDistance = 15;
        [Header("Movement presentation (never changes input orientation)")]
        public bool movementAccents = true;
        [Range(0, 5)] public float sprintFov = 1.2f;
        [Range(0, .5f)] public float sprintDistance = .08f;
        [Range(0, .35f)] public float movementLookAhead = .1f;
        [Range(.12f, .6f)] public float movementAccentSmoothTime = .3f;
        [Range(.04f, .2f)] public float airborneVerticalSmoothTime = .11f;
        public float LocomotionFovOffset => motionFov;
        public float LocomotionDistanceOffset => motionDistance;
        public Vector3 LocomotionLookAhead => motionLookAhead;
        // Input uses this unperturbed orientation while the rendered camera recoils.
        public Quaternion LookRotation => Quaternion.Euler(pitch, yaw, 0);
        float yaw, pitch = 19, shake;
        Vector3 pivot, pivotVelocity;
        Camera lens;
        Vector3 impactOffset, impactFraming, basePosition;
        Quaternion baseRotation;
        float impactStarted, impactDuration, impactZoom, impactRoll, impactPriority, baseFov;
        float motionFov, motionDistance, verticalFollowVelocity, neutralDistance;
        Vector3 motionLookAhead;
        Vector3 motionLookVelocity;
        float motionFovVelocity, motionDistanceVelocity;
        PlayerController motionPlayer;
        CharacterCombat motionCombat;
        bool hasBasePose, lensCaptured;
        public void Shake(float strength) => shake = Mathf.Min(.14f, Mathf.Max(shake, strength));
        // Strength is metres; positive zoom narrows FOV, roll is signed degrees.
        // One bounded envelope prevents an area hit from stacking dozens of camera kicks.
        public void Impact(Vector3 worldDirection, float strength, float zoom, float roll, float duration,
            Vector3? focusPoint = null, float framing = 0)
        {
            if (!isActiveAndEnabled || !Finite(strength) || !Finite(zoom) || !Finite(roll) || !Finite(duration) || !Finite(framing)) return;
            if (!Finite(worldDirection.x) || !Finite(worldDirection.y) || !Finite(worldDirection.z)) return;
            strength = Mathf.Clamp(strength, 0, .24f);
            zoom = Mathf.Clamp(zoom, -7, 7);
            roll = Mathf.Clamp(roll, -2.5f, 2.5f);
            Vector3 focus = focusPoint.GetValueOrDefault();
            bool hasFocus = focusPoint.HasValue && Finite(focus.x) && Finite(focus.y) && Finite(focus.z);
            framing = hasFocus ? Mathf.Clamp(framing, 0, .12f) : 0;
            float priority = Mathf.Max(Mathf.Max(strength / .24f, Mathf.Abs(zoom) / 7),
                Mathf.Max(Mathf.Abs(roll) / 2.5f, framing / .12f));
            if (priority <= 0) return;
            // Keep the stronger contact's entire return. A weaker swing must not restart
            // its envelope just because the contact has already reached the recoil phase.
            if (Time.unscaledTime < impactStarted + impactDuration && priority + .001f < impactPriority) return;
            CaptureLens();
            Quaternion toView = Quaternion.Inverse(LookRotation);
            Vector3 local = toView * worldDirection.normalized;
            if (local.sqrMagnitude < .0001f) local = Vector3.forward;
            // Side cuts travel sideways; descending strikes kick down, with a small
            // depth punch retained even when the strike points into the screen.
            Vector3 requested = new Vector3(local.x, local.y * .85f, .4f + local.z * .25f) * strength;
            float remaining = Mathf.Abs(Envelope());
            impactOffset = Vector3.ClampMagnitude(requested + impactOffset * remaining * .12f, .24f);
            impactZoom = Mathf.Clamp(Mathf.Abs(zoom) >= Mathf.Abs(impactZoom * remaining) ? zoom : impactZoom * remaining, -7, 7);
            impactRoll = Mathf.Clamp(Mathf.Abs(roll) >= Mathf.Abs(impactRoll * remaining) ? roll : impactRoll * remaining, -2.5f, 2.5f);
            impactFraming = Vector3.zero;
            if (hasFocus && player)
            {
                Vector3 reveal = toView * (focus - (player.transform.position + Vector3.up * 1.5f));
                impactFraming = Vector3.ClampMagnitude(new Vector3(reveal.x, reveal.y * .65f, 0), 1) * framing;
            }
            impactPriority = priority;
            impactDuration = Mathf.Clamp(duration, .12f, .65f);
            impactStarted = Time.unscaledTime;
        }

        float Envelope()
        {
            if (impactDuration <= 0) return 0;
            float t = (Time.unscaledTime - impactStarted) / impactDuration;
            if (t >= 1) return 0;
            t = Mathf.Max(0, t);
            // Fast contact, a readable release, then exactly one small opposite recoil.
            if (t <= .42f) return 1 - Mathf.SmoothStep(0, 1, t / .42f);
            float settle = (t - .42f) / .58f;
            return -.12f * Mathf.Sin(settle * Mathf.PI) * (1 - settle);
        }

        float FramingEnvelope()
        {
            if (impactDuration <= 0) return 0;
            float t = Mathf.Clamp01((Time.unscaledTime - impactStarted) / impactDuration);
            // Reveal follows contact instead of competing with the initial kick.
            return 6.75f * t * (1 - t) * (1 - t);
        }

        static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        void CaptureLens()
        {
            if (!lens) lens = GetComponent<Camera>();
            if (lens && !lensCaptured) { baseFov = lens.fieldOfView; lensCaptured = true; }
        }

        void UpdateMovementAccent()
        {
            if (motionPlayer != player)
            {
                motionPlayer = player;
                motionCombat = player.GetComponent<CharacterCombat>();
            }
            bool allowed = movementAccents && player.isActiveAndEnabled && !player.UIInputBlocked
                && motionCombat && motionCombat.CanAct;
            Vector3 velocity = allowed ? player.ActualPlanarVelocity : Vector3.zero;
            velocity.y = 0;
            float speed = velocity.magnitude;
            float running = allowed && player.IsSprinting
                ? Mathf.Clamp01(speed / Mathf.Max(.1f, player.EffectiveRunSpeed)) : 0;
            float targetFov = Mathf.Clamp(sprintFov, 0, 5) * running;
            float targetDistance = Mathf.Clamp(sprintDistance, 0, .5f) * running;
            // Input and actor translation remain immediate. Only the camera accents
            // ease in/out; a start or reversal must not cut the composition sideways.
            float dt = Mathf.Min(.05f, Time.unscaledDeltaTime);
            float smooth = Mathf.Clamp(movementAccentSmoothTime, .12f, .6f);
            motionFov = Mathf.SmoothDamp(motionFov, targetFov, ref motionFovVelocity, smooth, 4, dt);
            motionDistance = Mathf.SmoothDamp(motionDistance, targetDistance, ref motionDistanceVelocity, smooth, .3f, dt);
            if (targetFov == 0 && motionFov < .001f) motionFov = 0;
            if (targetDistance == 0 && motionDistance < .001f) motionDistance = 0;
            float leadLimit = Mathf.Clamp(movementLookAhead, 0, .35f);
            Vector3 targetLead = speed > .05f ? Vector3.ClampMagnitude(velocity / Mathf.Max(.1f, player.EffectiveRunSpeed) * leadLimit, leadLimit) : Vector3.zero;
            motionLookAhead = Vector3.SmoothDamp(motionLookAhead, targetLead, ref motionLookVelocity, smooth, .4f, dt);
            motionLookAhead = Vector3.ClampMagnitude(motionLookAhead, leadLimit);
            if (targetLead == Vector3.zero && motionLookAhead.sqrMagnitude < .0000001f)
            { motionLookAhead = motionLookVelocity = Vector3.zero; }
            if (motionFov > 0) CaptureLens();
        }

        public void SnapToPlayer()
        {
            if (!player) return;
            pivot = player.transform.position + Vector3.up * 1.5f;
            yaw = player.transform.eulerAngles.y;
            pivotVelocity = motionLookAhead = motionLookVelocity = Vector3.zero;
            verticalFollowVelocity = motionFov = motionDistance = motionFovVelocity = motionDistanceVelocity = 0;
            impactDuration = shake = 0;
        }

        void Start()
        {
            if (!player) return;
            pivot = player.transform.position + Vector3.up * 1.5f;
            yaw = player.transform.eulerAngles.y;
            LateUpdate();
        }
        void LateUpdate()
        {
            if (!player) return;
            UpdateMovementAccent();
            Vector2 mouse = Cursor.lockState == CursorLockMode.Locked && Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
            float desiredDistance = distance;
            Vector3 targetPivot = player.transform.position + Vector3.up * 1.5f;
            if (player.LockTarget)
            {
                Vector3 direction = player.LockTarget.transform.position - player.transform.position;
                float targetYaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
                yaw = Mathf.LerpAngle(yaw, targetYaw, 1 - Mathf.Exp(-7 * Time.unscaledDeltaTime));
                targetPivot += Vector3.ClampMagnitude(direction * .32f, 2);
                desiredDistance += Mathf.Clamp(direction.magnitude * .35f, 0, 3);
                pitch = Mathf.Lerp(pitch, 19, Time.unscaledDeltaTime * 2);
            }
            else
            {
                yaw += mouse.x * sensitivity;
                pitch = Mathf.Clamp(pitch - mouse.y * sensitivity, pitchLimits.x, pitchLimits.y);
            }
            if ((targetPivot - pivot).sqrMagnitude > 64)
            {
                // Respawn/teleport cuts clear camera follow history.
                pivot = targetPivot; pivotVelocity = Vector3.zero; verticalFollowVelocity = 0;
                motionLookAhead = motionLookVelocity = Vector3.zero;
            }
            float previousY = pivot.y;
            pivot = Vector3.SmoothDamp(pivot, targetPivot, ref pivotVelocity, followSmoothTime, Mathf.Infinity, Time.unscaledDeltaTime);
            pivot.y = Mathf.SmoothDamp(previousY, targetPivot.y, ref verticalFollowVelocity,
                player.Grounded ? followSmoothTime : airborneVerticalSmoothTime, Mathf.Infinity, Time.unscaledDeltaTime);
            pivotVelocity.y = 0;
            neutralDistance = desiredDistance;
            desiredDistance += motionDistance;
            float leadDistance = motionLookAhead.magnitude;
            if (leadDistance > .0001f && Physics.SphereCast(pivot, collisionRadius, motionLookAhead / leadDistance,
                out var leadHit, leadDistance, obstacleMask, QueryTriggerInteraction.Ignore))
                motionLookAhead *= Mathf.Clamp01((leadHit.distance - .025f) / leadDistance);
            Vector3 cameraPivot = pivot + motionLookAhead;
            Quaternion rotation = LookRotation;
            Vector3 directionBack = rotation * Vector3.back;
            float safeDistance = desiredDistance;
            if (Physics.SphereCast(cameraPivot, collisionRadius, directionBack, out RaycastHit hit, desiredDistance, obstacleMask, QueryTriggerInteraction.Ignore))
                safeDistance = Mathf.Max(.15f, hit.distance - .05f);
            basePosition = cameraPivot + directionBack * safeDistance;
            baseRotation = rotation;
            hasBasePose = true;
            float impulse = Envelope();
            Vector3 offset = rotation * Vector3.ClampMagnitude(impactOffset * impulse + impactFraming * FramingEnvelope(), .24f);
            if (shake > .001f)
            {
                float t = Time.unscaledTime;
                offset += rotation * new Vector3(Mathf.Sin(t * 52) + .25f * Mathf.Sin(t * 87),
                    Mathf.Cos(t * 43) * .7f, 0) * shake;
                shake = Mathf.MoveTowards(shake, 0, Time.unscaledDeltaTime * .8f);
            }
            offset = Vector3.ClampMagnitude(offset, .28f);
            // Collision also constrains the additive kick, including near a side wall.
            float travel = offset.magnitude;
            if (travel > .0001f && Physics.SphereCast(basePosition, collisionRadius, offset / travel,
                out var recoilHit, travel, obstacleMask, QueryTriggerInteraction.Ignore))
                offset *= Mathf.Clamp01((recoilHit.distance - .025f) / travel);
            Vector3 finalPosition = basePosition + offset;
            Vector3 sightline = finalPosition - cameraPivot;
            float sightDistance = sightline.magnitude;
            if (travel > .0001f && sightDistance > .0001f && Physics.SphereCast(cameraPivot, collisionRadius,
                sightline / sightDistance, out var sightHit, sightDistance, obstacleMask, QueryTriggerInteraction.Ignore))
                finalPosition = cameraPivot + sightline / sightDistance * Mathf.Max(.15f, sightHit.distance - .05f);
            transform.SetPositionAndRotation(finalPosition, rotation * Quaternion.Euler(0, 0, impactRoll * impulse));
            if (lens && lensCaptured)
            {
                lens.fieldOfView = Mathf.Clamp(baseFov + motionFov - impactZoom * impulse, 20, 100);
                if (motionFov == 0 && Time.unscaledTime >= impactStarted + impactDuration)
                { lens.fieldOfView = baseFov; lensCaptured = false; }
            }
        }

        void OnDisable()
        {
            if (lens && lensCaptured) lens.fieldOfView = baseFov;
            if (hasBasePose)
            {
                Vector3 backward = baseRotation * Vector3.back;
                float safeDistance = neutralDistance;
                if (Physics.SphereCast(pivot, collisionRadius, backward, out var hit, safeDistance,
                    obstacleMask, QueryTriggerInteraction.Ignore)) safeDistance = Mathf.Max(.15f, hit.distance - .05f);
                transform.SetPositionAndRotation(pivot + backward * safeDistance, baseRotation);
            }
            impactDuration = impactZoom = impactRoll = impactPriority = shake = 0;
            impactOffset = impactFraming = Vector3.zero;
            motionFov = motionDistance = verticalFollowVelocity = 0;
            motionLookAhead = pivotVelocity = Vector3.zero;
            motionLookVelocity = Vector3.zero; motionFovVelocity = motionDistanceVelocity = 0;
            lensCaptured = hasBasePose = false;
        }
    }
}
