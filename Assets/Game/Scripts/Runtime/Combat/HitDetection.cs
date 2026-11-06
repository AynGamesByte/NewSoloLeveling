using System.Collections.Generic;
using UnityEngine;

namespace SoloLeveling.Combat
{
    public sealed class HitDetection : MonoBehaviour
    {
        public Transform bladeBase;
        public Transform bladeTip;
        public TrailRenderer trail;
        public Transform secondaryBase, secondaryTip;
        public TrailRenderer secondaryTrail;
        [Tooltip("World-space contact radius around the weapon's Blade Base / Blade Tip markers.")]
        [Min(.02f)] public float bladeRadius = .16f;
        [Tooltip("Small world-space allowance around the weapon, including its shaft/hilt.")]
        [Min(0)] public float contactPadding = .04f;
        public float ContactRadius => Mathf.Max(.02f, bladeRadius) + Mathf.Max(0, contactPadding);
        public LayerMask targetMask = 1 << 9;
        public LayerMask environmentMask = 1 << 10;
        readonly HashSet<CharacterCombat> hit = new HashSet<CharacterCombat>();
        readonly Collider[] overlaps = new Collider[24];
        Vector3 previousBase, previousTip;
        Vector3 previousSecondaryBase, previousSecondaryTip;
        bool swinging;
        Vector3 lastVisualMotion;
        CharacterCombat cachedOwner;
        void Awake() => cachedOwner = GetComponent<CharacterCombat>();
        static Vector3 GroundedTip(CharacterCombat owner, Vector3 start, Vector3 tip)
        {
            float scale = owner ? owner.StrikeFootprintScale : 1;
            return new Vector3(start.x + (tip.x - start.x) * scale, tip.y, start.z + (tip.z - start.z) * scale);
        }
        // Presentation reads the previous sampled pose; contact sampling remains unchanged.
        public Vector3 VisualBladeMotion
        {
            get
            {
                Vector3 motion = bladeTip && bladeBase ? GroundedTip(cachedOwner, bladeBase.position, bladeTip.position) - previousTip : Vector3.zero;
                return motion.sqrMagnitude > .000001f ? motion : lastVisualMotion;
            }
        }
        public void BeginSwing()
        {
            hit.Clear(); swinging = true; previousBase = bladeBase.position; previousTip = GroundedTip(cachedOwner, previousBase, bladeTip.position);
            lastVisualMotion = Vector3.zero;
            if (trail) { trail.Clear(); trail.emitting = false; }
            if (secondaryBase && secondaryTip) { previousSecondaryBase = secondaryBase.position; previousSecondaryTip = secondaryTip.position; }
            if (secondaryTrail) { secondaryTrail.Clear(); secondaryTrail.emitting = false; }
        }
        public void EndSwing() { swinging = false; if (trail) trail.emitting = false; if (secondaryTrail) secondaryTrail.emitting = false; }
        public bool Obstructed(CharacterCombat owner, CharacterCombat target) => Physics.Linecast(owner.AimPoint, target.AimPoint, environmentMask, QueryTriggerInteraction.Ignore);
        public void Sample(CharacterCombat owner, bool active, float sweepFrom = 0, float sweepTo = 1)
        {
            if (!swinging) return;
            Vector3 currentBase = bladeBase.position, currentTip = GroundedTip(owner, bladeBase.position, bladeTip.position);
            lastVisualMotion = currentTip - previousTip;
            if (trail) trail.emitting = active;
            if (secondaryTrail) secondaryTrail.emitting = active;
            if (active)
            {
                if (owner.CurrentAttack.areaRadius > 0)
                {
                    Vector3 center = owner.transform.position + Vector3.up * .5f;
                    Resolve(owner, Physics.OverlapSphereNonAlloc(center, owner.CurrentAreaRadius, overlaps, targetMask,
                        QueryTriggerInteraction.Ignore), center, center);
                }
                else
                {
                    // Clip the sampled motion to this frame's intersection with the active window.
                    // Windup and recovery poses must never extend the damaging arc.
                    Sweep(owner, Vector3.Lerp(previousBase, currentBase, sweepFrom), Vector3.Lerp(previousTip, currentTip, sweepFrom),
                        Vector3.Lerp(previousBase, currentBase, sweepTo), Vector3.Lerp(previousTip, currentTip, sweepTo));
                    if (secondaryBase && secondaryTip)
                        Sweep(owner, Vector3.Lerp(previousSecondaryBase, secondaryBase.position, sweepFrom), Vector3.Lerp(previousSecondaryTip, secondaryTip.position, sweepFrom),
                            Vector3.Lerp(previousSecondaryBase, secondaryBase.position, sweepTo), Vector3.Lerp(previousSecondaryTip, secondaryTip.position, sweepTo));
                }
            }
            previousBase = currentBase; previousTip = currentTip;
            if (secondaryBase && secondaryTip) { previousSecondaryBase = secondaryBase.position; previousSecondaryTip = secondaryTip.position; }
        }
        void Sweep(CharacterCombat owner, Vector3 fromBase, Vector3 fromTip, Vector3 toBase, Vector3 toTip)
        {
            float radius = ContactRadius;
            int samples = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(Vector3.Distance(fromBase, toBase), Vector3.Distance(fromTip, toTip)) / (radius * .65f)), 1, 48);
            for (int i = 0; i <= samples && owner.IsAttacking; i++)
            {
                float t = i / (float)samples;
                Vector3 start = Vector3.Lerp(fromBase, toBase, t);
                Vector3 tip = Vector3.Lerp(fromTip, toTip, t);
                Resolve(owner, Physics.OverlapCapsuleNonAlloc(start, tip, radius, overlaps, targetMask, QueryTriggerInteraction.Ignore), start, tip);
            }
        }
        void Resolve(CharacterCombat owner, int count, Vector3 start, Vector3 tip)
        {
            for (int i = 0; i < count && owner.IsAttacking; i++)
            {
                var target = overlaps[i].GetComponentInParent<CharacterCombat>();
                if (!target || target == owner || target.team == owner.team || target.Health.IsDead || hit.Contains(target) || Obstructed(owner, target)) continue;
                hit.Add(target);
                Vector3 segment = tip - start;
                float along = segment.sqrMagnitude > .00001f ? Mathf.Clamp01(Vector3.Dot(overlaps[i].bounds.center - start, segment) / segment.sqrMagnitude) : 0;
                Vector3 contact = overlaps[i].ClosestPoint(start + segment * along);
                var previousFeedbackSource = CombatFeedback.BeginContact(owner);
                try { target.ReceiveHit(owner, owner.CurrentAttack, contact); }
                finally { CombatFeedback.EndContact(previousFeedbackSource); }
            }
        }
        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1, .6f, .1f, .8f);
            DrawContact(bladeBase, bladeTip);
            DrawContact(secondaryBase, secondaryTip);
        }
        void DrawContact(Transform start, Transform end)
        {
            if (!start || !end) return;
            Gizmos.DrawLine(start.position, end.position);
            Gizmos.DrawWireSphere(start.position, ContactRadius);
            Gizmos.DrawWireSphere(end.position, ContactRadius);
        }
    }
}
