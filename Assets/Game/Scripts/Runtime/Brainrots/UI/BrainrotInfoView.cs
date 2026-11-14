using System.Globalization;
using TMPro;
using UnityEngine;

namespace SoloLeveling.Brainrots
{
    // Source-inspired world labels with direct game references, no old localization or spawn dependencies.
    [DefaultExecutionOrder(120)]
    public sealed class BrainrotInfoView : MonoBehaviour
    {
        public TMP_Text nameText, rarityText, incomeText, ttlText;
        [Min(1)] public float maximumDistance = 30;
        [Min(.1f)] public float worldScale = 1;
        BrainrotEconomy economy;
        BrainrotDefinition definition;
        BrainrotPickup pickup;
        string modId;
        Camera view;
        Renderer[] lettering;
        bool visible = true;
        int shownSeconds = -1;
        float nextTtl;

        void Awake()
        {
            view = Camera.main;
            lettering = GetComponentsInChildren<Renderer>(true);
        }
        public void Bind(BrainrotEconomy economy, BrainrotDefinition definition, string modId = null, BrainrotPickup pickup = null)
        {
            this.economy = economy; this.definition = definition; this.modId = modId; this.pickup = pickup;
            shownSeconds = -1; Refresh();
        }
        public void Refresh()
        {
            if (nameText)
            {
                var mod = economy && economy.database ? economy.database.GetMod(modId) : null;
                nameText.text = (definition ? definition.displayName : "Брейнрот") + (mod ? " · " + mod.displayName : "");
            }
            if (rarityText)
            {
                rarityText.text = RarityName(definition ? definition.rarity : BrainrotRarity.Common);
                rarityText.color = RarityColor(definition ? definition.rarity : BrainrotRarity.Common);
            }
            if (incomeText)
            {
                double value = economy && definition ? economy.GetExperiencePerSecond(definition, modId) : 0;
                incomeText.text = value.ToString("0.00", CultureInfo.InvariantCulture) + " опыта/с";
            }
            if (ttlText) ttlText.gameObject.SetActive(pickup);
            RefreshTtl();
        }
        void RefreshTtl()
        {
            if (!pickup || !ttlText) return;
            int seconds = Mathf.CeilToInt(pickup.RemainingSeconds);
            if (seconds == shownSeconds) return;
            shownSeconds = seconds; ttlText.text = seconds + " с";
        }
        void LateUpdate()
        {
            if (!view) { view = Camera.main; if (!view) return; }
            float distance = (view.transform.position - transform.position).sqrMagnitude;
            bool nextVisible = distance <= maximumDistance * maximumDistance
                && Vector3.Dot(view.transform.forward, transform.position - view.transform.position) > 0;
            if (visible != nextVisible)
            {
                visible = nextVisible;
                foreach (var renderer in lettering) if (renderer) renderer.enabled = visible;
            }
            if (!visible) return;
            transform.rotation = view.transform.rotation;
            var parentScale = transform.parent ? transform.parent.lossyScale : Vector3.one;
            transform.localScale = new Vector3(worldScale / Mathf.Max(.001f, Mathf.Abs(parentScale.x)),
                worldScale / Mathf.Max(.001f, Mathf.Abs(parentScale.y)), worldScale / Mathf.Max(.001f, Mathf.Abs(parentScale.z)));
            if (pickup && Time.unscaledTime >= nextTtl)
            { nextTtl = Time.unscaledTime + .25f; RefreshTtl(); }
        }
        public static string RarityName(BrainrotRarity rarity)
        {
            switch (rarity)
            {
                case BrainrotRarity.Uncommon: return "Необычный";
                case BrainrotRarity.Rare: return "Редкий";
                case BrainrotRarity.Epic: return "Эпический";
                case BrainrotRarity.Legendary: return "Легендарный";
                case BrainrotRarity.Mythical: return "Мифический";
                case BrainrotRarity.Cosmic: return "Космический";
                default: return "Обычный";
            }
        }
        public static Color RarityColor(BrainrotRarity rarity)
        {
            switch (rarity)
            {
                case BrainrotRarity.Uncommon: return new Color(.45f, 1, .45f);
                case BrainrotRarity.Rare: return new Color(.35f, .65f, 1);
                case BrainrotRarity.Epic: return new Color(.8f, .45f, 1);
                case BrainrotRarity.Legendary: return new Color(1, .7f, .25f);
                case BrainrotRarity.Mythical: return new Color(1, .3f, .45f);
                case BrainrotRarity.Cosmic: return new Color(.35f, 1, .95f);
                default: return Color.white;
            }
        }
    }
}
