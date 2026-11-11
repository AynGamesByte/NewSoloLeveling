using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace SoloLeveling.Combat
{
    public enum AttackPhase { None, Windup, Active, Recovery }
    public enum HitResult { Hit, Blocked, Deflected, Deathblow, Ignored }

    [RequireComponent(typeof(Health), typeof(Posture), typeof(CombatAnimationController))]
    public sealed class CharacterCombat : MonoBehaviour
    {
        public static readonly List<CharacterCombat> All = new List<CharacterCombat>();
        public int team;
        public WeaponData weapon;
        public HitDetection hitDetection;
        [Header("Attack speed = BaseAttackSpeed × Strength factor × AttackSpeedMultiplier")]
        [FormerlySerializedAs("strength"), SerializeField, Min(0)] float baseStrength = 10;
        [Min(.05f)] public float attackSpeedMultiplier = 1;
        [Header("Deflect")]
        [Range(.05f, .4f)] public float deflectWindow = .18f;
        [Min(.1f)] public float deflectCooldown = .48f;
        [Tooltip("NPC release debounce. Player fresh presses are limited by deflectCooldown instead.")]
        [Min(0)] public float deflectReleaseToRearm = .18f;
        [Tooltip("Maximum closing-frame allowance for swept hit contacts; holding guard never rearms it.")]
        [Range(0, .05f)] public float deflectContactGrace = 1f / 30f;
        [Tooltip("Minimum fraction of incoming HP damage through a player's held guard. A timed deflect takes no HP damage.")]
        [Range(0, 1)] public float playerBlockChipFraction = .1f;
        [Min(0)] public float inputBuffer = .3f;
        [Min(.2f)] public float deathblowRange = 2.35f;
        [Header("Respawn")]
        public bool autoRespawn = true;
        [Min(1)] public float respawnDelay = 4;
        [Tooltip("XP granted to the lethal attacker's progression. Zero for training targets.")]
        [Min(0)] public int experienceReward;
        [Header("Actor-specific combat tuning")]
        [Min(0)] public float outgoingDamageMultiplier = 1;
        [Min(0)] public float outgoingPostureMultiplier = 1;
        [Tooltip("Whether a posture break makes this actor eligible for an instant deathblow.")]
        public bool allowDeathblow = true;
        [Min(1)] public float brokenDamageMultiplier = 1;
        [Tooltip("Ordinary hit interruption. Zero grants resistance to click-stun; deflections still interrupt.")]
        [Min(0)] public float normalHitStaggerDuration = .26f;
        [Header("Player attack flow")]
        public bool attackAssist = true;
        [Min(0)] public float assistRange = 7;
        [Min(0)] public float assistMaxTravel = 3;
        [Min(.5f)] public float assistStopDistance = 1.8f;
        [Range(0, 180)] public float assistMaxTurn = 180;
        [Min(0)] public float killContinuationWindow = .8f;
        [Min(0)] public float parryFollowupWindow = .55f;
        [Range(0, .15f)] public float dodgeAttackBuffer = .1f;
        public Health Health { get; private set; }
        public Posture Posture { get; private set; }
        public CombatAnimationController Animation { get; private set; }
        public CharacterStats Stats { get; private set; }
        public CharacterProgression Progression { get; private set; }
        public CombatFeelTarget Feel { get; private set; }
        public float Strength => Stats ? Stats.Strength : baseStrength;
        public float Dexterity => Stats ? Stats.Dexterity : 10;
        public float WeaponDamageMultiplier => weapon ? weapon.DamageMultiplier(Strength, Dexterity,
            Stats && Stats.Config ? Stats.Config.startingAttribute : 10) : 1;
        public AttackDefinition CurrentAttack { get; private set; }
        public float CurrentAreaRadius => CurrentAttack == null || CurrentAttack.areaRadius <= 0 ? 0
            : sizedEnemy && CurrentAttack == weapon.heavy ? Mathf.Max(Mathf.Max(CurrentAttack.areaRadius, sizedEnemy.MeleeDistance + .45f),
                sizedEnemy.balance ? sizedEnemy.balance.SlamRadiusAt(sizedEnemy.level) : Mathf.Lerp(5, 8, Mathf.InverseLerp(1, 100, sizedEnemy.level)))
            : sizedEnemy ? CurrentAttack.areaRadius * Mathf.Lerp(1, sizedEnemy.VisualSizeMultiplier, .5f) : CurrentAttack.areaRadius;
        public float StrikeFootprintScale => sizedEnemy ? sizedEnemy.VisualSizeMultiplier : 1;
        public bool IsBrainrot => sizedEnemy;
        public AttackPhase Phase { get; private set; }
        public float AttackNormalizedTime { get; private set; }
        public float EffectiveAttackSpeed => weapon ? weapon.baseAttackSpeed * weapon.StrengthSpeed(Strength)
            * Mathf.Max(.05f, attackSpeedMultiplier) * (player && Stats ? Stats.AttackSpeedMultiplier : 1) : 1;
        public float EffectiveDodgeSpeed => player && Stats ? Stats.DodgeSpeedMultiplier : 1;
        public float EffectiveDodgeDistance => weapon && weapon.dodge != null
            ? Mathf.Max(0, weapon.dodge.distance) * (player && Stats ? Stats.DodgeDistanceMultiplier : 1) : 0;
        public bool IsAttacking => CurrentAttack != null;
        public uint AttackSequence { get; private set; }
        public uint GuardCancelSequence { get; private set; }
        public uint LastCompletedAttackSequence { get; private set; }
        public CharacterCombat AssistedTarget => assistTarget;
        public float PlannedAssistTravel => assistTravel;
        public float AssistTravelled { get; private set; }
        public bool ParryFollowupReady => player && Time.time <= parryFollowupUntil;
        public bool IsParryFollowup { get; private set; }
        public bool HasAttackArmor => IsAttacking && CurrentAttack.uninterruptible && !Health.IsDead;
        // Commitment protects only from ordinary interruption. Damage, heavy blows,
        // parries and posture breaks keep their normal effect; slam armor is separate.
        public bool IsOrdinaryHitCommitted => sizedEnemy && sizedEnemy.freeflowPressure
            && IsAttacking && !HasAttackArmor && !Health.IsDead
            && AttackNormalizedTime >= CurrentAttack.activeStart * Mathf.Clamp(sizedEnemy.tuning
                ? sizedEnemy.tuning.headingLockFraction : sizedEnemy.AttackCommitFraction, .4f, .85f)
            && AttackNormalizedTime <= CurrentAttack.activeEnd;
        public bool LastHitWasPowerful { get; private set; }
        public float LastHitDisplacementScale { get; private set; } = 1;
        public bool LastHitStopsMovement { get; private set; } = true;
        public int ComboIndex { get; private set; } = -1;
        public bool IsAirAttack { get; private set; }
        public bool IsHeavyAttack { get; private set; }
        public bool HasBufferedAttack => bufferPending;
        public bool IsDodging { get; private set; }
        public uint DodgeSequence { get; private set; }
        public float DodgeTravelled { get; private set; }
        public Vector3 DodgeWorldDirection => dodgeDirection;
        public bool HasBufferedDodgeAttack => dodgeAttackPending;
        public DodgeDirection CurrentDodgeDirection { get; private set; }
        public float DodgeNormalizedTime => IsDodging ? Mathf.Clamp01((Time.time - dodgeStarted) / dodgeDuration) : 0;
        public bool IsDodgeInvulnerable => IsDodging && DodgeNormalizedTime >= dodgeInvulnerableStart && DodgeNormalizedTime <= dodgeInvulnerableEnd;
        public bool IsStaggered => Time.time < staggerUntil;
        public bool CanAct => !Health.IsDead && !Posture.IsBroken && !IsStaggered;
        public bool IsGuarding => guardHeld && CanAct && !IsAttacking && !IsDodging;
        public bool DeflectReady => IsGuarding && Time.time <= deflectUntil;
        public float LastDeflectTime { get; private set; } = -100;
        public string LastResult { get; private set; } = "Ready";
        public string State => Health.IsDead ? "Dead / respawning" : HasAttackArmor ? "UNSTOPPABLE SLAM" : Posture.IsBroken ? "POSTURE BROKEN" : IsStaggered ? "Stagger" : IsDodging ? "Dodge " + CurrentDodgeDirection : IsAttacking ? CurrentAttack.animatorState : DeflectReady ? "Deflect window" : IsGuarding ? "Guard" : "Ready";
        public float MovementScale => !CanAct || IsDodging ? 0 : IsAttacking ? (Phase == AttackPhase.Recovery ? .28f : .08f) : IsGuarding ? .4f : 1;
        bool guardHeld;
        float deflectUntil = -100, nextDeflect = -100, guardReleased = -100;
        float staggerUntil, reactionUntil, respawnAt, bufferUntil;
        bool bufferedHeavy, bufferPending;
        bool dodgeAttackPending, dodgeBufferedHeavy;
        bool playedSwingSound;
        int contactWindow = -1;
        float previousNormalized;
        CharacterController controller;
        BrainrotEnemy sizedEnemy;
        BrainrotKnockback recoil;
        PlayerController player;
        CharacterCombat assistTarget, assistLock, parryTarget;
        Vector3 assistDirection;
        float assistTravel, assistProgress, killContinuationUntil = -100, parryFollowupUntil = -100;
        float lastOrdinaryHitAt = -100;
        bool airAttackSpent;
        Vector3 dodgeDirection;
        float dodgeStarted, dodgeDuration, dodgeDistance, dodgePreviousTravel, nextDodge;
        float dodgeInvulnerableStart, dodgeInvulnerableEnd;
        CharacterCombat deathblowTarget;
        CharacterCombat damageSource;
        Vector3 spawnPosition;
        Quaternion spawnRotation;

        void Awake()
        {
            Health = GetComponent<Health>(); Posture = GetComponent<Posture>(); Animation = GetComponent<CombatAnimationController>();
            Stats = GetComponent<CharacterStats>(); Progression = GetComponent<CharacterProgression>();
            Feel = GetComponent<CombatFeelTarget>();
            controller = GetComponent<CharacterController>();
            recoil = GetComponent<BrainrotKnockback>();
            player = GetComponent<PlayerController>();
            sizedEnemy = GetComponent<BrainrotEnemy>();
            spawnPosition = transform.position; spawnRotation = transform.rotation;
            Health.Died += OnDeath; Posture.Broken += OnBroken; Posture.Recovered += OnRecovered;
        }
        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); ClearPlayerFlow(); }
        void OnDestroy()
        {
            if (Health) Health.Died -= OnDeath;
            if (Posture) { Posture.Broken -= OnBroken; Posture.Recovered -= OnRecovered; }
        }
        void Update()
        {
            Animation.DeathPose(Health.IsDead);
            if (Health.IsDead)
            {
                if (autoRespawn && Time.time >= respawnAt) Respawn();
                return;
            }
            if (IsAttacking) Animation.SetAttackSpeed(EffectiveAttackSpeed * CurrentAttack.playbackSpeed
                * Animation.AttackPlaybackMultiplier(CurrentAttack, AttackNormalizedTime));
            if (controller && controller.isGrounded && !IsAirAttack) airAttackSpent = false;
            if (reactionUntil > 0 && Time.time >= reactionUntil && CanAct && !IsAttacking && !IsDodging)
            { reactionUntil = 0; Animation.Resume(); }
            if (bufferPending && Time.time > bufferUntil) bufferPending = false;
        }
        void LateUpdate()
        {
            if (IsDodging)
            {
                float tDodge = DodgeNormalizedTime;
                // NPC dash has a short acceleration impulse and hard deceleration;
                // the player's established displacement curve stays unchanged.
                float travelDodge = sizedEnemy ? Mathf.SmoothStep(0, 1, Mathf.Clamp01(tDodge / .9f))
                    : 1 - (1 - tDodge) * (1 - tDodge);
                Vector3 displacement = dodgeDirection * ((travelDodge - dodgePreviousTravel) * dodgeDistance);
                // Accumulate tiny high-FPS steps until CC can represent them;
                // otherwise a legitimate zero-distance Move looks obstructed.
                if (sizedEnemy && displacement.magnitude < Mathf.Max(.002f, controller.minMoveDistance) && tDodge < 1) return;
                Vector3 beforeDodge = transform.position;
                bool moved = !sizedEnemy || sizedEnemy.MoveDash(displacement);
                if (!sizedEnemy) controller.Move(displacement);
                DodgeTravelled += Mathf.Max(0, Vector3.Dot(transform.position - beforeDodge, dodgeDirection));
                dodgePreviousTravel = travelDodge;
                if (!moved) { Interrupt(.2f, false); return; }
                if (tDodge >= 1)
                {
                    IsDodging = false; Animation.Resume();
                    bool followup = dodgeAttackPending, heavy = dodgeBufferedHeavy;
                    dodgeAttackPending = false;
                    if (followup && player && player.isActiveAndEnabled && !player.UIInputBlocked && CanAct && !guardHeld)
                        TryAttack(heavy, player.Airborne);
                }
                return;
            }
            if (!IsAttacking || !Animation.TryAttackTime(out float t)) return;
            AttackNormalizedTime = t;
            Phase = t < CurrentAttack.activeStart ? AttackPhase.Windup : t <= CurrentAttack.activeEnd ? AttackPhase.Active : AttackPhase.Recovery;
            MoveAttackAssist(t);
            bool enemyMotion = sizedEnemy && sizedEnemy.MoveAttack(t, previousNormalized);
            if (!IsAttacking) return;
            if (!enemyMotion)
            {
                float travel = (Mathf.InverseLerp(CurrentAttack.activeStart, CurrentAttack.activeEnd, t) - Mathf.InverseLerp(CurrentAttack.activeStart, CurrentAttack.activeEnd, previousNormalized)) * CurrentAttack.forwardTravel;
                if (travel > 0 && controller && (!recoil || !recoil.BlocksActions)) controller.Move(transform.forward * travel);
            }
            if (CurrentAttack.activeWindows != null && CurrentAttack.activeWindows.Length > 0)
            {
                SampleContactWindows(t);
                if (!IsAttacking) return;
                previousNormalized = t;
                if (t >= .985f) EndAttack();
                return;
            }
            // Intersect the traversed normalized interval, including a whole active window skipped by a slow frame.
            bool active = t >= CurrentAttack.activeStart && previousNormalized <= CurrentAttack.activeEnd;
            if (active)
            {
                if (!playedSwingSound)
                {
                    playedSwingSound = true;
                    if (sizedEnemy) sizedEnemy.NotifyPressureContact();
                    if (CurrentAttack.areaRadius > 0 && (!sizedEnemy || CurrentAttack == weapon.heavy))
                        CombatFeedback.Slam(transform.position, CurrentAreaRadius, this);
                    else if (CurrentAttack.areaRadius > 0) CombatFeedback.EnemyImpact(this);
                    else CombatFeedback.Whoosh(AimPoint, IsHeavyAttack, this);
                }
                if (deathblowTarget)
                {
                    if (deathblowTarget.Posture.IsBroken && !deathblowTarget.Health.IsDead && Vector3.Distance(transform.position, deathblowTarget.transform.position) <= deathblowRange + .3f)
                    {
                        deathblowTarget.ApplyHealthDamage(deathblowTarget.Health.maximum, this);
                        CombatFeedback.Emit(HitResult.Deathblow, deathblowTarget.AimPoint);
                        LastResult = "DEATHBLOW";
                    }
                    deathblowTarget = null;
                }
                else
                {
                    float interval = t - previousNormalized;
                    float from = interval > .00001f ? Mathf.Clamp01((CurrentAttack.activeStart - previousNormalized) / interval) : 0;
                    float to = interval > .00001f ? Mathf.Clamp01((CurrentAttack.activeEnd - previousNormalized) / interval) : 1;
                    hitDetection.Sample(this, true, from, to);
                }
            }
            else hitDetection.Sample(this, false);
            // A deflection can cancel this attack inside Sample.
            if (!IsAttacking) return;
            previousNormalized = t;
            if (bufferPending && t >= CurrentAttack.comboAcceptFrom && CanAct && !guardHeld)
            {
                bool heavy = bufferedHeavy;
                int next = !heavy && !IsHeavyAttack && !IsAirAttack ? (ComboIndex + 1) % weapon.LightAttackCount : 0;
                bufferPending = false;
                StartAttack(heavy ? weapon.heavy : weapon.LightAttack(next), heavy ? -1 : next, heavy, false);
                return;
            }
            if (t >= .985f) EndAttack();
        }
        void SampleContactWindows(float normalized)
        {
            var attack = CurrentAttack;
            float interval = normalized - previousNormalized;
            bool sampled = false;
            for (int i = 0; i < attack.ContactWindowCount && IsAttacking; i++)
            {
                Vector2 window = attack.ContactWindow(i);
                if (normalized < window.x || previousNormalized > window.y) continue;
                if (contactWindow != i)
                {
                    contactWindow = i;
                    hitDetection.BeginContactWindow(i);
                    if (sizedEnemy) sizedEnemy.NotifyPressureContact(i);
                    // Large waves have their own single landing cue. Compact
                    // multi-hit areas use the existing restrained swing accent.
                    CombatFeedback.Whoosh(AimPoint, IsHeavyAttack, this);
                }
                float from = interval > .00001f ? Mathf.Clamp01((window.x - previousNormalized) / interval) : 0;
                float to = interval > .00001f ? Mathf.Clamp01((window.y - previousNormalized) / interval) : 1;
                hitDetection.Sample(this, true, from, to, false);
                sampled = true;
            }
            if (IsAttacking) hitDetection.CommitPose(sampled && normalized <= attack.ContactWindow(Mathf.Max(0, contactWindow)).y);
        }
        public Vector3 AimPoint => transform.position + Vector3.up * 1.15f;
        public bool TryEquipWeapon(WeaponData selected, RuntimeAnimatorController controller)
        {
            if (!selected || !controller || !CanAct || IsAttacking || IsDodging) return false;
            bufferPending = false; guardHeld = false; deflectUntil = -100; reactionUntil = 0;
            ClearPlayerFlow();
            hitDetection.EndSwing(); weapon = selected;
            ComboIndex = -1;
            Animation.animator.runtimeAnimatorController = controller;
            Animation.animator.SetBool("Guarding", false);
            Animation.Resume();
            LastResult = "Ready";
            return true;
        }
        public void SetGuard(bool held)
        {
            if (held == guardHeld) return;
            guardHeld = held;
            if (!held) { guardReleased = Time.time; deflectUntil = -100; return; }
            bufferPending = false;
            dodgeAttackPending = false;
            // Only the fresh press reaches this branch. A held guard cannot repeatedly
            // cancel/rearm attacks or reset the separate deflect clock.
            if (player && CanAct && IsAttacking && !IsDodging)
            {
                CancelAttack();
                ClearPlayerFlow();
                reactionUntil = 0;
                if (hitDetection.trail) hitDetection.trail.Clear();
                if (hitDetection.secondaryTrail) hitDetection.secondaryTrail.Clear();
                GuardCancelSequence++;
                LastResult = "Guard cancel";
                Animation.GuardImmediately();
            }
            if (CanAct && !IsAttacking && !IsDodging && Time.time >= nextDeflect
                && (player || Time.time - guardReleased >= deflectReleaseToRearm))
            { deflectUntil = Time.time + deflectWindow; nextDeflect = Time.time + deflectCooldown; }
            if (player && CanAct && !IsAttacking && !IsDodging && !player.UIInputBlocked)
                FaceGuardThreat(player.SelectGuardThreat(Mathf.Max(assistRange, 8)));
        }
        void FaceGuardThreat(CharacterCombat attacker)
        {
            if (!attacker) return;
            Vector3 direction = attacker.transform.position - transform.position; direction.y = 0;
            if (direction.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(direction);
        }
        public bool TryAttack(bool heavy, bool airborne = false)
        {
            if (!CanAct || guardHeld || !weapon) return false;
            if (IsDodging)
            {
                // Only a fresh late press is remembered. It never shortens the dodge,
                // extends invulnerability, or gives NPCs an automatic extra attack.
                float remaining = dodgeDuration - (Time.time - dodgeStarted);
                if (!dodgeAttackPending && player && player.isActiveAndEnabled && !player.UIInputBlocked
                    && !airborne && remaining >= 0 && remaining <= dodgeAttackBuffer)
                { dodgeAttackPending = true; dodgeBufferedHeavy = heavy; }
                return false;
            }
            if (HasAttackArmor) return false;
            if (IsAttacking)
            {
                if (!IsAirAttack && !airborne && AttackNormalizedTime >= CurrentAttack.comboInputFrom)
                {
                    bufferPending = true; bufferedHeavy = heavy;
                    bufferUntil = Time.time + (1 - Mathf.Clamp01(AttackNormalizedTime)) * CurrentAttack.Duration(EffectiveAttackSpeed) + inputBuffer;
                }
                return false;
            }
            if (airborne)
            {
                if (airAttackSpent) return false;
                var attack = heavy && weapon.airHeavy != null && weapon.airHeavy.clip ? weapon.airHeavy : weapon.airLight;
                if (attack == null || !attack.clip) return false;
                if (!StartAttack(attack, -1, heavy, true)) return false;
                airAttackSpent = true;
                return true;
            }
            return StartAttack(heavy ? weapon.heavy : weapon.light, heavy ? -1 : 0, heavy, false);
        }
        public bool TryAttackVariant(int index)
        {
            if (!CanAct || guardHeld || !weapon || IsDodging || IsAttacking || index < 0 || index >= weapon.LightAttackCount) return false;
            return StartAttack(weapon.LightAttack(index), index, false, false);
        }
        public bool TryEnemyComboAttack(int variant)
        {
            if (!sizedEnemy || !CanAct || guardHeld || !weapon || IsDodging || !IsAttacking || HasAttackArmor
                || AttackNormalizedTime < CurrentAttack.comboAcceptFrom) return false;
            bool heavy = variant == -2;
            if (!heavy && (variant < 0 || variant >= weapon.LightAttackCount || variant == 5)) return false;
            var next = heavy ? weapon.heavy : weapon.LightAttack(variant);
            if (next == null || !next.clip) return false;
            // Finish only after the contact and punish window. Start the next
            // authored state directly, without an intervening idle pose.
            LastCompletedAttackSequence = AttackSequence;
            CancelAttack();
            return StartAttack(next, heavy ? -1 : variant, heavy, false);
        }
        bool StartAttack(AttackDefinition attack, int comboIndex, bool heavy, bool airborne)
        {
            if (attack == null || !attack.clip) return false;
            hitDetection.EndSwing();
            CurrentAttack = attack; ComboIndex = comboIndex; IsHeavyAttack = heavy; IsAirAttack = airborne;
            IsParryFollowup = !heavy && !airborne && ParryFollowupReady;
            unchecked { AttackSequence++; }
            if (attack.uninterruptible) Feel?.ResetFeedbacks();
            bufferPending = false;
            // A freeflow guard break creates a punish window, not a hidden
            // instant execution inherited from the old dueling prototype.
            deathblowTarget = airborne || sizedEnemy && sizedEnemy.freeflowPressure ? null : FindDeathblowTarget();
            if (deathblowTarget)
            {
                Vector3 direction = deathblowTarget.transform.position - transform.position; direction.y = 0;
                if (direction.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(direction);
            }
            PrepareAttackAssist();
            parryFollowupUntil = -100; parryTarget = null;
            previousNormalized = 0; AttackNormalizedTime = 0; Phase = AttackPhase.Windup; playedSwingSound = false; contactWindow = -1;
            Posture.Pressure(); hitDetection.BeginSwing();
            Animation.StartAttack(CurrentAttack, EffectiveAttackSpeed);
            reactionUntil = 0;
            return true;
        }
        public void ClearAttackBuffer() { bufferPending = false; ClearPlayerFlow(); }
        public bool TryDodge(Vector3 worldDirection)
        {
            return StartDodge(worldDirection, EffectiveDodgeDistance,
                weapon && weapon.dodge != null ? weapon.dodge.duration / EffectiveDodgeSpeed : .42f, false);
        }
        public bool TryEnemyDash(Vector3 worldDirection, float distance, float duration, bool ignoreCooldown = false)
            => sizedEnemy && StartDodge(worldDirection, Mathf.Max(0, distance), Mathf.Max(.15f, duration), ignoreCooldown);
        bool StartDodge(Vector3 worldDirection, float distance, float duration, bool ignoreCooldown)
        {
            if (HasAttackArmor) return false;
            if (!CanAct || IsDodging || !weapon || weapon.dodge == null || !controller || !controller.isGrounded
                || !ignoreCooldown && Time.time < nextDodge) return false;
            if (IsAttacking && AttackNormalizedTime < CurrentAttack.comboAcceptFrom) return false;
            worldDirection.y = 0;
            if (worldDirection.sqrMagnitude < .001f) worldDirection = -transform.forward;
            worldDirection.Normalize();
            Vector3 local = transform.InverseTransformDirection(worldDirection);
            var direction = Mathf.Abs(local.x) > Mathf.Abs(local.z) ? (local.x < 0 ? DodgeDirection.Left : DodgeDirection.Right) :
                local.z < 0 ? DodgeDirection.Backward : DodgeDirection.Forward;
            var settings = weapon.dodge;
            duration = Mathf.Max(.15f, duration);
            if (!Animation.StartDodge(direction, settings.Clip(direction), duration)) return false;
            CancelAttack(); bufferPending = false; guardHeld = false; deflectUntil = -100; reactionUntil = 0;
            ClearPlayerFlow();
            IsDodging = true; CurrentDodgeDirection = direction; dodgeDirection = worldDirection;
            DodgeSequence++;
            dodgeStarted = Time.time; dodgeDuration = duration; dodgeDistance = distance; DodgeTravelled = 0;
            dodgeInvulnerableStart = settings.invulnerableStart; dodgeInvulnerableEnd = settings.invulnerableEnd;
            dodgePreviousTravel = 0; nextDodge = Time.time + Mathf.Max(duration, settings.cooldown / EffectiveDodgeSpeed);
            LastResult = "Dodge";
            if (sizedEnemy) CombatFeedback.EnemyDash(this, worldDirection);
            return true;
        }
        public CharacterCombat FindDeathblowTarget()
        {
            CharacterCombat nearest = null; float best = deathblowRange;
            foreach (var target in All)
            {
                if (target == this || target.team == team || target.Health.IsDead || !target.Posture.IsBroken || !target.allowDeathblow) continue;
                float distance = Vector3.Distance(transform.position, target.transform.position);
                if (distance < best && Vector3.Dot(transform.forward, (target.transform.position - transform.position).normalized) > .15f && !hitDetection.Obstructed(this, target))
                { nearest = target; best = distance; }
            }
            return nearest;
        }
        public HitResult ReceiveHit(CharacterCombat attacker, AttackDefinition attack, Vector3 point)
        {
            if (Health.IsDead || attacker == this || attacker.team == team) return HitResult.Ignored;
            if (IsDodgeInvulnerable)
            {
                CombatFeedback.DodgeAvoided(this, point, attacker);
                return HitResult.Ignored;
            }
            Vector3 incoming = attacker.transform.position - transform.position; incoming.y = 0;
            bool frontal = Vector3.Dot(transform.forward, incoming.normalized) >= Mathf.Cos(weapon.guardHalfAngle * Mathf.Deg2Rad);
            if (IsGuarding && (player || frontal))
            {
                // Weapon/actor contacts sweep the traversed frame, including a
                // window crossed between samples. Give a player's closing parry
                // frame the same treatment; release/consumption clears this clock.
                bool closingFrame = player && Time.time - Mathf.Min(Time.deltaTime, deflectContactGrace) <= deflectUntil;
                if (DeflectReady || closingFrame)
                {
                    // A fresh timed guard may counter a rear strike without requiring
                    // the camera to spin. Holding guard after this window never tracks.
                    if (player) FaceGuardThreat(attacker);
                    deflectUntil = -100; LastDeflectTime = Time.time; LastResult = "DEFLECT!";
                    float deflectDamage = weapon.deflectPostureDamage + attack.postureDamage * Mathf.Max(0, attacker.outgoingPostureMultiplier) * .25f;
                    attacker.Posture.Add(deflectDamage * (Stats ? Stats.DeflectPostureMultiplier : 1));
                    attacker.Interrupt(.3f, true);
                    if (!attacker.HasAttackArmor) attacker.Feel?.Parried(point);
                    Feel?.Parried(point);
                    Animation.Reaction(true);
                    // Keep the guard reaction brief so the player can answer the
                    // next threat with another deliberate fresh press.
                    reactionUntil = Time.time + (player ? .1f : .22f);
                    if (player)
                    {
                        // A successful counter must not leave a hidden lockout
                        // longer than the next coordinated enemy's response gap.
                        nextDeflect = Mathf.Min(nextDeflect, reactionUntil);
                        parryFollowupUntil = Time.time + parryFollowupWindow; parryTarget = attacker;
                    }
                    Posture.Pressure();
                    CombatFeedback.Emit(HitResult.Deflected, point, -incoming);
                    return HitResult.Deflected;
                }
                LastResult = "Blocked";
                float chip = player ? Mathf.Max(weapon.blockChipFraction, playerBlockChipFraction) : weapon.blockChipFraction;
                ApplyHealthDamage(attack.healthDamage * attacker.WeaponDamageMultiplier * Mathf.Max(0, attacker.outgoingDamageMultiplier) * Mathf.Clamp01(chip), attacker);
                bool heavyGuardImpact = player && attacker.sizedEnemy && attacker.sizedEnemy.freeflowPressure
                    && (attacker.IsHeavyAttack || attack == attacker.weapon.heavy);
                Posture.Add(attack.postureDamage * Mathf.Max(0, attacker.outgoingPostureMultiplier) * (heavyGuardImpact ? 2.25f : 1));
                if (heavyGuardImpact && !Health.IsDead && !Posture.IsBroken)
                { Animation.Reaction(true); reactionUntil = Time.time + .12f; }
                CombatFeedback.Emit(HitResult.Blocked, point);
                return HitResult.Blocked;
            }
            bool critical = Posture.IsBroken && brokenDamageMultiplier > 1;
            bool wasBroken = Posture.IsBroken;
            bool heavy = attacker.IsHeavyAttack || attack == attacker.weapon.heavy;
            bool finisher = attacker.IsAttacking && !attacker.IsAirAttack && !attacker.IsHeavyAttack
                && !attacker.sizedEnemy
                && attacker.weapon.LightAttackCount > 1 && attacker.ComboIndex == attacker.weapon.LightAttackCount - 1;
            bool powerful = heavy || finisher || critical;
            bool pressured = sizedEnemy && sizedEnemy.freeflowPressure
                && !OutmatchedBy(attacker, attack);
            bool firstLight = Time.time - lastOrdinaryHitAt > 1.05f;
            bool committed = IsOrdinaryHitCommitted;
            if (!powerful) lastOrdinaryHitAt = Time.time;
            LastHitWasPowerful = powerful;
            LastHitDisplacementScale = !pressured || powerful ? 1 : committed ? 0 : firstLight ? .5f : .08f;
            LastHitStopsMovement = !pressured || powerful || firstLight && !committed;
            float healthBefore = Health.Current;
            LastResult = critical ? "CRITICAL" : "Hit";
            ApplyHealthDamage(attack.healthDamage * attacker.WeaponDamageMultiplier * Mathf.Max(0, attacker.outgoingDamageMultiplier)
                * (Posture.IsBroken ? Mathf.Max(1, brokenDamageMultiplier) : 1), attacker);
            Posture.Add(attack.postureDamage * Mathf.Max(0, attacker.outgoingPostureMultiplier) * .7f);
            if (!wasBroken && Posture.IsBroken)
            { LastHitWasPowerful = true; LastHitDisplacementScale = 1; LastHitStopsMovement = true; }
            if (!Health.IsDead && !Posture.IsBroken)
            {
                if (pressured)
                {
                    if (powerful) Interrupt(Mathf.Max(.22f, normalHitStaggerDuration), false);
                    else if (firstLight && !committed) Interrupt(.14f, false);
                }
                else if (normalHitStaggerDuration > 0 || sizedEnemy && sizedEnemy.freeflowPressure)
                    Interrupt(Mathf.Max(normalHitStaggerDuration, .14f), false);
            }
            float damage = healthBefore - Health.Current;
            if (damage > 0) Feel?.Hit(attacker, point, heavy || finisher, critical);
            CombatFeedback.Damage(this, point, damage, critical, heavy, !wasBroken && Posture.IsBroken, attacker, attack.areaRadius > 0);
            return HitResult.Hit;
        }
        void ApplyHealthDamage(float amount, CharacterCombat source)
        {
            if (amount > 0) dodgeAttackPending = false;
            // Died is synchronous. Keep attribution only for this damage call, including deathblows.
            damageSource = source;
            try { Health.Damage(amount); }
            finally { damageSource = null; }
        }
        bool OutmatchedBy(CharacterCombat attacker, AttackDefinition attack)
        {
            if (!sizedEnemy || !attacker) return false;
            int playerLevel = attacker.Progression ? attacker.Progression.Level : 1;
            return playerLevel >= sizedEnemy.level + 10 && playerLevel >= sizedEnemy.level * 1.75f
                || attack.healthDamage * attacker.WeaponDamageMultiplier * Mathf.Max(0, attacker.outgoingDamageMultiplier)
                    >= Health.maximum * .4f;
        }
        public void Interrupt(float duration, bool guardReaction)
        {
            if (Health.IsDead || Posture.IsBroken || HasAttackArmor) return;
            CancelAttack(); IsDodging = false; bufferPending = false; staggerUntil = Time.time + duration;
            ClearPlayerFlow();
            reactionUntil = Mathf.Max(staggerUntil, Time.time + .22f);
            Animation.Reaction(guardReaction);
        }
        void EndAttack()
        {
            bool broken = Posture.IsBroken;
            LastCompletedAttackSequence = AttackSequence;
            CancelAttack();
            if (broken) ShowPostureBreak(); else Animation.Resume();
        }
        void CancelAttack() { CurrentAttack = null; ComboIndex = -1; IsAirAttack = false; IsHeavyAttack = false; IsParryFollowup = false; Phase = AttackPhase.None; deathblowTarget = null; assistTarget = assistLock = null; assistTravel = 0; hitDetection.EndSwing(); }
        void OnBroken()
        {
            if (Health.IsDead || HasAttackArmor) return;
            ShowPostureBreak();
        }
        void ShowPostureBreak()
        {
            CancelAttack(); IsDodging = false; bufferPending = false; guardHeld = false; deflectUntil = -100;
            ClearPlayerFlow();
            Animation.Broken(); LastResult = "POSTURE BREAK"; CombatFeedback.PostureBreak(AimPoint);
            Feel?.Broken(AimPoint);
        }
        void OnRecovered() { staggerUntil = 0; reactionUntil = 0; if (!HasAttackArmor) Animation.Resume(); }
        void OnDeath()
        {
            if (damageSource && damageSource.player && damageSource.team != team)
                damageSource.killContinuationUntil = Time.time + damageSource.killContinuationWindow;
            CancelAttack(); IsDodging = false; bufferPending = false; guardHeld = false; deflectUntil = -100;
            ClearPlayerFlow();
            respawnAt = Time.time + respawnDelay; Animation.Die();
            Feel?.Defeated(AimPoint, damageSource); CombatFeedback.Defeated(AimPoint, damageSource);
            if (damageSource && damageSource.team != team && experienceReward > 0)
                damageSource.Progression?.AddExperience(experienceReward);
        }
        public void Respawn()
        {
            lastOrdinaryHitAt = -100;
            Feel?.ResetFeedbacks();
            GetComponent<BrainrotKnockback>()?.ResetRecoil();
            CancelAttack(); IsDodging = false; airAttackSpent = false; nextDodge = 0; bufferPending = false; guardHeld = false; deflectUntil = -100;
            ClearPlayerFlow();
            var controller = GetComponent<CharacterController>();
            controller.enabled = false; transform.SetPositionAndRotation(spawnPosition, spawnRotation); controller.enabled = true;
            Health.Restore(); Posture.ResetPosture(); staggerUntil = 0; reactionUntil = 0; nextDeflect = -100; guardReleased = -100;
            Animation.ResetPose(); LastResult = "Ready";
            GetComponent<PlayerController>()?.ResetMotion();
        }
        public void Face(Vector3 point, float degreesPerSecond)
        {
            Vector3 direction = point - transform.position; direction.y = 0;
            if (direction.sqrMagnitude > .001f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), degreesPerSecond * Time.deltaTime);
        }
        void PrepareAttackAssist()
        {
            assistTarget = assistLock = null; assistTravel = assistProgress = 0; AssistTravelled = 0;
            if (!attackAssist || !player || !player.isActiveAndEnabled || player.UIInputBlocked
                || !controller || !controller.isGrounded || IsAirAttack || CurrentAttack.areaRadius > 0 || deathblowTarget) return;
            assistLock = player.LockTarget;
            assistTarget = player.SelectAttackTarget(assistRange, IsParryFollowup ? parryTarget : null);
            if (!assistTarget) return;
            Vector3 direction = assistTarget.transform.position - transform.position; direction.y = 0;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), assistMaxTurn);
            assistDirection = direction.normalized;
            float required = direction.magnitude - assistStopDistance - Mathf.Max(0, CurrentAttack.forwardTravel);
            float distanceToMove = Mathf.Clamp(required, 0, assistMaxTravel);
            if (distanceToMove > .001f && SafeAssistTravel(assistDirection, distanceToMove)) assistTravel = distanceToMove;
        }
        void MoveAttackAssist(float normalized)
        {
            if (assistTravel <= 0) return;
            // Select once per swing, then a bounded windup approach. Active frames
            // keep their direction; deliberate movement away cancels the approach.
            if (!assistTarget || assistTarget.Health.IsDead || !player || !player.isActiveAndEnabled || player.UIInputBlocked
                || player.LockTarget != assistLock || !controller.isGrounded || (recoil && recoil.IsActive)
                || (player.AttackMovementIntent.sqrMagnitude > .01f
                    && Vector3.Dot(player.AttackMovementIntent.normalized, assistDirection) < -.25f))
            { assistTravel = 0; return; }
            float progress = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.25f, 1,
                normalized / Mathf.Max(.01f, CurrentAttack.activeStart)));
            float step = (progress - assistProgress) * assistTravel;
            assistProgress = progress;
            if (step <= .0001f) return;
            if (!SafeAssistTravel(assistDirection, step)) { assistTravel = 0; return; }
            Vector3 before = transform.position;
            controller.Move(assistDirection * step);
            float actual = Vector3.Distance(before, transform.position);
            AssistTravelled += actual;
            if (actual + .005f < step) assistTravel = 0;
        }
        bool SafeAssistTravel(Vector3 direction, float distance)
        {
            var bounds = controller.bounds;
            float radius = Mathf.Max(.1f, Mathf.Min(bounds.extents.x, bounds.extents.z) * .9f);
            Vector3 bottom = bounds.center - Vector3.up * Mathf.Max(0, bounds.extents.y - radius - .03f);
            Vector3 top = bounds.center + Vector3.up * Mathf.Max(0, bounds.extents.y - radius);
            if (Physics.CapsuleCast(bottom, top, radius, direction, distance,
                hitDetection.environmentMask, QueryTriggerInteraction.Ignore)) return false;
            float slope = Mathf.Cos(Mathf.Clamp(controller.slopeLimit, 0, 70) * Mathf.Deg2Rad);
            for (int i = 1; i <= 3; i++)
            {
                Vector3 point = transform.position + direction * (distance * i / 3);
                if (!Physics.Raycast(point + Vector3.up, Vector3.down, out var ground, 1.5f,
                    hitDetection.environmentMask, QueryTriggerInteraction.Ignore) || ground.normal.y < slope
                    || ground.point.y > transform.position.y + controller.stepOffset + .1f) return false;
            }
            return true;
        }
        void ClearPlayerFlow()
        {
            dodgeAttackPending = false;
            assistTarget = assistLock = parryTarget = null; assistTravel = 0;
            parryFollowupUntil = killContinuationUntil = -100; IsParryFollowup = false;
        }
        void OnValidate() { deflectCooldown = Mathf.Max(deflectCooldown, deflectWindow + .1f); }
    }
}
