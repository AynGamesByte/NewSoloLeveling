using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SoloLeveling.Combat
{
    [Serializable]
    public sealed class WeaponSceneHolders
    {
        public GameObject rightHolder, leftHolder;
        public Transform rightModel;
        public Transform bladeBase, bladeTip, secondaryBase, secondaryTip;
        public TrailRenderer trail, secondaryTrail;
        public float hitRadius = .8f;
    }

    [RequireComponent(typeof(CharacterCombat))]
    public sealed class WeaponSwitcher : MonoBehaviour
    {
        public WeaponLoadoutData[] weapons = new WeaponLoadoutData[0];
        public Transform rightHand, leftHand;
        public GameObject initialWeaponRoot;
        public Material trailMaterial;
        [Header("Existing holders in the character; their transforms are kept as authored")]
        public WeaponSceneHolders[] sceneHolders = Array.Empty<WeaponSceneHolders>();
        public bool UsesSceneHolders => sceneHolders != null && sceneHolders.Length > 0;
        [Min(0)] public int startingWeapon;
        public int CurrentIndex { get; private set; } = -1;
        public int PendingIndex { get; private set; } = -1;
        public string CurrentName => CurrentIndex >= 0 ? weapons[CurrentIndex].displayName : "Trident";
        CharacterCombat combat;
        GameObject rightRoot, leftRoot;
        static readonly Key[] Digits = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9, Key.Digit0 };
        static readonly Key[] Numpad = { Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5, Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9, Key.Numpad0 };

        void Awake() { combat = GetComponent<CharacterCombat>(); }
        void Start()
        {
            if (UsesSceneHolders)
                foreach (var holder in sceneHolders)
                {
                    if (holder == null) continue;
                    if (holder.rightHolder) holder.rightHolder.SetActive(false);
                    if (holder.leftHolder) holder.leftHolder.SetActive(false);
                }
            if (weapons.Length > 0) Select(Mathf.Clamp(startingWeapon, 0, weapons.Length - 1));
        }
        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && Cursor.lockState == CursorLockMode.Locked)
                for (int i = 0; i < weapons.Length && i < Digits.Length; i++)
                    if (keyboard[Digits[i]].wasPressedThisFrame || keyboard[Numpad[i]].wasPressedThisFrame) Select(i);
            if (PendingIndex >= 0 && combat.CanAct && !combat.IsAttacking && !combat.IsDodging) Equip(PendingIndex);
        }

        public bool Select(int index)
        {
            if (index < 0 || index >= weapons.Length || !weapons[index] || combat.Health.IsDead) return false;
            if (index == CurrentIndex) { PendingIndex = -1; return true; }
            PendingIndex = index;
            if (combat.CanAct && !combat.IsAttacking && !combat.IsDodging) Equip(index);
            return true;
        }

        void Equip(int index)
        {
            var loadout = weapons[index];
            if (UsesSceneHolders)
            {
                EquipSceneHolders(index, loadout);
                return;
            }
            if (!loadout.weapon || !loadout.controller || !loadout.rightHandVisual || !loadout.rightHandVisual.model || !rightHand || (loadout.leftHandVisual && (!loadout.leftHandVisual.model || !leftHand)))
            { PendingIndex = -1; return; }
            if (!combat.TryEquipWeapon(loadout.weapon, loadout.controller)) return;
            RemoveWeapon(initialWeaponRoot); initialWeaponRoot = null;
            RemoveWeapon(rightRoot); RemoveWeapon(leftRoot);
            var detection = combat.hitDetection;
            var rightMount = WeaponGripHandle.Create(loadout.rightHandVisual, rightHand, combat.Animation.animator.transform, trailMaterial, loadout.rightMeshName, loadout);
            rightRoot = rightMount.gameObject;
            detection.bladeBase = rightMount.bladeBase; detection.bladeTip = rightMount.bladeTip; detection.trail = rightMount.trail;
            detection.bladeRadius = loadout.rightHandVisual.hitRadius * Mathf.Abs(combat.Animation.animator.transform.lossyScale.x) * loadout.rightHandVisual.scaleMultiplier;
            detection.secondaryBase = detection.secondaryTip = null; detection.secondaryTrail = null;
            if (loadout.leftHandVisual)
            {
                var leftMount = WeaponGripHandle.Create(loadout.leftHandVisual, leftHand, combat.Animation.animator.transform, trailMaterial, loadout.leftMeshName, loadout);
                leftRoot = leftMount.gameObject;
                detection.secondaryBase = leftMount.bladeBase; detection.secondaryTip = leftMount.bladeTip; detection.secondaryTrail = leftMount.trail;
            }
            combat.Animation.guardReaction = loadout.guardReaction; combat.Animation.hitReaction = loadout.hitReaction;
            CurrentIndex = index; PendingIndex = -1;
        }

        void EquipSceneHolders(int index, WeaponLoadoutData loadout)
        {
            var holder = index < sceneHolders.Length ? sceneHolders[index] : null;
            if (holder == null || !holder.rightHolder || !holder.rightModel || !holder.bladeBase || !holder.bladeTip ||
                (loadout.leftHandVisual && (!holder.leftHolder || !holder.secondaryBase || !holder.secondaryTip)))
            { PendingIndex = -1; return; }
            if (!combat.TryEquipWeapon(loadout.weapon, loadout.controller)) return;
            for (int i = 0; i < sceneHolders.Length; i++)
            {
                var item = sceneHolders[i];
                if (item == null) continue;
                if (item.rightHolder) item.rightHolder.SetActive(i == index);
                if (item.leftHolder) item.leftHolder.SetActive(i == index);
            }
            var detection = combat.hitDetection;
            detection.bladeBase = holder.bladeBase; detection.bladeTip = holder.bladeTip; detection.trail = holder.trail;
            detection.secondaryBase = holder.secondaryBase; detection.secondaryTip = holder.secondaryTip; detection.secondaryTrail = holder.secondaryTrail;
            detection.bladeRadius = Mathf.Max(.02f, holder.hitRadius * Mathf.Abs(holder.rightModel.lossyScale.x));
            combat.Animation.guardReaction = loadout.guardReaction; combat.Animation.hitReaction = loadout.hitReaction;
            CurrentIndex = index; PendingIndex = -1;
        }

        static void RemoveWeapon(GameObject root)
        {
            if (!root) return;
            root.SetActive(false); Destroy(root);
        }

    }
}
