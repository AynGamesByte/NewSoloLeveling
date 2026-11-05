using UnityEngine;
using UnityEngine.InputSystem;

namespace SoloLeveling.Combat
{
    [RequireComponent(typeof(CharacterController), typeof(CharacterCombat))]
    public sealed class PlayerController : MonoBehaviour
    {
        public CameraController cameraRig;
        public float walkSpeed = 3.2f;
        public float runSpeed = 5.8f;
        public float acceleration = 26;
        public float braking = 32;
        public float turnSpeed = 820;
        public float jumpHeight = 1.25f;
        public float gravity = -25;
        public float coyoteTime = .1f;
        public float jumpBuffer = .12f;
        public CharacterCombat LockTarget { get; private set; }
        public bool UIInputBlocked => uiInputBlocked || Time.frameCount <= uiInputResumeFrame;
        bool uiInputBlocked;
        int uiInputResumeFrame = -1;
        public bool Grounded => controller && controller.isGrounded;
        public bool Airborne => !Grounded && (verticalVelocity > 0 || Time.time - lastGrounded > coyoteTime);
        CharacterController controller;
        CharacterCombat combat;
        Vector3 velocity;
        float verticalVelocity, lastGrounded = -100, jumpRequested = -100;

        void Awake() { controller = GetComponent<CharacterController>(); combat = GetComponent<CharacterCombat>(); }
        void Start() { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        void OnDisable() { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        void OnApplicationFocus(bool focused) { if (!focused && combat && isActiveAndEnabled) { combat.SetGuard(false); combat.ClearAttackBuffer(); } }
        void Update()
        {
            if (UIInputBlocked) { combat.SetGuard(false); Move(Vector3.zero, false); return; }
            var keyboard = Keyboard.current; var mouse = Mouse.current;
            if (keyboard == null || mouse == null) return;
            if (keyboard.escapeKey.wasPressedThisFrame)
            { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; combat.SetGuard(false); combat.ClearAttackBuffer(); }
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                combat.SetGuard(false);
                if (mouse.leftButton.wasPressedThisFrame && !keyboard.escapeKey.wasPressedThisFrame)
                { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
                Move(Vector3.zero, false); return;
            }
            ValidateLock();
            if (keyboard.tabKey.wasPressedThisFrame) ToggleLock();
            bool shift = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            combat.SetGuard(mouse.rightButton.isPressed && !combat.Health.IsDead);
            if (keyboard.rKey.wasPressedThisFrame)
                foreach (var character in CharacterCombat.All) character.Respawn();
            Vector2 input = new Vector2((keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0), (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0));
            input = Vector2.ClampMagnitude(input, 1);
            Vector3 forward = cameraRig.LookRotation * Vector3.forward; forward.y = 0; forward.Normalize();
            Vector3 right = cameraRig.LookRotation * Vector3.right; right.y = 0; right.Normalize();
            Vector3 direction = forward * input.y + right * input.x;
            if (keyboard.leftAltKey.wasPressedThisFrame) combat.TryDodge(direction);
            if (keyboard.spaceKey.wasPressedThisFrame) RequestJump();
            Move(direction, shift && !combat.IsAttacking && !combat.IsGuarding);
            if (mouse.leftButton.wasPressedThisFrame) combat.TryAttack(shift, Airborne);
        }
        public void RequestJump() { if (combat.CanAct && !combat.IsAttacking && !combat.IsDodging) jumpRequested = Time.time; }
        public void SetUIInputBlocked(bool blocked)
        {
            uiInputBlocked = blocked;
            if (!blocked) uiInputResumeFrame = Time.frameCount;
            if (blocked) { combat.SetGuard(false); combat.ClearAttackBuffer(); jumpRequested = -100; }
        }
        void Move(Vector3 direction, bool sprint)
        {
            if (controller.isGrounded)
            {
                lastGrounded = Time.time;
                if (verticalVelocity < 0) verticalVelocity = -2;
            }
            if (Time.time - jumpRequested <= jumpBuffer && Time.time - lastGrounded <= coyoteTime && combat.CanAct && !combat.IsAttacking && !combat.IsDodging)
            { verticalVelocity = Mathf.Sqrt(-2 * gravity * jumpHeight); jumpRequested = -100; lastGrounded = -100; }
            Vector3 desired = direction * (sprint ? runSpeed : walkSpeed) * combat.MovementScale;
            velocity = Vector3.MoveTowards(velocity, desired, (direction.sqrMagnitude > .01f ? acceleration : braking) * Time.deltaTime);
            if (!combat.CanAct || combat.IsDodging) velocity = Vector3.zero;
            verticalVelocity += gravity * Time.deltaTime;
            controller.Move((velocity + Vector3.up * verticalVelocity) * Time.deltaTime);
            ValidateLock();
            if (combat.CanAct && !combat.IsDodging)
            {
                if (sprint && !combat.IsAttacking && direction.sqrMagnitude > .01f) combat.Face(transform.position + direction, turnSpeed);
                else if (LockTarget) combat.Face(LockTarget.transform.position, combat.IsAttacking ? 140 : turnSpeed);
                else if (!combat.IsAttacking && direction.sqrMagnitude > .01f) combat.Face(transform.position + direction, turnSpeed);
            }
            combat.Animation.Locomotion(velocity.magnitude / runSpeed, controller.isGrounded && verticalVelocity <= 0, combat.IsGuarding);
        }
        void ValidateLock()
        {
            if (LockTarget && (!LockTarget.isActiveAndEnabled || LockTarget.Health.IsDead ||
                (LockTarget.transform.position - transform.position).sqrMagnitude > cameraRig.lockBreakDistance * cameraRig.lockBreakDistance))
                LockTarget = null;
        }
        public void ToggleLock()
        {
            if (LockTarget) { LockTarget = null; return; }
            float nearest = cameraRig.lockRange;
            foreach (var target in CharacterCombat.All)
            {
                if (target == combat || target.team == combat.team || target.Health.IsDead) continue;
                float distance = Vector3.Distance(transform.position, target.transform.position);
                if (distance < nearest && !combat.hitDetection.Obstructed(combat, target)) { nearest = distance; LockTarget = target; }
            }
        }
        public void ResetMotion() { velocity = Vector3.zero; verticalVelocity = -2; LockTarget = null; jumpRequested = -100; }
    }
}
