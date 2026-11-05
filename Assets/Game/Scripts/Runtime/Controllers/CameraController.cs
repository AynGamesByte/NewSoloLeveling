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
        // Input uses this unperturbed orientation while the rendered camera recoils.
        public Quaternion LookRotation => Quaternion.Euler(pitch, yaw, 0);
        float yaw, pitch = 19, shake;
        Vector3 pivot, pivotVelocity;
        Camera lens;
        Vector3 impactOffset, basePosition;
        Quaternion baseRotation;
        float impactStarted, impactDuration, impactZoom, impactRoll, baseFov;
        bool hasBasePose, lensCaptured;
        public void Shake(float strength) => shake = Mathf.Min(.14f, Mathf.Max(shake, strength));
        // Strength is metres; positive zoom narrows FOV, roll is signed degrees.
        // One bounded envelope prevents an area hit from stacking dozens of camera kicks.
        public void Impact(Vector3 worldDirection, float strength, float zoom, float roll, float duration)
        {
            if (!isActiveAndEnabled || !Finite(strength) || !Finite(zoom) || !Finite(roll) || !Finite(duration)) return;
            if (!Finite(worldDirection.x) || !Finite(worldDirection.y) || !Finite(worldDirection.z)) return;
            if (!lens) lens = GetComponent<Camera>();
            if (lens && !lensCaptured) { baseFov = lens.fieldOfView; lensCaptured = true; }
            Vector3 local = Quaternion.Inverse(LookRotation) * worldDirection.normalized;
            if (local.sqrMagnitude < .0001f) local = Vector3.forward;
            Vector3 requested = new Vector3(local.x, local.y * .6f, .45f) * Mathf.Clamp(strength, 0, .24f);
            float remaining = Mathf.Abs(Envelope());
            impactOffset = Vector3.ClampMagnitude(requested + impactOffset * remaining * .2f, .24f);
            impactZoom = Mathf.Clamp(Mathf.Abs(zoom) >= Mathf.Abs(impactZoom * remaining) ? zoom : impactZoom * remaining, -7, 7);
            impactRoll = Mathf.Clamp(Mathf.Abs(roll) >= Mathf.Abs(impactRoll * remaining) ? roll : impactRoll * remaining, -2.5f, 2.5f);
            impactDuration = Mathf.Clamp(duration, .12f, .65f);
            impactStarted = Time.unscaledTime;
        }

        float Envelope()
        {
            if (impactDuration <= 0) return 0;
            float t = (Time.unscaledTime - impactStarted) / impactDuration;
            if (t >= 1) return 0;
            // Contact kick, one small opposite recoil, then an exact return to rest.
            return Mathf.Cos(t * Mathf.PI * 2) * Mathf.Exp(-4 * t) * (1 - t);
        }

        static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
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
            pivot = Vector3.SmoothDamp(pivot, targetPivot, ref pivotVelocity, followSmoothTime, Mathf.Infinity, Time.unscaledDeltaTime);
            Quaternion rotation = LookRotation;
            Vector3 directionBack = rotation * Vector3.back;
            float safeDistance = desiredDistance;
            if (Physics.SphereCast(pivot, collisionRadius, directionBack, out RaycastHit hit, desiredDistance, obstacleMask, QueryTriggerInteraction.Ignore))
                safeDistance = Mathf.Max(.15f, hit.distance - .05f);
            basePosition = pivot + directionBack * safeDistance;
            baseRotation = rotation;
            hasBasePose = true;
            float impulse = Envelope();
            Vector3 offset = rotation * impactOffset * impulse;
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
            Vector3 sightline = finalPosition - pivot;
            float sightDistance = sightline.magnitude;
            if (travel > .0001f && sightDistance > .0001f && Physics.SphereCast(pivot, collisionRadius,
                sightline / sightDistance, out var sightHit, sightDistance, obstacleMask, QueryTriggerInteraction.Ignore))
                finalPosition = pivot + sightline / sightDistance * Mathf.Max(.15f, sightHit.distance - .05f);
            transform.SetPositionAndRotation(finalPosition, rotation * Quaternion.Euler(0, 0, impactRoll * impulse));
            if (lens && lensCaptured)
            {
                lens.fieldOfView = Mathf.Clamp(baseFov - impactZoom * impulse, 20, 100);
                if (impulse == 0) { lens.fieldOfView = baseFov; lensCaptured = false; }
            }
        }

        void OnDisable()
        {
            if (lens && lensCaptured) lens.fieldOfView = baseFov;
            if (hasBasePose) transform.SetPositionAndRotation(basePosition, baseRotation);
            impactDuration = impactZoom = impactRoll = shake = 0;
            impactOffset = Vector3.zero;
            lensCaptured = hasBasePose = false;
        }
    }
}
