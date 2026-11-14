using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    // Explicit editor-time authoring only. The resulting prefabs have no runtime scripts.
    public static partial class CubeBiomeLibraryBuilder
    {
        public const string Root = "Assets/Prefabs/Nature/CubeBiomes";
        public const string PaletteRoot = "Assets/Prefabs/Base/BiomePalette";
        const string MeshRoot = PaletteRoot + "/Meshes";
        const string MaterialPath = "Assets/Game/Materials/Characters/Brainrots/BrainrotAtlas.mat";
        const string RockRecipes = "Assets/Game/Scripts/Editor/BiomeRockRecipes.json";
        const string Captures = "Captures/CubeBiomes";
        static readonly string[] Biomes = { "Forest", "Conifer", "Dead", "Autumn", "Winter" };
        static readonly Dictionary<string, GameObject> Cubes = new Dictionary<string, GameObject>();
        static Scene workScene;
        static Material atlas;

        [Serializable] public class RockBook { public RockRecipe[] rocks; }
        [Serializable] public class RockRecipe { public string name; public string biome; public Part[] parts; }
        [Serializable] public class Part
        {
            public string name;
            public string color;
            public float[] p;
            public float[] s;
            public float[] r;
            public bool collider;
        }

        [MenuItem("Tools/Nature Cubes/Create Missing Biome Assets")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Create the library in Edit Mode.");
            atlas = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (!atlas || !atlas.mainTexture) throw new InvalidOperationException("Existing atlas material is missing.");
            var book = JsonUtility.FromJson<RockBook>(File.ReadAllText(RockRecipes));
            if (book == null || book.rocks == null || book.rocks.Length != 30)
                throw new InvalidOperationException("Expected six rock recipes for each of five biomes.");
            ReadExpansion();
            Folder(MeshRoot);
            Folder(Root);
            workScene = EditorSceneManager.NewPreviewScene();
            try
            {
                BuildPalette();
                foreach (string biome in Biomes)
                {
                    Folder(Root + "/" + biome + "/Trees");
                    Folder(Root + "/" + biome + "/Rocks");
                    for (int i = 0; i < 6; i++) BuildTree(biome, i);
                }
                foreach (var recipe in book.rocks)
                {
                    if (!Biomes.Contains(recipe.biome)) throw new InvalidOperationException(recipe.biome);
                    string path = Root + "/" + recipe.biome + "/Rocks/" + recipe.name + ".prefab";
                    if (AssetDatabase.LoadAssetAtPath<GameObject>(path)) continue;
                    var rock = NewRoot(recipe.name);
                    try
                    {
                        foreach (var p in recipe.parts)
                            Box(rock, p.color, p.name, V(p.p), V(p.s), V(p.r), p.collider);
                        Ground(rock);
                        Save(rock, path);
                    }
                    finally { Object.DestroyImmediate(rock); }
                }
                RepairWinterDeciduous();
                BuildExpansionAssets();
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(workScene);
                Cubes.Clear();
            }
            Debug.Log("Cube biome library ready. Missing props created; winter deciduous crowns corrected.");
        }

        static Vector3 V(float[] a) { return new Vector3(a[0], a[1], a[2]); }

        static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = path.Substring(0, path.LastIndexOf('/'));
            Folder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(path.LastIndexOf('/') + 1));
        }

        static GameObject NewRoot(string name)
        {
            var go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, workScene);
            int environment = LayerMask.NameToLayer("Environment");
            go.layer = environment >= 0 ? environment : 10;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        static void BuildPalette()
        {
            // Pixel centers in the existing 128x128 Imphenzia atlas, measured from the top left.
            // Five coherent values per original color family, plus seasonal colors on that same atlas.
            Row("Green", 6, new[] { 89, 85, 81, 77, 73 });
            Row("Brown", 21, new[] { 88, 82, 76, 70, 65 });
            Row("Stone", 25, new[] { 86, 80, 74, 68, 64 });
            Row("Fir", 15, new[] { 88, 84, 80, 76, 72 });
            Row("Amber", 8, new[] { 85, 80, 75, 70, 65 });
            Row("Rust", 10, new[] { 84, 80, 76, 72, 68 });
            Row("Moss", 5, new[] { 88, 84, 80 });
            Swatch("Snow01", 24, 24);
            Swatch("Snow02", 24, 23);
            Swatch("Snow03", 105, 7);
            Swatch("Ice01", 38, 26);
            Swatch("Ice02", 38, 24);
            Swatch("Ice03", 39, 23);
            BuildExpansionPalette();
        }

        static void Row(string family, int x, int[] y)
        {
            for (int i = 0; i < y.Length; i++) Swatch(family + (i + 1).ToString("00"), x, y[i]);
        }

        static void Swatch(string name, int x, int y)
        {
            string path = PaletteRoot + "/" + name + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing) { Cubes[name] = existing; return; }
            string meshPath = MeshRoot + "/" + name + ".asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (!mesh)
            {
                // ProBuilder authors a real cube; only its persistent mesh is needed by the final prefab.
                var pb = ShapeGenerator.GenerateCube(PivotLocation.Center, Vector3.one);
                SceneManager.MoveGameObjectToScene(pb.gameObject, workScene);
                try
                {
                    pb.ToMesh();
                    pb.Refresh();
                    mesh = Object.Instantiate(pb.GetComponent<MeshFilter>().sharedMesh);
                    mesh.name = name + "_Cube";
                    var uv = WorldPaletteMigration.ResolveUV("World", name, new Vector2((x + .5f) / 128f, 1f - (y + .5f) / 128f));
                    mesh.uv = Enumerable.Repeat(uv, mesh.vertexCount).ToArray();
                    AssetDatabase.CreateAsset(mesh, meshPath);
                }
                finally { Object.DestroyImmediate(pb.gameObject); }
            }
            var go = NewRoot(name);
            try
            {
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = WorldPaletteMigration.SwatchMaterial(name, atlas);
                go.AddComponent<BoxCollider>();
                Save(go, path);
                Cubes[name] = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            finally { Object.DestroyImmediate(go); }
        }

        static GameObject Box(GameObject root, string color, string name, Vector3 p, Vector3 s,
            Vector3 r = default(Vector3), bool solid = false)
        {
            if (!Cubes.ContainsKey(color)) throw new InvalidOperationException("Unknown swatch " + color);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Cubes[color], root.scene);
            go.name = name + "_" + color;
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = p;
            go.transform.localScale = s;
            go.transform.localRotation = Quaternion.Euler(r);
            if (!solid) Object.DestroyImmediate(go.GetComponent<BoxCollider>());
            return go;
        }

        static void Limb(GameObject root, string color, string name, Vector3 a, Vector3 b,
            float width, float depth = 0, bool solid = false)
        {
            var go = Box(root, color, name, (a + b) * .5f,
                new Vector3(width, Vector3.Distance(a, b) + .08f, depth > 0 ? depth : width), solid: solid);
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
        }

        static void Save(GameObject root, string path)
        {
            bool success;
            PrefabUtility.SaveAsPrefabAsset(root, path, out success);
            if (!success) throw new InvalidOperationException("Could not save " + path);
        }

        static void Ground(GameObject root)
        {
            var rs = root.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            float bottom = rs.Min(r => r.bounds.min.y);
            // Normalize the actual geometry, retaining an origin at the base and unit root scale.
            foreach (Transform t in root.transform) t.localPosition -= Vector3.up * bottom;
        }

        static void BuildTree(string biome, int index)
        {
            string[] broadNames = { "Oak", "Birch", "Forked", "Leaning", "Young", "OldGrove" };
            string[] firNames = { "Spruce", "TallFir", "Pine", "WindBent", "YoungFir", "OldPine" };
            string[] deadNames = { "Snag", "Forked", "Broken", "WindBent", "YoungSnag", "OldHollow" };
            string suffix = biome == "Conifer" ? firNames[index] : biome == "Dead" ? deadNames[index] : broadNames[index];
            if (biome == "Winter") suffix = index % 2 == 0 ? firNames[index] : broadNames[index];
            string name = "Tree_" + biome + "_" + (index + 1).ToString("00") + "_" + suffix;
            string path = Root + "/" + biome + "/Trees/" + name + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path)) return;
            var root = NewRoot(name);
            try
            {
                if (biome == "Dead") DeadTree(root, index);
                else if (biome == "Conifer" || (biome == "Winter" && index % 2 == 0))
                    Conifer(root, index, biome == "Winter");
                else
                {
                    Broadleaf(root, index, biome);
                    if (biome == "Winter") MakeWinterBare(root, index);
                }
                Ground(root);
                Save(root, path);
            }
            finally { Object.DestroyImmediate(root); }
        }

        static void Roots(GameObject root, float width, string color = "Brown02")
        {
            Box(root, color, "RootLeft", new Vector3(-width * .5f, .16f, 0),
                new Vector3(width * 1.5f, .32f, width * .8f), new Vector3(0, 17, -8));
            Box(root, color, "RootBack", new Vector3(.12f, .13f, width * .5f),
                new Vector3(width * .75f, .26f, width * 1.6f), new Vector3(0, -20, 0));
        }

        static void Broadleaf(GameObject root, int i, string biome)
        {
            float[] heights = { 7.1f, 8.2f, 7.6f, 6.5f, 4.9f, 8.8f };
            float h = heights[i];
            float width = i == 1 ? .43f : i == 4 ? .4f : i == 5 ? 1.05f : .72f;
            float lean = i == 3 ? 1.2f : i == 2 ? -.22f : .12f;
            string bark = i == 1 ? "Stone05" : biome == "Winter" ? "Brown02" : "Brown03";
            Roots(root, width, i == 1 ? "Stone03" : "Brown02");
            Limb(root, bark, "Trunk", Vector3.zero, new Vector3(lean * .5f, h * .52f, 0), width, solid: true);
            Limb(root, i == 1 ? "Stone04" : "Brown04", "UpperTrunk", new Vector3(lean * .5f, h * .47f, 0),
                new Vector3(lean, h * .78f, .05f), width * .72f, solid: true);
            Limb(root, bark, "BoughLeft", new Vector3(lean * .5f, h * .4f, 0),
                new Vector3(lean - h * .18f, h * .69f, .1f), width * .48f);
            Limb(root, bark, "BoughRight", new Vector3(lean * .55f, h * .45f, 0),
                new Vector3(lean + h * .19f, h * .72f, -.15f), width * .46f);
            if (i == 5)
                Limb(root, "Brown02", "BoughBack", new Vector3(0, h * .36f, 0),
                    new Vector3(-.3f, h * .65f, h * .18f), width * .55f);
            if (i == 1)
            {
                // Two restrained dark birch marks, still made from the same palette cubes.
                Box(root, "Brown01", "BarkMarkLow", new Vector3(.02f, h * .19f, -.225f), new Vector3(.39f, .11f, .03f));
                Box(root, "Brown02", "BarkMarkHigh", new Vector3(.045f, h * .34f, -.225f), new Vector3(.28f, .1f, .03f));
            }
            // Hand-authored normalized crown lobes. Silhouette changes, not just scaled duplicates.
            Vector3[][] positions =
            {
                new[] { new Vector3(-.21f,.68f,.01f), new Vector3(.18f,.72f,-.02f), new Vector3(-.04f,.84f,.02f), new Vector3(.02f,.72f,.18f), new Vector3(-.07f,.7f,-.18f), new Vector3(.05f,.93f,0) },
                new[] { new Vector3(-.12f,.67f,0), new Vector3(.13f,.77f,.02f), new Vector3(-.06f,.87f,.03f), new Vector3(.04f,.95f,0), new Vector3(.02f,.78f,-.12f) },
                new[] { new Vector3(-.23f,.72f,0), new Vector3(-.22f,.87f,.02f), new Vector3(.22f,.69f,0), new Vector3(.2f,.84f,-.02f), new Vector3(-.15f,.77f,.17f), new Vector3(.12f,.77f,-.14f) },
                new[] { new Vector3(-.14f,.65f,0), new Vector3(.13f,.74f,.03f), new Vector3(.25f,.83f,0), new Vector3(.04f,.86f,-.05f), new Vector3(.11f,.74f,.19f) },
                new[] { new Vector3(-.12f,.7f,0), new Vector3(.13f,.75f,.02f), new Vector3(0,.89f,0), new Vector3(.02f,.76f,-.14f) },
                new[] { new Vector3(-.26f,.67f,0), new Vector3(.24f,.7f,-.04f), new Vector3(-.12f,.84f,.03f), new Vector3(.13f,.87f,0), new Vector3(0,.7f,.23f), new Vector3(.04f,.74f,-.23f), new Vector3(-.04f,.95f,0) }
            };
            string[] autumn = { "Amber", "Amber", "Rust", "Rust", "Amber", "Rust" };
            string family = biome == "Autumn" ? autumn[i] : "Green";
            var ps = positions[i];
            float cw = i == 1 ? .25f : i == 4 ? .32f : .35f;
            for (int j = 0; j < ps.Length; j++)
            {
                int tone = j == ps.Length - 1 ? 5 : j < 2 ? 2 + (j % 2) : 3 + (j % 2);
                string color = family + tone.ToString("00");
                Vector3 p = ps[j] * h + new Vector3(lean, 0, 0);
                Vector3 s = new Vector3(h * cw * (j == ps.Length - 1 ? .72f : 1), h * (i == 1 ? .23f : .25f), h * cw * .93f);
                Vector3 angles = new Vector3(j % 2 == 0 ? -3 : 4, j * 19 + i * 11, j % 3 == 0 ? -5 : 3);
                Box(root, color, "Crown" + (j + 1), p, s, angles);
                if (biome == "Winter")
                    SnowCap(root, p, s, angles, j % 2 == 0 ? "Snow03" : "Snow02", "Snow" + (j + 1));
            }
        }

        static void SnowCap(GameObject root, Vector3 p, Vector3 size, Vector3 angles, string color, string name)
        {
            const float thickness = .19f;
            var rotation = Quaternion.Euler(angles);
            Box(root, color, name, p + rotation * Vector3.up * (size.y * .5f + thickness * .5f - .035f),
                new Vector3(size.x * 1.02f, thickness, size.z * 1.02f), angles);
        }

        static void Conifer(GameObject root, int i, bool snow)
        {
            float[] heights = { 8.1f, 10.3f, 8.4f, 7.5f, 4.8f, 10.0f };
            float h = heights[i];
            float width = i == 4 ? .35f : i == 5 ? .82f : .56f;
            float lean = i == 3 ? .95f : i == 5 ? -.35f : .04f;
            Roots(root, width);
            Limb(root, "Brown02", "Trunk", Vector3.zero, new Vector3(lean * .5f, h * .54f, 0), width, solid: true);
            Limb(root, "Brown03", "UpperTrunk", new Vector3(lean * .5f, h * .48f, 0),
                new Vector3(lean, h * .96f, 0), width * .62f, solid: true);
            if (i == 2 || i == 5)
            {
                Limb(root, "Brown03", "PineBoughLeft", new Vector3(0, h * .57f, 0),
                    new Vector3(-h * .2f, h * .73f, 0), width * .47f);
                Limb(root, "Brown03", "PineBoughRight", new Vector3(0, h * .62f, 0),
                    new Vector3(h * .2f, h * .81f, .1f), width * .45f);
                for (int j = 0; j < 5; j++)
                {
                    Vector3 p = new Vector3((j % 2 == 0 ? -.14f : .15f) * h + lean, h * (.73f + j * .047f), (j % 3 - 1) * .08f * h);
                    Vector3 s = new Vector3(h * .34f, h * .13f, h * .28f);
                    Vector3 a = new Vector3(0, j * 23 + 11, j % 2 == 0 ? -5 : 5);
                    Box(root, "Fir" + (j == 4 ? "04" : j < 2 ? "02" : "03"), "PineCrown" + j, p, s, a);
                    if (snow) SnowCap(root, p, s, a, "Snow03", "SnowPine" + j);
                }
            }
            else
            {
                int tiers = i == 4 ? 4 : 5;
                float spread = i == 1 ? .31f : i == 4 ? .42f : .48f;
                for (int j = 0; j < tiers; j++)
                {
                    float t = j / (float)(tiers - 1);
                    Vector3 p = new Vector3(lean * (.45f + t * .55f), h * (.37f + t * .56f), 0);
                    Vector3 s = new Vector3(h * spread * (1 - t * .78f), h * .19f, h * spread * (1 - t * .78f));
                    Vector3 a = new Vector3(0, j % 2 == 0 ? 7 + i * 9 : 34 + i * 9, i == 3 ? -6 : 0);
                    Box(root, "Fir" + Mathf.Clamp(j + 1, 1, 5).ToString("00"), "NeedleTier" + j, p, s, a);
                    if (snow) SnowCap(root, p, s, a, j == 0 ? "Snow02" : "Snow03", "SnowTier" + j);
                }
            }
        }

        static void DeadTree(GameObject root, int i)
        {
            float[] heights = { 7.3f, 8.0f, 4.4f, 6.5f, 4.8f, 8.3f };
            float h = heights[i];
            float width = i == 5 ? 1.15f : i == 4 ? .38f : .7f;
            float lean = i == 3 ? 1.35f : i == 1 ? -.3f : .08f;
            Roots(root, width, "Brown01");
            Limb(root, "Brown02", "Trunk", Vector3.zero, new Vector3(lean * .5f, h * .55f, 0), width, solid: true);
            Limb(root, "Brown03", "BrokenTop", new Vector3(lean * .5f, h * .5f, 0),
                new Vector3(lean, h, .12f), width * .64f, solid: true);
            // Vary branch topology and direction so dead trees read from several approach angles.
            int count = i == 2 ? 2 : i == 4 ? 3 : 4;
            for (int j = 0; j < count; j++)
            {
                float side = j % 2 == 0 ? -1 : 1;
                float y = h * (.43f + .115f * j);
                Vector3 a = new Vector3(lean * y / h, y, 0);
                Vector3 elbow = a + new Vector3(side * h * (.17f + .015f * i), h * .095f, (j % 3 - 1) * h * .1f);
                Vector3 end = elbow + new Vector3(side * h * .05f, h * (i == 3 ? -.1f : .16f), .05f);
                Limb(root, j % 2 == 0 ? "Brown02" : "Brown03", "Branch" + j, a, elbow, width * .42f);
                Limb(root, "Brown04", "Twig" + j, elbow, end, width * .23f);
            }
            if (i == 1 || i == 5)
                Limb(root, "Brown03", "Fork", new Vector3(0, h * .35f, 0), new Vector3(-h * .2f, h * .92f, h * .14f), width * .56f);
            if (i == 2)
                Box(root, "Brown05", "ExposedBreak", new Vector3(lean, h + .025f, .12f), new Vector3(width * .58f, .08f, width * .58f));
        }

        [MenuItem("Tools/Nature Cubes/Validate Biome Assets")]
        public static void ValidateLibrary()
        {
            var errors = new List<string>();
            var summary = new StringBuilder();
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            var materials = new HashSet<Material>();
            int count = 0, min = int.MaxValue, max = 0;
            foreach (var biome in Biomes)
            {
                int trees = AssetDatabase.FindAssets("t:Prefab", new[] { Root + "/" + biome + "/Trees" }).Length;
                int rocks = AssetDatabase.FindAssets("t:Prefab", new[] { Root + "/" + biome + "/Rocks" }).Length;
                if (trees != 6 || rocks != 6) errors.Add(biome + " counts " + trees + "/" + rocks);
                summary.AppendLine(biome + ": " + trees + " trees, " + rocks + " rocks");
            }
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { Root }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    count++;
                    if (prefab.transform.localPosition != Vector3.zero || prefab.transform.localScale != Vector3.one)
                        errors.Add(path + " root transform");
                    var rs = prefab.GetComponentsInChildren<MeshRenderer>(true);
                    min = System.Math.Min(min, rs.Length); max = System.Math.Max(max, rs.Length);
                    int limit = path.Contains("/Landmarks/") ? 40 : 28;
                    if (rs.Length < 2 || rs.Length > limit) errors.Add(path + " unexpected block count " + rs.Length);
                    if (prefab.GetComponentsInChildren<MonoBehaviour>(true).Length != 0) errors.Add(path + " runtime scripts");
                    // Universal props follow the collision intent in their recipe (e.g. walk-over campfire).
                    bool decorative = path.Contains("/Bushes/") || path.Contains("/Groundcover/") || path.Contains("/Mushrooms/") || path.Contains("/Props/");
                    if (!decorative && prefab.GetComponentsInChildren<Collider>().Length == 0) errors.Add(path + " no collider");
                    foreach (var r in rs)
                    {
                        foreach (var mat in r.sharedMaterials) materials.Add(mat);
                        if (r.sharedMaterials.Length != 1 || !r.sharedMaterial || r.sharedMaterial.mainTexture != material.mainTexture
                            || r.sharedMaterial.shader != material.shader) errors.Add(path + " palette/shader mismatch");
                        var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                        if (!mesh || !AssetDatabase.Contains(mesh) || mesh.vertexCount != 24 || mesh.triangles.Length != 36)
                            errors.Add(path + " nonpersistent/noncube mesh " + r.name);
                        else if (mesh.uv.Any(uv => (uv - mesh.uv[0]).sqrMagnitude > .00000001f))
                            errors.Add(path + " UV spread " + r.name);
                    }
                    float floor = rs.Min(r => r.bounds.min.y);
                    if (Mathf.Abs(floor) > .005f) errors.Add(path + " ground pivot " + floor);
                    if (path.Contains("/Winter/") && rs.Any(r => r.name.Contains("_Green") || r.name.Contains("_Moss")))
                        errors.Add(path + " green deciduous vegetation in winter");
                }
                finally { PrefabUtility.UnloadPrefabContents(prefab); }
            }
            ValidateExpansionRecipes(errors, summary);
            summary.AppendLine("Prefabs=" + count + "; blocks per prefab=" + min + ".." + max + "; shared materials=" + materials.Count);
            summary.AppendLine(errors.Count == 0 ? "PASS" : string.Join("\n", errors));
            Directory.CreateDirectory(Captures);
            File.WriteAllText(Captures + "/Validation.txt", summary.ToString());
            if (errors.Count > 0) throw new InvalidOperationException(summary.ToString());
            Debug.Log(summary.ToString());
        }

        [MenuItem("Tools/Nature Cubes/Capture Biome Contact Sheets")]
        public static void CaptureLibrary()
        {
            Directory.CreateDirectory(Captures);
            foreach (string biome in Biomes) CaptureBiome(biome);
            Debug.Log("Biome contact sheets saved to " + Captures);
        }

        static void CaptureBiome(string biome)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            var render = RenderTexture.GetTemporary(2400, 1000, 24, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            try
            {
                var paths = AssetDatabase.FindAssets("t:Prefab", new[] { Root + "/" + biome + "/Trees", Root + "/" + biome + "/Rocks" })
                    .Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p.Contains("/Trees/") ? 0 : 1).ThenBy(p => p).ToArray();
                var cameraObject = new GameObject("Preview Camera");
                SceneManager.MoveGameObjectToScene(cameraObject, scene);
                var camera = cameraObject.AddComponent<Camera>();
                camera.cameraType = CameraType.Preview;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.16f, .2f, .23f);
                camera.orthographic = true;
                camera.orthographicSize = 11.3f;
                camera.transform.position = new Vector3(0, 19, -33);
                camera.transform.LookAt(new Vector3(0, 3.5f, 1.5f));
                camera.targetTexture = render;
                camera.nearClipPlane = .1f;
                camera.farClipPlane = 100;
                camera.scene = scene;
                var lightObject = new GameObject("Preview Sun");
                SceneManager.MoveGameObjectToScene(lightObject, scene);
                var sun = lightObject.AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.intensity = 1.35f;
                sun.color = new Color(1f, .95f, .86f);
                sun.shadows = LightShadows.None;
                lightObject.transform.rotation = Quaternion.Euler(45, -35, 0);
                var fillObject = new GameObject("Preview Fill");
                SceneManager.MoveGameObjectToScene(fillObject, scene);
                var fill = fillObject.AddComponent<Light>();
                fill.type = LightType.Directional;
                fill.intensity = .65f;
                fill.color = new Color(.66f, .8f, 1f);
                fillObject.transform.rotation = Quaternion.Euler(30, 145, 0);
                for (int i = 0; i < paths.Length; i++)
                {
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(paths[i]), scene);
                    go.transform.position = new Vector3((i % 6 - 2.5f) * 7.8f, 0, i < 6 ? 3 : -5.3f);
                    go.transform.rotation = Quaternion.Euler(0, -13, 0);
                }
                // Preview scene isolates the assets from the user's level, light settings and unsaved edits.
                camera.Render();
                RenderTexture.active = render;
                var png = new Texture2D(render.width, render.height, TextureFormat.RGB24, false);
                try
                {
                    png.ReadPixels(new Rect(0, 0, render.width, render.height), 0, 0);
                    png.Apply();
                    File.WriteAllBytes(Captures + "/" + biome + ".png", png.EncodeToPNG());
                }
                finally { Object.DestroyImmediate(png); }
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(render);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}
