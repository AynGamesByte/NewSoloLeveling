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
    public sealed class WeaponGripFittingWindow : EditorWindow
    {
        public const string ScenePath = CombatProjectPaths.FittingRoot + "/AllWeaponFitting.unity";
        [SerializeField] int weaponIndex, pose;
        [SerializeField] float poseTime;
        [SerializeField] bool leftHand;
        string message;
        static readonly string[] Poses = { "Стойка", "Блок", "Лёгкий удар", "Сильный удар", "Ходьба", "Бег", "Поза подгонки" };

        [MenuItem("Tools/Combat/Open Weapon Fitting")]
        public static void Open()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Выйди из Play Mode, чтобы открыть сцену подгонки.");
            if (!File.Exists(ScenePath)) BuildScene();
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded)
            {
                bool dirty = Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty);
                scene = EditorSceneManager.OpenScene(ScenePath, dirty ? OpenSceneMode.Additive : OpenSceneMode.Single);
                foreach (var handle in HandlesInStage()) handle.ReloadFromProfile();
            }
            SceneManager.SetActiveScene(scene);
            bool existed = HasOpenInstances<WeaponGripFittingWindow>();
            var window = GetWindow<WeaponGripFittingWindow>("Weapon Fitting");
            window.minSize = new Vector2(335, 330);
            if (!existed)
            {
                var view = SceneView.lastActiveSceneView;
                window.position = new Rect(view ? view.position.xMax + 12 : 100, view ? view.position.y + 35 : 100, 365, 390);
            }
            window.Show(); window.SelectHand(true);
        }

        void OnEnable() { Selection.selectionChanged += SelectionChanged; }
        void OnDisable() { Selection.selectionChanged -= SelectionChanged; }
        void SelectionChanged()
        {
            var handle = Selection.activeTransform ? Selection.activeTransform.GetComponentInParent<WeaponGripHandle>() : null;
            if (handle && handle.loadout && handle.gameObject.scene.path == ScenePath)
            {
                int index = Array.IndexOf(CombatWeaponCatalogBuilder.WeaponNames, handle.loadout.name);
                if (index >= 0) { weaponIndex = index; leftHand = handle.transform.parent.name == "LeftHand"; }
            }
            Repaint();
        }

        public static WeaponGripHandle[] HandlesInStage() => Object.FindObjectsByType<WeaponGripHandle>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(h => h.gameObject.scene.path == ScenePath).ToArray();
        WeaponGripHandle Current => HandlesInStage().FirstOrDefault(h => h.loadout && h.loadout.name == CombatWeaponCatalogBuilder.WeaponNames[Mathf.Clamp(weaponIndex, 0, 7)] && (h.transform.parent.name == "LeftHand") == leftHand);

        void OnGUI()
        {
            EditorGUILayout.LabelField("Подгонка оружия в руке", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Выбери руку и двигай оружие в Scene View:\nW — перемещение, E — поворот, R — размер.\nЗатем нажми «Сохранить хватку».", MessageType.Info);
            if (!SceneManager.GetSceneByPath(ScenePath).isLoaded)
            {
                if (GUILayout.Button("Открыть сцену подгонки")) Open();
                return;
            }
            EditorGUI.BeginChangeCheck();
            weaponIndex = EditorGUILayout.Popup("Оружие", weaponIndex, CombatWeaponCatalogBuilder.WeaponNames);
            if (EditorGUI.EndChangeCheck()) { leftHand = false; poseTime = 0; ApplyPose(); SelectHand(true); }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Правая рука")) { leftHand = false; SelectHand(true); }
                bool hasLeft = HandlesInStage().Any(h => h.loadout && h.loadout.name == CombatWeaponCatalogBuilder.WeaponNames[weaponIndex] && h.transform.parent.name == "LeftHand");
                using (new EditorGUI.DisabledScope(!hasLeft))
                    if (GUILayout.Button("Левая рука")) { leftHand = true; SelectHand(true); }
            }
            EditorGUILayout.Space();
            EditorGUI.BeginChangeCheck();
            pose = EditorGUILayout.Popup("Поза", pose, Poses);
            poseTime = EditorGUILayout.Slider("Кадр анимации", poseTime, 0, 1);
            if (EditorGUI.EndChangeCheck()) ApplyPose();
            EditorGUILayout.Space();
            var handle = Current;
            using (new EditorGUI.DisabledScope(!handle))
            {
                if (GUILayout.Button("Выбрать оружие в сцене")) SelectHand(true);
                if (GUILayout.Button("Сохранить хватку", GUILayout.Height(32)))
                {
                    try { SaveGrip(handle); message = "Хватка сохранена. Она применится при выборе оружия в игре."; }
                    catch (Exception ex) { message = ex.Message; }
                }
                if (GUILayout.Button("Вернуть сохранённую хватку")) ReloadGrip(handle);
            }
            if (!string.IsNullOrEmpty(message)) EditorGUILayout.HelpBox(message, MessageType.None);
        }

        void SelectHand(bool frame)
        {
            var handle = Current;
            if (!handle) return;
            Selection.activeGameObject = handle.gameObject; Tools.current = Tool.Move; Tools.pivotMode = PivotMode.Pivot;
            var view = SceneView.lastActiveSceneView ? SceneView.lastActiveSceneView : GetWindow<SceneView>();
            if (frame || !view.hasFocus)
            {
                var renderers = handle.characterModel.GetComponentsInChildren<Renderer>().Where(r => r.enabled && !(r is TrailRenderer)).ToArray();
                var bounds = renderers[0].bounds; foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                view.rotation = Quaternion.Euler(12, 200, 0); view.orthographic = false; view.Frame(bounds, true);
            }
            view.Focus();
        }

        void ApplyPose()
        {
            var handle = Current;
            if (!handle) return;
            var clip = PoseClip(handle.loadout, pose);
            if (!clip) { message = "В этом наборе нет выбранной позы."; return; }
            clip.SampleAnimation(handle.characterModel.gameObject, poseTime * clip.length);
            EditorSceneManager.MarkSceneDirty(handle.gameObject.scene); SceneView.RepaintAll();
        }

        public static AnimationClip PoseClip(WeaponLoadoutData loadout, int pose)
        {
            if (pose == 2) return loadout.weapon.light.clip;
            if (pose == 3) return loadout.weapon.heavy.clip;
            if (pose == 6) return AssetDatabase.LoadAllAssetsAtPath(CombatProjectPaths.FittingAnimation).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
            string name = pose == 1 ? "Block" : pose == 4 ? "Walk" : pose == 5 ? "Run" : "Idle";
            return loadout.controller.animationClips.FirstOrDefault(c => c.name == name || (name == "Block" && c.name == "Guard"));
        }

        [MenuItem("Tools/Combat/Save Selected Fitting Grip")]
        public static void SaveSelected()
        {
            var handle = Selection.activeTransform ? Selection.activeTransform.GetComponentInParent<WeaponGripHandle>() : null;
            if (!handle) throw new InvalidOperationException("Выбери оружие или его socket в сцене подгонки.");
            SaveGrip(handle);
        }

        public static void SaveGrip(WeaponGripHandle handle, bool registerUndo = true)
        {
            if (!handle.TryReadGrip(out var offset, out var euler, out float scale, out string error)) throw new InvalidOperationException(error);
            if (registerUndo) Undo.RecordObject(handle.profile, "Save weapon grip");
            handle.profile.gripOffset = offset; handle.profile.gripEulerAngles = euler; handle.profile.scaleMultiplier = scale;
            EditorUtility.SetDirty(handle.profile); AssetDatabase.SaveAssetIfDirty(handle.profile);
            // Normalize the handle after scaling, preserving the visible mesh pose.
            ReloadGrip(handle, registerUndo);
            Debug.Log("Saved weapon grip: " + AssetDatabase.GetAssetPath(handle.profile), handle.profile);
        }

        public static void ReloadGrip(WeaponGripHandle handle, bool registerUndo = true)
        {
            if (registerUndo) Undo.RecordObjects(new Object[] { handle.transform, handle.geometry, handle.bladeBase, handle.bladeTip }, "Reload weapon grip");
            handle.ReloadFromProfile();
            if (!Application.isPlaying) EditorSceneManager.MarkSceneDirty(handle.gameObject.scene);
            SceneView.RepaintAll();
        }

        [MenuItem("Tools/Combat/Rebuild All Weapon Fitting")]
        public static void BuildScene()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Выйди из Play Mode перед созданием сцены подгонки.");
            var loaded = SceneManager.GetSceneByPath(ScenePath);
            if (loaded.isLoaded && loaded.isDirty) throw new InvalidOperationException("Сначала сохрани хватки и сцену подгонки.");
            Directory.CreateDirectory(CombatProjectPaths.FittingRoot); AssetDatabase.Refresh();
            var rig = CombatRigImportChecks.LoadRig();
            var loadouts = CombatWeaponCatalogBuilder.WeaponNames.Select(name => AssetDatabase.LoadAssetAtPath<WeaponLoadoutData>("Assets/Game/Configs/Loadouts/" + name + ".asset")).ToArray();
            if (loadouts.Any(item => !item)) throw new InvalidOperationException("Сначала выполни Add or Update All Player Weapons.");
            var previous = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(scene);
            if (loaded.isLoaded) EditorSceneManager.CloseScene(loaded, true);
            try
            {
                for (int i = 0; i < loadouts.Length; i++)
                {
                    var loadout = loadouts[i];
                    var actor = new GameObject((i + 1) + " " + loadout.displayName); actor.tag = "EditorOnly";
                    // Keep this preview away from gameplay geometry if opened additively.
                    actor.transform.position = new Vector3(1000 + i % 4 * 6, 0, 1000 - i / 4 * 6);
                    var visual = new GameObject("Visual Orientation").transform; visual.SetParent(actor.transform, false); visual.localRotation = Quaternion.Euler(rig.modelEulerAngles);
                    var model = (GameObject)PrefabUtility.InstantiatePrefab(rig.model); model.transform.SetParent(visual, false);
                    PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    var renderers = model.GetComponentsInChildren<Renderer>();
                    var bounds = renderers[0].bounds; foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                    model.transform.localScale *= rig.characterHeight / bounds.size.y;
                    bounds = renderers[0].bounds; foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                    model.transform.position += Vector3.up * (actor.transform.position.y - bounds.min.y);
                    foreach (var renderer in renderers)
                    {
                        string part = renderer.name.ToLowerInvariant();
                        string material = part.Contains("head") || part.Contains("hand") ? "R15Ivory" : part.Contains("leg") || part.Contains("foot") ? "R15Dark" : "PlayerBlue";
                        renderer.sharedMaterials = Enumerable.Repeat(AssetDatabase.LoadAssetAtPath<Material>(CombatProjectPaths.Material(material)), renderer.sharedMaterials.Length).ToArray();
                    }
                    var animator = model.GetComponent<Animator>(); animator.runtimeAnimatorController = null; animator.enabled = false;
                    PoseClip(loadout, 0).SampleAnimation(model, 0);
                    var hands = model.GetComponentsInChildren<Transform>(true);
                    WeaponGripHandle.Create(loadout.rightHandVisual, hands.Single(t => t.name == "RightHand"), model.transform, null, loadout.rightMeshName, loadout, false);
                    if (loadout.leftHandVisual) WeaponGripHandle.Create(loadout.leftHandVisual, hands.Single(t => t.name == "LeftHand"), model.transform, null, loadout.leftMeshName, loadout, false);
                }
                var floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.name = "Fitting floor"; floor.tag = "EditorOnly";
                floor.transform.position = new Vector3(1009, -.15f, 997); floor.transform.localScale = new Vector3(28, .2f, 15);
                floor.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(CombatProjectPaths.Material("ArenaSlate"));
                Object.DestroyImmediate(floor.GetComponent<Collider>());
                var light = new GameObject("Fitting light").AddComponent<Light>(); light.gameObject.tag = "EditorOnly";
                light.type = LightType.Directional; light.intensity = 1.2f; light.transform.rotation = Quaternion.Euler(45, -25, 0);
                var camera = new GameObject("Fitting overview").AddComponent<Camera>(); camera.gameObject.tag = "EditorOnly";
                camera.transform.position = new Vector3(1009, 10, 1015); camera.transform.LookAt(new Vector3(1009, 1, 997));
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.08f, .12f, .17f);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Could not save " + ScenePath);
            }
            finally
            {
                if (previous.isLoaded)
                {
                    SceneManager.SetActiveScene(previous);
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }
    }

    [CustomEditor(typeof(WeaponGripHandle))]
    public sealed class WeaponGripHandleInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var handle = (WeaponGripHandle)target;
            EditorGUILayout.LabelField("Хватка оружия", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Двигай этот объект в Scene View: W — позиция, E — поворот, R — равномерный размер. После подгонки сохрани хватку.", MessageType.Info);
            using (new EditorGUI.DisabledScope(true)) EditorGUILayout.ObjectField("Профиль", handle.profile, typeof(WeaponVisualData), false);
            bool valid = handle.TryReadGrip(out _, out _, out _, out string error);
            if (!valid) EditorGUILayout.HelpBox(error, MessageType.Warning);
            using (new EditorGUI.DisabledScope(!valid))
                if (GUILayout.Button("Сохранить хватку", GUILayout.Height(32))) WeaponGripFittingWindow.SaveGrip(handle);
            if (GUILayout.Button("Вернуть сохранённую хватку")) WeaponGripFittingWindow.ReloadGrip(handle);
            using (new EditorGUI.DisabledScope(Application.isPlaying))
                if (GUILayout.Button("Открыть окно подгонки")) WeaponGripFittingWindow.Open();
        }

        void OnSceneGUI()
        {
            var handle = (WeaponGripHandle)target;
            if (handle.characterModel) Handles.Label(handle.transform.position + Vector3.up * .12f, (handle.loadout ? handle.loadout.displayName : handle.profile.name) + (handle.transform.parent.name == "LeftHand" ? " · Левая рука" : " · Правая рука"));
        }
    }
}
