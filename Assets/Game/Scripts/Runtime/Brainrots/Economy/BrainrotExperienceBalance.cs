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

        // Legacy modifier arguments are accepted for compatibility, but never affect rates.
        public double GetRate(BrainrotDefinition definition, BrainrotModDefinition mod = null)
            => Evaluate(definition, logarithmicScale, minimumRate, maximumBaseRate);

        public static double DefaultRate(BrainrotDefinition definition, BrainrotModDefinition mod = null)
            => Evaluate(definition, 2, 1, 15);

        static double Evaluate(BrainrotDefinition definition, double scale, double minimum, double maximum)
        {
            if (!definition || double.IsNaN(definition.baseIncomePerSec) || definition.baseIncomePerSec <= 0) return 0;
            scale = FiniteNonNegative(scale, 2);
            minimum = FiniteNonNegative(minimum, 1);
            maximum = Math.Max(minimum, FiniteNonNegative(maximum, 15));
            double source = Math.Min(BrainrotEconomyMath.Maximum, definition.baseIncomePerSec);
            double rate = Math.Min(maximum, Math.Max(minimum, scale * Math.Log10(1 + source)));
            return RoundRate(Math.Min(int.MaxValue, rate), minimum);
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
