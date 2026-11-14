using System.Globalization;
using UnityEngine;

namespace SoloLeveling.Brainrots
{
    public sealed class BrainrotBaseSlot : MonoBehaviour
    {
        public BrainrotEconomy economy;
        public string slotId;
        public Transform visualAnchor;
        public Transform interactionAnchor;
        public TextMesh label;
        public BrainrotInfoView infoView;
        GameObject visual;
        string shownId;
        BrainrotEconomy subscribedEconomy;
        void OnEnable() => Bind(economy);
        void OnDisable()
        {
            if (subscribedEconomy) subscribedEconomy.Changed -= Refresh;
            subscribedEconomy = null;
        }
        public void Bind(BrainrotEconomy owner)
        {
            if (subscribedEconomy) subscribedEconomy.Changed -= Refresh;
            subscribedEconomy = null;
            economy = owner;
            if (!economy || !isActiveAndEnabled) return;
            subscribedEconomy = economy;
            subscribedEconomy.Changed += Refresh;
            Refresh();
        }
        void Refresh()
        {
            var state = economy.GetSlot(slotId);
            var item = state != null ? state.current : null;
            string id = item != null ? item.instanceId : null;
            if (id != shownId)
            {
                if (visual) Destroy(visual);
                shownId = id;
                if (item != null) visual = BrainrotVisual.Create(economy.database, item, visualAnchor, 2.5f, 3);
                if (infoView)
                {
                    infoView.gameObject.SetActive(item != null);
                    if (item != null) infoView.Bind(economy, economy.database.GetBrainrot(item.definitionId), item.modId);
                }
            }
            if (infoView && item == null) infoView.gameObject.SetActive(false);
            if (!label) return;
            if (item == null) { label.text = ""; return; }
            var definition = economy.database.GetBrainrot(item.definitionId);
            double income = economy.GetExperiencePerSecond(definition, item.modId);
            label.text = (definition ? definition.displayName : item.definitionId) + "\n" + income.ToString("0.##", CultureInfo.InvariantCulture) + " XP / сек";
        }
    }
}
