using UnityEngine;
using UnityEngine.EventSystems;

namespace SoloLeveling.Combat
{
    // Animate an authored visual child, leaving its selectable/layout rect stationary.
    [DisallowMultipleComponent]
    [AddComponentMenu("UI/Roblox/Button Feedback")]
    public sealed class RobloxButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler, ISubmitHandler
    {
        public RectTransform visual;
        public UnityEngine.UI.Button button;
        public CanvasGroup visualGroup;
        [Range(1, 1.15f)] public float hoverScale = 1.055f;
        [Range(.8f, 1)] public float pressedScale = .93f;
        [Min(0)] public float hoverLift = 3;
        [Min(0)] public float pressDepth = 5;
        [Range(.04f, .3f)] public float response = .13f;
        [Range(.1f, 1)] public float disabledAlpha = .48f;

        RectTransform capturedVisual;
        CanvasGroup capturedGroup;
        Vector3 baseScale, scaleFrom, scaleTo;
        Vector2 basePosition, positionFrom, positionTo;
        float baseAlpha = 1, alphaFrom = 1, alphaTo = 1, elapsed, submitUntil;
        bool hovered, selected, pressed, available, animating, compressing;

        void Awake()
        {
            if (!button) button = GetComponent<UnityEngine.UI.Button>();
            Capture();
        }

        void OnEnable()
        {
            if (!button) button = GetComponent<UnityEngine.UI.Button>();
            Capture();
            hovered = selected = pressed = false;
            submitUntil = 0;
            available = CanInteract();
            Restore();
            if (visualGroup) visualGroup.alpha = available ? baseAlpha : baseAlpha * disabledAlpha;
        }

        void OnDisable()
        {
            hovered = selected = pressed = animating = false;
            submitUntil = 0;
            Restore();
        }

        bool CanInteract() => !button || button.isActiveAndEnabled && button.IsInteractable();

        void Capture()
        {
            if (visual && capturedVisual != visual)
            {
                capturedVisual = visual;
                baseScale = visual.localScale;
                basePosition = visual.anchoredPosition;
            }
            if (visualGroup && capturedGroup != visualGroup)
            {
                capturedGroup = visualGroup;
                baseAlpha = visualGroup.alpha;
            }
        }

        void Restore()
        {
            if (capturedVisual)
            {
                capturedVisual.localScale = baseScale;
                capturedVisual.anchoredPosition = basePosition;
            }
            if (capturedGroup) capturedGroup.alpha = baseAlpha;
        }

        void Retarget()
        {
            Capture();
            available = CanInteract();
            compressing = available && (pressed || submitUntil > Time.unscaledTime);
            bool highlighted = available && (hovered || selected);
            float scale = compressing ? pressedScale : highlighted ? hoverScale : 1;
            float lift = compressing ? -pressDepth : highlighted ? hoverLift : 0;
            scaleFrom = visual ? visual.localScale : Vector3.one;
            positionFrom = visual ? visual.anchoredPosition : Vector2.zero;
            scaleTo = baseScale * scale;
            positionTo = basePosition + Vector2.up * lift;
            alphaFrom = visualGroup ? visualGroup.alpha : 1;
            alphaTo = baseAlpha * (available ? 1 : disabledAlpha);
            elapsed = 0;
            animating = true;
        }

        void Update()
        {
            if (available != CanInteract()) Retarget();
            if (submitUntil > 0 && Time.unscaledTime >= submitUntil)
            {
                submitUntil = 0;
                Retarget();
            }
            if (!animating) return;
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(.04f, response));
            float smooth = 1 - Mathf.Pow(1 - t, 3);
            float shifted = t - 1;
            float pop = 1 + 2.25f * shifted * shifted * shifted + 1.25f * shifted * shifted;
            float eased = compressing || !available ? smooth : pop;
            if (visual)
            {
                visual.localScale = Vector3.LerpUnclamped(scaleFrom, scaleTo, eased);
                visual.anchoredPosition = Vector2.LerpUnclamped(positionFrom, positionTo, eased);
            }
            if (visualGroup) visualGroup.alpha = Mathf.Lerp(alphaFrom, alphaTo, smooth);
            if (t >= 1) animating = false;
        }

        public void OnPointerEnter(PointerEventData eventData) { hovered = true; Retarget(); }
        public void OnPointerExit(PointerEventData eventData) { hovered = pressed = false; Retarget(); }
        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || !CanInteract()) return;
            pressed = true; Retarget();
        }
        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            pressed = false; Retarget();
        }
        public void OnSelect(BaseEventData eventData) { selected = true; Retarget(); }
        public void OnDeselect(BaseEventData eventData) { selected = pressed = false; Retarget(); }
        public void OnSubmit(BaseEventData eventData)
        {
            if (!CanInteract()) return;
            submitUntil = Time.unscaledTime + .07f;
            Retarget();
        }
    }
}
