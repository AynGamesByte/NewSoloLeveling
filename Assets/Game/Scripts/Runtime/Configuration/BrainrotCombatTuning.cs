using System;
using UnityEngine;

namespace SoloLeveling.Combat
{
    public enum BrainrotDifficulty { Easy, Normal, Hard, Nightmare }

    [Serializable]
    public sealed class BrainrotDifficultyPreset
    {
        [Min(.25f)] public float attackPauseMultiplier = 1;
        public Vector2 additionalAttackPause;
        [Range(1, 3)] public int maximumComboLength = 3;
        [Range(0, 2)] public float comboChanceMultiplier = 1;
        [Min(.75f)] public float recoveryMultiplier = 1;
        [Min(.25f)] public float specialCooldownMultiplier = 1;
        [Min(.1f)] public float specialWeightMultiplier = 1;
        [Range(0, 2)] public float reactionChanceMultiplier = 1;
        [Min(.5f)] public float reactionDelayMultiplier = 1;
        [Range(1, 2)] public int maximumAttackers = 2;
        [Min(.8f)] public float contactSpacingMultiplier = 1;

        public static BrainrotDifficultyPreset Create(BrainrotDifficulty difficulty)
        {
            switch (difficulty)
            {
                case BrainrotDifficulty.Easy:
                    return new BrainrotDifficultyPreset { attackPauseMultiplier = 2.5f,
                        additionalAttackPause = new Vector2(.7f, 1), maximumComboLength = 1,
                        comboChanceMultiplier = .25f, recoveryMultiplier = 1.6f,
                        specialCooldownMultiplier = 1.8f, specialWeightMultiplier = .45f,
                        reactionChanceMultiplier = .15f, reactionDelayMultiplier = 2.2f,
                        maximumAttackers = 1, contactSpacingMultiplier = 2 };
                case BrainrotDifficulty.Normal:
                    return new BrainrotDifficultyPreset { attackPauseMultiplier = 1.5f,
                        additionalAttackPause = new Vector2(.25f, .45f), maximumComboLength = 2,
                        comboChanceMultiplier = .6f, recoveryMultiplier = 1.3f,
                        specialCooldownMultiplier = 1.35f, specialWeightMultiplier = .75f,
                        reactionChanceMultiplier = .5f, reactionDelayMultiplier = 1.5f,
                        maximumAttackers = 1, contactSpacingMultiplier = 1.5f };
                case BrainrotDifficulty.Nightmare:
                    return new BrainrotDifficultyPreset { attackPauseMultiplier = .85f,
                        comboChanceMultiplier = 1.12f, recoveryMultiplier = .9f,
                        specialCooldownMultiplier = .85f, specialWeightMultiplier = 1.15f,
                        reactionChanceMultiplier = 1.25f, reactionDelayMultiplier = .85f,
                        contactSpacingMultiplier = .9f };
                default: return new BrainrotDifficultyPreset(); // Hard preserves the polished baseline.
            }
        }

        internal void Validate()
        {
            attackPauseMultiplier = Mathf.Max(.25f, attackPauseMultiplier);
            additionalAttackPause.x = Mathf.Max(0, additionalAttackPause.x);
            additionalAttackPause.y = Mathf.Max(additionalAttackPause.x, additionalAttackPause.y);
            maximumComboLength = Mathf.Clamp(maximumComboLength, 1, 3);
            comboChanceMultiplier = Mathf.Clamp(comboChanceMultiplier, 0, 2);
            recoveryMultiplier = Mathf.Max(.75f, recoveryMultiplier);
            specialCooldownMultiplier = Mathf.Max(.25f, specialCooldownMultiplier);
            specialWeightMultiplier = Mathf.Max(.1f, specialWeightMultiplier);
            reactionChanceMultiplier = Mathf.Clamp(reactionChanceMultiplier, 0, 2);
            reactionDelayMultiplier = Mathf.Max(.5f, reactionDelayMultiplier);
            maximumAttackers = Mathf.Clamp(maximumAttackers, 1, 2);
            contactSpacingMultiplier = Mathf.Max(.8f, contactSpacingMultiplier);
        }
    }

