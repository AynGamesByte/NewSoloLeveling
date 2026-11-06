using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static partial class CombatPlayModeChecks
    {
        [MenuItem("Tools/Combat/Check Combat Flow")]
        public static void RunCombatFlow()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (EditorApplication.isPlaying || scene.isDirty || scene.path != "Assets/Game/Scenes/ForestTest.unity")
                throw new InvalidOperationException("Open saved ForestTest in Edit Mode.");
            SessionState.SetBool("CombatPrototype.Flow", true);
            SessionState.SetBool(Pending, true);
            EditorApplication.EnterPlaymode();
        }

        static IEnumerator CombatFlowChecks()
        {
            var checks = new[] { FlowOnlyChecks(), EnemyTacticsChecks() };
            foreach (var check in checks)
            {
                try { while (check.MoveNext()) yield return check.Current; }
                finally { (check as IDisposable)?.Dispose(); }
            }
        }

        static IEnumerator FlowOnlyChecks()
        {
            Directory.CreateDirectory("Captures/CombatFlow");
            var input = Object.FindFirstObjectByType<PlayerController>();
            var player = input.GetComponent<CharacterCombat>();
            var camera = input.cameraRig;
            var spawner = Object.FindFirstObjectByType<BrainrotSpawner>();
            var feedback = Object.FindFirstObjectByType<CombatFeedback>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BrainrotContentSetup.Prefabs + "/Common/Pipi Kiwi.prefab");
            var actors = new List<GameObject>();
            float maximum = player.Health.maximum;
            bool inputBefore = input.enabled, spawnBefore = spawner.enabled, cameraBefore = camera.enabled;
            var cameraPosition = camera.transform.position; var cameraRotation = camera.transform.rotation;
            var randomBefore = UnityEngine.Random.state;
            input.enabled = false; spawner.enabled = false; camera.enabled = false;
            foreach (var ai in Object.FindObjectsByType<BrainrotEnemy>(FindObjectsSortMode.None)) Object.Destroy(ai.gameObject);
            player.Health.SetMaximum(1000); player.Health.Restore();
            yield return .2f;
            Func<Vector3, BrainrotEnemy> spawn = position => {
                var actor = Object.Instantiate(prefab, position, Quaternion.Euler(0, 180, 0)); actors.Add(actor);
                var ai = actor.GetComponent<BrainrotEnemy>(); ai.enabled = false; ai.ApplyLevel(40);
                ai.levelSizing = false; ai.ApplySize();
                ai.corpseLifetime = 100;
                ai.Combat.outgoingDamageMultiplier = ai.Combat.outgoingPostureMultiplier = 0;
                ai.coordinateGroup = true; ai.combatStyle = BrainrotCombatStyle.Bold;
                ai.slamChance = ai.aerialChance = ai.reactiveDodgeChance = ai.seriesChance = 0;
                ai.SetHome(position); return ai;
            };
            try
            {
                var authored = AssetDatabase.FindAssets("t:Prefab", new[] { BrainrotContentSetup.Prefabs })
                    .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)).GetComponent<BrainrotEnemy>()).ToArray();
                Check(authored.Length == 70 && authored.All(a => a.coordinateGroup && a.maxConcurrentAttackers == 2 && a.seriesChance > 0),
                    "All seventy brainrots have editable short-series and group pressure tuning");
                Check(authored.Select(a => a.combatStyle).Distinct().Count() == 4,
                    "All four combat dispositions are represented in the authored roster");
                var first = spawn(new Vector3(5, .04f, 30.7f)); var enemy = first.Combat;
                var second = spawn(new Vector3(9, .04f, 30.7f));
                TacticPositions(player, enemy); yield return .15f;
                Check(player.TryAttack(false), "Crowd feedback fixture starts a real player swing");
                float hp = enemy.Health.Current;
                enemy.ReceiveHit(player, new AttackDefinition { healthDamage = 1 }, enemy.AimPoint);
                int visuals = feedback.ActiveVisuals; float stop = feedback.HitStopEndsAt;
                Check(enemy.Health.Current < hp && feedback.SwingAccentCount == 1,
                    "First damaged target receives HP damage and claims the swing accent");
                yield return null;
                second.Combat.ReceiveHit(player, new AttackDefinition { healthDamage = 1 }, second.Combat.AimPoint);
                Check(feedback.SwingAccentCount == 1 && feedback.HitStopEndsAt <= stop + .001f && feedback.ActiveVisuals > visuals,
                    "Another target retains its contact VFX without restarting camera or extending hit-stop");
                enemy.ReceiveHit(player, new AttackDefinition { healthDamage = 999999 }, enemy.AimPoint);
                float deathStop = feedback.HitStopEndsAt;
                Check(enemy.Health.IsDead && feedback.SwingAccentCount == 2,
                    "First kill upgrades an ordinary contact to the higher-priority finishing accent");
                second.Combat.ReceiveHit(player, new AttackDefinition { healthDamage = 999999 }, second.Combat.AimPoint);
                Check(second.Combat.Health.IsDead && feedback.SwingAccentCount == 2 && feedback.HitStopEndsAt <= deathStop + .001f
                    && deathStop <= stop + feedback.swingHitStopBudget + .003f,
                    "Multiple deaths preserve individual reactions within one bounded swing hit-stop window");
                while (player.IsAttacking) yield return null;
                yield return .15f;
                foreach (var a in actors) Object.Destroy(a); actors.Clear(); yield return null;

                first = spawn(new Vector3(5, .04f, 31.7f)); enemy = first.Combat;
                TacticPositions(player, enemy, 2.7f);
                camera.transform.SetPositionAndRotation(new Vector3(10, 3.5f, 23), Quaternion.LookRotation(new Vector3(-5, -2, 7)));
                input.enabled = true; Cursor.lockState = CursorLockMode.None;
                yield return .3f;
                float radius = player.hitDetection.ContactRadius, reach = player.weapon.light.forwardTravel;
                bool approachStarted = player.TryAttack(false);
                Check(approachStarted && player.AssistedTarget == enemy && player.PlannedAssistTravel > .05f,
                    "A grounded player acquires a visible forward target for a short approach"
                    + (approachStarted && player.AssistedTarget == enemy && player.PlannedAssistTravel > .05f ? "" :
                        $" (started={approachStarted}, grounded={input.Grounded}, ui={input.UIInputBlocked}, enabled={player.attackAssist}, target={player.AssistedTarget}, travel={player.PlannedAssistTravel}, viewport={camera.GetComponent<Camera>().WorldToViewportPoint(enemy.AimPoint)})"));
                while (player.IsAttacking) yield return null;
                Check(player.AssistTravelled > .05f && player.AssistTravelled <= player.assistMaxTravel + .02f
                    && player.hitDetection.ContactRadius == radius && player.weapon.light.forwardTravel == reach,
                    "Approach moves the real controller within its cap without enlarging attack geometry");
                ScreenCapture.CaptureScreenshot("Captures/CombatFlow/Approach.png"); yield return null;

                input.enabled = false; TacticPositions(player, enemy, -2.7f); input.enabled = true; Cursor.lockState = CursorLockMode.None;
                yield return .15f;
                player.TryAttack(false);
                Check(player.AssistedTarget == enemy && player.PlannedAssistTravel <= player.assistMaxTravel,
                    "Freeflow can acquire a nearby rear opponent without manual lock");
                while (player.IsAttacking) yield return null;

                input.enabled = false; TacticPositions(player, enemy, 2.7f); input.enabled = true; Cursor.lockState = CursorLockMode.None;
                yield return .15f;
                var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); actors.Add(wall); wall.layer = 10;
                wall.transform.position = new Vector3(5, 1, 30.1f); wall.transform.localScale = new Vector3(3, 2, .2f); Physics.SyncTransforms();
                player.TryAttack(false);
                Check(!player.AssistedTarget && player.PlannedAssistTravel == 0, "A solid obstruction prevents approach assistance");
                while (player.IsAttacking) yield return null;
                Object.Destroy(wall); actors.Remove(wall); yield return null;

                input.enabled = false; TacticPositions(player, enemy, 2.7f); input.enabled = true; Cursor.lockState = CursorLockMode.None;
                yield return .15f;
                typeof(PlayerController).GetMethod("Move", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    .Invoke(input, new object[] { Vector3.right, false });
                player.TryAttack(false);
                Check(player.AssistedTarget == enemy && player.PlannedAssistTravel <= player.assistMaxTravel,
                    "Lateral input permits a bounded approach when only one nearby opponent is available");
                while (player.IsAttacking) yield return null;
                input.SetUIInputBlocked(true); player.TryAttack(false);
                Check(player.PlannedAssistTravel == 0, "UI input blocking prevents approach assistance");
                while (player.IsAttacking) yield return null;
                input.SetUIInputBlocked(false); yield return null;

                input.enabled = false; TacticPositions(player, enemy, 2.5f); input.enabled = true; Cursor.lockState = CursorLockMode.None;
                yield return .15f;
                player.TryAttack(false);
                while (player.IsAttacking && player.AttackNormalizedTime < player.CurrentAttack.activeStart) yield return null;
                enemy.ReceiveHit(player, new AttackDefinition { healthDamage = 999999 }, enemy.AimPoint);
                while (player.IsAttacking) yield return null;
                second = spawn(player.transform.position + new Vector3(Mathf.Sin(44 * Mathf.Deg2Rad), 0, Mathf.Cos(44 * Mathf.Deg2Rad)) * 2.6f);
                Check(player.TryAttack(false) && player.AssistedTarget == second.Combat,
                    "An attributed kill helps the next requested attack acquire a new forward target");
                while (player.IsAttacking) yield return null;
                Object.Destroy(second.gameObject); actors.Remove(second.gameObject); yield return null;

                input.enabled = false; TacticPositions(player, enemy); yield return .15f;
                player.SetGuard(true); float speed = player.EffectiveAttackSpeed;
                var result = player.ReceiveHit(enemy, new AttackDefinition { healthDamage = 1 }, player.AimPoint);
                Check(result == HitResult.Deflected && player.ParryFollowupReady, "Successful parry opens a brief normal-attack continuation");
                Check(!player.TryAttack(false), "Parry follow-up still requires releasing guard");
                player.SetGuard(false);
                Check(player.TryAttack(false) && player.IsParryFollowup && player.EffectiveAttackSpeed == speed,
                    "The next light attack consumes parry readiness without a damage or playback-speed modifier");
                while (player.IsAttacking) yield return null;
                yield return .15f;
                player.TryAttack(false);
                Check(!player.IsParryFollowup, "Parry continuation is consumed once");
                while (player.IsAttacking) yield return null;

                // Four real actors: attack reservations include windup and series/aerial preparation.
                Object.Destroy(first.gameObject); actors.Remove(first.gameObject); yield return null;
                player.Respawn(); Place(player, new Vector3(5, .04f, 29), Quaternion.identity);
                var group = new List<BrainrotEnemy>(); var starts = new List<Vector3>();
                for (int i = 0; i < 4; i++)
                {
                    float angle = i * Mathf.PI * .5f;
                    var ai = spawn(player.transform.position + new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * 1.7f);
                    ai.initialAttackDelay = new Vector2(.03f, .03f); group.Add(ai); starts.Add(ai.transform.position); ai.enabled = true;
                }
                int peak = 0; bool waitingMoved = false, captured = false; var participated = new HashSet<BrainrotEnemy>();
                float until = Time.time + 5;
                while (Time.time < until)
                {
                    int busy = group.Count(a => a.OccupiesPressureSlot); peak = Mathf.Max(peak, busy);
                    for (int i = 0; i < group.Count; i++)
                    {
                        if (group[i].Combat.AttackSequence > 0) participated.Add(group[i]);
                        waitingMoved |= group[i].WaitingForPressureSlot && Vector3.Distance(starts[i], group[i].transform.position) > .12f;
                    }
                    if (!captured && busy == 2 && waitingMoved)
                    { ScreenCapture.CaptureScreenshot("Captures/CombatFlow/GroupPressure.png"); captured = true; }
                    yield return null;
                }
                Check(peak == 2, "Four nearby enemies reserve no more than two simultaneous attack slots");
                Check(waitingMoved, "Waiting enemies actually reposition instead of standing in a queue");
                Check(participated.Count >= 3, "Group turns rotate rather than permanently starving the waiting enemies");
                until = Time.time + 2;
                while (!group.Any(a => a.OccupiesPressureSlot) && Time.time < until) yield return null;
                var victim = group.First(a => a.OccupiesPressureSlot);
                victim.Combat.ReceiveHit(player, new AttackDefinition { healthDamage = 999999 }, victim.Combat.AimPoint);
                Check(!victim.OccupiesPressureSlot, "A killed attacker releases its group reservation immediately");
                foreach (var ai in group) { Object.Destroy(ai.gameObject); actors.Remove(ai.gameObject); } yield return null;

                first = spawn(new Vector3(5, .04f, 30.7f)); enemy = first.Combat;
                TacticPositions(player, enemy); first.SetHome(enemy.transform.position);
                first.coordinateGroup = false; first.seriesChance = 1; first.repositionSpeed = 0;
                first.initialAttackDelay = new Vector2(.02f, .02f); first.attackInterval = new Vector2(.5f, .5f);
                first.seriesGap = new Vector2(.1f, .1f); first.seriesRecovery = new Vector2(.6f, .6f); first.enabled = true;
                until = Time.time + 6; uint firstSequence = 0, secondSequence = 0; int firstVariant = -1, secondVariant = -1;
                float intermission = -1, secondStarted = -1; bool recovered = false;
                while (Time.time < until)
                {
                    if (enemy.IsAttacking && firstSequence == 0) { firstSequence = enemy.AttackSequence; firstVariant = first.LastAttackVariant; }
                    if (firstSequence > 0 && first.SeriesPending && !enemy.IsAttacking && intermission < 0) intermission = Time.time;
                    if (first.SeriesStep == 2 && secondSequence == 0)
                    { secondSequence = enemy.AttackSequence; secondVariant = first.LastAttackVariant; secondStarted = Time.time; }
                    if (secondSequence > 0 && !enemy.IsAttacking && first.SeriesRecoveryUntil > Time.time) { recovered = true; break; }
                    yield return null;
                }
                Check(firstSequence > 0 && secondSequence == firstSequence + 1 && firstVariant != secondVariant,
                    "A short AI series performs exactly two different real attack animations");
                Check(intermission > 0 && secondStarted - intermission >= .075f && secondStarted - intermission < .3f,
                    "The second attack follows a readable short inter-hit gap");
                Check(recovered && first.SeriesRecoveryUntil - Time.time > .9f && !first.SeriesPending,
                    "A finished two-hit series exposes a longer recovery window");
                until = Time.time + 3;
                while (Time.time < until && !first.SeriesPending) yield return null;
                Check(first.SeriesPending, "Interruption fixture reaches the first attack of another series");
                enemy.Interrupt(.4f, true); yield return null;
                Check(!first.SeriesPending && !enemy.IsAttacking, "Interrupting the first strike cancels its queued continuation");
            }
            finally
            {
                foreach (var a in actors) if (a) Object.Destroy(a);
                player.Health.SetMaximum(maximum); player.Health.Restore();
                input.enabled = inputBefore; spawner.enabled = spawnBefore;
                camera.transform.SetPositionAndRotation(cameraPosition, cameraRotation); camera.enabled = cameraBefore;
                UnityEngine.Random.state = randomBefore;
            }
            yield return .2f;
        }
    }
}
