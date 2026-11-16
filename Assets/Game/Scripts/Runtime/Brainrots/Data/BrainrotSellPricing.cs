namespace SoloLeveling.Brainrots
{
    public static class BrainrotSellPricing
    {
        public static long GetSellPrice(BrainrotDefinition definition, int level) => GetSellPrice(definition, null, level);
        public static long GetSellPrice(BrainrotDefinition definition, BrainrotModDefinition mod, int level)
            => definition ? BrainrotEconomyMath.Floor(definition.GetIncomePerSec(level) * .5d) : 0;
        public static long GetSellPrice(BrainrotDatabase database, BrainrotInstance instance)
            => database && instance != null ? GetSellPrice(database.GetBrainrot(instance.definitionId), instance.level) : 0;
    }
}
