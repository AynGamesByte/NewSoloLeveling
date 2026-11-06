using UnityEngine;
using UnityEngine.InputSystem;

namespace SoloLeveling.Combat
{
    [DefaultExecutionOrder(10)]
    [RequireComponent(typeof(CharacterController), typeof(CharacterCombat))]
    public sealed class PlayerController : MonoBehaviour
    {
        public CameraController cameraRig;
        public float walkSpeed = 3.2f;
        public float runSpeed = 7.2f;
        [Min(0)] public float maximumRunSpeed = 25;
        public float EffectiveRunSpeed => Mathf.Lerp(Mathf.Max(0, runSpeed), Mathf.Max(runSpeed, maximumRunSpeed),
            combat && combat.Stats ? combat.Stats.ActionSpeedProgress : 0);
        public float EffectiveWalkSpeed => Mathf.Max(0, walkSpeed) * Mathf.Lerp(1, 1.5f,
            combat && combat.Stats ? combat.Stats.ActionSpeedProgress : 0);
        [Header("Movement through an attack")]
        [Range(0, 1)] public float attackMovementFraction = .35f;
        [Min(0)] public float maximumAttackMoveSpeed = 3.8f;
        [Tooltip("Run is the default movement mode. H toggles walking without changing attack modifiers.")]
        [SerializeField] bool runMode = true;
        public bool RunModeEnabled => runMode;
        [Tooltip("Legacy serialized tuning; horizontal input now responds immediately.")]
        public float acceleration = 26;
        [Tooltip("Legacy serialized tuning; releasing movement now stops immediately.")]
        public float braking = 32;
        public float turnSpeed = 820;
        public float jumpHeight = 1.25f;
        public float gravity = -25;
        [Range(1, 2)] public float fallGravityMultiplier = 1.45f;
        public float coyoteTime = .1f;
        public float jumpBuffer = .12f;
        public CharacterCombat LockTarget { get; private set; }
        public Vector3 AttackMovementIntent { get; private set; }
        public Vector3 ActualPlanarVelocity { get; private set; }
        public float VerticalSpeed => Grounded && verticalVelocity < 0 ? 0 : verticalVelocity;
        public bool IsSprinting { get; private set; }
        public uint MovementStartSequence { get; private set; }
        public uint JumpSequence { get; private set; }
        public uint LandingSequence { get; private set; }
        public float LastLandingSpeed { get; private set; }
        public event System.Action MovementStarted;
        public event System.Action Jumped;
        public event System.Action<float> Landed;
        public bool UIInputBlocked => uiInputBlocked || Time.frameCount <= uiInputResumeFrame;
        bool uiInputBlocked;
        int uiInputResumeFrame = -1;
        public bool Grounded => controller && controller.isGrounded;
        public bool Airborne => !Grounded && (verticalVelocity > 0 || Time.time - lastGrounded > coyoteTime);
        CharacterController controller;
        CharacterCombat combat;
        Vector3 velocity;
        Vector3 frameOrigin;
        int movementFrame = -1;
        bool sprintRequested, airborneSinceGround, wasMoving;
        float verticalVelocity, lastGrounded = -100, jumpRequested = -100;
        uint movementAttackSequence;
        bool followingAttack;
        float attackEntrySpeed, jumpTimeScale = 1;

