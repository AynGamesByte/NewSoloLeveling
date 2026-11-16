using System;

namespace SoloLeveling.Brainrots
{
    [Serializable]
    public sealed class BrainrotInstance
    {
        public string instanceId;
        public string definitionId;
        public string modId; // Retained only for old save data; modifiers have no gameplay effect.
        public int level = 1;
        public double storedMoney;
        public BrainrotInstance() { }
        public BrainrotInstance(string definitionId, string modId = null)
        {
            instanceId = Guid.NewGuid().ToString("N");
            this.definitionId = definitionId;
            this.modId = modId;
        }
    }
}