    // One editable profile is shared by every brainrot. Model/level/elite data stay
    // on the existing actor and balance assets; this profile describes behaviour.
    [CreateAssetMenu(menuName = "Combat/Brainrot Combat Tuning", fileName = "BrainrotCombatTuning")]
    public sealed class BrainrotCombatTuning : ScriptableObject
    {
        [Header("Difficulty — independent of enemy level")]
        [Tooltip("Changes AI pressure only. All attacks, animation timing, damage and enemy level stay available.")]
        public BrainrotDifficulty difficulty = BrainrotDifficulty.Normal;
        public BrainrotDifficultyPreset easy = BrainrotDifficultyPreset.Create(BrainrotDifficulty.Easy);
        public BrainrotDifficultyPreset normal = BrainrotDifficultyPreset.Create(BrainrotDifficulty.Normal);
        public BrainrotDifficultyPreset hard = BrainrotDifficultyPreset.Create(BrainrotDifficulty.Hard);
        public BrainrotDifficultyPreset nightmare = BrainrotDifficultyPreset.Create(BrainrotDifficulty.Nightmare);
        static readonly BrainrotDifficultyPreset Fallback = BrainrotDifficultyPreset.Create(BrainrotDifficulty.Hard);

        public BrainrotDifficultyPreset CurrentDifficulty
        {
            get
            {
                switch (difficulty)
                {
                    case BrainrotDifficulty.Easy: return easy ?? Fallback;
                    case BrainrotDifficulty.Hard: return hard ?? Fallback;
                    case BrainrotDifficulty.Nightmare: return nightmare ?? Fallback;
                    default: return normal ?? Fallback;
                }
            }
        }
        public Vector2 EffectiveAttackPause => attackPause * CurrentDifficulty.attackPauseMultiplier + CurrentDifficulty.additionalAttackPause;
        public int EffectiveMaximumComboLength => Mathf.Clamp(Mathf.Min(maximumComboLength, CurrentDifficulty.maximumComboLength), 1, 3);
        public float EffectiveComboChance => Mathf.Clamp01(comboChance * CurrentDifficulty.comboChanceMultiplier);
        public Vector2 EffectiveComboGap => comboGap * CurrentDifficulty.recoveryMultiplier;
        public Vector2 EffectiveComboRecovery => comboRecovery * CurrentDifficulty.recoveryMultiplier;
        public float EffectiveInterruptedRecovery => interruptedRecovery * CurrentDifficulty.recoveryMultiplier;
        public float EffectiveContactSpacing => Mathf.Max(.28f, minimumContactSpacing * CurrentDifficulty.contactSpacingMultiplier);
        public int EffectiveMaximumAttackers => Mathf.Clamp(Mathf.Min(maximumAttackers, CurrentDifficulty.maximumAttackers), 1, 2);
        public float EffectiveReactiveDashChance => Mathf.Clamp01(reactiveDashChance * CurrentDifficulty.reactionChanceMultiplier);
        public Vector2 EffectiveReactionDelay => reactionDelay * CurrentDifficulty.reactionDelayMultiplier;
        public float EffectiveMobilityDashChance => Mathf.Clamp01(mobilityDashChance * CurrentDifficulty.specialWeightMultiplier);
        public float EffectiveMobilityDashCooldown => mobilityDashCooldown * CurrentDifficulty.specialCooldownMultiplier;

        [Header("Decisions and pressure")]
        [Min(.05f)] public float decisionInterval = .12f;
        public Vector2 attackPause = new Vector2(.14f, .32f);
        [Range(0, 1)] public float comboChance = .82f;
        [Range(1, 3)] public int maximumComboLength = 3;
        public Vector2 comboGap = new Vector2(.12f, .19f);
        public Vector2 comboRecovery = new Vector2(.28f, .46f);
        [Min(.2f)] public float interruptedRecovery = .52f;
        [Min(.2f)] public float minimumContactSpacing = .34f;
        [Range(1, 2)] public int maximumAttackers = 2;
        [Min(0)] public float supportSpeed = 2.3f;
        [Min(.1f)] public float supportSpacing = .7f;
        [Min(0)] public float windupAdvance = 3.8f;
        [Range(.4f, .85f)] public float headingLockFraction = .6f;
        [Tooltip("Bull Rush warning remains visible after both backwards preparation dashes.")]
        [Min(8)] public float rushWarningDistance = 16;

        [Header("Dash: real actor movement, no teleport")]
        [Min(.1f)] public float dashDistance = 3.6f;
        [Min(.15f)] public float dashDuration = .26f;
        [Min(.15f)] public float dashCooldown = .85f;
        [Range(0, 1)] public float reactiveDashChance = .4f;
        public Vector2 reactionDelay = new Vector2(.09f, .17f);
        [Min(.5f)] public float dashThreatRadius = 4;
        [Range(0, 1)] public float mobilityDashChance = .38f;
        [Min(.2f)] public float mobilityDashCooldown = 1.35f;
        [Min(1)] public float approachDashMinimumDistance = 5.5f;

