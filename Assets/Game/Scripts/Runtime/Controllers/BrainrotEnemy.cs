using System.Collections.Generic;
using UnityEngine;

namespace SoloLeveling.Combat
{
    public enum BrainrotState { Idle, Wander, Chase, Attack, Recovery, Stagger, PostureBroken, Returning, Dead, Evade, Reposition }
    public enum BrainrotCombatStyle { Bold, Agile, Heavy, Aerial }

    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController), typeof(CharacterCombat))]
    public sealed class BrainrotEnemy : MonoBehaviour
    {
        public string displayName = "Brainrot";
        [Min(1)] public int level = 1;
        public BrainrotBalanceData balance;
        [SerializeField, HideInInspector] bool spawnInitialized, isEmpowered;
        [SerializeField, HideInInspector] int spawnLevel;
        [SerializeField, HideInInspector] float spawnRewardScale = 1;
        public GameObject empoweredMarker;
        public bool IsEmpowered => isEmpowered;
        public bool SpawnInitialized => spawnInitialized;
        public int SpawnLevel => spawnInitialized ? spawnLevel : level;
        [Header("Level size (model only; combat proxy remains at ground height)")]
        public bool levelSizing = true;
        [SerializeField, HideInInspector] Transform sizeModel;
        [SerializeField, HideInInspector] Vector3 authoredModelScale, authoredModelPosition, authoredFootAnchor, authoredCapsuleCenter;
        [SerializeField, HideInInspector] float authoredCapsuleHeight, authoredCapsuleRadius;
        [SerializeField, HideInInspector] bool sizeBaselineCaptured;
        [SerializeField, HideInInspector] Transform sizeBladeBase, sizeBladeTip;
        [SerializeField, HideInInspector] Vector3 authoredBladeBasePosition, authoredBladeTipPosition;
        [SerializeField, HideInInspector] bool strikeSizeBaselineCaptured;
        public float VisualSizeMultiplier { get; private set; } = 1;
        public float MeleeDistance => controller ? Mathf.Max(attackDistance,
            Mathf.Max(controller.bounds.extents.x, controller.bounds.extents.z) + .85f) : attackDistance;
        [Header("Wander and chase")]
        [Min(0)] public float wanderRadius = 5;
        [Min(0)] public float walkSpeed = 1.1f;
        [Min(0)] public float runSpeed = 3.2f;
        [Min(1)] public float detectionRadius = 10;
        [Min(1)] public float loseTargetRadius = 15;
        [Min(1)] public float leashRadius = 20;
        [Min(.2f)] public float attackDistance = 2.15f;
        [Min(0)] public float turnSpeed = 300;
        public Vector2 idleDuration = new Vector2(.8f, 2.2f);
        [Header("Attacks")]
        public Vector2 attackInterval = new Vector2(.35f, .75f);
        public Vector2 initialAttackDelay = new Vector2(.12f, .35f);
        [Range(0, 1)] public float slamChance = .23f;
        [Min(0)] public float slamCooldown = 5.5f;
        [Range(0, 1)] public float aerialChance = .18f;
        [Header("Combat rhythm")]
        public BrainrotCombatStyle combatStyle;
        [Header("Freeflow pressure (staged rollout)")]
        public bool freeflowPressure;
        [Range(.4f, .85f)] public float AttackCommitFraction = .65f;
        [Tooltip("Maximum total approach during one windup. Early tracking may use the remaining budget; commitment locks direction.")]
        [Min(0)] public float maximumWindupAdvance = 4.5f;
        [Min(.2f)] public float minimumContactSpacing = .55f;
        public bool PressureEnabled => freeflowPressure;
        public bool AttackHeadingLocked { get; private set; }
        public bool IsAdvancing { get; private set; }
        public float AdvanceTravelled { get; private set; }
        public float LastPressureContactAt => lastPressureContactAt;
        [Range(0, 1)] public float seriesChance = .65f;
        public Vector2 seriesGap = new Vector2(.1f, .18f);
        public Vector2 seriesRecovery = new Vector2(.55f, .85f);
        [Header("Group pressure")]
        public bool coordinateGroup = true;
        [Range(1, 2)] public int maxConcurrentAttackers = 2;
        [Min(.2f)] public float supportSpacing = .8f;
        [Min(0)] public float repositionSpeed = 1.35f;
        [Header("Occasional reactive evasion")]
        [Range(0, 1)] public float reactiveDodgeChance = .18f;
        [Min(0)] public float reactiveDodgeCooldown = 3.5f;
        public Vector2 dodgeReactionDelay = new Vector2(.08f, .16f);
        [Min(.2f)] public float dodgeThreatRadius = 3;
        public LayerMask dodgeEnvironmentMask = 1 << 10;
        [Min(0)] public float maxDodgeGroundDrop = .5f;
        [Min(0)] public float corpseLifetime = 3;

        public CharacterCombat Combat => combat ? combat : combat = GetComponent<CharacterCombat>();
        public BrainrotState State { get; private set; }
        public Vector3 HomePosition { get; private set; }
        public CharacterCombat Target => target;
        public bool SimulationSuspended { get; private set; }
        // Returning actors finish their trip before sleeping. Combat, stagger,
        // dodge and recoil must also resolve before the whole object is paused.
        public bool CanSuspendSimulation => isActiveAndEnabled && health && !health.IsDead && !target && !returning
            && combat && combat.CanAct && !combat.IsAttacking && !combat.IsDodging && (!knockback || !knockback.IsActive);
        // 0=current, 1=right, 2=left, 3=aerial, -2=slam, -1=no attack yet.
        public int LastAttackVariant => lastAttackVariant;
        public bool SeriesPending => queuedSeries >= 0;
        public int SeriesStep { get; private set; }
        public bool WaitingForPressureSlot { get; private set; }
        public float SeriesRecoveryUntil { get; private set; }
        public float EffectiveSeriesChance => Mathf.Clamp01(seriesChance * (combatStyle == BrainrotCombatStyle.Bold ? 1.15f
            : combatStyle == BrainrotCombatStyle.Heavy ? .8f : combatStyle == BrainrotCombatStyle.Aerial ? .95f : 1));
        public float EffectiveSlamChance => Mathf.Clamp01(slamChance * (combatStyle == BrainrotCombatStyle.Heavy ? 1.4f : combatStyle == BrainrotCombatStyle.Aerial ? .55f : 1));
        public float EffectiveAerialChance => Mathf.Clamp01(aerialChance * (combatStyle == BrainrotCombatStyle.Aerial ? 1.8f : combatStyle == BrainrotCombatStyle.Heavy ? .4f : 1));
        public float EffectiveReactiveDodgeChance => Mathf.Clamp01(reactiveDodgeChance * (combatStyle == BrainrotCombatStyle.Agile ? 1.4f : combatStyle == BrainrotCombatStyle.Heavy ? .6f : 1));
        public bool OccupiesPressureSlot => isActiveAndEnabled && health && !health.IsDead && target
            && (combat.IsAttacking || queuedAerial >= 0 || queuedSeries >= 0);

        static readonly List<BrainrotEnemy> enabledEnemies = new List<BrainrotEnemy>();
        CharacterCombat combat, target;
        CharacterController controller;
        BrainrotKnockback knockback;
        Health health;
        Posture posture;
        Vector3 wanderDestination, lastWanderPosition;
        float nextDecision, nextAttack, nextSlam, idleUntil, nextWanderCheck, verticalVelocity;
        bool wasAttacking, homeAssigned, returning, wandering, levelApplied;
        CharacterCombat observedThreat, aerialTarget;
        uint observedAttackSequence;
        float dodgeReactionAt, nextReactiveDodge;
        bool dodgeReactionPending;
        int queuedAerial = -1, lastAttackVariant = -1;
        int queuedSeries = -1, orbitSign;
        uint startedSequence;
        float seriesReadyAt, seriesExpiresAt, nextSupportCheck;
        float separationUntil, separationRemaining;
        Vector3 supportMotion;
        uint advanceSequence;
        Vector3 advanceHeading;
        float advanceDistance, advanceProgress;
        bool advanceBlocked;
        float lastPressureContactAt = -100;
        uint pressureContactSequence;

        void Awake()
        {
            CacheComponents();
            health.Died += OnDeath;
            RefreshEmpoweredMarker();
            if (!homeAssigned) HomePosition = transform.position;
        }

        void Start()
        {
            if (!levelApplied) ApplyLevel(level);
            ScheduleAttack();
            nextSlam = Time.time + slamCooldown;
            BeginIdle();
        }

        void OnEnable()
        {
            if (!enabledEnemies.Contains(this)) enabledEnemies.Add(this);
            orbitSign = (GetInstanceID() & 1) == 0 ? 1 : -1;
        }

        void OnDisable()
        {
            enabledEnemies.Remove(this);
            ClearPendingActions();
            wasAttacking = false;
        }

        void CacheComponents()
        {
            if (!combat) combat = GetComponent<CharacterCombat>();
            if (!controller) controller = GetComponent<CharacterController>();
            if (!knockback) knockback = GetComponent<BrainrotKnockback>();
            if (!health) health = GetComponent<Health>();
            if (!posture) posture = GetComponent<Posture>();
        }

        // Serialized originals make repeated initialization and Editor reloads idempotent.
        // Never scale Visual/Motion: its animation and blade proxy must stay grounded.
        public void CaptureSizeBaseline()
        {
            CacheComponents();
            if (!strikeSizeBaselineCaptured && combat.hitDetection && combat.hitDetection.bladeBase && combat.hitDetection.bladeTip)
            {
                sizeBladeBase = combat.hitDetection.bladeBase; sizeBladeTip = combat.hitDetection.bladeTip;
                authoredBladeBasePosition = sizeBladeBase.localPosition; authoredBladeTipPosition = sizeBladeTip.localPosition;
                strikeSizeBaselineCaptured = true;
            }
            if (sizeBaselineCaptured && sizeModel) return;
            sizeModel = transform.Find("Visual/Motion/Impact/Model");
            if (!sizeModel) sizeModel = transform.Find("Visual/Motion/Model");
            if (!sizeModel || !controller) return;
            authoredModelScale = sizeModel.localScale; authoredModelPosition = sizeModel.localPosition;
            authoredFootAnchor = authoredModelPosition;
            var renderers = sizeModel.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length > 0)
            {
                Bounds bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
                authoredFootAnchor = sizeModel.parent.InverseTransformPoint(new Vector3(bounds.center.x, bounds.min.y, bounds.center.z));
            }
            authoredCapsuleHeight = controller.height; authoredCapsuleRadius = controller.radius;
            authoredCapsuleCenter = controller.center; sizeBaselineCaptured = true;
        }

        public void ApplySize()
        {
            CaptureSizeBaseline();
            if (!sizeBaselineCaptured || !sizeModel) return;
            VisualSizeMultiplier = SizeMultiplierAt(level);
            sizeModel.localScale = authoredModelScale * VisualSizeMultiplier;
            sizeModel.localPosition = authoredFootAnchor + (authoredModelPosition - authoredFootAnchor) * VisualSizeMultiplier;
            // Body clearance grows with the actual model. Keep the strike at player
            // height while its horizontal reach follows the enlarged enemy footprint.
            float width = VisualSizeMultiplier;
            controller.radius = authoredCapsuleRadius * width;
            controller.height = authoredCapsuleHeight * VisualSizeMultiplier;
            controller.center = Vector3.Scale(authoredCapsuleCenter, new Vector3(width, VisualSizeMultiplier, width));
            if (strikeSizeBaselineCaptured)
            {
                // Sample the larger footprint after the motion parent's rotation;
                // scaling these local Z values would drive the tilted tip underground.
                sizeBladeBase.localPosition = authoredBladeBasePosition;
                sizeBladeTip.localPosition = authoredBladeTipPosition;
            }
        }

        float SizeMultiplierAt(int value)
        {
            float multiplier = !levelSizing ? 1 : balance ? balance.SizeAt(value)
                : Mathf.Lerp(1.25f, BrainrotBalanceData.MaximumVisualSize, Mathf.InverseLerp(1, 100, Mathf.Max(1, value)));
            return Mathf.Clamp(multiplier, 1, BrainrotBalanceData.MaximumVisualSize);
        }

        // Read-only prediction for the spawner, including saved originals on already
        // enlarged prefabs. It must not capture/mutate a prefab asset during a spawn.
        public void GetSpawnClearance(int value, out Vector3 center, out float radius, out float height)
        {
            var capsule = controller ? controller : GetComponent<CharacterController>();
            bool captured = sizeBaselineCaptured && authoredCapsuleHeight > 0 && authoredCapsuleRadius > 0;
            Vector3 originalCenter = captured ? authoredCapsuleCenter : capsule ? capsule.center : Vector3.up;
            float originalRadius = captured ? authoredCapsuleRadius : capsule ? capsule.radius : .5f;
            float originalHeight = captured ? authoredCapsuleHeight : capsule ? capsule.height : 2;
            bool hasModel = sizeModel || transform.Find("Visual/Motion/Impact/Model") || transform.Find("Visual/Motion/Model");
            float multiplier = hasModel ? SizeMultiplierAt(value) : 1;
            Vector3 scale = transform.lossyScale;
            scale = new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
            center = Vector3.Scale(originalCenter * multiplier, scale);
            radius = originalRadius * multiplier * Mathf.Max(scale.x, scale.z);
            height = Mathf.Max(radius * 2, originalHeight * multiplier * scale.y);
        }

        // Spawn context is assigned once. Level-ups only influence future spawns;
        // neither repeat initialization nor ApplyLevel can refill a living resident.
        public void InitializeSpawn(int value, bool empowered, float rewardScale)
        {
            if (spawnInitialized) return;
            CacheComponents();
            if (health.IsDead) return;
            spawnLevel = Mathf.Max(1, value);
            isEmpowered = empowered;
            spawnRewardScale = float.IsNaN(rewardScale) || float.IsInfinity(rewardScale) ? 1 : Mathf.Max(0, rewardScale);
            spawnInitialized = true;
            ApplyLevelInternal(spawnLevel);
            RefreshEmpoweredMarker();
        }

        void RefreshEmpoweredMarker()
        {
            if (!empoweredMarker) return;
            if (controller)
            {
                Vector3 position = empoweredMarker.transform.localPosition;
                position.y = controller.center.y + controller.height * .5f + .25f;
                empoweredMarker.transform.localPosition = position;
            }
            empoweredMarker.SetActive(isEmpowered && !health.IsDead);
        }

        // Initialization used by the zone after Instantiate. Shared weapon assets stay untouched.
        public void ApplyLevel(int value)
        {
            if (spawnInitialized) return;
            ApplyLevelInternal(value);
        }

        void ApplyLevelInternal(int value)
        {
            CacheComponents();
            level = Mathf.Max(1, value);
            ApplySize();
            float extra = level - 1f;
            bool fillHealth = !health.IsDead;
            float healthBonus = isEmpowered ? balance ? Mathf.Max(1, balance.empoweredHealthMultiplier) : 2.1f : 1;
            float damageBonus = isEmpowered ? balance ? Mathf.Max(1, balance.empoweredDamageMultiplier) : 1.15f : 1;
            float postureBonus = isEmpowered ? balance ? Mathf.Max(1, balance.empoweredPostureMultiplier) : 1.1f : 1;
            health.SetMaximum((balance ? balance.HealthAt(level)
                : BrainrotBalanceData.DefaultBaseHealth + extra * BrainrotBalanceData.DefaultHealthPerLevel) * healthBonus);
            posture.SetMaximum((balance ? balance.PostureAt(level) : 70 + extra * 1.5f) * postureBonus);
            posture.brokenDuration = balance ? Mathf.Clamp(balance.brokenDuration, 1, 3) : 2;
            combat.outgoingDamageMultiplier = (balance ? balance.DamageAt(level) : 1 + extra * .012f) * damageBonus;
            combat.outgoingPostureMultiplier = (balance ? balance.PostureDamageAt(level) : 1 + extra * .025f) * postureBonus;
            int baseExperience = balance ? balance.ExperienceAt(level)
                : (int)System.Math.Min(int.MaxValue, 12L + (long)(level - 1) * 4);
            double experience = baseExperience * (double)spawnRewardScale
                * (isEmpowered ? balance ? Mathf.Max(1, balance.empoweredExperienceMultiplier) : 2.5f : 1);
            combat.experienceReward = experience <= 0 ? 0
                : (int)System.Math.Min(int.MaxValue, System.Math.Max(1, System.Math.Ceiling(experience)));
            combat.brokenDamageMultiplier = balance ? Mathf.Max(1, balance.brokenDamageMultiplier) : 2;
            int resistanceLevel = balance ? Mathf.Max(1, balance.staggerResistanceLevel) : 10;
            combat.normalHitStaggerDuration = level >= resistanceLevel ? 0 : balance ? Mathf.Max(0, balance.ordinaryHitStagger) : .26f;
            combat.allowDeathblow = false;
            combat.autoRespawn = false;
            // Explicit initialization fills a living actor but cannot revive a defeated enemy.
            if (Application.isPlaying && fillHealth) { health.Restore(); posture.ResetPosture(); }
            levelApplied = true;
        }

        public void SetHome(Vector3 position)
        {
            HomePosition = position;
            homeAssigned = true;
            wandering = false;
        }

        // The zone retains this instance and its spawn snapshot while inactive.
        // Reactivation does not run Awake/Start or refill health and posture.
        public void SetSimulationSuspended(bool suspended)
        {
            if (SimulationSuspended == suspended || suspended && !CanSuspendSimulation) return;
            SimulationSuspended = suspended;
            gameObject.SetActive(!suspended);
        }

        void Update()
        {
            if (health.IsDead) { State = BrainrotState.Dead; return; }
            if (!controller.enabled) return;
            ValidateTarget();
            ObservePressureContact();
            ObserveAttackThreat();
            if (wasAttacking && !combat.IsAttacking) AttackFinished();
            wasAttacking = combat.IsAttacking;

            Vector3 motion = Vector3.zero;
            if (combat.IsDodging) State = BrainrotState.Evade;
            else if (combat.IsAttacking && combat.HasAttackArmor)
                State = combat.Phase == AttackPhase.Recovery ? BrainrotState.Recovery : BrainrotState.Attack;
            else if (posture.IsBroken) { State = BrainrotState.PostureBroken; ClearPendingActions(); }
            else if (combat.IsStaggered)
            {
                State = BrainrotState.Stagger;
                nextAttack = Mathf.Max(nextAttack, Time.time + (freeflowPressure ? .1f : .18f));
                ClearPendingActions();
            }
            else if (combat.IsAttacking)
                State = combat.Phase == AttackPhase.Recovery ? BrainrotState.Recovery : BrainrotState.Attack;
            else if (knockback && knockback.BlocksActions) State = BrainrotState.Recovery;
            else
            {
                DecideTarget();
                if (returning) motion = TickReturn();
                else if (target) motion = TickChase();
                else motion = TickWander();
            }

            if (freeflowPressure && combat.IsAttacking && !combat.HasAttackArmor && combat.CanAct)
                motion = WindupAdvance();
            else if (!combat.IsAttacking) { AttackHeadingLocked = IsAdvancing = false; advanceDistance = 0; }
            if (knockback && knockback.BlocksActions) { motion = Vector3.zero; IsAdvancing = false; }
            if (controller.isGrounded && verticalVelocity < 0) verticalVelocity = -2;
            verticalVelocity = Mathf.Max(-35, verticalVelocity - 25 * Time.deltaTime);
            Vector3 before = transform.position;
            controller.Move((motion + Vector3.up * verticalVelocity) * Time.deltaTime);
            Vector3 actual = transform.position - before; actual.y = 0;
            if (IsAdvancing) AdvanceTravelled += Mathf.Max(0, Vector3.Dot(actual, advanceHeading));
            float actualSpeed = Time.deltaTime > 0 ? actual.magnitude / Time.deltaTime : 0;
            float animationSpeed = motion.sqrMagnitude < .001f || actualSpeed < .05f ? 0
                : State == BrainrotState.Chase ? 1 : .45f;
            combat.Animation.Locomotion(animationSpeed, controller.isGrounded, false);
        }

        void LateUpdate() => ObservePressureContact();

        internal void NotifyPressureContact()
        {
            if (!freeflowPressure || !combat || pressureContactSequence == combat.AttackSequence) return;
            pressureContactSequence = combat.AttackSequence;
            lastPressureContactAt = Time.time;
        }

        void ObservePressureContact()
        {
            if (!combat || !combat.IsAttacking || pressureContactSequence == combat.AttackSequence
                || combat.AttackNormalizedTime < combat.CurrentAttack.activeStart) return;
            // Reserve the defensive response interval even after this active window
            // has ended. Sampling is once per swing, including a skipped active frame.
            pressureContactSequence = combat.AttackSequence;
            lastPressureContactAt = Time.time;
        }

        void DecideTarget()
        {
            ValidateTarget();
            if (target || Time.time < nextDecision || (returning &&
                HorizontalDistanceSquared(transform.position, HomePosition) > leashRadius * leashRadius)) return;
            nextDecision = Time.time + .4f;
            float best = detectionRadius * detectionRadius;
            for (int i = 0; i < CharacterCombat.All.Count; i++)
            {
                var candidate = CharacterCombat.All[i];
                if (!candidate || candidate.team == combat.team || candidate.Health.IsDead
                    || !candidate.TryGetComponent<PlayerController>(out _)) continue;
                if (HorizontalDistanceSquared(candidate.transform.position, HomePosition) > leashRadius * leashRadius) continue;
                float distance = (candidate.transform.position - transform.position).sqrMagnitude;
                if (distance >= best || combat.hitDetection.Obstructed(combat, candidate)) continue;
                best = distance; target = candidate; returning = false;
            }
            if (target)
                nextAttack = Mathf.Min(nextAttack, Time.time + Random.Range(initialAttackDelay.x, initialAttackDelay.y));
        }

        void ValidateTarget()
        {
            if (HorizontalDistanceSquared(transform.position, HomePosition) > leashRadius * leashRadius
                || target && (!target.isActiveAndEnabled || target.Health.IsDead
                    || HorizontalDistanceSquared(transform.position, target.transform.position) > loseTargetRadius * loseTargetRadius
                    || HorizontalDistanceSquared(target.transform.position, HomePosition) > leashRadius * leashRadius))
            {
                target = null; returning = true; ClearPendingActions();
            }
            if (!target) ClearPendingActions();
        }

        Vector3 TickChase()
        {
            wandering = false;
            Vector3 delta = target.transform.position - transform.position; delta.y = 0;
            combat.Face(target.transform.position, turnSpeed);
            ObserveAttackThreat();
            if (queuedSeries >= 0)
            {
                bool valid = combat.CanAct && Time.time <= seriesExpiresAt
                    && delta.sqrMagnitude <= (MeleeDistance + .25f) * (MeleeDistance + .25f)
                    && !combat.hitDetection.Obstructed(combat, target);
                if (!valid)
                {
                    FinishSeries();
                }
                else
                {
                    if (Time.time < seriesReadyAt || !CanSpaceContact(combat.weapon.LightAttack(queuedSeries))) return Vector3.zero;
                    int followup = queuedSeries;
                    queuedSeries = -1;
                    if (combat.TryAttackVariant(followup)) StartedAttack(followup, true);
                    else FinishSeries();
                    return Vector3.zero;
                }
            }
            if (queuedAerial >= 0)
            {
                int variant = queuedAerial;
                bool valid = aerialTarget == target && combat.CanAct && delta.sqrMagnitude <= 4.8f * 4.8f
                    && !combat.hitDetection.Obstructed(combat, target)
                    && SafeTravel(transform.forward, combat.weapon.LightAttack(variant).forwardTravel);
                queuedAerial = -1; aerialTarget = null;
                if (valid && CanSpaceContact(combat.weapon.LightAttack(variant)) && combat.TryAttackVariant(variant))
                { StartedAttack(variant); return Vector3.zero; }
            }
            if (TryReactiveDodge()) return Vector3.zero;
            if (TryRecoverySeparation(delta, out Vector3 separation)) return separation;
            bool pressureAllowed = !coordinateGroup || CanTakePressureSlot();
            WaitingForPressureSlot = coordinateGroup && !pressureAllowed && Time.time >= nextAttack;
            // The final clamped approach may be below CharacterController.minMoveDistance.
            // A small arrival tolerance prevents waiting forever just outside the boundary.
            float engagementDistance = MeleeDistance + .02f;
            bool withinMelee = delta.sqrMagnitude <= engagementDistance * engagementDistance;
            float advanceReach = MeleeDistance + EffectiveWindupAdvance;
            bool advanceAttack = freeflowPressure && pressureAllowed && Time.time >= nextAttack
                && delta.sqrMagnitude <= advanceReach * advanceReach && ApproachVisible(delta.magnitude)
                && SafeTravel(delta, Mathf.Max(.05f, delta.magnitude - MeleeDistance));
            if (!withinMelee && !advanceAttack)
            {
                float supportRange = MeleeDistance + supportSpacing + .4f;
                if (!pressureAllowed && delta.sqrMagnitude <= supportRange * supportRange)
                    return Reposition(delta);
                State = BrainrotState.Chase;
                // Stop at the chosen engagement distance even on a long frame.
                float remaining = delta.magnitude - MeleeDistance;
                return delta.normalized * Mathf.Min(runSpeed, remaining / Mathf.Max(.0001f, Time.deltaTime));
            }
            State = BrainrotState.Recovery;
            if (Time.time >= nextAttack && pressureAllowed && !combat.hitDetection.Obstructed(combat, target))
            {
                bool slam = withinMelee && lastAttackVariant != -2 && Time.time >= nextSlam
                    && !OtherSlamActive() && Random.value < EffectiveSlamChance;
                if (slam && CanSpaceContact(combat.weapon.heavy) && combat.TryAttack(true))
                {
                    StartedAttack(-2);
                    nextSlam = Time.time + slamCooldown;
                }
                else if (withinMelee && combat.weapon.LightAttackCount > 3 && lastAttackVariant != 3 && Random.value < EffectiveAerialChance
                    && Time.time >= nextReactiveDodge && TrySafeDodge(-transform.forward))
                {
                    queuedAerial = 3; aerialTarget = target;
                }
                else
                {
                    int normalCount = Mathf.Min(3, combat.weapon.LightAttackCount);
                    bool excludeLast = normalCount > 1 && lastAttackVariant >= 0 && lastAttackVariant < normalCount;
                    int variant = Random.Range(0, normalCount - (excludeLast ? 1 : 0));
                    if (excludeLast && variant >= lastAttackVariant) variant++;
                    if (CanSpaceContact(combat.weapon.LightAttack(variant)) && combat.TryAttackVariant(variant))
                    {
                        StartedAttack(variant);
                        if (normalCount > 1 && Random.value < EffectiveSeriesChance)
                        {
                            queuedSeries = variant == 1 && normalCount > 2 ? 2 : variant == 2 ? 1 : (lastAttackVariant + 1) % normalCount;
                            SeriesStep = 1;
                        }
                    }
                    else nextAttack = Time.time + .15f;
                }
                return Vector3.zero;
            }
            return coordinateGroup ? Reposition(delta) : Vector3.zero;
        }

        void StartedAttack(int variant, bool seriesFollowup = false)
        {
            separationUntil = separationRemaining = 0;
            AttackHeadingLocked = IsAdvancing = false;
            AdvanceTravelled = 0;
            lastAttackVariant = variant; wasAttacking = true;
            startedSequence = combat.AttackSequence;
            SeriesStep = seriesFollowup ? 2 : 0;
            WaitingForPressureSlot = false;
            dodgeReactionPending = false; State = BrainrotState.Attack;
        }

        float EffectiveWindupAdvance => Mathf.Max(0, maximumWindupAdvance)
            * (combatStyle == BrainrotCombatStyle.Bold ? 1 : combatStyle == BrainrotCombatStyle.Heavy ? .7f : .85f);

        bool ApproachVisible(float distance)
        {
            if (distance <= MeleeDistance + .35f) return true;
            var input = target ? target.GetComponent<PlayerController>() : null;
            var lens = input && input.cameraRig ? input.cameraRig.GetComponent<Camera>() : null;
            if (!lens || !lens.isActiveAndEnabled) return false;
            Vector3 viewport = lens.WorldToViewportPoint(combat.AimPoint);
            return viewport.z > 0 && viewport.x >= .02f && viewport.x <= .98f && viewport.y >= .02f && viewport.y <= .98f;
        }

        Vector3 WindupAdvance()
        {
            IsAdvancing = false;
            if (!target || combat.CurrentAttack.areaRadius > 0 || Time.deltaTime <= 0) return Vector3.zero;
            var attack = combat.CurrentAttack;
            float windup = combat.AttackNormalizedTime / Mathf.Max(.01f, attack.activeStart);
            if (advanceSequence != combat.AttackSequence)
            {
                advanceSequence = combat.AttackSequence; advanceProgress = AdvanceTravelled = 0;
                advanceBlocked = false;
                AttackHeadingLocked = false;
                Vector3 initial = target.transform.position - transform.position; initial.y = 0;
                advanceHeading = initial.sqrMagnitude > .001f ? initial.normalized : transform.forward;
                advanceDistance = Mathf.Min(EffectiveWindupAdvance, Mathf.Max(0, initial.magnitude - MeleeDistance));
                if (advanceDistance > 0 && !SafeTravel(advanceHeading, advanceDistance)) advanceBlocked = true;
            }
            if (windup < Mathf.Clamp(AttackCommitFraction, .4f, .85f))
            {
                combat.Face(target.transform.position, turnSpeed);
                advanceHeading = transform.forward;
                // Follow early changes in distance instead of arriving at the
                // player's old position. This never renews the per-swing budget.
                Vector3 currentGap = target.transform.position - transform.position; currentGap.y = 0;
                float required = Mathf.Max(0, currentGap.magnitude - MeleeDistance);
                advanceDistance = Mathf.Min(EffectiveWindupAdvance, Mathf.Max(advanceDistance, AdvanceTravelled + required));
            }
            else if (!AttackHeadingLocked)
            {
                advanceHeading = transform.forward; AttackHeadingLocked = true;
            }
            if (windup >= 1 || advanceBlocked || advanceDistance <= 0 || (knockback && knockback.BlocksActions)) return Vector3.zero;
            float progress = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.1f, 1, windup));
            float remainingFraction = Mathf.Clamp01((progress - advanceProgress) / Mathf.Max(.0001f, 1 - advanceProgress));
            float step = remainingFraction * Mathf.Max(0, advanceDistance - AdvanceTravelled);
            advanceProgress = progress;
            // Close space along the locked attack line; the last portion never homes
            // sideways after a dodge. Keep the body's original engagement clearance.
            Vector3 toTarget = target.transform.position - transform.position; toTarget.y = 0;
            step = Mathf.Min(step, Mathf.Max(0, Vector3.Dot(toTarget, advanceHeading) - MeleeDistance));
            if (step <= .0001f) return Vector3.zero;
            if (!SafeTravel(advanceHeading, step)) { advanceBlocked = true; return Vector3.zero; }
            IsAdvancing = true;
            return advanceHeading * (step / Time.deltaTime);
        }

        bool CanSpaceContact(AttackDefinition candidate)
        {
            if (!freeflowPressure || !coordinateGroup || candidate == null) return true;
            float predicted = candidate.activeStart * candidate.Duration(combat.EffectiveAttackSpeed);
            for (int i = 0; i < enabledEnemies.Count; i++)
            {
                var other = enabledEnemies[i];
                if (!other || other == this || other.target != target || other.health.IsDead) continue;
                if (Time.time + predicted - other.lastPressureContactAt < Mathf.Max(.2f, minimumContactSpacing)) return false;
                if (!other.combat.IsAttacking) continue;
                var attack = other.combat.CurrentAttack;
                if (other.combat.AttackNormalizedTime > attack.activeEnd) continue;
                float otherPredicted = Mathf.Max(0, attack.activeStart - other.combat.AttackNormalizedTime)
                    * attack.Duration(other.combat.EffectiveAttackSpeed);
                if (Mathf.Abs(predicted - otherPredicted) < Mathf.Max(.2f, minimumContactSpacing)) return false;
            }
            return true;
        }

        void AttackFinished()
        {
            bool completed = combat.LastCompletedAttackSequence == startedSequence;
            if (freeflowPressure && !completed)
            {
                queuedSeries = -1; queuedAerial = -1; SeriesStep = 0;
                SeriesRecoveryUntil = 0; nextAttack = Time.time + .12f;
                return;
            }
            if (queuedSeries >= 0 && completed && combat.CanAct && target)
            {
                seriesReadyAt = Time.time + Random.Range(seriesGap.x, seriesGap.y);
                seriesExpiresAt = seriesReadyAt + .45f;
                return;
            }
            if (queuedSeries >= 0 || SeriesStep > 0) FinishSeries();
            else ScheduleAttack();
            if (completed && target)
            {
                // Recover the space spent on a lunge inside the existing attack
                // cooldown. Never postpone the next attack or retreat mid-series.
                separationUntil = Time.time + .27f;
                separationRemaining = .65f;
            }
        }

        bool TryRecoverySeparation(Vector3 toTarget, out Vector3 motion)
        {
            motion = Vector3.zero;
            if (Time.time >= separationUntil || Time.time >= nextAttack || separationRemaining <= .001f
                || Time.deltaTime <= 0) return false;
            float distance = toTarget.magnitude;
            float missingGap = MeleeDistance - .1f - distance;
            if (distance < .01f || missingGap <= .01f) return false;
            Vector3 direction = -toTarget / distance;
            float step = Mathf.Min(separationRemaining, Mathf.Min(missingGap, 2.6f * Time.deltaTime));
            if (!SafeTravel(direction, Mathf.Max(.15f, step))) return false;
            separationRemaining -= step;
            State = BrainrotState.Recovery;
            motion = direction * (step / Time.deltaTime);
            return true;
        }

        void FinishSeries()
        {
            queuedSeries = -1; SeriesStep = 0;
            ScheduleAttack();
            nextAttack += Random.Range(seriesRecovery.x, seriesRecovery.y);
            SeriesRecoveryUntil = nextAttack;
        }

        bool CanTakePressureSlot()
        {
            if (Time.time < nextAttack) return false;
            if (!CanSpaceContact(combat.weapon.light)) return false;
            int occupied = 0, earlier = 0;
            int limit = Mathf.Clamp(maxConcurrentAttackers, 1, 2);
            for (int i = 0; i < enabledEnemies.Count; i++)
            {
                var other = enabledEnemies[i];
                if (other == this || !other || !other.isActiveAndEnabled || other.target != target || other.health.IsDead) continue;
                if (other.OccupiesPressureSlot) { occupied++; continue; }
                float range = other.MeleeDistance + Mathf.Max(other.supportSpacing + .4f,
                    other.freeflowPressure ? other.EffectiveWindupAdvance : 0);
                if (!other.coordinateGroup || !other.combat.CanAct || other.combat.IsDodging || other.returning
                    || other.knockback && other.knockback.BlocksActions
                    || Time.time < other.nextAttack
                    || HorizontalDistanceSquared(other.transform.position, target.transform.position) > range * range
                    || other.combat.hitDetection.Obstructed(other.combat, target)) continue;
                if (other.nextAttack < nextAttack || Mathf.Approximately(other.nextAttack, nextAttack) && other.GetInstanceID() < GetInstanceID()) earlier++;
            }
            return occupied + earlier < limit;
        }

        bool OtherSlamActive()
        {
            if (!coordinateGroup) return false;
            for (int i = 0; i < enabledEnemies.Count; i++)
            {
                var other = enabledEnemies[i];
                if (other && other != this && other.target == target && other.OccupiesPressureSlot
                    && other.combat.IsHeavyAttack && other.combat.CurrentAttack.areaRadius > 0) return true;
            }
            return false;
        }

        Vector3 Reposition(Vector3 toTarget)
        {
            State = BrainrotState.Reposition;
            if (Time.time < nextSupportCheck) return supportMotion;
            nextSupportCheck = Time.time + .16f;
            float distance = toTarget.magnitude;
            if (distance < .01f) { supportMotion = Vector3.zero; return supportMotion; }
            Vector3 radial = toTarget / distance;
            Vector3 tangent = Vector3.Cross(Vector3.up, radial) * orbitSign;
            float desiredDistance = MeleeDistance + supportSpacing;
            Vector3 direction = tangent * .7f + radial * Mathf.Clamp(distance - desiredDistance, -.9f, .9f);
            direction.Normalize();
            float speed = repositionSpeed * (combatStyle == BrainrotCombatStyle.Agile ? 1.2f : combatStyle == BrainrotCombatStyle.Heavy ? .75f : 1);
            if (speed > 0 && SafeTravel(direction, Mathf.Max(.3f, speed * .2f))) supportMotion = direction * speed;
            else { orbitSign = -orbitSign; supportMotion = Vector3.zero; }
            return supportMotion;
        }

        void ObserveAttackThreat()
        {
            if (!target) return;
            if (observedThreat == target && observedAttackSequence == target.AttackSequence) return;
            observedThreat = target; observedAttackSequence = target.AttackSequence;
            dodgeReactionPending = false;
            // Consume each swing once, including swings seen while this enemy is busy.
            if (!target.IsAttacking || target.Phase != AttackPhase.Windup || combat.IsAttacking || combat.IsDodging
                || !combat.CanAct || queuedSeries >= 0 || Time.time < nextReactiveDodge
                || HorizontalDistanceSquared(transform.position, target.transform.position) > dodgeThreatRadius * dodgeThreatRadius
                || combat.hitDetection.Obstructed(combat, target) || Random.value >= EffectiveReactiveDodgeChance) return;
            dodgeReactionPending = true;
            dodgeReactionAt = Time.time + Random.Range(dodgeReactionDelay.x, dodgeReactionDelay.y);
        }

        bool TryReactiveDodge()
        {
            if (!dodgeReactionPending) return false;
            if (!target.IsAttacking) { dodgeReactionPending = false; return false; }
            if (Time.time < dodgeReactionAt) return false;
            dodgeReactionPending = false;
            if (!combat.CanAct || combat.IsAttacking || combat.IsDodging || Time.time < nextReactiveDodge
                || HorizontalDistanceSquared(transform.position, target.transform.position) > dodgeThreatRadius * dodgeThreatRadius
                || combat.hitDetection.Obstructed(combat, target)) return false;
            Vector3 side = transform.right * (Random.value < .5f ? -1 : 1);
            return TrySafeDodge(side) || TrySafeDodge(-side) || TrySafeDodge(-transform.forward);
        }

        bool TrySafeDodge(Vector3 direction)
        {
            if (!combat.weapon || combat.weapon.dodge == null || !SafeTravel(direction, combat.weapon.dodge.distance)
                || !combat.TryDodge(direction)) return false;
            nextReactiveDodge = Time.time + reactiveDodgeCooldown;
            nextAttack = Mathf.Max(nextAttack, Time.time + combat.weapon.dodge.duration + .08f);
            dodgeReactionPending = false; State = BrainrotState.Evade;
            return true;
        }

        bool SafeTravel(Vector3 direction, float distance)
        {
            direction.y = 0;
            if (direction.sqrMagnitude < .001f || distance <= 0) return false;
            direction.Normalize();
            if (HorizontalDistanceSquared(transform.position + direction * distance, HomePosition) > leashRadius * leashRadius)
                return false;
            var bounds = controller.bounds;
            float radius = Mathf.Max(.1f, Mathf.Min(bounds.extents.x, bounds.extents.z) * .9f);
            Vector3 bottom = bounds.center - Vector3.up * Mathf.Max(0, bounds.extents.y - radius - .03f);
            Vector3 top = bounds.center + Vector3.up * Mathf.Max(0, bounds.extents.y - radius);
            if (Physics.CapsuleCast(bottom, top, radius, direction, distance, dodgeEnvironmentMask, QueryTriggerInteraction.Ignore))
                return false;
            float slope = Mathf.Cos(Mathf.Clamp(controller.slopeLimit, 0, 70) * Mathf.Deg2Rad);
            for (int i = 1; i <= 3; i++)
            {
                Vector3 point = transform.position + direction * (distance * i / 3);
                if (!Physics.Raycast(point + Vector3.up, Vector3.down, out var ground, 1 + maxDodgeGroundDrop + .1f,
                    dodgeEnvironmentMask, QueryTriggerInteraction.Ignore) || ground.normal.y < slope
                    || ground.point.y > transform.position.y + controller.stepOffset + .1f) return false;
            }
            return true;
        }

        void ClearPendingActions()
        {
            AttackHeadingLocked = IsAdvancing = false;
            advanceDistance = 0;
            separationUntil = separationRemaining = 0;
            queuedAerial = -1; aerialTarget = null; dodgeReactionPending = false;
            queuedSeries = -1; SeriesStep = 0; WaitingForPressureSlot = false;
            supportMotion = Vector3.zero; nextSupportCheck = 0;
        }

        Vector3 TickReturn()
        {
            State = BrainrotState.Returning;
            Vector3 delta = HomePosition - transform.position; delta.y = 0;
            if (delta.sqrMagnitude < .5f * .5f)
            { returning = false; BeginIdle(); return Vector3.zero; }
            combat.Face(HomePosition, turnSpeed);
            return delta.normalized * walkSpeed;
        }

        Vector3 TickWander()
        {
            if (!wandering)
            {
                State = BrainrotState.Idle;
                if (Time.time < idleUntil || wanderRadius <= 0) return Vector3.zero;
                Vector2 point = Random.insideUnitCircle * wanderRadius;
                wanderDestination = HomePosition + new Vector3(point.x, 0, point.y);
                wandering = true;
                lastWanderPosition = transform.position;
                nextWanderCheck = Time.time + 1.5f;
            }
            Vector3 delta = wanderDestination - transform.position; delta.y = 0;
            if (delta.sqrMagnitude < .35f * .35f)
            { BeginIdle(); State = BrainrotState.Idle; return Vector3.zero; }
            if (Time.time >= nextWanderCheck)
            {
                bool blocked = HorizontalDistanceSquared(transform.position, lastWanderPosition) < .15f * .15f;
                lastWanderPosition = transform.position;
                nextWanderCheck = Time.time + 1.5f;
                if (blocked) { BeginIdle(); State = BrainrotState.Idle; return Vector3.zero; }
            }
            State = BrainrotState.Wander;
            combat.Face(wanderDestination, turnSpeed);
            return delta.normalized * walkSpeed;
        }

        static float HorizontalDistanceSquared(Vector3 a, Vector3 b)
        { float x = a.x - b.x, z = a.z - b.z; return x * x + z * z; }

        void ScheduleAttack() => nextAttack = Time.time + Random.Range(attackInterval.x, attackInterval.y);
        void BeginIdle() { wandering = false; idleUntil = Time.time + Random.Range(idleDuration.x, idleDuration.y); }

        void OnDeath()
        {
            if (empoweredMarker) empoweredMarker.SetActive(false);
            target = null;
            ClearPendingActions();
            State = BrainrotState.Dead;
            if (controller) controller.enabled = false;
            Destroy(gameObject, Mathf.Max(.1f, corpseLifetime));
        }

        void OnDestroy() { if (health) health.Died -= OnDeath; }

        void OnValidate()
        {
            level = Mathf.Max(1, level);
            loseTargetRadius = Mathf.Max(detectionRadius, loseTargetRadius);
            leashRadius = Mathf.Max(wanderRadius + 1, leashRadius);
            attackInterval.x = Mathf.Max(.15f, attackInterval.x);
            attackInterval.y = Mathf.Max(attackInterval.x, attackInterval.y);
            initialAttackDelay.x = Mathf.Max(0, initialAttackDelay.x);
            initialAttackDelay.y = Mathf.Max(initialAttackDelay.x, initialAttackDelay.y);
            dodgeReactionDelay.x = Mathf.Max(.04f, dodgeReactionDelay.x);
            dodgeReactionDelay.y = Mathf.Max(dodgeReactionDelay.x, dodgeReactionDelay.y);
            seriesGap.x = Mathf.Max(.06f, seriesGap.x);
            seriesGap.y = Mathf.Max(seriesGap.x, seriesGap.y);
            seriesRecovery.x = Mathf.Max(.3f, seriesRecovery.x);
            seriesRecovery.y = Mathf.Max(seriesRecovery.x, seriesRecovery.y);
            maxConcurrentAttackers = Mathf.Clamp(maxConcurrentAttackers, 1, 2);
            idleDuration.x = Mathf.Max(0, idleDuration.x);
            idleDuration.y = Mathf.Max(idleDuration.x, idleDuration.y);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(.3f, .8f, 1, .6f);
            Gizmos.DrawWireSphere(Application.isPlaying ? HomePosition : transform.position, wanderRadius);
        }
    }
}
