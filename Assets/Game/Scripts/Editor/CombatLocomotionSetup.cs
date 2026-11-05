using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SoloLeveling.Combat.Editor
{
    public static partial class CombatVisualSetup
    {
        [MenuItem("Tools/Combat/Visual Impact/Author Locomotion Feedback")]
        public static void ApplyLocomotionFeedback()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Author locomotion feedback in Edit Mode.");
            var profile = AssetDatabase.LoadAssetAtPath<CombatVisualProfile>(ProfilePath);
            var dust = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/Wall Dust.prefab");
            var landing = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/Landing Dust.prefab");
            var original = AssetDatabase.LoadAssetAtPath<GameObject>(Toolkit + "Ghost Trail.prefab");
            if (!profile || !dust || !landing || !original || original.GetComponentsInChildren<TrailRenderer>(true).Length != 2)
                throw new InvalidOperationException("Expected authored purchased dust and the Toolkit Ghost Trail source.");
            var ribbon = Adapt(Toolkit + "Ghost Trail.prefab", "Dodge Ribbon", 1, Array.Empty<string>(), null);
            string ribbonPath = AssetDatabase.GetAssetPath(ribbon);
            var root = PrefabUtility.LoadPrefabContents(ribbonPath);
            try
            {
                foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (!(renderer is TrailRenderer trail))
                    { renderer.enabled = false; renderer.sharedMaterials = Array.Empty<Material>(); continue; }
                    var originalMaterial = trail.sharedMaterial;
                    string materialPath = Materials + "/Dodge Ribbon " + trail.name + ".mat";
                    var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                    if (!material)
                    {
                        AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(originalMaterial), materialPath);
                        material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                    }
                    if (material.shader.name.Contains("GrabPass"))
                        throw new InvalidOperationException("Dodge ribbon must not use GrabPass.");
                    if (material.HasProperty("_Color")) material.SetColor("_Color", new Color(.7f, 1.3f, 2, .9f));
                    EditorUtility.SetDirty(material);
                    trail.sharedMaterial = material; trail.enabled = true;
                    // The demo uses local alignment. A direction-facing dodge anchor
                    // makes that normal parallel to travel and collapses the ribbon.
                    trail.alignment = LineAlignment.View;
                    trail.transform.localPosition = Vector3.zero;
                    trail.time = .16f; trail.widthMultiplier = trail.name == "TrailDark" ? .65f : .5f;
                    trail.minVertexDistance = .09f; trail.autodestruct = false; trail.emitting = false;
                    trail.shadowCastingMode = ShadowCastingMode.Off; trail.receiveShadows = false;
                }
                PrefabUtility.SaveAsPrefabAsset(root, ribbonPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            var start = Layer(dust, .33f, 0, .3f, true, 4, ground: true); start.offset = new Vector3(0, .05f, 0);
            var takeoff = Layer(dust, .42f, 0, .35f, true, 4, ground: true); takeoff.offset = new Vector3(0, .05f, 0);
            var contact = Layer(landing, .45f, 0, .4f, true, 4, ground: true); contact.offset = new Vector3(0, .08f, 0);
            var trailLayer = Layer(ribbon, 1, 0, .5f, false, 2); trailLayer.offset = new Vector3(0, .8f, 0);
            trailLayer.followActorDuration = .35f;
            var accents = new[] {
                Accent(CombatVisualEvent.MoveStart, 0, 0, 0, .15f, start),
                Accent(CombatVisualEvent.JumpTakeoff, 0, 0, 0, .15f, takeoff),
                Accent(CombatVisualEvent.PlayerLanding, 0, 0, 0, .15f, contact),
                Accent(CombatVisualEvent.DodgeBurst, 0, 0, 0, .15f, trailLayer) };
            profile.accents = profile.accents.Where(a => !accents.Any(b => a.kind == b.kind)).Concat(accents).ToArray();
            EditorUtility.SetDirty(profile); AssetDatabase.SaveAssets();
            Debug.Log("Authored compact purchased locomotion feedback and a two-slot Toolkit dodge ribbon; scene unchanged.");
        }
    }
}
