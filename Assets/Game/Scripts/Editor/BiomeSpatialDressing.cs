using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SoloLeveling.Combat.Editor
{
    public static partial class BiomeRouteSceneBuilder
    {
        static string[] CategoryAssets(Zone zone, string category)
        {
            return AssetDatabase.FindAssets("t:Prefab", new[] { Library + "/" + zone.biome + "/" + category })
                .Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).ToArray();
        }

        static bool SpatialReserved(Zone zone, Vector2 p, float radius)
        {
            if (Distance(p, zone.path) < 4.5f + radius) return true;
            if (zone.branches.Any(b => Distance(p, b.points) < b.width * .5f + radius + .5f)) return true;
            return zone.index == 0 && spawnReservations.Any(s => Vector2.Distance(s, new Vector2(p.x, zone.startZ + p.y)) < 4.2f + radius);
        }

        static GameObject Grounded(Zone zone, Transform parent, string path, string name, Vector2 p, Vector3 scale, float yaw, bool reserve)
        {
            var bounds = LocalBounds(path);
            bool solid = Get(path).GetComponentsInChildren<Collider>().Length > 0;
            float radius = Mathf.Max(bounds.extents.x * scale.x, bounds.extents.z * scale.z);
            if (reserve && solid && SpatialReserved(zone, p, radius)) return null;
            var position = World(zone, new[] {p.x, p.y}); position.y = SpatialSurface(position) - bounds.min.y * scale.y;
            var go = Instance(path, parent, name, position, scale, yaw);
            if (zone.biome == "Forest")
                foreach (var f in go.GetComponentsInChildren<MeshFilter>())
                    if (f.sharedMesh.name.StartsWith("Green"))
                        SetColor(f, "Canopy" + Mathf.Clamp(int.Parse(f.sharedMesh.name.Substring(5, 2)), 1, 4).ToString("00"));
            return go;
        }

        // These banks form readable foreground and middle-ground masses; their centers are authored,
        // rather than an even scatter across the combat floor.
        static void Understory(Zone zone, Transform spatial)
        {
            var group = spatial.Find("Groundcover_Banks");
            var rocks = CategoryAssets(zone, "Rocks"); var bushes = CategoryAssets(zone, "Bushes");
            var blooms = CategoryAssets(zone, "Groundcover"); var fungi = CategoryAssets(zone, "Mushrooms");
            var wood = CategoryAssets(zone, "NaturalProps");
            var banks = new[] {
                new Vector2(-12,11), new Vector2(14,22), new Vector2(-23,40), new Vector2(23,48),
                new Vector2(-17,78), new Vector2(27,92), new Vector2(-31,112), new Vector2(24,126),
                new Vector2(-29,156), new Vector2(26,175), new Vector2(-32,198), new Vector2(19,218),
                new Vector2(-18,234)
            };
            for (int i = 0; i < banks.Length; i++)
            {
                var center = banks[i]; float sign = Mathf.Sign(center.x);
                // Slightly different silhouettes in each biome; always leave the route and approaches clear.
                center.x += Mathf.Sin(zone.index * 1.8f + i) * 2;
                var bank = Group(group, "Understory bank " + (i + 1).ToString("00"));
                Grounded(zone, bank, rocks[(i + zone.index) % rocks.Length], "Anchor boulder", center + new Vector2(sign * 3, 2), new Vector3(1.7f, 1.25f, 1.45f), i * 53, true);
                for (int b = 0; b < 3; b++)
                {
                    var p = center + new Vector2(sign * (b * 1.8f - 2), b * 2.1f - 2);
                    Grounded(zone, bank, bushes[(i + b) % bushes.Length], "Shrub mass " + b, p, Vector3.one * (1.45f + b * .23f), i * 47 + b * 79, true);
                }
                for (int b = 0; b < 4; b++)
                {
                    var p = center + new Vector2((b % 2 == 0 ? -1 : 1) * (3 + b * .6f), b * 1.7f - 3);
                    Grounded(zone, bank, blooms[(i + b) % blooms.Length], "Flower or grass cluster " + b, p, Vector3.one * (1.3f + (b % 2) * .35f), b * 91, true);
                }
                if (i % 3 == 1) Grounded(zone, bank, fungi[i % fungi.Length], "Fungal pocket", center + new Vector2(-sign * 3, 1), Vector3.one * 1.8f, i * 31, true);
                if (i % 4 == 2) Grounded(zone, bank, wood[i % wood.Length], "Fallen timber", center + new Vector2(sign * 6, -4), Vector3.one * 1.45f, i * 29, true);
            }
        }

        static void SpatialTrail(Zone zone, Transform group)
        {
            // Follow actual ground, including ramps. Short segments avoid floating trail strips.
            string color = zone.index == 0 ? "Green03" : zone.trail;
            for (int i = 1; i < zone.path.Length; i++)
            {
                Vector3 a = World(zone, zone.path[i - 1]), b = World(zone, zone.path[i]);
                int count = Mathf.CeilToInt(Vector3.Distance(a, b) / 3);
                for (int n = 0; n < count; n++)
                {
                    var p = Vector3.Lerp(a, b, n / (float)count); var q = Vector3.Lerp(a, b, (n + 1f) / count);
                    p.y = SpatialSurface(p) + .018f; q.y = SpatialSurface(q) + .018f;
                    var rotation = Quaternion.LookRotation(q - p, Vector3.up);
                    var go = Cube(group, "Walking trail " + i + "/" + n, color, (p + q) * .5f,
                        new Vector3(7.2f, .025f, Vector3.Distance(p, q) + .025f), false);
                    go.transform.rotation = rotation; PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
                }
            }
            for(int i=1;i<zone.path.Length-1;i++)
            {
                var point=World(zone,zone.path[i]);point.y=SpatialSurface(point)+.019f;
                var tangent=World(zone,zone.path[i+1])-World(zone,zone.path[i-1]);
                Cube(group,"Trail bend joint "+i,color,point,new Vector3(7.2f,.025f,7.2f),false,Mathf.Atan2(tangent.x,tangent.z)*Mathf.Rad2Deg);
            }
        }

        static void TrailVignettes(Zone zone, Transform spatial)
        {
            var props = spatial.Find("Focal_Props");
            string uni = Library + "/Universal/Props/";
            foreach (var p in new[] {new Vector2(-12,21), new Vector2(17,87), new Vector2(24,175)})
            {
                Grounded(zone, props, uni + "Prop_Universal_08_LanternPost.prefab", "Warm trail lantern", p, Vector3.one * 1.25f, p.y * 2, true);
                Grounded(zone, props, uni + "Prop_Universal_03_TimberFence.prefab", "Short broken fence", p + new Vector2(3, -2), Vector3.one * 1.5f, 11, true);
            }
            Grounded(zone, props, uni + "Prop_Universal_05_ClosedTreasureChest.prefab", "Overlook treasure", new Vector2(40,88), Vector3.one * 1.4f, 210, true);
        }

        [MenuItem("Tools/World Route/Spatial Rework/2 - Finish Forest Composition")]
        public static void FinishForestSpatial()
        {
            RequireScene(); ReadSpawnReservations(); RefreshSpatialGround(); var zone = ReadPlan().zones[0];
            var spatial = ZoneRoot(GameObject.Find(WorldName).transform, zone).Find("Spatial_Rework");
            if (spatial.Find("Walking_Trail")) throw new InvalidOperationException("Forest already finished.");
            SpatialTrail(zone, Group(spatial, "Walking_Trail")); Understory(zone, spatial); TrailVignettes(zone, spatial);
            Physics.SyncTransforms(); EditorSceneManager.MarkSceneDirty(RequireScene());
        }

        static void NearTrailBanks(Zone zone, Transform spatial)
        {
            var group = Group(spatial, "Near_Trail_Accents");
            var flowers = CategoryAssets(zone, "Groundcover");
            var shrubs = CategoryAssets(zone, "Bushes");
            float[] zs = {13,29,48,85,106,134,169,190,225};
            for (int i=0;i<zs.Length;i++)
            {
                float z=zs[i]; int seg=Array.FindIndex(zone.path,p=>p[1]>z); if(seg<1)seg=1;
                var a=Point(zone.path[seg-1]); var b=Point(zone.path[seg]);
                var center=Vector2.Lerp(a,b,(z-a.y)/(b.y-a.y));
                float side=i%2==0 ? -1:1;
                var p=center+new Vector2(side*(8.5f+i%3),0);
                // Grouped plants remain outside the combat lane and carry no new blocking geometry.
                for(int k=0;k<3;k++)
                    Grounded(zone,group,flowers[(i+k)%flowers.Length],"Trail-side bloom bank "+i+"/"+k,
                        p+new Vector2(side*k*.9f,k*1.6f),Vector3.one*(1.1f+k*.18f),i*27+k*59,true);
                Grounded(zone,group,shrubs[i%shrubs.Length],"Low framing shrub "+i,p+new Vector2(side*3,3),Vector3.one*2.2f,i*57,true);
            }
        }

        [MenuItem("Tools/World Route/Spatial Rework/Forest Camera Accents")]
        public static void ForestCameraAccents()
        {
            RequireScene(); ReadSpawnReservations(); RefreshSpatialGround(); var zone=ReadPlan().zones[0];
            var root=ZoneRoot(GameObject.Find(WorldName).transform,zone); var spatial=root.Find("Spatial_Rework");
            if(spatial.Find("Near_Trail_Accents")) throw new InvalidOperationException("Accents already authored.");
            var terrain=spatial.Find("Landform");
            Mass(zone,terrain,"Near trail knoll earth","Earth02",new Vector3(15,.6f,32),new Vector3(10,1.2f,12));
            Mass(zone,terrain,"Near trail knoll turf","Canopy02",new Vector3(15,1.32f,32),new Vector3(10,.24f,12));
            Ramp(zone,terrain,"Knoll access",new Vector3(9,.02f,22),new Vector3(14,1.44f,27),6,"Canopy02");
            Physics.SyncTransforms(); RefreshSpatialGround();
            var trees=spatial.Find("Canopy_Groups");
            foreach(int n in new[]{1,2})
            {
                var t=trees.Find("Composed canopy "+n); var s=t.localScale; s.y=n==1?1.3f:1.4f;t.localScale=s;
                PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            }
            var rocks=CategoryAssets(zone,"Rocks");
            Grounded(zone,spatial.Find("Focal_Props"),rocks[1],"Knoll anchor rock",new Vector2(17,33),new Vector3(2.2f,1.8f,2.1f),32,true);
            NearTrailBanks(zone,spatial);
            // Broad low young crowns contrast with the tall grove trees.
            SpatialTreeInstance(zone,trees,"Tree_Forest_05_","Low oak foreground",new Vector2(-16,47),new Vector3(2.8f,1.4f,2.6f),73);
            SpatialTreeInstance(zone,trees,"Tree_Forest_01_","Overlook crown",new Vector2(21,106),new Vector3(2.5f,1.4f,2.6f),158);
            Physics.SyncTransforms(); EditorSceneManager.MarkSceneDirty(RequireScene());
        }

        static void OtherLandform(Zone zone, Transform terrain)
        {
            BackCliffs(zone, terrain);
            string body = zone.index == 5 ? "Basalt01" : zone.index == 4 ? "Earth01" : zone.index == 2 ? "Earth03" : "Stone02";
            string face = zone.index == 5 ? "Basalt03" : zone.index == 4 ? "Stone02" : zone.index == 2 ? "Earth02" : "Stone04";
            string cap = zone.index == 3 ? "Snow02" : zone.index == 5 ? "Basalt02" : zone.index == 4 ? "Stone01" : zone.index == 2 ? "Amber03" : "Moss02";
            // Each profile deliberately alternates close shoulders with open combat bays.
            float[][] left = {
                new[]{-34f,-43,-31,-41,-37}, new[]{-41f,-32,-45,-35,-42},
                new[]{-30f,-43,-35,-46,-32}, new[]{-42f,-30,-38,-45,-35}, new[]{-33f,-45,-31,-40,-35}
            };
            float[][] right = {
                new[]{39f,30,44,35,43}, new[]{31f,45,34,43,35},
                new[]{43f,32,46,34,43}, new[]{33f,45,32,39,44}, new[]{44f,31,45,33,43}
            };
            float[] zpos = {20,61,109,162,215};
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 5; i++)
                {
                    float inner = side < 0 ? left[zone.index-1][i] : right[zone.index-1][i];
                    float height = 12 + (i * 7 + zone.index * 3 + (side > 0 ? 2 : 0)) % 13;
                    float x = inner + side * 10, z = zpos[i], depth = i % 2 == 0 ? 30 : 37;
                    // Carve a real alcove around each established discovery and its approach.
                    foreach (var landmark in zone.landmarks)
                        if (Mathf.Sign(landmark.p[0]) == side && Mathf.Abs(landmark.p[1] - z) < depth*.5f+10)
                            inner = side * Mathf.Max(Mathf.Abs(inner), Mathf.Abs(landmark.p[0])+12);
                    if((side<0&&z+depth*.5f>68&&z-depth*.5f<115)||(side>0&&z+depth*.5f>151&&z-depth*.5f<198))
                        inner=side*Mathf.Max(Mathf.Abs(inner),49);
                    x = inner + side*10;
                    Mass(zone, terrain, "Offset escarpment " + side + "/" + i, body, new Vector3(x,height*.5f,z),new Vector3(20,height,depth));
                    Mass(zone, terrain, "Layered face " + side + "/" + i, face, new Vector3(x-side*3,height*.72f,z+3),new Vector3(17,height*.35f,depth*.85f));
                    Mass(zone, terrain, "Overhanging rim " + side + "/" + i, cap, new Vector3(x-side*3,height+.5f,z+1),new Vector3(23,1,depth*.9f),false,side*4);
                    // Separated lower shelves give the wall a base and cast deep lateral shadows.
                    Mass(zone, terrain, "Foot ledge " + side + "/" + i, face, new Vector3(x-side*7,1.3f,z-3),new Vector3(7,2.6f,depth*.62f));
                    if (zone.index == 3)
                        Mass(zone, terrain, "Ice seam " + side + "/" + i,"Ice02",new Vector3(x-side*10.1f,height*.43f,z+2),new Vector3(.35f,height*.42f,4),false);
                    if (zone.index == 5)
                    {
                        Mass(zone, terrain,"Lava fall " + side + "/" + i,"Lava02",new Vector3(x-side*10.1f,height*.4f,z+5),new Vector3(.3f,height*.7f,1.8f),false);
                        Mass(zone, terrain,"Cooled lava shelf " + side + "/" + i,"Basalt02",new Vector3(x-side*10,3.5f,z+4),new Vector3(5,7,6));
                    }
                }
            // Real, gently accessible side terraces, not inaccessible decorative stairs.
            for (int i=0;i<2;i++)
            {
                float side = i == 0 ? -1 : 1, z = i == 0 ? 83 : 183, h = zone.index == 3 ? 1.8f : 2.8f;
                Mass(zone, terrain,"Exploration terrace body " + i,body,new Vector3(side*37,h*.5f,z),new Vector3(19,h,22));
                Mass(zone, terrain,"Exploration terrace top " + i,cap,new Vector3(side*37,h+.12f,z),new Vector3(19,.24f,22));
                float start=i==0?z+28:z-28, end=i==0?z+11:z-11;
                Ramp(zone,terrain,"Exploration ramp " + i,new Vector3(side*41,.025f,start),new Vector3(side*41,h+.24f,end),10,cap);
            }
            // A broad low ridge changes the playable ground plane. Its slopes remain far below CC's limit.
            // Branches and existing landmark bases lie outside this central ridge.
            if (zone.index == 1 || zone.index == 3 || zone.index == 5)
            {
                float z = zone.index == 1 ? 122 : zone.index == 3 ? 143 : 160;
                float h = zone.index == 1 ? 1.5f : zone.index == 3 ? 1.2f : 1f;
                string top = zone.index == 3 ? "Snow01" : zone.index == 5 ? "Basalt03" : "Moss02";
                Mass(zone,terrain,"Broad playable ridge",top,new Vector3(0,h*.5f,z),new Vector3(45,h,24));
                Ramp(zone,terrain,"Ridge ascent",new Vector3(0,.015f,z-28),new Vector3(0,h,z-12),45,top);
                Ramp(zone,terrain,"Ridge descent",new Vector3(0,h,z+12),new Vector3(0,.015f,z+28),45,top);
                Ramp(zone,terrain,"Ridge west shoulder",new Vector3(-22.5f,h,z),new Vector3(-34.5f,.015f,z),24,top);
                Ramp(zone,terrain,"Ridge east shoulder",new Vector3(22.5f,h,z),new Vector3(34.5f,.015f,z),24,top);
            }
        }

        static void OtherCanopies(Zone zone, Transform spatial)
        {
            var group = spatial.Find("Canopy_Groups");
            var assets = CategoryAssets(zone,"Trees");
            var locations = new[] {
                new Vector2(-12,27),new Vector2(14,41),new Vector2(-16,64),new Vector2(21,85),
                new Vector2(-12,112),new Vector2(18,139),new Vector2(-21,164),new Vector2(17,191),new Vector2(-16,222),
                new Vector2(-28,24),new Vector2(-31,36),new Vector2(30,37),new Vector2(34,52),
                new Vector2(-28,74),new Vector2(-36,87),new Vector2(34,83),new Vector2(38,99),
                new Vector2(-30,117),new Vector2(-37,131),new Vector2(31,127),new Vector2(37,146),
                new Vector2(-34,166),new Vector2(-39,181),new Vector2(35,180),new Vector2(39,195),
                new Vector2(-31,213),new Vector2(-39,231),new Vector2(29,218),new Vector2(36,234)
            };
            for(int i=0;i<locations.Length;i++)
            {
                var p=locations[i]; bool hero=i<9;
                // Low wide canopies frame the fixed third-person camera; distant trees can be taller.
                float xz=hero ? 2.25f+(i%3)*.2f : 1.5f+(i%4)*.15f;
                float y=hero ? 1.45f+(i%3)*.3f : 1.65f+(i%4)*.2f;
                if(zone.index==1) {xz*=.9f; y*=1.2f;}
                if(zone.index>=4) {xz*=1.2f; y*=1.25f;}
                // Trunk footprint, rather than entire canopy radius, defines a collision reservation.
                if (Distance(p,zone.path)<6.5f || zone.branches.Any(b=>Distance(p,b.points)<4.3f)) p.x += Mathf.Sign(p.x)*7;
                SpatialTreeInstance(zone,group,assets[(i*5+zone.index)%assets.Length],"Grove " + (i/4+1) + " tree " + i,p,new Vector3(xz,y,xz*(.86f+(i%3)*.07f)),i*47+zone.index*23);
            }
            foreach(var p in new[]{new Vector2(-44,20),new Vector2(49,62),new Vector2(-49,111),new Vector2(47,165),new Vector2(-47,215)})
                SpatialTreeInstance(zone,group,assets[zone.index%assets.Length],"Terraced skyline",p,new Vector3(1.3f,1.6f,1.3f),p.y*3);
        }

        [MenuItem("Tools/World Route/Spatial Rework/3 - Recompose Other Biomes")]
        public static void RecomposeOtherBiomes()
        {
            var scene=RequireScene(); ReadSpawnReservations(); var world=GameObject.Find(WorldName).transform;
            foreach(var zone in ReadPlan().zones.Skip(1))
            {
                if(ZoneRoot(world,zone).Find("Spatial_Rework")) continue;
                var spatial=BeginSpatialZone(zone); OtherLandform(zone,spatial.Find("Landform"));
                Physics.SyncTransforms(); RefreshSpatialGround(); OtherCanopies(zone,spatial); Understory(zone,spatial);
                SpatialTrail(zone,Group(spatial,"Walking_Trail")); TrailVignettes(zone,spatial);
                NearTrailBanks(zone,spatial);
            }
            Physics.SyncTransforms(); EditorSceneManager.MarkSceneDirty(scene);
        }

        [MenuItem("Tools/World Route/Spatial Rework/Regional Focal Forms")]
        public static void RegionalFocalForms()
        {
            RequireScene();ReadSpawnReservations();var world=GameObject.Find(WorldName).transform;var zones=ReadPlan().zones;
            foreach(var zone in zones)
            {
                var spatial=ZoneRoot(world,zone).Find("Spatial_Rework");
                if(spatial.Find("Regional_Focal_Forms"))throw new InvalidOperationException("Regional forms already authored.");
                var g=Group(spatial,"Regional_Focal_Forms");var terrain=spatial.Find("Landform");
                if(zone.index==0)
                {
                    Mass(zone,terrain,"Grove island earth","Earth03",new Vector3(-25,1.2f,96),new Vector3(16,2.4f,20));
                    Mass(zone,terrain,"Grove island moss","Canopy02",new Vector3(-25,2.52f,96),new Vector3(16,.24f,20));
                    Ramp(zone,terrain,"Grove island access",new Vector3(-8,.02f,96),new Vector3(-17,2.64f,96),10,"Canopy02");
                    PoseRamp(zone,terrain.Find("Grove terrace approach"),new Vector3(25,.03f,150),new Vector3(31.95f,3.24f,156.2f),8);
                    Physics.SyncTransforms();RefreshSpatialGround();
                    SpatialTreeInstance(zone,spatial.Find("Canopy_Groups"),"Tree_Forest_06_","Raised grove centerpiece",new Vector2(-25,95),new Vector3(2.5f,1.55f,2.5f),23);
                }
                else if(zone.index==1)
                {
                    Mass(zone,g,"Spring water surface","Water02",new Vector3(28,.021f,151),new Vector3(10,.035f,17),false,12);
                    Mass(zone,g,"Spring water inlet","Water03",new Vector3(31,.023f,161),new Vector3(6,.035f,9),false,-9);
                    Grounded(zone,g,CategoryAssets(zone,"Rocks")[3],"Spring split boulder",new Vector2(35,157),new Vector3(2.4f,2.1f,2.3f),17,true);
                }
                else if(zone.index==2)
                {
                    foreach(var p in new[]{new Vector2(-23,54),new Vector2(28,102),new Vector2(-26,176),new Vector2(21,218)})
                    {
                        float y=SpatialSurface(World(zone,new[]{p.x,p.y}));
                        Mass(zone,g,"Copper leaf bank","Amber02",new Vector3(p.x,y+.026f,p.y),new Vector3(11,.045f,15),false,17);
                        Mass(zone,g,"Gold leaf edge","Amber03",new Vector3(p.x+3,y+.03f,p.y-4),new Vector3(8,.045f,9),false,-13);
                    }
                }
                else if(zone.index==3)
                {
                    foreach(var p in new[]{new Vector2(-28,106),new Vector2(27,191)})
                    {
                        Grounded(zone,g,CategoryAssets(zone,"Rocks")[1],"Ice fang cluster",p,new Vector3(2.2f,2.7f,2.1f),p.y,true);
                        Mass(zone,terrain,"Snow drift shoulder","Snow02",new Vector3(p.x,1,p.y+6),new Vector3(13,2,12));
                        Mass(zone,terrain,"Snow drift crest","Snow01",new Vector3(p.x+2,2.3f,p.y+8),new Vector3(9,.6f,8),false,8);
                    }
                }
                else if(zone.index==4)
                {
                    Grounded(zone,g,CategoryAssets(zone,"NaturalProps")[2],"Giant exposed root shelter",new Vector2(-24,174),new Vector3(2.5f,2.3f,2.6f),108,true);
                    Grounded(zone,g,CategoryAssets(zone,"Rocks")[5],"Broken grave monolith",new Vector2(24,216),new Vector3(2.4f,3,2.3f),22,true);
                }
                else
                {
                    for(int i=0;i<3;i++)
                    {
                        float x=-24-i*8,z=215+i*7,h=i==1?26:i==0?18:12;
                        Mass(zone,terrain,"Caldera crown column "+i,i==1?"Basalt03":"Basalt02",new Vector3(x,h*.5f,z),new Vector3(6,h,7));
                        Mass(zone,g,"Caldera hot fracture "+i,"Lava02",new Vector3(x+.8f,h*.5f,z-3.54f),new Vector3(.7f,h*.8f,.08f),false);
                        Mass(zone,g,"Lava seep basin "+i,"Lava01",new Vector3(x+2,.025f,z-8),new Vector3(7,.04f,10),false,13-i*11);
                    }
                }
            }
            Physics.SyncTransforms();RefreshSpatialGround();EditorSceneManager.MarkSceneDirty(RequireScene());
        }
    }
}
