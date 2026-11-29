using UnityEngine;

namespace CrimsonCampus
{
    internal static class ProgressionCatalog
    {
        private static Color Hex(string hex) { return CatalogColors.Hex(hex); }

        // =====================================================================
        // LES 5 SCEAUX DE LA LUNE ETERNELLE (OBJECTIF 50 B SANG / ~3H)
        // =====================================================================
        public static readonly LunarSealDef[] LunarSeals = new LunarSealDef[]
        {
            new LunarSealDef
            {
                Index = 0, Id = "seal_1", Name = "Sceau I : Croissant Pourpre",
                Subtitle = "L'ombre s'etend",
                BloodReq = 80000.0, BossIndex = 0,
                BloodMultBonus = 1.30, StartAllureBonus = 3,
                PerkDescription = "x1.30 Sang | +3 Charme depart",
                AccentColor = Hex("#fb7185")
            },
            new LunarSealDef
            {
                Index = 1, Id = "seal_2", Name = "Sceau II : Quartier d'Argent",
                Subtitle = "La meute s'incline",
                BloodReq = 5000000.0, BossIndex = 1,
                BloodMultBonus = 1.35, StartAllureBonus = 5,
                PerkDescription = "x1.35 Sang | +5 Charme | +15% Lune",
                AccentColor = Hex("#e2e8f0")
            },
            new LunarSealDef
            {
                Index = 2, Id = "seal_3", Name = "Sceau III : Gibbeuse Sanglante",
                Subtitle = "L'Inquisition tremble",
                BloodReq = 250000000.0, BossIndex = 2,
                BloodMultBonus = 1.40, StartAllureBonus = 7,
                PerkDescription = "x1.40 Sang | +7 Charme | +1 Bouclier",
                AccentColor = Hex("#f43f5e")
            },
            new LunarSealDef
            {
                Index = 3, Id = "seal_4", Name = "Sceau IV : Eclipse Pourpre",
                Subtitle = "Le soleil vacille",
                BloodReq = 5000000000.0, BossIndex = 3,
                BloodMultBonus = 1.45, StartAllureBonus = 9,
                PerkDescription = "x1.45 Sang | +9 Charme | +20% Roses",
                AccentColor = Hex("#f59e0b")
            },
            new LunarSealDef
            {
                Index = 4, Id = "seal_5", Name = "Sceau V : La Lune Eternelle",
                Subtitle = "Fin de l'aube",
                BloodReq = 50000000000.0, BossIndex = 4,
                BloodMultBonus = 1.50, StartAllureBonus = 12,
                PerkDescription = "NUIT ETERNELLE : 0 danger | x2 Sang | +25% Vitesse",
                AccentColor = Hex("#f2cc72")
            }
        };

        // =====================================================================
        // LES 5 BOSS GARDIENS DES SCEAUX
        // =====================================================================
        public static readonly BossDef[] Bosses = new BossDef[]
        {
            new BossDef
            {
                Index = 0, Id = "boss_valen", Name = "Chasseur-Chef Valen",
                Title = "Gardien du Croissant", MaxHp = 100, BaseSpeed = 6.2f,
                AuraColor = Hex("#38bdf8"), ProjectileColor = Hex("#e0f2fe"),
                PatternHint = "Salves d'argent -> Esquive / Runes / Sacrifices",
                RewardRoses = 12
            },
            new BossDef
            {
                Index = 1, Id = "boss_fenrir", Name = "Fenrir, Alpha Primordial",
                Title = "Seigneur des Loups", MaxHp = 140, BaseSpeed = 6.8f,
                AuraColor = Hex("#f97316"), ProjectileColor = Hex("#fb923c"),
                PatternHint = "Bonds & ondes -> Dash au travers",
                RewardRoses = 30
            },
            new BossDef
            {
                Index = 2, Id = "boss_seraphina", Name = "Inquisitrice Seraphina",
                Title = "Lame de l'Aurore", MaxHp = 180, BaseSpeed = 6.6f,
                AuraColor = Hex("#f2cc72"), ProjectileColor = Hex("#fef08a"),
                PatternHint = "Spirales & Autel -> Active Runes Lunaires",
                RewardRoses = 65
            },
            new BossDef
            {
                Index = 3, Id = "boss_solarius", Name = "Seigneur Solarius",
                Title = "Archonte du Soleil", MaxHp = 230, BaseSpeed = 7.0f,
                AuraColor = Hex("#fbbf24"), ProjectileColor = Hex("#fde047"),
                PatternHint = "Colonnes solaires -> Esquive & Sacrifices",
                RewardRoses = 140
            },
            new BossDef
            {
                Index = 4, Id = "boss_dawn", Name = "L'Avatar de l'Aube",
                Title = "Dernier Rempart du Jour", MaxHp = 300, BaseSpeed = 7.4f,
                AuraColor = Hex("#fff7ed"), ProjectileColor = Hex("#fb7185"),
                PatternHint = "Tempete solaire -> Dash, Runes & Sacrifices",
                RewardRoses = 350
            }
        };

