using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    // Editor-only authoring. All scenery is saved as ordinary editable prefab objects.
    public static class PlayerBaseBiomePensAuthoring
    {
        const string CollectionPath = "PrismHub_Compact_80x64/CompactPrism_Hub_Layout/CompactPersonalTrainingCollection";
        const string PrefabRoot = "Assets/Prefabs/Hub/BiomePens";
        const string PaletteRoot = "Assets/Prefabs/Hub/PrismCarnival";
        const string FontRoot = "Assets/Prefabs/Hub/StarlightGarden/Fonts";
        const string PenGroup = "BiomePens_4x2";
        const float HalfWidth = 2.8f;
        const float HalfDepth = 5.8f;
        static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();
        static Material surface;
        static Material lettering;
        static Font font;

        readonly struct PenSpec
        {
            public readonly string Id, Title, Ground, Edge, Fence, Cap;
            public PenSpec(string id, string title, string ground, string edge, string fence, string cap)
            { Id = id; Title = title; Ground = ground; Edge = edge; Fence = fence; Cap = cap; }
        }

        static readonly PenSpec[] Specs =
        {
            new PenSpec("Forest", "ЛЕС", "Leaf", "DarkGreen", "Wood", "Leaf"),
            new PenSpec("Conifer", "ХВОЙНЫЙ ЛЕС", "DarkGreen", "Teal", "Brown", "Mint"),
            new PenSpec("Autumn", "ОСЕНЬ", "Tan", "Brown", "Wood", "Orange"),
            new PenSpec("Winter", "ЗИМА", "White", "Ice", "Slate", "Ice"),
            new PenSpec("Dead", "МЁРТВЫЙ ЛЕС", "Stone", "Slate", "Brown", "Stone"),
            new PenSpec("Volcanic", "ВУЛКАН", "Slate", "Ink", "Ink", "Orange"),
            new PenSpec("Desert", "ПУСТЫНЯ", "Tan", "Brown", "Wood", "Gold"),
            new PenSpec("Crystal", "КРИСТАЛЛЫ", "Lavender", "Violet", "DarkBlue", "Cyan")
        };

        [MenuItem("Tools/Forest Compact Hub/Player Base/Create Eight Biome Pens")]
        public static void Apply()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
                || scene.path != ForestCompactHubBuilder.ForestScene || scene.isDirty)
                throw new InvalidOperationException("Open the saved ForestTest scene in Edit Mode first.");
            var collectionObject = GameObject.Find(CollectionPath);
            if (!collectionObject) throw new InvalidOperationException("The inspected player collection is missing.");
            var collection = collectionObject.transform;
            if (collection.Find(PenGroup))
                throw new InvalidOperationException("Biome pens already exist; preserve their manual edits.");
            foreach (var spec in Specs)
                if (File.Exists(PrefabRoot + "/Pen_" + spec.Id + ".prefab"))
                    throw new InvalidOperationException("An authored pen prefab already exists; do not overwrite it.");
            PreparePalette();
            EnsureFolder(PrefabRoot);
            // Keep an exact scene copy outside Assets without changing the open scene.
            Directory.CreateDirectory("Library/BrainrotPens");
            string backup = "Library/BrainrotPens/ForestTest.BeforePens.unity";
            if (!File.Exists(backup)) File.Copy(scene.path, backup);

            foreach (var spec in Specs) CreatePrefab(spec);
            Undo.IncrementCurrentGroup();
            int undo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Replace player collection displays with eight biome pens");
            try
            {
                foreach (Transform child in collection)
                {
                    bool oldSlot = child.name.StartsWith("ProjectionSlot_", StringComparison.Ordinal)
                        || child.name.StartsWith("ExpansionSlot_", StringComparison.Ordinal);
                    bool oldSign = child.name == "Training collection title" || child.name == "Training rule identity"
                        || child.name == "Expansion banner" || child.name == "Expansion title";
                    if (!oldSlot && !oldSign) continue;
                    Undo.RecordObject(child.gameObject, "Preserve previous collection scenery inactive");
                    child.gameObject.SetActive(false);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(child.gameObject);
                }
                var group = Group(collection, PenGroup);
                Undo.RegisterCreatedObjectUndo(group.gameObject, "Author biome pen layout");
                for (int row = 0; row < 2; row++)
                for (int col = 0; col < 4; col++)
                {
                    int i = row * 4 + col;
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabRoot + "/Pen_" + Specs[i].Id + ".prefab");
                    var pen = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
                    pen.name = "Pen_" + (i + 1).ToString("00") + "_" + Specs[i].Id;
                    pen.transform.localPosition = new Vector3(-10.5f + col * 7, 0, row == 0 ? 6.5f : 24);
                }
                Label(group, "Player base entrance title", "БАЗА ИГРОКА", new Vector3(0, 5.45f, -2.81f), .62f);
                Label(group, "Biome pen entrance subtitle", "ЗАГОНЫ БИОМОВ", new Vector3(0, 4.91f, -2.81f), .25f);
                Physics.SyncTransforms();
                EditorSceneManager.MarkSceneDirty(scene);
                Selection.activeGameObject = group.gameObject;
                Undo.CollapseUndoOperations(undo);
                Debug.Log("Eight empty biome pens authored in the player base. Previous displays preserved inactive. Review before saving.");
            }
            catch { Undo.RevertAllDownToGroup(undo); throw; }
        }

        static void PreparePalette()
        {
            surface = AssetDatabase.LoadAssetAtPath<Material>(WorldPaletteMigration.BaseMaterialPath);
            font = AssetDatabase.LoadAssetAtPath<Font>(FontRoot + "/HubSigns_RobotoMedium.ttf");
            lettering = AssetDatabase.LoadAssetAtPath<Material>(FontRoot + "/HubSigns_Depth.mat");
            if (!surface || !font || !lettering) throw new InvalidOperationException("Existing hub palette or sign font is missing.");
            Meshes.Clear();
            foreach (string color in new[] { "Leaf", "DarkGreen", "Wood", "Brown", "Tan", "Orange", "Gold", "White",
                "Ice", "Slate", "Stone", "Ink", "Mint", "Teal", "DarkBlue", "Clay", "Emerald", "Red", "Lavender", "Violet", "Cyan" })
            {
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(PaletteRoot + "/Meshes/Cube_" + color + "_0.00_Stud.asset");
                if (!mesh && color == "DarkGreen")
                {
                    // This swatch exists in the shared atlas but has no saved cube yet.
                    EnsureFolder(PrefabRoot);
                    string path = PrefabRoot + "/Cube_DarkGreen.asset";
                    mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if (!mesh)
                    {
                        var source = AssetDatabase.LoadAssetAtPath<Mesh>(PaletteRoot + "/Meshes/Cube_Leaf_0.00_Stud.asset");
                        if (!source) throw new InvalidOperationException("Missing shared cube geometry.");
                        mesh = Object.Instantiate(source);
                        mesh.name = "PenCube_DarkGreen";
                        mesh.uv = Enumerable.Repeat(WorldPaletteMigration.ResolveUV("Hub", "DarkGreen",
                            new Vector2(2.5f / 8, 3.5f / 4)), mesh.vertexCount).ToArray();
                        AssetDatabase.CreateAsset(mesh, path);
                    }
                }
                if (!mesh) throw new InvalidOperationException("Missing shared palette mesh: " + color);
                Meshes.Add(color, mesh);
            }
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            EnsureFolder(path.Substring(0, path.LastIndexOf('/')));
            AssetDatabase.CreateFolder(path.Substring(0, path.LastIndexOf('/')), Path.GetFileName(path));
        }

        static Transform Group(Transform parent, string name)
        {
            var result = new GameObject(name) { layer = 10 }.transform;
            if (parent) result.SetParent(parent, false);
            return result;
        }

        static GameObject Block(Transform parent, string name, string color, Vector3 at, Vector3 scale, bool solid = false)
        {
            var t = Group(parent, name);
            t.localPosition = at;
            t.localScale = scale;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = Meshes[color];
            var renderer = t.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = surface;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            if (solid) t.gameObject.AddComponent<BoxCollider>();
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
            return t.gameObject;
        }

        static void WorldSwatch(GameObject block, string swatch)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Base/BiomePalette/" + swatch + ".prefab");
            if (!source) throw new InvalidOperationException("Missing biome swatch: " + swatch);
            block.GetComponent<MeshFilter>().sharedMesh = source.GetComponent<MeshFilter>().sharedMesh;
            block.GetComponent<MeshRenderer>().sharedMaterial = source.GetComponent<MeshRenderer>().sharedMaterial;
        }

        static void Label(Transform parent, string name, string text, Vector3 at, float size)
        {
            var t = Group(parent, name);
            t.localPosition = at;
            var label = t.gameObject.AddComponent<TextMesh>();
            label.font = font;
            label.fontSize = 0;
            label.characterSize = size / 9.6f;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.text = text;
            label.color = Color.white;
            var renderer = label.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = lettering;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        static void CreatePrefab(PenSpec spec)
        {
            var root = Group(null, "Pen_" + spec.Id);
            try
            {
                var floor = Group(root, "Ground");
                Block(floor, "Low square foundation", spec.Edge, new Vector3(0, .06f, 0), new Vector3(HalfWidth * 2, .12f, HalfDepth * 2), true);
                var ground = Block(floor, "Biome ground", spec.Ground, new Vector3(0, .15f, 0), new Vector3(5.22f, .06f, 11.22f), true);
                if (spec.Id == "Forest") WorldSwatch(ground, "Meadow01");
                else if (spec.Id == "Conifer") WorldSwatch(ground, "PineGround");
                Fence(root, spec);
                var scenery = Group(root, "Simple biome shapes - keep centre empty");
                Dress(scenery, spec.Id);
                // Ordinary empty transforms, reserved for future authoring; no placement behaviour.
                var centre = Group(root, "FutureOccupantAnchor"); centre.localPosition = new Vector3(0, .18f, 0);
                var entrance = Group(root, "EntranceAnchor"); entrance.localPosition = new Vector3(0, .18f, -5.1f);
                PrefabUtility.SaveAsPrefabAsset(root.gameObject, PrefabRoot + "/Pen_" + spec.Id + ".prefab");
            }
            finally { Object.DestroyImmediate(root.gameObject); }
        }

        static void Fence(Transform root, PenSpec spec)
        {
            var fence = Group(root, "Low cube fence - open entrance 2.1m");
            foreach (float x in new[] { -2.6f, 2.6f })
            foreach (float z in new[] { -5.6f, 5.6f }) Post(fence, spec, x, z);
            foreach (float x in new[] { -1.25f, 1.25f }) Post(fence, spec, x, -5.6f);
            foreach (float y in new[] { .52f, .94f })
            {
                foreach (float x in new[] { -2.6f, 2.6f })
                    Block(fence, "Side rail", spec.Fence, new Vector3(x, y, 0), new Vector3(.16f, .18f, 11.2f), true);
                Block(fence, "Rear rail", spec.Fence, new Vector3(0, y, 5.6f), new Vector3(5.2f, .18f, .16f), true);
                foreach (float x in new[] { -1.925f, 1.925f })
                    Block(fence, "Split entrance rail", spec.Fence, new Vector3(x, y, -5.6f), new Vector3(1.35f, .18f, .16f), true);
            }
            Block(fence, "Small biome name plate", spec.Edge, new Vector3(0, 1.04f, 5.52f), new Vector3(3.9f, .6f, .16f));
            Label(fence, "Biome name", spec.Title, new Vector3(0, 1.06f, 5.425f), .28f);
            Block(fence, "Flat entry stepping stone", spec.Cap, new Vector3(0, .155f, -4.95f), new Vector3(1.65f, .05f, .8f));
        }

        static void Post(Transform parent, PenSpec spec, float x, float z)
        {
            Block(parent, "Square fence post", spec.Fence, new Vector3(x, .72f, z), new Vector3(.4f, 1.08f, .4f), true);
            Block(parent, "Biome colour post cap", spec.Cap, new Vector3(x, 1.3f, z), new Vector3(.46f, .12f, .46f));
        }

        static void Tree(Transform parent, float x, float z, string trunk, string leaves, string top, float scale = 1, bool summer = false)
        {
            var tree = Group(parent, "Block tree");
            tree.localPosition = new Vector3(x, .18f, z);
            tree.localScale = Vector3.one * scale;
            Block(tree, "Square trunk", trunk, new Vector3(0, .95f, 0), new Vector3(.36f, 1.9f, .36f), true);
            var canopy = Block(tree, "Large cube canopy", leaves, new Vector3(0, 2.05f, 0), new Vector3(1.65f, 1.1f, 1.65f));
            var crown = Block(tree, "Top cube canopy", top, new Vector3(.12f, 2.78f, .08f), new Vector3(1.1f, .4f, 1.1f));
            if (summer) { WorldSwatch(canopy, "Canopy03"); WorldSwatch(crown, "Canopy04"); }
        }

        static void Pine(Transform parent, float x, float z, bool snow, float scale = 1)
        {
            var tree = Group(parent, "Stepped cubic conifer");
            tree.localPosition = new Vector3(x, .18f, z);
            tree.localScale = Vector3.one * scale;
            Block(tree, "Pine trunk", "Brown", new Vector3(0, .7f, 0), new Vector3(.35f, 1.4f, .35f), true);
            for (int tier = 0; tier < 3; tier++)
            {
                float width = 1.75f - tier * .45f;
                var foliage = Block(tree, "Square foliage tier", snow ? "Ice" : "DarkGreen", new Vector3(0, 1.25f + tier * .68f, 0), new Vector3(width, .72f, width));
                WorldSwatch(foliage, (snow ? "Fir" : "Pine") + (tier + 2).ToString("00"));
                if (snow) Block(tree, "Flat snow cap", "White", new Vector3(0, 1.64f + tier * .68f, 0), new Vector3(width + .05f, .12f, width + .05f));
            }
        }

        static void Rock(Transform parent, string color, Vector3 at, Vector3 size)
        { Block(parent, "Cuboid terrain accent", color, at, size); }

        static void Crystal(Transform parent, float x, float z, float scale)
        {
            var cluster = Group(parent, "Cubic crystal cluster");
            cluster.localPosition = new Vector3(x, .18f, z);
            cluster.localScale = Vector3.one * scale;
            Block(cluster, "Violet crystal base", "Violet", new Vector3(0, .18f, 0), new Vector3(1.25f, .36f, 1.2f));
            Block(cluster, "Tall cyan crystal", "Cyan", new Vector3(-.15f, 1.4f, .15f), new Vector3(.6f, 2.1f, .65f));
            Block(cluster, "Pale crystal tip", "Ice", new Vector3(-.15f, 2.55f, .15f), new Vector3(.45f, .2f, .5f));
            Block(cluster, "Short violet crystal", "Violet", new Vector3(.43f, .8f, -.25f), new Vector3(.44f, .95f, .48f));
            Block(cluster, "Short crystal tip", "Ice", new Vector3(.43f, 1.34f, -.25f), new Vector3(.32f, .14f, .35f));
        }

        static void Dress(Transform parent, string biome)
        {
            switch (biome)
            {
                case "Forest":
                    Tree(parent, -1.55f, 3.9f, "Wood", "Emerald", "Leaf", summer: true);
                    Tree(parent, 1.65f, 4.3f, "Wood", "Leaf", "Mint", .73f, true);
                    Rock(parent, "Stone", new Vector3(-1.9f, .45f, -3.7f), new Vector3(.8f, .55f, .9f));
                    break;
                case "Conifer":
                    Pine(parent, -1.5f, 4, false);
                    Pine(parent, 1.6f, 4.4f, false, .76f);
                    Rock(parent, "Stone", new Vector3(1.8f, .43f, -3.8f), new Vector3(.8f, .5f, .9f));
                    break;
                case "Autumn":
                    Tree(parent, -1.55f, 4, "Brown", "Orange", "Gold");
                    Tree(parent, 1.7f, 4.4f, "Brown", "Clay", "Orange", .73f);
                    Rock(parent, "Orange", new Vector3(-1.8f, .22f, -3.5f), new Vector3(.8f, .08f, 1.1f));
                    Rock(parent, "Gold", new Vector3(1.85f, .22f, 2), new Vector3(.6f, .08f, 1));
                    break;
                case "Winter":
                    Pine(parent, -1.5f, 4, true);
                    Rock(parent, "Ice", new Vector3(1.7f, .57f, 4.1f), new Vector3(1.1f, .78f, 1.25f));
                    Rock(parent, "White", new Vector3(1.7f, 1.01f, 4.1f), new Vector3(1.18f, .12f, 1.33f));
                    Rock(parent, "Ice", new Vector3(-1.8f, .35f, -3.7f), new Vector3(.7f, .35f, 1));
                    break;
                case "Dead":
                    var dead = Group(parent, "Bare cubic tree"); dead.localPosition = new Vector3(-1.5f, .18f, 4);
                    Block(dead, "Bare trunk", "Brown", new Vector3(0, 1.35f, 0), new Vector3(.48f, 2.7f, .48f), true);
                    Block(dead, "Square left branch", "Brown", new Vector3(-.42f, 1.8f, 0), new Vector3(.7f, .27f, .27f));
                    Block(dead, "Square right branch", "Brown", new Vector3(.4f, 2.22f, 0), new Vector3(.7f, .27f, .27f));
                    Block(dead, "Broken branch tip", "Brown", new Vector3(-.72f, 2.05f, 0), new Vector3(.25f, .6f, .25f));
                    Rock(parent, "Slate", new Vector3(1.7f, .6f, 4), new Vector3(.9f, .84f, 1.1f));
                    Rock(parent, "Brown", new Vector3(1.7f, .38f, -3.8f), new Vector3(.65f, .4f, .65f));
                    break;
                case "Volcanic":
                    Rock(parent, "Ink", new Vector3(-1.4f, .65f, 4.15f), new Vector3(1.35f, .94f, 1.55f));
                    Rock(parent, "Ink", new Vector3(-1.4f, 1.46f, 4.15f), new Vector3(.9f, .68f, 1.05f));
                    Rock(parent, "Orange", new Vector3(-1.4f, 1.82f, 4.15f), new Vector3(.65f, .08f, .7f));
                    Rock(parent, "Ink", new Vector3(1.7f, .56f, 4.35f), new Vector3(.85f, .76f, 1));
                    Rock(parent, "Orange", new Vector3(1.8f, .218f, 2.9f), new Vector3(.35f, .075f, 2.7f));
                    Rock(parent, "Red", new Vector3(1.3f, .216f, 2), new Vector3(1.25f, .07f, .3f));
                    Rock(parent, "Orange", new Vector3(-1.9f, .218f, -3.6f), new Vector3(.42f, .075f, 1.7f));
                    break;
                case "Desert":
                    var cactus = Group(parent, "Simple cubic cactus");
                    cactus.localPosition = new Vector3(-1.55f, .18f, 4.1f);
                    Block(cactus, "Cactus upright", "DarkGreen", new Vector3(0, 1.2f, 0), new Vector3(.5f, 2.4f, .5f), true);
                    Block(cactus, "Cactus left arm", "DarkGreen", new Vector3(-.43f, 1.2f, 0), new Vector3(.75f, .35f, .35f));
                    Block(cactus, "Cactus left tip", "Leaf", new Vector3(-.7f, 1.58f, 0), new Vector3(.35f, .8f, .35f));
                    Block(cactus, "Cactus right arm", "DarkGreen", new Vector3(.4f, 1.65f, 0), new Vector3(.65f, .35f, .35f));
                    Block(cactus, "Cactus right tip", "Leaf", new Vector3(.65f, 1.93f, 0), new Vector3(.35f, .55f, .35f));
                    Rock(parent, "Gold", new Vector3(1.55f, .46f, 4.1f), new Vector3(1.3f, .56f, 1.4f));
                    Rock(parent, "Tan", new Vector3(1.55f, .99f, 4.1f), new Vector3(.85f, .5f, .95f));
                    Rock(parent, "Gold", new Vector3(-1.9f, .3f, -3.8f), new Vector3(.65f, .24f, .8f));
                    break;
                case "Crystal":
                    Crystal(parent, -1.55f, 4.1f, 1);
                    Crystal(parent, 1.65f, 4.3f, .68f);
                    Rock(parent, "Cyan", new Vector3(1.9f, .4f, -3.7f), new Vector3(.55f, .44f, .65f));
                    break;
            }
        }
    }
}
