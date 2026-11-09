using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static partial class HubSceneBuilder
    {
        [MenuItem("Tools/Starlight Hub/1 - Create Missing Prefab Library")]
        public static void BuildLibrary()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode required.");
            if (AssetDatabase.IsValidFolder(HubRoot) && AssetDatabase.FindAssets("t:Prefab", new[] { HubRoot }).Length > 0)
                throw new InvalidOperationException("Library already exists. Existing authored prefabs will not be overwritten; use individual prefab editing and Rebake Selected.");
            Folder(HubRoot + "/Meshes"); Folder(HubRoot + "/Materials"); Directory.CreateDirectory(Review);
            workshop = EditorSceneManager.NewPreviewScene();
            try
            {
                BuildGardenPrefabs(); BuildMarketPrefabs(); BuildPortalPrefabs(); BuildSanctumPrefabs(); BuildTownDressing();
                AssetDatabase.SaveAssets();
            }
            finally { EditorSceneManager.ClosePreviewScene(workshop); workshop = default; palette.Clear(); glows.Clear(); }
            Debug.Log("Starlight Garden prefab library authored. No runtime generation.");
        }

        static void BuildTownDressing()
        {
            var r = G(null, "GardenLandscaping");
            // Framing clusters leave the town's roads and service approaches open.
            Vector3[] trees = { new Vector3(-34,0,-28),new Vector3(-30,0,-34),new Vector3(-19,0,-34),new Vector3(15,0,-33),
                new Vector3(31,0,-29),new Vector3(35,0,-20),new Vector3(-36,0,-12),new Vector3(-37,0,2),new Vector3(-35,0,13),
                new Vector3(-27,0,33),new Vector3(-16,0,40),new Vector3(0,0,41),new Vector3(16,0,39),new Vector3(28,0,33),
                new Vector3(36,0,15),new Vector3(35,0,4),new Vector3(-12,0,17),new Vector3(12,0,18),new Vector3(-35,0,-20)};
            for (int i = 0; i < trees.Length; i++) Nature(r, "Forest", "Trees", i % 6 + 1, trees[i], .72f + (i % 3) * .13f, i * 67);
            Vector3[] bushes = { new Vector3(-31,0,-16),new Vector3(-28,0,1),new Vector3(-14,0,10),new Vector3(-10,0,20),
                new Vector3(14,0,19),new Vector3(32,0,10),new Vector3(32,0,-17),new Vector3(10,0,-29),new Vector3(-8,0,-34),
                new Vector3(-28,0,-31),new Vector3(-36,0,9),new Vector3(19,0,37),new Vector3(-17,0,37)};
            for (int i = 0; i < bushes.Length; i++) Nature(r,"Forest","Bushes",i%5+1,bushes[i], .8f,i*47);
            for (int i = 0; i < 12; i++)
            {
                float a = (i * 30 + 15) * Mathf.Deg2Rad;
                var at = new Vector3(Mathf.Sin(a) * 15, 0, Mathf.Cos(a) * 15);
                if (Mathf.Abs(at.x) < 5 || Mathf.Abs(at.z + 4) < 4) continue;
                for (int n = 0; n < 4; n++) Flower(r, at + new Vector3(n * .35f, 0, (n % 2) * .45f), n % 2 == 0 ? "Purple03" : "Cream03", .85f);
            }
            // Familiar cubic terrain silhouettes, kept low so roofs and portals stay readable.
            for (int i = 0; i < 12; i++)
            {
                float a = (i * 28 + 8) * Mathf.Deg2Rad;
                Vector3 at = new Vector3(Mathf.Sin(a) * 37, -.05f, Mathf.Cos(a) * 36);
                if (at.x > 31 && at.z < 6 && at.z > -20) continue;
                Nature(r, "Forest", "Rocks", i % 6 + 1, at, .65f, i * 37);
            }
            // A village skyline behind the services, rather than isolated shop platforms.
            Place(r, "GardenTownhouse", new Vector3(-29, 0, -24), 220, .9f);
            Place(r, "GardenTownhouse", new Vector3(25, 0, -27), 135, .87f);
            Place(r, "GardenTownhouse", new Vector3(-31, 0, 7), -90, .7f);
            foreach (float x in new[] { -9f, 9f })
            {
                Place(r, "GardenBench", new Vector3(x, .13f, 2), x < 0 ? -90 : 90);
                Place(r, "FlowerTrough", new Vector3(x, .12f, -1.8f), x < 0 ? -90 : 90);
            }
            Vector3[] lamps = {new Vector3(-6.5f,0,-23),new Vector3(6.5f,0,-23),new Vector3(-19,0,-14.5f),new Vector3(-18.5f,0,17),new Vector3(14,0,-5),
                new Vector3(14,0,11),new Vector3(-9,0,25),new Vector3(9,0,25),new Vector3(32,0,-7.8f),new Vector3(32,0,0)};
            for(int i=0;i<lamps.Length;i++) Place(r,"LanternPost",lamps[i],i%2==0?0:180);
            foreach(float side in new[]{-1f,1f})
            {
                Place(r,"CubeTopiary",new Vector3(side*5.2f,0,-29));
                Place(r,"FlowerTrough",new Vector3(side*6.2f,0,-33),0,1.2f);
                Place(r,"GardenBench",new Vector3(side*9,0,-13),side<0?210:150);
            }
            // Festoon lanterns and cloth flags make a lived-in square without realtime lights.
            foreach(float z in new[]{-10f,13f})
            {
                foreach(float x in new[]{-13f,13f}) B(r,"Festoon post","Brown02",new Vector3(x,3.4f,z),new Vector3(.22f,6.8f,.22f));
                for(int i=0;i<12;i++)
                {
                    float x=-13+i*26f/11, nx=-13+(i+1)*26f/11;
                    float y=6.5f-Mathf.Sin(i*Mathf.PI/11)*.9f,ny=6.5f-Mathf.Sin((i+1)*Mathf.PI/11)*.9f;
                    if(i<11)Ray(r,"Festoon dark cord","Brown01",new Vector3(x,y,z),new Vector3(nx,ny,z),.035f);
                    Glow(r,"Hanging square lantern","gold",new Vector3(x,y-.2f,z),new Vector3(.18f,.26f,.18f));
                    if(i%2==0) B(r,"Cloth square pennant",i%4==0?"Blue03":"Rust04",new Vector3(x+.5f,y-.3f,z),new Vector3(.5f,.55f,.04f));
                }
            }
            // A few picnic details are deliberately outside the main movement lanes.
            for(int n=0;n<2;n++)
            {
                Vector3 at = new Vector3(n==0?-12:12,0,n==0?12:-20);
                B(r,"Picnic tabletop","Brown04",at+new Vector3(0,.9f,0),new Vector3(2.2f,.18f,1.3f));
                foreach(float x in new[]{-.7f,.7f})B(r,"Picnic trestle","Brown02",at+new Vector3(x,.45f,0),new Vector3(.2f,.9f,1));
                B(r,"Bread loaf","Gold02",at+new Vector3(.3f,1.08f,0),new Vector3(.45f,.23f,.28f));
                B(r,"Tea cup","Cream03",at+new Vector3(-.4f,1.1f,-.1f),new Vector3(.16f,.24f,.16f));
                Place(r,"GardenBench",at+new Vector3(0,0,1.3f),180,.7f);
            }
            Save(r,"GardenLandscaping");

            r=G(null,"Wayfinding");
            Sign(r,"ГАЛЕРЕЯ МИРОВ",new Vector3(0,0,18),0);
            Sign(r,"САД ЭХА  →",new Vector3(33,0,-.4f),90);
            Sign(r,"ОРУЖИЕ  •  РЕЛИКВИИ",new Vector3(-11,0,0),-90);
            Save(r,"Wayfinding");

            r=G(null,"CollectionLandscape");
            for(int i=0;i<8;i++) Nature(r,"Forest","Trees",i%6+1,new Vector3(i<4?43.7f:74,0,-27+(i%4)*11),.5f+(i%3)*.05f,i*70);
            for(int i=0;i<4;i++) Nature(r,"Forest","Trees",i%6+1,new Vector3(48+i*7,0,11),.52f,i*50);
            Save(r,"CollectionLandscape");

            r=G(null,"GardenBackdrop");
            Vector4[] hills={new Vector4(-34,43,5,14),new Vector4(-20,44,8,16),new Vector4(-4,45,6,16),new Vector4(13,45,9,17),new Vector4(30,42,6,16),
                new Vector4(-42,25,6,11),new Vector4(-43,8,8,12),new Vector4(-43,-12,7,12),new Vector4(-35,-33,5,13),new Vector4(32,-33,5,14)};
            for(int i=0;i<hills.Length;i++)
            {
                var h=hills[i];var hill=G(r,"Cubic garden hill "+i);hill.localPosition=new Vector3(h.x,0,h.y);
                B(hill,"Grounded cliff core","Clay02",new Vector3(0,h.z*.32f-2,0),new Vector3(h.w,h.z*.64f+4,10),solid:true);
                B(hill,"Stepped upper rock","Clay01",new Vector3(.8f,h.z*.65f,1.3f),new Vector3(h.w*.74f,h.z*.5f,7),solid:true);
                B(hill,"Broad grassy ledge","Meadow01",new Vector3(0,h.z*.64f+.1f,0),new Vector3(h.w+.3f,.3f,10.4f));
                B(hill,"Upper grassy crown","Canopy02",new Vector3(.8f,h.z*.91f,1.3f),new Vector3(h.w*.77f,.3f,7.3f));
                B(hill,"Pale block strata","Clay03",new Vector3(-.5f,h.z*.35f,-5.05f),new Vector3(h.w*.9f,.55f,.2f));
                Nature(hill,"Forest","Trees",i%6+1,new Vector3(-h.w*.22f,h.z*.93f,1.1f),.72f+(i%3)*.12f,i*73);
                Nature(hill,"Forest","Trees",(i+2)%6+1,new Vector3(h.w*.25f,h.z*.65f,-2.7f),.62f,i*91);
                Nature(hill,"Forest","Bushes",i%5+1,new Vector3(-h.w*.25f,h.z*.65f,-3.8f),.8f,i*55);
            }
            // Quiet water-garden details frame the bridge, leaving its six-metre deck clear.
            foreach(float z in new[]{-23f,-14f,6f})
            {
                B(r,"Canal stepping rock","Stone03",new Vector3(39.8f,-.08f,z),new Vector3(1.2f,.4f,1.1f));
                B(r,"Square lily leaf","Canopy03",new Vector3(41.5f,-.15f,z+1.2f),new Vector3(.65f,.08f,.65f),new Vector3(0,25,0));
                Flower(r,new Vector3(41.5f,-.1f,z+1.2f),"Cream03",.55f);
                for(int j=0;j<3;j++)B(r,"Reed cluster","Fir03",new Vector3(39.1f+j*.13f,.4f,z+.3f),new Vector3(.09f,1+j*.17f,.1f));
            }
            Save(r,"GardenBackdrop");
        }

        static void Sign(Transform p,string text,Vector3 position,float yaw)
        {
            var r=G(p,text);r.localPosition=position;r.localRotation=Quaternion.Euler(0,yaw,0);
            B(r,"Wayfinding post","Brown02",new Vector3(0,1.05f,0),new Vector3(.17f,2.1f,.18f));
            B(r,"Wayfinding plank","Blue01",new Vector3(0,2.1f,0),new Vector3(3.3f,.6f,.2f));
            B(r,"Wayfinding gold top","Gold02",new Vector3(0,2.43f,0),new Vector3(3.4f,.07f,.23f));
            Label(r,"Destination",text,new Vector3(0,2.13f,-.13f),.22f);
        }

        [MenuItem("Tools/Starlight Hub/2 - Create New Hub Scene")]
        public static void CreateScene()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Edit Mode required.");
            if(File.Exists(HubScene))throw new InvalidOperationException("Hub scene already exists. Refusing to replace authored work.");
            for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("An open scene has unsaved changes; keep it intact before changing scenes.");
            Directory.CreateDirectory(Review);
            var source=SceneManager.GetActiveScene();
            File.WriteAllText(Review+"/SourceScene.txt",source.path+"\n");
            if(File.Exists(source.path))File.Copy(source.path,Review+"/OriginalScene.unity",false);
            Material sky=RenderSettings.skybox;
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var world=G(null,"StarlightGarden_Hub");
            Place(world,"GardenIsland",Vector3.zero);Place(world,"TownPaving",Vector3.zero);
            Place(world,"HeartOfTheGarden",new Vector3(0,.12f,2));
            Place(world,"WeaponMerchant",new Vector3(-23,.1f,-7),-90);
            Place(world,"PremiumAtelier",new Vector3(-23,.1f,10),-90);
            Place(world,"HallOfChampions",new Vector3(-14,.08f,-25),210);
            Place(world,"LevelingSanctum",new Vector3(20,0,-14),90);
            Place(world,"RebirthSanctum",new Vector3(23,0,13),110);
            string[] biomes={"Forest","Conifer","Autumn","Winter","Dead","Volcanic"};
            Vector3[] portals={new Vector3(-30,0,21),new Vector3(-19,0,30),new Vector3(-7,0,35),new Vector3(7,0,35),new Vector3(19,0,30),new Vector3(30,0,21)};
            float[] angles={-50,-30,-10,10,30,50};
            var gallery=G(world,"PortalGallery_SixWorlds");
            for(int i=0;i<6;i++)Place(gallery,"Portal_"+biomes[i],portals[i],angles[i]);
            Place(world,"GardenBridge",new Vector3(40.5f,0,-4));
            Place(world,"CollectorsGarden",new Vector3(59,0,-10));
            Place(world,"WelcomeArch",new Vector3(0,0,-34));
            Place(world,"GardenLandscaping",Vector3.zero);Place(world,"CollectionLandscape",Vector3.zero);Place(world,"Wayfinding",Vector3.zero);Place(world,"GardenBackdrop",Vector3.zero);
            var anchors=G(world,"DesignAnchors_NoGameplay");
            Anchor(anchors,"PlayerSpawn",new Vector3(0,.2f,-13));
            Anchor(anchors,"HubCameraLookTarget",new Vector3(0,2,-4));
            var camera=G(null,"Hub Camera — gameplay height").gameObject.AddComponent<Camera>();
            camera.tag="MainCamera";camera.fieldOfView=60;camera.nearClipPlane=.1f;camera.farClipPlane=300;
            camera.transform.position=new Vector3(0,3.3f,-18.2f);camera.transform.rotation=Quaternion.Euler(19,0,0);
            camera.clearFlags=CameraClearFlags.Skybox;
            var data=camera.gameObject.AddComponent<UniversalAdditionalCameraData>();data.renderPostProcessing=true;data.antialiasing=AntialiasingMode.FastApproximateAntialiasing;
            camera.gameObject.AddComponent<AudioListener>();
            var sun=G(null,"Garden afternoon sun").gameObject.AddComponent<Light>();
            sun.type=LightType.Directional;sun.color=new Color(1,.94f,.84f);sun.intensity=1.3f;
            sun.shadows=LightShadows.Soft;sun.shadowStrength=.78f;sun.transform.rotation=Quaternion.Euler(43,-35,0);
            RenderSettings.sun=sun;RenderSettings.skybox=sky;RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.4f,.58f,.75f);RenderSettings.ambientEquatorColor=new Color(.45f,.5f,.56f);RenderSettings.ambientGroundColor=new Color(.25f,.22f,.16f);
            RenderSettings.fog=false;
            var v=G(null,"Hub restrained color and magic").gameObject.AddComponent<Volume>();v.isGlobal=true;
            string profilePath=HubRoot+"/Materials/HubAtmosphere.asset";
            var profile=ScriptableObject.CreateInstance<VolumeProfile>();
            var tone=profile.Add<Tonemapping>(true);tone.mode.Override(TonemappingMode.Neutral);
            var bloom=profile.Add<Bloom>(true);bloom.intensity.Override(.2f);bloom.threshold.Override(1.05f);bloom.scatter.Override(.55f);
            var grade=profile.Add<ColorAdjustments>(true);grade.saturation.Override(8);grade.contrast.Override(7);
            var vignette=profile.Add<Vignette>(true);vignette.intensity.Override(.12f);vignette.smoothness.Override(.35f);
            AssetDatabase.CreateAsset(profile,profilePath);v.sharedProfile=profile;
            Physics.SyncTransforms();
            EditorSceneManager.SaveScene(scene,HubScene);AssetDatabase.SaveAssets();
            Selection.activeGameObject=world.gameObject;
            if(SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.LookAt(new Vector3(8,0,0),Quaternion.Euler(43,-24,0),85);
            Debug.Log("StarlightHub scene saved. Original scene and all gameplay remain untouched.");
        }

        public static void RefineSceneVisuals()
        {
            var scene=SceneManager.GetActiveScene();
            if(scene.path!=HubScene||EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Open the authored Hub in Edit Mode.");
            workshop=EditorSceneManager.NewPreviewScene();
            try{PrepareSigns();BuildGardenPrefabs();BuildMarketPrefabs();BuildPortalPrefabs();BuildSanctumPrefabs();BuildTownDressing();AssetDatabase.SaveAssets();}
            finally{EditorSceneManager.ClosePreviewScene(workshop);workshop=default;palette.Clear();glows.Clear();}
            var world=GameObject.Find("StarlightGarden_Hub").transform;
            if(!world.Find("GardenBackdrop"))Place(world,"GardenBackdrop",Vector3.zero);
            var cam=Camera.main;cam.GetUniversalAdditionalCameraData().antialiasing=AntialiasingMode.FastApproximateAntialiasing;
            cam.transform.position=new Vector3(0,3.3f,-18.2f);
            world.Find("DesignAnchors_NoGameplay/PlayerSpawn").localPosition=new Vector3(0,.2f,-13);
            RenderSettings.sun.color=new Color(1,.94f,.84f);RenderSettings.sun.intensity=1.3f;
            RenderSettings.ambientSkyColor=new Color(.4f,.58f,.75f);RenderSettings.ambientEquatorColor=new Color(.45f,.5f,.56f);RenderSettings.ambientGroundColor=new Color(.25f,.22f,.16f);
            var profile=Object.FindFirstObjectByType<Volume>().sharedProfile;
            if(profile.TryGet<ColorAdjustments>(out var grade)){grade.saturation.Override(8);grade.contrast.Override(7);}
            EditorUtility.SetDirty(profile);AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
        }
    }
}
