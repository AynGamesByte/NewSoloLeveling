using TMPro;
using UnityEngine;

namespace SoloLeveling.Brainrots
{
    // The five cells are authored in the prefab; this component only presents their state.
    public sealed class BrainrotHotbarSlot : MonoBehaviour
    {
        public UnityEngine.UI.Image outline, icon;
        public TMP_Text title;
        public Color selectedColor = new Color(1, .84f, .22f);
        public Color idleColor = new Color(.23f, .27f, .34f, .95f);
        BrainrotDefinition shown;
        bool selected, initialized;

        public void Present(BrainrotDefinition definition, bool isSelected)
        {
            if (!initialized || selected != isSelected)
            {
                selected = isSelected;
                if (outline) outline.color = isSelected ? selectedColor : idleColor;
            }
            if (!initialized || shown != definition)
            {
                shown = definition;
                if (title) { title.text = definition ? definition.displayName : "Пусто"; title.color = definition ? Color.white : new Color(.65f, .69f, .75f); }
                if (icon) { icon.sprite = definition ? definition.icon : null; icon.enabled = icon.sprite; }
            }
            initialized = true;
        }
    }
}
