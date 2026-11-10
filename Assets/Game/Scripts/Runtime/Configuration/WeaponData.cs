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
        [Tooltip("Optional separate normalized contact windows. Each window may hit a target once. Empty preserves the single activeStart/activeEnd window.")]
        public Vector2[] activeWindows = Array.Empty<Vector2>();
        public int ContactWindowCount => activeWindows != null && activeWindows.Length > 0 ? activeWindows.Length : 1;
        public Vector2 ContactWindow(int index) => activeWindows != null && activeWindows.Length > 0
            ? activeWindows[Mathf.Clamp(index, 0, activeWindows.Length - 1)] : new Vector2(activeStart, activeEnd);
        [Tooltip("A fresh press after this point can queue one following attack.")]
        [Range(0, 1)] public float comboInputFrom;
        [Tooltip("Earliest recovery point that can branch to the queued attack or a dodge.")]
        [Range(0, 1)] public float comboAcceptFrom = .78f;
        [Min(0)] public float healthDamage = 18;
        [Min(0)] public float postureDamage = 24;
        [Min(0)] public float forwardTravel = .35f;
        [Tooltip("Zero uses weapon contact. Positive values hit a sphere at the actor's feet during the active window.")]
        [Min(0)] public float areaRadius;
        [Tooltip("Positive height makes this AoE a single ground pulse. Feet above this height can jump over it. Zero preserves a three-dimensional AoE.")]
        [Min(0)] public float groundWaveHeight;
        [Tooltip("Damage still applies, but nonlethal hits/parries/posture breaks cannot cancel this attack.")]
        public bool uninterruptible;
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
        [Header("Requirements and damage scaling (temporary balance)")]
        [Min(0)] public float requiredStrength = 10;
        [Min(0)] public float requiredDexterity;
        [Tooltip("Fraction of base attack damage per Strength above the character's starting attribute.")]
        [Min(0)] public float strengthDamageScaling = .01f;
        [Tooltip("Fraction of base attack damage per Dexterity above the character's starting attribute.")]
        [Min(0)] public float dexterityDamageScaling;
        [Range(.1f, 1)] public float minimumRequirementDamage = .5f;
        [Header("Attack playback")]
        [Min(.1f)] public float baseAttackSpeed = 1;
        [Range(.1f, 1)] public float minimumStrengthSpeed = .42f;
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
            if (requiredStrength <= 0 || strength >= requiredStrength) return 1;
            return Mathf.Lerp(Mathf.Clamp(minimumStrengthSpeed, .1f, 1), 1,
                Mathf.Clamp01(strength / requiredStrength));
        }
        public bool MeetsRequirements(float strength, float dexterity) =>
            strength >= requiredStrength && dexterity >= requiredDexterity;

        public float DamageMultiplier(float strength, float dexterity, int startingAttribute = 10)
        {
            float strengthRatio = requiredStrength > 0 ? Mathf.Clamp01(strength / requiredStrength) : 1;
            float dexterityRatio = requiredDexterity > 0 ? Mathf.Clamp01(dexterity / requiredDexterity) : 1;
            float efficiency = Mathf.Lerp(Mathf.Clamp(minimumRequirementDamage, .1f, 1), 1,
                Mathf.Min(strengthRatio, dexterityRatio));
            float scaling = 1 + Mathf.Max(0, strength - startingAttribute) * Mathf.Max(0, strengthDamageScaling)
                + Mathf.Max(0, dexterity - startingAttribute) * Mathf.Max(0, dexterityDamageScaling);
            return scaling * efficiency;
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
            if (attack.activeWindows != null && attack.activeWindows.Length > 0)
            {
                float previousEnd = 0;
                for (int i = 0; i < attack.activeWindows.Length; i++)
                {
                    Vector2 window = attack.activeWindows[i];
                    window.x = Mathf.Clamp(window.x, previousEnd, .98f);
                    window.y = Mathf.Clamp(window.y, window.x + .005f, .99f);
                    attack.activeWindows[i] = window;
                    previousEnd = window.y;
                }
                attack.activeStart = attack.activeWindows[0].x;
                attack.activeEnd = previousEnd;
                attack.comboAcceptFrom = Mathf.Max(attack.comboAcceptFrom, previousEnd);
            }
        }
    }
}
