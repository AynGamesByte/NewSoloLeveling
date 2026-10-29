using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static partial class ForestLevelBuilder
    {
        const string BorderPrefabs="Assets/Game/Prefabs/NatureForestBorders";
        const string ExtensionPrefabs="Assets/Game/Prefabs/NatureForestExtension";
        const string BorderMaterials="Assets/Game/Materials/ForestBorders";
        const string ExtensionReview="Tools/ForestLevel/ExtensionReview";
        static readonly Dictionary<string,GameObject> borderCache=new Dictionary<string,GameObject>();
        static readonly Dictionary<string,GameObject> extensionCache=new Dictionary<string,GameObject>();
        static readonly Vector4[] pinePlots={new Vector4(-43,200,23,22),new Vector4(3,225,22,25),new Vector4(-42,249,24,23)};

        [MenuItem("Tools/Forest/Add Rocky Conifer Extension (with backup)")]
        public static void ExtendConiferForest()
        {
            RequireForest();var scene=SceneManager.GetActiveScene();var forest=GameObject.Find("Forest_Level").transform;
            if(forest.Find("RockyConiferForest"))throw new InvalidOperationException("Extension already exists. Edit the saved objects directly.");
            string backup="Assets/Game/Scenes/Backups/ForestTest_BeforeConifers_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity";
            if(!EditorSceneManager.SaveScene(scene,backup,true))throw new IOException("Could not preserve current scene.");
            Directory.CreateDirectory(ExtensionReview);File.WriteAllText(ExtensionReview+"/backup.txt",backup);
            // Keep actual references to every approved ground/prop. Only its borders are replaced.
            var preserved=new[]{"Terrain","Trees","Rocks","Vegetation","Details","Lighting"}.SelectMany(n=>forest.Find(n).GetComponentsInChildren<Transform>(true)).Distinct().ToArray();
            string before=TransformSignature(preserved);
            models.Clear();borderCache.Clear();extensionCache.Clear();
            foreach(var t in AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath).GetComponentsInChildren<Transform>())if(t.GetComponent<MeshFilter>())models[t.name]=t;
            foreach(string path in new[]{BorderPrefabs,ExtensionPrefabs,BorderMaterials})Directory.CreateDirectory(path);
            AssetDatabase.Refresh();
            var cliffs=forest.Find("Cliffs");var shade=AssetDatabase.LoadAssetAtPath<Material>(MaterialsPath+"/Moss grey rock.mat");
            var light=AssetDatabase.LoadAssetAtPath<Material>(MaterialsPath+"/Sunlit rock.mat");
            var moss=AssetDatabase.LoadAssetAtPath<Material>(MaterialsPath+"/Cliff moss caps.mat");
            int replaced=0;
            foreach(Transform t in cliffs.Cast<Transform>().ToArray())
            {
                if(!t.GetComponent<MeshFilter>())continue;
                if(t.name=="Far rock silhouette 1" || t.name=="Shoulder moss lip") {Object.DestroyImmediate(t.gameObject);continue;}
                bool cap=t.name=="High moss rim";
                string mesh=cap?"Terrain_Grass_001":t.name=="Broad cliff shoulder"?"Terrain_Cliff_004":"Rock_Block_009";
                var mat=cap?moss:t.GetComponent<Renderer>().sharedMaterial;
                Vector3 size=t.lossyScale,bottom=t.position-Vector3.up*size.y*.5f;string name=t.name;
                Boundary(mesh,cap?"moss":mesh.StartsWith("Terrain_Cliff")?"native":"solid",mat,bottom,size,cliffs,name);
                Object.DestroyImmediate(t.gameObject);replaced++;
            }
            // A few shaped stones seat long faces and the two ends of the new entrance.
            foreach(var a in new[]{new Vector3(-51,6,30),new Vector3(49,5,27),new Vector3(-38,5,56),new Vector3(38,5,102),new Vector3(-33.5f,6,166),new Vector3(-9.5f,5,166)})
                Boundary("Rock_Stepped_001","solid",light,P(a.x,a.z),new Vector3(a.z>160?6:9,a.y,a.z>160?9:12),cliffs,"Rock footing");
            var borderTrees=Group(forest,"CliffTrees");
            foreach(string side in new[]{"West","East"})
                foreach(int index in new[]{0,3,5})
                {
                    var wall=cliffs.Find(side+" major face "+index);var b=wall.GetComponent<BoxCollider>().bounds;
                    var p=new Vector3(b.center.x,b.max.y+.16f,b.center.z);
                    PlaceExtension(GetNature("Tree_Broadleaf_003","tree"),p,.92f,index*93,borderTrees);
                }
            foreach(string name in new[]{"Entrance west rock","Entrance east rock"})
            {
                var wall=cliffs.Find(name);var b=wall.GetComponent<BoxCollider>().bounds;
                foreach(float offset in new[]{-8f,6f})PlaceExtension(GetNature(offset<0?"Tree_Broadleaf_007":"Tree_Broadleaf_003","tree"),new Vector3(b.center.x+offset,b.max.y-.02f,b.center.z),.87f,offset*19,borderTrees);
            }
            var extension=Group(forest,"RockyConiferForest");
            var terrain=Group(extension,"Terrain");var walls=Group(extension,"Cliffs");var trees=Group(extension,"Trees");var rocks=Group(extension,"Rocks");var vegetation=Group(extension,"Vegetation");
            var ground=AssetDatabase.LoadAssetAtPath<Material>(MaterialsPath+"/Forest green ground.mat");
            var plot=AssetDatabase.LoadAssetAtPath<Material>(MaterialsPath+"/Raised plot grass.mat");
            var soil=AssetDatabase.LoadAssetAtPath<Material>(MaterialsPath+"/Thin warm soil edge.mat");
            Box("Passage ground",P(-22,171,-1),new Vector3(24,2,24),ground,terrain);
            Box("Conifer ground - 88 x 96 m",P(-22,223,-1),new Vector3(88,2,96),ground,terrain);
            foreach(var a in pinePlots)
            {
                Box("Conifer plot - soil lip",P(a.x,a.y,.04f),new Vector3(a.z+.45f,.08f,a.w+.45f),soil,terrain);
                Box("Conifer plot - grass",P(a.x,a.y,.10f),new Vector3(a.z,.04f,a.w),plot,terrain);
            }
            for(int side=-1;side<=1;side+=2)
                for(int i=0;i<4;i++)
                {
                    string model=i%3==1?"Terrain_Cliff_001":i%3==2?"Terrain_Cliff_002":"Rock_Block_009";
                    Boundary(model,model.StartsWith("Terrain")?"native":"solid",i%2==0?shade:light,P(-22+side*(49+i%2),187+i*22,-1),new Vector3(20,20+i%3*3,27),walls,(side<0?"West":"East")+" pine cliff "+i);
                }
            Boundary("Terrain_Cliff_004","native",light,P(-56,177,-1),new Vector3(24,20,10),walls,"West gate join");
            Boundary("Terrain_Cliff_004","native",light,P(13,178,-1),new Vector3(24,22,10),walls,"East gate join");
            for(int i=0;i<4;i++)Boundary("Rock_Block_009","solid",i%2==0?light:shade,P(-58+i*24,271,-1),new Vector3(26,19+i%3*2,14),walls,"Far pine boundary "+i);
            Vector3[] pinePositions={P(-36,186),P(-8,188),P(-53,194),P(-57,201),P(-48,202),P(8,193),P(12,201),P(3,202),P(-49,220),P(-56,227),P(-45,232),P(7,219),P(12,228),P(1,232),P(-53,249),P(-54,257),P(-43,256),P(7,247),P(12,256),P(2,258),P(-34,211),P(-10,226),P(-36,242),P(-14,252)};
            int[] kinds={1,2,1,4,3,2,6,1,3,2,4,1};
            for(int i=0;i<pinePositions.Length;i++)PlaceExtension(GetNature("Tree_Conifer_"+kinds[i%kinds.Length].ToString("000"),"tree"),OnPineGround(pinePositions[i]),.91f+i%5*.035f,i*137.5f,trees);
            foreach(var p in new[]{P(-41,191),P(-3,196),P(-42,219),P(-3,242),P(-31,258)})PlaceExtension(GetNature("Tree_Broadleaf_007","tree"),OnPineGround(p),.93f,p.z*2,trees);
            for(int i=0;i<4;i++)
            {
                var wall=walls.Find("Far pine boundary "+i);var b=wall.GetComponent<BoxCollider>().bounds;
                PlaceExtension(GetNature("Tree_Conifer_00"+(i%3+1),"tree"),new Vector3(b.center.x,b.max.y-.02f,b.center.z),.92f,i*81,trees);
            }
            Vector3[] rockPositions={P(-44,187),P(3,211),P(-40,215),P(-5,237),P(-44,246),P(-10,259),P(-14,198),P(-31,236),P(-19,187),P(-27,213),P(-17,241),P(-26,258)};
            string[] rockKinds={"Rock_020","Rock_029","Rock_020","Rock_Stepped_001","Rock_027","Rock_022","Rock_001","Rock_004","Rock_008","Rock_008","Rock_008","Rock_008"};
            for(int i=0;i<rockPositions.Length;i++)PlaceExtension(GetNature(rockKinds[i],"rock",i<8?.45f:.31f),OnPineGround(rockPositions[i]),.94f+i%3*.04f,i*67,rocks);
            Vector3[] clumps={P(-38,189),P(-7,191),P(-51,198),P(8,200),P(-47,225),P(6,226),P(-32,214),P(-8,229),P(-50,253),P(6,254),P(-34,246),P(-12,254)};
            var grass=AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPath+"/Grass_Group.prefab");
            for(int i=0;i<clumps.Length;i++)PlaceExtension(grass,OnPineGround(clumps[i]),.95f+i%2*.08f,i*49,vegetation);
            foreach(var p in new[]{P(-47,199),P(6,205),P(-46,254),P(5,252)})PlaceExtension(GetNature("Bush_Berries_Blue_001","bush",.32f),OnPineGround(p),.94f,p.z,vegetation);
            Physics.SyncTransforms();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            bool unchanged=before==TransformSignature(preserved);
            File.WriteAllText(ExtensionReview+"/preservation.txt","Approved original ground/trees/rocks/vegetation/details/sun transforms preserved: "+unchanged+"\nBoundary primitives replaced by asset prefab instances: "+replaced+"\n");
            if(!unchanged)throw new Exception("An approved original transform changed unexpectedly.");
            Selection.activeGameObject=extension.gameObject;
            ValidateExtension();
        }

        static Transform Group(Transform parent,string name){var g=new GameObject(name);g.transform.SetParent(parent,false);return g.transform;}
        static string TransformSignature(IEnumerable<Transform> list)=>string.Join("\n",list.Select(t=>t.GetInstanceID()+"|"+t.localPosition.ToString("F5")+"|"+t.localRotation.ToString("F5")+"|"+t.localScale.ToString("F5")));
        static Vector3 OnPineGround(Vector3 p)
        {
            foreach(var a in pinePlots)if(Mathf.Abs(p.x-a.x)<a.z*.5f&&Mathf.Abs(p.z-a.y)<a.w*.5f){p.y=.12f;break;}return p;
        }
        static GameObject PlaceExtension(GameObject prefab,Vector3 position,float scale,float yaw,Transform parent)
        {
            var g=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);g.transform.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));g.transform.localScale=Vector3.one*scale;
            PrefabUtility.RecordPrefabInstancePropertyModifications(g.transform);return g;
        }
        static Material BorderMaterial(Material source)
        {
            string path=BorderMaterials+"/"+source.name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m)return m;
            var approved=AssetDatabase.LoadAssetAtPath<Material>(MaterialsPath+"/Nature "+source.name+".mat");if(approved)return approved;
            m=new Material(source);m.name=source.name; m.SetFloat("_Smoothness",0);m.enableInstancing=true;
            AssetDatabase.CreateAsset(m,path);return m;
        }
        static GameObject Boundary(string model,string style,Material mono,Vector3 bottom,Vector3 size,Transform parent,string name)
        {
            string key=model+"_"+style+"_"+(style=="native"?"Pack":mono.name.Replace(' ','_'));
            if(!borderCache.TryGetValue(key,out var prefab))
            {
                string path=BorderPrefabs+"/"+key+".prefab";prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if(!prefab)
                {
                    var root=new GameObject(key);root.layer=10;var norm=Group(root.transform,"Model sizing");
                    var src=models[model];var visual=Object.Instantiate(src.gameObject,norm);visual.name=model;visual.layer=10;
                    visual.transform.localPosition=Vector3.zero;visual.transform.localRotation=src.rotation;visual.transform.localScale=src.lossyScale;
                    var r=visual.GetComponent<Renderer>();var b=r.bounds;
                    norm.localScale=new Vector3(1/b.size.x,1/b.size.y,1/b.size.z);
                    norm.localPosition=new Vector3(-b.center.x/b.size.x,-b.min.y/b.size.y,-b.center.z/b.size.z);
                    r.sharedMaterials=style=="native"?r.sharedMaterials.Select(BorderMaterial).ToArray():r.sharedMaterials.Select(_=>mono).ToArray();
                    r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
                    GameObjectUtility.SetStaticEditorFlags(visual,StaticEditorFlags.BatchingStatic|StaticEditorFlags.OccluderStatic|StaticEditorFlags.OccludeeStatic);
                    var box=root.AddComponent<BoxCollider>();box.center=Vector3.up*.5f;box.size=Vector3.one;
                    prefab=PrefabUtility.SaveAsPrefabAsset(root,path);Object.DestroyImmediate(root);
                }
                borderCache[key]=prefab;
            }
            var g=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);g.name=name;g.transform.position=bottom;g.transform.localScale=size;
            PrefabUtility.RecordPrefabInstancePropertyModifications(g);PrefabUtility.RecordPrefabInstancePropertyModifications(g.transform);return g;
        }
        static GameObject GetNature(string model,string kind,float scale=.45f)
        {
            // Reuse approved prefab assets without overwriting their editable colliders/materials.
            if(kind=="tree"||kind=="bush")
            {var old=AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPath+"/"+model+".prefab");if(old)return old;}
            string key=model+"_"+Mathf.RoundToInt(scale*100);if(extensionCache.TryGetValue(key,out var cached))return cached;
            string path=ExtensionPrefabs+"/"+key+".prefab";var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(!prefab)
            {
                var root=new GameObject(model);root.layer=10;var src=models[model];var visual=Object.Instantiate(src.gameObject,root.transform);visual.name="Visual";visual.layer=10;
                visual.transform.localPosition=Vector3.zero;visual.transform.localRotation=src.rotation;visual.transform.localScale=src.lossyScale*scale;
                var r=visual.GetComponent<Renderer>();r.sharedMaterials=r.sharedMaterials.Select(BorderMaterial).ToArray();r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
                GameObjectUtility.SetStaticEditorFlags(visual,StaticEditorFlags.BatchingStatic|StaticEditorFlags.OccludeeStatic);
                var b=r.bounds;var box=root.AddComponent<BoxCollider>();
                if(kind=="tree")
                {
                    Bounds low=new Bounds();bool first=true;
                    foreach(var v in visual.GetComponent<MeshFilter>().sharedMesh.vertices)
                    {
                        var p=visual.transform.TransformPoint(v);if(p.y>b.min.y+b.size.y*.28f)continue;
                        if(first){low=new Bounds(p,Vector3.zero);first=false;}else low.Encapsulate(p);
                    }
                    float h=Mathf.Min(6,b.size.y*.55f);box.size=new Vector3(Mathf.Max(.3f,low.size.x*.9f),h,Mathf.Max(.3f,low.size.z*.9f));box.center=new Vector3(low.center.x,b.min.y+h*.5f,low.center.z);
                }
                else {box.size=b.size*.92f;box.center=new Vector3(b.center.x,b.min.y+box.size.y*.5f,b.center.z);}
                prefab=PrefabUtility.SaveAsPrefabAsset(root,path);Object.DestroyImmediate(root);
            }
            extensionCache[key]=prefab;return prefab;
        }
    }
}
