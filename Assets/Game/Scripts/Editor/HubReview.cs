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
    public static partial class HubSceneBuilder
    {
        struct HubView
        {
            public string name; public Vector3 position, target; public float fov;
            public HubView(string n,Vector3 p,Vector3 t,float f=60){name=n;position=p;target=t;fov=f;}
        }

        [MenuItem("Tools/Starlight Hub/3 - Capture Authored Location")]
        public static void CaptureHub()
        {
            RequireHub(); Directory.CreateDirectory(Review);
            var views=new[]{
                new HubView("01_Overview",new Vector3(87,67,-85),new Vector3(12,0,3),48),
                new HubView("02_Spawn_GameCamera",Camera.main.transform.position,Camera.main.transform.position+Camera.main.transform.forward*20),
                new HubView("03_TownSquare",new Vector3(19,12,-25),new Vector3(-3,3.1f,6),58),
                new HubView("04_WeaponMerchant",new Vector3(-12,3.3f,-7),new Vector3(-24,3.2f,-7),60),
                new HubView("05_PremiumAtelier",new Vector3(-9,3.3f,8),new Vector3(-24,3.1f,10),60),
                new HubView("06_HallOfChampions",new Vector3(-4,3.3f,-12),new Vector3(-15,4,-25),60),
                new HubView("07_PortalGallery",new Vector3(0,7,13),new Vector3(0,3.2f,34),72),
                new HubView("08_RestorativeSource",new Vector3(10,3.3f,-17),new Vector3(20,2.5f,-14),60),
                new HubView("09_Rebirth",new Vector3(12,3.3f,8),new Vector3(23,3.2f,13),60),
                new HubView("10_CollectorsGarden",new Vector3(59,14,-40),new Vector3(59,1,-5),60),
                new HubView("11_BaseFromBridge",new Vector3(38,3.3f,-4),new Vector3(58,1.3f,-4),60),
                new HubView("12_CollectionDetails",new Vector3(57,3.3f,-20),new Vector3(53,1.6f,-12),60),
                new HubView("13_VolcanoAndDead",new Vector3(17,3.3f,17),new Vector3(26,3,24),70),
                new HubView("14_ForestAndConifer",new Vector3(-18,3.3f,16),new Vector3(-26,3,25),70)};
            var go=new GameObject("Temporary Hub review camera"){hideFlags=HideFlags.HideAndDontSave};
            var c=go.AddComponent<Camera>();c.CopyFrom(Camera.main);
            var data=c.gameObject.AddComponent<UniversalAdditionalCameraData>();data.renderPostProcessing=true;data.antialiasing=AntialiasingMode.FastApproximateAntialiasing;
            var rt=RenderTexture.GetTemporary(1600,900,24);var prior=RenderTexture.active;var tex=new Texture2D(1600,900,TextureFormat.RGB24,false);
            var avatar=G(null,"Temporary scale reference — not saved");avatar.gameObject.hideFlags=HideFlags.HideAndDontSave;
            avatar.position=GameObject.Find("StarlightGarden_Hub/DesignAnchors_NoGameplay/PlayerSpawn").transform.position-Vector3.up*.06f;
            B(avatar,"Blue torso","Blue03",new Vector3(0,1.22f,0),new Vector3(.72f,.8f,.38f));
            B(avatar,"Cream head","Cream03",new Vector3(0,1.9f,0),new Vector3(.5f,.52f,.47f));
            foreach(float side in new[]{-1f,1f})
            {
                B(avatar,"Leg","Blue01",new Vector3(side*.19f,.43f,0),new Vector3(.34f,.82f,.38f));
                B(avatar,"Arm","Blue03",new Vector3(side*.52f,1.22f,0),new Vector3(.28f,.79f,.35f));
                B(avatar,"Hand","Cream03",new Vector3(side*.52f,.78f,0),new Vector3(.28f,.18f,.35f));
            }
            try
            {
                c.targetTexture=rt;
                foreach(var view in views)
                {
                    avatar.gameObject.SetActive(view.name.StartsWith("02_"));
                    c.fieldOfView=view.fov;c.transform.position=view.position;c.transform.LookAt(view.target);
                    c.Render();c.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1600,900),0,0);tex.Apply();
                    File.WriteAllBytes(Review+"/"+view.name+".png",tex.EncodeToPNG());
                }
            }
            finally{RenderTexture.active=prior;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);Object.DestroyImmediate(go);Object.DestroyImmediate(avatar.gameObject);}
        }

        static void RequireHub()
        {
            if(SceneManager.GetActiveScene().path!=HubScene||EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open StarlightHub in Edit Mode.");
        }

        [MenuItem("Tools/Starlight Hub/4 - Validate Layout And Prefabs")]
        public static void ValidateHub()
        {
            RequireHub();var report=new StringBuilder();var world=GameObject.Find("StarlightGarden_Hub");
            var errors=new List<string>();
            var renderers=world.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();
            var materials=renderers.SelectMany(r=>r.sharedMaterials).Distinct().ToArray();
            int triangles=renderers.Sum(r=>{var f=r.GetComponent<MeshFilter>();return f&&f.sharedMesh?f.sharedMesh.triangles.Length/3:0;});
            report.AppendLine("Starlight Hub — editor validation");
            report.AppendLine("Enabled mesh/text renderers: "+renderers.Length+"; shared materials: "+materials.Length+"; rendered mesh triangles: "+triangles);
            report.AppendLine("Runtime gameplay scripts under environment: "+world.GetComponentsInChildren<MonoBehaviour>(true).Count(m=>m));
            if(world.GetComponentsInChildren<MonoBehaviour>(true).Any(m=>m))errors.Add("Unexpected runtime script in environment");
            if(renderers.Any(r=>r.sharedMaterial==null||r.sharedMaterial.name=="Default-Material"))errors.Add("Unassigned/default material");
            var missingGlyphs=world.GetComponentsInChildren<TextMesh>(true)
                .SelectMany(t=>t.text.Where(ch=>!char.IsControl(ch)&&!t.font.HasCharacter(ch))).Distinct().ToArray();
            if(missingGlyphs.Length>0)errors.Add("Missing font glyphs: "+new string(missingGlyphs));
            var signs=AssetDatabase.LoadAssetAtPath<Material>(HubRoot+"/Fonts/HubSigns_Depth.mat");
            if(!signs||ShaderUtil.ShaderHasError(signs.shader))errors.Add("World sign shader error");
            int mirroredColliders=world.GetComponentsInChildren<BoxCollider>(true).Count(c=>{
                var s=c.transform.lossyScale;return s.x<0||s.y<0||s.z<0;});
            if(mirroredColliders>0)errors.Add("Mirrored BoxCollider transforms");
            report.AppendLine("Unsupported mirrored BoxColliders: "+mirroredColliders);
            report.AppendLine("Missing sign glyphs: "+missingGlyphs.Length+"; static font atlas and depth-tested sign shader checked.");
            int portalCount=world.transform.Find("PortalGallery_SixWorlds").childCount;
            int closed=world.GetComponentsInChildren<Transform>(true).Count(t=>t.name=="Closed_Seal_Disable_When_Unlocked");
            int slots=world.GetComponentsInChildren<Transform>(true).Count(t=>t.name.StartsWith("Active display slot"));
            int expansion=world.GetComponentsInChildren<Transform>(true).Count(t=>t.name.StartsWith("Expansion plot"));
            report.AppendLine("Portals: "+portalCount+"; closed seals: "+closed+"; active collection slots: "+slots+"; expansion plots: "+expansion);
            if(portalCount!=6||closed!=4||slots!=8||expansion!=8)errors.Add("Required count mismatch");
            Physics.SyncTransforms();
            // Use exactly the existing Player prefab's CharacterController dimensions.
            var probe=new GameObject("Temporary native controller probe"){hideFlags=HideFlags.HideAndDontSave};
            var cc=probe.AddComponent<CharacterController>();cc.height=2.1f;cc.radius=.39f;cc.center=new Vector3(0,1.05f,0);cc.stepOffset=.3f;cc.skinWidth=.035f;cc.slopeLimit=48;
            var paths=new Dictionary<string,Vector3[]>{
                {"Spawn to plaza west",new[]{V(0,-13),V(-5,-7),V(-7,0),V(-6,8),V(0,13)}},
                {"Spawn to plaza east",new[]{V(0,-13),V(5,-10),V(8,-5),V(7,4),V(5,11),V(0,16)}},
                {"Weapon merchant",new[]{V(-7,0),V(-15,0),V(-17,-5),V(-18,-7)}},
                {"Premium atelier",new[]{V(-7,0),V(-15,0),V(-15,10),V(-18,10)}},
                {"Hall of champions",new[]{V(0,-13),V(-6,-17),V(-9,-20)}},
                {"Leveling source",new[]{V(8,-5),V(12,-9),V(15,-13)}},
                {"Rebirth shrine",new[]{V(7,4),V(14,7),V(18,10)}},
                {"Portal gallery west",new[]{V(0,16),V(-10,24),V(-17,25),V(-25,20),V(-27,17)}},
                {"Portal gallery east",new[]{V(0,16),V(7,28),V(17,25),V(25,20),V(27,17)}},
                {"Autumn portal approach",new[]{V(0,16),V(-6,26),V(-6,30)}},
                {"Winter portal approach",new[]{V(0,16),V(6,26),V(6,30)}},
                {"Bridge to personal base",new[]{V(8,-4),V(20,-4),V(32,-4),V(40,-4),V(47,-4),V(59,-4)}},
                {"Collection central avenue",new[]{V(59,-4),V(59,-20),V(59,-24),V(59,-12),V(59,0),V(59,8)}}};
            int moves=0;float metres=0;
            try
            {
                foreach(var path in paths)
                {
                    bool okay=true;cc.enabled=false;probe.transform.position=path.Value[0]+Vector3.up*.2f;cc.enabled=true;
                    for(int i=1;i<path.Value.Length&&okay;i++)
                    {
                        var goal=path.Value[i];int limit=1200;
                        while(Vector2.Distance(new Vector2(probe.transform.position.x,probe.transform.position.z),new Vector2(goal.x,goal.z))>.18f&&limit-->0)
                        {
                            Vector3 d=goal-probe.transform.position;d.y=0;Vector3 before=probe.transform.position;
                            cc.Move(d.normalized*.13f+Vector3.down*.14f);moves++;metres+=Vector3.Distance(before,probe.transform.position);
                            if(probe.transform.position.y<-.4f||Vector2.Distance(new Vector2(before.x,before.z),new Vector2(probe.transform.position.x,probe.transform.position.z))<.025f){okay=false;break;}
                        }
                        if(limit<=0)okay=false;
                    }
                    report.AppendLine(path.Key+": "+(okay?"PASS":"FAIL at "+probe.transform.position));
                    if(!okay)errors.Add(path.Key+" at "+probe.transform.position);
                }
            }
            finally{Object.DestroyImmediate(probe);}
            report.AppendLine("Native CharacterController moves: "+moves+"; measured travel: "+metres.ToString("F1")+"m");
            report.AppendLine("Camera distance/height derived from existing gameplay camera; captures are real Unity renders in Edit Mode.");
            report.AppendLine("No WebGL browser profiling or build performed. Renderer counts are structural, not measured draw calls/FPS.");
            report.AppendLine(errors.Count==0?"PASS":"FAIL: "+string.Join("; ",errors));
            File.WriteAllText(Review+"/Validation.txt",report.ToString());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            if(errors.Count>0)throw new InvalidOperationException(string.Join("; ",errors));
        }

        static Vector3 V(float x,float z){return new Vector3(x,0,z);}
    }
}
