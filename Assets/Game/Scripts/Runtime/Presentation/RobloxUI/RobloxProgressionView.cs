using System.Globalization;
using TMPro;
using UnityEngine;

namespace SoloLeveling.Combat
{
    // Presentation only: progression transactions remain in CharacterProgressionUI/CharacterProgression.
    public sealed class RobloxProgressionView : MonoBehaviour
    {
        public TMP_Text level, experience, points;
        public TMP_Text healthStat, postureStat, movementStat, damageStat, attackSpeedStat, requirements;
        public UnityEngine.UI.Image experienceFill;
        public RobloxStatRow strength, dexterity, posture, vitality;
        public RobloxUpgradePulse pointsFeedback;
        public bool Ready => level && experience && points && healthStat && postureStat && movementStat
            && damageStat && attackSpeedStat && experienceFill && strength && dexterity && posture && vitality;

        public void Present(CharacterCombat player, CharacterStats stats, CharacterProgression progression, PlayerController input)
        {
            level.text = progression.Level.ToString(CultureInfo.InvariantCulture);
            points.text = progression.UnspentPoints.ToString(CultureInfo.InvariantCulture);
            experience.text = progression.IsMaxLevel ? "МАКС. УРОВЕНЬ" : progression.Experience + " / " + progression.ExperienceToNextLevel + " XP";
            experienceFill.fillAmount = progression.IsMaxLevel ? 1 : Mathf.Clamp01((float)((double)progression.Experience / System.Math.Max(1L, progression.ExperienceToNextLevel)));
            var config = stats.Config;
            int reference = config ? Mathf.Max(0, config.startingAttribute) : CharacterProgressionData.DefaultStartingAttribute;
            float strNext = (float)System.Math.Min(int.MaxValue, (long)stats.Strength + 1);
            float dexNext = (float)System.Math.Min(int.MaxValue, (long)stats.Dexterity + 1);
            float nextDamage = player.weapon ? player.weapon.DamageMultiplier(strNext, stats.Dexterity, reference) : player.WeaponDamageMultiplier;
            float nextSpeed = input ? input.BaseSpeedModeEnabled ? input.runSpeed : Mathf.Lerp(input.runSpeed, Mathf.Max(input.runSpeed, input.maximumRunSpeed),
                Mathf.Clamp01((dexNext - reference) / (config ? Mathf.Max(1, config.dexterityPointsForMaximumSpeed) : CharacterProgressionData.DefaultDexterityPointsForMaximumSpeed))) : 0;
            float nextPosture = stats.MaximumPosture + (stats.Posture < int.MaxValue ? config ? Mathf.Max(0, config.postureCapacityPerPoint) : CharacterProgressionData.DefaultPostureCapacityPerPoint : 0);
            float nextHealth = stats.MaximumHealth + (stats.Vitality < int.MaxValue ? config ? Mathf.Max(0, config.vitalityHealthPerPoint) : CharacterProgressionData.DefaultVitalityHealthPerPoint : 0);
            strength.Present(stats.Strength, Multiplier(player.WeaponDamageMultiplier), Multiplier(nextDamage));
            dexterity.Present(stats.Dexterity, Number(input ? input.EffectiveRunSpeed : 0, "0.0"), Number(nextSpeed, "0.0"));
            posture.Present(stats.Posture, Number(stats.MaximumPosture), Number(nextPosture));
            vitality.Present(stats.Vitality, Number(stats.MaximumHealth), Number(nextHealth));
            healthStat.text = Number(stats.MaximumHealth);
            postureStat.text = Number(stats.MaximumPosture);
            movementStat.text = Number(input ? input.EffectiveRunSpeed : 0, "0.0");
            damageStat.text = Multiplier(player.WeaponDamageMultiplier);
            attackSpeedStat.text = Multiplier(player.EffectiveAttackSpeed);
            if (requirements)
            {
                var weapon = player.weapon;
                requirements.text = weapon ? "Требования: СИЛ " + Number(weapon.requiredStrength) + " / ЛОВ " + Number(weapon.requiredDexterity)
                    + "   ·   Уклонение " + Multiplier(stats.DodgeSpeedMultiplier)
                    + (weapon.MeetsRequirements(stats.Strength, stats.Dexterity) ? "" : "  <color=#FF8EAF>ШТРАФ</color>") : "";
            }
        }

        public void PlayUpgrade(CharacterAttribute attribute)
        {
            switch (attribute)
            {
                case CharacterAttribute.Strength: strength.PlayUpgrade(); break;
                case CharacterAttribute.Dexterity: dexterity.PlayUpgrade(); break;
                case CharacterAttribute.Posture: posture.PlayUpgrade(); break;
                case CharacterAttribute.Vitality: vitality.PlayUpgrade(); break;
            }
            if (pointsFeedback) pointsFeedback.PlayUpgrade();
        }

        static string Number(float value, string format = "0")
            => value >= 1000000 ? (value / 1000000).ToString("0.#", CultureInfo.InvariantCulture) + "M" : value.ToString(format, CultureInfo.InvariantCulture);
        static string Multiplier(float value) => "×" + Number(value, "0.00");
    }
}
