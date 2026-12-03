using System;
using UnityEngine;

namespace CrimsonCampus
{
    internal static class GirlCatalog
    {
        private static Color Hex(string hex) { return CatalogColors.Hex(hex); }

        public static readonly GirlArchetype[] GirlTypes = new GirlArchetype[]
        {
            new GirlArchetype
            {
                Index = 0, Id = "study", Name = "Etudiante Serieuse", Zone = "Bibliotheque & Cour",
                ReqAllure = 1, SacrificeBlood = 16, CharmTime = 0.52f,
                HairColor = Hex("#6b3e26"), DressColor = Hex("#60a5fa"),
                AccentColor = Hex("#fef08a"), SkinColor = Hex("#ffe0cc"),
                SpawnBox = new Rect(8.66f, 28.88f, 46.2f, 25.41f)
            },
            new GirlArchetype
            {
                Index = 1, Id = "barista", Name = "Barista de Minuit", Zone = "Pres du Cafe Lunaire",
                ReqAllure = 5, SacrificeBlood = 42, CharmTime = 0.66f,
                HairColor = Hex("#9a3412"), DressColor = Hex("#15803d"),
                AccentColor = Hex("#fff7ed"), SkinColor = Hex("#f8d5bd"),
                SpawnBox = new Rect(51.98f, 30.03f, 45.05f, 25.41f)
            },
            new GirlArchetype
            {
                Index = 2, Id = "artist", Name = "Etudiante en Art", Zone = "Jardins & Cour",
                ReqAllure = 12, SacrificeBlood = 105, CharmTime = 0.76f,
                HairColor = Hex("#c026d3"), DressColor = Hex("#a855f7"),
                AccentColor = Hex("#f43f5e"), SkinColor = Hex("#ffe4d6"),
                SpawnBox = new Rect(30.03f, 14.44f, 43.89f, 46.2f)
            },
            new GirlArchetype
            {
                Index = 3, Id = "goth", Name = "Poetesse Gothique", Zone = "Pres de la Sororite",
                ReqAllure = 24, SacrificeBlood = 260, CharmTime = 0.85f,
                HairColor = Hex("#18181b"), DressColor = Hex("#4c0519"),
                AccentColor = Hex("#e11d48"), SkinColor = Hex("#fff1f2"),
                SpawnBox = new Rect(8.09f, 5.78f, 45.05f, 32.34f)
            },
            new GirlArchetype
            {
                Index = 4, Id = "cheer", Name = "Capitaine Pom-Pom", Zone = "Pelouse Est & Observatoire",
                ReqAllure = 40, SacrificeBlood = 650, CharmTime = 0.94f,
                HairColor = Hex("#facc15"), DressColor = Hex("#be123c"),
                AccentColor = Hex("#fbbf24"), SkinColor = Hex("#fed7aa"),
                SpawnBox = new Rect(51.98f, 6.93f, 45.05f, 33.49f)
            },
            new GirlArchetype
            {
                Index = 5, Id = "queen", Name = "Reine de Sororite", Zone = "Tout le Campus",
                ReqAllure = 62, SacrificeBlood = 1600, CharmTime = 1.05f,
                HairColor = Hex("#fef08a"), DressColor = Hex("#db2777"),
                AccentColor = Hex("#fbbf24"), SkinColor = Hex("#ffe4d6"),
                SpawnBox = new Rect(11.55f, 20.79f, 80.85f, 32.34f)
            },
            new GirlArchetype
            {
                Index = 6, Id = "cheer_junior", Name = "Pom-Pom Girl", Zone = "Cour & Pelouse Est",
                ReqAllure = 1, SacrificeBlood = 18, CharmTime = 0.55f,
                HairColor = Hex("#facc15"), DressColor = Hex("#e11d48"),
                AccentColor = Hex("#ffffff"), SkinColor = Hex("#d89a67"),
                SpawnBox = new Rect(18.48f, 18.48f, 64.68f, 36.96f)
            },
            new GirlArchetype
            {
                Index = 7, Id = "geek", Name = "Etudiante Geek", Zone = "Bibliotheque & Cour",
                ReqAllure = 1, SacrificeBlood = 17, CharmTime = 0.54f,
                HairColor = Hex("#6b3e26"), DressColor = Hex("#0f766e"),
                AccentColor = Hex("#38bdf8"), SkinColor = Hex("#ffe0cc"),
                SpawnBox = new Rect(11.55f, 23.1f, 62.37f, 34.65f)
            },
            new GirlArchetype
            {
                Index = 8, Id = "goth_junior", Name = "Gothique", Zone = "Sororite & Cour",
                ReqAllure = 1, SacrificeBlood = 20, CharmTime = 0.58f,
                HairColor = Hex("#18181b"), DressColor = Hex("#1f1b24"),
                AccentColor = Hex("#e11d48"), SkinColor = Hex("#f5d7b8"),
                SpawnBox = new Rect(11.55f, 11.55f, 62.37f, 39.27f)
            },
            new GirlArchetype
            {
                Index = 9, Id = "hipster", Name = "Hipster", Zone = "Cafe Lunaire & Cour",
                ReqAllure = 1, SacrificeBlood = 19, CharmTime = 0.56f,
                HairColor = Hex("#9a3412"), DressColor = Hex("#b45309"),
                AccentColor = Hex("#9f1239"), SkinColor = Hex("#d89a67"),
                SpawnBox = new Rect(25.41f, 20.79f, 64.68f, 36.96f)
            }
        };
    }
}
