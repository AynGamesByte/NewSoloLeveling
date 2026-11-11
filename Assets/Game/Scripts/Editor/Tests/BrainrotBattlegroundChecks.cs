using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    // Runs actual Animator, CharacterController and hit queries in an isolated
    // runtime arena. No scene, prefab or player progression data is saved.
    [InitializeOnLoad]
    public static partial class BrainrotBattlegroundChecks
    {
        const string Pending = "BrainrotBattleground.Checks";
        const string Report = "Library/BrainrotBattleground/PlayMode.txt";
        static string activeReport = Report;
        static IEnumerator routine;
        static StringBuilder report;
        static float waitUntil;
        static double deadline;
        static int lastFrame, failures;
        static CharacterCombat player;
        static GameObject floor;
        static readonly List<GameObject> temporary = new List<GameObject>();
        static readonly FieldInfo TargetField = typeof(BrainrotEnemy).GetField("target", BindingFlags.Instance | BindingFlags.NonPublic);

        static BrainrotBattlegroundChecks()
        {
            EditorApplication.playModeStateChanged += Changed;
            EditorApplication.update += Tick;
        }

        public static void RunRush()
        {
            SessionState.SetBool(Pending + ".RushOnly", true);
            Run();
        }

        [MenuItem("Tools/Brainrots/Run Four Difficulty Play Mode Checks")]
        public static void RunDifficulty()
        {
            SessionState.SetBool(Pending + ".Difficulty", true);
            Run();
        }

        [MenuItem("Tools/Brainrots/Run Battleground Play Mode Checks")]
        public static void Run()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty)
                throw new InvalidOperationException("Run checks from Edit Mode with a clean saved scene.");
            SessionState.SetString(Pending + ".Scene", scene.path);
            SessionState.SetBool(Pending + ".Background", Application.runInBackground);
            SessionState.SetBool(Pending, true);
            EditorSceneManager.OpenScene(CombatSceneBuilder.ScenePath);
            EditorApplication.EnterPlaymode();
        }

        static void Changed(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending, false))
            {
                SessionState.SetBool(Pending, false);
                SessionState.SetBool(Pending + ".Restore", true);
                Application.runInBackground = true;
                report = new StringBuilder("Brainrot battleground actual Play Mode checks\n");
                failures = 0; waitUntil = 0; lastFrame = -1;
                deadline = EditorApplication.timeSinceStartup + 200;
                bool presentation = SessionState.GetBool(Pending + ".Presentation", false);
                bool difficulty = SessionState.GetBool(Pending + ".Difficulty", false);
                bool parry = SessionState.GetBool(Pending + ".ParryAudit", false);
                activeReport = presentation ? "Library/BrainrotPolish/" + SessionState.GetString(Pending + ".Label", "Review") + "/Report.txt"
                    : difficulty ? "Library/BrainrotDifficulty/PlayMode.txt"
                    : parry ? "Library/ParryReliability/" + SessionState.GetString(Pending + ".ParryLabel", "Review") + ".txt" : Report;
                routine = presentation ? ReviewPresentation() : difficulty ? DifficultyExercise() : parry ? ParryAudit()
                    : SessionState.GetBool(Pending + ".RushOnly", false) ? RushExercise() : Exercise();
                SessionState.SetBool(Pending + ".Presentation", false);
                SessionState.SetBool(Pending + ".RushOnly", false);
                SessionState.SetBool(Pending + ".Difficulty", false);
                SessionState.SetBool(Pending + ".ParryAudit", false);
            }
            if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(Pending + ".Restore", false))
            {
                SessionState.SetBool(Pending + ".Restore", false);
                Application.runInBackground = SessionState.GetBool(Pending + ".Background", false);
                string path = SessionState.GetString(Pending + ".Scene", "");
                routine = null; temporary.Clear(); CleanupReview();
                // Do not replace scenes inside Unity's native Play Mode scene
                // backup restoration. Wait until that transition has unwound.
                if (!string.IsNullOrEmpty(path)) EditorApplication.delayCall += () =>
                {
                    if (!EditorApplication.isPlayingOrWillChangePlaymode
                        && !UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)
                        EditorSceneManager.OpenScene(path);
                };
            }
        }

        static void Tick()
        {
            if (routine == null || !EditorApplication.isPlaying || EditorApplication.isPaused) return;
            EditorApplication.QueuePlayerLoopUpdate();
            if (EditorApplication.timeSinceStartup > deadline) { Finish("TIMEOUT"); return; }
            if (Time.time < waitUntil || Time.frameCount == lastFrame) return;
            lastFrame = Time.frameCount;
            try
            {
                if (!routine.MoveNext()) { Finish(null); return; }
                waitUntil = Time.time + (routine.Current is float delay ? delay : 0);
            }
            catch (Exception ex) { Finish(ex.ToString()); }
        }

        static void Finish(string error)
        {
            if (error != null) { failures++; report.AppendLine("FAIL: " + error); }
            report.AppendLine("RESULT: " + (failures == 0 ? "PASS" : "FAIL (" + failures + ")"));
            Directory.CreateDirectory(Path.GetDirectoryName(activeReport));
            File.WriteAllText(activeReport, report.ToString());
            Debug.Log("Battleground checks finished: " + activeReport + "; failures=" + failures);
            routine = null;
            EditorApplication.isPlaying = false;
        }

        static void Check(bool condition, string message)
        {
            report.AppendLine((condition ? "PASS: " : "FAIL: ") + message);
            if (!condition) failures++;
        }

        static BrainrotEnemy Spawn(Vector3 position, bool active = false)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BrainrotContentSetup.Prefabs + "/Common/Pipi Kiwi.prefab");
            var go = Object.Instantiate(prefab); temporary.Add(go);
            var ai = go.GetComponent<BrainrotEnemy>(); ai.enabled = false;
            ai.tuning = Object.Instantiate(ai.tuning);
            ai.ApplyLevel(1); ai.corpseLifetime = 100; ai.wanderRadius = 0;
            ai.Combat.experienceReward = 0; ai.Combat.Health.SetMaximum(10000); ai.Combat.Health.Restore();
            Place(ai.Combat, position); ai.SetHome(position); TargetField.SetValue(ai, player);
            ai.enabled = active;
            return ai;
        }

        static void Place(CharacterCombat actor, Vector3 position)
        {
            var controller = actor.GetComponent<CharacterController>();
            controller.enabled = false; actor.transform.position = position; controller.enabled = true;
            Physics.SyncTransforms();
            controller.Move(Vector3.down * .2f);
            Vector3 direction = player && actor != player ? player.transform.position - position : Vector3.forward;
            direction.y = 0; if (direction.sqrMagnitude > .001f) actor.transform.rotation = Quaternion.LookRotation(direction);
        }

        static void ResetPlayer(Vector3? position = null)
        {
            player.SetGuard(false); player.Respawn();
            player.GetComponent<PlayerController>().enabled = false;
            player.Health.SetMaximum(100000); player.Health.Restore();
            Place(player, position ?? new Vector3(0, .06f, 1000));
        }

        static void Remove(BrainrotEnemy ai)
        {
            if (!ai) return;
            if (ai.tuning) Object.Destroy(ai.tuning);
            ai.gameObject.SetActive(false); Object.Destroy(ai.gameObject);
        }

        static IEnumerator Exercise()
        {
            foreach (var combat in Object.FindObjectsByType<CharacterCombat>(FindObjectsSortMode.None))
                if (!combat.GetComponent<PlayerController>()) combat.gameObject.SetActive(false);
            player = Object.FindFirstObjectByType<PlayerController>().GetComponent<CharacterCombat>();
            floor = GameObject.CreatePrimitive(PrimitiveType.Cube); temporary.Add(floor);
            floor.name = "Temporary battleground validation floor"; floor.layer = 10;
            floor.transform.position = new Vector3(0, -.5f, 1000); floor.transform.localScale = new Vector3(120, 1, 120);
            ResetPlayer(); yield return .2f;
            UnityEngine.Random.InitState(731);
            Check(Time.frameCount > 1 && player.GetComponent<CharacterController>().isGrounded, "Live frames and real floor contact");

            for (int variant = -2; variant <= 8; variant++)
            {
                if (variant == -1) continue;
                ResetPlayer(); var ai = Spawn(new Vector3(0, .06f, 1001.5f));
                ai.tuning.tornadoTravel = ai.tuning.tornadoRecoveryTravel = ai.tuning.frenzyTravel = 0;
                ai.tuning.lightOvershoot = 0;
                bool started = variant == -2 ? ai.Combat.TryAttack(true) : ai.Combat.TryAttackVariant(variant);
                Check(started, "Starts attack variant " + variant);
                var definition = ai.Combat.CurrentAttack;
                yield return definition != null ? definition.Duration(ai.Combat.EffectiveAttackSpeed) + .35f : .2f;
                Check(!ai.Combat.IsAttacking, "Attack terminates and returns to locomotion: " + variant);
                if (variant == 4) Check(ai.Combat.hitDetection.ContactCount == 3, "Tornado hits once in each of three distinct windows");
                if (variant == 7) Check(ai.Combat.hitDetection.ContactCount >= 2, "Frenzy has distinct connected strikes");
                Check(player.Health.Current < player.Health.maximum, "Real hit detection connects: " + variant);
                var motion = ai.transform.Find("Visual/Motion");
                Check(Vector3.Distance(motion.localScale, Vector3.one) < .22f, "Restores deformation after variant " + variant);
                Remove(ai); yield return .08f;
            }

            foreach (int variant in new[] { 4, 7 })
            {
                ResetPlayer(); var ai = Spawn(new Vector3(0, .06f, 1001.4f));
                ai.tuning.tornadoTravel = ai.tuning.tornadoRecoveryTravel = ai.tuning.frenzyTravel = 0;
                player.transform.rotation = Quaternion.LookRotation(ai.transform.position - player.transform.position);
                ai.Combat.TryAttackVariant(variant);
                var attack = ai.Combat.CurrentAttack;
                yield return attack.activeStart * attack.Duration(ai.Combat.EffectiveAttackSpeed) - .08f;
                float before = player.Health.Current;
                player.SetGuard(true); yield return .2f;
                Check(!ai.Combat.IsAttacking && player.LastDeflectTime > Time.time - .5f,
                    "Actual timed parry interrupts multi-hit attack " + variant);
                yield return .65f;
                Check(Mathf.Approximately(before, player.Health.Current), "Cancelled windows cause no delayed damage " + variant);
                Remove(ai); player.SetGuard(false); yield return .1f;
            }

            foreach (int variant in new[] { -2, 6 })
            {
                ResetPlayer(new Vector3(0, 1.1f, 1000));
                var ai = Spawn(new Vector3(0, .06f, 1001.6f));
                if (variant == -2) ai.Combat.TryAttack(true); else ai.Combat.TryAttackVariant(variant);
                float hp = player.Health.Current;
                yield return ai.Combat.CurrentAttack.Duration(ai.Combat.EffectiveAttackSpeed) + .1f;
                Check(Mathf.Approximately(hp, player.Health.Current), "Jump clearance avoids ground attack " + variant);
                Remove(ai);
            }

            ResetPlayer();
            var dasher = Spawn(new Vector3(8, .06f, 1000));
            foreach (Vector3 direction in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
            {
                Place(dasher.Combat, new Vector3(8, .06f, 1000)); dasher.SetHome(dasher.transform.position);
                yield return .08f;
                var origin = dasher.transform.position;
                Check(dasher.Combat.TryEnemyDash(direction, 3.4f, .24f, true), "Starts physical dash " + direction);
                yield return .4f;
                float travelled = Vector3.Dot(dasher.transform.position - origin, direction);
                Check(travelled > 3.15f, "Dash really moves actor >3.15m " + direction + "; actual=" + travelled.ToString("F3"));
                Check(!dasher.Combat.IsDodging, "Dash completes " + direction);
            }
            Place(dasher.Combat, new Vector3(8, .06f, 1000)); dasher.SetHome(dasher.transform.position);
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); temporary.Add(wall); wall.layer = 10;
            wall.transform.position = new Vector3(8, 2, 1002); wall.transform.localScale = new Vector3(6, 4, .5f);
            yield return .1f;
            dasher.Combat.TryEnemyDash(Vector3.forward, 3.4f, .24f, true); yield return .4f;
            Check(dasher.transform.position.z < 1001.75f && !dasher.Combat.IsDodging, "Wall cancels dash without tunnelling");
            Object.Destroy(wall); Remove(dasher); yield return .15f;

            ResetPlayer();
            var rush = Spawn(new Vector3(0, .06f, 1003));
            rush.enabled = true; yield return .03f;
            var cooldowns = (float[])typeof(BrainrotEnemy).GetField("cooldownUntil", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(rush);
            cooldowns[5] = 0;
            Vector3 rushOrigin = rush.transform.position;
            bool requestedRush = rush.TryBeginBullRush();
            Check(requestedRush, "Bull Rush accepts safe two-leg retreat route");
            float rushDeadline = Time.time + 3;
            var preludeField = typeof(BrainrotEnemy).GetField("rushPrelude", BindingFlags.Instance | BindingFlags.NonPublic);
            string priorRush = "";
            while (requestedRush && !rush.Combat.IsAttacking && Time.time < rushDeadline)
            {
                string phase = preludeField.GetValue(rush) + "/" + rush.Combat.IsDodging + "/" + rush.BullRushRetreatsCompleted;
                if (phase != priorRush)
                { report.AppendLine("Rush phase " + phase + " pos=" + rush.transform.position + " travelled=" + rush.Combat.DodgeTravelled); priorRush = phase; }
                yield return null;
            }
            Check(rush.BullRushRetreatsCompleted == 2 && rush.Combat.IsAttacking && rush.Combat.ComboIndex == 5,
                "Bull Rush starts only after two complete physical backwards dashes");
            Check(Vector3.Distance(rushOrigin, rush.transform.position) >= rush.tuning.bullRetreatDistance * 1.8f,
                "Two retreats cover configured real distance before the charge");
            rush.enabled = false;
            Vector3 chargeOrigin = rush.transform.position;
            float commitDeadline = Time.time + 1;
            while (!rush.AttackHeadingLocked && rush.Combat.IsAttacking && Time.time < commitDeadline) yield return null;
            Vector3 committedHeading = rush.transform.forward;
            Place(player, new Vector3(5, .06f, 1000));
            yield return 1.1f;
            Check(Vector3.Dot(committedHeading, rush.transform.forward) > .995f, "Committed rush heading does not home onto a sidestep");
            Check(Vector3.Distance(chargeOrigin, rush.transform.position) >= 7,
                "Bull Rush executes fast physical charge over seven metres");
            Remove(rush); yield return .1f;

            ResetPlayer(new Vector3(0, .06f, 1055));
            var edge = Spawn(new Vector3(0, .06f, 1058.5f));
            yield return .1f;
            Check(!edge.TryBeginBullRush(), "Bull Rush refuses two retreats over a cliff");
            edge.Combat.TryEnemyDash(Vector3.forward, 3.4f, .24f, true);
            yield return .4f;
            Check(edge.transform.position.z < 1060 && edge.transform.position.y > -.1f && !edge.Combat.IsDodging,
                "Live per-step ground checks stop a dash at the cliff");
            Remove(edge); yield return .1f;

            ResetPlayer();
            var blocked = Spawn(new Vector3(0, .06f, 1003));
            var retreatWall = GameObject.CreatePrimitive(PrimitiveType.Cube); retreatWall.layer = 10;
            retreatWall.transform.position = new Vector3(0, 2, 1004.5f); retreatWall.transform.localScale = new Vector3(20, 4, .5f);
            Physics.SyncTransforms(); yield return .1f;
            Check(!blocked.TryBeginBullRush() && blocked.BullRushRetreatsCompleted == 0,
                "Bull Rush refuses both retreats when all backwards routes are walled");
            Object.Destroy(retreatWall); Remove(blocked); yield return .1f;

            ResetPlayer();
            var crowd = new List<BrainrotEnemy>();
            for (int i = 0; i < 6; i++)
            {
                float angle = i * Mathf.PI / 3;
                crowd.Add(Spawn(new Vector3(Mathf.Sin(angle) * 4.4f, .06f, 1000 + Mathf.Cos(angle) * 4.4f), true));
                crowd[i].tuning.difficulty = BrainrotDifficulty.Hard; // Regression for the previous pressure baseline.
            }
            var variants = new HashSet<int>();
            var sequences = new uint[6];
            int maximum = 0, starts = 0, captures = 0;
            float crowdStart = Time.time, until = Time.time + 24, nextInput = 0;
            while (Time.time < until)
            {
                int simultaneous = 0;
                for (int i = 0; i < crowd.Count; i++)
                {
                    var ai = crowd[i];
                    if (ai.OccupiesPressureSlot) simultaneous++;
                    if (ai.Combat.AttackSequence != sequences[i])
                    { sequences[i] = ai.Combat.AttackSequence; variants.Add(ai.LastAttackVariant); starts++; }
                    CheckFinite(ai.transform.position, ai.displayName);
                }
                maximum = Mathf.Max(maximum, simultaneous);
                if (captures < 2 && Time.time > crowdStart + 8 + captures * 8)
                {
                    ScreenCapture.CaptureScreenshot("Library/BrainrotBattleground/Crowd_" + captures + ".png");
                    captures++;
                }
                if (Time.time >= nextInput)
                {
                    player.SetGuard(false);
                    if (UnityEngine.Random.value < .5f) player.TryAttack(false); else player.SetGuard(true);
                    nextInput = Time.time + .7f;
                }
                yield return null;
            }
            Check(maximum <= 2, "Six-enemy crowd never exceeds two reserved attackers; maximum=" + maximum);
            Check(starts >= 10, "Active pressure: " + starts + " attack starts in 24s");
            Check(variants.Count >= 5, "Varied crowd actions: " + string.Join(",", variants));
            foreach (var ai in crowd) Remove(ai);
            player.SetGuard(false);
            yield return .1f;
        }

        static IEnumerator RushExercise()
        {
            foreach (var combat in Object.FindObjectsByType<CharacterCombat>(FindObjectsSortMode.None))
                if (!combat.GetComponent<PlayerController>()) combat.gameObject.SetActive(false);
            player = Object.FindFirstObjectByType<PlayerController>().GetComponent<CharacterCombat>();
            floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.layer = 10;
            floor.transform.position = new Vector3(0, -.5f, 1000); floor.transform.localScale = new Vector3(120, 1, 120);
            ResetPlayer(); yield return .15f;
            var ai = Spawn(new Vector3(0, .06f, 1003)); ai.enabled = true; yield return .03f;
            var safeTravel = typeof(BrainrotEnemy).GetMethod("SafeTravel", BindingFlags.Instance | BindingFlags.NonPublic);
            Check((bool)safeTravel.Invoke(ai, new object[] { Vector3.forward * .00075f, .00075f }),
                "Sub-millimetre final dash movement is not a false collision");
            var cooldowns = (float[])typeof(BrainrotEnemy).GetField("cooldownUntil", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(ai);
            cooldowns[5] = 0;
            Check(ai.TryBeginBullRush(), "Diagnostic Rush requested");
            var prelude = typeof(BrainrotEnemy).GetField("rushPrelude", BindingFlags.Instance | BindingFlags.NonPublic);
            string previous = ""; float until = Time.time + 3;
            while (Time.time < until)
            {
                string state = prelude.GetValue(ai) + "/" + ai.Combat.IsDodging + "/" + ai.Combat.IsAttacking + "/" + ai.BullRushRetreatsCompleted;
                if (state != previous)
                {
                    report.AppendLine("RUSH: " + state + " pos=" + ai.transform.position + " dash=" + ai.Combat.DodgeTravelled
                        + " grounded=" + ai.GetComponent<CharacterController>().isGrounded + " state=" + ai.State + " result=" + ai.Combat.LastResult);
                    previous = state;
                }
                yield return null;
            }
            Check(ai.BullRushRetreatsCompleted == 2, "Diagnostic Rush has two complete legs");
            ai.enabled = false; ai.Combat.Respawn();
            Place(ai.Combat, ai.HomePosition + Vector3.right * (ai.leashRadius + .8f));
            float outside = ai.transform.position.x;
            ai.enabled = true; yield return .6f;
            Check(ai.transform.position.x < outside - .3f, "An actor displaced beyond its leash can safely return home");
        }

        static IEnumerator DifficultyExercise()
        {
            foreach (var actor in Object.FindObjectsByType<CharacterCombat>(FindObjectsSortMode.None))
                if (!actor.GetComponent<PlayerController>()) actor.gameObject.SetActive(false);
            player = Object.FindFirstObjectByType<PlayerController>().GetComponent<CharacterCombat>();
            floor = GameObject.CreatePrimitive(PrimitiveType.Cube); temporary.Add(floor); floor.layer = 10;
            floor.transform.position = new Vector3(0, -.5f, 1000); floor.transform.localScale = new Vector3(120, 1, 120);
            ResetPlayer(); yield return .2f;

            var probe = Spawn(new Vector3(0, .06f, 1003));
            var weights = typeof(BrainrotEnemy).GetMethod("ActionWeight", BindingFlags.Instance | BindingFlags.NonPublic);
            int[] moves = { 0, 1, 2, 3, 4, 5, 6, 7, 8, -2 };
            probe.ApplyLevel(1);
            var levelOneWeights = moves.Select(v => (float)weights.Invoke(probe, new object[] { v })).ToArray();
            var sharedWeapon = probe.Combat.weapon;
            float lowHealth = probe.Combat.Health.maximum;
            probe.ApplyLevel(100);
            Check(probe.Combat.Health.maximum > lowHealth, "Level changes enemy health");
            Check(probe.Combat.weapon == sharedWeapon && moves.Select((v, i) =>
                Mathf.Approximately((float)weights.Invoke(probe, new object[] { v }), levelOneWeights[i])).All(equal => equal),
                "Level 1 and 100 retain identical moves and base action weights");
            float healthAtLevel = probe.Combat.Health.maximum, damageAtLevel = probe.Combat.outgoingDamageMultiplier;
            foreach (BrainrotDifficulty difficulty in Enum.GetValues(typeof(BrainrotDifficulty)))
            {
                probe.tuning.difficulty = difficulty;
                Check(moves.All(v => (float)weights.Invoke(probe, new object[] { v }) > 0),
                    difficulty + ": all ten attacks remain selectable");
                Check(probe.Combat.Health.maximum == healthAtLevel && probe.Combat.outgoingDamageMultiplier == damageAtLevel,
                    difficulty + ": changing AI difficulty preserves level health and damage");
            }
            Remove(probe); yield return .1f;

            foreach (BrainrotDifficulty difficulty in Enum.GetValues(typeof(BrainrotDifficulty)))
            {
                ResetPlayer(); UnityEngine.Random.InitState(8841);
                var crowd = new List<BrainrotEnemy>();
                for (int i = 0; i < 6; i++)
                {
                    float angle = i * Mathf.PI / 3;
                    var enemy = Spawn(new Vector3(Mathf.Sin(angle) * 3.8f, .06f, 1000 + Mathf.Cos(angle) * 3.8f));
                    enemy.tuning.difficulty = difficulty; enemy.enabled = true; crowd.Add(enemy);
                }
                var profile = crowd[0].tuning;
                var sequences = new uint[6];
                var variants = new HashSet<int>();
                int maximum = 0, maximumSeries = 0, starts = 0;
                float until = Time.time + 16;
                while (Time.time < until)
                {
                    int simultaneous = 0;
                    for (int i = 0; i < crowd.Count; i++)
                    {
                        var enemy = crowd[i];
                        if (enemy.OccupiesPressureSlot) simultaneous++;
                        maximumSeries = Mathf.Max(maximumSeries, enemy.SeriesStep);
                        if (enemy.Combat.AttackSequence != sequences[i])
                        { sequences[i] = enemy.Combat.AttackSequence; starts++; variants.Add(enemy.LastAttackVariant); }
                        CheckFinite(enemy.transform.position, difficulty + " crowd");
                    }
                    maximum = Mathf.Max(maximum, simultaneous);
                    yield return null;
                }
                report.AppendLine(difficulty + ": starts/16s=" + starts + ", maximum attackers=" + maximum
                    + ", longest series=" + maximumSeries + ", variants=" + string.Join(",", variants));
                Check(maximum <= profile.EffectiveMaximumAttackers, difficulty + ": live crowd obeys attacker limit");
                Check(maximumSeries <= profile.EffectiveMaximumComboLength, difficulty + ": live AI obeys combo length");
                Check(starts >= 2, difficulty + ": enemies remain active");
                foreach (var enemy in crowd) Remove(enemy);
                yield return .15f;
            }
        }

        static void CheckFinite(Vector3 point, string actor)
        {
            if (float.IsNaN(point.x) || float.IsNaN(point.y) || float.IsNaN(point.z)
                || Mathf.Abs(point.x) > 100 || Mathf.Abs(point.z - 1000) > 100)
                throw new InvalidOperationException("Non-finite/out-of-arena position: " + actor + " " + point);
        }
    }
}
