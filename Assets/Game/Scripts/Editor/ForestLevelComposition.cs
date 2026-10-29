using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static partial class ForestLevelBuilder
    {
        // Flat, low planting plots from the supplied reference; every lip is step-height.
        static readonly Vector4[] plots={
            new Vector4(-19,37,25,24),new Vector4(24,49,23,23),
            new Vector4(-18,77,25,26),new Vector4(21,96,25,27),
            new Vector4(-22,120,27,28),new Vector4(23,140,23,24)
        };
        static float SurfaceY(Vector3 p)
        {
            foreach(var a in plots)if(Mathf.Abs(p.x-a.x)<a.z*.5f && Mathf.Abs(p.z-a.y)<a.w*.5f)return .12f;
            return 0;
        }

        [MenuItem("Tools/Forest/Rebuild Reference Composition (with backup)")]
        public static void BuildReferenceForest()
        {
            RequireForest();var scene=SceneManager.GetActiveScene();
            Directory.CreateDirectory("Assets/Game/Scenes/Backups");
            string backup="Assets/Game/Scenes/Backups/ForestTest_BeforeReference_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity";
            if(!EditorSceneManager.SaveScene(scene,backup,true))throw new IOException("Could not back up current ForestTest.");
            File.WriteAllText(Output+"/reference-backup.txt",backup);
            var old=GameObject.Find("Forest_Level");var sun=RenderSettings.sun;
            if(!old||!sun)throw new InvalidOperationException("Existing forest and sun are required.");
            sun.transform.SetParent(null,true);
            Object.DestroyImmediate(old);groups.Clear();models.Clear();prefabs.Clear();
            var root=new GameObject("Forest_Level");
            foreach(var name in new[]{"Terrain","Cliffs","Trees","Rocks","Vegetation","Details","Lighting"})
            {var g=new GameObject(name);g.transform.SetParent(root.transform);groups[name]=g.transform;}
            Directory.CreateDirectory(PrefabsPath);Directory.CreateDirectory(MaterialsPath);Directory.CreateDirectory(ReviewPath);AssetDatabase.Refresh();
            foreach(var t in AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath).GetComponentsInChildren<Transform>())
                if(t.GetComponent<MeshFilter>())models[t.name]=t;
            var floor=Material("Forest green ground",new Color(.32f,.48f,.315f));
            var plotGrass=Material("Raised plot grass",new Color(.235f,.445f,.255f));
            var soil=Material("Thin warm soil edge",new Color(.40f,.335f,.225f));
            var cliff=Material("Moss grey rock",new Color(.40f,.315f,.235f));
            var cliffLight=Material("Sunlit rock",new Color(.50f,.415f,.31f));
            var ledge=Material("Cliff moss caps",new Color(.265f,.385f,.235f));
            Box("Open ground - 112 x 156 m",P(0,91,-1),new Vector3(112,2,156),floor,groups["Terrain"]);
            for(int i=0;i<plots.Length;i++)
            {
                var a=plots[i];
                Box("Plot "+(i+1)+" - soil lip 8 cm",P(a.x,a.y,.04f),new Vector3(a.z+.45f,.08f,a.w+.45f),soil,groups["Terrain"]);
                Box("Plot "+(i+1)+" - grass top 12 cm",P(a.x,a.y,.10f),new Vector3(a.z,.04f,a.w),plotGrass,groups["Terrain"]);
            }
            // Overlapping major masses, contrasting fronts and a few broad rock shoulders.
            float[] edges={56,58,55,57,54,58,56};float[] heights={18,23,20,26,22,24,19};
            foreach(int side in new[]{-1,1})
            {
                for(int i=0;i<7;i++)
                {
                    float x=side*edges[(i+(side>0?2:0))%7],z=26+i*22,h=heights[(i+(side>0?3:0))%7];
                    Box((side<0?"West":"East")+" major face "+i,P(x,z,h*.5f-1),new Vector3(20,h,27),i%3==0?cliffLight:cliff,groups["Cliffs"]);
                    Box("High moss rim",P(x,z,h-.8f),new Vector3(20.3f,.45f,27.3f),ledge,groups["Cliffs"]);
                }
                foreach(float z in new[]{54f,100f,139f})
                {
                    Box("Broad cliff shoulder",P(side*44,z,4.8f),new Vector3(13,10.6f,19),cliffLight,groups["Cliffs"]);
                    Box("Shoulder moss lip",P(side*44,z,10.2f),new Vector3(13.25f,.3f,19.3f),ledge,groups["Cliffs"]);
                }
            }
            for(int i=0;i<5;i++)
            {
                float h=i==2?14:20+i%2*4;
                Box("Far rock silhouette "+i,P(-44+i*22,169+(i%2==0?1:-1),h*.5f-1),new Vector3(25,h,14),i%2==0?cliffLight:cliff,groups["Cliffs"]);
            }
            // Lower entrance wings open the view instead of framing it as a doorway in a room.
            Box("Entrance west rock",P(-34,16,3.5f),new Vector3(54,9,8),cliffLight,groups["Cliffs"]);
            Box("Entrance east rock",P(34,16,4.5f),new Vector3(54,11,8),cliff,groups["Cliffs"]);

            Vector3[] trees={
                P(-12,35),P(17,44),P(-9,70),P(21,91),P(-21,115),P(20,136),P(2,148),P(-24,91),P(24,64),P(-23,141),P(12,120),P(-15,55),
                P(-38,28),P(-42,37),P(-34,43),P(-37,70),P(-42,77),P(-34,82),P(-32,101),P(-34,108),P(-36,118),P(-32,133),P(-34,143),P(-29,152),
                P(39,29),P(43,35),P(35,48),P(37,69),P(43,76),P(34,81),P(32,100),P(34,110),P(37,117),P(33,132),P(34,142),P(29,153),
                P(-16,155),P(-7,156),P(17,154),P(25,156),P(-27,23),P(-19,23),P(27,23),P(34,25),P(-22,79),P(29,57),P(-29,125),P(11,138)
            };
            int[] heroes={1,7,1,10,1,7,1,2,11,3,9,4};int[] variants={1,3,7,11,2,1,4,10};
            for(int i=0;i<trees.Length;i++)
            {
                string id="Tree_Broadleaf_"+(i<12?heroes[i]:variants[i%variants.Length]).ToString("000");
                if(i==36||i==39)id="Tree_Conifer_001";
                Instance(NaturePrefab(id,.45f,"tree"),trees[i],.90f+i%6*.03f,i*137.5f,groups["Trees"]);
            }
            AddDistantCrowns();
            Vector3[] rocks={P(-24,28),P(30,39),P(-13,78),P(25,100),P(-31,117),P(19,146),P(-5,31),P(5,44),P(-7,53),P(10,59),P(3,87),P(-9,100),P(7,120),P(-4,140)};
            for(int i=0;i<rocks.Length;i++)
                Instance(NaturePrefab(i<6?"Rock_"+(i%5+1).ToString("000"):"Rock_008",i<6?.33f:.31f,"rock"),rocks[i],.9f+i%3*.06f,i*73,groups["Rocks"]);
            Vector3[] bushes={P(-18,33),P(22,46),P(-17,73),P(27,94),P(-25,117),P(25,141),P(-35,75),P(35,114),P(-9,154)};
            for(int i=0;i<bushes.Length;i++)
                Instance(NaturePrefab(i%3==0?"Bush_Berries_Blue_001":"Bush_Berries_Red_001",.32f,"bush"),bushes[i],.92f+i%3*.05f,i*91,groups["Vegetation"]);
            Vector3[] grasses={P(-10,29),P(13,40),P(-23,38),P(27,52),P(-13,65),P(-21,82),P(17,85),P(26,104),P(-19,109),P(-28,128),P(16,132),P(28,148),P(-27,91),P(29,67),P(6,147)};
            var clump=GrassPrefab();
            for(int i=0;i<grasses.Length;i++)Instance(clump,grasses[i],.88f+i%3*.08f,i*53,groups["Vegetation"]);
            Instance(NaturePrefab("Log_001",.28f,"rock"),P(-32,123),1,18,groups["Details"]);
            Instance(NaturePrefab("Mushroom_Red_003",.4f,"detail"),P(-16,36),1,17,groups["Details"]);
            Instance(NaturePrefab("Mushroom_Red_003",.4f,"detail"),P(23,138),.9f,81,groups["Details"]);
            Instance(NaturePrefab("Flower_Cluster_Purple_002",.4f,"detail"),P(20,48),1,40,groups["Details"]);
            SetupOpenLighting(sun);Physics.SyncTransforms();AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject=root;
            var view=SceneView.lastActiveSceneView;if(view)view.LookAt(P(0,35,2),Quaternion.Euler(15,0,0),18);
            ValidateForest();
            Debug.Log("Reference forest composition saved. Backup: "+backup);
        }
        static Material NatureMaterial(Material source)
        {
            Color c=source.HasProperty("_BaseColor")?source.GetColor("_BaseColor"):source.color;
            if(c.g>c.r*1.2f&&c.g>c.b*1.15f)c=Color.Lerp(c,new Color(.26f,.49f,.265f),.28f);
            return Material("Nature "+source.name,c);
        }
        static void AddDistantCrowns()
        {
            if(groups["Trees"].Find("Distant canopy 1"))return;
            Vector3[] positions={P(-44,174,19),P(-6,173,13),P(6,173,13),P(44,174,19)};
            string[] ids={"Tree_Broadleaf_003","Tree_Broadleaf_001","Tree_Broadleaf_007","Tree_Broadleaf_003"};
            for(int i=0;i<positions.Length;i++)
            {
                var g=Instance(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPath+"/"+ids[i]+".prefab"),positions[i],.94f,i*73,groups["Trees"]);
                g.name="Distant canopy "+(i+1);PrefabUtility.RecordPrefabInstancePropertyModifications(g);
            }
        }
        static void FinishReferenceLook()
        {
            RequireForest();groups.Clear();foreach(Transform t in GameObject.Find("Forest_Level").transform)groups[t.name]=t;
            Material("Forest green ground",new Color(.32f,.48f,.315f));
            Material("Moss grey rock",new Color(.40f,.315f,.235f));Material("Sunlit rock",new Color(.50f,.415f,.31f));
            var rock=groups["Rocks"].Find("Rock_005");
            if(rock){rock.position=P(-31,117,SurfaceY(P(-31,117)));PrefabUtility.RecordPrefabInstancePropertyModifications(rock);}
            AddDistantCrowns();SetupOpenLighting(RenderSettings.sun);AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        }
    }
}
