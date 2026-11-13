using TMPro;
using UnityEngine;

namespace SoloLeveling.Combat
{
    [CreateAssetMenu(menuName = "Game UI/Roblox Theme")]
    public sealed class RobloxUITheme : ScriptableObject
    {
        public Sprite surface;
        public TMP_FontAsset font;
        public Material outlinedText;
        public Sprite[] icons;
        public Color outline = new Color(.04f, .015f, .08f);
        public Color purpleTop, purpleBottom, goldTop, goldBottom;
        public Color[] rowTop, rowBottom;
    }
}
