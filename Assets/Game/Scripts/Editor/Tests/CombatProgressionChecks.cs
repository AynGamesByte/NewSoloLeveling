using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace SoloLeveling.Combat.Editor
{
    public static partial class CombatPlayModeChecks
    {
        [MenuItem("Tools/Combat/Check Character Progression")]
        public static void RunProgression()
        {
            if (EditorApplication.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)
                throw new System.InvalidOperationException("Progression checks require a clean scene in Edit Mode.");
            EditorSceneManager.OpenScene(CombatSceneBuilder.ScenePath);
            SessionState.SetBool("CombatPrototype.Progression", true);
            SessionState.SetBool(Pending, true);
            EditorApplication.EnterPlaymode();
        }
        static IEnumerator ProgressionOnly()
        {
            yield return .4f;
            var input = Object.FindFirstObjectByType<PlayerController>(); input.enabled = false;
            var ai = Object.FindFirstObjectByType<EnemyAI>(); ai.enabled = false;
            originalKeyboard = Keyboard.current; originalMouse = Mouse.current;
            testKeyboard = InputSystem.AddDevice<Keyboard>("ProgressionChecks");
            testMouse = InputSystem.AddDevice<Mouse>("ProgressionChecksMouse");
            var checks = ProgressionChecks(input.GetComponent<CharacterCombat>(), ai.GetComponent<CharacterCombat>());
            try { while (checks.MoveNext()) yield return checks.Current; }
            finally { (checks as System.IDisposable)?.Dispose(); }
        }
        // Part of the existing actual-Animator core suite, not a second runner.
        static IEnumerator ProgressionChecks(CharacterCombat player, CharacterCombat enemy)
        {
            Check(player.Stats && player.Progression, "Player has the authored stats and progression components");
            var ui = Object.FindFirstObjectByType<CharacterProgressionUI>();
            Check(ui && ui.panel && !ui.IsOpen, "Editable character panel is authored and initially closed");
            var actor = new GameObject("Temporary progression checks");
            var config = ScriptableObject.CreateInstance<CharacterProgressionData>();
            var weapon = Object.Instantiate(player.weapon);
            var defenderWeapon = Object.Instantiate(enemy.weapon);
            var originalWeapon = player.weapon; var originalDefenderWeapon = enemy.weapon;
            string attributesBefore = JsonUtility.ToJson(player.Stats);
            string progressionBefore = JsonUtility.ToJson(player.Progression);
            int rewardBefore = enemy.experienceReward;
            bool respawnBefore = enemy.autoRespawn;
            try
            {
                enemy.autoRespawn = false;
                var stats = actor.AddComponent<CharacterStats>();
                stats.Configure(config);
                var progression = actor.AddComponent<CharacterProgression>();
                stats.Initialize();
                var health = actor.GetComponent<Health>(); var posture = actor.GetComponent<Posture>();
                Check(health.Current == 120 && posture.maximum == 100, "Initial reference attributes preserve authored HP and posture");
                progression.AddExperience(99);
                Check(progression.Level == 1 && progression.Experience == 99 && progression.UnspentPoints == 0,
                    "XP below threshold does not award a level or points");
                progression.AddExperience(151);
                Check(progression.Level == 3 && progression.Experience == 0 && progression.UnspentPoints == 2,
                    "One reward can cross multiple levels and retain exact XP remainder");
                progression.AddExperience(451);
                Check(progression.Level == 5 && progression.Experience == 1 && progression.UnspentPoints == 4,
                    "Increasing XP requirements and unspent points accumulate correctly");
                progression.AddExperience(-1); progression.AddExperience(0);
                Check(progression.Experience == 1 && !progression.TrySpendPoint((CharacterAttribute)99)
                    && progression.UnspentPoints == 4, "Invalid XP and attribute requests cannot change progression");
                health.Damage(20); posture.Add(100);
                Check(progression.TrySpendPoint(CharacterAttribute.Vitality) && health.maximum == 130 && health.Current == 100,
                    "Vitality increases maximum HP without healing current HP");
                Check(progression.TrySpendPoint(CharacterAttribute.Posture) && posture.maximum == 105
                    && posture.Current == 100 && posture.IsBroken, "Posture allocation preserves accumulated pressure and an existing break");
                Check(progression.TrySpendPoint(CharacterAttribute.Strength)
                    && progression.TrySpendPoint(CharacterAttribute.Dexterity)
                    && stats.Strength == 11 && stats.Dexterity == 11 && progression.UnspentPoints == 0,
                    "Points can be assigned independently to all four attributes");
                Check(!progression.TrySpendPoint(CharacterAttribute.Strength) && stats.Strength == 11,
                    "An exhausted point budget rejects further allocations");
                stats.Initialize(); actor.SetActive(false); actor.SetActive(true);
                Check(health.Current == 100 && posture.IsBroken && progression.Level == 5,
                    "Repeated initialization and reenable neither refill resources nor reset progression");
                health.Damage(999); progression.AddExperience(300); progression.TrySpendPoint(CharacterAttribute.Vitality);
                Check(health.IsDead && health.Current == 0 && health.maximum == 140,
                    "Vitality allocation cannot resurrect a dead character");

                // Exercise the overflow-sensitive constant-cost path with its largest supported reward.
                var largeActor = new GameObject("Temporary large XP checks");
                try
                {
                    config.firstLevelExperience = 1; config.experienceIncreasePerLevel = 0;
                    config.pointsPerLevel = 2;
                    largeActor.AddComponent<CharacterStats>().Configure(config);
                    var largeProgression = largeActor.AddComponent<CharacterProgression>();
                    largeProgression.AddExperience(int.MaxValue);
                    Check(largeProgression.Level == int.MaxValue && largeProgression.UnspentPoints == 4294967292L
                        && largeProgression.IsMaxLevel && largeProgression.ExperienceToNextLevel == 0,
                        "Large constant-cost XP rewards finish with no integer overflow or per-level loop");
                }
                finally { Object.Destroy(largeActor); }

                weapon.requiredStrength = 10; weapon.requiredDexterity = 10;
                weapon.strengthDamageScaling = .02f; weapon.dexterityDamageScaling = .03f;
                Check(weapon.StrengthSpeed(0) < 1 && weapon.StrengthSpeed(10) == 1 && weapon.StrengthSpeed(1000) == 1,
                    "Strength removes the weapon speed penalty at its requirement and never exceeds normal speed");
                Check(weapon.DamageMultiplier(20, 10) > weapon.DamageMultiplier(10, 10)
                    && weapon.DamageMultiplier(10, 20) > weapon.DamageMultiplier(10, 10),
                    "Weapon damage supports independent Strength and Dexterity scaling");
                weapon.dexterityDamageScaling = 0;
                Check(weapon.DamageMultiplier(10, 20) == weapon.DamageMultiplier(10, 10),
                    "Zero scaling coefficient excludes an attribute from weapon damage");
                weapon.requiredDexterity = 20;
                Check(!weapon.MeetsRequirements(10, 10) && weapon.DamageMultiplier(10, 10) < 1
                    && weapon.StrengthSpeed(10) == 1, "Insufficient Dexterity penalizes damage while leaving attack speed unchanged");
                weapon.dexterityDamageScaling = .03f;
                player.weapon = weapon; enemy.weapon = defenderWeapon;
                Reset(player, enemy);
                Check(player.TryEquipWeapon(weapon, player.Animation.animator.runtimeAnimatorController),
                    "Weapon equip remains available even when attributes do not meet its requirements");
                weapon.requiredDexterity = 0;
                weapon.requiredStrength = player.Strength + 10;
                Check(player.TryEquipWeapon(weapon, player.Animation.animator.runtimeAnimatorController),
                    "A Strength requirement is an efficiency penalty rather than an equip restriction");
                weapon.requiredStrength = 10;
                var strike = new AttackDefinition { healthDamage = 10, postureDamage = 4 };
                Reset(player, enemy);
                float before = enemy.Health.Current;
                enemy.ReceiveHit(player, strike, enemy.AimPoint);
                Check(Mathf.Approximately(before - enemy.Health.Current, 10 * player.WeaponDamageMultiplier),
                    "Direct combat HP damage uses the attacker's calculated weapon damage");
                Reset(player, enemy); defenderWeapon.blockChipFraction = .5f;
                enemy.SetGuard(true); enemy.ReceiveHit(player, strike, enemy.AimPoint); // consumes deflect
                enemy.SetGuard(false); enemy.SetGuard(true); // cooldown prevents rearming
                before = enemy.Health.Current;
                Check(enemy.ReceiveHit(player, strike, enemy.AimPoint) == HitResult.Blocked
                    && Mathf.Approximately(before - enemy.Health.Current, 5 * player.WeaponDamageMultiplier),
                    "Chip damage uses the same calculated attack damage before the defender's block fraction");

                Reset(player, enemy); player.SetGuard(true);
                Check(player.ReceiveHit(enemy, strike, player.AimPoint) == HitResult.Deflected,
                    "Ordinary fixed-window parry remains the sole successful parry result");
                float initialParryDamage = enemy.Posture.Current;
                float initialSpeed = player.EffectiveAttackSpeed, window = player.deflectWindow;
                float dodgeDuration = player.weapon.dodge.duration;
                float moveSpeed = player.GetComponent<PlayerController>().EffectiveRunSpeed;
                player.Progression.AddExperience((int)player.Progression.ExperienceToNextLevel);
                Check(player.Progression.TrySpendPoint(CharacterAttribute.Dexterity), "Earned level point can increase player Dexterity");
                Reset(player, enemy); player.SetGuard(true); player.ReceiveHit(enemy, strike, player.AimPoint);
                Check(enemy.Posture.Current > initialParryDamage && player.EffectiveAttackSpeed > initialSpeed
                    && player.deflectWindow == window && player.weapon.dodge.duration == dodgeDuration
                    && player.GetComponent<PlayerController>().EffectiveRunSpeed > moveSpeed,
                    "Dexterity raises action speed and parry pressure while authored dodge distance/timing fractions and parry window remain fixed");

                enemy.experienceReward = 7;
                var lethal = new AttackDefinition { healthDamage = 100000, postureDamage = 0 };
                Reset(player, enemy);
                long xpBefore = player.Progression.Experience;
                enemy.ReceiveHit(player, lethal, enemy.AimPoint);
                enemy.ReceiveHit(player, lethal, enemy.AimPoint);
                Check(player.Progression.Experience == xpBefore + 7, "A lethal hit grants XP once; further hits on a corpse grant none");
                enemy.Respawn(); enemy.ReceiveHit(player, strike, enemy.AimPoint);
                xpBefore = player.Progression.Experience;
                enemy.Health.Damage(100000);
                Check(player.Progression.Experience == xpBefore, "An unrelated death cannot reuse an earlier nonlethal attack's attribution");
                Reset(player, enemy); enemy.Posture.Add(enemy.Posture.maximum);
                xpBefore = player.Progression.Experience;
                Check(player.TryAttack(false), "Actual animation can start a deathblow against the broken enemy");
                while (player.IsAttacking) yield return null;
                Check(enemy.Health.IsDead && player.Progression.Experience == xpBefore + 7,
                    "An animation-timed deathblow grants the same single death reward");
                Reset(player, enemy); enemy.experienceReward = 0;
                xpBefore = player.Progression.Experience;
                enemy.ReceiveHit(player, lethal, enemy.AimPoint);
                Check(player.Progression.Experience == xpBefore, "Zero-reward training targets do not award XP");
                int levelBefore = player.Progression.Level, dexterityBefore = player.Stats.Dexterity;
                player.Respawn();
                Check(player.Progression.Level == levelBefore && player.Progression.Experience == xpBefore
                    && player.Stats.Dexterity == dexterityBefore, "Respawn preserves level, XP and allocated attributes");

                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.C)); yield return .05f;
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState()); yield return .05f;
                Check(ui.IsOpen && player.GetComponent<PlayerController>().UIInputBlocked && Cursor.lockState == CursorLockMode.None,
                    "C opens the authored panel, releases the pointer and blocks gameplay input");
                player.Progression.AddExperience((int)player.Progression.ExperienceToNextLevel);
                int strengthBefore = player.Stats.Strength;
                long pointsBefore = player.Progression.UnspentPoints;
                Vector2 buttonPosition = RectTransformUtility.WorldToScreenPoint(null,
                    ui.strengthButton.GetComponent<RectTransform>().TransformPoint(
                        ui.strengthButton.GetComponent<RectTransform>().rect.center));
                InputSystem.QueueStateEvent(testMouse, new MouseState { position = buttonPosition }); yield return .05f;
                InputSystem.QueueStateEvent(testMouse, new MouseState { position = buttonPosition }.WithButton(MouseButton.Left)); yield return .05f;
                InputSystem.QueueStateEvent(testMouse, new MouseState { position = buttonPosition }); yield return .05f;
                Check(player.Stats.Strength == strengthBefore + 1 && player.Progression.UnspentPoints == pointsBefore - 1
                    && ui.strengthValue.text.Contains(player.Stats.Strength.ToString()),
                    "A real mouse click on the uGUI allocation button spends one point and refreshes its value");
                ScreenCapture.CaptureScreenshot(System.IO.Path.ChangeExtension(activeReportPath, ".panel.png")); yield return .1f;
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.Escape)); yield return .05f;
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState()); yield return .05f;
                Check(!ui.IsOpen && !player.GetComponent<PlayerController>().UIInputBlocked,
                    "Escape closes the character panel and restores gameplay input");
            }
            finally
            {
                if (ui) ui.SetOpen(false);
                JsonUtility.FromJsonOverwrite(attributesBefore, player.Stats);
                JsonUtility.FromJsonOverwrite(progressionBefore, player.Progression);
                player.Health.SetMaximum(player.Stats.MaximumHealth);
                player.Posture.SetMaximum(player.Stats.MaximumPosture);
                player.weapon = originalWeapon; enemy.weapon = originalDefenderWeapon;
                enemy.experienceReward = rewardBefore;
                enemy.autoRespawn = respawnBefore;
                Reset(player, enemy, 6);
                Object.Destroy(actor); Object.Destroy(config); Object.Destroy(weapon); Object.Destroy(defenderWeapon);
                if (testKeyboard != null) InputSystem.QueueStateEvent(testKeyboard, new KeyboardState());
            }
        }
    }
}