        [Header("Independent special cooldowns (seconds)")]
        [Min(.5f)] public float airCooldown = 3.2f;
        [Min(.5f)] public float heavyCooldown = 5.2f;
        [Min(.5f)] public float tornadoCooldown = 5.8f;
        [Min(.5f)] public float bullRushCooldown = 8;
        [Min(.5f)] public float sweepCooldown = 4.2f;
        [Min(.5f)] public float frenzyCooldown = 4.8f;
        [Min(.5f)] public float bodySlamCooldown = 6.2f;

        [Header("Relative action weights")]
        [Min(0)] public float ordinaryWeight = 1;
        [Min(0)] public float airWeight = 1.3f;
        [Min(0)] public float heavyWeight = 1.2f;
        [Min(0)] public float tornadoWeight = 1.35f;
        [Min(0)] public float bullRushWeight = 1.05f;
        [Min(0)] public float sweepWeight = 1.15f;
        [Min(0)] public float frenzyWeight = 1.3f;
        [Min(0)] public float bodySlamWeight = 1.2f;
        [Range(0, .5f)] public float recentActionWeight = .12f;

        [Header("Actual attack travel (metres)")]
        [Min(0)] public float airTravel = 4.6f;
        [Tooltip("A body-first aerial dive needs closer contact than an upright swing.")]
        [Min(.5f)] public float airLandingClearance = 1.25f;
        [Min(0)] public float tornadoTravel = 4.5f;
        [Min(0)] public float tornadoRecoveryTravel = 1.2f;
        [Min(0)] public float frenzyTravel = 2.4f;
        [Min(0)] public float bodySlamTravel = 5;
        [Min(0)] public float lightOvershoot = .35f;
        [Tooltip("Minimum body spacing at the end of ordinary attack approaches; rushes retain their straight contact path.")]
        [Min(.5f)] public float meleeBodyClearance = 1.75f;
        [Header("Bull Rush: two complete backwards dashes before charging")]
        [Min(.5f)] public float bullRetreatDistance = 3.2f;
        [Min(.15f)] public float bullRetreatDuration = .26f;
        [Min(0)] public float bullRetreatPause = .12f;
        [Range(0, 40)] public float bullRetreatSearchAngle = 30;
        [Min(1)] public float bullRushDistance = 10.5f;
        [Min(0)] public float bullRushRecoveryTravel = 1.3f;
        [Min(.1f)] public float wallStagger = .35f;

        [Header("Reactions to player actions")]
        [Min(.2f)] public float heldGuardTime = 1;
        [Min(.2f)] public float playerChainInterval = 1.5f;
        [Range(2, 5)] public int playerChainThreshold = 3;
        [Min(.1f)] public float missedAttackPunishWindow = .85f;
        [Min(.1f)] public float retreatSpeedThreshold = 1.6f;

        [Header("Animation authoring (Reauthor Motion From Tuning)")]
        [Range(.5f, 2)] public float animationAmplitude = 1;
        [Range(.4f, .9f)] public float squashHeight = .62f;
        [Range(1.05f, 1.8f)] public float stretchHeight = 1.4f;
        [Min(0)] public float jumpHeightMultiplier = 1;

        public float Cooldown(int variant)
        {
            float value;
            switch (variant)
            {
                case -2: value = heavyCooldown; break;
                case 3: value = airCooldown; break;
                case 4: value = tornadoCooldown; break;
                case 5: value = bullRushCooldown; break;
                case 6: value = sweepCooldown; break;
                case 7: value = frenzyCooldown; break;
                case 8: value = bodySlamCooldown; break;
                default: return 0;
            }
            return value * CurrentDifficulty.specialCooldownMultiplier;
        }

        void OnValidate()
        {
            easy?.Validate(); normal?.Validate(); hard?.Validate(); nightmare?.Validate();
            attackPause.x = Mathf.Max(.06f, attackPause.x); attackPause.y = Mathf.Max(attackPause.x, attackPause.y);
            comboGap.x = Mathf.Max(.08f, comboGap.x); comboGap.y = Mathf.Max(comboGap.x, comboGap.y);
            comboRecovery.x = Mathf.Max(.12f, comboRecovery.x); comboRecovery.y = Mathf.Max(comboRecovery.x, comboRecovery.y);
            reactionDelay.x = Mathf.Max(.06f, reactionDelay.x); reactionDelay.y = Mathf.Max(reactionDelay.x, reactionDelay.y);
            dashCooldown = Mathf.Max(dashDuration, dashCooldown);
            maximumComboLength = Mathf.Clamp(maximumComboLength, 1, 3);
            maximumAttackers = Mathf.Clamp(maximumAttackers, 1, 2);
        }
    }
}
