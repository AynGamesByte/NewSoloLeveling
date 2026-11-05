using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MoreMountains.Feedbacks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    // Creates editable derivatives of purchased artwork. Never changes vendor files or audio.
    public static partial class CombatVisualSetup
    {
        const string Folder = "Assets/Game/Prefabs/Effects/AnimeImpact";
        const string Materials = "Assets/Game/Materials/Effects/AnimeImpact";
        public const string ProfilePath = "Assets/Game/Configs/CombatVisualImpact.asset";
        const string Flipbook = "Assets/Vefects/Flipbook VFX URP/Elements/";
        const string Toolkit = "Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/";
        const string Pilot = "Assets/Game/Prefabs/Characters/Brainrots/Common/Pipi Kiwi.prefab";

        [MenuItem("Tools/Combat/Visual Impact/Author Forest Vertical Slice")]
        public static void Apply()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty || scene.path != "Assets/Game/Scenes/ForestTest.unity")
                throw new InvalidOperationException("Open the saved ForestTest scene in Edit Mode first. No scene is switched or overwritten.");
            EnsureFolder(Folder); EnsureFolder(Materials);
            EnsureWebFlipbookShader();
            var profile = AssetDatabase.LoadAssetAtPath<CombatVisualProfile>(ProfilePath);
            if (!profile)
            {
                var slash = Adapt(Toolkit + "Slash Blue.prefab", "Azure Slash", 1.35f,
                    new[] { "Core", "Sparks" }, null);
                var contact = Adapt(Flipbook + "Explosion/VFX_Explosion_Magic_01_OS.prefab", "Contact Flash", 2.2f, null,
                    new Color(.55f, .88f, 1));
                var parry = Adapt(Toolkit + "Blue Impact.prefab", "Parry Cross", 1.4f,
                    new[] { "Blue Impact", "ImpactShape", "ImpactShapeLong", "ImpactRing" }, new Color(1, .76f, .2f));
                var burst = Adapt(Flipbook + "Explosion/VFX_Explosion_Magic_01_OS.prefab", "Defeat Energy", 1.8f, null,
                    new Color(.35f, .68f, 1));
                var wave = Adapt(Toolkit + "Toon Explosion.prefab", "Landing Wave", 1.2f,
                    new[] { "ExpansionWave", "Streaks" }, null);
                profile = ScriptableObject.CreateInstance<CombatVisualProfile>();
                profile.tiers = new[] {
                    new CombatVisualProfile.Tier { name = "Awakening", vfx = .78f, camera = .72f, reaction = .8f },
                    new CombatVisualProfile.Tier { name = "Hunter", vfx = 1, camera = 1, reaction = 1 },
                    new CombatVisualProfile.Tier { name = "Monarch", vfx = 1.38f, camera = 1.18f, reaction = 1.35f } };
                profile.accents = new[] {
                    Accent(CombatVisualEvent.Swing, 0, 0, 0, .2f, Layer(slash, .48f, 0, .6f, false, 5)),
                    Accent(CombatVisualEvent.Hit, .085f, 2.5f, .4f, .26f,
                        Layer(contact, .3f, 0, .3f, true, 8)),
                    Accent(CombatVisualEvent.HeavyHit, .13f, 3.5f, .75f, .32f,
                        Layer(contact, .43f, 0, .3f, true, 8), Layer(burst, .27f, .045f, .7f, true, 4)),
                    Accent(CombatVisualEvent.Parry, .17f, 4.5f, 1.3f, .36f,
                        Layer(parry, .55f, 0, .42f, true, 4), Layer(contact, .45f, .065f, .3f, true, 8)),
                    Accent(CombatVisualEvent.PostureBreak, .14f, 3.7f, -.9f, .34f,
                        Layer(parry, .42f, 0, .42f, true, 4), Layer(burst, .35f, .07f, .7f, true, 4)),
                    Accent(CombatVisualEvent.Defeat, .21f, 5.5f, 1.8f, .43f,
                        Layer(contact, .52f, 0, .3f, true, 8), Layer(burst, .57f, .065f, .75f, true, 4)),
                    Accent(CombatVisualEvent.Landing, 0, 0, 0, .2f,
                        Layer(wave, .3f, 0, .6f, false, 4), Layer(burst, .3f, .025f, .65f, true, 4)) };
                AssetDatabase.CreateAsset(profile, ProfilePath);
            }
            var owner = Object.FindFirstObjectByType<CombatFeedback>();
            if (!owner) throw new InvalidOperationException("Forest CombatFeedback missing.");
            Undo.RecordObject(owner, "Connect visual impact profile");
            owner.visualProfile = profile; owner.spectacleTier = 1;
            EditorUtility.SetDirty(owner);
            // Scene overrides leave the old presets available to CombatTest and preserve every sound.
            foreach (var player in new[] { owner.hitFeedback, owner.heavyHitFeedback, owner.criticalFeedback,
                owner.deflectFeedback, owner.postureFeedback, owner.deathFeedback })
            {
                Undo.RecordObject(player, "Replace legacy sparks with purchased VFX");
                foreach (var feedback in player.FeedbacksList)
                    if (feedback is CombatFeelParticles) feedback.Active = false;
                EditorUtility.SetDirty(player);
                PrefabUtility.RecordPrefabInstancePropertyModifications(player);
            }
            var pilot = PrefabUtility.LoadPrefabContents(Pilot);
            try
            {
                var target = pilot.GetComponent<CombatFeelTarget>();
                target.cinematicReactions = true;
                TuneBody(target.hitFeedback, .74f);
                TuneBody(target.criticalFeedback, .64f);
                TuneBody(target.parriedFeedback, .72f);
                TuneBody(target.deathFeedback, .55f);
                foreach (var flash in target.hitFeedback.FeedbacksList.OfType<CombatFeelFlash>())
                {
                    flash.FlickerColor = new Color(1.8f, 2.2f, 2.5f);
                    flash.FlickerDuration = flash.FlickerPeriod = .045f;
                }
                foreach (var flash in target.parriedFeedback.FeedbacksList.OfType<CombatFeelFlash>())
                    flash.FlickerDuration = flash.FlickerPeriod = .045f;
                PrefabUtility.SaveAsPrefabAsset(pilot, Pilot);
            }
            finally { PrefabUtility.UnloadPrefabContents(pilot); }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Visual impact vertical slice authored in ForestTest. Pilot: Pipi Kiwi. Vendor artwork, audio and gameplay preserved.");
            ApplyAnimePower();
        }

        [MenuItem("Tools/Combat/Visual Impact/Enhance Anime Power")]
        public static void ApplyAnimePower()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty || scene.path != "Assets/Game/Scenes/ForestTest.unity")
                throw new InvalidOperationException("Open the saved ForestTest scene in Edit Mode first.");
            var profile = AssetDatabase.LoadAssetAtPath<CombatVisualProfile>(ProfilePath);
            var owner = Object.FindFirstObjectByType<CombatFeedback>();
            if (!profile || !owner) throw new InvalidOperationException("Author the Forest vertical slice first.");
            var slash = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/Azure Slash.prefab");
            var contact = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/Contact Flash.prefab");
            var parry = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/Parry Cross.prefab");
            var burst = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/Defeat Energy.prefab");
            var wave = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/Landing Wave.prefab");
            var echo = Adapt(Flipbook + "Slash/VFX_Slash_02_OS.prefab", "Blade Echo", 2.2f, null, new Color(.5f, .85f, 1));
            var ring = Adapt(Toolkit + "Blue Impact.prefab", "Pressure Ring", 1.7f,
                new[] { "ImpactRing" }, new Color(.55f, .85f, 1));
            var shatter = Adapt(Flipbook + "Impact/VFX_ImpactMagic_01_OS.prefab", "Posture Shatter", 1.8f, null, new Color(.75f, .4f, 1));
            Undo.RecordObject(profile, "Enhance anime combat power");
            profile.tiers = new[] {
                new CombatVisualProfile.Tier { name = "Awakening", vfx = .95f, camera = .8f, reaction = .95f },
                new CombatVisualProfile.Tier { name = "Hunter", vfx = 1.45f, camera = 1, reaction = 1.25f },
                new CombatVisualProfile.Tier { name = "Monarch", vfx = 2.15f, camera = 1.12f, reaction = 1.7f },
                new CombatVisualProfile.Tier { name = "Overdrive", vfx = 2.9f, camera = 1.2f, reaction = 2.15f } };
            profile.levelToSpectacle = new AnimationCurve(new Keyframe(1, 0, .1f, .1f),
                new Keyframe(11, 1, .05f, .05f), new Keyframe(31, 2, 1f / 30, 1f / 30), new Keyframe(61, 3));
            profile.accents = new[] {
                Accent(CombatVisualEvent.Swing, .025f, -1.3f, .15f, .16f,
                    Layer(slash, .62f, 0, .5f, false, 5), Layer(echo, .4f, .035f, .3f, true, 4, .65f)),
                Accent(CombatVisualEvent.Hit, .1f, 3.2f, .45f, .24f,
                    Layer(contact, .45f, 0, .3f, true, 8), Layer(ring, .22f, .035f, .3f, true, 6, .55f)),
                Accent(CombatVisualEvent.HeavyHit, .17f, 4.6f, .9f, .32f,
                    Layer(contact, .64f, 0, .3f, true, 8), Layer(burst, .42f, .045f, .65f, true, 4),
                    Layer(wave, .28f, .07f, .45f, false, 4, .9f, true)),
                Accent(CombatVisualEvent.Parry, .21f, 5.8f, 1.5f, .36f,
                    Layer(parry, .8f, 0, .42f, true, 4), Layer(contact, .55f, .065f, .3f, true, 8),
                    Layer(ring, .5f, .075f, .3f, true, 6), Layer(wave, .27f, .1f, .45f, false, 4, 1.4f, true)),
                Accent(CombatVisualEvent.PostureBreak, .18f, 4.8f, -1.2f, .34f,
                    Layer(shatter, .45f, 0, .38f, true, 3), Layer(ring, .48f, .06f, .3f, true, 6),
                    Layer(wave, .25f, .08f, .45f, false, 4, .65f, true)),
                Accent(CombatVisualEvent.Defeat, .24f, 6.5f, 1.9f, .43f,
                    Layer(contact, .7f, 0, .3f, true, 8), Layer(burst, .8f, .065f, .75f, true, 4),
                    Layer(ring, .45f, .045f, .3f, true, 6), Layer(wave, .32f, .08f, .45f, false, 4, .8f, true)),
                Accent(CombatVisualEvent.Landing, 0, 0, 0, .2f,
                    Layer(wave, .48f, 0, .6f, false, 4), Layer(burst, .36f, .025f, .65f, true, 4)) };
            profile.Find(CombatVisualEvent.Landing).layers[1].offset = new Vector3(0, .45f, -.45f);
            EditorUtility.SetDirty(profile);
            Undo.RecordObject(owner, "Bind combat spectacle to progression");
            owner.followPlayerProgression = true;
            owner.visualProfile = profile;
            EditorUtility.SetDirty(owner);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            ApplyMotionPolish();
        }

        [MenuItem("Tools/Combat/Visual Impact/Apply Motion and Contact Polish")]
        public static void ApplyMotionPolish()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Author visual variants in Edit Mode.");
            var profile = AssetDatabase.LoadAssetAtPath<CombatVisualProfile>(ProfilePath);
            if (!profile) throw new InvalidOperationException("Author the visual impact profile first.");
            Undo.RecordObject(profile, "Polish attack motion and contact readability");
            var dust = Adapt(Flipbook + "Dust/VFX_Dust_Omni_Directional_01_OS.prefab", "Landing Dust", 1.35f, null,
                new Color(.8f, .7f, .48f, .7f));
            var wallDust = Adapt(Flipbook + "Dust/VFX_Dust_Directional_Small_01_OS.prefab", "Wall Dust", 1.5f, null,
                new Color(.8f, .72f, .55f, .7f));
            foreach (var variant in new[] { dust, wallDust })
            {
                var root = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(variant));
                try
                {
                    foreach (var system in root.GetComponentsInChildren<ParticleSystem>(true))
                    { var main = system.main; main.startColor = new Color(1, 1, 1, .6f); }
                    PrefabUtility.SaveAsPrefabAsset(root, AssetDatabase.GetAssetPath(variant));
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            var scuff = Adapt(Toolkit + "Toon Explosion.prefab", "Ground Scuff", 1, new[] { "Burnmark2" },
                new Color(.2f, .23f, .15f, .7f));
            var scuffRoot = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(scuff));
            try
            {
                var system = scuffRoot.GetComponentsInChildren<ParticleSystem>(true).First(p => p.name == "Burnmark2");
                var main = system.main; main.startLifetime = .85f; main.startColor = Color.white;
                var material = system.GetComponent<ParticleSystemRenderer>().sharedMaterial;
                foreach (var keyword in new[] { "COLORRAMP_ON", "COLORRAMPGRAD_ON", "GLOW_ON", "ADDITIVECONFIG_ON", "PREMULTIPLYCOLOR_ON" })
                    material.DisableKeyword(keyword);
                material.SetFloat("_SrcMode", (float)BlendMode.SrcAlpha);
                material.SetFloat("_DstMode", (float)BlendMode.OneMinusSrcAlpha);
                material.SetColor("_Color", new Color(.16f, .19f, .12f, .6f));
                EditorUtility.SetDirty(material);
                PrefabUtility.SaveAsPrefabAsset(scuffRoot, AssetDatabase.GetAssetPath(scuff));
            }
            finally { PrefabUtility.UnloadPrefabContents(scuffRoot); }
            var swing = profile.Find(CombatVisualEvent.Swing);
            if (swing != null)
            {
                foreach (var layer in swing.layers)
                {
                    if (!layer.prefab) continue;
                    layer.followBladeDuration = layer.prefab.name == "Azure Slash" ? .065f : .035f;
                    layer.faceCamera = false;
                    layer.offset = Vector3.zero;
                    if (layer.prefab.name == "Blade Echo")
                    {
                        layer.rotation = new Vector3(90, 0, 0);
                        layer.size = .32f;
                        var echo = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(layer.prefab));
                        try
                        {
                            foreach (var renderer in echo.GetComponentsInChildren<ParticleSystemRenderer>(true))
                                renderer.alignment = ParticleSystemRenderSpace.Local;
                            PrefabUtility.SaveAsPrefabAsset(echo, AssetDatabase.GetAssetPath(layer.prefab));
                        }
                        finally { PrefabUtility.UnloadPrefabContents(echo); }
                    }
                }
            }
            foreach (var accent in profile.accents)
                foreach (var layer in accent.layers)
                    if (layer.prefab && layer.prefab.name == "Contact Flash")
                        layer.size = accent.kind == CombatVisualEvent.Hit ? .36f : accent.kind == CombatVisualEvent.Parry ? .4f
                            : accent.kind == CombatVisualEvent.Defeat ? .55f : .54f;
            var landing = profile.Find(CombatVisualEvent.Landing);
            if (landing != null)
            {
                var layers = landing.layers.Where(l => l.prefab != dust && l.prefab != scuff).ToList();
                var puff = Layer(dust, .34f, .015f, .4f, true, 4); puff.offset = new Vector3(0, .25f, -.2f);
                layers.Add(puff);
                var mark = Layer(scuff, .5f, 0, .95f, false, 4, .6f, true);
                mark.offset = new Vector3(0, .035f, 0);
                layers.Add(mark);
                landing.layers = layers.ToArray();
            }
            var accents = profile.accents.Where(a => a.kind != CombatVisualEvent.WallImpact).ToList();
            accents.Add(Accent(CombatVisualEvent.WallImpact, .035f, .8f, .2f, .18f,
                Layer(wallDust, .25f, 0, .35f, true, 4)));
            profile.accents = accents.ToArray();
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            ApplyEnemySlamFeedback();
        }

        [MenuItem("Tools/Combat/Visual Impact/Author Enemy Slam Feedback")]
        public static void ApplyEnemySlamFeedback()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Author slam feedback in Edit Mode.");
            var scene = SceneManager.GetActiveScene();
            if (scene.path == "Assets/Game/Scenes/ForestTest.unity" && scene.isDirty)
                throw new InvalidOperationException("Save the current ForestTest changes first.");
            var profile = AssetDatabase.LoadAssetAtPath<CombatVisualProfile>(ProfilePath);
            if (!profile) return;
            GameObject Load(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/" + name + ".prefab");
            var ground = Accent(CombatVisualEvent.SlamGround, .045f, 1.4f, .2f, .32f,
                Layer(Load("Landing Wave"), .6f, 0, .6f, false, 4, 0, true),
                Layer(Load("Landing Dust"), .9f, .015f, .4f, true, 4),
                Layer(Load("Ground Scuff"), 1, .03f, .95f, false, 4, 0, true));
            ground.layers[1].offset = new Vector3(0, .25f, -.2f);
            ground.layers[2].offset = new Vector3(0, .035f, 0);
            ground.shake = .035f;
            var contact = Accent(CombatVisualEvent.SlamHit, .23f, 6, 1.2f, .4f,
                Layer(Load("Contact Flash"), .52f, 0, .3f, true, 8),
                Layer(Load("Pressure Ring"), .32f, .035f, .3f, true, 6));
            contact.shake = .12f;
            Undo.RecordObject(profile, "Author enemy slam ground and damage accents");
            profile.accents = profile.accents.Where(a => a.kind != CombatVisualEvent.SlamGround && a.kind != CombatVisualEvent.SlamHit)
                .Concat(new[] { ground, contact }).ToArray();
            EditorUtility.SetDirty(profile); AssetDatabase.SaveAssets();
            if (scene.path != "Assets/Game/Scenes/ForestTest.unity") return;
            var feedback = Object.FindFirstObjectByType<CombatFeedback>();
            if (!feedback || !feedback.slamFeedback) return;
            Undo.RecordObject(feedback.slamFeedback, "Use purchased slam ground layers");
            foreach (var item in feedback.slamFeedback.FeedbacksList)
                if (item is CombatFeelParticles) item.Active = false;
            EditorUtility.SetDirty(feedback.slamFeedback);
            PrefabUtility.RecordPrefabInstancePropertyModifications(feedback.slamFeedback);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        }

        static void TuneBody(MMF_Player player, float compression)
        {
            foreach (var squash in player.FeedbacksList.OfType<CombatFeelSquash>()) squash.RemapCurveOne = compression;
        }

        [MenuItem("Tools/Combat/Visual Impact/Apply Brainrot Death Reactions")]
        public static void ApplyBrainrotDeathReactions()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Apply prefab reactions in Edit Mode.");
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Pilot).GetComponent<CombatFeelTarget>();
            var paths = AssetDatabase.FindAssets("t:Prefab", new[] { BrainrotContentSetup.Prefabs })
                .Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).ToArray();
            // Validate the complete batch before saving any prefab.
            foreach (var path in paths)
            {
                var target = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<CombatFeelTarget>();
                if (!target || !target.impactPivot || !target.deathFeedback ||
                    !target.deathFeedback.FeedbacksList.OfType<CombatFeelSquash>().Any())
                    throw new InvalidOperationException("Missing authored death reaction: " + path);
            }
            float compression = source.deathFeedback.FeedbacksList.OfType<CombatFeelSquash>().First().RemapCurveOne;
            foreach (var path in paths)
            {
                if (path == Pilot) continue;
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var target = root.GetComponent<CombatFeelTarget>();
                    target.cinematicReactions = true;
                    target.deathDistance = source.deathDistance;
                    target.deathHeight = source.deathHeight;
                    target.deathFlightDuration = source.deathFlightDuration;
                    target.deathHold = source.deathHold;
                    target.deathShrinkDuration = source.deathShrinkDuration;
                    target.environmentMask = source.environmentMask;
                    TuneBody(target.deathFeedback, compression);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            Debug.Log($"Pipi Kiwi death launch, spin and collapse applied to all {paths.Length} brainrot prefabs.");
        }

        static CombatVisualProfile.Layer Layer(GameObject prefab, float size, float delay, float life, bool face, int count, float minimumTier = 0, bool ground = false)
            => new CombatVisualProfile.Layer { prefab = prefab, size = size, delay = delay, lifetime = life, faceCamera = face,
                offset = face ? new Vector3(0, 0, -.45f) : Vector3.zero, poolSize = count, minimumTier = minimumTier, onGround = ground };
        static CombatVisualProfile.Accent Accent(CombatVisualEvent kind, float kick, float zoom, float roll, float duration, params CombatVisualProfile.Layer[] layers)
            => new CombatVisualProfile.Accent { kind = kind, kick = kick, zoom = zoom, roll = roll, duration = duration, layers = layers };

        static GameObject Adapt(string sourcePath, string name, float speed, string[] keepSystems, Color? tint)
        {
            string targetPath = Folder + "/" + name + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(targetPath);
            if (existing) return existing;
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
            if (!source) throw new InvalidOperationException("Purchased prefab missing: " + sourcePath);
            var preview = EditorSceneManager.NewPreviewScene();
            var root = Object.Instantiate(source);
            SceneManager.MoveGameObjectToScene(root, preview);
            try
            {
                root.name = name;
                root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                root.transform.localScale = Vector3.one;
                // The source is used for artwork only. Audio is excluded from these new variants.
                foreach (var component in root.GetComponentsInChildren<Component>(true))
                    if (component is AudioSource || component is MonoBehaviour || component is Light || component is Collider || component is Rigidbody)
                        Object.DestroyImmediate(component);
                var materials = new Dictionary<Material, Material>();
                foreach (var ps in root.GetComponentsInChildren<ParticleSystem>(true))
                {
                    ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                    bool keep = keepSystems == null || keepSystems.Contains(ps.name) || (ps.transform == root.transform && keepSystems.Contains(source.name));
                    var main = ps.main;
                    main.loop = false; main.playOnAwake = false; main.stopAction = ParticleSystemStopAction.None;
                    main.useUnscaledTime = true; main.simulationSpeed = speed; main.maxParticles = 32;
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                    if (name == "Parry Cross") main.startColor = Color.white;
                    if (name == "Azure Slash" && ps.name == "Sparks") { main.startLifetime = .3f; main.maxParticles = 10; }
                    if (name == "Parry Cross" && ps.name == "ImpactShapeLong") main.startDelay = .065f * speed;
                    if (name == "Parry Cross" && ps.name == "ImpactRing") main.startDelay = .075f * speed;
                    var emission = ps.emission;
                    if (!keep) emission.enabled = false;
                    else
                    {
                        emission.rateOverTime = 0; emission.rateOverDistance = 0;
                        var bursts = new ParticleSystem.Burst[emission.burstCount]; emission.GetBursts(bursts);
                        for (int i = 0; i < bursts.Length; i++)
                        { bursts[i].count = Mathf.Min(name == "Azure Slash" ? 8 : 16, bursts[i].count.constantMax); bursts[i].cycleCount = 1; }
                        emission.SetBursts(bursts);
                    }
                    var renderer = ps.GetComponent<ParticleSystemRenderer>();
                    renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
                    if (!keep)
                    {
                        renderer.enabled = false; renderer.sharedMaterials = Array.Empty<Material>();
                        renderer.trailMaterial = null; main.maxParticles = 1;
                        continue;
                    }
                    var originals = renderer.sharedMaterials;
                    for (int i = 0; i < originals.Length; i++)
                    {
                        var original = originals[i]; if (!original) continue;
                        if (!materials.TryGetValue(original, out var copy))
                        {
                            string materialPath = Materials + "/" + name + "_" + original.name + ".mat";
                            // CopyAsset also preserves AllIn1's embedded gradient texture subassets.
                            if (!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(original), materialPath))
                                throw new InvalidOperationException("Cannot copy purchased material: " + original.name);
                            copy = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                            copy.name = Path.GetFileNameWithoutExtension(materialPath);
                            if (copy.shader.name == "AllIn1Vfx/AllIn1VfxBuiltIn") copy.shader = Shader.Find("AllIn1Vfx/AllIn1Vfx");
                            if (copy.shader.name == "Vefects/SH_Vefects_Unlit_Flipbook_URP_New") copy.shader = Shader.Find("SoloLeveling/Purchased Flipbook Web");
                            if (copy.shader.name.Contains("GrabPass")) throw new InvalidOperationException("GrabPass must be excluded from WebGL variants.");
                            if (tint.HasValue)
                            {
                                Color c = tint.Value;
                                if (copy.HasProperty("_R"))
                                {
                                    copy.SetColor("_R", new Color(1, 1, 1, 0));
                                    copy.SetColor("_G", new Color(c.r, c.g, c.b, 0));
                                    copy.SetColor("_B", new Color(c.r * .65f, c.g * .65f, c.b * .65f, 0));
                                    copy.SetColor("_Outline", new Color(c.r * .15f, c.g * .15f, c.b * .15f, 0));
                                }
                                if (copy.HasProperty("_Color")) copy.SetColor("_Color", c);
                                if (copy.HasProperty("_ShapeColor")) copy.SetColor("_ShapeColor", c * 1.6f);
                                if (copy.HasProperty("_Shape2Color")) copy.SetColor("_Shape2Color", Color.white);
                            }
                            EditorUtility.SetDirty(copy); materials.Add(original, copy);
                        }
                        originals[i] = copy;
                    }
                    renderer.sharedMaterials = originals;
                }
                // Toolkit slash has a demo ground-relative offset; our anchor is the actual blade midpoint.
                var slash = root.transform.Find("Slash"); if (slash) slash.localPosition = Vector3.zero;
                if (name == "Parry Cross")
                {
                    var line = root.transform.Find("ImpactShapeLong");
                    if (line)
                    {
                        var first = line.GetComponent<ParticleSystem>(); var fm = first.main; fm.startRotation = 45 * Mathf.Deg2Rad;
                        var rotation = first.rotationOverLifetime; rotation.enabled = false;
                        var second = Object.Instantiate(line.gameObject, line.parent); second.name = "CrossLine";
                        var sm = second.GetComponent<ParticleSystem>().main; sm.startRotation = -45 * Mathf.Deg2Rad;
                    }
                }
                return PrefabUtility.SaveAsPrefabAsset(root, targetPath);
            }
            finally { Object.DestroyImmediate(root); EditorSceneManager.ClosePreviewScene(preview); }
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent); AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static void EnsureWebFlipbookShader()
        {
            const string target = "Assets/Game/Shaders/PurchasedFlipbookWeb.shader";
            if (AssetDatabase.LoadAssetAtPath<Shader>(target)) return;
            EnsureFolder("Assets/Game/Shaders");
            string source = File.ReadAllText("Assets/Vefects/Flipbook VFX URP/Shared/Shaders/SH_Vefects_Unlit_Flipbook_URP_New.shader");
            // This unlit flipbook uses no compute/SSBO or enabled tessellation. Preserve the
            // purchased shader math; ES3/WebGL2 needs the lower shader feature requirement.
            source = source.Replace("Shader \"Vefects/SH_Vefects_Unlit_Flipbook_URP_New\"", "Shader \"SoloLeveling/Purchased Flipbook Web\"")
                .Replace("#pragma target 4.5", "#pragma target 3.5");
            File.WriteAllText(target, source);
            AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceSynchronousImport);
        }
    }
}
