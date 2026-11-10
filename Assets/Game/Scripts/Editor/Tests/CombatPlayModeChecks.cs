using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    // Executes against the generated scene and the actual Animator/physics in Play Mode.
    [InitializeOnLoad]
    public static partial class CombatPlayModeChecks
    {
        const string Pending = "CombatPrototype.PlayChecks";
        const string ReportPath = "Library/CombatPrototype.tests.txt";
        static string activeReportPath = ReportPath;
        static IEnumerator routine;
        static StringBuilder report;
        static double deadline;
        static float waitUntil;
        static int lastFrame;
        static string runtimeError;
        static Keyboard testKeyboard, originalKeyboard;
        static Mouse testMouse, originalMouse;
        static bool savedBackground;
        static bool drivingInput, capturedInputSettings;
        static InputSettings.BackgroundBehavior savedInputBackground;
        static InputSettings.EditorInputBehaviorInPlayMode savedEditorInput;
        static CombatPlayModeChecks() { EditorApplication.playModeStateChanged += StateChanged; }

        [MenuItem("Tools/Combat/Run Play Mode Checks")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode before running checks.");
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Save the current scene before running checks.");
            EditorSceneManager.OpenScene(CombatSceneBuilder.ScenePath);
            SessionState.SetBool(Pending, true);
            EditorApplication.EnterPlaymode();
        }

        [MenuItem("Tools/Combat/Check Forest Weapon Switching")]
        public static void RunForestWeapons()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode before running checks.");
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Save the current scene before running checks.");
            EditorSceneManager.OpenScene("Assets/Game/Scenes/ForestTest.unity");
            SessionState.SetBool("CombatPrototype.ForestWeapons", true);
            SessionState.SetBool(Pending, true);
            EditorApplication.EnterPlaymode();
        }
        static void StateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending, false))
            {
                SessionState.SetBool(Pending, false);
                bool movesets = SessionState.GetBool("CombatPrototype.Movesets", false);
                bool contacts = SessionState.GetBool("CombatPrototype.Contacts", false);
                bool forgiveness = SessionState.GetBool("CombatPrototype.Forgiveness", false);
                bool progression = SessionState.GetBool("CombatPrototype.Progression", false);
                bool brainrots = SessionState.GetBool("CombatPrototype.Brainrots", false);
                bool feel = SessionState.GetBool("CombatPrototype.Feel", false);
                bool enemyTactics = SessionState.GetBool("CombatPrototype.EnemyTactics", false);
                bool flow = SessionState.GetBool("CombatPrototype.Flow", false);
                bool locomotion = SessionState.GetBool("CombatPrototype.Locomotion", false);
                bool expressive = SessionState.GetBool("CombatPrototype.Expressive", false);
                bool hybrid = SessionState.GetBool("CombatPrototype.Hybrid", false);
                bool density = SessionState.GetBool("CombatPrototype.Density", false);
                bool actionSpeed = SessionState.GetBool("CombatPrototype.ActionSpeed", false);
                bool enemyReadability = SessionState.GetBool("CombatPrototype.EnemyReadability", false);
                bool baseRunRecoil = SessionState.GetBool("CombatPrototype.BaseRunRecoil", false);
                bool weaponReach = SessionState.GetBool("CombatPrototype.WeaponReach", false);
                bool freeflow = SessionState.GetBool("CombatPrototype.Freeflow", false);
                bool pressure = SessionState.GetBool("CombatPrototype.Pressure", false);
                bool dodgeDistance = SessionState.GetBool("CombatPrototype.DodgeDistance", false);
                if (!brainrots && !feel && !enemyTactics && !flow && !locomotion && !expressive && !hybrid && !density && !actionSpeed && !enemyReadability && !baseRunRecoil && !weaponReach && !freeflow && !dodgeDistance && !pressure && UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == "Assets/Game/Scenes/ForestTest.unity")
                {
                    // Legacy weapon/contact suites keep their isolated training target in runtime only.
                    var forestSpawner = Object.FindFirstObjectByType<BrainrotSpawner>();
                    if (forestSpawner) forestSpawner.enabled = false;
                    var training = Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
                    if (training) training.gameObject.SetActive(true);
                }
                activeReportPath = pressure ? "Library/CombatPressure.tests.txt" : dodgeDistance ? "Library/CombatDodgeDistance.tests.txt" : freeflow ? "Library/CombatFreeflow.tests.txt" : weaponReach ? "Library/CombatWeaponReach.tests.txt" : baseRunRecoil ? "Library/CombatBaseRunRecoil.tests.txt" : enemyReadability ? "Library/CombatEnemyReadability.tests.txt" : actionSpeed ? "Library/CombatActionSpeed.tests.txt" : density ? "Library/CombatDensity.tests.txt" : hybrid ? "Library/CombatHybrid.tests.txt" : expressive ? "Library/CombatExpressive.tests.txt" : locomotion ? "Library/CombatLocomotion.tests.txt" : flow ? "Library/CombatFlow.tests.txt" : enemyTactics ? "Library/CombatEnemyTactics.tests.txt" : feel ? "Library/CombatFeel.tests.txt" : brainrots ? "Library/CombatBrainrots.tests.txt" : progression ? "Library/CombatProgression.tests.txt" : forgiveness ? "Library/CombatForgiveness.tests.txt" : contacts ? "Library/CombatContacts.tests.txt" : movesets ? "Library/CombatMovesets.tests.txt" : SessionState.GetBool("CombatPrototype.ForestWeapons", false) ? "Library/CombatWeapons.forest-tests.txt" : ReportPath;
                report = new StringBuilder("CombatTest: actual Play Mode checks\n");
                runtimeError = null; deadline = EditorApplication.timeSinceStartup + 240; waitUntil = 0; lastFrame = -1;
                savedBackground = Application.runInBackground; Application.runInBackground = true;
                savedInputBackground = InputSystem.settings.backgroundBehavior;
                savedEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
                capturedInputSettings = true;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                Application.logMessageReceived += Log;
                routine = pressure ? PressureChecks() : dodgeDistance ? DodgeDistanceChecks() : freeflow ? FreeflowChecks() : weaponReach ? WeaponReachChecks() : baseRunRecoil ? BaseRunRecoilChecks() : enemyReadability ? EnemyReadabilityChecks() : actionSpeed ? ActionSpeedChecks() : density ? DensityChecks() : hybrid ? HybridZoneChecks() : expressive ? ExpressiveChecks() : locomotion ? LocomotionChecks() : flow ? CombatFlowChecks() : enemyTactics ? EnemyTacticsChecks() : feel ? FeelChecks() : brainrots ? BrainrotChecks() : progression ? ProgressionOnly() : forgiveness ? Forgiveness() : contacts ? Contacts() : movesets ? Movesets() : SessionState.GetBool("CombatPrototype.ForestWeapons", false) ? ForestWeapons() : Checks();
                SessionState.SetBool("CombatPrototype.Pressure", false);
                SessionState.SetBool("CombatPrototype.DodgeDistance", false);
                SessionState.SetBool("CombatPrototype.Freeflow", false);
                SessionState.SetBool("CombatPrototype.WeaponReach", false);
                SessionState.SetBool("CombatPrototype.BaseRunRecoil", false);
                SessionState.SetBool("CombatPrototype.EnemyReadability", false);
                SessionState.SetBool("CombatPrototype.ActionSpeed", false);
                SessionState.SetBool("CombatPrototype.Density", false);
                SessionState.SetBool("CombatPrototype.Hybrid", false);
                SessionState.SetBool("CombatPrototype.Expressive", false);
                SessionState.SetBool("CombatPrototype.Locomotion", false);
                SessionState.SetBool("CombatPrototype.Flow", false);
                SessionState.SetBool("CombatPrototype.EnemyTactics", false);
                SessionState.SetBool("CombatPrototype.Feel", false);
                SessionState.SetBool("CombatPrototype.Brainrots", false);
                SessionState.SetBool("CombatPrototype.Progression", false);
                SessionState.SetBool("CombatPrototype.Forgiveness", false);
                SessionState.SetBool("CombatPrototype.Contacts", false);
                SessionState.SetBool("CombatPrototype.Movesets", false);
                SessionState.SetBool("CombatPrototype.ForestWeapons", false);
                EditorApplication.update += Tick;
            }
            else if (state == PlayModeStateChange.ExitingPlayMode) Cleanup();
        }
        static void Log(string message, string trace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) runtimeError = message + "\n" + trace;
        }
        static void Tick()
        {
            if (routine == null || !EditorApplication.isPlaying || EditorApplication.isPaused) return;
            if (testKeyboard != null) testKeyboard.MakeCurrent();
            if (testMouse != null) testMouse.MakeCurrent();
            if (drivingInput) Cursor.lockState = CursorLockMode.Locked;
            if (Time.frameCount == lastFrame) return;
            if (Time.time < waitUntil) return;
            lastFrame = Time.frameCount;
            try
            {
                if (runtimeError != null) throw new Exception("Runtime error: " + runtimeError);
                if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Play Mode checks exceeded timeout.");
                if (!routine.MoveNext()) { Finish(true, "All checks passed."); return; }
                if (routine.Current is float seconds) waitUntil = Time.time + seconds;
            }
            catch (Exception e) { Finish(false, e.ToString()); }
        }
        static void Check(bool condition, string label)
        {
            if (!condition) throw new Exception("FAIL: " + label);
            report.AppendLine("PASS: " + label); File.WriteAllText(activeReportPath, report.ToString());
        }
        static void Cleanup()
        {
            EditorApplication.update -= Tick; Application.logMessageReceived -= Log;
            (routine as IDisposable)?.Dispose(); routine = null;
            if (capturedInputSettings)
            {
                Application.runInBackground = savedBackground;
                InputSystem.settings.backgroundBehavior = savedInputBackground;
                InputSystem.settings.editorInputBehaviorInPlayMode = savedEditorInput;
                capturedInputSettings = false;
            }
            if (testKeyboard != null && testKeyboard.added) InputSystem.RemoveDevice(testKeyboard);
            if (originalKeyboard != null && originalKeyboard.added) originalKeyboard.MakeCurrent();
            if (testMouse != null && testMouse.added) InputSystem.RemoveDevice(testMouse);
            if (originalMouse != null && originalMouse.added) originalMouse.MakeCurrent();
            testKeyboard = null; originalKeyboard = null;
            testMouse = null; originalMouse = null; drivingInput = false;
        }
        static void Finish(bool success, string detail)
        {
            report.AppendLine(success ? "RESULT: PASS" : "RESULT: FAIL"); report.AppendLine(detail);
            File.WriteAllText(activeReportPath, report.ToString()); Cleanup();
            EditorApplication.ExitPlaymode();
        }

        static IEnumerator ForestWeapons()
        {
            report = new StringBuilder("ForestTest: actual weapon switching and rendered poses\n");
            yield return .4f;
            var player = Object.FindFirstObjectByType<PlayerController>();
            player.enabled = false;
            foreach (var enemy in Object.FindObjectsByType<EnemyAI>(FindObjectsSortMode.None)) enemy.enabled = false;
            var combat = player.GetComponent<CharacterCombat>();
            var switcher = player.GetComponent<WeaponSwitcher>();
            var ui = Object.FindFirstObjectByType<CombatUI>();
            Check(switcher && switcher.weapons.Length == 8 && ui.weaponLabel, "Forest player and HUD have all weapon references");
            var authored = switcher.UsesSceneHolders
                ? switcher.sceneHolders.SelectMany(item => new[] { item.rightHolder.transform, item.leftHolder ? item.leftHolder.transform : null, item.rightModel }).Where(item => item).ToArray()
                : Array.Empty<Transform>();
            var authoredPositions = authored.Select(item => item.localPosition).ToArray();
            var authoredRotations = authored.Select(item => item.localRotation).ToArray();
            var authoredScales = authored.Select(item => item.localScale).ToArray();
            if (switcher.UsesSceneHolders)
                Check(!combat.GetComponentsInChildren<WeaponGripHandle>(true).Any(), "Forest uses plain scene holders with no grip-profile components");
            var camera = new GameObject("Weapon review camera").AddComponent<Camera>();
            camera.enabled = false; camera.orthographic = true; camera.orthographicSize = 1.8f;
            camera.nearClipPlane = .01f; camera.farClipPlane = 30; camera.cullingMask = 1 << 31;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.08f, .12f, .17f);
            camera.transform.position = combat.transform.position + combat.transform.forward * 7 + combat.transform.right * 3 + Vector3.up * 2;
            camera.transform.LookAt(combat.AimPoint);
            var light = new GameObject("Weapon review light").AddComponent<Light>();
            light.type = LightType.Directional; light.intensity = 2; light.cullingMask = 1 << 31;
            light.transform.rotation = camera.transform.rotation * Quaternion.Euler(25, -30, 0);
            var target = new RenderTexture(1000, 800, 24);
            try
            {
                for (int index = 0; index < switcher.weapons.Length; index++)
                {
                    Check(switcher.Select(index), "Forest selects " + switcher.weapons[index].displayName);
                    yield return .25f;
                    combat.Animation.animator.Play("Locomotion", 0, 0); combat.Animation.animator.Update(.2f);
                    Check(switcher.CurrentIndex == index && ui.weaponLabel.text.Contains(switcher.CurrentName), "Forest model, animations and HUD switch to " + switcher.CurrentName);
                    if (switcher.UsesSceneHolders)
                    {
                        Check(switcher.sceneHolders.Select((item, slot) => item.rightHolder.activeSelf == (slot == index) && (!item.leftHolder || item.leftHolder.activeSelf == (slot == index))).All(value => value), "Only the selected weapon holders are active: " + switcher.CurrentName);
                        Check(authored.Select((item, slot) => item.localPosition == authoredPositions[slot] && Quaternion.Angle(item.localRotation, authoredRotations[slot]) < .001f && item.localScale == authoredScales[slot]).All(value => value), "Switching preserves every authored holder and model Transform: " + switcher.CurrentName);
                    }
                    var renderers = combat.Animation.animator.GetComponentsInChildren<Renderer>().Where(r => r.enabled && !(r is TrailRenderer)).ToArray();
                    Check(renderers.All(r => Vector3.Distance(r.bounds.center, combat.AimPoint) < 4), switcher.CurrentName + " rendered geometry remains near the character");
                    var bounds = renderers[0].bounds;
                    foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                    float horizontal = 0, vertical = 0;
                    for (int corner = 0; corner < 8; corner++)
                    {
                        var point = bounds.center + Vector3.Scale(bounds.extents, new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1));
                        var relative = Quaternion.Inverse(camera.transform.rotation) * (point - bounds.center);
                        horizontal = Mathf.Max(horizontal, Mathf.Abs(relative.x)); vertical = Mathf.Max(vertical, Mathf.Abs(relative.y));
                    }
                    camera.orthographicSize = Mathf.Max(vertical, horizontal / (target.width / (float)target.height)) * 1.12f;
                    camera.transform.position = bounds.center - camera.transform.forward * 10;
                    var transforms = combat.GetComponentsInChildren<Transform>(true);
                    var layers = transforms.Select(t => t.gameObject.layer).ToArray();
                    foreach (var item in transforms) item.gameObject.layer = 31;
                    try
                    {
                        UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera, new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = target });
                        var previous = RenderTexture.active; RenderTexture.active = target;
                        var texture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                        try
                        {
                            texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0); texture.Apply();
                            File.WriteAllBytes("Library/CombatWeapons.pose" + index + ".png", texture.EncodeToPNG());
                        }
                        finally { Object.Destroy(texture); RenderTexture.active = previous; }
                    }
                    finally { for (int i = 0; i < transforms.Length; i++) transforms[i].gameObject.layer = layers[i]; }
                }
                if (switcher.UsesSceneHolders)
                {
                    var holder = switcher.sceneHolders[0].rightHolder.transform;
                    int originalId = holder.GetInstanceID();
                    var position = holder.localPosition; var rotation = holder.localRotation; var scale = holder.localScale;
                    holder.localPosition += new Vector3(.001f, .002f, .003f);
                    holder.localRotation *= Quaternion.Euler(5, 15, 10); holder.localScale *= 1.1f;
                    var editedPosition = holder.localPosition; var editedRotation = holder.localRotation; var editedScale = holder.localScale;
                    switcher.Select(0); yield return .05f; switcher.Select(1); yield return .05f; switcher.Select(0); yield return .05f;
                    Check(holder && holder.GetInstanceID() == originalId && holder.localPosition == editedPosition && Quaternion.Angle(holder.localRotation, editedRotation) < .001f && holder.localScale == editedScale,
                        "A manually moved, rotated and scaled holder keeps the same instance and Transform after switching away and back");
                    holder.localPosition = position; holder.localRotation = rotation; holder.localScale = scale;
                }
                switcher.Select(0); yield return .2f;
                ScreenCapture.CaptureScreenshot("Library/CombatWeapons.forest.png"); yield return .3f;
                File.WriteAllText("Library/CombatWeapons.forest-tests.txt", report.ToString() + "RESULT: PASS\n");
            }
            finally { target.Release(); Object.Destroy(target); Object.Destroy(camera.gameObject); Object.Destroy(light.gameObject); }
        }
        static void Place(CharacterCombat actor, Vector3 position, Quaternion rotation)
        {
            var controller = actor.GetComponent<CharacterController>(); controller.enabled = false;
            actor.transform.SetPositionAndRotation(position, rotation); controller.enabled = true; Physics.SyncTransforms();
        }
        static void Reset(CharacterCombat player, CharacterCombat enemy, float distance = 1.7f)
        {
            player.Respawn(); enemy.Respawn();
            Place(player, new Vector3(0, .04f, 0), Quaternion.identity);
            Place(enemy, new Vector3(0, .04f, distance), Quaternion.Euler(0, 180, 0));
        }
        static IEnumerator Checks()
        {
            yield return .4f;
            var input = Object.FindFirstObjectByType<PlayerController>();
            var ai = Object.FindFirstObjectByType<EnemyAI>();
            var p = input.GetComponent<CharacterCombat>(); var e = ai.GetComponent<CharacterCombat>();
            var ui = Object.FindFirstObjectByType<CombatUI>();
            CombatSceneBuilder.ValidateScene(p, e);
            Check(Object.FindFirstObjectByType<CombatUI>() && Object.FindFirstObjectByType<CombatFeedback>(), "Scene references, HUD, feedback, valid Generic Avatars and root motion disabled");
            var rigData = AssetDatabase.LoadAssetAtPath<CombatRigData>(CombatRigImportChecks.RigPath);
            Check(rigData && AssetDatabase.GetAssetPath(rigData.model) == CombatProjectPaths.Model, "Scene uses the centred R15_Base_New model");
            Check(p.Animation.animator.avatar == rigData.model.GetComponent<Animator>().avatar && e.Animation.animator.avatar == p.Animation.animator.avatar, "Both actors use the new Generic Avatar");
            Check(AssetDatabase.GetAssetPath(p.weapon.light.clip).StartsWith(CombatProjectPaths.Clips) && AssetDatabase.GetAssetPath(p.weapon.heavy.clip).StartsWith(CombatProjectPaths.Clips), "Both attacks use the prepared Trident clips");
            var importedClips = AssetDatabase.LoadAllAssetsAtPath(CombatProjectPaths.Animations).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToArray();
            foreach (var source in importedClips) { var adapted = CombatAnimationImport.Adapt(source, rigData.model); Object.DestroyImmediate(adapted); }
            var dependencies = AssetDatabase.GetDependencies(CombatSceneBuilder.ScenePath, true);
            Check(!dependencies.Any(path => path.Contains("BASE_ANIM") || path.Contains("WeaponFitting")), "Fitting-only BASE_ANIM is absent from all gameplay dependencies");
            Check(importedClips.Length > 0, $"All {importedClips.Length} Trident clips have matching paths on the new model");
            Check(ui.playerHealth.sprite && ui.playerPosture.sprite && ui.enemyHealth.sprite && ui.enemyPosture.sprite, "All HUD bars have valid fill sprites");
            Check(Mathf.Approximately(ui.playerPosture.fillAmount, p.Posture.Fraction), "HUD posture fill follows the resource");
            input.enabled = false; ai.enabled = false;
            Reset(p, e);
            yield return .1f;
            var hand = p.hitDetection.bladeBase.parent.parent;
            Vector3 handBefore = hand.position;
            var handRenderer = p.Animation.animator.GetComponentsInChildren<Renderer>().First(r => r.name.Contains("RightHand.MeshPart"));
            Vector3 meshBefore = handRenderer.bounds.center;
            Check(p.TryAttack(false), "Light attack starts");
            bool sawActive = false, handMoved = false, meshMoved = false;
            while (p.IsAttacking)
            {
                if (p.AttackNormalizedTime < p.weapon.light.activeStart - .03f) CheckNoDamage(e);
                sawActive |= p.Phase == AttackPhase.Active;
                handMoved |= Vector3.Distance(handBefore, hand.position) > .06f;
                meshMoved |= Vector3.Distance(meshBefore, handRenderer.bounds.center) > .06f;
                yield return null;
            }
            Check(sawActive && handMoved, "R15 hand and attached weapon animate through the active phase");
            Check(meshMoved, "The rendered RightHand geometry follows the animated bone");
            var rootBone = p.Animation.animator.GetComponentsInChildren<Transform>().Single(t => t.name == "HumanoidRootPart");
            var relativeRoot = p.transform.InverseTransformPoint(rootBone.position);
            Check(new Vector2(relativeRoot.x, relativeRoot.z).magnitude < .1f && relativeRoot.y > .6f && relativeRoot.y < 1.8f, "The new rig stays centred inside its CharacterController");
            Check(Mathf.Approximately(e.Health.Current, e.Health.maximum - p.weapon.light.healthDamage), "Swept/volume contact hits exactly once per light swing and never during windup");
            Reset(p, e); yield return .1f;
            Check(p.TryAttack(true), "Heavy attack starts");
            while (p.IsAttacking) yield return null;
            Check(Mathf.Approximately(e.Health.Current, e.Health.maximum - p.weapon.heavy.healthDamage), "Heavy hit uses its configured damage");

            Reset(p, e); yield return .1f;
            p.TryAttack(false);
            while (p.IsAttacking && p.AttackNormalizedTime < .83f) yield return null;
            p.TryAttack(false);
            float comboDeadline = Time.time + 3;
            while ((p.IsAttacking || e.Health.Current > e.Health.maximum - p.weapon.light.healthDamage * 2) && Time.time < comboDeadline) yield return null;
            Check(Mathf.Approximately(e.Health.Current, e.Health.maximum - p.weapon.light.healthDamage * 2), "A late recovery input buffers one following swing");

            Reset(p, e, 7); yield return .1f;
            p.attackSpeedMultiplier = .65f;
            float start = Time.time; p.TryAttack(false);
            while (p.IsAttacking && p.Phase != AttackPhase.Active) yield return null;
            float slowWindup = Time.time - start;
            while (p.IsAttacking) yield return null;
            float slowDuration = Time.time - start;
            p.attackSpeedMultiplier = 1.6f;
            start = Time.time; p.TryAttack(false);
            while (p.IsAttacking && p.Phase != AttackPhase.Active) yield return null;
            float fastWindup = Time.time - start;
            while (p.IsAttacking) yield return null;
            float fastDuration = Time.time - start;
            report.AppendLine($"Measured slow/fast: windup {slowWindup:F3}/{fastWindup:F3}s; duration {slowDuration:F3}/{fastDuration:F3}s");
            Check(slowDuration > fastDuration * 1.9f && slowWindup > fastWindup * 1.7f, "AttackSpeedMultiplier retimes both Animator playback and active-window onset");
            p.attackSpeedMultiplier = .5f; p.TryAttack(false);
            while (p.AttackNormalizedTime < .12f) yield return null;
            float n0 = p.AttackNormalizedTime; yield return .12f; float slowDelta = p.AttackNormalizedTime - n0;
            p.attackSpeedMultiplier = 2; n0 = p.AttackNormalizedTime; yield return .12f; float fastDelta = p.AttackNormalizedTime - n0;
            Check(fastDelta > slowDelta * 2.3f, "Changing speed during a swing immediately retimes its animation and combat clock");
            while (p.IsAttacking) yield return null;
            p.attackSpeedMultiplier = 1;
            var speedWeapon = Object.Instantiate(p.weapon);
            var originalWeapon = p.weapon;
            try
            {
                p.weapon = speedWeapon;
                speedWeapon.requiredStrength = Mathf.Max(1, p.Strength) * 3;
                float weak = p.EffectiveAttackSpeed;
                speedWeapon.requiredStrength = p.Strength;
                float adequate = p.EffectiveAttackSpeed;
                speedWeapon.requiredStrength = Mathf.Max(0, p.Strength - 5);
                float surplus = p.EffectiveAttackSpeed;
                Check(weak < adequate && Mathf.Approximately(adequate, surplus)
                    && Mathf.Approximately(adequate, speedWeapon.baseAttackSpeed),
                    "Strength below requirement slows attacks; meeting and exceeding it gives normal speed");
            }
            finally { p.weapon = originalWeapon; Object.Destroy(speedWeapon); }

            Reset(p, e); yield return .1f;
            p.SetGuard(true);
            Check(p.DeflectReady, "Fresh guard press opens deflect window");
            var result = p.ReceiveHit(e, e.weapon.light, p.AimPoint);
            Check(result == HitResult.Deflected && p.Health.Current == p.Health.maximum && e.Posture.Current > 35, "Deflect prevents HP damage and pressures attacker's posture");
            Check(Time.timeScale < .1f, "Deflect triggers hit stop");
            p.SetGuard(false); p.SetGuard(true);
            Check(!p.DeflectReady, "Repeated guard presses cannot immediately rearm deflect");
            yield return .3f;
            Check(Mathf.Approximately(Time.timeScale, 1), "Hit stop restores time scale");
            float heldGuardHealth = p.Health.Current;
            result = p.ReceiveHit(e, e.weapon.light, p.AimPoint);
            float chipDamage = e.weapon.light.healthDamage * e.WeaponDamageMultiplier * e.outgoingDamageMultiplier
                * Mathf.Max(p.weapon.blockChipFraction, p.playerBlockChipFraction);
            Check(result == HitResult.Blocked && p.Posture.Current > 0
                && Mathf.Approximately(p.Health.Current, heldGuardHealth - chipDamage),
                "Held guard applies configured chip damage and builds defender posture");
            p.transform.rotation = Quaternion.Euler(0, 180, 0);
            result = p.ReceiveHit(e, e.weapon.light, p.AimPoint);
            Check(result == HitResult.Blocked && p.Health.Current < heldGuardHealth,
                "Existing omnidirectional player guard also applies chip to rear strikes");

            Reset(p, e); yield return .1f;
            e.TryAttack(true);
            // Arm near contact in seconds, converted to the actual clip's normalized
            // clock. A fixed normalized lead is too early for long imported clips.
            float normalizedLead = p.deflectWindow * .4f / e.weapon.heavy.Duration(e.EffectiveAttackSpeed);
            while (e.IsAttacking && e.AttackNormalizedTime < e.weapon.heavy.activeStart - normalizedLead) yield return null;
            p.SetGuard(true);
            report.AppendLine($"Animated deflect probe: normalized={e.AttackNormalizedTime:F3}, lead={normalizedLead:F3}, ready={p.DeflectReady}");
            float deflectExpires = Time.time + 2;
            while (p.LastResult != "DEFLECT!" && Time.time < deflectExpires)
            {
                yield return null;
            }
            report.AppendLine($"Animated deflect result: {p.LastResult}, playerHP={p.Health.Current}, attackerPosture={e.Posture.Current}, attacking={e.IsAttacking}");
            Check(p.LastResult == "DEFLECT!" && p.Health.Current == p.Health.maximum && !e.IsAttacking, "A real animated heavy weapon contact is deflected and interrupts the attacker");
            yield return .2f;

            Reset(p, e); yield return .1f;
            e.Posture.Add(e.Posture.maximum);
            Check(e.Posture.IsBroken && !e.CanAct && p.FindDeathblowTarget() == e, "Posture break disables combat and exposes a nearby deathblow target");
            p.TryAttack(false); while (p.IsAttacking) yield return null;
            Check(e.Health.IsDead, "Deathblow kills the broken enemy at the animation's active phase");
            e.respawnDelay = .4f; e.Respawn(); e.Health.Damage(999);
            yield return .7f;
            Check(!e.Health.IsDead && e.Health.Current == e.Health.maximum && !e.Posture.IsBroken, "Enemy automatically respawns with restored resources");
            p.respawnDelay = .4f; p.Health.Damage(999); yield return .7f;
            Check(!p.Health.IsDead && p.Health.Current == p.Health.maximum, "Player automatically respawns");

            Reset(p, e); yield return .1f;
            p.Posture.recoveryDelay = .1f; p.Posture.Add(60); yield return .2f;
            float fullStart = p.Posture.Current; yield return .5f; float fullRecovery = fullStart - p.Posture.Current;
            p.Health.Damage(p.Health.maximum * .9f); p.Posture.Add(60); yield return .2f;
            float lowStart = p.Posture.Current; yield return .5f; float lowRecovery = lowStart - p.Posture.Current;
            Check(fullRecovery > lowRecovery * 2, "Low health substantially slows posture recovery");
            p.Posture.recoveryDelay = 1.7f;

            Reset(p, e, 5); yield return .2f;
            input.ToggleLock(); Check(input.LockTarget == e, "Lock-on selects nearest living enemy");
            input.ToggleLock(); Check(!input.LockTarget, "Lock-on toggles off");
            ai.enabled = true; ai.heavyAttackChance = 0;
            float initialDistance = Vector3.Distance(p.transform.position, e.transform.position);
            yield return 1.0f;
            Check(Vector3.Distance(p.transform.position, e.transform.position) < initialDistance - .8f, "Bot detects and approaches player");
            float hp = p.Health.Current; float expires = Time.time + 8;
            while (p.Health.Current >= hp && Time.time < expires) yield return null;
            Check(p.Health.Current < hp, "Bot's telegraphed attack makes real contact");
            ai.enabled = false;

            Reset(p, e, 6); yield return .2f;
            EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
            input.enabled = true; Cursor.lockState = CursorLockMode.Locked;
            originalKeyboard = Keyboard.current;
            originalMouse = Mouse.current;
            testKeyboard = InputSystem.AddDevice<Keyboard>("CombatChecks");
            testMouse = InputSystem.AddDevice<Mouse>("CombatChecksMouse");
            InputSystem.QueueStateEvent(testMouse, new MouseState());
            drivingInput = true;
            var keyboard = testKeyboard;
            Vector3 initial = p.transform.position;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            yield return .45f;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            Check(Vector3.Distance(initial, p.transform.position) > .7f, "WASD input moves CharacterController relative to camera");
            yield return .15f;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space)); yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return .15f;
            Check(p.transform.position.y > .3f, "Space input makes the player jump");
            yield return .9f;
            Check(p.transform.position.y < .15f, "Player returns to arena floor after jump");
            input.enabled = false;
            drivingInput = false;
            var rig = input.cameraRig;
            typeof(CameraController).GetField("yaw", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(rig, 0f);
            typeof(CameraController).GetField("pitch", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(rig, 19f);
            Place(p, new Vector3(9, .04f, -6.5f), Quaternion.identity); yield return .5f;
            report.AppendLine("Camera collision probe position: " + rig.transform.position);
            Check(rig.transform.position.z > -7.8f, "Camera collision pulls the camera in front of a tall arena pillar");
            Reset(p, e, 3.5f); yield return .3f;
            input.ToggleLock(); Cursor.lockState = CursorLockMode.Locked; yield return .5f;
            Check(ui.lockMarker.enabled && ui.lockMarker.text.Length > 0, "Lock marker projects onto the visible enemy");
            var weapons = p.GetComponent<WeaponSwitcher>();
            Check(weapons && weapons.weapons.Length == 8 && ui.weaponLabel, "All eight weapon loadouts and the weapon HUD are connected");
            input.enabled = true; drivingInput = true;
            var digitKeys = new[] { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8 };
            for (int index = 0; index < weapons.weapons.Length; index++)
            {
                input.enabled = true;
                Reset(p, e, 6); yield return .1f;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(digitKeys[index])); yield return .08f;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return .12f;
                input.enabled = false;
                var loadout = weapons.weapons[index];
                Check(weapons.CurrentIndex == index && p.weapon == loadout.weapon && p.Animation.animator.runtimeAnimatorController == loadout.controller, $"Key {index + 1} equips {loadout.displayName}, its animations and combat data");
                Check(ui.weaponLabel.text.Contains(loadout.displayName) && ui.weaponLabel.text.Contains("[" + (index + 1) + "]"), loadout.displayName + " is shown in the HUD");
                Check(p.hitDetection.bladeBase.IsChildOf(weapons.rightHand) && p.hitDetection.bladeTip.IsChildOf(weapons.rightHand), loadout.displayName + " has live weapon contacts on the right hand");
                bool dual = loadout.leftHandVisual;
                Check(dual ? p.hitDetection.secondaryTip && p.hitDetection.secondaryTip.IsChildOf(weapons.leftHand) : !p.hitDetection.secondaryTip, loadout.displayName + " uses the correct number of hands");
                var relative = p.transform.InverseTransformPoint(rootBone.position);
                report.AppendLine($"{loadout.displayName} idle root: {relative:F3}");
                Check(new Vector2(relative.x, relative.z).magnitude < .15f && relative.y > .5f && relative.y < 1.9f, loadout.displayName + " stays centred inside the CharacterController");
                p.SetGuard(true); yield return .15f;
                Check(p.IsGuarding, loadout.displayName + " can guard"); p.SetGuard(false);
                Reset(p, e); yield return .1f;
                Check(p.TryAttack(false), loadout.displayName + " light attack starts");
                while (p.IsAttacking) yield return null;
                Check(Mathf.Approximately(e.Health.Current, e.Health.maximum - p.weapon.light.healthDamage), loadout.displayName + " light attack hits once, including dual weapons");
                Reset(p, e); yield return .1f;
                Check(p.TryAttack(true), loadout.displayName + " heavy attack starts");
                while (p.IsAttacking) yield return null;
                Check(Mathf.Approximately(e.Health.Current, e.Health.maximum - p.weapon.heavy.healthDamage), loadout.displayName + " heavy attack hits once");
                ScreenCapture.CaptureScreenshot("Library/CombatWeapons." + index + ".png"); yield return .1f;
            }
            Reset(p, e, 6); yield return .1f;
            p.TryAttack(false); weapons.Select(0);
            Check(weapons.CurrentIndex == 7 && weapons.PendingIndex == 0 && p.IsAttacking, "Weapon changes requested during an attack wait for its completion");
            while (p.IsAttacking) yield return null;
            yield return .15f;
            Check(weapons.CurrentIndex == 0 && weapons.PendingIndex == -1, "Pending weapon change applies after recovery");
            p.Health.Damage(999);
            Check(!weapons.Select(1) && weapons.CurrentIndex == 0, "A dead character cannot switch weapons");
            p.Respawn(); yield return .1f;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Numpad8)); yield return .08f;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return .08f;
            Check(weapons.CurrentIndex == 7, "Numpad 8 also selects Requiem");
            weapons.Select(0); input.enabled = false; drivingInput = false;
            var progressionChecks = ProgressionChecks(p, e);
            try { while (progressionChecks.MoveNext()) yield return progressionChecks.Current; }
            finally { (progressionChecks as IDisposable)?.Dispose(); }
            ScreenCapture.CaptureScreenshot("Library/CombatPrototype.play.png"); yield return .4f;
            Check(File.Exists("Library/CombatPrototype.play.png"), "Play Mode screenshot captured");
        }
        static void CheckNoDamage(CharacterCombat enemy)
        {
            if (!Mathf.Approximately(enemy.Health.Current, enemy.Health.maximum)) throw new Exception("Damage before active window.");
        }
    }
}
