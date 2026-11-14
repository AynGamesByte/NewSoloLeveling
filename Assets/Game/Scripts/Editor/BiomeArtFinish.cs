using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static partial class BiomeRouteSceneBuilder
    {
        const string DaisyPath = Library + "/Forest/Groundcover/Groundcover_Forest_04_MeadowDaisies.prefab";

        static void MakeArtDaisies()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(DaisyPath)) return;
            var scene = EditorSceneManager.NewPreviewScene();
            var root = new GameObject("Groundcover_Forest_04_MeadowDaisies");
            SceneManager.MoveGameObjectToScene(root, scene);
            try
            {
                for (int i = 0; i < 3; i++)
                {
                    float x = (i - 1) * .39f, z = i == 1 ? .25f : -.12f, h = i == 1 ? .65f : .43f;
                    Cube(root.transform, "Stem " + i, "Canopy02", new Vector3(x,h/2,z),new Vector3(.055f,h,.055f),false);
                    Cube(root.transform, "Leaf " + i, "Canopy03",new Vector3(x+.09f,h*.4f,z),new Vector3(.23f,.055f,.1f),false,27+i*40);
                    Cube(root.transform, "Petals A " + i,"Cream02",new Vector3(x,h,z),new Vector3(.42f,.09f,.17f),false);
                    Cube(root.transform, "Petals B " + i,"Cream02",new Vector3(x,h,z),new Vector3(.17f,.09f,.42f),false);
                    Cube(root.transform, "Pollen " + i,"Gold02",new Vector3(x,h+.055f,z),new Vector3(.14f,.045f,.14f),false);
                }
                PrefabUtility.SaveAsPrefabAsset(root,DaisyPath);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        static Vector2 ArtPathPoint(Zone zone, float z)
        {
            int seg = Array.FindIndex(zone.path,p=>p[1]>z);
            if (seg<1) seg=zone.path.Length-1;
            var a=Point(zone.path[seg-1]);var b=Point(zone.path[seg]);
            return Vector2.Lerp(a,b,Mathf.InverseLerp(a.y,b.y,z));
        }

        // Shallow relief is authored in four spatial chunks per biome. It has no collision,
        // uses the existing atlas, and avoids thousands of individual tiny renderers.
        static void ArtSurfaceRelief(Zone zone,Transform group)
        {
            var floorMesh=ZoneRoot(GameObject.Find(WorldName).transform,zone).Find("Terrain").GetComponentInChildren<MeshFilter>().sharedMesh;
            string[] trails={"SummerPath","PinePath",zone.trail,zone.trail,"AshPath",zone.trail};
            var chunks=Enumerable.Range(0,4).Select(_=>new List<CombineInstance>()).ToArray();
            for(int row=0;row<125;row++)
            {
                float z=2+row*1.96f;var center=ArtPathPoint(zone,z);
                for(int col=-7;col<=7;col++)
                {
                    // Worn central line remains quiet; clusters get more relief near the verge.
                    if((row*17+col*13+zone.index*7)%5==0 || (Mathf.Abs(col)<2 && row%3!=0))continue;
                    float x=center.x+col*1.5f+(row%2)*.65f;
                    var position=new Vector3(x,0,zone.startZ+z);float y=SpatialSurface(position);
                    if(Mathf.Abs(SpatialSurface(position+Vector3.right*.7f)-y)>.08f || Mathf.Abs(SpatialSurface(position+Vector3.forward*.7f)-y)>.08f)continue;
                    float distance=Distance(new Vector2(x,z),zone.path);
                    if(distance>2.65f && distance<4.65f)continue;
                    bool trail=distance<3.25f;
                    // Exactly the same swatch as the supporting surface; light and tiny side faces
                    // provide the detail, instead of high-contrast confetti across the combat floor.
                    if(!trail && y>.1f)continue;
                    var sourceMesh=trail?Get(Palette+"/"+trails[zone.index]+".prefab").GetComponent<MeshFilter>().sharedMesh:floorMesh;
                    float h=zone.index==3?.025f:.035f;
                    var size=new Vector3(.4f+(row%3)*.11f,h,.48f+(col%3+3)%3*.1f);
                    position.y=y+(trail?.035f:.002f)+h*.5f;
                    chunks[Mathf.Min(3,(int)(z/62.5f))].Add(new CombineInstance {mesh=sourceMesh,
                        transform=Matrix4x4.TRS(position,Quaternion.identity,size)});
                }
                if(row%3==0)
                    foreach(int side in new[]{-1,1})
                    {
                        var tangent=(ArtPathPoint(zone,Mathf.Min(248,z+1))-ArtPathPoint(zone,Mathf.Max(0,z-1))).normalized;
                        var right=new Vector2(tangent.y,-tangent.x);
                        var edge=center+right*side*(3.9f+(row%4)*.1f);
                        var p=new Vector3(edge.x,0,zone.startZ+edge.y);
                        float y=SpatialSurface(p);
                        if(y>.1f)continue;
                        p.y=.034f;
                        chunks[Mathf.Min(3,(int)(z/62.5f))].Add(new CombineInstance {mesh=floorMesh,
                            transform=Matrix4x4.TRS(p,Quaternion.LookRotation(new Vector3(tangent.x,0,tangent.y)),new Vector3(1.3f,.018f,1.1f+(row%3)*.25f))});
                    }
            }
            for(int i=0;i<chunks.Length;i++)
            {
                var mesh=new Mesh { name=zone.biome+"_SurfaceRelief_"+i };mesh.CombineMeshes(chunks[i].ToArray());
                string path="Assets/Game/Environment/BiomeRoute/Meshes/"+mesh.name+".asset";
                var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(existing)
                {
                    existing.Clear();existing.vertices=mesh.vertices;existing.normals=mesh.normals;
                    existing.uv=mesh.uv;existing.triangles=mesh.triangles;existing.RecalculateBounds();
                    Object.DestroyImmediate(mesh);mesh=existing;EditorUtility.SetDirty(mesh);AssetDatabase.SaveAssetIfDirty(mesh);
                }
                else AssetDatabase.CreateAsset(mesh,path);
                var prior=group.Find("Shallow surface relief "+i);
                var go=prior?prior.gameObject:Group(group,"Shallow surface relief "+i).gameObject;
                var filter=go.GetComponent<MeshFilter>();if(!filter)filter=go.AddComponent<MeshFilter>();filter.sharedMesh=mesh;
                var r=go.GetComponent<MeshRenderer>();if(!r)r=go.AddComponent<MeshRenderer>();r.sharedMaterial=Get(Palette+"/Green03.prefab").GetComponent<Renderer>().sharedMaterial;
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        static void ArtCliffStrata(Zone zone,Transform spatial,Transform group)
        {
            string[] faces={"Clay03","PineStone02","Earth03","Snow01","AshStone02","Basalt03"};
            string[] seams={"Clay01","PineStone01","Earth01","Stone03","AshStone01","Basalt01"};
            foreach(Transform t in spatial.Find("Landform"))
            {
                if(!t.name.StartsWith("Cliff shoulder")&&!t.name.StartsWith("Offset escarpment"))continue;
                var b=t.GetComponent<Renderer>().bounds;float side=Mathf.Sign(b.center.x);
                float face=b.center.x-side*b.extents.x;
                for(int i=0;i<3;i++)
                {
                    float y=3.4f+i*(b.size.y-4)/3f;
                    float length=b.size.z*(i==1?.48f:.32f);
                    float z=b.center.z+(i%2==0?-1:1)*b.size.z*.2f;
                    Cube(group,"Exposed stone layer",faces[zone.index],new Vector3(face-side*.18f,y,z),new Vector3(.42f,.55f,length),false);
                    Cube(group,"Inset strata shadow",seams[zone.index],new Vector3(face-side*.025f,y-.38f,z+.8f),new Vector3(.08f,.11f,length*.85f),false);
                }
            }
        }

        static void ArtVergeGardens(Zone zone,Transform group)
        {
            var flowers=CategoryAssets(zone,"Groundcover");
            var fungi=CategoryAssets(zone,"Mushrooms");
            // Chosen camera beats, not a uniform scatter. Clearings between them stay empty.
            float[] beats={18,43,73,104,139,177,215,239};
            for(int i=0;i<beats.Length;i++)
            {
                var p=ArtPathPoint(zone,beats[i]);float side=i%2==0?-1:1;
                p.x+=side*(6.3f+(i%3)*.55f);
                var bank=Group(group,"Verge garden "+(i+1));
                for(int k=0;k<4;k++)
                {
                    string path=zone.index==0&&k%2==0?DaisyPath:flowers[(i+k)%flowers.Length];
                    Grounded(zone,bank,path,"Low flower cluster "+k,p+new Vector2(side*k*.7f,k*.75f),Vector3.one*(k==0?1.25f:1.0f),i*43+k*67,true);
                }
                if(i%3==0)Grounded(zone,bank,fungi[i%fungi.Length],"Fungi at verge",p+new Vector2(side*2.8f,2.5f),Vector3.one*1.2f,i*69,true);
            }
        }

        [MenuItem("Tools/World Route/Art Polish/Finish Environment")]
        public static void FinishArtEnvironment()
        {
            ArtBackupGuard();ReadSpawnReservations();RefreshSpatialGround();
            var world=GameObject.Find(WorldName).transform;
            if(ReadPlan().zones.Any(z=>ZoneRoot(world,z).Find("Art_Finish")))throw new InvalidOperationException("Art finish already exists; edit existing objects instead of duplicating.");
            MakeArtDaisies();
            foreach(var zone in ReadPlan().zones)
            {
                var root=ZoneRoot(world,zone);var group=Group(root,"Art_Finish");
                ArtSurfaceRelief(zone,Group(group,"Surface_Relief"));
                ArtCliffStrata(zone,root.Find("Spatial_Rework"),Group(group,"Cliff_Strata"));
                ArtVergeGardens(zone,Group(group,"Verge_Gardens"));
            }
            Physics.SyncTransforms();EditorSceneManager.MarkSceneDirty(RequireScene());
            Debug.Log("Art finish: six biomes, 24 surface relief chunks, 60 stratified cliff faces, 48 verge gardens; no added blocking terrain.");
        }

        public static void FinishDeadAccents()
        {
            ArtBackupGuard();
            foreach(string category in new[]{"Mushrooms","Groundcover"})
                foreach(string path in AssetDatabase.FindAssets("t:Prefab",new[]{Library+"/Dead/"+category}).Select(AssetDatabase.GUIDToAssetPath))
                {
                    var go=PrefabUtility.LoadPrefabContents(path);
                    try
                    {
                        foreach(var f in go.GetComponentsInChildren<MeshFilter>())
                        {
                            if(f.name.StartsWith("MainCap")||f.name.StartsWith("TwinCap"))SetColor(f,"Purple02");
                            if(f.name.StartsWith("ShelfTop"))SetColor(f,"AshAccent");
                            if(f.name.StartsWith("SeedHead"))SetColor(f,"Gold01");
                            if(f.name.StartsWith("Petal0"))SetColor(f,"AshAccent");
                        }
                        PrefabUtility.SaveAsPrefabAsset(go,path);
                    }
                    finally{PrefabUtility.UnloadPrefabContents(go);}
                }
            // Update only these authored flower/fungus overrides in the existing scene.
            var dead=ZoneRoot(GameObject.Find(WorldName).transform,ReadPlan().zones[4]);
            foreach(var f in dead.GetComponentsInChildren<MeshFilter>())
            {
                if(f.name.StartsWith("MainCap")||f.name.StartsWith("TwinCap"))SetColor(f,"Purple02");
                if(f.name.StartsWith("ShelfTop"))SetColor(f,"AshAccent");
                if(f.name.StartsWith("SeedHead"))SetColor(f,"Gold01");
                if(f.name.StartsWith("Petal0"))SetColor(f,"AshAccent");
            }
            EditorSceneManager.MarkSceneDirty(RequireScene());
        }

        public static void ValidateArtFinish()
        {
            ArtBackupGuard();
            ValidateSpatialLayout();ProbeSpatialTraversal();ProbeSpatialRamps();
            foreach(string file in new[]{"Validation.txt","Traversal.txt","Ramps.txt"})File.Copy(SpatialReview+"/"+file,ArtReview+"/"+file,true);
            string after=GameplaySnapshot();File.WriteAllText(ArtReview+"/GameplayAfter.json",after);
            var problems=new List<string>();
            foreach(string file in new[]{"Validation.txt","Traversal.txt","Ramps.txt"})
                if(File.ReadAllText(ArtReview+"/"+file).Contains("FAIL"))problems.Add("Failed route check: "+file);
            if(after!=File.ReadAllText(ArtReview+"/GameplayBefore.json"))problems.Add("Gameplay snapshot changed.");
            int retained=0;
            foreach(string line in File.ReadAllLines(ArtReview+"/PrefabGuidsBefore.txt"))
            {
                int split=line.IndexOf(' ');string guid=line.Substring(0,split),path=line.Substring(split+1);
                if(AssetDatabase.AssetPathToGUID(path)!=guid)problems.Add("Prefab reference changed: "+path);else retained++;
            }
            var atlas=Get(Palette+"/Green03.prefab").GetComponent<Renderer>().sharedMaterial;
            int prefabs=0;
            foreach(string path in AssetDatabase.FindAssets("t:Prefab",new[]{Library}).Select(AssetDatabase.GUIDToAssetPath))
            {
                var go=Get(path);prefabs++;
                if(go.GetComponentsInChildren<Renderer>(true).Any(r=>r.sharedMaterials.Length!=1||!r.sharedMaterial||r.sharedMaterial.mainTexture!=atlas.mainTexture||r.sharedMaterial.shader!=atlas.shader))problems.Add("Palette/shader mismatch: "+path);
                if(go.GetComponentsInChildren<MeshFilter>(true).Any(f=>!f.sharedMesh))problems.Add("Missing mesh: "+path);
            }
            File.WriteAllText(ArtReview+"/ArtValidation.txt","Existing Nature prefab GUIDs preserved="+retained+"\nCubeBiomes prefabs checked="+prefabs+"\n"+
                "Gameplay component/transform snapshot="+(after==File.ReadAllText(ArtReview+"/GameplayBefore.json")?"identical":"different")+"\n"+
                (problems.Count==0?"PASS":string.Join("\n",problems)+"\nFAIL"));
            if(problems.Count>0)throw new InvalidOperationException(string.Join("; ",problems));
        }

        public static void RepairArtRouteClearances()
        {
            ArtBackupGuard();var world=GameObject.Find(WorldName).transform;
            var gateway=world.Find("02_Conifer_250m/Borders/Biome gateway - clear width 13.8m");
            var shoulder=world.Find("02_Conifer_250m/Borders/Gateway shoulder -1 1");
            var innerShoulder=world.Find("02_Conifer_250m/Borders/Gateway shoulder -1 0");
            var tree=world.Find("01_Forest_250m/Spatial_Rework/Canopy_Groups/Composed canopy 16");
            if(!gateway||!shoulder||!innerShoulder||!tree)throw new InvalidOperationException("Expected authored clearance targets missing.");
            // Preserve the user's large scales and shapes; move only the obstructing pieces.
            var p=gateway.position;p.x=-2.3f;gateway.position=p;
            p=shoulder.position;p.x=-62.69f;shoulder.position=p;
            p=tree.position;p.x=-14.4f;tree.position=p;
            p=innerShoulder.position;p.x=-27.04f;p.z=276.34f;innerShoulder.position=p;
            foreach(var t in new[]{gateway,shoulder,innerShoulder,tree})PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            Physics.SyncTransforms();RefreshSpatialGround();
            foreach(var zone in ReadPlan().zones)ArtSurfaceRelief(zone,ZoneRoot(world,zone).Find("Art_Finish/Surface_Relief"));
            EditorSceneManager.MarkSceneDirty(RequireScene());
        }
    }
}
