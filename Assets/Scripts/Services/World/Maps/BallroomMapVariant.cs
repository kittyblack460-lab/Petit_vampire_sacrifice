using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Map Variant 3 ("Le Bal des Ruines Lunaires" / id: "ballroom"):
    /// Opulent ruined open-air aristocratic ballroom centered on the Crimson Altar, framed by
    /// two manor wings (North Portrait Gallery, South Grand Orangery), a misty gothic cemetery
    /// with dual mausoleums on the West, and wild moonlit willow woods with glowing mushroom
    /// rings, shimmering ponds, lily marsh, and weathered pier on the East.
    /// </summary>
    internal static class BallroomMapVariant
    {
        private static MapVariantDefinition _cached;

        private static Color Hex(string hex) { return CatalogColors.Hex(hex); }

        private static readonly Color CandelabraGlow = new Color(1.00f, 0.82f, 0.38f, 0.46f);
        private static readonly Color TableCandleGlow = new Color(1.00f, 0.78f, 0.36f, 0.30f);
        private static readonly Color BrazierGlow = new Color(0.98f, 0.40f, 0.18f, 0.48f);
        private static readonly Color CryptBrazierGlow = new Color(0.92f, 0.46f, 0.24f, 0.50f);
        private static readonly Color MushroomGlow = new Color(0.24f, 0.88f, 1.00f, 0.38f);
        private static readonly Color MushroomSoftGlow = new Color(0.32f, 0.94f, 0.92f, 0.30f);
        private static readonly Color OrbGlow = new Color(0.95f, 0.80f, 0.42f, 0.34f);
        private static readonly Color GateGlow = new Color(1.00f, 0.84f, 0.45f, 0.44f);

        public static MapVariantDefinition Get()
        {
            if (_cached != null) return _cached;

            _cached = new MapVariantDefinition
            {
                Id = "ballroom",
                NgPlusScenario = NgPlusScenarioKind.SolarRays,
                NgPlusBadgeFr = "NEW GAME+ III",
                NgPlusBadgeEn = "NEW GAME+ III",
                NgPlusBadgeEs = "NEW GAME+ III",
                NgPlusFeatureFr = "Defi unique : Rayons de soleil mortels tombant du ciel a esquiver (Bat Dash = Esquive Parfaite).",
                NgPlusFeatureEn = "Unique challenge: Lethal Solar Rays piercing from the sky to dodge (Bat Dash = Perfect Dodge).",
                NgPlusFeatureEs = "Reto unico: Rayos de sol mortales que caen del cielo y debes esquivar (Bat Dash = Esquive Perfecto).",
                DisplayNameFr = "Le Bal des Ruines Lunaires",
                DisplayNameEn = "Moonlit Ruins Ballroom",
                DisplayNameEs = "El Baile de las Ruinas Lunares",
                TaglineFr = "Salle de bal aristocratique en ruines entre cimetiere brumeux et bois des saules.",
                TaglineEn = "Ruined aristocratic open-air ballroom flanked by a misty cemetery and willow woods.",
                TaglineEs = "Salon de baile aristocratico en ruinas entre un cementerio brumoso y un bosque de sauces.",
                VibeTagsFr = "Marbre royal  |  Cimetiere  |  Bois lunaire",
                VibeTagsEn = "Royal marble  |  Cemetery  |  Moonlit woods",
                VibeTagsEs = "Marmol real  |  Cementerio  |  Bosque lunar",
                AccentColor = Hex("#f2cc72"),
                CameraBgColor = Hex("#06050c"),
                BaseGroundKind = "dark_soil",
                BaseGroundTint = new Color(0.92f, 0.91f, 0.98f, 1f),
                FenceTint = new Color(0.88f, 0.82f, 0.74f, 1f),
                LampGlowColor = new Color(1.00f, 0.84f, 0.44f, 0.38f),
                AltarGlowColor = new Color(0.98f, 0.16f, 0.30f, 0.48f),
                UseClassicCrossLayout = false,
                ShowPerimeterFence = true,
                EnableTrees = true,
                NorthSouthGateGap = 6.2f,
                AltarPos = WorldConfig.AltarPos,
                PlayerStartPos = WorldConfig.PlayerStartPos,
                DefaultZoneFr = "SALLE DE BAL",
                DefaultZoneEn = "GRAND BALLROOM",
                DefaultZoneEs = "SALON DE BAILE",
                Surfaces = BuildSurfaces(),
                Buildings = BuildBuildings(),
                RectObstacles = BuildObstacles(),
                Trees = BuildTrees(),
                Lamps = BuildLamps(),
                Props = BuildProps(),
                BloodSpots = BuildBloodSpots(),
                Zones = BuildZones()
            };

            return _cached;
        }

        private static MapSurfaceRect Surface(
            string name,
            float cx,
            float cy,
            float w,
            float h,
            string kind,
            int sort,
            Color? tint = null)
        {
            return new MapSurfaceRect
            {
                Name = name,
                Center = new Vector2(cx, cy),
                Size = new Vector2(w, h),
                SurfaceKind = kind,
                SortingOrder = sort,
                Tint = tint ?? Color.white
            };
        }

        private static MapObstacleRect Balustrade(string id, float x, float y, float w, float h)
        {
            return new MapObstacleRect
            {
                Id = id,
                DisplayName = "BALUSTRADE",
                Bounds = new Rect(x, y, w, h),
                VisualKind = "balustrade",
                PrimaryColor = Hex("#cdc4d6"),
                AccentColor = Hex("#7a6f88"),
                TrimColor = Hex("#ebd086"),
                BlocksMovement = true,
                DrawOnMinimap = true,
                MinimapColor = Hex("#a392b8")
            };
        }

        private static CampusSceneryData.PropPlacement Prop(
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
            return new CampusSceneryData.PropPlacement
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

        private static MapSurfaceRect[] BuildSurfaces()
        {
            Color woodsGrass = new Color(0.42f, 0.76f, 0.64f, 1f);
            Color pondGladeGrass = new Color(0.50f, 0.84f, 0.76f, 1f);
            Color springGladeGrass = new Color(0.48f, 0.82f, 0.74f, 1f);
            Color cemeteryGravel = new Color(0.80f, 0.82f, 0.90f, 1f);
            Color cryptCourtGravel = new Color(0.88f, 0.88f, 0.94f, 1f);
            Color manorGravel = new Color(0.92f, 0.88f, 0.84f, 1f);
            Color forestTrail = new Color(0.72f, 0.80f, 0.78f, 1f);
            Color shallowWater = new Color(0.86f, 0.95f, 1.00f, 1f);
            Color pierTint = new Color(0.98f, 0.91f, 0.84f, 1f);
            Color plinthMarble = new Color(0.76f, 0.74f, 0.84f, 1f);
            Color mainMarble = new Color(1.00f, 0.98f, 0.96f, 1f);
            Color innerDaisMarble = new Color(1.00f, 0.95f, 0.88f, 1f);
            Color manorCarpet = new Color(0.95f, 0.92f, 0.94f, 1f);

            return new MapSurfaceRect[]
            {
                // Zone 3 (East): Deep nocturnal emerald willow woods & moonlit pond glades
                Surface("EastWoodsGrass", 88.40f, 37.54f, 29.2f, 71.6f, "grass", -9996, woodsGrass),
                Surface("EastPondGlade", 88.60f, 37.54f, 19.0f, 17.5f, "grass", -9995, pondGladeGrass),
                Surface("EastSpringGlade", 87.60f, 56.40f, 14.5f, 11.5f, "grass", -9995, springGladeGrass),
                Surface("EastForestTrail", 77.80f, 37.54f, 9.4f, 4.4f, "gravel", -9993, forestTrail),
                Surface("SouthEastShallowMarsh", 87.20f, 16.00f, 10.2f, 6.2f, "water_pond", -9992, shallowWater),
                Surface("EastWoodPier", 83.60f, 37.54f, 5.8f, 3.4f, "wood_pier", -9983, pierTint),

                // Zone 2 (West): Winding aristocratic cemetery paths, crypt forecourts & perimeter loop
                Surface("CemeteryRoadEW", 18.00f, 37.54f, 26.2f, 4.8f, "gravel", -9994, cemeteryGravel),
                Surface("CemeterySpineNS", 19.80f, 37.54f, 4.4f, 51.6f, "gravel", -9994, cemeteryGravel),
                Surface("CemeteryWestPerimeter", 4.80f, 37.54f, 3.0f, 51.6f, "gravel", -9994, cemeteryGravel),
                Surface("CemeteryLoopN", 19.60f, 61.60f, 32.6f, 3.8f, "gravel", -9994, cemeteryGravel),
                Surface("CemeteryLoopS", 19.60f, 13.50f, 32.6f, 3.8f, "gravel", -9994, cemeteryGravel),
                Surface("CemeteryCryptPathN", 14.40f, 49.00f, 12.2f, 3.4f, "gravel", -9994, cemeteryGravel),
                Surface("CemeteryCryptCourtN", 10.60f, 50.60f, 7.6f, 3.4f, "gravel", -9993, cryptCourtGravel),
                Surface("CemeteryCryptPathS", 14.40f, 26.00f, 12.2f, 3.4f, "gravel", -9994, cemeteryGravel),
                Surface("CemeteryCryptCourtS", 10.60f, 24.40f, 7.6f, 3.4f, "gravel", -9993, cryptCourtGravel),

                // North & South Manor Wing avenues linking gates & ballroom wings
                Surface("NorthGatePlaza", 51.975f, 70.50f, 42.0f, 4.6f, "gravel", -9994, manorGravel),
                Surface("SouthGatePlaza", 51.975f, 4.50f, 42.0f, 4.6f, "gravel", -9994, manorGravel),
                Surface("NorthPromenade", 51.975f, 55.30f, 40.6f, 5.4f, "gravel", -9994, manorGravel),
                Surface("SouthPromenade", 51.975f, 19.70f, 40.6f, 5.4f, "gravel", -9994, manorGravel),
                Surface("WestWingLinkN", 34.20f, 62.80f, 4.6f, 17.6f, "gravel", -9994, manorGravel),
                Surface("EastWingLinkN", 69.75f, 62.80f, 4.6f, 17.6f, "gravel", -9994, manorGravel),
                Surface("WestWingLinkS", 34.20f, 12.20f, 4.6f, 17.6f, "gravel", -9994, manorGravel),
                Surface("EastWingLinkS", 69.75f, 12.20f, 4.6f, 17.6f, "gravel", -9994, manorGravel),

                // Zone 1 (Center): Layered marble checkerboard esplanade & champagne inner dais
                Surface("BallroomPlinth", 51.975f, 37.5375f, 43.6f, 29.6f, "marble_checker", -9992, plinthMarble),
                Surface("BallroomMarble", 51.975f, 37.5375f, 42.0f, 28.0f, "marble_checker", -9991, mainMarble),
                Surface("BallroomInnerDais", 51.975f, 37.5375f, 20.0f, 14.0f, "marble_checker", -9990, innerDaisMarble),

                // Royal crimson carpet cross & manor facade welcome runners
                Surface("CarpetEW", 51.975f, 37.5375f, 41.2f, 4.6f, "crimson_carpet", -9989, Color.white),
                Surface("CarpetNS", 51.975f, 37.5375f, 4.6f, 27.2f, "crimson_carpet", -9989, Color.white),
                Surface("CarpetGalleryRunner", 51.975f, 55.20f, 4.2f, 6.8f, "crimson_carpet", -9989, manorCarpet),
                Surface("CarpetOrangeryRunner", 51.975f, 19.80f, 4.2f, 6.8f, "crimson_carpet", -9989, manorCarpet),

                // Double-step carved stone stair thresholds at all 4 grand central breaches
                Surface("StairN_Outer", 51.975f, 51.98f, 9.2f, 0.55f, "kerb_h", -9988),
                Surface("StairN_Inner", 51.975f, 51.18f, 9.2f, 0.55f, "kerb_h", -9988),
                Surface("StairS_Outer", 51.975f, 23.10f, 9.2f, 0.55f, "kerb_h", -9988),
                Surface("StairS_Inner", 51.975f, 23.90f, 9.2f, 0.55f, "kerb_h", -9988),
                Surface("StairW_Outer", 30.52f, 37.5375f, 0.55f, 7.5f, "kerb_v", -9988),
                Surface("StairW_Inner", 31.32f, 37.5375f, 0.55f, 7.5f, "kerb_v", -9988),
                Surface("StairE_Outer", 73.43f, 37.5375f, 0.55f, 7.5f, "kerb_v", -9988),
                Surface("StairE_Inner", 72.63f, 37.5375f, 0.55f, 7.5f, "kerb_v", -9988),

                // Carved stone stair thresholds framing all 4 corner balustrade breaches
                Surface("CornerThresholdNW_H", 33.30f, 51.54f, 4.6f, 0.55f, "kerb_h", -9988),
                Surface("CornerThresholdNW_V", 30.98f, 49.00f, 0.55f, 5.0f, "kerb_v", -9988),
                Surface("CornerThresholdNE_H", 70.65f, 51.54f, 4.6f, 0.55f, "kerb_h", -9988),
                Surface("CornerThresholdNE_V", 72.98f, 49.00f, 0.55f, 5.0f, "kerb_v", -9988),
                Surface("CornerThresholdSW_H", 33.30f, 23.54f, 4.6f, 0.55f, "kerb_h", -9988),
                Surface("CornerThresholdSW_V", 30.98f, 26.08f, 0.55f, 5.0f, "kerb_v", -9988),
                Surface("CornerThresholdSE_H", 70.65f, 23.54f, 4.6f, 0.55f, "kerb_h", -9988),
                Surface("CornerThresholdSE_V", 72.98f, 26.08f, 0.55f, 5.0f, "kerb_v", -9988)
            };
        }

        private static BuildingData[] BuildBuildings()
        {
            return new BuildingData[]
            {
                // North Manor Wing: Galerie des Portraits (x: 37.975..65.975, y: 58.675..67.675)
                new BuildingData
                {
                    Id = "ballroom_gallery",
                    DisplayName = "GALERIE DES PORTRAITS",
                    Bounds = new Rect(37.975f, 58.675f, 28.0f, 9.0f),
                    RoofColor = Hex("#2d132c"),
                    WallColor = Hex("#4a2545"),
                    TrimColor = Hex("#f2cc72"),
                    WindowColor = Hex("#fef08a")
                },
                // South Manor Wing: Grande Orangerie (x: 37.975..65.975, y: 7.40..16.40)
                new BuildingData
                {
                    Id = "ballroom_orangery",
                    DisplayName = "GRANDE ORANGERIE",
                    Bounds = new Rect(37.975f, 7.40f, 28.0f, 9.0f),
                    RoofColor = Hex("#1a2639"),
                    WallColor = Hex("#2f4058"),
                    TrimColor = Hex("#e6c77c"),
                    WindowColor = Hex("#bae6fd")
                }
            };
        }

        private static MapObstacleRect[] BuildObstacles()
        {
            return new MapObstacleRect[]
            {
                // Segmented marble balustrades framing the central ballroom esplanade
                // Central breaches: 9.15u (North/South) and 7.425u (West/East); corner diagonals: 6.00u
                Balustrade("bal_nw", 35.60f, 50.90f, 11.80f, 1.2f),
                Balustrade("bal_ne", 56.55f, 50.90f, 11.80f, 1.2f),
                Balustrade("bal_sw", 35.60f, 22.975f, 11.80f, 1.2f),
                Balustrade("bal_se", 56.55f, 22.975f, 11.80f, 1.2f),
                Balustrade("bal_wn", 30.375f, 41.25f, 1.2f, 5.20f),
                Balustrade("bal_ws", 30.375f, 28.625f, 1.2f, 5.20f),
                Balustrade("bal_en", 72.375f, 41.25f, 1.2f, 5.20f),
                Balustrade("bal_es", 72.375f, 28.625f, 1.2f, 5.20f),

                // West Cemetery: 2 gothic mausoleums (5.40u clear from West perimeter border)
                new MapObstacleRect
                {
                    Id = "mausoleum_nw",
                    DisplayName = "MAUSOLEE DU NORD",
                    Bounds = new Rect(7.2f, 52.0f, 6.8f, 5.4f),
                    VisualKind = "mausoleum",
                    PrimaryColor = Hex("#52586b"),
                    AccentColor = Hex("#2c253b"),
                    TrimColor = Hex("#c4b5a0"),
                    BlocksMovement = true,
                    DrawOnMinimap = true,
                    MinimapColor = Hex("#474d61")
                },
                new MapObstacleRect
                {
                    Id = "mausoleum_sw",
                    DisplayName = "MAUSOLEE DU SUD",
                    Bounds = new Rect(7.2f, 17.6f, 6.8f, 5.4f),
                    VisualKind = "mausoleum",
                    PrimaryColor = Hex("#52586b"),
                    AccentColor = Hex("#2c253b"),
                    TrimColor = Hex("#c4b5a0"),
                    BlocksMovement = true,
                    DrawOnMinimap = true,
                    MinimapColor = Hex("#474d61")
                },

                // East Dark Willow Woods: Main Moonlit Pond (centered on pier y=37.54) + Northern Spring
                new MapObstacleRect
                {
                    Id = "moonlit_pond",
                    DisplayName = "ETANG LUNAIRE",
                    Bounds = new Rect(85.8f, 33.94f, 9.4f, 7.2f),
                    VisualKind = "pond",
                    PrimaryColor = Hex("#103352"),
                    AccentColor = Hex("#2a8268"),
                    TrimColor = Hex("#6b788e"),
                    BlocksMovement = true,
                    DrawOnMinimap = true,
                    MinimapColor = Hex("#1d537a")
                },
                new MapObstacleRect
                {
                    Id = "north_spring_pond",
                    DisplayName = "SOURCE DES SAULES",
                    Bounds = new Rect(84.4f, 54.0f, 6.8f, 4.8f),
                    VisualKind = "pond",
                    PrimaryColor = Hex("#103352"),
                    AccentColor = Hex("#2a8268"),
                    TrimColor = Hex("#6b788e"),
                    BlocksMovement = true,
                    DrawOnMinimap = true,
                    MinimapColor = Hex("#1d537a")
                }
            };
        }

        private static CampusSceneryData.ExtraTree[] BuildTrees()
        {
            // Styles: 2 = Tall Gothic Cypress, 3 = Ancient Nocturnal Pine, 5 = Twisted Moonlit Willow
            // Zero trees inside the central ballroom; >= 5.0u clear woodland trails everywhere
            return new CampusSceneryData.ExtraTree[]
            {
                // East Dark Willow Woods: lush border of moonlit willows (5) & nocturnal pines (3)
                new CampusSceneryData.ExtraTree { Pos = new Vector2(77.8f, 69.2f), Style = 5 },
                new CampusSceneryData.ExtraTree { Pos = new Vector2(86.8f, 69.8f), Style = 3 },
                new CampusSceneryData.ExtraTree { Pos = new Vector2(95.6f, 69.0f), Style = 5 },
                new CampusSceneryData.ExtraTree { Pos = new Vector2(99.4f, 61.5f), Style = 3 },
                new CampusSceneryData.ExtraTree { Pos = new Vector2(76.6f, 54.6f), Style = 5 },
                new CampusSceneryData.ExtraTree { Pos = new Vector2(98.6f, 53.2f), Style = 5 },
                new CampusSceneryData.ExtraTree { Pos = new Vector2(79.4f, 47.2f), Style = 5 },
                new CampusSceneryData.ExtraTree { Pos = new Vector2(99.4f, 45.6f), Style = 3 },
                new CampusSceneryData.ExtraTree { Pos = new Vector2(99.4f, 29.0f), Style = 5 },
                new CampusSceneryData.ExtraTree { Pos = new Vector2(79.0f, 27.6f), Style = 5 },
                new CampusSceneryData.ExtraTree { Pos = new Vector2(96.8f, 21.8f), Style = 3 },
                new CampusSceneryData.ExtraTree { Pos = new Vector2(77.8f, 12.8f), Style = 5 },
                new CampusSceneryData.ExtraTree { Pos = new Vector2(98.4f, 13.8f), Style = 5 },
                new CampusSceneryData.ExtraTree { Pos = new Vector2(84.0f, 5.4f), Style = 3 },
                new CampusSceneryData.ExtraTree { Pos = new Vector2(93.2f, 5.6f), Style = 5 },

                // West Aristocratic Cemetery brooding dark cypresses (style = 2)
                new CampusSceneryData.ExtraTree { Pos = new Vector2(4.6f, 68.4f), Style = 2 },
                new CampusSceneryData.ExtraTree { Pos = new Vector2(22.4f, 69.0f), Style = 2 },
                new CampusSceneryData.ExtraTree { Pos = new Vector2(4.6f, 6.6f), Style = 2 },
                new CampusSceneryData.ExtraTree { Pos = new Vector2(22.4f, 6.2f), Style = 2 },
                new CampusSceneryData.ExtraTree { Pos = new Vector2(28.8f, 57.8f), Style = 2 },
                new CampusSceneryData.ExtraTree { Pos = new Vector2(28.8f, 17.2f), Style = 2 },

                // East Manor Wing flank cypresses (style = 2)
                new CampusSceneryData.ExtraTree { Pos = new Vector2(74.6f, 61.8f), Style = 2 },
                new CampusSceneryData.ExtraTree { Pos = new Vector2(74.6f, 19.6f), Style = 2 }
            };
        }

        private static Vector2[] BuildLamps()
        {
            return new Vector2[]
            {
                // North & South Manor Wing facades
                new Vector2(40.0f, 56.8f), new Vector2(63.95f, 56.8f),
                new Vector2(40.0f, 18.2f), new Vector2(63.95f, 18.2f),
                // North & South Gate approaches
                new Vector2(46.5f, 70.6f), new Vector2(57.45f, 70.6f),
                new Vector2(46.5f, 4.4f), new Vector2(57.45f, 4.4f),
                // West Cemetery & East Willow Woods trail gateways
                new Vector2(26.8f, 41.6f), new Vector2(26.8f, 33.5f),
                new Vector2(77.4f, 41.2f), new Vector2(77.4f, 33.9f)
            };
        }

        private static CampusSceneryData.PropPlacement[] BuildProps()
        {
            return new CampusSceneryData.PropPlacement[]
            {
                // -----------------------------------------------------------------
                // 1. BALLROOM CEREMONIAL CROSS: 12 ANIMATED GOLDEN CANDELABRAS
                //    4 around Altar (+-4.6, +-4.1), 4 along EW carpet, 4 at N/S stairs
                // -----------------------------------------------------------------
                Prop("candelabra", 47.375f, 41.6375f, true, 0.48f, false, true, 3, true, CandelabraGlow, 3.2f),
                Prop("candelabra", 56.575f, 41.6375f, true, 0.48f, false, true, 3, true, CandelabraGlow, 3.2f),
                Prop("candelabra", 47.375f, 33.4375f, true, 0.48f, false, true, 3, true, CandelabraGlow, 3.2f),
                Prop("candelabra", 56.575f, 33.4375f, true, 0.48f, false, true, 3, true, CandelabraGlow, 3.2f),
                Prop("candelabra", 38.20f, 41.20f, true, 0.48f, false, true, 3, true, CandelabraGlow, 2.9f),
                Prop("candelabra", 38.20f, 33.90f, true, 0.48f, false, true, 3, true, CandelabraGlow, 2.9f),
                Prop("candelabra", 65.75f, 41.20f, true, 0.48f, false, true, 3, true, CandelabraGlow, 2.9f),
                Prop("candelabra", 65.75f, 33.90f, true, 0.48f, false, true, 3, true, CandelabraGlow, 2.9f),
                Prop("candelabra", 47.375f, 48.20f, true, 0.48f, false, true, 3, true, CandelabraGlow, 2.9f),
                Prop("candelabra", 56.575f, 48.20f, true, 0.48f, false, true, 3, true, CandelabraGlow, 2.9f),
                Prop("candelabra", 47.375f, 26.85f, true, 0.48f, false, true, 3, true, CandelabraGlow, 2.9f),
                Prop("candelabra", 56.575f, 26.85f, true, 0.48f, false, true, 3, true, CandelabraGlow, 2.9f),

                // -----------------------------------------------------------------
                // 2. BALLROOM EDGES: 6 BROKEN COLUMNS & 4 WARM-LIT BANQUET TABLES
                // -----------------------------------------------------------------
                Prop("broken_column", 37.20f, 48.40f, true, 0.58f),
                Prop("broken_column", 66.75f, 48.40f, true, 0.58f),
                Prop("broken_column", 37.20f, 26.65f, true, 0.58f),
                Prop("broken_column", 66.75f, 26.65f, true, 0.58f),
                Prop("broken_column", 33.60f, 44.40f, true, 0.58f),
                Prop("broken_column", 70.35f, 30.65f, true, 0.58f),

                Prop("banquet_table", 41.80f, 48.00f, true, 1.10f, false, false, 1, true, TableCandleGlow, 2.3f),
                Prop("banquet_table", 62.15f, 48.00f, true, 1.10f, false, false, 1, true, TableCandleGlow, 2.3f),
                Prop("banquet_table", 41.80f, 27.05f, true, 1.10f, false, false, 1, true, TableCandleGlow, 2.3f),
                Prop("banquet_table", 62.15f, 27.05f, true, 1.10f, false, false, 1, true, TableCandleGlow, 2.3f),

                // -----------------------------------------------------------------
                // 3. BALLROOM STORYTELLING FLOOR DECALS (NON-BLOCKING)
                // -----------------------------------------------------------------
                Prop("ball_mask_decal", 46.20f, 36.10f, false, 0f, true),
                Prop("ball_mask_decal", 58.20f, 39.20f, false, 0f, true),
                Prop("ball_mask_decal", 41.80f, 31.00f, false, 0f, true),
                Prop("ball_mask_decal", 62.10f, 43.40f, false, 0f, true),
                Prop("ball_mask_decal", 49.40f, 44.80f, false, 0f, true),
                Prop("ball_mask_decal", 55.40f, 29.80f, false, 0f, true),

                Prop("fallen_mirror", 35.80f, 43.60f, false, 0f, true),
                Prop("fallen_mirror", 68.20f, 31.80f, false, 0f, true),
                Prop("fallen_mirror", 44.80f, 45.20f, false, 0f, true),
                Prop("fallen_mirror", 59.20f, 29.80f, false, 0f, true),

                Prop("ground_petals", 51.975f, 44.60f, false, 0f, true),
                Prop("ground_petals", 51.975f, 31.20f, false, 0f, true),
                Prop("ground_petals", 44.60f, 37.90f, false, 0f, true),
                Prop("ground_petals", 59.40f, 37.20f, false, 0f, true),
                Prop("ground_petals", 35.60f, 37.40f, false, 0f, true),
                Prop("ground_petals", 68.40f, 37.60f, false, 0f, true),
                Prop("ground_petals", 51.975f, 53.80f, false, 0f, true),
                Prop("ground_petals", 51.975f, 21.20f, false, 0f, true),

                // -----------------------------------------------------------------
                // 4. WEST ARISTOCRATIC CEMETERY: ANGELS, BRAZIERS, 14 TOMBSTONES, PUDDLES
                // -----------------------------------------------------------------
                Prop("angel_statue", 15.80f, 53.60f, true, 0.65f),
                Prop("angel_statue", 15.80f, 21.40f, true, 0.65f),
                Prop("brazier", 8.20f, 49.40f, true, 0.55f, false, true, 3, true, CryptBrazierGlow, 3.2f),
                Prop("brazier", 8.20f, 25.60f, true, 0.55f, false, true, 3, true, CryptBrazierGlow, 3.2f),
                Prop("brazier", 22.40f, 41.60f, true, 0.55f, false, true, 3, true, BrazierGlow, 3.0f),
                Prop("brazier", 22.40f, 33.50f, true, 0.55f, false, true, 3, true, BrazierGlow, 3.0f),

                // 14 Tombstones in 6 natural aristocratic family clusters (aisles >= 5.0u)
                Prop("tombstone", 9.60f, 65.00f, true, 0.45f),
                Prop("tombstone", 12.60f, 65.60f, true, 0.45f),
                Prop("tombstone", 15.60f, 64.80f, true, 0.45f),
                Prop("tombstone", 8.40f, 43.40f, true, 0.45f),
                Prop("tombstone", 11.80f, 44.20f, true, 0.45f),
                Prop("tombstone", 24.40f, 48.80f, true, 0.45f),
                Prop("tombstone", 24.40f, 51.80f, true, 0.45f),
                Prop("tombstone", 8.40f, 31.60f, true, 0.45f),
                Prop("tombstone", 11.80f, 30.80f, true, 0.45f),
                Prop("tombstone", 24.40f, 26.20f, true, 0.45f),
                Prop("tombstone", 24.40f, 23.20f, true, 0.45f),
                Prop("tombstone", 9.60f, 10.00f, true, 0.45f),
                Prop("tombstone", 12.60f, 9.40f, true, 0.45f),
                Prop("tombstone", 15.60f, 10.20f, true, 0.45f),

                Prop("ground_puddle", 19.80f, 49.40f, false, 0f, true),
                Prop("ground_puddle", 19.80f, 25.60f, false, 0f, true),
                Prop("ground_puddle", 15.20f, 37.54f, false, 0f, true),
                Prop("ground_puddle", 11.60f, 49.20f, false, 0f, true),
                Prop("ground_puddle", 11.60f, 25.80f, false, 0f, true),

                // -----------------------------------------------------------------
                // 5. EAST DARK WILLOW WOODS: BOULDERS, GLOW MUSHROOM RINGS, LILIES, FERNS
                // -----------------------------------------------------------------
                Prop("boulder", 85.40f, 43.00f, true, 0.72f),
                Prop("boulder", 93.40f, 43.00f, true, 0.72f),
                Prop("boulder", 86.40f, 31.80f, true, 0.72f),
                Prop("boulder", 93.60f, 31.80f, true, 0.72f),
                Prop("boulder", 82.40f, 58.60f, true, 0.72f),
                Prop("boulder", 93.20f, 57.60f, true, 0.72f),
                Prop("boulder", 81.20f, 22.00f, true, 0.72f),

                // 4 cyan-glowing mushroom circles creating dreamy blue moonlight pools
                Prop("glow_mushroom", 79.40f, 49.80f, false, 0f, false, false, 1, true, MushroomGlow, 2.4f),
                Prop("glow_mushroom", 81.00f, 48.60f, false, 0f, false, false, 1, true, MushroomSoftGlow, 2.0f),
                Prop("glow_mushroom", 80.40f, 51.00f, false, 0f, false, false, 1, true, MushroomSoftGlow, 1.9f),

                Prop("glow_mushroom", 92.60f, 53.20f, false, 0f, false, false, 1, true, MushroomGlow, 2.4f),
                Prop("glow_mushroom", 94.20f, 54.40f, false, 0f, false, false, 1, true, MushroomSoftGlow, 2.0f),
                Prop("glow_mushroom", 94.40f, 52.00f, false, 0f, false, false, 1, true, MushroomSoftGlow, 1.9f),

                Prop("glow_mushroom", 79.60f, 30.80f, false, 0f, false, false, 1, true, MushroomGlow, 2.4f),
                Prop("glow_mushroom", 81.40f, 29.60f, false, 0f, false, false, 1, true, MushroomSoftGlow, 2.0f),
                Prop("glow_mushroom", 82.40f, 31.20f, false, 0f, false, false, 1, true, MushroomSoftGlow, 1.9f),

                Prop("glow_mushroom", 91.80f, 24.40f, false, 0f, false, false, 1, true, MushroomGlow, 2.4f),
                Prop("glow_mushroom", 93.40f, 23.20f, false, 0f, false, false, 1, true, MushroomSoftGlow, 2.0f),
                Prop("glow_mushroom", 81.40f, 11.40f, false, 0f, false, false, 1, true, MushroomGlow, 2.2f),

                // Floating lily pad blossoms across SE shallow marsh & moonlit ponds
                Prop("lily_pad", 83.80f, 17.80f, false, 0f, true),
                Prop("lily_pad", 86.40f, 16.40f, false, 0f, true),
                Prop("lily_pad", 89.20f, 17.60f, false, 0f, true),
                Prop("lily_pad", 84.60f, 14.60f, false, 0f, true),
                Prop("lily_pad", 88.00f, 14.20f, false, 0f, true),
                Prop("lily_pad", 90.80f, 15.60f, false, 0f, true),
                Prop("lily_pad", 91.80f, 38.60f, false, 0f, true),
                Prop("lily_pad", 89.40f, 35.60f, false, 0f, true),
                Prop("lily_pad", 88.20f, 56.60f, false, 0f, true),

                // Swaying woodland ferns framing forest banks & glades
                Prop("bush_0", 75.80f, 48.80f, false, 0f, false, false, 1, false, null, 0f, true),
                Prop("bush_0", 75.80f, 26.20f, false, 0f, false, false, 1, false, null, 0f, true),
                Prop("bush_0", 83.60f, 64.20f, false, 0f, false, false, 1, false, null, 0f, true),
                Prop("bush_0", 95.40f, 63.20f, false, 0f, false, false, 1, false, null, 0f, true),
                Prop("bush_0", 97.40f, 48.60f, false, 0f, false, false, 1, false, null, 0f, true),
                Prop("bush_0", 97.60f, 33.20f, false, 0f, false, false, 1, false, null, 0f, true),
                Prop("bush_0", 94.80f, 18.20f, false, 0f, false, false, 1, false, null, 0f, true),
                Prop("bush_0", 79.60f, 16.60f, false, 0f, false, false, 1, false, null, 0f, true),
                Prop("bush_0", 88.40f, 9.60f, false, 0f, false, false, 1, false, null, 0f, true),
                Prop("bush_0", 95.60f, 9.20f, false, 0f, false, false, 1, false, null, 0f, true),

                Prop("ground_puddle", 76.20f, 36.80f, false, 0f, true),
                Prop("ground_puddle", 84.40f, 47.40f, false, 0f, true),
                Prop("ground_puddle", 82.80f, 26.20f, false, 0f, true),

                // -----------------------------------------------------------------
                // 6. PERIMETER FENCE PILLARS & GRAND MANOR GATES (NON-BLOCKING)
                // -----------------------------------------------------------------
                Prop("fence_pillar", 18.00f, WorldConfig.WorldH - 1.20f, false, 0f, false, false, 1, true, OrbGlow, 2.2f),
                Prop("fence_pillar", 36.00f, WorldConfig.WorldH - 1.20f, false, 0f, false, false, 1, true, OrbGlow, 2.2f),
                Prop("fence_pillar", 67.95f, WorldConfig.WorldH - 1.20f, false, 0f, false, false, 1, true, OrbGlow, 2.2f),
                Prop("fence_pillar", 86.00f, WorldConfig.WorldH - 1.20f, false, 0f, false, false, 1, true, OrbGlow, 2.2f),
                Prop("fence_pillar", 18.00f, 1.20f, false, 0f, false, false, 1, true, OrbGlow, 2.2f),
                Prop("fence_pillar", 36.00f, 1.20f, false, 0f, false, false, 1, true, OrbGlow, 2.2f),
                Prop("fence_pillar", 67.95f, 1.20f, false, 0f, false, false, 1, true, OrbGlow, 2.2f),
                Prop("fence_pillar", 86.00f, 1.20f, false, 0f, false, false, 1, true, OrbGlow, 2.2f),
                Prop("campus_gate", WorldConfig.AltarPos.x, WorldConfig.WorldH - 1.60f, false, 0f, false, false, 1, true, GateGlow, 4.4f),
                Prop("campus_gate", WorldConfig.AltarPos.x, 1.60f, false, 0f, false, false, 1, true, GateGlow, 4.4f)
            };
        }

        private static Vector2[] BuildBloodSpots()
        {
            return new Vector2[]
            {
                new Vector2(48.20f, 41.00f),
                new Vector2(55.80f, 40.40f),
                new Vector2(48.90f, 33.80f),
                new Vector2(55.40f, 34.20f),
                new Vector2(42.50f, 37.54f),
                new Vector2(61.50f, 37.54f),
                new Vector2(51.975f, 46.20f),
                new Vector2(19.80f, 37.54f),
                new Vector2(14.80f, 50.80f),
                new Vector2(14.80f, 24.40f)
            };
        }

        private static MapZoneLabel[] BuildZones()
        {
            return new MapZoneLabel[]
            {
                new MapZoneLabel { Bounds = new Rect(30.5f, 23.0f, 43.0f, 29.0f), NameFr = "SALLE DE BAL", NameEn = "GRAND BALLROOM", NameEs = "SALON DE BAILE" },
                new MapZoneLabel { Bounds = new Rect(30.5f, 52.0f, 43.0f, 23.1f), NameFr = "GALERIE DES PORTRAITS", NameEn = "PORTRAIT GALLERY", NameEs = "GALERIA DE RETRATOS" },
                new MapZoneLabel { Bounds = new Rect(30.5f, 0.0f, 43.0f, 23.0f), NameFr = "GRANDE ORANGERIE", NameEn = "GRAND ORANGERY", NameEs = "GRAN INVERNADERO" },
                new MapZoneLabel { Bounds = new Rect(0.0f, 0.0f, 30.5f, 75.1f), NameFr = "CIMETIERE ARISTOCRATIQUE", NameEn = "ARISTOCRATIC CEMETERY", NameEs = "CEMENTERIO ARISTOCRATICO" },
                new MapZoneLabel { Bounds = new Rect(73.5f, 0.0f, 30.5f, 75.1f), NameFr = "BOIS DES SAULES", NameEn = "WILLOW WOODS", NameEs = "BOSQUE DE SAUCES" }
            };
        }
    }
}
