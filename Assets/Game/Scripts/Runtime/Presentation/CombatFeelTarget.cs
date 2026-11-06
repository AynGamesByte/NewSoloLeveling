using MoreMountains.Feedbacks;
using UnityEngine;

namespace SoloLeveling.Combat
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(80)]
    public sealed class CombatFeelTarget : MonoBehaviour
    {
        public Transform impactPivot;
        public MMF_Player hitFeedback;
        public MMF_Player criticalFeedback;
        public MMF_Player parriedFeedback;
        public MMF_Player brokenFeedback;
        public MMF_Player deathFeedback;
        [Header("Cinematic visual reactions (opt in per enemy)")]
        public bool cinematicReactions;
        [Range(0, 50)] public float hitBend = 24;
        [Range(0, 60)] public float parryBend = 38;
        [Range(0, .3f)] public float visualRecoil = .14f;
        [Range(.1f, .5f)] public float reactionDuration = .24f;
        [Range(0, 6)] public float deathDistance = 2.4f;
        [Range(0, 3)] public float deathHeight = 1.2f;
        [Range(.2f, 1)] public float deathFlightDuration = .55f;
        [Range(0, .15f)] public float deathHold = .055f;
        [Range(.08f, .4f)] public float deathShrinkDuration = .18f;
        public LayerMask environmentMask = 1 << 10;
        CharacterCombat combat;
        BrainrotKnockback knockback;
        MMF_Player activeFeedback;
        float protectVisualUntil;
        Vector3 initialPosition, initialScale, bendDirection, deathStart, deathEnd, deathAxis, landingPoint;
        Quaternion initialRotation, deathRotation, landingRotation;
        float reactionStarted, bendAngle, bendDistance, deathIntensity;
        bool poseCaptured, bending, flying, landed, stretching;
        bool wallImpactPending;
        Vector3 wallPoint, wallNormal;

        void Awake()
        {
            combat = GetComponent<CharacterCombat>(); knockback = GetComponent<BrainrotKnockback>();
            CapturePose();
        }

        void CapturePose()
        {
            if (poseCaptured || !impactPivot) return;
            initialPosition = impactPivot.localPosition;
            initialRotation = impactPivot.localRotation;
            initialScale = impactPivot.localScale;
            poseCaptured = true;
        }

        public void Hit(CharacterCombat attacker, Vector3 point, bool heavy, bool critical)
        {
            if (!combat || combat.Health.IsDead || combat.HasAttackArmor) return;
            if (knockback && attacker)
            {
                Vector3 away = transform.position - attacker.transform.position; away.y = 0;
                if (away.sqrMagnitude < .0001f) away = attacker.transform.forward;
                knockback.Kick(away, (heavy || critical ? 1.5f : 1) * combat.LastHitDisplacementScale, combat.LastHitStopsMovement);
            }
            if (Time.unscaledTime < protectVisualUntil) return;
            Play(critical || heavy ? criticalFeedback : hitFeedback, point);
            Bend(attacker ? transform.position - attacker.transform.position : -transform.forward,
                hitBend * (heavy || critical ? 1.3f : 1));
        }

        public void Parried(Vector3 point)
        {
            if (!combat || combat.Health.IsDead || combat.Posture.IsBroken || Time.unscaledTime < protectVisualUntil) return;
            Play(parriedFeedback, point);
            Bend(transform.position - point, parryBend);
        }

        public void Broken(Vector3 point)
        {
            Play(brokenFeedback, point);
            protectVisualUntil = Time.unscaledTime + .15f;
            Bend(-transform.forward, parryBend);
        }

        public void Defeated(Vector3 point, CharacterCombat attacker = null)
        {
            Play(deathFeedback, point);
            if (!cinematicReactions || !impactPivot || !isActiveAndEnabled) return;
            CapturePose();
            bending = false; flying = true; landed = stretching = false;
            reactionStarted = Time.unscaledTime;
            deathIntensity = Mathf.Clamp(CombatFeedback.VisualReactionScale, .5f, 2.2f);
            Vector3 away = attacker ? transform.position - attacker.transform.position : -transform.forward;
            away.y = 0;
            away = away.sqrMagnitude > .0001f ? away.normalized : -transform.forward;
            deathStart = impactPivot.position;
            deathRotation = impactPivot.rotation;
            landingRotation = Quaternion.Euler(0, transform.eulerAngles.y + 35, 0) * initialRotation;
            deathAxis = Vector3.Cross(Vector3.up, away).normalized;
            float travel = Mathf.Min(6, deathDistance * deathIntensity);
            wallImpactPending = false;
            // The launch only moves the model. Existing collision, AI and damage remain at the root.
            if (travel > 0 && Physics.SphereCast(deathStart, .3f, away, out var wall, travel,
                environmentMask, QueryTriggerInteraction.Ignore))
            {
                travel = Mathf.Max(0, wall.distance - .35f);
                wallPoint = wall.point; wallNormal = wall.normal; wallImpactPending = true;
            }
            deathEnd = deathStart + away * travel;
            float pivotHeight = Mathf.Clamp(deathStart.y - transform.position.y, .2f, 2.5f);
            Vector3 groundOrigin = deathEnd + Vector3.up * 2;
            if (Physics.Raycast(groundOrigin, Vector3.down, out var ground, 4 + pivotHeight,
                environmentMask, QueryTriggerInteraction.Ignore))
            {
                landingPoint = ground.point;
                deathEnd.y = ground.point.y + pivotHeight;
            }
            else
            {
                // Do not fling visual corpses off an unsupported edge.
                deathEnd = deathStart;
                landingPoint = transform.position;
            }
        }

        void Bend(Vector3 worldDirection, float angle)
        {
            if (!cinematicReactions || !impactPivot || flying) return;
            CapturePose();
            worldDirection.y = 0;
            if (worldDirection.sqrMagnitude < .0001f) worldDirection = -transform.forward;
            bendDirection = impactPivot.parent.InverseTransformDirection(worldDirection.normalized);
            float intensity = Mathf.Clamp(CombatFeedback.VisualReactionScale, .5f, 1.8f);
            bendAngle = Mathf.Min(50, angle * intensity);
            bendDistance = Mathf.Min(.3f, visualRecoil * intensity);
            reactionStarted = Time.unscaledTime;
            bending = true;
        }

        void LateUpdate()
        {
            if (!impactPivot || !cinematicReactions) return;
            float elapsed = Time.unscaledTime - reactionStarted;
            if (flying)
            {
                float t = Mathf.Clamp01((elapsed - deathHold) / Mathf.Max(.01f, deathFlightDuration));
                float travel = 1 - (1 - t) * (1 - t);
                Vector3 position = Vector3.Lerp(deathStart, deathEnd, travel);
                position.y += 4 * t * (1 - t) * Mathf.Min(3, deathHeight * deathIntensity);
                Quaternion rotation = Quaternion.AngleAxis(360 * t, deathAxis) * Quaternion.Slerp(deathRotation, landingRotation, t);
                impactPivot.SetPositionAndRotation(position, rotation);
                if (wallImpactPending && t >= .85f)
                {
                    wallImpactPending = false;
                    CombatFeedback.WallImpact(wallPoint, wallNormal);
                }
                if (t > .45f && t < 1)
                {
                    if (!stretching) { RestoreActive(); stretching = true; }
                    float stretch = 1 + .35f * deathIntensity * Mathf.Sin(Mathf.InverseLerp(.45f, 1, t) * Mathf.PI);
                    float width = 1 / Mathf.Sqrt(stretch);
                    impactPivot.localScale = Vector3.Scale(initialScale, new Vector3(width, stretch, width));
                }
                if (t < 1) return;
                if (!landed)
                {
                    // Native Feel owns scale during contact/flight; retire it before the final shrink.
                    RestoreActive();
                    landed = true;
                    CombatFeedback.DeathLanding(landingPoint);
                }
                float fade = Mathf.Clamp01((elapsed - deathHold - deathFlightDuration - .045f) / Mathf.Max(.01f, deathShrinkDuration));
                impactPivot.localScale = initialScale * (1 - fade * fade);
                return;
            }
            if (!bending) return;
            float u = Mathf.Clamp01(elapsed / Mathf.Max(.01f, reactionDuration));
            float recoil = Mathf.Cos(u * Mathf.PI * 2) * Mathf.Exp(-3 * u) * (1 - u);
            Vector3 axis = Vector3.Cross(Vector3.up, bendDirection).normalized;
            impactPivot.localPosition = initialPosition + bendDirection * (bendDistance * recoil);
            impactPivot.localRotation = Quaternion.AngleAxis(bendAngle * recoil, axis) * initialRotation;
            if (u >= 1) { bending = false; RestorePose(false); }
        }

        void Play(MMF_Player feedback, Vector3 point)
        {
            if (!feedback || !isActiveAndEnabled) return;
            CapturePose();
            RestoreActive();
            activeFeedback = feedback;
            // Presets encode their own strength. Passing raw damage here would inflate
            // a level-40 enemy's deformation and flash far beyond useful values.
            feedback.PlayFeedbacks(point, 1);
        }

        void RestoreActive()
        {
            if (activeFeedback)
            {
                activeFeedback.StopFeedbacks();
                activeFeedback.RestoreInitialValues();
                activeFeedback = null;
            }
            if (impactPivot && poseCaptured) impactPivot.localScale = initialScale;
        }

        void RestorePose(bool scale)
        {
            if (!impactPivot || !poseCaptured) return;
            impactPivot.localPosition = initialPosition;
            impactPivot.localRotation = initialRotation;
            if (scale) impactPivot.localScale = initialScale;
        }

        public void ResetFeedbacks()
        {
            RestoreActive(); protectVisualUntil = 0;
            bending = flying = landed = stretching = false;
            wallImpactPending = false;
            RestorePose(true);
            if (knockback) knockback.ResetRecoil();
        }

        void OnDisable() => ResetFeedbacks();
    }
}
