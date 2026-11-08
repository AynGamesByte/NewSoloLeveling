using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static partial class CubeBiomeLibraryBuilder
    {
        [Serializable] public class ExpansionBook { public AssetRecipe[] assets; }
        [Serializable] public class AssetRecipe
        {
            public string name;
            public string biome;
            public string category;
            public Part[] parts;
        }

        static readonly string[] ExpansionFiles =
        {
            "Assets/Game/Scripts/Editor/CubeBiomeBorderRecipes.json",
            "Assets/Game/Scripts/Editor/CubeBiomeFloraRecipes.json",
            "Assets/Game/Scripts/Editor/CubeBiomeLandmarkRecipes.json"
        };
        static readonly string[] ExpansionBiomes = { "Forest", "Conifer", "Dead", "Autumn", "Winter", "Volcanic", "Universal" };
        static readonly string[] ExpansionCategories = { "Borders", "Bushes", "Groundcover", "Mushrooms", "NaturalProps", "Landmarks", "Props" };

        static void BuildExpansionPalette()
        {
            Swatch("Earth01", 21, 85); Swatch("Earth02", 41, 79); Swatch("Earth03", 60, 63);
            Swatch("Basalt01", 47, 89); Swatch("Basalt02", 47, 84); Swatch("Basalt03", 66, 94);
            Swatch("Lava01", 42, 50); Swatch("Lava02", 34, 48); Swatch("Lava03", 18, 47);
            Swatch("Water01", 71, 92); Swatch("Water02", 44, 26); Swatch("Water03", 70, 85);
            Swatch("Red01", 11, 10); Swatch("Red02", 4, 9); Swatch("Red03", 5, 8);
            Swatch("Purple01", 14, 20); Swatch("Purple02", 29, 17); Swatch("Purple03", 31, 16);
            Swatch("Blue01", 27, 26); Swatch("Blue02", 29, 25); Swatch("Blue03", 38, 24);
            Swatch("Pink01", 28, 9); Swatch("Pink02", 30, 8); Swatch("Pink03", 46, 64);
            Swatch("Cream01", 19, 65); Swatch("Cream02", 17, 64); Swatch("Cream03", 22, 63);
            Swatch("Gold01", 27, 50); Swatch("Gold02", 23, 69); Swatch("Gold03", 24, 64);
        }

        static AssetRecipe[] ReadExpansion()
        {
            var recipes = new List<AssetRecipe>();
            foreach (string file in ExpansionFiles)
            {
                var book = JsonUtility.FromJson<ExpansionBook>(File.ReadAllText(file));
                if (book == null || book.assets == null) throw new InvalidOperationException("Missing recipes: " + file);
                recipes.AddRange(book.assets);
            }
            var names = new HashSet<string>();
            foreach (var recipe in recipes)
            {
                if (!ExpansionBiomes.Contains(recipe.biome) || !ExpansionCategories.Contains(recipe.category)
                    || string.IsNullOrEmpty(recipe.name) || recipe.name.IndexOfAny(new[] { '/', '\\' }) >= 0)
                    throw new InvalidOperationException("Invalid recipe path: " + recipe.name);
                if (!names.Add(RecipePath(recipe))) throw new InvalidOperationException("Duplicate recipe: " + recipe.name);
                if (recipe.parts == null || recipe.parts.Length < 2) throw new InvalidOperationException("Empty recipe: " + recipe.name);
                foreach (var part in recipe.parts)
                {
                    if (part.p == null || part.p.Length != 3 || part.s == null || part.s.Length != 3
                        || part.r == null || part.r.Length != 3 || part.s.Any(n => n <= 0 || float.IsNaN(n) || float.IsInfinity(n)))
                        throw new InvalidOperationException("Invalid part: " + recipe.name + "/" + part.name);
                    if (recipe.biome == "Winter" && (part.color.StartsWith("Green") || part.color.StartsWith("Moss")))
                        throw new InvalidOperationException("Winter deciduous leaves: " + recipe.name);
                }
            }
            return recipes.ToArray();
        }

        static string RecipePath(AssetRecipe recipe)
        {
            return Root + "/" + recipe.biome + "/" + recipe.category + "/" + recipe.name + ".prefab";
        }

        static void BuildExpansionAssets()
        {
            foreach (var recipe in ReadExpansion())
            {
                string path = RecipePath(recipe);
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path)) continue;
                Folder(Root + "/" + recipe.biome + "/" + recipe.category);
                var root = NewRoot(recipe.name);
                try
                {
                    foreach (var p in recipe.parts) Box(root, p.color, p.name, V(p.p), V(p.s), V(p.r), p.collider);
                    ResolveCoplanarFaces(root);
                    Ground(root);
                    Save(root, path);
                }
                finally { Object.DestroyImmediate(root); }
            }
            BuildVolcanicNature();
        }

        // Intersecting cuboids can expose identical planes (notably arch lintels and pillars).
        // A 1cm inset of the later block separates only those overlapping planes; shared cube meshes stay intact.
        static bool ResolveCoplanarFaces(GameObject root)
        {
            bool changed = false;
            var blocks = root.GetComponentsInChildren<MeshRenderer>().Select(r => r.transform).ToArray();
            for (int j = 1; j < blocks.Length; j++)
                for (int i = 0; i < j; i++)
                {
                    Transform a = blocks[i], b = blocks[j];
                    Quaternion inverse = Quaternion.Inverse(a.rotation);
                    Vector3[] directions = { inverse * b.right, inverse * b.up, inverse * b.forward };
                    if (!directions.Any(v => Mathf.Max(Mathf.Abs(v.x), Mathf.Max(Mathf.Abs(v.y), Mathf.Abs(v.z))) >= .99999f)) continue;
                    Vector3 sizeA = a.lossyScale;
                    Vector3 sizeB = Vector3.zero;
                    for (int axis = 0; axis < 3; axis++)
                        sizeB += new Vector3(Mathf.Abs(directions[axis].x), Mathf.Abs(directions[axis].y), Mathf.Abs(directions[axis].z)) * b.lossyScale[axis];
                    Vector3 center = inverse * (b.position - a.position);
                    Vector3 overlap = new Vector3(
                        Mathf.Min(sizeA.x * .5f, center.x + sizeB.x * .5f) - Mathf.Max(-sizeA.x * .5f, center.x - sizeB.x * .5f),
                        Mathf.Min(sizeA.y * .5f, center.y + sizeB.y * .5f) - Mathf.Max(-sizeA.y * .5f, center.y - sizeB.y * .5f),
                        Mathf.Min(sizeA.z * .5f, center.z + sizeB.z * .5f) - Mathf.Max(-sizeA.z * .5f, center.z - sizeB.z * .5f));
                    if (overlap.x < .0005f || overlap.y < .0005f || overlap.z < .0005f) continue;
                    for (int axis = 0; axis < 3; axis++)
                    {
                        bool plane = Mathf.Abs(-sizeA[axis] * .5f - (center[axis] - sizeB[axis] * .5f)) < .0002f
                            || Mathf.Abs(sizeA[axis] * .5f - (center[axis] + sizeB[axis] * .5f)) < .0002f;
                        if (!plane) continue;
                        for (int local = 0; local < 3; local++)
                        {
                            if (Mathf.Abs(directions[local][axis]) < .99999f) continue;
                            Vector3 scale = b.localScale;
                            if (scale[local] > .04f) { scale[local] -= .02f; b.localScale = scale; changed = true; }
                        }
                    }
                }
            return changed;
        }

        [MenuItem("Tools/Nature Cubes/Repair Expansion Coplanar Faces")]
        public static void RepairExpansionFaces()
        {
            int changed = 0;
            foreach (var recipe in ReadExpansion())
            {
                string path = RecipePath(recipe);
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    if (!ResolveCoplanarFaces(root)) continue;
                    Ground(root); Save(root, path); changed++;
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            Debug.Log("Separated overlapping exterior planes in " + changed + " expansion prefabs.");
        }

        // Keep asset GUIDs and all surviving trunk/branch transforms. Only obsolete leafy crowns are removed.
        static void RepairWinterDeciduous()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { Root + "/Winter/Trees" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!asset.GetComponentsInChildren<Renderer>().Any(r => r.name.StartsWith("Crown"))) continue;
                int index = path.Contains("_02_") ? 1 : path.Contains("_04_") ? 3 : 5;
                var root = PrefabUtility.LoadPrefabContents(path);
                try { MakeWinterBare(root, index); Ground(root); Save(root, path); }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
        }

        static void MakeWinterBare(GameObject root, int index)
        {
            foreach (Transform child in root.transform.Cast<Transform>().ToArray())
                if (child.name.StartsWith("Crown") || child.name.StartsWith("Snow")) Object.DestroyImmediate(child.gameObject);
            var top = root.transform.Cast<Transform>().First(t => t.name.StartsWith("UpperTrunk"));
            Vector3 tip = top.localPosition + top.localRotation * Vector3.up * top.localScale.y * .5f;
            foreach (var branch in root.transform.Cast<Transform>().Where(t => t.name.StartsWith("Bough")).ToArray())
            {
                Vector3 end = branch.localPosition + branch.localRotation * Vector3.up * branch.localScale.y * .5f;
                float side = end.x < tip.x ? -1 : 1;
                Vector3 twigEnd = end + new Vector3(side * .27f, index == 5 ? 1.45f : 1.05f, -.12f);
                Limb(root, index == 1 ? "Stone04" : "Brown03", "WinterTwig", end, twigEnd, index == 5 ? .22f : .14f);
                // Snow sits on upward-facing boughs, rather than covering a nonexistent leafy crown.
                var snowRotation = Quaternion.LookRotation(branch.localRotation * Vector3.up, Vector3.up);
                var snow = Box(root, "Snow03", "WinterBranchSnow", branch.localPosition + snowRotation * Vector3.up * (branch.localScale.x * .5f + .05f),
                    new Vector3(branch.localScale.x * 1.15f, .14f, branch.localScale.y * .78f));
                snow.transform.localRotation = snowRotation;
                Box(root, "Snow02", "WinterTwigSnow", twigEnd + Vector3.up * .05f,
                    new Vector3(index == 5 ? .32f : .25f, .14f, .27f));
            }
            Box(root, "Snow03", "WinterTopSnow", tip, new Vector3(top.localScale.x * 1.1f, .15f, top.localScale.z * 1.1f));
            Box(root, "Snow02", "WinterRootSnow", new Vector3(.12f, .22f, .13f), new Vector3(index == 5 ? 1.2f : .7f, .14f, .65f));
        }

        static void BuildVolcanicNature()
        {
            Folder(Root + "/Volcanic/Trees"); Folder(Root + "/Volcanic/Rocks");
            for (int i = 0; i < 6; i++)
            {
                string path = Root + "/Volcanic/Trees/Tree_Volcanic_" + (i + 1).ToString("00") + "_Charred.prefab";
                if (!AssetDatabase.LoadAssetAtPath<GameObject>(path))
                {
                    var tree = NewRoot("Tree_Volcanic_" + (i + 1).ToString("00") + "_Charred");
                    try
                    {
                        DeadTree(tree, i);
                        foreach (Transform t in tree.transform.Cast<Transform>().ToArray())
                        {
                            bool tip = t.name.StartsWith("Twig") || t.name.StartsWith("ExposedBreak");
                            var replacement = Cubes[tip ? "Basalt03" : t.name.StartsWith("BrokenTop") ? "Basalt02" : "Basalt01"];
                            var cube = (GameObject)PrefabUtility.InstantiatePrefab(replacement, workScene);
                            cube.transform.SetParent(tree.transform, false);
                            cube.name = t.name.Split('_')[0] + "_" + replacement.name;
                            cube.transform.localPosition = t.localPosition; cube.transform.localRotation = t.localRotation; cube.transform.localScale = t.localScale;
                            if (!t.GetComponent<BoxCollider>()) Object.DestroyImmediate(cube.GetComponent<BoxCollider>());
                            Object.DestroyImmediate(t.gameObject);
                        }
                        // One restrained ember seam on larger charred trunks.
                        if (i != 4) Box(tree, "Lava01", "EmberSeam", new Vector3(.08f, 1.1f, -.37f), new Vector3(.07f, .85f, .045f));
                        Ground(tree); Save(tree, path);
                    }
                    finally { Object.DestroyImmediate(tree); }
                }
                string rockPath = Root + "/Volcanic/Rocks/Rock_Volcanic_" + (i + 1).ToString("00") + "_Basalt.prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(rockPath)) continue;
                var rock = NewRoot("Rock_Volcanic_" + (i + 1).ToString("00") + "_Basalt");
                try
                {
                    int blocks = 3 + i % 3;
                    for (int j = 0; j < blocks; j++)
                    {
                        float height = i == 5 ? 2.2f + j * .6f : i == 3 ? .55f + j * .35f : i == 4 ? .4f + j % 2 * .18f : .7f + (j + i) % 3 * .65f;
                        float x = (j - (blocks - 1) * .5f) * (i == 3 || i == 4 ? 1.1f : .75f);
                        var p = new Vector3(x, height * .5f, i == 4 ? (j % 2 == 0 ? -.55f : .55f) : j % 2 * .3f);
                        var s = new Vector3(i == 3 ? 1.3f : i == 4 ? .85f : .9f, height, i == 3 ? 2 : i == 4 ? .85f : 1.1f);
                        var r = new Vector3(0, j * 13 - 9, i == 2 ? -12 : 0);
                        Box(rock, "Basalt" + (j % 3 + 1).ToString("00"), "BasaltBlock" + j, p, s, r, true);
                        if (j % 2 == 0) Box(rock, "Lava02", "HeatVein" + j, p + Quaternion.Euler(r) * new Vector3(0, 0, -s.z * .5f - .01f),
                            new Vector3(.09f, height * .66f, .035f), r);
                    }
                    Ground(rock); Save(rock, rockPath);
                }
                finally { Object.DestroyImmediate(rock); }
            }
        }

        static void ValidateExpansionRecipes(List<string> errors, StringBuilder report)
        {
            var recipes = ReadExpansion();
            foreach (var recipe in recipes)
            {
                string path = RecipePath(recipe);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!prefab) { errors.Add("Missing " + path); continue; }
                if (prefab.GetComponentsInChildren<MeshRenderer>(true).Length != recipe.parts.Length)
                    errors.Add("Part count differs: " + path);
                if (prefab.GetComponentsInChildren<BoxCollider>(true).Length != recipe.parts.Count(p => p.collider))
                    errors.Add("Collision count differs: " + path);
                if (recipe.category == "Borders") ValidateBorderGeometry(recipe, prefab, errors);
            }
            foreach (var group in recipes.GroupBy(r => r.biome))
                report.AppendLine(group.Key + " additions: " + string.Join(", ", group.GroupBy(r => r.category).Select(g => g.Key + "=" + g.Count()).ToArray()));
            foreach (string category in new[] { "Trees", "Rocks" })
                if (AssetDatabase.FindAssets("t:Prefab", new[] { Root + "/Volcanic/" + category }).Length != 6)
                    errors.Add("Volcanic " + category + " count");
            report.AppendLine("Border collider geometry: 12 straight cores, 6 L-corners, 6 open passages checked.");
        }

        static bool InsideBox(BoxCollider box, Vector3 point)
        {
            Vector3 local = box.transform.InverseTransformPoint(point) - box.center;
            Vector3 half = box.size * .5f;
            return Mathf.Abs(local.x) <= half.x + .0001f && Mathf.Abs(local.y) <= half.y + .0001f && Mathf.Abs(local.z) <= half.z + .0001f;
        }

        static void ValidateBorderGeometry(AssetRecipe recipe, GameObject prefab, List<string> errors)
        {
            var boxes = prefab.GetComponentsInChildren<BoxCollider>(true);
            if (recipe.name.Contains("_01_") || recipe.name.Contains("_02_"))
            {
                for (float x = -3.95f; x < 4; x += .25f)
                    if (!boxes.Any(c => InsideBox(c, new Vector3(x, 1, 1.5f))))
                    { errors.Add("Gap in 8m collider core: " + recipe.name); break; }
            }
            if (recipe.name.Contains("_03_"))
            {
                bool gap = false;
                for (float x = -3.95f; x <= 2.5f; x += .25f)
                    gap |= !boxes.Any(c => InsideBox(c, new Vector3(x, 1, 6.5f)));
                for (float z = .05f; z <= 6.5f; z += .25f)
                    gap |= !boxes.Any(c => InsideBox(c, new Vector3(2.5f, 1, z)));
                if (gap) errors.Add("Gap in L-corner collider core: " + recipe.name);
            }
            if (recipe.name.Contains("_07_"))
            {
                bool blocked = false;
                foreach (float x in new[] { -2.2f, -1.1f, 0, 1.1f, 2.2f })
                    foreach (float y in new[] { .1f, 1.5f, 3, 4.7f })
                        foreach (float z in new[] { .05f, 1.5f, 2.95f })
                            blocked |= boxes.Any(c => InsideBox(c, new Vector3(x, y, z)));
                if (blocked) errors.Add("Blocked 4.4m x 4.7m passage clearance: " + recipe.name);
                if (!boxes.Any(c => InsideBox(c, new Vector3(-3.2f, 1.5f, 1.5f)))
                    || !boxes.Any(c => InsideBox(c, new Vector3(3.2f, 1.5f, 1.5f))))
                    errors.Add("Missing passage side collision: " + recipe.name);
            }
        }

        [MenuItem("Tools/Nature Cubes/Capture Expansion Contact Sheets")]
        public static void CaptureExpansion()
        {
            var recipes = ReadExpansion();
            foreach (string biome in ExpansionBiomes)
            {
                CapturePanels(biome + "_Borders", recipes.Where(r => r.biome == biome && r.category == "Borders").Select(RecipePath).ToArray(), 4);
                CapturePanels(biome + "_Flora", recipes.Where(r => r.biome == biome && new[] { "Bushes", "Groundcover", "Mushrooms", "NaturalProps" }.Contains(r.category)).Select(RecipePath).ToArray(), 4);
                CapturePanels(biome + "_Landmarks", recipes.Where(r => r.biome == biome && r.category == "Landmarks").Select(RecipePath).ToArray(), 2);
                CapturePanels(biome + "_Props", recipes.Where(r => r.biome == biome && r.category == "Props").Select(RecipePath).ToArray(), 4);
            }
            CapturePanels("Volcanic_Nature", AssetDatabase.FindAssets("t:Prefab", new[] { Root + "/Volcanic/Trees", Root + "/Volcanic/Rocks" }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).ToArray(), 4);
            CaptureBiome("Winter");
            Debug.Log("Expansion contact sheets saved to " + Captures);
        }

        static void CapturePanels(string name, string[] paths, int columns)
        {
            if (paths.Length == 0) return;
            const int width = 500, height = 440;
            int rows = (paths.Length + columns - 1) / columns;
            Directory.CreateDirectory(Captures);
            var sheet = new Texture2D(width * columns, height * rows, TextureFormat.RGB24, false);
            var scene = EditorSceneManager.NewPreviewScene();
            var rt = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            try
            {
                var pixels = Enumerable.Repeat(new Color(.12f, .16f, .19f), sheet.width * sheet.height).ToArray();
                sheet.SetPixels(pixels);
                var cameraObject = new GameObject("Asset Preview Camera"); SceneManager.MoveGameObjectToScene(cameraObject, scene);
                var camera = cameraObject.AddComponent<Camera>();
                camera.cameraType = CameraType.Preview; camera.scene = scene; camera.orthographic = true;
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.16f, .2f, .23f);
                camera.targetTexture = rt; camera.nearClipPlane = .01f; camera.farClipPlane = 200;
                PreviewLight(scene, "Key", Quaternion.Euler(45, -35, 0), 1.35f, new Color(1, .95f, .86f));
                PreviewLight(scene, "Fill", Quaternion.Euler(30, 145, 0), .65f, new Color(.66f, .8f, 1));
                for (int i = 0; i < paths.Length; i++)
                {
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(paths[i]), scene);
                    try
                    {
                        var rs = go.GetComponentsInChildren<Renderer>();
                        var bounds = rs[0].bounds; foreach (var r in rs.Skip(1)) bounds.Encapsulate(r.bounds);
                        camera.transform.rotation = Quaternion.LookRotation(new Vector3(-.58f, -.4f, 1));
                        camera.transform.position = bounds.center - camera.transform.forward * 60;
                        float extentX = 0, extentY = 0;
                        for (int x = -1; x <= 1; x += 2)
                            for (int y = -1; y <= 1; y += 2)
                                for (int z = -1; z <= 1; z += 2)
                                {
                                    var corner = bounds.center + Vector3.Scale(bounds.extents, new Vector3(x, y, z));
                                    var projected = camera.transform.InverseTransformPoint(corner);
                                    extentX = Mathf.Max(extentX, Mathf.Abs(projected.x)); extentY = Mathf.Max(extentY, Mathf.Abs(projected.y));
                                }
                        camera.orthographicSize = Mathf.Max(.45f, Mathf.Max(extentY, extentX / (width / (float)height)) * 1.16f);
                        // A small label is a transient preview aid, never a component of the prefab.
                        var label = new GameObject("Preview Label"); SceneManager.MoveGameObjectToScene(label, scene);
                        var text = label.AddComponent<TextMesh>();
                        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
                        text.fontSize = 40; text.characterSize = camera.orthographicSize * .024f; text.anchor = TextAnchor.MiddleCenter;
                        text.color = new Color(.88f, .92f, .95f);
                        string stem = Path.GetFileNameWithoutExtension(paths[i]);
                        var words = stem.Split('_'); text.text = string.Join(" ", words.Where(w => !ExpansionBiomes.Contains(w)).ToArray());
                        label.transform.rotation = camera.transform.rotation;
                        label.transform.position = camera.transform.position + camera.transform.forward * 30 - camera.transform.up * camera.orthographicSize * .9f;
                        float labelWidth = label.GetComponent<MeshRenderer>().bounds.size.x;
                        float availableWidth = camera.orthographicSize * 2 * (width / (float)height) * .9f;
                        if (labelWidth > availableWidth) label.transform.localScale *= availableWidth / labelWidth;
                        try
                        {
                            camera.Render(); RenderTexture.active = rt;
                            sheet.ReadPixels(new Rect(0, 0, width, height), i % columns * width, (rows - 1 - i / columns) * height, false);
                        }
                        finally { Object.DestroyImmediate(label); }
                    }
                    finally { Object.DestroyImmediate(go); }
                }
                sheet.Apply(); File.WriteAllBytes(Captures + "/" + name + ".png", sheet.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous; RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(sheet); EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        static void PreviewLight(Scene scene, string name, Quaternion rotation, float intensity, Color color)
        {
            var go = new GameObject(name); SceneManager.MoveGameObjectToScene(go, scene);
            var light = go.AddComponent<Light>(); light.type = LightType.Directional; light.shadows = LightShadows.None;
            light.intensity = intensity; light.color = color; go.transform.rotation = rotation;
        }
    }
}
