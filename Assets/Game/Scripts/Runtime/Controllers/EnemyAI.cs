using UnityEngine;

namespace SoloLeveling.Combat
{
    public enum EnemyState { Idle, Chase, Attack, Recovery, Stagger, PostureBroken, Dead }
    [RequireComponent(typeof(CharacterController), typeof(CharacterCombat))]
    public sealed class EnemyAI : MonoBehaviour
    {
        public CharacterCombat target;
        public float detectionRadius = 13;
        public float moveSpeed = 2.3f;
        public float attackDistance = 1.85f;
        public float turnSpeed = 330;
        public Vector2 attackInterval = new Vector2(1.3f, 2.1f);
        [Range(.2f, 2)] public float aggression = 1;
        [Range(0, 1)] public float heavyAttackChance = .35f;
        [Range(0, 1)] public float guardChance = .15f;
        public EnemyState State { get; private set; }
        CharacterCombat combat;
        CharacterController controller;
        float nextAttack, verticalVelocity, guardUntil;
        bool wasAttacking;
        bool wasDead;
        void Awake() { combat = GetComponent<CharacterCombat>(); controller = GetComponent<CharacterController>(); }
        void Start() => ScheduleAttack();
        void ScheduleAttack() => nextAttack = Time.time + Random.Range(attackInterval.x, attackInterval.y) / Mathf.Max(.2f, aggression);
        void Update()
        {
            Vector3 motion = Vector3.zero;
            combat.SetGuard(Time.time < guardUntil);
            if (wasDead && !combat.Health.IsDead) { ScheduleAttack(); guardUntil = 0; }
            wasDead = combat.Health.IsDead;
            if (combat.Health.IsDead) State = EnemyState.Dead;
            else if (combat.Posture.IsBroken) State = EnemyState.PostureBroken;
            else if (combat.IsStaggered) { State = EnemyState.Stagger; nextAttack = Mathf.Max(nextAttack, Time.time + .8f); }
            else if (combat.IsAttacking) State = combat.Phase == AttackPhase.Recovery ? EnemyState.Recovery : EnemyState.Attack;
            else if (!target || target.Health.IsDead || Vector3.Distance(transform.position, target.transform.position) > detectionRadius) State = EnemyState.Idle;
            else
            {
                combat.Face(target.transform.position, turnSpeed);
                Vector3 delta = target.transform.position - transform.position; delta.y = 0;
                if (delta.magnitude > attackDistance)
                { State = EnemyState.Chase; motion = delta.normalized * moveSpeed * combat.MovementScale; }
                else
                {
                    State = EnemyState.Recovery;
                    if (Time.time >= nextAttack && !combat.hitDetection.Obstructed(combat, target))
                    {
                        combat.SetGuard(false); guardUntil = 0;
                        combat.TryAttack(Random.value < heavyAttackChance); ScheduleAttack();
                    }
                }
            }
            if (wasAttacking && !combat.IsAttacking)
            {
                ScheduleAttack();
                if (combat.CanAct && Random.value < guardChance) guardUntil = Time.time + .65f;
            }
            wasAttacking = combat.IsAttacking;
            if (controller.isGrounded && verticalVelocity < 0) verticalVelocity = -2;
            verticalVelocity -= 25 * Time.deltaTime;
            controller.Move((motion + Vector3.up * verticalVelocity) * Time.deltaTime);
            combat.Animation.Locomotion(motion.magnitude / 5.8f, controller.isGrounded, combat.IsGuarding);
        }
        void OnValidate() { attackInterval.x = Mathf.Max(.4f, attackInterval.x); attackInterval.y = Mathf.Max(attackInterval.x, attackInterval.y); }
    }
}
