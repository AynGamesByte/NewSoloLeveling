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
        const string PrefabsPath = "Assets/Game/Prefabs/NatureForestReference";
        const string MaterialsPath = "Assets/Game/Materials/ForestReference";
        const string ReviewPath = "Tools/ForestLevel/ReferenceReview";
        static readonly Dictionary<string,Transform> models = new Dictionary<string,Transform>();
        static readonly Dictionary<string,GameObject> prefabs = new Dictionary<string,GameObject>();
        static readonly Dictionary<string,Transform> groups = new Dictionary<string,Transform>();
        static Vector3 P(float x,float z,float y=0) => new Vector3(x,y,z);

        static partial void RunCommand(string command)
        {
            if(command=="build-reference") BuildReferenceForest();
            else if(command=="capture") CaptureViews();
            else if(command=="validate") ValidateForest();
            else if(command=="playcheck") BeginPlayCheck();
            else if(command=="refresh") AssetDatabase.Refresh();
            else if(command=="finish-look") FinishReferenceLook();
            else if(command=="extend-conifers") ExtendConiferForest();
            else if(command=="capture-extension") CaptureExtensionViews();
            else if(command=="validate-extension") ValidateExtension();
            else if(command=="polish") PolishForest();
            else if(command=="capture-polish") CapturePolishViews();
            else if(command=="validate-polish") ValidatePolish();
            else if(command=="polish-touchup") TouchupPolish();
            else throw new ArgumentException("Unknown forest command: "+command);
        }
        static void RequireForest()
        {
            if(SceneManager.GetActiveScene().path!=ForestScene || EditorApplication.isPlaying)
                throw new InvalidOperationException("Open ForestTest in edit mode.");
        }

        static Material Material(string name,Color color)
        {
            string path=MaterialsPath+"/"+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
            m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",0);m.SetFloat("_Metallic",0);m.enableInstancing=true;
            m.SetFloat("_SpecularHighlights",0);m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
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
            rr.sharedMaterials=rr.sharedMaterials.Select(NatureMaterial).ToArray();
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
                rr.sharedMaterials=rr.sharedMaterials.Select(NatureMaterial).ToArray();
                GameObjectUtility.SetStaticEditorFlags(child,StaticEditorFlags.BatchingStatic|StaticEditorFlags.OccludeeStatic);
            }
            var result=PrefabUtility.SaveAsPrefabAsset(root,path);Object.DestroyImmediate(root);return result;
        }
        static GameObject Instance(GameObject prefab,Vector3 position,float scale,float yaw,Transform parent)
        {
            var g=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);
            position.y+=SurfaceY(position);
            g.transform.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));g.transform.localScale=Vector3.one*scale;
            PrefabUtility.RecordPrefabInstancePropertyModifications(g.transform);
            return g;
        }
        static void SetupOpenLighting(Light sun)
        {
            sun.transform.SetParent(groups["Lighting"],true);sun.transform.rotation=Quaternion.Euler(52,-32,0);
            sun.color=new Color(1,.935f,.78f);sun.intensity=1.65f;sun.shadows=LightShadows.Soft;sun.shadowStrength=.86f;sun.shadowBias=.06f;sun.shadowNormalBias=.25f;
            RenderSettings.sun=sun;RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.60f,.72f,.68f);RenderSettings.ambientEquatorColor=new Color(.44f,.55f,.43f);RenderSettings.ambientGroundColor=new Color(.27f,.35f,.24f);
            RenderSettings.ambientIntensity=1;RenderSettings.reflectionIntensity=.25f;
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogColor=new Color(.55f,.72f,.64f);RenderSettings.fogStartDistance=42;RenderSettings.fogEndDistance=185;
            var camera=Object.FindFirstObjectByType<PlayerController>().cameraRig.GetComponent<Camera>();
            camera.backgroundColor=RenderSettings.fogColor;
            string skyPath=MaterialsPath+"/Day sky.mat";
            var sky=AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if(!sky){sky=new Material(Shader.Find("Skybox/Procedural"));AssetDatabase.CreateAsset(sky,skyPath);}
            sky.SetColor("_SkyTint",new Color(.60f,.67f,.61f));sky.SetColor("_GroundColor",new Color(.34f,.45f,.29f));
            sky.SetFloat("_AtmosphereThickness",1);sky.SetFloat("_Exposure",1.1f);EditorUtility.SetDirty(sky);
            RenderSettings.skybox=sky;camera.clearFlags=CameraClearFlags.Skybox;DynamicGI.UpdateEnvironment();
        }
    }
}
