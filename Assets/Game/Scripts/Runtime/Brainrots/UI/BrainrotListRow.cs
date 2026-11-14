using System;
using TMPro;
using UnityEngine;

namespace SoloLeveling.Brainrots
{
    // Shared presentation prefab for variable inventory, pen and collection lists.
    public sealed class BrainrotListRow : MonoBehaviour
    {
        public UnityEngine.UI.Button button;
        public UnityEngine.UI.Image background, icon;
        public TMP_Text title, detail;
        public int Index { get; set; }
        public event Action<BrainrotListRow> Clicked;

        void Awake() { if (button) button.onClick.AddListener(Select); }
        void OnDestroy() { if (button) button.onClick.RemoveListener(Select); }
        void Select() => Clicked?.Invoke(this);

        public void Present(string heading, string description, Sprite sprite, bool selected, bool available = true)
        {
            if (title && title.text != heading) title.text = heading;
            if (detail && detail.text != description) detail.text = description;
            if (icon)
            {
                icon.sprite = sprite;
                icon.enabled = sprite;
                icon.color = available ? Color.white : new Color(.25f, .2f, .35f);
            }
            if (background) background.color = selected ? new Color(.31f, .18f, .56f) : new Color(.12f, .055f, .24f);
            if (title) title.color = available ? Color.white : new Color(.68f, .62f, .78f);
        }
    }
}
