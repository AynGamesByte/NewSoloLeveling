using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static partial class ForestCompactHubBuilder
    {
        const string Captures = "Captures/CompactForestHub";

        [MenuItem("Tools/Forest Compact Hub/2 - Validate Native Walking Routes")]
        public static void ValidateWalking()
        {
            var hub = GameObject.Find(HubName);
            if (!hub || EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Validate the authored hub in Edit Mode.");
            var report = new StringBuilder("Compact Prism hub — native Editor traversal\n");
            var errors = new List<string>();
            var template = Object.FindFirstObjectByType<PlayerController>().GetComponent<CharacterController>();
            var probe = new GameObject("Temporary compact hub walking probe") { hideFlags = HideFlags.HideAndDontSave, layer = 9 };
            var cc = probe.AddComponent<CharacterController>();
            cc.height = template.height; cc.radius = template.radius; cc.center = template.center;
            cc.skinWidth = template.skinWidth; cc.stepOffset = template.stepOffset; cc.slopeLimit = template.slopeLimit;
            // CharacterController-vs-controller resolution can ignore individual
            // Physics.IgnoreCollision pairs after a warp. Isolate the temporary
            // actor layer while the synchronous Editor-only walk runs, then restore it.
            bool actorLayerIgnored = Physics.GetIgnoreLayerCollision(9, 9);
            Physics.IgnoreLayerCollision(9, 9, true);
            int moves = 0; float distance = 0;
            try
            {
                Physics.SyncTransforms();
                const float cell = .75f, x0 = -38, z0 = -30;
                const int width = 103, depth = 108;
                int count = width * depth;
                var free = new bool[count]; var ground = new float[count]; var parent = Enumerable.Repeat(-2, count).ToArray();
                float queryRadius = cc.radius + .025f;
                for (int z = 0; z < depth; z++)
                for (int x = 0; x < width; x++)
                {
                    int index = z * width + x;
                    Vector3 at = hub.transform.TransformPoint(new Vector3(x0 + x * cell, 3, z0 + z * cell));
                    if (!Physics.Raycast(at, Vector3.down, out var hit, 5, 1 << 10, QueryTriggerInteraction.Ignore)
                        || hit.normal.y < .7f || hit.point.y < -.1f || hit.point.y > .45f) continue;
                    ground[index] = hit.point.y + .08f;
                    Vector3 bottom = new Vector3(at.x, ground[index] + cc.radius + cc.stepOffset + .035f, at.z);
                    Vector3 top = new Vector3(at.x, ground[index] + cc.height - cc.radius, at.z);
                    free[index] = !Physics.CheckCapsule(bottom, top, queryRadius, 1 << 10, QueryTriggerInteraction.Ignore);
                }
                Func<int, Vector3> position = i => hub.transform.TransformPoint(new Vector3(x0 + (i % width) * cell, ground[i], z0 + (i / width) * cell));
                Func<Vector3, bool, int> nearest = (target, reachedOnly) =>
                {
                    int best = -1; float square = .8f * .8f;
                    for (int i = 0; i < count; i++)
                    {
                        if (!free[i] || reachedOnly && parent[i] == -2) continue;
                        Vector3 p = position(i); float dx = p.x - target.x, dz = p.z - target.z;
                        float d = dx * dx + dz * dz;
                        if (d < square) { square = d; best = i; }
                    }
                    return best;
                };
                Vector3 spawn = hub.transform.Find("PlayerSpawn_CompactHub").position;
                int start = nearest(spawn, false);
                if (start < 0) throw new InvalidOperationException("Arrival pad has no player-sized walkable start.");
                var queue = new Queue<int>(); queue.Enqueue(start); parent[start] = -1;
                while (queue.Count > 0)
                {
                    int current = queue.Dequeue(), x = current % width, z = current / width;
                    foreach (int next in new[] { x > 0 ? current - 1 : -1, x + 1 < width ? current + 1 : -1,
                        z > 0 ? current - width : -1, z + 1 < depth ? current + width : -1 })
                    {
                        if (next < 0 || !free[next] || parent[next] != -2 || Mathf.Abs(ground[next] - ground[current]) > cc.stepOffset) continue;
                        parent[next] = current; queue.Enqueue(next);
                    }
                }

                var layout = hub.transform.Find("CompactPrism_Hub_Layout");
                var targets = PrismHubBuilder.GetCompactPrismWalkTargets(layout).ToList();
                targets.Add(hub.transform.Find("ForestExit_Destination"));
                foreach (var target in targets)
                {
                    int goal = nearest(target.position, true);
                    if (goal < 0) { errors.Add(target.name + ": no reachable player-sized approach"); continue; }
                    var indices = new List<int>();
                    for (int i = goal; i >= 0; i = parent[i]) indices.Add(i);
                    indices.Reverse();
                    var path = new List<Vector3> { spawn, position(start) };
                    for (int i = 1; i + 1 < indices.Count; i++)
                        if (indices[i] - indices[i - 1] != indices[i + 1] - indices[i]) path.Add(position(indices[i]));
                    path.Add(position(goal));
                    cc.enabled = false; probe.transform.position = spawn + Vector3.up * .12f; cc.enabled = true;
                    bool passed = Walk(cc, path, ref moves, ref distance);
                    if (passed && target.name == "ForestExit_Destination")
                    {
                        path.Reverse(); passed = Walk(cc, path, ref moves, ref distance);
                    }
                    report.AppendLine(target.name + ": " + (passed ? "PASS" : "FAIL at " + probe.transform.position));
                    if (!passed) errors.Add(target.name + " blocked at " + probe.transform.position);
                }
                int slots = layout.GetComponentsInChildren<Transform>(true).Count(t => t.name.StartsWith("ProjectionSlot_", StringComparison.Ordinal));
                int reserves = layout.GetComponentsInChildren<Transform>(true).Count(t => t.name.StartsWith("ExpansionSlot_", StringComparison.Ordinal));
                int portals = layout.Find("SixWorldPortalGallery").childCount;
                if (slots != 8 || reserves != 8 || portals != 6) errors.Add("Collection/portal counts differ from the source hub.");
                int missing = hub.GetComponentsInChildren<Transform>(true).Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
                if (missing != 0) errors.Add("Hub contains missing scripts: " + missing);
                report.AppendLine("Projected bosses=" + slots + "; reserved plots=" + reserves + "; portals=" + portals + "; missing scripts=" + missing);
                report.AppendLine("Controller height=" + cc.height + ", radius=" + cc.radius + ", step=" + cc.stepOffset);
                report.AppendLine("Grid reachable cells=" + parent.Count(p => p != -2) + "; native moves=" + moves + "; travel=" + distance.ToString("F1") + "m");
                report.AppendLine(errors.Count == 0 ? "RESULT: PASS" : "RESULT: FAIL\n" + string.Join("\n", errors));
            }
            finally
            {
                Physics.IgnoreLayerCollision(9, 9, actorLayerIgnored);
                Object.DestroyImmediate(probe);
                Directory.CreateDirectory(Captures); File.WriteAllText(Captures + "/Walking.txt", report.ToString());
            }
            if (errors.Count > 0) throw new InvalidOperationException(string.Join("; ", errors));
        }

        static bool Walk(CharacterController cc, List<Vector3> path, ref int moves, ref float travelled)
        {
            foreach (var target in path)
            {
                int limit = 1000, stuck = 0;
                while (Vector2.Distance(new Vector2(cc.transform.position.x, cc.transform.position.z), new Vector2(target.x, target.z)) > .18f)
                {
                    Vector3 delta = target - cc.transform.position; delta.y = 0;
                    Vector3 before = cc.transform.position;
                    cc.Move(delta.normalized * Mathf.Min(.14f, delta.magnitude) + Vector3.down * .14f);
                    Vector3 actual = cc.transform.position - before;
                    moves++; travelled += actual.magnitude;
                    if (actual.x * actual.x + actual.z * actual.z < .0001f) stuck++; else stuck = 0;
                    if (cc.transform.position.y < -.25f || stuck > 5 || --limit == 0) return false;
                }
            }
            return true;
        }

        [MenuItem("Tools/Forest Compact Hub/3 - Capture Authored Hub")]
        public static void CaptureHub()
        {
            var hub = GameObject.Find(HubName);
            if (!hub) throw new InvalidOperationException("Place the compact hub first.");
            Directory.CreateDirectory(Captures);
            var go = new GameObject("Temporary compact hub camera") { hideFlags = HideFlags.HideAndDontSave };
            var camera = go.AddComponent<Camera>(); camera.CopyFrom(Camera.main);
            camera.nearClipPlane = .08f; camera.farClipPlane = 200;
            var data = go.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            data.requiresColorOption = CameraOverrideOption.Off; data.requiresDepthOption = CameraOverrideOption.Off;
            data.volumeTrigger = hub.transform; data.volumeLayerMask = ~0;
            var rt = RenderTexture.GetTemporary(1600, 1000, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previous = RenderTexture.active; var pixels = new Texture2D(1600, 1000, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = rt;
                var shots = new[]
                {
                    new {name="01_Arrival", at=new Vector3(0,3.3f,-31.2f), look=new Vector3(0,1.3f,-6), ortho=0f},
                    new {name="02_RectangularOverview",at=new Vector3(76,90,-78),look=new Vector3(0,0,4),ortho=46f},
                    new {name="03_TopLayout",at=new Vector3(0,110,8),look=new Vector3(0,0,8),ortho=46f},
                    new {name="04_Portals",at=new Vector3(-22,4,-4),look=new Vector3(-21,3,23),ortho=0f},
                    new {name="05_Training",at=new Vector3(6,5,-8),look=new Vector3(25,2,9),ortho=0f},
                    new {name="06_Market",at=new Vector3(1,4,-9),look=new Vector3(-28,3,-23),ortho=0f},
                    new {name="07_ExitToForest",at=new Vector3(0,3,22),look=new Vector3(0,2,54),ortho=0f},
                    new {name="08_ReturnToHub",at=new Vector3(0,5,48),look=new Vector3(0,2,-14),ortho=0f}
                };
                foreach (var shot in shots)
                {
                    data.volumeTrigger = shot.ortho > 0 ? hub.transform : camera.transform;
                    camera.orthographic = shot.ortho > 0; camera.orthographicSize = shot.ortho;
                    camera.fieldOfView = 60;
                    camera.transform.position = hub.transform.TransformPoint(shot.at);
                    Vector3 look = hub.transform.TransformPoint(shot.look);
                    camera.transform.rotation = Quaternion.LookRotation(look - camera.transform.position,
                        shot.name == "03_TopLayout" ? Vector3.forward : Vector3.up);
                    camera.Render(); camera.Render(); RenderTexture.active = rt;
                    pixels.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); pixels.Apply();
                    File.WriteAllBytes(Captures + "/" + shot.name + ".png", pixels.EncodeToPNG());
                }
            }
            finally
            {
                camera.targetTexture = null; RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(pixels); Object.DestroyImmediate(go);
            }
        }

        [MenuItem("Tools/Forest Compact Hub/4 - Save Validated Forest Scene")]
        public static void SaveValidatedScene()
        {
            ValidateWalking();
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ForestScene || !GameObject.Find(HubName)) throw new InvalidOperationException("Unexpected scene.");
            EditorSceneManager.SaveScene(scene);
        }
    }
}
