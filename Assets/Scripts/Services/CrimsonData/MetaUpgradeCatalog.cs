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
                Description = "+25% Sang & Dime / niv.",
                BaseCost = 2, CostMult = 1.85, MaxLevel = 10, IconKey = "blood"
            },
            new MetaUpgradeDef
            {
                Id = "meta_heritage", Name = "Heritage du Coven", Branch = "Economie",
                Description = "Sang depart | +2 Charme / niv.",
                BaseCost = 3, CostMult = 2.4, MaxLevel = 5, IconKey = "hourglass"
            },
            new MetaUpgradeDef
            {
                Id = "meta_magnet", Name = "Magnetisme Nocturne", Branch = "Servants",
                Description = "+18% Charme | +0.4 Aura / niv.",
                BaseCost = 2, CostMult = 1.9, MaxLevel = 5, IconKey = "eye"
            },
            new MetaUpgradeDef
            {
                Id = "meta_court", Name = "Cour Royale", Branch = "Servants",
                Description = "+20% Combo | +3 Etudiantes max / niv.",
                BaseCost = 4, CostMult = 2.0, MaxLevel = 5, IconKey = "crown"
            },
            new MetaUpgradeDef
            {
                Id = "meta_reflex", Name = "Reflexes Nocturnes", Branch = "Survie",
                Description = "-10% CD Dash (min 0.9s) | +0.03s Invuln. / niv.",
                BaseCost = 3, CostMult = 2.0, MaxLevel = 5, IconKey = "bat"
            },
            new MetaUpgradeDef
            {
                Id = "meta_shield", Name = "Vitesse Nocturne", Branch = "Survie",
                Description = "+6% Vitesse Vampire / niv.",
                BaseCost = 4, CostMult = 2.0, MaxLevel = 5, IconKey = "boots"
            },
            new MetaUpgradeDef
            {
                Id = "meta_veil", Name = "Voile d'Ombre", Branch = "Risque",
                Description = "+1 Seuil Chasseur | x1.35 Loups / niv.",
                BaseCost = 3, CostMult = 2.1, MaxLevel = 5, IconKey = "cloak"
            },
            new MetaUpgradeDef
            {
                Id = "meta_adrenaline", Name = "Soif d'Adrenaline", Branch = "Risque",
                Description = "+20% Sang & Roses (traque / esquive)",
                BaseCost = 4, CostMult = 2.0, MaxLevel = 5, IconKey = "adrenaline"
            },
            new MetaUpgradeDef
            {
                Id = "meta_testament", Name = "Testament Cramoisi", Branch = "Meta",
                Description = "Mort : sauve 20/40/60/75/90% Roses",
                BaseCost = 6, CostMult = 2.2, MaxLevel = 5, IconKey = "testament"
            },
            new MetaUpgradeDef
            {
                Id = "meta_chalice", Name = "Calice d'Eternite", Branch = "Meta",
                Description = "+15% Roses par Ascension / niv.",
                BaseCost = 6, CostMult = 2.2, MaxLevel = 10, IconKey = "chalice"
            }
        };
    }
}
