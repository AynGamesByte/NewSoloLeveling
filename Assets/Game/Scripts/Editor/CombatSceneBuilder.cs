using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static class CombatSceneBuilder
    {
        public const string Root = CombatProjectPaths.Root;
        public const string ScenePath = Root + "/Scenes/CombatTest.unity";
        const int ActorLayer = 9, EnvironmentLayer = 10;

        [MenuItem("Tools/Combat/Build or Rebuild CombatTest")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode before rebuilding.");
            foreach (var folder in new[] { "Scenes", "Animations/Controllers", "Configs/Weapons", "Materials/Environment", "Materials/Effects", "Materials/Characters", "Materials/Weapons", "Materials/UI", "Prefabs/Characters" }) Directory.CreateDirectory(Root + "/" + folder);
            AssetDatabase.Refresh();
            var rig = CombatRigImportChecks.LoadRig();
            var model = rig.model;
            var modelPath = AssetDatabase.GetAssetPath(model);
            var roles = CombatAnimationImport.Prepare(rig);
            AnimationClip Clip(string role) => roles.TryGetValue(role, out var selected) && selected ? selected : throw new InvalidOperationException("Assign clip in TridentRig: " + role);
            var clips = roles.Keys.Select(Clip).Distinct().ToArray();
            CombatRigImportChecks.ValidateBindings(model, clips);
            var sourceAnimator = model.GetComponent<Animator>();
            if (!sourceAnimator || !sourceAnimator.avatar || !sourceAnimator.avatar.isValid || sourceAnimator.avatar.isHuman)
                throw new InvalidOperationException("The source must have a valid Generic Avatar.");
            var controller = CreateAnimator(Clip);
            var playerWeapon = Weapon("PlayerTrident", Clip, false);
            var enemyWeapon = Weapon("SentinelTrident", Clip, true);
            var floorMaterial = Material("ArenaSlate", new Color(.15f, .19f, .23f));
            var wallMaterial = Material("ArenaStone", new Color(.23f, .28f, .32f));
            var trimMaterial = Material("WarmTrim", new Color(.85f, .57f, .2f));
            var blue = Material("PlayerBlue", new Color(.13f, .48f, .7f));
            var red = Material("SentinelRed", new Color(.66f, .19f, .15f));
            var skin = Material("R15Ivory", new Color(.8f, .76f, .64f));
            var dark = Material("R15Dark", new Color(.08f, .12f, .16f));
            bool previousDirty = Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty);
            var previousActive = SceneManager.GetActiveScene();
            var existingTarget = SceneManager.GetSceneByPath(ScenePath);
            if (existingTarget.IsValid() && existingTarget.isDirty)
                throw new InvalidOperationException("Save CombatTest before rebuilding it.");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            // Unity refuses to save another loaded scene over an already-open scene path.
            if (existingTarget.IsValid()) EditorSceneManager.CloseScene(existingTarget, true);
            try
            {
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(.57f, .65f, .73f);
                RenderSettings.fog = true; RenderSettings.fogColor = new Color(.11f, .16f, .21f);
                RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = .014f;
                Primitive("Training platform", PrimitiveType.Cube, new Vector3(0, -.3f, 0), new Vector3(26, .6f, 26), floorMaterial, true);
                for (int i = -12; i <= 12; i += 3)
                {
                    Primitive("Floor joint X", PrimitiveType.Cube, new Vector3(i, .006f, 0), new Vector3(.025f, .012f, 25.5f), wallMaterial, false);
                    Primitive("Floor joint Z", PrimitiveType.Cube, new Vector3(0, .006f, i), new Vector3(25.5f, .012f, .025f), wallMaterial, false);
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    Primitive("Boundary", PrimitiveType.Cube, new Vector3(side * 13, .65f, 0), new Vector3(.6f, 1.3f, 26.6f), wallMaterial, true);
                    Primitive("Boundary", PrimitiveType.Cube, new Vector3(0, .65f, side * 13), new Vector3(26.6f, 1.3f, .6f), wallMaterial, true);
                    Primitive("Arena stripe", PrimitiveType.Cube, new Vector3(side * 10, .015f, 0), new Vector3(.08f, .02f, 20), trimMaterial, false);
                    Primitive("Arena stripe", PrimitiveType.Cube, new Vector3(0, .015f, side * 10), new Vector3(20, .02f, .08f), trimMaterial, false);
                    for (int z = -8; z <= 8; z += 8)
                    {
                        Primitive("Camera collision pillar", PrimitiveType.Cube, new Vector3(side * 9, 1.75f, z), new Vector3(1, 3.5f, 1), wallMaterial, true);
                        Primitive("Pillar cap", PrimitiveType.Cube, new Vector3(side * 9, 3.55f, z), new Vector3(1.18f, .16f, 1.18f), trimMaterial, false);
                    }
                }
                var light = new GameObject("Sun").AddComponent<Light>(); light.type = LightType.Directional;
                light.intensity = 1.7f; light.shadows = LightShadows.Soft; light.transform.rotation = Quaternion.Euler(48, -32, 0);
                RenderSettings.sun = light;
                var player = Actor("Player", new Vector3(0, .08f, -3), Quaternion.identity, 0, rig, controller, playerWeapon, Clip, blue, skin, dark);
                var enemy = Actor("Training Sentinel", new Vector3(0, .08f, 3), Quaternion.Euler(0, 180, 0), 1, rig, controller, enemyWeapon, Clip, red, skin, dark);
                var input = player.gameObject.AddComponent<PlayerController>();
                CombatWeaponCatalogBuilder.ConfigurePlayer(input);
                enemy.gameObject.AddComponent<EnemyAI>();
                PrefabUtility.SaveAsPrefabAsset(player.gameObject, CombatProjectPaths.PlayerPrefab);
                PrefabUtility.SaveAsPrefabAsset(enemy.gameObject, CombatProjectPaths.EnemyPrefab);
                // Instantiate actual prefab instances in the final scene, then wire scene-only dependencies.
                Object.DestroyImmediate(player.gameObject); Object.DestroyImmediate(enemy.gameObject);
                player = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CombatProjectPaths.PlayerPrefab))).GetComponent<CharacterCombat>();
                enemy = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CombatProjectPaths.EnemyPrefab))).GetComponent<CharacterCombat>();
                input = player.GetComponent<PlayerController>(); enemy.GetComponent<EnemyAI>().target = player;
                var cameraObject = new GameObject("Third Person Camera"); cameraObject.tag = "MainCamera";
                var camera = cameraObject.AddComponent<Camera>(); camera.fieldOfView = 60; camera.nearClipPlane = .07f;
                camera.farClipPlane = 100; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = RenderSettings.fogColor;
                cameraObject.AddComponent<AudioListener>();
                var cameraRig = cameraObject.AddComponent<CameraController>(); cameraRig.player = input; input.cameraRig = cameraRig;
                cameraRig.obstacleMask = 1 << EnvironmentLayer;
                camera.transform.SetPositionAndRotation(new Vector3(0, 3.3f, -8.2f), Quaternion.Euler(19, 0, 0));
                var feedback = new GameObject("Combat Feedback").AddComponent<CombatFeedback>(); feedback.cameraRig = cameraRig;
                feedback.sparks = CreateSparks(feedback.transform);
                CreateUI(player, enemy, input, camera);
                PrefabUtility.RecordPrefabInstancePropertyModifications(input);
                PrefabUtility.RecordPrefabInstancePropertyModifications(enemy.GetComponent<EnemyAI>());
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Could not save " + ScenePath);
                ValidateScene(player, enemy);
                AssetDatabase.SaveAssets();
                File.WriteAllText("Library/CombatPrototype.build.txt", $"OK\nScene: {ScenePath}\nModel: {modelPath}\nRig config: {AssetDatabase.GetAssetPath(rig)}\nGeneric Avatar: {sourceAnimator.avatar.name}\nRoles:\n{string.Join("\n", roles.Select(pair => pair.Key + " = " + pair.Value.name))}\n");
            }
            finally
            {
                if (previousActive.IsValid()) SceneManager.SetActiveScene(previousActive);
                EditorSceneManager.CloseScene(scene, true);
            }
            if (!previousDirty) EditorSceneManager.OpenScene(ScenePath);
            Debug.Log("CombatTest generated. Open " + ScenePath + " and press Play.");
        }

        public static string Meaning(string name)
        {
            int pipe = name.LastIndexOf('|');
            return new string((pipe >= 0 ? name.Substring(pipe + 1) : name).Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
        }
        static AnimatorController CreateAnimator(Func<string, AnimationClip> clip)
        {
            string path = CombatProjectPaths.Controller;
            var old = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            // Keep the asset GUID on rebuild so prefab/scene references remain stable.
            var controller = old ? old : AnimatorController.CreateAnimatorControllerAtPath(path);
            if (old)
            {
                foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(path)) if (sub != controller) Object.DestroyImmediate(sub, true);
                controller.layers = new[] { new AnimatorControllerLayer { name = "Base Layer", defaultWeight = 1, stateMachine = new AnimatorStateMachine { name = "Base Layer" } } };
                AssetDatabase.AddObjectToAsset(controller.layers[0].stateMachine, controller);
                controller.parameters = Array.Empty<AnimatorControllerParameter>();
            }
            controller.AddParameter("MoveSpeed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Guarding", AnimatorControllerParameterType.Bool);
            controller.AddParameter("AttackSpeed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Action", AnimatorControllerParameterType.Bool);
            controller.AddParameter(new AnimatorControllerParameter { name = "LocomotionSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1 });
            controller.AddParameter(new AnimatorControllerParameter { name = "JumpPlaybackSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1 });
            var parameters = controller.parameters; parameters[1].defaultBool = true; parameters[3].defaultFloat = 1; controller.parameters = parameters;
            var machine = controller.layers[0].stateMachine;
            var locomotion = machine.AddState("Locomotion", new Vector3(250, 60));
            locomotion.speedParameterActive = true; locomotion.speedParameter = "LocomotionSpeed";
            var tree = new BlendTree { name = "Idle Walk Run", blendType = BlendTreeType.Simple1D, blendParameter = "MoveSpeed", useAutomaticThresholds = false };
            AssetDatabase.AddObjectToAsset(tree, controller);
            tree.AddChild(clip("Idle"), 0);
            tree.AddChild(clip("Walk"), .55f);
            tree.AddChild(clip("Run"), 1);
            locomotion.motion = tree; machine.defaultState = locomotion;
            var jump = machine.AddState("Jump", new Vector3(500, 60)); jump.motion = clip("Jump"); jump.speed = 1.5f;
            jump.speedParameterActive = true; jump.speedParameter = "JumpPlaybackSpeed";
            var guard = machine.AddState("Guard", new Vector3(250, 170)); guard.motion = clip("Block");
            Transition(locomotion, jump, "Grounded", false); Transition(jump, locomotion, "Grounded", true);
            Transition(locomotion, guard, "Guarding", true); Transition(guard, locomotion, "Guarding", false);
            Transition(guard, jump, "Grounded", false);
            int row = 0;
            foreach (var pair in new[] { ("LightAttack", "LightAttack"), ("HeavyAttack", "HeavyAttack"), ("GuardReaction", "GuardReaction"), ("HitReaction", "HitReaction"), ("Broken", "PostureBroken"), ("Dead", "HitReaction") })
            {
                var state = machine.AddState(pair.Item1, new Vector3(250 + row % 2 * 250, 290 + row / 2 * 100));
                state.motion = clip(pair.Item2);
                if (row < 2) { state.speedParameterActive = true; state.speedParameter = "AttackSpeed"; state.tag = "Attack"; }
                else state.tag = "Reaction";
                if (pair.Item1 == "Broken" || pair.Item1 == "Dead") state.speed = .7f;
                // Action exits are requested by CharacterCombat after reading the real Animator normalized time.
                var exit = state.AddTransition(locomotion); exit.hasExitTime = false; exit.duration = .08f;
                exit.AddCondition(AnimatorConditionMode.IfNot, 0, "Action");
                row++;
            }
            CombatMovesetBuilder.EnsureControllerLayout(controller);
            EditorUtility.SetDirty(controller); return controller;
        }
        static void Transition(AnimatorState from, AnimatorState to, string parameter, bool value)
        {
            var transition = from.AddTransition(to); transition.hasExitTime = false; transition.hasFixedDuration = true; transition.duration = .1f;
            transition.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0, parameter);
        }
        static WeaponData Weapon(string name, Func<string, AnimationClip> clip, bool enemy)
        {
            string path = Root + "/Configs/Weapons/" + name + ".asset";
            var data = AssetDatabase.LoadAssetAtPath<WeaponData>(path);
            if (!data)
            {
                data = ScriptableObject.CreateInstance<WeaponData>();
                if (!enemy) data.dodge.distance = PlayerSpeedSetup.PlayerDodgeBaseDistance;
                data.light = new AttackDefinition { clip = clip("LightAttack"), animatorState = "LightAttack", playbackSpeed = enemy ? .75f : 1.05f, activeStart = .25f, activeEnd = .52f, comboAcceptFrom = .77f, healthDamage = enemy ? 15 : 18, postureDamage = 24, forwardTravel = .25f };
                data.heavy = new AttackDefinition { clip = clip("HeavyAttack"), animatorState = "HeavyAttack", playbackSpeed = enemy ? 1.3f : 1.8f, activeStart = .755f, activeEnd = .83f, comboAcceptFrom = .88f, healthDamage = enemy ? 24 : 30, postureDamage = 36, forwardTravel = .65f, telegraphColor = new Color(1, .35f, .12f) };
                AssetDatabase.CreateAsset(data, path);
            }
            data.light.clip = clip("LightAttack"); data.heavy.clip = clip("HeavyAttack");
            data.light.animatorState = "LightAttack"; data.heavy.animatorState = "HeavyAttack";
            EditorUtility.SetDirty(data); return data;
        }
        static Material Material(string name, Color color, float metal = 0)
        {
            string path = CombatProjectPaths.Material(name);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.name = name; material.color = color;
                material.SetFloat("_Metallic", metal); material.SetFloat("_Smoothness", metal > 0 ? .7f : .2f);
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }
        static GameObject Primitive(string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material, bool collider, Transform parent = null)
        {
            var go = GameObject.CreatePrimitive(type); go.name = name; go.transform.SetParent(parent, false);
            go.transform.localPosition = position; go.transform.localScale = scale;
            go.layer = EnvironmentLayer; go.GetComponent<Renderer>().sharedMaterial = material;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }
        static CharacterCombat Actor(string name, Vector3 position, Quaternion rotation, int team, CombatRigData rig, RuntimeAnimatorController animatorController, WeaponData weapon, Func<string, AnimationClip> clip, Material body, Material skin, Material legs)
        {
            var root = new GameObject(name); root.layer = ActorLayer; root.transform.SetPositionAndRotation(position, rotation);
            var capsule = root.AddComponent<CharacterController>(); capsule.height = 2.1f; capsule.radius = .39f; capsule.center = Vector3.up * 1.05f;
            capsule.skinWidth = .035f; capsule.stepOffset = .3f; capsule.slopeLimit = 48; capsule.minMoveDistance = 0;
            root.AddComponent<Health>().maximum = team == 0 ? 120 : 135;
            root.AddComponent<Posture>();
            var visual = new GameObject("Visual Orientation").transform; visual.SetParent(root.transform, false); visual.localRotation = Quaternion.Euler(rig.modelEulerAngles);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(rig.model); model.name = "R15 Base Generic"; model.transform.SetParent(visual, false);
            var renderers = model.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds; foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            float scale = rig.characterHeight / bounds.size.y; model.transform.localScale *= scale;
            bounds = renderers[0].bounds; foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            // The new export is centred on its rig root; only ground the feet.
            model.transform.position += Vector3.up * (position.y - bounds.min.y);
            foreach (var renderer in renderers)
            {
                string part = renderer.name.ToLowerInvariant();
                var material = part.Contains("head") || part.Contains("hand") ? skin : part.Contains("leg") || part.Contains("foot") ? legs : body;
                renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
            }
            foreach (var t in model.GetComponentsInChildren<Transform>()) t.gameObject.layer = 0;
            var animator = model.GetComponent<Animator>(); animator.runtimeAnimatorController = animatorController; animator.applyRootMotion = false;
            var animation = root.AddComponent<CombatAnimationController>(); animation.animator = animator; animation.visual = visual;
            animation.guardReaction = clip("GuardReaction"); animation.hitReaction = clip("HitReaction");
            var detection = root.AddComponent<HitDetection>();
            detection.targetMask = 1 << ActorLayer; detection.environmentMask = 1 << EnvironmentLayer;
            var combat = root.AddComponent<CharacterCombat>(); combat.weapon = weapon; combat.team = team; combat.hitDetection = detection;
            CombatWeaponBuilder.Configure(root, rig);
            return combat;
        }
        internal static Material UnlitMaterial(string name, Color color)
        {
            string path = CombatProjectPaths.Material(name);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); material.name = name;
                material.SetColor("_BaseColor", color); material.SetFloat("_Surface", 1); material.SetFloat("_Blend", 0);
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0); material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); material.renderQueue = 3000;
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }
        static ParticleSystem CreateSparks(Transform parent)
        {
            var go = new GameObject("Contact Sparks"); go.transform.SetParent(parent);
            var particles = go.AddComponent<ParticleSystem>(); var main = particles.main;
            main.playOnAwake = false; main.loop = false; main.maxParticles = 180; main.simulationSpace = ParticleSystemSimulationSpace.World; main.gravityModifier = .7f;
            var emission = particles.emission; emission.enabled = false;
            var shape = particles.shape; shape.enabled = false;
            particles.GetComponent<ParticleSystemRenderer>().sharedMaterial = UnlitMaterial("Sparks", Color.white);
            return particles;
        }
        static void CreateUI(CharacterCombat player, CharacterCombat enemy, PlayerController input, Camera camera)
        {
            var go = new GameObject("Combat HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440, 900); scaler.matchWidthOrHeight = .5f;
            var ui = go.AddComponent<CombatUI>(); ui.player = player; ui.enemy = enemy; ui.controller = input; ui.worldCamera = camera; ui.canvasRect = (RectTransform)go.transform;
            Text Label(string name, string text, Vector2 anchor, Vector2 offset, Vector2 size, int fontSize, TextAnchor alignment = TextAnchor.MiddleLeft)
            {
                var label = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>(); label.transform.SetParent(go.transform, false);
                var rect = label.rectTransform; rect.anchorMin = rect.anchorMax = anchor; rect.anchoredPosition = offset; rect.sizeDelta = size;
                label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); label.fontSize = fontSize; label.alignment = alignment;
                label.text = text; label.color = new Color(.89f, .92f, .94f); label.raycastTarget = false; return label;
            }
            Image Bar(string name, Vector2 anchor, Vector2 offset, Vector2 size, Color color)
            {
                var background = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>(); background.transform.SetParent(go.transform, false);
                background.rectTransform.anchorMin = background.rectTransform.anchorMax = anchor; background.rectTransform.anchoredPosition = offset; background.rectTransform.sizeDelta = size;
                background.color = new Color(.025f, .04f, .055f, .94f); background.raycastTarget = false;
                var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image)).GetComponent<Image>(); fill.transform.SetParent(background.transform, false);
                fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = Vector2.one; fill.rectTransform.offsetMin = Vector2.one * 3; fill.rectTransform.offsetMax = -Vector2.one * 3;
                // Filled Images require a sprite; use a generated white pixel saved as an ordinary project asset.
                fill.sprite = WhiteSprite(); fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal; fill.fillOrigin = 0; fill.color = color; fill.raycastTarget = false; return fill;
            }
            Label("Title", "SOLO / COMBAT LAB", new Vector2(0, 1), new Vector2(180, -44), new Vector2(300, 35), 23);
            Label("Subtitle", "R15  ·  GENERIC  ·  LOCAL PVE", new Vector2(0, 1), new Vector2(180, -73), new Vector2(300, 30), 13);
            ui.enemyStatus = Label("Enemy state", "R15 · TRAINING SENTINEL", new Vector2(.5f, 1), new Vector2(0, -37), new Vector2(470, 28), 16, TextAnchor.MiddleCenter);
            ui.enemyHealth = Bar("Enemy health", new Vector2(.5f, 1), new Vector2(0, -67), new Vector2(410, 19), new Color(.78f, .22f, .19f));
            ui.enemyPosture = Bar("Enemy posture", new Vector2(.5f, 1), new Vector2(0, -88), new Vector2(410, 12), new Color(1, .66f, .19f));
            ui.enemyNumbers = Label("Enemy numbers", "", new Vector2(.5f, 1), new Vector2(0, -112), new Vector2(410, 24), 12, TextAnchor.MiddleCenter);
            Label("Player title", "HUNTER / YOU", Vector2.zero, new Vector2(205, 144), new Vector2(350, 25), 16);
            ui.playerHealth = Bar("Player health", Vector2.zero, new Vector2(205, 115), new Vector2(350, 23), new Color(.25f, .72f, .6f));
            ui.playerPosture = Bar("Player posture", Vector2.zero, new Vector2(205, 91), new Vector2(350, 12), new Color(1, .69f, .22f));
            ui.playerNumbers = Label("Player numbers", "", Vector2.zero, new Vector2(205, 64), new Vector2(350, 25), 12);
            ui.debug = Label("Combat telemetry", "", new Vector2(1, 0), new Vector2(-190, 102), new Vector2(330, 115), 14);
            Label("Controls", "WASD run  ·  T base speed  ·  SPACE jump\nLMB combo  ·  SHIFT+LMB heavy  ·  RMB block/parry\nL ALT dodge  ·  TAB lock  ·  ESC cursor  ·  R reset", new Vector2(1, 1), new Vector2(-218, -80), new Vector2(395, 105), 13);
            ui.notice = Label("Combat notice", "", new Vector2(.5f, .73f), Vector2.zero, new Vector2(750, 65), 31, TextAnchor.MiddleCenter);
            ui.prompt = Label("Context prompt", "", new Vector2(.5f, .19f), Vector2.zero, new Vector2(600, 45), 21, TextAnchor.MiddleCenter);
            ui.lockMarker = Label("Lock marker", "", new Vector2(.5f, .5f), Vector2.zero, new Vector2(60, 60), 34, TextAnchor.MiddleCenter);
            ui.telegraph = Label("Enemy windup", "", new Vector2(.5f, .5f), Vector2.zero, new Vector2(150, 40), 20, TextAnchor.MiddleCenter);
            var flash = new GameObject("Deflect flash", typeof(RectTransform), typeof(Image)).GetComponent<Image>(); flash.transform.SetParent(go.transform, false);
            flash.rectTransform.anchorMin = Vector2.zero; flash.rectTransform.anchorMax = Vector2.one; flash.rectTransform.offsetMin = flash.rectTransform.offsetMax = Vector2.zero;
            flash.color = Color.clear; flash.raycastTarget = false; ui.flash = flash;
            CombatWeaponCatalogBuilder.AddWeaponLabel(ui);
            var progression = AssetDatabase.LoadAssetAtPath<CharacterProgressionData>(CharacterProgressionSetup.ConfigPath);
            if (progression)
            {
                CharacterProgressionSetup.ConfigurePlayer(player, progression);
                CharacterProgressionSetup.ConfigureUI(ui, player);
            }
        }
        static Sprite WhiteSprite()
        {
            const string path = Root + "/Materials/UI/UIWhite.png";
            if (!File.Exists(path))
            {
                var texture = new Texture2D(2, 2); texture.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white }); texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG()); Object.DestroyImmediate(texture); AssetDatabase.ImportAsset(path);
            }
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false; importer.textureCompression = TextureImporterCompression.Uncompressed; importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path) ?? throw new InvalidOperationException("HUD white sprite failed to import.");
        }
        public static void ValidateScene(CharacterCombat player, CharacterCombat enemy)
        {
            foreach (var actor in new[] { player, enemy })
            {
                var animator = actor.GetComponent<CombatAnimationController>().animator;
                if (!animator.avatar || !animator.avatar.isValid || animator.avatar.isHuman || !animator.runtimeAnimatorController || animator.applyRootMotion)
                    throw new InvalidOperationException(actor.name + ": Invalid Generic animation configuration.");
                if (!actor.hitDetection.bladeTip || !actor.hitDetection.bladeBase || !actor.weapon.light.clip || !actor.weapon.heavy.clip)
                    throw new InvalidOperationException(actor.name + ": Missing combat references.");
                if ((actor.hitDetection.targetMask.value & (1 << ActorLayer)) == 0 || (actor.hitDetection.environmentMask.value & (1 << EnvironmentLayer)) == 0)
                    throw new InvalidOperationException(actor.name + ": Combat collision masks are not configured.");
            }
            if (!player.GetComponent<PlayerController>().cameraRig || !enemy.GetComponent<EnemyAI>().target)
                throw new InvalidOperationException("Missing scene dependencies.");
        }
    }
}
