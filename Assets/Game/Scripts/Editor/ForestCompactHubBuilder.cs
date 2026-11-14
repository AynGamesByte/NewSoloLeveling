using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace SoloLeveling.Combat.Editor
{
    // Scene authoring only. The existing Prism library and gameplay remain shared.
    public static partial class ForestCompactHubBuilder
    {
        public const string HubName = "PrismHub_Compact_80x64";
        public const string ForestScene = "Assets/Game/Scenes/ForestTest.unity";
        const string Prism = "Assets/Prefabs/Hub/PrismCarnival";
        const string FontRoot = "Assets/Prefabs/Hub/StarlightGarden/Fonts";
        static readonly Vector3 Origin = new Vector3(0, 0, -24);
        static Material sharedSurface;
        static readonly Dictionary<string, Mesh> paletteMeshes = new Dictionary<string, Mesh>();

        [MenuItem("Tools/Forest Compact Hub/1 - Place Compact Prism Hub")]
        public static void PlaceHub()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ForestScene || scene.isDirty)
                throw new InvalidOperationException("Open the saved ForestTest scene in Edit Mode before placing the hub.");
            if (GameObject.Find(HubName)) throw new InvalidOperationException("The compact hub exists; preserve its manual scene edits.");
            var gateway = GameObject.Find("CubeBiomes_World/01_Forest_250m/Borders/Biome gateway - clear width 13.8m");
            if (!gateway || Vector3.Distance(gateway.transform.position, new Vector3(0, 0, 13)) > .1f)
                throw new InvalidOperationException("Expected the inspected forest gateway at (0,0,13).");
            sharedSurface = AssetDatabase.LoadAssetAtPath<Material>(WorldPaletteMigration.BaseMaterialPath);
            if (!sharedSurface) throw new InvalidOperationException("The shared biome surface material is missing.");
            // Check dependencies before touching any scene object.
            foreach (string color in new[] { "Ink", "Violet", "Lime", "Lavender", "Lilac", "Indigo", "White", "Cyan", "Gold", "DarkBlue" })
                PaletteMesh(color);

            Undo.IncrementCurrentGroup();
            int undo = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Integrate compact Prism hub into ForestTest");
            try
            {
                var hub = Group(null, HubName); hub.position = Origin;
                Undo.RegisterCreatedObjectUndo(hub.gameObject, "Create compact hub");
                CreateFoundation(hub);
                PrismHubBuilder.CreateCompactPrismLayout(hub);
                CreateForestConnection(hub);
                CreateLocalAtmosphere(hub);

                var oldApron = GameObject.Find("Training platform");
                if (oldApron) { Undo.RecordObject(oldApron, "Preserve superseded training apron"); oldApron.SetActive(false); }
                var spawn = Group(hub, "PlayerSpawn_CompactHub"); spawn.localPosition = new Vector3(0, .2f, -26);
                var destination = Group(hub, "ForestExit_Destination"); destination.position = new Vector3(0, .2f, 24);
                Physics.SyncTransforms();
                var player = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
                if (!player) throw new InvalidOperationException("Expected the existing Forest player.");
                Vector3 start = spawn.position;
                if (Physics.Raycast(start + Vector3.up * 3, Vector3.down, out var floor, 5, 1 << 10, QueryTriggerInteraction.Ignore))
                    start.y = floor.point.y + .08f;
                spawn.position = start;
                Undo.RecordObject(player.transform, "Start player inside the compact hub");
                Vector3 shift = start - player.transform.position;
                player.transform.SetPositionAndRotation(start, Quaternion.identity);
                if (Camera.main)
                { Undo.RecordObject(Camera.main.transform, "Move the existing follow camera with the spawn"); Camera.main.transform.position += shift; }
                var sentinel = GameObject.Find("TrainingSentinel");
                if (sentinel)
                {
                    Undo.RecordObject(sentinel.transform, "Preserve training encounter beyond the forest gateway");
                    sentinel.transform.SetPositionAndRotation(new Vector3(-8, .08f, 25), Quaternion.Euler(0, 180, 0));
                }
                EditorSceneManager.MarkSceneDirty(scene);
                Selection.activeGameObject = hub.gameObject;
                Undo.CollapseUndoOperations(undo);
                Debug.Log("Compact Prism hub placed for review. Validate routes and views before saving ForestTest.");
            }
            catch { Undo.RevertAllDownToGroup(undo); throw; }
        }

        static Transform Group(Transform parent, string name)
        {
            var go = new GameObject(name) { layer = 10 };
            if (parent) go.transform.SetParent(parent, false);
            return go.transform;
        }

        static Mesh PaletteMesh(string color, float glow = 0)
        {
            string key = color + "_" + glow.ToString("0.00", CultureInfo.InvariantCulture) + (glow > 0 ? "_Smooth" : "_Stud");
            if (paletteMeshes.TryGetValue(key, out var mesh)) return mesh;
            mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Prism + "/Meshes/Cube_" + key + ".asset");
            if (!mesh) throw new InvalidOperationException("Missing existing palette mesh: " + key);
            paletteMeshes.Add(key, mesh); return mesh;
        }

        static GameObject Block(Transform parent, string name, string color, Vector3 at, Vector3 size,
            bool solid = false, float yaw = 0, float glow = 0)
        {
            var t = Group(parent, name); t.localPosition = at; t.localScale = size;
            t.localRotation = Quaternion.Euler(0, yaw, 0);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = PaletteMesh(color, glow);
            var r = t.gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = sharedSurface;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            if (glow > 0) r.shadowCastingMode = ShadowCastingMode.Off;
            if (solid) t.gameObject.AddComponent<BoxCollider>();
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
            return t.gameObject;
        }

        static void CreateFoundation(Transform hub)
        {
            var ground = Group(hub, "RectangularFoundation_80x64");
            Block(ground, "Ink cliff foundation", "Ink", new Vector3(0, -1.2f, 0), new Vector3(80, 2.4f, 64), true);
            Block(ground, "Violet cliff belt", "Violet", new Vector3(0, -.55f, 0), new Vector3(80.1f, .32f, 64.1f));
            Block(ground, "Lime stud turf", "Lime", new Vector3(0, -.015f, 0), new Vector3(79.2f, .06f, 63.2f));
            Block(ground, "West service plaza", "Lavender", new Vector3(-22, .015f, -12.5f), new Vector3(31, .03f, 33));
            Block(ground, "Portal court", "Indigo", new Vector3(-23, .018f, 16), new Vector3(32, .036f, 28));
            Block(ground, "Training court", "Lilac", new Vector3(23, .018f, 13), new Vector3(31, .036f, 34));
            Block(ground, "East service plaza", "Lavender", new Vector3(23, .015f, -17), new Vector3(31, .03f, 26));

            var walks = Group(hub, "Walkways_ClearCentralSpine");
            Block(walks, "Central 7m boulevard", "White", new Vector3(0, .026f, 0), new Vector3(7, .052f, 64));
            foreach (float x in new[] { -3.65f, 3.65f })
                Block(walks, "Violet boulevard edge", "Violet", new Vector3(x, .035f, 0), new Vector3(.18f, .07f, 63));
            Block(walks, "Service crosswalk", "White", new Vector3(0, .027f, -16), new Vector3(66, .054f, 3.2f));
            foreach (float z in new[] { 4f, 17f })
                Block(walks, "Portal crosswalk", "White", new Vector3(-20, .028f, z), new Vector3(38, .056f, 3));
            foreach (float z in new[] { -2f, 16.8f, 24f })
                Block(walks, "Collection crosswalk", "White", new Vector3(21, .028f, z), new Vector3(34, .056f, 2.8f));
            foreach (float z in new[] { -20f, 0f, 22f })
            {
                Block(walks, "Exit chevron left", "Cyan", new Vector3(-.45f, .058f, z), new Vector3(.18f, .02f, 1.2f), yaw: -42);
                Block(walks, "Exit chevron right", "Cyan", new Vector3(.45f, .058f, z), new Vector3(.18f, .02f, 1.2f), yaw: 42);
            }
            var border = Group(hub, "RectangularPerimeter_OpenToForest");
            foreach (float x in new[] { -39.65f, 39.65f })
            {
                Block(border, "Side curb", "Violet", new Vector3(x, .12f, 0), new Vector3(.6f, .24f, 64), true);
                Block(border, "Side gold railing", "Gold", new Vector3(x, 1.04f, 0), new Vector3(.18f, .18f, 64), true);
            }
            Block(border, "Arrival-side curb", "Violet", new Vector3(0, .12f, -31.65f), new Vector3(80, .24f, .6f), true);
            Block(border, "Arrival-side gold railing", "Gold", new Vector3(0, 1.04f, -31.65f), new Vector3(80, .18f, .18f), true);
            foreach (float x in new[] { -23.5f, 23.5f })
            {
                Block(border, "Forest-side curb with central opening", "Violet", new Vector3(x, .12f, 31.65f), new Vector3(33, .24f, .6f), true);
                Block(border, "Forest-side gold rail with central opening", "Gold", new Vector3(x, 1.04f, 31.65f), new Vector3(33, .18f, .18f), true);
            }
            for (int i = 0; i <= 8; i++)
            {
                float z = -30 + i * 7.5f;
                foreach (float x in new[] { -39.65f, 39.65f })
                    Block(border, "Violet side post", "Violet", new Vector3(x, .62f, z), new Vector3(.5f, 1.24f, .5f), true);
            }
            for (int i = -4; i <= 4; i++)
            {
                float x = i * 9;
                Block(border, "Violet arrival post", "Violet", new Vector3(x, .62f, -31.65f), new Vector3(.5f, 1.24f, .5f), true);
                if (Mathf.Abs(x) > 7)
                    Block(border, "Violet forest-side post", "Violet", new Vector3(x, .62f, 31.65f), new Vector3(.5f, 1.24f, .5f), true);
            }
        }

        static void CreateForestConnection(Transform hub)
        {
            var bridge = Group(hub, "PhysicalConnection_ToForestGateway");
            Block(bridge, "Stud bridge into existing forest gate", "White", new Vector3(0, -.105f, 34.5f), new Vector3(14, .25f, 7), true);
            foreach (float x in new[] { -6.9f, 6.9f })
            {
                Block(bridge, "Bridge gold rail", "Gold", new Vector3(x, 1.04f, 35), new Vector3(.18f, .18f, 6), true);
                Block(bridge, "Bridge violet curb", "Violet", new Vector3(x, .12f, 35), new Vector3(.22f, .24f, 6), true);
            }
            foreach (float x in new[] { -7.6f, 7.6f })
            {
                Block(bridge, "Exit beacon column", "Violet", new Vector3(x, 2.7f, 30.8f), new Vector3(.8f, 5.4f, .8f), true);
                Block(bridge, "Exit cyan light", "Cyan", new Vector3(x, 5.55f, 30.8f), new Vector3(.95f, .3f, .95f));
            }
            Block(bridge, "Forest exit header", "Ink", new Vector3(0, 5.5f, 30.8f), new Vector3(16, 1.4f, .65f));
            Block(bridge, "Forest exit golden crown", "Gold", new Vector3(0, 6.26f, 30.8f), new Vector3(16.4f, .18f, .85f));
            Sign(bridge, "В ЛЕС", new Vector3(0, 5.52f, 30.44f), 0, 1.1f);
            Sign(bridge, "ХАБ", new Vector3(0, 5.52f, 31.16f), 180, 1.1f);
        }

        static void Sign(Transform parent, string text, Vector3 at, float yaw, float size)
        {
            var t = Group(parent, text); t.localPosition = at; t.localRotation = Quaternion.Euler(0, yaw, 0);
            var label = t.gameObject.AddComponent<TextMesh>();
            label.font = AssetDatabase.LoadAssetAtPath<Font>(FontRoot + "/HubSigns_RobotoMedium.ttf");
            label.fontSize = 0; label.characterSize = size / 9.6f; label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center; label.text = text; label.color = Color.white;
            var renderer = label.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(FontRoot + "/HubSigns_Depth.mat");
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
        }

        static void CreateLocalAtmosphere(Transform hub)
        {
            var t = Group(hub, "PrismLocalAtmosphere_ExistingProfile"); t.gameObject.layer = 0;
            t.localPosition = new Vector3(0, 6, 0);
            var box = t.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(80, 24, 64);
            var volume = t.gameObject.AddComponent<Volume>(); volume.isGlobal = false; volume.blendDistance = 8;
            volume.priority = 20; volume.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Prism + "/Materials/PrismAtmosphere.asset");
        }
    }
}
