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
        uint cueSequence;
        CharacterController capsule;
        BrainrotEnemy enemy;

        void Awake()
        {
            colors = new MaterialPropertyBlock();
            capsule = GetComponent<CharacterController>(); enemy = GetComponent<BrainrotEnemy>();
        }

        void LateUpdate()
        {
            if (combat && combat.IsAttacking && !combat.Health.IsDead && cueSequence != combat.AttackSequence)
            {
                var attack = combat.CurrentAttack;
                float remaining = (attack.activeStart - combat.AttackNormalizedTime) * attack.Duration(combat.EffectiveAttackSpeed);
                if (remaining >= 0 && remaining <= (combat.IsHeavyAttack ? .25f : .18f))
                {
                    cueSequence = combat.AttackSequence;
                    float side = enemy && enemy.LastAttackVariant == 1 ? 1 : enemy && enemy.LastAttackVariant == 2 ? -1 : 0;
                    Vector3 point = combat.transform.position + Vector3.up * (capsule ? Mathf.Min(1.6f, capsule.height * .65f) : 1.1f)
                        + combat.transform.right * (side * .5f) + combat.transform.forward * .4f;
                    CombatFeedback.ThreatCue(combat, point, combat.transform.forward, combat.IsHeavyAttack ? 1.25f : 1);
                }
            }
            bool active = combat && !combat.Health.IsDead && combat.IsAttacking &&
                combat.CurrentAttack.areaRadius > 0 && combat.Animation.TryAttackTime(out _);
            float time = 0;
            if (active)
            {
                combat.Animation.TryAttackTime(out time);
                active = time <= combat.CurrentAttack.activeEnd;
            }
            if (active != wasVisible)
            {
                if (dangerArea) dangerArea.gameObject.SetActive(active);
                if (progressArea) progressArea.gameObject.SetActive(active);
                wasVisible = active;
            }
            if (!active) return;
            float radius = combat.CurrentAreaRadius;
            float progress = Mathf.Clamp01(time / Mathf.Max(.01f, combat.CurrentAttack.activeStart));
            dangerArea.localScale = Vector3.one * radius;
            progressArea.localScale = Vector3.one * (radius * Mathf.Lerp(.05f, 1, progress));
            Color color = Color.Lerp(new Color(1, .5f, .07f, .38f), new Color(1, .08f, .025f, .7f), progress);
            float release = Mathf.InverseLerp(combat.CurrentAttack.activeStart - .12f, combat.CurrentAttack.activeStart, time);
            color.a = Mathf.Lerp(color.a, .78f + .08f * Mathf.Sin(Time.time * 28), release);
            float fade = 1 - Mathf.InverseLerp(combat.CurrentAttack.activeStart, combat.CurrentAttack.activeEnd, time);
            color.a *= fade;
            colors.SetColor(BaseColor, color);
            dangerRenderer.SetPropertyBlock(colors);
            colors.SetColor(BaseColor, new Color(1, .2f, .035f, (.16f + progress * .25f) * fade * fade));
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
