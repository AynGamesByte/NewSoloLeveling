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
        float yaw, pitch = 19, shake;
        Vector3 pivot, pivotVelocity;
        public void Shake(float strength) => shake = Mathf.Min(.14f, Mathf.Max(shake, strength));
        void Start()
        {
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
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);
            Vector3 directionBack = rotation * Vector3.back;
            float safeDistance = desiredDistance;
            if (Physics.SphereCast(pivot, collisionRadius, directionBack, out RaycastHit hit, desiredDistance, obstacleMask, QueryTriggerInteraction.Ignore))
                safeDistance = Mathf.Max(.15f, hit.distance - .05f);
            transform.SetPositionAndRotation(pivot + directionBack * safeDistance, rotation);
            if (shake > .001f)
            {
                float t = Time.unscaledTime;
                transform.position += rotation * new Vector3(Mathf.Sin(t * 52) + .25f * Mathf.Sin(t * 87),
                    Mathf.Cos(t * 43) * .7f, 0) * shake;
                shake = Mathf.MoveTowards(shake, 0, Time.unscaledDeltaTime * .8f);
            }
        }
    }
}
