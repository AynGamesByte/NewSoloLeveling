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
        public const string ForestScene = "Assets/Game/Scenes/ForestTest.unity";
        const string MaterialsPath = "Assets/Game/Materials/Forest";
        static readonly Dictionary<string, Transform> groups = new Dictionary<string, Transform>();
        static readonly Dictionary<string, Transform> models = new Dictionary<string, Transform>();
        static readonly List<Vector3> trunks = new List<Vector3>();
        static System.Random random;
        static Material earth, grass, shadeGrass, stone, stoneDark, moss, path, pathLight;
        static int serial;

        // Authored routes in metres. They are editor data only, not runtime components.
        static Vector3 P(float x, float z, float y = 0) => new Vector3(x, y, z);
        static readonly Vector3[] main = { P(0,13),P(0,35),P(-10,60),P(-8,82),P(-10,106),P(-37,129),P(-51,156),P(-34,184),P(8,208),P(15,237),P(31,265),P(3,291),P(-24,325),P(-10,358),P(22,387),P(12,415),P(0,443),P(0,482) };
        static readonly Vector3[] fork = { P(-10,106),P(26,127),P(48,151),P(47,176),P(31,194),P(8,208) };
        static readonly Vector3[][] sides = {
            new[]{P(-51,156),P(-77,151),P(-87,124)},
            new[]{P(31,194),P(61,202),P(85,232,6),P(87,254,6)},
            new[]{P(3,291),P(47,291),P(76,310),P(77,330),P(45,345),P(-10,358)},
            new[]{P(-24,325),P(-59,338),P(-81,364),P(-68,392),P(12,415)},
            new[]{P(-8,82),P(22,91),P(27,104),P(66,106),P(75,111)}
        };
        static readonly Vector3[] clearing = {P(-8,78),P(15,237),P(-10,358),P(-87,124),P(87,254,6),P(76,319),P(75,111)};
        static readonly Vector2[] clearingRadii = {new Vector2(27,24),new Vector2(30,27),new Vector2(32,27),new Vector2(12,13),new Vector2(13,12),new Vector2(15,14),new Vector2(12,12)};

        static partial void RunCommand(string command)
        {
            if (command == "build") BuildForest();
            else if (command == "capture") CaptureViews();
            else if (command == "validate") ValidateForest();
            else if (command == "playcheck") BeginPlayCheck();
            else if (command == "refine") RefineForest();
            else if (command == "finish-geometry") FinishGeometryAndSave();
            else throw new ArgumentException("Unknown forest editor command: " + command);
        }

        [MenuItem("Tools/Forest/Build ForestTest from Current Hub")]
        public static void BuildForest()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            var source = SceneManager.GetActiveScene();
            if (source.path == ForestScene) throw new InvalidOperationException("Open the original hub to build a new copy. ForestTest is already built.");
            if (File.Exists(ForestScene)) throw new IOException("ForestTest already exists; preserve hand edits by renaming it before rebuilding.");
            if (source.path != "Assets/Game/Scenes/CombatTest.unity") throw new InvalidOperationException("Expected the existing CombatTest hub.");
            // saveAsCopy includes any current in-memory scene edits without modifying the source.
            if (!EditorSceneManager.SaveScene(source, ForestScene, true)) throw new IOException("Cannot save a copy of the hub.");
            var scene = EditorSceneManager.OpenScene(ForestScene, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            random = new System.Random(81027); serial = 0; trunks.Clear(); groups.Clear(); models.Clear();
            Directory.CreateDirectory(MaterialsPath);
            AssetDatabase.Refresh();
            foreach (var t in AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath).GetComponentsInChildren<Transform>())
                if (t.GetComponent<MeshFilter>()) models[t.name] = t;
            if (models.Count != 176) throw new Exception("Nature mesh inventory changed: " + models.Count);
            var root = new GameObject("Forest_Level");
            SceneManager.MoveGameObjectToScene(root, scene);
            foreach (var name in new[]{"Terrain","Cliffs","MainRoute","SideAreas","Trees","Rocks","Vegetation","Lighting","Markers"})
            {
                var g = new GameObject(name); g.transform.SetParent(root.transform); groups[name] = g.transform;
            }
            PrepareMaterials();
            // Only the copy's north railing is opened. The original arena is left on disk.
            var north = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Boundary" && g.transform.position.z > 12);
            if (!north) throw new Exception("Cannot locate north hub railing.");
            var railing = north.GetComponent<Renderer>().sharedMaterial;
            north.name = "Hub north railing - west of forest entrance";
            north.transform.position = new Vector3(-10.1f,.65f,13);
            north.transform.localScale = new Vector3(6.4f,1.3f,.6f);
            Box("Hub north railing - east of forest entrance",P(10.1f,13,.65f),new Vector3(6.4f,1.3f,.6f),railing,groups["Terrain"]);
            BuildSurfaces();
            BuildCliffs();
            BuildRoutes();
            BuildTrees();
            BuildRocksAndUndergrowth();
            SetupLighting(scene);
            AddMarkers();
            RefineForest();
            Physics.SyncTransforms();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Forest scene save failed.");
            AssetDatabase.SaveAssets();
            if (!source.isDirty) EditorSceneManager.CloseScene(source,true);
            Selection.activeGameObject = root;
            var sv = SceneView.lastActiveSceneView;
            if (sv) sv.LookAt(P(0,65,4),Quaternion.Euler(13,0,0),32);
            ValidateForest();
            Debug.Log("ForestTest saved. Existing player and camera retained. Play and leave the hub through the north opening.");
        }

        static Material Mat(string name, Color color)
        {
            string assetPath = MaterialsPath + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m,assetPath); }
            m.SetColor("_BaseColor",color); m.SetFloat("_Smoothness",0); m.SetFloat("_Metallic",0);
            m.SetFloat("_SpecularHighlights",0); m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF"); m.enableInstancing = true;
            EditorUtility.SetDirty(m); return m;
        }
        static void PrepareMaterials()
        {
            earth=Mat("Earth",new Color(.27f,.235f,.165f));
            grass=Mat("Forest floor",new Color(.26f,.43f,.235f));
            shadeGrass=Mat("Grove floor",new Color(.20f,.32f,.22f));
            stone=Mat("Weathered cliff",new Color(.32f,.345f,.29f));
            stoneDark=Mat("Cliff shadow",new Color(.245f,.28f,.245f));
            moss=Mat("Cliff moss",new Color(.20f,.32f,.16f));
            path=Mat("Soft earth trail",new Color(.28f,.355f,.205f));
            pathLight=Mat("Clearing earth",new Color(.305f,.43f,.24f));
        }
        static GameObject Box(string name,Vector3 position,Vector3 size,Material material,Transform parent,bool collide=true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=name; go.layer=10;
            go.transform.SetParent(parent); go.transform.position=position; go.transform.localScale=size;
            var rr=go.GetComponent<Renderer>(); rr.sharedMaterial=material;
            if (!collide) Object.DestroyImmediate(go.GetComponent<Collider>());
            GameObjectUtility.SetStaticEditorFlags(go,StaticEditorFlags.BatchingStatic|StaticEditorFlags.OccludeeStatic|StaticEditorFlags.OccluderStatic);
            return go;
        }
        static void Ground(string name,float x,float z,float width,float length,float top,Material material,Transform parent)
        {
            Box(name,P(x,z,top-1.5f),new Vector3(width,3,length),material,parent);
        }
        static void BuildSurfaces()
        {
            var t=groups["Terrain"];
            Ground("A - hub threshold",0,24,30,23,0,grass,t);
            Ground("A - widening forest approach",0,43,66,30,0,grass,t);
            Ground("B - first clearing ground",0,69,132,40,0,grass,t);
            Ground("Forest continuous collision ground",0,266.5f,250,493,0,grass,t);
            Ground("G - narrowing exit",0,460,92,23,0,grass,t);
            Ground("G - next biome threshold",0,478,22,21,0,grass,t);
            // Small flat overlays give the darkest groves a restrained local palette.
            Box("D - shaded western forest floor",P(-65,234,.006f),new Vector3(64,.012f,66),shadeGrass,t,false);
            Box("E - dark grove floor",P(69,313,.008f),new Vector3(61,.016f,58),shadeGrass,t,false);
            Box("F - shaded eastern forest floor",P(66,389,.006f),new Vector3(66,.012f,76),shadeGrass,t,false);
            // One broad, gentle ramp and a single lookout shelf, no terrace staircase.
            var a=P(61,202); var b=P(85,232,6);
            var d=b-a;
            var ramp=Box("E - broad lookout ramp 9 degrees",(a+b)*.5f-Vector3.up*.6f,new Vector3(16,1.2f,d.magnitude+2),grass,groups["SideAreas"]);
            ramp.transform.rotation=Quaternion.LookRotation(d.normalized,Vector3.up);
            Ground("E - lookout shelf",87,251,29,38,6,grass,groups["SideAreas"]);
            Box("E - lookout stone base",P(91,255,1.8f),new Vector3(26,7.5f,35),stoneDark,groups["Cliffs"]);
            // Stone base is offset underneath the shelf; it cannot block the ramp approach.
            Box("E - lookout rear buttress",P(103,251,8),new Vector3(9,17,43),stone,groups["Cliffs"]);
        }
        static float R(float a,float b) => a+(float)random.NextDouble()*(b-a);
        static int I(int count) => random.Next(count);
        static Vector2 Disk(float radius) { float a=R(0,Mathf.PI*2); return new Vector2(Mathf.Cos(a),Mathf.Sin(a))*Mathf.Sqrt(R(0,1))*radius; }
        static float Edge(float z)
        {
            if(z<34) return 16;
            if(z<54) return Mathf.Lerp(28,46,(z-34)/20);
            if(z<85) return Mathf.Lerp(54,97,(z-54)/31);
            if(z>442) return Mathf.Lerp(99,15,(z-442)/42);
            return 99+Mathf.Sin(z*.037f)*4;
        }
        static void BuildCliffs()
        {
            var t=groups["Cliffs"];
            // Interlocking vertical blocks hide the finite floor and keep the skyline high.
            for(int side=-1;side<=1;side+=2)
            {
                for(float z=24;z<481;z+=15)
                {
                    float edge=Edge(z); float h=z<60?R(12,19):R(23,34);
                    float x=side*(edge+R(6,10));
                    Box("Boundary rock face",P(x,z,h*.5f-1),new Vector3(R(19,27),h,19),I(3)==0?stoneDark:stone,t);
                    if(z>55 && z<446)
                    {
                        Box("Moss lip",P(x-side*2,z,h-1),new Vector3(R(18,24),.8f,18),moss,t,false);
                        Box("Upper cliff shoulder",P(x+side*9,z+R(-4,4),h*.5f+4),new Vector3(18,h+8,R(16,23)),stoneDark,t);
                        if(I(3)!=0) Tree("Tree_Broadleaf_001",P(x+side*2,z,h-.5f),R(.8f,1.1f),false);
                    }
                    if(z>55 && z<446 && I(2)==0)
                    {
                        var cliff=Place("Terrain_Cliff_00"+(I(3)+1),P(side*(edge-3),z),R(.95f,1.45f),t,R(0,360));
                        AddRockCollider(cliff,.74f);
                    }
                }
            }
            Box("First clearing west wall",P(-48,68,10),new Vector3(18,22,33),stone,t);
            Box("First clearing east wall",P(49,72,12),new Vector3(20,26,28),stoneDark,t);
            Place("Terrain_Cliff_Large_001",P(-51,93),1,t,24);
            Place("Terrain_Cliff_Large_001",P(58,53),.83f,t,210);
            // A forested dividing island makes the two branches visually distinct.
            Box("C - fork central outcrop",P(0,155,5.5f),new Vector3(24,12,39),stoneDark,t);
            Box("C - fork moss crown",P(0,155,11.7f),new Vector3(24.4f,.5f,39.4f),moss,t,false);
            Place("Terrain_Cliff_004",P(-9,143),1.1f,t,70);
            Place("Terrain_Cliff_001",P(11,169),1.1f,t,240);
            for(int j=0;j<6;j++) Tree(j%2==0?"Tree_Broadleaf_001":"Tree_Broadleaf_011",P(R(-10,10),R(140,171),12),R(.85f,1.15f),false);
            // Short ravine walls run beside the optional path, not across it.
            Box("E - ravine outer wall",P(-97,365,13),new Vector3(13,28,66),stone,t);
            Box("E - ravine inner wall",P(-57,369,9),new Vector3(16,20,35),stoneDark,t);
            Place("Terrain_Cliff_003",P(-57,354),.9f,t,20);
            Box("G - left exit gate cliff",P(-31,456,15),new Vector3(38,32,36),stoneDark,t);
            Box("G - right exit gate cliff",P(31,456,17),new Vector3(38,36,36),stone,t);
            // A closed threshold clearly reserves the next biome instead of exposing a void.
            Box("G - next biome rock seal",P(0,512,12),new Vector3(25,26,5),stoneDark,t);
            Ground("G - passage beyond gate",0,498,22,31,0,grass,groups["Terrain"]);
            Box("G - ancient stone lintel",P(0,471,27),new Vector3(26,6,13),stone,t);
            Box("South forest edge west",P(-64,88,11),new Vector3(89,25,9),stoneDark,t);
            Box("South forest edge east",P(83,88,11),new Vector3(46,25,9),stone,t);
        }

        static void Trail(Vector3[] nodes,float width,Transform parent,string label)
        {
            for(int i=0;i<nodes.Length-1;i++)
            {
                Vector3 d=nodes[i+1]-nodes[i];
                // A very thin non-colliding surface follows the already walkable floor.
                var go=Box(label+" "+(i+1).ToString("00"),(nodes[i]+nodes[i+1])*.5f+Vector3.up*.024f,new Vector3(width,.024f,d.magnitude+width*.45f),path,parent,false);
                go.transform.rotation=Quaternion.LookRotation(d.normalized,Vector3.up);
                go.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
            }
        }
        static void BuildRoutes()
        {
            Trail(main,8.5f,groups["MainRoute"],"Main earth trail");
            Trail(fork,6.5f,groups["MainRoute"],"Shaded branch trail");
            for(int i=0;i<sides.Length;i++) Trail(sides[i],i==1?7:4.5f,groups["SideAreas"],"Optional trail "+(i+1));
            // Broad rectangular glades echo the reference's deliberately simple play surfaces.
            Box("B - first encounter clearing",P(-8,78,.021f),new Vector3(35,.018f,31),pathLight,groups["MainRoute"],false);
            Box("D - event clearing",P(15,237,.021f),new Vector3(39,.018f,37),pathLight,groups["MainRoute"],false);
            Box("F - deep forest combat clearing",P(-10,358,.021f),new Vector3(43,.018f,36),pathLight,groups["MainRoute"],false);
        }
        static float DistanceTo(Vector3 point,Vector3[] line)
        {
            float best=float.PositiveInfinity;
            for(int j=0;j<line.Length-1;j++)
            {
                Vector2 a=new Vector2(line[j].x,line[j].z),b=new Vector2(line[j+1].x,line[j+1].z),p=new Vector2(point.x,point.z);
                float u=Mathf.Clamp01(Vector2.Dot(p-a,b-a)/(b-a).sqrMagnitude);
                best=Mathf.Min(best,Vector2.Distance(p,a+(b-a)*u));
            }
            return best;
        }
        static bool Reserved(Vector3 p,float margin)
        {
            if(DistanceTo(p,main)<6+margin || DistanceTo(p,fork)<4.7f+margin) return true;
            foreach(var line in sides) if(DistanceTo(p,line)<3.6f+margin) return true;
            for(int i=0;i<clearing.Length;i++)
            {
                Vector2 d=new Vector2((p.x-clearing[i].x)/(clearingRadii[i].x+margin),(p.z-clearing[i].z)/(clearingRadii[i].y+margin));
                if(d.sqrMagnitude<1) return true;
            }
            if(p.x>69 && p.x<103 && p.z>217 && p.z<274) return true;
            return false;
        }
        static GameObject Place(string modelName,Vector3 position,float scale,Transform parent,float yaw)
        {
            var src=models[modelName];
            // Ordinary editable GameObject, retaining shared imported mesh/material references.
            var go=Object.Instantiate(src.gameObject,parent); go.name=modelName+"_"+(++serial).ToString("0000");
            go.transform.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0)*src.rotation);
            go.transform.localScale=src.lossyScale*scale; go.layer=10;
            var rr=go.GetComponent<Renderer>();
            rr.lightProbeUsage=LightProbeUsage.Off; rr.reflectionProbeUsage=ReflectionProbeUsage.Off;
            GameObjectUtility.SetStaticEditorFlags(go,StaticEditorFlags.BatchingStatic|StaticEditorFlags.OccludeeStatic);
            return go;
        }
        static GameObject Tree(string modelName,Vector3 position,float scale,bool collision=true)
        {
            var anchor=new GameObject(modelName+" - tree"); anchor.layer=10; anchor.transform.SetParent(groups["Trees"]); anchor.transform.position=position;
            var go=Place(modelName,position,scale,anchor.transform,R(0,360));
            var bounds=go.GetComponent<Renderer>().bounds;
            if(collision)
            {
                var c=anchor.AddComponent<CapsuleCollider>(); c.direction=1;
                c.height=Mathf.Min(9,bounds.size.y*.52f); c.radius=Mathf.Clamp(bounds.size.x*.05f,.38f,1.15f);
                c.center=Vector3.up*(c.height*.5f); trunks.Add(position);
            }
            return anchor;
        }
        static string ChooseTree(float z)
        {
            int roll=I(100);
            if(roll<12) return "Tree_Conifer_00"+(I(3)+1);
            if(roll<42) return "Tree_Broadleaf_001";
            int[] ids={2,3,4,7,8,9,10,11,12,14,15,16,17,18};
            return "Tree_Broadleaf_"+ids[I(ids.Length)].ToString("000");
        }
        static void BuildTrees()
        {
            // Hand-placed grove centres; random offsets only vary individual editable instances.
            Vector3[] centres={
                P(-18,29),P(20,36),P(-29,48),P(28,52),P(-33,76),P(30,83),P(-44,103),P(20,104),P(47,101),P(92,108),
                P(-68,111),P(-64,135),P(-23,125),P(18,123),P(71,134),P(90,151),P(-25,158),P(22,155),P(-76,177),P(-17,184),P(70,177),
                P(-77,207),P(-44,213),P(-12,211),P(48,215),P(103,213),P(-74,238),P(-41,248),P(-16,267),P(53,254),P(72,278),
                P(-84,274),P(-48,285),P(35,283),P(53,314),P(97,301),P(94,333),P(-60,309),P(-90,321),P(-7,310),
                P(-43,339),P(23,333),P(37,361),P(-48,381),P(69,361),P(92,377),P(66,402),P(-86,411),P(-48,417),P(-16,400),
                P(34,421),P(-30,440),P(35,439),P(0,468)
            };
            foreach(var centre in centres)
            {
                int target=centre.z<60?7:centre.z>280?22:18;
                float radius=centre.z<60?11:20;
                int count=0;
                for(int attempt=0;attempt<target*16 && count<target;attempt++)
                {
                    Vector2 q=Disk(radius); var p=centre+new Vector3(q.x,0,q.y);
                    if(p.z<20 || p.z>477 || Mathf.Abs(p.x)>Edge(p.z)+1 || Reserved(p,1.0f)) continue;
                    if(trunks.Any(v=>(v-p).sqrMagnitude<26)) continue;
                    float scale=R(.86f,1.22f)*(p.z<60?.86f:1);
                    Tree(ChooseTree(p.z),p,scale); count++;
                }
            }
            // Large canopy landmarks near route corners frame the player's view into the next space.
            foreach(var p in new[]{P(-17,42),P(19,56),P(-33,91),P(15,101),P(-29,118),P(-65,157),P(63,159),P(-19,201),P(-19,236),P(50,234),P(2,272),P(-42,315),P(26,338),P(-44,354),P(28,405),P(-19,428)})
                if(!Reserved(p,.2f)&&!trunks.Any(v=>(v-p).sqrMagnitude<15)) Tree("Tree_Broadleaf_001",p,R(.98f,1.21f));
            // Quiet fruit grove and a few dead trunks add species variety without a colourful carpet.
            foreach(var p in new[]{P(61,106),P(82,119),P(64,123)}) Tree("Tree_Fruit_00"+(I(3)+1),p,R(.85f,1.0f));
            for(int i=0;i<16;i++)
            {
                var p=P(R(-88,88),R(183,425));
                if(!Reserved(p,2)) Tree("Tree_Dead_00"+(I(6)+1),p,R(.85f,1.2f));
            }
            foreach(var p in new[]{P(-38,207),P(53,280),P(-40,412)}) Tree("Tree_Branching_001",p,1);
        }
        static void AddRockCollider(GameObject go,float fraction=.78f)
        {
            Bounds b=go.GetComponent<Renderer>().bounds;
            var anchor=new GameObject("Simple rock collision"); anchor.layer=10; anchor.transform.SetParent(go.transform.parent); anchor.transform.position=b.center;
            var c=anchor.AddComponent<BoxCollider>(); c.size=new Vector3(b.size.x*fraction,b.size.y*.9f,b.size.z*fraction);
        }
        static void BuildRocksAndUndergrowth()
        {
            var rocks=groups["Rocks"]; var v=groups["Vegetation"];
            for(int i=0;i<220;i++)
            {
                var p=P(R(-97,97),R(44,451));
                if(Mathf.Abs(p.x)>Edge(p.z)-3 || Reserved(p,3)) continue;
                string id=I(5)==0?"Rock_Block_"+(I(11)+1).ToString("000"):"Rock_"+(I(32)+1).ToString("000");
                var go=Place(id,p-Vector3.up*.12f,R(.25f,.75f),rocks,R(0,360)); AddRockCollider(go);
            }
            foreach(var p in new[]{P(-27,65),P(28,94),P(-61,181),P(62,181),P(-23,263),P(41,278),P(-45,327),P(36,377),P(-21,423)})
            {
                var go=Place("Rock_00"+(I(7)+1),p,.7f,rocks,R(0,360));AddRockCollider(go);
            }
            foreach(var p in new[]{P(-93,142),P(70,285),P(53,336),P(-42,394),P(24,166)})
            {
                var go=Place("Log_001",p,.65f,rocks,R(0,360));AddRockCollider(go,.7f);
            }
            // Only the feet of groves receive dense clumps. Combat glades remain largely empty.
            foreach(var trunk in trunks)
            {
                if(I(100)<14) continue;
                int count=I(5)+4;
                for(int j=0;j<count;j++)
                {
                    var q=Disk(5.5f); var p=trunk+new Vector3(q.x,0,q.y);
                    if(Reserved(p,-.8f)||Mathf.Abs(p.x)>Edge(p.z)-2)continue;
                    int[] grassIds={4,5,6,10,11,13,14,15,17,18};
                    string id="Grass_"+grassIds[I(grassIds.Length)].ToString("000");
                    if(j==0 && I(100)<28) id=I(2)==0?"Bush_Berries_Blue_001":"Bush_Berries_Red_001";
                    if(j==1 && I(100)<18) id=I(2)==0?"Mushroom_Red_003":"Mushroom_Blue_003";
                    var go=Place(id,p,R(.55f,1.15f),v,R(0,360));
                    go.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
                }
            }
            // Foreground grass islands and small flower accents guide side-route discoveries.
            foreach(var centre in new[]{P(-15,32),P(14,47),P(-28,62),P(24,71),P(-25,96),P(-29,132),P(38,144),P(54,196),P(-19,221),P(42,246),P(23,280),P(-33,336),P(21,371),P(27,405),P(-13,437)})
                for(int j=0;j<18;j++)
                {
                    var q=Disk(4);var p=centre+new Vector3(q.x,0,q.y);
                    if(Reserved(p,-2.1f))continue;
                    var go=Place(j%3==0?"Grass_014":"Grass_010",p,R(.65f,1.2f),v,R(0,360));go.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
                }
            foreach(var centre in new[]{P(-91,119),P(79,107),P(80,251,6),P(85,322),P(-89,379)})
                for(int j=0;j<10;j++)
                {
                    var q=Disk(5);var p=centre+new Vector3(q.x,0,q.y);
                    string id=j%4==0?"Flower_White_001":j%4==1?"Flower_Blue_003":"Grass_013";
                    var go=Place(id,p,R(.7f,1.2f),v,R(0,360));go.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
                }
            // Rock pack's grass-capped blocks reinforce ground edges without creating stepping stones.
            foreach(var p in new[]{P(-35,54),P(34,57),P(-60,94),P(91,174),P(-93,218),P(-95,284),P(91,346),P(-91,429)})
            {
                var go=Place("Terrain_Grass_00"+(I(2)+1),p-Vector3.up*.7f,R(.8f,1.25f),rocks,R(0,360));AddRockCollider(go);
            }
        }
        static void SetupLighting(Scene scene)
        {
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.53f,.64f,.61f);
            RenderSettings.ambientEquatorColor=new Color(.40f,.49f,.41f);
            RenderSettings.ambientGroundColor=new Color(.22f,.29f,.21f);
            RenderSettings.ambientIntensity=1;
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;
            RenderSettings.fogColor=new Color(.40f,.56f,.52f);RenderSettings.fogStartDistance=65;RenderSettings.fogEndDistance=215;
            RenderSettings.reflectionIntensity=.25f;
            var sun=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Light>()).First(l=>l.name=="Sun");
            sun.transform.SetParent(groups["Lighting"]);sun.transform.rotation=Quaternion.Euler(53,-37,0);
            sun.color=new Color(1,.97f,.84f);sun.intensity=1.45f;sun.shadows=LightShadows.Soft;sun.shadowStrength=.9f;sun.shadowBias=.07f;sun.shadowNormalBias=.3f;
            RenderSettings.sun=sun;
            var camera=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Camera>()).First(c=>c.CompareTag("MainCamera"));
            camera.farClipPlane=245;camera.backgroundColor=RenderSettings.fogColor;
            // Same Camera, CameraController, CharacterController and combat components as the hub.
            DynamicGI.UpdateEnvironment();
        }
        static void Marker(string name,Vector3 p,string tooltip)
        {
            var g=new GameObject(name);g.transform.SetParent(groups["Markers"]);g.transform.position=p;
            // Names and editor gizmo icons only; no runtime text or gameplay behaviour.
            EditorGUIUtility.SetIconForObject(g,EditorGUIUtility.IconContent("sv_label_3").image as Texture2D);
        }
        static void AddMarkers()
        {
            Marker("A | HUB EXIT | +Z",P(0,20),"");Marker("B | FIRST ENCOUNTER | 35 x 31 m",P(-8,78),"");
            Marker("C | FORK | open west / shaded east",P(-10,106),"");Marker("C | ROUTES REJOIN",P(8,208),"");
            Marker("D | EVENT CLEARING | 39 x 37 m",P(15,237),"");Marker("E | REWARD CLEARING",P(-87,124),"");
            Marker("E | LOOKOUT | +6 m",P(87,254,6),"");Marker("E | DARK GROVE",P(76,319),"");
            Marker("E | ROCK PASSAGE",P(-81,364),"");Marker("E | FRUIT GROVE",P(75,111),"");
            Marker("F | DEEP FOREST ENCOUNTER | 43 x 36 m",P(-10,358),"");Marker("G | NEXT BIOME THRESHOLD",P(0,480),"");
        }
    }
}
