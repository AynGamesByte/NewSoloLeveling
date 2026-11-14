using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    // Explicit editor-time migration. Saved meshes and materials do all runtime work.
    public static class WorldPaletteMigration
    {
        public const string PalettePath = "Assets/Game/Art/Shared/Textures/ImphenziaPalette.png";
        public const string StudPath = "Assets/Game/Art/Shared/Textures/Stud.png";
        public const string MapPath = "Assets/Game/Art/Shared/WorldPalette.json";
        public const string BaseMaterialPath = "Assets/Game/Materials/Characters/Brainrots/BrainrotAtlas.mat";
        const string CharacterMeshes = "Assets/Game/Art/Characters/Brainrots/PaletteMeshes";
        const string Work = "Library/PaletteMigration";
        const string WorldAtlasGuid = "ad686668538b9fa4dba8b57cab02eef7";
        const string HubAtlasGuid = "47db850ce4addad45987d9a55d1e5ea2";
        static readonly string[] PrefabFolders = { "Assets/Prefabs/Base/BiomePalette", "Assets/Prefabs/Nature/CubeBiomes",
            "Assets/Prefabs/Hub", "Assets/Game/Prefabs/Characters/Brainrots" };

        [Serializable] public class ColourPlan
        {
            public string paletteSource, paletteDestination, studSource, studDestination;
            public ColourEntry[] entries;
            public bool migrated;
        }
        [Serializable] public class ColourEntry
        {
            public string catalog, name, before, after;
            public int[] sourcePixel, targetPixel;
        }
        [Serializable] public class MeshRecord
        {
            public string guid, path, catalog, geometry, targetPath;
            public long localId;
            public bool imported;
            public int originalVertices, repairedTriangles;
            public float[][] originalUV;
        }
        [Serializable] public class Manifest
        {
            public string scene, sceneStateBefore, sceneStateAfter, status;
            public MeshRecord[] meshes;
            public string[] materials;
            public int characterPrefabs;
        }
        sealed class ImageData
        {
            public int width, height;
            public Color32[] pixels;
            public Color32 Pixel(int x, int topY) => pixels[(height - 1 - Mathf.Clamp(topY, 0, height - 1)) * width + Mathf.Clamp(x, 0, width - 1)];
        }
        struct Candidate { public Vector2 uv; public Vector3 lab; }
        sealed class Mapping
        {
            public ColourPlan plan;
            public ImageData world, hub, palette;
            public Candidate[] candidates;
            public readonly Dictionary<string, Vector2> named = new Dictionary<string, Vector2>();
            public readonly Dictionary<int, Vector2> worldPixels = new Dictionary<int, Vector2>();
            public readonly Dictionary<int, Vector2> hubPixels = new Dictionary<int, Vector2>();
            public readonly Dictionary<int, Vector2> nearest = new Dictionary<int, Vector2>();
            public Vector2 Map(Vector2 uv, string catalog)
            {
                bool isHub = catalog == "Hub";
                var image = isHub ? hub : world;
                int x = Mathf.Clamp(Mathf.FloorToInt(uv.x * image.width), 0, image.width - 1);
                int y = image.height - 1 - Mathf.Clamp(Mathf.FloorToInt(uv.y * image.height), 0, image.height - 1);
                Vector2 mapped;
                if (catalog != "Character" && (isHub ? hubPixels : worldPixels).TryGetValue(y * image.width + x, out mapped)) return mapped;
                var color = image.Pixel(x, y);
                int key = color.r | color.g << 8 | color.b << 16;
                if (nearest.TryGetValue(key, out mapped)) return mapped;
                Vector3 lab = Lab(color); float best = float.MaxValue;
                foreach (var candidate in candidates)
                {
                    float distance = (candidate.lab - lab).sqrMagnitude;
                    if (distance >= best) continue;
                    best = distance; mapped = candidate.uv;
                }
                nearest.Add(key, mapped); return mapped;
            }
        }
        static Mapping cachedMapping;

        public static Vector2 ResolveUV(string catalog, string name, Vector2 legacyUV)
        {
            if (!File.Exists(MapPath)) return legacyUV;
            var map = cachedMapping ?? (cachedMapping = LoadMapping());
            Vector2 result;
            return map.named.TryGetValue(catalog + "/" + name, out result) ? result : map.Map(legacyUV, catalog);
        }

        public static Color ResolveColor(string catalog, string name, Color legacyColor)
        {
            if (!File.Exists(MapPath)) return legacyColor;
            var map = cachedMapping ?? (cachedMapping = LoadMapping());
            Vector2 uv;
            if (!map.named.TryGetValue(catalog + "/" + name, out uv)) return legacyColor;
            return map.palette.Pixel(Mathf.FloorToInt(uv.x * 256), 255 - Mathf.FloorToInt(uv.y * 256));
        }

        public static Material SwatchMaterial(string name, Material fallback)
        {
            string path = name == "PineGround" || name == "PinePath"
                ? "Assets/Game/Materials/WorldStuds/MountainGround.mat"
                : System.Text.RegularExpressions.Regex.IsMatch(name, "^Pine0[1-5]$")
                ? "Assets/Game/Materials/WorldStuds/MountainConifer.mat"
                : System.Text.RegularExpressions.Regex.IsMatch(name, "^Fir0[1-5]$")
                    ? "Assets/Game/Materials/WorldStuds/WinterNeedles.mat" : null;
            return path == null ? fallback : AssetDatabase.LoadAssetAtPath<Material>(path) ?? fallback;
        }

        public static Mesh CharacterMeshForAuthoring(Mesh source)
        {
            if (!source || !File.Exists(MapPath)) return source;
            string safe = string.Concat(source.name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
            string path = CharacterMeshes + "/" + safe + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing) return existing;
            var map = cachedMapping ?? (cachedMapping = LoadMapping());
            int repairs;
            var copy = PaletteMeshRemapper.RemapCopy(source, uv => map.Map(uv, "Character"), out repairs);
            if (PaletteMeshRemapper.GeometrySignature(copy) != PaletteMeshRemapper.GeometrySignature(source))
            { Object.DestroyImmediate(copy); throw new InvalidOperationException("Palette conversion changed character geometry."); }
            Folder(CharacterMeshes); AssetDatabase.CreateAsset(copy, path); return copy;
        }

        static ImageData ReadImage(string path)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!texture.LoadImage(File.ReadAllBytes(path))) throw new InvalidOperationException("Cannot decode " + path);
                return new ImageData { width = texture.width, height = texture.height, pixels = texture.GetPixels32() };
            }
            finally { Object.DestroyImmediate(texture); }
        }
        static Vector2 UV(int[] p) => new Vector2((p[0] + .5f) / 256, 1 - (p[1] + .5f) / 256);
        static float Linear(byte c) => c <= 10 ? c / 3294.6f : Mathf.Pow((c / 255f + .055f) / 1.055f, 2.4f);
        static Vector3 Lab(Color32 c)
        {
            float r = Linear(c.r), g = Linear(c.g), b = Linear(c.b);
            float l = Mathf.Pow(.4122214708f * r + .5363325363f * g + .0514459929f * b, 1f / 3);
            float m = Mathf.Pow(.2119034982f * r + .6806995451f * g + .1073969566f * b, 1f / 3);
            float s = Mathf.Pow(.0883024619f * r + .2817188376f * g + .6299787005f * b, 1f / 3);
            return new Vector3(.2104542553f * l + .793617785f * m - .0040720468f * s,
                1.9779984951f * l - 2.428592205f * m + .4505937099f * s,
                .0259040371f * l + .7827717662f * m - .808675766f * s);
        }
        static Mapping LoadMapping()
        {
            var plan = JsonConvert.DeserializeObject<ColourPlan>(File.ReadAllText(MapPath));
            var palette = ReadImage(File.Exists(PalettePath) ? PalettePath : plan.paletteSource);
            if (palette.width != 256 || palette.height != 256) throw new InvalidOperationException("Expected the inspected 256x256 palette.");
            var map = new Mapping { plan = plan, palette = palette, world = ReadImage(AssetDatabase.GUIDToAssetPath(WorldAtlasGuid)), hub = ReadImage(AssetDatabase.GUIDToAssetPath(HubAtlasGuid)) };
            foreach (var entry in plan.entries)
            {
                Vector2 uv = UV(entry.targetPixel);
                map.named[entry.catalog + "/" + entry.name] = uv;
                var image = entry.catalog == "Hub" ? map.hub : map.world;
                var pixels = entry.catalog == "Hub" ? map.hubPixels : map.worldPixels;
                pixels[entry.sourcePixel[1] * image.width + entry.sourcePixel[0]] = uv;
            }
            var candidates = new List<Candidate>();
            for (int x = 16; x < 256; x += 32)
            for (int y = 2; y < 254; y++)
            {
                if (y % 32 <= 1 || y % 32 >= 30) continue;
                candidates.Add(new Candidate { uv = UV(new[] { x, y }), lab = Lab(palette.Pixel(x, y)) });
            }
            map.candidates = candidates.ToArray(); return map;
        }

        static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = path.Substring(0, path.LastIndexOf('/'));
            Folder(parent); AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
        static string Catalog(Material material)
        {
            if (!material || !material.mainTexture) return null;
            string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(material.mainTexture));
            return guid == WorldAtlasGuid ? "World" : guid == HubAtlasGuid ? "Hub" : null;
        }
        static Mesh RendererMesh(Renderer r)
        {
            var filter = r.GetComponent<MeshFilter>(); var skin = r as SkinnedMeshRenderer;
            return filter ? filter.sharedMesh : skin ? skin.sharedMesh : null;
        }
        static IEnumerable<GameObject> ScopedSceneRoots() => SceneManager.GetActiveScene().GetRootGameObjects()
            .Where(r => r.name == "CubeBiomes_World" || r.name == "PrismHub_Compact_80x64");
        static string SceneState()
        {
            var text = new StringBuilder();
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                text.Append(t.name).Append('|').Append(t.gameObject.activeSelf).Append('|');
                foreach (float v in new[] { t.localPosition.x, t.localPosition.y, t.localPosition.z, t.localRotation.x,
                    t.localRotation.y, t.localRotation.z, t.localRotation.w, t.localScale.x, t.localScale.y, t.localScale.z })
                    text.Append(v.ToString("R", System.Globalization.CultureInfo.InvariantCulture)).Append(',');
                foreach (var c in t.GetComponents<Collider>())
                {
                    text.Append(c.GetType().Name).Append(c.enabled).Append(c.isTrigger);
                    var box = c as BoxCollider; var capsule = c as CapsuleCollider; var sphere = c as SphereCollider;
                    if (box) text.Append(box.center.ToString("F6")).Append(box.size.ToString("F6"));
                    if (capsule) text.Append(capsule.center.ToString("F6")).Append(capsule.radius).Append(capsule.height).Append(capsule.direction);
                    if (sphere) text.Append(sphere.center.ToString("F6")).Append(sphere.radius);
                }
                foreach (var b in t.GetComponents<MonoBehaviour>()) if (b) text.Append(b.GetType().FullName).Append(EditorJsonUtility.ToJson(b));
            }
            using (var hash = SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(text.ToString())));
        }
        static Scene RequireScene(bool clean)
        {
            var s = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || s.path != ForestCompactHubBuilder.ForestScene || clean && s.isDirty)
                throw new InvalidOperationException("Open the saved ForestTest scene in Edit Mode.");
            return s;
        }

        [MenuItem("Tools/World Palette/Migrate Existing Assets To Shared Palette")]
        static void ApplyMenu() => Debug.Log(Apply());

        public static string Apply()
        {
            var scene = RequireScene(true);
            if (!File.Exists(Work + "/BeforeMigration.zip")) throw new InvalidOperationException("Create the scoped asset backup first.");
            if (File.Exists(Work + "/Manifest.json")) throw new InvalidOperationException("Migration already started; inspect its manifest before retrying.");
            Folder("Assets/Game/Art/Shared");
            if (!File.Exists(MapPath)) { File.Copy(Work + "/ColourPlan.json", MapPath); AssetDatabase.ImportAsset(MapPath); }
            var map = LoadMapping(); cachedMapping = map;
            if (map.plan.migrated) throw new InvalidOperationException("This project already uses the shared palette; do not remap its meshes again.");
            var meshes = new Dictionary<Mesh, string>(); var materials = new HashSet<Material>();
            Action<GameObject> gather = root =>
            {
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                {
                    string catalog = Catalog(r.sharedMaterial); if (catalog == null) continue;
                    materials.Add(r.sharedMaterial); var mesh = RendererMesh(r); if (!mesh) continue;
                    if (meshes.ContainsKey(mesh) && meshes[mesh] != catalog) throw new InvalidOperationException("Ambiguous source palette: " + mesh.name);
                    meshes[mesh] = catalog;
                }
            };
            var prefabPaths = AssetDatabase.FindAssets("t:Prefab", PrefabFolders).Select(AssetDatabase.GUIDToAssetPath).Distinct().ToArray();
            foreach (var path in prefabPaths) gather(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            foreach (var root in ScopedSceneRoots()) gather(root);
            // Include cached colour variants and older baked alternatives in the library,
            // even when the currently saved prefab no longer references that variant.
            string[] meshFolders = { "Assets/Prefabs/Base/BiomePalette/Meshes", "Assets/Game/Environment/BiomeRoute/Meshes",
                "Assets/Prefabs/Hub/PrismCarnival/Meshes", "Assets/Prefabs/Hub/StarlightGarden/Meshes", "Assets/Prefabs/Hub/BiomePens" };
            foreach (string path in AssetDatabase.FindAssets("t:Mesh", meshFolders).Select(AssetDatabase.GUIDToAssetPath).Distinct())
            {
                if (!path.EndsWith(".asset", StringComparison.Ordinal) || path.EndsWith("_Signs.asset", StringComparison.Ordinal)) continue;
                foreach (var mesh in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>())
                    if (!meshes.ContainsKey(mesh)) meshes.Add(mesh, path.Contains("/PrismCarnival/") || path.Contains("/BiomePens/") ? "Hub" : "World");
            }
            materials.Add(AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Materials/WorldStuds/AtlasWorldStuds.mat"));
            var records = new List<MeshRecord>();
            foreach (var pair in meshes)
            {
                string path = AssetDatabase.GetAssetPath(pair.Key); bool imported = path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase);
                if (!imported && !path.EndsWith(".asset", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Unexpected mesh source: " + path);
                string guid; long id; AssetDatabase.TryGetGUIDAndLocalFileIdentifier(pair.Key, out guid, out id);
                records.Add(new MeshRecord { guid = guid, path = path, localId = id, catalog = imported ? "Character" : pair.Value,
                    imported = imported, originalVertices = pair.Key.vertexCount, geometry = PaletteMeshRemapper.GeometrySignature(pair.Key),
                    originalUV = imported ? null : pair.Key.uv.Select(u => new[] { u.x, u.y }).ToArray() });
            }
            var manifest = new Manifest { scene = scene.path, sceneStateBefore = SceneState(), status = "started", meshes = records.ToArray(),
                materials = materials.Where(m => m).Select(AssetDatabase.GetAssetPath).ToArray() };
            SaveManifest(manifest);
            MoveTexture(map.plan.paletteSource, PalettePath); MoveTexture(map.plan.studSource, StudPath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(PalettePath);
            importer.sRGBTexture = true; importer.textureType = TextureImporterType.Default; importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point; importer.wrapMode = TextureWrapMode.Clamp; importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.alphaSource = TextureImporterAlphaSource.None;
            importer.SaveAndReimport();
            Folder(CharacterMeshes);
            var importedCopies = new Dictionary<Mesh, Mesh>();
            foreach (var pair in meshes)
            {
                var source = pair.Key;
                string guid; long id; AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source, out guid, out id);
                var record = records.First(r => r.guid == guid && r.localId == id);
                if (record.imported)
                {
                    int repaired;
                    var copy = PaletteMeshRemapper.RemapCopy(source, uv => map.Map(uv, "Character"), out repaired);
                    string safe = string.Concat(source.name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
                    record.targetPath = CharacterMeshes + "/" + safe + ".asset";
                    if (File.Exists(record.targetPath)) throw new InvalidOperationException("Do not overwrite an existing palette mesh: " + record.targetPath);
                    if (PaletteMeshRemapper.GeometrySignature(copy) != record.geometry) throw new InvalidOperationException("Character geometry changed: " + source.name);
                    AssetDatabase.CreateAsset(copy, record.targetPath); record.repairedTriangles = repaired; importedCopies.Add(source, copy);
                }
                else
                {
                    source.uv = source.uv.Select(uv => map.Map(uv, record.catalog)).ToArray();
                    EditorUtility.SetDirty(source); AssetDatabase.SaveAssetIfDirty(source);
                    if (PaletteMeshRemapper.GeometrySignature(source) != record.geometry) throw new InvalidOperationException("Environment geometry changed: " + source.name);
                }
            }
            SaveManifest(manifest);
            foreach (string path in prefabPaths.Where(p => p.StartsWith("Assets/Game/Prefabs/Characters/Brainrots/", StringComparison.Ordinal)))
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    bool changed = ReplaceCharacterMeshes(root, importedCopies);
                    if (changed) { PrefabUtility.SaveAsPrefabAsset(root, path); manifest.characterPrefabs++; }
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            foreach (var root in scene.GetRootGameObjects()) if (ReplaceCharacterMeshes(root, importedCopies)) EditorSceneManager.MarkSceneDirty(scene);
            var palette = AssetDatabase.LoadAssetAtPath<Texture2D>(PalettePath); var stud = AssetDatabase.LoadAssetAtPath<Texture2D>(StudPath);
            foreach (var material in materials.Where(m => m))
            {
                var serialized = new SerializedObject(material);
                var textures = serialized.FindProperty("m_SavedProperties.m_TexEnvs");
                for (int i = 0; i < textures.arraySize; i++)
                {
                    var reference = textures.GetArrayElementAtIndex(i).FindPropertyRelative("second.m_Texture");
                    string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(reference.objectReferenceValue));
                    if (guid == WorldAtlasGuid || guid == HubAtlasGuid) reference.objectReferenceValue = palette;
                }
                serialized.ApplyModifiedPropertiesWithoutUndo();
                if (material.HasProperty("_StudNormalMap")) material.SetTexture("_StudNormalMap", stud);
                EditorUtility.SetDirty(material); AssetDatabase.SaveAssetIfDirty(material);
            }
            manifest.sceneStateAfter = SceneState();
            if (manifest.sceneStateBefore != manifest.sceneStateAfter) throw new InvalidOperationException("Scene transforms, colliders or gameplay state changed; inspect before saving.");
            manifest.status = "complete"; SaveManifest(manifest);
            map.plan.migrated = true;
            File.WriteAllText(MapPath, JsonConvert.SerializeObject(map.plan, Formatting.Indented));
            AssetDatabase.ImportAsset(MapPath);
            if (scene.isDirty) EditorSceneManager.SaveScene(scene);
            return Validate();
        }
        static void SaveManifest(Manifest manifest) => File.WriteAllText(Work + "/Manifest.json", JsonConvert.SerializeObject(manifest));
        static void MoveTexture(string source, string target)
        {
            if (source == target || !File.Exists(source) && File.Exists(target)) return;
            Folder(Path.GetDirectoryName(target).Replace('\\', '/'));
            string guid = AssetDatabase.AssetPathToGUID(source); string error = AssetDatabase.MoveAsset(source, target);
            if (!string.IsNullOrEmpty(error) || AssetDatabase.AssetPathToGUID(target) != guid) throw new InvalidOperationException("Texture move failed: " + error);
        }
        static bool ReplaceCharacterMeshes(GameObject root, Dictionary<Mesh, Mesh> copies)
        {
            bool changed = false;
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh replacement; if (!filter.sharedMesh || !copies.TryGetValue(filter.sharedMesh, out replacement)) continue;
                filter.sharedMesh = replacement; PrefabUtility.RecordPrefabInstancePropertyModifications(filter); changed = true;
            }
            foreach (var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Mesh replacement; if (!skin.sharedMesh || !copies.TryGetValue(skin.sharedMesh, out replacement)) continue;
                skin.sharedMesh = replacement; PrefabUtility.RecordPrefabInstancePropertyModifications(skin); changed = true;
            }
            return changed;
        }

        public static string ReapplyEnvironmentColours()
        {
            RequireScene(true); cachedMapping = LoadMapping();
            var manifest = JsonConvert.DeserializeObject<Manifest>(File.ReadAllText(Work + "/Manifest.json"));
            if (manifest.status != "complete") throw new InvalidOperationException("Finish the migration first.");
            foreach (var record in manifest.meshes.Where(m => !m.imported))
            {
                var mesh = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(record.guid)).OfType<Mesh>()
                    .First(m => { string g; long id; AssetDatabase.TryGetGUIDAndLocalFileIdentifier(m, out g, out id); return id == record.localId; });
                var uv = record.originalUV.Select(p => cachedMapping.Map(new Vector2(p[0], p[1]), record.catalog)).ToArray();
                if (mesh.uv.SequenceEqual(uv)) continue;
                mesh.uv = uv;
                EditorUtility.SetDirty(mesh); AssetDatabase.SaveAssetIfDirty(mesh);
            }
            return Validate();
        }

        [MenuItem("Tools/World Palette/Validate Shared Palette Migration")]
        static void ValidateMenu() => Debug.Log(Validate());

        public static string Validate()
        {
            var manifest = JsonConvert.DeserializeObject<Manifest>(File.ReadAllText(Work + "/Manifest.json"));
            var palette = AssetDatabase.LoadAssetAtPath<Texture2D>(PalettePath); var errors = new List<string>();
            foreach (var record in manifest.meshes)
            {
                string path = record.imported ? record.targetPath : AssetDatabase.GUIDToAssetPath(record.guid);
                var mesh = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().FirstOrDefault();
                if (!mesh) { errors.Add("Missing mesh: " + path); continue; }
                if (PaletteMeshRemapper.GeometrySignature(mesh) != record.geometry) errors.Add("Geometry mismatch: " + path);
                if (mesh.uv.Any(u => float.IsNaN(u.x) || float.IsNaN(u.y) || u.x <= 0 || u.x >= 1 || u.y <= 0 || u.y >= 1)) errors.Add("Invalid palette UV: " + path);
            }
            foreach (var path in manifest.materials)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!m || m.mainTexture != palette) errors.Add("Material palette mismatch: " + path);
                if (m && m.HasProperty("_StudNormalMap") && AssetDatabase.GetAssetPath(m.GetTexture("_StudNormalMap")) != StudPath) errors.Add("Stud normal mismatch: " + path);
            }
            int characterPrefabs = 0;
            foreach (string path in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Game/Prefabs/Characters/Brainrots" }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var root = AssetDatabase.LoadAssetAtPath<GameObject>(path); bool body = false;
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (!r.sharedMaterial || r.sharedMaterial.mainTexture != palette) continue;
                    body = true; var mesh = RendererMesh(r);
                    if (!mesh || !AssetDatabase.GetAssetPath(mesh).StartsWith(CharacterMeshes + "/", StringComparison.Ordinal)) errors.Add("Character still uses an old mesh: " + path);
                }
                if (body) characterPrefabs++; else errors.Add("Character has no palette body: " + path);
            }
            if (characterPrefabs != 70 || manifest.characterPrefabs != 70) errors.Add("Expected 70 migrated character prefabs.");
            if (SceneState() != manifest.sceneStateBefore) errors.Add("Scene gameplay/layout signature differs from baseline.");
            var shader = Shader.Find("SoloLeveling/Atlas World Studs");
            if (!shader || !shader.isSupported || ShaderUtil.GetShaderMessages(shader).Any(m => m.severity.ToString() == "Error")) errors.Add("Stud shader compiler errors.");
            string report = "Palette meshes=" + manifest.meshes.Length + "; native=" + manifest.meshes.Count(m => !m.imported)
                + "; character copies=" + manifest.meshes.Count(m => m.imported) + "; character prefabs=" + characterPrefabs
                + "; repaired UV triangles=" + manifest.meshes.Sum(m => m.repairedTriangles) + "; materials=" + manifest.materials.Length
                + "\nGeometry, normals, scene transforms/colliders/gameplay signatures and source GUIDs checked.\n"
                + (errors.Count == 0 ? "RESULT: PASS" : "RESULT: FAIL\n" + string.Join("\n", errors));
            File.WriteAllText(Work + "/Validation.txt", report);
            if (errors.Count > 0) throw new InvalidOperationException(report);
            return report;
        }
    }
}
