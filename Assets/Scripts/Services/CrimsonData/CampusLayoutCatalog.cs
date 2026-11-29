using System;
using UnityEngine;

namespace CrimsonCampus
{
    internal static class CampusLayoutCatalog
    {
        private static Color Hex(string hex) { return CatalogColors.Hex(hex); }

        public static readonly BuildingData[] Buildings = new BuildingData[]
        {
            new BuildingData
            {
                Id = "library", DisplayName = "BIBLIOTHEQUE",
                Bounds = new Rect(8.7f, 53.85f, 20f, 10.5f),
                RoofColor = Hex("#3b1c4a"), WallColor = Hex("#583166"),
                TrimColor = Hex("#f59e0b"), WindowColor = Hex("#fde68a")
            },
            new BuildingData
            {
                Id = "cafe", DisplayName = "CAFE LUNAIRE",
                Bounds = new Rect(69.2f, 53.85f, 20f, 10.5f),
                RoofColor = Hex("#6b1d3a"), WallColor = Hex("#88294a"),
                TrimColor = Hex("#fda4af"), WindowColor = Hex("#ffedd5")
            },
            new BuildingData
            {
                Id = "dorms", DisplayName = "SORORITE",
                Bounds = new Rect(8.75f, 7.15f, 21f, 11f),
                RoofColor = Hex("#7f1d1d"), WallColor = Hex("#991b1b"),
                TrimColor = Hex("#fecdd3"), WindowColor = Hex("#fef08a")
            },
            new BuildingData
            {
                Id = "observatory", DisplayName = "OBSERVATOIRE",
                Bounds = new Rect(69.75f, 7.15f, 19.5f, 11f),
                RoofColor = Hex("#1e293b"), WallColor = Hex("#334155"),
                TrimColor = Hex("#93c5fd"), WindowColor = Hex("#bae6fd")
            }
        };

        public static readonly TreeData[] Trees = new TreeData[]
        {
            new TreeData { Position = new Vector2(35.75f, 59.4f), IsCrimsonCherry = true },
            new TreeData { Position = new Vector2(62.7f, 59.4f), IsCrimsonCherry = true },
            new TreeData { Position = new Vector2(35.42f, 12.1f), IsCrimsonCherry = true },
            new TreeData { Position = new Vector2(63.58f, 12.1f), IsCrimsonCherry = true },
            new TreeData { Position = new Vector2(7.92f, 44.55f), IsCrimsonCherry = false },
            new TreeData { Position = new Vector2(12.65f, 47.85f), IsCrimsonCherry = true },
            new TreeData { Position = new Vector2(90.75f, 45.1f), IsCrimsonCherry = false },
            new TreeData { Position = new Vector2(86.35f, 48.18f), IsCrimsonCherry = true },
            new TreeData { Position = new Vector2(7.92f, 27.5f), IsCrimsonCherry = false },
            new TreeData { Position = new Vector2(13.42f, 24.75f), IsCrimsonCherry = true },
            new TreeData { Position = new Vector2(91.08f, 27.5f), IsCrimsonCherry = false },
            new TreeData { Position = new Vector2(85.8f, 24.75f), IsCrimsonCherry = true },
            new TreeData { Position = new Vector2(32.45f, 46.75f), IsCrimsonCherry = false },
            new TreeData { Position = new Vector2(66.55f, 46.75f), IsCrimsonCherry = false },
            new TreeData { Position = new Vector2(32.45f, 24.2f), IsCrimsonCherry = false },
            new TreeData { Position = new Vector2(66.55f, 24.2f), IsCrimsonCherry = false }
        };

        public static readonly Vector2[] Lamps = new Vector2[]
        {
            new Vector2(40.15f, 43.45f), new Vector2(58.85f, 43.45f),
            new Vector2(40.15f, 28.05f), new Vector2(58.85f, 28.05f),
            new Vector2(45.32f, 55.0f),  new Vector2(53.68f, 55.0f),
            new Vector2(45.32f, 16.5f),  new Vector2(53.68f, 16.5f),
            new Vector2(26.18f, 38.83f), new Vector2(72.82f, 38.83f)
        };
    }
}
