using System;
using UnityEngine;

namespace CrimsonCampus
{
    internal static class MetaUpgradeCatalog
    {
        private static Color Hex(string hex) { return CatalogColors.Hex(hex); }

        public static readonly MetaUpgradeDef[] MetaUpgrades = new MetaUpgradeDef[]
        {
            new MetaUpgradeDef
            {
                Id = "meta_blood", Name = "Sang Noble", Branch = "Economie",
                Description = "x1.25 Sang & Sang Passif / niv. (mult.)",
                BaseCost = 2, CostMult = 1.85, MaxLevel = 10, IconKey = "blood"
            },
            new MetaUpgradeDef
            {
                Id = "meta_heritage", Name = "Heritage du Coven", Branch = "Economie",
                Description = "100 x 4^(niv-1) Sang depart | +3 Charme / niv.",
                BaseCost = 3, CostMult = 2.20, MaxLevel = 5, IconKey = "hourglass"
            },
            new MetaUpgradeDef
            {
                Id = "meta_magnet", Name = "Magnetisme Nocturne", Branch = "Servants",
                Description = "+22% vitesse charme | +0.5 Aura / niv.",
                BaseCost = 2, CostMult = 1.85, MaxLevel = 5, IconKey = "eye"
            },
            new MetaUpgradeDef
            {
                Id = "meta_court", Name = "Cour Royale", Branch = "Servants",
                Description = "+15% Combo Meute | +3 Etudiantes max / niv.",
                BaseCost = 4, CostMult = 1.95, MaxLevel = 5, IconKey = "crown"
            },
            new MetaUpgradeDef
            {
                Id = "meta_reflex", Name = "Reflexes Nocturnes", Branch = "Survie",
                Description = "-11% Recharge Dash (min 0.80s) | +0.04s Invuln. / niv.",
                BaseCost = 3, CostMult = 1.95, MaxLevel = 5, IconKey = "bat"
            },
            new MetaUpgradeDef
            {
                Id = "meta_shield", Name = "Vitesse Nocturne", Branch = "Survie",
                Description = "+8% Vitesse Vampire / niv.",
                BaseCost = 4, CostMult = 1.95, MaxLevel = 5, IconKey = "boots"
            },
            new MetaUpgradeDef
            {
                Id = "meta_veil", Name = "Voile d'Ombre", Branch = "Risque",
                Description = "-1 Chasseur | -29% Loups / niv.",
                BaseCost = 3, CostMult = 2.00, MaxLevel = 5, IconKey = "cloak"
            },
            new MetaUpgradeDef
            {
                Id = "meta_adrenaline", Name = "Soif d'Adrenaline", Branch = "Risque",
                Description = "+25% Bonus Sang & Roses (Traque) / niv.",
                BaseCost = 4, CostMult = 1.95, MaxLevel = 5, IconKey = "adrenaline"
            },
            new MetaUpgradeDef
            {
                Id = "meta_testament", Name = "Testament Cramoisi", Branch = "Meta",
                Description = "Mort sauve 25/45/65/80/95% des Roses",
                BaseCost = 5, CostMult = 2.10, MaxLevel = 5, IconKey = "testament"
            },
            new MetaUpgradeDef
            {
                Id = "meta_chalice", Name = "Calice d'Eternite", Branch = "Meta",
                Description = "+20% Roses / Ascension / niv.",
                BaseCost = 5, CostMult = 2.05, MaxLevel = 10, IconKey = "chalice"
            }
        };
    }
}
