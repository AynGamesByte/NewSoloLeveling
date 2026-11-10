using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static partial class PrismHubBuilder
    {
        // Static world labels share one font mesh per module. Their source TextMesh fields stay editable.
        static void BakeSigns(Transform root,string name)
        {
            var old=root.Find("Baked_Signs");if(old)Object.DestroyImmediate(old.gameObject);
            var sources=root.GetComponentsInChildren<TextMesh>(true).Where(t=>!Nested(t.transform,root)
                &&!t.GetComponentsInParent<Transform>(true).Any(a=>a!=root&&a.name=="Closed_Seal"))
                .OrderBy(t=>t.name=="Ink shadow"?0:1).ToArray();
            if(sources.Length==0)return;
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var colors=new List<Color32>();var indices=new List<int>();
            foreach(var text in sources)
            {
                float scale=text.characterSize*.1f;string[] lines=text.text.Split('\n');float lineHeight=text.font.lineHeight*scale*text.lineSpacing;
                Matrix4x4 matrix=root.worldToLocalMatrix*text.transform.localToWorldMatrix;
                for(int line=0;line<lines.Length;line++)
                {
                    float width=0,minY=float.MaxValue,maxY=float.MinValue;
                    foreach(char c in lines[line])if(text.font.GetCharacterInfo(c,out var ci))
                    {width+=ci.advance*scale;if(ci.maxY>ci.minY){minY=Mathf.Min(minY,ci.minY*scale);maxY=Mathf.Max(maxY,ci.maxY*scale);}}
                    if(minY==float.MaxValue){minY=0;maxY=0;}
                    float x=-width*.5f,y=-(minY+maxY)*.5f+((lines.Length-1)*.5f-line)*lineHeight;
                    foreach(char c in lines[line])
                    {
                        if(!text.font.GetCharacterInfo(c,out var ci))continue;
                        if(ci.maxX>ci.minX&&ci.maxY>ci.minY)
                        {
                            int n=vertices.Count;float left=x+ci.minX*scale,right=x+ci.maxX*scale,bottom=y+ci.minY*scale,top=y+ci.maxY*scale;
                            vertices.Add(matrix.MultiplyPoint3x4(new Vector3(left,bottom,0)));vertices.Add(matrix.MultiplyPoint3x4(new Vector3(left,top,0)));
                            vertices.Add(matrix.MultiplyPoint3x4(new Vector3(right,top,0)));vertices.Add(matrix.MultiplyPoint3x4(new Vector3(right,bottom,0)));
                            uv.Add(ci.uvBottomLeft);uv.Add(ci.uvTopLeft);uv.Add(ci.uvTopRight);uv.Add(ci.uvBottomRight);
                            for(int i=0;i<4;i++)colors.Add(text.color);
                            indices.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
                        }
                        x+=ci.advance*scale;
                    }
                }
                text.GetComponent<MeshRenderer>().enabled=false;
            }
            string path=Root+"/Meshes/"+name+"_Signs.asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(!mesh){mesh=new Mesh{name=name+"_Signs"};AssetDatabase.CreateAsset(mesh,path);}
            mesh.Clear();mesh.indexFormat=IndexFormat.UInt32;mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetColors(colors);mesh.SetTriangles(indices,0);mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
            var target=G(root,"Baked_Signs");target.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=target.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=fontMaterial;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;renderer.lightProbeUsage=LightProbeUsage.Off;renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
        }
    }
}
