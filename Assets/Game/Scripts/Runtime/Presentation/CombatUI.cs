using UnityEngine;
using UnityEngine.UI;

namespace SoloLeveling.Combat
{
    public sealed class CombatUI : MonoBehaviour
    {
        public CharacterCombat player;
        public CharacterCombat enemy;
        public PlayerController controller;
        public Camera worldCamera;
        public Image playerHealth, playerPosture, enemyHealth, enemyPosture;
        public Text playerNumbers, enemyNumbers, enemyStatus, debug, notice, prompt, lockMarker, telegraph;
        public Image flash;
        public RectTransform canvasRect;
        public Text weaponLabel;
        [Header("Optional nearby-enemy readout (forest)")]
        public bool selectNearbyEnemy;
        [Min(1)] public float enemyReadoutRange = 16;
        public GameObject[] enemyReadoutObjects;
        WeaponSwitcher weaponSwitcher;
        float nextEnemySearch;
        void Start() { if (player) weaponSwitcher = player.GetComponent<WeaponSwitcher>(); }
        void Update()
        {
            if (!player || (!selectNearbyEnemy && !enemy)) return;
            if (selectNearbyEnemy) SelectEnemy();
            if (weaponLabel && weaponSwitcher)
            {
                string pending = weaponSwitcher.PendingIndex >= 0 ? "  > " + weaponSwitcher.weapons[weaponSwitcher.PendingIndex].displayName : "";
                weaponLabel.text = $"WEAPON  [{weaponSwitcher.CurrentIndex + 1}]  {weaponSwitcher.CurrentName}{pending}\n1 Trident   2 Dual Axes   3 Dual Great Shield   4 Gauntlets\n5 Great Sword   6 Lance   7 Oathkeeper   8 Requiem";
            }
            playerHealth.fillAmount = player.Health.Fraction; playerPosture.fillAmount = player.Posture.Fraction;
            playerNumbers.text = $"HP {player.Health.Current:0}/{player.Health.maximum:0}     POSTURE {player.Posture.Current:0}/{player.Posture.maximum:0}";
            if (enemy)
            {
                enemyHealth.fillAmount = enemy.Health.Fraction; enemyPosture.fillAmount = enemy.Posture.Fraction;
                var brainrot = enemy.GetComponent<BrainrotEnemy>();
                enemyNumbers.text = brainrot ? $"{enemy.Health.Current:0}/{enemy.Health.maximum:0} HP   /   {enemy.Posture.Current:0}/{enemy.Posture.maximum:0} POSTURE" :
                    $"{enemy.Health.Current:0} HP   /   {enemy.Posture.Current:0} POSTURE";
                enemyStatus.text = enemy.Health.IsDead ? (enemy.autoRespawn ? "DEFEATED · RESPAWNING" : "DEFEATED") : enemy.HasAttackArmor ?
                    (enemy.Posture.IsBroken ? $"UNSTOPPABLE SLAM · DAMAGE ×{enemy.brokenDamageMultiplier:0.#}" : "UNSTOPPABLE SLAM") : enemy.Posture.IsBroken ?
                    (enemy.allowDeathblow ? "POSTURE BROKEN · DEATHBLOW AVAILABLE" : $"STUNNED · DAMAGE ×{enemy.brokenDamageMultiplier:0.#}") :
                    brainrot ? $"{brainrot.displayName} · LV {brainrot.level}" : "R15 · TRAINING SENTINEL";
                if (brainrot && brainrot.IsEmpowered) enemyStatus.text = "EMPOWERED · " + enemyStatus.text;
                enemyStatus.color = enemy.Posture.IsBroken ? new Color(1, .36f, .18f)
                    : brainrot && brainrot.IsEmpowered ? new Color(1, .78f, .28f) : Color.white;
            }
            debug.text = $"ATTACK SPEED  ×{player.EffectiveAttackSpeed:0.00}   RUN {(controller ? controller.EffectiveRunSpeed : 0):0.0}\nSTR {player.Strength:0} / REQ {player.weapon.requiredStrength:0}   DEX {player.Dexterity:0} / {player.weapon.requiredDexterity:0}\n{player.State}   ·   {player.Phase}\nANIMATION {Mathf.Clamp01(player.AttackNormalizedTime) * 100:0}%   ·   {player.LastResult}";
            float deflectAge = Time.time - player.LastDeflectTime;
            notice.text = player.Health.IsDead ? "YOU FELL · RETURNING TO TRAINING" : player.Posture.IsBroken ? "GUARD BROKEN" : deflectAge < .7f ? "DEFLECT" : "";
            notice.color = player.Posture.IsBroken || player.Health.IsDead ? new Color(1, .35f, .22f) : new Color(1, .83f, .28f);
            flash.color = new Color(1, .78f, .24f, deflectAge < .2f ? Mathf.Lerp(.13f, 0, deflectAge / .2f) : 0);
            prompt.text = controller.UIInputBlocked ? "" : Cursor.lockState != CursorLockMode.Locked ? "CLICK TO CAPTURE MOUSE" : player.FindDeathblowTarget() ? "[ LMB ]  DEATHBLOW" : "";
            lockMarker.text = controller.LockTarget ? "[ + ]" : "";
            if (controller.LockTarget) WorldLabel(lockMarker, controller.LockTarget.AimPoint + Vector3.up * .35f);
            bool windup = enemy && enemy.IsAttacking && enemy.Phase == AttackPhase.Windup;
            telegraph.text = windup ? (enemy.CurrentAttack.areaRadius > 0 ? "!  AREA SLAM" : enemy.CurrentAttack == enemy.weapon.heavy ? "!  HEAVY" : "!  STRIKE") : "";
            if (windup)
            {
                telegraph.color = enemy.CurrentAttack.telegraphColor;
                WorldLabel(telegraph, enemy.AimPoint + Vector3.up * 1.1f);
            }
        }
        void SelectEnemy()
        {
            if (controller && controller.LockTarget && !controller.LockTarget.Health.IsDead) enemy = controller.LockTarget;
            else if (Time.time >= nextEnemySearch || !enemy || enemy.Health.IsDead ||
                (enemy.transform.position - player.transform.position).sqrMagnitude > enemyReadoutRange * enemyReadoutRange)
            {
                nextEnemySearch = Time.time + .2f;
                enemy = null;
                float nearest = enemyReadoutRange * enemyReadoutRange;
                foreach (var candidate in CharacterCombat.All)
                {
                    if (!candidate || candidate.team == player.team || candidate.Health.IsDead) continue;
                    float distance = (candidate.transform.position - player.transform.position).sqrMagnitude;
                    if (distance < nearest) { nearest = distance; enemy = candidate; }
                }
            }
            if (enemyReadoutObjects == null) return;
            bool visible = enemy;
            for (int i = 0; i < enemyReadoutObjects.Length; i++)
                if (enemyReadoutObjects[i] && enemyReadoutObjects[i].activeSelf != visible)
                    enemyReadoutObjects[i].SetActive(visible);
        }
        void WorldLabel(Text label, Vector3 point)
        {
            Vector3 viewport = worldCamera.WorldToViewportPoint(point);
            label.enabled = viewport.z > 0;
            label.rectTransform.anchoredPosition = new Vector2((viewport.x - .5f) * canvasRect.rect.width, (viewport.y - .5f) * canvasRect.rect.height);
        }
    }
}
