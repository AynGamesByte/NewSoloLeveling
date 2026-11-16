using System;
using System.Collections.Generic;
using System.IO;
using SoloLeveling.Brainrots;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static class PortalSetup
    {
        const string ScenePath = "Assets/Game/Scenes/ForestTest.unity";
        static readonly string[] Biomes = { "Forest", "Conifer", "Autumn", "Winter", "Dead", "Volcanic" };
        static readonly string[] Actions = { "В лес", "В хвойный лес", "В осенний лес", "В зимний лес", "В мёртвые земли", "К вулканам" };

        [MenuItem("Tools/Portals/Connect Hub And Biomes")]
        public static void Apply()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
                || scene.path != ScenePath || scene.isDirty)
                throw new InvalidOperationException("Open the saved ForestTest scene in Edit Mode.");
            var world = Object.FindFirstObjectByType<BrainrotWorldController>();
            if (!world || !world.player || !world.hotbar)
                throw new InvalidOperationException("The existing player and hold-E interaction must be present.");
            if (Object.FindObjectsByType<PortalEndpoint>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length != 0)
                throw new InvalidOperationException("Portal links already exist; edit their Inspector references instead of duplicating them.");
            var hub = GameObject.Find("PrismHub_Compact_80x64");
            var biomes = GameObject.Find("CubeBiomes_World");
            if (!hub || !biomes) throw new InvalidOperationException("The existing compact hub and biome world are required.");
            var sources = new Transform[Biomes.Length];
            var zones = new Transform[Biomes.Length];
            var positions = new Vector3[Biomes.Length];
            Physics.SyncTransforms();
            // Resolve every source and clear site before touching the scene.
            for (int i = 0; i < Biomes.Length; i++)
            {
                sources[i] = FindChild(hub.transform, "Portal_" + Biomes[i]);
                zones[i] = biomes.transform.Find((i + 1).ToString("00") + "_" + Biomes[i] + "_250m");
                if (!sources[i] || !sources[i].Find("InteractionAnchor") || !zones[i])
                    throw new InvalidOperationException("Missing existing portal, interaction anchor or zone: " + Biomes[i]);
                positions[i] = FindClearSite(zones[i], 13 + i * 250 + 125);
                Vector3 arrival = sources[i].TransformPoint(new Vector3(0, .2f, -5.5f));
                if (!ClearCapsule(world.player.GetComponent<CharacterController>(), arrival))
                    throw new InvalidOperationException("The hub arrival is obstructed: " + Biomes[i]);
            }
            string backup = "Library/PortalWork/ForestTest.BeforePortals." + DateTime.Now.ToString("yyyyMMdd_HHmmssfff") + ".unity";
            Directory.CreateDirectory("Library/PortalWork");
            File.Copy(scene.path, backup, false);
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Connect six hub portals and biome return portals");
            try
            {
                for (int i = 0; i < Biomes.Length; i++)
                {
                    // Copy the scene instance so its visual overrides and shared assets are retained.
                    var copy = Object.Instantiate(sources[i].gameObject, zones[i]);
                    Undo.RegisterCreatedObjectUndo(copy, "Create biome return portal");
                    copy.name = "ReturnPortal_" + Biomes[i];
                    copy.transform.SetPositionAndRotation(positions[i], Quaternion.identity);
                    copy.transform.localScale = sources[i].lossyScale;
                    var back = Configure(copy.transform, "В хаб");
                    var outward = Configure(sources[i], Actions[i]);
                    back.destination = outward;
                    outward.destination = back;
                    var bakedSigns = copy.transform.Find("Baked_Signs");
                    if (bakedSigns) bakedSigns.gameObject.SetActive(false);
                    var title = FindChild(copy.transform, "Destination title");
                    if (title)
                    {
                        title.gameObject.SetActive(true);
                        foreach (var text in title.GetComponentsInChildren<TextMesh>(true))
                        {
                            text.text = "ХАБ";
                            var renderer = text.GetComponent<MeshRenderer>();
                            if (renderer) renderer.enabled = true;
                        }
                    }
                    EditorUtility.SetDirty(back);
                    EditorUtility.SetDirty(outward);
                }
                Physics.SyncTransforms();
                foreach (var portal in Object.FindObjectsByType<PortalEndpoint>(FindObjectsSortMode.None))
                    if (!portal.IsLinked || !ClearCapsule(world.player.GetComponent<CharacterController>(), portal.arrivalPoint.position))
                        throw new InvalidOperationException("Invalid portal link or blocked arrival: " + portal.name);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save the portal scene.");
                Undo.CollapseUndoOperations(group);
                Debug.Log("Connected all six hub/biome portal pairs. Hold E to travel. Backup: " + backup);
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                throw;
            }
        }

        static PortalEndpoint Configure(Transform root, string action)
        {
            var portal = Undo.AddComponent<PortalEndpoint>(root.gameObject);
            portal.interactionAnchor = root.Find("InteractionAnchor");
            portal.arrivalPoint = new GameObject("TeleportArrival").transform;
            Undo.RegisterCreatedObjectUndo(portal.arrivalPoint.gameObject, "Create portal arrival");
            portal.arrivalPoint.SetParent(root, false);
            portal.arrivalPoint.localPosition = new Vector3(0, .2f, -5.5f);
            portal.arrivalPoint.localRotation = Quaternion.Euler(0, 180, 0);
            portal.actionLabel = action;
            var seal = root.Find("Closed_Seal");
            if (seal && seal.gameObject.activeSelf)
            {
                Undo.RecordObject(seal.gameObject, "Open linked portal");
                seal.gameObject.SetActive(false);
                PrefabUtility.RecordPrefabInstancePropertyModifications(seal.gameObject);
            }
            return portal;
        }

        static Transform FindChild(Transform root, string name)
        {
            foreach (var child in root.GetComponentsInChildren<Transform>(true)) if (child.name == name) return child;
            return null;
        }

        static Vector3 FindClearSite(Transform zone, float middleZ)
        {
            var ground = new List<Collider>();
            var terrain = zone.Find("Terrain");
            var landform = zone.Find("Spatial_Rework/Landform");
            if (terrain) ground.AddRange(terrain.GetComponentsInChildren<Collider>());
            if (landform) ground.AddRange(landform.GetComponentsInChildren<Collider>());
            foreach (float dz in new[] { 0f, 12, -12, 24, -24 })
            foreach (float x in new[] { 18f, -18, 26, -26, 34, -34 })
            {
                var p = new Vector3(x, 0, middleZ + dz);
                if (!Surface(ground, p, out float y)) continue;
                bool flat = true;
                foreach (var offset in new[] { new Vector3(-4.5f, 0, -2), new Vector3(4.5f, 0, -2),
                    new Vector3(-4.5f, 0, 2), new Vector3(4.5f, 0, 2), new Vector3(0, 0, -5.5f) })
                    if (!Surface(ground, p + offset, out float sample) || Mathf.Abs(sample - y) > .12f) { flat = false; break; }
                if (!flat) continue;
                p.y = y + .02f;
                if (!Physics.CheckBox(p + new Vector3(0, 3.6f, -3.2f), new Vector3(5, 3.3f, 6.3f),
                    Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) return p;
            }
            throw new InvalidOperationException("No clear flat return-portal site near the middle of " + zone.name);
        }

        static bool Surface(List<Collider> ground, Vector3 p, out float y)
        {
            y = float.NegativeInfinity;
            var ray = new Ray(new Vector3(p.x, 90, p.z), Vector3.down);
            foreach (var collider in ground)
                if (collider && collider.enabled && collider.gameObject.activeInHierarchy
                    && collider.Raycast(ray, out var hit, 160) && hit.normal.y > .9f) y = Mathf.Max(y, hit.point.y);
            return !float.IsNegativeInfinity(y);
        }

        static bool ClearCapsule(CharacterController player, Vector3 feet)
        {
            float radius = player.radius;
            Vector3 center = feet + player.center;
            float half = Mathf.Max(0, player.height * .5f - radius);
            return !Physics.CheckCapsule(center - Vector3.up * half, center + Vector3.up * half,
                radius - .02f, ~0, QueryTriggerInteraction.Ignore);
        }
    }
}
