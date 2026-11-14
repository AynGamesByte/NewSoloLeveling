using UnityEngine;

namespace SoloLeveling.Brainrots
{
    public static class BrainrotModRuntime
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        public static BrainrotModDefinition ResolveMod(BrainrotDatabase database, string modId) => database ? database.GetMod(modId) : null;
        public static float GetIncomeMultiplier(BrainrotModDefinition mod)
            => mod && !float.IsNaN(mod.incomeMultiplier) && !float.IsInfinity(mod.incomeMultiplier) ? Mathf.Max(.01f, mod.incomeMultiplier) : 1;
        public static double ApplyIncomeMultiplier(double value, BrainrotModDefinition mod)
            => BrainrotEconomyMath.NonNegative(value * GetIncomeMultiplier(mod));
        public static double ApplyIncomeMultiplier(double value, BrainrotDatabase database, string modId)
            => ApplyIncomeMultiplier(value, ResolveMod(database, modId));
        public static void ApplyVisuals(GameObject visualRoot, BrainrotModDefinition mod)
        {
            if (visualRoot && mod) ApplyVisuals(visualRoot.GetComponentsInChildren<Renderer>(true), mod);
        }
        public static void ApplyVisuals(Renderer[] renderers, BrainrotModDefinition mod)
        {
            if (renderers == null || !mod || !mod.tintVisuals && !mod.enableEmission) return;
            var block = new MaterialPropertyBlock();
            foreach (var renderer in renderers)
            {
                if (!renderer) continue;
                block.Clear(); renderer.GetPropertyBlock(block);
                foreach (var material in renderer.sharedMaterials)
                {
                    if (!material) continue;
                    if (mod.tintVisuals)
                    {
                        if (material.HasProperty(BaseColorId)) block.SetColor(BaseColorId, mod.tintColor);
                        if (material.HasProperty(ColorId)) block.SetColor(ColorId, mod.tintColor);
                    }
                    if (mod.enableEmission && material.HasProperty(EmissionColorId))
                        block.SetColor(EmissionColorId, mod.emissionColor * Mathf.Max(0, mod.emissionIntensity));
                }
                renderer.SetPropertyBlock(block);
            }
        }
    }
}
