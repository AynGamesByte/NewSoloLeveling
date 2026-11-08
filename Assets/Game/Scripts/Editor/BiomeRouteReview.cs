using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static partial class BiomeRouteSceneBuilder
    {
        static List<Vector3> WalkSamples(Plan plan, float spacing)
        {
            var points = new List<Vector3> { new Vector3(0, 0, 4) };
            foreach (var zone in plan.zones)
            {
                for (int i = 1; i < zone.path.Length; i++)
                {
                    Vector3 a = World(zone, zone.path[i - 1]), b = World(zone, zone.path[i]);
                    float finalZ = plan.zones.Last().startZ + 249;
                    if (a.z > finalZ) break;
                    if (b.z > finalZ) b = Vector3.Lerp(a, b, (finalZ - a.z) / (b.z - a.z));
                    float gap = Vector3.Distance(points.Last(), a);
                    if (gap > .01f)
                    {
                        Vector3 previous = points.Last(); int joins = Mathf.CeilToInt(gap / spacing);
                        for (int n = 1; n <= joins; n++) points.Add(Vector3.Lerp(previous, a, n / (float)joins));
                    }
                    int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / spacing));
                    for (int n = 1; n <= steps; n++) points.Add(Vector3.Lerp(a, b, n / (float)steps));
                }
            }
            return points;
        }

        static bool Surface(Vector3 point, out RaycastHit hit)
        {
            // This route has a flat Y=0 base and <=12cm plots. Start below arch lintels:
            // an overhead gate is not the surface the character stands on.
            return Physics.Raycast(new Vector3(point.x, .6f, point.z), Vector3.down, out hit, 2, 1 << 10, QueryTriggerInteraction.Ignore);
        }

        static bool BodyBlocked(Vector3 point, float ground)
        {
            return Physics.CheckCapsule(new Vector3(point.x, ground + .09f + .39f, point.z),
                new Vector3(point.x, ground + .09f + 2.1f - .39f, point.z), .385f, 1 << 10, QueryTriggerInteraction.Ignore);
        }

        [MenuItem("Tools/World Route/3 - Validate Route Geometry")]
        public static void ValidateRoute()
        {
            var scene = RequireScene(); var plan = ReadPlan();
            var world = GameObject.Find(WorldName);
            if (!world) throw new InvalidOperationException("No authored route.");
            Physics.SyncTransforms();
            var errors = new List<string>(); var report = new StringBuilder();
            report.AppendLine("Scene: " + scene.path + "; route extent Z13..1513; six 250m zones, width112.");
            var atlas = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Materials/Characters/Brainrots/BrainrotAtlas.mat");
            var rs = world.GetComponentsInChildren<MeshRenderer>();
            if (rs.Any(r => r.sharedMaterials.Length != 1 || r.sharedMaterial != atlas)) errors.Add("Unexpected environment material.");
            if (world.GetComponentsInChildren<MonoBehaviour>(true).Length > 0) errors.Add("Runtime scripts in authored environment.");
            var legacy = scene.GetRootGameObjects().Single(g => g.name == "Forest_Level");
            if (legacy.activeSelf) errors.Add("Legacy environment is still active.");
            foreach (var zone in plan.zones)
            {
                var root = ZoneRoot(world.transform, zone);
                var floor = root.Find("Terrain").GetComponentInChildren<BoxCollider>();
                if (Mathf.Abs(floor.bounds.min.z - zone.startZ) > .01f || Mathf.Abs(floor.bounds.size.z - 250) > .01f)
                    errors.Add(zone.biome + " ground extent");
                if (zone.biome == "Winter" && root.GetComponentsInChildren<MeshFilter>().Any(f => f.sharedMesh && (f.sharedMesh.name.StartsWith("Green") || f.sharedMesh.name.StartsWith("Moss"))))
                    errors.Add("Green deciduous vegetation in winter.");
                int sideSamples = 0;
                for (float local = 6; local < 246; local += 5)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        RaycastHit wall;
                        var setback = world.transform.Find("Composition_Refinement/" + zone.biome + "_Cliff_Setbacks");
                        if (!Physics.Raycast(new Vector3(side * 49.5f, 2, zone.startZ + local), new Vector3(side, 0, 0), out wall, 10, 1 << 10, QueryTriggerInteraction.Ignore)
                            || !(wall.collider.transform.IsChildOf(root.Find("Borders")) || (setback && wall.collider.transform.IsChildOf(setback))))
                            errors.Add(zone.biome + " side boundary gap at " + local + "/" + side);
                        sideSamples++;
                    }
                report.AppendLine(zone.biome + ": " + root.GetComponentsInChildren<MeshRenderer>().Length + " renderers; " + root.Find("Trees").childCount
                    + " trees; " + root.Find("Landmarks").childCount + " landmarks; side boundary probes=" + sideSamples);
            }
            var samples = WalkSamples(plan, 2.5f);
            int groundChecks = 0;
            for (int i = 0; i < samples.Count; i++)
            {
                Vector3 tangent = i + 1 < samples.Count ? samples[i + 1] - samples[i] : samples[i] - samples[i - 1];
                if (tangent.sqrMagnitude < .001f) tangent = Vector3.forward;
                var right = Vector3.Cross(Vector3.up, tangent.normalized);
                foreach (float lane in new[] { -3f, 0, 3f })
                {
                    Vector3 point = samples[i] + right * lane; RaycastHit floor;
                    groundChecks++;
                    if (!Surface(point, out floor)) { errors.Add("No floor: " + point); continue; }
                    if (floor.point.y > .32f || floor.point.y < -.05f) { errors.Add("Obstacle in main route: " + point + " top=" + floor.point.y); continue; }
                    if (BodyBlocked(point, floor.point.y)) errors.Add("Body clearance: " + point);
                }
            }
            int branchChecks = 0;
            foreach (var zone in plan.zones)
                foreach (var branch in zone.branches ?? new Branch[0])
                    for (int i = 1; i < branch.points.Length; i++)
                    {
                        Vector3 a = World(zone, branch.points[i - 1]), b = World(zone, branch.points[i]);
                        int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / 2));
                        for (int n = 0; n <= steps; n++)
                        {
                            Vector3 point = Vector3.Lerp(a, b, n / (float)steps); RaycastHit floor; branchChecks++;
                            if (!Surface(point, out floor) || floor.point.y > .35f || BodyBlocked(point, floor.point.y))
                                errors.Add("Branch approach blocked: " + zone.biome + "/" + branch.name + " " + point);
                        }
                    }
            int spawnChecks = 0;
            foreach (var spawn in Object.FindObjectsByType<BrainrotSpawnZone>(FindObjectsSortMode.None).SelectMany(z => z.spawnPoints))
            {
                RaycastHit floor; spawnChecks++;
                if (!Surface(spawn.position, out floor) || floor.point.y > .35f || BodyBlocked(spawn.position, floor.point.y))
                    errors.Add("Existing spawn obstructed: " + spawn.name + " " + spawn.position);
            }
            report.AppendLine("Main route 3 lanes: " + groundChecks + " probes. Side approaches: " + branchChecks + ". Existing spawn points: " + spawnChecks + ".");
            report.AppendLine("Environment renderers=" + rs.Length + "; materials=1; collider count=" + world.GetComponentsInChildren<Collider>().Length + ".");
            if (errors.Count > 0) report.AppendLine(string.Join("\n", errors.Distinct().Take(35).ToArray()));
            report.Append(errors.Count == 0 ? "PASS\n" : "FAIL (" + errors.Count + ")\n");
            File.WriteAllText(Review + "/validation.txt", report.ToString());
            if (errors.Count > 0) throw new InvalidOperationException(report.ToString());
            Debug.Log(report.ToString());
        }

        [MenuItem("Tools/World Route/4 - Probe Native CharacterController Traversal")]
        public static void ProbeTraversal()
        {
            RequireScene(); var plan = ReadPlan(); Physics.SyncTransforms();
            var player = Object.FindFirstObjectByType<PlayerController>(); var source = player.GetComponent<CharacterController>();
            var go = new GameObject("__Temporary Route Collision Probe"); go.hideFlags = HideFlags.HideAndDontSave;
            go.layer = player.gameObject.layer;
            int moves = 0; float travel = 0; var errors = new List<string>();
            try
            {
                var controller = go.AddComponent<CharacterController>();
                controller.height = source.height; controller.radius = source.radius; controller.center = source.center;
                controller.skinWidth = source.skinWidth; controller.stepOffset = source.stepOffset; controller.slopeLimit = source.slopeLimit; controller.minMoveDistance = 0;
                var samples = WalkSamples(plan, 1.5f);
                go.transform.position = samples[0] + Vector3.up * .1f;
                Physics.SyncTransforms(); controller.Move(Vector3.down * .2f);
                for (int i = 1; i < samples.Count; i++)
                {
                    Vector3 target = samples[i]; int attempts = 0;
                    while (Vector2.Distance(new Vector2(go.transform.position.x, go.transform.position.z), new Vector2(target.x, target.z)) > .06f)
                    {
                        Vector3 difference = target - go.transform.position; difference.y = 0;
                        Vector3 step = difference.normalized * Mathf.Min(.65f, difference.magnitude);
                        Vector3 before = go.transform.position;
                        controller.Move(step + Vector3.down * .25f); moves++;
                        travel += Vector2.Distance(new Vector2(before.x, before.z), new Vector2(go.transform.position.x, go.transform.position.z));
                        if (++attempts > 12 || go.transform.position.y < -.5f || go.transform.position.y > .5f)
                        { errors.Add("Traversal stopped near " + go.transform.position + "; target=" + target); break; }
                    }
                    if (errors.Count > 0) break;
                }
                var report = "Native CharacterController.Move in Edit Mode, matching player height/radius/step/skin.\n"
                    + "Moves=" + moves + "; traveled=" + travel.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) + "m; end=" + go.transform.position + "\n"
                    + (errors.Count == 0 ? "PASS\n" : string.Join("\n", errors.ToArray()) + "\nFAIL\n");
                File.WriteAllText(Review + "/EditorTraversal.txt", report);
                if (errors.Count > 0) throw new InvalidOperationException(report);
                Debug.Log(report);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [MenuItem("Tools/World Route/Capture Authored Route")]
        public static void CaptureRoute()
        {
            RequireScene(); var plan = ReadPlan();
            var camera = Object.FindFirstObjectByType<CameraController>().GetComponent<Camera>();
            var player = Object.FindFirstObjectByType<PlayerController>(); var cc = player.GetComponent<CharacterController>();
            Vector3 cameraPosition = camera.transform.position, playerPosition = player.transform.position;
            Quaternion cameraRotation = camera.transform.rotation, playerRotation = player.transform.rotation;
            bool enabled = cc.enabled;
            var previousTarget = camera.targetTexture;
            var rt = RenderTexture.GetTemporary(1440, 810, 24, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            var png = new Texture2D(1440, 810, TextureFormat.RGB24, false);
            try
            {
                cc.enabled = false; camera.targetTexture = rt;
                // Reuse the live gameplay camera/FOV and its normal 19-degree, 5.5m framing.
                foreach (var zone in plan.zones)
                {
                    float localZ = 40;
                    int segment = Array.FindIndex(zone.path, p => p[1] > localZ); if (segment < 1) segment = 1;
                    Vector3 a = World(zone, zone.path[segment - 1]), b = World(zone, zone.path[segment]);
                    Vector3 foot = Vector3.Lerp(a, b, (localZ - zone.path[segment - 1][1]) / (zone.path[segment][1] - zone.path[segment - 1][1]));
                    Vector3 forward = (b - a).normalized;
                    player.transform.SetPositionAndRotation(foot + Vector3.up * .08f, Quaternion.LookRotation(forward));
                    camera.transform.position = player.transform.position - forward * 5.2f + Vector3.up * 3.22f;
                    camera.transform.rotation = Quaternion.LookRotation(forward) * Quaternion.Euler(19, 0, 0);
                    camera.Render(); RenderTexture.active = rt;
                    png.ReadPixels(new Rect(0, 0, 1440, 810), 0, 0); png.Apply();
                    File.WriteAllBytes(Review + "/" + (zone.index + 1).ToString("00") + "_" + zone.biome + "_Game.png", png.EncodeToPNG());
                }
                player.transform.SetPositionAndRotation(playerPosition, playerRotation);
                camera.transform.SetPositionAndRotation(cameraPosition, cameraRotation);
                camera.Render(); RenderTexture.active = rt; png.ReadPixels(new Rect(0, 0, 1440, 810), 0, 0); png.Apply();
                File.WriteAllBytes(Review + "/00_Hub_After.png", png.EncodeToPNG());
            }
            finally
            {
                cc.enabled = enabled; player.transform.SetPositionAndRotation(playerPosition, playerRotation);
                camera.transform.SetPositionAndRotation(cameraPosition, cameraRotation); camera.targetTexture = previousTarget;
                RenderTexture.active = previous; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(png);
            }
            CaptureAerials(plan);
        }

        static void CaptureAerials(Plan plan)
        {
            var go = new GameObject("__Temporary Aerial Camera"); go.hideFlags = HideFlags.HideAndDontSave;
            var camera = go.AddComponent<Camera>(); camera.orthographic = true; camera.orthographicSize = 151;
            camera.cameraType = CameraType.Preview;
            camera.scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            camera.nearClipPlane = .1f; camera.farClipPlane = 900; camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.15f, .21f, .25f);
            var rt = RenderTexture.GetTemporary(1500, 1400, 24, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active; camera.targetTexture = rt;
            bool previousFog = RenderSettings.fog;
            var png = new Texture2D(1500, 1400, TextureFormat.RGB24, false);
            try
            {
                // Keep the gameplay atmosphere intact; distant fog would hide a 250m aerial diagram.
                RenderSettings.fog = false;
                foreach (var zone in plan.zones)
                {
                    var center = new Vector3(0, 0, zone.startZ + 125);
                    camera.transform.position = center + new Vector3(105, 255, -105); camera.transform.LookAt(center);
                    camera.Render(); camera.Render(); RenderTexture.active = rt; png.ReadPixels(new Rect(0, 0, 1500, 1400), 0, 0); png.Apply();
                    File.WriteAllBytes(Review + "/" + (zone.index + 1).ToString("00") + "_" + zone.biome + "_Aerial.png", png.EncodeToPNG());
                }
            }
            finally { RenderSettings.fog = previousFog; RenderTexture.active = previous; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(png); Object.DestroyImmediate(go); }
        }
    }
}
