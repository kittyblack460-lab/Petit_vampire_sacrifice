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
                BaseCost = 2, CostMult = 1.85, MaxLevel = 13, IconKey = "blood"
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
                BaseCost = 4, CostMult = 1.95, MaxLevel = 8, IconKey = "crown"
            },
            new MetaUpgradeDef
            {
                Id = "meta_bloom", Name = "Parfum de Rose", Branch = "Servants",
                Description = "+25% vitesse apparition | +4 Etudiantes max | Afflux / niv.",
                BaseCost = 3, CostMult = 1.90, MaxLevel = 7, IconKey = "rose"
            },
            new MetaUpgradeDef
            {
                Id = "meta_cliques", Name = "Cercles du Campus", Branch = "Servants",
                Description = "Groupes de 5-10 filles d'un meme type | Frequence + / niv.",
                BaseCost = 3, CostMult = 1.95, MaxLevel = 6, IconKey = "cliques"
            },
            new MetaUpgradeDef
            {
                Id = "meta_reflex", Name = "Reflexes Nocturnes", Branch = "Survie",
                Description = "-11% Recharge Dash (min 0.80s) | +0.04s Invuln. / niv.",
                BaseCost = 3, CostMult = 1.95, MaxLevel = 5, IconKey = "bat"
            },
            new MetaUpgradeDef
            {
                Id = "meta_super_cd", Name = "Sablier Ecarlate", Branch = "Survie",
                Description = "-6s Recharge Super Pouvoir / niv. (1m30 -> 1m00)",
                BaseCost = 3, CostMult = 1.95, MaxLevel = 5, IconKey = "super_cd"
            },
            new MetaUpgradeDef
            {
                Id = "meta_shield", Name = "Vitesse Nocturne", Branch = "Survie",
                Description = "+8% Vitesse Vampire / niv.",
                BaseCost = 4, CostMult = 1.95, MaxLevel = 5, IconKey = "boots"
            },
            new MetaUpgradeDef
            {
                Id = "meta_radar", Name = "Vision Nocturne", Branch = "Survie",
                Description = "Portee radar map + (Niv.4 : toute la map)",
                BaseCost = 2, CostMult = 1.90, MaxLevel = 4, IconKey = "eye"
            },
            new MetaUpgradeDef
            {
                Id = "meta_fov", Name = "Horizon Nocturne", Branch = "Survie",
                Description = "+7% Champ de vision (FOV) / niv. (max +35%)",
                BaseCost = 3, CostMult = 1.78, MaxLevel = 5, IconKey = "fov"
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
                BaseCost = 4, CostMult = 1.95, MaxLevel = 6, IconKey = "adrenaline"
            },
            new MetaUpgradeDef
            {
                Id = "meta_testament", Name = "Testament Cramoisi", Branch = "Meta",
                Description = "Ascension Autel : +15% Roses bonus / niv.",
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
