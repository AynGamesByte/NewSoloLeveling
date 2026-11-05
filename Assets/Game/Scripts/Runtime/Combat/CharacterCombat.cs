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
        [Min(0)] public float deflectReleaseToRearm = .18f;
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
        public AttackPhase Phase { get; private set; }
        public float AttackNormalizedTime { get; private set; }
        public float EffectiveAttackSpeed => weapon ? weapon.baseAttackSpeed * weapon.StrengthSpeed(Strength) * Mathf.Max(.05f, attackSpeedMultiplier) : 1;
        public bool IsAttacking => CurrentAttack != null;
        public int ComboIndex { get; private set; } = -1;
        public bool IsAirAttack { get; private set; }
        public bool IsHeavyAttack { get; private set; }
        public bool HasBufferedAttack => bufferPending;
        public bool IsDodging { get; private set; }
        public DodgeDirection CurrentDodgeDirection { get; private set; }
        public float DodgeNormalizedTime => IsDodging ? Mathf.Clamp01((Time.time - dodgeStarted) / dodgeDuration) : 0;
        public bool IsDodgeInvulnerable => IsDodging && DodgeNormalizedTime >= dodgeInvulnerableStart && DodgeNormalizedTime <= dodgeInvulnerableEnd;
        public bool IsStaggered => Time.time < staggerUntil;
        public bool CanAct => !Health.IsDead && !Posture.IsBroken && !IsStaggered;
        public bool IsGuarding => guardHeld && CanAct && !IsAttacking && !IsDodging;
        public bool DeflectReady => IsGuarding && Time.time <= deflectUntil;
        public float LastDeflectTime { get; private set; } = -100;
        public string LastResult { get; private set; } = "Ready";
        public string State => Health.IsDead ? "Dead / respawning" : Posture.IsBroken ? "POSTURE BROKEN" : IsStaggered ? "Stagger" : IsDodging ? "Dodge " + CurrentDodgeDirection : IsAttacking ? CurrentAttack.animatorState : DeflectReady ? "Deflect window" : IsGuarding ? "Guard" : "Ready";
        public float MovementScale => !CanAct || IsDodging ? 0 : IsAttacking ? (Phase == AttackPhase.Recovery ? .28f : .08f) : IsGuarding ? .4f : 1;
        bool guardHeld;
        float deflectUntil = -100, nextDeflect = -100, guardReleased = -100;
        float staggerUntil, reactionUntil, respawnAt, bufferUntil;
        bool bufferedHeavy, bufferPending;
        bool playedSwingSound;
        float previousNormalized;
        CharacterController controller;
        BrainrotKnockback recoil;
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
            spawnPosition = transform.position; spawnRotation = transform.rotation;
            Health.Died += OnDeath; Posture.Broken += OnBroken; Posture.Recovered += OnRecovered;
        }
        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); }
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
            if (IsAttacking) Animation.SetAttackSpeed(EffectiveAttackSpeed * CurrentAttack.playbackSpeed);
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
                float travelDodge = 1 - (1 - tDodge) * (1 - tDodge);
                controller.Move(dodgeDirection * ((travelDodge - dodgePreviousTravel) * dodgeDistance));
                dodgePreviousTravel = travelDodge;
                if (tDodge >= 1) { IsDodging = false; Animation.Resume(); }
                return;
            }
            if (!IsAttacking || !Animation.TryAttackTime(out float t)) return;
            AttackNormalizedTime = t;
            Phase = t < CurrentAttack.activeStart ? AttackPhase.Windup : t <= CurrentAttack.activeEnd ? AttackPhase.Active : AttackPhase.Recovery;
            float travel = (Mathf.InverseLerp(CurrentAttack.activeStart, CurrentAttack.activeEnd, t) - Mathf.InverseLerp(CurrentAttack.activeStart, CurrentAttack.activeEnd, previousNormalized)) * CurrentAttack.forwardTravel;
            if (travel > 0 && controller && (!recoil || !recoil.IsActive)) controller.Move(transform.forward * travel);
            // Intersect the traversed normalized interval, including a whole active window skipped by a slow frame.
            bool active = t >= CurrentAttack.activeStart && previousNormalized <= CurrentAttack.activeEnd;
            if (active)
            {
                if (!playedSwingSound)
                {
                    playedSwingSound = true;
                    if (CurrentAttack.areaRadius > 0) CombatFeedback.Slam(transform.position, CurrentAttack.areaRadius);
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
        public Vector3 AimPoint => transform.position + Vector3.up * 1.15f;
        public bool TryEquipWeapon(WeaponData selected, RuntimeAnimatorController controller)
        {
            if (!selected || !controller || !CanAct || IsAttacking || IsDodging) return false;
            bufferPending = false; guardHeld = false; deflectUntil = -100; reactionUntil = 0;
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
            if (CanAct && !IsAttacking && !IsDodging && Time.time >= nextDeflect && Time.time - guardReleased >= deflectReleaseToRearm)
            { deflectUntil = Time.time + deflectWindow; nextDeflect = Time.time + deflectCooldown; }
        }
        public bool TryAttack(bool heavy, bool airborne = false)
        {
            if (!CanAct || guardHeld || !weapon || IsDodging) return false;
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
        bool StartAttack(AttackDefinition attack, int comboIndex, bool heavy, bool airborne)
        {
            if (attack == null || !attack.clip) return false;
            hitDetection.EndSwing();
            CurrentAttack = attack; ComboIndex = comboIndex; IsHeavyAttack = heavy; IsAirAttack = airborne;
            bufferPending = false;
            deathblowTarget = airborne ? null : FindDeathblowTarget();
            if (deathblowTarget)
            {
                Vector3 direction = deathblowTarget.transform.position - transform.position; direction.y = 0;
                if (direction.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(direction);
            }
            previousNormalized = 0; AttackNormalizedTime = 0; Phase = AttackPhase.Windup; playedSwingSound = false;
            Posture.Pressure(); hitDetection.BeginSwing();
            Animation.StartAttack(CurrentAttack, EffectiveAttackSpeed);
            reactionUntil = 0;
            return true;
        }
        public void ClearAttackBuffer() { bufferPending = false; }
        public bool TryDodge(Vector3 worldDirection)
        {
            if (!CanAct || IsDodging || !weapon || weapon.dodge == null || !controller || !controller.isGrounded || Time.time < nextDodge) return false;
            if (IsAttacking && AttackNormalizedTime < CurrentAttack.comboAcceptFrom) return false;
            worldDirection.y = 0;
            if (worldDirection.sqrMagnitude < .001f) worldDirection = -transform.forward;
            worldDirection.Normalize();
            Vector3 local = transform.InverseTransformDirection(worldDirection);
            var direction = Mathf.Abs(local.x) > Mathf.Abs(local.z) ? (local.x < 0 ? DodgeDirection.Left : DodgeDirection.Right) :
                local.z < 0 ? DodgeDirection.Backward : DodgeDirection.Forward;
            var settings = weapon.dodge;
            if (!Animation.StartDodge(direction, settings.Clip(direction), settings.duration)) return false;
            CancelAttack(); bufferPending = false; guardHeld = false; deflectUntil = -100; reactionUntil = 0;
            IsDodging = true; CurrentDodgeDirection = direction; dodgeDirection = worldDirection;
            dodgeStarted = Time.time; dodgeDuration = Mathf.Max(.15f, settings.duration); dodgeDistance = settings.distance;
            dodgeInvulnerableStart = settings.invulnerableStart; dodgeInvulnerableEnd = settings.invulnerableEnd;
            dodgePreviousTravel = 0; nextDodge = Time.time + Mathf.Max(settings.duration, settings.cooldown);
            LastResult = "Dodge";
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
            if (IsDodgeInvulnerable) return HitResult.Ignored;
            Vector3 incoming = attacker.transform.position - transform.position; incoming.y = 0;
            bool frontal = Vector3.Dot(transform.forward, incoming.normalized) >= Mathf.Cos(weapon.guardHalfAngle * Mathf.Deg2Rad);
            if (IsGuarding && frontal)
            {
                if (DeflectReady)
                {
                    deflectUntil = -100; LastDeflectTime = Time.time; LastResult = "DEFLECT!";
                    float deflectDamage = weapon.deflectPostureDamage + attack.postureDamage * Mathf.Max(0, attacker.outgoingPostureMultiplier) * .25f;
                    attacker.Posture.Add(deflectDamage * (Stats ? Stats.DeflectPostureMultiplier : 1));
                    attacker.Interrupt(.3f, true);
                    attacker.Feel?.Parried(point); Feel?.Parried(point);
                    Animation.Reaction(true); reactionUntil = Time.time + .22f;
                    Posture.Pressure();
                    CombatFeedback.Emit(HitResult.Deflected, point, -incoming);
                    return HitResult.Deflected;
                }
                LastResult = "Blocked";
                ApplyHealthDamage(attack.healthDamage * attacker.WeaponDamageMultiplier * Mathf.Max(0, attacker.outgoingDamageMultiplier) * weapon.blockChipFraction, attacker);
                Posture.Add(attack.postureDamage * Mathf.Max(0, attacker.outgoingPostureMultiplier));
                CombatFeedback.Emit(HitResult.Blocked, point);
                return HitResult.Blocked;
            }
            bool critical = Posture.IsBroken && brokenDamageMultiplier > 1;
            bool wasBroken = Posture.IsBroken;
            float healthBefore = Health.Current;
            LastResult = critical ? "CRITICAL" : "Hit";
            ApplyHealthDamage(attack.healthDamage * attacker.WeaponDamageMultiplier * Mathf.Max(0, attacker.outgoingDamageMultiplier)
                * (Posture.IsBroken ? Mathf.Max(1, brokenDamageMultiplier) : 1), attacker);
            Posture.Add(attack.postureDamage * Mathf.Max(0, attacker.outgoingPostureMultiplier) * .7f);
            if (!Health.IsDead && !Posture.IsBroken && normalHitStaggerDuration > 0) Interrupt(normalHitStaggerDuration, false);
            float damage = healthBefore - Health.Current;
            bool heavy = attacker.IsHeavyAttack || attack == attacker.weapon.heavy;
            if (damage > 0) Feel?.Hit(attacker, point, heavy, critical);
            CombatFeedback.Damage(this, point, damage, critical, heavy, !wasBroken && Posture.IsBroken, attacker);
            return HitResult.Hit;
        }
        void ApplyHealthDamage(float amount, CharacterCombat source)
        {
            // Died is synchronous. Keep attribution only for this damage call, including deathblows.
            damageSource = source;
            try { Health.Damage(amount); }
            finally { damageSource = null; }
        }
        public void Interrupt(float duration, bool guardReaction)
        {
            if (Health.IsDead || Posture.IsBroken) return;
            CancelAttack(); IsDodging = false; bufferPending = false; staggerUntil = Time.time + duration;
            reactionUntil = Mathf.Max(staggerUntil, Time.time + .22f);
            Animation.Reaction(guardReaction);
        }
        void EndAttack() { CancelAttack(); Animation.Resume(); }
        void CancelAttack() { CurrentAttack = null; ComboIndex = -1; IsAirAttack = false; IsHeavyAttack = false; Phase = AttackPhase.None; deathblowTarget = null; hitDetection.EndSwing(); }
        void OnBroken()
        {
            CancelAttack(); IsDodging = false; bufferPending = false; guardHeld = false; deflectUntil = -100;
            Animation.Broken(); LastResult = "POSTURE BREAK"; CombatFeedback.PostureBreak(AimPoint);
            Feel?.Broken(AimPoint);
        }
        void OnRecovered() { staggerUntil = 0; reactionUntil = 0; Animation.Resume(); }
        void OnDeath()
        {
            CancelAttack(); IsDodging = false; bufferPending = false; guardHeld = false; deflectUntil = -100;
            respawnAt = Time.time + respawnDelay; Animation.Die();
            Feel?.Defeated(AimPoint, damageSource); CombatFeedback.Defeated(AimPoint, damageSource);
            if (damageSource && damageSource.team != team && experienceReward > 0)
                damageSource.Progression?.AddExperience(experienceReward);
        }
        public void Respawn()
        {
            Feel?.ResetFeedbacks();
            GetComponent<BrainrotKnockback>()?.ResetRecoil();
            CancelAttack(); IsDodging = false; airAttackSpent = false; nextDodge = 0; bufferPending = false; guardHeld = false; deflectUntil = -100;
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
        void OnValidate() { deflectCooldown = Mathf.Max(deflectCooldown, deflectWindow + .1f); }
    }
}
