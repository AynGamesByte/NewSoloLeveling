using UnityEngine;

namespace SoloLeveling.Brainrots
{
    [CreateAssetMenu(menuName = "Brainrots/Mutation")]
    public sealed class BrainrotModDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        [Min(.01f)] public float incomeMultiplier = 1;
        public GameObject vfxPrefab;
        public string vfxPrefabAddressKey;
        [Tooltip("Original source ID, retained when correcting duplicate catalog IDs.")]
        public string sourceId;
        public bool tintVisuals;
        public Color tintColor = Color.white;
        public bool enableEmission;
        [ColorUsage(true, true)] public Color emissionColor = Color.white;
        [Min(0)] public float emissionIntensity = 1;
    }
}
