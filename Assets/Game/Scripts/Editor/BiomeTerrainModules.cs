using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static partial class BiomeRouteSceneBuilder
    {
        const string ModuleReview="Captures/TerrainModules";
        static readonly string[] ModuleBodies={"Clay03","PineStone01","Earth03","Stone02","AshStone01","Basalt01"};
        static readonly string[] ModuleFaces={"Clay02","PineStone02","Earth02","Stone04","AshStone02","Basalt03"};
        static readonly string[] ModuleCaps={"Canopy03","PineGround","Amber03","Snow02","AshStone02","Basalt02"};
        static readonly string[] ModuleStrata={"Clay03","PineStone03","Earth03","Ice02","AshStone03","Basalt03"};

        static string ModulePath(int biome,int kind)
        {
            if(kind<=3&&biome==0)return Library+"/Forest/Borders/Border_"+kind.ToString("000")+".prefab";
            string name=kind==1?"Backdrop":kind==2?"LayeredOutcrop":kind==3?"ButtressedCliff":kind==4?"Terrace":kind==5?"Slope":"ZoneGround";
            return Library+"/"+Biomes[biome]+"/Borders/Terrain_"+Biomes[biome]+"_"+kind.ToString("00")+"_"+name+".prefab";
        }

        static void ModuleGuard()
        {
            RequireScene();
            if(!File.Exists(ModuleReview+"/Backup.txt")||!File.ReadAllText(ModuleReview+"/Backup.txt").Contains("CRC verified"))
                throw new InvalidOperationException("A verified scene/asset backup is required.");
        }

        static Transform ModuleBody(Transform root)
        {
            return root.Cast<Transform>().FirstOrDefault(t=>t.name.StartsWith("Backing cliff")||t.name.StartsWith("Cliff shoulder")||t.name=="Body");
        }

        static Bounds ModuleSolidBounds(Transform root)
        {
            bool found=false;var b=new Bounds();
            foreach(var c in root.GetComponentsInChildren<BoxCollider>(true))
                for(int i=0;i<8;i++)
                {
                    var p=c.center+Vector3.Scale(c.size*.5f,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
                    p=root.InverseTransformPoint(c.transform.TransformPoint(p));
                    if(!found){b=new Bounds(p,Vector3.zero);found=true;}else b.Encapsulate(p);
                }
            if(!found)throw new InvalidOperationException("Module needs a solid body: "+root.name);
            return b;
        }

        static void AlignUserModuleCap(GameObject root)
        {
            var body=ModuleBody(root.transform);
            var cap=root.transform.Cast<Transform>().Single(t=>t.name.StartsWith("Backing rim")||t.name.StartsWith("Overhanging grass ledge"));
            if(Quaternion.Angle(body.localRotation,Quaternion.identity)>.01f)throw new InvalidOperationException("Unexpected rotated native body");
            var b=ModuleSolidBounds(root.transform);var size=cap.localScale;
            size.x=Mathf.Max(size.x,b.size.x*1.05f);size.z=Mathf.Max(size.z,b.size.z*1.05f);
            cap.localScale=size;cap.localRotation=body.localRotation;
            cap.localPosition=new Vector3(b.center.x,b.max.y+size.y*.5f-.02f,b.center.z);
            PrefabUtility.RecordPrefabInstancePropertyModifications(cap);
        }

        static void TintModule(GameObject root,int biome)
        {
            foreach(var f in root.GetComponentsInChildren<MeshFilter>(true))
            {
                string name=f.name;
                string color=name.StartsWith("Backing rim")||name.StartsWith("Overhanging")?ModuleCaps[biome]:
                    name.StartsWith("Warm upper face")?ModuleFaces[biome]:
                    name.StartsWith("Exposed stone layer")?ModuleStrata[biome]:
                    name.StartsWith("RootDrop")?(biome==1?"Bark02":biome==2?"Brown03":biome==3?"Stone03":biome==4?"AshWood02":"Basalt01"):
                    name.StartsWith("Rock recess")?ModuleFaces[biome]:ModuleBodies[biome];
                SetColor(f,color);
            }
        }

        static void BuildFunctionalModule(int biome,int kind)
        {
            string path=ModulePath(biome,kind);if(AssetDatabase.LoadAssetAtPath<GameObject>(path))return;
            var scene=EditorSceneManager.NewPreviewScene();var root=new GameObject(Path.GetFileNameWithoutExtension(path));SceneManager.MoveGameObjectToScene(root,scene);
            try
            {
                Cube(root.transform,"Body",ModuleBodies[biome],Vector3.zero,Vector3.one,true);
                if(kind!=6)
                {
                    Cube(root.transform,"Aligned overhanging cap",ModuleCaps[biome],new Vector3(0,.52f,0),new Vector3(1.05f,.05f,1.05f),false);
                    if(kind==4)
                        for(int side=-1;side<=1;side+=2)
                        {
                            Cube(root.transform,"Natural strata "+side,ModuleFaces[biome],new Vector3(side*.503f,-.12f,.07f),new Vector3(.008f,.07f,.58f),false);
                            Cube(root.transform,"Natural strata end "+side,ModuleFaces[biome],new Vector3(-.06f,.16f,side*.503f),new Vector3(.62f,.06f,.008f),false);
                        }
                }
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }

        [MenuItem("Tools/World Route/Terrain Modules/1 - Prepare Reusable Prefabs")]
        public static void PrepareTerrainModules()
        {
            ModuleGuard();
            for(int kind=1;kind<=3;kind++)
            {
                string path=ModulePath(0,kind);var root=PrefabUtility.LoadPrefabContents(path);
                try{AlignUserModuleCap(root);PrefabUtility.SaveAsPrefabAsset(root,path);}
                finally{PrefabUtility.UnloadPrefabContents(root);}
            }
            // Instantiate-and-save retains the user's three assets as the bases of true Prefab Variants.
            for(int biome=1;biome<6;biome++)
                for(int kind=1;kind<=3;kind++)
                {
                    string path=ModulePath(biome,kind);if(AssetDatabase.LoadAssetAtPath<GameObject>(path))continue;
                    var scene=EditorSceneManager.NewPreviewScene();
                    var root=(GameObject)PrefabUtility.InstantiatePrefab(Get(ModulePath(0,kind)),scene);
                    try
                    {
                        root.name=Path.GetFileNameWithoutExtension(path);root.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
                        TintModule(root,biome);
                        if(kind>1&&(biome==3||biome==5))
                        {
                            var b=ModuleSolidBounds(root.transform);string color=biome==3?"Ice02":"Lava02";
                            foreach(int side in new[]{-1,1})
                                Cube(root.transform,biome==3?"Ice vein":"Lava vein",color,
                                    new Vector3(b.center.x+side*(b.extents.x+.025f),b.center.y,b.center.z+b.size.z*.16f),
                                    new Vector3(.07f,b.size.y*.53f,.65f),false);
                        }
                        PrefabUtility.SaveAsPrefabAsset(root,path);
                    }
                    finally{EditorSceneManager.ClosePreviewScene(scene);}
                }
            for(int biome=0;biome<6;biome++)for(int kind=4;kind<=6;kind++)BuildFunctionalModule(biome,kind);
            AssetDatabase.SaveAssets();BoundsCache.Clear();Prefabs.Clear();
            File.WriteAllText(ModuleReview+"/Prepared.txt","3 user source modules, 15 biome Prefab Variants, 18 functional terrain prefabs.\nSource GUIDs retained; caps aligned and wider than their solid bodies.\n");
        }

        static GameObject FitTerrainModule(Zone zone,Transform parent,Transform source,int kind,int variation)
        {
            string path=ModulePath(zone.index,kind);var prefab=Get(path);var body=ModuleBody(prefab.transform);
            var position=source.position;var rotation=source.rotation;var size=source.lossyScale;
            // Quarter turns are useful on walls; for rectangular pieces use 0/180 to retain the footprint.
            if(kind<=3)rotation=Quaternion.Euler(0,(variation%2)*180,0);
            var scale=new Vector3(size.x/body.localScale.x,size.y/body.localScale.y,size.z/body.localScale.z);
            var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);go.name=source.name;
            go.transform.localScale=scale;
            go.transform.SetPositionAndRotation(position-rotation*Vector3.Scale(body.localPosition,scale),rotation);
            PrefabUtility.RecordPrefabInstancePropertyModifications(go);
            PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
            return go;
        }

        static void RemoveModuleSources(IEnumerable<Transform> sources)
        {
            foreach(var t in sources.Where(t=>t).Distinct().ToArray())Object.DestroyImmediate(t.gameObject);
        }

        static bool IsSlope(Transform t)
        {
            return t.name.Contains("approach")||t.name.Contains("access")||t.name.Contains("ramp")||t.name.StartsWith("Ridge ");
        }

        static void ConvertModuleZone(Zone zone,StringBuilder report)
        {
            var root=ZoneRoot(GameObject.Find(WorldName).transform,zone);var land=root.Find("Spatial_Rework/Landform");
            if(land.Cast<Transform>().Any(t=>PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject).Contains("/Terrain_")))
                throw new InvalidOperationException("Zone already modular: "+zone.biome);
            var sources=land.Cast<Transform>().ToArray();int direct=sources.Count(t=>t.GetComponent<MeshFilter>()),placed=0;
            // Work on the snapshot so newly instantiated modules can never be picked up as sources.
            var consumed=new HashSet<Transform>();
            int variation=0;
            foreach(var body in sources.Where(t=>t.name.StartsWith("Backing cliff")||t.name.StartsWith("Cliff shoulder")||t.name.StartsWith("Offset escarpment")))
            {
                bool back=body.name.StartsWith("Backing cliff"),forest=body.name.StartsWith("Cliff shoulder");
                string id=body.name.Substring((back?"Backing cliff":forest?"Cliff shoulder":"Offset escarpment").Length);
                string[] prefixes=back?new[]{"Backing cliff","Backing rim"}:forest?new[]{"Cliff shoulder","Warm upper face","Overhanging grass ledge","Rock recess shelf"}:
                    new[]{"Offset escarpment","Layered face","Overhanging rim","Foot ledge","Ice seam","Lava fall"};
                FitTerrainModule(zone,land,body,back?1:2+(variation%2),variation);placed++;variation++;
                foreach(var t in sources.Where(t=>prefixes.Any(prefix=>t.name==prefix+id)))consumed.Add(t);
            }
            var pairs=new[] {
                new[]{"Mushroom overlook earth","Mushroom overlook grass"},new[]{"Eastern grove terrace earth","Eastern grove terrace grass"},
                new[]{"Near trail knoll earth","Near trail knoll turf"},new[]{"Grove island earth","Grove island moss"},
                new[]{"Exploration terrace body 0","Exploration terrace top 0"},new[]{"Exploration terrace body 1","Exploration terrace top 1"}
            };
            foreach(var pair in pairs)
            {
                var body=sources.FirstOrDefault(t=>t.name==pair[0]);if(!body)continue;
                var go=FitTerrainModule(zone,land,body,4,0);placed++;consumed.Add(body);
                var cap=sources.FirstOrDefault(t=>t.name==pair[1]);
                if(cap)
                {
                    // Retain local color/height choices without an independent cap transform in the scene.
                    var f=go.transform.Find("Aligned overhanging cap").GetComponent<MeshFilter>();SetColor(f,MeshColor(cap.GetComponent<MeshFilter>()));consumed.Add(cap);
                }
            }
            foreach(var body in sources.Where(t=>!consumed.Contains(t)&&t.GetComponent<MeshFilter>()))
            {
                if(body.name=="Snow drift crest"){consumed.Add(body);continue;}
                if(body.name=="Broad playable ridge"||IsSlope(body)||body.name=="Snow drift shoulder")
                {
                    var go=FitTerrainModule(zone,land,body,IsSlope(body)?5:4,0);
                    // Keep the complete collision geometry and ramp pose exactly as authored.
                    string color=MeshColor(body.GetComponent<MeshFilter>());
                    foreach(var f in go.GetComponentsInChildren<MeshFilter>())SetColor(f,color);
                }
                else FitTerrainModule(zone,land,body,1,variation++);
                placed++;consumed.Add(body);
            }
            RemoveModuleSources(consumed);
            // The strata now live in the reusable cliff prefabs.
            var strata=root.Find("Art_Finish/Cliff_Strata");if(strata)Object.DestroyImmediate(strata.gameObject);
            foreach(var ground in root.Find("Terrain").Cast<Transform>().Where(t=>t.GetComponent<MeshFilter>()).ToArray())
            {
                var go=FitTerrainModule(zone,ground.parent,ground,6,0);SetColor(go.GetComponentInChildren<MeshFilter>(),MeshColor(ground.GetComponent<MeshFilter>()));Object.DestroyImmediate(ground.gameObject);
            }
            report.AppendLine(zone.biome+": standalone landform cubes "+direct+" -> "+land.Cast<Transform>().Count(t=>t.GetComponent<MeshFilter>())+"; reusable modules="+placed);
        }

        [MenuItem("Tools/World Route/Terrain Modules/2 - Replace Scene Terrain")]
        public static void ConvertTerrainModules()
        {
            ModuleGuard();if(!File.Exists(ModuleReview+"/Prepared.txt"))throw new InvalidOperationException("Prepare reusable terrain prefabs first.");
            var report=new StringBuilder();foreach(var zone in ReadPlan().zones)ConvertModuleZone(zone,report);
            Physics.SyncTransforms();RefreshSpatialGround();
            EditorSceneManager.MarkSceneDirty(RequireScene());File.WriteAllText(ModuleReview+"/Conversion.txt",report.ToString());
        }

        public static void ValidateTerrainModules()
        {
            ModuleGuard();ValidateSpatialLayout();ProbeSpatialTraversal();ProbeSpatialRamps();
            var errors=new List<string>();
            foreach(string file in new[]{"Validation.txt","Traversal.txt","Ramps.txt"})
            {
                string content=File.ReadAllText(SpatialReview+"/"+file);File.WriteAllText(ModuleReview+"/"+file,content);
                if(content.Contains("FAIL"))errors.Add(file+" failed");
            }
            int modules=0;
            foreach(var zone in ReadPlan().zones)
            {
                var land=ZoneRoot(GameObject.Find(WorldName).transform,zone).Find("Spatial_Rework/Landform");
                foreach(Transform t in land)
                {
                    if(t.GetComponent<MeshFilter>())errors.Add("Standalone terrain cube: "+zone.biome+"/"+t.name);
                    if(!PrefabUtility.IsPartOfPrefabInstance(t.gameObject))errors.Add("Terrain is not a prefab instance: "+t.name);
                    modules++;
                }
            }
            string after=GameplaySnapshot();File.WriteAllText(ModuleReview+"/GameplayAfter.json",after);
            if(after!=File.ReadAllText(ModuleReview+"/GameplayBefore.json"))errors.Add("Gameplay snapshot changed");
            File.WriteAllText(ModuleReview+"/ModulesValidation.txt","Terrain module instances="+modules+"\n"+string.Join("\n",errors)+"\n"+(errors.Count==0?"PASS":"FAIL"));
            if(errors.Count>0)throw new InvalidOperationException(string.Join("; ",errors));
        }

        public static void FinishModuleBoundary()
        {
            ModuleGuard();var world=GameObject.Find(WorldName).transform;var forest=ReadPlan().zones[0];
            var land=ZoneRoot(world,forest).Find("Spatial_Rework/Landform");
            if(!land.Cast<Transform>().Any(t=>t.name=="Backing cliff 1 5"))
            {
                var anchor=new GameObject("Backing cliff 1 5"){hideFlags=HideFlags.HideAndDontSave};
                try
                {
                    anchor.transform.position=new Vector3(62,6.4f,184.875f);anchor.transform.localScale=new Vector3(18,12.8f,31.25f);
                    FitTerrainModule(forest,land,anchor.transform,1,0);
                }
                finally{Object.DestroyImmediate(anchor);}
            }
            var conifer=ZoneRoot(world,ReadPlan().zones[1]);
            var cliff=conifer.Find("Spatial_Rework/Landform").Cast<Transform>().Single(t=>t.name=="Offset escarpment -1/0");
            var shoulder=conifer.Find("Borders").Cast<Transform>().Single(t=>t.name=="Gateway shoulder -1 0");
            foreach(var t in new[]{cliff,shoulder})
            {
                float front=t.GetComponentsInChildren<Collider>().Where(c=>c.bounds.min.y<2.2f&&c.bounds.max.y>.1f).Min(c=>c.bounds.min.z);
                float delta=Mathf.Max(0,263.5f-front);
                t.position+=Vector3.forward*delta;PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            }
            Physics.SyncTransforms();RefreshSpatialGround();EditorSceneManager.MarkSceneDirty(RequireScene());
        }

        static string DetailPath(string biome,string name)
        {
            return Library+"/"+biome+"/NaturalProps/TerrainDetail_"+biome+"_"+name+".prefab";
        }

        static void SaveDetailCluster(string path,Transform[] sources)
        {
            if(AssetDatabase.LoadAssetAtPath<GameObject>(path))return;
            var scene=EditorSceneManager.NewPreviewScene();var root=new GameObject(Path.GetFileNameWithoutExtension(path));SceneManager.MoveGameObjectToScene(root,scene);
            try
            {
                foreach(var t in sources)
                {
                    var go=Cube(root.transform,t.name,MeshColor(t.GetComponent<MeshFilter>()),t.position-sources[0].position,t.lossyScale,false);
                    go.transform.rotation=t.rotation;PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
                }
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }

        static void SaveLavaDetail(string path,bool vein)
        {
            if(AssetDatabase.LoadAssetAtPath<GameObject>(path))return;
            var scene=EditorSceneManager.NewPreviewScene();var root=new GameObject(Path.GetFileNameWithoutExtension(path));SceneManager.MoveGameObjectToScene(root,scene);
            try
            {
                Cube(root.transform,"Main lava",vein?"Lava02":"Lava01",Vector3.zero,Vector3.one,false);
                Cube(root.transform,"Hot core","Lava03",vein?new Vector3(0,0,-.01f):new Vector3(.1f,.52f,-.07f),vein?new Vector3(.24f,.65f,1.04f):new Vector3(.47f,.08f,.63f),false);
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }

        // These final 16 loose palette cubes are scenery surfaces, not border walls.
        // Group their repeated compositions into reusable props as well.
        public static void ConvertRegionalCubeProps()
        {
            ModuleGuard();var world=GameObject.Find(WorldName).transform;
            var conifer=ZoneRoot(world,ReadPlan().zones[1]).Find("Spatial_Rework/Regional_Focal_Forms");
            var pool=conifer.Cast<Transform>().Where(t=>t.name=="Spring water surface"||t.name=="Spring water inlet").ToArray();
            if(pool.Length==2)
            {
                string path=DetailPath("Conifer","SpringPool");SaveDetailCluster(path,pool);
                Instance(path,conifer,"Spring pool module",pool[0].position,Vector3.one,0);RemoveModuleSources(pool);
            }
            var autumn=ZoneRoot(world,ReadPlan().zones[2]).Find("Spatial_Rework/Regional_Focal_Forms");
            foreach(var leaf in autumn.Cast<Transform>().Where(t=>t.name=="Copper leaf bank").ToArray())
            {
                var edge=autumn.Cast<Transform>().Where(t=>t.name=="Gold leaf edge").OrderBy(t=>(t.position-leaf.position).sqrMagnitude).First();
                string path=DetailPath("Autumn","LeafCarpet");SaveDetailCluster(path,new[]{leaf,edge});
                Instance(path,autumn,"Fallen leaf carpet module",leaf.position,Vector3.one,0);RemoveModuleSources(new[]{leaf,edge});
            }
            var lava=ZoneRoot(world,ReadPlan().zones[5]).Find("Spatial_Rework/Regional_Focal_Forms");
            foreach(var t in lava.Cast<Transform>().Where(t=>t.GetComponent<MeshFilter>()).ToArray())
            {
                bool vein=t.name.StartsWith("Caldera hot fracture");string path=DetailPath("Volcanic",vein?"LavaVein":"LavaPool");SaveLavaDetail(path,vein);
                var go=Instance(path,lava,t.name+" module",t.position,t.localScale,0);go.transform.rotation=t.rotation;PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
                Object.DestroyImmediate(t.gameObject);
            }
            EditorSceneManager.MarkSceneDirty(RequireScene());
        }

        public static void AuditTerrainModuleAssets()
        {
            ModuleGuard();var errors=new List<string>();int variants=0,caps=0;
            for(int biome=0;biome<6;biome++)
                for(int kind=1;kind<=6;kind++)
                {
                    string path=ModulePath(biome,kind);var go=Get(path);
                    if(biome>0&&kind<=3)
                    {
                        if(PrefabUtility.GetPrefabAssetType(go)!=PrefabAssetType.Variant)errors.Add("Expected linked Prefab Variant: "+path);
                        else variants++;
                    }
                    if(kind==6)continue;
                    var body=ModuleBody(go.transform);
                    var cap=go.transform.Cast<Transform>().Single(t=>t.name.StartsWith("Backing rim")||t.name.StartsWith("Overhanging grass ledge")||t.name=="Aligned overhanging cap");
                    var b=ModuleSolidBounds(go.transform);
                    if(Quaternion.Angle(body.localRotation,cap.localRotation)>.01f)errors.Add("Cap angle differs from body: "+path);
                    var min=cap.localPosition-cap.localScale*.5f;var max=cap.localPosition+cap.localScale*.5f;
                    if(min.x>=b.min.x||min.z>=b.min.z||max.x<=b.max.x||max.z<=b.max.z)errors.Add("Cap has no overhang: "+path);
                    if(Mathf.Abs(min.y-b.max.y)>.025f)errors.Add("Cap/body gap: "+path);
                    caps++;
                }
            var world=GameObject.Find(WorldName);
            var loose=world.GetComponentsInChildren<MeshFilter>().Select(f=>PrefabUtility.GetOutermostPrefabInstanceRoot(f.gameObject))
                .Where(go=>go&&PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go).StartsWith("Assets/Prefabs/Base/")).Distinct().ToArray();
            if(loose.Length>0)errors.Add("Standalone active base cubes remain: "+loose.Length);
            string report="Terrain library prefabs=36; linked biome variants="+variants+"; aligned overhanging caps="+caps+"\nActive standalone palette cube instances in CubeBiomes_World="+loose.Length+"\n"+string.Join("\n",errors)+"\n"+(errors.Count==0?"PASS":"FAIL");
            File.WriteAllText(ModuleReview+"/AssetAudit.txt",report);if(errors.Count>0)throw new InvalidOperationException(string.Join("; ",errors));
        }

        public static void CaptureTerrainModuleLibrary()
        {
            ModuleGuard();string folder=ModuleReview+"/Library";Directory.CreateDirectory(folder);
            var preview=EditorSceneManager.NewPreviewScene();var objects=new List<GameObject>();
            var cameraObject=new GameObject("Module library camera");SceneManager.MoveGameObjectToScene(cameraObject,preview);
            var camera=cameraObject.AddComponent<Camera>();camera.scene=preview;camera.cameraType=CameraType.Preview;camera.orthographic=true;
            camera.orthographicSize=30;camera.farClipPlane=250;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.18f,.23f,.27f);
            var sunObject=new GameObject("Module library light");SceneManager.MoveGameObjectToScene(sunObject,preview);
            var sun=sunObject.AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=2;sun.color=new Color(1,.98f,.94f);sunObject.transform.rotation=Quaternion.Euler(48,-35,0);
            var rt=RenderTexture.GetTemporary(1800,1000,24);var active=RenderTexture.active;var tex=new Texture2D(1800,1000,TextureFormat.RGB24,false);bool fog=RenderSettings.fog;
            try
            {
                camera.targetTexture=rt;RenderSettings.fog=false;
                for(int biome=0;biome<6;biome++)
                {
                    for(int row=0;row<2;row++)for(int kind=1;kind<=3;kind++)
                    {
                        var root=(GameObject)PrefabUtility.InstantiatePrefab(Get(ModulePath(biome,kind)),preview);objects.Add(root);
                        var body=ModuleBody(root.transform);float factor=.48f;
                        var rotation=Quaternion.Euler(0,row*180,0);var center=new Vector3((kind-2)*15,body.localScale.y*factor*.5f,(row==0?-1:1)*12);
                        root.transform.localScale=Vector3.one*factor;root.transform.SetPositionAndRotation(center-rotation*(body.localPosition*factor),rotation);
                    }
                    camera.transform.position=new Vector3(42,33,-57);camera.transform.LookAt(new Vector3(0,5,0));camera.Render();camera.Render();
                    RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1800,1000),0,0);tex.Apply();File.WriteAllBytes(folder+"/"+Biomes[biome]+".png",tex.EncodeToPNG());
                    foreach(var go in objects)Object.DestroyImmediate(go);objects.Clear();
                }
            }
            finally{RenderSettings.fog=fog;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);EditorSceneManager.ClosePreviewScene(preview);}
        }
    }
}
