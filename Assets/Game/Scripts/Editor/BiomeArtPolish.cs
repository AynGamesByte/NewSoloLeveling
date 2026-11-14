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
        const string ArtReview = "Captures/ArtPolish";
        struct Swatch
        {
            public string name, hex; public int x, y;
            public Swatch(string name,int x,int y,string hex){this.name=name;this.x=x;this.y=y;this.hex=hex;}
        }
        // Pixel centers in the existing shared Imphenzia atlas, not material tint overrides.
        static readonly Swatch[] ArtSwatches = {
            new Swatch("Canopy01",54,85,"3F7137"),new Swatch("Canopy02",54,80,"5CA04D"),
            new Swatch("Canopy03",53,81,"69A04D"),new Swatch("Canopy04",5,75,"8ABC5B"),
            new Swatch("Meadow01",6,78,"79B157"),new Swatch("SummerPath",6,77,"80B759"),
            new Swatch("Clay01",12,62,"906741"),new Swatch("Clay02",37,49,"BF8060"),new Swatch("Clay03",29,48,"DFA770"),
            new Swatch("Bark01",12,70,"705339"),new Swatch("Bark02",18,70,"917555"),new Swatch("Bark03",18,63,"B29056"),
            new Swatch("Pine01",30,36,"3C604E"),new Swatch("Pine02",37,35,"408055"),new Swatch("Pine03",37,34,"509F6A"),
            new Swatch("Pine04",7,42,"789F78"),new Swatch("Pine05",23,41,"9FBF8F"),
            new Swatch("PineGround",30,42,"819F64"),new Swatch("PinePath",31,42,"8B9F78"),
            new Swatch("PineStone01",42,79,"748A79"),new Swatch("PineStone02",24,42,"929F8B"),new Swatch("PineStone03",24,41,"AFBFA7"),
            new Swatch("AshGround",48,18,"8F8B9F"),new Swatch("AshPath",40,17,"AFA7BF"),
            new Swatch("AshWood01",32,19,"787080"),new Swatch("AshWood02",25,71,"ADA39C"),new Swatch("AshWood03",25,69,"C1B6AE"),
            new Swatch("AshStone01",24,27,"707580"),new Swatch("AshStone02",40,18,"928B9F"),new Swatch("AshStone03",24,17,"B7A7BF"),
            new Swatch("AshAccent",16,17,"BBA7BF"),new Swatch("AshMoss",42,74,"98A89C")
        };

        static void ArtBackupGuard()
        {
            RequireScene();
            if(!File.Exists(ArtReview+"/Backup.txt")||!File.ReadAllText(ArtReview+"/Backup.txt").Contains("CRC verified"))
                throw new InvalidOperationException("Scene and asset archive backup required before art polish.");
        }

        public static void RecordArtBaseline()
        {
            ArtBackupGuard();
            if(File.Exists(ArtReview+"/GameplayBefore.json"))throw new InvalidOperationException("Baseline already recorded.");
            File.WriteAllText(ArtReview+"/GameplayBefore.json",GameplaySnapshot());
            var prefabs=AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Prefabs/Nature"}).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p=>p);
            File.WriteAllLines(ArtReview+"/PrefabGuidsBefore.txt",prefabs.Select(p=>AssetDatabase.AssetPathToGUID(p)+" "+p));
            CaptureArtStage("Before");
        }

        static void SetArtSwatches()
        {
            var paletteText=new StringBuilder("Name,LegacyRGB,SharedUVX,SharedUVY\n");
            foreach(var swatch in ArtSwatches)
            {
                PalettePixel(swatch.name,swatch.x,swatch.y);
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Palette+"/Meshes/"+swatch.name+".asset");
                var uv=WorldPaletteMigration.ResolveUV("World",swatch.name,new Vector2((swatch.x+.5f)/128,1-(swatch.y+.5f)/128));
                mesh.uv=Enumerable.Repeat(uv,mesh.vertexCount).ToArray();
                EditorUtility.SetDirty(mesh);AssetDatabase.SaveAssetIfDirty(mesh);
                paletteText.AppendLine(swatch.name+",#"+swatch.hex+","+uv.x.ToString(System.Globalization.CultureInfo.InvariantCulture)+","+uv.y.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            File.WriteAllText(ArtReview+"/Palette.csv",paletteText.ToString());
        }

        static string MeshColor(MeshFilter f)
        {
            if(!f.sharedMesh)return "";
            string path=AssetDatabase.GetAssetPath(f.sharedMesh);
            return string.IsNullOrEmpty(path)?f.sharedMesh.name:Path.GetFileNameWithoutExtension(path);
        }
        static int ColorTone(string color,string prefix)
        {
            int n;return color.StartsWith(prefix,StringComparison.Ordinal)&&int.TryParse(color.Substring(prefix.Length),out n)?n:0;
        }
        static string Tone3(string family,int n){return family+Mathf.Clamp((n+1)/2,1,3).ToString("00");}

        static string ArtColor(string biome,string color)
        {
            int green=ColorTone(color,"Green"),brown=ColorTone(color,"Brown"),stone=ColorTone(color,"Stone"),earth=ColorTone(color,"Earth"),moss=ColorTone(color,"Moss");
            if(biome=="Forest")
            {
                if(green>0)return "Canopy"+Mathf.Clamp(green,1,4).ToString("00");
                if(brown>0)return Tone3("Bark",brown);
                if(earth>0)return "Clay"+Mathf.Clamp(earth,1,3).ToString("00");
                if(moss>0)return "Canopy"+Mathf.Clamp(moss+1,1,4).ToString("00");
            }
            if(biome=="Conifer")
            {
                int fir=ColorTone(color,"Fir"),canopy=ColorTone(color,"Canopy");
                if(fir>0)return "Pine"+Mathf.Clamp(fir,1,5).ToString("00");
                if(green>0||canopy>0)return "Pine"+Mathf.Clamp(Mathf.Max(green,canopy),2,5).ToString("00");
                if(brown>0)return Tone3("Bark",brown);
                if(stone>0)return Tone3("PineStone",stone);
                if(earth>0)return "PineStone"+Mathf.Clamp(earth,1,3).ToString("00");
                if(moss>0)return moss==1?"Pine02":moss==2?"PineGround":"Pine05";
            }
            if(biome=="Dead")
            {
                if(brown>0)return Tone3("AshWood",brown);
                if(stone>0)return Tone3("AshStone",stone);
                if(earth>0)return "AshStone"+Mathf.Clamp(earth,1,3).ToString("00");
                if(moss>0)return "AshMoss";
                if(color.StartsWith("Purple"))return "AshAccent";
                if(color=="Cream01")return "AshWood03";
            }
            return color;
        }

        static int RecolorFilters(GameObject root,string biome)
        {
            int changed=0;
            foreach(var f in root.GetComponentsInChildren<MeshFilter>(true))
            {
                string source=MeshColor(f),color=ArtColor(biome,source);
                if(color==source||string.IsNullOrEmpty(source))continue;
                SetColor(f,color);changed++;
            }
            return changed;
        }

        [MenuItem("Tools/World Route/Art Polish/Apply Biome Palette")]
        public static void ApplyArtPalette()
        {
            ArtBackupGuard();SetArtSwatches();int assets=0,filters=0;
            foreach(string biome in new[]{"Forest","Conifer","Dead"})
                foreach(string path in AssetDatabase.FindAssets("t:Prefab",new[]{Library+"/"+biome}).Select(AssetDatabase.GUIDToAssetPath))
                {
                    var prefab=PrefabUtility.LoadPrefabContents(path);
                    try
                    {
                        int changed=RecolorFilters(prefab,biome);
                        if(changed>0){PrefabUtility.SaveAsPrefabAsset(prefab,path);assets++;filters+=changed;}
                    }
                    finally{PrefabUtility.UnloadPrefabContents(prefab);}
                }
            var world=GameObject.Find(WorldName).transform;
            foreach(var zone in ReadPlan().zones.Where(z=>z.index==0||z.index==1||z.index==4))
            {
                var root=ZoneRoot(world,zone);
                // Scene overrides can still refer to the original swatches after prefab propagation.
                foreach(var f in root.GetComponentsInChildren<MeshFilter>())
                {
                    string source=MeshColor(f),color=ArtColor(zone.biome,source);
                    if(color!=source)SetColor(f,color);
                }
                string floor=zone.index==0?"Meadow01":zone.index==1?"PineGround":"AshGround";
                string trail=zone.index==0?"SummerPath":zone.index==1?"PinePath":"AshPath";
                SetColor(root.Find("Terrain").GetComponentInChildren<MeshFilter>(),floor);
                var mesh=root.Find("Spatial_Rework/Authored_Trail_Surface").GetComponent<MeshFilter>().sharedMesh;
                var uv=Get(Palette+"/"+trail+".prefab").GetComponent<MeshFilter>().sharedMesh.uv[0];
                mesh.uv=Enumerable.Repeat(uv,mesh.vertexCount).ToArray();EditorUtility.SetDirty(mesh);AssetDatabase.SaveAssetIfDirty(mesh);
            }
            Physics.SyncTransforms();EditorSceneManager.MarkSceneDirty(RequireScene());
            File.WriteAllText(ArtReview+"/PaletteApply.txt","Prefab assets recolored="+assets+"; prefab mesh assignments="+filters+"\nExisting atlas texture and shared material unchanged.\n");
            Debug.Log("Art palette applied: "+assets+" nature prefabs, "+filters+" cube color assignments.");
        }

        public static void CaptureArtStage(string stage)
        {
            RequireScene();RefreshSpatialGround();string folder=ArtReview+"/"+stage;Directory.CreateDirectory(folder);
            var camera=Object.FindFirstObjectByType<CameraController>().GetComponent<Camera>();var player=Object.FindFirstObjectByType<PlayerController>();var cc=player.GetComponent<CharacterController>();
            var cp=camera.transform.position;var cr=camera.transform.rotation;var pp=player.transform.position;var pr=player.transform.rotation;bool enabled=cc.enabled;
            var rt=RenderTexture.GetTemporary(1440,810,24);var old=camera.targetTexture;var active=RenderTexture.active;var tex=new Texture2D(1440,810,TextureFormat.RGB24,false);
            try
            {
                cc.enabled=false;camera.targetTexture=rt;
                foreach(var zone in ReadPlan().zones)
                    foreach(float z in new[]{24f,70f,145f})
                    {
                        int seg=Array.FindIndex(zone.path,p=>p[1]>z);if(seg<1)seg=1;
                        var a=World(zone,zone.path[seg-1]);var b=World(zone,zone.path[seg]);var forward=(b-a).normalized;
                        var foot=Vector3.Lerp(a,b,(z-zone.path[seg-1][1])/(zone.path[seg][1]-zone.path[seg-1][1]));foot.y=SpatialSurface(foot)+.08f;
                        player.transform.SetPositionAndRotation(foot,Quaternion.LookRotation(forward));camera.transform.SetPositionAndRotation(foot-forward*5.2f+Vector3.up*3.22f,Quaternion.LookRotation(forward)*Quaternion.Euler(19,0,0));
                        camera.Render();camera.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1440,810),0,0);tex.Apply();
                        File.WriteAllBytes(folder+"/"+(zone.index+1).ToString("00")+"_"+zone.biome+"_"+z+".png",tex.EncodeToPNG());
                    }
            }
            finally{cc.enabled=enabled;player.transform.SetPositionAndRotation(pp,pr);camera.transform.SetPositionAndRotation(cp,cr);camera.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);}
        }

        public static void CaptureArtAssets(string stage)
        {
            RequireScene();string folder=ArtReview+"/"+stage;Directory.CreateDirectory(folder);
            var preview=EditorSceneManager.NewPreviewScene();var objects=new List<GameObject>();
            var cameraGo=new GameObject("Asset review camera");SceneManager.MoveGameObjectToScene(cameraGo,preview);var camera=cameraGo.AddComponent<Camera>();camera.cameraType=CameraType.Preview;camera.scene=preview;camera.orthographic=true;camera.orthographicSize=12;camera.farClipPlane=200;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.18f,.23f,.27f);
            var lightGo=new GameObject("Asset review sun");SceneManager.MoveGameObjectToScene(lightGo,preview);var light=lightGo.AddComponent<Light>();light.type=LightType.Directional;light.intensity=2;light.color=new Color(1,.98f,.94f);lightGo.transform.rotation=Quaternion.Euler(48,-35,0);
            var rt=RenderTexture.GetTemporary(1800,1000,24);var active=RenderTexture.active;var tex=new Texture2D(1800,1000,TextureFormat.RGB24,false);bool fog=RenderSettings.fog;
            try
            {
                camera.targetTexture=rt;RenderSettings.fog=false;
                foreach(var zone in ReadPlan().zones)
                {
                    var trees=CategoryAssets(zone,"Trees");var bushes=CategoryAssets(zone,"Bushes");var flowers=CategoryAssets(zone,"Groundcover");var fungi=CategoryAssets(zone,"Mushrooms");
                    for(int i=0;i<6;i++)
                    {
                        var go=(GameObject)PrefabUtility.InstantiatePrefab(Get(trees[i]),preview);go.transform.position=new Vector3((i-2.5f)*7,0,5);go.transform.rotation=Quaternion.Euler(0,18,0);objects.Add(go);
                        string path=i<2?bushes[i]:i<4?flowers[i-2]:fungi[i-4];
                        var prop=(GameObject)PrefabUtility.InstantiatePrefab(Get(path),preview);prop.transform.position=new Vector3((i-2.5f)*7,0,-4);objects.Add(prop);
                    }
                    camera.transform.position=new Vector3(0,24,-42);camera.transform.LookAt(new Vector3(0,3,1));camera.Render();camera.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1800,1000),0,0);tex.Apply();
                    File.WriteAllBytes(folder+"/"+zone.biome+"_Assets.png",tex.EncodeToPNG());
                    foreach(var go in objects)Object.DestroyImmediate(go);objects.Clear();
                }
            }
            finally{RenderSettings.fog=fog;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);EditorSceneManager.ClosePreviewScene(preview);}
        }
    }
}
