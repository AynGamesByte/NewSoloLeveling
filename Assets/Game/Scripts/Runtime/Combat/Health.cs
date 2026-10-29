using System;
using UnityEngine;

namespace SoloLeveling.Combat
{
    public sealed class Health : MonoBehaviour
    {
        [Min(1)] public float maximum = 100;
        public float Current { get; private set; }
        public float Fraction => Current / Mathf.Max(1, maximum);
        public bool IsDead => Current <= 0;
        public event Action Died;
        void Awake() => Restore();
        public void Restore() => Current = maximum;
        public void Damage(float amount)
        {
            if (IsDead) return;
            Current = Mathf.Max(0, Current - Mathf.Max(0, amount));
            if (IsDead) Died?.Invoke();
        }
    }
}
