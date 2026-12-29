using System;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Curated, collision-verified layout of environmental props, extra scenic trees,
    /// ground decals, perimeter pillars/gates, and per-tree botanical styles across the 103.95x75.075 campus.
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
            /// <summary>Decalage du cercle solide depuis le pied de l'image : sans lui, un gros decor arrete avant d'etre touche.</summary>
            public Vector2 CollisionOffset;

            public PropPlacement Clone() => (PropPlacement)MemberwiseClone();
            public bool IsGroundDecal;
            public bool IsAnimated;
            public int AnimFrameCount;
            public bool HasWarmGlow;
            public Color GlowColor;
            public float GlowScale;
            public bool SwaysInWind;
            public bool ArtFlip; // map v3 : image retournee
            public int ArtFrame; // map v2 : numero de l'image a partir de 1, 0 = au hasard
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
            // Northwest grove behind & west of Bibliotheque (9.64..29.64, 56.81..67.31)
            new ExtraTree { Pos = new Vector2(4.39f, 70.22f), Style = 2 },
            new ExtraTree { Pos = new Vector2(4.39f, 60.06f), Style = 3 },
            new ExtraTree { Pos = new Vector2(17.90f, 71.03f), Style = 4 },
            new ExtraTree { Pos = new Vector2(34.42f, 70.45f), Style = 2 },

            // Northeast grove behind & east of Cafe Lunaire (73.16..93.16, 56.81..67.31)
            new ExtraTree { Pos = new Vector2(69.53f, 70.45f), Style = 2 },
            new ExtraTree { Pos = new Vector2(86.05f, 71.03f), Style = 4 },
            new ExtraTree { Pos = new Vector2(99.56f, 69.88f), Style = 3 },
            new ExtraTree { Pos = new Vector2(99.56f, 59.48f), Style = 2 },

            // Southwest grove around Sororite (9.71..30.71, 7.78..18.78)
            new ExtraTree { Pos = new Vector2(4.39f, 16.75f), Style = 3 },
            new ExtraTree { Pos = new Vector2(4.39f, 5.54f), Style = 5 },
            new ExtraTree { Pos = new Vector2(35.23f, 4.85f), Style = 4 },

            // Southeast grove around Observatoire (73.73..93.23, 7.78..18.78)
            new ExtraTree { Pos = new Vector2(99.56f, 16.75f), Style = 3 },
            new ExtraTree { Pos = new Vector2(99.56f, 5.54f), Style = 5 },
            new ExtraTree { Pos = new Vector2(68.72f, 4.85f), Style = 4 },

            // Mid-west & mid-east perimeter lawns (outside PathH y: 34.79..40.29)
            new ExtraTree { Pos = new Vector2(4.62f, 43.43f), Style = 5 },
            new ExtraTree { Pos = new Vector2(99.33f, 43.43f), Style = 5 },

            // Grand North & South Avenue framing sakura
            new ExtraTree { Pos = new Vector2(44.12f, 69.53f), Style = 0 },
            new ExtraTree { Pos = new Vector2(59.83f, 69.53f), Style = 1 }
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
            //    Altar at (51.975, 37.5375), offset (+-4.16, +-3.93)
            //    Clear of plaza merchant spots at (41.9, 35.95) & (57.1, 35.95)
            // -----------------------------------------------------------------
            MakeProp("brazier", 47.82f, 41.46f, true, 0.55f, false, true, 3, true, BrazierGlow, 3.2f),
            MakeProp("brazier", 56.13f, 41.46f, true, 0.55f, false, true, 3, true, BrazierGlow, 3.2f),
            MakeProp("brazier", 47.82f, 33.61f, true, 0.55f, false, true, 3, true, BrazierGlow, 3.2f),
            MakeProp("brazier", 56.13f, 33.61f, true, 0.55f, false, true, 3, true, BrazierGlow, 3.2f),

            // -----------------------------------------------------------------
            // 2. TWO ANIMATED COURTYARD FOUNTAINS (West & East Lawns)
            // -----------------------------------------------------------------
            MakeProp("fountain", 30.61f, 44.47f, true, 1.15f, false, true, 3, true, FountainGlow, 3.6f),
            MakeProp("fountain", 73.34f, 44.47f, true, 1.15f, false, true, 3, true, FountainGlow, 3.6f),

            // -----------------------------------------------------------------
            // 3. FOUR GOTHIC WINGED STATUES FRAMING THE CENTRAL PLAZA CORNERS
            //    Cleanly offset from plaza lamps (42.16/61.79, 45.62/29.45)
            // -----------------------------------------------------------------
            MakeProp("statue", 39.50f, 47.59f, true, 0.65f),
            MakeProp("statue", 64.45f, 47.59f, true, 0.65f),
            MakeProp("statue", 39.50f, 27.49f, true, 0.65f),
            MakeProp("statue", 64.45f, 27.49f, true, 0.65f),

            // -----------------------------------------------------------------
            // 4. EIGHT CAMPUS BENCHES ALONG PLAZA KERBS & MAIN AVENUE
            // -----------------------------------------------------------------
            MakeProp("bench_h", 45.97f, 47.59f, true, 0.55f),
            MakeProp("bench_h", 57.98f, 47.59f, true, 0.55f),
            MakeProp("bench_h", 45.97f, 27.49f, true, 0.55f),
            MakeProp("bench_h", 57.98f, 27.49f, true, 0.55f),
            MakeProp("bench_v", 47.59f, 64.10f, true, 0.50f),
            MakeProp("bench_v", 56.36f, 64.10f, true, 0.50f),
            MakeProp("bench_v", 47.59f, 10.97f, true, 0.50f),
            MakeProp("bench_v", 56.36f, 10.97f, true, 0.50f),

            // -----------------------------------------------------------------
            // 5. FOUR CAFE LUNAIRE PATIO TABLES (South of Cafe, clear of PathTR 81.41..84.91)
            // -----------------------------------------------------------------
            MakeProp("cafe_table", 74.61f, 53.36f, true, 0.55f, false, false, 1, true, CandleGlow, 2.0f),
            MakeProp("cafe_table", 78.77f, 53.36f, true, 0.55f, false, false, 1, true, CandleGlow, 2.0f),
            MakeProp("cafe_table", 87.55f, 53.36f, true, 0.55f, false, false, 1, true, CandleGlow, 2.0f),
            MakeProp("cafe_table", 91.71f, 53.36f, true, 0.55f, false, false, 1, true, CandleGlow, 2.0f),

            // -----------------------------------------------------------------
            // 6. TWO CAMPUS NOTICE BOARDS (Library & Sorority Walkways)
            // -----------------------------------------------------------------
            MakeProp("notice_board", 23.79f, 54.05f, true, 0.50f),
            MakeProp("notice_board", 24.49f, 21.48f, true, 0.50f),

            // -----------------------------------------------------------------
            // 7. EIGHT ORNAMENTAL FLOWERBEDS
            // -----------------------------------------------------------------
            MakeProp("flowerbed", 12.13f, 54.05f, true, 0.55f),
            MakeProp("flowerbed", 28.18f, 54.05f, true, 0.55f),
            MakeProp("flowerbed", 13.28f, 21.48f, true, 0.55f),
            MakeProp("flowerbed", 28.64f, 21.48f, true, 0.55f),
            MakeProp("flowerbed", 76.46f, 21.48f, true, 0.55f),
            MakeProp("flowerbed", 90.32f, 21.48f, true, 0.55f),
            MakeProp("flowerbed", 36.38f, 42.04f, true, 0.55f),
            MakeProp("flowerbed", 67.57f, 42.04f, true, 0.55f),

            // -----------------------------------------------------------------
            // 8. FOURTEEN BUSHES & TOPIARIES (Swaying gently in the night breeze)
            // -----------------------------------------------------------------
            // 4 Trimmed boxwood topiaries flanking main north/south walkways
            MakeProp("bush_2", 47.12f, 51.05f, true,  0.42f, false, false, 1, false, null, 0f, true),
            MakeProp("bush_2", 56.83f, 51.05f, true,  0.42f, false, false, 1, false, null, 0f, true),
            MakeProp("bush_2", 47.12f, 24.02f, true,  0.42f, false, false, 1, false, null, 0f, true),
            MakeProp("bush_2", 56.83f, 24.02f, true,  0.42f, false, false, 1, false, null, 0f, true),

            // 6 Crimson rose bushes decorating building lawns & courtyards
            MakeProp("bush_1", 40.19f, 57.17f, false, 0.0f,  false, false, 1, false, null, 0f, true),
            MakeProp("bush_1", 63.76f, 57.17f, false, 0.0f,  false, false, 1, false, null, 0f, true),
            MakeProp("bush_1", 15.94f, 54.05f, false, 0.0f,  false, false, 1, false, null, 0f, true),
            MakeProp("bush_1", 32.80f, 21.48f, false, 0.0f,  false, false, 1, false, null, 0f, true),
            MakeProp("bush_1", 71.61f, 21.48f, false, 0.0f,  false, false, 1, false, null, 0f, true),
            MakeProp("bush_1", 87.09f, 21.48f, false, 0.0f,  false, false, 1, false, null, 0f, true),

            // 4 Wild nocturnal bushes tucked near east/west lawn borders
            MakeProp("bush_0", 11.78f, 42.04f, false, 0.0f,  false, false, 1, false, null, 0f, true),
            MakeProp("bush_0", 92.17f, 42.04f, false, 0.0f,  false, false, 1, false, null, 0f, true),
            MakeProp("bush_0", 11.78f, 32.80f, false, 0.0f,  false, false, 1, false, null, 0f, true),
            MakeProp("bush_0", 92.17f, 32.80f, false, 0.0f,  false, false, 1, false, null, 0f, true),

            // -----------------------------------------------------------------
            // 9. SIXTEEN NON-BLOCKING GROUND DECALS (Sakura Petals & Moonlit Puddles)
            // -----------------------------------------------------------------
            // 10 Scattered crimson sakura petal clusters
            MakeProp("ground_petals", 38.35f, 60.98f, false, 0f, true),
            MakeProp("ground_petals", 65.14f, 60.98f, false, 0f, true),
            MakeProp("ground_petals", 37.88f, 14.09f, false, 0f, true),
            MakeProp("ground_petals", 66.07f, 14.09f, false, 0f, true),
            MakeProp("ground_petals", 14.09f, 49.20f, false, 0f, true),
            MakeProp("ground_petals", 89.86f, 49.55f, false, 0f, true),
            MakeProp("ground_petals", 14.78f, 27.14f, false, 0f, true),
            MakeProp("ground_petals", 89.28f, 27.14f, false, 0f, true),
            MakeProp("ground_petals", 49.43f, 42.74f, false, 0f, true),
            MakeProp("ground_petals", 54.52f, 32.34f, false, 0f, true),

            // 6 Moonlit reflection puddles near fountains & cobbled paths
            MakeProp("ground_puddle", 30.61f, 41.81f, false, 0f, true),
            MakeProp("ground_puddle", 73.34f, 41.81f, false, 0f, true),
            MakeProp("ground_puddle", 45.28f, 36.73f, false, 0f, true),
            MakeProp("ground_puddle", 58.91f, 38.58f, false, 0f, true),
            MakeProp("ground_puddle", 24.49f, 37.54f, false, 0f, true),
            MakeProp("ground_puddle", 79.46f, 37.54f, false, 0f, true),

            // -----------------------------------------------------------------
            // 10. TWELVE PERIMETER FENCE PILLARS WITH GLOWING MOONSTONE ORBS
            // -----------------------------------------------------------------
            MakeProp("fence_pillar", 13.86f, WorldConfig.WorldH - 1.20f, false, 0f, false, false, 1, true, OrbGlow, 2.2f),
            MakeProp("fence_pillar", 32.34f, WorldConfig.WorldH - 1.20f, false, 0f, false, false, 1, true, OrbGlow, 2.2f),
            MakeProp("fence_pillar", 71.61f, WorldConfig.WorldH - 1.20f, false, 0f, false, false, 1, true, OrbGlow, 2.2f),
            MakeProp("fence_pillar", 90.09f, WorldConfig.WorldH - 1.20f, false, 0f, false, false, 1, true, OrbGlow, 2.2f),

            MakeProp("fence_pillar", 13.86f, 1.20f,  false, 0f, false, false, 1, true, OrbGlow, 2.2f),
            MakeProp("fence_pillar", 32.34f, 1.20f,  false, 0f, false, false, 1, true, OrbGlow, 2.2f),
            MakeProp("fence_pillar", 71.61f, 1.20f,  false, 0f, false, false, 1, true, OrbGlow, 2.2f),
            MakeProp("fence_pillar", 90.09f, 1.20f,  false, 0f, false, false, 1, true, OrbGlow, 2.2f),

            MakeProp("fence_pillar", 1.20f, 23.10f, false, 0f, false, false, 1, true, OrbGlow, 2.2f),
            MakeProp("fence_pillar", 1.20f, 51.98f, false, 0f, false, false, 1, true, OrbGlow, 2.2f),
            MakeProp("fence_pillar", WorldConfig.WorldW - 1.20f, 23.10f, false, 0f, false, false, 1, true, OrbGlow, 2.2f),
            MakeProp("fence_pillar", WorldConfig.WorldW - 1.20f, 51.98f, false, 0f, false, false, 1, true, OrbGlow, 2.2f),

            // -----------------------------------------------------------------
            // 11. TWO GRAND WROUGHT-IRON CAMPUS ENTRANCE GATES (North & South)
            // -----------------------------------------------------------------
            MakeProp("campus_gate", WorldConfig.AltarPos.x, WorldConfig.WorldH - 1.60f, false, 0f, false, false, 1, true, GateGlow, 4.4f),
            MakeProp("campus_gate", WorldConfig.AltarPos.x, 1.60f,  false, 0f, false, false, 1, true, GateGlow, 4.4f)
        };
    }
}
