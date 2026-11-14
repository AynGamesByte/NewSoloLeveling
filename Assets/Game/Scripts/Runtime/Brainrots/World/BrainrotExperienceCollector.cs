using System.Globalization;
using SoloLeveling.Combat;
using TMPro;
using UnityEngine;

namespace SoloLeveling.Brainrots
{
    // One shared bank. Walking onto this editable marker claims whole XP without a key press.
    public sealed class BrainrotExperienceCollector : MonoBehaviour
    {
        public BrainrotEconomy economy;
        public CharacterProgression progression;
        public Transform player;
        public TMP_Text bankLabel;
        public BrainrotHotbarUI hotbar;
        [Min(.1f)] public float radius = 1.6f;
        [Min(.1f)] public float verticalTolerance = 2;
        [Min(1)] public float labelDistance = 22;
        float nextCheck;
        Health health;
        Transform view;
        Renderer labelRenderer;

        void Start()
        {
            if (progression) health = progression.GetComponent<Health>();
            if (Camera.main) view = Camera.main.transform;
            if (bankLabel) labelRenderer = bankLabel.GetComponent<Renderer>();
        }
        void LateUpdate()
        {
            if (!view || !bankLabel) return;
            bool visible = (view.position - bankLabel.transform.position).sqrMagnitude <= labelDistance * labelDistance;
            if (labelRenderer && labelRenderer.enabled != visible) labelRenderer.enabled = visible;
            if (visible) bankLabel.transform.rotation = view.rotation;
        }

        void OnEnable() { if (economy) economy.Changed += Refresh; Refresh(); }
        void OnDisable() { if (economy) economy.Changed -= Refresh; }
        void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + .25f;
            TryCollectIfInside();
        }
        public long TryCollectIfInside()
        {
            if (!economy || !progression || !player || health && health.IsDead) return 0;
            Vector3 offset = player.position - transform.position;
            if (Mathf.Abs(offset.y) > verticalTolerance) return 0;
            offset.y = 0;
            if (offset.sqrMagnitude > radius * radius) return 0;
            long amount = economy.CollectExperience(progression);
            if (amount > 0 && hotbar) hotbar.ShowMessage("+" + amount.ToString(CultureInfo.InvariantCulture) + " опыта с базы");
            return amount;
        }
        void Refresh()
        {
            if (bankLabel && economy)
                bankLabel.text = "ОПЫТ БАЗЫ\n<color=#9BFFAA>" + economy.StoredExperience.ToString("0.##", CultureInfo.InvariantCulture)
                    + " XP</color>\n<size=65%>Встань на площадку</size>";
        }
    }
}
