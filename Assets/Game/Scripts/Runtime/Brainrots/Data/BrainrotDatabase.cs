using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace SoloLeveling.Brainrots
{
    [CreateAssetMenu(menuName = "Brainrots/Database")]
    public sealed class BrainrotDatabase : ScriptableObject
    {
        public List<BrainrotDefinition> brainrots = new List<BrainrotDefinition>();
        public List<BrainrotModDefinition> mods = new List<BrainrotModDefinition>();
        readonly Dictionary<string, BrainrotDefinition> byId = new Dictionary<string, BrainrotDefinition>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, BrainrotDefinition> byVisual = new Dictionary<string, BrainrotDefinition>();
        readonly Dictionary<string, BrainrotModDefinition> modById = new Dictionary<string, BrainrotModDefinition>(StringComparer.OrdinalIgnoreCase);
        bool dirty = true;
        public void Warmup()
        {
            if (!dirty) return;
            byId.Clear(); byVisual.Clear(); modById.Clear();
            foreach (var def in brainrots)
            {
                if (!def || string.IsNullOrWhiteSpace(def.id)) continue;
                byId[def.id.Trim()] = def;
                AddVisual(def.sourceVisualName, def); AddVisual(def.displayName, def);
            }
            foreach (var mod in mods)
                if (mod && !string.IsNullOrWhiteSpace(mod.id)) modById[mod.id.Trim()] = mod;
            dirty = false;
        }
        void AddVisual(string name, BrainrotDefinition definition)
        {
            string key = NormalizeVisualName(name);
            if (key.Length > 0) byVisual[key] = definition;
        }
        public BrainrotDefinition GetBrainrot(string id)
        {
            Warmup(); return !string.IsNullOrWhiteSpace(id) && byId.TryGetValue(id.Trim(), out var def) ? def : null;
        }
        public BrainrotModDefinition GetMod(string id)
        {
            Warmup(); return !string.IsNullOrWhiteSpace(id) && modById.TryGetValue(id.Trim(), out var mod) ? mod : null;
        }
        public BrainrotDefinition GetByVisualName(string name)
        {
            Warmup(); return byVisual.TryGetValue(NormalizeVisualName(name), out var def) ? def : null;
        }
        public void GetByRarity(BrainrotRarity rarity, List<BrainrotDefinition> result)
        {
            result.Clear(); foreach (var def in brainrots) if (def && def.rarity == rarity) result.Add(def);
        }
        public static string NormalizeVisualName(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "";
            value = value.Replace("(Clone)", "");
            var text = new StringBuilder(value.Length);
            foreach (char c in value) if (char.IsLetterOrDigit(c)) text.Append(char.ToLowerInvariant(c));
            return text.ToString();
        }
        public void InvalidateCache() => dirty = true;
        void OnEnable() => dirty = true;
        void OnValidate() => dirty = true;
    }
}
