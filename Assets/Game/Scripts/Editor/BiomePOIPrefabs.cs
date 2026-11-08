using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SoloLeveling.Combat.Editor
{
    public static partial class BiomeRouteSceneBuilder
    {
        const string PoiReview="Captures/BiomePOI";
        [Serializable] class PoiBook { public PoiRecipe[] assets; }
        [Serializable] class PoiRecipe { public string name,biome,category; public PoiPart[] parts; }
        [Serializable] class PoiPart { public string name,color;public float[] p,s,r;public bool collider; }
        static string PoiAsset(string biome,string name){return Library+"/"+biome+"/POI/"+name+".prefab";}
        static void PoiGuard()
        {
            RequireScene();if(!File.Exists(PoiReview+"/Backup.txt")||!File.ReadAllText(PoiReview+"/Backup.txt").Contains("CRC verified"))throw new InvalidOperationException("Verified POI backup required.");
        }
        static void PoiFolder(string path)
        {
            var bits=path.Split('/');string current=bits[0];
            foreach(string bit in bits.Skip(1)){if(!AssetDatabase.IsValidFolder(current+"/"+bit))AssetDatabase.CreateFolder(current,bit);current+="/"+bit;}
        }
        static Vector3 PoiV(float[] p){return new Vector3(p[0],p[1],p[2]);}
        static void PoiPrefab(string biome,string name,Action<Transform> build)
        {
            string path=PoiAsset(biome,name);if(AssetDatabase.LoadAssetAtPath<GameObject>(path))return;
            PoiFolder(Path.GetDirectoryName(path).Replace('\\','/'));
            var scene=EditorSceneManager.NewPreviewScene();var go=new GameObject(name){layer=10};SceneManager.MoveGameObjectToScene(go,scene);
            try{build(go.transform);PrefabUtility.SaveAsPrefabAsset(go,path);}finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        static void PoiVariant(string source,string biome,string name,Func<MeshFilter,string> color,Action<Transform> extra=null)
        {
            string path=PoiAsset(biome,name);if(AssetDatabase.LoadAssetAtPath<GameObject>(path))return;
            PoiFolder(Path.GetDirectoryName(path).Replace('\\','/'));var scene=EditorSceneManager.NewPreviewScene();var go=(GameObject)PrefabUtility.InstantiatePrefab(Get(source),scene);
            try
            {
                go.name=name;go.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
                foreach(var f in go.GetComponentsInChildren<MeshFilter>()){string c=color(f);if(!string.IsNullOrEmpty(c))SetColor(f,c);}
                if(extra!=null)extra(go.transform);PrefabUtility.SaveAsPrefabAsset(go,path);
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        static void PoiCube(Transform t,string name,string color,float x,float y,float z,float sx,float sy,float sz,float yaw=0,bool solid=false)
        {
            Cube(t,name,color,new Vector3(x,y,z),new Vector3(sx,sy,sz),solid,yaw);
        }

        public static void BuildPOIPrefabs()
        {
            PoiGuard();
            foreach(string file in new[]{"CubePOIWoodworkRecipes.json","CubePOIStoneIceRecipes.json"})
            {
                var book=Newtonsoft.Json.JsonConvert.DeserializeObject<PoiBook>(File.ReadAllText("Assets/Game/Scripts/Editor/"+file));
                foreach(var recipe in book.assets)
                    PoiPrefab(recipe.biome,recipe.name,root=>{
                        foreach(var p in recipe.parts)
                        {
                            var cube=Cube(root,p.name,p.color,PoiV(p.p),PoiV(p.s),p.collider);cube.transform.rotation=Quaternion.Euler(PoiV(p.r));PrefabUtility.RecordPrefabInstancePropertyModifications(cube.transform);
                        }
                    });
            }
            PoiPrefab("Forest","POI_Forest_LakeBasin",t=>{
                PoiCube(t,"Deep central water","Water01",-2,.025f,0,20,.045f,24);
                PoiCube(t,"Sunlit shallows","Water02",3,.04f,1,18,.04f,25);
                PoiCube(t,"Outlet shallows","Water02",10,.04f,7,8,.04f,12);
                PoiCube(t,"North pool shoulder","Water02",-4,.035f,-11,16,.04f,8);
                PoiCube(t,"Reflection band","Water03",-2,.065f,2,1.2f,.012f,15,12);
                PoiCube(t,"Reflection band small","Water03",4,.065f,-4,.7f,.012f,8,12);
                float[][] banks={new[]{-13f,0,4f,27f},new[]{-8f,-15f,14f,4f},new[]{7f,-13f,12f,4f},new[]{-7f,14f,15f,4f},new[]{8f,15f,9f,4f}};
                foreach(var b in banks){PoiCube(t,"Earth shore","Clay02",b[0],.11f,b[1],b[2],.26f,b[3]);PoiCube(t,"Aligned grassy shore","Canopy02",b[0],.28f,b[1],b[2]*1.04f,.09f,b[3]*1.04f);}
                PoiCube(t,"Low shore rock","Stone03",-9,.38f,11,3,.75f,3.4f);
                PoiCube(t,"Low shore rock","Stone04",7,.26f,-11,2,.52f,3);
            });
            PoiPrefab("Forest","POI_Forest_WaterfallCurtain",t=>{
                PoiCube(t,"Broad blue curtain","Water02",0,11,0,7,22,.4f);
                PoiCube(t,"Dark water side","Water01",-3,11,.04f,.8f,22,.5f);
                foreach(float x in new[]{-1.8f,.4f,2.5f})PoiCube(t,"Bright falling water","Water03",x,11.1f,-.24f,.48f,21.7f,.1f);
                PoiCube(t,"Rock lip","Clay03",0,22.15f,.2f,9,.5f,2.5f);
                foreach(float side in new[]{-1f,1f})
                {
                    PoiCube(t,"Waterfall rock frame","Clay01",side*4.1f,7.2f,.45f,1.8f,14.4f,2.1f);
                    PoiCube(t,"Stratified ledge","Clay03",side*4.1f,13.7f,-.2f,2.1f,.7f,2.7f);
                    PoiCube(t,"Foam pool edge","Cream03",side*2,.13f,-1.1f,3,.22f,3.8f);
                    PoiCube(t,"Foam spray","Water03",side*3.2f,.42f,-.7f,1.3f,.8f,1.4f);
                }
                PoiCube(t,"Impact pool","Water03",0,.07f,-2.5f,7.5f,.1f,5);
            });
            PoiPrefab("Universal","POI_Universal_WaterChannel",t=>{
                PoiCube(t,"Flow","Water02",0,.04f,0,1,.045f,1.03f);
                PoiCube(t,"Deep channel","Water01",-.2f,.066f,0,.26f,.01f,.94f);
                PoiCube(t,"Small reflection","Water03",.23f,.07f,-.1f,.035f,.01f,.42f);
                foreach(float side in new[]{-1f,1f}){PoiCube(t,"Earth bank","Clay02",side*.62f,.075f,0,.24f,.16f,1.02f);PoiCube(t,"Aligned bank cap","Canopy02",side*.62f,.17f,0,.26f,.045f,1.04f);}
            });
            PoiVariant(Library+"/Universal/Props/Prop_Universal_01_WoodBridge.prefab","Forest","POI_Forest_BroadTimberBridge",f=>null,t=>{
                for(int i=0;i<12;i++)PoiCube(t,"Deck plank joint","Bark01",0,.287f,-3.72f+i*.67f,3.54f,.014f,.025f);
            });
            PoiPrefab("Universal","POI_Universal_WornPath",t=>{
                PoiCube(t,"Worn ground","Earth03",0,.032f,0,1,.025f,1);
                PoiCube(t,"Pale paving","Cream01",-.21f,.049f,-.12f,.24f,.012f,.34f);
                PoiCube(t,"Pale paving","Cream01",.22f,.049f,.22f,.2f,.012f,.29f);
            });
            PoiVariant(PoiAsset("Universal","POI_Universal_WornPath"),"Dead","POI_Dead_CemeteryPath",f=>f.name.StartsWith("Worn")?"AshStone02":"AshStone03");
            PoiPrefab("Winter","POI_Winter_OpenIceField",t=>{
                PoiCube(t,"Broad frozen sheet","Ice02",0,.028f,0,54,.04f,42);
                PoiCube(t,"Luminous ice core","Ice03",-2,.052f,1,38,.012f,29);
                PoiCube(t,"Blue translucent impression","Ice02",8,.061f,-4,24,.01f,23);
                float[][] banks={new[]{-29f,-3f,5f,42f},new[]{29f,6f,4f,34f},new[]{-11f,-23f,34f,5f},new[]{15f,-22f,17f,4f},new[]{-14f,23f,29f,5f},new[]{15f,22f,20f,4f}};
                foreach(var b in banks){PoiCube(t,"Packed snow bank","Snow01",b[0],.14f,b[1],b[2],.3f,b[3]);PoiCube(t,"Snow crust","Snow02",b[0],.32f,b[1],b[2]*1.03f,.08f,b[3]*1.03f);}
                float[][] lines={new[]{-19f,-12f,12f,23f},new[]{-13f,-4f,9f,-21f},new[]{-14f,3f,8f,13f},new[]{-10f,10f,10f,-30f},new[]{16f,-11f,11f,-34f},new[]{10f,-2f,10f,18f},new[]{12f,7f,9f,-17f},new[]{19f,14f,8f,28f}};
                foreach(var l in lines){PoiCube(t,"Deep ice crack","Water02",l[0],.077f,l[1],.19f,.012f,l[2],l[3]);PoiCube(t,"Frosted crack edge","Snow01",l[0]+.22f,.079f,l[1],.06f,.012f,l[2]*.8f,l[3]);}
            });
            PoiVariant(PoiAsset("Forest","POI_Forest_LakeBasin"),"Volcanic","POI_Volcanic_LavaBasin",f=>{
                string c=MeshColor(f);return c.StartsWith("Water")?(c=="Water01"?"Lava01":c=="Water02"?"Lava02":"Lava03"):c.StartsWith("Canopy")?"Basalt03":c.StartsWith("Cream")?"Lava03":"Basalt02";
            });
            PoiVariant(PoiAsset("Universal","POI_Universal_WaterChannel"),"Volcanic","POI_Volcanic_LavaChannel",f=>{
                string c=MeshColor(f);return c.StartsWith("Water")?(c=="Water01"?"Lava01":c=="Water02"?"Lava02":"Lava03"):c.StartsWith("Canopy")?"Basalt03":"Basalt01";
            });
            PoiVariant(PoiAsset("Forest","POI_Forest_WaterfallCurtain"),"Volcanic","POI_Volcanic_LavaCurtain",f=>{
                string c=MeshColor(f);return c.StartsWith("Water")?(c=="Water01"?"Lava01":c=="Water02"?"Lava02":"Lava03"):c.StartsWith("Cream")?"Lava03":"Basalt02";
            });
            PoiPrefab("Volcanic","POI_Volcanic_HeatFracture",t=>{
                PoiCube(t,"Charred fissure edge","Basalt01",0,.02f,0,1.8f,.025f,11);
                PoiCube(t,"Hot fissure","Lava01",0,.04f,0,.65f,.015f,10.6f);
                PoiCube(t,"Hot branching fissure","Lava02",1.05f,.045f,2,.24f,.012f,4,38);
                PoiCube(t,"Glowing core","Lava03",0,.052f,-1,.18f,.01f,6);
            });
            AssetDatabase.SaveAssets();Prefabs.Clear();BoundsCache.Clear();
            Debug.Log("POI model library built from nested palette cube prefabs and existing shared meshes/material.");
        }
    }
}
