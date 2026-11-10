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
        [Tooltip("Extra horizontal length in the weapon's strike direction. Contact width and vertical span stay unchanged.")]
        [Min(0)] public float tipExtension;
        public float ContactRadius => Mathf.Max(.02f, bladeRadius) + Mathf.Max(0, contactPadding);
        public LayerMask targetMask = 1 << 9;
        public LayerMask environmentMask = 1 << 10;
        readonly HashSet<CharacterCombat> hit = new HashSet<CharacterCombat>();
        readonly Collider[] overlaps = new Collider[24];
        Vector3 previousBase, previousTip;
        Vector3 previousSecondaryBase, previousSecondaryTip;
        bool swinging, groundWaveSampled;
        int contactWindow = -1;
        Vector3 previousActorPosition;
        public bool SwingConnected { get; private set; }
        public int ContactCount { get; private set; }
        Vector3 lastVisualMotion;
        CharacterCombat cachedOwner;
        void Awake() => cachedOwner = GetComponent<CharacterCombat>();
        static Vector3 ContactBase(CharacterCombat owner, Vector3 point)
        {
            if (owner && owner.IsBrainrot) point.y = Mathf.Max(point.y, owner.transform.position.y + .12f);
            return point;
        }
        static Vector3 GroundedTip(CharacterCombat owner, Vector3 start, Vector3 tip)
        {
            float scale = owner ? owner.StrikeFootprintScale : 1;
            return ContactBase(owner, new Vector3(start.x + (tip.x - start.x) * scale, tip.y, start.z + (tip.z - start.z) * scale));
        }
        struct ContactBox
        {
            public Vector3 center, half;
            public Quaternion rotation;
        }
        public void ExtendedBox(Vector3 start, Vector3 tip, out Vector3 center, out Vector3 half, out Quaternion rotation)
        {
            Vector3 direction = transform.forward; direction.y = 0;
            if (direction.sqrMagnitude < .00001f) direction = Vector3.forward;
            direction.Normalize();
            rotation = Quaternion.LookRotation(direction, Vector3.up);
            Vector3 localSpan = Quaternion.Inverse(rotation) * (tip - start);
            float extra = Mathf.Max(0, tipExtension), radius = ContactRadius;
            // Keep the old contact bounds across and above the strike; extrude
            // only their forward extent, including reverse grips and fists.
            center = (start + tip) * .5f + direction * (extra * .5f);
            half = new Vector3(Mathf.Abs(localSpan.x) * .5f + radius, Mathf.Abs(localSpan.y) * .5f + radius,
                Mathf.Abs(localSpan.z) * .5f + radius + extra * .5f);
        }
        ContactBox Box(Vector3 start, Vector3 tip)
        {
            ExtendedBox(start, tip, out var center, out var half, out var rotation);
            return new ContactBox { center = center, half = half, rotation = rotation };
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
            hit.Clear(); swinging = true; groundWaveSampled = false; previousBase = ContactBase(cachedOwner, bladeBase.position);
            SwingConnected = false; ContactCount = 0; contactWindow = -1; previousActorPosition = transform.position;
            previousTip = GroundedTip(cachedOwner, previousBase, bladeTip.position);
            lastVisualMotion = Vector3.zero;
            if (trail) { trail.Clear(); trail.emitting = false; }
            if (secondaryBase && secondaryTip) { previousSecondaryBase = ContactBase(cachedOwner, secondaryBase.position); previousSecondaryTip = GroundedTip(cachedOwner, previousSecondaryBase, secondaryTip.position); }
            if (secondaryTrail) { secondaryTrail.Clear(); secondaryTrail.emitting = false; }
        }
        public void EndSwing() { swinging = false; if (trail) trail.emitting = false; if (secondaryTrail) secondaryTrail.emitting = false; }
        public void BeginContactWindow(int index)
        {
            if (contactWindow == index) return;
            contactWindow = index; hit.Clear(); groundWaveSampled = false;
        }
        public bool Obstructed(CharacterCombat owner, CharacterCombat target) => Physics.Linecast(owner.AimPoint, target.AimPoint, environmentMask, QueryTriggerInteraction.Ignore);
        public void Sample(CharacterCombat owner, bool active, float sweepFrom = 0, float sweepTo = 1, bool commitPose = true)
        {
            if (!swinging) return;
            Vector3 currentBase = ContactBase(owner, bladeBase.position), currentTip = GroundedTip(owner, currentBase, bladeTip.position);
            Vector3 currentSecondaryTip = secondaryBase && secondaryTip ? GroundedTip(owner, secondaryBase.position, secondaryTip.position) : Vector3.zero;
            lastVisualMotion = currentTip - previousTip;
            if (trail) trail.emitting = active;
            if (secondaryTrail) secondaryTrail.emitting = active;
            if (active)
            {
                if (owner.CurrentAttack.areaRadius > 0)
                {
                    if (owner.CurrentAttack.groundWaveHeight <= 0 || !groundWaveSampled)
                    {
                        groundWaveSampled = true;
                        Vector3 center = owner.transform.position + Vector3.up * .5f;
                        if (owner.CurrentAttack.groundWaveHeight > 0)
                            Resolve(owner, Physics.OverlapSphereNonAlloc(center, owner.CurrentAreaRadius, overlaps, targetMask,
                                QueryTriggerInteraction.Ignore), center, center);
                        else
                        {
                            // Sweep the actual actor displacement as well as the
                            // visual contact: a fast rush must not tunnel through
                            // a defender between rendered frames.
                            Vector3 from = Vector3.Lerp(previousActorPosition, owner.transform.position, sweepFrom) + Vector3.up * .5f;
                            Vector3 to = Vector3.Lerp(previousActorPosition, owner.transform.position, sweepTo) + Vector3.up * .5f;
                            Resolve(owner, Physics.OverlapCapsuleNonAlloc(from, to, owner.CurrentAreaRadius, overlaps, targetMask,
                                QueryTriggerInteraction.Ignore), from, to);
                        }
                    }
                }
                else
                {
                    // Clip the sampled motion to this frame's intersection with the active window.
                    // Windup and recovery poses must never extend the damaging arc.
                    Sweep(owner, Vector3.Lerp(previousBase, currentBase, sweepFrom), Vector3.Lerp(previousTip, currentTip, sweepFrom),
                        Vector3.Lerp(previousBase, currentBase, sweepTo), Vector3.Lerp(previousTip, currentTip, sweepTo));
                    if (secondaryBase && secondaryTip)
                        Sweep(owner, Vector3.Lerp(previousSecondaryBase, ContactBase(owner, secondaryBase.position), sweepFrom), Vector3.Lerp(previousSecondaryTip, currentSecondaryTip, sweepFrom),
                            Vector3.Lerp(previousSecondaryBase, ContactBase(owner, secondaryBase.position), sweepTo), Vector3.Lerp(previousSecondaryTip, currentSecondaryTip, sweepTo));
                }
            }
            if (commitPose) CommitPose(active);
        }
        public void CommitPose(bool active)
        {
            if (!swinging) return;
            previousBase = ContactBase(cachedOwner, bladeBase.position); previousTip = GroundedTip(cachedOwner, previousBase, bladeTip.position);
            previousActorPosition = transform.position;
            if (secondaryBase && secondaryTip)
            { previousSecondaryBase = ContactBase(cachedOwner, secondaryBase.position); previousSecondaryTip = GroundedTip(cachedOwner, previousSecondaryBase, secondaryTip.position); }
            if (trail) trail.emitting = active;
            if (secondaryTrail) secondaryTrail.emitting = active;
        }
        void Sweep(CharacterCombat owner, Vector3 fromBase, Vector3 fromTip, Vector3 toBase, Vector3 toTip)
        {
            float radius = ContactRadius;
            float travel = Mathf.Max(Vector3.Distance(fromBase, toBase), Vector3.Distance(fromTip, toTip));
            if (tipExtension > 0)
            {
                var from = Box(fromBase, fromTip); var to = Box(toBase, toTip);
                Vector3 fromAxis = from.rotation * Vector3.forward * from.half.z, toAxis = to.rotation * Vector3.forward * to.half.z;
                travel = Mathf.Max(travel, Mathf.Max(Vector3.Distance(from.center + fromAxis, to.center + toAxis),
                    Vector3.Distance(from.center - fromAxis, to.center - toAxis)));
            }
            int samples = Mathf.Clamp(Mathf.CeilToInt(travel / (radius * .65f)), 1, 48);
            for (int i = 0; i <= samples && owner.IsAttacking; i++)
            {
                float t = i / (float)samples;
                Vector3 start = Vector3.Lerp(fromBase, toBase, t);
                Vector3 tip = Vector3.Lerp(fromTip, toTip, t);
                if (tipExtension > 0)
                {
                    var box = Box(start, tip);
                    Resolve(owner, Physics.OverlapBoxNonAlloc(box.center, box.half, overlaps, box.rotation, targetMask,
                        QueryTriggerInteraction.Ignore), start, tip, box);
                }
                else Resolve(owner, Physics.OverlapCapsuleNonAlloc(start, tip, radius, overlaps, targetMask, QueryTriggerInteraction.Ignore), start, tip);
            }
        }
        void Resolve(CharacterCombat owner, int count, Vector3 start, Vector3 tip, ContactBox? extended = null)
        {
            for (int i = 0; i < count && owner.IsAttacking; i++)
            {
                var target = overlaps[i].GetComponentInParent<CharacterCombat>();
                if (!target || target == owner || target.team == owner.team || target.Health.IsDead || hit.Contains(target) || Obstructed(owner, target)) continue;
                if (owner.CurrentAttack.groundWaveHeight > 0 && owner.CurrentAttack.areaRadius > 0)
                {
                    Vector3 planar = target.transform.position - owner.transform.position; planar.y = 0;
                    // The visible boundary is authoritative, and the shock is one instant
                    // at landing: clearing it once must not cause a delayed hit on descent.
                    if (planar.sqrMagnitude > owner.CurrentAreaRadius * owner.CurrentAreaRadius ||
                        overlaps[i].bounds.min.y > owner.transform.position.y + owner.CurrentAttack.groundWaveHeight) continue;
                }
                Vector3 segment = tip - start;
                float along = segment.sqrMagnitude > .00001f ? Mathf.Clamp01(Vector3.Dot(overlaps[i].bounds.center - start, segment) / segment.sqrMagnitude) : 0;
                Vector3 point = start + segment * along;
                if (extended.HasValue)
                {
                    var box = extended.Value;
                    Vector3 local = Quaternion.Inverse(box.rotation) * (overlaps[i].bounds.center - box.center);
                    local = new Vector3(Mathf.Clamp(local.x, -box.half.x, box.half.x), Mathf.Clamp(local.y, -box.half.y, box.half.y),
                        Mathf.Clamp(local.z, -box.half.z, box.half.z));
                    point = box.center + box.rotation * local;
                }
                Vector3 contact = overlaps[i].ClosestPoint(point);
                if (extended.HasValue && Physics.Linecast(start, contact, environmentMask, QueryTriggerInteraction.Ignore)) continue;
                hit.Add(target);
                var previousFeedbackSource = CombatFeedback.BeginContact(owner);
                try
                {
                    var result = target.ReceiveHit(owner, owner.CurrentAttack, contact);
                    if (result != HitResult.Ignored) { SwingConnected = true; ContactCount++; }
                }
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
            Gizmos.color = new Color(1, .6f, .1f, .8f);
            Gizmos.DrawLine(start.position, end.position);
            Gizmos.DrawWireSphere(start.position, ContactRadius);
            Gizmos.DrawWireSphere(end.position, ContactRadius);
            if (tipExtension <= 0) return;
            Gizmos.color = new Color(.1f, .65f, 1, .9f);
            ExtendedBox(start.position, end.position, out var center, out var half, out var rotation);
            Matrix4x4 before = Gizmos.matrix;
            Gizmos.matrix = Matrix4x4.TRS(center, rotation, Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, half * 2); Gizmos.matrix = before;
        }
    }
}
