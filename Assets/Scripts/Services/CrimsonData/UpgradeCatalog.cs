using System;
using UnityEngine;

namespace CrimsonCampus
{
    internal static class UpgradeCatalog
    {
        private static Color Hex(string hex) { return CatalogColors.Hex(hex); }

        public static readonly SexyUpgrade[] SexyUpgrades = new SexyUpgrade[]
        {
            new SexyUpgrade
            {
                Id = "hair", Name = "Coiffure Tenebreuse",
                Description = "+3 Charme | +12% Sang | +0.5 Aura",
                Cost = 45, Allure = 3, BloodMult = 1.12, AuraBonus = 0.5f, CharmSpeedBonus = 0.25f,
                ChangesSprite = true, IconKey = "star"
            },
            new SexyUpgrade
            {
                Id = "eyes", Name = "Regard Rubis",
                Description = "+5 Charme | +16% Sang | +0.9 Aura",
                Cost = 350, Allure = 5, BloodMult = 1.16, AuraBonus = 0.9f, CharmSpeedBonus = 0.2f,
                ChangesSprite = true, IconKey = "eye"
            },
            new SexyUpgrade
            {
                Id = "cologne", Name = "Parfum de Minuit",
                Description = "+7 Charme | +20% Sang | +0.9 Aura",
                Cost = 3000, Allure = 7, BloodMult = 1.20, AuraBonus = 0.9f, CharmSpeedBonus = 0.2f,
                ChangesSprite = false, IconKey = "rose"
            },
            new SexyUpgrade
            {
                Id = "cape", Name = "Cape de Velours",
                Description = "+10 Charme | +25% Sang | +22% Vitesse",
                Cost = 28000, Allure = 10, BloodMult = 1.25, AuraBonus = 0.9f, SpeedBonus = 0.22f,
                ChangesSprite = true, IconKey = "cape"
            },
            new SexyUpgrade
            {
                Id = "fangs", Name = "Crocs Sanglants",
                Description = "+12 Charme | +30% Sang | Charme rapide",
                Cost = 260000, Allure = 12, BloodMult = 1.30, AuraBonus = 1.0f, CharmSpeedBonus = 0.45f,
                ChangesSprite = true, IconKey = "fangs"
            },
            new SexyUpgrade
            {
                Id = "rose", Name = "Medaillon Royal",
                Description = "+16 Charme | +38% Sang | +1.15 Aura",
                Cost = 2600000, Allure = 16, BloodMult = 1.38, AuraBonus = 1.15f,
                ChangesSprite = true, IconKey = "rose"
            },
            new SexyUpgrade
            {
                Id = "wings", Name = "Ailes Nocturnes",
                Description = "+22 Charme | +48% Sang | Dash rapide",
                Cost = 28000000, Allure = 22, BloodMult = 1.48, AuraBonus = 1.6f, SpeedBonus = 0.25f,
                ChangesSprite = true, IconKey = "wings"
            }
        };

        public static readonly RepeatableUpgrade[] RepeatableUpgrades = new RepeatableUpgrade[]
        {
            new RepeatableUpgrade
            {
                Id = "rep_glamour", Name = "Eclat Glamour",
                Description = "+2 Charme | +10% Sang / niv.",
                BaseCost = 80, CostMult = 2.80, MaxLevel = 25, IconKey = "star"
            },
            new RepeatableUpgrade
            {
                Id = "rep_boots", Name = "Pas de l'Ombre",
                Description = "+15% Vitesse | +0.5 Aura / niv.",
                BaseCost = 100, CostMult = 2.25, MaxLevel = 10, IconKey = "boots"
            },
            new RepeatableUpgrade
            {
                Id = "rep_party", Name = "Soiree Etudiante",
                Description = "+4 Etudiantes | Spawn plus rapide",
                BaseCost = 140, CostMult = 2.05, MaxLevel = 12, IconKey = "heart"
            },
            new RepeatableUpgrade
            {
                Id = "rep_ritual", Name = "Calice de Ferveur",
                Description = "+10% Combo Meute | +15% Dime",
                BaseCost = 150, CostMult = 2.40, MaxLevel = 15, IconKey = "chalice"
            },
            new RepeatableUpgrade
            {
                Id = "rep_ward", Name = "Voile de Brume",
                Description = "+1 Chasseur | +25% Loups | -8% CD Dash",
                BaseCost = 180, CostMult = 2.30, MaxLevel = 6, IconKey = "cloak"
            },
            new RepeatableUpgrade
            {
                Id = "rep_tithe", Name = "Dime de Sang",
                Description = "+2.5% Sang/s passif par servant (run)",
                BaseCost = 12000, CostMult = 3.6, MaxLevel = 5, IconKey = "tithe"
            }
        };
    }
}
