using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using SoloLeveling.Samples;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    // Explicit editor import for the purchased pack; no runtime or gameplay scene changes.
    [InitializeOnLoad]
    public static class PurchasedGiantMonstersImporter
    {
        const string Work = "Tools/PurchasedGiantMonsters";
        const string Art = "Assets/Game/Art/Monsters/GiantMonstersPackV1";
        const string Materials = "Assets/Game/Materials/Monsters/GiantMonstersPackV1";
        const string Controllers = "Assets/Game/Animations/Monsters/GiantMonstersPackV1";
        const string Prefabs = "Assets/Game/Prefabs/Monsters/GiantMonstersPackV1";
        const string Samples = "Assets/Game/Samples/GiantMonstersPackV1";
        static readonly string[] Names = { "Idle", "Walk", "Run", "Attack", "Skill", "Roar", "Hit", "Death", "Spawn" };
        static double nextPoll;
        [Serializable] class Pack { public Model[] models; }
        [Serializable] class Model { public string id; public int vertices, triangles, bones; public float[] size; public Clip[] clips; public Sample[] samples; }
        [Serializable] class Clip { public string name; public float duration; public bool loop; }
        [Serializable] class Sample { public string clip; public float fraction; public Bone[] bones; }
        [Serializable] class Bone { public string name; public float[] position; }
        static Pack ReadPack() => JsonUtility.FromJson<Pack>(File.ReadAllText(Work + "/manifest.json"));

        static PurchasedGiantMonstersImporter()
        {
            EditorApplication.update += Poll;
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("MonsterPreview.CheckButtons", false))
                    EditorApplication.delayCall += CheckButtonsInPlayMode;
                if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetBool("MonsterPreview.CheckButtons", false))
                {
                    string previous = SessionState.GetString("MonsterPreview.PreviousPlayScene", "");
                    EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
                    SessionState.SetBool("MonsterPreview.CheckButtons", false);
                }
            };
        }
        static void Poll()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.timeSinceStartup < nextPoll) return;
            nextPoll = EditorApplication.timeSinceStartup + .6;
            const string command = "Library/PurchasedGiantMonsters.command";
            if (!File.Exists(command)) return;
            string task = File.ReadAllText(command).Trim(); File.Delete(command);
            Directory.CreateDirectory(Work);
            try
            {
                if (task == "import") Import();
                else if (task == "review") Review();
                else if (task == "show") ShowPrefabs();
                else if (task == "controls") AddPreviewControls();
                else if (task == "check-controls")
                {
                    SessionState.SetString("MonsterPreview.PreviousPlayScene", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
                    EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(Samples + "/GiantMonstersPackV1_Preview.unity");
                    SessionState.SetBool("MonsterPreview.CheckButtons", true);
                    EditorApplication.EnterPlaymode();
                }
                else throw new ArgumentException(task);
                File.WriteAllText(Work + "/unity-status.txt", task + " OK " + DateTime.Now.ToString("s"));
            }
            catch (Exception ex)
            {
                File.WriteAllText(Work + "/unity-status.txt", ex.ToString()); Debug.LogException(ex);
            }
        }

        static void CheckButtonsInPlayMode()
        {
            var report = new StringBuilder();
            try
            {
                var preview = Object.FindFirstObjectByType<MonsterAnimationPreview>();
                if (!preview || preview.monsters.Length != 12) throw new Exception("Expected twelve preview animators");
                var buttons = preview.GetComponentsInChildren<Button>();
                var next = buttons.Single(b => b.name == "Next animation");
                var replay = buttons.Single(b => b.name == "Replay animation");
                for (int i = 1; i <= Names.Length; i++)
                {
                    next.onClick.Invoke(); string expected = Names[i % Names.Length];
                    if (preview.CurrentAnimation != expected || !preview.animationLabel.text.StartsWith(expected)) throw new Exception("Incorrect animation label: " + expected);
                    foreach (var animator in preview.monsters)
                        if (animator.GetCurrentAnimatorStateInfo(0).shortNameHash != Animator.StringToHash(expected))
                            throw new Exception(animator.name + " did not switch to " + expected);
                    report.AppendLine("PASS: Next button selects " + expected + " on all 12 animators");
                }
                next.onClick.Invoke();
                foreach (var animator in preview.monsters) animator.Update(.25f);
                replay.onClick.Invoke();
                if (preview.monsters.Any(a => a.GetCurrentAnimatorStateInfo(0).normalizedTime > .001f)) throw new Exception("Replay did not restart the clip");
                report.AppendLine("PASS: Replay restarts all 12 animators");
                if (!Object.FindFirstObjectByType<InputSystemUIInputModule>()) throw new Exception("Missing input module");
                report.AppendLine("RESULT: PASS");
            }
            catch (Exception ex) { report.AppendLine("RESULT: FAIL\n" + ex); Debug.LogException(ex); }
            finally
            {
                File.WriteAllText(Work + "/preview-buttons-check.txt", report.ToString());
                EditorApplication.ExitPlaymode();
            }
        }

        [MenuItem("Tools/Monsters/Purchased Pack/Show Imported Prefabs")]
        public static void ShowPrefabs()
        {
            EditorUtility.FocusProjectWindow();
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<DefaultAsset>(Prefabs);
            EditorGUIUtility.PingObject(Selection.activeObject);
        }

        [MenuItem("Tools/Monsters/Purchased Pack/Add Animation Buttons to Preview")]
        public static void AddPreviewControls()
        {
            string path = Samples + "/GiantMonstersPackV1_Preview.unity";
            var original = SceneManager.GetActiveScene();
            var scene = SceneManager.GetSceneByPath(path);
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                EnsurePreviewControls(scene);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            finally
            {
                SceneManager.SetActiveScene(original);
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }

        static void EnsurePreviewControls(Scene scene)
        {
            if (scene.GetRootGameObjects().Any(o => o.GetComponent<MonsterAnimationPreview>())) return;
            var root = new GameObject("Animation preview controls");
            SceneManager.MoveGameObjectToScene(root, scene);
            var preview = root.AddComponent<MonsterAnimationPreview>();
            preview.monsters = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Animator>()).ToArray();
            foreach (var animator in preview.monsters) animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var canvasObject = new GameObject("Animation controls canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(root.transform, false);
            var canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100;
            var scaler = canvasObject.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
            var panel = new GameObject("Animation panel", typeof(RectTransform), typeof(Image)); panel.transform.SetParent(canvas.transform, false);
            var rect = panel.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0);
            rect.pivot = new Vector2(.5f, 0); rect.anchoredPosition = new Vector2(0, 24); rect.sizeDelta = new Vector2(760, 136);
            panel.GetComponent<Image>().color = new Color(.07f, .1f, .15f, .96f);
            preview.animationLabel = PreviewText(panel.transform, "Current animation", Vector2.up * 39, new Vector2(700, 42), "Idle", 28);
            var next = PreviewButton(panel.transform, "Next animation", new Vector2(-108, -24), new Vector2(390, 52), "Next animation  >");
            var replay = PreviewButton(panel.transform, "Replay animation", new Vector2(218, -24), new Vector2(220, 52), "Replay");
            UnityEventTools.AddPersistentListener(next.onClick, preview.NextAnimation);
            UnityEventTools.AddPersistentListener(replay.onClick, preview.ReplayAnimation);
            preview.RefreshLabel();
            if (!scene.GetRootGameObjects().Any(o => o.GetComponentInChildren<EventSystem>()))
            {
                var events = new GameObject("Preview EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                SceneManager.MoveGameObjectToScene(events, scene);
                events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
        }

        static Text PreviewText(Transform parent, string name, Vector2 position, Vector2 size, string value, int fontSize)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Text)); obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f); rect.anchoredPosition = position; rect.sizeDelta = size;
            var text = obj.GetComponent<Text>(); text.text = value; text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize; text.alignment = TextAnchor.MiddleCenter; text.color = Color.white; text.raycastTarget = false;
            return text;
        }

        static Button PreviewButton(Transform parent, string name, Vector2 position, Vector2 size, string label)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button)); obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f); rect.anchoredPosition = position; rect.sizeDelta = size;
            var image = obj.GetComponent<Image>(); image.color = new Color(.13f, .42f, .47f);
            var button = obj.GetComponent<Button>(); button.targetGraphic = image;
            PreviewText(obj.transform, "Label", Vector2.zero, size - new Vector2(12, 4), label, 24);
            return button;
        }

        [MenuItem("Tools/Monsters/Purchased Pack/Import and Prepare Assets")]
        public static void Import()
        {
            var pack = ReadPack();
            foreach (string p in new[] { Materials, Controllers, Prefabs, Samples }) Directory.CreateDirectory(p);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var original = SceneManager.GetActiveScene();
            var temporary = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            var report = new StringBuilder("Purchased Giant Monsters Pack V1 - Unity import\n");
            try
            {
                foreach (var data in pack.models)
                {
                    string texpath = Art + "/Textures/" + data.id + "_Albedo.png";
                    var ti = (TextureImporter)AssetImporter.GetAtPath(texpath);
                    ti.textureType = TextureImporterType.Default; ti.sRGBTexture = true;
                    ti.alphaSource = TextureImporterAlphaSource.FromInput; ti.alphaIsTransparency = false;
                    ti.mipmapEnabled = false; ti.filterMode = FilterMode.Point; ti.wrapMode = TextureWrapMode.Clamp;
                    ti.textureCompression = TextureImporterCompression.Uncompressed; ti.maxTextureSize = 256;
                    ti.SaveAndReimport();
                    string matpath = Materials + "/" + data.id + ".mat";
                    var material = AssetDatabase.LoadAssetAtPath<Material>(matpath);
                    if (!material) { material = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(material, matpath); }
                    material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texpath));
                    material.SetColor("_BaseColor", Color.white); material.SetFloat("_Smoothness", 0); material.SetFloat("_Metallic", 0);
                    material.SetFloat("_AlphaClip", 1); material.SetFloat("_Cutoff", .05f); material.EnableKeyword("_ALPHATEST_ON");
                    material.SetOverrideTag("RenderType", "TransparentCutout"); material.renderQueue = (int)RenderQueue.AlphaTest;
                    material.SetFloat("_Cull", 0); material.doubleSidedGI = true; material.enableInstancing = true;
                    EditorUtility.SetDirty(material);
                    var icon = (TextureImporter)AssetImporter.GetAtPath(Art + "/Icons/" + data.id + "_Icon.png");
                    icon.textureType = TextureImporterType.Sprite; icon.spriteImportMode = SpriteImportMode.Single;
                    icon.mipmapEnabled = false; icon.alphaIsTransparency = true; icon.SaveAndReimport();

                    string fbx = Art + "/Models/" + data.id + ".fbx";
                    var importer = (ModelImporter)AssetImporter.GetAtPath(fbx);
                    importer.animationType = ModelImporterAnimationType.Generic; importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    importer.globalScale = 1; importer.useFileScale = true; importer.importAnimation = true;
                    importer.optimizeGameObjects = false; importer.addCollider = false; importer.importCameras = false; importer.importLights = false;
                    importer.importBlendShapes = false; importer.importNormals = ModelImporterNormals.Import;
                    importer.meshCompression = ModelImporterMeshCompression.Off; importer.isReadable = false;
                    importer.animationCompression = ModelImporterAnimationCompression.Off;
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), data.id), material);
                    var takes = importer.defaultClipAnimations;
                    if (takes.Length != 9) throw new Exception(data.id + " has " + takes.Length + " takes: " + string.Join(", ", takes.Select(t => t.name)));
                    importer.clipAnimations = data.clips.Select(def =>
                    {
                        var take = takes.Single(t => t.name == def.name || t.takeName == def.name || t.name.EndsWith("|" + def.name) || t.takeName.EndsWith("|" + def.name));
                        take.name = def.name; take.loopTime = def.loop; take.loopPose = false;
                        take.lockRootRotation = true; take.lockRootHeightY = true; take.lockRootPositionXZ = true;
                        take.keepOriginalOrientation = true; take.keepOriginalPositionY = true; take.keepOriginalPositionXZ = true;
                        return take;
                    }).ToArray();
                    importer.SaveAndReimport();
                    var clips = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToArray();
                    if (clips.Length != 9) throw new Exception(data.id + " did not import nine clips");
                    foreach (var clip in clips)
                    {
                        var def = data.clips.Single(c => c.name == clip.name);
                        if (Mathf.Abs(clip.length - def.duration) > .04f || AnimationUtility.GetCurveBindings(clip).Length < 10)
                            throw new Exception(data.id + " invalid clip " + clip.name + " duration " + clip.length + " expected " + def.duration);
                        if (clip.isLooping != def.loop) throw new Exception(data.id + " incorrect loop setting " + clip.name);
                    }

                    string ctrlpath = Controllers + "/" + data.id + ".controller";
                    var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlpath);
                    if (!ctrl) ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlpath);
                    var sm = ctrl.layers[0].stateMachine;
                    for (int i = 0; i < Names.Length; i++)
                    {
                        var state = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == Names[i]);
                        if (!state) state = sm.AddState(Names[i], new Vector3(i % 3 * 230, i / 3 * 80));
                        state.motion = clips.Single(c => c.name == Names[i]); state.writeDefaultValues = true;
                        if (i == 0) sm.defaultState = state;
                    }
                    EditorUtility.SetDirty(ctrl);
                    var root = new GameObject(data.id); SceneManager.MoveGameObjectToScene(root, temporary);
                    var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
                    var visual = (GameObject)PrefabUtility.InstantiatePrefab(model, temporary);
                    visual.transform.SetParent(root.transform, false);
                    var animator = visual.GetComponentInChildren<Animator>();
                    if (!animator || !animator.avatar || !animator.avatar.isValid || animator.avatar.isHuman) throw new Exception(data.id + " invalid Generic avatar");
                    animator.runtimeAnimatorController = ctrl; animator.applyRootMotion = false;
                    // glTF creatures face -Z. Keep the FBX intact and orient only the prefab visual.
                    visual.transform.localRotation = Quaternion.Euler(0, 180, 0);
                    foreach (var renderer in visual.GetComponentsInChildren<SkinnedMeshRenderer>())
                    {
                        if (!renderer.sharedMesh || renderer.bones.Any(b => !b)) throw new Exception(data.id + " missing mesh/bones");
                        if (renderer.sharedMaterials.Any(m => m != material)) throw new Exception(data.id + " missing material remap");
                        renderer.shadowCastingMode = ShadowCastingMode.TwoSided; renderer.receiveShadows = true;
                        // Calculate an animation-wide culling bound once, rather than updating offscreen every frame.
                        var baked = new Mesh(); Bounds all = renderer.localBounds;
                        foreach (var clip in clips)
                            for (int f = 0; f <= 8; f++)
                            {
                                clip.SampleAnimation(visual, clip.length * f / 8f); renderer.BakeMesh(baked);
                                all.Encapsulate(baked.bounds);
                            }
                        all.Expand(.15f); renderer.localBounds = all; Object.DestroyImmediate(baked);
                    }
                    clips.Single(c => c.name == "Idle").SampleAnimation(visual, 0);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(visual.transform);
                    foreach (var renderer in visual.GetComponentsInChildren<SkinnedMeshRenderer>()) PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                    PrefabUtility.SaveAsPrefabAsset(root, Prefabs + "/" + data.id + ".prefab");
                    report.AppendLine(data.id + ": Generic avatar valid; 9 clips; " + data.triangles + " triangles; " + data.bones + " bones; visual yaw=" + visual.transform.localEulerAngles.y);
                    Object.DestroyImmediate(root);
                }
                AssetDatabase.SaveAssets();
                report.AppendLine("TOTAL: " + pack.models.Length + " models, " + pack.models.Sum(m => m.clips.Length) + " clips. Original source geometry, textures and animations preserved.");
                File.WriteAllText(Work + "/unity-import.txt", report.ToString());
            }
            finally { SceneManager.SetActiveScene(original); EditorSceneManager.CloseScene(temporary, true); }
        }

        [MenuItem("Tools/Monsters/Purchased Pack/Build Preview and Validate")]
        public static void Review()
        {
            var original = SceneManager.GetActiveScene();
            bool dirty = original.isDirty;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.gameObject.scene != scene).ToArray();
            var enabled = lights.Select(l => l.enabled).ToArray();
            Directory.CreateDirectory(Work + "/Review");
            var report = new StringBuilder("Purchased Giant Monsters - pose and skinning validation\n");
            int issues = 0;
            try
            {
                foreach (var l in lights) l.enabled = false;
                RenderSettings.fog = false; RenderSettings.skybox = null;
                RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(.47f, .5f, .57f);
                var sun = new GameObject("Preview light").AddComponent<Light>();
                sun.type = LightType.Directional; sun.intensity = 1.4f; sun.color = new Color(1, .95f, .86f);
                sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(48, -35, 0); sun.cullingMask = 1 << 30;
                var camera = new GameObject("Preview camera").AddComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.17f, .2f, .25f);
                camera.cullingMask = 1 << 30; camera.fieldOfView = 32; camera.nearClipPlane = .05f; camera.farClipPlane = 300;
                camera.tag = "MainCamera";
                var floorMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                floorMaterial.SetColor("_BaseColor", new Color(.29f, .33f, .39f)); floorMaterial.SetFloat("_Smoothness", 0);
                string floorPath = Samples + "/PreviewFloor.mat";
                var savedFloor = AssetDatabase.LoadAssetAtPath<Material>(floorPath);
                if (!savedFloor) { AssetDatabase.CreateAsset(floorMaterial, floorPath); savedFloor = floorMaterial; } else Object.DestroyImmediate(floorMaterial);
                var models = new List<GameObject>(); var pack = ReadPack();
                for (int i = 0; i < pack.models.Length; i++)
                {
                    var data = pack.models[i];
                    var root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/" + data.id + ".prefab"), scene);
                    root.transform.position = new Vector3(i % 4 * 14, 0, i / 4 * 15);
                    foreach (var t in root.GetComponentsInChildren<Transform>()) t.gameObject.layer = 30;
                    var animator = root.GetComponentInChildren<Animator>(); animator.enabled = false;
                    var visual = animator.gameObject;
                    var clips = AssetDatabase.LoadAllAssetsAtPath(Art + "/Models/" + data.id + ".fbx").OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToArray();
                    var transforms = visual.GetComponentsInChildren<Transform>().Where(t => t.name != visual.name).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
                    float maxError = 0; float maxMotion = 0;
                    foreach (var clip in clips)
                    {
                        var first = new Dictionary<string, Vector3>(); float motion = 0; float clipError = 0; string worst = "";
                        foreach (var sample in data.samples.Where(s => s.clip == clip.name))
                        {
                            clip.SampleAnimation(visual, data.clips.Single(c => c.name == clip.name).duration * sample.fraction);
                            foreach (var bone in sample.bones)
                            {
                                if (!transforms.TryGetValue(bone.name, out var t)) throw new Exception(data.id + " missing bone " + bone.name);
                                Vector3 actual = root.transform.InverseTransformPoint(t.position);
                                var expected = new Vector3(bone.position[0], bone.position[1], bone.position[2]);
                                float error = Vector3.Distance(actual, expected);
                                if (error > clipError) { clipError = error; worst = bone.name + " fraction=" + sample.fraction + " actual=" + actual.ToString("F4") + " expected=" + expected.ToString("F4"); }
                                maxError = Mathf.Max(maxError, error);
                                if (first.TryGetValue(bone.name, out var start)) motion = Mathf.Max(motion, Vector3.Distance(actual, start)); else first.Add(bone.name, actual);
                            }
                        }
                        if (motion < .001f) throw new Exception(data.id + " static animation " + clip.name);
                        maxMotion = Mathf.Max(maxMotion, motion);
                        report.AppendLine("  " + clip.name + " " + clipError.ToString("F5") + " " + worst);
                    }
                    // Record numerical differences before deciding if axis normalization needs inspection.
                    report.AppendLine(data.id + ": max source bone position error=" + maxError.ToString("F5") + " m; max motion=" + maxMotion.ToString("F3") + " m");
                    var idle = clips.Single(c => c.name == "Idle"); idle.SampleAnimation(visual, 0);
                    var floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.name = data.id + " display base"; floor.layer = 30;
                    floor.transform.position = root.transform.position + new Vector3(0, -.13f, 0); floor.transform.localScale = new Vector3(12, .2f, 13);
                    floor.GetComponent<Renderer>().sharedMaterial = savedFloor;
                    floor.transform.SetParent(root.transform, true);
                    var label = new GameObject(data.id + " label").AddComponent<TextMesh>(); label.gameObject.layer = 30;
                    label.text = data.id; label.fontSize = 60; label.characterSize = .06f; label.anchor = TextAnchor.MiddleCenter; label.color = Color.white;
                    label.transform.position = root.transform.position + new Vector3(0, .02f, 5.3f); label.transform.rotation = Quaternion.Euler(90, 180, 0);
                    label.transform.SetParent(root.transform, true);
                    var renderer = root.GetComponentInChildren<SkinnedMeshRenderer>(); renderer.updateWhenOffscreen = true; var baked = new Mesh(); renderer.BakeMesh(baked);
                    var bounds = new Bounds(renderer.transform.TransformPoint(baked.bounds.center), Vector3.zero);
                    foreach (var v in baked.vertices) bounds.Encapsulate(renderer.transform.TransformPoint(v));
                    Object.DestroyImmediate(baked);
                    Frame(camera, bounds);
                    camera.Render();
                    Capture(camera, Work + "/Review/" + data.id + "_Unity.png", 840, 720);
                    // A representative native Unity motion strip for each species.
                    foreach (var clipName in new[] { "Walk", "Attack", "Skill", "Death" })
                    {
                        var clip = clips.Single(c => c.name == clipName);
                        for (int f = 0; f < 4; f++)
                        {
                            clip.SampleAnimation(visual, clip.length * f / 3f);
                            Capture(camera, Work + "/Review/" + data.id + "_" + clipName + "_" + f + ".png", 360, 310);
                        }
                    }
                    idle.SampleAnimation(visual, 0); animator.enabled = true; models.Add(root); root.SetActive(false);
                    if (maxError > .08f) { report.AppendLine("CHECK: " + data.id + " exceeds pose comparison tolerance"); issues++; }
                }
                foreach (var model in models) model.SetActive(true);
                camera.transform.position = new Vector3(21, 45, 62); camera.transform.LookAt(new Vector3(21, 0, 15)); camera.fieldOfView = 50;
                EnsurePreviewControls(scene);
                EditorSceneManager.SaveScene(scene, Samples + "/GiantMonstersPackV1_Preview.unity");
                Capture(camera, Work + "/Review/All12_Unity.png", 1600, 1000);
                report.AppendLine("TOTAL: 12 models, 108 clips; source pose comparison issues: " + issues);
                File.WriteAllText(Work + "/unity-validation.txt", report.ToString());
                if (issues != 0) throw new Exception("Source pose comparison failed; see " + Work + "/unity-validation.txt");
                if (original.isDirty != dirty) throw new Exception("Original scene dirty state changed");
            }
            finally
            {
                for (int i = 0; i < lights.Length; i++) if (lights[i]) lights[i].enabled = enabled[i];
                SceneManager.SetActiveScene(original); EditorSceneManager.CloseScene(scene, true);
            }
        }
        static void Frame(Camera camera, Bounds bounds)
        {
            float radius = Mathf.Max(bounds.extents.magnitude, .7f);
            camera.transform.position = bounds.center + new Vector3(1, .65f, 1.25f).normalized * radius * 4.0f;
            camera.transform.LookAt(bounds.center);
        }
        static void Capture(Camera camera, string path, int width, int height)
        {
            var rt = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            var target = camera.targetTexture;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            var proxies = new List<GameObject>();
            var meshes = new List<Mesh>();
            var skins = new List<SkinnedMeshRenderer>();
            try
            {
                // Multiple offscreen renders in one Editor update otherwise reuse the
                // same GPU skinning buffer. Bake Unity's current sampled pose explicitly.
                foreach (var skin in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None))
                {
                    if (!skin.enabled || skin.gameObject.layer != 30) continue;
                    var mesh = new Mesh(); skin.BakeMesh(mesh); meshes.Add(mesh);
                    var proxy = new GameObject("Temporary sampled skin"); proxies.Add(proxy);
                    proxy.layer = 30; proxy.transform.SetParent(skin.transform, false);
                    proxy.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = proxy.AddComponent<MeshRenderer>(); renderer.sharedMaterials = skin.sharedMaterials;
                    renderer.shadowCastingMode = skin.shadowCastingMode; renderer.receiveShadows = skin.receiveShadows;
                    skins.Add(skin); skin.enabled = false;
                }
                camera.targetTexture = rt; camera.Render(); RenderTexture.active = rt;
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply(); File.WriteAllBytes(path, image.EncodeToPNG());
            }
            finally
            {
                foreach (var skin in skins) if (skin) skin.enabled = true;
                foreach (var proxy in proxies) Object.DestroyImmediate(proxy);
                foreach (var mesh in meshes) Object.DestroyImmediate(mesh);
                camera.targetTexture = target; RenderTexture.active = previous; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(image);
            }
        }
    }
}
