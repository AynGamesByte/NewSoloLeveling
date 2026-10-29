using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static partial class ForestLevelBuilder
    {
        // One authored cleanup pass on this particular level; preserves all editable instances.
        static void RefineForest()
        {
            RequireForest();
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode.");
            groups.Clear();models.Clear();trunks.Clear();random=new System.Random(81028);
            var root=GameObject.Find("Forest_Level");
            foreach(Transform t in root.transform)groups[t.name]=t;
            foreach(var t in AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath).GetComponentsInChildren<Transform>())
                if(t.GetComponent<MeshFilter>())models[t.name]=t;
            serial=9000;PrepareMaterials();
            // Replace the fruit grove's old approach with one that skirts the first glade wall.
            foreach(var t in groups["SideAreas"].GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Optional trail 5 ")).ToArray())Object.DestroyImmediate(t.gameObject);
            Trail(sides[4],4.5f,groups["SideAreas"],"Optional trail 5");
            // Retain the rendered rock and its separate simple collider together during edits.
            var rockMeshes=groups["Rocks"].GetComponentsInChildren<MeshRenderer>().ToArray();
            foreach(var collider in groups["Rocks"].GetComponentsInChildren<BoxCollider>().ToArray())
            {
                if(collider.transform.childCount>0)continue;
                var closest=rockMeshes.OrderBy(m=>(m.bounds.center-collider.transform.position).sqrMagnitude).FirstOrDefault();
                if(closest && Vector3.Distance(closest.bounds.center,collider.transform.position)<.01f)
                    closest.transform.SetParent(collider.transform,true);
            }
            // Remove a few individual props whose physical footprint overlaps a reserved passage.
            int treesRemoved=0,rocksRemoved=0;
            foreach(Transform t in groups["Trees"].Cast<Transform>().ToArray())
            {
                var c=t.GetComponent<CapsuleCollider>();if(!c)continue;
                if(Routes().Any(r=>DistanceTo(t.position,r.points)<(r.name=="Main route"?5.3f:r.name=="Eastern fork"?4.2f:3.0f)+c.radius))
                {Object.DestroyImmediate(t.gameObject);treesRemoved++;}
            }
            foreach(var c in groups["Rocks"].GetComponentsInChildren<BoxCollider>().ToArray())
            {
                Vector3 p=c.transform.position;float radius=Mathf.Max(c.size.x,c.size.z)*.5f;
                if(Routes().Any(r=>DistanceTo(p,r.points)<(r.name=="Main route"?4.8f:r.name=="Eastern fork"?3.8f:2.8f)+radius))
                {Object.DestroyImmediate(c.gameObject);rocksRemoved++;}
            }
            // Large imported cliff silhouettes also receive straightforward collision proxies.
            foreach(var rr in groups["Cliffs"].GetComponentsInChildren<MeshRenderer>().Where(r=>r.name.StartsWith("Terrain_Cliff")).ToArray())
            {
                Bounds b=rr.bounds;
                bool hasProxy=groups["Cliffs"].GetComponentsInChildren<BoxCollider>().Any(c=>(c.bounds.center-b.center).sqrMagnitude<.1f);
                if(!hasProxy)AddRockCollider(rr.gameObject,.72f);
            }
            var seal=groups["Cliffs"].Find("G - next biome rock seal");
            if(seal)seal.position=P(0,512,12);
            if(!groups["Terrain"].Find("G - passage beyond gate"))Ground("G - passage beyond gate",0,498,22,31,0,grass,groups["Terrain"]);
            if(!groups["Cliffs"].Find("G - ancient stone lintel"))Box("G - ancient stone lintel",P(0,471,27),new Vector3(26,6,13),stone,groups["Cliffs"]);
            // Carry the side cliffs to the final threshold so the finite floor never has an open edge.
            foreach(int side in new[]{-1,1})
                if(!groups["Cliffs"].Find("G - threshold side "+side))Box("G - threshold side "+side,P(side*16.5f,497,11),new Vector3(11,25,38),stoneDark,groups["Cliffs"]);
            // Sparse low clumps on the margins of the three broad battle clearings.
            foreach(int ci in new[]{0,1,2})
                foreach(var offset in new[]{new Vector2(-.72f,.44f),new Vector2(.7f,.25f),new Vector2(.5f,-.65f)})
                {
                    Vector3 centre=clearing[ci]+new Vector3(offset.x*clearingRadii[ci].x,0,offset.y*clearingRadii[ci].y);
                    if(Routes().Any(r=>DistanceTo(centre,r.points)<5))continue;
                    for(int j=0;j<12;j++)
                    {
                        var q=Disk(2.3f);var p=centre+new Vector3(q.x,.04f,q.y);
                        var go=Place(j%3==0?"Grass_013":"Grass_010",p,R(.7f,1.15f),groups["Vegetation"],R(0,360));
                        go.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                }
            // Less oversized berry bushes, especially immediately beside the main path.
            foreach(var t in groups["Vegetation"].GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Bush_Berries")))
                t.localScale*=.68f;
            SetupLighting(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            FinishGeometry();
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
            File.WriteAllText(Output+"/refinement.txt","Removed route-overlapping props: "+treesRemoved+" trees, "+rocksRemoved+" rocks/logs.\n");
            ValidateForest();
        }

        static void FinishGeometryAndSave()
        {
            RequireForest();groups.Clear();
            foreach(Transform t in GameObject.Find("Forest_Level").transform)groups[t.name]=t;
            PrepareMaterials();FinishGeometry();
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
            ValidateForest();
        }
        static void FinishGeometry()
        {
            var shelf=groups["SideAreas"].Find("E - lookout shelf");
            shelf.localScale=new Vector3(29,3,38);
            var foundation=groups["Terrain"].Find("Forest continuous collision ground");
            foundation.position=P(0,266.5f,-1.5f);foundation.localScale=new Vector3(250,3,493);
            // Connected block cores close small diagonal cracks between the visible cliff modules.
            var cliffs=groups["Cliffs"];
            if(!cliffs.Find("Perimeter core west 00"))
            {
                foreach(int side in new[]{-1,1})
                {
                    string sideName=side<0?"west":"east";int index=0;
                    for(float z=14;z<484;z+=15)
                    {
                        float next=Mathf.Min(z+15,484);
                        var a=P(side*(Edge(z)+9),z);var b=P(side*(Edge(next)+9),next);
                        float height=z<50?16:27;
                        var go=Box("Perimeter core "+sideName+" "+(index++).ToString("00"),(a+b)*.5f+Vector3.up*(height*.5f-1),new Vector3(16,height,Vector3.Distance(a,b)+5),stoneDark,cliffs);
                        go.transform.rotation=Quaternion.LookRotation((b-a).normalized,Vector3.up);
                    }
                    Box("South forest return "+sideName,P(side*74,14,11),new Vector3(112,25,9),stoneDark,cliffs);
                }
            }
        }
    }
}
