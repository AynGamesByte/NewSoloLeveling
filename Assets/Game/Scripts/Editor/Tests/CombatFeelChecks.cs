using System;
using System.Collections;
using System.Linq;
using MoreMountains.Feedbacks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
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
                Check(global.hitFeedback.FeedbacksList.Any(f => f is MMF_Particles) && global.hitFeedback.FeedbacksList.Any(f => f is MMF_Sound)
                    && global.hitFeedback.FeedbacksList.Any(f => f is CombatFeelImpact), "Feel drives particles, pooled sound and the existing camera/hit-stop adapter");
                var paths = AssetDatabase.FindAssets("t:Prefab", new[] { BrainrotContentSetup.Prefabs });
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
                renderer.GetPropertyBlock(tint,0);
                Check(tint.GetColor("_BaseColor").r > 1, "Native Feel flicker brightens the target through a material property block");
                float flashUntil = Time.unscaledTime + .035f;
                while (Time.unscaledTime < flashUntil) yield return null;
                Check(body.impactPivot.localScale.y < .98f && body.impactPivot.localScale.x > 1, "Native Feel compresses the body and conserves volume");
                yield return .3f;
                float travel = Vector3.Dot(enemy.transform.position-before,Vector3.forward);
                Check(travel > .2f && travel <= .3f && !knockback.IsActive,
                    "Ordinary damage pushes the enemy about0.28m and stops (actual="+travel+", active="+knockback.IsActive+")");
                renderer.GetPropertyBlock(tint,0);
                Check(Vector3.Distance(body.impactPivot.localScale,Vector3.one)<.001f && tint.GetColor("_BaseColor") == Color.white
                    && renderer.sharedMaterial == material, "Scale and tint return exactly to rest without cloning the atlas material");
                Check(Mathf.Approximately(Time.timeScale,1), "Ordinary hit-stop restores the prior time scale");

                Reset(player,enemy); yield return .15f; before=enemy.transform.position;
                for (int i=0;i<10;i++) enemy.ReceiveHit(player,tap,enemy.AimPoint);
                yield return .35f;
                Check((enemy.transform.position-before).magnitude <= knockback.maximumDistance+.05f
                    && Vector3.Distance(body.impactPivot.localScale,Vector3.one)<.001f,
                    "Repeated hits refresh bounded recoil and leave no accumulated visual scale");
                Check(global.GetComponentsInChildren<AudioSource>(true).Length == soundSources && renderer.sharedMaterial == material,
                    "Rapid impacts do not grow audio-source or material instances");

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
                Place(player,new Vector3(0,.04f,-4),Quaternion.identity);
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
                hitCount=global.hitFeedback.PlayCount; player.TryAttack(false);
                while(player.IsAttacking&&global.hitFeedback.PlayCount==hitCount) yield return null;
                Check(global.hitFeedback.PlayCount>hitCount,"A real player weapon contact triggers the authored impact preset");
                until=Time.unscaledTime+.025f; while(Time.unscaledTime<until) yield return null;
                var hitParticles=global.hitFeedback.FeedbacksList.OfType<MMF_Particles>().First().BoundParticleSystem;
                Check(hitParticles.particleCount>0 && hitParticles.GetComponent<Renderer>().isVisible,
                    "Impact particles remain alive and visible in the forest Game View");
                ScreenCapture.CaptureScreenshot("Captures/CombatFeel/Hit_PlayMode.png"); yield return .3f;
                player.Respawn(); enemy.Respawn();
                Place(player,new Vector3(5,.04f,29),Quaternion.identity);
                Place(enemy,new Vector3(5,.04f,30.7f),Quaternion.Euler(0,180,0));
                yield return .2f;
                enemy.TryAttack(false);
                while(enemy.IsAttacking&&enemy.AttackNormalizedTime<.32f) yield return null;
                player.SetGuard(true); while(enemy.IsAttacking) yield return null;
                ScreenCapture.CaptureScreenshot("Captures/CombatFeel/Parry_PlayMode.png"); player.SetGuard(false); yield return .3f;
                player.Respawn(); enemy.Respawn();
                Place(player,new Vector3(5,.04f,28),Quaternion.identity);
                Place(enemy,new Vector3(5,.04f,30.6f),Quaternion.Euler(0,180,0));
                yield return .2f; slams=global.slamFeedback.PlayCount; enemy.TryAttack(true);
                while(enemy.IsAttacking&&global.slamFeedback.PlayCount==slams) yield return null;
                until=Time.unscaledTime+.03f; while(Time.unscaledTime<until) yield return null;
                Check(global.slamWave.particleCount>0 && global.slamWave.GetComponent<Renderer>().isVisible,
                    "AoE landing ring remains alive and visible on the forest ground");
                ScreenCapture.CaptureScreenshot("Captures/CombatFeel/Slam_PlayMode.png");
                while(enemy.IsAttacking) yield return null;
                int deaths=global.deathFeedback.PlayCount;
                enemy.ReceiveHit(player,new AttackDefinition{healthDamage=99999,postureDamage=0},enemy.AimPoint);
                Check(global.deathFeedback.PlayCount==deaths+1 && body.deathFeedback.PlayCount>0 && !knockback.IsActive,
                    "Lethal damage plays defeat once and ends physical recoil");
                CombatFeedback.Emit(HitResult.Deathblow,enemy.AimPoint);
                Check(global.deathFeedback.PlayCount==deaths+1,"The deathblow notification cannot duplicate the defeat burst");
                yield return .3f;
                Check(Vector3.Distance(body.impactPivot.localScale,Vector3.one)<.001f,"Defeat compression also settles to its original scale");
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
    }
}
