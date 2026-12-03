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
                Description = "+3 Charme | x1.12 Sang | +0.5 Aura",
                Cost = 180, Allure = 3, BloodMult = 1.12, AuraBonus = 0.5f, CharmSpeedBonus = 0.25f,
                ChangesSprite = true, IconKey = "star"
            },
            new SexyUpgrade
            {
                Id = "eyes", Name = "Regard Rubis",
                Description = "+5 Charme | x1.16 Sang | +0.8 Aura",
                Cost = 1200, Allure = 5, BloodMult = 1.16, AuraBonus = 0.8f, CharmSpeedBonus = 0.25f,
                ChangesSprite = true, IconKey = "eye"
            },
            new SexyUpgrade
            {
                Id = "cologne", Name = "Parfum de Minuit",
                Description = "+7 Charme | x1.22 Sang | +1.0 Aura",
                Cost = 7500, Allure = 7, BloodMult = 1.22, AuraBonus = 1.0f, CharmSpeedBonus = 0.25f,
                ChangesSprite = false, IconKey = "rose"
            },
            new SexyUpgrade
            {
                Id = "cape", Name = "Cape de Velours",
                Description = "+10 Charme | x1.28 Sang | +16% Vit.",
                Cost = 48000, RequiredRank = 2, Allure = 10, BloodMult = 1.28, AuraBonus = 1.0f, SpeedBonus = 0.16f,
                ChangesSprite = true, IconKey = "cape"
            },
            new SexyUpgrade
            {
                Id = "fangs", Name = "Crocs Sanglants",
                Description = "+12 Charme | x1.35 Sang | +45% vit. charme",
                Cost = 320000, RequiredRank = 2, Allure = 12, BloodMult = 1.35, AuraBonus = 1.2f, CharmSpeedBonus = 0.45f,
                ChangesSprite = true, IconKey = "fangs"
            },
            new SexyUpgrade
            {
                Id = "rose", Name = "Medaillon Royal",
                Description = "+16 Charme | x1.45 Sang | +1.3 Aura",
                Cost = 2500000, RequiredRank = 3, Allure = 16, BloodMult = 1.45, AuraBonus = 1.3f,
                ChangesSprite = true, IconKey = "rose"
            },
            new SexyUpgrade
            {
                Id = "wings", Name = "Ailes Nocturnes",
                Description = "+22 Charme | x1.65 Sang | +20% Vit. & Recharge Dash 1.9s",
                Cost = 22000000, RequiredRank = 4, Allure = 22, BloodMult = 1.65, AuraBonus = 1.6f, SpeedBonus = 0.20f,
                ChangesSprite = true, IconKey = "wings"
            }
        };

        public static readonly RepeatableUpgrade[] RepeatableUpgrades = new RepeatableUpgrade[]
        {
            new RepeatableUpgrade
            {
                Id = "rep_glamour", Name = "Eclat Glamour",
                Description = "+11% Sang (mult.) | +2 Charme / niv.",
                BaseCost = 220, CostMult = 2.65, MaxLevel = 20, RequiredRank = 1, IconKey = "star"
            },
            new RepeatableUpgrade
            {
                Id = "rep_boots", Name = "Pas de l'Ombre",
                Description = "+10% Vitesse | +0.5 Aura / niv.",
                BaseCost = 320, CostMult = 2.85, MaxLevel = 10, RequiredRank = 1, IconKey = "boots"
            },
            new RepeatableUpgrade
            {
                Id = "rep_party", Name = "Soiree Etudiante",
                Description = "+3 Etudiantes max | Spawn plus rapide",
                BaseCost = 360, CostMult = 2.75, MaxLevel = 12, RequiredRank = 1, IconKey = "heart"
            },
            new RepeatableUpgrade
            {
                Id = "rep_lure", Name = "Appel Nocturne",
                Description = "Attraction accrue des filles sur toute la map",
                BaseCost = 450, CostMult = 3.20, MaxLevel = 5, RequiredRank = 1, IconKey = "lure"
            },
            new RepeatableUpgrade
            {
                Id = "rep_ritual", Name = "Calice de Ferveur",
                Description = "+10% Combo Meute | +12% Sang Passif / niv.",
                BaseCost = 380, CostMult = 2.70, MaxLevel = 15, RequiredRank = 1, IconKey = "chalice"
            },
            new RepeatableUpgrade
            {
                Id = "rep_ward", Name = "Voile de Brume",
                Description = "-1 Chasseur | -23% Loups | -9% Recharge Dash",
                BaseCost = 750, CostMult = 3.10, MaxLevel = 6, RequiredRank = 2, IconKey = "cloak"
            },
            new RepeatableUpgrade
            {
                Id = "rep_tithe", Name = "Dime de Sang",
                Description = "+3.5%/s Sang passif par servant",
                BaseCost = 25000, CostMult = 3.40, MaxLevel = 6, RequiredRank = 3, IconKey = "tithe"
            }
        };

        public static readonly PowerEvolutionDef[] PowerEvolutions = new PowerEvolutionDef[]
        {
            new PowerEvolutionDef
            {
                Id = "double_dash", Name = "Double Dash Chauve-Souris",
                RequiresUpgradeId = "bat_dash",
                Cost = 2400, RequiredRank = 2,
                IconKey = "double_dash", AccentHex = "#c084fc"
            },
            new PowerEvolutionDef
            {
                Id = "charm_wave_plus", Name = "Onde Hypnotique+",
                RequiresUpgradeId = "charm_pulse",
                Cost = 1800, RequiredRank = 2,
                IconKey = "charm_plus", AccentHex = "#f472b6"
            }
        };

        public static readonly SuperPowerDef[] SuperPowers = new SuperPowerDef[]
        {
            new SuperPowerDef
            {
                Id = "super_invis", Name = "Invisibilite",
                Cost = 4500, RequiredRank = 2,
                DurationSec = 5.5f, CooldownSec = 65.0f,
                IconKey = "super_invis", AccentHex = "#67e8f9"
            },
            new SuperPowerDef
            {
                Id = "super_slowmo", Name = "Temps Ralenti",
                Cost = 22000, RequiredRank = 3,
                DurationSec = 3.0f, CooldownSec = 50.0f,
                IconKey = "super_slowmo", AccentHex = "#a855f7"
            },
            new SuperPowerDef
            {
                Id = "super_bloodform", Name = "Forme Sanglante",
                Cost = 120000, RequiredRank = 4,
                DurationSec = 7.0f, CooldownSec = 70.0f,
                IconKey = "super_bloodform", AccentHex = "#ff2a55"
            }
        };
    }
}
