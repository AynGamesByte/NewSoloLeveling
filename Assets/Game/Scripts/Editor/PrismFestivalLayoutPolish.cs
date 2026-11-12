using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    // One-time art pass over the user's scene layout. It never reapplies the old layout.
    public static class PrismFestivalLayoutPolish
    {
        const string Source = "Assets/Prefabs/Hub/PrismCarnival";
        const string Root = PrismFestivalVfxLibrary.Root;
        public const string Review = "Captures/PrismFestivalPolish";
        const string Marker = "FestivalPolish_EditableDecor";
        static Material surface;

        [MenuItem("Tools/Forest Compact Hub/Festival/1 - Polish Current User Layout")]
        public static void Apply()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ForestCompactHubBuilder.ForestScene)
                throw new InvalidOperationException("Author the existing ForestTest hub in Edit Mode.");
            var hub = GameObject.Find(ForestCompactHubBuilder.HubName).transform;
            if (hub.Find(Marker)) throw new InvalidOperationException("Festival pass already exists. Preserve subsequent manual edits.");
            PrismFestivalVfxLibrary.BuildLibrary();
            Folder(Root + "/Meshes"); Folder(Root + "/Decor");
            surface = AssetDatabase.LoadAssetAtPath<Material>(Source + "/Materials/PrismStuds.mat");
            BuildBanner(); BuildPennants();
            Undo.IncrementCurrentGroup(); int undo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Polish user's simulator hub and add festival VFX");
            var decor = Group(hub, Marker); Undo.RegisterCreatedObjectUndo(decor.gameObject, "Add festival art");
            var layout = hub.Find("CompactPrism_Hub_Layout");
            var services = layout.Find("Services_PrefabInstances");
            Move(services.Find("WeaponMegaStore"), new Vector3(-27, 0, -16.5f), 220);
            Move(services.Find("PremiumRelicStage"), new Vector3(-12, 0, -23.8f), 180);
            Move(services.Find("UpgradeEngine"), new Vector3(-14.8f, 0, 24), 0);
            Move(services.Find("RebirthReactor"), new Vector3(-27.3f, 0, 16.2f), 315);
            Move(services.Find("ChampionWall"), new Vector3(-30, 0, -.5f), 270);
            Move(services.Find("CentralPrismTotem"), new Vector3(-11.3f, 0, .3f), 0);
            // Retain the new spawn location chosen by the user.
            var spawn = hub.Find("PlayerSpawn_CompactHub"); Undo.RecordObject(spawn, "Match authored spawn pad");
            spawn.position = services.Find("PlayerArrivalPad").position + Vector3.up * .08f;
            var collection = layout.Find("CompactPersonalTrainingCollection");
            Move(collection, new Vector3(9.3f, 0, 14.25f), 90);
            PolishEntryGate(collection);

            string[] themes = { "Forest", "Conifer", "Autumn", "Winter", "Dead", "Volcanic" };
            var gallery = layout.Find("SixWorldPortalGallery");
            for (int i = 0; i < themes.Length; i++)
            {
                var portal = gallery.Find("Portal_" + themes[i]);
                Move(portal, new Vector3(12 + i % 3 * 10.5f, 0, i < 3 ? -24 : -10.5f), 180);
                ReplaceStaticPortalMembrane(portal);
                Effect("Portal" + themes[i], portal, new Vector3(0, 2.8f, .5f));
            }
            var heart = services.Find("CentralPrismTotem");
            Effect("PrismHeart", heart, new Vector3(0, .85f, 0));
            Effect("UpgradeEnergy", services.Find("UpgradeEngine"), Vector3.up * .5f);
            Effect("RebirthAscension", services.Find("RebirthReactor"), Vector3.up * .65f);
            Effect("SpawnCelebration", services.Find("PlayerArrivalPad"), Vector3.up * .25f);
            var premium = services.Find("PremiumRelicStage");
            string[] relicColors = { "Cyan", "Gold", "Pink" };
            for (int i = 0; i < 3; i++) Effect("Pedestal" + relicColors[i], premium.Find("Relic_Display_" + (i + 1)), Vector3.up * 1.75f, .68f);
            var champion = services.Find("ChampionWall");
            for (int i = 1; i <= 3; i++)
                Effect("Pedestal" + (i == 1 ? "Gold" : i == 2 ? "Cyan" : "Pink"), champion.Find("Champion_Podium_" + i), Vector3.up * (i == 1 ? 1.8f : i == 2 ? 1.5f : 1.25f), .85f);
            string[] bossColors = { "Lime", "Cyan", "Violet", "Gold", "Cyan", "Violet", "Gold", "Cyan" };
            for (int i = 0; i < 8; i++)
                Effect("Pedestal" + bossColors[i], collection.Find("ProjectionSlot_" + (i + 1).ToString("00")), Vector3.up * .99f, .92f);
            // The forge and the roof crest have separate spark accents.
            var shop = services.Find("WeaponMegaStore");
            Effect("PedestalGold", shop, new Vector3(3.65f, 1.5f, .4f), .35f);
            Effect("PedestalCyan", shop, new Vector3(0, 7.4f, .3f), .40f);

            PlaceDecor("FestivalPennantSpan", decor, new Vector3(0, 0, -19), 0);
            PlaceDecor("FestivalPennantSpan", decor, new Vector3(0, 0, 23), 0);
            foreach (float x in new[] { -37.7f, 37.7f })
            foreach (float z in new[] { -22f, 1, 25 })
                PlaceDecor("RarityFestivalBanner", decor, new Vector3(x, 0, z), x < 0 ? 90 : -90);
            Prize(decor, new Vector3(-31.5f, 0, -27), 155, 1.1f);
            Prize(decor, new Vector3(-7.4f, 0, -28.5f), 180, .8f);
            Prize(decor, new Vector3(-33, 0, 27.2f), 0, .85f);
            // Small matching planters anchor the distant corners rather than filling aisles.
            PlaceSource("NeonCrystalPlanter", decor, new Vector3(7, 0, -28), 0, .65f);
            PlaceSource("NeonCrystalPlanter", decor, new Vector3(-6.7f, 0, 28.5f), 0, .65f);
            PlaceSource("SimulatorTree", decor, new Vector3(-36, 0, -27.2f), 25, .55f);
            PlaceSource("SimulatorTree", decor, new Vector3(36, 0, 28), -20, .55f);
            AddFloorAccents(decor, services, collection);
            AddLocalAtmosphere(hub);
            RepairGatewayLabels(hub);
            UpdateWalkTargets(hub, layout, services, collection, gallery);
            EnhanceShowpieces();
            Undo.CollapseUndoOperations(undo);
            EditorSceneManager.MarkSceneDirty(scene); AssetDatabase.SaveAssets();
            Physics.SyncTransforms();
        }

        static void Move(Transform t, Vector3 position, float yaw)
        {
            Undo.RecordObject(t, "Polish existing module position");
            t.localPosition = position; t.localRotation = Quaternion.Euler(0, yaw, 0);
            PrefabUtility.RecordPrefabInstancePropertyModifications(t);
        }
        static void PolishEntryGate(Transform collection)
        {
            foreach (Transform t in collection)
            {
                bool entry = t.name.StartsWith("Collection entry tower") || t.name.StartsWith("Entry tower light pipe") ||
                    t.name.StartsWith("Gold tower crest") || t.name.StartsWith("Training collection title") || t.name == "Training rule identity";
                if (!entry || t.localPosition.z >= -4) continue;
                Undo.RecordObject(t, "Move collection entry off main boulevard");
                t.localPosition += new Vector3(0, 0, 3); PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            }
        }

        [MenuItem("Tools/Forest Compact Hub/Festival/Enhance Showpiece Layers")]
        public static void EnhanceShowpieces()
        {
            var hub = GameObject.Find(ForestCompactHubBuilder.HubName).transform;
            var layout = hub.Find("CompactPrism_Hub_Layout");
            var premium = layout.Find("Services_PrefabInstances/PremiumRelicStage");
            for (int i = 1; i <= 3; i++)
            {
                var stand = premium.Find("Relic_Display_" + i);
                var aura = stand.Cast<Transform>().First(t => t.name.StartsWith("FX_"));
                Undo.RecordObject(aura, "Raise weapon aura above pedestal"); aura.localPosition = Vector3.up * 1.75f;
                PrefabUtility.RecordPrefabInstancePropertyModifications(aura);
                if (!stand.Find("FX_RelicCometOrbit"))
                {
                    var orbit = Group(stand, "FX_RelicCometOrbit"); orbit.localPosition = Vector3.up * 3;
                    Undo.RegisterCreatedObjectUndo(orbit.gameObject, "Add relic comet aura");
                    Comets(orbit, i == 1 ? "Cyan" : i == 2 ? "Gold" : "Pink", .85f, 15);
                }
            }
            var volcanic = layout.Find("SixWorldPortalGallery/Portal_Volcanic");
            if (!volcanic.Find("FX_VolcanicPixelFlames"))
            {
                var group = Group(volcanic, "FX_VolcanicPixelFlames"); group.localPosition = new Vector3(0, .6f, .22f);
                Undo.RegisterCreatedObjectUndo(group.gameObject, "Add dimensional pixel flames");
                foreach (string partName in new[] { "Fire", "BackFire", "Sparks" })
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/Pixel Fire.prefab");
                    var source = prefab.GetComponentsInChildren<ParticleSystem>(true).First(p => p.name == partName);
                    var clone = Object.Instantiate(source.gameObject, group, false); clone.name = partName;
                    for (int j = clone.transform.childCount - 1; j >= 0; j--) Object.DestroyImmediate(clone.transform.GetChild(j).gameObject);
                    clone.transform.localScale *= .85f;
                    var p = clone.GetComponent<ParticleSystem>(); var m = p.main; m.maxParticles = partName == "Sparks" ? 40 : 24;
                    m.scalingMode = ParticleSystemScalingMode.Hierarchy; m.cullingMode = ParticleSystemCullingMode.Pause;
                    var r = p.GetComponent<ParticleSystemRenderer>();
                    string materialPath = Root + "/Materials/VolcanicPixel_" + partName + ".mat";
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                    if (!mat)
                    {
                        mat = new Material(source.GetComponent<ParticleSystemRenderer>().sharedMaterial) { name = "VolcanicPixel_" + partName };
                        mat.EnableKeyword("COLORRAMP_ON"); mat.EnableKeyword("COLORRAMPGRAD_ON"); mat.EnableKeyword("GLOW_ON");
                        mat.DisableKeyword("COLORGRADING_ON"); mat.DisableKeyword("SOFTPART_ON");
                        mat.SetTexture("_ColorRampTexGradient", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Materials/Volcanic_Ramp.asset"));
                        mat.SetFloat("_ColorRampBlend", 1); mat.SetFloat("_GlowGlobal", 3.5f); mat.SetFloat("_Glow", .7f);
                        AssetDatabase.CreateAsset(mat, materialPath);
                    }
                    r.sharedMaterial = mat;
                    r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
                }
            }
            var decor = hub.Find(Marker);
            foreach (var point in new[] { new Vector3(-33, 0, 27.2f), new Vector3(-31.5f, 0, -27), new Vector3(33, 0, -28.5f) })
            {
                string name = "FX_FestivalStarFountain_" + point.x + "_" + point.z;
                if (decor.Find(name)) continue;
                var t = Group(decor, name); t.localPosition = point + Vector3.up * 1.1f;
                Undo.RegisterCreatedObjectUndo(t.gameObject, "Add festival star fountain");
                var ps = Comets(t, point.z < 0 ? "Pink" : "Gold", .25f, 13);
                var main = ps.main; main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 2.5f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 4); main.gravityModifier = .18f;
                var vel = ps.velocityOverLifetime; vel.enabled = false;
                var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 18; shape.radius = .15f; shape.rotation = Vector3.zero;
                t.localEulerAngles = new Vector3(-90, 0, 0);
            }
            EditorSceneManager.MarkSceneDirty(hub.gameObject.scene);
        }
        static ParticleSystem Comets(Transform t, string color, float radius, float rate)
        {
            var ps = t.gameObject.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.duration = 4; m.loop = true; m.prewarm = true; m.playOnAwake = true;
            m.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2); m.startSpeed = 0; m.startSize = new ParticleSystem.MinMaxCurve(.08f, .20f);
            m.maxParticles = 50; m.simulationSpace = ParticleSystemSimulationSpace.Local; m.cullingMode = ParticleSystemCullingMode.Pause;
            var em = ps.emission; em.rateOverTime = rate;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.rotation = new Vector3(-90, 0, 0); shape.radius = radius; shape.radiusThickness = .02f;
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(0); vel.y = new ParticleSystem.MinMaxCurve(.9f); vel.z = new ParticleSystem.MinMaxCurve(0); vel.orbitalY = new ParticleSystem.MinMaxCurve(1.6f);
            var fade = ps.colorOverLifetime; fade.enabled = true;
            var gradient = new Gradient(); gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .2f), new GradientAlphaKey(0, 1) }); fade.color = gradient;
            var trails = ps.trails; trails.enabled = true; trails.ratio = .30f; trails.lifetime = .22f; trails.minVertexDistance = .1f;
            trails.widthOverTrail = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, 0));
            var r = ps.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Star_" + color + ".mat");
            r.trailMaterial = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Pulse_" + color + ".mat");
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            return ps;
        }
        static Transform Group(Transform p, string name)
        {
            var go = new GameObject(name) { layer = 10 }; go.transform.SetParent(p, false); return go.transform;
        }
        static Transform Effect(string key, Transform p, Vector3 at, float scale = 1)
        { return PrismFestivalVfxLibrary.Place(key, p, at, Vector3.zero, Vector3.one * scale); }
        static void Folder(string path)
        { if (AssetDatabase.IsValidFolder(path)) return; int i = path.LastIndexOf('/'); Folder(path.Substring(0, i)); AssetDatabase.CreateFolder(path.Substring(0, i), path.Substring(i + 1)); }
        static Transform Block(Transform p, string name, string color, Vector3 at, Vector3 size, Vector3 euler = default, bool glow = false)
        {
            var t = Group(p, name); t.localPosition = at; t.localScale = size; t.localEulerAngles = euler;
            string key = glow ? AssetDatabase.FindAssets("Cube_" + color + "_ t:Mesh", new[] { Source + "/Meshes" })
                .Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(s => s.Contains("_Smooth.asset")) : null;
            if (key == null) key = Source + "/Meshes/Cube_" + color + "_0.00_Stud.asset";
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(key);
            var r = t.gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = surface;
            r.shadowCastingMode = glow ? ShadowCastingMode.Off : ShadowCastingMode.On;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return t;
        }
        static void BakeDecor(Transform t, string key)
        {
            var source = t.GetComponentsInChildren<MeshFilter>().Where(f => f.sharedMesh && f.GetComponent<MeshRenderer>()).ToArray();
            var mesh = new Mesh { name = key, indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(source.Select(f => new CombineInstance { mesh = f.sharedMesh, transform = t.worldToLocalMatrix * f.transform.localToWorldMatrix }).ToArray());
            mesh.RecalculateBounds(); AssetDatabase.CreateAsset(mesh, Root + "/Meshes/" + key + ".asset");
            var baked = Group(t, "Baked editable cube decoration"); baked.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            baked.gameObject.AddComponent<MeshRenderer>().sharedMaterial = surface;
            foreach (var f in source) f.GetComponent<MeshRenderer>().enabled = false;
        }
        static void BuildBanner()
        {
            string path = Root + "/Decor/RarityFestivalBanner.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path)) return;
            var t = Group(null, "RarityFestivalBanner");
            try
            {
                Block(t, "Wide indigo foot", "Indigo", new Vector3(0, .2f, 0), new Vector3(1.1f, .4f, 1.1f));
                Block(t, "Cyan flag mast", "Cyan", new Vector3(0, 3.5f, 0), new Vector3(.18f, 6.8f, .18f));
                Block(t, "Gold lintel", "Gold", new Vector3(0, 6.6f, 0), new Vector3(2.9f, .15f, .22f));
                Block(t, "Purple banner", "Purple", new Vector3(0, 5.1f, 0), new Vector3(2.25f, 2.8f, .12f));
                Block(t, "Magenta banner field", "Magenta", new Vector3(0, 5.1f, -.075f), new Vector3(1.9f, 2.5f, .055f));
                Block(t, "Cyan gemstone", "Cyan", new Vector3(0, 5.25f, -.15f), new Vector3(.85f, .85f, .16f), new Vector3(0, 0, 45), true);
                Block(t, "Bright gem core", "White", new Vector3(0, 5.25f, -.25f), new Vector3(.37f, .37f, .12f), new Vector3(0, 0, 45), true);
                Block(t, "Gold crown diamond", "Gold", new Vector3(0, 7, 0), Vector3.one * .55f, new Vector3(0, 0, 45), true);
                BakeDecor(t, "RarityFestivalBanner"); PrefabUtility.SaveAsPrefabAsset(t.gameObject, path);
            }
            finally { Object.DestroyImmediate(t.gameObject); }
        }
        static void BuildPennants()
        {
            string path = Root + "/Decor/FestivalPennantSpan.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path)) return;
            var t = Group(null, "FestivalPennantSpan");
            try
            {
                foreach (float x in new[] { -5.4f, 5.4f })
                {
                    Block(t, "Gold pole base", "Gold", new Vector3(x, .3f, 0), new Vector3(.7f, .6f, .7f));
                    Block(t, "Azure pole", "Blue", new Vector3(x, 4.1f, 0), new Vector3(.18f, 7.8f, .18f));
                    Block(t, "Luminous crown", "Cyan", new Vector3(x, 8.2f, 0), Vector3.one * .48f, new Vector3(0, 0, 45), true);
                }
                string[] colors = { "Pink", "Gold", "Cyan", "Lime", "Pink", "Gold", "Cyan", "Lime", "Pink" };
                for (int i = 0; i < 9; i++)
                {
                    float x = -4.8f + i * 1.2f, y = 7.1f + .025f * x * x;
                    Block(t, "Golden festival cable", "Gold", new Vector3(x, y + .42f, 0), new Vector3(1.25f, .055f, .055f), new Vector3(0, 0, x * 2));
                    Block(t, "Cubical pennant " + i, colors[i], new Vector3(x, y, 0), new Vector3(.7f, .85f, .07f));
                    Block(t, "Diamond pennant tail " + i, colors[i], new Vector3(x, y - .38f, 0), new Vector3(.48f, .48f, .07f), new Vector3(0, 0, 45));
                }
                BakeDecor(t, "FestivalPennantSpan"); PrefabUtility.SaveAsPrefabAsset(t.gameObject, path);
            }
            finally { Object.DestroyImmediate(t.gameObject); }
        }
        static Transform PlaceDecor(string key, Transform p, Vector3 at, float yaw)
        { return PlaceAsset(Root + "/Decor/" + key + ".prefab", p, at, yaw, 1); }
        static Transform PlaceSource(string key, Transform p, Vector3 at, float yaw, float scale)
        { return PlaceAsset(Source + "/" + key + ".prefab", p, at, yaw, scale); }
        static Transform PlaceAsset(string path, Transform p, Vector3 at, float yaw, float scale)
        {
            var t = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), p)).transform;
            t.localPosition = at; t.localEulerAngles = new Vector3(0, yaw, 0); t.localScale = Vector3.one * scale;
            return t;
        }
        static void Prize(Transform p, Vector3 at, float yaw, float scale)
        {
            var chest = PlaceSource("PrizeChestDecoration", p, at, yaw, scale);
            Effect("PedestalGold", chest, Vector3.up * .15f, .8f);
        }
        static void ReplaceStaticPortalMembrane(Transform portal)
        {
            var excluded = new[] { "Distant world color", "Outer dimensional diamond", "Inner dimensional diamond", "Hanging navigation star", "Portal depth pixels" };
            var sources = portal.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh &&
                !f.GetComponentsInParent<Transform>(true).Any(t => t.name == "Baked_Geometry" || t.name == "Baked_Signs" || t.name == "Closed_Seal") &&
                !excluded.Contains(f.name) && f.GetComponent<MeshRenderer>()).ToArray();
            var mesh = new Mesh { name = portal.name + " Festival Frame", indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(sources.Select(f => new CombineInstance { mesh = f.sharedMesh, transform = portal.worldToLocalMatrix * f.transform.localToWorldMatrix }).ToArray());
            mesh.RecalculateBounds(); AssetDatabase.CreateAsset(mesh, Root + "/Meshes/" + portal.name + "_Frame.asset");
            var old = portal.Find("Baked_Geometry"); Undo.RecordObject(old.gameObject, "Replace static membrane visually"); old.gameObject.SetActive(false);
            PrefabUtility.RecordPrefabInstancePropertyModifications(old.gameObject);
            var frame = Group(portal, "FestivalFrame_NoStaticMembrane");
            Undo.RegisterCreatedObjectUndo(frame.gameObject, "New dimensional portal frame");
            frame.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh; frame.gameObject.AddComponent<MeshRenderer>().sharedMaterial = surface;
        }
        static void AddFloorAccents(Transform p, Transform services, Transform collection)
        {
            var accent = Group(p, "Editable service court inlays");
            foreach (var pair in new[] { new[] { "UpgradeEngine", "Lime" }, new[] { "RebirthReactor", "Gold" }, new[] { "CentralPrismTotem", "Pink" } })
            {
                var t = services.Find(pair[0]); var g = Group(accent, pair[0] + " floor star");
                g.position = t.position; g.rotation = t.rotation;
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4; var at = new Vector3(Mathf.Sin(a) * 4.6f, .11f, Mathf.Cos(a) * 4.6f);
                    Block(g, "Rarity ground diamond", pair[1], at, new Vector3(.55f, .035f, .55f), new Vector3(0, 45, 0), true);
                }
            }
            // Pale cyan stitching gives the large empty service court an intentional grid.
            foreach (float z in new[] { -10f, 8f })
            for (int i = 0; i < 9; i++) Block(accent, "Court stitch", "Cyan", new Vector3(-34 + i * 3, .104f, z), new Vector3(.8f, .025f, .12f), glow: true);
            BakeDecor(accent, "SceneCourtAccents");
        }
        static void AddLocalAtmosphere(Transform hub)
        {
            var volume = hub.Find("PrismLocalAtmosphere_ExistingProfile").GetComponent<Volume>();
            var profile = Object.Instantiate(volume.sharedProfile); profile.name = "Forest Hub Festival Atmosphere";
            // Clone component subassets too: the original hub/forest profiles remain read-only.
            profile.components = volume.sharedProfile.components.Select(Object.Instantiate).ToList();
            AssetDatabase.CreateAsset(profile, Root + "/FestivalAtmosphere.asset");
            foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
            if (profile.TryGet<Bloom>(out var bloom)) { bloom.intensity.Override(.9f); bloom.threshold.Override(1.05f); bloom.scatter.Override(.62f); }
            Undo.RecordObject(volume, "Local festival glow"); volume.sharedProfile = profile;
        }
        static void RepairGatewayLabels(Transform hub)
        {
            foreach (var text in hub.Find("PhysicalConnection_ToForestGateway").GetComponentsInChildren<TextMesh>(true))
            { Undo.RecordObject(text, "Repair forest gateway Cyrillic label"); text.text = text.transform.localEulerAngles.y > 90 ? "ХАБ" : "В ЛЕС"; }
        }
        static void UpdateWalkTargets(Transform hub, Transform layout, Transform services, Transform collection, Transform gallery)
        {
            var targets = layout.Find("WalkTargets_NoGameplay");
            Action<string, Vector3> set = (name, world) => { var t = targets.Find("WalkTarget_" + name); if (!t) t = Group(targets, "WalkTarget_" + name); Undo.RecordObject(t, "Update visual layout approach"); t.position = world; };
            set("Arrival", hub.Find("PlayerSpawn_CompactHub").position);
            foreach (string key in new[] { "WeaponShop", "Premium", "Upgrade", "Rebirth", "Leaderboard" })
            {
                string module = key == "WeaponShop" ? "WeaponMegaStore" : key == "Premium" ? "PremiumRelicStage" : key == "Upgrade" ? "UpgradeEngine" : key == "Rebirth" ? "RebirthReactor" : "ChampionWall";
                var t = services.Find(module);
                string anchorName = key == "WeaponShop" ? "Interaction_WeaponMerchant" : key == "Premium" ? "Interaction_PremiumRelics" : key == "Leaderboard" ? "Interaction_Leaderboard" : "InteractionAnchor";
                string targetName = key == "WeaponShop" ? "WeaponShop_Counter" : key == "Premium" ? "Premium_Relics" : key;
                set(targetName, t.Find(anchorName).position);
                if (key != "Leaderboard") set(key + "_Approach", t.TransformPoint(new Vector3(0, .2f, -5.5f)));
            }
            foreach (var t in gallery.Cast<Transform>()) set(t.name, t.Find("InteractionAnchor").position);
            foreach (var t in collection.Cast<Transform>())
            {
                if (t.name.StartsWith("ProjectionSlot_")) set("Projection_" + t.name.Substring(15) + "_TrainingMat", t.TransformPoint(new Vector3(0, .16f, -3.2f)));
                if (t.name.StartsWith("ExpansionSlot_")) set("Expansion_" + t.name.Substring(14), t.TransformPoint(new Vector3(0, .2f, -3)));
            }
            set("Training_Entrance", collection.TransformPoint(new Vector3(0, .2f, -6.3f)));
            set("Training_Front_Aisle", collection.TransformPoint(new Vector3(0, .2f, -1.8f)));
            set("Training_Rear_Aisle", collection.TransformPoint(new Vector3(0, .2f, 16.8f)));
            set("Training_Expansion_Aisle", collection.TransformPoint(new Vector3(0, .2f, 24)));
            string[] crystal = { "South", "North", "West", "East" };
            Vector3[] offsets = { Vector3.back, Vector3.forward, Vector3.left, Vector3.right };
            for (int i = 0; i < 4; i++) set("Crystal_" + crystal[i], services.Find("CentralPrismTotem").position + offsets[i] * 6.6f + Vector3.up * .2f);
            set("Portal_Front_Aisle", hub.TransformPoint(new Vector3(22, .2f, -18)));
            set("Portal_Middle_Aisle", hub.TransformPoint(new Vector3(22, .2f, -5)));
            set("Portal_West_Aisle", hub.TransformPoint(new Vector3(7, .2f, -17)));
            set("Portal_East_Aisle", hub.TransformPoint(new Vector3(37.5f, .2f, -17)));
        }
    }
}