        void Awake() { controller = GetComponent<CharacterController>(); combat = GetComponent<CharacterCombat>(); }
        void Start() { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        void OnDisable()
        {
            velocity = AttackMovementIntent = ActualPlanarVelocity = Vector3.zero;
            sprintRequested = IsSprinting = wasMoving = false; movementFrame = -1;
            followingAttack = false; attackEntrySpeed = 0;
            if (combat) combat.ClearAttackBuffer();
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }
        void OnApplicationFocus(bool focused) { if (!focused && combat && isActiveAndEnabled) { combat.SetGuard(false); combat.ClearAttackBuffer(); } }
        void Update()
        {
            BeginMovementFrame();
            if (UIInputBlocked) { combat.SetGuard(false); Move(Vector3.zero, false); return; }
            var keyboard = Keyboard.current; var mouse = Mouse.current;
            if (keyboard == null || mouse == null) { Move(Vector3.zero, false); return; }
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
            if (keyboard.hKey.wasPressedThisFrame) ToggleMovementMode();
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
            Move(direction, runMode && !combat.IsGuarding);
            if (mouse.leftButton.wasPressedThisFrame) combat.TryAttack(shift, Airborne);
        }
        public void RequestJump() { if (combat.CanAct && !combat.IsAttacking && !combat.IsDodging) jumpRequested = Time.time; }
        public void ToggleMovementMode() => runMode = !runMode;
        public void SetUIInputBlocked(bool blocked)
        {
            uiInputBlocked = blocked;
            if (!blocked) uiInputResumeFrame = Time.frameCount;
            if (blocked) { combat.SetGuard(false); combat.ClearAttackBuffer(); jumpRequested = -100; }
        }
        void Move(Vector3 direction, bool sprint)
        {
            BeginMovementFrame();
            direction.y = 0; direction = Vector3.ClampMagnitude(direction, 1);
            AttackMovementIntent = direction;
            sprintRequested = sprint && direction.sqrMagnitude > .01f && combat.CanAct && !UIInputBlocked;
            if (controller.isGrounded)
            {
                lastGrounded = Time.time;
                jumpTimeScale = combat.Stats ? combat.Stats.JumpSpeedMultiplier : 1;
                if (verticalVelocity < 0) verticalVelocity = -2;
            }
            if (Time.time - jumpRequested <= jumpBuffer && Time.time - lastGrounded <= coyoteTime && combat.CanAct && !combat.IsAttacking && !combat.IsDodging)
            {
                verticalVelocity = Mathf.Sqrt(-2 * gravity * jumpHeight) * jumpTimeScale;
                jumpRequested = -100; lastGrounded = -100; airborneSinceGround = true;
                JumpSequence++; Jumped?.Invoke();
            }
            float baseSpeed = sprint ? EffectiveRunSpeed : EffectiveWalkSpeed;
            float moveSpeed = baseSpeed * combat.MovementScale;
            if (combat.IsAttacking && combat.CanAct) moveSpeed = AttackMoveSpeed(baseSpeed);
            else followingAttack = false;
            Vector3 desired = direction * moveSpeed;
            // Controls own translation directly. Presentation may ease independently,
            // but old-direction momentum must never survive a turn or key release.
            velocity = desired;
            if (!combat.CanAct || combat.IsDodging) velocity = Vector3.zero;
            verticalVelocity = Mathf.Max(-35 * jumpTimeScale, verticalVelocity + gravity * jumpTimeScale * jumpTimeScale
                * (verticalVelocity < 0 ? fallGravityMultiplier : 1) * Time.deltaTime);
            float fallSpeed = Mathf.Max(0, -verticalVelocity);
            if (!controller.isGrounded) airborneSinceGround = true;
            controller.Move((velocity + Vector3.up * verticalVelocity) * Time.deltaTime);
            if (controller.isGrounded && verticalVelocity <= 0)
            {
                if (airborneSinceGround)
                {
                    airborneSinceGround = false;
                    LastLandingSpeed = fallSpeed; LandingSequence++; Landed?.Invoke(fallSpeed);
                }
                verticalVelocity = -2;
            }
            ValidateLock();
            if (combat.CanAct && !combat.IsDodging)
            {
                if (sprint && !combat.IsAttacking && direction.sqrMagnitude > .01f) transform.rotation = Quaternion.LookRotation(direction);
                else if (LockTarget) combat.Face(LockTarget.transform.position, combat.IsAttacking ? 140 : turnSpeed);
                else if (!combat.IsAttacking && direction.sqrMagnitude > .01f) transform.rotation = Quaternion.LookRotation(direction);
            }
        }
        float AttackMoveSpeed(float baseSpeed)
        {
            if (!followingAttack || movementAttackSequence != combat.AttackSequence)
            {
                movementAttackSequence = combat.AttackSequence;
                // Only retain the resolved speed, never a previous input direction.
                attackEntrySpeed = Mathf.Min(baseSpeed, ActualPlanarVelocity.magnitude);
                followingAttack = true;
            }
            var attack = combat.CurrentAttack;
            float cruise = Mathf.Min(baseSpeed * Mathf.Clamp01(attackMovementFraction), Mathf.Max(0, maximumAttackMoveSpeed));
            if (combat.IsHeavyAttack) cruise *= .7f;
            float t = combat.AttackNormalizedTime;
            if (t < attack.activeStart)
                return Mathf.SmoothStep(attackEntrySpeed, cruise, Mathf.InverseLerp(0, Mathf.Max(.01f, attack.activeStart), t));
            // Combo branches retain combat pace; only the final recovery returns to full running.
            return Mathf.SmoothStep(cruise, baseSpeed, Mathf.InverseLerp(Mathf.Max(attack.activeEnd, attack.comboAcceptFrom), .985f, t));
        }
        void BeginMovementFrame()
        {
            if (movementFrame == Time.frameCount) return;
            movementFrame = Time.frameCount; frameOrigin = transform.position;
        }
        void LateUpdate()
        {
            Vector3 resolved = movementFrame == Time.frameCount ? transform.position - frameOrigin : Vector3.zero;
            resolved.y = 0;
            ActualPlanarVelocity = Time.deltaTime > .000001f ? resolved / Time.deltaTime : Vector3.zero;
            IsSprinting = sprintRequested && !combat.IsAttacking && !combat.IsDodging && combat.CanAct
                && !UIInputBlocked && ActualPlanarVelocity.sqrMagnitude > .01f;
            bool moving = !UIInputBlocked && combat.CanAct && !combat.IsAttacking && !combat.IsDodging
                && Grounded && AttackMovementIntent.sqrMagnitude > .01f && ActualPlanarVelocity.sqrMagnitude > .04f;
            if (moving && !wasMoving) { MovementStartSequence++; MovementStarted?.Invoke(); }
            wasMoving = moving;
            combat.Animation.Locomotion(ActualPlanarVelocity.magnitude / Mathf.Max(.1f, EffectiveRunSpeed), Grounded && verticalVelocity <= 0,
                combat.IsGuarding, combat.Stats ? combat.Stats.LocomotionSpeedMultiplier : 1, jumpTimeScale);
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
        public void ResetMotion()
        {
            velocity = AttackMovementIntent = ActualPlanarVelocity = Vector3.zero;
            verticalVelocity = -2; LockTarget = null; jumpRequested = -100; lastGrounded = -100;
            sprintRequested = IsSprinting = airborneSinceGround = wasMoving = false;
            LastLandingSpeed = 0; movementFrame = -1;
            followingAttack = false; attackEntrySpeed = 0; jumpTimeScale = 1;
        }
    }
}
