using UnityEngine;

namespace SoloLeveling.Combat
{
    public enum BrainrotState { Idle, Wander, Chase, Attack, Recovery, Stagger, PostureBroken, Returning, Dead }

    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController), typeof(CharacterCombat))]
    public sealed class BrainrotEnemy : MonoBehaviour
    {
        public string displayName = "Brainrot";
        [Min(1)] public int level = 1;
        public BrainrotBalanceData balance;
        [Header("Wander and chase")]
        [Min(0)] public float wanderRadius = 5;
        [Min(0)] public float walkSpeed = 1.1f;
        [Min(0)] public float runSpeed = 3.2f;
        [Min(1)] public float detectionRadius = 10;
        [Min(1)] public float loseTargetRadius = 15;
        [Min(1)] public float leashRadius = 20;
        [Min(.2f)] public float attackDistance = 1.8f;
        [Min(0)] public float turnSpeed = 300;
        public Vector2 idleDuration = new Vector2(.8f, 2.2f);
        [Header("Attacks")]
        public Vector2 attackInterval = new Vector2(1.4f, 2.3f);
        [Range(0, 1)] public float slamChance = .25f;
        [Min(0)] public float slamCooldown = 9;
        [Min(0)] public float corpseLifetime = 3;

        public CharacterCombat Combat => combat ? combat : combat = GetComponent<CharacterCombat>();
        public BrainrotState State { get; private set; }
        public Vector3 HomePosition { get; private set; }
        public CharacterCombat Target => target;

        CharacterCombat combat, target;
        CharacterController controller;
        BrainrotKnockback knockback;
        Health health;
        Posture posture;
        Vector3 wanderDestination, lastWanderPosition;
        float nextDecision, nextAttack, nextSlam, idleUntil, nextWanderCheck, verticalVelocity;
        bool wasAttacking, homeAssigned, returning, wandering, levelApplied;

        void Awake()
        {
            CacheComponents();
            health.Died += OnDeath;
            if (!homeAssigned) HomePosition = transform.position;
        }

        void Start()
        {
            if (!levelApplied) ApplyLevel(level);
            ScheduleAttack();
            nextSlam = Time.time + slamCooldown;
            BeginIdle();
        }

        void CacheComponents()
        {
            if (!combat) combat = GetComponent<CharacterCombat>();
            if (!controller) controller = GetComponent<CharacterController>();
            if (!knockback) knockback = GetComponent<BrainrotKnockback>();
            if (!health) health = GetComponent<Health>();
            if (!posture) posture = GetComponent<Posture>();
        }

        // Initialization used by the zone after Instantiate. Shared weapon assets stay untouched.
        public void ApplyLevel(int value)
        {
            CacheComponents();
            level = Mathf.Max(1, value);
            float extra = level - 1f;
            bool fillHealth = !health.IsDead;
            health.SetMaximum(balance ? balance.HealthAt(level) : 42 + extra * 14 + extra * extra * .35f);
            posture.SetMaximum(balance ? balance.PostureAt(level) : 70 + extra * 1.5f);
            posture.brokenDuration = balance ? Mathf.Clamp(balance.brokenDuration, 1, 3) : 2;
            combat.outgoingDamageMultiplier = balance ? balance.DamageAt(level) : 1 + extra * .14f;
            combat.outgoingPostureMultiplier = balance ? balance.PostureDamageAt(level) : 1 + extra * .025f;
            combat.experienceReward = balance ? balance.ExperienceAt(level)
                : (int)System.Math.Min(int.MaxValue, 12L + (long)(level - 1) * 4);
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

        void Update()
        {
            if (health.IsDead) { State = BrainrotState.Dead; return; }
            if (!controller.enabled) return;
            if (wasAttacking && !combat.IsAttacking) ScheduleAttack();
            wasAttacking = combat.IsAttacking;

            Vector3 motion = Vector3.zero;
            if (posture.IsBroken) State = BrainrotState.PostureBroken;
            else if (combat.IsStaggered)
            {
                State = BrainrotState.Stagger;
                nextAttack = Mathf.Max(nextAttack, Time.time + .5f);
            }
            else if (combat.IsAttacking)
                State = combat.Phase == AttackPhase.Recovery ? BrainrotState.Recovery : BrainrotState.Attack;
            else
            {
                DecideTarget();
                if (returning) motion = TickReturn();
                else if (target) motion = TickChase();
                else motion = TickWander();
            }

            if (knockback && knockback.IsActive) motion = Vector3.zero;
            if (controller.isGrounded && verticalVelocity < 0) verticalVelocity = -2;
            verticalVelocity = Mathf.Max(-35, verticalVelocity - 25 * Time.deltaTime);
            Vector3 before = transform.position;
            controller.Move((motion + Vector3.up * verticalVelocity) * Time.deltaTime);
            Vector3 actual = transform.position - before; actual.y = 0;
            float actualSpeed = Time.deltaTime > 0 ? actual.magnitude / Time.deltaTime : 0;
            float animationSpeed = motion.sqrMagnitude < .001f || actualSpeed < .05f ? 0
                : State == BrainrotState.Chase ? 1 : .45f;
            combat.Animation.Locomotion(animationSpeed, controller.isGrounded, false);
        }

        void DecideTarget()
        {
            if (HorizontalDistanceSquared(transform.position, HomePosition) > leashRadius * leashRadius)
            { returning = true; target = null; }
            if (target && (!target.isActiveAndEnabled || target.Health.IsDead
                || HorizontalDistanceSquared(transform.position, target.transform.position) > loseTargetRadius * loseTargetRadius))
            { target = null; returning = true; }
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
        }

        Vector3 TickChase()
        {
            wandering = false;
            Vector3 delta = target.transform.position - transform.position; delta.y = 0;
            combat.Face(target.transform.position, turnSpeed);
            if (delta.sqrMagnitude > attackDistance * attackDistance)
            {
                State = BrainrotState.Chase;
                return delta.normalized * runSpeed;
            }
            State = BrainrotState.Recovery;
            if (Time.time >= nextAttack && !combat.hitDetection.Obstructed(combat, target))
            {
                bool slam = Time.time >= nextSlam && Random.value < slamChance;
                if (combat.TryAttack(slam))
                {
                    wasAttacking = true;
                    State = BrainrotState.Attack;
                    if (slam) nextSlam = Time.time + slamCooldown;
                }
                else ScheduleAttack();
            }
            return Vector3.zero;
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
            target = null;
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
            attackInterval.x = Mathf.Max(.4f, attackInterval.x);
            attackInterval.y = Mathf.Max(attackInterval.x, attackInterval.y);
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
