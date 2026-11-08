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
        static void GroundExisting(Transform t)
        {
            var rs=t.GetComponentsInChildren<Renderer>(); if(rs.Length==0)return;
            float bottom=rs.Min(r=>r.bounds.min.y);
            t.position+=Vector3.up*(SpatialSurface(t.position)-bottom);
            PrefabUtility.RecordPrefabInstancePropertyModifications(t);
        }

        static void PoseRamp(Zone zone,Transform ramp,Vector3 a,Vector3 b,float width)
        {
            a.z+=zone.startZ;b.z+=zone.startZ;var rotation=Quaternion.LookRotation((b-a).normalized,Vector3.up);
            ramp.SetPositionAndRotation((a+b)*.5f-rotation*Vector3.up*.325f,rotation);
            ramp.localScale=new Vector3(width,.65f,Vector3.Distance(a,b)+.16f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(ramp);
        }

        static void EnsureSpatialMeshFolder()
        {
            string path="Assets/Game";
            foreach(string part in new[]{"Environment","BiomeRoute","Meshes"})
            {if(!AssetDatabase.IsValidFolder(path+"/"+part))AssetDatabase.CreateFolder(path,part);path+="/"+part;}
        }

        static void AuthoredTrailMesh(Zone zone,Transform spatial)
        {
            EnsureSpatialMeshFolder();
            var points=SpatialLine(zone,zone.path,2);var vertices=new Vector3[points.Count*2];var triangles=new int[(points.Count-1)*6];var uv=new Vector2[vertices.Length];
            string color=zone.index==0?"Green03":zone.trail;
            var sample=Get(Palette+"/"+color+".prefab");var colorUV=sample.GetComponent<MeshFilter>().sharedMesh.uv[0];
            for(int i=0;i<points.Count;i++)
            {
                var incoming=i>0?(points[i]-points[i-1]).normalized:(points[1]-points[0]).normalized;
                var outgoing=i+1<points.Count?(points[i+1]-points[i]).normalized:incoming;
                var r0=Vector3.Cross(Vector3.up,incoming);var r1=Vector3.Cross(Vector3.up,outgoing);var miter=(r0+r1).normalized;
                float width=3.6f/Mathf.Max(.8f,Vector3.Dot(miter,r0));
                for(int side=0;side<2;side++)
                {
                    var p=points[i]+miter*width*(side==0?-1:1);p.y=SpatialSurface(p)+.026f;
                    vertices[i*2+side]=p;uv[i*2+side]=colorUV;
                }
                if(i+1<points.Count)
                {int t=i*6,v=i*2;triangles[t]=v;triangles[t+1]=v+2;triangles[t+2]=v+1;triangles[t+3]=v+1;triangles[t+4]=v+2;triangles[t+5]=v+3;}
            }
            string asset="Assets/Game/Environment/BiomeRoute/Meshes/"+zone.biome+"_WalkingTrail.asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(asset);bool create=!mesh;
            if(create)mesh=new Mesh{name=zone.biome+" authored walking trail"};else mesh.Clear();
            mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();
            if(create)AssetDatabase.CreateAsset(mesh,asset);else EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssetIfDirty(mesh);
            var transform=spatial.Find("Authored_Trail_Surface");
            if(!transform){transform=Group(spatial,"Authored_Trail_Surface");transform.gameObject.AddComponent<MeshFilter>();transform.gameObject.AddComponent<MeshRenderer>();}
            // Vertices are authored in scene coordinates; the environment root remains at identity.
            transform.position=Vector3.zero;transform.rotation=Quaternion.identity;transform.localScale=Vector3.one;
            transform.GetComponent<MeshFilter>().sharedMesh=mesh;var renderer=transform.GetComponent<MeshRenderer>();renderer.sharedMaterial=sample.GetComponent<Renderer>().sharedMaterial;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            spatial.Find("Walking_Trail").gameObject.SetActive(false);
        }

        [MenuItem("Tools/World Route/Spatial Rework/Polish Trail Readability")]
        public static void PolishSpatialReadability()
        {
            RequireScene();ReadSpawnReservations();var plan=ReadPlan();var world=GameObject.Find(WorldName).transform;
            var winter=ZoneRoot(world,plan.zones[3]).Find("Spatial_Rework/Landform");
            foreach(Transform drift in winter)
                if(drift.name.StartsWith("Snow drift")&&drift.position.x>0)
                {var p=drift.position;p.x=drift.name=="Snow drift shoulder"?35:37;drift.position=p;PrefabUtility.RecordPrefabInstancePropertyModifications(drift);}
            Physics.SyncTransforms();RefreshSpatialGround();
            foreach(var zone in plan.zones)
            {
                var spatial=ZoneRoot(world,zone).Find("Spatial_Rework");
                var placements=new List<Transform>();
                foreach(Transform bank in spatial.Find("Groundcover_Banks"))foreach(Transform prop in bank)placements.Add(prop);
                foreach(Transform prop in spatial.Find("Near_Trail_Accents"))placements.Add(prop);
                foreach(var prop in placements)
                {
                    var rs=prop.GetComponentsInChildren<Renderer>();if(rs.Length==0)continue;var bounds=rs[0].bounds;foreach(var r in rs.Skip(1))bounds.Encapsulate(r.bounds);
                    float radius=Mathf.Min(3.8f,Mathf.Max(bounds.extents.x,bounds.extents.z));var origin=new Vector2(prop.position.x,prop.position.z-zone.startZ);
                    bool solid=prop.GetComponentsInChildren<Collider>().Length>0;
                    Func<Vector2,bool> clear=p=>Mathf.Abs(p.x)<49 && Distance(p,zone.path)>4.8f+radius
                        &&zone.branches.All(b=>Distance(p,b.points)>b.width*.5f+radius+.4f)
                        &&(!solid||zone.index!=0||spawnReservations.All(s=>Vector2.Distance(s,new Vector2(p.x,p.y+zone.startZ))>4.2f+radius));
                    if(clear(origin))continue;
                    bool found=false;
                    for(int ring=1;ring<=8&&!found;ring++)
                        for(int k=0;k<12;k++)
                        {
                            float angle=k*Mathf.PI/6;var candidate=origin+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*ring*2;
                            if(candidate.y<4||candidate.y>246||!clear(candidate))continue;
                            prop.position=new Vector3(candidate.x,prop.position.y,zone.startZ+candidate.y);GroundExisting(prop);found=true;break;
                        }
                }
                AuthoredTrailMesh(zone,spatial);
            }
            Physics.SyncTransforms();EditorSceneManager.MarkSceneDirty(RequireScene());
        }

        [MenuItem("Tools/World Route/Spatial Rework/Fix Tested Clearances")]
        public static void FixSpatialClearances()
        {
            RequireScene();var world=GameObject.Find(WorldName).transform;var plan=ReadPlan();
            foreach(var zone in plan.zones)
            {
                var spatial=ZoneRoot(world,zone).Find("Spatial_Rework");var terrain=spatial.Find("Landform");
                if(zone.index>0)
                    for(int i=0;i<2;i++)
                    {
                        float side=i==0?-1:1,z=i==0?83:183,h=zone.index==3?1.8f:2.8f;
                        PoseRamp(zone,terrain.Find("Exploration ramp "+i),new Vector3(side*41,.025f,i==0?z+28:z-28),new Vector3(side*41,h+.24f,i==0?z+11:z-11),10);
                    }
                // The originally authored small groundcover became too tall after the camera pass.
                var near=spatial.Find("Near_Trail_Accents");
                foreach(Transform item in near)
                    if(item.name.StartsWith("Trail-side bloom bank"))
                    {
                        int k=int.Parse(item.name.Substring(item.name.LastIndexOf('/')+1));item.localScale=Vector3.one*(1.1f+k*.18f);
                        PrefabUtility.RecordPrefabInstancePropertyModifications(item);
                    }
                var trail=spatial.Find("Walking_Trail");
                if(!trail.Find("Trail bend joint 1"))
                    for(int i=1;i<zone.path.Length-1;i++)
                    {
                        var p=World(zone,zone.path[i]);p.y=SpatialSurface(p)+.019f;
                        var tangent=World(zone,zone.path[i+1])-World(zone,zone.path[i-1]);
                        Cube(trail,"Trail bend joint "+i,zone.index==0?"Green03":zone.trail,p,new Vector3(7.2f,.025f,7.2f),false,Mathf.Atan2(tangent.x,tangent.z)*Mathf.Rad2Deg);
                    }
            }
            var forest=ZoneRoot(world,plan.zones[0]).Find("Spatial_Rework/Canopy_Groups/Composed canopy 18");
            forest.position=new Vector3(-16,forest.position.y,plan.zones[0].startZ+205);PrefabUtility.RecordPrefabInstancePropertyModifications(forest);
            var dead=ZoneRoot(world,plan.zones[4]).Find("Spatial_Rework/Canopy_Groups/Grove 2 tree 5");
            dead.position=new Vector3(44,dead.position.y,plan.zones[4].startZ+148);PrefabUtility.RecordPrefabInstancePropertyModifications(dead);
            Physics.SyncTransforms();RefreshSpatialGround();GroundExisting(forest);GroundExisting(dead);
            // Every moved bank/prop is seated on the actual terrain after the ramp correction.
            foreach(var zone in plan.zones)
            {
                var root=ZoneRoot(world,zone);var spatial=root.Find("Spatial_Rework");
                foreach(Transform landmark in root.Find("Landmarks"))GroundExisting(landmark);
                foreach(Transform bank in spatial.Find("Groundcover_Banks"))foreach(Transform p in bank)GroundExisting(p);
                foreach(Transform p in spatial.Find("Near_Trail_Accents"))GroundExisting(p);
            }
            Physics.SyncTransforms();EditorSceneManager.MarkSceneDirty(RequireScene());
        }

        [MenuItem("Tools/World Route/Spatial Rework/4 - Connect Discoveries")]
        public static void ConnectSpatialDiscoveries()
        {
            RequireScene(); var plan=ReadPlan(); var world=GameObject.Find(WorldName).transform;
            foreach(var zone in plan.zones)
            {
                var spatial=ZoneRoot(world,zone).Find("Spatial_Rework"); var terrain=spatial.Find("Landform");
                // Retain original discovery coordinates while withdrawing the cliff into an alcove.
                foreach(Transform mass in terrain)
                {
                    bool face=mass.name.StartsWith("Offset escarpment")||mass.name.StartsWith("Layered face")||mass.name.StartsWith("Foot ledge")
                        ||mass.name.StartsWith("Overhanging rim")||mass.name.StartsWith("Cliff shoulder")||mass.name.StartsWith("Warm upper face")
                        ||mass.name.StartsWith("Rock recess shelf")||mass.name.StartsWith("Overhanging grass ledge")||mass.name.StartsWith("Ice seam")
                        ||mass.name.StartsWith("Lava fall")||mass.name.StartsWith("Cooled lava shelf");
                    if(!face)continue;
                    var r=mass.GetComponent<Renderer>(); var bounds=r.bounds; float side=Mathf.Sign(mass.position.x);
                    foreach(var landmark in zone.landmarks)
                    {
                        if(Mathf.Sign(landmark.p[0])!=side || Mathf.Abs(zone.startZ+landmark.p[1]-bounds.center.z)>bounds.extents.z+9)continue;
                        float inner=side>0 ? bounds.min.x:-bounds.max.x;
                        float shift=Mathf.Max(0,Mathf.Abs(landmark.p[0])+10-inner);
                        if(shift>0){mass.position+=Vector3.right*side*shift;bounds=r.bounds;PrefabUtility.RecordPrefabInstancePropertyModifications(mass);}
                    }
                    if(zone.index>0&&((side<0&&bounds.max.z>zone.startZ+68&&bounds.min.z<zone.startZ+115)
                        ||(side>0&&bounds.max.z>zone.startZ+151&&bounds.min.z<zone.startZ+198)))
                    {
                        float inner=side>0?bounds.min.x:-bounds.max.x;float shift=Mathf.Max(0,49-inner);
                        mass.position+=Vector3.right*side*shift;PrefabUtility.RecordPrefabInstancePropertyModifications(mass);
                    }
                }
                if((zone.index==1||zone.index==3||zone.index==5)&&!terrain.Find("Ridge west shoulder"))
                {
                    float z=zone.index==1?122:zone.index==3?143:160, h=zone.index==1?1.5f:zone.index==3?1.2f:1;
                    string color=zone.index==3?"Snow01":zone.index==5?"Basalt03":"Moss02";
                    Ramp(zone,terrain,"Ridge west shoulder",new Vector3(-22.5f,h,z),new Vector3(-34.5f,.015f,z),24,color);
                    Ramp(zone,terrain,"Ridge east shoulder",new Vector3(22.5f,h,z),new Vector3(34.5f,.015f,z),24,color);
                }
            }
            Physics.SyncTransforms(); RefreshSpatialGround();
            foreach(var zone in plan.zones)
            {
                var root=ZoneRoot(world,zone); var spatial=root.Find("Spatial_Rework");
                foreach(Transform tree in spatial.Find("Canopy_Groups")) GroundExisting(tree);
                foreach(Transform landmark in root.Find("Landmarks")) GroundExisting(landmark);
                foreach(Transform bank in spatial.Find("Groundcover_Banks"))foreach(Transform prop in bank)GroundExisting(prop);
                foreach(Transform prop in spatial.Find("Focal_Props"))GroundExisting(prop);
                var near=spatial.Find("Near_Trail_Accents");if(near)foreach(Transform prop in near)GroundExisting(prop);
            }
            Physics.SyncTransforms(); EditorSceneManager.MarkSceneDirty(RequireScene());
        }

        public static void ResolveSpatialRampClearances()
        {
            FixSpatialClearances();ConnectSpatialDiscoveries();
            var zones=ReadPlan().zones;var world=GameObject.Find(WorldName).transform;
            var forest=ZoneRoot(world,zones[0]).Find("Spatial_Rework/Landform");
            PoseRamp(zones[0],forest.Find("Grove terrace approach"),new Vector3(25,.03f,172),new Vector3(31.95f,3.24f,164),8);
            var boulder=ZoneRoot(world,zones[5]).Find("Spatial_Rework/Groundcover_Banks/Understory bank 09/Anchor boulder");
            boulder.position=new Vector3(-41,boulder.position.y,zones[5].startZ+156);PrefabUtility.RecordPrefabInstancePropertyModifications(boulder);
            Physics.SyncTransforms();RefreshSpatialGround();GroundExisting(boulder);
            foreach(var zone in zones)AuthoredTrailMesh(zone,ZoneRoot(world,zone).Find("Spatial_Rework"));
            Physics.SyncTransforms();EditorSceneManager.MarkSceneDirty(RequireScene());
        }

        static List<Vector3> SpatialLine(Zone zone,float[][] points,float spacing)
        {
            var result=new List<Vector3>();
            for(int i=1;i<points.Length;i++)
            {
                var a=World(zone,points[i-1]);var b=World(zone,points[i]);
                int n=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(a,b)/spacing));
                for(int k=0;k<n;k++)result.Add(Vector3.Lerp(a,b,k/(float)n));
            }
            result.Add(World(zone,points.Last()));return result;
        }

        static string GameplaySnapshot()
        {
            var data=SceneManager.GetActiveScene().GetRootGameObjects().Where(g=>new[]{"Player","Third Person Camera","Brainrot Spawns"}.Contains(g.name))
                .Select(g=>new{name=g.name,position=new[]{g.transform.position.x,g.transform.position.y,g.transform.position.z},
                    rotation=new[]{g.transform.rotation.x,g.transform.rotation.y,g.transform.rotation.z,g.transform.rotation.w},
                    components=g.GetComponentsInChildren<MonoBehaviour>(true).Select(c=>new{type=c.GetType().FullName,json=EditorJsonUtility.ToJson(c)}).ToArray()}).ToArray();
            return Newtonsoft.Json.JsonConvert.SerializeObject(data,Newtonsoft.Json.Formatting.Indented);
        }

        [MenuItem("Tools/World Route/Spatial Rework/5 - Validate Spatial Layout")]
        public static void ValidateSpatialLayout()
        {
            RequireScene(); Physics.SyncTransforms(); RefreshSpatialGround(); ReadSpawnReservations();
            var plan=ReadPlan();var world=GameObject.Find(WorldName);var errors=new List<string>();var report=new StringBuilder();
            var atlas=Get(Palette+"/Green03.prefab").GetComponent<Renderer>().sharedMaterial;
            var rs=world.GetComponentsInChildren<MeshRenderer>();
            if(rs.Any(r=>r.sharedMaterials.Length!=1||r.sharedMaterial!=atlas))errors.Add("Unexpected environment material");
            if(world.GetComponentsInChildren<MonoBehaviour>(true).Length>0)errors.Add("Unexpected runtime environment scripts");
            int probes=0,boundary=0,branches=0,spawnProbes=0;
            foreach(var zone in plan.zones)
            {
                var root=ZoneRoot(world.transform,zone);var spatial=root.Find("Spatial_Rework");
                if(!spatial){errors.Add("Missing spatial work "+zone.biome);continue;}
                var samples=SpatialLine(zone,zone.path,2);
                for(int i=0;i<samples.Count;i++)
                {
                    if(samples[i].z>1512)continue;
                    var forward=i+1<samples.Count?samples[i+1]-samples[i]:samples[i]-samples[i-1];
                    var right=Vector3.Cross(Vector3.up,forward.normalized);
                    foreach(float lane in new[]{-3f,0,3f})
                    {
                        var p=samples[i]+right*lane;float y=SpatialSurface(p);probes++;
                        if(BodyBlocked(p,y))errors.Add("Route body: "+zone.biome+" "+p+" y="+y);
                        if(y>4)errors.Add("Unexpected high main route: "+p);
                    }
                }
                foreach(var branch in zone.branches)
                    foreach(var p in SpatialLine(zone,branch.points,1.5f))
                    {
                        branches++;float y=SpatialSurface(p);
                        if(BodyBlocked(p,y)||y>5)errors.Add("Discovery approach: "+zone.biome+"/"+branch.name+" "+p+" y="+y);
                    }
                for(float z=2;z<249;z+=4)
                    foreach(int side in new[]{-1,1})
                    {
                        RaycastHit hit;boundary++;
                        if(!Physics.Raycast(new Vector3(side*49,2,zone.startZ+z),Vector3.right*side,out hit,25,1<<10,QueryTriggerInteraction.Ignore))
                            errors.Add("Boundary opening "+zone.biome+" "+z+"/"+side);
                    }
                if(zone.index==3&&root.GetComponentsInChildren<MeshFilter>().Any(f=>f.sharedMesh&&(f.sharedMesh.name.StartsWith("Green")||f.sharedMesh.name.StartsWith("Canopy")||f.sharedMesh.name.StartsWith("Moss"))))
                    errors.Add("Leafy deciduous vegetation in Winter");
                report.AppendLine(zone.biome+": large trees="+spatial.Find("Canopy_Groups").childCount+"; terrain masses="+spatial.Find("Landform").childCount+"; discovery landmarks="+root.Find("Landmarks").childCount);
            }
            foreach(var spawn in spawnReservations)
            {
                var p=new Vector3(spawn.x,0,spawn.y);float y=SpatialSurface(p);
                if(y>.2f||BodyBlocked(p,y))errors.Add("Existing spawn blocked "+p+" ground="+y);
                for(int i=0;i<8;i++)
                {
                    var q=p+new Vector3(Mathf.Cos(i*Mathf.PI/4),0,Mathf.Sin(i*Mathf.PI/4))*1.5f;spawnProbes++;
                    if(BodyBlocked(q,SpatialSurface(q)))errors.Add("Spawn immediate clearance "+p+" near "+q);
                }
            }
            string before=File.ReadAllText(SpatialReview+"/GameplayBefore.json"),after=GameplaySnapshot();
            if(before!=after)errors.Add("Gameplay root/component snapshot changed; inspect preservation report");
            File.WriteAllText(SpatialReview+"/GameplayAfter.json",after);
            File.WriteAllText(SpatialReview+"/GameplayPreservation.txt",before==after?"Player, camera, spawn roots, child component configurations and transforms identical.\nPASS\n":"Snapshot mismatch\nFAIL\n");
            report.AppendLine("Main route 3 lanes="+probes+"; discovery approaches="+branches+"; boundary rays="+boundary+"; 32 spawns + surrounding body probes="+spawnProbes);
            report.AppendLine("Active environment renderers="+rs.Length+"; materials=1; runtime environment scripts=0.");
            report.AppendLine(string.Join("\n",errors.Distinct().Take(45)));
            report.Append(errors.Count==0?"PASS\n":"FAIL ("+errors.Count+")\n");
            File.WriteAllText(SpatialReview+"/Validation.txt",report.ToString());Debug.Log(report.ToString());
        }

        static bool WalkSpatial(CharacterController cc,List<Vector3> samples,List<string> errors,ref int moves,ref float meters)
        {
            for(int i=1;i<samples.Count;i++)
            {
                var target=samples[i];int attempts=0;
                while(Vector2.Distance(new Vector2(cc.transform.position.x,cc.transform.position.z),new Vector2(target.x,target.z))>.06f)
                {
                    var delta=target-cc.transform.position;delta.y=0;var step=delta.normalized*Mathf.Min(.5f,delta.magnitude);var before=cc.transform.position;
                    cc.Move(step+Vector3.down*.24f);moves++;meters+=Vector2.Distance(new Vector2(before.x,before.z),new Vector2(cc.transform.position.x,cc.transform.position.z));
                    float expected=SpatialSurface(cc.transform.position);
                    if(++attempts>16||cc.transform.position.y<expected-.5f||cc.transform.position.y>expected+.65f)
                    {errors.Add("Traversal blocked "+cc.transform.position+" target="+target+" expected ground="+expected);return false;}
                }
            }
            return true;
        }

        [MenuItem("Tools/World Route/Spatial Rework/6 - Probe Player Traversal")]
        public static void ProbeSpatialTraversal()
        {
            RequireScene();Physics.SyncTransforms();RefreshSpatialGround();var plan=ReadPlan();
            var player=Object.FindFirstObjectByType<PlayerController>();var source=player.GetComponent<CharacterController>();
            var go=new GameObject("__Spatial Native Controller Probe"){hideFlags=HideFlags.HideAndDontSave,layer=player.gameObject.layer};
            var errors=new List<string>();int moves=0;float meters=0;int approaches=0;
            try
            {
                var cc=go.AddComponent<CharacterController>();cc.height=source.height;cc.radius=source.radius;cc.center=source.center;cc.skinWidth=source.skinWidth;cc.stepOffset=source.stepOffset;cc.slopeLimit=source.slopeLimit;cc.minMoveDistance=0;
                var samples=WalkSamples(plan,1.5f);go.transform.position=samples[0]+Vector3.up*.1f;Physics.SyncTransforms();cc.Move(Vector3.down*.2f);
                WalkSpatial(cc,samples,errors,ref moves,ref meters);
                foreach(var zone in plan.zones)
                    foreach(var branch in zone.branches)
                    {
                        var line=SpatialLine(zone,branch.points,1);cc.enabled=false;go.transform.position=line[0]+Vector3.up*(SpatialSurface(line[0])+.1f);cc.enabled=true;Physics.SyncTransforms();cc.Move(Vector3.down*.2f);
                        int prior=errors.Count;bool okay=WalkSpatial(cc,line,errors,ref moves,ref meters);
                        if(okay){line.Reverse();WalkSpatial(cc,line,errors,ref moves,ref meters);}
                        if(errors.Count==prior)approaches++;
                    }
                var report="Native CharacterController.Move in Edit Mode; exact player capsule, stepOffset, skinWidth, slopeLimit.\nMoves="+moves+"; traveled="+meters.ToString("F1")+"m; approaches passed both ways="+approaches+"/18\n"+string.Join("\n",errors)+"\n"+(errors.Count==0?"PASS\n":"FAIL\n");
                File.WriteAllText(SpatialReview+"/Traversal.txt",report);Debug.Log(report);
            }
            finally{Object.DestroyImmediate(go);}
        }

        [MenuItem("Tools/World Route/Spatial Rework/Probe New Ramps Both Ways")]
        public static void ProbeSpatialRamps()
        {
            RequireScene();Physics.SyncTransforms();RefreshSpatialGround();
            var source=Object.FindFirstObjectByType<PlayerController>().GetComponent<CharacterController>();
            var go=new GameObject("__Spatial Ramp Probe"){hideFlags=HideFlags.HideAndDontSave,layer=source.gameObject.layer};
            var errors=new List<string>();var report=new StringBuilder();int moves=0,ramps=0;float meters=0;
            try
            {
                var cc=go.AddComponent<CharacterController>();cc.height=source.height;cc.radius=source.radius;cc.center=source.center;cc.skinWidth=source.skinWidth;cc.stepOffset=source.stepOffset;cc.slopeLimit=source.slopeLimit;cc.minMoveDistance=0;
                foreach(var zone in ReadPlan().zones)
                    foreach(Transform ramp in ZoneRoot(GameObject.Find(WorldName).transform,zone).Find("Spatial_Rework/Landform"))
                    {
                        if(!ramp.name.Contains("approach")&&!ramp.name.Contains("access")&&!ramp.name.Contains("ramp")&&!ramp.name.StartsWith("Ridge "))continue;
                        var center=ramp.position+ramp.up*.325f;float half=(ramp.localScale.z-.16f)*.5f;
                        bool passed=false;float passedOffset=0;var failures=new List<string>();
                        // A wide terrain slope may contain a retained landmark at one side.
                        // Require a continuous usable lane in both directions, not an empty entire slope.
                        foreach(float offset in new[]{0,-ramp.localScale.x*.25f,ramp.localScale.x*.25f})
                        {
                            var a=center-ramp.forward*(half+.7f)+ramp.right*offset;var b=center+ramp.forward*(half+.7f)+ramp.right*offset;
                            var line=Enumerable.Range(0,21).Select(i=>Vector3.Lerp(a,b,i/20f)).ToList();
                            cc.enabled=false;go.transform.position=new Vector3(a.x,SpatialSurface(a)+.1f,a.z);cc.enabled=true;Physics.SyncTransforms();cc.Move(Vector3.down*.2f);
                            var attempt=new List<string>();
                            if(WalkSpatial(cc,line,attempt,ref moves,ref meters)){line.Reverse();WalkSpatial(cc,line,attempt,ref moves,ref meters);}
                            if(attempt.Count==0){passed=true;passedOffset=offset;break;}failures.AddRange(attempt);
                        }
                        if(!passed)errors.AddRange(failures);
                        ramps++;report.AppendLine(zone.biome+"/"+ramp.name+": "+(passed?"PASS lane offset="+passedOffset:"FAIL"));
                    }
                report.AppendLine("Ramps="+ramps+"; native controller moves="+moves+"; traversed="+meters.ToString("F1")+"m.");
                report.AppendLine(string.Join("\n",errors));report.Append(errors.Count==0?"PASS\n":"FAIL\n");
                File.WriteAllText(SpatialReview+"/Ramps.txt",report.ToString());Debug.Log(report.ToString());
            }
            finally{Object.DestroyImmediate(go);}
        }

        public static void CaptureSpatialAerials()
        {
            RequireScene();var go=new GameObject("__Spatial Aerial Camera"){hideFlags=HideFlags.HideAndDontSave};var camera=go.AddComponent<Camera>();
            camera.cameraType=CameraType.Preview;camera.scene=SceneManager.GetActiveScene();camera.orthographic=true;camera.orthographicSize=151;camera.nearClipPlane=.1f;camera.farClipPlane=900;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.15f,.21f,.25f);
            var rt=RenderTexture.GetTemporary(1500,1400,24);var active=RenderTexture.active;bool fog=RenderSettings.fog;var tex=new Texture2D(1500,1400,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture=rt;RenderSettings.fog=false;
                foreach(var zone in ReadPlan().zones)
                {
                    var center=new Vector3(0,0,zone.startZ+125);camera.transform.position=center+new Vector3(105,255,-105);camera.transform.LookAt(center);
                    camera.Render();camera.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1500,1400),0,0);tex.Apply();
                    File.WriteAllBytes(SpatialReview+"/"+(zone.index+1).ToString("00")+"_"+zone.biome+"_Aerial.png",tex.EncodeToPNG());
                }
            }
            finally{RenderSettings.fog=fog;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);Object.DestroyImmediate(go);}
        }

        [MenuItem("Tools/World Route/Spatial Rework/Capture Gameplay Views")]
        public static void CaptureSpatialViews()
        {
            RequireScene();RefreshSpatialGround();var plan=ReadPlan();var camera=Object.FindFirstObjectByType<CameraController>().GetComponent<Camera>();
            var player=Object.FindFirstObjectByType<PlayerController>();var cc=player.GetComponent<CharacterController>();
            var cp=camera.transform.position;var cr=camera.transform.rotation;var pp=player.transform.position;var pr=player.transform.rotation;bool enabled=cc.enabled;
            var rt=RenderTexture.GetTemporary(1440,810,24);var old=camera.targetTexture;var active=RenderTexture.active;var tex=new Texture2D(1440,810,TextureFormat.RGB24,false);
            try
            {
                cc.enabled=false;camera.targetTexture=rt;
                foreach(var zone in plan.zones)
                    foreach(float z in new[]{24f,70f,145f})
                    {
                        int seg=Array.FindIndex(zone.path,p=>p[1]>z);if(seg<1)seg=1;
                        var a=World(zone,zone.path[seg-1]);var b=World(zone,zone.path[seg]);var forward=(b-a).normalized;
                        var foot=Vector3.Lerp(a,b,(z-zone.path[seg-1][1])/(zone.path[seg][1]-zone.path[seg-1][1]));foot.y=SpatialSurface(foot)+.08f;
                        player.transform.SetPositionAndRotation(foot,Quaternion.LookRotation(forward));camera.transform.SetPositionAndRotation(foot-forward*5.2f+Vector3.up*3.22f,Quaternion.LookRotation(forward)*Quaternion.Euler(19,0,0));
                        camera.Render();camera.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1440,810),0,0);tex.Apply();
                        File.WriteAllBytes(SpatialReview+"/"+(zone.index+1).ToString("00")+"_"+zone.biome+"_"+z+"_Game.png",tex.EncodeToPNG());
                    }
            }
            finally{cc.enabled=enabled;player.transform.SetPositionAndRotation(pp,pr);camera.transform.SetPositionAndRotation(cp,cr);camera.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);}
        }
    }
}
