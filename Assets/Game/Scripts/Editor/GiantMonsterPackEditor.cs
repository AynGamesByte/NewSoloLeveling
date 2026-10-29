using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    // Editor asset preparation only; never edits or opens the playable forest scene.
    [InitializeOnLoad]
    public static class GiantMonsterPackEditor
    {
        const string Models="Assets/Game/Art/Monsters/GiantMonsters";
        const string Materials="Assets/Game/Materials/Monsters/GiantMonsters";
        const string Controllers="Assets/Game/Animations/Monsters/GiantMonsters";
        const string Prefabs="Assets/Game/Prefabs/Monsters/GiantMonsters";
        static double nextPoll;
        static GiantMonsterPackEditor(){EditorApplication.update+=Poll;}
        static void Poll()
        {
            if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.timeSinceStartup<nextPoll)return;
            nextPoll=EditorApplication.timeSinceStartup+.6;
            const string command="Library/GiantMonsters.command";if(!File.Exists(command))return;
            string task=File.ReadAllText(command).Trim();File.Delete(command);
            try{if(task=="import")Import();else if(task=="inspect")Inspect();else throw new ArgumentException(task);File.WriteAllText("Tools/GiantMonsters/unity-status.txt",task+" OK");}
            catch(Exception ex){File.WriteAllText("Tools/GiantMonsters/unity-status.txt",ex.ToString());Debug.LogException(ex);}
        }
        [Serializable] class Pack{public Model[] models;public Swatch[] materials;}
        [Serializable] class Model{public string id,family;public int vertices,triangles,bones;public float[] size;public Clip[] clips;}
        [Serializable] class Clip{public string name;public float duration;public bool loop;}
        [Serializable] class Swatch{public string name;public float r,g,b,emission;}

        [MenuItem("Tools/Monsters/Import Giant Monster Pack")]
        public static void Import()
        {
            var pack=JsonUtility.FromJson<Pack>(File.ReadAllText("Tools/GiantMonsters/manifest.json"));
            foreach(var p in new[]{Materials,Controllers,Prefabs})Directory.CreateDirectory(p);AssetDatabase.Refresh();
            var palette=new Dictionary<string,Material>();
            foreach(var s in pack.materials)
            {
                string p=Materials+"/"+s.name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(p);
                if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,p);}
                var color=new Color(s.r,s.g,s.b,1).gamma;m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.08f);m.SetFloat("_Metallic",0);m.enableInstancing=true;
                if(s.emission>0){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",new Color(s.r,s.g,s.b)*s.emission);m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;}
                else{m.DisableKeyword("_EMISSION");m.SetColor("_EmissionColor",Color.black);}
                EditorUtility.SetDirty(m);palette[s.name]=m;
            }
            var report=new StringBuilder("Giant Monsters Unity asset validation\n");int totalClips=0;
            foreach(var data in pack.models)
            {
                string p=Models+"/"+data.id+".fbx";AssetDatabase.ImportAsset(p,ImportAssetOptions.ForceSynchronousImport);
                var importer=(ModelImporter)AssetImporter.GetAtPath(p);importer.animationType=ModelImporterAnimationType.Generic;importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
                importer.importAnimation=true;importer.addCollider=false;importer.importCameras=false;importer.importLights=false;importer.importBlendShapes=false;importer.isReadable=false;
                importer.animationCompression=ModelImporterAnimationCompression.KeyframeReduction;importer.animationRotationError=.10f;importer.animationPositionError=.10f;importer.animationScaleError=.10f;
                foreach(var s in palette)importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),s.Key),s.Value);
                var takes=importer.defaultClipAnimations;
                if(takes.Length!=9)throw new Exception(data.id+": Expected 9 embedded FBX takes; found "+takes.Length+" ("+string.Join(",",takes.Select(t=>t.name))+")");
                var settings=new List<ModelImporterClipAnimation>();
                foreach(var definition in data.clips)
                {
                    var take=takes.SingleOrDefault(t=>t.name==definition.name||t.name.EndsWith("|"+definition.name)||t.takeName==definition.name||t.takeName.EndsWith("|"+definition.name));
                    if(take==null)throw new Exception(data.id+" missing "+definition.name+" among "+string.Join(",",takes.Select(t=>t.name)));
                    take.name=definition.name;take.loopTime=definition.loop;take.loopPose=definition.loop;
                    take.lockRootRotation=true;take.lockRootHeightY=true;take.lockRootPositionXZ=true;take.keepOriginalOrientation=true;take.keepOriginalPositionY=true;take.keepOriginalPositionXZ=true;
                    settings.Add(take);
                }
                importer.clipAnimations=settings.ToArray();importer.SaveAndReimport();
                var model=AssetDatabase.LoadAssetAtPath<GameObject>(p);var clips=AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview__")).ToArray();
                if(clips.Length!=9)throw new Exception(data.id+": Imported clip count "+clips.Length);
                foreach(var c in clips)
                {
                    if(c.length<.1f||AnimationUtility.GetCurveBindings(c).Length<10)throw new Exception(data.id+" has invalid clip "+c.name);
                    var expected=data.clips.Single(t=>t.name==c.name);
                    if(Mathf.Abs(c.length-expected.duration)>.08f)throw new Exception(data.id+" duration mismatch "+c.name+" "+c.length+" expected "+expected.duration);
                }
                totalClips+=clips.Length;
                string ctrlPath=Controllers+"/"+data.id+".controller";var ctrl=AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
                if(!ctrl)
                {
                    ctrl=AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);int i=0;
                    foreach(var c in clips.OrderBy(c=>Array.FindIndex(data.clips,d=>d.name==c.name)))
                    {
                        var state=ctrl.layers[0].stateMachine.AddState(c.name,new Vector3((i%3)*240,(i/3)*90));state.motion=c;
                        if(c.name=="Idle")ctrl.layers[0].stateMachine.defaultState=state;i++;
                    }
                }
                var root=new GameObject(data.id);var instance=(GameObject)PrefabUtility.InstantiatePrefab(model);instance.transform.SetParent(root.transform,false);
                var animator=instance.GetComponentInChildren<Animator>();if(!animator||!animator.avatar||!animator.avatar.isValid)throw new Exception(data.id+": Invalid Generic avatar");
                animator.runtimeAnimatorController=ctrl;animator.applyRootMotion=false;
                foreach(var r in instance.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    r.shadowCastingMode=ShadowCastingMode.On;r.receiveShadows=true;r.updateWhenOffscreen=false;
                    if(r.sharedMaterials.Any(m=>!m||m.shader.name!="Universal Render Pipeline/Lit"))throw new Exception(data.id+": Incorrect material remap");
                }
                // Confirm the FBX unit conversion against the original Blender dimensions.
                var renderers=instance.GetComponentsInChildren<Renderer>();Bounds bounds=renderers[0].bounds;foreach(var r in renderers.Skip(1))bounds.Encapsulate(r.bounds);
                if(bounds.size.y<.2f||bounds.size.y>15)throw new Exception(data.id+": Unexpected imported metre scale "+bounds.size);
                var head=instance.GetComponentsInChildren<Transform>().FirstOrDefault(t=>t.name=="Head");
                var body=instance.GetComponentsInChildren<Transform>().FirstOrDefault(t=>t.name=="Body");
                if(head&&body&&head.position.z<body.position.z){instance.transform.localRotation=Quaternion.Euler(0,180,0);PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);}
                PrefabUtility.RecordPrefabInstancePropertyModifications(animator);PrefabUtility.SaveAsPrefabAsset(root,Prefabs+"/"+data.id+".prefab");Object.DestroyImmediate(root);
                report.AppendLine(data.id+": 9 clips; Generic avatar valid; size="+bounds.size.ToString("F2")+"; bones="+data.bones+"; triangles="+data.triangles);
            }
            AssetDatabase.SaveAssets();report.AppendLine("TOTAL: "+pack.models.Length+" models, "+totalClips+" clips. No gameplay scene changes.");
            File.WriteAllText("Tools/GiantMonsters/unity-validation.txt",report.ToString());
        }
        public static void Inspect()
        {
            var s=new StringBuilder();foreach(var p in AssetDatabase.FindAssets("t:Model",new[]{Models}).Select(AssetDatabase.GUIDToAssetPath))
            {s.AppendLine(p);var imp=(ModelImporter)AssetImporter.GetAtPath(p);foreach(var t in imp.defaultClipAnimations)s.AppendLine("TAKE "+t.name+" | "+t.takeName+" "+t.firstFrame+".."+t.lastFrame);}
            File.WriteAllText("Tools/GiantMonsters/unity-inspection.txt",s.ToString());
        }
    }
}