        // =====================================================================
        // LES 6 PERSONNAGES MYSTERES DU CAMPUS
        // =====================================================================
        public static readonly MysteryNpcDef[] MysteryNpcs = new MysteryNpcDef[]
        {
            new MysteryNpcDef
            {
                Id = "silas", Name = "Silas", Title = "Marchand d'Ombres",
                MinSealsBroken = 0, AuraColor = Hex("#a855f7"),
                Greeting = "Les ombres paient bien ceux qui savent negocier...",
                LoreEntry = "Silas arpente la cour entre deux rondes de chasseurs, troquant des reliques interdites."
            },
            new MysteryNpcDef
            {
                Id = "nyx", Name = "Nyx", Title = "Sibylle Lunaire",
                MinSealsBroken = 0, AuraColor = Hex("#38bdf8"),
                Greeting = "La Lune Eternelle t'observe. Prouve ta valeur en trente secondes.",
                LoreEntry = "Nyx lit les eclipses futures dans le reflet du bassin de l'Observatoire."
            },
            new MysteryNpcDef
            {
                Id = "vane", Name = "Dr. Vane", Title = "Alchimiste Ecarlate",
                MinSealsBroken = 0, AuraColor = Hex("#ef4444"),
                Greeting = "Une goutte d'elixir pour embraser la nuit, ou apaiser les loups ?",
                LoreEntry = "Ancien professeur de chimie devenu heretique apres avoir distille la rosee lunaire."
            },
            new MysteryNpcDef
            {
                Id = "archiviste", Name = "L'Archiviste", Title = "Gardien Sans Visage",
                MinSealsBroken = 0, AuraColor = Hex("#f2cc72"),
                Greeting = "Chaque sceau brise reecrit l'histoire du campus. Prends ce savoir.",
                LoreEntry = "On dit que l'Archiviste etait deja a la Bibliotheque avant la fondation de l'universite."
            },
            new MysteryNpcDef
            {
                Id = "carmilla", Name = "Carmilla", Title = "Reine Dechue",
                MinSealsBroken = 1, AuraColor = Hex("#ec4899"),
                Greeting = "Ta cour manque de panache. Laisse-moi sublimer ton rituel.",
                LoreEntry = "Ancienne souveraine de la Sororite, elle soutient quiconque ose defier l'Aube."
            },
            new MysteryNpcDef
            {
                Id = "chronos", Name = "Chronos", Title = "Horloger de Minuit",
                MinSealsBroken = 1, AuraColor = Hex("#2dd4bf"),
                Greeting = "Le temps joue contre le soleil. Je peux plier les secondes pour toi.",
                LoreEntry = "Ses horloges tournent a rebours depuis la nuit ou le premier sceau fut grave."
            }
        };

