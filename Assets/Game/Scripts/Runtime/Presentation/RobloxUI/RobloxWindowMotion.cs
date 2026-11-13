using UnityEngine;

namespace SoloLeveling.Combat
{
    // Presentation only: the existing progression controller retains open/close and input ownership.
    [DisallowMultipleComponent]
    [AddComponentMenu("UI/Roblox/Window Motion")]
    public sealed class RobloxWindowMotion : MonoBehaviour
    {
        public RectTransform target;
        public CanvasGroup group;
        [Range(.1f, .5f)] public float duration = .22f;
        [Range(.8f, 1)] public float initialScale = .94f;

        RectTransform capturedTarget;
        CanvasGroup capturedGroup;
        Vector3 baseScale;
        float baseAlpha = 1, elapsed;
        bool playing;

        void Awake() => Capture();

        void OnEnable()
        {
            Capture();
            elapsed = 0;
            playing = true;
            if (target) target.localScale = baseScale * initialScale;
            if (group) group.alpha = 0;
        }

        void OnDisable() { playing = false; Restore(); }

        void Capture()
        {
            if (target && capturedTarget != target)
            {
                capturedTarget = target;
                baseScale = target.localScale;
            }
            if (group && capturedGroup != group)
            {
                capturedGroup = group;
                baseAlpha = group.alpha;
            }
        }

        void Restore()
        {
            if (capturedTarget) capturedTarget.localScale = baseScale;
            if (capturedGroup) capturedGroup.alpha = baseAlpha;
        }

        void Update()
        {
            if (!playing) return;
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(.1f, duration));
            float shifted = t - 1;
            float pop = 1 + 2.25f * shifted * shifted * shifted + 1.25f * shifted * shifted;
            if (target) target.localScale = baseScale * Mathf.LerpUnclamped(initialScale, 1, pop);
            if (group)
            {
                float inverse = 1 - t;
                group.alpha = baseAlpha * (1 - inverse * inverse * inverse);
            }
            if (t >= 1) { playing = false; Restore(); }
        }
    }
}
