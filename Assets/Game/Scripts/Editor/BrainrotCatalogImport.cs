using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using SoloLeveling.Combat.Editor;

namespace SoloLeveling.Brainrots.Editor
{
    // Replays a checked-in snapshot. EscapeWave and Addressables are not required at runtime or on rerun.
    public static class BrainrotCatalogImport
    {
        public const string Root = "Assets/Game/Configs/Brainrots/EscapeWave";
        public const string DatabasePath = Root + "/BrainrotDatabase.asset";
        const string CombatPrefabs = "Assets/Game/Prefabs/Characters/Brainrots";
        const string SurfacePath = "Assets/Game/Materials/Characters/Brainrots/BrainrotAtlas.mat";

        [Serializable] public sealed class SourceCatalog
        {
            public string sourceProject;
            public int sourceDefinitionCount, sourceMutationCount;
            public DefinitionRecord[] definitions;
            public MutationRecord[] mods;
            public string[] sourceIssues;
        }
        [Serializable] public sealed class DefinitionRecord
        {
            public string id, displayName, sourceVisualName, sourceDefinitionPath;
            public string iconAddressKey, visualPrefabAddressKey, pickupSfxAddressKey;
            public int rarity;
            public double baseIncomePerSec, incomeGrowth, baseUpgradeCost, upgradeCostGrowth;
            public float pickupSfxVolume;
            public string iconPath, audioPath, combatPrefabPath, meshPath, meshGuid;
            public long meshFileId;
        }
        [Serializable] public sealed class MutationRecord
        {
            public string id, sourceId, displayName, vfxPrefabAddressKey, vfxPath;
            public float incomeMultiplier, emissionIntensity;
            public bool tintVisuals, enableEmission;
            public Color tintColor, emissionColor;
        }

        [MenuItem("Tools/Brainrots/Import EscapeWave Catalog")]
        public static void ApplyMenu() => Debug.Log(Apply());

