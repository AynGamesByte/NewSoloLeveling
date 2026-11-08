using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static partial class BiomeRouteSceneBuilder
    {
        static readonly float[] PoiZ={176,102,178,103,106,210};
        static readonly Vector2[] PoiFocus={new Vector2(-27,166),new Vector2(24,102),new Vector2(-3,178),new Vector2(0,103),new Vector2(-9,108),new Vector2(28,210)};
        static Vector2 PoiPoint(float x,float z){return new Vector2(x,z);}
        static GameObject PoiPlace(Zone zone,Transform parent,string path,string name,float x,float z,Vector3 scale,float yaw=0,float lift=0)
        {
            var p=new Vector3(x,0,zone.startZ+z);p.y=SpatialSurface(p)+lift;
            return Instance(path,parent,name,p,scale,yaw);
        }
        static GameObject PoiModel(Zone zone,Transform parent,string biome,string name,float x,float z,float scale=1,float yaw=0)
        {
            return PoiPlace(zone,parent,PoiAsset(biome,name),name,x,z,Vector3.one*scale,yaw);
        }
        static void PoiNatural(Zone zone,Transform parent,string category,float x,float z,float scale,int variety,float yaw=0)
        {
            var paths=CategoryAssets(zone,category);Grounded(zone,parent,paths[variety%paths.Length],category+" framing",new Vector2(x,z),Vector3.one*scale,yaw,true);
        }
        static void PoiProp(Zone zone,Transform parent,string prefix,float x,float z,float scale=1,float yaw=0)
        {
            string path=AssetDatabase.FindAssets("t:Prefab",new[]{Library+"/Universal/Props"}).Select(AssetDatabase.GUIDToAssetPath).Single(p=>Path.GetFileName(p).StartsWith(prefix));
            PoiPlace(zone,parent,path,prefix,x,z,Vector3.one*scale,yaw);
        }
        static void PoiPath(Zone zone,Transform parent,Vector2[] points,float width,bool cemetery=false)
        {
            string path=cemetery?PoiAsset("Dead","POI_Dead_CemeteryPath"):PoiAsset("Universal","POI_Universal_WornPath");
            for(int i=1;i<points.Length;i++)
            {
                var a=points[i-1];var b=points[i];float length=Vector2.Distance(a,b);int n=Mathf.CeilToInt(length/3);
                float yaw=Mathf.Atan2(b.x-a.x,b.y-a.y)*Mathf.Rad2Deg;
                for(int k=0;k<n;k++)
                {
                    var p=Vector2.Lerp(a,b,(k+.5f)/n);PoiPlace(zone,parent,path,"POI path",p.x,p.y,new Vector3(width,1,length/n+.08f),yaw);
                }
            }
        }
        static void PoiFlow(Zone zone,Transform parent,Vector2[] points,float width,bool lava=false)
        {
            string path=lava?PoiAsset("Volcanic","POI_Volcanic_LavaChannel"):PoiAsset("Universal","POI_Universal_WaterChannel");
            for(int i=1;i<points.Length;i++)
            {
                var a=points[i-1];var b=points[i];var p=(a+b)*.5f;
                PoiPlace(zone,parent,path,lava?"Lava flow":"Connected river reach",p.x,p.y,new Vector3(width,1,Vector2.Distance(a,b)+.35f),Mathf.Atan2(b.x-a.x,b.y-a.y)*Mathf.Rad2Deg);
            }
        }
        static Vector2 PoiCliffFace(Zone zone,int side,float z,out float height)
        {
            var land=ZoneRoot(GameObject.Find(WorldName).transform,zone).Find("Spatial_Rework/Landform");
            var module=land.Cast<Transform>().Where(t=>t.name.StartsWith("Cliff shoulder")||t.name.StartsWith("Offset escarpment"))
                .Where(t=>ModuleBody(t)&&Mathf.Sign(ModuleBody(t).position.x)==side).OrderBy(t=>Mathf.Abs(ModuleBody(t).position.z-zone.startZ-z)).First();
            var bounds=ModuleBody(module).GetComponent<Renderer>().bounds;height=bounds.max.y;
            foreach(var c in module.GetComponentsInChildren<Collider>())bounds.Encapsulate(c.bounds);
            return new Vector2(side<0?bounds.max.x+.6f:bounds.min.x-.6f,z);
        }
        static void PoiFrameTrees(Zone zone,Rect clearing,Vector2[] frame)
        {
            var trees=ZoneRoot(GameObject.Find(WorldName).transform,zone).Find("Spatial_Rework/Canopy_Groups");int next=0;
            foreach(Transform t in trees)
            {
                var p=new Vector2(t.position.x,t.position.z-zone.startZ);if(!clearing.Contains(p))continue;
                for(int attempt=0;attempt<frame.Length;attempt++)
                {
                    var target=frame[(next+attempt)%frame.Length];if(SpatialReserved(zone,target,2.5f))continue;
                    var world=new Vector3(target.x,0,zone.startZ+target.y);world.y=SpatialSurface(world);t.position=world;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(t);next=(next+attempt+1)%frame.Length;break;
                }
            }
        }
        static void PoiClearSmallProps(Zone zone,Rect[] footprints)
        {
            var root=ZoneRoot(GameObject.Find(WorldName).transform,zone);
            var objects=root.GetComponentsInChildren<MeshFilter>().Select(f=>PrefabUtility.GetOutermostPrefabInstanceRoot(f.gameObject)).Where(go=>go).Distinct().ToArray();int n=0;
            foreach(var go in objects)
            {
                string path=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go);
                if(!path.Contains("/"+zone.biome+"/")||!new[]{"/Bushes/","/Rocks/","/Groundcover/","/Mushrooms/","/NaturalProps/"}.Any(path.Contains))continue;
                var p=new Vector2(go.transform.position.x,go.transform.position.z-zone.startZ);var rect=footprints.FirstOrDefault(r=>r.Contains(p));if(rect.width==0)continue;
                float side=p.x<rect.center.x?-1:1;var q=new Vector2(rect.center.x+side*(rect.width*.5f+3.5f),p.y+(n%3-1)*2.2f);
                if(SpatialReserved(zone,q,2))q.y=rect.yMax+4+(n%3)*2;
                if(SpatialReserved(zone,q,2))continue;
                var world=new Vector3(q.x,0,zone.startZ+q.y);world.y=SpatialSurface(world);go.transform.position=world;
                PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);n++;
            }
        }
        static void PoiSlope(Zone zone,Transform terrain,string name,Vector3 a,Vector3 b,float width)
        {
            a.z+=zone.startZ;b.z+=zone.startZ;var rotation=Quaternion.LookRotation(b-a,Vector3.up);
            var go=(GameObject)PrefabUtility.InstantiatePrefab(Get(ModulePath(0,5)),terrain);go.name=name;
            go.transform.SetPositionAndRotation((a+b)*.5f-rotation*Vector3.up*.325f,rotation);go.transform.localScale=new Vector3(width,.65f,Vector3.Distance(a,b)+.16f);
            foreach(var f in go.GetComponentsInChildren<MeshFilter>())SetColor(f,"Brown04");PrefabUtility.RecordPrefabInstancePropertyModifications(go);PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
        }
        static void ForestWaterPOI(Zone zone,Transform poi)
        {
            var g=Group(poi,"01_Lake_Waterfall_River");float h;var face=PoiCliffFace(zone,-1,161,out h);
            PoiPlace(zone,g,PoiAsset("Forest","POI_Forest_WaterfallCurtain"),"Willowfall - large waterfall",face.x,face.y,new Vector3(1,h/22f,1),270);
            PoiPlace(zone,g,PoiAsset("Forest","POI_Forest_LakeBasin"),"Lake below Willowfall",-35,166,Vector3.one);
            var center=ArtPathPoint(zone,176);var dir=(ArtPathPoint(zone,177)-ArtPathPoint(zone,175)).normalized;var right=new Vector2(dir.y,-dir.x);
            PoiFlow(zone,g,new[]{new Vector2(-26,171),center-right*17,center,center+right*19,new Vector2(30,186),new Vector2(39,198)},5.4f);
            PoiPlace(zone,g,PoiAsset("Forest","POI_Forest_LakeBasin"),"Small downstream pool",39,198,new Vector3(.37f,1,.38f),-12);
            // The bridge and approach bodies are part of Terrain, so the existing ground sampler
            // sees the real walkable deck without including decorative water as ground.
            var terrain=ZoneRoot(GameObject.Find(WorldName).transform,zone).Find("Terrain");
            float yaw=Mathf.Atan2(dir.x,dir.y)*Mathf.Rad2Deg;
            PoiPlace(zone,terrain,PoiAsset("Forest","POI_Forest_BroadTimberBridge"),"POI Willowfall route bridge",center.x,center.y,new Vector3(3,1,1.9f),yaw);
            var a=center-dir*9.6f;var b=center-dir*7.35f;PoiSlope(zone,terrain,"POI bridge southern approach",new Vector3(a.x,.015f,a.y),new Vector3(b.x,.28f,b.y),10.8f);
            a=center+dir*7.35f;b=center+dir*9.6f;PoiSlope(zone,terrain,"POI bridge northern approach",new Vector3(a.x,.28f,a.y),new Vector3(b.x,.015f,b.y),10.8f);
            float[][] plants={new[]{-23f,155f},new[]{-21f,170f},new[]{-29f,181f},new[]{-42f,180f},new[]{12f,176f},new[]{19f,185f},new[]{30f,193f},new[]{41f,203f}};
            for(int i=0;i<plants.Length;i++){PoiNatural(zone,g,"Groundcover",plants[i][0],plants[i][1],1.6f,i,i*47);if(i%2==0)PoiNatural(zone,g,"Bushes",plants[i][0]+2,plants[i][1]+2,1.6f,i,i*61);}
            PoiNatural(zone,g,"Rocks",-42,154,2.0f,1,42);PoiNatural(zone,g,"Rocks",-39,182,1.8f,3,18);PoiNatural(zone,g,"Rocks",34,199,1.4f,2,31);
            PoiProp(zone,g,"Prop_Universal_08_",center.x-8,center.y-8,1.1f,25);
        }
        static void ConiferLoggingPOI(Zone zone,Transform poi)
        {
            var g=Group(poi,"02_Abandoned_Logging_Camp");
            PoiFrameTrees(zone,new Rect(5,81,37,43),new[]{PoiPoint(14,77),PoiPoint(36,82),PoiPoint(42,98),PoiPoint(40,117),PoiPoint(29,128),PoiPoint(10,118)});
            PoiClearSmallProps(zone,new[]{new Rect(18,94,20,19),new Rect(8,88,15,12)});
            PoiModel(zone,g,"Conifer","POI_Conifer_AbandonedLoggingShelter",28,104,1.4f,-16);
            PoiModel(zone,g,"Universal","POI_Universal_SquaredLogStack",14,95,1.05f,78);
            PoiModel(zone,g,"Universal","POI_Universal_SquaredLogStack",27,88,1.1f,-7);
            PoiModel(zone,g,"Universal","POI_Universal_SquaredLogStack",35,114,.9f,82);
            PoiModel(zone,g,"Universal","POI_Universal_GiantSquareStump",9,104,1.65f,17);
            PoiModel(zone,g,"Universal","POI_Universal_GiantSquareStump",20,119,1.25f,42);
            PoiModel(zone,g,"Universal","POI_Universal_TimberCart",16,87,1.15f,-35);
            PoiModel(zone,g,"Universal","POI_Universal_CollapsedSawFrame",19,101,1.3f,-22);
            PoiModel(zone,g,"Universal","POI_Universal_HouseholdCratesBarrel",34,98,.9f,63);
            PoiNatural(zone,g,"NaturalProps",12,117,1.8f,1,68);PoiNatural(zone,g,"NaturalProps",33,122,1.7f,0,96);
            PoiPath(zone,g,new[]{ArtPathPoint(zone,94),PoiPoint(8,96),PoiPoint(20,98),PoiPoint(27,98)},3.5f);
            PoiProp(zone,g,"Prop_Universal_04_",8,91,1.4f,-25);PoiProp(zone,g,"Prop_Universal_08_",20,95,1.4f,22);
            foreach(var p in new[]{PoiPoint(9,111),PoiPoint(32,90),PoiPoint(36,108),PoiPoint(18,123)})PoiNatural(zone,g,"Groundcover",p.x,p.y,1.5f,(int)p.y,37);
        }
        static void AutumnVillagePOI(Zone zone,Transform poi)
        {
            var g=Group(poi,"03_Amber_Hollow_Village");
            PoiFrameTrees(zone,new Rect(-34,153,59,55),new[]{PoiPoint(-33,153),PoiPoint(-34,191),PoiPoint(-32,215),PoiPoint(31,154),PoiPoint(32,177),PoiPoint(31,207),PoiPoint(8,216),PoiPoint(-7,151)});
            PoiClearSmallProps(zone,new[]{new Rect(-35,167,15,15),new Rect(1,156,17,15),new Rect(6,179,18,17),new Rect(-30,192,18,17),new Rect(-9,173,12,10)});
            PoiModel(zone,g,"Autumn","POI_Autumn_Cottage01_AmberHearth",-28,174,1.15f,-80);
            PoiModel(zone,g,"Autumn","POI_Autumn_Cottage02_RustWing",9,163,1.15f,34);
            PoiModel(zone,g,"Autumn","POI_Autumn_Cottage03_HarvestLonghouse",14,187,1.15f,55);
            PoiModel(zone,g,"Autumn","POI_Autumn_Cottage01_AmberHearth",-22,201,1.0f,-43);
            PoiModel(zone,g,"Autumn","POI_Autumn_VillageWell",-3,178,1.25f,-8);
            PoiModel(zone,g,"Autumn","POI_Autumn_AbandonedGardenPlot",23,171,1.2f,12);
            PoiModel(zone,g,"Universal","POI_Universal_TimberCart",3,195,1.0f,125);
            PoiModel(zone,g,"Universal","POI_Universal_HouseholdCratesBarrel",-27,184,.9f,22);
            PoiModel(zone,g,"Universal","POI_Universal_HouseholdCratesBarrel",20,180,.8f,-21);
            PoiPath(zone,g,new[]{ArtPathPoint(zone,171),PoiPoint(-9,176),PoiPoint(-3,178),PoiPoint(4,171),PoiPoint(6,168)},3.2f);
            PoiPath(zone,g,new[]{PoiPoint(-3,178),PoiPoint(4,181),PoiPoint(9,183)},3.2f);
            PoiPath(zone,g,new[]{PoiPoint(-9,176),PoiPoint(-17,173),PoiPoint(-22,173)},3.2f);
            PoiPath(zone,g,new[]{PoiPoint(-9,179),PoiPoint(-11,191),PoiPoint(-17,197)},3.2f);
            PoiProp(zone,g,"Prop_Universal_03_",21,164,1.6f,12);PoiProp(zone,g,"Prop_Universal_03_",25,180,1.6f,93);PoiProp(zone,g,"Prop_Universal_03_",-29,192,1.5f,23);
            foreach(var p in new[]{PoiPoint(-10,170),PoiPoint(4,183),PoiPoint(-18,189)})PoiProp(zone,g,"Prop_Universal_08_",p.x,p.y,1.4f,22);
            foreach(var p in new[]{PoiPoint(-22,165),PoiPoint(18,158),PoiPoint(23,192),PoiPoint(-29,205),PoiPoint(7,201)})
            {PoiNatural(zone,g,"Groundcover",p.x,p.y,1.5f,(int)(p.y)%3,25);PoiNatural(zone,g,"Bushes",p.x+2,p.y+1,1.6f,(int)(p.y)%3,72);}
        }
        static void WinterIcePOI(Zone zone,Transform poi)
        {
            var g=Group(poi,"04_Whispering_Ice_Field");
            PoiFrameTrees(zone,new Rect(-28,80,56,47),new[]{PoiPoint(-31,83),PoiPoint(-31,102),PoiPoint(-31,122),PoiPoint(33,85),PoiPoint(32,109),PoiPoint(28,129),PoiPoint(7,75)});
            PoiClearSmallProps(zone,new[]{new Rect(-27,82,54,41)});
            PoiModel(zone,g,"Winter","POI_Winter_OpenIceField",0,103);
            PoiModel(zone,g,"Winter","POI_Winter_02_HeroCrystalCrown",-23,115,1.1f,18);
            PoiModel(zone,g,"Winter","POI_Winter_02_HeroCrystalCrown",28,101,1.25f,119);
            PoiModel(zone,g,"Winter","POI_Winter_03_LayeredIceSlab",21,120,1.3f,55);
            foreach(var p in new[]{PoiPoint(-23,86),PoiPoint(21,87),PoiPoint(-25,102),PoiPoint(29,118)})PoiModel(zone,g,"Winter","POI_Winter_01_SquareCrystalCluster",p.x,p.y,1.25f,p.y*3);
            PoiModel(zone,g,"Winter","POI_Winter_04_FrozenRockDeadLimb",7,94,1.0f,35);
            PoiModel(zone,g,"Winter","POI_Winter_04_FrozenRockDeadLimb",-18,121,1.15f,125);
            PoiNatural(zone,g,"Bushes",-30,91,1.6f,1,52);PoiNatural(zone,g,"Bushes",30,127,1.7f,2,14);
        }
        static void DeadCemeteryPOI(Zone zone,Transform poi)
        {
            var g=Group(poi,"05_The_Bleached_Graveyard");
            PoiFrameTrees(zone,new Rect(-29,80,58,55),new[]{PoiPoint(-33,80),PoiPoint(-33,102),PoiPoint(-32,132),PoiPoint(33,82),PoiPoint(34,109),PoiPoint(32,133),PoiPoint(-15,139)});
            PoiClearSmallProps(zone,new[]{new Rect(-29,107,20,20),new Rect(-27,86,35,42)});
            PoiModel(zone,g,"Dead","POI_Dead_01_SteppedCrypt",-20,117,1.45f,14);
            string[] markers={"POI_Dead_02_CrossMarker","POI_Dead_03_CappedObelisk","POI_Dead_04_BrokenLeaningTablet","POI_Dead_05_LowCairnMarker"};
            float[][] graves={new[]{-25f,90f},new[]{-16f,88f},new[]{-5f,91f},new[]{3f,96f},new[]{-27f,101f},new[]{-15f,101f},new[]{-6f,107f},new[]{4f,117f},new[]{-2f,127f},new[]{-13f,130f},new[]{26f,95f},new[]{28f,108f},new[]{25f,121f}};
            for(int i=0;i<graves.Length;i++)
            {
                var p=graves[i];float yaw=(i%3-1)*9;
                PoiModel(zone,g,"Dead","POI_Dead_07_LowGravePlot",p[0],p[1],.95f,yaw);
                PoiModel(zone,g,"Dead",markers[i%4],p[0],p[1]+1.6f,1.1f+(i%3)*.17f,yaw);
            }
            PoiPath(zone,g,new[]{ArtPathPoint(zone,88),PoiPoint(8,92),PoiPoint(-2,100),PoiPoint(-10,108),PoiPoint(-18,111)},3.8f,true);
            PoiPath(zone,g,new[]{PoiPoint(-3,97),PoiPoint(-3,121),ArtPathPoint(zone,130)},3.1f,true);
            foreach(var p in new[]{PoiPoint(-25,81),PoiPoint(-12,82),PoiPoint(31,89),PoiPoint(34,117),PoiPoint(-26,133),PoiPoint(-8,136)})PoiModel(zone,g,"Dead","POI_Dead_06_BrokenFenceModule",p.x,p.y,1.4f,p.x>30?90:0);
            PoiProp(zone,g,"Prop_Universal_10_",8,82,1.5f,22);PoiProp(zone,g,"Prop_Universal_10_",28,84,1.6f,-16);
            foreach(var p in new[]{PoiPoint(2,86),PoiPoint(-10,104),PoiPoint(-26,111),PoiPoint(7,126)})PoiProp(zone,g,"Prop_Universal_08_",p.x,p.y,1.45f,14);
            PoiNatural(zone,g,"NaturalProps",-29,125,1.3f,1,15);PoiNatural(zone,g,"Bushes",-30,87,1.7f,2,28);PoiNatural(zone,g,"Mushrooms",-11,123,1.6f,1,22);
        }
        static void VolcanicLavaPOI(Zone zone,Transform poi)
        {
            var g=Group(poi,"06_The_Ember_Basins");float h;var west=PoiCliffFace(zone,-1,31,out h);
            PoiPlace(zone,g,PoiAsset("Volcanic","POI_Volcanic_LavaCurtain"),"Western lavafall",west.x,west.y,new Vector3(.75f,h/22f,1),270);
            PoiPlace(zone,g,PoiAsset("Volcanic","POI_Volcanic_LavaBasin"),"Western ember basin",west.x+9,41,new Vector3(.55f,1,.62f),8);
            PoiFlow(zone,g,new[]{PoiPoint(west.x+5,35),PoiPoint(west.x+12,43),PoiPoint(-29,54)},3.0f,true);
            PoiModel(zone,g,"Volcanic","POI_Volcanic_01_BasaltColumnCrown",west.x+7,47,1.15f,12);
            var east=PoiCliffFace(zone,1,110,out h);
            PoiPlace(zone,g,PoiAsset("Volcanic","POI_Volcanic_LavaCurtain"),"Eastern lavafall",east.x,east.y,new Vector3(.8f,h/22f,1),90);
            PoiPlace(zone,g,PoiAsset("Volcanic","POI_Volcanic_LavaBasin"),"Eastern lava pool",30,108,new Vector3(.67f,1,.62f),23);
            PoiFlow(zone,g,new[]{east,PoiPoint(35,111),PoiPoint(25,120)},3.6f,true);
            PoiModel(zone,g,"Volcanic","POI_Volcanic_02_SplitBasaltIsland",31,105,1.15f,31);
            PoiModel(zone,g,"Volcanic","POI_Volcanic_01_BasaltColumnCrown",39,121,1.5f,78);
            PoiPlace(zone,g,PoiAsset("Volcanic","POI_Volcanic_LavaBasin"),"Northern island basin",29,194,new Vector3(.78f,1,.7f),-18);
            PoiModel(zone,g,"Volcanic","POI_Volcanic_02_SplitBasaltIsland",28,193,1.45f,19);
            PoiModel(zone,g,"Volcanic","POI_Volcanic_01_BasaltColumnCrown",40,183,1.7f,117);
            PoiModel(zone,g,"Volcanic","POI_Volcanic_03_LavafallRockLip",-38,183,1.2f,-70);
            PoiPlace(zone,g,PoiAsset("Volcanic","POI_Volcanic_LavaBasin"),"Small western basalt pool",-31,187,new Vector3(.48f,1,.48f),-7);
            float[][] cracks={new[]{-23f,81f,18f},new[]{-25f,105f,-31f},new[]{25f,144f,24f},new[]{-23f,165f,15f},new[]{-17f,213f,-18f},new[]{17f,207f,26f},new[]{28f,223f,60f}};
            foreach(var p in cracks)PoiPlace(zone,g,PoiAsset("Volcanic","POI_Volcanic_HeatFracture"),"Exposed hot fracture",p[0],p[1],new Vector3(1.2f,1,1.3f),p[2]);
            PoiNatural(zone,g,"Rocks",-27,176,1.8f,1,28);PoiNatural(zone,g,"Rocks",24,205,1.8f,3,77);
        }

        public static void ComposeBiomePOIs()
        {
            PoiGuard();ReadSpawnReservations();RefreshSpatialGround();var world=GameObject.Find(WorldName).transform;
            if(ReadPlan().zones.Any(z=>ZoneRoot(world,z).Find("Points_Of_Interest")))throw new InvalidOperationException("POIs already exist; edit their instances instead of duplicating.");
            var zones=ReadPlan().zones;
            for(int i=0;i<zones.Length;i++)
            {
                var root=Group(ZoneRoot(world,zones[i]),"Points_Of_Interest");
                if(i==0)ForestWaterPOI(zones[i],root);else if(i==1)ConiferLoggingPOI(zones[i],root);else if(i==2)AutumnVillagePOI(zones[i],root);
                else if(i==3)WinterIcePOI(zones[i],root);else if(i==4)DeadCemeteryPOI(zones[i],root);else VolcanicLavaPOI(zones[i],root);
            }
            Physics.SyncTransforms();RefreshSpatialGround();EditorSceneManager.MarkSceneDirty(RequireScene());
        }

        public static void RecordPOIBefore()
        {
            PoiGuard();if(File.Exists(PoiReview+"/GameplayBefore.json"))throw new InvalidOperationException("POI baseline already recorded");
            File.WriteAllText(PoiReview+"/GameplayBefore.json",GameplaySnapshot());CapturePOIViews("Before");
        }
        public static void CapturePOIViews(string stage)
        {
            PoiGuard();RefreshSpatialGround();string folder=PoiReview+"/"+stage;Directory.CreateDirectory(folder);
            var camera=Object.FindFirstObjectByType<CameraController>().GetComponent<Camera>();var player=Object.FindFirstObjectByType<PlayerController>();var cc=player.GetComponent<CharacterController>();
            var cp=camera.transform.position;var cr=camera.transform.rotation;var pp=player.transform.position;var pr=player.transform.rotation;bool enabled=cc.enabled;
            var rt=RenderTexture.GetTemporary(1440,810,24);var old=camera.targetTexture;var active=RenderTexture.active;var tex=new Texture2D(1440,810,TextureFormat.RGB24,false);
            try
            {
                cc.enabled=false;camera.targetTexture=rt;
                foreach(var zone in ReadPlan().zones)
                    for(int shot=0;shot<3;shot++)
                    {
                        float z=PoiZ[zone.index]+(shot==0?-34:shot==1?-10:19);var focus=PoiFocus[zone.index];
                        if(zone.index==5){z=shot==0?15:shot==1?84:188;focus=shot==0?new Vector2(-24,41):shot==1?new Vector2(30,108):new Vector2(28,210);}
                        var p=ArtPathPoint(zone,z);
                        var direction=(focus-p).normalized;var forward=new Vector3(direction.x,0,direction.y);
                        var foot=new Vector3(p.x,0,zone.startZ+p.y);foot.y=SpatialSurface(foot)+.08f;
                        player.transform.SetPositionAndRotation(foot,Quaternion.LookRotation(forward));
                        camera.transform.SetPositionAndRotation(foot-forward*5.2f+Vector3.up*3.22f,Quaternion.LookRotation(forward)*Quaternion.Euler(shot==0?12:8,0,0));
                        camera.Render();camera.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1440,810),0,0);tex.Apply();
                        File.WriteAllBytes(folder+"/"+(zone.index+1).ToString("00")+"_"+zone.biome+"_"+shot+".png",tex.EncodeToPNG());
                    }
            }
            finally{cc.enabled=enabled;player.transform.SetPositionAndRotation(pp,pr);camera.transform.SetPositionAndRotation(cp,cr);camera.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);Physics.SyncTransforms();}
        }

        public static void PolishPOIFirstPass()
        {
            PoiGuard();ReadSpawnReservations();RefreshSpatialGround();var zones=ReadPlan().zones;var world=GameObject.Find(WorldName).transform;
            PoiFrameTrees(zones[0],new Rect(-44,135,33,48),new[]{PoiPoint(-31,131),PoiPoint(-42,187),PoiPoint(-17,194),PoiPoint(-8,135),PoiPoint(-33,194)});
            foreach(var spec in new[]{new[]{0,0},new[]{5,0},new[]{5,1}})
            {
                int index=spec[0],side=spec[1]==0?-1:1;float z=index==0?161:side<0?31:110;float h;var face=PoiCliffFace(zones[index],side,z,out h);
                var poi=ZoneRoot(world,zones[index]).Find("Points_Of_Interest");string name=index==0?"Willowfall - large waterfall":side<0?"Western lavafall":"Eastern lavafall";
                var t=poi.GetComponentsInChildren<Transform>().Single(v=>v.name==name);t.position=new Vector3(face.x,0,zones[index].startZ+z);
                var scale=t.localScale;scale.y=h/22f;t.localScale=scale;PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            }
            string icePath=PoiAsset("Winter","POI_Winter_OpenIceField");var ice=PrefabUtility.LoadPrefabContents(icePath);
            try
            {
                SetColor(ice.transform.Find("Broad frozen sheet").GetComponent<MeshFilter>(),"Ice01");
                SetColor(ice.transform.Find("Luminous ice core").GetComponent<MeshFilter>(),"Ice02");
                var impression=ice.transform.Find("Blue translucent impression");SetColor(impression.GetComponent<MeshFilter>(),"Ice03");impression.localScale=new Vector3(15,.01f,8);PrefabUtility.RecordPrefabInstancePropertyModifications(impression);
                PrefabUtility.SaveAsPrefabAsset(ice,icePath);
            }
            finally{PrefabUtility.UnloadPrefabContents(ice);}
            var volcanic=ZoneRoot(world,zones[5]).Find("Points_Of_Interest");
            foreach(var t in volcanic.GetComponentsInChildren<Transform>().Where(t=>t.name=="Northern island basin"||t.name=="POI_Volcanic_02_SplitBasaltIsland"&&t.position.z>1440).ToArray())
            {t.position=new Vector3(28,0,zones[5].startZ+210);PrefabUtility.RecordPrefabInstancePropertyModifications(t);}
            var column=volcanic.GetComponentsInChildren<Transform>().Where(t=>t.name=="POI_Volcanic_01_BasaltColumnCrown"&&t.position.z>1440).First();
            column.position=new Vector3(37,0,zones[5].startZ+220);PrefabUtility.RecordPrefabInstancePropertyModifications(column);
            Physics.SyncTransforms();RefreshSpatialGround();EditorSceneManager.MarkSceneDirty(RequireScene());
        }
    }
}
