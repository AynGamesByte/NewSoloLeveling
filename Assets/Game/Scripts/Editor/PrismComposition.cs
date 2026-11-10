using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static partial class PrismHubBuilder
    {
        [MenuItem("Tools/Prism Simulator Hub/1 - Create New Prefab Library")]
        public static void BuildLibrary()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Edit Mode required.");
            if(AssetDatabase.IsValidFolder(Root)&&AssetDatabase.FindAssets("t:Prefab",new[]{Root}).Length>0)throw new InvalidOperationException("Prism library exists; edit authored prefabs instead of replacing them.");
            PreparePalette();Directory.CreateDirectory(Review);workshop=EditorSceneManager.NewPreviewScene();
            try{BuildTerrain();BuildMarket();BuildWorlds();BuildRituals();BuildTraining();AssetDatabase.SaveAssets();}
            finally{EditorSceneManager.ClosePreviewScene(workshop);workshop=default;meshes.Clear();}
        }

        [MenuItem("Tools/Prism Simulator Hub/2 - Create Separate Simulator Scene")]
        public static void CreateScene()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Edit Mode required.");
            if(File.Exists(ScenePath))throw new InvalidOperationException("Existing scene will not be replaced.");
            for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Keep the unsaved open scene intact before switching.");
            PreparePalette();Material sky=RenderSettings.skybox;
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var world=G(null,"PrismCarnival_Hub");
            Place(world,"SimulatorGround",Vector3.zero);Place(world,"SimulatorWalkways",Vector3.zero);
            Place(world,"PrismCliffBowl",Vector3.zero);Place(world,"PrismStreetDressing",Vector3.zero);
            Place(world,"CentralPrismTotem",new Vector3(0,0,3));Place(world,"PlayerArrivalPad",new Vector3(0,0,-18));
            Place(world,"WeaponMegaStore",new Vector3(-22,0,-3),-90);
            Place(world,"PremiumRelicStage",new Vector3(22,0,-3),90);
            Place(world,"ChampionWall",new Vector3(-24,0,15),-50);
            Place(world,"UpgradeEngine",new Vector3(-10,0,-7),-40);
            Place(world,"RebirthReactor",new Vector3(10,0,-7),40);
            var gallery=G(world,"SixWorldPortalGallery");
            string[] biomes={"Forest","Conifer","Autumn","Winter","Dead","Volcanic"};
            float[] xs={-27,-16.2f,-5.4f,5.4f,16.2f,27},zs={26,30,32,32,30,26},angles={-25,-15,-5,5,15,25};
            for(int i=0;i<6;i++)Place(gallery,"Portal_"+biomes[i],new Vector3(xs[i],0,zs[i]),angles[i]);
            Place(world,"PersonalTrainingCollection",new Vector3(52,0,12));
            var anchors=G(world,"DesignAnchors_NoGameplay");Anchor(anchors,"PlayerSpawn",new Vector3(0,.2f,-18));
            Anchor(anchors,"TrainingCollectionEntrance",new Vector3(38,.2f,6));
            var camera=G(null,"Prism Hub Camera").gameObject.AddComponent<Camera>();camera.tag="MainCamera";
            camera.transform.SetPositionAndRotation(new Vector3(0,3.3f,-23.2f),Quaternion.Euler(16,0,0));
            camera.fieldOfView=60;camera.nearClipPlane=.12f;camera.farClipPlane=220;camera.allowHDR=true;camera.clearFlags=CameraClearFlags.Skybox;
            var data=camera.gameObject.AddComponent<UniversalAdditionalCameraData>();data.renderPostProcessing=true;data.antialiasing=AntialiasingMode.FastApproximateAntialiasing;
            data.requiresColorOption=CameraOverrideOption.Off;data.requiresDepthOption=CameraOverrideOption.Off;
            camera.gameObject.AddComponent<AudioListener>();
            var sun=G(null,"Simulator bright afternoon sun").gameObject.AddComponent<Light>();sun.type=LightType.Directional;sun.color=new Color(1,.97f,.9f);sun.intensity=1.2f;sun.shadows=LightShadows.Soft;sun.shadowStrength=.8f;sun.transform.rotation=Quaternion.Euler(48,-30,0);
            RenderSettings.sun=sun;RenderSettings.skybox=sky;RenderSettings.fog=false;RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.45f,.64f,.85f);RenderSettings.ambientEquatorColor=new Color(.5f,.55f,.68f);RenderSettings.ambientGroundColor=new Color(.3f,.25f,.45f);
            var volume=G(null,"Prism local festival atmosphere").gameObject.AddComponent<Volume>();volume.gameObject.layer=0;volume.isGlobal=true;
            var profile=ScriptableObject.CreateInstance<VolumeProfile>();
            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);
            var bloom=profile.Add<Bloom>(true);bloom.intensity.Override(.55f);bloom.threshold.Override(1.0f);bloom.scatter.Override(.6f);
            var grade=profile.Add<ColorAdjustments>(true);grade.saturation.Override(8);grade.contrast.Override(6);
            var vignette=profile.Add<Vignette>(true);vignette.intensity.Override(.07f);vignette.smoothness.Override(.4f);
            AssetDatabase.CreateAsset(profile,Root+"/Materials/PrismAtmosphere.asset");
            foreach(var component in profile.components)AssetDatabase.AddObjectToAsset(component,profile);
            EditorUtility.SetDirty(profile);volume.sharedProfile=profile;
            Physics.SyncTransforms();EditorSceneManager.SaveScene(scene,ScenePath);AssetDatabase.SaveAssets();Selection.activeGameObject=world.gameObject;
            if(SceneView.lastActiveSceneView)SceneView.lastActiveSceneView.LookAt(new Vector3(10,2,8),Quaternion.Euler(34,-25,0),66,false,true);
        }

        public static void RepairNewAtmosphere()
        {
            if(SceneManager.GetActiveScene().path!=ScenePath||EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Prism Edit Mode required.");
            var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(Root+"/Materials/PrismAtmosphere.asset");
            foreach(var c in profile.components)if(c&&!AssetDatabase.Contains(c))Object.DestroyImmediate(c);
            profile.components.Clear();
            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);
            var bloom=profile.Add<Bloom>(true);bloom.intensity.Override(.55f);bloom.threshold.Override(1);bloom.scatter.Override(.6f);
            var grade=profile.Add<ColorAdjustments>(true);grade.saturation.Override(8);grade.contrast.Override(6);
            var vignette=profile.Add<Vignette>(true);vignette.intensity.Override(.07f);vignette.smoothness.Override(.4f);
            foreach(var c in profile.components)if(!AssetDatabase.Contains(c))AssetDatabase.AddObjectToAsset(c,profile);
            EditorUtility.SetDirty(profile);AssetDatabase.SaveAssets();
            var volume=Object.FindFirstObjectByType<Volume>();volume.enabled=false;volume.gameObject.layer=0;volume.sharedProfile=profile;volume.enabled=true;
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        }

        // Explicit authoring iteration for this newly created experiment only. Not a runtime hook.
        public static void RefineNewLibrary()
        {
            if(SceneManager.GetActiveScene().path!=ScenePath||EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Open the Prism scene in Edit Mode.");
            PreparePalette();workshop=EditorSceneManager.NewPreviewScene();
            try{BuildTerrain();BuildMarket();BuildWorlds();BuildRituals();BuildTraining();AssetDatabase.SaveAssets();}
            finally{EditorSceneManager.ClosePreviewScene(workshop);workshop=default;meshes.Clear();}
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        }
    }
}
