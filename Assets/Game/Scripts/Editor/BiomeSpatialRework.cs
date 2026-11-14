using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static partial class BiomeRouteSceneBuilder
    {
        const string SpatialReview = "Captures/SpatialRework";
        static readonly List<Collider> SpatialGround = new List<Collider>();

        static void PalettePixel(string name, int x, int y)
        {
            string path = Palette + "/" + name + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path)) return;
            var template = Get(Palette + "/Green03.prefab");
            string meshPath = Palette + "/Meshes/" + name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (!mesh)
            {
                mesh = Object.Instantiate(template.GetComponent<MeshFilter>().sharedMesh);
                mesh.name = name + "_Cube";
                mesh.uv = Enumerable.Repeat(WorldPaletteMigration.ResolveUV("World", name,
                    new Vector2((x + .5f) / 128, 1 - (y + .5f) / 128)), mesh.vertexCount).ToArray();
                AssetDatabase.CreateAsset(mesh, meshPath);
            }
            var scene = EditorSceneManager.NewPreviewScene();
            var go = new GameObject(name); SceneManager.MoveGameObjectToScene(go, scene);
            try
            {
                go.layer = 10; go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = WorldPaletteMigration.SwatchMaterial(name, template.GetComponent<MeshRenderer>().sharedMaterial);
                go.AddComponent<BoxCollider>(); GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
                PrefabUtility.SaveAsPrefabAsset(go, path);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        static void SpatialPalette()
        {
            PalettePixel("Canopy01", 2, 84); PalettePixel("Canopy02", 2, 80);
            PalettePixel("Canopy03", 2, 72); PalettePixel("Canopy04", 1, 70);
            PalettePixel("Meadow01", 1, 74);
        }

        static string NamedPrefab(string biome, string category, string prefix)
        {
            return AssetDatabase.FindAssets("t:Prefab", new[] { Library + "/" + biome + "/" + category })
                .Select(AssetDatabase.GUIDToAssetPath).First(p => Path.GetFileName(p).StartsWith(prefix));
        }

        static void RefreshSpatialGround()
        {
            SpatialGround.Clear();
            var world = GameObject.Find(WorldName).transform;
            foreach (var zone in ReadPlan().zones)
            {
                var root = ZoneRoot(world, zone);
                SpatialGround.AddRange(root.Find("Terrain").GetComponentsInChildren<Collider>());
                var spatial = root.Find("Spatial_Rework");
                if (spatial && spatial.Find("Landform")) SpatialGround.AddRange(spatial.Find("Landform").GetComponentsInChildren<Collider>());
            }
        }

        public static float SpatialSurface(Vector3 position)
        {
            float height = 0;
            var ray = new Ray(new Vector3(position.x, 90, position.z), Vector3.down);
            foreach (var collider in SpatialGround)
            {
                if (!collider || !collider.gameObject.activeInHierarchy) continue;
                RaycastHit hit;
                if (collider.Raycast(ray, out hit, 160) && hit.normal.y > .55f) height = Mathf.Max(height, hit.point.y);
            }
            return height;
        }

        static GameObject SpatialTreeInstance(Zone zone, Transform parent, string prefix, string name, Vector2 p, Vector3 scale, float yaw)
        {
            string path = prefix.StartsWith("Assets/") ? prefix : NamedPrefab(zone.biome, "Trees", prefix);
            var point = new Vector3(p.x, 0, zone.startZ + p.y); point.y = SpatialSurface(point);
            var go = Instance(path, parent, name, point, scale, yaw);
            if (zone.biome == "Forest")
                foreach (var filter in go.GetComponentsInChildren<MeshFilter>())
                    if (filter.sharedMesh.name.StartsWith("Green"))
                    {
                        int tone = int.Parse(filter.sharedMesh.name.Substring(5, 2));
                        SetColor(filter, "Canopy" + Mathf.Clamp(tone, 1, 4).ToString("00"));
                    }
            return go;
        }

        static GameObject Mass(Zone zone, Transform parent, string name, string color, Vector3 p, Vector3 size, bool solid = true, float yaw = 0)
        {
            return Cube(parent, name, color, new Vector3(p.x, p.y, zone.startZ + p.z), size, solid, yaw);
        }

        static void Ramp(Zone zone, Transform parent, string name, Vector3 a, Vector3 b, float width, string color)
        {
            a.z += zone.startZ; b.z += zone.startZ;
            var rotation = Quaternion.LookRotation((b - a).normalized, Vector3.up);
            const float thickness = .65f;
            var go = Cube(parent, name, color, (a + b) * .5f - rotation * Vector3.up * (thickness * .5f), new Vector3(width, thickness, Vector3.Distance(a, b) + .16f), true);
            go.transform.rotation = rotation; PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
        }

        static Transform BeginSpatialZone(Zone zone)
        {
            var world = GameObject.Find(WorldName).transform; var root = ZoneRoot(world, zone);
            if (root.Find("Spatial_Rework")) throw new InvalidOperationException(zone.biome + " already has a spatial rework.");
            // Keep the editable previous work in place, inactive, including manually adjusted cliffs.
            foreach (string name in new[] { "Trees", "Vegetation", "Plots", "Paths", "Rocks", "NaturalProps", "Details" }) root.Find(name).gameObject.SetActive(false);
            foreach (Transform wall in root.Find("Borders"))
                if (wall.name.StartsWith("West") || wall.name.StartsWith("East")) wall.gameObject.SetActive(false);
            var oldSetback = world.Find("Composition_Refinement/" + zone.biome + "_Cliff_Setbacks");
            if (oldSetback) oldSetback.gameObject.SetActive(false);
            var spatial = Group(root, "Spatial_Rework");
            Group(spatial, "Landform"); Group(spatial, "Canopy_Groups"); Group(spatial, "Groundcover_Banks"); Group(spatial, "Focal_Props");
            return spatial;
        }

        static void BackCliffs(Zone zone, Transform terrain)
        {
            string earth = zone.biome == "Volcanic" ? "Basalt01" : zone.biome == "Dead" ? "Earth01" : zone.biome == "Forest" ? "Earth03" : "Stone02";
            string cap = zone.biome == "Winter" ? "Snow02" : zone.biome == "Volcanic" ? "Basalt03" : zone.biome == "Dead" ? "Stone01" : zone.biome == "Autumn" ? "Moss02" : "Canopy02";
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 8; i++)
                {
                    float h = 10 + (i * 3 + (side > 0 ? 2 : 0)) % 5 * 1.4f;
                    Mass(zone, terrain, "Backing cliff " + side + " " + i, earth, new Vector3(side * 62, h * .5f, (i + .5f) * 31.25f), new Vector3(18, h, 31.25f));
                    Mass(zone, terrain, "Backing rim " + side + " " + i, cap, new Vector3(side * 62, h + .45f, (i + .5f) * 31.25f), new Vector3(17.8f, .9f, 30.9f), false);
                }
        }

        [MenuItem("Tools/World Route/Spatial Rework/1 - Forest Camera Prototype")]
        public static void ForestCameraPrototype()
        {
            RequireScene(); SpatialPalette(); var zone = ReadPlan().zones[0];
            var root = ZoneRoot(GameObject.Find(WorldName).transform, zone);
            var spatial = BeginSpatialZone(zone); var terrain = spatial.Find("Landform");
            BackCliffs(zone, terrain);
            SetColor(root.Find("Terrain").GetComponentInChildren<MeshFilter>(), "Meadow01");
            float[] zs = { 18, 54, 101, 151, 209 };
            float[] left = { -30, -38, -33, -48, -53 }, right = { 35, 43, 32, 37, 42 };
            float[] lh = { 14, 19, 16, 22, 17 }, rh = { 21, 13, 24, 17, 21 };
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < zs.Length; i++)
                {
                    float inner = side < 0 ? left[i] : right[i], h = side < 0 ? lh[i] : rh[i];
                    float x = inner + side * 9, d = i == 1 ? 27 : 35;
                    Mass(zone, terrain, "Cliff shoulder " + side + " " + i, "Earth02", new Vector3(x, h * .5f, zs[i]), new Vector3(18, h, d));
                    Mass(zone, terrain, "Warm upper face " + side + " " + i, "Earth03", new Vector3(x - side * 2, h - 2, zs[i] + 2), new Vector3(19, 5, d * .85f));
                    Mass(zone, terrain, "Overhanging grass ledge " + side + " " + i, "Canopy03", new Vector3(x - side * 3, h + 1, zs[i] + 1), new Vector3(22, 1.2f, d * .9f), false, side * 5);
                    Mass(zone, terrain, "Rock recess shelf " + side + " " + i, "Brown05", new Vector3(x - side * 7, h * .52f, zs[i] + 7), new Vector3(5, 1.3f, 11));
                }
            // Accessible raised ground creates real relief beside the first combat clearings.
            Mass(zone, terrain, "Mushroom overlook earth", "Earth02", new Vector3(38, 1, 82), new Vector3(18, 2, 24));
            Mass(zone, terrain, "Mushroom overlook grass", "Canopy02", new Vector3(38, 2.12f, 82), new Vector3(18.3f, .24f, 24.3f));
            Ramp(zone, terrain, "Overlook approach", new Vector3(18, .03f, 77), new Vector3(30, 2.24f, 82), 8, "Canopy02");
            Mass(zone, terrain, "Eastern grove terrace earth", "Earth03", new Vector3(40, 1.5f, 166), new Vector3(16, 3, 28));
            Mass(zone, terrain, "Eastern grove terrace grass", "Canopy03", new Vector3(40, 3.12f, 166), new Vector3(16.2f, .24f, 28.2f));
            Ramp(zone, terrain, "Grove terrace approach", new Vector3(25, .03f, 150), new Vector3(34, 3.24f, 158), 8, "Canopy02");
            Physics.SyncTransforms(); RefreshSpatialGround();
            var trees = spatial.Find("Canopy_Groups");
            // Broad foreground silhouettes, lower/wider crowns and a few tall middle-distance trunks.
            float[][] locations =
            {
                new[]{-12f,28f,2.4f,1.8f,2.3f,1f}, new[]{12f,42f,2.7f,1.8f,2.4f,3f},
                new[]{-13f,66f,2.6f,1.65f,2.3f,6f}, new[]{17f,87f,2.3f,1.5f,2.2f,1f},
                new[]{-30f,24f,1.6f,1.9f,1.6f,4f}, new[]{-35f,39f,1.6f,1.6f,1.5f,2f},
                new[]{29f,25f,1.8f,2.2f,1.8f,2f}, new[]{32f,49f,1.5f,1.8f,1.6f,5f},
                new[]{-27f,84f,1.6f,2.1f,1.8f,3f}, new[]{-34f,75f,1.7f,1.8f,1.7f,5f},
                new[]{42f,85f,1.8f,2.3f,1.8f,6f}, new[]{35f,95f,1.5f,1.8f,1.6f,2f},
                new[]{-9f,113f,2.1f,2.6f,2.0f,2f}, new[]{-28f,111f,1.5f,1.8f,1.6f,4f},
                new[]{29f,120f,1.9f,2.0f,1.7f,3f}, new[]{-18f,151f,2.8f,2.4f,2.6f,6f},
                new[]{16f,177f,2.5f,2.2f,2.2f,1f}, new[]{-8f,205f,2.1f,2.6f,1.9f,3f},
                new[]{-34f,138f,1.7f,2.2f,1.6f,2f}, new[]{41f,160f,1.7f,2.1f,1.7f,5f},
                new[]{34f,174f,1.8f,1.9f,1.7f,4f}, new[]{-35f,188f,1.7f,2.1f,1.8f,1f},
                new[]{37f,219f,1.8f,2.1f,1.8f,2f}, new[]{-29f,229f,1.7f,1.9f,1.6f,5f},
                new[]{26f,231f,1.5f,2.0f,1.5f,3f}, new[]{-41f,212f,1.2f,1.7f,1.3f,4f}
            };
            for (int i = 0; i < locations.Length; i++)
            {
                var a = locations[i];
                SpatialTreeInstance(zone, trees, "Tree_Forest_" + ((int)a[5]).ToString("00") + "_", "Composed canopy " + (i + 1), new Vector2(a[0], a[1]), new Vector3(a[2], a[3], a[4]), i * 47 + 12);
            }
            // Terraced skyline rather than a line of equally-sized rim trees.
            foreach (var p in new[] { new Vector2(-41,18), new Vector2(46,25), new Vector2(-47,96), new Vector2(49,113), new Vector2(-60,167), new Vector2(52,220) })
                SpatialTreeInstance(zone, trees, "Tree_Forest_05_", "Cliff rim grove", p, new Vector3(1.4f, 1.8f, 1.4f), p.y * 3);
            Physics.SyncTransforms(); EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("Forest spatial camera prototype authored; old arrangement retained inactive.");
        }
    }
}
