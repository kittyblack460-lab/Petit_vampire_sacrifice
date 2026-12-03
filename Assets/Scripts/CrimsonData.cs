using UnityEngine;

namespace CrimsonCampus
{
    // Facade: les types de donnees sont dans Assets/Scripts/Services/CrimsonData/
    // (WorldConfig, CampusModels, GirlArchetype, UpgradeModels, SaveState).
    public static class GameCatalog
    {
        public static Color Hex(string hex) { return CatalogColors.Hex(hex); }

        public static readonly BuildingData[] Buildings = CampusLayoutCatalog.Buildings;
        public static readonly TreeData[] Trees = CampusLayoutCatalog.Trees;
        public static readonly Vector2[] Lamps = CampusLayoutCatalog.Lamps;
        public static readonly GirlArchetype[] GirlTypes = GirlCatalog.GirlTypes;
        public static readonly SexyUpgrade[] SexyUpgrades = UpgradeCatalog.SexyUpgrades;
        public static readonly RepeatableUpgrade[] RepeatableUpgrades = UpgradeCatalog.RepeatableUpgrades;
        public static readonly PowerEvolutionDef[] PowerEvolutions = UpgradeCatalog.PowerEvolutions;
        public static readonly SuperPowerDef[] SuperPowers = UpgradeCatalog.SuperPowers;
        public static readonly MetaUpgradeDef[] MetaUpgrades = MetaUpgradeCatalog.MetaUpgrades;
        public static readonly LunarSealDef[] LunarSeals = ProgressionCatalog.LunarSeals;
        public static readonly BossDef[] Bosses = ProgressionCatalog.Bosses;
        public static readonly MissionDef[] StoryMissions = ProgressionCatalog.StoryMissions;

        public static string FormatNumber(double n) { return NumberFormatter.FormatNumber(n); }
    }
}
