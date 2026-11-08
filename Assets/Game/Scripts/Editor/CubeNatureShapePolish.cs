using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SoloLeveling.Combat.Editor
{
    /// <summary>
    /// Targeted, editor-only silhouette pass for the authored CubeBiomes library.
    /// Existing objects, nested palette prefabs, meshes, materials and colliders survive.
    /// All targets are absolute, so a second Apply does not compound the first pass.
    /// Run only while holding exclusive Editor ownership, after backing up the library.
    /// </summary>
    public static class CubeNatureShapePolish
    {
        const string Root = "Assets/Prefabs/Nature/CubeBiomes";
        const string FloraRecipes = "Assets/Game/Scripts/Editor/CubeBiomeFloraRecipes.json";
        static readonly string[] Biomes = { "Forest", "Conifer", "Autumn", "Winter", "Dead", "Volcanic" };
        static readonly float[] BroadHeights = { 7.1f, 8.2f, 7.6f, 6.5f, 4.9f, 8.8f };
        static readonly float[] FirHeights = { 8.1f, 10.3f, 8.4f, 7.5f, 4.8f, 10f };
        static readonly float[] DeadHeights = { 7.3f, 8f, 4.4f, 6.5f, 4.8f, 8.3f };

        // Each row is a distinct existing tree topology: oak, birch, forked, leaning,
        // young and old grove. Units are fractions of the original authored height.
        static readonly Vector3[][] CrownCenters =
        {
            new[] { V(-.23f,.65f,.01f), V(.20f,.69f,-.03f), V(-.055f,.79f,.02f), V(.025f,.67f,.20f), V(-.09f,.66f,-.19f), V(.06f,.865f,.01f) },
            new[] { V(-.13f,.66f,0), V(.14f,.75f,.02f), V(-.065f,.84f,.025f), V(.035f,.925f,0), V(.025f,.745f,-.14f) },
            new[] { V(-.255f,.665f,.01f), V(-.20f,.81f,.025f), V(.24f,.65f,-.015f), V(.19f,.79f,-.025f), V(-.13f,.70f,.19f), V(.10f,.71f,-.17f) },
            new[] { V(-.16f,.635f,0), V(.15f,.71f,.025f), V(.28f,.79f,.01f), V(.035f,.825f,-.06f), V(.11f,.68f,.20f) },
            new[] { V(-.13f,.74f,.01f), V(.14f,.78f,.025f), V(.005f,.895f,0), V(.02f,.77f,-.15f) },
            new[] { V(-.28f,.64f,.01f), V(.255f,.675f,-.04f), V(-.13f,.79f,.035f), V(.14f,.815f,0), V(-.005f,.665f,.25f), V(.04f,.69f,-.245f), V(-.045f,.88f,0) }
        };

        struct Pose
        {
            public Vector3 position, scale;
            public Quaternion rotation;
            public Pose(Transform t) { position = t.localPosition; scale = t.localScale; rotation = t.localRotation; }
            public bool Matches(Transform t)
            {
                return (position - t.localPosition).sqrMagnitude < .00000001f
                    && (scale - t.localScale).sqrMagnitude < .00000001f
                    && Mathf.Abs(Quaternion.Dot(rotation, t.localRotation)) > .9999999f;
            }
        }

        [MenuItem("Tools/Nature Cubes/Polish Existing Nature Shapes")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("Nature shape polish requires a ready Editor in Edit Mode.");
            int trees = 0, flora = 0, unchanged = 0;
            foreach (string biome in Biomes)
            {
                string folder = Root + "/" + biome + "/Trees";
                string[] paths = AssetDatabase.FindAssets("t:Prefab", new[] { folder })
                    .Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).ToArray();
                if (paths.Length != 6) throw new InvalidOperationException("Expected the six authored trees in " + folder);
                foreach (string path in paths)
                {
                    string[] words = Path.GetFileNameWithoutExtension(path).Split('_');
                    if (words.Length != 4 || words[0] != "Tree" || words[1] != biome
                        || !int.TryParse(words[2], out int number) || number < 1 || number > 6)
                        throw new InvalidOperationException("Unrecognized tree; refusing a generic transform pass: " + path);
                    int index = number - 1;
                    if (Edit(path, root => PolishTree(root, biome, index))) trees++; else unchanged++;
                }
            }
            var book = JsonUtility.FromJson<CubeBiomeLibraryBuilder.ExpansionBook>(File.ReadAllText(FloraRecipes));
            if (book == null || book.assets == null) throw new InvalidOperationException("Missing authored flora recipes.");
            foreach (var recipe in book.assets)
            {
                if (!Biomes.Contains(recipe.biome) || !NeedsFloraPolish(recipe)) continue;
                string path = Root + "/" + recipe.biome + "/" + recipe.category + "/" + recipe.name + ".prefab";
                if (Edit(path, root => PolishFlora(root, recipe))) flora++; else unchanged++;
            }
            Debug.Log($"Nature shape polish: {trees} trees and {flora} flora prefabs changed; {unchanged} already at target. "
                + "No cubes added or removed. Rocks, borders, landmarks, natural props, legacy prefabs, palette and scenes unchanged.");
        }

        static bool Edit(string path, Action<GameObject> polish)
        {
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(path)) throw new InvalidOperationException("Missing " + path);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (root.transform.localPosition != Vector3.zero || root.transform.localScale != Vector3.one
                    || Quaternion.Angle(root.transform.localRotation, Quaternion.identity) > .001f)
                    throw new InvalidOperationException("Unexpected prefab root transform: " + path);
                Transform[] children = root.transform.Cast<Transform>().ToArray();
                if (children.Length == 0 || children.Any(t => !t.GetComponent<MeshRenderer>() || t.childCount != 0))
                    throw new InvalidOperationException("Expected direct editable cube children: " + path);
                var before = children.ToDictionary(t => t, t => new Pose(t));
                var solids = root.GetComponentsInChildren<Collider>(true).ToDictionary(c => c, c => new Pose(c.transform));
                polish(root);
                // This pass intentionally keeps every collider transform exactly at its previous pose.
                // Tree boughs/crowns and the selected flora are decorative; routes need no new solids.
                if (solids.Any(pair => !pair.Value.Matches(pair.Key.transform)))
                    throw new InvalidOperationException("Polish would move solid geometry: " + path);
                if (children.All(t => before[t].Matches(t))) return false;
                foreach (Transform child in children)
                    if (!before[child].Matches(child) && PrefabUtility.IsPartOfPrefabInstance(child))
                        PrefabUtility.RecordPrefabInstancePropertyModifications(child);
                PrefabUtility.SaveAsPrefabAsset(root, path, out bool success);
                if (!success) throw new InvalidOperationException("Could not save " + path);
                return true;
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static void PolishTree(GameObject root, string biome, int i)
        {
            if (biome == "Dead" || biome == "Volcanic") { PolishBare(root, i); return; }
            if (biome == "Winter" && i % 2 != 0) { PolishWinterTwigs(root, i); return; }
            if (biome == "Conifer" || biome == "Winter") { PolishFir(root, i, biome == "Winter"); return; }
            PolishBroadleaf(root, i);
        }

        static void PolishBroadleaf(GameObject root, int i)
        {
            float h = BroadHeights[i];
            float lean = i == 3 ? 1.2f : i == 2 ? -.22f : .12f;
            float offset = Find(root, "Trunk").localPosition.y - h * .26f;
            float width = i == 1 ? .29f : i == 4 ? .35f : i == 5 ? .43f : .405f;
            Vector3[] centers = CrownCenters[i];
            for (int j = 0; j < centers.Length; j++)
            {
                Transform crown = Find(root, "Crown" + (j + 1));
                bool cap = j == centers.Length - 1 && i != 2 && i != 4;
                float lobeWidth = width * (cap ? .74f : j == 2 || j == 3 ? .93f : 1f);
                float thickness = i == 1 ? .205f : cap ? .155f : .205f;
                Vector3 size = V(h * lobeWidth, h * thickness, h * lobeWidth * (j % 2 == 0 ? .91f : .96f));
                Quaternion rotation = Quaternion.Euler(j % 2 == 0 ? -1.5f : 2f, j * 17 + i * 11, j % 3 == 0 ? -2 : 1.5f);
                Vector3 position = centers[j] * h + V(lean, offset, 0);
                // Scene broadleaf instances use wide XZ scales. Preserve headroom at all corners,
                // especially on the young tree, without changing any gameplay camera settings.
                position.y = Mathf.Max(position.y, 3.05f + VerticalHalfExtent(size, rotation));
                Set(crown, position, size, rotation);
            }
            float trunkWidth = Find(root, "Trunk").localScale.x;
            Limb(Find(root, "BoughLeft"), V(lean * .5f, h * .4f + offset, 0),
                Find(root, "Crown1").localPosition, trunkWidth * .51f);
            Limb(Find(root, "BoughRight"), V(lean * .55f, h * .45f + offset, 0),
                Find(root, "Crown" + (i == 2 ? 3 : 2)).localPosition, trunkWidth * .47f);
            if (i == 5)
                Limb(Find(root, "BoughBack"), V(0, h * .36f + offset, 0), Find(root, "Crown5").localPosition, trunkWidth * .54f);
        }

        static void PolishFir(GameObject root, int i, bool snow)
        {
            float h = FirHeights[i];
            float lean = i == 3 ? .95f : i == 5 ? -.35f : .04f;
            float offset = Find(root, "Trunk").localPosition.y - h * .27f;
            if (i == 2 || i == 5)
            {
                Vector3[] positions = { V(-.17f,.705f,-.065f), V(.17f,.75f,.02f), V(-.12f,.81f,.065f), V(.13f,.85f,-.06f), V(-.035f,.91f,0) };
                for (int j = 0; j < positions.Length; j++)
                {
                    float width = j == 4 ? .29f : j < 2 ? .405f : .36f;
                    Transform crown = Find(root, "PineCrown" + j);
                    Set(crown, positions[j] * h + V(lean, offset, 0), V(h * width, h * .15f, h * width * .84f),
                        Quaternion.Euler(0, 11 + j * 19, j % 2 == 0 ? -2 : 2));
                    if (snow) FitSnow(Find(root, "SnowPine" + j), crown);
                }
                float w = Find(root, "Trunk").localScale.x;
                Limb(Find(root, "PineBoughLeft"), V(lean * .52f, h * .57f + offset, 0), Find(root, "PineCrown0").localPosition, w * .48f);
                Limb(Find(root, "PineBoughRight"), V(lean * .6f, h * .62f + offset, 0), Find(root, "PineCrown1").localPosition, w * .46f);
                return;
            }
            int tiers = i == 4 ? 4 : 5;
            float spread = i == 1 ? .34f : i == 4 ? .45f : .515f;
            for (int j = 0; j < tiers; j++)
            {
                float t = j / (float)(tiers - 1);
                float width = h * spread * (1 - t * .77f);
                // Strong stepped outline: large skirt, closely joined intermediate tiers,
                // and a readable small tip. Wind-bent keeps its original directional lean.
                Vector3 position = V(lean * (.45f + t * .55f), h * (.38f + t * .55f) + offset, j == 1 ? h * .012f : 0);
                Transform tier = Find(root, "NeedleTier" + j);
                Set(tier, position, V(width, h * (i == 4 ? .20f : .172f), width * (j % 2 == 0 ? .94f : 1f)),
                    Quaternion.Euler(0, j % 2 == 0 ? 7 + i * 9 : 29 + i * 9, i == 3 ? -4 : 0));
                if (snow) FitSnow(Find(root, "SnowTier" + j), tier);
            }
        }

        static void PolishBare(GameObject root, int i)
        {
            float h = DeadHeights[i], width = Find(root, "Trunk").localScale.x;
            float lean = i == 3 ? 1.35f : i == 1 ? -.3f : .08f;
            float offset = Find(root, "Trunk").localPosition.y - h * .275f;
            int count = i == 2 ? 2 : i == 4 ? 3 : 4;
            for (int j = 0; j < count; j++)
            {
                float side = j % 2 == 0 ? -1 : 1;
                float y = h * (.43f + .115f * j);
                // Attach to the actual two-piece trunk centerline, including wind-bent trees.
                float x = y < h * .52f ? lean * .5f * y / (h * .55f)
                    : Mathf.Lerp(lean * .5f, lean, (y / h - .5f) / .5f);
                Vector3 start = V(x, y + offset, 0);
                Vector3 elbow = start + V(side * h * (.17f + .015f * i), h * .085f, (j % 3 - 1) * h * .105f);
                Vector3 tip = elbow + V(side * h * .055f, h * (i == 3 ? -.085f : .125f), .05f);
                Limb(Find(root, "Branch" + j), start, elbow, width * .48f);
                Limb(Find(root, "Twig" + j), elbow, tip, width * .29f);
            }
        }

        static void PolishWinterTwigs(GameObject root, int i)
        {
            Transform[] branches = Parts(root, "Bough");
            Transform[] twigs = Parts(root, "WinterTwig_");
            Transform[] snow = Parts(root, "WinterTwigSnow_");
            if (twigs.Length != branches.Length || snow.Length != branches.Length)
                throw new InvalidOperationException("Unexpected bare winter branch topology: " + root.name);
            Transform upper = Find(root, "UpperTrunk");
            Vector3 top = upper.localPosition + upper.localRotation * Vector3.up * upper.localScale.y * .5f;
            for (int j = 0; j < branches.Length; j++)
            {
                Transform b = branches[j];
                Vector3 end = b.localPosition + b.localRotation * Vector3.up * b.localScale.y * .5f;
                float side = end.x < top.x ? -1 : 1;
                Vector3 tip = end + V(side * .30f, i == 5 ? 1.2f : .85f, -.12f);
                Limb(twigs[j], end, tip, i == 5 ? .26f : .18f);
                Set(snow[j], tip + Vector3.up * .05f, V(i == 5 ? .32f : .25f, .14f, .27f), Quaternion.identity);
            }
        }

        static bool NeedsFloraPolish(CubeBiomeLibraryBuilder.AssetRecipe recipe)
        {
            // Bare winter/dead/volcanic shrubs already have clear exposed branching.
            // Rock solids and authored passages are deliberately outside this visual pass.
            return recipe.category == "Mushrooms"
                || recipe.category == "Groundcover" && recipe.parts.Any(p => p.name.StartsWith("FlowerStem", StringComparison.Ordinal))
                || recipe.category == "Bushes" && (recipe.biome == "Forest" || recipe.biome == "Autumn" || recipe.biome == "Conifer");
        }

        static void PolishFlora(GameObject root, CubeBiomeLibraryBuilder.AssetRecipe recipe)
        {
            if (root.GetComponentsInChildren<Collider>(true).Length != 0)
                throw new InvalidOperationException("Expected decorative flora without collision: " + root.name);
            var children = root.transform.Cast<Transform>().GroupBy(t => t.name)
                .ToDictionary(g => g.Key, g => new Queue<Transform>(g));
            // This existing hedge was manually reduced to its three leaf masses before the
            // polish pass. Keep that authored topology; do not resurrect recipe-only stems.
            var parts = recipe.name == "Bush_Forest_03_LowHedge" && root.transform.childCount == 3
                ? recipe.parts.Where(p => p.name == "Leaves").ToArray() : recipe.parts;
            if (root.transform.childCount != parts.Length)
                throw new InvalidOperationException("Authored flora part count changed: " + root.name);
            bool flowers = recipe.category == "Groundcover";
            bool bush = recipe.category == "Bushes";
            bool shelf = recipe.parts.Any(p => p.name == "DeadHost");
            float height = flowers ? (recipe.biome == "Winter" ? .8f : .66f)
                : bush ? (recipe.name.Contains("Sapling") ? .86f : .77f) : shelf ? .92f : .78f;
            float spread = bush ? (recipe.name.Contains("Hedge") ? 1f : 1.08f) : 1f;
            foreach (var part in parts)
            {
                string name = part.name + "_" + part.color;
                if (!children.TryGetValue(name, out Queue<Transform> matches) || matches.Count == 0)
                    throw new InvalidOperationException("Missing existing cube " + root.name + "/" + name);
                Transform t = matches.Dequeue();
                Vector3 p = V(part.p), s = V(part.s);
                Quaternion rotation = Quaternion.Euler(V(part.r));
                Vector3 factor = V(spread, height, spread);
                p = Vector3.Scale(p, factor);
                bool limb = part.name.Contains("Stem") || part.name.StartsWith("Branch", StringComparison.Ordinal)
                    || part.name == "Trunk" || part.name.StartsWith("Stalk", StringComparison.Ordinal);
                if (limb)
                {
                    // Fit both endpoints after flattening, retaining connected branch/stem joints.
                    Vector3 axis = Vector3.Scale(rotation * Vector3.up * s.y, factor);
                    rotation = Quaternion.FromToRotation(Vector3.up, axis);
                    s = V(s.x * (flowers ? 1.22f : 1.06f), axis.magnitude, s.z * (flowers ? 1.22f : 1.06f));
                }
                else s = Vector3.Scale(s, factor);
                // A little more petal/eye thickness keeps their top faces legible at gameplay distance.
                // Position receives the same affine compression, preserving the head assembly.
                if (flowers && (part.name.StartsWith("Petal", StringComparison.Ordinal) || part.name.StartsWith("FlowerEye", StringComparison.Ordinal)))
                    s.y = Mathf.Max(s.y, part.name.StartsWith("Petal", StringComparison.Ordinal) ? .065f : .075f);
                Set(t, p, s, rotation);
            }
            // The cap blocks were authored with a narrow air gap above the underside on some
            // variants. Seat caps and their spots as an assembly, without widening the whole prop.
            if (!bush && !flowers && !shelf)
            {
                if (recipe.parts.Any(p => p.name == "MainCap"))
                    SeatCap(root, "MainCap", "CapUnderside", "CapSpot");
                else
                    for (int i = 0; i < 2; i++) SeatCap(root, "TwinCap" + i, "LowerRim" + i, "TwinSpot" + i);
            }
            Ground(root);
        }

        static void SeatCap(GameObject root, string capName, string rimName, string spots)
        {
            Transform cap = Find(root, capName), rim = Find(root, rimName);
            float desiredBottom = rim.localPosition.y + rim.localScale.y * .5f - .012f;
            float shift = desiredBottom - (cap.localPosition.y - cap.localScale.y * .5f);
            cap.localPosition += Vector3.up * shift;
            foreach (Transform spot in Parts(root, spots)) spot.localPosition += Vector3.up * shift;
        }

        static void FitSnow(Transform snow, Transform support)
        {
            const float thickness = .17f;
            Set(snow, support.localPosition + support.localRotation * Vector3.up * (support.localScale.y * .5f + thickness * .5f - .025f),
                V(support.localScale.x * 1.015f, thickness, support.localScale.z * 1.015f), support.localRotation);
        }

        static void Ground(GameObject root)
        {
            float bottom = root.transform.Cast<Transform>()
                .Min(t => t.localPosition.y - VerticalHalfExtent(t.localScale, t.localRotation));
            foreach (Transform t in root.transform) t.localPosition -= Vector3.up * bottom;
        }

        static float VerticalHalfExtent(Vector3 size, Quaternion rotation)
        {
            return (Mathf.Abs((rotation * Vector3.right).y) * size.x
                + Mathf.Abs((rotation * Vector3.up).y) * size.y
                + Mathf.Abs((rotation * Vector3.forward).y) * size.z) * .5f;
        }

        static Transform Find(GameObject root, string part)
        {
            Transform[] found = Parts(root, part + "_");
            if (found.Length != 1) throw new InvalidOperationException($"Expected one {part} cube in {root.name}, found {found.Length}.");
            return found[0];
        }

        static Transform[] Parts(GameObject root, string prefix)
        {
            return root.transform.Cast<Transform>().Where(t => t.name.StartsWith(prefix, StringComparison.Ordinal)).ToArray();
        }

        static void Limb(Transform t, Vector3 start, Vector3 end, float width)
        {
            Set(t, (start + end) * .5f, V(width, Vector3.Distance(start, end) + .08f, width), Quaternion.FromToRotation(Vector3.up, end - start));
        }

        static void Set(Transform t, Vector3 p, Vector3 s, Quaternion r)
        {
            t.localPosition = p; t.localScale = s; t.localRotation = r;
        }

        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
        static Vector3 V(float[] a) { return V(a[0], a[1], a[2]); }
    }
}
