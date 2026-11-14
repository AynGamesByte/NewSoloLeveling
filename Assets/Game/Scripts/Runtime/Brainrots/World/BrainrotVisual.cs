using UnityEngine;

namespace SoloLeveling.Brainrots
{
    // Uses visual-only authored prefabs. Combat actors are never instantiated for inventory/base displays.
    public static class BrainrotVisual
    {
        public static GameObject Create(BrainrotDatabase database, BrainrotInstance item, Transform anchor, float height, float width)
        {
            var definition = database ? database.GetBrainrot(item.definitionId) : null;
            if (!definition || !definition.visualPrefab) return null;
            var visual = Object.Instantiate(definition.visualPrefab, anchor, false);
            visual.name = definition.displayName;
            var renderers = visual.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                Bounds bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
                float scale = Mathf.Min(height / Mathf.Max(.01f, bounds.size.y), width / Mathf.Max(.01f, Mathf.Max(bounds.size.x, bounds.size.z)));
                visual.transform.localScale *= scale;
                bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
                visual.transform.position += anchor.position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            }
            var mod = database.GetMod(item.modId);
            BrainrotModRuntime.ApplyVisuals(visual, mod);
            if (mod && mod.vfxPrefab) Object.Instantiate(mod.vfxPrefab, visual.transform, false);
            return visual;
        }

        public static string Title(BrainrotDatabase database, BrainrotInstance item)
        {
            if (item == null) return "";
            var definition = database ? database.GetBrainrot(item.definitionId) : null;
            var mod = database ? database.GetMod(item.modId) : null;
            return (definition ? definition.displayName : item.definitionId)
                + (mod ? " · " + mod.displayName : "") + " · ур. " + item.level;
        }
    }
}
