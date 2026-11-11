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
        uint cueSequence, pressureSequence;
        int pressureWindow = -1;
        bool preparationCue, commitmentCue;
        float preparationCueAt;
        CharacterController capsule;
        BrainrotEnemy enemy;

        void Awake()
        {
            colors = new MaterialPropertyBlock();
            capsule = GetComponent<CharacterController>(); enemy = GetComponent<BrainrotEnemy>();
        }

        void LateUpdate()
        {
            if (combat && combat.IsAttacking && !combat.Health.IsDead)
            {
                var attack = combat.CurrentAttack;
                int windowIndex = 0;
                while (windowIndex + 1 < attack.ContactWindowCount && combat.AttackNormalizedTime > attack.ContactWindow(windowIndex).y)
                    windowIndex++;
                Vector2 contact = attack.ContactWindow(windowIndex);
                float cueTime = enemy ? enemy.ContactCueNormalizedTime(contact) : contact.x;
                float remaining = (cueTime - combat.AttackNormalizedTime) * attack.Duration(combat.EffectiveAttackSpeed);
                if (enemy && enemy.freeflowPressure)
                {
                    if (pressureSequence != combat.AttackSequence || pressureWindow != windowIndex)
                    {
                        pressureSequence = combat.AttackSequence;
                        pressureWindow = windowIndex;
                        preparationCue = commitmentCue = false;
                    }
                    // The small first glint announces the windup. A separate stronger
                    // beat identifies commitment without suggesting an unblockable hit.
                    if (!preparationCue && remaining >= 0)
                    { preparationCue = true; preparationCueAt = Time.time; ShowCue(.8f); }
                    bool committed = remaining >= 0 && remaining <= .18f;
                    if (!commitmentCue && committed && Time.time - preparationCueAt >= .06f)
                    { commitmentCue = true; ShowCue(1.3f); }
                }
                else if (cueSequence != combat.AttackSequence && remaining >= 0 && remaining <= (combat.IsHeavyAttack ? .3f : .24f))
                { cueSequence = combat.AttackSequence; ShowCue(combat.IsHeavyAttack ? 1.4f : 1.15f); }
            }
            else { preparationCue = commitmentCue = false; pressureSequence = 0; pressureWindow = -1; }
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
            var current = combat.CurrentAttack;
            int pulse = 0;
            while (pulse + 1 < current.ContactWindowCount && time > current.ContactWindow(pulse).y) pulse++;
            Vector2 pulseWindow = current.ContactWindow(pulse);
            float previousEnd = pulse > 0 ? current.ContactWindow(pulse - 1).y : 0;
            float progress = Mathf.InverseLerp(previousEnd, Mathf.Max(previousEnd + .01f, pulseWindow.x), time);
            dangerArea.localScale = Vector3.one * radius;
            // The outside boundary never grows. The inner countdown reaches it just
            // before impact and holds, matching the enemy's suspended preparation.
            float countdown = Mathf.SmoothStep(0, 1, Mathf.Clamp01(progress / .94f));
            progressArea.localScale = Vector3.one * (radius * Mathf.Lerp(.05f, 1, countdown));
            float release = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.78f, 1, progress));
            Color color = Color.Lerp(new Color(1, .6f, .08f, .7f), new Color(1, .16f, .025f, .9f), progress);
            color = Color.Lerp(color, new Color(1, .86f, .36f, .98f), release * .65f);
            float fade = 1 - Mathf.InverseLerp(pulseWindow.x, pulseWindow.y, time);
            color.a *= fade;
            colors.SetColor(BaseColor, color);
            dangerRenderer.SetPropertyBlock(colors);
            // Keep the large disc transparent enough to see feet and jump clearance.
            colors.SetColor(BaseColor, new Color(1, .3f, .04f, (.08f + progress * .14f) * fade * fade));
            progressRenderer.SetPropertyBlock(colors);
        }

        void ShowCue(float strength)
        {
            float side = enemy && enemy.LastAttackVariant == 1 ? 1 : enemy && enemy.LastAttackVariant == 2 ? -1 : 0;
            Vector3 point = combat.transform.position + Vector3.up * (capsule ? Mathf.Min(1.6f, capsule.height * .65f) : 1.1f)
                + combat.transform.right * (side * .65f) + combat.transform.forward * .4f;
            Vector3 direction = (combat.transform.forward + combat.transform.right * (side * .65f)).normalized;
            CombatFeedback.ThreatCue(combat, point, direction, strength);
        }

        void OnDisable()
        {
            if (dangerArea) dangerArea.gameObject.SetActive(false);
            if (progressArea) progressArea.gameObject.SetActive(false);
            wasVisible = false;
            cueSequence = pressureSequence = 0;
            pressureWindow = -1;
            preparationCue = commitmentCue = false;
        }
    }
}
