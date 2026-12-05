using System;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Map Variant 2: "Les Ruelles de la Lune Rouge" (id: "alleys").
    /// Rain-slick nocturnal Victorian university quarter with asymmetric city blocks,
    /// kerbed sidewalks, three ornate paved squares, cafe terraces, parked carriages,
    /// gaslit avenues, and fast loopable back-alleys.
    /// </summary>
    internal static class AlleysMapVariant
    {
        private static MapVariantDefinition _cached;

        private static readonly Color BrazierGlow = new Color(1.00f, 0.38f, 0.18f, 0.56f);
        private static readonly Color DoubleLampGlow = new Color(1.00f, 0.72f, 0.30f, 0.46f);
        private static readonly Color FountainGlow = new Color(0.68f, 0.86f, 1.00f, 0.34f);
        private static readonly Color CarriageGlow = new Color(1.00f, 0.74f, 0.36f, 0.32f);
        private static readonly Color KioskGlow = new Color(1.00f, 0.78f, 0.44f, 0.32f);
        private static readonly Color CandleGlow = new Color(1.00f, 0.76f, 0.34f, 0.38f);
        private static readonly Color PillarGlow = new Color(1.00f, 0.66f, 0.28f, 0.34f);
        private static readonly Color GateGlow = new Color(1.00f, 0.74f, 0.34f, 0.46f);

        private static Color Hex(string hex) { return CatalogColors.Hex(hex); }

        public static MapVariantDefinition Get()
        {
            if (_cached != null) return _cached;

            _cached = new MapVariantDefinition
            {
                Id = "alleys",
                NgPlusScenario = NgPlusScenarioKind.HunterSpikes,
                NgPlusBadgeFr = "NEW GAME+ II",
                NgPlusBadgeEn = "NEW GAME+ II",
                NgPlusBadgeEs = "NEW GAME+ II",
                NgPlusFeatureFr = "Defi unique : Piques en bois jaillissant du sol a esquiver (Bat Dash = Esquive Parfaite).",
                NgPlusFeatureEn = "Unique challenge: Floor Wooden Spikes bursting from the ground to dodge (Bat Dash = Perfect Dodge).",
                NgPlusFeatureEs = "Reto unico: Picos de madera que salen del piso y debes esquivar (Bat Dash = Esquive Perfecto).",
                DisplayNameFr = "Les Ruelles de la Lune Rouge",
                DisplayNameEn = "Red Moon Alleys",
                DisplayNameEs = "Callejones de la Luna Roja",
                TaglineFr = "Un quartier universitaire victorien sous la pluie, entre terrasses dorees et ruelles sombres.",
                TaglineEn = "A rain-slick Victorian university quarter of golden terraces and dark back-alleys.",
                TaglineEs = "Un barrio universitario victoriano bajo la lluvia, entre terrazas doradas y callejones oscuros.",
                VibeTagsFr = "Asymetrique  |  Ruelles & Terrasses  |  Urbain",
                VibeTagsEn = "Asymmetrical  |  Alleys & Terraces  |  Urban",
                VibeTagsEs = "Asimetrico  |  Callejones y Terrazas  |  Urbano",

                AccentColor = Hex("#fb923c"),
                CameraBgColor = Hex("#080712"),
                BaseGroundKind = "wet_cobble",
                BaseGroundTint = new Color(0.92f, 0.94f, 1.00f, 1f),
                FenceTint = new Color(0.76f, 0.72f, 0.86f, 1f),
                LampGlowColor = new Color(1.00f, 0.70f, 0.30f, 0.42f),
                AltarGlowColor = new Color(0.98f, 0.16f, 0.34f, 0.48f),

                UseClassicCrossLayout = false,
                ShowPerimeterFence = true,
                EnableTrees = false,
                NorthSouthGateGap = 6.2f,

                AltarPos = WorldConfig.AltarPos,
                PlayerStartPos = WorldConfig.PlayerStartPos,
                DefaultZoneFr = "PLACE DU CARREFOUR",
                DefaultZoneEn = "CROSSROADS SQUARE",
                DefaultZoneEs = "PLAZA DEL CRUCE",

                Surfaces = BuildSurfaces(),
                Buildings = BuildBuildings(),
                RectObstacles = BuildRectObstacles(),
                Trees = Array.Empty<CampusSceneryData.ExtraTree>(),
                Lamps = BuildLamps(),
                Props = BuildProps(),
                BloodSpots = BuildBloodSpots(),
                Zones = BuildZones()
            };

            return _cached;
        }

        private static MapSurfaceRect[] BuildSurfaces()
        {
            Color sidewalkTint = new Color(0.86f, 0.86f, 0.93f, 1f);
            Color warmWalkTint = new Color(0.94f, 0.86f, 0.83f, 1f);
            Color coolWalkTint = new Color(0.82f, 0.86f, 0.96f, 1f);
            Color crossPlazaTint = new Color(0.95f, 0.83f, 0.87f, 1f);
            Color crossCompassTint = new Color(0.98f, 0.88f, 0.84f, 1f);
            Color crossInnerTint = new Color(1.00f, 0.88f, 0.90f, 1f);
            Color cafePlazaTint = new Color(1.00f, 0.89f, 0.78f, 1f);
            Color cafeInnerTint = new Color(1.00f, 0.93f, 0.84f, 1f);
            Color clockPlazaTint = new Color(0.84f, 0.89f, 0.99f, 1f);
            Color clockInnerTint = new Color(0.92f, 0.94f, 1.00f, 1f);
            Color kerbTint = new Color(0.84f, 0.82f, 0.90f, 1f);
            Color warmKerbTint = new Color(0.92f, 0.84f, 0.82f, 1f);

            float cx = WorldConfig.AltarPos.x; // 51.975
            float cy = WorldConfig.AltarPos.y; // 37.5375
            const float plazaW = 22.4f;
            const float plazaH = 18.6f;
            const float gapV = 7.0f;
            const float gapH = 6.2f;
            float kerbW = (plazaW - gapV) * 0.5f; // 7.7
            float kerbH = (plazaH - gapH) * 0.5f; // 6.2
            float pL = cx - plazaW * 0.5f; // 40.775
            float pR = cx + plazaW * 0.5f; // 63.175
            float pT = cy + plazaH * 0.5f; // 46.8375
            float pB = cy - plazaH * 0.5f; // 28.2375

            return new MapSurfaceRect[]
            {
                // Raised Victorian sidewalks wrapping every building block (+2.1u apron)
                MakeSurface("Sidewalk_Bookshop",      16.75f, 62.75f, 21.7f, 13.7f, "sidewalk", sidewalkTint, -9992),
                MakeSurface("Sidewalk_Ballroom",      66.50f, 62.75f, 22.2f, 13.7f, "sidewalk", warmWalkTint, -9992),
                MakeSurface("Sidewalk_Printshop",     89.75f, 61.75f, 16.7f, 14.7f, "sidewalk", coolWalkTint, -9992),
                MakeSurface("Sidewalk_MistCafe",      14.75f, 44.00f, 18.7f, 13.2f, "sidewalk", warmWalkTint, -9992),
                MakeSurface("Sidewalk_Residence",     83.75f, 36.25f, 19.7f, 13.7f, "sidewalk", coolWalkTint, -9992),
                MakeSurface("Sidewalk_Dorms",         20.00f, 14.75f, 23.2f, 13.7f, "sidewalk", sidewalkTint, -9992),
                MakeSurface("Sidewalk_Clocktower",    88.25f, 13.75f, 19.7f, 14.7f, "sidewalk", coolWalkTint, -9992),

                // Promenade & terrace sidewalk islands
                MakeSurface("Sidewalk_NwPromenade",   38.50f, 62.20f, 11.6f, 10.2f, "sidewalk", warmWalkTint, -9992),
                MakeSurface("Sidewalk_BallroomPatio", 65.00f, 53.35f, 15.0f,  5.1f, "sidewalk", warmWalkTint, -9992),
                MakeSurface("Sidewalk_DormsCourt",    39.25f, 15.20f, 10.4f,  5.6f, "sidewalk", sidewalkTint, -9992),

                // Square 1: Layered Central Crossroads Square with inner cobblestone compass & sanctuary inlay
                MakeSurface("Plaza_Crossroads",       cx, cy, plazaW, plazaH, "plaza",  crossPlazaTint,   -9990),
                MakeSurface("Plaza_Cross_CompassH",   cx, cy,  17.6f,   4.4f, "cobble", crossCompassTint, -9989),
                MakeSurface("Plaza_Cross_CompassV",   cx, cy,   4.8f,  14.4f, "cobble", crossCompassTint, -9989),
                MakeSurface("Plaza_Cross_Inner",      cx, cy,  11.6f,  10.6f, "plaza",  crossInnerTint,   -9988),

                // Square 2: Warm Lit West Cafe Terrace Square (joins Sidewalk_MistCafe at x = 24.10)
                MakeSurface("Plaza_CafeTerrace",      29.80f, 42.20f, 11.4f, 13.8f, "plaza",    cafePlazaTint, -9990),
                MakeSurface("Plaza_CafeInner",        29.60f, 42.20f,  8.4f,  9.2f, "sidewalk", cafeInnerTint, -9989),

                // Square 3: Grand East Clocktower Parvis (joins Sidewalk_Clocktower at x = 78.40)
                MakeSurface("Plaza_ClockParvis",      71.80f, 18.80f, 13.2f, 13.4f, "plaza",  clockPlazaTint, -9990),
                MakeSurface("Plaza_ClockMedallion",   71.80f, 18.80f,  7.4f,  7.4f, "cobble", clockInnerTint, -9989),

                // Stone kerbs framing Central Crossroads Square corners (wide boulevard mouths)
                MakeSurface("Kerb_Cross_NL", pL + kerbW * 0.5f, pT, kerbW, 0.50f, "kerb_h", kerbTint, -9986),
                MakeSurface("Kerb_Cross_NR", pR - kerbW * 0.5f, pT, kerbW, 0.50f, "kerb_h", kerbTint, -9986),
                MakeSurface("Kerb_Cross_SL", pL + kerbW * 0.5f, pB, kerbW, 0.50f, "kerb_h", kerbTint, -9986),
                MakeSurface("Kerb_Cross_SR", pR - kerbW * 0.5f, pB, kerbW, 0.50f, "kerb_h", kerbTint, -9986),
                MakeSurface("Kerb_Cross_WT", pL, pT - kerbH * 0.5f, 0.50f, kerbH, "kerb_v", kerbTint, -9986),
                MakeSurface("Kerb_Cross_WB", pL, pB + kerbH * 0.5f, 0.50f, kerbH, "kerb_v", kerbTint, -9986),
                MakeSurface("Kerb_Cross_ET", pR, pT - kerbH * 0.5f, 0.50f, kerbH, "kerb_v", kerbTint, -9986),
                MakeSurface("Kerb_Cross_EB", pR, pB + kerbH * 0.5f, 0.50f, kerbH, "kerb_v", kerbTint, -9986),

                // Kerbs framing West Cafe Terrace Square (open east mouth facing Crossroads)
                MakeSurface("Kerb_Cafe_N",   29.80f, 49.10f, 11.4f, 0.45f, "kerb_h", warmKerbTint, -9986),
                MakeSurface("Kerb_Cafe_S",   29.80f, 35.30f, 11.4f, 0.45f, "kerb_h", warmKerbTint, -9986),
                MakeSurface("Kerb_Cafe_ET",  35.50f, 47.45f, 0.45f,  3.3f, "kerb_v", warmKerbTint, -9986),
                MakeSurface("Kerb_Cafe_EB",  35.50f, 36.95f, 0.45f,  3.3f, "kerb_v", warmKerbTint, -9986),

                // Kerbs framing East Clocktower Parvis (open west & north/south promenades)
                MakeSurface("Kerb_Clock_N",  71.80f, 25.50f, 13.2f, 0.45f, "kerb_h", kerbTint, -9986),
                MakeSurface("Kerb_Clock_S",  71.80f, 12.10f, 13.2f, 0.45f, "kerb_h", kerbTint, -9986),

                // Street-facing stone curbs along building blocks & major intersections
                MakeSurface("Kerb_Bookshop_S",   16.75f, 55.90f, 21.7f, 0.42f, "kerb_h", kerbTint,     -9987),
                MakeSurface("Kerb_Bookshop_E",   27.60f, 62.75f, 0.42f, 13.7f, "kerb_v", kerbTint,     -9987),
                MakeSurface("Kerb_NwProm_S",     38.50f, 57.10f, 11.6f, 0.42f, "kerb_h", warmKerbTint, -9987),
                MakeSurface("Kerb_NwProm_E",     44.30f, 62.20f, 0.42f, 10.2f, "kerb_v", warmKerbTint, -9987),
                MakeSurface("Kerb_Ballroom_W",   55.40f, 62.75f, 0.42f, 13.7f, "kerb_v", warmKerbTint, -9987),
                MakeSurface("Kerb_BallPatio_S",  65.00f, 50.80f, 15.0f, 0.42f, "kerb_h", warmKerbTint, -9987),
                MakeSurface("Kerb_Printshop_W",  81.40f, 61.75f, 0.42f, 14.7f, "kerb_v", kerbTint,     -9987),
                MakeSurface("Kerb_Printshop_S",  89.75f, 54.40f, 16.7f, 0.42f, "kerb_h", kerbTint,     -9987),
                MakeSurface("Kerb_MistCafe_N",   14.75f, 50.60f, 18.7f, 0.42f, "kerb_h", warmKerbTint, -9987),
                MakeSurface("Kerb_MistCafe_S",   14.75f, 37.40f, 18.7f, 0.42f, "kerb_h", warmKerbTint, -9987),
                MakeSurface("Kerb_Residence_N",  83.75f, 43.10f, 19.7f, 0.42f, "kerb_h", kerbTint,     -9987),
                MakeSurface("Kerb_Residence_W",  73.90f, 36.25f, 0.42f, 13.7f, "kerb_v", kerbTint,     -9987),
                MakeSurface("Kerb_Residence_S",  83.75f, 29.40f, 19.7f, 0.42f, "kerb_h", kerbTint,     -9987),
                MakeSurface("Kerb_Dorms_N",      20.00f, 21.60f, 23.2f, 0.42f, "kerb_h", kerbTint,     -9987),
                MakeSurface("Kerb_Dorms_E",      31.60f, 14.75f, 0.42f, 13.7f, "kerb_v", kerbTint,     -9987),
                MakeSurface("Kerb_DormsCourt_N", 39.25f, 18.00f, 10.4f, 0.42f, "kerb_h", kerbTint,     -9987),
                MakeSurface("Kerb_Clocktower_N", 88.25f, 21.10f, 19.7f, 0.42f, "kerb_h", kerbTint,     -9987)
            };
        }

        private static BuildingData[] BuildBuildings()
        {
            return new BuildingData[]
            {
                // NW: Corner Bookshop (x: 8.0..25.5, y: 58.0..67.5)
                MakeBuilding("bookshop", "LIBRAIRIE D'ANGLE", new Rect(8.0f, 58.0f, 17.5f, 9.5f), "#4a152b", "#70283c", "#f59e0b", "#fcd34d"),
                // N-Center-East: Ballroom Club (x: 57.5..75.5, y: 58.0..67.5)
                MakeBuilding("ballroom_club", "CLUB DE BAL", new Rect(57.5f, 58.0f, 18.0f, 9.5f), "#6b1433", "#5c2440", "#fda4af", "#fde68a"),
                // Far NE: Nocturnal Printshop (x: 83.5..96.0, y: 56.5..67.0)
                MakeBuilding("printshop", "IMPRIMERIE NOCTURNE", new Rect(83.5f, 56.5f, 12.5f, 10.5f), "#153a47", "#353947", "#94a3b8", "#fef08a"),
                // Mid-West: Misty Cafe (x: 7.5..22.0, y: 39.5..48.5)
                MakeBuilding("mist_cafe", "CAFE DES BRUMES", new Rect(7.5f, 39.5f, 14.5f, 9.0f), "#781a2e", "#7a3742", "#fb923c", "#fdba74"),
                // Mid-East: Student Residence, staggered vertically from Cafe (x: 76.0..91.5, y: 31.5..41.0)
                MakeBuilding("residence", "RESIDENCE ETUDIANTE", new Rect(76.0f, 31.5f, 15.5f, 9.5f), "#242459", "#3b3f5e", "#c4b5fd", "#fef3c7"),
                // SW: Victorian Dorms (x: 10.5..29.5, y: 10.0..19.5)
                MakeBuilding("victorian_dorms", "DORTOIRS VICTORIENS", new Rect(10.5f, 10.0f, 19.0f, 9.5f), "#731622", "#872a30", "#fed7aa", "#fde047"),
                // SE: Clocktower (x: 80.5..96.0, y: 8.5..19.0)
                MakeBuilding("clocktower", "TOUR DE L'HORLOGE", new Rect(80.5f, 8.5f, 15.5f, 10.5f), "#162840", "#2d394d", "#fbbf24", "#fef08a")
            };
        }

        private static MapObstacleRect[] BuildRectObstacles()
        {
            Color brickWall = Hex("#6b2b38");
            Color brickAccent = Hex("#451b26");
            Color ironTrim = Hex("#d97706");
            Color stoneWall = Hex("#3f445c");
            Color stoneAccent = Hex("#282c3d");
            Color stoneTrim = Hex("#cbd5e1");
            Color minimapBrick = new Color(0.45f, 0.20f, 0.26f, 1f);
            Color minimapStone = new Color(0.30f, 0.33f, 0.44f, 1f);

            return new MapObstacleRect[]
            {
                // Low brick-and-iron dividers framing the West Cafe Terrace Square (5.2u open promenade by facade)
                MakeObstacle("cafe_terrace_n", "Terrasse Nord", new Rect(27.2f, 47.0f, 5.4f, 1.2f), "patio_wall", brickWall, brickAccent, ironTrim, minimapBrick),
                MakeObstacle("cafe_terrace_s", "Terrasse Sud", new Rect(27.2f, 36.0f, 5.4f, 1.2f), "patio_wall", brickWall, brickAccent, ironTrim, minimapBrick),
                // NW Bookshop promenade planter wall
                MakeObstacle("bookshop_planter", "Jardiniere Nord", new Rect(35.5f, 60.4f, 6.0f, 1.2f), "patio_wall", brickWall, brickAccent, ironTrim, minimapBrick),
                // Club de Bal south terrace low balustrade (6.2u deep VIP patio)
                MakeObstacle("ballroom_balustrade", "Balustrade Bal", new Rect(62.0f, 50.6f, 6.0f, 1.2f), "patio_wall", brickWall, brickAccent, ironTrim, minimapBrick),
                // East Clocktower Parvis west low stone parapet (5.15u clear to central fountain)
                MakeObstacle("parvis_wall_w", "Muret du Parvis", new Rect(64.4f, 16.0f, 1.2f, 5.6f), "stone_wall", stoneWall, stoneAccent, stoneTrim, minimapStone),
                // SW Dorms forecourt stone planter divider
                MakeObstacle("dorms_forecourt_wall", "Muret Dortoirs", new Rect(36.4f, 14.4f, 5.6f, 1.2f), "stone_wall", stoneWall, stoneAccent, stoneTrim, minimapStone)
            };
        }

        private static Vector2[] BuildLamps()
        {
            return new Vector2[]
            {
                // 4 corners of Central Crossroads Square
                new Vector2(41.8f, 45.8f),
                new Vector2(62.1f, 45.8f),
                new Vector2(41.8f, 29.2f),
                new Vector2(62.1f, 29.2f),
                // 8 Grand North & South Boulevard streetlamps (8.25u open central sightline)
                new Vector2(47.85f, 65.5f),
                new Vector2(56.10f, 65.5f),
                new Vector2(47.85f, 54.0f),
                new Vector2(56.10f, 54.0f),
                new Vector2(47.85f, 21.0f),
                new Vector2(56.10f, 21.0f),
                new Vector2(47.85f, 10.5f),
                new Vector2(56.10f, 10.5f),
                // 4 outer urban street & alley corner lamps
                new Vector2(26.8f, 56.6f),
                new Vector2(81.8f, 55.2f),
                new Vector2(12.2f, 21.0f),
                new Vector2(93.0f, 42.4f)
            };
        }

        private static CampusSceneryData.PropPlacement[] BuildProps()
        {
            float ax = WorldConfig.AltarPos.x; // 51.975
            float ay = WorldConfig.AltarPos.y; // 37.5375

            return new CampusSceneryData.PropPlacement[]
            {
                // 1. FOUR ANIMATED RITUAL BRAZIERS FRAMING THE CRIMSON ALTAR (+-4.4, +-4.0)
                MakeProp("brazier", ax - 4.4f, ay + 4.0f, true, 0.55f, false, true, 3, true, BrazierGlow, 3.2f),
                MakeProp("brazier", ax + 4.4f, ay + 4.0f, true, 0.55f, false, true, 3, true, BrazierGlow, 3.2f),
                MakeProp("brazier", ax - 4.4f, ay - 4.0f, true, 0.55f, false, true, 3, true, BrazierGlow, 3.2f),
                MakeProp("brazier", ax + 4.4f, ay - 4.0f, true, 0.55f, false, true, 3, true, BrazierGlow, 3.2f),

                // 2. GRAND ANIMATED FOUNTAIN ANCHORING EAST CLOCKTOWER PARVIS
                MakeProp("fountain", 71.8f, 18.8f, true, 1.05f, false, true, 3, true, FountainGlow, 3.4f),

                // 3. EIGHT VICTORIAN DOUBLE-GLOBE GASLAMPS AT PLAZA CORNERS & KEY INTERSECTIONS
                MakeProp("double_lamp", 34.8f, 46.2f, true, 0.45f, false, false, 1, true, DoubleLampGlow, 3.6f),
                MakeProp("double_lamp", 34.8f, 38.2f, true, 0.45f, false, false, 1, true, DoubleLampGlow, 3.6f),
                MakeProp("double_lamp", 67.0f, 24.4f, true, 0.45f, false, false, 1, true, DoubleLampGlow, 3.6f),
                MakeProp("double_lamp", 76.6f, 13.2f, true, 0.45f, false, false, 1, true, DoubleLampGlow, 3.6f),
                MakeProp("double_lamp", 32.2f, 57.6f, true, 0.45f, false, false, 1, true, DoubleLampGlow, 3.4f),
                MakeProp("double_lamp", 72.8f, 48.0f, true, 0.45f, false, false, 1, true, DoubleLampGlow, 3.4f),
                MakeProp("double_lamp", 32.2f, 22.8f, true, 0.45f, false, false, 1, true, DoubleLampGlow, 3.4f),
                MakeProp("double_lamp", 84.5f, 26.0f, true, 0.45f, false, false, 1, true, DoubleLampGlow, 3.4f),

                // 4. FIVE PARKED VINTAGE CARRIAGES ALONG AVENUE CURBS (never blocking intersections)
                MakeProp("vintage_carriage", 16.0f, 55.2f, true, 1.25f, false, false, 1, true, CarriageGlow, 2.5f),
                MakeProp("vintage_carriage", 43.2f, 67.6f, true, 1.25f, false, false, 1, true, CarriageGlow, 2.5f),
                MakeProp("vintage_carriage", 72.4f, 36.2f, true, 1.25f, false, false, 1, true, CarriageGlow, 2.5f),
                MakeProp("vintage_carriage", 19.5f, 23.6f, true, 1.25f, false, false, 1, true, CarriageGlow, 2.5f),
                MakeProp("vintage_carriage", 91.0f, 22.8f, true, 1.25f, false, false, 1, true, CarriageGlow, 2.5f),

                // 5. THREE MORRIS KIOSKS ANCHORING PROMENADES & PLAZA CORNERS (r = 0.95f)
                MakeProp("kiosk", 38.5f, 65.4f, true, 0.95f, false, false, 1, true, KioskGlow, 2.8f),
                MakeProp("kiosk", 35.2f, 29.4f, true, 0.95f, false, false, 1, true, KioskGlow, 2.8f),
                MakeProp("kiosk", 75.6f, 24.4f, true, 0.95f, false, false, 1, true, KioskGlow, 2.8f),

                // 6. THREE NOCTURNAL STREET CARTS ON WIDE AVENUES (r = 0.90f)
                MakeProp("street_cart", 43.2f, 54.4f, true, 0.90f, false, false, 1, true, CandleGlow, 2.3f),
                MakeProp("street_cart", 80.6f, 48.2f, true, 0.90f, false, false, 1, true, CandleGlow, 2.3f),
                MakeProp("street_cart", 43.0f, 20.6f, true, 0.90f, false, false, 1, true, CandleGlow, 2.3f),

                // 7. SEVEN CANDLELIT CAFE TABLES (4 on West Cafe Terrace + 3 on Club de Bal Patio)
                MakeProp("cafe_table", 27.5f, 44.0f, true, 0.52f, false, false, 1, true, CandleGlow, 2.1f),
                MakeProp("cafe_table", 31.4f, 44.0f, true, 0.52f, false, false, 1, true, CandleGlow, 2.1f),
                MakeProp("cafe_table", 27.5f, 40.0f, true, 0.52f, false, false, 1, true, CandleGlow, 2.1f),
                MakeProp("cafe_table", 31.4f, 40.0f, true, 0.52f, false, false, 1, true, CandleGlow, 2.1f),
                MakeProp("cafe_table", 61.4f, 54.4f, true, 0.52f, false, false, 1, true, CandleGlow, 2.1f),
                MakeProp("cafe_table", 65.0f, 54.4f, true, 0.52f, false, false, 1, true, CandleGlow, 2.1f),
                MakeProp("cafe_table", 68.6f, 54.4f, true, 0.52f, false, false, 1, true, CandleGlow, 2.1f),

                // 8. THREE QUARTER NOTICE BOARDS
                MakeProp("notice_board", 22.6f, 56.6f, true, 0.50f),
                MakeProp("notice_board", 89.5f, 55.0f, true, 0.50f),
                MakeProp("notice_board", 27.8f, 20.8f, true, 0.50f),

                // 9. TEN VICTORIAN STREET BENCHES (6 horizontal, 4 vertical)
                MakeProp("bench_h", 45.8f, 47.8f, true, 0.55f),
                MakeProp("bench_h", 58.1f, 47.8f, true, 0.55f),
                MakeProp("bench_h", 45.8f, 27.2f, true, 0.55f),
                MakeProp("bench_h", 58.1f, 27.2f, true, 0.55f),
                MakeProp("bench_h", 38.5f, 58.4f, true, 0.55f),
                MakeProp("bench_h", 39.2f, 17.2f, true, 0.55f),
                MakeProp("bench_h", 71.8f, 13.8f, true, 0.55f),
                MakeProp("bench_v", 47.85f, 59.8f, true, 0.50f),
                MakeProp("bench_v", 56.10f, 59.8f, true, 0.50f),
                MakeProp("bench_v", 67.4f, 18.8f, true, 0.50f),

                // 10. ORNAMENTAL FLOWERBED PLANTERS & BUSH_2 TOPIARIES (Club de Bal & Residence entrances)
                MakeProp("bush_2",    58.4f, 56.4f, true, 0.50f, false, false, 1, false, null, 2.4f, true),
                MakeProp("bush_2",    72.4f, 56.4f, true, 0.50f, false, false, 1, false, null, 2.4f, true),
                MakeProp("bush_2",    80.2f, 30.0f, true, 0.50f, false, false, 1, false, null, 2.4f, true),
                MakeProp("bush_2",    87.4f, 30.0f, true, 0.50f, false, false, 1, false, null, 2.4f, true),
                MakeProp("bush_2",    74.6f, 40.2f, true, 0.50f, false, false, 1, false, null, 2.4f, true),
                MakeProp("bush_2",    74.6f, 32.4f, true, 0.50f, false, false, 1, false, null, 2.4f, true),
                MakeProp("flowerbed", 58.4f, 52.8f, true, 0.55f),
                MakeProp("flowerbed", 71.8f, 52.8f, true, 0.55f),
                MakeProp("flowerbed", 10.2f, 56.6f, true, 0.55f),
                MakeProp("flowerbed", 15.2f, 20.8f, true, 0.55f),
                MakeProp("flowerbed", 82.6f, 20.4f, true, 0.55f),
                MakeProp("flowerbed", 93.4f, 20.4f, true, 0.55f),

                // 11. TEN STEAM GRATES (non-blocking ground decals along alleys & intersections)
                MakeProp("steam_grate", 38.00f, 37.50f, false, 0f, true),
                MakeProp("steam_grate", 66.00f, 37.50f, false, 0f, true),
                MakeProp("steam_grate", 51.98f, 51.80f, false, 0f, true),
                MakeProp("steam_grate", 51.98f, 22.80f, false, 0f, true),
                MakeProp("steam_grate", 25.20f, 52.40f, false, 0f, true),
                MakeProp("steam_grate", 79.50f, 61.80f, false, 0f, true),
                MakeProp("steam_grate", 95.00f, 36.20f, false, 0f, true),
                MakeProp("steam_grate",  4.60f, 44.00f, false, 0f, true),
                MakeProp("steam_grate", 73.80f, 27.60f, false, 0f, true),
                MakeProp("steam_grate", 29.80f, 26.20f, false, 0f, true),

                // 12. SIXTEEN RAIN-SLICK GLOWING PUDDLES (non-blocking decals near lamps & facades)
                MakeProp("ground_puddle", 44.60f, 42.60f, false, 0f, true),
                MakeProp("ground_puddle", 59.20f, 42.60f, false, 0f, true),
                MakeProp("ground_puddle", 45.00f, 32.80f, false, 0f, true),
                MakeProp("ground_puddle", 59.00f, 32.40f, false, 0f, true),
                MakeProp("ground_puddle", 24.80f, 43.20f, false, 0f, true),
                MakeProp("ground_puddle", 35.60f, 42.20f, false, 0f, true),
                MakeProp("ground_puddle", 51.80f, 60.50f, false, 0f, true),
                MakeProp("ground_puddle", 69.80f, 49.40f, false, 0f, true),
                MakeProp("ground_puddle", 19.20f, 51.40f, false, 0f, true),
                MakeProp("ground_puddle", 86.80f, 50.80f, false, 0f, true),
                MakeProp("ground_puddle", 14.20f, 32.40f, false, 0f, true),
                MakeProp("ground_puddle", 37.20f, 23.60f, false, 0f, true),
                MakeProp("ground_puddle", 68.80f, 30.80f, false, 0f, true),
                MakeProp("ground_puddle", 84.20f, 28.40f, false, 0f, true),
                MakeProp("ground_puddle", 74.60f, 17.60f, false, 0f, true),
                MakeProp("ground_puddle", 52.00f, 15.80f, false, 0f, true),

                // 13. EIGHT IRON LANTERN PILLARS & TWO GRAND BOULEVARD GATES (inside [3.2, 100.7] x [3.2, 71.8])
                MakeProp("fence_pillar", 18.0f, 71.5f, false, 0f, false, false, 1, true, PillarGlow, 2.2f),
                MakeProp("fence_pillar", 47.2f, 71.5f, false, 0f, false, false, 1, true, PillarGlow, 2.2f),
                MakeProp("fence_pillar", 56.8f, 71.5f, false, 0f, false, false, 1, true, PillarGlow, 2.2f),
                MakeProp("fence_pillar", 86.0f, 71.5f, false, 0f, false, false, 1, true, PillarGlow, 2.2f),
                MakeProp("fence_pillar", 20.0f,  3.5f, false, 0f, false, false, 1, true, PillarGlow, 2.2f),
                MakeProp("fence_pillar", 47.2f,  3.5f, false, 0f, false, false, 1, true, PillarGlow, 2.2f),
                MakeProp("fence_pillar", 56.8f,  3.5f, false, 0f, false, false, 1, true, PillarGlow, 2.2f),
                MakeProp("fence_pillar", 86.0f,  3.5f, false, 0f, false, false, 1, true, PillarGlow, 2.2f),
                MakeProp("campus_gate",  ax,    71.5f, false, 0f, false, false, 1, true, GateGlow,   4.5f),
                MakeProp("campus_gate",  ax,     3.5f, false, 0f, false, false, 1, true, GateGlow,   4.5f)
            };
        }

        private static Vector2[] BuildBloodSpots()
        {
            return new Vector2[]
            {
                new Vector2(48.20f, 40.80f),
                new Vector2(55.80f, 40.20f),
                new Vector2(48.60f, 34.20f),
                new Vector2(55.50f, 34.60f),
                new Vector2(52.00f, 44.20f),
                new Vector2(24.50f, 53.00f),
                new Vector2(79.50f, 62.00f),
                new Vector2(14.20f, 33.80f),
                new Vector2(71.50f, 22.80f),
                new Vector2(88.50f, 25.50f),
                new Vector2(36.00f, 44.50f),
                new Vector2(67.20f, 45.20f)
            };
        }

        private static MapZoneLabel[] BuildZones()
        {
            return new MapZoneLabel[]
            {
                new MapZoneLabel { Bounds = new Rect(0f, 52f, 44f, 24f),  NameFr = "LIBRAIRIE D'ANGLE",   NameEn = "CORNER BOOKSHOP", NameEs = "LIBRERIA DE LA ESQUINA" },
                new MapZoneLabel { Bounds = new Rect(56f, 52f, 48f, 24f), NameFr = "CLUB DE BAL",         NameEn = "BALLROOM CLUB",   NameEs = "CLUB DE BAILE" },
                new MapZoneLabel { Bounds = new Rect(0f, 26f, 38f, 26f),  NameFr = "CAFE DES BRUMES",     NameEn = "MISTY CAFE",      NameEs = "CAFE DE LAS BRUMAS" },
                new MapZoneLabel { Bounds = new Rect(66f, 26f, 38f, 26f), NameFr = "QUARTIER EST",        NameEn = "EASTERN QUARTER", NameEs = "BARRIO ESTE" },
                new MapZoneLabel { Bounds = new Rect(0f, 0f, 44f, 26f),   NameFr = "DORTOIRS VICTORIENS", NameEn = "VICTORIAN DORMS", NameEs = "DORMITORIOS VICTORIANOS" },
                new MapZoneLabel { Bounds = new Rect(58f, 0f, 46f, 26f),  NameFr = "TOUR DE L'HORLOGE",   NameEn = "CLOCKTOWER",      NameEs = "TORRE DEL RELOJ" }
            };
        }

        private static BuildingData MakeBuilding(
            string id, string displayName, Rect bounds, string roofHex, string wallHex, string trimHex, string windowHex)
        {
            return new BuildingData
            {
                Id = id,
                DisplayName = displayName,
                Bounds = bounds,
                RoofColor = Hex(roofHex),
                WallColor = Hex(wallHex),
                TrimColor = Hex(trimHex),
                WindowColor = Hex(windowHex)
            };
        }

        private static MapSurfaceRect MakeSurface(
            string name, float cx, float cy, float w, float h, string kind, Color tint, int sortingOrder)
        {
            return new MapSurfaceRect
            {
                Name = name,
                Center = new Vector2(cx, cy),
                Size = new Vector2(w, h),
                SurfaceKind = kind,
                Tint = tint,
                SortingOrder = sortingOrder
            };
        }

        private static MapObstacleRect MakeObstacle(
            string id, string displayName, Rect bounds, string visualKind,
            Color primary, Color accent, Color trim, Color minimapColor)
        {
            return new MapObstacleRect
            {
                Id = id,
                DisplayName = displayName,
                Bounds = bounds,
                VisualKind = visualKind,
                PrimaryColor = primary,
                AccentColor = accent,
                TrimColor = trim,
                BlocksMovement = true,
                DrawOnMinimap = true,
                MinimapColor = minimapColor
            };
        }

        private static CampusSceneryData.PropPlacement MakeProp(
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
    }
}
