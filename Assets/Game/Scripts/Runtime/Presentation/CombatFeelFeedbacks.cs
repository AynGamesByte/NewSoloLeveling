using System;
using MoreMountains.Feedbacks;
using UnityEngine;

namespace SoloLeveling.Combat
{
    // This installed Feel version omits Serializable on concrete feedbacks. Keep its native
    // implementations while making our prefab-managed references explicit for Unity 6.
    [Serializable, FeedbackPath("Combat/Body Squash")]
    public sealed class CombatFeelSquash : MMF_SquashAndStretch { }

    [Serializable, FeedbackPath("Combat/Material Flash")]
    public sealed class CombatFeelFlash : MMF_Flicker
    {
        // Native MPBs/coroutine caches do not survive Editor script reloads, while
        // Feel's serialized initialized state can. Rebuild only the lost cache.
        bool EnsureCache()
        {
            if (!Owner || !BoundRenderer) return false;
            if (_propertyBlock == null || _coroutines == null || _extraCoroutines == null)
                base.CustomInitialization(Owner);
            return true;
        }
        protected override void CustomReset() { if (EnsureCache()) base.CustomReset(); }
        protected override void CustomPlayFeedback(Vector3 position, float feedbacksIntensity = 1)
        { if (EnsureCache()) base.CustomPlayFeedback(position, feedbacksIntensity); }
        protected override void CustomStopFeedback(Vector3 position, float feedbacksIntensity = 1)
        { if (EnsureCache()) base.CustomStopFeedback(position, feedbacksIntensity); }
        protected override void CustomRestoreInitialValues()
        { if (EnsureCache()) base.CustomRestoreInitialValues(); }
    }

    [Serializable, FeedbackPath("Combat/Pooled Sound")]
    public sealed class CombatFeelSound : MMF_Sound { }

    [Serializable, FeedbackPath("Combat/Impact Particles")]
    public sealed class CombatFeelParticles : MMF_Particles { }

    // Adapt Feel to the existing camera and single time-scale owner instead of introducing
    // a second camera shaker or MMTimeManager competing with the current combat.
    [Serializable, FeedbackPath("Combat/Camera and Hit Stop")]
    public sealed class CombatFeelImpact : MMF_Feedback
    {
        [Min(0)] public float cameraShake = .03f;
        [Range(0, .12f)] public float hitStop = .025f;
        protected override void CustomPlayFeedback(Vector3 position, float feedbacksIntensity = 1)
        {
            if (Active) CombatFeedback.ImpactAt(position, cameraShake, hitStop);
        }
    }
}
