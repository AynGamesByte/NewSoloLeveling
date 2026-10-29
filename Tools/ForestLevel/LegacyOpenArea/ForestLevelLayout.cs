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
    // A single authored open area. This file runs in the editor only.
    public static partial class ForestLevelBuilder
    {
        public const string ForestScene = "Assets/Game/Scenes/ForestTest.unity";
        const string PrefabsPath = "Assets/Game/Prefabs/NatureForest";
        const string MaterialsPath = "Assets/Game/Materials/ForestOpen";
        const string ReviewPath = "Tools/ForestLevel/OpenAreaReview";
        static readonly Dictionary<string,Transform> models = new Dictionary<string,Transform>();
        static readonly Dictionary<string,GameObject> prefabs = new Dictionary<string,GameObject>();
        static readonly Dictionary<string,Transform> groups = new Dictionary<string,Transform>();
        static Vector3 P(float x,float z,float y=0) => new Vector3(x,y,z);

        static partial void RunCommand(string command)
        {
            if(command=="build-open") BuildOpenForest();
            else if(command=="capture") CaptureViews();
            else if(command=="validate") ValidateForest();
            else if(command=="playcheck") BeginPlayCheck();
            else if(command=="refresh") AssetDatabase.Refresh();
            else throw new ArgumentException("Unknown forest command: "+command);
        }
        static void RequireForest()
        {
            if(SceneManager.GetActiveScene().path!=ForestScene || EditorApplication.isPlaying)
                throw new InvalidOperationException("Open ForestTest in edit mode.");
        }

        [MenuItem("Tools/Forest/Rebuild Simple Open Area (with backup)")]
        public static void BuildOpenForest()
        {
            RequireForest();
            var scene=SceneManager.GetActiveScene();
            const string originalBackup="Assets/Game/Scenes/Backups/ForestTest_BeforeSimplify_20261027.unity";
            Directory.CreateDirectory("Assets/Game/Scenes/Backups");
            // The initial backup is an exact file copy made before replacing the old editor tools.
            // Later rebuilds always preserve the scene being edited before replacing its forest.
            if(!File.Exists(originalBackup) || GameObject.Find("Forest_Level/Terrain/Open ground - 112 x 156 m"))
            {
                string backup="Assets/Game/Scenes/Backups/ForestTest_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity";
                if(!EditorSceneManager.SaveScene(scene,backup,true))throw new IOException("Cannot back up ForestTest.");
            }
            else if(scene.isDirty)
            {
                if(!EditorSceneManager.SaveScene(scene,"Assets/Game/Scenes/Backups/ForestTest_Unsaved_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity",true))
                    throw new IOException("Cannot preserve unsaved scene edits.");
            }
            var old=GameObject.Find("Forest_Level");
            if(!old)throw new InvalidOperationException("Existing Forest_Level was not found.");
            var sun=RenderSettings.sun;
            if(!sun)throw new InvalidOperationException("Existing scene sun was not found.");
            sun.transform.SetParent(null,true);
            // One part of the hub railing was previously parented inside the old forest.
            foreach(var t in old.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Hub north railing")).ToArray())t.SetParent(null,true);
            Object.DestroyImmediate(old);
            groups.Clear();models.Clear();prefabs.Clear();
            var root=new GameObject("Forest_Level");
            foreach(var name in new[]{"Terrain","Cliffs","Trees","Rocks","Vegetation","Details","Lighting"})
            {
                var g=new GameObject(name);g.transform.SetParent(root.transform);groups[name]=g.transform;
            }
            Directory.CreateDirectory(PrefabsPath);Directory.CreateDirectory(MaterialsPath);Directory.CreateDirectory(ReviewPath);
            AssetDatabase.Refresh();
            var imported=AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            foreach(var t in imported.GetComponentsInChildren<Transform>())if(t.GetComponent<MeshFilter>())models[t.name]=t;
            var ground=Material("Meadow grass",new Color(.34f,.57f,.265f));
            var cliff=Material("Warm grey cliff",new Color(.46f,.49f,.39f));
            var cliffLight=Material("Light cliff",new Color(.52f,.535f,.43f));
            Box("Open ground - 112 x 156 m",P(0,91,-1),new Vector3(112,2,156),ground,groups["Terrain"]);
            // Large overlapping cubes, slightly uneven outlines. There are no interior walls.
            float[] offset={0,2,-1,1,-2,1,0};float[] heights={14,17,16,20,18,17,19};
            foreach(int side in new[]{-1,1})
                for(int i=0;i<7;i++)
                    Box((side<0?"West":"East")+" cliff "+(i+1),P(side*(55+offset[(i+(side>0?2:0))%7]),26+i*22,heights[i]*.5f-1),
                        new Vector3(14,heights[i],26),i%3==0?cliffLight:cliff,groups["Cliffs"]);
            for(int i=0;i<5;i++)
                Box("End wall "+(i+1),P(-44+i*22,169+(i%2==0?1:-1),8+i%3),new Vector3(25,18+i%3*2,14),i%2==0?cliffLight:cliff,groups["Cliffs"]);
            Box("Entrance west shoulder",P(-29,16,5),new Vector3(44,12,8),cliff,groups["Cliffs"]);
            Box("Entrance east shoulder",P(29,16,6),new Vector3(44,14,8),cliffLight,groups["Cliffs"]);

            Vector3[] trees={
                P(-19,28),P(-23,32),P(-27,26),P(20,29),P(25,34),P(30,28),
                P(-43,51),P(-47,58),P(-40,60),P(-36,54),P(-44,87),P(-48,94),P(-41,99),P(-36,92),
                P(-44,126),P(-47,134),P(-39,137),P(-36,129),P(43,50),P(48,56),P(39,60),P(35,52),
                P(45,84),P(49,91),P(40,99),P(35,94),P(44,121),P(48,129),P(40,138),P(35,129),
                P(-35,151),P(-29,155),P(-23,150),P(-17,154),P(-8,151),P(10,153),P(19,150),P(28,155),P(34,150),P(43,152),
                P(-15,51),P(18,66),P(-18,104),P(17,134),P(-47,36),P(-39,33),P(46,38),P(39,34),P(-46,145),P(47,146),
                P(-27,43),P(29,42),P(-28,144),P(28,144)
            };
            int[] kinds={1,7,3,11,4,1,2,10,1,15,9,1,14};
            for(int i=0;i<trees.Length;i++)
            {
                string id="Tree_Broadleaf_"+kinds[i%kinds.Length].ToString("000");
                if(i==32||i==38||i==45)id="Tree_Conifer_001";
                Instance(NaturePrefab(id,.45f,"tree"),trees[i],.88f+(i*7%11)*.02f,(i*137.5f)%360,groups["Trees"]);
            }
            Vector3[] rocks={P(-39,41),P(39,44),P(-32,73),P(34,80),P(-42,111),P(43,113),P(-29,141),P(27,150),P(-9,156),P(45,145),P(-21,57),P(24,123)};
            for(int i=0;i<rocks.Length;i++)
                Instance(NaturePrefab("Rock_"+(i%6+1).ToString("000"),.36f,"rock"),rocks[i],.9f+i%3*.08f,i*71,groups["Rocks"]);
            Vector3[] bushes={P(-23,30),P(28,32),P(-42,57),P(42,58),P(-39,96),P(38,96),P(-43,132),P(43,136),P(22,152)};
            for(int i=0;i<bushes.Length;i++)
                Instance(NaturePrefab(i%3==0?"Bush_Berries_Blue_001":"Bush_Berries_Red_001",.32f,"bush"),bushes[i],.92f+(i%3)*.06f,i*91,groups["Vegetation"]);
            Vector3[] grasses={P(-18,27),P(22,30),P(-36,50),P(36,54),P(-22,54),P(21,69),P(-44,88),P(42,86),P(-37,101),P(37,100),P(-20,106),P(-40,130),P(40,128),P(-21,151),P(13,154)};
            var grassGroup=GrassPrefab();
            for(int i=0;i<grasses.Length;i++)Instance(grassGroup,grasses[i],.9f+i%3*.08f,i*53,groups["Vegetation"]);
            Instance(NaturePrefab("Log_001",.30f,"rock"),P(-38,118),1,35,groups["Details"]);
            Instance(NaturePrefab("Mushroom_Red_003",.4f,"detail"),P(-24,31),1,22,groups["Details"]);
            Instance(NaturePrefab("Mushroom_Red_003",.4f,"detail"),P(40,137),.9f,117,groups["Details"]);
            Instance(NaturePrefab("Flower_Cluster_Purple_002",.4f,"detail"),P(25,33),1,71,groups["Details"]);
            SetupOpenLighting(sun);
            Physics.SyncTransforms();AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject=root;
            var view=SceneView.lastActiveSceneView;
            if(view)view.LookAt(P(0,48,2),Quaternion.Euler(12,0,0),25);
            ValidateForest();
            Debug.Log("Simple ForestTest saved: 54 trees, 12 rocks, 24 vegetation groups, 4 details. All nature instances are prefab-linked.");
        }
        static Material Material(string name,Color color)
        {
            string path=MaterialsPath+"/"+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
            m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",0);m.SetFloat("_Metallic",0);m.enableInstancing=true;
            EditorUtility.SetDirty(m);return m;
        }
        static void Box(string name,Vector3 position,Vector3 size,Material material,Transform parent)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.layer=10;
            g.transform.SetParent(parent);g.transform.position=position;g.transform.localScale=size;
            g.GetComponent<Renderer>().sharedMaterial=material;
            GameObjectUtility.SetStaticEditorFlags(g,StaticEditorFlags.BatchingStatic|StaticEditorFlags.OccluderStatic|StaticEditorFlags.OccludeeStatic);
        }
        static GameObject NaturePrefab(string id,float scale,string kind)
        {
            if(prefabs.TryGetValue(id,out var cached))return cached;
            string path=PrefabsPath+"/"+id+".prefab";
            var src=models[id];var root=new GameObject(id);root.layer=10;
            var visual=Object.Instantiate(src.gameObject,root.transform);visual.name="Visual";
            visual.transform.localPosition=Vector3.zero;visual.transform.localRotation=src.rotation;visual.transform.localScale=src.lossyScale*scale;
            visual.layer=10;
            var rr=visual.GetComponent<Renderer>();rr.lightProbeUsage=LightProbeUsage.Off;rr.reflectionProbeUsage=ReflectionProbeUsage.Off;
            if(kind=="detail")rr.shadowCastingMode=ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(visual,StaticEditorFlags.BatchingStatic|StaticEditorFlags.OccludeeStatic);
            Bounds b=rr.bounds;
            if(kind!="detail")
            {
                var box=root.AddComponent<BoxCollider>();
                if(kind=="tree")
                {
                    // Measure the actual low trunk in upright prefab coordinates, not the canopy.
                    var mf=visual.GetComponent<MeshFilter>();var low=new Bounds();bool first=true;
                    foreach(var v in mf.sharedMesh.vertices)
                    {
                        Vector3 p=visual.transform.TransformPoint(v);
                        if(p.y>b.min.y+b.size.y*.28f)continue;
                        if(first){low=new Bounds(p,Vector3.zero);first=false;}else low.Encapsulate(p);
                    }
                    float height=Mathf.Min(6,b.size.y*.55f);
                    box.size=new Vector3(Mathf.Max(.3f,low.size.x*.9f),height,Mathf.Max(.3f,low.size.z*.9f));
                    box.center=new Vector3(low.center.x,b.min.y+height*.5f,low.center.z);
                }
                else
                {
                    box.size=b.size*(kind=="bush"?.72f:.92f);
                    box.center=new Vector3(b.center.x,b.min.y+box.size.y*.5f,b.center.z);
                }
            }
            var prefab=PrefabUtility.SaveAsPrefabAsset(root,path);Object.DestroyImmediate(root);
            if(!prefab)throw new IOException("Could not save nature prefab "+id);
            prefabs[id]=prefab;return prefab;
        }
        static GameObject GrassPrefab()
        {
            string path=PrefabsPath+"/Grass_Group.prefab";var root=new GameObject("Grass_Group");root.layer=10;
            Vector3[] offsets={P(-.65f,-.35f),P(.55f,-.3f),P(-.35f,.55f),P(.6f,.55f),P(0,0)};
            for(int i=0;i<offsets.Length;i++)
            {
                var src=models[i%2==0?"Grass_014":"Grass_013"];
                var child=Object.Instantiate(src.gameObject,root.transform);child.layer=10;
                child.transform.localPosition=offsets[i];child.transform.localRotation=Quaternion.Euler(0,i*71,0)*src.rotation;
                child.transform.localScale=src.lossyScale*.38f;
                var rr=child.GetComponent<Renderer>();rr.shadowCastingMode=ShadowCastingMode.Off;rr.lightProbeUsage=LightProbeUsage.Off;rr.reflectionProbeUsage=ReflectionProbeUsage.Off;
                GameObjectUtility.SetStaticEditorFlags(child,StaticEditorFlags.BatchingStatic|StaticEditorFlags.OccludeeStatic);
            }
            var result=PrefabUtility.SaveAsPrefabAsset(root,path);Object.DestroyImmediate(root);return result;
        }
        static void Instance(GameObject prefab,Vector3 position,float scale,float yaw,Transform parent)
        {
            var g=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);
            g.transform.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));g.transform.localScale=Vector3.one*scale;
            PrefabUtility.RecordPrefabInstancePropertyModifications(g.transform);
        }
        static void SetupOpenLighting(Light sun)
        {
            sun.transform.SetParent(groups["Lighting"],true);sun.transform.rotation=Quaternion.Euler(48,-35,0);
            sun.color=new Color(1,.975f,.88f);sun.intensity=1.5f;sun.shadows=LightShadows.Soft;sun.shadowStrength=.75f;sun.shadowBias=.06f;sun.shadowNormalBias=.25f;
            RenderSettings.sun=sun;RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.67f,.78f,.76f);RenderSettings.ambientEquatorColor=new Color(.57f,.67f,.51f);RenderSettings.ambientGroundColor=new Color(.36f,.46f,.30f);
            RenderSettings.ambientIntensity=1;RenderSettings.reflectionIntensity=.25f;
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogColor=new Color(.65f,.79f,.76f);RenderSettings.fogStartDistance=75;RenderSettings.fogEndDistance=205;
            var camera=Object.FindFirstObjectByType<PlayerController>().cameraRig.GetComponent<Camera>();
            camera.backgroundColor=RenderSettings.fogColor;
            string skyPath=MaterialsPath+"/Day sky.mat";
            var sky=AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if(!sky){sky=new Material(Shader.Find("Skybox/Procedural"));AssetDatabase.CreateAsset(sky,skyPath);}
            sky.SetColor("_SkyTint",new Color(.51f,.66f,.73f));sky.SetColor("_GroundColor",new Color(.4f,.52f,.36f));
            sky.SetFloat("_AtmosphereThickness",.65f);sky.SetFloat("_Exposure",1.15f);EditorUtility.SetDirty(sky);
            RenderSettings.skybox=sky;camera.clearFlags=CameraClearFlags.Skybox;DynamicGI.UpdateEnvironment();
        }
    }
}
