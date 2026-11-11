using System.Collections.Generic;
using UnityEngine;

namespace SoloLeveling.Combat
{
    public enum BrainrotState { Idle, Wander, Chase, Attack, Recovery, Stagger, PostureBroken, Returning, Dead, Evade, Reposition, PreparingRush }
    public enum BrainrotAttackKind { Heavy = -2, Light = 0, Right = 1, Left = 2, Air = 3, Tornado = 4, BullRush = 5, Sweep = 6, Frenzy = 7, BodySlam = 8 }

    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController), typeof(CharacterCombat))]
    public sealed class BrainrotEnemy : MonoBehaviour
    {
        public string displayName = "Brainrot";
        [Min(1)] public int level = 1;
        public BrainrotBalanceData balance;
        public BrainrotCombatTuning tuning;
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
        [Min(0)] public float turnSpeed = 420;
        public Vector2 idleDuration = new Vector2(.8f, 2.2f);
        [Header("Per-actor weights and fallback without shared profile")]
        public Vector2 attackInterval = new Vector2(.14f, .32f);
        public Vector2 initialAttackDelay = new Vector2(.12f, .25f);
        [Range(0, 1)] public float slamChance = .23f;
        [Min(0)] public float slamCooldown = 5.2f;
        [Range(0, 1)] public float aerialChance = .18f;
        public bool freeflowPressure = true;
        [Range(.4f, .85f)] public float AttackCommitFraction = .6f;
        [Min(0)] public float maximumWindupAdvance = 3.8f;
        [Min(.2f)] public float minimumContactSpacing = .34f;
        [Range(0, 1)] public float seriesChance = .65f;
        public Vector2 seriesGap = new Vector2(.12f, .19f);
        public Vector2 seriesRecovery = new Vector2(.28f, .46f);
        [Header("Group pressure")]
        public bool coordinateGroup = true;
        [Range(1, 2)] public int maxConcurrentAttackers = 2;
        [Min(.2f)] public float supportSpacing = .7f;
        [Min(0)] public float repositionSpeed = 2.3f;
        [Header("Dash and environment safety")]
        [Range(0, 1)] public float reactiveDodgeChance = .4f;
        [Min(0)] public float reactiveDodgeCooldown = .85f;
        public Vector2 dodgeReactionDelay = new Vector2(.09f, .17f);
        [Min(.2f)] public float dodgeThreatRadius = 4;
        public LayerMask dodgeEnvironmentMask = 1 << 10;
        [Min(0)] public float maxDodgeGroundDrop = .5f;
        [Min(0)] public float corpseLifetime = 3;

        public CharacterCombat Combat => combat ? combat : combat = GetComponent<CharacterCombat>();
        public BrainrotState State { get; private set; }
        public Vector3 HomePosition { get; private set; }
        public CharacterCombat Target => target;
        public bool SimulationSuspended { get; private set; }
        public bool CanSuspendSimulation => isActiveAndEnabled && health && !health.IsDead && !target && !returning
            && combat && combat.CanAct && !combat.IsAttacking && !combat.IsDodging && (!knockback || !knockback.IsActive)
            && rushPrelude == RushPrelude.None && pendingDashAttack == NoAttack;
        public int LastAttackVariant => lastAttackVariant;
        public bool SeriesPending => comboNext < comboCount;
        public int SeriesStep { get; private set; }
        public bool WaitingForPressureSlot { get; private set; }
        public float SeriesRecoveryUntil { get; private set; }
        public bool PressureEnabled => freeflowPressure;
        public bool AttackHeadingLocked { get; private set; }
        public bool IsAdvancing { get; private set; }
        public float AdvanceTravelled { get; private set; }
        public float LastPressureContactAt => lastPressureContactAt;
        public float EffectiveSeriesChance => Mathf.Clamp01(tuning ? tuning.EffectiveComboChance * seriesChance / .65f : seriesChance);
        public float EffectiveSlamChance => Mathf.Clamp01(slamChance);
        public float EffectiveAerialChance => Mathf.Clamp01(aerialChance);
        public float EffectiveReactiveDodgeChance => Mathf.Clamp01(tuning ? tuning.EffectiveReactiveDashChance * reactiveDodgeChance / .4f : reactiveDodgeChance);
        public bool OccupiesPressureSlot => isActiveAndEnabled && health && !health.IsDead && target
            && (combat.IsAttacking || rushPrelude != RushPrelude.None || pendingDashAttack != NoAttack || SeriesPending);
        public int BullRushRetreatsCompleted { get; private set; }
        public bool PreparingBullRush => rushPrelude != RushPrelude.None;
        public float SpecialCooldownRemaining(int variant) => Mathf.Max(0, cooldownUntil[CooldownIndex(variant)] - Time.time);

        const int NoAttack = -100;
        enum RushPrelude { None, FirstDash, FirstPause, SecondDash, SecondPause }
        static readonly List<BrainrotEnemy> enabledEnemies = new List<BrainrotEnemy>();
        readonly float[] cooldownUntil = new float[10];
        readonly float[] actionWeights = new float[10];
        readonly int[] combo = new int[3];
        CharacterCombat combat, target, observedThreat;
        CharacterController controller;
        BrainrotKnockback knockback;
        Health health;
        Posture posture;
        Vector3 wanderDestination, lastWanderPosition, supportMotion, advanceHeading, rushRetreatDirection;
        float nextDecision, nextAttack, idleUntil, nextWanderCheck, verticalVelocity, nextSupportCheck;
        float nextReactiveDodge, dodgeReactionAt, nextMobilityDash, comboReadyAt, comboExpiresAt;
        float lastPressureContactAt = -100, rushPauseUntil, rushExpiresAt, pendingDashDistance;
        float guardHeldSince = -1, lastPlayerAttackAt = -100, punishMissUntil, retreatSpeed, observedDistanceAt, observedDistance;
        float advanceDistance, previousPlannedTravel, advanceTargetRadius;
        int lastAttackVariant = -1, previousAttackVariant = -1, orbitSign, comboCount, comboNext, playerChainCount;
        int pendingDashAttack = NoAttack, pressureContactWindow = -1;
        uint observedAttackSequence, observedCompletedSequence, startedSequence, advanceSequence, pressureContactSequence, pendingDodgeSequence;
        bool wasAttacking, homeAssigned, returning, wandering, levelApplied, dodgeReactionPending;
        RushPrelude rushPrelude;
        float ContactSpacing => Mathf.Max(.2f, tuning ? tuning.EffectiveContactSpacing : minimumContactSpacing);
        float DashDistance => tuning ? Mathf.Max(.1f, tuning.dashDistance) : combat.weapon.dodge.distance;
        float DashDuration => tuning ? Mathf.Max(.15f, tuning.dashDuration) : combat.weapon.dodge.duration;
        float AdvanceBudget => tuning ? Mathf.Max(0, tuning.windupAdvance) : Mathf.Max(0, maximumWindupAdvance);
        float InterruptRecovery => tuning ? tuning.EffectiveInterruptedRecovery : .52f;
        void Awake()
        {
            CacheComponents(); health.Died += OnDeath; RefreshEmpoweredMarker();
            if (!homeAssigned) HomePosition = transform.position;
        }
        void Start()
        {
            if (!levelApplied) ApplyLevel(level);
            ScheduleAttack(); BeginIdle();
            for (int i = 3; i < cooldownUntil.Length; i++) cooldownUntil[i] = Time.time + Random.Range(0, .65f);
        }
        void OnEnable()
        {
            if (!enabledEnemies.Contains(this)) enabledEnemies.Add(this);
            orbitSign = (GetInstanceID() & 1) == 0 ? 1 : -1;
        }
        void OnDisable() { enabledEnemies.Remove(this); ClearPendingActions(); wasAttacking = false; }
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
            ValidateTarget(); ObservePlayer(); ObserveAttackThreat();
            if (wasAttacking && !combat.IsAttacking) AttackFinished();
            wasAttacking = combat.IsAttacking;
            Vector3 motion = Vector3.zero;
            if (combat.IsDodging) State = BrainrotState.Evade;
            else if (combat.IsAttacking && combat.HasAttackArmor)
                State = combat.Phase == AttackPhase.Recovery ? BrainrotState.Recovery : BrainrotState.Attack;
            else if (posture.IsBroken) { State = BrainrotState.PostureBroken; ClearPendingActions(); }
            else if (combat.IsStaggered)
            {
                State = BrainrotState.Stagger; nextAttack = Mathf.Max(nextAttack, Time.time + .12f); ClearPendingActions();
            }
            else if (combat.IsAttacking)
            {
                TryRecoveryCombo();
                State = combat.Phase == AttackPhase.Recovery ? BrainrotState.Recovery : BrainrotState.Attack;
            }
            else if (knockback && knockback.BlocksActions) State = BrainrotState.Recovery;
            else
            {
                DecideTarget();
                if (returning) motion = TickReturn();
                else if (target) motion = TickChase();
                else motion = TickWander();
            }
            if (!combat.IsAttacking) IsAdvancing = false;
            if (knockback && knockback.BlocksActions) motion = Vector3.zero;
            if (controller.isGrounded && verticalVelocity < 0) verticalVelocity = -2;
            verticalVelocity = Mathf.Max(-35, verticalVelocity - 25 * Time.deltaTime);
            Vector3 before = transform.position;
            controller.Move((motion + Vector3.up * verticalVelocity) * Time.deltaTime);
            Vector3 actual = transform.position - before; actual.y = 0;
            float actualSpeed = Time.deltaTime > 0 ? actual.magnitude / Time.deltaTime : 0;
            combat.Animation.Locomotion(actualSpeed < .05f ? 0 : State == BrainrotState.Chase ? 1 : .45f,
                controller.isGrounded, false);
        }
        // Called once for EVERY damaging pulse, including windows skipped by a long frame.
        internal void NotifyPressureContact(int contactWindow = 0)
        {
            if (!combat || pressureContactSequence == combat.AttackSequence && pressureContactWindow == contactWindow) return;
            pressureContactSequence = combat.AttackSequence; pressureContactWindow = contactWindow;
            lastPressureContactAt = Time.time;
        }
        void DecideTarget()
        {
            ValidateTarget();
            if (target || Time.time < nextDecision || returning &&
                HorizontalDistanceSquared(transform.position, HomePosition) > leashRadius * leashRadius) return;
            nextDecision = Time.time + .3f;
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
            {
                observedThreat = null; playerChainCount = 0; guardHeldSince = -1;
                observedDistance = Mathf.Sqrt(HorizontalDistanceSquared(transform.position, target.transform.position));
                observedDistanceAt = Time.time;
                nextAttack = Mathf.Min(nextAttack, Time.time + Random.Range(initialAttackDelay.x, initialAttackDelay.y));
            }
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
            if (!target && (SeriesPending || rushPrelude != RushPrelude.None || pendingDashAttack != NoAttack)) ClearPendingActions();
        }
        void ObservePlayer()
        {
            if (!target) return;
            if (target.IsGuarding) { if (guardHeldSince < 0) guardHeldSince = Time.time; }
            else guardHeldSince = -1;
            if (observedAttackSequence != target.AttackSequence || observedThreat != target)
            {
                float chainInterval = tuning ? tuning.playerChainInterval : 1.5f;
                playerChainCount = Time.time - lastPlayerAttackAt <= chainInterval ? playerChainCount + 1 : 1;
                lastPlayerAttackAt = Time.time;
            }
            if (observedCompletedSequence != target.LastCompletedAttackSequence)
            {
                observedCompletedSequence = target.LastCompletedAttackSequence;
                if (target.hitDetection && !target.hitDetection.SwingConnected)
                    punishMissUntil = Time.time + (tuning ? tuning.missedAttackPunishWindow : .85f);
            }
            if (Time.time - observedDistanceAt >= .12f)
            {
                float distance = Mathf.Sqrt(HorizontalDistanceSquared(transform.position, target.transform.position));
                Vector3 away = target.transform.position - transform.position; away.y = 0;
                var capsule = target.GetComponent<CharacterController>();
                // Our own movement must not be mistaken for the player fleeing.
                retreatSpeed = capsule && away.sqrMagnitude > .001f ? Vector3.Dot(capsule.velocity, away.normalized)
                    : (distance - observedDistance) / Mathf.Max(.01f, Time.time - observedDistanceAt);
                observedDistance = distance; observedDistanceAt = Time.time;
            }
        }
        Vector3 TickChase()
        {
            wandering = false;
            Vector3 delta = target.transform.position - transform.position; delta.y = 0;
            combat.Face(target.transform.position, turnSpeed);
            if (rushPrelude != RushPrelude.None) { TickRushPrelude(); return Vector3.zero; }
            if (pendingDashAttack != NoAttack)
            {
                int action = pendingDashAttack;
                bool complete = combat.DodgeSequence == pendingDodgeSequence && combat.DodgeTravelled >= pendingDashDistance * .88f;
                pendingDashAttack = NoAttack;
                if (complete && TrySelectedAttack(action)) { PrepareSequence(action); return Vector3.zero; }
                FinishSequence();
            }
            if (SeriesPending)
            {
                if (Time.time > comboExpiresAt) FinishSequence();
                else if (Time.time >= comboReadyAt)
                {
                    int next = combo[comboNext];
                    if (ActionAvailable(next, delta.magnitude, true) && TrySelectedAttack(next))
                    { comboNext++; SeriesStep++; return Vector3.zero; }
                }
                if (SeriesPending) return Reposition(delta);
            }
            if (TryReactiveDodge()) return Vector3.zero;
            bool pressureAllowed = !coordinateGroup || CanTakePressureSlot();
            WaitingForPressureSlot = coordinateGroup && !pressureAllowed && Time.time >= nextAttack;
            float distance = delta.magnitude;
            if (Time.time >= nextAttack && pressureAllowed)
            {
                int selected = SelectAction(distance);
                if (selected != NoAttack)
                {
                    if (selected == 5)
                    {
                        if (BeginRushPrelude()) return Vector3.zero;
                        cooldownUntil[5] = Mathf.Max(cooldownUntil[5], Time.time + .8f);
                    }
                    else
                    {
                        if (TryMobilityPreparation(selected, distance)) return Vector3.zero;
                        if (TrySelectedAttack(selected)) { PrepareSequence(selected); return Vector3.zero; }
                    }
                }
                nextAttack = Time.time + (tuning ? tuning.decisionInterval : .12f);
            }
            float supportRange = MeleeDistance + (tuning ? tuning.supportSpacing : supportSpacing) + 1;
            if (!pressureAllowed && distance <= supportRange || distance <= MeleeDistance + .05f) return Reposition(delta);
            if (tuning && distance >= tuning.approachDashMinimumDistance && Time.time >= nextMobilityDash
                && !SeriesPending && Random.value < .2f && TryDash(delta.normalized, false))
            { nextMobilityDash = Time.time + tuning.EffectiveMobilityDashCooldown; return Vector3.zero; }
            State = BrainrotState.Chase;
            Vector3 direction = delta.sqrMagnitude > .001f ? delta.normalized : transform.forward;
            float step = Mathf.Min(runSpeed * Time.deltaTime, Mathf.Max(0, distance - MeleeDistance));
            if (step <= 0) return Vector3.zero;
            if (SafeTravel(direction, Mathf.Max(.2f, step))) return direction * (step / Mathf.Max(.0001f, Time.deltaTime));
            // Local flank steering reuses CC and ground checks; no NavMesh is required.
            Vector3 side = Vector3.Cross(Vector3.up, direction) * orbitSign;
            if (SafeTravel(side, .45f)) return side * runSpeed * .65f;
            orbitSign = -orbitSign; return Vector3.zero;
        }
        int SelectAction(float distance)
        {
            float total = 0;
            bool heldGuard = guardHeldSince >= 0 && Time.time - guardHeldSince >= (tuning ? tuning.heldGuardTime : 1);
            bool retreating = retreatSpeed >= (tuning ? tuning.retreatSpeedThreshold : 1.6f);
            bool chain = playerChainCount >= (tuning ? tuning.playerChainThreshold : 3) && Time.time - lastPlayerAttackAt < 1.3f;
            float reaction = tuning ? tuning.CurrentDifficulty.reactionChanceMultiplier : 1;
            for (int slot = 0; slot < actionWeights.Length; slot++)
            {
                int variant = slot == 9 ? -2 : slot;
                float weight = 0;
                if (variant != lastAttackVariant && ActionAvailable(variant, distance, false))
                {
                    weight = ActionWeight(variant);
                    if (variant == previousAttackVariant) weight *= tuning ? tuning.recentActionWeight : .12f;
                    if (heldGuard && (variant == -2 || variant == 6 || variant == 7)) weight *= 1 + 1.5f * reaction;
                    if (retreating && (variant == 3 || variant == 5 || variant == 8)) weight *= 1 + 1.6f * reaction;
                    if (chain && (variant == 4 || variant == 6 || variant == 7)) weight *= 1 + .7f * reaction;
                    if (Time.time < punishMissUntil && (variant == 0 || variant == 3 || variant == 7)) weight *= 1 + reaction;
                    if (variant == 5 && !FindRushRetreat(out _)) weight = 0;
                }
                actionWeights[slot] = weight; total += weight;
            }
            // Repeat only when no different attack is available.
            if (total <= .0001f) return ActionAvailable(lastAttackVariant, distance, false) ? lastAttackVariant : NoAttack;
            float choice = Random.value * total;
            for (int slot = 0; slot < actionWeights.Length; slot++)
            { choice -= actionWeights[slot]; if (choice <= 0 && actionWeights[slot] > 0) return slot == 9 ? -2 : slot; }
            return NoAttack;
        }
        float ActionWeight(int variant)
        {
            float special = tuning ? tuning.CurrentDifficulty.specialWeightMultiplier : 1;
            switch (variant)
            {
                case -2: return (tuning ? tuning.heavyWeight : 1.2f) * slamChance / .23f * special;
                case 3: return (tuning ? tuning.airWeight : 1.3f) * aerialChance / .18f * special;
                case 4: return (tuning ? tuning.tornadoWeight : 1.35f) * special;
                case 5: return (tuning ? tuning.bullRushWeight : 1.05f) * special;
                case 6: return (tuning ? tuning.sweepWeight : 1.15f) * special;
                case 7: return (tuning ? tuning.frenzyWeight : 1.3f) * special;
                case 8: return (tuning ? tuning.bodySlamWeight : 1.2f) * special;
                default: return tuning ? tuning.ordinaryWeight : 1;
            }
        }
        AttackDefinition AttackFor(int variant) => !combat.weapon ? null : variant == -2 ? combat.weapon.heavy
            : variant >= 0 && variant < combat.weapon.LightAttackCount ? combat.weapon.LightAttack(variant) : null;
        static int CooldownIndex(int variant) => variant == -2 ? 9 : Mathf.Clamp(variant, 0, 8);
        float Cooldown(int variant)
        {
            if (tuning) return tuning.Cooldown(variant);
            switch (variant)
            {
                case -2: return slamCooldown;
                case 3: return 3.2f;
                case 4: return 5.8f;
                case 5: return 8;
                case 6: return 4.2f;
                case 7: return 4.8f;
                case 8: return 6.2f;
                default: return 0;
            }
        }
        float ActionReach(int variant)
        {
            switch (variant)
            {
                case -2: return MeleeDistance + .65f;
                case 3: return (tuning ? Mathf.Min(tuning.meleeBodyClearance, tuning.airLandingClearance) : 1.25f)
                    + (tuning ? tuning.airTravel : 4.6f);
                case 4: return MeleeDistance + (tuning ? tuning.tornadoTravel : 4.5f);
                case 5: return Mathf.Max(MeleeDistance, (tuning ? tuning.bullRushDistance : 10.5f)
                    - 2 * (tuning ? tuning.bullRetreatDistance : 3) + 1.2f);
                case 6: return MeleeDistance + 1;
                case 7: return MeleeDistance + (tuning ? tuning.frenzyTravel : 2.4f);
                case 8: return MeleeDistance + (tuning ? tuning.bodySlamTravel : 5);
                default: return MeleeDistance + (freeflowPressure ? AdvanceBudget : .03f);
            }
        }
        bool ActionAvailable(int variant, float distance, bool followup, bool recoveryBranch = false)
        {
            var attack = AttackFor(variant);
            if (attack == null || !attack.clip || !target || !combat.CanAct || combat.IsAttacking && !recoveryBranch || combat.IsDodging
                || Time.time < cooldownUntil[CooldownIndex(variant)] || distance > ActionReach(variant)
                || combat.hitDetection.Obstructed(combat, target) || ActionWeight(variant) <= 0) return false;
            if (variant == 5 && followup) return false;
            if (variant == -2 && OtherSlamActive()) return false;
            if (variant >= 0 && variant < 3 && distance > MeleeDistance + .35f && !ApproachVisible(distance)) return false;
            return !coordinateGroup || CanSpaceContact(attack);
        }
        bool TrySelectedAttack(int variant, bool preparedRush = false)
        {
            var attack = AttackFor(variant);
            if (attack == null || !target || !combat.CanAct || combat.IsDodging || combat.IsAttacking
                || !preparedRush && Time.time < cooldownUntil[CooldownIndex(variant)]
                || combat.hitDetection.Obstructed(combat, target) || coordinateGroup && !CanSpaceContact(attack)) return false;
            if (variant == -2 && OtherSlamActive()) return false;
            if (variant == 5 && (!preparedRush || BullRushRetreatsCompleted != 2)) return false;
            bool started = variant == -2 ? combat.TryAttack(true) : combat.TryAttackVariant(variant);
            if (!started) return false;
            RecordStartedAttack(variant);
            return true;
        }
        void RecordStartedAttack(int variant)
        {
            previousAttackVariant = lastAttackVariant; lastAttackVariant = variant;
            cooldownUntil[CooldownIndex(variant)] = Time.time + Cooldown(variant);
            startedSequence = combat.AttackSequence; wasAttacking = true;
            advanceSequence = 0; previousPlannedTravel = 0; AdvanceTravelled = 0;
            AttackHeadingLocked = IsAdvancing = false; dodgeReactionPending = false;
            WaitingForPressureSlot = false; State = BrainrotState.Attack;
            Vector2 gap = tuning ? tuning.EffectiveComboGap : seriesGap;
            comboReadyAt = Time.time + combat.CurrentAttack.activeEnd * combat.CurrentAttack.Duration(combat.EffectiveAttackSpeed)
                + Random.Range(gap.x, gap.y);
        }
        void TryRecoveryCombo()
        {
            if (!SeriesPending || !target || Time.time < comboReadyAt || !combat.CanAct
                || combat.HasAttackArmor || combat.AttackNormalizedTime < combat.CurrentAttack.comboAcceptFrom) return;
            int next = combo[comboNext];
            float distance = Mathf.Sqrt(HorizontalDistanceSquared(transform.position, target.transform.position));
            if (!ActionAvailable(next, distance, true, true) || !combat.TryEnemyComboAttack(next)) return;
            RecordStartedAttack(next); comboNext++; SeriesStep++;
        }
        void PrepareSequence(int first)
        {
            comboCount = comboNext = 0; SeriesStep = 1;
            int maximum = tuning ? tuning.EffectiveMaximumComboLength : 3;
            if (maximum < 2 || first == 5 || Random.value >= EffectiveSeriesChance) return;
            int count = Random.Range(1, maximum);
            if (first == 2) { combo[0] = 1; if (count > 1) combo[1] = 0; }
            else if (first == 0)
            { combo[0] = Random.value < .28f && slamChance > 0 ? -2 : 1; if (count > 1) combo[1] = 2; }
            else { combo[0] = first == 1 ? 2 : Random.Range(0, 3); if (count > 1) combo[1] = (combo[0] + 1) % 3; }
            comboCount = count;
        }
        void AttackFinished()
        {
            if (combat.LastCompletedAttackSequence != startedSequence)
            {
                ClearPendingActions(); nextAttack = Mathf.Max(nextAttack, Time.time + InterruptRecovery);
                SeriesRecoveryUntil = nextAttack; return;
            }
            if (SeriesPending && target && combat.CanAct)
            {
                Vector2 gap = tuning ? tuning.EffectiveComboGap : seriesGap;
                comboReadyAt = Time.time + Random.Range(gap.x, gap.y); comboExpiresAt = comboReadyAt + .65f;
                return;
            }
            FinishSequence();
        }
        void FinishSequence()
        {
            bool hadSeries = comboCount > 0 || SeriesStep > 1;
            comboCount = comboNext = 0; SeriesStep = 0; ScheduleAttack();
            if (hadSeries)
            {
                Vector2 recovery = tuning ? tuning.EffectiveComboRecovery : seriesRecovery;
                nextAttack += Random.Range(recovery.x, recovery.y);
            }
            SeriesRecoveryUntil = nextAttack;
        }
        bool TryMobilityPreparation(int variant, float distance)
        {
            float chance = tuning ? tuning.EffectiveMobilityDashChance : .38f;
            if (Time.time < nextMobilityDash || variant != 3 && variant != 4 && variant != 7 || Random.value >= chance) return false;
            Vector3 direction = variant == 7 ? transform.right * orbitSign : -transform.forward;
            float reach = ActionReach(variant);
            if (target && HorizontalDistanceSquared(transform.position + direction.normalized * DashDistance,
                target.transform.position) > reach * reach) return false;
            if (!TryDash(direction, false)) return false;
            pendingDashAttack = variant; pendingDashDistance = DashDistance;
            pendingDodgeSequence = combat.DodgeSequence;
            nextMobilityDash = Time.time + (tuning ? tuning.EffectiveMobilityDashCooldown : 1.35f);
            return true;
        }
        bool FindRushRetreat(out Vector3 direction)
        {
            float leg = tuning ? tuning.bullRetreatDistance : 3.2f;
            float angle = tuning ? tuning.bullRetreatSearchAngle : 30;
            direction = -transform.forward;
            if (SafeTravel(direction, leg * 2)) return true;
            direction = Quaternion.AngleAxis(angle * orbitSign, Vector3.up) * -transform.forward;
            if (SafeTravel(direction, leg * 2)) return true;
            direction = Quaternion.AngleAxis(-angle * orbitSign, Vector3.up) * -transform.forward;
            return SafeTravel(direction, leg * 2);
        }
        public bool TryBeginBullRush()
        {
            if (!target || !combat.CanAct || combat.IsAttacking || combat.IsDodging || PreparingBullRush
                || Time.time < cooldownUntil[5] || coordinateGroup && !CanTakePressureSlot()) return false;
            return BeginRushPrelude();
        }
        bool BeginRushPrelude()
        {
            if (!FindRushRetreat(out rushRetreatDirection)) return false;
            float distance = tuning ? tuning.bullRetreatDistance : 3.2f;
            float duration = tuning ? tuning.bullRetreatDuration : .26f;
            if (!combat.TryEnemyDash(rushRetreatDirection, distance, duration)) return false;
            comboCount = comboNext = 0; BullRushRetreatsCompleted = 0;
            rushPrelude = RushPrelude.FirstDash; pendingDodgeSequence = combat.DodgeSequence;
            rushExpiresAt = Time.time + duration * 2 + (tuning ? tuning.bullRetreatPause : .12f) * 2 + 1.2f;
            cooldownUntil[5] = Time.time + Cooldown(5);
            return true;
        }
        void TickRushPrelude()
        {
            State = BrainrotState.PreparingRush;
            if (!target || !combat.CanAct || Time.time > rushExpiresAt) { CancelRush(); return; }
            float distance = tuning ? tuning.bullRetreatDistance : 3.2f;
            float pause = tuning ? tuning.bullRetreatPause : .12f;
            if (rushPrelude == RushPrelude.FirstDash || rushPrelude == RushPrelude.SecondDash)
            {
                if (combat.IsDodging) return;
                if (combat.DodgeSequence != pendingDodgeSequence || combat.DodgeTravelled < distance * .9f)
                { CancelRush(); return; }
                BullRushRetreatsCompleted++;
                rushPrelude = rushPrelude == RushPrelude.FirstDash ? RushPrelude.FirstPause : RushPrelude.SecondPause;
                rushPauseUntil = Time.time + pause;
                return;
            }
            if (Time.time < rushPauseUntil) return;
            if (rushPrelude == RushPrelude.FirstPause)
            {
                if (!SafeTravel(rushRetreatDirection, distance) || !combat.TryEnemyDash(rushRetreatDirection, distance,
                    tuning ? tuning.bullRetreatDuration : .26f, true)) { CancelRush(); return; }
                pendingDodgeSequence = combat.DodgeSequence; rushPrelude = RushPrelude.SecondDash;
            }
            else if (BullRushRetreatsCompleted == 2)
            {
                Vector3 delta = target.transform.position - transform.position; delta.y = 0;
                float rushDistance = tuning ? tuning.bullRushDistance : 10.5f;
                if (delta.magnitude > rushDistance + MeleeDistance || !SafeTravel(delta, rushDistance))
                { CancelRush(); return; }
                if (TrySelectedAttack(5, true)) rushPrelude = RushPrelude.None;
            }
        }
        void CancelRush()
        {
            rushPrelude = RushPrelude.None; BullRushRetreatsCompleted = 0;
            FinishSequence(); nextAttack = Mathf.Max(nextAttack, Time.time + .25f);
        }
        bool CanTakePressureSlot()
        {
            int occupied = 0, limit = Mathf.Clamp(tuning ? tuning.EffectiveMaximumAttackers : maxConcurrentAttackers, 1, 2);
            for (int i = 0; i < enabledEnemies.Count; i++)
            {
                var other = enabledEnemies[i];
                if (other && other != this && other.target == target && other.OccupiesPressureSlot) occupied++;
            }
            return occupied < limit;
        }
        bool CanSpaceContact(AttackDefinition candidate)
        {
            if (!coordinateGroup || candidate == null) return true;
            float duration = candidate.Duration(combat.EffectiveAttackSpeed);
            for (int i = 0; i < enabledEnemies.Count; i++)
            {
                var other = enabledEnemies[i];
                if (!other || other == this || other.target != target || !other.health || other.health.IsDead) continue;
                float spacing = Mathf.Max(ContactSpacing, other.ContactSpacing);
                for (int a = 0; a < candidate.ContactWindowCount; a++)
                {
                    Vector2 ours = candidate.ContactWindow(a);
                    float start = ours.x * duration, end = ours.y * duration;
                    if (Time.time + start - other.lastPressureContactAt < spacing) return false;
                    if (!other.combat.IsAttacking) continue;
                    var attack = other.combat.CurrentAttack;
                    float otherDuration = attack.Duration(other.combat.EffectiveAttackSpeed);
                    for (int b = 0; b < attack.ContactWindowCount; b++)
                    {
                        Vector2 theirs = attack.ContactWindow(b);
                        if (theirs.y < other.combat.AttackNormalizedTime) continue;
                        float otherStart = (theirs.x - other.combat.AttackNormalizedTime) * otherDuration;
                        float otherEnd = (theirs.y - other.combat.AttackNormalizedTime) * otherDuration;
                        // All danger intervals reserve space, not just the first pulse.
                        if (start <= otherEnd + spacing && end >= otherStart - spacing) return false;
                    }
                }
            }
            return true;
        }
        bool OtherSlamActive()
        {
            if (!coordinateGroup) return false;
            for (int i = 0; i < enabledEnemies.Count; i++)
            {
                var other = enabledEnemies[i];
                if (other && other != this && other.target == target && other.combat.IsAttacking
                    && other.combat.CurrentAttack.groundWaveHeight > 0 && other.combat.CurrentAttack.areaRadius >= 4) return true;
            }
            return false;
        }
        Vector3 Reposition(Vector3 toTarget)
        {
            State = BrainrotState.Reposition;
            if (Time.time < nextSupportCheck) return supportMotion;
            nextSupportCheck = Time.time + .12f;
            float distance = toTarget.magnitude;
            if (distance < .01f) return supportMotion = Vector3.zero;
            Vector3 radial = toTarget / distance, tangent = Vector3.Cross(Vector3.up, radial) * orbitSign;
            float desiredDistance = MeleeDistance + (tuning ? tuning.supportSpacing : supportSpacing);
            Vector3 direction = (tangent * .9f + radial * Mathf.Clamp(distance - desiredDistance, -1, 1)).normalized;
            float speed = tuning ? tuning.supportSpeed : repositionSpeed;
            if (speed > 0 && SafeTravel(direction, Mathf.Max(.35f, speed * .16f))) supportMotion = direction * speed;
            else { orbitSign = -orbitSign; supportMotion = Vector3.zero; }
            return supportMotion;
        }
        void ObserveAttackThreat()
        {
            if (!target || observedThreat == target && observedAttackSequence == target.AttackSequence) return;
            observedThreat = target; observedAttackSequence = target.AttackSequence; dodgeReactionPending = false;
            float radius = tuning ? tuning.dashThreatRadius : dodgeThreatRadius;
            float chance = EffectiveReactiveDodgeChance;
            if (playerChainCount >= (tuning ? tuning.playerChainThreshold : 3))
                chance = Mathf.Min(.72f, chance + .18f * (tuning ? tuning.CurrentDifficulty.reactionChanceMultiplier : 1));
            if (!target.IsAttacking || target.Phase != AttackPhase.Windup || combat.IsAttacking || combat.IsDodging
                || !combat.CanAct || SeriesPending || rushPrelude != RushPrelude.None || Time.time < nextReactiveDodge
                || HorizontalDistanceSquared(transform.position, target.transform.position) > radius * radius
                || combat.hitDetection.Obstructed(combat, target) || Random.value >= chance) return;
            Vector2 delay = tuning ? tuning.EffectiveReactionDelay : dodgeReactionDelay;
            dodgeReactionPending = true; dodgeReactionAt = Time.time + Random.Range(delay.x, delay.y);
        }
        bool TryReactiveDodge()
        {
            if (!dodgeReactionPending || !target) return false;
            if (!target.IsAttacking) { dodgeReactionPending = false; return false; }
            if (Time.time < dodgeReactionAt) return false;
            dodgeReactionPending = false;
            if (!combat.CanAct || combat.IsAttacking || combat.IsDodging || Time.time < nextReactiveDodge) return false;
            Vector3 side = transform.right * orbitSign;
            if (TryDash(side, false) || TryDash(-side, false) || TryDash(-transform.forward, false))
            { nextAttack = Mathf.Max(nextAttack, Time.time + DashDuration + .12f); return true; }
            return false;
        }
        bool TryDash(Vector3 direction, bool ignoreCooldown)
        {
            if (!combat.weapon || combat.weapon.dodge == null || Time.time < nextReactiveDodge && !ignoreCooldown
                || !SafeTravel(direction, DashDistance)
                || !combat.TryEnemyDash(direction, DashDistance, DashDuration, ignoreCooldown)) return false;
            nextReactiveDodge = Time.time + (tuning ? tuning.dashCooldown : reactiveDodgeCooldown);
            dodgeReactionPending = false; State = BrainrotState.Evade;
            return true;
        }
        bool ApproachVisible(float distance)
        {
            if (distance <= MeleeDistance + .35f) return true;
            var input = target ? target.GetComponent<PlayerController>() : null;
            var lens = input && input.cameraRig ? input.cameraRig.GetComponent<Camera>() : null;
            if (!lens || !lens.isActiveAndEnabled) return false;
            Vector3 viewport = lens.WorldToViewportPoint(combat.AimPoint);
            return viewport.z > 0 && viewport.x >= .02f && viewport.x <= .98f && viewport.y >= .02f && viewport.y <= .98f;
        }
        static float Envelope(float normalized, float from, float to) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, normalized));

        internal float ContactCueNormalizedTime(Vector2 window)
        {
            if (!combat || !combat.IsAttacking || combat.IsHeavyAttack || combat.ComboIndex != 5 || !target) return window.x;
            Vector3 delta = target.transform.position - transform.position; delta.y = 0;
            Vector3 heading = advanceHeading.sqrMagnitude > .001f ? advanceHeading : transform.forward;
            float along = Vector3.Dot(delta, heading);
            float radius = combat.CurrentAreaRadius + advanceTargetRadius;
            float sidewaysSquared = Mathf.Max(0, delta.sqrMagnitude - along * along);
            if (sidewaysSquared >= radius * radius) return window.x; // Target has left the straight charge path.

            float needed = Mathf.Max(0, along - Mathf.Sqrt(radius * radius - sidewaysSquared));
            float travel = Mathf.Max(.01f, tuning ? tuning.bullRushDistance : 10.5f);
            float progress = Mathf.Clamp01(Envelope(combat.AttackNormalizedTime, window.x, window.y) + needed / travel);
            float low = window.x, high = window.y;
            // Invert the same acceleration envelope used for real actor travel.
            // Eight bounded steps cost little and do not sample or modify Animator poses.
            for (int i = 0; i < 8; i++)
            {
                float middle = (low + high) * .5f;
                if (Envelope(middle, window.x, window.y) < progress) low = middle;
                else high = middle;
            }
            return (low + high) * .5f;
        }
        public bool MoveAttack(float normalized, float previousNormalized)
        {
            if (!combat || !combat.IsAttacking || !controller || !controller.enabled) return true;
            var attack = combat.CurrentAttack;
            int variant = combat.IsHeavyAttack ? -2 : combat.ComboIndex;
            if (advanceSequence != combat.AttackSequence)
            {
                advanceSequence = combat.AttackSequence; previousPlannedTravel = 0; AdvanceTravelled = 0;
                AttackHeadingLocked = false;
                Vector3 delta = target ? target.transform.position - transform.position : transform.forward * MeleeDistance;
                delta.y = 0;
                advanceHeading = delta.sqrMagnitude > .001f ? delta.normalized : transform.forward;
                advanceDistance = freeflowPressure ? Mathf.Min(AdvanceBudget, Mathf.Max(0, delta.magnitude - MeleeDistance)) : 0;
                var targetCapsule = target ? target.GetComponent<CharacterController>() : null;
                advanceTargetRadius = targetCapsule ? targetCapsule.radius * Mathf.Max(Mathf.Abs(target.transform.lossyScale.x),
                    Mathf.Abs(target.transform.lossyScale.z)) : .4f;
            }
            if (knockback && knockback.BlocksActions) return true;
            float commit = attack.activeStart * (tuning ? tuning.headingLockFraction : AttackCommitFraction);
            if (normalized < commit && target)
            {
                combat.Face(target.transform.position, turnSpeed);
                advanceHeading = transform.forward;
            }
            else AttackHeadingLocked = true;

            float planned, lateral = 0;
            switch (variant)
            {
                case -2: return true;
                case 3:
                    planned = (tuning ? tuning.airTravel : 4.6f)
                        * Envelope(normalized, Mathf.Max(.05f, attack.activeStart - .14f), attack.activeEnd); break;
                case 4:
                    planned = (tuning ? tuning.tornadoTravel : 4.5f)
                        * Envelope(normalized, Mathf.Max(.05f, attack.activeStart - .09f), attack.activeEnd);
                    lateral = (tuning ? tuning.tornadoRecoveryTravel : 1.2f)
                        * (Envelope(normalized, attack.activeEnd + .01f, Mathf.Min(.97f, attack.activeEnd + .17f))
                            - Envelope(previousNormalized, attack.activeEnd + .01f, Mathf.Min(.97f, attack.activeEnd + .17f))); break;
                case 5:
                    planned = (tuning ? tuning.bullRushDistance : 10.5f) * Envelope(normalized, attack.activeStart, attack.activeEnd)
                        + (combat.hitDetection.SwingConnected ? 0 : tuning ? tuning.bullRushRecoveryTravel : 1.3f)
                            * Envelope(normalized, attack.activeEnd, Mathf.Min(.97f, attack.activeEnd + .18f)); break;
                case 6: return true;
                case 7:
                    float frenzy = tuning ? tuning.frenzyTravel : 2.4f;
                    planned = 0;
                    for (int pulse = 0; pulse < attack.ContactWindowCount; pulse++)
                    {
                        Vector2 window = attack.ContactWindow(pulse);
                        float weight = attack.ContactWindowCount == 3 ? pulse == 0 ? .25f : pulse == 1 ? .3f : .45f
                            : 1f / attack.ContactWindowCount;
                        planned += frenzy * weight * Envelope(normalized, Mathf.Max(.02f, window.x - (pulse == 0 ? .1f : .09f)), window.y);
                    }
                    break;
                case 8:
                    planned = (tuning ? tuning.bodySlamTravel : 5)
                        * Envelope(normalized, Mathf.Max(.05f, attack.activeStart - .11f), Mathf.Min(.97f, attack.activeStart + .02f)); break;
                default:
                    planned = advanceDistance * Envelope(normalized, .07f, attack.activeStart)
                        + attack.forwardTravel * Envelope(normalized, attack.activeStart, attack.activeEnd)
                        + (tuning ? tuning.lightOvershoot : .35f) * Envelope(normalized, attack.activeEnd, .68f); break;
            }
            float step = Mathf.Max(0, planned - previousPlannedTravel);
            previousPlannedTravel = planned;
            Vector3 motion = advanceHeading * step + Vector3.Cross(Vector3.up, advanceHeading) * (lateral * orbitSign);
            if (target)
            {
                Vector3 toward = target.transform.position - transform.position; toward.y = 0;
                float distance = toward.magnitude;
                float clearance = tuning ? tuning.meleeBodyClearance : 1.75f;
                if (variant == 3) clearance = Mathf.Min(clearance, tuning ? tuning.airLandingClearance : 1.25f);
                if (variant != 5 && distance > .001f)
                {
                    Vector3 radial = toward / distance;
                    float closing = Vector3.Dot(motion, radial);
                    float allowed = Mathf.Max(0, distance - clearance);
                    if (closing > allowed) motion -= radial * (closing - allowed);
                }
                else if (variant == 5 && combat.hitDetection.SwingConnected && normalized > attack.activeEnd && distance > .001f)
                {
                    float recoveryEnd = Mathf.Min(.97f, attack.activeEnd + .18f);
                    float separation = .8f * (Envelope(normalized, attack.activeEnd, recoveryEnd)
                        - Envelope(previousNormalized, attack.activeEnd, recoveryEnd));
                    motion -= toward / distance * Mathf.Min(Mathf.Max(0, clearance - distance), separation);
                }
            }
            IsAdvancing = motion.sqrMagnitude > .000001f;
            if (!IsAdvancing) return true;
            if (!SafeTravel(motion, motion.magnitude))
            {
                combat.Interrupt(tuning ? tuning.wallStagger : .35f, false);
                ClearPendingActions(); return true;
            }
            Vector3 before = transform.position;
            controller.Move(motion);
            AdvanceTravelled += Vector3.Distance(before, transform.position);
            return true;
        }

        public bool MoveDash(Vector3 displacement)
        {
            if (displacement.sqrMagnitude < .0000001f) return true;
            if (!controller || !controller.enabled || !SafeTravel(displacement, displacement.magnitude)) return false;
            Vector3 before = transform.position;
            controller.Move(displacement);
            Vector3 moved = transform.position - before; moved.y = 0;
            return displacement.magnitude <= Mathf.Max(.002f, controller.minMoveDistance)
                || Vector3.Dot(moved, displacement.normalized) >= displacement.magnitude * .55f;
        }

        bool SafeTravel(Vector3 direction, float distance)
        {
            direction.y = 0;
            if (distance <= .00001f) return true;
            if (!controller || direction.sqrMagnitude < .0000000001f) return false;
            direction.Normalize();
            float currentHomeDistance = HorizontalDistanceSquared(transform.position, HomePosition);
            float destinationHomeDistance = HorizontalDistanceSquared(transform.position + direction * distance, HomePosition);
            if (destinationHomeDistance > leashRadius * leashRadius && destinationHomeDistance >= currentHomeDistance) return false;
            var bounds = controller.bounds;
            float radius = Mathf.Max(.08f, Mathf.Min(bounds.extents.x, bounds.extents.z) * .9f);
            float segment = Mathf.Max(0, bounds.extents.y - radius);
            Vector3 bottom = bounds.center - Vector3.up * (segment - .04f);
            Vector3 top = bounds.center + Vector3.up * segment;
            if (Physics.CapsuleCast(bottom, top, radius, direction, distance, dodgeEnvironmentMask, QueryTriggerInteraction.Ignore)) return false;
            float slope = Mathf.Cos(Mathf.Clamp(controller.slopeLimit, 0, 70) * Mathf.Deg2Rad);
            int samples = Mathf.Clamp(Mathf.CeilToInt(distance / .35f), 1, 40);
            for (int i = 1; i <= samples; i++)
            {
                Vector3 point = transform.position + direction * (distance * i / samples);
                if (!Physics.Raycast(point + Vector3.up, Vector3.down, out var ground, 1 + maxDodgeGroundDrop + .12f,
                    dodgeEnvironmentMask, QueryTriggerInteraction.Ignore) || ground.normal.y < slope
                    || ground.point.y > transform.position.y + controller.stepOffset + .12f) return false;
            }
            return true;
        }
        void ClearPendingActions()
        {
            rushPrelude = RushPrelude.None; BullRushRetreatsCompleted = 0;
            pendingDashAttack = NoAttack; comboCount = comboNext = 0; SeriesStep = 0;
            dodgeReactionPending = false; WaitingForPressureSlot = false;
            supportMotion = Vector3.zero; nextSupportCheck = 0;
            AttackHeadingLocked = IsAdvancing = false;
        }
        Vector3 TickReturn()
        {
            State = BrainrotState.Returning;
            Vector3 delta = HomePosition - transform.position; delta.y = 0;
            if (delta.sqrMagnitude < .25f) { returning = false; BeginIdle(); return Vector3.zero; }
            combat.Face(HomePosition, turnSpeed);
            Vector3 direction = delta.normalized;
            if (SafeTravel(direction, Mathf.Max(.2f, walkSpeed * Time.deltaTime))) return direction * walkSpeed;
            Vector3 side = Vector3.Cross(Vector3.up, direction) * orbitSign;
            if (SafeTravel(side, .3f)) return side * walkSpeed;
            orbitSign = -orbitSign; return Vector3.zero;
        }
        Vector3 TickWander()
        {
            if (!wandering)
            {
                State = BrainrotState.Idle;
                if (Time.time < idleUntil || wanderRadius <= 0) return Vector3.zero;
                Vector2 point = Random.insideUnitCircle * wanderRadius;
                wanderDestination = HomePosition + new Vector3(point.x, 0, point.y);
                wandering = true; lastWanderPosition = transform.position; nextWanderCheck = Time.time + 1.5f;
            }
            Vector3 delta = wanderDestination - transform.position; delta.y = 0;
            if (delta.sqrMagnitude < .12f || !SafeTravel(delta, Mathf.Max(.2f, walkSpeed * Time.deltaTime)))
            { BeginIdle(); State = BrainrotState.Idle; return Vector3.zero; }
            if (Time.time >= nextWanderCheck)
            {
                bool blocked = HorizontalDistanceSquared(transform.position, lastWanderPosition) < .0225f;
                lastWanderPosition = transform.position; nextWanderCheck = Time.time + 1.5f;
                if (blocked) { BeginIdle(); State = BrainrotState.Idle; return Vector3.zero; }
            }
            State = BrainrotState.Wander; combat.Face(wanderDestination, turnSpeed); return delta.normalized * walkSpeed;
        }
        static float HorizontalDistanceSquared(Vector3 a, Vector3 b)
        { float x = a.x - b.x, z = a.z - b.z; return x * x + z * z; }
        void ScheduleAttack()
        {
            Vector2 pause = tuning ? tuning.EffectiveAttackPause : attackInterval;
            nextAttack = Time.time + Random.Range(pause.x, pause.y);
        }
        void BeginIdle() { wandering = false; idleUntil = Time.time + Random.Range(idleDuration.x, idleDuration.y); }
        void OnDeath()
        {
            if (empoweredMarker) empoweredMarker.SetActive(false);
            target = null; ClearPendingActions(); State = BrainrotState.Dead;
            if (controller) controller.enabled = false;
            Destroy(gameObject, Mathf.Max(.1f, corpseLifetime));
        }
        void OnDestroy() { if (health) health.Died -= OnDeath; }
        void OnValidate()
        {
            attackInterval.x = Mathf.Max(.06f, attackInterval.x); attackInterval.y = Mathf.Max(attackInterval.x, attackInterval.y);
            maxConcurrentAttackers = Mathf.Clamp(maxConcurrentAttackers, 1, 2);
            idleDuration.x = Mathf.Max(0, idleDuration.x); idleDuration.y = Mathf.Max(idleDuration.x, idleDuration.y);
        }
        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(.3f, .8f, 1, .6f);
            Gizmos.DrawWireSphere(Application.isPlaying ? HomePosition : transform.position, wanderRadius);
        }
    }
}
