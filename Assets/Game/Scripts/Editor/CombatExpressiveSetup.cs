using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace SoloLeveling.Combat.Editor
{
    public static partial class CombatVisualSetup
    {
        [MenuItem("Tools/Combat/Visual Impact/Author Weapon Identity and Readability")]
        public static void ApplyWeaponIdentity()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Use Edit Mode.");
            var profile = AssetDatabase.LoadAssetAtPath<CombatVisualProfile>(ProfilePath);
            var loadouts = AssetDatabase.FindAssets("t:WeaponLoadoutData", new[] { "Assets/Game/Configs/Loadouts" })
                .Select(g => AssetDatabase.LoadAssetAtPath<WeaponLoadoutData>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
            if (!profile || loadouts.Length != 8 || loadouts.Any(l => !l.weapon))
                throw new InvalidOperationException("Expected existing profile and eight game loadouts.");
            profile.weaponAccents = loadouts.Select(l => {
                var accent = new CombatVisualProfile.WeaponAccent { name = l.displayName, weapon = l.weapon };
                string name = l.displayName.Replace(" ", "").ToLowerInvariant();
                if (name.Contains("gauntlet")) { accent.arc = .65f; accent.impact = .9f; accent.camera = .75f; accent.hitStop = .72f; accent.arcShape = new Vector3(.7f, .9f, .7f); }
                else if (name.Contains("greatsword")) { accent.arc = 1.25f; accent.impact = 1.25f; accent.camera = 1.15f; accent.hitStop = 1.3f; accent.arcShape = new Vector3(1.35f, 1, 1.1f); }
                else if (name.Contains("shield")) { accent.arc = .9f; accent.impact = 1.2f; accent.camera = 1.1f; accent.hitStop = 1.15f; accent.arcShape = new Vector3(1.1f, .8f, 1); }
                else if (name.Contains("trident") || name.Contains("lance")) { accent.arc = .85f; accent.impact = .9f; accent.hitStop = .9f; accent.arcShape = new Vector3(.6f, 1, 1.4f); }
                else if (name.Contains("axe")) { accent.arc = .95f; accent.camera = .95f; accent.arcShape = new Vector3(.9f, 1, 1.1f); accent.releaseDelay = .006f; }
                else if (name.Contains("requiem")) { accent.arc = 1.15f; accent.impact = 1.1f; accent.camera = 1.05f; accent.hitStop = 1.1f; accent.arcShape = new Vector3(1.2f, 1, 1.2f); }
                return accent;
            }).ToArray();
            var evade = Adapt(Flipbook + "Impact/VFX_Impact_01_OS.prefab", "Evade Glint", 2, null, new Color(.45f, 1.3f, 2, 1));
            var threat = Adapt(Flipbook + "Impact/VFX_Impact_01_OS.prefab", "Threat Glint", 2.2f, null, new Color(2, .6f, .08f, 1));
            var leaves = Adapt(Toolkit + "Pink Trail.prefab", "Cut Leaves", 1.2f, new[] { "Leafs" }, new Color(.45f, .65f, .15f, 1));
            var leafRoot = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(leaves));
            try
            {
                foreach (var renderer in leafRoot.GetComponentsInChildren<Renderer>(true))
                    if (!(renderer is ParticleSystemRenderer) || renderer.name != "Leafs")
                    { renderer.enabled = false; renderer.sharedMaterials = Array.Empty<Material>(); }
                var system = leafRoot.GetComponentsInChildren<ParticleSystem>(true).First(p => p.name == "Leafs");
                var main = system.main; main.startLifetime = new ParticleSystem.MinMaxCurve(.25f, .45f);
                main.startSize = new ParticleSystem.MinMaxCurve(.15f, .28f); main.startSpeed = new ParticleSystem.MinMaxCurve(.7f, 1.5f);
                main.maxParticles = 6; main.gravityModifier = .8f;
                var emission = system.emission; emission.enabled = true; emission.rateOverTime = emission.rateOverDistance = 0;
                emission.SetBursts(new[] { new ParticleSystem.Burst(0, 6) });
                PrefabUtility.SaveAsPrefabAsset(leafRoot, AssetDatabase.GetAssetPath(leaves));
            }
            finally { PrefabUtility.UnloadPrefabContents(leafRoot); }
            var accents = new[] {
                Accent(CombatVisualEvent.DodgeAvoided, 0, 0, 0, .15f, Layer(evade, .28f, 0, .2f, true, 2)),
                Accent(CombatVisualEvent.ThreatCue, 0, 0, 0, .15f, Layer(threat, .18f, 0, .18f, true, 3)),
                Accent(CombatVisualEvent.GroundCut, 0, 0, 0, .15f,
                    Layer(leaves, 1, 0, .5f, false, 3, ground: true),
                    Layer(AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/Wall Dust.prefab"), .4f, 0, .3f, true, 4, ground: true),
                    Layer(AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/Ground Scuff.prefab"), .45f, .02f, .5f, false, 4, ground: true)) };
            profile.accents = profile.accents.Where(a => !accents.Any(b => a.kind == b.kind)).Concat(accents).ToArray();
            EditorUtility.SetDirty(profile); AssetDatabase.SaveAssets();
            Debug.Log("Authored eight weapon presentation presets, evade/threat glints and purchased ground-cut foliage.");
        }

        [MenuItem("Tools/Combat/Update Run and Guard Hint")]
        public static void UpdateControlHint()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty || scene.path != "Assets/Game/Scenes/ForestTest.unity")
                throw new InvalidOperationException("Open clean ForestTest before updating its existing control hint.");
            var label = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Text>(true)).First(t => t.name == "Controls");
            label.text = "WASD run  ·  T base speed  ·  SPACE jump\nLMB combo  ·  SHIFT+LMB heavy  ·  RMB block/parry\nL ALT dodge  ·  TAB lock  ·  ESC cursor  ·  R reset";
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        }
    }
}
