namespace SoloLeveling.Combat.Editor
{
    public static class CombatProjectPaths
    {
        public const string Root = "Assets/Game";
        public const string Model = Root + "/Art/Characters/R15_Base_New.fbx";
        public const string Animations = Root + "/Art/Animations/Trident.fbx";
        public const string Clips = Root + "/Animations/Clips/Trident";
        public const string Controller = Root + "/Animations/Controllers/Combat.controller";
        public const string Rig = Root + "/Configs/Characters/TridentRig.asset";
        public const string WeaponVisuals = Root + "/Configs/WeaponVisuals";
        public const string OriginalWeapon = Root + "/Art/Weapons/Original/Trident.obj";
        public const string UpdatedWeapon = Root + "/Art/Weapons/Updated/Trident.obj";
        public const string PlayerPrefab = Root + "/Prefabs/Characters/Player.prefab";
        public const string EnemyPrefab = Root + "/Prefabs/Characters/TrainingSentinel.prefab";
        public const string FittingRoot = Root + "/Development/WeaponFitting";
        public const string FittingAnimation = FittingRoot + "/BASE_ANIM.fbx";
        public const string FittingScene = FittingRoot + "/WeaponFitting.unity";
        public static string Material(string name)
        {
            string group;
            switch (name)
            {
                case "PlayerBlue": case "SentinelRed": case "R15Ivory": case "R15Dark": group = "Characters"; break;
                case "TridentBlueMetal": group = "Weapons"; break;
                case "Sparks": case "WeaponTrail": group = "Effects"; break;
                default: group = "Environment"; break;
            }
            return Root + "/Materials/" + group + "/" + name + ".mat";
        }
    }
}
