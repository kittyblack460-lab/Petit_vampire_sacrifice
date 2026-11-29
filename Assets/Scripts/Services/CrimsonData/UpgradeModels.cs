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
        public string IconKey;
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
