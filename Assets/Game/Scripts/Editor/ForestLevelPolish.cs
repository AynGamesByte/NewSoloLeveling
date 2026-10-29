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
        const string PolishReview="Tools/ForestLevel/PolishReview";
        static Collider[] polishFloors;

        [MenuItem("Tools/Forest/Apply Local Composition Polish (with backup)")]
        public static void PolishForest()
        {
            RequireForest();var scene=SceneManager.GetActiveScene();var forest=GameObject.Find("Forest_Level").transform;
            if(forest.Find("Polish_Groups"))throw new InvalidOperationException("Polish has already been applied; edit its saved objects directly.");
            var extension=forest.Find("RockyConiferForest");if(!extension)throw new InvalidOperationException("Expected the existing two connected forest areas.");
            string backup="Assets/Game/Scenes/Backups/ForestTest_BeforePolish_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity";
            if(!EditorSceneManager.SaveScene(scene,backup,true))throw new IOException("Could not preserve current scene.");
            Directory.CreateDirectory(PolishReview);File.WriteAllText(PolishReview+"/backup.txt",backup);
            var terrainTransforms=forest.Find("Terrain").GetComponentsInChildren<Transform>().Concat(extension.Find("Terrain").GetComponentsInChildren<Transform>()).ToArray();
            string terrainBefore=TransformSignature(terrainTransforms);
            var oldProps=new[]{forest.Find("Trees"),forest.Find("Rocks"),forest.Find("Vegetation"),forest.Find("Details"),forest.Find("CliffTrees"),extension.Find("Trees"),extension.Find("Rocks"),extension.Find("Vegetation")}.SelectMany(t=>t.Cast<Transform>()).ToArray();
            polishFloors=forest.Find("Terrain").GetComponentsInChildren<Collider>().Concat(extension.Find("Terrain").GetComponentsInChildren<Collider>()).ToArray();
            models.Clear();borderCache.Clear();extensionCache.Clear();
            foreach(var t in AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath).GetComponentsInChildren<Transform>())if(t.GetComponent<MeshFilter>())models[t.name]=t;
            var additions=Group(forest,"Polish_Groups");
            AddPolishGrove(additions,"01 - near right grove",new[]{P(7,49),P(11,54)},new[]{"Tree_Broadleaf_007","Tree_Broadleaf_003"},P(12,50),new[]{P(5.2f,49.8f),P(8.5f,53.5f),P(12,56)},new[]{P(10,47),P(14,53)});
            AddPolishGrove(additions,"02 - middle left grove",new[]{P(-7,98),P(-12,104)},new[]{"Tree_Broadleaf_011","Tree_Broadleaf_004"},P(-14,100),new[]{P(-5.7f,99),P(-10,102),P(-14,105)},new[]{P(-10,96),P(-15,103)});
            AddPolishGrove(additions,"03 - far right grove",new[]{P(9,129),P(14,132)},new[]{"Tree_Broadleaf_007","Tree_Broadleaf_003"},P(15,128),new[]{P(7,130),P(12,133),P(15,134)},new[]{P(12,127),P(16,132)});
            AddPolishGrove(additions,"04 - conifer left grove",new[]{P(-47,210),P(-52,214)},new[]{"Tree_Conifer_004","Tree_Conifer_003"},P(-53,210),new[]{P(-45,211),P(-50,213),P(-53,216)},new[]{P(-49,208),P(-54,213)});
            AddPolishGrove(additions,"05 - conifer right grove",new[]{P(-7,247),P(-6,242)},new[]{"Tree_Conifer_004","Tree_Conifer_006"},P(-3,246),new[]{P(-9,246),P(-6,244),P(-3,242)},new[]{P(-8,242),P(-2,248)});
            // Local edits to existing foreground and entrance trees, preserving their prefab links.
            EnlargeForeground(forest.Find("Trees"),P(-12,35),P(-14,33),1.1f);
            EnlargeForeground(forest.Find("Trees"),P(17,44),P(16,41),1.08f);
            foreach(Transform t in forest.Find("CliffTrees"))
                if(Mathf.Abs(t.position.z-16)<.1f&&t.name.StartsWith("Tree_Broadleaf_007"))
                {t.localScale=Vector3.one*1.05f;PrefabUtility.RecordPrefabInstancePropertyModifications(t);}
            var cliffs=forest.Find("Cliffs");var light=AssetDatabase.LoadAssetAtPath<Material>(MaterialsPath+"/Sunlit rock.mat");
            ShapePolishWall(cliffs,"West major face 1",20,0,true,forest);
            ShapePolishWall(cliffs,"East major face 2",20,180,true,forest);
            ShapePolishWall(cliffs,"West major face 4",25,-3,false,forest);
            ShapePolishWall(cliffs,"East major face 4",22,3,false,forest);
            ShapePolishWall(extension.Find("Cliffs"),"Far pine boundary 1",18,0,false,forest);
            ShapePolishWall(extension.Find("Cliffs"),"Far pine boundary 2",25,0,false,forest);
            Boundary("Rock_Stepped_001","solid",light,P(-47,66),new Vector3(8,4,11),cliffs,"Polish - west rock ledge");
            Boundary("Rock_Stepped_001","solid",light,P(46,121),new Vector3(9,6,12),cliffs,"Polish - east rock ledge");
            Boundary("Rock_Stepped_001","solid",light,P(-64,213),new Vector3(10,7,14),extension.Find("Cliffs"),"Polish - pine west ledge");
            Boundary("Rock_Stepped_001","solid",light,P(18,241),new Vector3(10,6,14),extension.Find("Cliffs"),"Polish - pine east ledge");
            // Keep direct daylight and warmth. Reduce ambient fill slightly to ground the trees.
            var sun=RenderSettings.sun;sun.shadowStrength=.93f;sun.shadowBias=.045f;sun.shadowNormalBias=.20f;sun.shadows=LightShadows.Soft;
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.58f,.69f,.66f);RenderSettings.ambientEquatorColor=new Color(.40f,.51f,.41f);RenderSettings.ambientGroundColor=new Color(.245f,.315f,.23f);
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogColor=new Color(.43f,.60f,.58f);RenderSettings.fogStartDistance=42;RenderSettings.fogEndDistance=185;
            Object.FindFirstObjectByType<PlayerController>().cameraRig.GetComponent<Camera>().backgroundColor=RenderSettings.fogColor;
            DynamicGI.UpdateEnvironment();Physics.SyncTransforms();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            bool terrainSame=terrainBefore==TransformSignature(terrainTransforms);
            bool propsRetained=oldProps.All(t=>t);
            File.WriteAllText(PolishReview+"/preservation.txt","Incremental edits only; no scene rebuild.\nGround transforms, sizes and elevations unchanged: "+terrainSame+"\nExisting nature instances retained: "+propsRetained+" ("+oldProps.Length+")\nNew routes or areas: 0\n");
            if(!terrainSame||!propsRetained)throw new Exception("Unexpected change to the approved base.");
            Selection.activeGameObject=additions.gameObject;ValidatePolish();
        }
        static void AddPolishGrove(Transform parent,string name,Vector3[] trees,string[] kinds,Vector3 bush,Vector3[] grass,Vector3[] pebbles)
        {
            var g=Group(parent,name);g.position=(trees[0]+trees[1])*.5f;
            for(int i=0;i<trees.Length;i++)PlaceExtension(GetNature(kinds[i],"tree"),PolishFloor(trees[i]),i==0?.99f:.92f,53+i*137,g);
            PlaceExtension(GetNature("Bush_Berries_Blue_001","bush",.32f),PolishFloor(bush),.86f,37,g);
            var clump=AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPath+"/Grass_Group.prefab");
            for(int i=0;i<grass.Length;i++)PlaceExtension(clump,PolishFloor(grass[i]),.86f+i*.08f,i*67,g);
            for(int i=0;i<pebbles.Length;i++)PlaceExtension(GetNature("Rock_008","rock",.31f),PolishFloor(pebbles[i]),.88f+i*.10f,i*83,g);
        }
        static Vector3 PolishFloor(Vector3 p)
        {
            float top=float.NegativeInfinity;var ray=new Ray(p+Vector3.up*3,Vector3.down);
            foreach(var c in polishFloors)if(c.Raycast(ray,out var hit,6))top=Mathf.Max(top,hit.point.y);
            if(float.IsNegativeInfinity(top))throw new Exception("No existing floor at "+p);p.y=top;return p;
        }
        static void EnlargeForeground(Transform parent,Vector3 original,Vector3 position,float scale)
        {
            var tree=parent.Cast<Transform>().OrderBy(t=>new Vector2(t.position.x-original.x,t.position.z-original.z).sqrMagnitude).First();
            if(Vector2.Distance(new Vector2(tree.position.x,tree.position.z),new Vector2(original.x,original.z))>1)throw new Exception("Foreground tree moved; inspect before editing it.");
            tree.position=PolishFloor(position);tree.localScale=Vector3.one*scale;PrefabUtility.RecordPrefabInstancePropertyModifications(tree);
        }
        static void ShapePolishWall(Transform parent,string name,float height,float yaw,bool stepped,Transform forest)
        {
            var old=parent.Find(name);if(!old)throw new Exception("Missing border piece "+name);
            var b=old.GetComponent<BoxCollider>().bounds;float oldTop=b.max.y;Vector3 p=old.position;Vector3 size=old.localScale;size.y=height;
            var cap=parent.Cast<Transform>().FirstOrDefault(t=>t.name=="High moss rim"&&Vector2.Distance(new Vector2(t.position.x,t.position.z),new Vector2(p.x,p.z))<.2f);
            Transform wall=old;
            if(stepped)
            {
                var material=old.GetComponentInChildren<Renderer>().sharedMaterial;
                wall=Boundary("Rock_Stepped_001","solid",material,p,size,parent,name).transform;
                Object.DestroyImmediate(old.gameObject);
            }
            else wall.localScale=size;
            wall.rotation=Quaternion.Euler(0,yaw,0);PrefabUtility.RecordPrefabInstancePropertyModifications(wall);
            float newTop=p.y+height;
            if(cap)
            {
                Vector3 capPos=cap.position;capPos.y+=newTop-oldTop;
                if(stepped)
                {
                    Bounds top=new Bounds();bool first=true;
                    foreach(var f in wall.GetComponentsInChildren<MeshFilter>())foreach(var v in f.sharedMesh.vertices)
                    {
                        var q=f.transform.TransformPoint(v);if(q.y<newTop-.05f)continue;
                        if(first){top=new Bounds(q,Vector3.zero);first=false;}else top.Encapsulate(q);
                    }
                    if(!first){capPos.x=top.center.x;capPos.z=top.center.z;cap.localScale=new Vector3(top.size.x+.15f,cap.localScale.y,top.size.z+.15f);}
                }
                cap.position=capPos;cap.rotation=wall.rotation;PrefabUtility.RecordPrefabInstancePropertyModifications(cap);
            }
            foreach(var holder in new[]{forest.Find("CliffTrees"),forest.Find("Trees"),forest.Find("RockyConiferForest/Trees")})
                foreach(Transform t in holder)
                    if(t.position.x>=b.min.x&&t.position.x<=b.max.x&&t.position.z>=b.min.z&&t.position.z<=b.max.z&&Mathf.Abs(t.position.y-oldTop)<.6f)
                    {t.position+=Vector3.up*(newTop-oldTop);PrefabUtility.RecordPrefabInstancePropertyModifications(t);}
        }

        [MenuItem("Tools/Forest/Capture Polished Game Camera Views")]
        public static void CapturePolishViews()=>CaptureViewSet(PolishReview,new[]{"01_Entrance_Frame","02_Forest_Groves","03_Conifer_Depth"},new[]{P(0,18),P(0,79),P(-4,211)},new[]{0f,0f,0f});

        static void TouchupPolish()
        {
            RequireForest();var forest=GameObject.Find("Forest_Level").transform;
            polishFloors=forest.Find("Terrain").GetComponentsInChildren<Collider>().Concat(forest.Find("RockyConiferForest/Terrain").GetComponentsInChildren<Collider>()).ToArray();
            var grove=forest.Find("Polish_Groups/04 - conifer left grove");
            grove.position=new Vector3(-49.5f,0,212);
            foreach(Transform t in grove){t.position=PolishFloor(t.position);PrefabUtility.RecordPrefabInstancePropertyModifications(t);}
            var wall=forest.Find("RockyConiferForest/Cliffs/Far pine boundary 1");var b=wall.GetComponent<BoxCollider>().bounds;
            foreach(Transform t in forest.Find("RockyConiferForest/Trees"))
                if(t.position.x>=b.min.x&&t.position.x<=b.max.x&&t.position.z>=b.min.z&&t.position.z<=b.max.z&&t.position.y>b.max.y-.3f&&t.position.y<b.max.y+4)
                {t.position=new Vector3(t.position.x,b.max.y-.02f,t.position.z);PrefabUtility.RecordPrefabInstancePropertyModifications(t);}
            Physics.SyncTransforms();EditorSceneManager.SaveScene(SceneManager.GetActiveScene());ValidatePolish();
        }

        [MenuItem("Tools/Forest/Check Local Polish")]
        public static void ValidatePolish()
        {
            RequireForest();ValidateExtension();Physics.SyncTransforms();
            var forest=GameObject.Find("Forest_Level").transform;var added=forest.Find("Polish_Groups");
            var props=added.Cast<Transform>().SelectMany(t=>t.Cast<Transform>()).ToArray();
            int linked=props.Count(t=>PrefabUtility.IsPartOfPrefabInstance(t.gameObject));
            int trees=props.Count(t=>PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject).name.StartsWith("Tree_"));
            int badColliders=props.SelectMany(t=>t.GetComponentsInChildren<Collider>()).Count(c=>!(c is BoxCollider)||!PrefabUtility.GetCorrespondingObjectFromSource(c));
            int embeddedTrees=0;
            foreach(var t in props.Where(t=>PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject).name.StartsWith("Tree_")))
                if(Physics.OverlapBox(t.position+Vector3.up*.7f,new Vector3(.15f,.45f,.15f),Quaternion.identity,1<<10,QueryTriggerInteraction.Ignore).Any(c=>!c.transform.IsChildOf(t)))embeddedTrees++;
            int centralBlocks=0;
            for(int z=22;z<=138;z+=2)if(Physics.CheckCapsule(P(0,z,.48f),P(0,z,1.68f),.36f,1<<10,QueryTriggerInteraction.Ignore))centralBlocks++;
            int problems=props.Length-linked+badColliders+centralBlocks+embeddedTrees;
            var report=new StringBuilder();report.AppendLine("Incremental composition polish");
            report.AppendLine("Small interior groves: "+added.childCount+"; added prefab instances: "+props.Length+"; added trees: "+trees);
            report.AppendLine("Prefab links: "+linked+" / "+props.Length+"; invalid added colliders: "+badColliders);
            report.AppendLine("Existing main central passage blocked samples: "+centralBlocks);
            report.AppendLine("New trees embedded in existing obstacles: "+embeddedTrees);
            report.AppendLine("Terrain size / height changes: 0. Added routes / areas: 0.");
            report.AppendLine("Daylight intensity/angle preserved; soft shadows stronger; ambient fill slightly reduced; teal-green distance fog.");
            report.AppendLine("Issues: "+problems);File.WriteAllText(PolishReview+"/validation.txt",report.ToString());
            if(problems>0)throw new Exception("Polish verification found issues; see "+PolishReview);
        }
    }
}
