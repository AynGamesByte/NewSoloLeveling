using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    // Focused, repeatable authoring. Existing enemy prefabs and balance assets are preserved.
    public static class BrainrotContentSetup
    {
        public const string Art = "Assets/Game/Art/Characters/Brainrots";
        public const string Prefabs = "Assets/Game/Prefabs/Characters/Brainrots";
        public const string Configs = "Assets/Game/Configs/Brainrots";
        public const string Clips = "Assets/Game/Animations/Clips/Brainrots";
        public const string ControllerPath = "Assets/Game/Animations/Controllers/Brainrot.controller";
        const string Materials = "Assets/Game/Materials/Characters/Brainrots";
        static readonly string[] Packs = { "BR_COMMON", "BR_EPIC_REAL", "BR_LEGENDARY_REAL", "BR_MYTHICAL", "BR_COSMIC" };
        static readonly string[] Categories = { "Common", "Epic", "Legendary", "Mythical", "Cosmic" };
        const float PivotHeight = .85f;

        [MenuItem("Tools/Brainrots/Organize Assets and Create Missing Prefabs")]
        public static void CreateContent()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
            Folder(Art + "/Models"); Folder(Art + "/Textures"); Folder(Prefabs); Folder(Configs); Folder(Clips); Folder(Materials);
            foreach (var pack in Packs) MoveIfNeeded("Assets/" + pack + ".fbx", Art + "/Models/" + pack + ".fbx");
            string atlasPath = WorldPaletteMigration.PalettePath;
            var textureImporter = (TextureImporter)AssetImporter.GetAtPath(atlasPath);
            if (textureImporter.filterMode != FilterMode.Point || textureImporter.mipmapEnabled || textureImporter.wrapMode != TextureWrapMode.Clamp)
            {
                textureImporter.filterMode = FilterMode.Point;
                textureImporter.mipmapEnabled = false;
                textureImporter.wrapMode = TextureWrapMode.Clamp;
                textureImporter.textureCompression = TextureImporterCompression.Uncompressed;
                textureImporter.SaveAndReimport();
            }
            var material = AssetDatabase.LoadAssetAtPath<Material>(Materials + "/BrainrotAtlas.mat");
            if (!material)
            {
                material = new Material(Shader.Find("SoloLeveling/Atlas World Studs")) { name = "Brainrot Atlas" };
                material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(atlasPath));
                material.SetTexture("_StudNormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>(WorldPaletteMigration.StudPath));
                material.SetFloat("_StudSize", .5f); material.SetFloat("_StudsPerTile", 8); material.SetFloat("_StudStrength", .75f);
                material.SetColor("_BaseColor", Color.white); material.SetFloat("_Smoothness", 0);
                material.enableInstancing = true;
                AssetDatabase.CreateAsset(material, Materials + "/BrainrotAtlas.mat");
            }
            var animations = CreateClips();
            var controller = CreateController(animations);
            var balance = AssetDatabase.LoadAssetAtPath<BrainrotBalanceData>(Configs + "/BrainrotBalance.asset");
            if (!balance) { balance = ScriptableObject.CreateInstance<BrainrotBalanceData>(); AssetDatabase.CreateAsset(balance, Configs + "/BrainrotBalance.asset"); }
            var weapon = AssetDatabase.LoadAssetAtPath<WeaponData>(Configs + "/BrainrotAttacks.asset");
            if (!weapon)
            {
                weapon = ScriptableObject.CreateInstance<WeaponData>();
                weapon.requiredStrength = 0; weapon.requiredDexterity = 0;
                weapon.strengthDamageScaling = weapon.dexterityDamageScaling = 0;
                weapon.light = new AttackDefinition { clip = animations["LightAttack"], animatorState = "LightAttack", activeStart = .4f,
                    activeEnd = .52f, comboAcceptFrom = .88f, healthDamage = 5, postureDamage = 12, forwardTravel = .25f };
                weapon.heavy = new AttackDefinition { clip = animations["HeavyAttack"], animatorState = "HeavyAttack", activeStart = .72f,
                    activeEnd = .755f, comboAcceptFrom = .93f, healthDamage = 10, postureDamage = 22, forwardTravel = 0,
                    areaRadius = 3, telegraphColor = new Color(1, .25f, .05f) };
                AssetDatabase.CreateAsset(weapon, Configs + "/BrainrotAttacks.asset");
            }
            var dangerMaterial = CreateDangerMaterial();
            var ring = CircleMesh("DangerRing", .92f);
            var disk = CircleMesh("DangerFill", 0);
            int created = 0;
            for (int pack = 0; pack < Packs.Length; pack++)
            {
                string modelPath = Art + "/Models/" + Packs[pack] + ".fbx";
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                if (!model) throw new FileNotFoundException(modelPath);
                var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
                bool changed = false;
                foreach (var source in model.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m).Distinct())
                {
                    if (source == material) continue;
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), source.name), material);
                    changed = true;
                }
                if (changed) importer.SaveAndReimport();
                model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                Folder(Prefabs + "/" + Categories[pack]);
                foreach (Transform source in model.transform)
                {
                    string path = Prefabs + "/" + Categories[pack] + "/" + source.name + ".prefab";
                    if (AssetDatabase.LoadAssetAtPath<GameObject>(path)) continue;
                    CreateEnemy(source, path, material, controller, balance, weapon, ring, disk, dangerMaterial);
                    created++;
                }
            }
            AssetDatabase.SaveAssets();
            BrainrotAttackSetup.Apply();
            Debug.Log("Brainrots: organized 5 packs and atlas; created " + created + " enemy prefabs.");
        }

        static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            Folder(parent); AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static void MoveIfNeeded(string from, string to)
        {
            if (!AssetDatabase.LoadMainAssetAtPath(from))
            {
                if (!AssetDatabase.LoadMainAssetAtPath(to)) throw new FileNotFoundException(from + " or " + to);
                return;
            }
            if (AssetDatabase.LoadMainAssetAtPath(to)) throw new InvalidOperationException("Destination already exists: " + to);
            string error = AssetDatabase.MoveAsset(from, to);
            if (!string.IsNullOrEmpty(error)) throw new IOException(error);
        }

        static Dictionary<string, AnimationClip> CreateClips()
        {
            var result = new Dictionary<string, AnimationClip>();
            result["Idle"] = Clip("Idle", 1.6f, true, new[] { 0f, .5f, 1f },
                new[] { 0f, .025f, 0f }, new[] { 0f, 0f, 0f }, new[] { 0f, -2f, 0f }, new[] { 0f, 0f, 0f }, new[] { 0f, 0f, 0f });
            result["Walk"] = Clip("Walk", 1.05f, true, new[] { 0f, .25f, .5f, .75f, 1f },
                new[] { 0f, .08f, 0f, .08f, 0f }, new float[5], new[] { 3f, 0f, 3f, 0f, 3f },
                new[] { 0f, -3f, 0f, 3f, 0f }, new[] { 5f, 0f, -5f, 0f, 5f });
            result["Run"] = Clip("Run", .55f, true, new[] { 0f, .25f, .5f, .75f, 1f },
                new[] { 0f, .2f, 0f, .2f, 0f }, new float[5], new[] { 11f, 7f, 11f, 7f, 11f },
                new float[5], new[] { 9f, 0f, -9f, 0f, 9f });
            result["LightAttack"] = Clip("LightAttack", 1.15f, false, new[] { 0f, .12f, .34f, .4f, .48f, .65f, 1f },
                new[] { 0f, -.03f, -.04f, .08f, .05f, 0f, 0f }, new[] { 0f, -.13f, -.18f, .35f, .43f, .06f, 0f },
                new[] { 0f, -18f, -28f, 32f, 36f, 5f, 0f }, new float[7], new float[7]);
            result["HeavyAttack"] = Clip("HeavyAttack", 2.4f, false, new[] { 0f, .13f, .3f, .52f, .63f, .72f, .76f, .88f, 1f },
                new[] { 0f, -.12f, 1.7f, 2.6f, 2.7f, 0f, .1f, 0f, 0f }, new float[9],
                new[] { 0f, -10f, 0f, 0f, 0f, 12f, -5f, 0f, 0f },
                new[] { 0f, 0f, 120f, 560f, 720f, 720f, 720f, 720f, 720f }, new float[9],
                new[] { 1f, .82f, 1.1f, 1f, 1f, .73f, 1.12f, 1f, 1f });
            result["HitReaction"] = Clip("HitReaction", .3f, false, new[] { 0f, .25f, 1f },
                new[] { 0f, .03f, 0f }, new[] { 0f, -.16f, 0f }, new[] { 0f, -18f, 0f }, new float[3], new[] { 0f, 6f, 0f });
            result["GuardReaction"] = Clip("GuardReaction", .35f, false, new[] { 0f, .25f, 1f },
                new[] { 0f, .08f, 0f }, new[] { 0f, -.23f, 0f }, new[] { 0f, -27f, 0f }, new float[3], new[] { 0f, -9f, 0f });
            result["Broken"] = Clip("Broken", .65f, true, new[] { 0f, .25f, .5f, .75f, 1f },
                new[] { -.12f, -.15f, -.12f, -.15f, -.12f }, new float[5], new[] { 16f, 13f, 16f, 13f, 16f },
                new float[5], new[] { -11f, 0f, 11f, 0f, -11f });
            result["Dead"] = Clip("Dead", .4f, false, new[] { 0f, 1f }, new float[2], new float[2], new float[2], new float[2], new float[2]);
            return result;
        }

        static AnimationClip Clip(string name, float duration, bool loop, float[] times, float[] y, float[] z,
            float[] pitch, float[] yaw, float[] roll, float[] stretch = null)
        {
            string path = Clips + "/Brainrot_" + name + ".anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip) return clip;
            clip = new AnimationClip { name = "Brainrot " + name, frameRate = 60 };
            Curve(clip, "m_LocalPosition.x", times, new float[times.Length], duration);
            Curve(clip, "m_LocalPosition.y", times, y.Select(v => v + PivotHeight).ToArray(), duration);
            Curve(clip, "m_LocalPosition.z", times, z, duration);
            Curve(clip, "localEulerAnglesRaw.x", times, pitch, duration);
            Curve(clip, "localEulerAnglesRaw.y", times, yaw, duration, true);
            Curve(clip, "localEulerAnglesRaw.z", times, roll, duration);
            var scaleY = stretch ?? Enumerable.Repeat(1f, times.Length).ToArray();
            var scaleXZ = scaleY.Select(v => 1 / Mathf.Sqrt(v)).ToArray();
            Curve(clip, "m_LocalScale.y", times, scaleY, duration);
            Curve(clip, "m_LocalScale.x", times, scaleXZ, duration);
            Curve(clip, "m_LocalScale.z", times, scaleXZ, duration);
            var settings = AnimationUtility.GetAnimationClipSettings(clip); settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        static void Curve(AnimationClip clip, string property, float[] times, float[] values, float duration, bool linear = false)
        {
            var keys = new Keyframe[times.Length];
            for (int i = 0; i < keys.Length; i++) keys[i] = new Keyframe(times[i] * duration, values[i]);
            var curve = new AnimationCurve(keys);
            for (int i = 0; i < keys.Length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve, i, linear ? AnimationUtility.TangentMode.Linear : AnimationUtility.TangentMode.ClampedAuto);
                AnimationUtility.SetKeyRightTangentMode(curve, i, linear ? AnimationUtility.TangentMode.Linear : AnimationUtility.TangentMode.ClampedAuto);
            }
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("Motion", typeof(Transform), property), curve);
        }

        static AnimatorController CreateController(Dictionary<string, AnimationClip> clips)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller) return controller;
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("MoveSpeed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Guarding", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Action", AnimatorControllerParameterType.Bool);
            controller.AddParameter("AttackSpeed", AnimatorControllerParameterType.Float);
            controller.AddParameter("DodgeSpeed", AnimatorControllerParameterType.Float);
            var parameters = controller.parameters;
            for (int i = 0; i < parameters.Length; i++) if (parameters[i].name == "AttackSpeed") parameters[i].defaultFloat = 1;
            controller.parameters = parameters;
            var machine = controller.layers[0].stateMachine;
            var locomotion = machine.AddState("Locomotion");
            var blend = new BlendTree { name = "Brainrot Idle Walk Run", blendType = BlendTreeType.Simple1D,
                blendParameter = "MoveSpeed", useAutomaticThresholds = false };
            AssetDatabase.AddObjectToAsset(blend, controller);
            blend.AddChild(clips["Idle"], 0); blend.AddChild(clips["Walk"], .45f); blend.AddChild(clips["Run"], 1);
            locomotion.motion = blend; machine.defaultState = locomotion;
            foreach (string stateName in new[] { "LightAttack", "HeavyAttack", "HitReaction", "GuardReaction", "Broken", "Dead" })
            {
                var state = machine.AddState(stateName); state.motion = clips[stateName];
                if (stateName.EndsWith("Attack")) { state.speedParameter = "AttackSpeed"; state.speedParameterActive = true; }
                var exit = state.AddTransition(locomotion); exit.hasExitTime = false; exit.duration = .08f;
                exit.AddCondition(AnimatorConditionMode.IfNot, 0, "Action");
            }
            EditorUtility.SetDirty(controller);
            return controller;
        }

        static Material CreateDangerMaterial()
        {
            string path = Materials + "/DangerArea.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "Brainrot Danger Area" };
            material.SetFloat("_Surface", 1); material.SetFloat("_Blend", 0);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0); material.SetFloat("_Cull", 0);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent"); material.renderQueue = 3000;
            material.SetColor("_BaseColor", new Color(1, .2f, .04f, .4f));
            AssetDatabase.CreateAsset(material, path); return material;
        }

        static Mesh CircleMesh(string name, float inner)
        {
            string path = Art + "/" + name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh) return mesh;
            const int segments = 64;
            var vertices = new Vector3[(segments + 1) * 2];
            var triangles = new int[segments * 6];
            for (int i = 0; i <= segments; i++)
            {
                float angle = i / (float)segments * Mathf.PI * 2;
                Vector3 p = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                vertices[i * 2] = p * inner; vertices[i * 2 + 1] = p;
                if (i == segments) continue;
                int v = i * 2, t = i * 6;
                triangles[t] = v; triangles[t + 1] = v + 2; triangles[t + 2] = v + 1;
                triangles[t + 3] = v + 1; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
            }
            mesh = new Mesh { name = name, vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); AssetDatabase.CreateAsset(mesh, path); return mesh;
        }

        static void CreateEnemy(Transform source, string path, Material material, RuntimeAnimatorController controller,
            BrainrotBalanceData balance, WeaponData weapon, Mesh ring, Mesh disk, Material dangerMaterial)
        {
            var root = new GameObject(source.name) { layer = 9 };
            try
            {
                var visual = Child(root.transform, "Visual");
                var motion = Child(visual, "Motion"); motion.localPosition = Vector3.up * PivotHeight;
                var model = Object.Instantiate(source.gameObject, motion); model.name = "Model";
                foreach (var filter in model.GetComponentsInChildren<MeshFilter>(true))
                    filter.sharedMesh = WorldPaletteMigration.CharacterMeshForAuthoring(filter.sharedMesh);
                foreach (var t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 0;
                foreach (var a in model.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
                var renderers = model.GetComponentsInChildren<Renderer>(true);
                var bounds = renderers[0].bounds;
                foreach (var r in renderers) { bounds.Encapsulate(r.bounds); r.sharedMaterials = Enumerable.Repeat(material, r.sharedMaterials.Length).ToArray(); }
                float scale = Mathf.Min(1.85f / Mathf.Max(.01f, bounds.size.y), 2.8f / Mathf.Max(bounds.size.x, bounds.size.z));
                model.transform.localScale *= scale;
                bounds = renderers[0].bounds; foreach (var r in renderers) bounds.Encapsulate(r.bounds);
                model.transform.position += new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);
                var capsule = root.AddComponent<CharacterController>();
                capsule.height = 2.1f; capsule.center = Vector3.up * 1.05f;
                capsule.radius = Mathf.Clamp(Mathf.Min(bounds.size.x, bounds.size.z) * .32f, .35f, .65f);
                capsule.skinWidth = .035f; capsule.stepOffset = .25f; capsule.slopeLimit = 48;
                var health = root.AddComponent<Health>(); health.maximum = balance.HealthAt(1);
                var posture = root.AddComponent<Posture>(); posture.maximum = balance.PostureAt(1); posture.brokenDuration = 2;
                posture.recoveryPerSecond = 12; posture.recoveryDelay = 2;
                var animator = visual.gameObject.AddComponent<Animator>(); animator.runtimeAnimatorController = controller;
                var animation = root.AddComponent<CombatAnimationController>(); animation.visual = visual; animation.animator = animator;
                var hit = root.AddComponent<HitDetection>();
                hit.bladeBase = Child(motion, "Blade Base"); hit.bladeBase.localPosition = new Vector3(0, .15f, .35f);
                hit.bladeTip = Child(motion, "Blade Tip"); hit.bladeTip.localPosition = new Vector3(0, .2f, 1.15f);
                hit.bladeRadius = .25f; hit.contactPadding = .04f;
                var combat = root.AddComponent<CharacterCombat>(); combat.team = 1; combat.weapon = weapon; combat.hitDetection = hit;
                combat.autoRespawn = false; combat.allowDeathblow = false; combat.brokenDamageMultiplier = balance.brokenDamageMultiplier;
                combat.experienceReward = balance.ExperienceAt(1);
                var enemy = root.AddComponent<BrainrotEnemy>(); enemy.displayName = source.name; enemy.balance = balance;
                BrainrotZoneProgressionSetup.ConfigurePressure(enemy);
                var telegraph = root.AddComponent<BrainrotTelegraph>(); telegraph.combat = combat;
                telegraph.dangerArea = Area(root.transform, "Danger Ring", ring, dangerMaterial, .075f);
                telegraph.progressArea = Area(root.transform, "Danger Fill", disk, dangerMaterial, .065f);
                telegraph.dangerRenderer = telegraph.dangerArea.GetComponent<Renderer>();
                telegraph.progressRenderer = telegraph.progressArea.GetComponent<Renderer>();
                if (AssetDatabase.LoadAssetAtPath<GameObject>(CombatFeelSetup.PresetPath)) CombatFeelSetup.AddActorFeedback(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { Object.DestroyImmediate(root); }
        }

        static Transform Child(Transform parent, string name)
        { var t = new GameObject(name).transform; t.SetParent(parent, false); return t; }

        static Transform Area(Transform parent, string name, Mesh mesh, Material material, float height)
        {
            var t = Child(parent, name); t.localPosition = Vector3.up * height;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = t.gameObject.AddComponent<MeshRenderer>(); renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; renderer.receiveShadows = false;
            t.gameObject.SetActive(false); return t;
        }

        [MenuItem("Tools/Brainrots/Add Spawn Points to Current Forest")]
        public static void AddForestSpawns()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Game/Scenes/ForestTest.unity" || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open ForestTest in Edit Mode first.");
            if (GameObject.Find("Brainrot Spawns")) throw new InvalidOperationException("Forest spawn setup already exists; edit its zones and points in Inspector.");
            var player = GameObject.Find("Player").GetComponent<CharacterCombat>();
            var root = new GameObject("Brainrot Spawns"); Undo.RegisterCreatedObjectUndo(root, "Add forest brainrot spawns");
            var spawner = root.AddComponent<BrainrotSpawner>(); spawner.player = player;
            var zone = Child(root.transform, "Forest - Common Lv1-5").gameObject.AddComponent<BrainrotSpawnZone>();
            zone.population = 12; zone.minimumLevel = 1; zone.maximumLevel = 5;
            zone.prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { Prefabs + "/Common" })
                .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)).GetComponent<BrainrotEnemy>()).ToArray();
            var positions = new[] { new Vector2(5,33),new Vector2(-22,42),new Vector2(25,29),new Vector2(-3,47),new Vector2(23,54),new Vector2(-4,60),
                new Vector2(13,68),new Vector2(-20,65),new Vector2(-3,81),new Vector2(15,80),new Vector2(-14,89),new Vector2(5,98),
                new Vector2(-6,114),new Vector2(23,113),new Vector2(-24,132),new Vector2(-6,129),new Vector2(0,136),new Vector2(25,147),
                new Vector2(-24,153),new Vector2(-22,164),new Vector2(-22,177),new Vector2(-27,188),new Vector2(-44,199),new Vector2(-27,203),
                new Vector2(-16,208),new Vector2(-4,218),new Vector2(-39,237),new Vector2(-23,239),new Vector2(-19,248),new Vector2(-40,252),
                new Vector2(-39,260),new Vector2(-1,255) };
            Physics.SyncTransforms();
            var points = new List<Transform>();
            foreach (var p in positions)
            {
                // Test close alternatives when an authored candidate touches a tree or rock.
                bool placed = false;
                for (int attempt = 0; attempt < 9 && !placed; attempt++)
                {
                    float angle = (attempt - 1) * Mathf.PI * .25f;
                    Vector3 candidate = new Vector3(p.x, 3, p.y) + (attempt == 0 ? Vector3.zero : new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * 2);
                    if (!Physics.Raycast(candidate, Vector3.down, out var hit, 5, 1 << 10, QueryTriggerInteraction.Ignore) || hit.normal.y < .9f || hit.point.y > .3f) continue;
                    Vector3 position = hit.point + Vector3.up * .06f;
                    if (Physics.CheckCapsule(position + Vector3.up * .8f, position + Vector3.up * 1.6f, .7f, 1 << 10, QueryTriggerInteraction.Ignore)) continue;
                    var point = Child(zone.transform, "Spawn " + (points.Count + 1).ToString("00"));
                    point.position = position; point.rotation = Quaternion.Euler(0, points.Count * 137.5f, 0);
                    points.Add(point); placed = true;
                }
            }
            zone.spawnPoints = points.ToArray(); spawner.zones = new[] { zone };
            if (points.Count < zone.population) throw new InvalidOperationException("Insufficient clear points: " + points.Count);
            var ui = Object.FindFirstObjectByType<CombatUI>();
            if (ui)
            {
                Undo.RecordObject(ui, "Use nearby brainrot HUD");
                ui.selectNearbyEnemy = true;
                ui.enemyReadoutObjects = new[] { "Enemy state", "Enemy health", "Enemy posture", "Enemy numbers" }
                    .Select(n => ui.transform.Find(n).gameObject).ToArray();
                ui.transform.Find("Title").GetComponent<UnityEngine.UI.Text>().text = "SOLO / FOREST";
                ui.transform.Find("Subtitle").GetComponent<UnityEngine.UI.Text>().text = "BRAINROTS · LOCAL PVE";
                EditorUtility.SetDirty(ui);
            }
            var sentinel = GameObject.Find("TrainingSentinel");
            if (sentinel) { Undo.RecordObject(sentinel, "Replace forest training enemy"); sentinel.SetActive(false); }
            EditorSceneManager.MarkSceneDirty(scene);
            // Explicit scene saving belongs to the caller after inspection, never to this setup menu.
            Debug.Log("Brainrots: forest zone has " + points.Count + " clear spawn points, target population " + zone.population + ". Scene left unsaved for inspection.");
        }
    }
}
