using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    /// <summary>
    /// Editor-authored, looping showpieces. Vendor assets are read-only sources;
    /// every editable effect and recoloured material is saved in its own library.
    /// Portal origins are their opening centres; other origins are plinth tops.
    /// </summary>
    public static class PrismFestivalVfxLibrary
    {
        public const string Root = "Assets/Prefabs/Hub/PrismFestivalFX";
        const string Vendor = "Assets/AllIn1VfxToolkit/Demo & Assets/";
        static readonly Color Cyan = new Color(.02f, .84f, 1);
        static readonly Color Pink = new Color(1, .035f, .64f);
        static readonly Color Gold = new Color(1, .64f, .035f);
        static readonly Color Lime = new Color(.48f, 1, .035f);
        static readonly Color Violet = new Color(.59f, .08f, 1);

        public static void BuildLibrary()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Author festival effects in Edit Mode.");
            Folder(Root); Folder(Root + "/Materials");
            Create("PortalForest", t => Portal(t, Lime, "Forest", false, false));
            Create("PortalConifer", t => Portal(t, new Color(.02f, 1, .67f), "Conifer", true, false));
            Create("PortalAutumn", t => Portal(t, new Color(1, .3f, .035f), "Autumn", false, false));
            Create("PortalWinter", t => Portal(t, Cyan, "Winter", true, false));
            Create("PortalDead", t => Portal(t, Violet, "Dead", false, true));
            Create("PortalVolcanic", t => Portal(t, new Color(1, .09f, .015f), "Volcanic", true, true));
            Create("PedestalCyan", t => Pedestal(t, Cyan, "Cyan"));
            Create("PedestalPink", t => Pedestal(t, Pink, "Pink"));
            Create("PedestalGold", t => Pedestal(t, Gold, "Gold"));
            Create("PedestalLime", t => Pedestal(t, Lime, "Lime"));
            Create("PedestalViolet", t => Pedestal(t, Violet, "Violet"));
            Create("UpgradeEnergy", Upgrade);
            Create("RebirthAscension", Rebirth);
            Create("PrismHeart", Heart);
            Create("SpawnCelebration", Spawn);
            AssetDatabase.SaveAssets();
        }

        public static Transform Place(string key, Transform parent, Vector3 localPosition,
            Vector3 localEuler, Vector3 scale)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/" + key + ".prefab");
            if (!prefab) throw new InvalidOperationException("Build the festival VFX library first: " + key);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = "FX_" + key;
            go.transform.localPosition = localPosition;
            go.transform.localEulerAngles = localEuler;
            go.transform.localScale = scale;
            Undo.RegisterCreatedObjectUndo(go, "Place authored festival effect");
            return go.transform;
        }

        static void Create(string key, Action<Transform> author)
        {
            string path = Root + "/" + key + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path)) return;
            var preview = EditorSceneManager.NewPreviewScene();
            var root = new GameObject(key);
            SceneManager.MoveGameObjectToScene(root, preview);
            try
            {
                author(root.transform);
                foreach (var ps in root.GetComponentsInChildren<ParticleSystem>(true))
                {
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    var m = ps.main;
                    m.loop = true; m.prewarm = true; m.playOnAwake = true;
                    m.stopAction = ParticleSystemStopAction.None;
                    m.cullingMode = ParticleSystemCullingMode.Pause;
                    m.scalingMode = ParticleSystemScalingMode.Hierarchy;
                    m.startDelay = 0; m.useUnscaledTime = false;
                    m.maxParticles = Mathf.Clamp(m.maxParticles, 2, 96);
                    var collision = ps.collision; collision.enabled = false;
                    var trigger = ps.trigger; trigger.enabled = false;
                    var lights = ps.lights; lights.enabled = false;
                    var subs = ps.subEmitters; subs.enabled = false;
                }
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                {
                    r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
                    r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                }
                foreach (var c in root.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(c);
                foreach (var c in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                foreach (var c in root.GetComponentsInChildren<AudioSource>(true)) Object.DestroyImmediate(c);
                foreach (var c in root.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(c);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { EditorSceneManager.ClosePreviewScene(preview); }
        }

        static void Portal(Transform root, Color color, string theme, bool pixel, bool dangerous)
        {
            var screen = Part(pixel ? "Blue Pixel Portal" : "Green Portal",
                pixel ? "Blue Pixel Portal" : "Portal", root, "Animated dimensional membrane");
            screen.localPosition = new Vector3(0, 0, .035f);
            screen.localEulerAngles = new Vector3(0, 180, 0);
            screen.localScale = new Vector3(4.6f, 4.4f, 1);
            Recolor(screen, color, theme, .82f);

            var stars = Stars(root, "Orbiting rim " + theme, color, theme, 16, 2.2f, .11f, .29f);
            stars.transform.localPosition = new Vector3(0, 0, -.10f);
            var shape = stars.shape; shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 2.12f; shape.radiusThickness = .035f; shape.rotation = Vector3.zero;
            stars.transform.localScale = new Vector3(1.06f, .98f, 1);
            var velocity = stars.velocityOverLifetime;
            velocity.enabled = true; velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.x = new ParticleSystem.MinMaxCurve(0);
            velocity.y = new ParticleSystem.MinMaxCurve(.18f);
            velocity.z = new ParticleSystem.MinMaxCurve(0);
            velocity.orbitalZ = new ParticleSystem.MinMaxCurve(dangerous ? -.52f : .38f);

            var floor = FloorRing(root, color, theme, 4.6f, .65f);
            floor.transform.localPosition = new Vector3(0, -2.10f, -.05f);
            var mist = Stars(root, theme == "Winter" ? "Frost diamonds" :
                theme == "Autumn" ? "Golden drifting leaves" : theme == "Volcanic" ? "Rising embers" :
                theme == "Dead" ? "Void wisps" : "Portal fairy motes", color, theme, 11, 2, .12f, .25f);
            mist.transform.localPosition = new Vector3(0, -1.75f, -.16f);
            var mistShape = mist.shape; mistShape.radius = 1.65f;
            if (theme == "Winter")
            {
                mist.transform.localPosition = new Vector3(0, 1.75f, -.15f);
                var vm = mist.velocityOverLifetime; vm.y = new ParticleSystem.MinMaxCurve(-.9f, -.55f);
            }
            if (dangerous)
            {
                var lightning = Part("Electricity", "Lightning", root, "Rift lightning veins");
                lightning.localPosition = new Vector3(0, -.5f, -.14f);
                lightning.localScale = new Vector3(1.3f, 1.3f, 1.3f);
                Recolor(lightning, color, theme, .6f);
                var p = lightning.GetComponent<ParticleSystem>();
                var em = p.emission; em.rateOverTime = 4;
                var pm = p.main; pm.maxParticles = 12;
            }
        }

        static void Pedestal(Transform root, Color color, string theme)
        {
            FloorRing(root, color, theme, 3.65f, .75f);
            var wave = Part("Holy Aura", "AuraWave", root, "Flowing ascending aura rim");
            wave.localPosition = Vector3.up * .055f;
            FitFootprint(wave, 3.1f); Recolor(wave, color, theme, .52f);
            Stars(root, "Collectible rarity stars", color, theme, 13, 1.9f, .10f, .25f);
            ExpandingRings(root, color, theme, 3.2f, 1.15f, .70f);
        }

        static void Upgrade(Transform root)
        {
            FloorRing(root, Lime, "Upgrade", 5, .85f);
            var electric = Part("Electricity", "Parent", root, "Electric crown around upgrade core");
            electric.localPosition = Vector3.up * 2.5f; electric.localScale = Vector3.one * 2.0f;
            Recolor(electric, Lime, "Upgrade", .7f);
            var p = electric.GetComponent<ParticleSystem>();
            var em = p.emission; em.rateOverTime = 6;
            var pm = p.main; pm.maxParticles = 16;
            Stars(root, "Power up stars", Lime, "Upgrade", 20, 2.7f, .13f, .32f);
            ExpandingRings(root, Lime, "Upgrade", 4.8f, 1.1f, 1.35f);
            var spiral = Part("Magic Spiral", "Spiral", root, "Spiralling stat energy");
            spiral.localPosition = Vector3.up * .2f; spiral.localScale *= .75f;
            Recolor(spiral, Cyan, "UpgradeCyan", .5f);
            var sm = spiral.GetComponent<ParticleSystem>().main; sm.maxParticles = 8;
        }

        static void Rebirth(Transform root)
        {
            FloorRing(root, Gold, "Rebirth", 5.5f, .85f);
            ExpandingRings(root, Gold, "Rebirth", 5, 1.55f, 1.0f);
            Stars(root, "Golden ascension feathers", Gold, "Rebirth", 24, 3, .15f, .38f);
            var halo = Part("Magic Spiral", "Spiral", root, "Ascending magenta spiral");
            halo.localPosition = Vector3.up * .25f; halo.localScale *= .95f;
            Recolor(halo, Pink, "RebirthPink", .5f);
            var hm = halo.GetComponent<ParticleSystem>().main; hm.maxParticles = 8;
            var beam = Part("Air Column", "Core", root, "Open celestial light column");
            beam.localPosition = Vector3.up * 1.8f;
            FitFootprint(beam, 1.8f); Recolor(beam, Gold, "RebirthBeam", .24f);
            var smallStars = Stars(root, "Halo starlight", Pink, "RebirthPink", 10, 2, .12f, .28f);
            smallStars.transform.localPosition = Vector3.up * 3.2f;
        }

        static void Heart(Transform root)
        {
            FloorRing(root, Pink, "HeartPink", 5.1f, .8f);
            ExpandingRings(root, Cyan, "HeartCyan", 4.8f, 1.3f, .95f);
            Stars(root, "Prismatic fountain", Cyan, "HeartCyan", 24, 3.2f, .14f, .35f);
            var pink = Stars(root, "Prismatic pink comet stars", Pink, "HeartPink", 14, 2.6f, .12f, .3f);
            pink.transform.localPosition = Vector3.up * .7f;
            var spiral = Part("Magic Spiral", "Spiral", root, "Prism vortex");
            spiral.localPosition = Vector3.up * 1.2f; spiral.localScale *= 1.05f;
            Recolor(spiral, Violet, "HeartViolet", .55f);
            var pm = spiral.GetComponent<ParticleSystem>().main; pm.maxParticles = 8;
        }

        static void Spawn(Transform root)
        {
            FloorRing(root, Cyan, "Spawn", 3.6f, .75f);
            ExpandingRings(root, Cyan, "Spawn", 3.5f, .65f, .65f);
            var stars = Stars(root, "Welcome star confetti", Pink, "SpawnPink", 15, 2.4f, .13f, .3f);
            stars.transform.localPosition = Vector3.up * .1f;
            var vel = stars.velocityOverLifetime; vel.y = new ParticleSystem.MinMaxCurve(.65f, .85f);
        }

        static ParticleSystem Stars(Transform parent, string name, Color color, string theme,
            float rate, float life, float sizeMin, float sizeMax)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.duration = 4; m.loop = true; m.playOnAwake = true;
            m.startLifetime = new ParticleSystem.MinMaxCurve(life * .72f, life);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0);
            m.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            m.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            // White particles intentionally preserve the authored, palette-coloured material.
            m.startColor = new Color(1, 1, 1, .85f);
            m.maxParticles = Mathf.CeilToInt(rate * life * 1.25f);
            var em = ps.emission; em.rateOverTime = rate;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 1.5f; shape.radiusThickness = .4f; shape.rotation = new Vector3(-90, 0, 0);
            var vel = ps.velocityOverLifetime; vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(-.12f, .12f);
            vel.y = new ParticleSystem.MinMaxCurve(.55f, 1.15f);
            vel.z = new ParticleSystem.MinMaxCurve(-.12f, .12f);
            var fade = ps.colorOverLifetime; fade.enabled = true; fade.color = FadeGradient();
            var size = ps.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(
                new Keyframe(0, 0), new Keyframe(.16f, 1), new Keyframe(.62f, .85f), new Keyframe(1, 0)));
            var spin = ps.rotationOverLifetime; spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-.8f, .8f);
            var r = go.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sharedMaterial = ShapeMaterial("Star_" + theme, "StarDiamond", color);
            r.maxParticleSize = .08f;
            return ps;
        }

        static ParticleSystem ExpandingRings(Transform root, Color color, string theme,
            float diameter, float height, float rate)
        {
            var ps = Stars(root, "Ascending pulse rings", color, theme, rate, 2.0f, diameter, diameter);
            var m = ps.main; m.maxParticles = 8; m.startRotation = 0;
            ps.transform.localPosition = Vector3.up * .08f;
            var shape = ps.shape; shape.radius = .02f; shape.radiusThickness = 0;
            var vel = ps.velocityOverLifetime;
            vel.x = new ParticleSystem.MinMaxCurve(0); vel.y = new ParticleSystem.MinMaxCurve(height / 2);
            vel.z = new ParticleSystem.MinMaxCurve(0);
            var spin = ps.rotationOverLifetime; spin.enabled = false;
            var size = ps.sizeOverLifetime;
            size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .25f, 1, 1));
            var r = ps.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            r.sharedMaterial = ShapeMaterial("Pulse_" + theme, "RingGlow", color);
            r.maxParticleSize = .5f;
            return ps;
        }

        static Transform FloorRing(Transform root, Color color, string theme, float diameter, float alpha)
        {
            var ring = Part("Holy Aura", "AuraBase", root, "Animated runic ground halo");
            ring.localPosition = Vector3.up * .035f;
            FitFootprint(ring, diameter); Recolor(ring, color, theme, alpha);
            return ring;
        }

        static Transform Part(string sourceName, string childName, Transform parent, string name)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Vendor + "Demo/Prefabs/" + sourceName + ".prefab");
            if (!source) throw new InvalidOperationException("Missing installed VFX prefab " + sourceName);
            var child = source.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t => t.name == childName && t.GetComponent<Renderer>());
            if (!child) throw new InvalidOperationException("Missing VFX part " + sourceName + "/" + childName);
            var part = Object.Instantiate(child.gameObject, parent, false).transform;
            part.name = name; part.gameObject.SetActive(true);
            // Copy the requested renderer, not the vendor's entire nested showpiece.
            // For example Electricity/Parent otherwise brings four extra systems.
            for (int i = part.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(part.GetChild(i).gameObject);
            return part;
        }

        static void FitFootprint(Transform part, float diameter)
        {
            var r = part.GetComponent<Renderer>();
            float existing = Mathf.Max(r.bounds.size.x, r.bounds.size.z);
            if (existing > .001f) part.localScale *= diameter / existing;
        }

        static void Recolor(Transform root, Color color, string theme, float alpha)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var materials = r.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    // ParticleSystemRenderer exposes a null, unused trail-material
                    // slot even when its visible particle material is assigned.
                    if (materials[i]) materials[i] = RecoloredMaterial(materials[i], color, theme, alpha);
                }
                r.sharedMaterials = materials;
            }
        }

        static Material RecoloredMaterial(Material source, Color color, string theme, float alpha)
        {
            if (!source) throw new InvalidOperationException("VFX part has a missing material.");
            string path = Root + "/Materials/" + theme + "_" + source.name + "_" + Mathf.RoundToInt(alpha * 100) + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path); if (existing) return existing;
            var mat = new Material(source) { name = theme + " " + source.name, enableInstancing = true };
            foreach (string keyword in new[] { "HSV_ON", "COLORGRADING_ON", "SOFTPART_ON", "SCREENDISTORTION_ON", "DEPTHGLOW_ON", "LIGHTANDSHADOW_ON" })
                mat.DisableKeyword(keyword);
            mat.EnableKeyword("COLORRAMP_ON"); mat.EnableKeyword("COLORRAMPGRAD_ON");
            mat.SetTexture("_ColorRampTexGradient", Ramp(theme, color));
            mat.SetFloat("_ColorRampBlend", 1); mat.SetFloat("_ColorRampLuminosity", .08f);
            mat.SetColor("_Color", Color.white); mat.SetFloat("_Alpha", alpha);
            mat.SetColor("_ShapeColor", Color.white); mat.SetColor("_Shape2Color", Color.white);
            mat.SetColor("_Shape3Color", Color.white);
            mat.EnableKeyword("GLOW_ON"); mat.SetColor("_GlowColor", color);
            mat.SetFloat("_Glow", .65f); mat.SetFloat("_GlowGlobal", source.name.Contains("Portal") ? 4.5f : 3.7f);
            mat.SetFloat("_ZWrite", 0); mat.SetFloat("_ZTestMode", 4);
            mat.SetFloat("_CullingOption", 0);
            AssetDatabase.CreateAsset(mat, path); return mat;
        }

        static Material ShapeMaterial(string key, string shape, Color color)
        {
            string path = Root + "/Materials/" + key + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path); if (existing) return existing;
            var source = AssetDatabase.LoadAssetAtPath<Material>(Vendor + "Demo/Materials/OrbSparkGlow.mat");
            if (!source) throw new InvalidOperationException("Missing installed sparkle material.");
            var mat = new Material(source) { name = key, enableInstancing = true };
            mat.shaderKeywords = new[] { "ADDITIVECONFIG_ON", "GLOW_ON" };
            mat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(Vendor + "Textures/Shapes/" + shape + ".png"));
            mat.SetColor("_ShapeColor", color); mat.SetColor("_Color", Color.white);
            mat.SetColor("_GlowColor", color); mat.SetFloat("_Glow", 1.4f); mat.SetFloat("_GlowGlobal", 3.7f);
            mat.SetFloat("_ShapeColorWeight", 1); mat.SetFloat("_ShapeAlphaWeight", 1);
            mat.SetFloat("_Alpha", .8f); mat.SetFloat("_ZWrite", 0); mat.SetFloat("_ZTestMode", 4);
            mat.SetFloat("_SrcMode", 1); mat.SetFloat("_DstMode", 1); mat.SetFloat("_CullingOption", 0);
            mat.renderQueue = 3000;
            AssetDatabase.CreateAsset(mat, path); return mat;
        }

        static Texture2D Ramp(string theme, Color color)
        {
            string path = Root + "/Materials/" + theme + "_Ramp.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path); if (existing) return existing;
            var tex = new Texture2D(64, 1, TextureFormat.RGBAHalf, false, false)
            { name = theme + " Saturated Gradient", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var pixels = new Color[64];
            for (int i = 0; i < pixels.Length; i++)
            {
                float t = i / 63f;
                Color c = t < .55f ? Color.Lerp(color * .28f, color * 1.45f, t / .55f) :
                    Color.Lerp(color * 1.45f, Color.Lerp(color, Color.white, .56f) * 2.2f, (t - .55f) / .45f);
                c.a = 1; pixels[i] = c;
            }
            tex.SetPixels(pixels); tex.Apply(false, false); AssetDatabase.CreateAsset(tex, path); return tex;
        }

        static Gradient FadeGradient()
        {
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.95f, .12f), new GradientAlphaKey(.7f, .65f), new GradientAlphaKey(0, 1) });
            return gradient;
        }

        static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/'); Folder(path.Substring(0, slash));
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }
    }
}
