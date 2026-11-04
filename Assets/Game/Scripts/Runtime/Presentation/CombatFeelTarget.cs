using MoreMountains.Feedbacks;
using UnityEngine;

namespace SoloLeveling.Combat
{
    [DisallowMultipleComponent]
    public sealed class CombatFeelTarget : MonoBehaviour
    {
        public Transform impactPivot;
        public MMF_Player hitFeedback;
        public MMF_Player criticalFeedback;
        public MMF_Player parriedFeedback;
        public MMF_Player brokenFeedback;
        public MMF_Player deathFeedback;
        CharacterCombat combat;
        BrainrotKnockback knockback;
        MMF_Player activeFeedback;
        float protectVisualUntil;

        void Awake() { combat = GetComponent<CharacterCombat>(); knockback = GetComponent<BrainrotKnockback>(); }

        public void Hit(CharacterCombat attacker, Vector3 point, bool heavy, bool critical)
        {
            if (!combat || combat.Health.IsDead) return;
            if (knockback && attacker)
            {
                Vector3 away = transform.position - attacker.transform.position; away.y = 0;
                if (away.sqrMagnitude < .0001f) away = attacker.transform.forward;
                knockback.Kick(away, heavy || critical ? 1.5f : 1);
            }
            if (Time.unscaledTime < protectVisualUntil) return;
            Play(critical || heavy ? criticalFeedback : hitFeedback, point);
        }

        public void Parried(Vector3 point)
        {
            if (!combat || combat.Health.IsDead || combat.Posture.IsBroken || Time.unscaledTime < protectVisualUntil) return;
            Play(parriedFeedback, point);
        }

        public void Broken(Vector3 point)
        {
            Play(brokenFeedback, point);
            protectVisualUntil = Time.unscaledTime + .15f;
        }

        public void Defeated(Vector3 point) => Play(deathFeedback, point);

        void Play(MMF_Player feedback, Vector3 point)
        {
            if (!feedback || !isActiveAndEnabled) return;
            RestoreActive();
            activeFeedback = feedback;
            // Presets encode their own strength. Passing raw damage here would inflate
            // a level-40 enemy's deformation and flash far beyond useful values.
            feedback.PlayFeedbacks(point, 1);
        }

        void RestoreActive()
        {
            if (activeFeedback)
            {
                activeFeedback.StopFeedbacks();
                activeFeedback.RestoreInitialValues();
                activeFeedback = null;
            }
            if (impactPivot) impactPivot.localScale = Vector3.one;
        }

        public void ResetFeedbacks()
        {
            RestoreActive(); protectVisualUntil = 0;
            if (knockback) knockback.ResetRecoil();
        }

        void OnDisable() => ResetFeedbacks();
    }
}
