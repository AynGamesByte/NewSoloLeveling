using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static partial class ForestLevelBuilder
    {
        [MenuItem("Tools/Forest/Capture Borders and Conifer Area")]
        public static void CaptureExtensionViews()
        {
            CaptureViewSet(ExtensionReview,new[]{"01_Asset_Borders","02_Conifer_Passage","03_Rocky_Conifer_Forest"},new[]{P(0,18),P(-22,156),P(-22,195)},new[]{0f,0f,0f});
        }
        [MenuItem("Tools/Forest/Check Conifer Extension")]
        public static void ValidateExtension()
        {
            RequireForest();ValidateForest();Physics.SyncTransforms();Directory.CreateDirectory(ExtensionReview);
            var forest=GameObject.Find("Forest_Level").transform;var extension=forest.Find("RockyConiferForest");
            var report=new StringBuilder();report.AppendLine("Asset borders and rocky conifer continuation");
            report.AppendLine("Original ground and composition retained. New ground 88 x 96 m: X -66..22, Z 175..271.");
            report.AppendLine("Opened Far rock silhouette 1 at X=-22, Z=168. Passage clearance about 18 m after corner rocks.");
            int failures=forest.Find("Cliffs/Far rock silhouette 1")?1:0;
            foreach(var name in new[]{"Trees","Rocks","Vegetation"})report.AppendLine("New "+name+": "+extension.Find(name).childCount);
            report.AppendLine("New trees on original side/entrance walls: "+forest.Find("CliffTrees").childCount);
            var borderRoots=forest.Find("Cliffs").Cast<Transform>().Concat(extension.Find("Cliffs").Cast<Transform>()).ToArray();
            int linkedBorders=borderRoots.Count(t=>PrefabUtility.IsPartOfPrefabInstance(t.gameObject));
            int primitiveBorders=borderRoots.SelectMany(t=>t.GetComponentsInChildren<MeshFilter>()).Count(m=>AssetDatabase.GetAssetPath(m.sharedMesh)!=ModelPath);
            report.AppendLine("Boundary pieces: "+borderRoots.Length+"; prefab-linked: "+linkedBorders+"; meshes outside original Nature FBX: "+primitiveBorders);
            failures+=borderRoots.Length-linkedBorders+primitiveBorders;
            var allColliders=borderRoots.SelectMany(t=>t.GetComponentsInChildren<Collider>()).ToArray();
            report.AppendLine("Boundary colliders: "+allColliders.Length+"; all BoxCollider from prefab="+allColliders.All(c=>c is BoxCollider&&PrefabUtility.GetCorrespondingObjectFromSource(c)));
            var floors=forest.Find("Terrain").GetComponentsInChildren<Collider>().Concat(extension.Find("Terrain").GetComponentsInChildren<Collider>()).ToArray();
            var floorSet=new HashSet<Collider>(floors);
            const int nx=19,nz=21;var free=new bool[nx,nz];int holes=0,walkable=0;
            for(int x=0;x<nx;x++)for(int z=0;z<nz;z++)
            {
                var p=P(-58+x*4,183+z*4);var ray=new Ray(p+Vector3.up*3,Vector3.down);
                if(!floors.Any(c=>c.Raycast(ray,out _,6)))holes++;
                var hits=Physics.OverlapBox(p+Vector3.up*1.13f,new Vector3(.4f,.97f,.4f),Quaternion.identity,1<<10,QueryTriggerInteraction.Ignore);
                free[x,z]=!hits.Any(c=>!floorSet.Contains(c));if(free[x,z])walkable++;
            }
            var visited=new HashSet<Vector2Int>();var queue=new Queue<Vector2Int>();var start=new Vector2Int(9,0);
            if(free[start.x,start.y]){visited.Add(start);queue.Enqueue(start);}
            var directions=new[]{Vector2Int.left,Vector2Int.right,Vector2Int.up,Vector2Int.down};
            while(queue.Count>0)
            {
                var p=queue.Dequeue();foreach(var d in directions){var n=p+d;if(n.x<0||n.x>=nx||n.y<0||n.y>=nz||!free[n.x,n.y]||visited.Contains(n))continue;visited.Add(n);queue.Enqueue(n);}
            }
            int gateProblems=0;
            for(int z=155;z<=186;z++)
            {
                var p=P(-22,z);var ray=new Ray(p+Vector3.up*3,Vector3.down);
                if(!floors.Any(c=>c.Raycast(ray,out _,6)))gateProblems++;
                if(Physics.OverlapBox(p+Vector3.up*1.13f,new Vector3(.4f,.97f,.4f),Quaternion.identity,1<<10,QueryTriggerInteraction.Ignore).Any(c=>!floorSet.Contains(c)))gateProblems++;
            }
            report.AppendLine("Conifer ground samples: "+nx*nz+"; holes="+holes+"; free="+walkable+"; connected="+visited.Count);
            report.AppendLine("Gate ground/clearance issues: "+gateProblems);
            failures+=holes+(walkable-visited.Count)+gateProblems;
            report.AppendLine("Issues: "+failures);File.WriteAllText(ExtensionReview+"/validation.txt",report.ToString());
            if(failures>0)throw new Exception("Conifer validation found issues. See "+ExtensionReview+"/validation.txt");
        }
    }
}