        // =====================================================================
        // LES 30 MISSIONS DE CAMPAGNE (6 CHAPITRES COUVRANT 0H -> 3H)
        // =====================================================================
        public static readonly MissionDef[] StoryMissions = new MissionDef[]
        {
            // Chapitre 1 : L'Eveil du Vampire (0h00 - 0h25)
            new MissionDef { Index = 0, Chapter = 1, ChapterTitle = "I. L'Eveil", Title = "Premier Rituel", Description = "Sacrifie 1 fidele", TargetType = MissionTargetType.SacrificeCount, TargetValue = 1, RewardBlood = 120, RewardRoses = 0, IconKey = "sacrifice" },
            new MissionDef { Index = 1, Chapter = 1, ChapterTitle = "I. L'Eveil", Title = "Charme Naissant", Description = "Charme 10 etudiantes", TargetType = MissionTargetType.CharmCount, TargetValue = 10, RewardBlood = 350, RewardRoses = 1, IconKey = "heart" },
            new MissionDef { Index = 2, Chapter = 1, ChapterTitle = "I. L'Eveil", Title = "Allure Nocturne", Description = "Equipe 2 looks Vampire", TargetType = MissionTargetType.SexyUpgradesOwned, TargetValue = 2, RewardBlood = 900, RewardRoses = 1, IconKey = "star" },
            new MissionDef { Index = 3, Chapter = 1, ChapterTitle = "I. L'Eveil", Title = "Ailes d'Esquive", Description = "2 Esquives Parfaites", TargetType = MissionTargetType.PerfectDodges, TargetValue = 2, RewardBlood = 2200, RewardRoses = 2, IconKey = "bat" },
            new MissionDef { Index = 4, Chapter = 1, ChapterTitle = "I. L'Eveil", Title = "Premiere Ascension", Description = "1 Ascension (Eternel)", TargetType = MissionTargetType.Ascensions, TargetValue = 1, RewardBlood = 5000, RewardRoses = 3, IconKey = "ascend" },

            // Chapitre 2 : Le Croissant Pourpre (0h25 - 0h50)
            new MissionDef { Index = 5, Chapter = 2, ChapterTitle = "II. Croissant Pourpre", Title = "Rencontre Nocturne", Description = "Parle a 1 Mystere", TargetType = MissionTargetType.MysteryEncounters, TargetValue = 1, RewardBlood = 9000, RewardRoses = 2, IconKey = "mystery" },
            new MissionDef { Index = 6, Chapter = 2, ChapterTitle = "II. Croissant Pourpre", Title = "Cortege de Minuit", Description = "Sacrifie 6+ a l'Autel", TargetType = MissionTargetType.AltarSacrificePackSize, TargetValue = 6, RewardBlood = 16000, RewardRoses = 3, IconKey = "altar" },
            new MissionDef { Index = 7, Chapter = 2, ChapterTitle = "II. Croissant Pourpre", Title = "Fureur Lunaire", Description = "1 Lune de Sang (x2)", TargetType = MissionTargetType.BloodMoonsTriggered, TargetValue = 1, RewardBlood = 25000, RewardRoses = 3, IconKey = "moon" },
            new MissionDef { Index = 8, Chapter = 2, ChapterTitle = "II. Croissant Pourpre", Title = "Offrande du Croissant", Description = "Offre 80 K Sang (Lune)", TargetType = MissionTargetType.EternalMoonBlood, TargetValue = 80000, RewardBlood = 40000, RewardRoses = 4, IconKey = "eternal_moon" },
            new MissionDef { Index = 9, Chapter = 2, ChapterTitle = "II. Croissant Pourpre", Title = "Chute de Valen", Description = "Vaincs Valen (Sceau I)", TargetType = MissionTargetType.SealsBroken, TargetValue = 1, RewardBlood = 120000, RewardRoses = 6, IconKey = "boss" },

            // Chapitre 3 : La Traque d'Argent (0h50 - 1h20)
            new MissionDef { Index = 10, Chapter = 3, ChapterTitle = "III. Traque d'Argent", Title = "Grimoire Renforce", Description = "5 niveaux Reliques (Roses)", TargetType = MissionTargetType.MetaUpgradesBought, TargetValue = 5, RewardBlood = 220000, RewardRoses = 4, IconKey = "grimoire" },
            new MissionDef { Index = 11, Chapter = 3, ChapterTitle = "III. Traque d'Argent", Title = "Sous Haute Tension", Description = "3 sacrifices sous traque", TargetType = MissionTargetType.HuntedSacrifices, TargetValue = 3, RewardBlood = 450000, RewardRoses = 5, IconKey = "threat" },
            new MissionDef { Index = 12, Chapter = 3, ChapterTitle = "III. Traque d'Argent", Title = "Muse Gothique", Description = "Atteins 24 Charme", TargetType = MissionTargetType.AllureReached, TargetValue = 24, RewardBlood = 850000, RewardRoses = 5, IconKey = "eye" },
            new MissionDef { Index = 13, Chapter = 3, ChapterTitle = "III. Traque d'Argent", Title = "Offrande d'Argent", Description = "Offre 5 M Sang (Lune)", TargetType = MissionTargetType.EternalMoonBlood, TargetValue = 5000000, RewardBlood = 1500000, RewardRoses = 8, IconKey = "eternal_moon" },
            new MissionDef { Index = 14, Chapter = 3, ChapterTitle = "III. Traque d'Argent", Title = "Crocs de Fenrir", Description = "Vaincs Fenrir (Sceau II)", TargetType = MissionTargetType.SealsBroken, TargetValue = 2, RewardBlood = 4000000, RewardRoses = 12, IconKey = "boss" },

            // Chapitre 4 : L'Ascension Sanglante (1h20 - 1h55)
            new MissionDef { Index = 15, Chapter = 4, ChapterTitle = "IV. Ascension", Title = "Cercle des Inconnus", Description = "Decouvre 3 Mysteres", TargetType = MissionTargetType.UniqueMysteries, TargetValue = 3, RewardBlood = 8000000, RewardRoses = 8, IconKey = "mystery" },
            new MissionDef { Index = 16, Chapter = 4, ChapterTitle = "IV. Ascension", Title = "Terreur Nocturne", Description = "Menace Niv.4 (1 run)", TargetType = MissionTargetType.MaxThreatTierReached, TargetValue = 4, RewardBlood = 16000000, RewardRoses = 10, IconKey = "threat" },
            new MissionDef { Index = 17, Chapter = 4, ChapterTitle = "IV. Ascension", Title = "Flux Pourpre", Description = "Dime de Sang Niv.1+", TargetType = MissionTargetType.TitheLevelReached, TargetValue = 1, RewardBlood = 30000000, RewardRoses = 10, IconKey = "tithe" },
            new MissionDef { Index = 18, Chapter = 4, ChapterTitle = "IV. Ascension", Title = "Offrande Gibbeuse", Description = "Offre 250 M Sang (Lune)", TargetType = MissionTargetType.EternalMoonBlood, TargetValue = 250000000, RewardBlood = 60000000, RewardRoses = 14, IconKey = "eternal_moon" },
            new MissionDef { Index = 19, Chapter = 4, ChapterTitle = "IV. Ascension", Title = "Chute de Seraphina", Description = "Vaincs Seraphina (Sceau III)", TargetType = MissionTargetType.SealsBroken, TargetValue = 3, RewardBlood = 140000000, RewardRoses = 18, IconKey = "boss" },

            // Chapitre 5 : L'Eclipse Pourpre (1h55 - 2h30)
            new MissionDef { Index = 20, Chapter = 5, ChapterTitle = "V. Eclipse Pourpre", Title = "Seigneur Aile", Description = "Ailes + 62 Charme", TargetType = MissionTargetType.WingsAndQueenOwned, TargetValue = 1, RewardBlood = 250000000, RewardRoses = 14, IconKey = "wings" },
            new MissionDef { Index = 21, Chapter = 5, ChapterTitle = "V. Eclipse Pourpre", Title = "Danseur des Ombres", Description = "15 Esquives Parfaites", TargetType = MissionTargetType.PerfectDodges, TargetValue = 15, RewardBlood = 450000000, RewardRoses = 16, IconKey = "bat" },
            new MissionDef { Index = 22, Chapter = 5, ChapterTitle = "V. Eclipse Pourpre", Title = "Moisson Cramoisie", Description = "250 sacrifices a vie", TargetType = MissionTargetType.SacrificeCount, TargetValue = 250, RewardBlood = 800000000, RewardRoses = 18, IconKey = "sacrifice" },
            new MissionDef { Index = 23, Chapter = 5, ChapterTitle = "V. Eclipse Pourpre", Title = "Offrande d'Eclipse", Description = "Offre 5 B Sang (Lune)", TargetType = MissionTargetType.EternalMoonBlood, TargetValue = 5000000000, RewardBlood = 1200000000, RewardRoses = 22, IconKey = "eternal_moon" },
            new MissionDef { Index = 24, Chapter = 5, ChapterTitle = "V. Eclipse Pourpre", Title = "Fin de Solarius", Description = "Vaincs Solarius (Sceau IV)", TargetType = MissionTargetType.SealsBroken, TargetValue = 4, RewardBlood = 2500000000, RewardRoses = 28, IconKey = "boss" },

            // Chapitre 6 : Vers La Lune Eternelle (2h30 - 3h00)
            new MissionDef { Index = 25, Chapter = 6, ChapterTitle = "VI. Lune Eternelle", Title = "Conclave Secret", Description = "Decouvre 5 Mysteres", TargetType = MissionTargetType.UniqueMysteries, TargetValue = 5, RewardBlood = 3500000000, RewardRoses = 20, IconKey = "mystery" },
            new MissionDef { Index = 26, Chapter = 6, ChapterTitle = "VI. Lune Eternelle", Title = "Jardin d'Eternite", Description = "500 Roses a vie", TargetType = MissionTargetType.LifetimeRoses, TargetValue = 500, RewardBlood = 5500000000, RewardRoses = 25, IconKey = "prestige" },
            new MissionDef { Index = 27, Chapter = 6, ChapterTitle = "VI. Lune Eternelle", Title = "Sacrifice Legendaire", Description = "1 sacrifice de 500 M+", TargetType = MissionTargetType.BestSingleSacrifice, TargetValue = 500000000, RewardBlood = 8000000000, RewardRoses = 30, IconKey = "blood" },
            new MissionDef { Index = 28, Chapter = 6, ChapterTitle = "VI. Lune Eternelle", Title = "Sang Eternel", Description = "Offre 50 B Sang (Lune)", TargetType = MissionTargetType.EternalMoonBlood, TargetValue = 50000000000, RewardBlood = 12000000000, RewardRoses = 40, IconKey = "eternal_moon" },
            new MissionDef { Index = 29, Chapter = 6, ChapterTitle = "VI. Lune Eternelle", Title = "Abolir l'Aube", Description = "Vaincs L'Avatar de l'Aube", TargetType = MissionTargetType.EternalNightAchieved, TargetValue = 1, RewardBlood = 0, RewardRoses = 100, IconKey = "crown" }
        };
    }
}
