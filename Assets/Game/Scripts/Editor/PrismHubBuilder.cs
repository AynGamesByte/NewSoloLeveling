using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    // A separate editor-only art experiment. No runtime construction or gameplay code.
    public static partial class PrismHubBuilder
    {
        const string Root="Assets/Prefabs/Hub/PrismCarnival";
        const string ScenePath="Assets/Game/Scenes/PrismSimulatorHub.unity";
        const string Review="Captures/PrismSimulatorHub";
        static Scene workshop;
        static Material surface;
        static Font font;
        static Material fontMaterial;
        static Mesh unitCube;
        static readonly Dictionary<string,Mesh> meshes=new Dictionary<string,Mesh>();
        static readonly string[] Names={"Lime","Leaf","Emerald","Teal","Cyan","Sky","Blue","Indigo","Violet","Purple","Magenta","Pink","Rose","Red","Orange","Gold","Yellow","White","Ice","Ink","Slate","Stone","Tan","Clay","Brown","Wood","DarkGreen","DarkBlue","Coral","Mint","Lavender","Lilac"};
        static readonly string[] Hex={"A5FF16","54E52A","04BE62","04D5A6","00DEFF","31A7FF","2060F8","4335E1","7523FF","A52DFF","ED12EE","FF5CBF","FF276A","FF3440","FF821F","FFC31C","FFF229","FCFDFF","B7FFFF","191234","413D73","9C9CC1","FFD390","E45F51","9B472F","C57B30","196A43","0F2F80","FFAA7B","65FFCB","B29BFF","DCB7FF"};

        static Color ColorOf(string name)
        {
            int i=Array.IndexOf(Names,name);if(i<0)throw new ArgumentException("Unknown Prism swatch: "+name);
            ColorUtility.TryParseHtmlString("#"+Hex[i],out var c);return c;
        }
        static void Folder(string path)
        {
            if(AssetDatabase.IsValidFolder(path))return;
            var parent=path.Substring(0,path.LastIndexOf('/'));Folder(parent);AssetDatabase.CreateFolder(parent,Path.GetFileName(path));
        }
        static Transform G(Transform p,string name)
        {
            var go=new GameObject(name){layer=10};if(p)go.transform.SetParent(p,false);else if(workshop.IsValid())SceneManager.MoveGameObjectToScene(go,workshop);
            GameObjectUtility.SetStaticEditorFlags(go,StaticEditorFlags.BatchingStatic);return go.transform;
        }
        static Transform Anchor(Transform p,string name,Vector3 at)
        {
            var t=G(p,name);t.localPosition=at;GameObjectUtility.SetStaticEditorFlags(t.gameObject,0);return t;
        }

        static void PreparePalette()
        {
            Folder(Root+"/Meshes");Folder(Root+"/Materials");Folder(Root+"/Animations");
            string atlasPath=Root+"/Materials/PrismPalette.png";
            if(!File.Exists(atlasPath))
            {
                var t=new Texture2D(128,64,TextureFormat.RGBA32,false);
                for(int y=0;y<64;y++)for(int x=0;x<128;x++)t.SetPixel(x,y,ColorOf(Names[(y/16)*8+x/16]));
                File.WriteAllBytes(atlasPath,t.EncodeToPNG());Object.DestroyImmediate(t);AssetDatabase.ImportAsset(atlasPath);
                var importer=(TextureImporter)AssetImporter.GetAtPath(atlasPath);importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.wrapMode=TextureWrapMode.Clamp;importer.SaveAndReimport();
            }
            string studPath=Root+"/Materials/SquareStudTile.png";
            if(!File.Exists(studPath))
            {
                var t=new Texture2D(64,64,TextureFormat.RGBA32,true);
                for(int y=0;y<64;y++)for(int x=0;x<64;x++)
                {
                    float shade=.58f;
                    if(x>=10&&x<=53&&y>=10&&y<=53){shade=.85f;if(y>=49||x<=13)shade=1;if(y<=13||x>=49)shade=.35f;}
                    if(x>=13&&x<=50&&y>=5&&y<=9)shade=.23f;
                    t.SetPixel(x,y,new Color(shade,shade,shade,1));
                }
                t.Apply(true);File.WriteAllBytes(studPath,t.EncodeToPNG());Object.DestroyImmediate(t);AssetDatabase.ImportAsset(studPath);
                var importer=(TextureImporter)AssetImporter.GetAtPath(studPath);importer.mipmapEnabled=true;importer.filterMode=FilterMode.Trilinear;importer.anisoLevel=2;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.wrapMode=TextureWrapMode.Repeat;importer.SaveAndReimport();
            }
            string matPath=Root+"/Materials/PrismStuds.mat";surface=AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if(!surface)
            {
                var shader=Shader.Find("SoloLeveling/PrismHub/Studs And Energy");if(!shader)throw new InvalidOperationException("Import PrismStuds shader first.");
                surface=new Material(shader){name="PrismStuds",enableInstancing=true};surface.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(atlasPath));surface.SetTexture("_StudTex",AssetDatabase.LoadAssetAtPath<Texture2D>(studPath));AssetDatabase.CreateAsset(surface,matPath);
            }
            unitCube=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Base/BiomePalette/Cream02.prefab").GetComponent<MeshFilter>().sharedMesh;
            // Existing static font and depth-tested material are used read-only.
            font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Prefabs/Hub/StarlightGarden/Fonts/HubSigns_RobotoMedium.ttf");
            fontMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Prefabs/Hub/StarlightGarden/Fonts/HubSigns_Depth.mat");
            if(!font||!fontMaterial)throw new InvalidOperationException("Existing world sign font is missing.");
        }

        static Mesh CubeMesh(string color,float energy=0,bool studs=true)
        {
            string key=color+"_"+energy.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture)+(studs?"_Stud":"_Smooth");
            if(meshes.TryGetValue(key,out var cached))return cached;
            string path=Root+"/Meshes/Cube_"+key+".asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(!mesh)
            {
                int index=Array.IndexOf(Names,color);if(index<0)throw new ArgumentException(color);
                mesh=Object.Instantiate(unitCube);mesh.name="Prism_"+key;
                mesh.uv=Enumerable.Repeat(new Vector2((index%8+.5f)/8f,(index/8+.5f)/4f),mesh.vertexCount).ToArray();
                mesh.uv2=Enumerable.Repeat(new Vector2(energy,studs?1:0),mesh.vertexCount).ToArray();AssetDatabase.CreateAsset(mesh,path);
            }
            meshes[key]=mesh;return mesh;
        }
        static GameObject B(Transform p,string name,string color,Vector3 at,Vector3 size,Vector3 rotation=default,bool solid=false)
        {
            var t=G(p,name);t.localPosition=at;t.localRotation=Quaternion.Euler(rotation);t.localScale=size;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=CubeMesh(color);
            var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=surface;r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
            if(solid)t.gameObject.AddComponent<BoxCollider>();return t.gameObject;
        }
        static GameObject Glow(Transform p,string name,string color,Vector3 at,Vector3 size,Vector3 rotation=default,float power=1.5f)
        {
            var go=B(p,name,color,at,size,rotation);go.GetComponent<MeshFilter>().sharedMesh=CubeMesh(color,power,false);go.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;return go;
        }
        static void Ray(Transform p,string name,string color,Vector3 a,Vector3 b,float width=.15f)
        {
            var go=B(p,name,color,(a+b)/2,new Vector3(width,Vector3.Distance(a,b),width));go.transform.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
        }
        static GameObject Label(Transform p,string name,string text,Vector3 at,float size=.6f,string color="White",float yaw=0)
        {
            var t=G(p,name);t.localPosition=at;t.localRotation=Quaternion.Euler(0,yaw,0);
            var face=t.gameObject.AddComponent<TextMesh>();ConfigureText(face,text,size,ColorOf(color));
            var shadow=G(t,"Ink shadow");shadow.localPosition=new Vector3(.025f,-.025f,.025f);ConfigureText(shadow.gameObject.AddComponent<TextMesh>(),text,size,ColorOf("Ink"));
            return t.gameObject;
        }
        static void ConfigureText(TextMesh tm,string text,float size,Color color)
        {
            tm.font=font;tm.fontSize=0;tm.text=text;tm.characterSize=size/9.6f;tm.anchor=TextAnchor.MiddleCenter;tm.alignment=TextAlignment.Center;tm.color=color;
            var r=tm.GetComponent<MeshRenderer>();r.sharedMaterial=fontMaterial;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
        }

        static void Spark(Transform p,string name,string color,Vector3 at,float radius=1,int budget=16)
        {
            var t=G(p,name);t.localPosition=at;GameObjectUtility.SetStaticEditorFlags(t.gameObject,0);
            var ps=t.gameObject.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;main.duration=3;main.loop=true;main.prewarm=true;main.playOnAwake=true;main.maxParticles=budget;
            main.startLifetime=new ParticleSystem.MinMaxCurve(1.1f,2.1f);main.startSpeed=new ParticleSystem.MinMaxCurve(.14f,.45f);main.startSize=new ParticleSystem.MinMaxCurve(.07f,.18f);main.gravityModifier=-.025f;main.simulationSpace=ParticleSystemSimulationSpace.Local;main.cullingMode=ParticleSystemCullingMode.Pause;
            var emission=ps.emission;emission.rateOverTime=budget/2.2f;
            var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=radius;shape.scale=new Vector3(1,.4f,1);
            var sol=ps.sizeOverLifetime;sol.enabled=true;sol.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.15f),new Keyframe(.18f,1),new Keyframe(.7f,.7f),new Keyframe(1,0)));
            var r=t.GetComponent<ParticleSystemRenderer>();r.renderMode=ParticleSystemRenderMode.Mesh;r.mesh=CubeMesh(color,1.2f,false);r.sharedMaterial=surface;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
        }

        static void Idle(Transform root,string key,float seconds=10,float bob=.15f)
        {
            string path=Root+"/Animations/"+key+".anim";var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if(!clip)
            {
                clip=new AnimationClip{name=key,legacy=true,wrapMode=WrapMode.Loop};
                clip.SetCurve("",typeof(Transform),"localEulerAnglesRaw.y",AnimationCurve.Linear(0,0,seconds,360));
                clip.SetCurve("",typeof(Transform),"localPosition.y",new AnimationCurve(new Keyframe(0,0),new Keyframe(seconds*.25f,bob),new Keyframe(seconds*.5f,0),new Keyframe(seconds*.75f,-bob),new Keyframe(seconds,0)));
                AssetDatabase.CreateAsset(clip,path);
            }
            var a=root.gameObject.AddComponent<Animation>();a.AddClip(clip,key);a.clip=clip;a.playAutomatically=true;
        }

        static bool Nested(Transform child,Transform root)
        {
            var nearest=PrefabUtility.GetNearestPrefabInstanceRoot(child.gameObject);
            return nearest&&nearest!=root.gameObject&&PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(nearest).StartsWith(Root+"/");
        }
        static void Bake(Transform root,string name)
        {
            var previous=root.Find("Baked_Geometry");if(previous)Object.DestroyImmediate(previous.gameObject);
            foreach(var seal in root.GetComponentsInChildren<Transform>(true).Where(t=>t!=root&&t.name=="Closed_Seal").ToArray())Bake(seal,name+"_Seal");
            var filters=root.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.sharedMesh&&f.GetComponent<MeshRenderer>()
                &&!f.GetComponentsInParent<Transform>(true).Any(t=>t.name=="Baked_Geometry"||t.name=="Baked_Signs"||(t!=root&&t.name=="Closed_Seal"))&&!Nested(f.transform,root)).ToArray();
            var baked=G(root,"Baked_Geometry");int i=0;
            foreach(var group in filters.GroupBy(f=>f.GetComponent<MeshRenderer>().shadowCastingMode))
            {
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Root+"/Meshes/"+name+"_Baked"+i+".asset");
                if(!mesh){mesh=new Mesh{name=name+"_Baked"+i};AssetDatabase.CreateAsset(mesh,Root+"/Meshes/"+name+"_Baked"+i+".asset");}
                mesh.Clear();mesh.indexFormat=IndexFormat.UInt32;mesh.CombineMeshes(group.Select(f=>new CombineInstance{mesh=f.sharedMesh,transform=root.worldToLocalMatrix*f.transform.localToWorldMatrix}).ToArray(),true,true);mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
                var t=G(baked,"Surface "+i++);t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=surface;r.shadowCastingMode=group.Key;r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
                foreach(var f in group)f.GetComponent<MeshRenderer>().enabled=false;
            }
            BakeSigns(root,name);
            if(root.GetComponent<Animation>())foreach(var t in root.GetComponentsInChildren<Transform>(true))GameObjectUtility.SetStaticEditorFlags(t.gameObject,0);
        }
        static void Save(Transform root,string name)
        {
            Bake(root,name);PrefabUtility.SaveAsPrefabAsset(root.gameObject,Root+"/"+name+".prefab");Object.DestroyImmediate(root.gameObject);
        }
        static Transform Place(Transform p,string name,Vector3 at,float yaw=0,float scale=1)
        {
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/"+name+".prefab");if(!asset)throw new InvalidOperationException(name+" has not been authored");
            var go=(GameObject)PrefabUtility.InstantiatePrefab(asset,p);go.transform.localPosition=at;go.transform.localRotation=Quaternion.Euler(0,yaw,0);go.transform.localScale=Vector3.one*scale;PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);return go.transform;
        }

        [MenuItem("Tools/Prism Simulator Hub/Rebake Selected Editable Cubes")]
        public static void RebakeSelected()
        {
            PreparePalette();string path=Selection.activeGameObject?AssetDatabase.GetAssetPath(Selection.activeGameObject):"";
            if(!path.StartsWith(Root+"/")||!path.EndsWith(".prefab"))throw new InvalidOperationException("Select a PrismCarnival prefab asset.");
            var go=PrefabUtility.LoadPrefabContents(path);try{Bake(go.transform,Path.GetFileNameWithoutExtension(path));PrefabUtility.SaveAsPrefabAsset(go,path);}finally{PrefabUtility.UnloadPrefabContents(go);}AssetDatabase.SaveAssets();
        }
    }
}
