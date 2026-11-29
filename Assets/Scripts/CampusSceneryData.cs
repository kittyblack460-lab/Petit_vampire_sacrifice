using System;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Curated, collision-verified layout of environmental props, extra scenic trees,
    /// ground decals, perimeter pillars/gates, and per-tree botanical styles across the 99x71.5 campus.
    /// </summary>
    public static class CampusSceneryData
    {
        [Serializable]
        public class PropPlacement
        {
            public string Kind;
            public Vector2 Pos;
            public bool BlocksMovement;
            public float CollisionRadius;
            public bool IsGroundDecal;
            public bool IsAnimated;
            public int AnimFrameCount;
            public bool HasWarmGlow;
            public Color GlowColor;
            public float GlowScale;
            public bool SwaysInWind;
        }

        [Serializable]
        public class ExtraTree
        {
            public Vector2 Pos;
            public int Style;
        }

        /// <summary>
        /// 16 botanical styles corresponding 1-to-1 with <see cref="GameCatalog.Trees"/>.
        /// Crimson cherry entries use styles 0 (Grand Sakura) & 1 (Weeping Sakura);
        /// non-cherry trees vary across 2 (Cypress), 3 (Nocturnal Pine), 4 (Blood Maple), 5 (Moonlit Willow).
        /// </summary>
        public static readonly int[] BaseTreeStyles = new int[]
        {
            0, // [0]  (32.5, 54.0) Cherry -> Grand Crimson Sakura
            1, // [1]  (57.0, 54.0) Cherry -> Weeping Crimson Sakura
            1, // [2]  (32.2, 11.0) Cherry -> Weeping Crimson Sakura
            0, // [3]  (57.8, 11.0) Cherry -> Grand Crimson Sakura
            2, // [4]  (7.2,  40.5) Non-Cherry -> Tall Gothic Cypress
            0, // [5]  (11.5, 43.5) Cherry -> Grand Crimson Sakura
            3, // [6]  (82.5, 41.0) Non-Cherry -> Ancient Nocturnal Pine
            1, // [7]  (78.5, 43.8) Cherry -> Weeping Crimson Sakura
            5, // [8]  (7.2,  25.0) Non-Cherry -> Twisted Moonlit Willow
            0, // [9]  (12.2, 22.5) Cherry -> Grand Crimson Sakura
            4, // [10] (82.8, 25.0) Non-Cherry -> Blood-Autumn Maple
            1, // [11] (78.0, 22.5) Cherry -> Weeping Crimson Sakura
            4, // [12] (29.5, 42.5) Non-Cherry -> Blood-Autumn Maple
            2, // [13] (60.5, 42.5) Non-Cherry -> Tall Gothic Cypress
            3, // [14] (29.5, 22.0) Non-Cherry -> Ancient Nocturnal Pine
            5  // [15] (60.5, 22.0) Non-Cherry -> Twisted Moonlit Willow
        };

        /// <summary>
        /// 18 scenic border & grove trees framing campus corners, building flanks, and gate avenues.
        /// Verified strictly clear of buildings, paths, lamps, base trees, player start, and altar.
        /// </summary>
        public static readonly ExtraTree[] BorderTrees = new ExtraTree[]
        {
            // Northwest grove behind & west of Bibliotheque (8.7..28.7, 53.85..64.35)
            new ExtraTree { Pos = new Vector2(4.18f, 66.88f), Style = 2 },
            new ExtraTree { Pos = new Vector2(4.18f, 57.20f), Style = 3 },
            new ExtraTree { Pos = new Vector2(17.05f, 67.65f), Style = 4 },
            new ExtraTree { Pos = new Vector2(32.78f, 67.10f), Style = 2 },

            // Northeast grove behind & east of Cafe Lunaire (69.2..89.2, 53.85..64.35)
            new ExtraTree { Pos = new Vector2(66.22f, 67.10f), Style = 2 },
            new ExtraTree { Pos = new Vector2(81.95f, 67.65f), Style = 4 },
            new ExtraTree { Pos = new Vector2(94.82f, 66.55f), Style = 3 },
            new ExtraTree { Pos = new Vector2(94.82f, 56.65f), Style = 2 },

            // Southwest grove around Sororite (8.75..29.75, 7.15..18.15)
            new ExtraTree { Pos = new Vector2(4.18f, 15.95f), Style = 3 },
            new ExtraTree { Pos = new Vector2(4.18f, 5.28f), Style = 5 },
            new ExtraTree { Pos = new Vector2(33.55f, 4.62f), Style = 4 },

            // Southeast grove around Observatoire (69.75..89.25, 7.15..18.15)
            new ExtraTree { Pos = new Vector2(94.82f, 15.95f), Style = 3 },
            new ExtraTree { Pos = new Vector2(94.82f, 5.28f), Style = 5 },
            new ExtraTree { Pos = new Vector2(65.45f, 4.62f), Style = 4 },

            // Mid-west & mid-east perimeter lawns (outside PathH y: 33.0..38.5)
            new ExtraTree { Pos = new Vector2(4.40f, 41.36f), Style = 5 },
            new ExtraTree { Pos = new Vector2(94.60f, 41.36f), Style = 5 },

            // Grand North & South Avenue framing sakura
            new ExtraTree { Pos = new Vector2(42.02f, 66.22f), Style = 0 },
            new ExtraTree { Pos = new Vector2(56.98f, 66.22f), Style = 1 }
        };

        private static readonly Color BrazierGlow = new Color(1.00f, 0.36f, 0.16f, 0.52f);
        private static readonly Color FountainGlow = new Color(0.50f, 0.80f, 1.00f, 0.30f);
        private static readonly Color CandleGlow = new Color(1.00f, 0.78f, 0.40f, 0.32f);
        private static readonly Color OrbGlow = new Color(0.95f, 0.24f, 0.44f, 0.30f);
        private static readonly Color GateGlow = new Color(1.00f, 0.80f, 0.42f, 0.40f);

        private static PropPlacement MakeProp(
            string kind,
            float x,
            float y,
            bool blocks = true,
            float radius = 0.55f,
            bool isDecal = false,
            bool animated = false,
            int frames = 1,
            bool glow = false,
            Color? glowColor = null,
            float glowScale = 2.4f,
            bool sways = false)
        {
            return new PropPlacement
            {
                Kind = kind,
                Pos = new Vector2(x, y),
                BlocksMovement = blocks,
                CollisionRadius = radius,
                IsGroundDecal = isDecal,
                IsAnimated = animated,
                AnimFrameCount = frames,
                HasWarmGlow = glow,
                GlowColor = glowColor ?? Color.clear,
                GlowScale = glowScale,
                SwaysInWind = sways
            };
        }

        /// <summary>
        /// 76 curated props, landmarks, animated fountains/braziers, patio furniture,
        /// gardens, bushes, ground decals, perimeter pillars, and grand entrance gates.
        /// </summary>
        public static readonly PropPlacement[] Props = new PropPlacement[]
        {
            // -----------------------------------------------------------------
            // 1. FOUR ANIMATED RITUAL BRAZIERS FRAMING THE CRIMSON ALTAR
            //    Altar at (49.5, 35.75), offset (+-3.96, +-3.74)
            //    Clear of plaza merchant spots at (41.9, 35.95) & (57.1, 35.95)
            // -----------------------------------------------------------------
            MakeProp("brazier", 45.54f, 39.49f, true, 0.55f, false, true, 3, true, BrazierGlow, 3.2f),
            MakeProp("brazier", 53.46f, 39.49f, true, 0.55f, false, true, 3, true, BrazierGlow, 3.2f),
            MakeProp("brazier", 45.54f, 32.01f, true, 0.55f, false, true, 3, true, BrazierGlow, 3.2f),
            MakeProp("brazier", 53.46f, 32.01f, true, 0.55f, false, true, 3, true, BrazierGlow, 3.2f),

            // -----------------------------------------------------------------
            // 2. TWO ANIMATED COURTYARD FOUNTAINS (West & East Lawns)
            // -----------------------------------------------------------------
            MakeProp("fountain", 29.15f, 42.35f, true, 1.15f, false, true, 3, true, FountainGlow, 3.6f),
            MakeProp("fountain", 69.85f, 42.35f, true, 1.15f, false, true, 3, true, FountainGlow, 3.6f),

            // -----------------------------------------------------------------
            // 3. FOUR GOTHIC WINGED STATUES FRAMING THE CENTRAL PLAZA CORNERS
            //    Cleanly offset from plaza lamps (40.15/58.85, 43.45/28.05)
            // -----------------------------------------------------------------
            MakeProp("statue", 37.62f, 45.32f, true, 0.65f),
            MakeProp("statue", 61.38f, 45.32f, true, 0.65f),
            MakeProp("statue", 37.62f, 26.18f, true, 0.65f),
            MakeProp("statue", 61.38f, 26.18f, true, 0.65f),

            // -----------------------------------------------------------------
            // 4. EIGHT CAMPUS BENCHES ALONG PLAZA KERBS & MAIN AVENUE
            // -----------------------------------------------------------------
            MakeProp("bench_h", 43.78f, 45.32f, true, 0.55f),
            MakeProp("bench_h", 55.22f, 45.32f, true, 0.55f),
            MakeProp("bench_h", 43.78f, 26.18f, true, 0.55f),
            MakeProp("bench_h", 55.22f, 26.18f, true, 0.55f),
            MakeProp("bench_v", 45.32f, 61.05f, true, 0.50f),
            MakeProp("bench_v", 53.68f, 61.05f, true, 0.50f),
            MakeProp("bench_v", 45.32f, 10.45f, true, 0.50f),
            MakeProp("bench_v", 53.68f, 10.45f, true, 0.50f),

            // -----------------------------------------------------------------
            // 5. FOUR CAFE LUNAIRE PATIO TABLES (South of Cafe, clear of PathTR 77.45..80.95)
            // -----------------------------------------------------------------
            MakeProp("cafe_table", 71.06f, 50.82f, true, 0.55f, false, false, 1, true, CandleGlow, 2.0f),
            MakeProp("cafe_table", 75.02f, 50.82f, true, 0.55f, false, false, 1, true, CandleGlow, 2.0f),
            MakeProp("cafe_table", 83.38f, 50.82f, true, 0.55f, false, false, 1, true, CandleGlow, 2.0f),
            MakeProp("cafe_table", 87.34f, 50.82f, true, 0.55f, false, false, 1, true, CandleGlow, 2.0f),

            // -----------------------------------------------------------------
            // 6. TWO CAMPUS NOTICE BOARDS (Library & Sorority Walkways)
            // -----------------------------------------------------------------
            MakeProp("notice_board", 22.66f, 51.48f, true, 0.50f),
            MakeProp("notice_board", 23.32f, 20.46f, true, 0.50f),

            // -----------------------------------------------------------------
            // 7. EIGHT ORNAMENTAL FLOWERBEDS
            // -----------------------------------------------------------------
            MakeProp("flowerbed", 11.55f, 51.48f, true, 0.55f),
            MakeProp("flowerbed", 26.84f, 51.48f, true, 0.55f),
            MakeProp("flowerbed", 12.65f, 20.46f, true, 0.55f),
            MakeProp("flowerbed", 27.28f, 20.46f, true, 0.55f),
            MakeProp("flowerbed", 72.82f, 20.46f, true, 0.55f),
            MakeProp("flowerbed", 86.02f, 20.46f, true, 0.55f),
            MakeProp("flowerbed", 34.65f, 40.04f, true, 0.55f),
            MakeProp("flowerbed", 64.35f, 40.04f, true, 0.55f),

            // -----------------------------------------------------------------
            // 8. FOURTEEN BUSHES & TOPIARIES (Swaying gently in the night breeze)
            // -----------------------------------------------------------------
            // 4 Trimmed boxwood topiaries flanking main north/south walkways
            MakeProp("bush_2", 44.88f, 48.62f, true,  0.42f, false, false, 1, false, null, 0f, true),
            MakeProp("bush_2", 54.12f, 48.62f, true,  0.42f, false, false, 1, false, null, 0f, true),
            MakeProp("bush_2", 44.88f, 22.88f, true,  0.42f, false, false, 1, false, null, 0f, true),
            MakeProp("bush_2", 54.12f, 22.88f, true,  0.42f, false, false, 1, false, null, 0f, true),

            // 6 Crimson rose bushes decorating building lawns & courtyards
            MakeProp("bush_1", 38.28f, 54.45f, false, 0.0f,  false, false, 1, false, null, 0f, true),
            MakeProp("bush_1", 60.72f, 54.45f, false, 0.0f,  false, false, 1, false, null, 0f, true),
            MakeProp("bush_1", 15.18f, 51.48f, false, 0.0f,  false, false, 1, false, null, 0f, true),
            MakeProp("bush_1", 31.24f, 20.46f, false, 0.0f,  false, false, 1, false, null, 0f, true),
            MakeProp("bush_1", 68.20f, 20.46f, false, 0.0f,  false, false, 1, false, null, 0f, true),
            MakeProp("bush_1", 82.94f, 20.46f, false, 0.0f,  false, false, 1, false, null, 0f, true),

            // 4 Wild nocturnal bushes tucked near east/west lawn borders
            MakeProp("bush_0", 11.22f, 40.04f, false, 0.0f,  false, false, 1, false, null, 0f, true),
            MakeProp("bush_0", 87.78f, 40.04f, false, 0.0f,  false, false, 1, false, null, 0f, true),
            MakeProp("bush_0", 11.22f, 31.24f, false, 0.0f,  false, false, 1, false, null, 0f, true),
            MakeProp("bush_0", 87.78f, 31.24f, false, 0.0f,  false, false, 1, false, null, 0f, true),

            // -----------------------------------------------------------------
            // 9. SIXTEEN NON-BLOCKING GROUND DECALS (Sakura Petals & Moonlit Puddles)
            // -----------------------------------------------------------------
            // 10 Scattered crimson sakura petal clusters
            MakeProp("ground_petals", 36.52f, 58.08f, false, 0f, true),
            MakeProp("ground_petals", 62.04f, 58.08f, false, 0f, true),
            MakeProp("ground_petals", 36.08f, 13.42f, false, 0f, true),
            MakeProp("ground_petals", 62.92f, 13.42f, false, 0f, true),
            MakeProp("ground_petals", 13.42f, 46.86f, false, 0f, true),
            MakeProp("ground_petals", 85.58f, 47.19f, false, 0f, true),
            MakeProp("ground_petals", 14.08f, 25.85f, false, 0f, true),
            MakeProp("ground_petals", 85.03f, 25.85f, false, 0f, true),
            MakeProp("ground_petals", 47.08f, 40.70f, false, 0f, true),
            MakeProp("ground_petals", 51.92f, 30.80f, false, 0f, true),

            // 6 Moonlit reflection puddles near fountains & cobbled paths
            MakeProp("ground_puddle", 29.15f, 39.82f, false, 0f, true),
            MakeProp("ground_puddle", 69.85f, 39.82f, false, 0f, true),
            MakeProp("ground_puddle", 43.12f, 34.98f, false, 0f, true),
            MakeProp("ground_puddle", 56.10f, 36.74f, false, 0f, true),
            MakeProp("ground_puddle", 23.32f, 35.75f, false, 0f, true),
            MakeProp("ground_puddle", 75.68f, 35.75f, false, 0f, true),

            // -----------------------------------------------------------------
            // 10. TWELVE PERIMETER FENCE PILLARS WITH GLOWING MOONSTONE ORBS
            // -----------------------------------------------------------------
            MakeProp("fence_pillar", 13.20f, 70.30f, false, 0f, false, false, 1, true, OrbGlow, 2.2f),
            MakeProp("fence_pillar", 30.80f, 70.30f, false, 0f, false, false, 1, true, OrbGlow, 2.2f),
            MakeProp("fence_pillar", 68.20f, 70.30f, false, 0f, false, false, 1, true, OrbGlow, 2.2f),
            MakeProp("fence_pillar", 85.80f, 70.30f, false, 0f, false, false, 1, true, OrbGlow, 2.2f),

            MakeProp("fence_pillar", 13.20f, 1.20f,  false, 0f, false, false, 1, true, OrbGlow, 2.2f),
            MakeProp("fence_pillar", 30.80f, 1.20f,  false, 0f, false, false, 1, true, OrbGlow, 2.2f),
            MakeProp("fence_pillar", 68.20f, 1.20f,  false, 0f, false, false, 1, true, OrbGlow, 2.2f),
            MakeProp("fence_pillar", 85.80f, 1.20f,  false, 0f, false, false, 1, true, OrbGlow, 2.2f),

            MakeProp("fence_pillar", 1.20f,  22.00f, false, 0f, false, false, 1, true, OrbGlow, 2.2f),
            MakeProp("fence_pillar", 1.20f,  49.50f, false, 0f, false, false, 1, true, OrbGlow, 2.2f),
            MakeProp("fence_pillar", 97.80f, 22.00f, false, 0f, false, false, 1, true, OrbGlow, 2.2f),
            MakeProp("fence_pillar", 97.80f, 49.50f, false, 0f, false, false, 1, true, OrbGlow, 2.2f),

            // -----------------------------------------------------------------
            // 11. TWO GRAND WROUGHT-IRON CAMPUS ENTRANCE GATES (North & South)
            // -----------------------------------------------------------------
            MakeProp("campus_gate", 49.50f, 69.90f, false, 0f, false, false, 1, true, GateGlow, 4.4f),
            MakeProp("campus_gate", 49.50f, 1.60f,  false, 0f, false, false, 1, true, GateGlow, 4.4f)
        };
    }
}
