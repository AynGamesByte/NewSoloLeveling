using System;
using System.Collections;
using System.Linq;
using MoreMountains.Feedbacks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static partial class CombatPlayModeChecks
    {
        [MenuItem("Tools/Combat/Check Feel and Knockback")]
        public static void RunFeel()
        {
            if (EditorApplication.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Feel checks require a saved scene in Edit Mode.");
            EditorSceneManager.OpenScene("Assets/Game/Scenes/ForestTest.unity");
            SessionState.SetBool("CombatPrototype.Feel", true); SessionState.SetBool(Pending, true);
            EditorApplication.EnterPlaymode();
        }

        static IEnumerator FeelChecks()
        {
            System.IO.Directory.CreateDirectory("Captures/CombatVisualSlice");
            var spawner = Object.FindFirstObjectByType<BrainrotSpawner>(); spawner.enabled = false;
            foreach (var actor in Object.FindObjectsByType<BrainrotEnemy>(FindObjectsSortMode.None)) Object.Destroy(actor.gameObject);
            yield return .25f;
            var input = Object.FindFirstObjectByType<PlayerController>(); input.enabled = false;
            var player = input.GetComponent<CharacterCombat>();
            var global = Object.FindFirstObjectByType<CombatFeedback>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BrainrotContentSetup.Prefabs + "/Common/Pipi Kiwi.prefab");
            var actorObject = Object.Instantiate(prefab, new Vector3(0,.04f,1.7f), Quaternion.Euler(0,180,0));
            var brainrot = actorObject.GetComponent<BrainrotEnemy>(); brainrot.enabled = false; brainrot.ApplyLevel(40);
            var enemy = brainrot.Combat;
            var body = actorObject.GetComponent<CombatFeelTarget>();
            var knockback = actorObject.GetComponent<BrainrotKnockback>();
            var renderer = body.impactPivot.GetComponentInChildren<Renderer>();
            var material = renderer.sharedMaterial;
            var tint = new MaterialPropertyBlock();
            var tap = new AttackDefinition { healthDamage = 2, postureDamage = 0 };
            GameObject wall = null, edge = null;
            float timeScaleBefore = Time.timeScale;
            var camera = input.cameraRig;
            var ui = Object.FindFirstObjectByType<CombatUI>();
            bool promptBefore = ui.prompt.gameObject.activeSelf;
            bool cameraBefore = camera.enabled;
            Vector3 cameraPosition = camera.transform.position; Quaternion cameraRotation = camera.transform.rotation;
            try
            {
                Check(global.hitFeedback && global.heavyHitFeedback && global.criticalFeedback && global.blockFeedback && global.deflectFeedback
                    && global.postureFeedback && global.deathFeedback && global.slamFeedback && global.swingFeedback && global.heavySwingFeedback,
                    "Existing combat feedback owner has all ten authored Feel presets");
                Check(global.visualProfile && global.VisualCapacity > 0 && body.cinematicReactions,
                    "Forest uses purchased VFX profile, warmed visual pools and the Pipi Kiwi reaction pilot");
                var purchased = global.transform.Find("Purchased VFX Pool");
                Check(purchased && purchased.GetComponentsInChildren<AudioSource>(true).Length == 0,
                    "Purchased visual variants contain no audio sources");
                Check(purchased.GetComponentsInChildren<ParticleSystem>(true).All(p => !p.main.loop && !p.main.playOnAwake
                    && p.main.stopAction == ParticleSystemStopAction.None && p.main.maxParticles <= 32),
                    "Purchased particles are bounded, non-looping and safe to reuse");
                Check(purchased.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled).SelectMany(r => r.sharedMaterials)
                    .Where(m => m).All(m => !m.shader.name.Contains("GrabPass") && !m.shader.name.Contains("BuiltIn")),
                    "Slice excludes GrabPass and Built-in-only materials");
                Check(global.hitFeedback.FeedbacksList.Any(f => f is MMF_Particles) && global.hitFeedback.FeedbacksList.Any(f => f is MMF_Sound)
                    && global.hitFeedback.FeedbacksList.Any(f => f is CombatFeelImpact), "Feel drives particles, pooled sound and the existing camera/hit-stop adapter");
                var paths = AssetDatabase.FindAssets("t:Prefab", new[] { BrainrotContentSetup.Prefabs });
                Check(paths.Length == 70 && paths.All(g => {
                    var target = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)).GetComponent<CombatFeelTarget>();
                    return target && target.cinematicReactions && target.impactPivot && target.deathFeedback
                        && target.deathDistance > 0 && target.deathHeight > 0
                        && target.deathFeedback.FeedbacksList.OfType<CombatFeelSquash>().Any(s => s.RemapCurveOne <= .55f);
                }), "All70 brainrot prefabs enable the cinematic death launch and strong contact compression");
                Check(paths.Length == 70 && paths.All(g => {
                    var p = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g));
                    var target = p.GetComponent<CombatFeelTarget>();
                    return p.GetComponent<BrainrotKnockback>() && target && target.impactPivot && target.hitFeedback &&
                        target.hitFeedback.FeedbacksList.Any(f => f is MMF_SquashAndStretch) &&
                        target.hitFeedback.FeedbacksList.OfType<MMF_Flicker>().All(f => f.UseMaterialPropertyBlocks);
                }), "All70 saved brainrot prefabs contain native Feel body feedback, shared-material flash and knockback");
                Check(global.hitFeedback.FeedbacksList.All(f => f != null && f.GetType().IsSerializable)
                    && body.hitFeedback.FeedbacksList.All(f => f != null && f.GetType().IsSerializable),
                    "Feedback managed references reload with Unity6-compatible serializable concrete types");
                Check(body.impactPivot.parent == enemy.transform.Find("Visual/Motion") && enemy.hitDetection.bladeBase.parent == body.impactPivot.parent,
                    "Feel deformation has its own pivot and does not move the weapon contact markers");
                Check(player.Feel && !player.Feel.impactPivot, "R15 gets body flash without a rig or weapon-holder hierarchy change");
                Reset(player,enemy); yield return .15f;
                float baseFov = camera.GetComponent<Camera>().fieldOfView;
                Quaternion controlBasis = camera.LookRotation;
                int poolCapacity = global.VisualCapacity;
                int soundSources = global.GetComponentsInChildren<AudioSource>(true).Length;
                Check(soundSources >= 10 && global.GetComponentsInChildren<MMF_Player>().SelectMany(p=>p.FeedbacksList).OfType<MMF_Sound>()
                    .All(s=>s.PlayMethod == MMF_Sound.PlayMethods.Pool), "Audio sources are warmed pools, never created on each impact");

                int hitCount = global.hitFeedback.PlayCount, bodyCount = body.hitFeedback.PlayCount;
                Vector3 before = enemy.transform.position;
                enemy.ReceiveHit(player,tap,enemy.AimPoint);
                Check(knockback.IsActive && global.hitFeedback.PlayCount == hitCount+1 && body.hitFeedback.PlayCount == bodyCount+1,
                    "Positive damage immediately triggers one hurt preset and one physical recoil");
                Check(Time.timeScale < .1f, "A confirmed ordinary hit has a short hit-stop");
                yield return null;
                float minimumImpactFov = camera.GetComponent<Camera>().fieldOfView;
                renderer.GetPropertyBlock(tint,0);
                Check(tint.GetColor("_BaseColor").r > 1, "Native Feel flicker brightens the target through a material property block");
                float flashUntil = Time.unscaledTime + .035f;
                while (Time.unscaledTime < flashUntil)
                {
                    minimumImpactFov = Mathf.Min(minimumImpactFov, camera.GetComponent<Camera>().fieldOfView);
                    yield return null;
                }
                Check(minimumImpactFov < baseFov - .3f,
                    "Confirmed contact punches camera FOV during hit-stop");
                Check(Quaternion.Angle(controlBasis, camera.LookRotation) < .01f,
                    "Visual camera impulse leaves the movement/orbit basis unchanged");
                Check(body.impactPivot.localScale.y < .98f && body.impactPivot.localScale.x > 1, "Native Feel compresses the body and conserves volume");
                yield return .45f;
                float travel = Vector3.Dot(enemy.transform.position-before,Vector3.forward);
                Check(travel > knockback.distance * .8f && travel <= knockback.distance + .05f && !knockback.IsActive,
                    "Ordinary damage pushes the enemy its authored recoil distance and stops (actual="+travel+", active="+knockback.IsActive+")");
                renderer.GetPropertyBlock(tint,0);
                Check(Vector3.Distance(body.impactPivot.localScale,Vector3.one)<.001f && tint.GetColor("_BaseColor") == Color.white
                    && renderer.sharedMaterial == material, "Scale and tint return exactly to rest without cloning the atlas material");
                Check(Mathf.Approximately(Time.timeScale,1), "Ordinary hit-stop restores the prior time scale");
                yield return .2f;
                Check(Mathf.Abs(camera.GetComponent<Camera>().fieldOfView - baseFov) < .01f,
                    "Camera FOV returns exactly to its resting lens");

                Reset(player,enemy); yield return .15f; before=enemy.transform.position;
                for (int i=0;i<10;i++) enemy.ReceiveHit(player,tap,enemy.AimPoint);
                yield return .35f;
                Check((enemy.transform.position-before).magnitude <= knockback.maximumDistance+.05f
                    && Vector3.Distance(body.impactPivot.localScale,Vector3.one)<.001f,
                    "Repeated hits refresh bounded recoil and leave no accumulated visual scale");
                Check(global.GetComponentsInChildren<AudioSource>(true).Length == soundSources && renderer.sharedMaterial == material,
                    "Rapid impacts do not grow audio-source or material instances");
                Check(global.VisualCapacity == poolCapacity && purchased.childCount == poolCapacity,
                    "Rapid contacts recycle the fixed visual pool without creating objects");

                Reset(player,enemy); yield return .15f;
                hitCount=global.hitFeedback.PlayCount; bodyCount=body.hitFeedback.PlayCount;
                enemy.ReceiveHit(player,new AttackDefinition{healthDamage=0,postureDamage=0},enemy.AimPoint);
                Check(!knockback.IsActive && global.hitFeedback.PlayCount==hitCount && body.hitFeedback.PlayCount==bodyCount,
                    "Zero HP damage produces no hurt recoil or hit feedback");
                Check(enemy.ReceiveHit(enemy,tap,enemy.AimPoint)==HitResult.Ignored && !knockback.IsActive,
                    "Ignored friendly/self contacts do not push the target");
                enemy.SetGuard(true); yield return .25f;
                int blockCount=global.blockFeedback.PlayCount;
                Check(enemy.ReceiveHit(player,tap,enemy.AimPoint)==HitResult.Blocked && !knockback.IsActive
                    && global.blockFeedback.PlayCount==blockCount+1, "Blocked attacks use their own preset without hurt knockback");
                enemy.SetGuard(false);

                Reset(player,enemy); yield return .2f;
                Check(enemy.TryAttack(false),"Resistant high-level enemy starts its actual Animator attack");
                yield return .12f;
                enemy.ReceiveHit(player,tap,enemy.AimPoint);
                Check(enemy.IsAttacking && !enemy.IsStaggered && knockback.IsActive,
                    "High-level recoil does not add a stagger or cancel its attack timeline");
                Reset(player,enemy); yield return .2f;
                int parries=global.deflectFeedback.PlayCount;
                enemy.TryAttack(false);
                while(enemy.IsAttacking&&enemy.AttackNormalizedTime<.32f) yield return null;
                player.SetGuard(true);
                while(enemy.IsAttacking) yield return null;
                Check(global.deflectFeedback.PlayCount==parries+1 && !knockback.IsActive && enemy.Posture.Current>0,
                    "Actual-timeline parry plays its gold preset and posture pressure without HP recoil");
                player.SetGuard(false); yield return .2f;

                Reset(player,enemy); yield return .15f;
                int breaks=global.postureFeedback.PlayCount; enemy.Posture.Add(enemy.Posture.maximum);
                Check(global.postureFeedback.PlayCount==breaks+1 && body.brokenFeedback.PlayCount>0 && enemy.Posture.IsBroken,
                    "Posture break plays a distinct strong preset while preserving the existing stun");
                yield return .2f;
                int crits=global.criticalFeedback.PlayCount; enemy.ReceiveHit(player,tap,enemy.AimPoint);
                Check(global.criticalFeedback.PlayCount==crits+1 && body.criticalFeedback.PlayCount>0,
                    "Critical damage uses the stronger critical preset");
                yield return .3f;

                global.PlayImpact(player.transform.position,0,.07f); global.PlayImpact(player.transform.position,0,.01f);
                float until=Time.unscaledTime+.035f; while(Time.unscaledTime<until) yield return null;
                Check(Time.timeScale<.1f,"A weaker overlapping impact cannot shorten the stronger hit-stop");
                until=Time.unscaledTime+.07f; while(Time.unscaledTime<until) yield return null;
                Check(Mathf.Approximately(Time.timeScale,1),"Overlapping hit-stops restore time without getting stuck");
                Time.timeScale=.5f; global.PlayImpact(player.transform.position,0,.02f);
                until=Time.unscaledTime+.07f; while(Time.unscaledTime<until) yield return null;
                Check(Mathf.Approximately(Time.timeScale,.5f),"Hit-stop preserves a pre-existing non-unit time scale");
                Time.timeScale=0; global.PlayImpact(player.transform.position,0,.03f); yield return null;
                Check(Time.timeScale==0,"Feedback never unpauses a paused world"); Time.timeScale=1;

                Reset(player,enemy); yield return .15f;
                wall=GameObject.CreatePrimitive(PrimitiveType.Cube); wall.name="Temporary recoil wall"; wall.layer=10;
                wall.transform.position=new Vector3(0,1,2.3f); wall.transform.localScale=new Vector3(3,2,.2f); Physics.SyncTransforms();
                enemy.ReceiveHit(player,tap,enemy.AimPoint); yield return .3f;
                Check(enemy.GetComponent<CharacterController>().bounds.max.z <= wall.GetComponent<Collider>().bounds.min.z+.08f,
                    "CharacterController recoil stops against a wall instead of tunneling through it");
                Object.Destroy(wall); wall=null; yield return null;
                edge=GameObject.CreatePrimitive(PrimitiveType.Cube); edge.name="Temporary recoil ledge"; edge.layer=10;
                edge.transform.position=new Vector3(30,-.5f,0); edge.transform.localScale=new Vector3(2,1,3);
                Place(enemy,new Vector3(30.4f,.04f,0),Quaternion.identity); Physics.SyncTransforms();
                knockback.Kick(Vector3.right,2); yield return .3f;
                Check(enemy.transform.position.x < 30.85f && enemy.transform.position.y > -.1f && !knockback.IsActive,
                    "Ground probing stops recoil before an unsupported ledge");
                Object.Destroy(edge); edge=null;
                Reset(player,enemy); yield return .15f;
                knockback.Kick(Vector3.forward); enemy.Respawn();
                Check(!knockback.IsActive && Vector3.Distance(body.impactPivot.localScale,Vector3.one)<.001f,
                    "Respawn/debug reset clears residual physical and visual recoil");

                Reset(player,enemy); yield return .15f;
                int slams=global.slamFeedback.PlayCount;
                Place(player,enemy.transform.position-Vector3.forward*(actorObject.GetComponent<BrainrotEnemy>().balance.SlamRadiusAt(actorObject.GetComponent<BrainrotEnemy>().level)+2),Quaternion.identity);
                float hp=player.Health.Current; enemy.TryAttack(true);
                while(enemy.IsAttacking) yield return null;
                Check(global.slamFeedback.PlayCount==slams+1 && player.Health.Current==hp,
                    "A missed slam emits exactly one landing preset at actual activeStart without dealing damage");
                Check(Mathf.Approximately(Time.timeScale,1),"Missed landing effects do not add hit-stop");

                Reset(player,enemy); yield return .15f;
                camera.enabled=false;
                Place(player,new Vector3(5,.04f,29),Quaternion.identity);
                Place(enemy,new Vector3(5,.04f,30.7f),Quaternion.Euler(0,180,0));
                camera.transform.SetPositionAndRotation(new Vector3(10,3.6f,24.3f),Quaternion.LookRotation(new Vector3(5,1.1f,30.1f)-new Vector3(10,3.6f,24.3f)));
                ui.prompt.gameObject.SetActive(false);
                yield return .2f;
                ScreenCapture.CaptureScreenshot("Captures/CombatVisualSlice/Forest_BeforeContact.png"); yield return null;
                hitCount=global.hitFeedback.PlayCount; player.TryAttack(false);
                while(player.IsAttacking&&global.hitFeedback.PlayCount==hitCount) yield return null;
                Check(global.hitFeedback.PlayCount>hitCount,"A real player weapon contact triggers the authored impact preset");
                until=Time.unscaledTime+.025f; while(Time.unscaledTime<until) yield return null;
                Check(purchased.GetComponentsInChildren<ParticleSystem>().Any(p => p.particleCount > 0 && p.GetComponent<Renderer>().isVisible),
                    "Purchased impact particles remain alive and visible in the forest Game View");
                ScreenCapture.CaptureScreenshot("Captures/CombatVisualSlice/Hit_PlayMode.png");
                until=Time.unscaledTime+.055f; while(Time.unscaledTime<until) yield return null;
                ScreenCapture.CaptureScreenshot("Captures/CombatVisualSlice/Hit_Release.png"); yield return .3f;
                player.Respawn(); enemy.Respawn();
                Place(player,new Vector3(5,.04f,29),Quaternion.identity);
                Place(enemy,new Vector3(5,.04f,30.7f),Quaternion.Euler(0,180,0));
                yield return .2f;
                enemy.TryAttack(false);
                while(enemy.IsAttacking&&enemy.AttackNormalizedTime<.32f) yield return null;
                player.SetGuard(true); while(enemy.IsAttacking) yield return null;
                until=Time.unscaledTime+.11f; while(Time.unscaledTime<until) yield return null;
                ScreenCapture.CaptureScreenshot("Captures/CombatVisualSlice/Parry_PlayMode.png"); player.SetGuard(false); yield return .3f;
                player.Respawn(); enemy.Respawn();
                Place(player,new Vector3(5,.04f,28),Quaternion.identity);
                Place(enemy,new Vector3(5,.04f,30.6f),Quaternion.Euler(0,180,0));
                yield return .2f; slams=global.slamFeedback.PlayCount; enemy.TryAttack(true);
                while(enemy.IsAttacking&&global.slamFeedback.PlayCount==slams) yield return null;
                until=Time.unscaledTime+.03f; while(Time.unscaledTime<until) yield return null;
                Check(purchased.Cast<Transform>().Where(t => t.name.StartsWith("Landing Wave"))
                    .SelectMany(t => t.GetComponentsInChildren<ParticleSystem>()).Any(p => p.particleCount > 0 && p.GetComponent<Renderer>().isVisible),
                    "AoE landing ring remains alive and visible on the forest ground");
                ScreenCapture.CaptureScreenshot("Captures/CombatVisualSlice/Slam_PlayMode.png");
                while(enemy.IsAttacking) yield return null;
                int deaths=global.deathFeedback.PlayCount;
                Vector3 corpseRoot = enemy.transform.position;
                enemy.ReceiveHit(player,new AttackDefinition{healthDamage=99999,postureDamage=0},enemy.AimPoint);
                Check(global.deathFeedback.PlayCount==deaths+1 && body.deathFeedback.PlayCount>0 && !knockback.IsActive,
                    "Lethal damage plays defeat once and ends physical recoil");
                CombatFeedback.Emit(HitResult.Deathblow,enemy.AimPoint);
                Check(global.deathFeedback.PlayCount==deaths+1,"The deathblow notification cannot duplicate the defeat burst");
                until=Time.unscaledTime+.045f; while(Time.unscaledTime<until) yield return null;
                ScreenCapture.CaptureScreenshot("Captures/CombatVisualSlice/Defeat_Contact.png");
                until=Time.unscaledTime+.2f; while(Time.unscaledTime<until) yield return null;
                Check(Vector3.Distance(enemy.transform.position,corpseRoot)<.001f && body.impactPivot.localPosition.sqrMagnitude>.1f,
                    "Lethal launch moves only the visual pivot, preserving the dead actor's gameplay root");
                ScreenCapture.CaptureScreenshot("Captures/CombatVisualSlice/Defeat_Flight.png");
                yield return .47f;
                ScreenCapture.CaptureScreenshot("Captures/CombatVisualSlice/Defeat_Landing.png");
                yield return null; // ScreenCapture reads at end of frame, before restoring the test pose.
                body.ResetFeedbacks();
                Check(Vector3.Distance(body.impactPivot.localScale,Vector3.one)<.001f
                    && body.impactPivot.localPosition.sqrMagnitude<.0001f && Quaternion.Angle(body.impactPivot.localRotation,Quaternion.identity)<.01f,
                    "Reset restores death flight position, rotation and scale exactly");
                yield return .9f;
                Check(global.ActiveVisuals == 0, "All finite purchased effects return to the idle pool");

                actorObject.SetActive(false);
                foreach (var group in paths.Select(AssetDatabase.GUIDToAssetPath)
                    .GroupBy(System.IO.Path.GetDirectoryName).OrderBy(g => g.Key))
                {
                    string rarity = System.IO.Path.GetFileName(group.Key);
                    string samplePath = group.OrderBy(p => p).First();
                    var sample = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(samplePath),
                        new Vector3(5, .04f, 30.6f), Quaternion.Euler(0, 180, 0));
                    try
                    {
                        sample.GetComponent<BrainrotEnemy>().enabled = false;
                        var sampleCombat = sample.GetComponent<CharacterCombat>();
                        var sampleBody = sample.GetComponent<CombatFeelTarget>();
                        Vector3 rootPosition = sample.transform.position;
                        Vector3 restPosition = sampleBody.impactPivot.localPosition;
                        Vector3 restScale = sampleBody.impactPivot.localScale;
                        Quaternion restRotation = sampleBody.impactPivot.localRotation;
                        yield return null;
                        sampleCombat.ReceiveHit(player, new AttackDefinition { healthDamage = 99999, postureDamage = 0 }, sampleCombat.AimPoint);
                        yield return .23f;
                        Check(sampleCombat.Health.IsDead && Vector3.Distance(sample.transform.position, rootPosition) < .001f
                            && Vector3.Distance(sampleBody.impactPivot.localPosition, restPosition) > .2f
                            && Quaternion.Angle(sampleBody.impactPivot.localRotation, restRotation) > 20,
                            rarity + ": lethal hit launches and spins the model without moving its gameplay root");
                        ScreenCapture.CaptureScreenshot("Captures/CombatVisualSlice/Deaths_" + rarity + "_Flight.png");
                        yield return .7f;
                        Check(sampleBody.impactPivot.localScale.sqrMagnitude < .001f,
                            rarity + ": landed model collapses completely");
                        sampleCombat.Respawn();
                        Check(Vector3.Distance(sampleBody.impactPivot.localPosition, restPosition) < .001f
                            && Vector3.Distance(sampleBody.impactPivot.localScale, restScale) < .001f
                            && Quaternion.Angle(sampleBody.impactPivot.localRotation, restRotation) < .01f,
                            rarity + ": respawn restores the original model pose and scale");
                    }
                    finally { Object.Destroy(sample); }
                    yield return null;
                }

                var progressionUI = Object.FindFirstObjectByType<CharacterProgressionUI>();
                Check(progressionUI && progressionUI.enableTestProgression && progressionUI.testProgressionButton
                    && global.followPlayerProgression, "Forest authors a test level button and binds visual power to player progression");
                int levelBefore = player.Progression.Level;
                long pointsBefore = player.Progression.UnspentPoints;
                float strengthBefore = player.Strength, radiusBefore = player.hitDetection.ContactRadius;
                float powerBefore = global.CurrentSpectacleTier;
                originalKeyboard = Keyboard.current; originalMouse = Mouse.current;
                testKeyboard = InputSystem.AddDevice<Keyboard>("AnimePowerChecks");
                testMouse = InputSystem.AddDevice<Mouse>("AnimePowerChecksMouse");
                progressionUI.SetOpen(true); yield return null;
                ScreenCapture.CaptureScreenshot("Captures/CombatVisualSlice/TestProgression_Button.png"); yield return null;
                var buttonRect = (RectTransform)progressionUI.testProgressionButton.transform;
                Vector2 buttonPosition = RectTransformUtility.WorldToScreenPoint(null, buttonRect.TransformPoint(buttonRect.rect.center));
                InputSystem.QueueStateEvent(testMouse, new MouseState { position = buttonPosition }); yield return .05f;
                InputSystem.QueueStateEvent(testMouse, new MouseState { position = buttonPosition }.WithButton(MouseButton.Left)); yield return .05f;
                InputSystem.QueueStateEvent(testMouse, new MouseState { position = buttonPosition }); yield return .05f;
                Check(player.Progression.Level == levelBefore + 10 && player.Progression.UnspentPoints == pointsBefore + 10,
                    "Clicking the authored test button grants ten normal levels and their unspent points");
                Check(global.CurrentSpectacleTier > powerBefore && player.Strength == strengthBefore
                    && player.hitDetection.ContactRadius == radiusBefore,
                    "Earned levels grow visual power without changing allocated Strength or weapon contact geometry");
                progressionUI.SetOpen(false);
                int beforeShortcut = player.Progression.Level;
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.F8)); yield return .05f;
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState()); yield return .05f;
                Check(player.Progression.Level == beforeShortcut + 10 && !progressionUI.IsOpen,
                    "F8 grants ten levels directly during combat with the character panel closed");
                for (int i = 0; i < 4; i++) progressionUI.GrantTestLevels();
                Check(Mathf.Approximately(global.CurrentSpectacleTier, global.visualProfile.tiers.Length - 1),
                    "Repeated test boosts reach the strongest authored visual tier");
                progressionUI.SetOpen(false);
                // The earlier corpse has reached its existing timed cleanup by now.
                actorObject = Object.Instantiate(prefab, new Vector3(5, .04f, 30.7f), Quaternion.Euler(0, 180, 0));
                brainrot = actorObject.GetComponent<BrainrotEnemy>(); brainrot.enabled = false; brainrot.ApplyLevel(40);
                enemy = brainrot.Combat;
                body = actorObject.GetComponent<CombatFeelTarget>();
                player.Respawn(); enemy.Respawn();
                Place(player, new Vector3(5, .04f, 29), Quaternion.identity);
                Place(enemy, new Vector3(5, .04f, 30.7f), Quaternion.Euler(0, 180, 0));
                yield return .2f;
                hitCount = global.hitFeedback.PlayCount; player.TryAttack(false);
                while (player.IsAttacking && global.hitFeedback.PlayCount == hitCount) yield return null;
                Check(global.hitFeedback.PlayCount > hitCount, "Maximum anime power still uses a real Animator weapon contact");
                until = Time.unscaledTime + .025f; while (Time.unscaledTime < until) yield return null;
                ScreenCapture.CaptureScreenshot("Captures/CombatVisualSlice/Overdrive_Hit.png");
                until = Time.unscaledTime + .055f; while (Time.unscaledTime < until) yield return null;
                ScreenCapture.CaptureScreenshot("Captures/CombatVisualSlice/Overdrive_Release.png");
                while (player.IsAttacking) yield return null;
                yield return .4f;
                camera.enabled = true;
                player.Respawn(); enemy.Respawn();
                Place(player, new Vector3(5, .04f, 29), Quaternion.identity);
                Place(enemy, new Vector3(5, .04f, 30.7f), Quaternion.Euler(0, 180, 0));
                yield return .5f;
                enemy.TryAttack(false);
                while (enemy.IsAttacking && enemy.AttackNormalizedTime < .32f) yield return null;
                player.SetGuard(true); while (enemy.IsAttacking) yield return null;
                until = Time.unscaledTime + .085f; while (Time.unscaledTime < until) yield return null;
                ScreenCapture.CaptureScreenshot("Captures/CombatVisualSlice/Overdrive_Parry_GameCamera.png");
                player.SetGuard(false); yield return .5f;
                enemy.ReceiveHit(player, new AttackDefinition { healthDamage = 99999, postureDamage = 0 }, enemy.AimPoint);
                until = Time.unscaledTime + .4f; while (Time.unscaledTime < until) yield return null;
                Check(body.impactPivot.localScale.y > 1.1f, "High-power corpse stretches in flight after the native Feel contact compression");
                ScreenCapture.CaptureScreenshot("Captures/CombatVisualSlice/Overdrive_Defeat_GameCamera.png");
                until = Time.unscaledTime + .25f; while (Time.unscaledTime < until) yield return null;
                ScreenCapture.CaptureScreenshot("Captures/CombatVisualSlice/Overdrive_Landing_GameCamera.png");
                yield return 1f;
                Check(global.ActiveVisuals == 0 && global.VisualCapacity == poolCapacity,
                    "Unlocked high-power layers return to the same fixed pool without creating impact objects");
                if (actorObject) Object.Destroy(actorObject); actorObject = null; yield return null;
                var polish = MotionPolishChecks(player, global, camera, prefab);
                try { while (polish.MoveNext()) yield return polish.Current; }
                finally { (polish as IDisposable)?.Dispose(); }
            }
            finally
            {
                if(wall) Object.Destroy(wall); if(edge) Object.Destroy(edge); if(actorObject) Object.Destroy(actorObject);
                Time.timeScale=timeScaleBefore;
                camera.transform.SetPositionAndRotation(cameraPosition,cameraRotation); camera.enabled=cameraBefore;
                ui.prompt.gameObject.SetActive(promptBefore);
                input.enabled=true; spawner.enabled=true;
            }
        }

        static IEnumerator MotionPolishChecks(CharacterCombat player, CombatFeedback feedback, CameraController camera, GameObject prefab)
        {
            var actor = Object.Instantiate(prefab, new Vector3(5, .04f, 34), Quaternion.Euler(0, 180, 0));
            var brainrot = actor.GetComponent<BrainrotEnemy>(); brainrot.enabled = false; brainrot.ApplyLevel(40);
            var enemy = brainrot.Combat;
            var animation = player.Animation;
            bool accentsBefore = animation.playerAttackAccents;
            GameObject wall = null;
            try
            {
                player.Respawn();
                Place(player, new Vector3(5, .04f, 29), Quaternion.identity);
                camera.enabled = false;
                camera.transform.SetPositionAndRotation(new Vector3(9, 3.1f, 25),
                    Quaternion.LookRotation(new Vector3(5, 1.1f, 29.5f) - new Vector3(9, 3.1f, 25)));
                yield return .15f;
                animation.playerAttackAccents = true;
                player.TryAttack(false);
                while (player.IsAttacking && player.AttackNormalizedTime < player.weapon.light.activeStart * .4f) yield return null;
                ScreenCapture.CaptureScreenshot("Captures/CombatVisualSlice/Motion_Anticipation.png"); yield return null;
                var torso = animation.animator.transform.Find("__r15_Armature/HumanoidRootPart/LowerTorso/UpperTorso");
                Quaternion coiled = torso.localRotation;
                Vector3 root = player.transform.position;
                animation.playerAttackAccents = false; animation.animator.Update(0);
                Check(Quaternion.Angle(coiled, torso.localRotation) > 2 && Vector3.Distance(root, player.transform.position) < .001f,
                    "Player windup visibly coils the torso while leaving the actor root fixed");
                animation.playerAttackAccents = true;
                while (player.IsAttacking && player.AttackNormalizedTime < player.weapon.light.activeStart + .02f) yield return null;
                Vector3 tip = player.hitDetection.bladeTip.position, bladeBase = player.hitDetection.bladeBase.position;
                animation.playerAttackAccents = false; animation.animator.Update(0);
                Check(Vector3.Distance(tip, player.hitDetection.bladeTip.position) < .003f
                    && Vector3.Distance(bladeBase, player.hitDetection.bladeBase.position) < .003f,
                    "Active contact markers match the untouched Animator pose when presentation accents are toggled");
                animation.playerAttackAccents = true;
                var pool = feedback.transform.Find("Purchased VFX Pool");
                var arc = pool.Cast<Transform>().FirstOrDefault(t => t.gameObject.activeSelf && t.name.StartsWith("Azure Slash"));
                Check(arc && Vector3.Distance(arc.position, (tip + bladeBase) * .5f) < .18f,
                    "Purchased slash starts at the real blade rather than a detached screen anchor");
                float until = Time.unscaledTime + .09f; while (Time.unscaledTime < until) yield return null;
                Vector3 released = arc.position;
                yield return .035f;
                Check(Vector3.Distance(released, arc.position) < .001f,
                    "Blade-following slash detaches into world space after its short follow-through");
                while (player.IsAttacking)
                {
                    if (player.Phase == AttackPhase.Recovery && player.AttackNormalizedTime > player.weapon.light.activeEnd + .04f)
                    { ScreenCapture.CaptureScreenshot("Captures/CombatVisualSlice/Motion_FollowThrough.png"); break; }
                    yield return null;
                }
                while (player.IsAttacking) yield return null;
                yield return .2f;
                enemy.Respawn(); player.Respawn();
                Place(player, new Vector3(5, .04f, 29), Quaternion.identity);
                Place(enemy, new Vector3(5, .04f, 30.7f), Quaternion.Euler(0, 180, 0));
                yield return .15f;
                int count = player.weapon.LightAttackCount, queued = -1;
                var stops = new float[count];
                float hp = enemy.Health.Current;
                player.TryAttack(false);
                while (player.IsAttacking)
                {
                    int step = player.ComboIndex;
                    if (enemy.Health.Current < hp) { stops[step] = feedback.LastHitStopDuration; hp = enemy.Health.Current; }
                    if (step < count - 1 && queued != step && player.AttackNormalizedTime > .5f)
                    { player.TryAttack(false); queued = step; }
                    yield return null;
                }
                Check(stops[0] > 0 && stops[count - 1] > stops[0] * 1.25f,
                    "Real buffered light combo has a sharper first hit and a longer final contact pause");
                yield return .5f;
                camera.enabled = true; yield return .5f;
                Vector3 rest = camera.transform.position; Quaternion basis = camera.LookRotation;
                camera.Impact(basis * Vector3.right, .15f, 2, 0, .3f); yield return null;
                Check((Quaternion.Inverse(basis) * (camera.transform.position - rest)).x > .015f,
                    "Side strike produces a directional camera kick across the screen");
                yield return .35f;
                rest = camera.transform.position;
                camera.Impact(basis * Vector3.down, .15f, 2, 0, .3f); yield return null;
                Check((Quaternion.Inverse(basis) * (camera.transform.position - rest)).y < -.015f
                    && Quaternion.Angle(basis, camera.LookRotation) < .01f,
                    "Downward strike kicks the camera down without rotating the input basis");
                yield return .35f;
                player.Respawn(); enemy.Respawn();
                Place(player, new Vector3(5, .04f, 29), Quaternion.identity);
                Place(enemy, new Vector3(5, .04f, 30.7f), Quaternion.Euler(0, 180, 0));
                wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.name = "Temporary visual contact wall"; wall.layer = 10;
                wall.transform.position = new Vector3(5, 1, 32.2f); wall.transform.localScale = new Vector3(3, 3, .2f);
                Physics.SyncTransforms(); yield return .2f;
                Vector3 corpseRoot = enemy.transform.position;
                enemy.ReceiveHit(player, new AttackDefinition { healthDamage = 99999, postureDamage = 0 }, enemy.AimPoint);
                yield return .56f;
                int wallBursts = pool.Cast<Transform>().Count(t => t.gameObject.activeSelf && t.name.StartsWith("Wall Dust"));
                Check(wallBursts == 1 && Vector3.Distance(corpseRoot, enemy.transform.position) < .001f,
                    "Existing wall-limited death flight emits one purchased wall puff without altering enemy motion");
                ScreenCapture.CaptureScreenshot("Captures/CombatVisualSlice/Motion_WallContact.png");
                yield return .15f;
                Check(pool.Cast<Transform>().Any(t => t.gameObject.activeSelf && t.name.StartsWith("Landing Dust"))
                    && pool.Cast<Transform>().Any(t => t.gameObject.activeSelf && t.name.StartsWith("Ground Scuff")),
                    "Landing layers add purchased dust and a short ground crack mark");
                ScreenCapture.CaptureScreenshot("Captures/CombatVisualSlice/Motion_GroundContact.png");
                yield return 1.1f;
                Check(feedback.ActiveVisuals == 0, "Motion/contact additions leave every visual pool idle after completion");
            }
            finally
            {
                animation.playerAttackAccents = accentsBefore;
                if (actor) Object.Destroy(actor); if (wall) Object.Destroy(wall);
            }
        }
    }
}
