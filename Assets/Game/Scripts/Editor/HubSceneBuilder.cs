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
    // Editor-time authoring. Saved scene contains ordinary, editable prefab instances only.
    public static partial class HubSceneBuilder
    {
        const string HubRoot = "Assets/Prefabs/Hub/StarlightGarden";
        const string HubScene = "Assets/Game/Scenes/StarlightHub.unity";
        const string Palette = "Assets/Prefabs/Base/BiomePalette";
        const string NatureRoot = "Assets/Prefabs/Nature/CubeBiomes";
        const string Review = "Captures/StarlightHub";
        static Scene workshop;
        static readonly Dictionary<string, GameObject> palette = new Dictionary<string, GameObject>();
        static readonly Dictionary<string, Material> glows = new Dictionary<string, Material>();
        static Font signFont;

        static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = path.Substring(0, path.LastIndexOf('/'));
            Folder(parent); AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static Transform G(Transform parent, string name)
        {
            var go = new GameObject(name) { layer = 10 };
            if (parent) go.transform.SetParent(parent, false);
            else if (workshop.IsValid()) SceneManager.MoveGameObjectToScene(go, workshop);
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go.transform;
        }

        static GameObject B(Transform parent, string name, string color, Vector3 pos, Vector3 size,
            Vector3 rotation = default, bool solid = false)
        {
            if (!palette.TryGetValue(color, out var prefab))
            {
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Palette + "/" + color + ".prefab");
                if (!prefab) throw new InvalidOperationException("Missing existing palette cube: " + color);
                palette[color] = prefab;
            }
            var t = G(parent, name);
            t.localPosition = pos; t.localScale = size; t.localRotation = Quaternion.Euler(rotation);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = prefab.GetComponent<MeshFilter>().sharedMesh;
            var r = t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = prefab.GetComponent<MeshRenderer>().sharedMaterial;
            r.receiveShadows = true;
            r.shadowCastingMode = size.magnitude > .65f ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            if (solid) t.gameObject.AddComponent<BoxCollider>();
            return t.gameObject;
        }

        static GameObject Glow(Transform p, string name, string color, Vector3 pos, Vector3 size, Vector3 rotation = default)
        {
            string key = color.ToLowerInvariant();
            string swatch = key.Contains("gold") || key.Contains("amber") ? "Gold03" : key.Contains("purple") || key.Contains("violet") ? "Purple03"
                : key.Contains("lava") || key.Contains("orange") || key.Contains("red") ? "Lava03" : key.Contains("green") ? "Green04" : "Ice03";
            var go = B(p, name, swatch, pos, size, rotation);
            if (!glows.TryGetValue(swatch, out var mat))
            {
                string path = HubRoot + "/Materials/Glow_" + swatch + ".mat";
                mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!mat)
                {
                    mat = new Material(go.GetComponent<Renderer>().sharedMaterial) { name = "HubGlow_" + swatch };
                    Color emission = swatch == "Gold03" ? new Color(1, .56f, .08f) : swatch == "Purple03" ? new Color(.64f, .19f, 1)
                        : swatch == "Lava03" ? new Color(1, .23f, .04f) : swatch == "Green04" ? new Color(.22f, 1, .35f) : new Color(.12f, .83f, 1);
                    mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", emission * 1.2f);
                    AssetDatabase.CreateAsset(mat, path);
                }
                glows[swatch] = mat;
            }
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        static void Ray(Transform p, string name, string color, Vector3 a, Vector3 b, float width = .15f)
        {
            var go = B(p, name, color, (a + b) * .5f, new Vector3(width, Vector3.Distance(a, b), width));
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
        }

        static GameObject Label(Transform p, string name, string text, Vector3 pos, float fontSize = 1,
            Color? color = null, float yaw = 0)
        {
            var t = G(p, name); t.localPosition = pos; t.localRotation = Quaternion.Euler(0, yaw, 0);
            if (!signFont || !signMaterial) PrepareSigns();
            var tm = t.gameObject.AddComponent<TextMesh>();
            tm.text = text; tm.font = signFont; tm.fontSize = 0;
            tm.characterSize = fontSize / 9.6f; tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center; tm.color = color ?? new Color(1, .94f, .78f);
            tm.GetComponent<MeshRenderer>().sharedMaterial = signMaterial;
            tm.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            tm.GetComponent<MeshRenderer>().receiveShadows = false;
            return t.gameObject;
        }

        static Transform Anchor(Transform p, string name, Vector3 pos)
        {
            var t = G(p, name); t.localPosition = pos;
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0); return t;
        }

        static GameObject Nature(Transform p, string biome, string category, int variant, Vector3 pos, float scale = 1, float yaw = 0)
        {
            string dir = NatureRoot + "/" + biome + "/" + category;
            var paths = AssetDatabase.FindAssets("t:Prefab", new[] { dir }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(x => x).ToArray();
            if (paths.Length == 0) throw new InvalidOperationException("No nature prefabs: " + dir);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(paths[Mathf.Abs(variant - 1) % paths.Length]);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, p);
            go.transform.localPosition = pos; go.transform.localRotation = Quaternion.Euler(0, yaw, 0); go.transform.localScale = Vector3.one * scale;
            PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
            foreach(var collider in go.GetComponentsInChildren<BoxCollider>(true))
            {
                var s=collider.transform.lossyScale;
                if(s.x<0||s.y<0||s.z<0) Object.DestroyImmediate(collider);
            }
            return go;
        }

        // Keep every source cube and collider editable, while shipping one mesh per shared material per prefab.
        static void Bake(Transform root, string name)
        {
            var old = root.Find("Baked_Geometry"); if (old) Object.DestroyImmediate(old.gameObject);
            // Keep the authored lock visual independently editable and switchable.
            foreach(var seal in root.GetComponentsInChildren<Transform>(true)
                .Where(t=>t!=root&&t.name=="Closed_Seal_Disable_When_Unlocked").ToArray()) Bake(seal,name+"_ClosedSeal");
            var filters = root.GetComponentsInChildren<MeshFilter>(true)
                .Where(f => f.sharedMesh && f.GetComponent<MeshRenderer>() && f.GetComponent<MeshRenderer>().sharedMaterial
                    && !f.GetComponentsInParent<Transform>(true).Any(t => t.name == "Baked_Geometry")
                    && !f.GetComponentsInParent<Transform>(true).Any(t => t!=root&&t.name=="Closed_Seal_Disable_When_Unlocked")
                    && !IsNestedHubPart(f.gameObject, root.gameObject)).ToArray();
            var target = G(root, "Baked_Geometry");
            int i = 0;
            foreach (var group in filters.GroupBy(f => f.GetComponent<MeshRenderer>().sharedMaterial))
            {
                var combine = group.Select(f => new CombineInstance { mesh = f.sharedMesh,
                    transform = root.worldToLocalMatrix * f.transform.localToWorldMatrix }).ToArray();
                string meshPath = HubRoot + "/Meshes/" + name + "_" + i + ".asset";
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                if (!mesh) { mesh = new Mesh { name = name + "_" + i }; AssetDatabase.CreateAsset(mesh, meshPath); }
                mesh.Clear(); mesh.indexFormat = IndexFormat.UInt32; mesh.CombineMeshes(combine, true, true); mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
                var part = G(target, "Atlas mesh " + i++);
                part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = part.gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = group.Key;
                r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                if (group.Key.name.StartsWith("HubGlow")) r.shadowCastingMode = ShadowCastingMode.Off;
                foreach (var f in group) f.GetComponent<MeshRenderer>().enabled = false;
            }
        }

        static bool IsNestedHubPart(GameObject child, GameObject root)
        {
            var nearest = PrefabUtility.GetNearestPrefabInstanceRoot(child);
            return nearest && nearest != root && PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(nearest).StartsWith(HubRoot + "/");
        }

        static void Save(Transform root, string name)
        {
            Bake(root, name);
            PrefabUtility.SaveAsPrefabAsset(root.gameObject, HubRoot + "/" + name + ".prefab");
            Object.DestroyImmediate(root.gameObject);
        }

        static Transform Place(Transform p, string name, Vector3 pos, float yaw = 0, float scale = 1)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(HubRoot + "/" + name + ".prefab");
            if (!asset) throw new InvalidOperationException("Missing Hub prefab: " + name);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, p);
            go.transform.localPosition = pos; go.transform.localRotation = Quaternion.Euler(0, yaw, 0); go.transform.localScale = Vector3.one * scale;
            PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform); return go.transform;
        }

        [MenuItem("Tools/Starlight Hub/Rebake Selected Prefab From Editable Cubes")]
        public static void RebakeSelected()
        {
            var selected = Selection.activeGameObject;
            string path = selected ? AssetDatabase.GetAssetPath(selected) : "";
            if (!path.StartsWith(HubRoot + "/") || !path.EndsWith(".prefab"))
                throw new InvalidOperationException("Select one StarlightGarden prefab asset in the Project window.");
            var root = PrefabUtility.LoadPrefabContents(path);
            try { Bake(root.transform, Path.GetFileNameWithoutExtension(path)); PrefabUtility.SaveAsPrefabAsset(root, path); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
        }
    }
}
