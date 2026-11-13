using TMPro;
using UnityEngine;

namespace SoloLeveling.Combat
{
    public sealed class RobloxStatRow : MonoBehaviour
    {
        public TMP_Text rank;
        public TMP_Text preview;
        public UnityEngine.UI.Button upgradeButton;
        public RobloxUpgradePulse upgradeFeedback;

        public void Present(int value, string current, string next)
        {
            if (rank) rank.text = "УР. " + value;
            if (preview) preview.text = current + " <size=85%>→</size> <color=#9AFF28>" + next + "</color>";
        }

        public void PlayUpgrade() { if (upgradeFeedback) upgradeFeedback.PlayUpgrade(); }
    }
}