        public static string Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("Import the catalog in idle Edit Mode.");
            var source = JsonUtility.FromJson<SourceCatalog>(File.ReadAllText(Root + "/SourceCatalog.json"));
            if (source == null || source.definitions == null || source.mods == null)
                throw new InvalidOperationException("The checked-in source catalog is invalid.");
            foreach (string folder in new[] { "Definitions", "Mutations", "Visuals", "VisualMeshes", "MutationVisuals" })
                EnsureFolder(Root + "/" + folder);
            var db = AssetDatabase.LoadAssetAtPath<BrainrotDatabase>(DatabasePath);
            if (!db) { db = ScriptableObject.CreateInstance<BrainrotDatabase>(); AssetDatabase.CreateAsset(db, DatabasePath); }
            int created = 0;
            foreach (var entry in source.definitions)
            {
                string path = Root + "/Definitions/" + entry.id + ".asset";
                var definition = AssetDatabase.LoadAssetAtPath<BrainrotDefinition>(path);
                if (!definition)
                {
                    definition = ScriptableObject.CreateInstance<BrainrotDefinition>();
                    definition.id = entry.id; definition.displayName = entry.displayName;
                    definition.rarity = (BrainrotRarity)entry.rarity;
                    definition.baseIncomePerSec = entry.baseIncomePerSec; definition.incomeGrowth = entry.incomeGrowth;
                    definition.baseUpgradeCost = entry.baseUpgradeCost; definition.upgradeCostGrowth = entry.upgradeCostGrowth;
                    definition.pickupSfxVolume = entry.pickupSfxVolume;
                    definition.sourceVisualName = entry.sourceVisualName;
                    definition.iconAddressKey = entry.iconAddressKey;
                    definition.visualPrefabAddressKey = entry.visualPrefabAddressKey;
                    definition.pickupSfxAddressKey = entry.pickupSfxAddressKey;
                    AssetDatabase.CreateAsset(definition, path); created++;
                }
                if (!definition.icon) definition.icon = AssetDatabase.LoadAssetAtPath<Sprite>(entry.iconPath);
                if (!definition.pickupSfx) definition.pickupSfx = AssetDatabase.LoadAssetAtPath<AudioClip>(entry.audioPath);
                if (!definition.visualPrefab) definition.visualPrefab = CreateVisual(entry);
                if (!definition.icon || !definition.pickupSfx || !definition.visualPrefab)
                    throw new InvalidOperationException("Incomplete direct asset references for " + entry.id + " / " + entry.displayName);
                if (!db.brainrots.Contains(definition)) db.brainrots.Add(definition);
                EditorUtility.SetDirty(definition);
            }
            // The current game contains one additional Common species absent from EscapeWave's database.
            AddLocalTimCheese(db);
            foreach (var entry in source.mods)
            {
                string path = Root + "/Mutations/" + entry.id + ".asset";
                var mod = AssetDatabase.LoadAssetAtPath<BrainrotModDefinition>(path);
                if (!mod)
                {
                    mod = ScriptableObject.CreateInstance<BrainrotModDefinition>();
                    mod.id = entry.id; mod.sourceId = entry.sourceId; mod.displayName = entry.displayName;
                    mod.incomeMultiplier = entry.incomeMultiplier;
                    mod.tintVisuals = entry.tintVisuals; mod.tintColor = entry.tintColor;
                    mod.enableEmission = entry.enableEmission; mod.emissionColor = entry.emissionColor;
                    mod.emissionIntensity = entry.emissionIntensity;
                    mod.vfxPrefabAddressKey = entry.vfxPrefabAddressKey;
                    AssetDatabase.CreateAsset(mod, path);
                }
                if (!mod.vfxPrefab) mod.vfxPrefab = CreateMutationVisual(entry);
                if (!db.mods.Contains(mod)) db.mods.Add(mod);
                EditorUtility.SetDirty(mod);
            }
            db.InvalidateCache(); db.Warmup(); EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            return "EscapeWave catalog ready: " + source.definitions.Length + " source definitions + Tim Cheese, "
                + source.mods.Length + " mutations; new definitions=" + created + ". Spawning/combat assets untouched.";
        }

