using System;
using UnityEngine;

namespace SoloLeveling.Brainrots
{
    [CreateAssetMenu(menuName = "Brainrots/Experience Balance")]
    public sealed class BrainrotExperienceBalance : ScriptableObject
    {
        [Min(0)] public double logarithmicScale = 2;
        [Min(0)] public double minimumRate = 1;
        [Min(0)] public double maximumBaseRate = 15;
        [Min(1)] public double maximumMutationMultiplier = 2;

        public double GetRate(BrainrotDefinition definition, BrainrotModDefinition mod = null)
            => Evaluate(definition, mod, logarithmicScale, minimumRate, maximumBaseRate, maximumMutationMultiplier);

        public static double DefaultRate(BrainrotDefinition definition, BrainrotModDefinition mod = null)
            => Evaluate(definition, mod, 2, 1, 15, 2);

        static double Evaluate(BrainrotDefinition definition, BrainrotModDefinition mod,
            double scale, double minimum, double maximum, double maximumMutation)
        {
            if (!definition || double.IsNaN(definition.baseIncomePerSec) || definition.baseIncomePerSec <= 0) return 0;
            scale = FiniteNonNegative(scale, 2);
            minimum = FiniteNonNegative(minimum, 1);
            maximum = Math.Max(minimum, FiniteNonNegative(maximum, 15));
            maximumMutation = Math.Max(1, FiniteNonNegative(maximumMutation, 2));
            double source = Math.Min(BrainrotEconomyMath.Maximum, definition.baseIncomePerSec);
            double rate = Math.Min(maximum, Math.Max(minimum, scale * Math.Log10(1 + source)));
            double mutation = Math.Min(maximumMutation, BrainrotModRuntime.GetIncomeMultiplier(mod));
            return RoundRate(Math.Min(int.MaxValue, rate * mutation), minimum);
        }

        static double RoundRate(double value, double minimum)
        {
            if (value <= 0) return 0;
            double cents = value * 100;
            long minimumCents = (long)Math.Ceiling(Math.Min(minimum, int.MaxValue - 1d) * 100);
            long maximumCents = (long)int.MaxValue * 100;
            long lower = (long)Math.Floor(cents), upper = (long)Math.Ceiling(cents);
            // At most eleven cents separate a candidate from an allowed fractional part.
            while (lower >= minimumCents && !HasNonZeroDecimalDigits(lower)) lower--;
            while (upper < maximumCents && !HasNonZeroDecimalDigits(upper)) upper++;
            if (lower < minimumCents) return upper / 100d;
            if (upper >= maximumCents) return lower / 100d;
            return (cents - lower < upper - cents ? lower : upper) / 100d;
        }

        static bool HasNonZeroDecimalDigits(long cents) => cents % 10 != 0 && cents / 10 % 10 != 0;

        static double FiniteNonNegative(double value, double fallback)
            => double.IsNaN(value) || double.IsInfinity(value) || value < 0 ? fallback : value;
    }
}
