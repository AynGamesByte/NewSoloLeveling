using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MoreMountains.Feedbacks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static class CombatFeelSetup
    {
        public const string PresetPath = "Assets/Game/Prefabs/Effects/CombatFeelPresets.prefab";
        const string Materials = "Assets/Game/Materials/Effects/CombatFeel";
        const string Audio = "Assets/Game/Audio/CombatFeel";

        [MenuItem("Tools/Combat/Set Up Feel Combat Feedback")]
        public static void Apply()
        {
            var original = SceneManager.GetActiveScene();
            string originalPath = original.path;
            if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.sceneCount != 1 || original.isDirty)
                throw new InvalidOperationException("Feel setup needs one saved scene in Edit Mode.");
            Folder("Assets/Game/Prefabs/Effects"); Folder(Materials); Folder(Audio);
            CreatePresets();
            var paths = AssetDatabase.FindAssets("t:Prefab", new[] { BrainrotContentSetup.Prefabs })
                .Select(AssetDatabase.GUIDToAssetPath).Concat(new[] {
                    "Assets/Game/Prefabs/Characters/Player.prefab", "Assets/Game/Prefabs/Characters/TrainingSentinel.prefab" });
            int changed = 0;
            foreach (string path in paths)
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    if (!AddActorFeedback(root)) continue;
                    PrefabUtility.SaveAsPrefabAsset(root, path); changed++;
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            foreach (string path in new[] { "Assets/Game/Scenes/ForestTest.unity", "Assets/Game/Scenes/CombatTest.unity" })
            {
                var scene = SceneManager.GetActiveScene().path == path ? SceneManager.GetActiveScene() : EditorSceneManager.OpenScene(path);
                ApplyToScene(scene);
                EditorSceneManager.SaveScene(scene);
            }
            if (SceneManager.GetActiveScene().path != originalPath) EditorSceneManager.OpenScene(originalPath);
            AssetDatabase.SaveAssets();
            Debug.Log("Feel combat: updated " + changed + " character prefabs and connected both combat scenes. Existing presets are preserved on repeat setup.");
        }

        static void ApplyToScene(Scene scene)
        {
            var owner = Object.FindFirstObjectByType<CombatFeedback>();
            if (!owner) throw new InvalidOperationException("Existing CombatFeedback missing in " + scene.path);
            var root = owner.transform.Find("Feel Combat Presets");
            if (!root)
            {
                root = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PresetPath), scene)).transform;
                root.SetParent(owner.transform, false);
            }
            MMF_Player Find(string n) => root.Find(n).GetComponent<MMF_Player>();
            owner.hitFeedback = Find("Hit"); owner.heavyHitFeedback = Find("Heavy Hit"); owner.criticalFeedback = Find("Critical");
            owner.blockFeedback = Find("Block"); owner.deflectFeedback = Find("Deflect"); owner.postureFeedback = Find("Posture Break");
            owner.deathFeedback = Find("Defeat"); owner.slamFeedback = Find("Slam"); owner.swingFeedback = Find("Swing"); owner.heavySwingFeedback = Find("Heavy Swing");
            owner.slamWave = root.Find("Slam Wave").GetComponent<ParticleSystem>();
            EditorUtility.SetDirty(owner);
            foreach (var actor in Object.FindObjectsByType<CharacterCombat>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (AddActorFeedback(actor.gameObject)) EditorUtility.SetDirty(actor.gameObject);
            }
            EditorSceneManager.MarkSceneDirty(scene);
        }

        internal static bool AddActorFeedback(GameObject root)
        {
            var target = root.GetComponent<CombatFeelTarget>();
            if (target && target.hitFeedback) return false;
            var combat = root.GetComponent<CharacterCombat>();
            if (!combat) return false;
            if (!target) target = root.AddComponent<CombatFeelTarget>();
            bool brainrot = root.GetComponent<BrainrotEnemy>();
            Renderer[] renderers;
            if (brainrot)
            {
                if (!root.GetComponent<BrainrotKnockback>()) root.AddComponent<BrainrotKnockback>();
                var motion = root.transform.Find("Visual/Motion");
                var model = motion.Find("Model");
                var pivot = motion.Find("Impact");
                if (!pivot) { pivot = Child(motion, "Impact"); model.SetParent(pivot, false); }
                target.impactPivot = pivot;
                target.cinematicReactions = true;
                renderers = pivot.GetComponentsInChildren<Renderer>(true);
            }
            else
            {
                // Keep the R15 hierarchy, all bones, and authored weapon holders in place.
                renderers = root.GetComponentsInChildren<Renderer>(true).Where(r => r.name.StartsWith("r15.model/", StringComparison.Ordinal)).ToArray();
            }
            if (renderers.Length == 0) throw new InvalidOperationException("No body renderers on " + root.name);
            var folder = Child(root.transform, "Feel Reactions");
            target.hitFeedback = Body(folder, "Hit", target.impactPivot, renderers, .87f, .16f, brainrot ? new Color(3.2f, 2.8f, 2.4f) : new Color(2.5f,.4f,.3f), .07f);
            target.criticalFeedback = Body(folder, "Critical", target.impactPivot, renderers, .78f, .2f, brainrot ? new Color(3.6f, 2.25f, .8f) : new Color(2.9f,.45f,.3f), .09f);
            target.parriedFeedback = Body(folder, "Parried", target.impactPivot, renderers, .93f, .13f, brainrot ? new Color(3, 2.6f, .9f) : new Color(2,1.6f,.65f), .075f);
            target.brokenFeedback = Body(folder, "Posture Break", target.impactPivot, renderers, .8f, .24f, new Color(3.5f, 1.4f, .3f), .12f);
            target.deathFeedback = Body(folder, "Defeat", target.impactPivot, renderers, brainrot ? .55f : .72f, .25f, new Color(3.6f, 2.8f, 1.3f), .1f);
            EditorUtility.SetDirty(target);
            return true;
        }

        static MMF_Player Body(Transform parent, string name, Transform pivot, Renderer[] renderers, float squash, float duration, Color tint, float flashDuration)
        {
            var player = Player(parent, name);
            if (pivot)
            {
                var scale = Add<CombatFeelSquash>(player, "Body compression and spring return");
                scale.SquashAndStretchTarget = pivot; scale.Mode = MMF_SquashAndStretch.Modes.Absolute;
                scale.Axis = MMF_SquashAndStretch.PossibleAxis.YtoXZ;
                scale.AnimateScaleDuration = duration; scale.RemapCurveZero = 1; scale.RemapCurveOne = squash;
                scale.AnimateCurve = new AnimationCurve(new Keyframe(0,0), new Keyframe(.1f,1), new Keyframe(.62f,-.16f), new Keyframe(1,0));
            }
            var flash = Add<CombatFeelFlash>(player, "Short HDR body flash (shared material preserved)");
            flash.BoundRenderer = renderers[0]; flash.ExtraBoundRenderers = renderers.Skip(1).ToList();
            flash.Mode = MMF_Flicker.Modes.PropertyName; flash.PropertyName = "_BaseColor";
            flash.MaterialIndexes = new[] { 0 }; flash.UseMaterialPropertyBlocks = true;
            flash.FlickerColor = tint; flash.FlickerDuration = flashDuration; flash.FlickerPeriod = flashDuration;
            EditorUtility.SetDirty(player); return player;
        }

        static void CreatePresets()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PresetPath)) return;
            var preview = EditorSceneManager.NewPreviewScene();
            var root = new GameObject("Feel Combat Presets"); SceneManager.MoveGameObjectToScene(root, preview);
            try
            {
                var sparkMaterial = Material("Spark", "MMParticlesHit.png");
                var dustMaterial = Material("Dust", "MMParticlesDust.png");
                var ringMaterial = Material("Ring", "MMParticlesEclipse.png");
                var hit = Particles(root.transform, "Hit Sparks", sparkMaterial, new Color(1,.83f,.4f), .18f, .12f, 2.6f);
                var critical = Particles(root.transform, "Critical Sparks", sparkMaterial, new Color(1,.55f,.12f), .27f, .18f, 3.4f);
                var guard = Particles(root.transform, "Guard Sparks", sparkMaterial, new Color(.7f,.9f,1), .2f, .12f, 2.8f);
                var gold = Particles(root.transform, "Deflect Sparks", sparkMaterial, new Color(1,.84f,.23f), .3f, .18f, 4.3f);
                var broken = Particles(root.transform, "Posture Sparks", sparkMaterial, new Color(1,.36f,.09f), .36f, .2f, 4.8f);
                var death = Particles(root.transform, "Defeat Sparks", sparkMaterial, new Color(1,.73f,.25f), .42f, .23f, 3.6f);
                var dust = Particles(root.transform, "Slam Dust", dustMaterial, new Color(.65f,.55f,.35f,.45f), .55f, .7f, 3.5f);
                var dustShape = dust.shape; dustShape.shapeType = ParticleSystemShapeType.Circle; dustShape.radius = 1.5f;
                dust.transform.localRotation = Quaternion.Euler(90,0,0);
                var wave = Particles(root.transform, "Slam Wave", ringMaterial, new Color(1,.64f,.2f,.65f), .28f, 6, 0);
                var waveShape = wave.shape; waveShape.enabled = false;
                var waveMain = wave.main; waveMain.startRotationX = Mathf.PI * .5f; waveMain.startRotation3D = true;
                var waveRenderer = wave.GetComponent<ParticleSystemRenderer>(); waveRenderer.renderMode = ParticleSystemRenderMode.Mesh;
                // Horizontal quad uses the same soft ring artwork as Feel's particle library.
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                waveRenderer.mesh = quad.GetComponent<MeshFilter>().sharedMesh; Object.DestroyImmediate(quad);
                var waveSize = wave.sizeOverLifetime; waveSize.enabled = true;
                waveSize.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0,.2f,1,1));
                var hitClip = Clip("Assets/Feel/FeelDemos/Barbarians/Sounds/FeelBarbarianHit.wav");
                var strike = Clip("Assets/Feel/FeelDemosURP/Strike/Sounds/FeelStrikeHit.wav");
                var metal = MetalClip("Deflect", 1700, .2f);
                var block = MetalClip("Block", 700, .12f);
                var low = MetalClip("Posture", 250, .23f);
                var attacks = Enumerable.Range(1,5).Select(i => Clip("Assets/Feel/FeelDemos/Barbarians/Sounds/FeelBarbariansAttack" + i + ".wav")).ToArray();
                Preset(root.transform, "Hit", hit, 10, hitClip, .23f, new Vector2(.96f,1.07f), .028f, .024f);
                Preset(root.transform, "Heavy Hit", hit, 16, hitClip, .29f, new Vector2(.8f,.9f), .047f, .035f);
                Preset(root.transform, "Critical", critical, 18, hitClip, .31f, new Vector2(.78f,.86f), .055f, .045f);
                Preset(root.transform, "Block", guard, 6, block, .23f, new Vector2(.9f,1.05f), .018f, 0);
                Preset(root.transform, "Deflect", gold, 24, metal, .29f, new Vector2(.98f,1.07f), .08f, .065f);
                Preset(root.transform, "Posture Break", broken, 26, low, .34f, new Vector2(.8f,.9f), .095f, .07f);
                Preset(root.transform, "Defeat", death, 24, strike, .27f, new Vector2(.8f,.92f), .055f, .045f);
                var slam = Preset(root.transform, "Slam", dust, 20, strike, .26f, new Vector2(.65f,.75f), .06f, 0);
                ParticleFeedback(slam, wave, 1);
                var swing = Player(root.transform, "Swing"); Sound(swing, attacks, .13f, new Vector2(.96f,1.1f));
                var heavy = Player(root.transform, "Heavy Swing"); Sound(heavy, attacks, .17f, new Vector2(.75f,.85f));
                PrefabUtility.SaveAsPrefabAsset(root, PresetPath);
            }
            finally { EditorSceneManager.ClosePreviewScene(preview); }
        }

        static MMF_Player Preset(Transform parent, string name, ParticleSystem particles, int count, AudioClip clip, float volume, Vector2 pitch, float shake, float stop)
        {
            var player = Player(parent, name);
            ParticleFeedback(player, particles, count); Sound(player, new[] { clip }, volume, pitch);
            var impact = Add<CombatFeelImpact>(player, "Current combat camera and hit-stop owner"); impact.cameraShake = shake; impact.hitStop = stop;
            return player;
        }

        static void ParticleFeedback(MMF_Player player, ParticleSystem particles, int count)
        {
            var feedback = Add<CombatFeelParticles>(player, particles.name);
            feedback.Mode = MMF_Particles.Modes.Emit; feedback.BoundParticleSystem = particles; feedback.EmitCount = count;
            feedback.MoveToPosition = true; feedback.StopSystemOnInit = false; feedback.StopSystemOnStopFeedback = false;
            feedback.DeclaredDuration = .1f;
        }

        static void Sound(MMF_Player player, AudioClip[] clips, float volume, Vector2 pitch)
        {
            var feedback = Add<CombatFeelSound>(player, "Pooled impact sound with pitch variation");
            feedback.PlayMethod = MMF_Sound.PlayMethods.Pool; feedback.PoolSize = 3;
            feedback.Sfx = clips.Length == 1 ? clips[0] : null; feedback.RandomSfx = clips.Length > 1 ? clips : Array.Empty<AudioClip>();
            feedback.MinVolume = volume * .9f; feedback.MaxVolume = volume;
            feedback.MinPitch = pitch.x; feedback.MaxPitch = pitch.y;
            feedback.SpatialBlend = .5f; feedback.MinDistance = 3; feedback.MaxDistance = 22;
            feedback.DopplerLevel = 0; feedback.StopSoundOnFeedbackStop = false;
        }

        static MMF_Player Player(Transform parent, string name)
        {
            var player = Child(parent, name).gameObject.AddComponent<MMF_Player>();
            player.InitializationMode = MMFeedbacks.InitializationModes.Awake;
            player.ForceTimescaleMode = true; player.ForcedTimescaleMode = TimescaleModes.Unscaled;
            player.StopFeedbacksOnDisable = true; player.PerformanceMode = true;
            player.CooldownDuration = 0;
            return player;
        }

        static T Add<T>(MMF_Player player, string label) where T : MMF_Feedback, new()
        {
            var feedback = new T { Label = label, Timing = new MMFeedbackTiming { TimescaleMode = TimescaleModes.Unscaled } };
            player.AddFeedback(feedback); return feedback;
        }

        static ParticleSystem Particles(Transform parent, string name, Material material, Color color, float lifetime, float size, float speed)
        {
            var ps = Child(parent, name).gameObject.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = false; main.playOnAwake = false; main.duration = .6f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * .75f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * .6f, speed); main.startSize = new ParticleSystem.MinMaxCurve(size * .55f, size);
            main.startColor = color; main.simulationSpace = ParticleSystemSimulationSpace.World; main.useUnscaledTime = true; main.maxParticles = 192;
            var emission = ps.emission; emission.rateOverTime = 0;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = .08f;
            var colorOverLife = ps.colorOverLifetime; colorOverLife.enabled = true;
            var gradient = new Gradient(); gradient.SetKeys(new[] { new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1) },
                new[] { new GradientAlphaKey(1,0),new GradientAlphaKey(.85f,.3f),new GradientAlphaKey(0,1) });
            colorOverLife.color = gradient;
            var sizeOverLife = ps.sizeOverLifetime; sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0,1,1,.05f));
            var renderer = ps.GetComponent<ParticleSystemRenderer>(); renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; renderer.receiveShadows = false;
            return ps;
        }

        static Material Material(string name, string texture)
        {
            string path = Materials + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path); if (mat) return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = "Combat Feel " + name };
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Feel/MMTools/Accessories/MMVFX/MMParticles/" + texture));
            mat.SetColor("_BaseColor", Color.white); mat.SetFloat("_Surface",1); mat.SetFloat("_Blend",2); mat.SetFloat("_ZWrite",0);
            mat.SetFloat("_Cull",0); mat.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            // Feel's particle artwork has RGB black backgrounds. Additive blending removes
            // the black rectangle without changing the vendor texture/import settings.
            mat.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.One);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); mat.SetOverrideTag("RenderType","Transparent"); mat.renderQueue = 3000;
            AssetDatabase.CreateAsset(mat,path); return mat;
        }

        static AudioClip Clip(string path)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (!clip) throw new FileNotFoundException(path); return clip;
        }

        static AudioClip MetalClip(string name, float frequency, float duration)
        {
            string path = Audio + "/" + name + ".wav";
            if (AssetDatabase.LoadAssetAtPath<AudioClip>(path)) return Clip(path);
            const int rate = 22050; int count = Mathf.CeilToInt(rate * duration);
            using (var writer = new BinaryWriter(File.Open(path, FileMode.CreateNew)))
            {
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); writer.Write(36 + count * 2);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); writer.Write(16); writer.Write((short)1); writer.Write((short)1);
                writer.Write(rate); writer.Write(rate * 2); writer.Write((short)2); writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data")); writer.Write(count * 2);
                uint random = 17;
                for (int i = 0; i < count; i++)
                {
                    float t = i / (float)rate; random = random * 1664525u + 1013904223u;
                    float noise = (random & 65535) / 32768f - 1;
                    float tone = Mathf.Sin(t * frequency * Mathf.PI * 2) * .5f + Mathf.Sin(t * frequency * 2.71f * Mathf.PI * 2) * .2f;
                    float sample = (tone + noise * .15f) * Mathf.Exp(-t * 20) * Mathf.Min(1, t * 1600);
                    writer.Write((short)(Mathf.Clamp(sample,-1,1) * short.MaxValue));
                }
            }
            AssetDatabase.ImportAsset(path); return Clip(path);
        }

        static Transform Child(Transform parent, string name)
        { var t = new GameObject(name).transform; t.SetParent(parent,false); return t; }
        static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\','/'); Folder(parent); AssetDatabase.CreateFolder(parent,Path.GetFileName(path));
        }
    }
}
