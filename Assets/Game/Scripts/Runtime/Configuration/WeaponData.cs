using System;
using UnityEngine;

namespace SoloLeveling.Combat
{
    [Serializable]
    public class AttackDefinition
    {
        public AnimationClip clip;
        public string animatorState = "LightAttack";
        [Range(.05f, 3)] public float playbackSpeed = 1;
        [Range(0, 1)] public float activeStart = .25f;
        [Range(0, 1)] public float activeEnd = .57f;
        [Tooltip("A fresh press after this point can queue one following attack.")]
        [Range(0, 1)] public float comboInputFrom;
        [Tooltip("Earliest recovery point that can branch to the queued attack or a dodge.")]
        [Range(0, 1)] public float comboAcceptFrom = .78f;
        [Min(0)] public float healthDamage = 18;
        [Min(0)] public float postureDamage = 24;
        [Min(0)] public float forwardTravel = .35f;
        public Color telegraphColor = new Color(1, .72f, .22f);
        public float Duration(float speed) => clip ? clip.length / Mathf.Max(.05f, speed * playbackSpeed) : 0;
    }

    public enum DodgeDirection { Forward, Backward, Left, Right }

    [Serializable]
    public sealed class DodgeDefinition
    {
        public AnimationClip forward, backward, left, right;
        [Min(.15f)] public float duration = .42f;
        [Min(.1f)] public float distance = 3.4f;
        [Min(.15f)] public float cooldown = .62f;
        [Range(0, 1)] public float invulnerableStart = .08f;
        [Range(0, 1)] public float invulnerableEnd = .64f;

        public AnimationClip Clip(DodgeDirection direction) => direction == DodgeDirection.Backward ? backward :
            direction == DodgeDirection.Left ? left : direction == DodgeDirection.Right ? right : forward;
    }

    [CreateAssetMenu(menuName = "Combat/Weapon", fileName = "Weapon")]
    public sealed class WeaponData : ScriptableObject
    {
        [Min(1)] public float requiredStrength = 10;
        [Min(.1f)] public float baseAttackSpeed = 1;
        [Range(.1f, 1)] public float minimumStrengthSpeed = .42f;
        [Range(0, .1f)] public float masterySpeedPerStrength = .012f;
        [Range(1, 2)] public float maximumMasterySpeed = 1.35f;
        public AttackDefinition light = new AttackDefinition();
        [Tooltip("Following light attacks, starting with M1 2. The light field above is M1 1.")]
        public AttackDefinition[] lightCombo = Array.Empty<AttackDefinition>();
        public AttackDefinition heavy = new AttackDefinition { animatorState = "HeavyAttack", healthDamage = 30, postureDamage = 38, forwardTravel = .9f };
        public AttackDefinition airLight;
        public AttackDefinition airHeavy;
        public DodgeDefinition dodge = new DodgeDefinition();
        [Header("Guard")]
        [Range(0, 1)] public float blockChipFraction;
        [Min(0)] public float deflectPostureDamage = 38;
        [Range(0, 180)] public float guardHalfAngle = 65;

        public int LightAttackCount => 1 + (lightCombo?.Length ?? 0);
        public AttackDefinition LightAttack(int index) => index <= 0 || lightCombo == null || index > lightCombo.Length
            ? light : lightCombo[index - 1] ?? light;

        public float StrengthSpeed(float strength)
        {
            float required = Mathf.Max(1, requiredStrength);
            return strength < required
                ? Mathf.Lerp(minimumStrengthSpeed, 1, Mathf.Clamp01(strength / required))
                : Mathf.Min(maximumMasterySpeed, 1 + (strength - required) * masterySpeedPerStrength);
        }
        void OnValidate()
        {
            Validate(light); Validate(heavy);
            if (lightCombo != null) foreach (var attack in lightCombo) Validate(attack);
            Validate(airLight); Validate(airHeavy);
            if (dodge != null)
            {
                dodge.duration = Mathf.Max(.15f, dodge.duration);
                dodge.cooldown = Mathf.Max(dodge.duration, dodge.cooldown);
                dodge.invulnerableEnd = Mathf.Clamp(dodge.invulnerableEnd, dodge.invulnerableStart, 1);
            }
        }
        static void Validate(AttackDefinition attack)
        {
            if (attack == null) return;
            attack.activeEnd = Mathf.Clamp(attack.activeEnd, attack.activeStart + .01f, 1);
            attack.comboAcceptFrom = Mathf.Clamp(attack.comboAcceptFrom, attack.activeEnd, .98f);
            attack.comboInputFrom = Mathf.Clamp(attack.comboInputFrom, 0, attack.comboAcceptFrom);
        }
    }
}
