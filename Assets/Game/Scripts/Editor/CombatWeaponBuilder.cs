using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static class CombatWeaponBuilder
    {
        public const string SocketName = "Trident · RightHand socket";

        // The socket is at the palm; a separate child compensates the OBJ's scene origin.
        public static void Configure(GameObject actor, CombatRigData rig)
        {
            var mount = rig.weaponVisual;
            if (!mount || !mount.model) throw new InvalidOperationException("Assign Weapon Model in TridentRig.");
            var animation = actor.GetComponent<CombatAnimationController>();
            var detection = actor.GetComponent<HitDetection>();
            var hand = animation.animator.GetComponentsInChildren<Transform>(true).Single(t => t.name == "RightHand");
            foreach (var child in hand.Cast<Transform>().Where(t => t.name.Contains("RightHand socket")).ToArray()) Object.DestroyImmediate(child.gameObject);
            var socket = new GameObject(SocketName).transform; socket.SetParent(hand, false);
            float inverseBoneScale = 1 / Mathf.Abs(hand.lossyScale.x);
            float sourceUnitScale = Mathf.Abs(animation.animator.transform.lossyScale.x) * rig.weaponVisual.scaleMultiplier;
            socket.localScale = Vector3.one * inverseBoneScale;
            socket.localPosition = rig.weaponVisual.gripOffset * inverseBoneScale;
            socket.localRotation = Quaternion.Euler(rig.weaponVisual.gripEulerAngles);
            var geometry = new GameObject("Geometry · source origin compensation").transform; geometry.SetParent(socket, false);
            geometry.localScale = Vector3.one * sourceUnitScale;
            geometry.localPosition = -rig.weaponVisual.gripPoint * sourceUnitScale;
            var mesh = (GameObject)PrefabUtility.InstantiatePrefab(rig.weaponVisual.model, geometry);
            mesh.name = "Trident OBJ";
            foreach (var renderer in mesh.GetComponentsInChildren<Renderer>())
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (rig.weaponVisual.materialOverride) materials[i] = rig.weaponVisual.materialOverride;
                    else if (!materials[i] || !materials[i].HasProperty("_BaseMap") || !materials[i].GetTexture("_BaseMap")) materials[i] = BlueMetal();
                }
                renderer.sharedMaterials = materials;
            }
            // Mesh-only OBJ is visual; contact is sampled explicitly by HitDetection.
            foreach (var collider in mesh.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(collider);
            var bladeBase = new GameObject("Blade Base").transform; bladeBase.SetParent(socket, false);
            bladeBase.localPosition = (rig.weaponVisual.damageBasePoint - rig.weaponVisual.gripPoint) * sourceUnitScale;
            var bladeTip = new GameObject("Blade Tip").transform; bladeTip.SetParent(socket, false);
            bladeTip.localPosition = (rig.weaponVisual.tipPoint - rig.weaponVisual.gripPoint) * sourceUnitScale;
            var trail = bladeTip.gameObject.AddComponent<TrailRenderer>();
            trail.time = .13f; trail.startWidth = .1f; trail.endWidth = 0; trail.minVertexDistance = .06f;
            trail.sharedMaterial = CombatSceneBuilder.UnlitMaterial("WeaponTrail", new Color(.5f, .82f, 1));
            trail.startColor = new Color(.45f, .8f, 1, .75f); trail.endColor = new Color(.45f, .8f, 1, 0); trail.emitting = false;
            detection.bladeBase = bladeBase; detection.bladeTip = bladeTip; detection.trail = trail;
            detection.bladeRadius = rig.weaponVisual.hitRadius * sourceUnitScale;
            detection.targetMask = detection.targetMask.value | (1 << 9);
            detection.environmentMask = detection.environmentMask.value | (1 << 10);
            var switcher = actor.GetComponent<WeaponSwitcher>();
            if (switcher) { switcher.initialWeaponRoot = socket.gameObject; switcher.trailMaterial = trail.sharedMaterial; EditorUtility.SetDirty(switcher); }
            EditorUtility.SetDirty(detection);
        }

        static Material BlueMetal()
        {
            const string path = CombatProjectPaths.Root + "/Materials/Weapons/TridentBlueMetal.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.name = "TridentBlueMetal"; material.SetColor("_BaseColor", new Color(.16f, .53f, .69f));
            material.SetFloat("_Metallic", .7f); material.SetFloat("_Smoothness", .6f);
            AssetDatabase.CreateAsset(material, path); return material;
        }

        [MenuItem("Tools/Combat/Update Weapon From TridentRig")]
        public static void ApplyToPrototype()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode before updating weapons.");
            var rig = CombatRigImportChecks.LoadRig();
            var scene = SceneManager.GetActiveScene();
            if (scene.path != CombatSceneBuilder.ScenePath) throw new InvalidOperationException("Open CombatTest before updating its weapons.");
            // Preserve current scene edits before updating prefab instances.
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save CombatTest.");
            if (!File.Exists("Library/CombatTest.beforeWeaponFit.unity")) File.Copy(scene.path, "Library/CombatTest.beforeWeaponFit.unity");
            foreach (var path in new[] { "/Prefabs/Characters/Player.prefab", "/Prefabs/Characters/TrainingSentinel.prefab" })
            {
                string fullPath = CombatSceneBuilder.Root + path;
                var actor = PrefabUtility.LoadPrefabContents(fullPath);
                try
                {
                    Configure(actor, rig);
                    PrefabUtility.SaveAsPrefabAsset(actor, fullPath, out bool success);
                    if (!success) throw new IOException("Could not save " + fullPath);
                }
                finally { PrefabUtility.UnloadPrefabContents(actor); }
            }
            foreach (var actor in scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<CharacterCombat>(true)))
            {
                if (!PrefabUtility.IsPartOfPrefabInstance(actor)) Configure(actor.gameObject, rig);
                var animation = actor.GetComponent<CombatAnimationController>();
                var hand = animation.animator.GetComponentsInChildren<Transform>(true).Single(t => t.name == "RightHand");
                var socket = hand.Find(SocketName);
                if (!socket) throw new InvalidOperationException(actor.name + ": weapon prefab did not update.");
                var detection = actor.GetComponent<HitDetection>();
                detection.bladeBase = socket.Find("Blade Base"); detection.bladeTip = socket.Find("Blade Tip"); detection.trail = detection.bladeTip.GetComponent<TrailRenderer>();
                detection.bladeRadius = rig.weaponVisual.hitRadius * Mathf.Abs(animation.animator.transform.lossyScale.x) * rig.weaponVisual.scaleMultiplier;
                detection.targetMask = detection.targetMask.value | (1 << 9);
                detection.environmentMask = detection.environmentMask.value | (1 << 10);
                if (PrefabUtility.IsPartOfPrefabInstance(actor)) PrefabUtility.RecordPrefabInstancePropertyModifications(detection);
                EditorUtility.SetDirty(detection);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save updated CombatTest.");
            File.WriteAllText("Library/WeaponFit.applied.txt", "Both actor prefabs and CombatTest now use " + AssetDatabase.GetAssetPath(rig.weaponVisual.model));
        }

        [MenuItem("Tools/Combat/Preview Trident Grip")]
        public static void CaptureFittingViews()
        {
            var rig = CombatRigImportChecks.LoadRig();
            var originalScene = SceneManager.GetActiveScene();
            var previewScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(previewScene);
            var texture = new RenderTexture(1200, 800, 24);
            var output = new StringBuilder();
            try
            {
                var actor = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CombatProjectPaths.PlayerPrefab));
                actor.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                foreach (var t in actor.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 31;
                var animation = actor.GetComponent<CombatAnimationController>(); animation.animator.enabled = false;
                foreach (var trail in actor.GetComponentsInChildren<TrailRenderer>(true)) { trail.Clear(); trail.enabled = false; }
                // Imported bind pose, matching the supplied reference with arms down.
                foreach (var source in rig.model.GetComponentsInChildren<Transform>(true))
                {
                    string path = AnimationUtility.CalculateTransformPath(source, rig.model.transform);
                    if (path.Length == 0) continue;
                    var destination = animation.animator.transform.Find(path);
                    if (!destination) continue;
                    destination.localPosition = source.localPosition; destination.localRotation = source.localRotation; destination.localScale = source.localScale;
                }
                var fittingPose = AssetDatabase.LoadAllAssetsAtPath(CombatProjectPaths.FittingAnimation).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
                if (fittingPose) fittingPose.SampleAnimation(animation.animator.gameObject, 0);
                var camera = new GameObject("Weapon fitting camera").AddComponent<Camera>();
                camera.cullingMask = 1 << 31; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.16f, .23f, .3f);
                camera.enabled = false; camera.useOcclusionCulling = false;
                camera.overrideSceneCullingMask = EditorSceneManager.GetSceneCullingMask(previewScene);
                camera.orthographic = true; camera.orthographicSize = 1.5f; camera.nearClipPlane = .01f; camera.farClipPlane = 30;
                camera.transform.SetPositionAndRotation(new Vector3(1.15f, 1, 8), Quaternion.Euler(0, 180, 0));
                var light = new GameObject("Weapon fitting light").AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.5f; light.cullingMask = 1 << 31;
                light.transform.rotation = Quaternion.Euler(35, -30, 0);
                void Capture(string name)
                {
                    if (name != "bind")
                    {
                        var renderers = actor.GetComponentsInChildren<Renderer>().Where(r => !(r is TrailRenderer)).ToArray();
                        var bounds = renderers[0].bounds; foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                        camera.transform.rotation = Quaternion.Euler(12, 215, 0);
                        float horizontal = 0, vertical = 0;
                        for (int corner = 0; corner < 8; corner++)
                        {
                            var point = bounds.center + Vector3.Scale(bounds.extents, new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1));
                            var relative = Quaternion.Inverse(camera.transform.rotation) * (point - bounds.center);
                            horizontal = Mathf.Max(horizontal, Mathf.Abs(relative.x)); vertical = Mathf.Max(vertical, Mathf.Abs(relative.y));
                        }
                        camera.orthographicSize = Mathf.Max(vertical, horizontal / (texture.width / (float)texture.height)) * 1.1f;
                        camera.transform.position = bounds.center - camera.transform.forward * 10;
                    }
                    RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = texture });
                    var previous = RenderTexture.active; RenderTexture.active = texture;
                    var png = new Texture2D(texture.width, texture.height, TextureFormat.RGB24, false);
                    png.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0); png.Apply();
                    File.WriteAllBytes("Library/WeaponFit." + name + ".png", png.EncodeToPNG());
                    Object.DestroyImmediate(png); RenderTexture.active = previous;
                    var detection = actor.GetComponent<HitDetection>();
                    output.AppendLine($"{name}: palm={detection.bladeTip.parent.position} tip={detection.bladeTip.position} radius={detection.bladeRadius:F3}");
                }
                Capture("bind");
                foreach (var pose in new[] { ("idle", rig.idle, 0f), ("block", rig.block, .2f), ("light", rig.lightAttack, .35f), ("heavy", rig.heavyAttack, .65f) })
                {
                    var adapted = CombatAnimationImport.Adapt(pose.Item2, rig.model);
                    adapted.SampleAnimation(animation.animator.gameObject, pose.Item3 * adapted.length); Capture(pose.Item1);
                    Object.DestroyImmediate(adapted);
                }
                File.WriteAllText("Library/WeaponFit.preview.txt", output.ToString());
            }
            finally
            {
                texture.Release(); Object.DestroyImmediate(texture);
                SceneManager.SetActiveScene(originalScene); EditorSceneManager.CloseScene(previewScene, true);
            }
        }
    }
}
