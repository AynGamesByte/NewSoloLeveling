using UnityEngine;

namespace SoloLeveling.Combat
{
    [CreateAssetMenu(menuName = "Combat/Character Rig", fileName = "CombatRig")]
    public sealed class CombatRigData : ScriptableObject
    {
        [Header("Model and orientation")]
        public GameObject model;
        public Vector3 modelEulerAngles = new Vector3(0, 180, 0);
        [Min(.1f)] public float characterHeight = 2.08f;
        [Header("Locomotion (Jump is optional; Idle is used in the air when absent)")]
        public AnimationClip idle;
        public AnimationClip walk;
        public AnimationClip run;
        public AnimationClip jump;
        [Header("Combat")]
        public AnimationClip lightAttack;
        public AnimationClip heavyAttack;
        public AnimationClip block;
        public AnimationClip deflectReaction;
        public AnimationClip hitReaction;
        public AnimationClip postureBroken;
        [Header("Selected weapon visual (Original and Updated are separate profiles)")]
        public WeaponVisualData weaponVisual;
    }
}
