using UnityEngine;

namespace SoloLeveling.Combat
{
    [CreateAssetMenu(menuName = "Combat/Weapon Loadout", fileName = "WeaponLoadout")]
    public sealed class WeaponLoadoutData : ScriptableObject
    {
        public string displayName;
        public WeaponData weapon;
        public RuntimeAnimatorController controller;
        public AnimationClip guardReaction;
        public AnimationClip hitReaction;
        public WeaponVisualData rightHandVisual;
        public WeaponVisualData leftHandVisual;
        [Tooltip("Optional mesh name filters for models containing both gauntlets.")]
        public string rightMeshName;
        public string leftMeshName;
    }
}
