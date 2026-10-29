using System;
using UnityEngine;

namespace SoloLeveling.Combat
{
    [RequireComponent(typeof(Health))]
    public sealed class Posture : MonoBehaviour
    {
        [Min(1)] public float maximum = 100;
        [Min(0)] public float recoveryPerSecond = 19;
        [Min(0)] public float recoveryDelay = 1.7f;
        [Min(.2f)] public float brokenDuration = 5;
        [Range(0, 1)] public float lowHealthRecoveryFactor = .12f;
        public float Current { get; private set; }
        public float Fraction => Current / Mathf.Max(1, maximum);
        public bool IsBroken { get; private set; }
        public event Action Broken;
        public event Action Recovered;
        Health health;
        float lastPressure;
        float brokenUntil;
        void Awake() { health = GetComponent<Health>(); ResetPosture(); }
        public void Pressure() => lastPressure = Time.time;
        public void SetMaximum(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return;
            maximum = Mathf.Max(1, value);
            Current = Mathf.Min(Current, maximum);
            // Increasing capacity must not recover an existing posture break or reset pressure.
        }
        public void Add(float amount)
        {
            if (health.IsDead || IsBroken) return;
            Pressure();
            Current = Mathf.Min(maximum, Current + Mathf.Max(0, amount));
            if (Current >= maximum)
            {
                IsBroken = true;
                brokenUntil = Time.time + brokenDuration;
                Broken?.Invoke();
            }
        }
        void Update()
        {
            if (health.IsDead) return;
            if (IsBroken)
            {
                if (Time.time >= brokenUntil)
                {
                    IsBroken = false;
                    Current = maximum * .35f;
                    Pressure();
                    Recovered?.Invoke();
                }
                return;
            }
            if (Time.time - lastPressure >= recoveryDelay)
                Current = Mathf.Max(0, Current - recoveryPerSecond * Mathf.Lerp(lowHealthRecoveryFactor, 1, health.Fraction) * Time.deltaTime);
        }
        public void ResetPosture() { IsBroken = false; Current = 0; Pressure(); }
    }
}
