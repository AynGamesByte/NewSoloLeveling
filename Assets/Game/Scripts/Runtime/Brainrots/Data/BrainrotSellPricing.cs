namespace SoloLeveling.Brainrots
{
    public static class BrainrotSellPricing
    {
        public static long GetSellPrice(BrainrotDefinition definition, int level) => GetSellPrice(definition, null, level);
        public static long GetSellPrice(BrainrotDefinition definition, BrainrotModDefinition mod, int level)
            => definition ? BrainrotEconomyMath.Floor(BrainrotModRuntime.ApplyIncomeMultiplier(definition.GetIncomePerSec(level), mod) * .5d) : 0;
        public static long GetSellPrice(BrainrotDatabase database, BrainrotInstance instance)
            => database && instance != null ? GetSellPrice(database.GetBrainrot(instance.definitionId), database.GetMod(instance.modId), instance.level) : 0;
    }
}
