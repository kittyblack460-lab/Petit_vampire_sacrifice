using System;
namespace CrimsonCampus
{
    [Serializable]
    public class SexyUpgrade
    {
        public string Id;
        public string Name;
        public string Description;
        public double Cost;
        public int RequiredRank = 1;
        public int Allure;
        public double BloodMult;
        public float AuraBonus;
        public float CharmSpeedBonus;
        public float SpeedBonus;
        public bool ChangesSprite;
        public string IconKey;
    }

    [Serializable]
    public class RepeatableUpgrade
    {
        public string Id;
        public string Name;
        public string Description;
        public double BaseCost;
        public double CostMult;
        public int MaxLevel;
        public int RequiredRank = 1;
        public string IconKey;
    }

    [Serializable]
    public class PowerEvolutionDef
    {
        public string Id;
        public string Name;
        public string RequiresUpgradeId;
        public double Cost;
        public int RequiredRank = 2;
        public string IconKey;
        public string AccentHex;
    }

    [Serializable]
    public class SuperPowerDef
    {
        public string Id;
        public string Name;
        public double Cost;
        public int RequiredRank = 2;
        public float DurationSec;
        public float CooldownSec;
        public string IconKey;
        public string AccentHex;
    }

    [Serializable]
    public class MetaUpgradeDef
    {
        public string Id;
        public string Name;
        public string Branch;
        public string Description;
        public int BaseCost;
        public double CostMult;
        public int MaxLevel;
        public string IconKey;
    }

    [Serializable]
    public class MetaUpgradeLevel
    {
        public string Id;
        public int Level;
    }
}
