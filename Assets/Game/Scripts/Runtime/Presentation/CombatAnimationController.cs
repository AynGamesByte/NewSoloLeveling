using UnityEngine;

namespace SoloLeveling.Combat
{
    // Contact queries run in CharacterCombat.LateUpdate (order 0). Body accents
    // are restored before Animator evaluation and applied only after those queries.
    [DefaultExecutionOrder(50)]
    public sealed class CombatAnimationController : MonoBehaviour
    {
        public Animator animator;
        public AnimationClip guardReaction;
        public AnimationClip hitReaction;
        public Transform visual;
        [Header("Player action timing")]
        [Range(1, 2)] public float playerWindupSpeed = 1.5f;
        [Range(1, 2)] public float playerHeavyWindupSpeed = 1.2f;
        [Range(.015f, .08f)] public float playerAttackBlend = .045f;
        [Range(.015f, .1f)] public float playerLocomotionBlend = .06f;
        [Header("Player attack body accents")]
        public bool playerAttackAccents = true;
        [Range(0, 24)] public float torsoCoil = 16;
        [Range(0, 12)] public float torsoLean = 7;
        [Range(0, 6)] public float hipCounterTurn = 3;
        [Header("Player movement body accents (visual only)")]
        public bool playerMovementAccents = true;
        [Range(0, 14)] public float runLean = 9;
        [Range(0, 12)] public float turnLean = 7;
        [Range(0, 10)] public float startStopLean = 5;
        [Range(0, .12f)] public float landingCompression = .08f;
        [Range(0, 18)] public float dodgeLean = 12;
        public bool MovementAccentApplied { get; private set; }
        static readonly int MoveSpeed = Animator.StringToHash("MoveSpeed");
        static readonly int LocomotionSpeed = Animator.StringToHash("LocomotionSpeed");
        static readonly int JumpPlaybackSpeed = Animator.StringToHash("JumpPlaybackSpeed");
        static readonly int Grounded = Animator.StringToHash("Grounded");
        static readonly int Guarding = Animator.StringToHash("Guarding");
        static readonly int AttackSpeed = Animator.StringToHash("AttackSpeed");
        static readonly int DodgeSpeed = Animator.StringToHash("DodgeSpeed");
        static readonly int Action = Animator.StringToHash("Action");
        static readonly int GuardState = Animator.StringToHash("Base Layer.Guard");
        int attackHash;
        Quaternion initialRotation;
        CharacterCombat combat;
        PlayerController player;
        bool exaggeratedEnemy;
        Transform lowerTorso, upperTorso;
        Quaternion animatedLowerRotation, animatedUpperRotation;
        Vector3 animatedLowerPosition, animatedLowerScale;
        uint movementSequence, jumpSequence, landingSequence;
        float startAt = -100, stopAt = -100, turnAt = -100, jumpAt = -100, landingAt = -100, dodgeExitAt = -100;
        float lastYaw, turnAmount, landingStrength;
        bool wasMoving, wasDodging;
        DodgeDirection lastDodgeDirection;
        bool accentApplied, bonesCached;
        RuntimeAnimatorController locomotionSpeedController;
        bool hasLocomotionSpeed, hasJumpPlaybackSpeed;
        void Awake()
        {
            initialRotation = visual.localRotation;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            exaggeratedEnemy = GetComponent<BrainrotEnemy>();
            CachePlayerBones();
        }
        void OnEnable() { CachePlayerBones(); ResetMovementSignals(); }
        void CachePlayerBones()
        {
            if (bonesCached || !animator) return;
            bonesCached = true;
            // Preserve the Generic R15 rig and leave brainrot Transform animation alone.
            player = GetComponent<PlayerController>();
            if (!player) return;
            combat = GetComponent<CharacterCombat>();
            lowerTorso = animator.transform.Find("__r15_Armature/HumanoidRootPart/LowerTorso");
            if (lowerTorso) upperTorso = lowerTorso.Find("UpperTorso");
        }
        void Update() => RestoreAttackAccent();
        void LateUpdate()
        {
            UpdateMovementSignals();
            if (combat && combat.IsAttacking) ApplyAttackAccent();
            else ApplyMovementAccent();
        }
        void ApplyAttackAccent()
        {
            if (!playerAttackAccents || !combat || !lowerTorso || !upperTorso || !combat.IsAttacking
                || combat.Health.IsDead || combat.IsDodging || combat.IsStaggered || combat.Posture.IsBroken) return;
            var attack = combat.CurrentAttack;
            float t = combat.AttackNormalizedTime;
            float windupEnd = Mathf.Max(0, attack.activeStart - Mathf.Min(.04f, attack.activeStart * .2f));
            float windup = 0, follow = 0;
            if (windupEnd > .001f && t < windupEnd)
            {
                float u = Mathf.Clamp01(t / windupEnd);
                windup = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .65f, u))
                    * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.65f, 1, u)));
            }
            float recoveryStart = attack.activeEnd + .015f;
            float recoveryEnd = Mathf.Min(.965f, attack.comboAcceptFrom - .015f);
            if (recoveryEnd > recoveryStart && t > recoveryStart && t < recoveryEnd)
            {
                float u = Mathf.InverseLerp(recoveryStart, recoveryEnd, t);
                follow = Mathf.Sin(u * Mathf.PI * 2) * Mathf.Exp(-2 * u) * (1 - u);
            }
            if (Mathf.Abs(windup) + Mathf.Abs(follow) < .0001f) return;
            int step = Mathf.Max(0, combat.ComboIndex);
            float side = (step & 1) == 0 ? 1 : -1;
            bool finisher = !combat.IsHeavyAttack && !combat.IsAirAttack && combat.weapon
                && combat.weapon.LightAttackCount > 1 && step == combat.weapon.LightAttackCount - 1;
            float strength = combat.IsHeavyAttack ? 1.4f : finisher ? 1.25f : step > 0 ? 1.08f : 1;
            float coil = Mathf.Min(30, Mathf.Clamp(torsoCoil, 0, 24) * strength);
            float lean = Mathf.Min(15, Mathf.Clamp(torsoLean, 0, 12) * strength);
            float twist = side * coil * (-windup + follow * .75f);
            float pitch = lean * (-windup * .55f + follow);
            CaptureAccentPose();
            // Actor-space axes avoid assuming Humanoid or the imported bones' local basis.
            lowerTorso.localRotation = Quaternion.AngleAxis(side * Mathf.Min(5, Mathf.Clamp(hipCounterTurn, 0, 6)
                * strength) * (windup - follow * .5f), lowerTorso.parent.InverseTransformDirection(transform.up)) * animatedLowerRotation;
            upperTorso.localRotation = Quaternion.AngleAxis(twist, upperTorso.parent.InverseTransformDirection(transform.up))
                * Quaternion.AngleAxis(pitch, upperTorso.parent.InverseTransformDirection(transform.right)) * animatedUpperRotation;
        }
        static float Pulse(float elapsed, float duration)
        {
            float t = elapsed / duration;
            return t > 0 && t < 1 ? Mathf.Sin(t * Mathf.PI) * (1 - t * .35f) : 0;
        }
        void ResetMovementSignals()
        {
            startAt = stopAt = turnAt = jumpAt = landingAt = dodgeExitAt = -100;
            wasMoving = wasDodging = false; turnAmount = landingStrength = 0;
            lastYaw = transform.eulerAngles.y;
            if (!player) return;
            movementSequence = player.MovementStartSequence;
            jumpSequence = player.JumpSequence; landingSequence = player.LandingSequence;
        }
        void UpdateMovementSignals()
        {
            if (!player || !combat) return;
            float now = Time.time;
            bool moving = player.ActualPlanarVelocity.sqrMagnitude > .04f;
            if (player.MovementStartSequence != movementSequence)
            { movementSequence = player.MovementStartSequence; startAt = now; }
            if (wasMoving && !moving && player.Grounded && !combat.IsDodging) stopAt = now;
            if (player.JumpSequence != jumpSequence)
            { jumpSequence = player.JumpSequence; jumpAt = now; }
            if (player.LandingSequence != landingSequence)
            {
                landingSequence = player.LandingSequence; landingAt = now;
                landingStrength = player.LastLandingSpeed >= 3 ? Mathf.Clamp01(player.LastLandingSpeed / 12) : 0;
            }
            float yaw = transform.eulerAngles.y;
            float turn = Mathf.DeltaAngle(lastYaw, yaw);
            if (moving && player.Grounded && !combat.IsDodging && Mathf.Abs(turn) > 12)
            { turnAt = now; turnAmount = Mathf.Clamp(turn / 65, -1, 1); }
            if (wasDodging && !combat.IsDodging) dodgeExitAt = now;
            if (combat.IsDodging) lastDodgeDirection = combat.CurrentDodgeDirection;
            wasMoving = moving; wasDodging = combat.IsDodging; lastYaw = yaw;
        }
        void ApplyMovementAccent()
        {
            if (!playerMovementAccents || !player || !player.isActiveAndEnabled || player.UIInputBlocked
                || !combat || !lowerTorso || !upperTorso || combat.Health.IsDead || !combat.CanAct
                || combat.IsAttacking) return;
            float now = Time.time;
            float speed = Mathf.Clamp01(player.ActualPlanarVelocity.magnitude / Mathf.Max(.1f, player.EffectiveRunSpeed));
            Vector3 localVelocity = transform.InverseTransformDirection(player.ActualPlanarVelocity);
            float sideways = Mathf.Clamp(localVelocity.x / Mathf.Max(.1f, player.EffectiveRunSpeed), -1, 1);
            float turn = turnAmount * Pulse(now - turnAt, .16f);
            float pitch = speed * runLean * (player.IsSprinting ? 1 : .45f);
            pitch += startStopLean * (Pulse(now - startAt, .15f) - Pulse(now - stopAt, .14f));
            float roll = -turnLean * (turn + sideways * .55f);
            float twist = -turn * 5;
            float compression = landingCompression * landingStrength * Pulse(now - landingAt, .22f);
            float stretch = 1 + .055f * Pulse(now - jumpAt, .16f) - compression;
            if (!player.Grounded)
            {
                stretch += Mathf.Clamp01(Mathf.Abs(player.VerticalSpeed) / 14) * .02f;
                pitch += Mathf.Abs(player.VerticalSpeed) < 2 ? -2 : 2;
            }
            if (combat.IsDodging)
            {
                float phase = Mathf.Clamp01(combat.DodgeNormalizedTime);
                float drive = Mathf.Sin(phase * Mathf.PI) * (1 - phase * .4f);
                float forward = lastDodgeDirection == DodgeDirection.Forward ? 1 : lastDodgeDirection == DodgeDirection.Backward ? -1 : 0;
                float side = lastDodgeDirection == DodgeDirection.Right ? 1 : lastDodgeDirection == DodgeDirection.Left ? -1 : 0;
                pitch = forward * dodgeLean * drive; roll = -side * dodgeLean * drive;
                twist = -side * 4 * drive; stretch = 1 + .045f * drive; compression = 0;
            }
            else
            {
                float rebound = Pulse(now - dodgeExitAt, .14f);
                pitch -= (lastDodgeDirection == DodgeDirection.Backward ? -1 : lastDodgeDirection == DodgeDirection.Forward ? 1 : 0) * rebound * 4;
                roll += (lastDodgeDirection == DodgeDirection.Left ? -1 : lastDodgeDirection == DodgeDirection.Right ? 1 : 0) * rebound * 3;
            }
            if (Mathf.Abs(pitch) + Mathf.Abs(roll) + Mathf.Abs(twist) + Mathf.Abs(stretch - 1) < .0001f) return;
            CaptureAccentPose(); MovementAccentApplied = true;
            lowerTorso.localRotation = Quaternion.AngleAxis(pitch * .35f, lowerTorso.parent.InverseTransformDirection(transform.right))
                * Quaternion.AngleAxis(roll * .35f, lowerTorso.parent.InverseTransformDirection(transform.forward)) * animatedLowerRotation;
            upperTorso.localRotation = Quaternion.AngleAxis(twist, upperTorso.parent.InverseTransformDirection(transform.up))
                * Quaternion.AngleAxis(pitch * .65f, upperTorso.parent.InverseTransformDirection(transform.right))
                * Quaternion.AngleAxis(roll * .65f, upperTorso.parent.InverseTransformDirection(transform.forward)) * animatedUpperRotation;
            // Only the animated subtree deforms. Actor, capsule and equipped holder offsets stay intact.
            float width = 1 / Mathf.Sqrt(Mathf.Max(.8f, stretch));
            lowerTorso.localScale = Vector3.Scale(animatedLowerScale, new Vector3(width, stretch, width));
            // This imported Generic rig uses small native bone units under a scaled
            // parent. Convert a world-space distance as a vector: transforming only
            // its direction magnifies a centimetre landing accent into metres.
            lowerTorso.localPosition = animatedLowerPosition
                - lowerTorso.parent.InverseTransformVector(transform.up * (compression * .45f));
        }
        void CaptureAccentPose()
        {
            animatedLowerRotation = lowerTorso.localRotation; animatedUpperRotation = upperTorso.localRotation;
            animatedLowerPosition = lowerTorso.localPosition; animatedLowerScale = lowerTorso.localScale;
            accentApplied = true;
        }
        void RestoreAttackAccent()
        {
            if (!accentApplied) return;
            if (upperTorso) upperTorso.localRotation = animatedUpperRotation;
            if (lowerTorso)
            {
                lowerTorso.localRotation = animatedLowerRotation;
                lowerTorso.localPosition = animatedLowerPosition; lowerTorso.localScale = animatedLowerScale;
            }
            accentApplied = false;
            MovementAccentApplied = false;
        }
        void OnDisable() { RestoreAttackAccent(); ResetMovementSignals(); }
        public void Locomotion(float speed, bool grounded, bool guarding, float playbackSpeed = 1, float jumpPlaybackSpeed = 1)
        {
            // Player input and feet stop immediately; NPC blend timing remains unchanged.
            if (player)
            {
                animator.SetFloat(MoveSpeed, speed);
                SetLocomotionPlayback(Mathf.Lerp(1, Mathf.Max(.05f, playbackSpeed), Mathf.Clamp01(speed)), jumpPlaybackSpeed);
            }
            else animator.SetFloat(MoveSpeed, speed, .09f, Time.deltaTime);
            animator.SetBool(Grounded, grounded);
            animator.SetBool(Guarding, guarding);
        }
        void SetLocomotionPlayback(float value, float jumpValue)
        {
            var controller = animator.runtimeAnimatorController;
            if (locomotionSpeedController != controller)
            {
                locomotionSpeedController = controller;
                hasLocomotionSpeed = hasJumpPlaybackSpeed = false;
                for (int i = 0; i < animator.parameterCount; i++)
                {
                    var parameter = animator.GetParameter(i);
                    if (parameter.type != AnimatorControllerParameterType.Float) continue;
                    if (parameter.nameHash == LocomotionSpeed) hasLocomotionSpeed = true;
                    if (parameter.nameHash == JumpPlaybackSpeed) hasJumpPlaybackSpeed = true;
                }
            }
            if (hasLocomotionSpeed) animator.SetFloat(LocomotionSpeed, value);
            if (hasJumpPlaybackSpeed) animator.SetFloat(JumpPlaybackSpeed, Mathf.Max(1, jumpValue));
        }
        // Playback accelerates the anticipation, not the normalized contact window.
        // CharacterCombat remains the sole owner of phase/contact progression.
        public float AttackPlaybackMultiplier(AttackDefinition attack, float normalized)
        {
            if (!player || attack == null || attack.activeStart <= .001f || normalized >= attack.activeStart) return 1;
            float boost = combat && combat.IsHeavyAttack ? playerHeavyWindupSpeed : playerWindupSpeed;
            float windup = Mathf.Clamp01(normalized / attack.activeStart);
            float release = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.65f, 1, windup));
            return Mathf.Lerp(Mathf.Clamp(boost, 1, 2), 1, release);
        }
        public void StartAttack(AttackDefinition attack, float speed)
        {
            RestoreAttackAccent();
            attackHash = Animator.StringToHash("Base Layer." + attack.animatorState);
            animator.SetBool(Action, true);
            SetAttackSpeed(speed * attack.playbackSpeed * AttackPlaybackMultiplier(attack, 0));
            // State is evaluated immediately, so the first sample cannot read the previous attack.
            float blend = player ? Mathf.Max(.015f, playerAttackBlend / Mathf.Max(1, speed)) : exaggeratedEnemy ? .03f : .055f;
            animator.CrossFadeInFixedTime(attackHash, blend, 0, 0);
        }
        public void SetAttackSpeed(float value) => animator.SetFloat(AttackSpeed, Mathf.Max(.05f, value));
        public void GuardImmediately()
        {
            RestoreAttackAccent();
            ResetMovementSignals();
            attackHash = 0;
            animator.SetBool(Action, false);
            animator.SetBool(Guarding, true);
            // The combat owner has already ended its swing and armed the separate
            // parry clock. Evaluate the ready guard pose without an attack blend.
            animator.Play(GuardState, 0, 0);
            animator.Update(0);
        }
        public bool StartDodge(DodgeDirection direction, AnimationClip clip, float duration)
        {
            string state = direction == DodgeDirection.Backward ? "DodgeBackward" : direction == DodgeDirection.Left ? "DodgeLeft" :
                direction == DodgeDirection.Right ? "DodgeRight" : "DodgeForward";
            int hash = Animator.StringToHash("Base Layer." + state);
            if (!clip || !animator.HasState(0, hash)) return false;
            RestoreAttackAccent();
            animator.SetFloat(DodgeSpeed, clip.length / Mathf.Max(.15f, duration));
            animator.SetBool(Action, true);
            animator.CrossFadeInFixedTime(hash, exaggeratedEnemy ? .018f : .045f, 0, 0);
            return true;
        }
        public bool TryAttackTime(out float normalized)
        {
            var state = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0);
            normalized = state.normalizedTime;
            return state.fullPathHash == attackHash;
        }
        public void Reaction(bool guard) { RestoreAttackAccent(); animator.SetBool(Action, true); animator.CrossFadeInFixedTime(guard ? "GuardReaction" : "HitReaction", .035f, 0, 0); }
        public void Broken() { RestoreAttackAccent(); animator.SetBool(Action, true); animator.CrossFadeInFixedTime("Broken", .06f, 0, 0); }
        public void Die() { RestoreAttackAccent(); animator.SetBool(Action, true); animator.CrossFadeInFixedTime("Dead", .08f, 0, 0); }
        public void Resume() { RestoreAttackAccent(); animator.SetBool(Action, false); animator.CrossFadeInFixedTime("Locomotion", player ? Mathf.Clamp(playerLocomotionBlend, .015f, .1f) : .09f, 0, 0); }
        public void DeathPose(bool dead)
        {
            visual.localRotation = Quaternion.Slerp(visual.localRotation, initialRotation * Quaternion.Euler(dead ? 78 : 0, 0, 0), Time.deltaTime * 5);
        }
        public void ResetPose()
        {
            RestoreAttackAccent();
            ResetMovementSignals();
            visual.localRotation = initialRotation;
            animator.Rebind(); animator.Update(0); Resume();
        }
    }
}
