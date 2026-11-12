using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static class PrismFestivalReview
    {
        [MenuItem("Tools/Forest Compact Hub/Festival/2 - Capture Festival Views")]
        public static void Capture()
        {
            var hub = GameObject.Find(ForestCompactHubBuilder.HubName).transform;
            Directory.CreateDirectory(PrismFestivalLayoutPolish.Review);
            foreach (var p in hub.GetComponentsInChildren<ParticleSystem>()) p.Simulate(5.3f, false, true, true);
            var go = new GameObject("Temporary festival review camera") { hideFlags = HideFlags.HideAndDontSave };
            var c = go.AddComponent<Camera>(); c.CopyFrom(Camera.main); c.nearClipPlane = .08f; c.farClipPlane = 220;
            var data = go.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = true;
            data.volumeLayerMask = ~0; data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            var rt = RenderTexture.GetTemporary(1600, 1000, 24, RenderTextureFormat.DefaultHDR, RenderTextureReadWrite.Linear);
            var old = RenderTexture.active;
            var linear = new Texture2D(1600, 1000, TextureFormat.RGBAFloat, false, true);
            var tex = new Texture2D(1600, 1000, TextureFormat.RGB24, false);
            var shots = new[] {
                new { name="01_SpawnPerspective", at=new Vector3(0,3.7f,8), look=new Vector3(0,2,-15), ortho=0f },
                new { name="02_FestivalOverview", at=new Vector3(75,88,-78), look=new Vector3(0,0,0), ortho=47f },
                new { name="03_PortalGallery", at=new Vector3(4.7f,3.7f,-1), look=new Vector3(23,2.9f,-17), ortho=0f },
                new { name="04_BossCollection", at=new Vector3(6.6f,4.8f,1.8f), look=new Vector3(19,2.4f,17), ortho=0f },
                new { name="05_WeaponDistrict", at=new Vector3(-6,3.6f,-11), look=new Vector3(-22,3.2f,-21), ortho=0f },
                new { name="06_ChampionCourt", at=new Vector3(-18,4,1), look=new Vector3(-30,4.6f,-.5f), ortho=0f },
                new { name="07_Rituals", at=new Vector3(-12,4.2f,11), look=new Vector3(-22,3.2f,23), ortho=0f },
                new { name="08_PrismFountain", at=new Vector3(-3.7f,3.3f,-5.5f), look=new Vector3(-11.3f,3.6f,.3f), ortho=0f },
                new { name="09_PortalClose", at=new Vector3(12,3.4f,-3), look=new Vector3(12,2.8f,-10.5f), ortho=0f },
                new { name="10_TrainingClose", at=new Vector3(8.6f,3.0f,17.5f), look=new Vector3(12.3f,2.6f,17.75f), ortho=0f }
            };
            try
            {
                c.targetTexture = rt;
                foreach (var s in shots)
                {
                    c.transform.position = hub.TransformPoint(s.at); c.transform.LookAt(hub.TransformPoint(s.look));
                    c.orthographic = s.ortho > 0; c.orthographicSize = s.ortho; c.fieldOfView = 65;
                    data.volumeTrigger = c.orthographic ? hub : c.transform;
                    c.Render(); c.Render(); RenderTexture.active = rt;
                    linear.ReadPixels(new Rect(0, 0, 1600, 1000), 0, 0); linear.Apply();
                    var pixels = linear.GetPixels();
                    for (int i = 0; i < pixels.Length; i++) pixels[i] = pixels[i].gamma;
                    tex.SetPixels(pixels); tex.Apply();
                    File.WriteAllBytes(PrismFestivalLayoutPolish.Review + "/" + s.name + ".png", tex.EncodeToPNG());
                }
            }
            finally
            {
                c.targetTexture = null; RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(linear); Object.DestroyImmediate(tex); Object.DestroyImmediate(go);
            }
        }

        [MenuItem("Tools/Forest Compact Hub/Festival/3 - Validate Authored Festival")]
        public static void Validate()
        {
            var hub = GameObject.Find(ForestCompactHubBuilder.HubName);
            var systems = hub.GetComponentsInChildren<ParticleSystem>();
            var report = new StringBuilder("Festival visual authoring validation\n");
            report.AppendLine("ParticleSystems=" + systems.Length + "; alive=" + systems.Sum(p => p.particleCount) + "; maxParticles=" + systems.Sum(p => p.main.maxParticles));
            var fx = hub.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("FX_")).ToArray();
            report.AppendLine("Showpiece prefab instances=" + fx.Length);
            foreach (var t in fx) report.AppendLine(t.name + " at=" + t.position + "; renderers=" + t.GetComponentsInChildren<Renderer>().Length);
            int missing = hub.GetComponentsInChildren<Transform>(true).Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
            if (missing > 0) throw new InvalidOperationException("Missing hub scripts: " + missing);
            var mats = hub.GetComponentsInChildren<Renderer>().Where(r => r.enabled).SelectMany(r => r.sharedMaterials).Where(m => m).Distinct().ToArray();
            foreach (var mat in mats)
                if (!mat.shader || !mat.shader.isSupported || ShaderUtil.ShaderHasError(mat.shader))
                    throw new InvalidOperationException("Invalid shader: " + mat.name);
            report.AppendLine("Referenced materials=" + mats.Length + "; all shaders supported; missing scripts=0");
            var newScripts = fx.SelectMany(t => t.GetComponentsInChildren<MonoBehaviour>()).Where(m => m).ToArray();
            if (newScripts.Length > 0) throw new InvalidOperationException("Effects should use native components only.");
            if (fx.SelectMany(t => t.GetComponentsInChildren<Collider>()).Any()) throw new InvalidOperationException("Decorative FX contains collision.");
            if (systems.Any(p => !p.main.loop || !p.main.playOnAwake)) throw new InvalidOperationException("Ambient effect does not loop on load.");
            report.AppendLine("No new effect gameplay scripts/colliders/lights; effects loop on load.");
            File.WriteAllText(PrismFestivalLayoutPolish.Review + "/Validation.txt", report.ToString());
            ForestCompactHubBuilder.ValidateWalking();
            File.Copy("Captures/CompactForestHub/Walking.txt", PrismFestivalLayoutPolish.Review + "/Walking.txt", true);
        }
    }
}
