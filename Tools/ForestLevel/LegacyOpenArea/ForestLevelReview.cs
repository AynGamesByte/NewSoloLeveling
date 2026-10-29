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
    public static partial class ForestLevelBuilder
    {
        [MenuItem("Tools/Forest/Capture Three Game Camera Views")]
        public static void CaptureViews()
        {
            RequireForest();Directory.CreateDirectory(ReviewPath);
            var player=Object.FindFirstObjectByType<PlayerController>();var camera=player.cameraRig.GetComponent<Camera>();
            var pp=player.transform.position;var pr=player.transform.rotation;var cp=camera.transform.position;var cr=camera.transform.rotation;
            var previousTarget=camera.targetTexture;var previousActive=RenderTexture.active;
            var target=new RenderTexture(1440,900,24);target.Create();var pixels=new Texture2D(1440,900,TextureFormat.RGB24,false);
            string[] names={"01_Hub_Entrance","02_Open_Forest","03_Forest_End"};
            Vector3[] positions={P(0,11),P(-6,65),P(6,128)};float[] yaws={0,18,-8};
            try
            {
                camera.targetTexture=target;
                for(int i=0;i<positions.Length;i++)
                {
                    player.transform.SetPositionAndRotation(positions[i]+Vector3.up*.08f,Quaternion.Euler(0,yaws[i],0));
                    var q=Quaternion.Euler(19,yaws[i],0);
                    camera.transform.SetPositionAndRotation(player.transform.position+Vector3.up*1.5f+q*Vector3.back*player.cameraRig.distance,q);
                    Physics.SyncTransforms();camera.Render();RenderTexture.active=target;
                    pixels.ReadPixels(new Rect(0,0,1440,900),0,0);pixels.Apply();
                    File.WriteAllBytes(ReviewPath+"/"+names[i]+".png",pixels.EncodeToPNG());
                }
            }
            finally
            {
                player.transform.SetPositionAndRotation(pp,pr);camera.transform.SetPositionAndRotation(cp,cr);
                camera.targetTexture=previousTarget;RenderTexture.active=previousActive;target.Release();Object.DestroyImmediate(target);Object.DestroyImmediate(pixels);
            }
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        }

        [MenuItem("Tools/Forest/Check Open Area")]
        public static void ValidateForest()
        {
            RequireForest();Directory.CreateDirectory(ReviewPath);Physics.SyncTransforms();
            var root=GameObject.Find("Forest_Level").transform;var report=new StringBuilder();
            report.AppendLine("ForestTest: simple open PvE area");
            report.AppendLine("Ground: 112 x 156 m, X -56..56, Z 13..169; usable interior approximately 100 x 150 m.");
            foreach(var name in new[]{"Trees","Rocks","Vegetation","Details"})report.AppendLine(name+": "+root.Find(name).childCount);
            report.AppendLine("Cliff blocks: "+root.Find("Cliffs").childCount+"; ground blocks: "+root.Find("Terrain").childCount);
            var props=new[]{"Trees","Rocks","Vegetation","Details"}.SelectMany(n=>root.Find(n).Cast<Transform>()).ToArray();
            int prefabLinks=props.Count(t=>PrefabUtility.IsPartOfPrefabInstance(t.gameObject));
            var colliders=props.SelectMany(t=>t.GetComponentsInChildren<Collider>()).ToArray();
            int inherited=colliders.Count(c=>PrefabUtility.GetCorrespondingObjectFromSource(c)!=null);
            report.AppendLine("Nature prefab instances: "+prefabLinks+" / "+props.Length);
            report.AppendLine("Nature colliders: "+colliders.Length+"; inherited from prefab: "+inherited+"; CapsuleCollider: "+root.GetComponentsInChildren<CapsuleCollider>().Length);
            report.AppendLine("Tree heights: "+root.Find("Trees").Cast<Transform>().Min(t=>t.GetComponentInChildren<Renderer>().bounds.size.y).ToString("F1")+" .. "+root.Find("Trees").Cast<Transform>().Max(t=>t.GetComponentInChildren<Renderer>().bounds.size.y).ToString("F1")+" m.");
            var floor=root.Find("Terrain").GetComponentInChildren<BoxCollider>();
            // One coarse floor/clearance sweep and flood fill, with tree/rock footprints excluded.
            const int nx=23,nz=35;var free=new bool[nx,nz];int holes=0,walkable=0;
            for(int x=0;x<nx;x++)for(int z=0;z<nz;z++)
            {
                var p=P(-44+x*4,24+z*4);
                if(!floor.Raycast(new Ray(p+Vector3.up*3,Vector3.down),out var hit,6)||Mathf.Abs(hit.point.y)>.05f)holes++;
                var hits=Physics.OverlapBox(p+Vector3.up*1.13f,new Vector3(.4f,.97f,.4f),Quaternion.identity,1<<10,QueryTriggerInteraction.Ignore);
                free[x,z]=!hits.Any(c=>c!=floor);if(free[x,z])walkable++;
            }
            var queue=new Queue<Vector2Int>();var visited=new HashSet<Vector2Int>();
            var start=new Vector2Int(11,0);if(free[start.x,start.y]){visited.Add(start);queue.Enqueue(start);}
            var directions=new[]{Vector2Int.left,Vector2Int.right,Vector2Int.up,Vector2Int.down};
            while(queue.Count>0)
            {
                var p=queue.Dequeue();foreach(var d in directions){var n=p+d;if(n.x<0||n.x>=nx||n.y<0||n.y>=nz||!free[n.x,n.y]||visited.Contains(n))continue;visited.Add(n);queue.Enqueue(n);}
            }
            report.AppendLine("Floor sweep: "+nx*nz+" samples; holes: "+holes+"; free samples: "+walkable+"; connected to entrance: "+visited.Count);
            var player=Object.FindFirstObjectByType<PlayerController>();
            var enemy=Object.FindObjectsByType<CharacterCombat>(FindObjectsSortMode.None).First(c=>c.team!=player.GetComponent<CharacterCombat>().team);
            CombatSceneBuilder.ValidateScene(player.GetComponent<CharacterCombat>(),enemy);
            report.AppendLine("Existing character/combat/camera references: valid; Player enabled="+player.enabled+"; CameraController enabled="+player.cameraRig.enabled);
            report.AppendLine("Scene dirty="+SceneManager.GetActiveScene().isDirty+"; playing="+EditorApplication.isPlaying);
            int failures=holes+(walkable-visited.Count)+(props.Length-prefabLinks)+(colliders.Length-inherited);
            report.AppendLine("Issues: "+failures);
            File.WriteAllText(ReviewPath+"/validation.txt",report.ToString());
            if(failures>0)throw new Exception("Open area validation found issues; see "+ReviewPath+"/validation.txt");
        }

        static readonly Vector3[] smokeWalk={P(0,-3),P(4,8),P(0,18),P(0,40),P(-27,46),P(-27,82),P(0,97),P(27,105),P(27,142),P(0,145),P(-27,146),P(-27,116),P(0,100),P(0,18)};
        static int smokeNode,smokeSteps;static bool smokeStarted;static List<string> smokeIssues;
        static void BeginPlayCheck()
        {
            RequireForest();EditorSceneManager.SaveScene(SceneManager.GetActiveScene());SessionState.SetBool("Forest.OpenSmoke",true);EditorApplication.isPlaying=true;
        }
        [InitializeOnLoadMethod]
        static void InstallSmokeCheck()
        {
            EditorApplication.playModeStateChanged+=state=>
            {
                if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("Forest.OpenSmoke",false))
                {smokeNode=1;smokeSteps=0;smokeStarted=false;smokeIssues=new List<string>();EditorApplication.update+=SmokeTick;}
                if(state==PlayModeStateChange.EnteredEditMode)SessionState.SetBool("Forest.OpenSmoke",false);
            };
        }
        static void SmokeTick()
        {
            if(!EditorApplication.isPlaying){EditorApplication.update-=SmokeTick;return;}
            var player=Object.FindFirstObjectByType<PlayerController>();if(!player)return;
            var cc=player.GetComponent<CharacterController>();
            if(!smokeStarted)
            {
                player.enabled=false;foreach(var ai in Object.FindObjectsByType<EnemyAI>(FindObjectsSortMode.None))ai.enabled=false;
                cc.enabled=false;player.transform.position=smokeWalk[0]+Vector3.up*.1f;cc.enabled=true;Physics.SyncTransforms();smokeStarted=true;
            }
            for(int i=0;i<64;i++)
            {
                if(smokeNode>=smokeWalk.Length)
                {
                    File.WriteAllText(ReviewPath+"/playcheck.txt","Existing CharacterController, Play Mode\nHub exit + one continuous loop across the open ground\nMotion steps: "+smokeSteps+"\nIssues: "+smokeIssues.Count+"\n"+string.Join("\n",smokeIssues));
                    EditorApplication.update-=SmokeTick;SessionState.SetBool("Forest.OpenSmoke",false);EditorApplication.isPlaying=false;return;
                }
                Vector3 delta=smokeWalk[smokeNode]-player.transform.position;delta.y=0;
                if(delta.magnitude<.25f){smokeNode++;continue;}
                var before=player.transform.position;cc.Move(delta.normalized*.16f+Vector3.down*.12f);smokeSteps++;
                var moved=player.transform.position-before;moved.y=0;
                if(moved.magnitude<.035f||player.transform.position.y< -1)
                {
                    smokeIssues.Add("Stalled/fell at "+player.transform.position+" toward "+smokeWalk[smokeNode]);
                    cc.enabled=false;player.transform.position=smokeWalk[smokeNode]+Vector3.up*.1f;cc.enabled=true;smokeNode++;
                }
            }
        }
    }
}
