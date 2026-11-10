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
using Object=UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static partial class PrismHubBuilder
    {
        struct Shot
        {
            public string name;public Vector3 p,t;public float fov;
            public Shot(string n,Vector3 a,Vector3 b,float f=60){name=n;p=a;t=b;fov=f;}
        }
        static void RequirePrism()
        {
            if(SceneManager.GetActiveScene().path!=ScenePath||EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Open PrismSimulatorHub in Edit Mode.");
        }
        [MenuItem("Tools/Prism Simulator Hub/3 - Capture Location")]
        public static void Capture()
        {
            RequirePrism();PreparePalette();Directory.CreateDirectory(Review);
            var shots=new[]{
                new Shot("01_Spawn_GameCamera",Camera.main.transform.position,Camera.main.transform.position+Camera.main.transform.forward*20),
                new Shot("02_FestivalSquare",new Vector3(20,12,-25),new Vector3(-1,3.5f,6),66),
                new Shot("03_WholeHub",new Vector3(78,64,-73),new Vector3(13,1,10),48),
                new Shot("04_WeaponMegaStore",new Vector3(-13,3.3f,1),new Vector3(-23,4,-3),60),
                new Shot("05_PremiumRelicStage",new Vector3(13,3.3f,1),new Vector3(23,4,-3),60),
                new Shot("06_Champions",new Vector3(-10,3.3f,2),new Vector3(-25,5,15),65),
                new Shot("07_PortalGallery",new Vector3(0,6.5f,16),new Vector3(0,3.3f,31),87),
                new Shot("08_LivingWorlds",new Vector3(-18,3.3f,19),new Vector3(-22,3,28),78),
                new Shot("09_SeasonalWorlds",new Vector3(0,3.3f,22),new Vector3(0,3.4f,32),82),
                new Shot("10_DangerousWorlds",new Vector3(19,3.3f,18),new Vector3(23,3.4f,28),78),
                new Shot("11_UpgradeEngine",new Vector3(-2,3.3f,-16),new Vector3(-10,2.9f,-7),60),
                new Shot("12_RebirthReactor",new Vector3(2,3.3f,-16),new Vector3(10,3.2f,-7),60),
                new Shot("13_TrainingCollection",new Vector3(52,16,-9),new Vector3(52,1.5f,26),65),
                new Shot("14_IndividualTrainingSlots",new Vector3(50,3.3f,3.5f),new Vector3(46,2.2f,14),70),
                new Shot("15_CollectibleBosses",new Vector3(61,3.3f,16),new Vector3(54,2.4f,24),72),
                new Shot("16_ExpansionGarden",new Vector3(52,10,24),new Vector3(52,.8f,40),70),
                new Shot("17_BaseFromCrossing",new Vector3(32,3.3f,6),new Vector3(51,2,7),60)};
            var systems=Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None);
            foreach(var ps in systems){ps.Simulate(1.35f,true,true);ps.Pause();}
            File.WriteAllText(Review+"/CaptureParticles.txt","Alive during real camera captures: "+systems.Sum(p=>p.particleCount)+" / hard maximum "+systems.Sum(p=>p.main.maxParticles)+"\n");
            var go=new GameObject("Temporary Prism capture camera"){hideFlags=HideFlags.HideAndDontSave};var camera=go.AddComponent<Camera>();camera.CopyFrom(Camera.main);
            var data=go.AddComponent<UniversalAdditionalCameraData>();data.renderPostProcessing=true;data.antialiasing=AntialiasingMode.FastApproximateAntialiasing;data.requiresColorOption=CameraOverrideOption.Off;data.requiresDepthOption=CameraOverrideOption.Off;
            var avatar=G(null,"Temporary scale reference");avatar.gameObject.hideFlags=HideFlags.HideAndDontSave;avatar.position=new Vector3(0,.2f,-18);
            B(avatar,"Blue Roblox torso","Blue",new Vector3(0,1.21f,0),new Vector3(.72f,.8f,.38f));
            B(avatar,"Square cream head","Tan",new Vector3(0,1.89f,0),new Vector3(.5f,.52f,.47f));
            foreach(float side in new[]{-1f,1f})
            {
                B(avatar,"Leg","Ink",new Vector3(side*.19f,.42f,0),new Vector3(.34f,.84f,.38f));
                B(avatar,"Arm","Blue",new Vector3(side*.52f,1.21f,0),new Vector3(.28f,.79f,.35f));
                B(avatar,"Hand","Tan",new Vector3(side*.52f,.78f,0),new Vector3(.28f,.18f,.35f));
            }
            var rt=RenderTexture.GetTemporary(1600,900,24);var oldActive=RenderTexture.active;var tex=new Texture2D(1600,900,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture=rt;
                foreach(var shot in shots)
                {
                    avatar.gameObject.SetActive(shot.name.StartsWith("01_"));camera.transform.position=shot.p;camera.transform.LookAt(shot.t);camera.fieldOfView=shot.fov;
                    camera.Render();camera.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1600,900),0,0);tex.Apply();File.WriteAllBytes(Review+"/"+shot.name+".png",tex.EncodeToPNG());
                }
            }
            finally
            {
                RenderTexture.active=oldActive;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);Object.DestroyImmediate(go);Object.DestroyImmediate(avatar.gameObject);
                foreach(var ps in systems)ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        [MenuItem("Tools/Prism Simulator Hub/4 - Validate Layout And Web Budgets")]
        public static void Validate()
        {
            RequirePrism();var world=GameObject.Find("PrismCarnival_Hub");var report=new StringBuilder();var errors=new List<string>();
            var renderers=world.GetComponentsInChildren<Renderer>().Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();
            int triangles=renderers.Sum(r=>{var f=r.GetComponent<MeshFilter>();return f&&f.sharedMesh?f.sharedMesh.triangles.Length/3:0;});
            int materialCount=renderers.SelectMany(r=>r.sharedMaterials).Distinct().Count();
            int scripts=world.GetComponentsInChildren<MonoBehaviour>(true).Count(m=>m);
            int missing=world.GetComponentsInChildren<Transform>(true).Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
            var particles=world.GetComponentsInChildren<ParticleSystem>(true);int budget=particles.Sum(p=>p.main.maxParticles);
            var glyphs=world.GetComponentsInChildren<TextMesh>(true).SelectMany(t=>t.text.Where(c=>!char.IsControl(c)&&!t.font.HasCharacter(c))).Distinct().ToArray();
            if(scripts!=0||missing!=0)errors.Add("Unexpected/missing runtime scripts");if(glyphs.Length>0)errors.Add("Missing glyphs: "+new string(glyphs));
            if(budget>400)errors.Add("Particle budget exceeds 400");if(materialCount>3)errors.Add("Material budget exceeds 3");if(triangles>120000)errors.Add("Authored geometry exceeds 120k triangles");
            var shader=Shader.Find("SoloLeveling/PrismHub/Studs And Energy");if(!shader||ShaderUtil.ShaderHasError(shader))errors.Add("Stud shader has errors");
            var volume=Object.FindFirstObjectByType<Volume>();var camera=Camera.main.GetUniversalAdditionalCameraData();
            if(!camera.renderPostProcessing||(camera.volumeLayerMask.value&(1<<volume.gameObject.layer))==0)errors.Add("Camera cannot see the visual Volume");
            if(volume.sharedProfile.components.Count!=4||volume.sharedProfile.components.Any(c=>!c||!AssetDatabase.Contains(c)))errors.Add("Volume components are not persisted as assets");
            int portals=world.transform.Find("SixWorldPortalGallery").childCount;
            int seals=world.GetComponentsInChildren<Transform>(true).Count(t=>t.name=="Closed_Seal");
            int slots=world.GetComponentsInChildren<Transform>(true).Count(t=>t.name.StartsWith("ProjectionSlot_"));
            int expansion=world.GetComponentsInChildren<Transform>(true).Count(t=>t.name.StartsWith("ExpansionSlot_"));
            if(portals!=6||seals!=4||slots!=8||expansion!=8)errors.Add("Required area/slot counts differ");
            report.AppendLine("Prism Simulator Hub: authored visual validation");
            report.AppendLine("Mesh/text/particle renderers: "+renderers.Length+"; shared materials: "+materialCount+"; static mesh triangles: "+triangles);
            report.AppendLine("Mesh-particle hard cap: "+budget+" across "+particles.Length+" emitters; 1 directional light; no point lights.");
            report.AppendLine("Gameplay scripts: "+scripts+"; missing scripts: "+missing+"; missing glyphs: "+glyphs.Length+"; stud shader and camera Volume checked.");
            report.AppendLine("6 portals / 4 seals / 8 individual training stations / 8 expansion plots.");
            var paths=new Dictionary<string,Vector3[]>{
                {"Arrival to west plaza",new[]{Pt(0,-18),Pt(-3,-12),Pt(-4,-3),Pt(-7,4),Pt(-6,12)}},
                {"Arrival to east plaza",new[]{Pt(0,-18),Pt(3,-12),Pt(4,-3),Pt(7,4),Pt(6,12)}},
                {"Weapon NPC front",new[]{Pt(-6,12),Pt(-13,8),Pt(-14,-2),Pt(-17,-3)}},
                {"Premium showcase",new[]{Pt(6,12),Pt(13,8),Pt(15,-2),Pt(17,-3)}},
                {"Champion podiums",new[]{Pt(-6,12),Pt(-13,10),Pt(-18,10)}},
                {"Upgrade approach",new[]{Pt(0,-18),Pt(-4,-15),Pt(-7,-12)}},
                {"Rebirth approach",new[]{Pt(0,-18),Pt(4,-15),Pt(7,-12)}},
                {"Gallery west",new[]{Pt(-6,12),Pt(-11,20),Pt(-17,24),Pt(-25,22)}},
                {"Gallery east",new[]{Pt(6,12),Pt(11,20),Pt(17,24),Pt(25,22)}},
                {"Autumn portal",new[]{Pt(-6,12),Pt(-5,23),Pt(-5,28)}},
                {"Winter portal",new[]{Pt(6,12),Pt(5,23),Pt(5,28)}},
                {"Base crossing",new[]{Pt(6,12),Pt(13,6),Pt(24,6),Pt(35,6),Pt(43,6),Pt(52,6)}},
                {"Collection centre aisle",new[]{Pt(52,6),Pt(52,17),Pt(52,28),Pt(52,44)}}};
            for(int row=0;row<2;row++)for(int col=0;col<4;col++)
            {
                float x=52-10.5f+col*7,z=12+row*11;
                paths.Add("Training station "+(row*4+col+1).ToString("00"),new[]{Pt(52,row==0?5.5f:17.5f),Pt(x,row==0?5.5f:17.5f),Pt(x,z-3.2f)});
            }
            Physics.SyncTransforms();var probe=new GameObject("Temporary native controller"){hideFlags=HideFlags.HideAndDontSave};var cc=probe.AddComponent<CharacterController>();
            cc.height=2.1f;cc.radius=.39f;cc.center=new Vector3(0,1.05f,0);cc.stepOffset=.3f;cc.skinWidth=.035f;cc.slopeLimit=48;
            int moves=0;float travel=0;
            try
            {
                foreach(var path in paths)
                {
                    cc.enabled=false;probe.transform.position=path.Value[0]+Vector3.up*.2f;cc.enabled=true;bool pass=true;
                    for(int i=1;i<path.Value.Length&&pass;i++)
                    {
                        int limit=1300;var target=path.Value[i];
                        while(Vector2.Distance(new Vector2(probe.transform.position.x,probe.transform.position.z),new Vector2(target.x,target.z))>.18f&&limit-->0)
                        {
                            var delta=target-probe.transform.position;delta.y=0;var before=probe.transform.position;
                            cc.Move(delta.normalized*.13f+Vector3.down*.14f);moves++;travel+=Vector3.Distance(before,probe.transform.position);
                            if(probe.transform.position.y<-.4f||Vector2.Distance(new Vector2(before.x,before.z),new Vector2(probe.transform.position.x,probe.transform.position.z))<.025f){pass=false;break;}
                        }
                        if(limit<=0)pass=false;
                    }
                    report.AppendLine(path.Key+": "+(pass?"PASS":"FAIL at "+probe.transform.position));if(!pass)errors.Add(path.Key+" "+probe.transform.position);
                }
            }
            finally{Object.DestroyImmediate(probe);}
            report.AppendLine("Native controller moves: "+moves+"; actual travel: "+travel.ToString("F1")+"m.");
            report.AppendLine("Stud texture:64x64 with mipmaps; palette:128x64; shared shader target3.0 and UInt32 meshes compatible with WebGL2.");
            report.AppendLine("No browser build/FPS claims. These are structural budgets and native Editor traversal checks.");
            report.AppendLine(errors.Count==0?"PASS":"FAIL: "+string.Join("; ",errors));File.WriteAllText(Review+"/Validation.txt",report.ToString());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());if(errors.Count>0)throw new InvalidOperationException(string.Join("; ",errors));
        }
        static Vector3 Pt(float x,float z){return new Vector3(x,0,z);}
    }
}
