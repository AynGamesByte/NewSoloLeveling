using System;

namespace SoloLeveling.Brainrots
{
    // Currency is integral, while production keeps fractional income until collection.
    public static class BrainrotEconomyMath
    {
        public const double Maximum = 9223372036854774784d;
        public static double NonNegative(double value) => double.IsNaN(value) || value <= 0 ? 0
            : double.IsPositiveInfinity(value) ? Maximum : Math.Min(Maximum, value);
        public static double Progression(double value, double growth, int level)
        {
            value = NonNegative(value);
            if (value == 0) return 0;
            growth = double.IsNaN(growth) ? 1 : Math.Max(1, growth);
            return NonNegative(value * Math.Pow(growth, Math.Max(1, level) - 1d));
        }
        public static long Floor(double value) => (long)Math.Floor(NonNegative(value));
        public static long Ceiling(double value) => (long)Math.Ceiling(NonNegative(value));
    }
}
