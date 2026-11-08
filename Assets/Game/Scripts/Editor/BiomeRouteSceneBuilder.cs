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
    // Explicit scene authoring: the saved world consists only of editable objects and prefab instances.
    public static partial class BiomeRouteSceneBuilder
    {
        public const string WorldName = "CubeBiomes_World";
        const string PlanPath = "Assets/Game/Scripts/Editor/BiomeRoutePlan.json";
        const string DressingPath = "Assets/Game/Scripts/Editor/BiomeRouteDressing.json";
        const string Library = "Assets/Prefabs/Nature/CubeBiomes";
        const string Palette = "Assets/Prefabs/Base/BiomePalette";
        const string Review = "Captures/BiomeRoute";
        static readonly Dictionary<string, GameObject> Prefabs = new Dictionary<string, GameObject>();
        static readonly Dictionary<string, Bounds> BoundsCache = new Dictionary<string, Bounds>();
        static readonly string[] Biomes = { "Forest", "Conifer", "Autumn", "Winter", "Dead", "Volcanic" };
        static Vector2[] spawnReservations;

        [Serializable] public class Plan
        {
            public string scene;
            public float startZ, zoneLength, width, groundY, trailWidth;
            public Zone[] zones;
        }
        [Serializable] public class Zone
        {
            public string biome;
            public int index;
            public float startZ, length;
            public float[][] path;
            public string floor, plot, soil, trail;
            public Plot[] plots;
            public Placement[] landmarks;
            public Branch[] branches;
        }
        [Serializable] public class Plot
        {
            public string name, color;
            public float[] p, size;
            public float height;
        }
        [Serializable] public class Branch { public string name; public float width; public float[][] points; }
        [Serializable] public class Placement
        {
            public string biome, category, prefab, name;
            public float[] p;
            public float scale = 1, yaw;
        }
        [Serializable] public class Dressing { public Placement[] placements; }

        static Plan ReadPlan()
        {
            var plan = Newtonsoft.Json.JsonConvert.DeserializeObject<Plan>(File.ReadAllText(PlanPath));
            if (plan == null || plan.zones == null || plan.zones.Length != 6 || plan.width != 112 || plan.zoneLength != 250)
                throw new InvalidOperationException("Expected six 250m zones, 112m wide.");
            for (int i = 0; i < 6; i++)
                if (plan.zones[i].biome != Biomes[i] || Mathf.Abs(plan.zones[i].startZ - (13 + 250 * i)) > .01f)
                    throw new InvalidOperationException("Unexpected biome order or extent.");
            return plan;
        }

        static Scene RequireScene()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Game/Scenes/ForestTest.unity" || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Use ForestTest in Edit Mode.");
            if (PrefabStageUtility.GetCurrentPrefabStage() != null)
                throw new InvalidOperationException("Close Prefab Mode before authoring the level.");
            return scene;
        }

        static Transform Group(Transform parent, string name)
        {
            var go = new GameObject(name);
            if (parent) go.transform.SetParent(parent, false);
            go.layer = 10;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go.transform;
        }

        static GameObject Get(string path)
        {
            GameObject prefab;
            if (!Prefabs.TryGetValue(path, out prefab))
            {
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!prefab) throw new InvalidOperationException("Missing prefab: " + path);
                Prefabs[path] = prefab;
            }
            return prefab;
        }

        static Bounds LocalBounds(string path)
        {
            Bounds bounds;
            if (BoundsCache.TryGetValue(path, out bounds)) return bounds;
            var rs = Get(path).GetComponentsInChildren<MeshRenderer>(true);
            bounds = rs[0].bounds;
            foreach (var r in rs.Skip(1)) bounds.Encapsulate(r.bounds);
            BoundsCache[path] = bounds;
            return bounds;
        }

        static GameObject Instance(string path, Transform parent, string name, Vector3 position, Vector3 scale, float yaw)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Get(path), parent);
            go.name = name;
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            go.transform.localScale = scale;
            PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
            return go;
        }

        static GameObject Cube(Transform parent, string name, string color, Vector3 center, Vector3 size, bool solid, float yaw = 0)
        {
            var go = Instance(Palette + "/" + color + ".prefab", parent, name, center, size, yaw);
            if (!solid) Object.DestroyImmediate(go.GetComponent<BoxCollider>());
            return go;
        }

        static Vector3 World(Zone zone, float[] p, float y = 0) { return new Vector3(p[0], y, zone.startZ + p[1]); }
        static Vector2 Point(float[] p) { return new Vector2(p[0], p[1]); }

        static float Distance(Vector2 point, float[][] line)
        {
            float best = float.MaxValue;
            for (int i = 1; i < line.Length; i++)
            {
                Vector2 a = Point(line[i - 1]), b = Point(line[i]), delta = b - a;
                float t = delta.sqrMagnitude < .0001f ? 0 : Mathf.Clamp01(Vector2.Dot(point - a, delta) / delta.sqrMagnitude);
                best = Mathf.Min(best, Vector2.Distance(point, a + delta * t));
            }
            return best;
        }

        static string Border(Zone zone, int number)
        {
            string prefix = "Border_" + zone.biome + "_" + number.ToString("00") + "_";
            string path = AssetDatabase.FindAssets("t:Prefab", new[] { Library + "/" + zone.biome + "/Borders" })
                .Select(AssetDatabase.GUIDToAssetPath).Single(p => Path.GetFileName(p).StartsWith(prefix));
            return path;
        }

        static Transform ZoneRoot(Transform world, Zone zone)
        {
            return world.Find((zone.index + 1).ToString("00") + "_" + zone.biome + "_250m");
        }

        [MenuItem("Tools/World Route/1 - Create Biome Blockout (requires backup)")]
        public static void CreateBlockout()
        {
            var scene = RequireScene();
            if (GameObject.Find(WorldName)) throw new InvalidOperationException("World already exists; edit its authored objects directly.");
            string backupRecord = Review + "/backup.txt";
            if (!File.Exists(backupRecord) || !File.Exists(File.ReadLines(backupRecord).First()))
                throw new InvalidOperationException("A verified scene backup is required first.");
            var plan = ReadPlan();
            var legacy = scene.GetRootGameObjects().Single(g => g.name == "Forest_Level");
            if (legacy.GetComponentsInChildren<MonoBehaviour>(true).Any(c => c != null))
                throw new InvalidOperationException("Legacy environment unexpectedly contains gameplay components.");
            legacy.SetActive(false);
            var ruler = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Cube" && g.transform.position.x < -70 && g.transform.localScale.z >= 160);
            if (ruler) ruler.SetActive(false);
            var world = Group(null, WorldName);
            foreach (var zone in plan.zones)
            {
                var root = Group(world, (zone.index + 1).ToString("00") + "_" + zone.biome + "_250m");
                var terrain = Group(root, "Terrain");
                var borders = Group(root, "Borders");
                var paths = Group(root, "Paths");
                Cube(terrain, zone.biome + " ground - 112 x 250m", zone.floor,
                    new Vector3(0, -1, zone.startZ + 125), new Vector3(112, 2, 250), true);
                // The walls meet at the edges of their 8m cores; no overlapped coplanar exterior faces.
                const int segments = 16;
                float segment = 250f / segments;
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < segments; i++)
                    {
                        int kind = i % 5 == 2 ? 1 : 2;
                        string prefab = Border(zone, kind);
                        float nativeHeight = LocalBounds(prefab).size.y;
                        float desiredHeight = (zone.biome == "Conifer" || zone.biome == "Volcanic" ? 19 : 15) + (i % 3) * 1.5f;
                        Instance(prefab, borders, (side < 0 ? "West" : "East") + " cliff " + (i + 1).ToString("00"),
                            new Vector3(side * 56, 0, zone.startZ + (i + .5f) * segment),
                            new Vector3(segment / 8, desiredHeight / nativeHeight, 1.6f), side < 0 ? 90 : -90);
                    }
                Gate(zone, borders);
                Trail(zone, paths, "Main trail", zone.path, plan.trailWidth);
                var route = Group(root, "Route_Markers");
                for (int i = 0; i < zone.path.Length; i++)
                    Group(route, "Main " + i.ToString("00")).position = World(zone, zone.path[i], .03f);
                Group(root, "Plots"); Group(root, "Landmarks"); Group(root, "Trees"); Group(root, "Rocks");
                Group(root, "Vegetation"); Group(root, "NaturalProps"); Group(root, "Details");
            }
            var last = plan.zones.Last();
            var end = ZoneRoot(world, last).Find("Borders");
            for (int i = 0; i < 7; i++)
                Instance(Border(last, 2), end, "Final caldera boundary " + i, new Vector3(-48 + i * 16, 0, 1513),
                    new Vector3(2, 1.8f, 1.6f), 0);
            Group(ZoneRoot(world, last).Find("Route_Markers"), "Route_End_Plaza").position = new Vector3(0, 0, last.startZ + 230);
            Physics.SyncTransforms();
            EditorSceneManager.MarkSceneDirty(scene);
            File.WriteAllText(Review + "/blockout.txt", "Six 250m biomes; Z13..1513; width112; original environment retained inactive.\n");
            Debug.Log("Biome route blockout created without saving the working scene.");
        }

        static void Gate(Zone zone, Transform parent)
        {
            string wall = Border(zone, 2), gate = Border(zone, 7);
            float desiredHeight = zone.biome == "Conifer" || zone.biome == "Volcanic" ? 19 : 16;
            float heightScale = desiredHeight / LocalBounds(wall).size.y;
            // 24m aperture between return walls. The 3x arch provides 13.8m clear walking width.
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 2; i++)
                    Instance(wall, parent, "Gateway shoulder " + side + " " + i,
                        new Vector3(side * (23 + i * 22), 0, zone.startZ), new Vector3(22f / 8, heightScale, 1.6f), 0);
            Instance(gate, parent, "Biome gateway - clear width 13.8m", new Vector3(0, 0, zone.startZ), new Vector3(3, 1.8f, 1.6f), 0);
        }

        static void Trail(Zone zone, Transform parent, string name, float[][] points, float width)
        {
            for (int i = 1; i < points.Length; i++)
            {
                Vector3 a = World(zone, points[i - 1]), b = World(zone, points[i]);
                Vector3 delta = b - a;
                var center = (a + b) * .5f + Vector3.up * .025f;
                float yaw = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
                Cube(parent, name + " " + i.ToString("00"), zone.trail, center, new Vector3(width, .03f, delta.magnitude + .04f), false, yaw);
            }
        }

        static float GroundY(Zone zone, Vector2 p)
        {
            float y = 0;
            if (zone.plots == null) return y;
            foreach (var plot in zone.plots)
                if (Mathf.Abs(p.x - plot.p[0]) <= plot.size[0] * .5f && Mathf.Abs(p.y - plot.p[1]) <= plot.size[1] * .5f)
                    y = Mathf.Max(y, plot.height > 0 ? plot.height : .12f);
            return y;
        }

        static void ReadSpawnReservations()
        {
            spawnReservations = Object.FindObjectsByType<BrainrotSpawnZone>(FindObjectsSortMode.None)
                .SelectMany(z => z.spawnPoints).Where(t => t).Select(t => new Vector2(t.position.x, t.position.z)).ToArray();
        }

        static bool Reserved(Zone zone, Vector2 p, float radius, bool solid)
        {
            if (Mathf.Abs(p.x) + radius > 49 || p.y < 12 || p.y > 236) return true;
            if (Distance(p, zone.path) < (solid ? 8.5f : 6.5f) + radius) return true;
            if (zone.branches != null && zone.branches.Any(b => Distance(p, b.points) < b.width * .5f + radius + .8f)) return true;
            if (zone.index == 0 && solid && spawnReservations.Any(s => Vector2.Distance(s, new Vector2(p.x, zone.startZ + p.y)) < 4.3f + radius)) return true;
            return false;
        }

        [MenuItem("Tools/World Route/2 - Dress Authored Biomes")]
        public static void DressRoute()
        {
            var scene = RequireScene(); var plan = ReadPlan();
            var worldObject = GameObject.Find(WorldName);
            if (!worldObject) throw new InvalidOperationException("Create the blockout first.");
            var world = worldObject.transform;
            if (ZoneRoot(world, plan.zones[0]).Find("Landmarks").childCount > 0)
                throw new InvalidOperationException("Route already dressed. Edit the saved objects rather than overwriting them.");
            var dressing = Newtonsoft.Json.JsonConvert.DeserializeObject<Dressing>(File.ReadAllText(DressingPath));
            ReadSpawnReservations();
            var log = new StringBuilder();
            var occupied = new List<Bounds>();
            foreach (var zone in plan.zones)
            {
                var root = ZoneRoot(world, zone);
                foreach (var plot in zone.plots ?? new Plot[0])
                {
                    float h = plot.height > 0 ? plot.height : .12f;
                    Cube(root.Find("Plots"), plot.name + " soil edge", zone.soil,
                        World(zone, plot.p, h * .32f), new Vector3(plot.size[0] + .6f, h * .64f, plot.size[1] + .6f), true);
                    Cube(root.Find("Plots"), plot.name + " top", string.IsNullOrEmpty(plot.color) ? zone.plot : plot.color,
                        World(zone, plot.p, h * .8f), new Vector3(plot.size[0], h * .4f, plot.size[1]), true);
                }
                foreach (var branch in zone.branches ?? new Branch[0]) Trail(zone, root.Find("Paths"), branch.name, branch.points, branch.width);
                foreach (var landmark in zone.landmarks ?? new Placement[0])
                {
                    var p = Point(landmark.p);
                    var go = Instance(landmark.prefab, root.Find("Landmarks"), landmark.name,
                        World(zone, landmark.p, GroundY(zone, p)), Vector3.one * landmark.scale, landmark.yaw);
                    var rs = go.GetComponentsInChildren<Renderer>(); var bounds = rs[0].bounds;
                    foreach (var r in rs.Skip(1)) bounds.Encapsulate(r.bounds);
                    bounds.Expand(new Vector3(3, 0, 3)); occupied.Add(bounds);
                }
                int placed = 0, rejected = 0;
                foreach (var item in dressing.placements.Where(p => p.biome == zone.biome))
                {
                    var p = Point(item.p); float scale = item.scale > 0 ? item.scale : 1;
                    var prefab = Get(item.prefab);
                    bool solid = prefab.GetComponentsInChildren<Collider>().Length > 0;
                    var local = LocalBounds(item.prefab);
                    float radius = solid ? Mathf.Min(3.8f, Mathf.Max(local.extents.x, local.extents.z) * scale * .65f) : .3f;
                    if (Reserved(zone, p, radius, solid) || occupied.Any(b => p.x >= b.min.x - radius && p.x <= b.max.x + radius
                        && zone.startZ + p.y >= b.min.z - radius && zone.startZ + p.y <= b.max.z + radius))
                    { rejected++; continue; }
                    string category = item.category == "Trees" ? "Trees" : item.category == "Rocks" ? "Rocks"
                        : item.category == "NaturalProps" ? "NaturalProps" : item.category == "Props" ? "Details" : "Vegetation";
                    Instance(item.prefab, root.Find(category), item.name, World(zone, item.p, GroundY(zone, p)), Vector3.one * scale, item.yaw);
                    placed++;
                }
                // A few skyline trees echo the approved level, without carpeting the entire rim.
                int skyline = 0;
                foreach (Transform wall in root.Find("Borders"))
                {
                    if (!(wall.name.StartsWith("West") || wall.name.StartsWith("East"))) continue;
                    int index = int.Parse(wall.name.Substring(wall.name.Length - 2));
                    if (index % 5 != 2) continue;
                    var cs = wall.GetComponentsInChildren<BoxCollider>();
                    float x = wall.position.x < 0 ? -53.5f : 53.5f, z = wall.position.z;
                    var supports = cs.Where(c => x > c.bounds.min.x && x < c.bounds.max.x && z > c.bounds.min.z && z < c.bounds.max.z).ToArray();
                    if (supports.Length == 0) continue;
                    string tree = AssetDatabase.FindAssets("t:Prefab", new[] { Library + "/" + zone.biome + "/Trees" })
                        .Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).ElementAt((skyline + zone.index) % 6);
                    Instance(tree, root.Find("Trees"), "Skyline tree " + (++skyline), new Vector3(x, supports.Max(c => c.bounds.max.y), z),
                        Vector3.one * .85f, 37 * skyline);
                }
                log.AppendLine(zone.biome + ": placed dressing=" + placed + "; reserved/landmark overlaps skipped=" + rejected + "; skyline=" + skyline
                    + "; plots=" + (zone.plots == null ? 0 : zone.plots.Length) + "; landmarks=" + (zone.landmarks == null ? 0 : zone.landmarks.Length));
            }
            RefineComposition();
            Physics.SyncTransforms(); EditorSceneManager.MarkSceneDirty(scene);
            File.WriteAllText(Review + "/dressing.txt", log.ToString()); Debug.Log(log.ToString());
        }

        static void SetColor(MeshFilter filter, string color)
        {
            filter.sharedMesh = Get(Palette + "/" + color + ".prefab").GetComponent<MeshFilter>().sharedMesh;
            PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
        }

        [MenuItem("Tools/World Route/Refine Route Composition")]
        public static void RefineComposition()
        {
            RequireScene(); var plan = ReadPlan(); var world = GameObject.Find(WorldName).transform;
            if (world.Find("Composition_Refinement")) throw new InvalidOperationException("Composition already refined; edit its objects directly.");
            var refinement = Group(world, "Composition_Refinement");
            string[] body = { "Earth03", "Stone02", "Earth02", "Stone03", "Earth01", "Basalt01" };
            string[] caps = { "Green03", "Moss02", "Moss02", "Snow02", "Stone01", "Basalt02" };
            var heroNames = new[] { "Tree_Forest_06_", "Tree_Conifer_02_", "Tree_Autumn_06_", "Tree_Winter_06_", "Tree_Dead_06_", "Rock_Volcanic_06_" };
            var heroes = new[] { new Vector2(-12, 135), new Vector2(27, 162), new Vector2(-27, 177), new Vector2(26, 173), new Vector2(29, 108), new Vector2(30, 172) };
            foreach (var zone in plan.zones)
            {
                var root = ZoneRoot(world, zone);
                foreach (Transform trail in root.Find("Paths"))
                    if (trail.name.StartsWith("Main trail"))
                    {
                        Vector3 scale = trail.localScale; scale.x = plan.trailWidth; trail.localScale = scale;
                        SetColor(trail.GetComponent<MeshFilter>(), zone.trail);
                        PrefabUtility.RecordPrefabInstancePropertyModifications(trail);
                    }
                // Warm layered earth at the hub entrance follows the approved forest reference.
                if (zone.index == 0)
                    foreach (var filter in root.Find("Borders").GetComponentsInChildren<MeshFilter>())
                    {
                        string mesh = filter.sharedMesh.name;
                        if (mesh.StartsWith("Stone01")) SetColor(filter, "Earth01");
                        else if (mesh.StartsWith("Stone02")) SetColor(filter, "Earth02");
                        else if (mesh.StartsWith("Stone03")) SetColor(filter, "Earth03");
                        else if (mesh.StartsWith("Stone04")) SetColor(filter, "Brown05");
                    }
                var backdrop = Group(refinement, zone.biome + "_Cliff_Setbacks");
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < 6; i++)
                    {
                        float h = 12 + (i % 3) * 2 + (zone.biome == "Conifer" || zone.biome == "Volcanic" ? 5 : 0);
                        float z = zone.startZ + (i + .5f) * (250f / 6);
                        Cube(backdrop, "Layered outer cliff " + side + "/" + i, body[zone.index], new Vector3(side * 63, h * .5f, z), new Vector3(18, h, 250f / 6), true);
                        Cube(backdrop, "Outer cliff cap " + side + "/" + i, caps[zone.index], new Vector3(side * 63, h + .4f, z), new Vector3(17.7f, .8f, 38.5f), false);
                    }
                string category = zone.index == 5 ? "Rocks" : "Trees";
                string hero = AssetDatabase.FindAssets("t:Prefab", new[] { Library + "/" + zone.biome + "/" + category })
                    .Select(AssetDatabase.GUIDToAssetPath).Single(p => Path.GetFileName(p).StartsWith(heroNames[zone.index]));
                var hp = heroes[zone.index]; float heroScale = zone.index == 5 ? 2.4f : zone.index == 1 ? 1.6f : 1.5f;
                Instance(hero, root.Find(category), "Hero silhouette - " + zone.biome, new Vector3(hp.x, GroundY(zone, hp), zone.startZ + hp.y), Vector3.one * heroScale, 18 + zone.index * 31);
                // Two incoming silhouettes make each boundary readable before the gate.
                if (zone.index < 5)
                {
                    string incoming = Biomes[zone.index + 1];
                    var trees = AssetDatabase.FindAssets("t:Prefab", new[] { Library + "/" + incoming + "/Trees" }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).ToArray();
                    for (int i = 0; i < 2; i++)
                    {
                        float x = zone.index == 0 ? 39 + i * 3 : i == 0 ? -40 : 40;
                        float z = 224 + i * 9;
                        Instance(trees[(i * 2) % trees.Length], root.Find("Trees"), "Transition preview - " + incoming,
                            new Vector3(x, GroundY(zone, new Vector2(x, z)), zone.startZ + z), Vector3.one * .95f, i * 87 + 15);
                    }
                }
            }
            Physics.SyncTransforms(); EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }

        [MenuItem("Tools/World Route/5 - Save Validated Route")]
        public static void SaveRoute()
        {
            var scene = RequireScene();
            string report = Review + "/validation.txt";
            if (!File.Exists(report) || !File.ReadAllText(report).EndsWith("PASS\n"))
                throw new InvalidOperationException("Validate the authored route before saving.");
            if (!File.Exists(Review + "/EditorTraversal.txt") || !File.ReadAllText(Review + "/EditorTraversal.txt").EndsWith("PASS\n"))
                throw new InvalidOperationException("Probe CharacterController traversal before saving.");
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save ForestTest.");
            Debug.Log("Saved authored biome route to " + scene.path);
        }
    }
}
