using UnityEngine;

namespace SoloLeveling.Combat
{
    [CreateAssetMenu(menuName = "Combat/Weapon Visual", fileName = "WeaponVisual")]
    public sealed class WeaponVisualData : ScriptableObject
    {
        public GameObject model;
        public Material materialOverride;
        [Header("Points in the imported mesh coordinates")]
        public Vector3 gripPoint;
        public Vector3 damageBasePoint;
        public Vector3 tipPoint;
        [Min(.01f)] public float scaleMultiplier = 1;
        [Min(.01f)] public float hitRadius = .8f;
        [Header("Hand socket: metres and bone-local Euler angles")]
        public Vector3 gripOffset = new Vector3(0, .05f, 0);
        public Vector3 gripEulerAngles;
    }
}
