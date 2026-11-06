using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static partial class CombatPlayModeChecks
    {
        [MenuItem("Tools/Combat/Check Freeflow Enemy Pressure")]
        public static void RunPressure()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (EditorApplication.isPlaying || scene.isDirty || scene.path != "Assets/Game/Scenes/ForestTest.unity")
                throw new InvalidOperationException("Open saved ForestTest in Edit Mode.");
            SessionState.SetBool("CombatPrototype.Pressure", true); SessionState.SetBool(Pending, true);
            EditorApplication.EnterPlaymode();
        }

        static IEnumerator PressureChecks()
        {
            Directory.CreateDirectory("Captures/FreeflowPressure");
            var input = Object.FindFirstObjectByType<PlayerController>(); var player = input.GetComponent<CharacterCombat>();
            var spawner = Object.FindFirstObjectByType<BrainrotSpawner>(); var switcher = player.GetComponent<WeaponSwitcher>();
            var camera = input.cameraRig; var feedback = Object.FindFirstObjectByType<CombatFeedback>();
            bool inputBefore = input.enabled, spawnBefore = spawner.enabled;
            bool baseModeBefore = input.BaseSpeedModeEnabled;
            bool cameraBefore = camera.enabled; Vector3 cameraPosition = camera.transform.position; Quaternion cameraRotation = camera.transform.rotation;
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var str = typeof(CharacterStats).GetField("strength", flags); var dex = typeof(CharacterStats).GetField("dexterity", flags);
            var levelField = typeof(CharacterProgression).GetField("level", flags);
            int oldStr = player.Stats.Strength, oldDex = player.Stats.Dexterity, oldWeapon = switcher.CurrentIndex;
            string oldProgression = JsonUtility.ToJson(player.Progression);
            var random = UnityEngine.Random.state;
            var actors = new List<BrainrotEnemy>(); GameObject wall = null;
            input.enabled = spawner.enabled = false;
            foreach (var old in Object.FindObjectsByType<BrainrotEnemy>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.Destroy(old.gameObject);
            str.SetValue(player.Stats, 10); dex.SetValue(player.Stats, 10); levelField.SetValue(player.Progression, 10);
            player.Respawn(); switcher.Select(0); yield return .15f;
            Action resetPlayer = () =>
            {
                input.enabled = false; player.Respawn(); Place(player, new Vector3(5, .04f, 29), Quaternion.identity);
                player.GetComponent<CharacterController>().Move(Vector3.down * .15f);
            };
            Func<int, bool, Vector3, BrainrotEnemy> spawn = (level, enabled, position) =>
            {
                var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(BrainrotContentSetup.Prefabs + "/Common/Pipi Kiwi.prefab"));
                var ai = go.GetComponent<BrainrotEnemy>(); actors.Add(ai); ai.enabled = false;
                ai.freeflowPressure = enabled; ai.ApplyLevel(level); ai.corpseLifetime = 100;
                ai.slamChance = ai.aerialChance = ai.reactiveDodgeChance = 0; ai.seriesChance = 0;
                ai.wanderRadius = 0; ai.Combat.experienceReward = 0;
                Place(ai.Combat, position, Quaternion.LookRotation(new Vector3(5, position.y, 29) - position)); ai.SetHome(position);
                return ai;
            };
            try
            {
                // Same authored HP/damage/animations, same seed, actual buffered attacks.
                for (int scenario = 0; scenario < 3; scenario++)
                {
                    resetPlayer(); UnityEngine.Random.InitState(731);
                    int level = scenario == 2 ? 11 : 10; bool pressure = scenario > 0;
                    var ai = spawn(level, pressure, new Vector3(5, .04f, 32.6f)); var enemy = ai.Combat;
                    ai.enabled = true; input.enabled = true; Cursor.lockState = CursorLockMode.None;
                    float hp = player.Health.Current, until = Time.time + 10, firstDamage = -1, started = Time.time;
                    uint completed = 0; int finishes = 0, inputs = 0; bool captured = false;
                    while (!enemy.Health.IsDead && Time.time < until)
                    {
                        player.TryAttack(false); inputs++;
                        if (enemy.LastCompletedAttackSequence != completed) { completed = enemy.LastCompletedAttackSequence; if (completed != 0) finishes++; }
                        if (firstDamage < 0 && player.Health.Current < hp) firstDamage = Time.time - started;
                        if (pressure && !captured && enemy.IsOrdinaryHitCommitted && player.IsAttacking)
                        { ScreenCapture.CaptureScreenshot("Captures/FreeflowPressure/Committed_Duel.png"); captured = true; }
                        yield return null;
                    }
                    report.AppendLine("MEASURE: pressure=" + pressure + " level=" + level + " playerDamage=" + (hp - player.Health.Current)
                        + " firstDamage=" + firstDamage + " enemyCompleted=" + finishes + " killed=" + enemy.Health.IsDead + " inputs=" + inputs);
                    File.WriteAllText(activeReportPath, report.ToString());
                    if (pressure)
                        Check(enemy.Health.IsDead && player.Health.Current < hp && firstDamage > .12f,
                            "LMB-only duel atlevel" + level + " allows a readable enemy counter before the normal-HP enemy dies");
                    Object.Destroy(ai.gameObject); actors.Remove(ai); input.enabled = false; player.Respawn(); yield return .15f;
                }

                resetPlayer(); var actor = spawn(10, true, new Vector3(5, .04f, 31)); var target = actor.Combat;
                actor.combatStyle = BrainrotCombatStyle.Bold;
                target.Health.SetMaximum(1000, true); target.Posture.SetMaximum(10000);
                yield return .1f;
                Check(target.TryAttackVariant(0), "Early-windup probe begins a real enemy attack");
                float beforeHP = target.Health.Current;
                target.ReceiveHit(player, player.weapon.light, target.AimPoint);
                Check(!target.IsAttacking && target.IsStaggered && target.Health.Current < beforeHP
                    && target.LastHitDisplacementScale == .55f, "The first early light hit damages, interrupts and physically staggers");
                var recoil = actor.GetComponent<BrainrotKnockback>();
                yield return .44f;
                Check(target.TryAttackVariant(0), "An enemy can prepare again after the initial impact");
                target.ReceiveHit(player, player.weapon.light, target.AimPoint);
                Check(target.IsAttacking && target.LastHitDisplacementScale == .09f && !recoil.BlocksActions,
                    "A repeated light hit keeps visible impact but cannot refresh the action lock or cancel preparation");
                while (target.IsAttacking) yield return null;

                target.Respawn(); Place(target, new Vector3(5, .04f, 31), Quaternion.Euler(0, 180, 0));
                Check(target.TryAttackVariant(0), "Committed-light probe starts");
                while (target.IsAttacking && !target.IsOrdinaryHitCommitted) yield return null;
                beforeHP = target.Health.Current;
                target.ReceiveHit(player, player.weapon.light, target.AimPoint);
                Check(target.IsAttacking && target.Health.Current < beforeHP && target.LastHitDisplacementScale == 0,
                    "Late preparation continues through ordinary damage without physical displacement");
                target.ReceiveHit(player, player.weapon.heavy, target.AimPoint);
                Check(!target.IsAttacking && target.IsStaggered && target.LastHitWasPowerful && recoil.BlocksActions,
                    "A heavy strike still interrupts commitment and restores strong physical recoil");
                yield return .45f;

                target.Respawn(); target.TryAttackVariant(0);
                while (target.IsAttacking && !target.IsOrdinaryHitCommitted) yield return null;
                Check(player.TryAttackVariant(player.weapon.LightAttackCount - 1), "Actual final light-combo variant begins");
                target.ReceiveHit(player, player.CurrentAttack, target.AimPoint);
                Check(!target.IsAttacking && target.LastHitWasPowerful && target.LastHitDisplacementScale == 1,
                    "A combo finisher can interrupt a committed enemy");
                player.SetGuard(true); player.SetGuard(false); yield return .5f;

                resetPlayer(); target.Respawn(); Place(target, new Vector3(5, .04f, 31), Quaternion.Euler(0, 180, 0));
                target.TryAttackVariant(0);
                while (target.IsAttacking && !target.IsOrdinaryHitCommitted) yield return null;
                player.SetGuard(true); beforeHP = player.Health.Current;
                var attack = target.CurrentAttack;
                Check(player.ReceiveHit(target, attack, player.AimPoint) == HitResult.Deflected && player.Health.Current == beforeHP
                    && !target.IsAttacking && player.ParryFollowupReady,
                    "A timed parry interrupts commitment, prevents HP damage and opens the existing continuation");
                player.SetGuard(false);
                Check(player.TryAttack(false) && player.IsParryFollowup, "The player can immediately return to an attacking continuation");
                player.SetGuard(true); player.SetGuard(false); yield return .5f;

                target.Respawn(); target.Posture.ResetPosture(); target.TryAttackVariant(0);
                while (target.IsAttacking && !target.IsOrdinaryHitCommitted) yield return null;
                target.ReceiveHit(player, new AttackDefinition { healthDamage = 1, postureDamage = 100000 }, target.AimPoint);
                Check(target.Posture.IsBroken && !target.IsAttacking, "A posture break overrides ordinary commitment");

                resetPlayer(); target.Respawn(); target.Posture.ResetPosture(); target.TryAttack(true);
                target.ReceiveHit(player, player.weapon.heavy, target.AimPoint);
                Check(target.HasAttackArmor && target.IsAttacking, "Existing uninterruptible AoE remains separate from ordinary commitment");
                target.Respawn(); yield return .1f;

                actor.combatStyle = BrainrotCombatStyle.Agile; target.TryAttackVariant(0);
                while (target.IsAttacking && target.AttackNormalizedTime < target.CurrentAttack.activeStart * .8f) yield return null;
                Check(!target.IsOrdinaryHitCommitted, "The ordinary evasive archetype does not gain commitment armor");
                target.ReceiveHit(player, player.weapon.light, target.AimPoint);
                Check(!target.IsAttacking && target.LastHitDisplacementScale == 1, "The ordinary evasive archetype remains easy to interrupt and fling");
                actor.combatStyle = BrainrotCombatStyle.Bold; levelField.SetValue(player.Progression, 100);
                target.Respawn(); yield return .1f; target.TryAttackVariant(0);
                while (target.IsAttacking && !target.IsOrdinaryHitCommitted) yield return null;
                target.ReceiveHit(player, player.weapon.light, target.AimPoint);
                Check(!target.IsAttacking && target.LastHitDisplacementScale == 1, "A much stronger player can still overwhelm starter enemies");
                levelField.SetValue(player.Progression, 10);

                // Guard remains useful, but repeated heavy blocks exhaust posture.
                resetPlayer(); player.SetGuard(true); yield return player.deflectWindow + .03f;
                var heavy = target.weapon.heavy; float postureBefore = player.Posture.Current;
                beforeHP = player.Health.Current;
                Check(player.ReceiveHit(target, heavy, player.AimPoint) == HitResult.Blocked && player.Health.Current < beforeHP
                    && player.Posture.Current - postureBefore > heavy.postureDamage * target.outgoingPostureMultiplier * 2,
                    "A held heavy block leaks normal chip and takes stronger posture pressure");
                player.ReceiveHit(target, heavy, player.AimPoint);
                Check(player.Posture.IsBroken && !player.IsGuarding, "Two blocked slams break a baseline guard instead of enabling permanent safety");
                Place(target, new Vector3(5, .04f, 30.7f), Quaternion.Euler(0, 180, 0));
                beforeHP = player.Health.Current;
                Check(target.TryAttackVariant(0), "A brainrot can punish the broken guard with its actual normal attack");
                while (target.IsAttacking) yield return null;
                Check(!player.Health.IsDead && player.Health.Current < beforeHP,
                    "Guard break allows normal HP punishment instead of an inherited instant deathblow");
                Object.Destroy(actor.gameObject); actors.Remove(actor); resetPlayer(); yield return .15f;

                // Longer freeflow approach against a player with capped movement speed.
                dex.SetValue(player.Stats, 110);
                if (input.BaseSpeedModeEnabled) input.ToggleBaseSpeedMode();
                Check(input.EffectiveRunSpeed == 25, "Enemy approach is checked against the player's capped25m/s run speed");
                actor = spawn(10, true, new Vector3(5, .04f, 35.3f)); actor.combatStyle = BrainrotCombatStyle.Bold;
                actor.enabled = true; target = actor.Combat; beforeHP = player.Health.Current;
                float farStart = Time.time, farUntil = Time.time + 3; bool approachCaptured = false;
                while (player.Health.Current == beforeHP && Time.time < farUntil)
                {
                    if (!approachCaptured && actor.AdvanceTravelled > 2)
                    { ScreenCapture.CaptureScreenshot("Captures/FreeflowPressure/Enemy_Long_Approach.png"); approachCaptured = true; }
                    yield return null;
                }
                Check(player.Health.Current < beforeHP && actor.AdvanceTravelled > 2.5f
                    && actor.AdvanceTravelled <= actor.maximumWindupAdvance + .03f && Time.time - farStart < 1.6f,
                    "A6.3m opponent closes the gap during preparation and makes actual contact"
                    + " (advance=" + actor.AdvanceTravelled + ", seconds=" + (Time.time - farStart) + ")");
                Object.Destroy(actor.gameObject); actors.Remove(actor); resetPlayer(); yield return .15f;

                actor = spawn(10, true, new Vector3(5, .04f, 33)); actor.combatStyle = BrainrotCombatStyle.Bold;
                actor.enabled = true; target = actor.Combat; beforeHP = player.Health.Current;
                float movingUntil = Time.time + 3;
                while (!target.IsAttacking && Time.time < movingUntil) yield return null;
                Check(target.IsAttacking, "The moving-target fixture starts an actual advancing attack");
                float originalGap = Mathf.Max(0, Vector3.Distance(player.transform.position, actor.transform.position) - actor.MeleeDistance);
                var move = typeof(PlayerController).GetMethod("Move", flags); Vector3 movementOrigin = player.transform.position;
                float runUntil = Time.time + .075f;
                while (Time.time < runUntil)
                { move.Invoke(input, new object[] { Vector3.back, false }); yield return null; }
                move.Invoke(input, new object[] { Vector3.zero, false });
                float retreated = Vector3.Distance(player.transform.position, movementOrigin);
                movingUntil = Time.time + 3;
                while (player.Health.Current == beforeHP && Time.time < movingUntil) yield return null;
                Check(retreated > 1.4f && player.Health.Current < beforeHP && actor.AdvanceTravelled > originalGap + .8f
                    && actor.AdvanceTravelled <= actor.maximumWindupAdvance + .03f,
                    "Early tracking reaches a target that moved at25m/s instead of stopping at its old position"
                    + " (targetMove=" + retreated + ", advance=" + actor.AdvanceTravelled + ")");
                Object.Destroy(actor.gameObject); actors.Remove(actor); resetPlayer(); dex.SetValue(player.Stats, 10); yield return .15f;

                // An actual evasive response must beat the fixed late attack line.
                actor = spawn(10, true, new Vector3(5, .04f, 32.5f)); actor.combatStyle = BrainrotCombatStyle.Bold;
                actor.enabled = true; target = actor.Combat;
                float lungeUntil = Time.time + 4;
                while ((!target.IsAttacking || !actor.AttackHeadingLocked) && Time.time < lungeUntil) yield return null;
                Check(target.IsAttacking && actor.AttackHeadingLocked, "A readable windup lunge reaches its fixed-heading phase");
                Quaternion locked = actor.transform.rotation; uint lungeSequence = target.AttackSequence;
                beforeHP = player.Health.Current;
                Check(player.TryDodge(Vector3.right), "The player can evade a committed lunge with the existing dodge");
                float turn = 0, advance = actor.AdvanceTravelled;
                while (target.IsAttacking && target.AttackSequence == lungeSequence)
                {
                    turn = Mathf.Max(turn, Quaternion.Angle(locked, actor.transform.rotation));
                    advance = Mathf.Max(advance, actor.AdvanceTravelled); yield return null;
                }
                Check(turn < 1 && advance > .7f && advance <= actor.maximumWindupAdvance + .03f && player.Health.Current == beforeHP,
                    "Windup closes the real gap, then stops homing so a dodge avoids damage"
                    + " (turn=" + turn + ", advance=" + advance + ")");
                Object.Destroy(actor.gameObject); actors.Remove(actor); resetPlayer(); yield return .15f;

                // Three real AIs, same two-attacker budget, no scripted sequence.
                var group = new[] {
                    spawn(10, true, new Vector3(5, .04f, 32.4f)),
                    spawn(10, true, new Vector3(8, .04f, 29.8f)),
                    spawn(10, true, new Vector3(2, .04f, 30)) };
                foreach (var ai in group) { ai.seriesChance = .7f; ai.enabled = true; }
                var seen = new Dictionary<BrainrotEnemy, uint>();
                var onsets = new List<float>(); int maxAttackers = 0;
                float groupUntil = Time.time + 7; player.SetGuard(true); beforeHP = player.Health.Current; bool groupCaptured = false;
                while (Time.time < groupUntil && !player.Health.IsDead)
                {
                    int simultaneous = 0;
                    foreach (var ai in group)
                    {
                        var c = ai.Combat; if (ai.OccupiesPressureSlot) simultaneous++;
                        if (c.IsAttacking && c.AttackNormalizedTime >= c.CurrentAttack.activeStart
                            && (!seen.ContainsKey(ai) || seen[ai] != c.AttackSequence))
                        { seen[ai] = c.AttackSequence; onsets.Add(Time.time); }
                    }
                    maxAttackers = Mathf.Max(maxAttackers, simultaneous);
                    if (!groupCaptured && onsets.Count >= 2)
                    { ScreenCapture.CaptureScreenshot("Captures/FreeflowPressure/Group_Pressure.png"); groupCaptured = true; }
                    yield return null;
                }
                float smallest = float.MaxValue;
                for (int i = 1; i < onsets.Count; i++) smallest = Mathf.Min(smallest, onsets[i] - onsets[i - 1]);
                report.AppendLine("MEASURE: group onsets=" + onsets.Count + " minimumGap=" + smallest + " maxAttackers=" + maxAttackers
                    + " HP=" + beforeHP + "->" + player.Health.Current);
                Check(onsets.Count >= 4 && maxAttackers <= 2 && smallest >= .47f,
                    "Three enemies alternate real active attacks with a fair defense interval and at most two pressure slots");
                Check(player.Health.Current < beforeHP, "Holding guard against a group does not prevent all HP damage");
                foreach (var ai in group) { Object.Destroy(ai.gameObject); actors.Remove(ai); }
                resetPlayer(); yield return .15f;

                // A real rear attack announces itself through the same pooled glint.
                camera.enabled = false;
                camera.transform.SetPositionAndRotation(new Vector3(5, 3.7f, 22), Quaternion.LookRotation(new Vector3(0, -2.4f, 12)));
                actor = spawn(10, true, new Vector3(5, .04f, 21.5f)); target = actor.Combat;
                typeof(BrainrotEnemy).GetField("target", flags).SetValue(actor, player);
                int redirected = feedback.RedirectedThreatCueCount; target.TryAttackVariant(0); yield return .1f;
                Vector3 cue = camera.GetComponent<Camera>().WorldToViewportPoint(feedback.LastThreatCuePoint);
                Check(feedback.RedirectedThreatCueCount > redirected && cue.z > 0 && cue.x > 0 && cue.x < 1 && cue.y > 0 && cue.y < 1,
                    "An offscreen rear attack places its purchased warning by the visible shoulder");
                ScreenCapture.CaptureScreenshot("Captures/FreeflowPressure/Rear_Warning.png"); yield return null;
                Object.Destroy(actor.gameObject); actors.Remove(actor);
                camera.transform.SetPositionAndRotation(cameraPosition, cameraRotation); camera.enabled = cameraBefore;
                resetPlayer(); yield return .15f;

                // Four existing styles, four authored silhouettes, one shared AI.
                var paths = AssetDatabase.FindAssets("t:Prefab", new[] { BrainrotContentSetup.Prefabs });
                foreach (BrainrotCombatStyle style in Enum.GetValues(typeof(BrainrotCombatStyle)))
                {
                    GameObject selected = null;
                    foreach (var guid in paths)
                    {
                        var candidate = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                        if (candidate.GetComponent<BrainrotEnemy>().combatStyle == style) { selected = candidate; break; }
                    }
                    Check(selected, "An authored silhouette represents existing archetype" + style);
                    resetPlayer(); actor = Object.Instantiate(selected).GetComponent<BrainrotEnemy>(); actors.Add(actor);
                    actor.enabled = false; actor.freeflowPressure = true; actor.ApplyLevel(10);
                    actor.slamChance = actor.aerialChance = actor.reactiveDodgeChance = actor.seriesChance = 0;
                    actor.corpseLifetime = 100; actor.Combat.experienceReward = 0;
                    Place(actor.Combat, new Vector3(5, .04f, 32.4f), Quaternion.Euler(0, 180, 0)); actor.SetHome(actor.transform.position);
                    beforeHP = player.Health.Current; actor.enabled = true; float until = Time.time + 4;
                    while (player.Health.Current == beforeHP && Time.time < until) yield return null;
                    Check(player.Health.Current < beforeHP, "Archetype" + style + " uses an actual advancing attack to threaten an idle player");
                    Object.Destroy(actor.gameObject); actors.Remove(actor); resetPlayer(); yield return .15f;
                }

                actor = spawn(10, true, new Vector3(5, .04f, 32.4f)); actor.enabled = true;
                wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.layer = 10;
                wall.transform.position = new Vector3(5, 1.5f, 30.7f); wall.transform.localScale = new Vector3(5, 3, .4f); Physics.SyncTransforms();
                beforeHP = player.Health.Current; yield return 1.5f;
                Check(player.Health.Current == beforeHP && actor.AdvanceTravelled == 0,
                    "An environmental wall prevents the pressure approach and damage");
            }
            finally
            {
                input.enabled = false; player.SetGuard(false); player.Respawn();
                foreach (var actor in actors) if (actor) Object.Destroy(actor.gameObject);
                if (wall) Object.Destroy(wall);
                str.SetValue(player.Stats, oldStr); dex.SetValue(player.Stats, oldDex);
                JsonUtility.FromJsonOverwrite(oldProgression, player.Progression); switcher.Select(oldWeapon);
                if (input.BaseSpeedModeEnabled != baseModeBefore) input.ToggleBaseSpeedMode();
                camera.transform.SetPositionAndRotation(cameraPosition, cameraRotation); camera.enabled = cameraBefore;
                UnityEngine.Random.state = random; spawner.enabled = spawnBefore; input.enabled = inputBefore;
            }
        }
    }
}
