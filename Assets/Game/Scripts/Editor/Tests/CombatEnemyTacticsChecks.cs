using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static partial class CombatPlayModeChecks
    {
        [MenuItem("Tools/Combat/Check Enemy Attack Variety")]
        public static void RunEnemyTactics()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (EditorApplication.isPlaying || scene.isDirty || scene.path != "Assets/Game/Scenes/ForestTest.unity")
                throw new InvalidOperationException("Open saved ForestTest in Edit Mode.");
            SessionState.SetBool("CombatPrototype.EnemyTactics", true);
            SessionState.SetBool(Pending, true);
            EditorApplication.EnterPlaymode();
        }

        static void TacticPositions(CharacterCombat player, CharacterCombat enemy, float distance = 1.7f)
        {
            Reset(player, enemy);
            Place(player, new Vector3(5, .04f, 29), Quaternion.identity);
            Place(enemy, new Vector3(5, .04f, 29 + distance), Quaternion.Euler(0, 180, 0));
        }

        static IEnumerator EnemyTacticsChecks()
        {
            System.IO.Directory.CreateDirectory("Captures/EnemyTactics");
            var input = Object.FindFirstObjectByType<PlayerController>();
            var player = input.GetComponent<CharacterCombat>();
            var spawner = Object.FindFirstObjectByType<BrainrotSpawner>();
            var camera = input.cameraRig;
            var feedback = Object.FindFirstObjectByType<CombatFeedback>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BrainrotContentSetup.Prefabs + "/Common/Pipi Kiwi.prefab");
            float healthMaximum = player.Health.maximum;
            bool inputBefore = input.enabled, spawnBefore = spawner.enabled, cameraBefore = camera.enabled;
            Vector3 cameraPosition = camera.transform.position; Quaternion cameraRotation = camera.transform.rotation;
            var randomBefore = UnityEngine.Random.state;
            GameObject actor = null;
            input.enabled = false; spawner.enabled = false;
            foreach (var existing in Object.FindObjectsByType<BrainrotEnemy>(FindObjectsSortMode.None)) Object.Destroy(existing.gameObject);
            player.Health.SetMaximum(1000); player.Health.Restore();
            yield return .2f;
            actor = Object.Instantiate(prefab, new Vector3(5, .04f, 30.7f), Quaternion.Euler(0, 180, 0));
            var brainrot = actor.GetComponent<BrainrotEnemy>(); brainrot.enabled = false; brainrot.ApplyLevel(1);
            brainrot.levelSizing = false; brainrot.ApplySize();
            var enemy = brainrot.Combat;
            var motion = enemy.transform.Find("Visual/Motion");
            try
            {
                var paths = AssetDatabase.FindAssets("t:Prefab", new[] { BrainrotContentSetup.Prefabs });
                Check(paths.Length == 70 && paths.All(g => {
                    var p = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g));
                    var ai = p.GetComponent<BrainrotEnemy>(); var c = p.GetComponent<CharacterCombat>();
                    return ai.attackInterval.y <= .8f && c.weapon.LightAttackCount == 4 && c.weapon.heavy.uninterruptible
                        && c.weapon.dodge.backward && c.weapon.dodge.left && c.weapon.dodge.right;
                }), "All70 enemies author faster cadence, four normal variants, dodges and armored AoE");
                camera.enabled = false;
                camera.transform.SetPositionAndRotation(new Vector3(10, 3.6f, 24.3f),
                    Quaternion.LookRotation(new Vector3(5, 1.1f, 30.1f) - new Vector3(10, 3.6f, 24.3f)));
                float rightYaw = 0, leftYaw = 0;
                for (int i = 0; i < enemy.weapon.LightAttackCount; i++)
                {
                    TacticPositions(player, enemy); yield return .15f;
                    float hp = player.Health.Current;
                    Check(enemy.TryAttackVariant(i), "Attack variant " + i + " starts its real Animator state");
                    float preparation = Mathf.Min(.28f, enemy.CurrentAttack.activeStart - .08f);
                    while (enemy.IsAttacking && enemy.AttackNormalizedTime < preparation) yield return null;
                    Check(player.Health.Current == hp && enemy.Animation.TryAttackTime(out _),
                        "Attack variant " + i + " has a harmless readable windup");
                    if (i == 1) rightYaw = Mathf.DeltaAngle(0, motion.localEulerAngles.y);
                    if (i == 2) leftYaw = Mathf.DeltaAngle(0, motion.localEulerAngles.y);
                    ScreenCapture.CaptureScreenshot("Captures/EnemyTactics/Attack_" + i + "_Preparation.png");
                    while (enemy.IsAttacking) yield return null;
                    Check(Mathf.Approximately(hp - player.Health.Current, enemy.weapon.LightAttack(i).healthDamage),
                        "Attack variant " + i + " damages once through actual contact sampling");
                    yield return .2f;
                }
                Check(rightYaw * leftYaw < 0, "Right and left attacks visibly prepare on opposite sides");

                TacticPositions(player, enemy); camera.enabled = true; yield return .5f;
                float restingFov = camera.GetComponent<Camera>().fieldOfView;
                float insideFov = restingFov, insideHP = player.Health.Current;
                Check(enemy.TryAttack(true) && enemy.HasAttackArmor, "AoE enters the protected attack timeline");
                while (enemy.AttackNormalizedTime < .25f) yield return null;
                float enemyHP = enemy.Health.Current;
                enemy.ReceiveHit(player, new AttackDefinition { healthDamage = 1, postureDamage = 0 }, enemy.AimPoint);
                enemy.Interrupt(.4f, true);
                Check(enemy.Health.Current < enemyHP && enemy.IsAttacking && enemy.HasAttackArmor
                    && !enemy.IsStaggered && !enemy.GetComponent<BrainrotKnockback>().IsActive,
                    "AoE takes damage but cannot be canceled, flinched or physically pushed by an ordinary hit");
                enemy.Posture.Add(enemy.Posture.maximum);
                Check(enemy.Posture.IsBroken && enemy.IsAttacking && enemy.Animation.TryAttackTime(out _),
                    "Posture break does not replace the protected AoE animation");
                while (enemy.AttackNormalizedTime < .55f) yield return null;
                Check(motion.localPosition.y > 2.5f && player.Health.Current == insideHP,
                    "AoE has a clear top hang before its damaging back-first drop");
                ScreenCapture.CaptureScreenshot("Captures/EnemyTactics/Slam_Hang.png");
                bool impactCaptured = false;
                while (enemy.IsAttacking)
                {
                    insideFov = Mathf.Min(insideFov, camera.GetComponent<Camera>().fieldOfView);
                    if (!impactCaptured && player.Health.Current < insideHP)
                    { ScreenCapture.CaptureScreenshot("Captures/EnemyTactics/Slam_Hit.png"); impactCaptured = true; }
                    yield return null;
                }
                Check(Mathf.Approximately(insideHP - player.Health.Current, enemy.weapon.heavy.healthDamage),
                    "Protected AoE still damages exactly once at the actual landing window");
                Check(enemy.Posture.IsBroken && !enemy.HasAttackArmor,
                    "An accumulated posture break becomes effective after the AoE finishes");
                yield return .5f;
                TacticPositions(player, enemy, brainrot.balance.SlamRadiusAt(brainrot.level) + 1.3f); yield return .5f;
                float outsideHP = player.Health.Current, outsideFov = camera.GetComponent<Camera>().fieldOfView;
                float outsideRest = outsideFov, minimumScale = 1;
                enemy.TryAttack(true);
                while (enemy.IsAttacking)
                {
                    outsideFov = Mathf.Min(outsideFov, camera.GetComponent<Camera>().fieldOfView);
                    minimumScale = Mathf.Min(minimumScale, Time.timeScale);
                    yield return null;
                }
                Check(player.Health.Current == outsideHP && minimumScale > .99f,
                    "Escaping the marked radius avoids AoE damage and hitstop");
                Check(outsideRest - outsideFov > .2f && restingFov - insideFov > (outsideRest - outsideFov) * 2,
                    "Nearby AoE miss gives a small camera accent while actual damage gives a much stronger one");
                TacticPositions(player, enemy); yield return .15f;
                float deflectedBefore = player.LastDeflectTime;
                enemy.TryAttack(true);
                while (enemy.IsAttacking && enemy.AttackNormalizedTime < .64f) yield return null;
                player.SetGuard(true);
                while (enemy.IsAttacking && enemy.AttackNormalizedTime < .78f) yield return null;
                Check(player.LastDeflectTime > deflectedBefore && enemy.IsAttacking && enemy.HasAttackArmor,
                    "A real-timeline parry protects the player without canceling the armored slam");
                player.SetGuard(false);
                while (enemy.IsAttacking) yield return null;
                TacticPositions(player, enemy); yield return .15f;
                enemy.TryAttack(true);
                enemy.ReceiveHit(player, new AttackDefinition { healthDamage = 99999 }, enemy.AimPoint);
                Check(enemy.Health.IsDead && !enemy.IsAttacking && !enemy.HasAttackArmor,
                    "Fatal damage still cancels an armored AoE");
                Object.Destroy(actor); actor = null; yield return null;

                actor = Object.Instantiate(prefab, new Vector3(5, .04f, 30.7f), Quaternion.Euler(0, 180, 0));
                brainrot = actor.GetComponent<BrainrotEnemy>(); brainrot.ApplyLevel(40); enemy = brainrot.Combat;
                brainrot.levelSizing = false; brainrot.ApplySize();
                brainrot.combatStyle = BrainrotCombatStyle.Bold; brainrot.seriesChance = 0; brainrot.coordinateGroup = false;
                brainrot.initialAttackDelay = new Vector2(10, 10); brainrot.slamChance = brainrot.aerialChance = 0;
                brainrot.reactiveDodgeChance = 0;
                TacticPositions(player, enemy); brainrot.SetHome(enemy.transform.position); yield return .2f;
                player.TryAttack(false); bool evaded = false;
                while (player.IsAttacking) { evaded |= enemy.IsDodging; yield return null; }
                Check(!evaded, "Enemy can let an incoming swing pass without attempting a dodge");
                yield return .15f;
                TacticPositions(player, enemy); brainrot.reactiveDodgeChance = 1;
                yield return .15f;
                player.TryAttack(false); evaded = false; Vector3 beforeDodge = enemy.transform.position;
                while (player.IsAttacking || enemy.IsDodging)
                { evaded |= enemy.IsDodging; yield return null; }
                Check(evaded && Vector3.Distance(beforeDodge, enemy.transform.position) > .5f,
                    "A delayed reactive dodge uses actual controlled movement and dodge animation");
                TacticPositions(player, enemy); yield return .15f;
                player.TryAttack(false); evaded = false;
                while (player.IsAttacking) { evaded |= enemy.IsDodging; yield return null; }
                Check(!evaded, "Reactive dodge cooldown prevents evading every subsequent player swing");
                Object.Destroy(actor); actor = null; yield return null;

                actor = Object.Instantiate(prefab, new Vector3(5, .04f, 30.7f), Quaternion.Euler(0, 180, 0));
                brainrot = actor.GetComponent<BrainrotEnemy>(); brainrot.ApplyLevel(40); enemy = brainrot.Combat;
                brainrot.levelSizing = false; brainrot.ApplySize();
                brainrot.combatStyle = BrainrotCombatStyle.Bold; brainrot.seriesChance = 0; brainrot.coordinateGroup = false;
                brainrot.slamChance = brainrot.aerialChance = brainrot.reactiveDodgeChance = 0;
                enemy.outgoingDamageMultiplier = enemy.outgoingPostureMultiplier = 0;
                TacticPositions(player, enemy); brainrot.SetHome(enemy.transform.position);
                UnityEngine.Random.InitState(8421);
                uint sequence = enemy.AttackSequence; var variants = new List<int>(); float until = Time.time + 6;
                while (Time.time < until)
                {
                    if (sequence != enemy.AttackSequence) { sequence = enemy.AttackSequence; variants.Add(brainrot.LastAttackVariant); }
                    yield return null;
                }
                Check(variants.Count >= 3, "Active enemy starts at least three attacks in six seconds at close range");
                Check(variants.Distinct().Count() >= 2 && !variants.Zip(variants.Skip(1), (a, b) => a == b).Any(equal => equal),
                    "AI mixes actual attack states without repeating the previous ordinary attack");
                Object.Destroy(actor); actor = null; yield return null;

                actor = Object.Instantiate(prefab, new Vector3(5, .04f, 30.7f), Quaternion.Euler(0, 180, 0));
                brainrot = actor.GetComponent<BrainrotEnemy>(); brainrot.ApplyLevel(40); enemy = brainrot.Combat;
                brainrot.levelSizing = false; brainrot.ApplySize();
                brainrot.combatStyle = BrainrotCombatStyle.Bold; brainrot.seriesChance = 0; brainrot.coordinateGroup = false;
                brainrot.slamChance = brainrot.reactiveDodgeChance = 0; brainrot.aerialChance = 1;
                TacticPositions(player, enemy); brainrot.SetHome(enemy.transform.position);
                bool retreated = false, launched = false; float maxHeight = 0; until = Time.time + 3;
                while (Time.time < until)
                {
                    retreated |= enemy.IsDodging && Vector3.Distance(enemy.transform.position, player.transform.position) > 2.2f;
                    if (enemy.IsAttacking && brainrot.LastAttackVariant == 3)
                    { launched = true; maxHeight = Mathf.Max(maxHeight, enemy.transform.Find("Visual/Motion").localPosition.y); }
                    if (launched && !enemy.IsAttacking) break;
                    yield return null;
                }
                Check(retreated && launched && maxHeight > 2,
                    "Aerial AI sequence retreats through a real dodge then jumps and dives with variant three");
            }
            finally
            {
                if (actor) Object.Destroy(actor);
                player.Health.SetMaximum(healthMaximum); player.Health.Restore();
                input.enabled = inputBefore; spawner.enabled = spawnBefore;
                camera.transform.SetPositionAndRotation(cameraPosition, cameraRotation); camera.enabled = cameraBefore;
                UnityEngine.Random.state = randomBefore;
            }
        }
    }
}
