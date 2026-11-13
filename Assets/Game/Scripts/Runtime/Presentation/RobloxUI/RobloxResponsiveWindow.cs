using UnityEngine;

namespace SoloLeveling.Combat
{
    [AddComponentMenu("UI/Roblox/Responsive Window")]
    public sealed class RobloxResponsiveWindow : MonoBehaviour
    {
        public RectTransform safeArea;
        public RectTransform designFrame;
        public Vector2 designSize = new Vector2(1344, 824);
        [Min(0)] public float margin = 22;
        int lastWidth, lastHeight;
        Rect lastSafe;
        bool applying;

        void OnEnable() => Fit();
        void OnRectTransformDimensionsChange() { if (!applying && isActiveAndEnabled) Fit(); }
        void LateUpdate()
        {
            if (Screen.width != lastWidth || Screen.height != lastHeight || Screen.safeArea != lastSafe) Fit();
        }

        public void Fit()
        {
            if (applying || !safeArea || !designFrame || Screen.width <= 0 || Screen.height <= 0) return;
            applying = true;
            Rect safe = Screen.safeArea;
            safeArea.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            safeArea.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            safeArea.offsetMin = safeArea.offsetMax = Vector2.zero;
            float width = safeArea.rect.width - margin * 2, height = safeArea.rect.height - margin * 2;
            if (width > 0 && height > 0)
            {
                float scale = Mathf.Min(width / Mathf.Max(1, designSize.x), height / Mathf.Max(1, designSize.y));
                designFrame.localScale = Vector3.one * Mathf.Max(.05f, scale);
                lastWidth = Screen.width; lastHeight = Screen.height; lastSafe = safe;
            }
            applying = false;
        }
    }
}
