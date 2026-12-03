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
                Bounds = new Rect(9.64f, 56.81f, 20f, 10.5f),
                RoofColor = Hex("#3b1c4a"), WallColor = Hex("#583166"),
                TrimColor = Hex("#f59e0b"), WindowColor = Hex("#fde68a")
            },
            new BuildingData
            {
                Id = "cafe", DisplayName = "CAFE LUNAIRE",
                Bounds = new Rect(73.16f, 56.81f, 20f, 10.5f),
                RoofColor = Hex("#6b1d3a"), WallColor = Hex("#88294a"),
                TrimColor = Hex("#fda4af"), WindowColor = Hex("#ffedd5")
            },
            new BuildingData
            {
                Id = "dorms", DisplayName = "SORORITE",
                Bounds = new Rect(9.71f, 7.78f, 21f, 11f),
                RoofColor = Hex("#7f1d1d"), WallColor = Hex("#991b1b"),
                TrimColor = Hex("#fecdd3"), WindowColor = Hex("#fef08a")
            },
            new BuildingData
            {
                Id = "observatory", DisplayName = "OBSERVATOIRE",
                Bounds = new Rect(73.73f, 7.78f, 19.5f, 11f),
                RoofColor = Hex("#1e293b"), WallColor = Hex("#334155"),
                TrimColor = Hex("#93c5fd"), WindowColor = Hex("#bae6fd")
            }
        };

        public static readonly TreeData[] Trees = new TreeData[]
        {
            new TreeData { Position = new Vector2(37.54f, 62.37f), IsCrimsonCherry = true },
            new TreeData { Position = new Vector2(65.84f, 62.37f), IsCrimsonCherry = true },
            new TreeData { Position = new Vector2(37.19f, 12.71f), IsCrimsonCherry = true },
            new TreeData { Position = new Vector2(66.76f, 12.71f), IsCrimsonCherry = true },
            new TreeData { Position = new Vector2(8.32f, 46.78f), IsCrimsonCherry = false },
            new TreeData { Position = new Vector2(13.28f, 50.24f), IsCrimsonCherry = true },
            new TreeData { Position = new Vector2(95.29f, 47.36f), IsCrimsonCherry = false },
            new TreeData { Position = new Vector2(90.67f, 50.59f), IsCrimsonCherry = true },
            new TreeData { Position = new Vector2(8.32f, 28.88f), IsCrimsonCherry = false },
            new TreeData { Position = new Vector2(14.09f, 25.99f), IsCrimsonCherry = true },
            new TreeData { Position = new Vector2(95.63f, 28.88f), IsCrimsonCherry = false },
            new TreeData { Position = new Vector2(90.09f, 25.99f), IsCrimsonCherry = true },
            new TreeData { Position = new Vector2(34.07f, 49.09f), IsCrimsonCherry = false },
            new TreeData { Position = new Vector2(69.88f, 49.09f), IsCrimsonCherry = false },
            new TreeData { Position = new Vector2(34.07f, 25.41f), IsCrimsonCherry = false },
            new TreeData { Position = new Vector2(69.88f, 25.41f), IsCrimsonCherry = false }
        };

        public static readonly Vector2[] Lamps = new Vector2[]
        {
            new Vector2(42.16f, 45.62f), new Vector2(61.79f, 45.62f),
            new Vector2(42.16f, 29.45f), new Vector2(61.79f, 29.45f),
            new Vector2(47.59f, 57.75f), new Vector2(56.36f, 57.75f),
            new Vector2(47.59f, 17.32f), new Vector2(56.36f, 17.32f),
            new Vector2(27.49f, 40.77f), new Vector2(76.46f, 40.77f)
        };
    }
}