        public static string Validate()
        {
            var source = JsonUtility.FromJson<SourceCatalog>(File.ReadAllText(Root + "/SourceCatalog.json"));
            var db = AssetDatabase.LoadAssetAtPath<BrainrotDatabase>(DatabasePath);
            if (!db) throw new InvalidOperationException("Catalog database has not been authored.");
            db.InvalidateCache(); db.Warmup();
            var errors = new List<string>();
            if (db.brainrots.Count != source.definitions.Length + 1) errors.Add("Definition count mismatch.");
            if (db.mods.Count != source.mods.Length) errors.Add("Mutation count mismatch.");
            if (db.brainrots.Select(d => d.id.ToLowerInvariant()).Distinct().Count() != db.brainrots.Count)
                errors.Add("Duplicate definition IDs.");
            if (db.mods.Select(d => d.id.ToLowerInvariant()).Distinct().Count() != db.mods.Count)
                errors.Add("Duplicate mutation IDs.");
            foreach (var entry in source.definitions)
            {
                var definition = db.GetBrainrot(entry.id);
                if (!definition) { errors.Add("Missing definition " + entry.id); continue; }
                if (definition.rarity != (BrainrotRarity)entry.rarity || definition.baseIncomePerSec != entry.baseIncomePerSec
                    || definition.incomeGrowth != entry.incomeGrowth || definition.baseUpgradeCost != entry.baseUpgradeCost
                    || definition.upgradeCostGrowth != entry.upgradeCostGrowth) errors.Add("Source economics differ for " + entry.id);
                if (!definition.icon || !definition.pickupSfx) errors.Add("Missing icon/audio " + entry.id);
                if (!definition.visualPrefab) { errors.Add("Missing visual " + entry.id); continue; }
                if (definition.visualPrefab.GetComponentsInChildren<MonoBehaviour>(true).Length > 0
                    || definition.visualPrefab.GetComponentsInChildren<Collider>(true).Length > 0
                    || definition.visualPrefab.GetComponentsInChildren<Rigidbody>(true).Length > 0)
                    errors.Add("Gameplay component in display prefab " + entry.id);
                foreach (var transform in definition.visualPrefab.GetComponentsInChildren<Transform>(true))
                    if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject) > 0)
                        errors.Add("Missing display script " + entry.id);
            }
            int mapped = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { CombatPrefabs }))
            {
                string name = Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(guid));
                if (!db.GetByVisualName(name)) errors.Add("Unmapped current combat species " + name);
                else mapped++;
            }
            foreach (var entry in source.mods)
            {
                var mod = db.GetMod(entry.id);
                if (!mod || !mod.vfxPrefab || mod.incomeMultiplier != entry.incomeMultiplier)
                    errors.Add("Mutation mismatch " + entry.id);
            }
            if (errors.Count > 0) throw new InvalidOperationException(string.Join("\n", errors));
            return "Catalog validation PASS: " + source.definitions.Length + " source economics/icons/voices, "
                + db.brainrots.Count + " visual-only definitions, " + db.mods.Count + " mutations, "
                + mapped + " current combat species mapped.";
        }

        static void AddLocalTimCheese(BrainrotDatabase db)
        {
            const string id = "BR_LOCAL_TIM_CHEESE";
            string path = Root + "/Definitions/" + id + ".asset";
            var definition = AssetDatabase.LoadAssetAtPath<BrainrotDefinition>(path);
            if (!definition)
            {
                definition = ScriptableObject.CreateInstance<BrainrotDefinition>();
                definition.id = id; definition.displayName = definition.sourceVisualName = "Tim Cheese";
                definition.rarity = BrainrotRarity.Common;
                definition.baseIncomePerSec = 2; definition.incomeGrowth = 1.15;
                definition.baseUpgradeCost = 10; definition.upgradeCostGrowth = 1.3;
                AssetDatabase.CreateAsset(definition, path);
            }
            if (!definition.visualPrefab)
                definition.visualPrefab = CreateVisual(new DefinitionRecord { id = id, sourceVisualName = "Tim Cheese",
                    combatPrefabPath = CombatPrefabs + "/Common/Tim Cheese.prefab" });
            if (!db.brainrots.Contains(definition)) db.brainrots.Add(definition);
            EditorUtility.SetDirty(definition);
        }

        static GameObject CreateVisual(DefinitionRecord entry)
        {
            string path = Root + "/Visuals/Visual_" + entry.id + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing) return existing;
            GameObject root = new GameObject(entry.sourceVisualName);
            try
            {
                if (!string.IsNullOrEmpty(entry.combatPrefabPath))
                {
                    var combat = AssetDatabase.LoadAssetAtPath<GameObject>(entry.combatPrefabPath);
                    if (!combat) throw new InvalidOperationException("Missing current combat prefab " + entry.combatPrefabPath);
                    var model = combat.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Model");
                    if (!model) throw new InvalidOperationException("No authored Model in " + entry.combatPrefabPath);
                    Object.Instantiate(model.gameObject, root.transform, false);
                    foreach (var component in root.GetComponentsInChildren<Component>(true))
                        if (component && !(component is Transform) && !(component is MeshFilter)
                            && !(component is MeshRenderer) && !(component is SkinnedMeshRenderer)) Object.DestroyImmediate(component);
                }
                else
                {
                    Mesh source = null;
                    foreach (var candidate in AssetDatabase.LoadAllAssetsAtPath(entry.meshPath).OfType<Mesh>())
                    {
                        string guid; long localId;
                        if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(candidate, out guid, out localId)
                            && localId == entry.meshFileId) { source = candidate; break; }
                    }
                    if (!source) throw new InvalidOperationException("Missing imported mesh " + entry.sourceVisualName + " / " + entry.meshFileId);
                    string meshPath = Root + "/VisualMeshes/" + entry.id + ".asset";
                    var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                    if (!mesh)
                    {
                        int repaired;
                        mesh = PaletteMeshRemapper.RemapCopy(source,
                            uv => WorldPaletteMigration.ResolveUV("Character", "", uv), out repaired);
                        if (PaletteMeshRemapper.GeometrySignature(mesh) != PaletteMeshRemapper.GeometrySignature(source))
                            throw new InvalidOperationException("Palette conversion changed mesh geometry " + entry.id);
                        AssetDatabase.CreateAsset(mesh, meshPath);
                    }
                    root.AddComponent<MeshFilter>().sharedMesh = mesh;
                    root.AddComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(SurfacePath);
                }
                NormalizeVisual(root);
                return PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { Object.DestroyImmediate(root); }
        }

        static void NormalizeVisual(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) throw new InvalidOperationException("A visual must have a renderer: " + root.name);
            Bounds bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            float scale = 1.8f / Mathf.Max(.01f, bounds.size.y);
            // A stable unit display: feet at zero, centered, 1.8 metres tall. Consumers can scale their anchor.
            var content = new GameObject("Display").transform;
            content.SetParent(root.transform, false);
            var children = new List<Transform>();
            foreach (Transform child in root.transform) if (child != content) children.Add(child);
            foreach (var child in children) child.SetParent(content, true);
            if (root.GetComponent<MeshFilter>())
            {
                var model = new GameObject("Model", typeof(MeshFilter), typeof(MeshRenderer));
                model.transform.SetParent(content, false);
                model.GetComponent<MeshFilter>().sharedMesh = root.GetComponent<MeshFilter>().sharedMesh;
                model.GetComponent<MeshRenderer>().sharedMaterials = root.GetComponent<MeshRenderer>().sharedMaterials;
                Object.DestroyImmediate(root.GetComponent<MeshRenderer>()); Object.DestroyImmediate(root.GetComponent<MeshFilter>());
            }
            content.localScale = Vector3.one * scale;
            content.localPosition = new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z) * scale;
            foreach (var transform in root.GetComponentsInChildren<Transform>(true))
            { transform.gameObject.layer = 0; transform.gameObject.SetActive(true); }
        }

        static GameObject CreateMutationVisual(MutationRecord entry)
        {
            string path = Root + "/MutationVisuals/" + entry.id + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing) return existing;
            var original = AssetDatabase.LoadAssetAtPath<GameObject>(entry.vfxPath);
            if (!original) throw new InvalidOperationException("Missing mutation prefab " + entry.vfxPath);
            var root = Object.Instantiate(original);
            try
            {
                root.name = entry.displayName;
                Material fallback = null;
                foreach (var renderer in root.GetComponentsInChildren<ParticleSystemRenderer>(true))
                    if (renderer.sharedMaterial && renderer.sharedMaterial.shader) { fallback = renderer.sharedMaterial; break; }
                if (!fallback)
                {
                    string materialPath = Root + "/MutationVisuals/" + entry.id + ".mat";
                    fallback = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                    if (!fallback)
                    {
                        // This shader is part of the project's installed URP package.
                        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                        if (!shader) throw new InvalidOperationException("Installed URP particle shader is missing.");
                        fallback = new Material(shader) { name = entry.displayName + " mutation" };
                        fallback.SetColor("_BaseColor", entry.tintColor);
                        AssetDatabase.CreateAsset(fallback, materialPath);
                    }
                }
                foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                    GameObjectUtility.RemoveMonoBehavioursWithMissingScript(transform.gameObject);
                foreach (var renderer in root.GetComponentsInChildren<ParticleSystemRenderer>(true))
                {
                    if (!renderer.sharedMaterial) renderer.sharedMaterial = fallback;
                    if (renderer.renderMode == ParticleSystemRenderMode.Mesh && !renderer.mesh)
                        renderer.renderMode = ParticleSystemRenderMode.Billboard;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
                return PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { Object.DestroyImmediate(root); }
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent); AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
