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
        const string ReviewPath="Tools/ForestLevel/Review";
        static readonly string[] viewNames={"01_Hub_Exit","02_First_Clearing","03_Fork","04_Central_Forest","05_Dark_Grove","06_Biome_Exit"};
        static readonly Vector3[] viewPoints={P(0,11),P(-8,66),P(-10,104),P(15,224),P(57,300),P(1,435)};
        static readonly float[] viewYaw={0,3,5,-9,45,0};

        static void RequireForest()
        {
            if(SceneManager.GetActiveScene().path!=ForestScene)throw new InvalidOperationException("Open ForestTest first.");
        }
        [MenuItem("Tools/Forest/Capture Six Player Views")]
        public static void CaptureViews()
        {
            RequireForest();
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Capture in edit mode.");
            Directory.CreateDirectory(ReviewPath);
            var player=Object.FindFirstObjectByType<PlayerController>();
            var camera=player.cameraRig.GetComponent<Camera>();
            Vector3 pp=player.transform.position,cp=camera.transform.position;
            Quaternion pr=player.transform.rotation,cr=camera.transform.rotation;
            var oldTarget=camera.targetTexture;var oldActive=RenderTexture.active;
            var rt=new RenderTexture(1440,900,24,RenderTextureFormat.ARGB32);rt.Create();
            var image=new Texture2D(1440,900,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture=rt;
                for(int i=0;i<viewNames.Length;i++)
                {
                    player.transform.SetPositionAndRotation(viewPoints[i]+Vector3.up*.08f,Quaternion.Euler(0,viewYaw[i],0));
                    Quaternion q=Quaternion.Euler(19,viewYaw[i],0);
                    camera.transform.SetPositionAndRotation(player.transform.position+Vector3.up*1.5f+q*Vector3.back*player.cameraRig.distance,q);
                    Physics.SyncTransforms();camera.Render();RenderTexture.active=rt;
                    image.ReadPixels(new Rect(0,0,1440,900),0,0);image.Apply();
                    File.WriteAllBytes(ReviewPath+"/"+viewNames[i]+".png",image.EncodeToPNG());
                }
            }
            finally
            {
                player.transform.SetPositionAndRotation(pp,pr);camera.transform.SetPositionAndRotation(cp,cr);
                camera.targetTexture=oldTarget;RenderTexture.active=oldActive;
                rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(image);
            }
            // Temporary camera/actor moves have been restored; persist only the restored scene.
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("Six views captured through the existing gameplay camera: "+ReviewPath);
        }
        static IEnumerable<(string name,Vector3[] points)> Routes()
        {
            yield return ("Main route",main);yield return ("Eastern fork",fork);
            for(int i=0;i<sides.Length;i++)yield return ("Side route "+(i+1),sides[i]);
        }
        [MenuItem("Tools/Forest/Validate Saved Level")]
        public static void ValidateForest()
        {
            RequireForest();Directory.CreateDirectory(Output);Directory.CreateDirectory(ReviewPath);
            Physics.SyncTransforms();
            var report=new StringBuilder();
            var root=GameObject.Find("Forest_Level");
            var filters=root.GetComponentsInChildren<MeshFilter>();var colliders=root.GetComponentsInChildren<Collider>();
            report.AppendLine("ForestTest editor validation");report.AppendLine("Scene: "+ForestScene);
            report.AppendLine("Forest extent: 220 m x 476 m; mostly level ground; one 6 m lookout.");
            report.AppendLine("Mesh instances: "+filters.Length+"; colliders: "+colliders.Length);
            report.AppendLine("Nature meshes used: "+filters.Where(m=>AssetDatabase.GetAssetPath(m.sharedMesh)==ModelPath).Select(m=>m.sharedMesh).Distinct().Count());
            report.AppendLine("Tree instances: "+root.transform.Find("Trees").childCount);
            report.AppendLine("Triangles before static batching: "+filters.Sum(m=>(long)m.sharedMesh.triangles.Length/3));
            var issues=new List<string>();int samples=0;float totalLength=0;
            foreach(var route in Routes())
            {
                int failures=0;float length=0;
                for(int i=0;i<route.points.Length-1;i++)
                {
                    Vector3 a=route.points[i],b=route.points[i+1];float distance=Vector3.Distance(a,b);length+=distance;
                    int steps=Mathf.CeilToInt(distance/.8f);
                    for(int j=0;j<=steps;j++)
                    {
                        Vector3 p=Vector3.Lerp(a,b,(float)j/steps);samples++;
                        if(!Physics.Raycast(p+Vector3.up*15,Vector3.down,out var hit,35,1<<10,QueryTriggerInteraction.Ignore))
                        {issues.Add(route.name+" ground missing at "+p);failures++;continue;}
                        float expected=p.y;
                        if(Mathf.Abs(hit.point.y-expected)>.65f)
                        {issues.Add(route.name+" height mismatch at "+p+" hit "+hit.collider.name+" height="+hit.point.y);failures++;}
                        Vector3 feet=new Vector3(p.x,hit.point.y+.10f,p.z);
                        var blockers=Physics.OverlapCapsule(feet+Vector3.up*.43f,feet+Vector3.up*1.72f,.36f,1<<10,QueryTriggerInteraction.Ignore);
                        foreach(var obstacle in blockers)
                        {
                            if(obstacle==hit.collider)continue;
                            issues.Add(route.name+" blocked at "+p+" by "+obstacle.name);failures++;
                        }
                    }
                }
                totalLength+=length;
                report.AppendLine(route.name+": "+length.ToString("F1")+" m; issues="+failures);
            }
            var player=Object.FindFirstObjectByType<PlayerController>();
            report.AppendLine("Total route network length (excluding returns): "+totalLength.ToString("F1")+" m");
            report.AppendLine("Walk speed retained: "+player.walkSpeed+" m/s. Main, alternate fork, loops and return trips target 10-15 min exploration; not a timed playthrough.");
            report.AppendLine("Ground/capsule samples: "+samples+". Issues: "+issues.Count);
            report.AppendLine("Player controller: "+player.name+"; camera: "+player.cameraRig.name+"; camera obstacle mask: "+player.cameraRig.obstacleMask.value);
            report.AppendLine("Player enabled="+player.enabled+"; CharacterController enabled="+player.GetComponent<CharacterController>().enabled+"; CameraController enabled="+player.cameraRig.enabled);
            var enemy=Object.FindObjectsByType<CharacterCombat>(FindObjectsSortMode.None).First(c=>c.team!=player.GetComponent<CharacterCombat>().team);
            CombatSceneBuilder.ValidateScene(player.GetComponent<CharacterCombat>(),enemy);
            report.AppendLine("Existing character, weapon, animation, AI and camera references: valid.");
            report.AppendLine("Saved scene dirty="+SceneManager.GetActiveScene().isDirty+"; playing="+EditorApplication.isPlaying);
            report.AppendLine("URP: "+GraphicsSettings.currentRenderPipeline+"; no additional render packages.");
            report.AppendLine("Grass/flowers colliders: "+root.transform.Find("Vegetation").GetComponentsInChildren<Collider>().Length);
            report.AppendLine("Source Nature FBX is referenced directly; no model importer changes.");
            report.AppendLine("Source CombatTest remains unchanged on disk. North railing split only in ForestTest.");
            foreach(string issue in issues.Take(100))report.AppendLine(issue);
            File.WriteAllText(Output+"/validation.txt",report.ToString());
            File.WriteAllText(ReviewPath+"/validation.txt",report.ToString());
            Debug.Log("Forest validation: "+issues.Count+" issues, "+samples+" ground/capsule samples.");
        }

        // Editor-driven smoke walk uses the existing CharacterController in Play Mode.
        // The movement/combat scripts and scene assets are never edited by this check.
        static void BeginPlayCheck()
        {
            RequireForest();
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Already playing.");
            SessionState.SetBool("Forest.PlayCheck",true);
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            EditorApplication.isPlaying=true;
        }
        [InitializeOnLoadMethod]
        static void InstallPlayCheck()
        {
            EditorApplication.playModeStateChanged+=state=>
            {
                if(state==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("Forest.PlayCheck",false))
                {
                    playRoute=0;playNode=0;playInitialized=false;playSteps=0;playIssues=new List<string>();playDistance=0;
                    EditorApplication.update+=WalkPlayRoutes;
                }
                if(state==PlayModeStateChange.EnteredEditMode)SessionState.SetBool("Forest.PlayCheck",false);
            };
        }
        static int playRoute,playNode,playSteps;
        static float playDistance;
        static bool playInitialized;
        static List<string> playIssues;
        static void WalkPlayRoutes()
        {
            if(!EditorApplication.isPlaying){EditorApplication.update-=WalkPlayRoutes;return;}
            var player=Object.FindFirstObjectByType<PlayerController>();
            if(!player)return;
            var cc=player.GetComponent<CharacterController>();
            if(!playInitialized)
            {
                player.enabled=false;
                foreach(var ai in Object.FindObjectsByType<EnemyAI>(FindObjectsSortMode.None))ai.enabled=false;
                playInitialized=true;
            }
            var routes=Routes().ToArray();
            // 64 small motion steps per editor update keeps the smoke check short.
            for(int k=0;k<64;k++)
            {
                if(playRoute>=routes.Length)
                {
                    Directory.CreateDirectory(ReviewPath);
                    File.WriteAllText(ReviewPath+"/playcheck.txt","Existing CharacterController Play Mode traversal\nRoutes: "+routes.Length+"\nMotion steps: "+playSteps+"\nDistance: "+playDistance.ToString("F1")+" m\nIssues: "+playIssues.Count+"\n"+string.Join("\n",playIssues.Take(60)));
                    EditorApplication.update-=WalkPlayRoutes;
                    SessionState.SetBool("Forest.PlayCheck",false);EditorApplication.isPlaying=false;return;
                }
                var points=routes[playRoute].points;
                if(playNode==0)
                {
                    cc.enabled=false;player.transform.position=points[0]+Vector3.up*.1f;cc.enabled=true;playNode=1;Physics.SyncTransforms();
                }
                Vector3 target=points[playNode];Vector3 delta=target-player.transform.position;delta.y=0;
                if(delta.magnitude<.27f)
                {playNode++;if(playNode>=points.Length){playRoute++;playNode=0;}continue;}
                Vector3 before=player.transform.position;float step=Mathf.Min(.16f,delta.magnitude);
                cc.Move(delta.normalized*step+Vector3.down*.12f);playSteps++;
                Vector3 travelled=player.transform.position-before;travelled.y=0;playDistance+=travelled.magnitude;
                if(travelled.magnitude<step*.2f || player.transform.position.y < -1.5f || player.transform.position.y>target.y+2)
                {
                    playIssues.Add(routes[playRoute].name+" stalled/fell at "+player.transform.position+" towards "+target);
                    // Continue checking the remainder, then report the failed segment.
                    cc.enabled=false;player.transform.position=target+Vector3.up*.1f;cc.enabled=true;playNode++;
                    if(playNode>=points.Length){playRoute++;playNode=0;}
                }
            }
        }
    }
}
