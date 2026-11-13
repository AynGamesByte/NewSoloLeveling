using UnityEngine;

namespace SoloLeveling.Combat
{
    [DisallowMultipleComponent]
    [AddComponentMenu("UI/Roblox/Upgrade Pulse")]
    public sealed class RobloxUpgradePulse : MonoBehaviour
    {
        public RectTransform target;
        public CanvasGroup flash;
        [Range(.15f, .8f)] public float duration = .38f;
        [Range(1, 1.12f)] public float peakScale = 1.045f;
        [Range(0, 1)] public float flashAlpha = .32f;
        public bool IsPlaying => playing;

        RectTransform capturedTarget;
        Vector3 baseScale, fromScale;
        float elapsed;
        bool playing;

        void Awake() => Capture();
        void OnEnable() { Capture(); Restore(); }
        void OnDisable() { playing = false; Restore(); }

        void Capture()
        {
            if (target && capturedTarget != target)
            {
                capturedTarget = target;
                baseScale = target.localScale;
            }
            if (flash)
            {
                flash.interactable = false;
                flash.blocksRaycasts = false;
            }
        }

        void Restore()
        {
            if (capturedTarget) capturedTarget.localScale = baseScale;
            if (flash) flash.alpha = 0;
        }

        public void PlayUpgrade()
        {
            Capture();
            if (!target || !isActiveAndEnabled) return;
            fromScale = target.localScale;
            elapsed = 0;
            playing = true;
        }

        void Update()
        {
            if (!playing) return;
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(.15f, duration));
            Vector3 peak = baseScale * peakScale;
            Vector3 settle = baseScale * .994f;
            if (target)
            {
                if (t < .28f) target.localScale = Vector3.LerpUnclamped(fromScale, peak, EaseOut(t / .28f));
                else if (t < .72f) target.localScale = Vector3.LerpUnclamped(peak, settle, EaseOut((t - .28f) / .44f));
                else target.localScale = Vector3.LerpUnclamped(settle, baseScale, EaseOut((t - .72f) / .28f));
            }
            if (flash) flash.alpha = flashAlpha * Mathf.Max(0, 1 - t / .72f);
            if (t >= 1) { playing = false; Restore(); }
        }

        static float EaseOut(float t)
        {
            float inverse = 1 - Mathf.Clamp01(t);
            return 1 - inverse * inverse * inverse;
        }
    }
}
