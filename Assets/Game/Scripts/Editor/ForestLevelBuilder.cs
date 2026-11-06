using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    // Editor-only, explicit file commands. Nothing generates at runtime.
    [InitializeOnLoad]
    public static partial class ForestLevelBuilder
    {
        const string ModelPath = "Assets/Game/Art/Nature/Nature_Extracted.fbx";
        const string Output = "Library/ForestLevel";
        static double nextPoll;
        static ForestLevelBuilder() { EditorApplication.update += Poll; }
        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < nextPoll || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            nextPoll = EditorApplication.timeSinceStartup + .6;
            const string commandPath = "Library/ForestLevel.command";
            if (!File.Exists(commandPath)) return;
            string command = File.ReadAllText(commandPath).Trim();
            File.Delete(commandPath);
            Directory.CreateDirectory(Output);
            try
            {
                if (command == "inspect") Inspect();
                else RunCommand(command);
                File.WriteAllText(Output + "/status.txt", command + " completed " + DateTime.Now.ToString("s"));
            }
            catch (Exception ex)
            {
                File.WriteAllText(Output + "/status.txt", command + " FAILED\n" + ex);
                Debug.LogException(ex);
            }
        }
        static partial void RunCommand(string command);

        [MenuItem("Tools/Forest/Inspect Nature and Current Scene")]
        public static void Inspect()
        {
            Directory.CreateDirectory(Output);
            var s = new StringBuilder();
            s.AppendLine("SCENE " + SceneManager.GetActiveScene().path + " dirty=" + SceneManager.GetActiveScene().isDirty + " playing=" + EditorApplication.isPlaying);
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                s.AppendLine("ROOT " + root.name + " pos=" + root.transform.position + " active=" + root.activeSelf);
                foreach (var c in root.GetComponentsInChildren<Collider>(true)) s.AppendLine(" COLLIDER " + c.name + " " + c.GetType().Name + " bounds=" + c.bounds + " layer=" + c.gameObject.layer);
            }
            foreach (var p in Object.FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
            {
                var cc = p.GetComponent<CharacterController>();
                s.AppendLine($"PLAYER {p.name} pos={p.transform.position} scale={p.transform.lossyScale} height={cc.height} radius={cc.radius} center={cc.center} step={cc.stepOffset} baseRun={p.runSpeed} run={p.EffectiveRunSpeed}");
            }
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) s.AppendLine($"CAMERA {c.name} pos={c.transform.position} angles={c.transform.eulerAngles} fov={c.fieldOfView} far={c.farClipPlane}");
            s.AppendLine("PIPELINE " + GraphicsSettings.currentRenderPipeline);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (!model) throw new Exception("Nature model not imported");
            s.AppendLine("MODEL " + model.name + " rootScale=" + model.transform.localScale + " rotation=" + model.transform.eulerAngles);
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
            {
                var mf = t.GetComponent<MeshFilter>(); if (!mf) continue;
                var clone = Object.Instantiate(t.gameObject);
                clone.transform.position = Vector3.zero;
                // Preserve the imported node's orientation and scale during inspection.
                var rr = clone.GetComponent<Renderer>();
                s.AppendLine($"ASSET {t.name} localPos={t.localPosition:F3} rot={t.localEulerAngles:F2} scale={t.localScale:F3} worldRot={t.eulerAngles:F2} worldScale={t.lossyScale:F3} meshBounds={mf.sharedMesh.bounds} instanceBounds={rr.bounds} verts={mf.sharedMesh.vertexCount} submeshes={mf.sharedMesh.subMeshCount} materials=" + string.Join(",",rr.sharedMaterials.Select(m => m ? m.name : "NULL")));
                Object.DestroyImmediate(clone);
            }
            foreach (var m in AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Material>()) s.AppendLine($"MATERIAL {m.name} shader={m.shader.name} color={m.color} texture={m.mainTexture}");
            File.WriteAllText(Output + "/inspection.txt", s.ToString());
            Debug.Log("Forest inspection saved to " + Output);
        }
    }
}
