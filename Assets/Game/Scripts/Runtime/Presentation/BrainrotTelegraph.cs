using UnityEngine;

namespace SoloLeveling.Combat
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(50)]
    public sealed class BrainrotTelegraph : MonoBehaviour
    {
        public CharacterCombat combat;
        public Transform dangerArea;
        public Transform progressArea;
        public Renderer dangerRenderer;
        public Renderer progressRenderer;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock colors;
        bool wasVisible;

        void Awake() => colors = new MaterialPropertyBlock();

        void LateUpdate()
        {
            bool active = combat && !combat.Health.IsDead && combat.IsAttacking &&
                combat.CurrentAttack.areaRadius > 0 && combat.Animation.TryAttackTime(out _);
            float time = 0;
            if (active)
            {
                combat.Animation.TryAttackTime(out time);
                active = time <= combat.CurrentAttack.activeEnd + .07f;
            }
            if (active != wasVisible)
            {
                if (dangerArea) dangerArea.gameObject.SetActive(active);
                if (progressArea) progressArea.gameObject.SetActive(active);
                wasVisible = active;
            }
            if (!active) return;
            float radius = combat.CurrentAttack.areaRadius;
            float progress = Mathf.Clamp01(time / Mathf.Max(.01f, combat.CurrentAttack.activeStart));
            dangerArea.localScale = Vector3.one * radius;
            progressArea.localScale = Vector3.one * (radius * Mathf.Lerp(.05f, 1, progress));
            Color color = Color.Lerp(new Color(1, .5f, .07f, .38f), new Color(1, .08f, .025f, .7f), progress);
            colors.SetColor(BaseColor, color);
            dangerRenderer.SetPropertyBlock(colors);
            colors.SetColor(BaseColor, new Color(1, .2f, .035f, .16f + progress * .25f));
            progressRenderer.SetPropertyBlock(colors);
        }

        void OnDisable()
        {
            if (dangerArea) dangerArea.gameObject.SetActive(false);
            if (progressArea) progressArea.gameObject.SetActive(false);
            wasVisible = false;
        }
    }
}
