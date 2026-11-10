using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    // Authoring and isolated previews only. Never assigns the shader to existing materials or scene objects.
    public static class AtlasWorldStudsSetup
    {
        const string ShaderPath = "Assets/Game/Shaders/AtlasWorldStuds.shader";
        const string MaterialPath = "Assets/Game/Materials/WorldStuds/AtlasWorldStuds.mat";
        const string Request = "Library/WorldStuds/Request.txt";
        const string Output = "Captures/AtlasWorldStuds";

        [InitializeOnLoadMethod]
        static void ResumeRequestedAuthoring()
        {
            if (File.Exists(Request)) EditorApplication.delayCall += RunRequested;
        }

        static void RunRequested()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            { EditorApplication.delayCall += RunRequested; return; }
            if (!File.Exists(Request)) return;
            File.Delete(Request);
            CreateExampleAndPreview();
        }

        [MenuItem("Tools/Materials/Create Atlas World Studs Example And Preview")]
        public static void CreateExampleAndPreview()
        {
            var report = new StringBuilder();
            Directory.CreateDirectory(Output);
            try
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode)
                    throw new InvalidOperationException("Author the material outside Play Mode.");
                var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
                if (!shader) throw new InvalidOperationException("Atlas World Studs shader is missing.");
                CheckShader(shader, report);
                var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
                if (!material)
                {
                    if (!AssetDatabase.IsValidFolder("Assets/Game/Materials/WorldStuds"))
                        AssetDatabase.CreateFolder("Assets/Game/Materials", "WorldStuds");
                    material = new Material(shader) { enableInstancing = true };
                    material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(
                        "Assets/Game/Art/Characters/Brainrots/Textures/ImphenziaPixPal_BaseColor.png"));
                    material.SetTexture("_StudNormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>(
                        "Assets/Game/Art/ForestExploration/Soft studs normal.png"));
                    AssetDatabase.CreateAsset(material, MaterialPath);
                    AssetDatabase.SaveAssetIfDirty(material);
                }
                RenderExample(material, report);
                CheckShader(shader, report); // Rendering compiles the actually used variants too.

                MethodInfo batcher = typeof(ShaderUtil).GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                    .FirstOrDefault(m => m.Name == "GetSRPBatcherCompatibilityCode" && m.GetParameters().Length == 2);
                if (batcher != null)
                {
                    int result = (int)batcher.Invoke(null, new object[] { shader, 0 });
                    report.AppendLine("SRP Batcher compatibility code: " + result);
                    if (result != 0)
                    {
                        var reason = typeof(ShaderUtil).GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                            .FirstOrDefault(m => m.Name == "GetSRPBatcherCompatibilityIssueReason" && m.GetParameters().Length == 3);
                        if (reason != null) report.AppendLine("Batcher issue: " + reason.Invoke(null, new object[] { shader, 0, result }));
                        throw new InvalidOperationException("Shader is not SRP Batcher compatible.");
                    }
                }
                foreach (string pass in new[] { "ForwardLit", "ShadowCaster", "DepthOnly", "DepthNormals" })
                    if (material.FindPass(pass) < 0) throw new InvalidOperationException("Missing pass: " + pass);
                report.AppendLine("PASS: forward/shadow/depth/depth-normal passes present; GPU instancing enabled.");
                report.AppendLine("PASS: example material created; original materials and active scene not edited.");
                report.AppendLine("RESULT: PASS (Editor render; no WebGL build performed)");
            }
            catch (Exception error)
            {
                report.AppendLine("RESULT: FAIL\n" + error);
                Debug.LogException(error);
            }
            finally
            {
                File.WriteAllText(Output + "/Validation.txt", report.ToString());
            }
        }

        static void CheckShader(Shader shader, StringBuilder report)
        {
            var messages = ShaderUtil.GetShaderMessages(shader);
            foreach (var message in messages)
                report.AppendLine(message.severity + ": " + message.message + " at line " + message.line);
            if (!shader.isSupported || messages.Any(m => m.severity.ToString() == "Error"))
                throw new InvalidOperationException("Shader compilation failed; see shader messages above.");
            report.AppendLine("PASS: " + shader.name + " supported; shader compiler errors=0.");
        }

        static void RenderExample(Material source, StringBuilder report)
        {
            var preview = new PreviewRenderUtility();
            var owned = new List<Object>();
            var root = new GameObject("World studs isolated preview");
            preview.AddSingleGO(root);
            try
            {
                preview.ambientColor = new Color(.3f, .32f, .36f);
                preview.lights[0].intensity = 1.15f;
                preview.lights[0].transform.rotation = Quaternion.Euler(42, -35, 0);
                preview.lights[1].intensity = .3f;
                preview.lights[1].transform.rotation = Quaternion.Euler(20, 145, 0);
                var scales = new[] { Vector3.one, new Vector3(4, 1, 1), new Vector3(1, 3, 1),
                    new Vector3(2.5f, 1, 2), new Vector3(-2.5f, 1, 1.5f), new Vector3(3, 1, 1) };
                var positions = new[] { new Vector3(-4, .5f, -2.5f), new Vector3(0, .5f, -2.5f), new Vector3(4, 1.5f, -2.5f),
                    new Vector3(-3.8f, .5f, 1.7f), new Vector3(0, .5f, 1.7f), new Vector3(4, .5f, 1.7f) };
                for (int i = 0; i < scales.Length; i++)
                {
                    var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    cube.name = "Scale " + scales[i]; cube.transform.SetParent(root.transform, false);
                    cube.transform.localPosition = positions[i]; cube.transform.localScale = scales[i];
                    if (i == 3) cube.transform.localRotation = Quaternion.Euler(0, 35, 0);
                    var mesh = Object.Instantiate(cube.GetComponent<MeshFilter>().sharedMesh); owned.Add(mesh);
                    mesh.uv = Enumerable.Repeat(new Vector2(.13f + .07f * i, .88f), mesh.vertexCount).ToArray();
                    cube.GetComponent<MeshFilter>().sharedMesh = mesh;
                    var material = new Material(source); owned.Add(material);
                    if (i == 5) material.SetFloat("_StudSpace", 1);
                    cube.GetComponent<MeshRenderer>().sharedMaterial = material;
                }
                preview.camera.orthographic = true; preview.camera.orthographicSize = 5;
                preview.camera.nearClipPlane = .1f; preview.camera.farClipPlane = 60;
                preview.camera.clearFlags = CameraClearFlags.SolidColor;
                preview.camera.backgroundColor = new Color(.11f, .14f, .19f);
                preview.camera.transform.position = new Vector3(10, 9, -16);
                preview.camera.transform.LookAt(new Vector3(0, .6f, 0));
                preview.BeginStaticPreview(new Rect(0, 0, 1440, 900));
                preview.Render(true);
                var texture = preview.EndStaticPreview();
                File.WriteAllBytes(Output + "/ScaleAndRotation.png", texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                report.AppendLine("Rendered: 1x1x1, 4x1x1, 1x3x1, rotated 2.5x1x2, mirrored -2.5x1x1.5, World 3x1x1.");
            }
            finally
            {
                preview.Cleanup();
                foreach (var item in owned) if (item) Object.DestroyImmediate(item);
            }
        }
    }
}
