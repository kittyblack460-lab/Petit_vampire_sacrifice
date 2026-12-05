using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Map Variant 1: "Le Cloitre des Roses Noires" (id: "cloister").
    /// Misty gothic rose-garden cloister &amp; ruined cathedral sanctuary featuring a two-tier
    /// stone sanctuary plaza, concentric moonlit gravel promenade with kerbed borders,
    /// 4 diagonal cobble causeways, 4 grounded corner pavilions, 4 glowing reflecting pools,
    /// 2 sunken lily-pad fountain gardens, and 8 open crimson rose-hedge corridors.
    /// </summary>
    internal static class CloisterMapVariant
    {
        private static MapVariantDefinition _cached;

        private static Color Hex(string hex) { return CatalogColors.Hex(hex); }

        // Atmospheric lighting palette: crimson ritual fire, warm amber lanterns, cool moonlit water
        private static readonly Color BrazierGlow = new Color(1.00f, 0.22f, 0.34f, 0.54f);
        private static readonly Color FountainGlow = new Color(0.38f, 0.88f, 1.00f, 0.42f);
        private static readonly Color PondMoonGlow = new Color(0.34f, 0.78f, 0.98f, 0.30f);
        private static readonly Color LanternGlow = new Color(1.00f, 0.78f, 0.38f, 0.44f);
        private static readonly Color AngelGlow = new Color(0.70f, 0.86f, 1.00f, 0.28f);
        private static readonly Color PillarGlow = new Color(0.28f, 0.88f, 0.68f, 0.32f);
        private static readonly Color GateGlow = new Color(0.98f, 0.82f, 0.46f, 0.44f);

        private static readonly Color StonePrimary = Hex("#4b5563");
        private static readonly Color StoneMoss = Hex("#2d6a4f");
        private static readonly Color StoneTrim = Hex("#94a3b8");
        private static readonly Color StoneMinimap = Hex("#475569");

        private static readonly Color PondWater = Hex("#153a4f");
        private static readonly Color PondLily = Hex("#2d7a5b");
        private static readonly Color PondRim = Hex("#64748b");
        private static readonly Color PondMinimap = Hex("#1d4e66");

        private static readonly Color HedgeFoliage = Hex("#164234");
        private static readonly Color HedgeRose = Hex("#e11d48");
        private static readonly Color HedgeTrim = Hex("#2d6a4f");
        private static readonly Color HedgeMinimap = Hex("#1b4d3e");

        private static MapSurfaceRect MakeSurface(string name, float cx, float cy, float w, float h, string kind, Color tint, int sortingOrder)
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
            string id,
            string displayName,
            float x,
            float y,
            float w,
            float h,
            string visualKind,
            Color primary,
            Color accent,
            Color trim,
            Color minimapColor)
        {
            return new MapObstacleRect
            {
                Id = id,
                DisplayName = displayName,
                Bounds = new Rect(x, y, w, h),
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
            float radius = 0.50f,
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

        public static MapVariantDefinition Get()
        {
            if (_cached != null) return _cached;

            Color plazaTint = new Color(0.83f, 0.91f, 0.97f, 1f);
            Color daisTint = new Color(0.90f, 0.95f, 1.00f, 1f);
            Color forecourtTint = new Color(0.80f, 0.88f, 0.94f, 1f);
            Color gravelTint = new Color(0.86f, 0.93f, 0.95f, 1f);
            Color cobbleTint = new Color(0.82f, 0.89f, 0.94f, 1f);
            Color kerbTint = new Color(0.86f, 0.93f, 0.96f, 1f);
            Color shallowTint = new Color(0.76f, 0.92f, 0.98f, 1f);

            _cached = new MapVariantDefinition
            {
                Id = "cloister",
                NgPlusScenario = NgPlusScenarioKind.HolyFountains,
                NgPlusBadgeFr = "NEW GAME+ I",
                NgPlusBadgeEn = "NEW GAME+ I",
                NgPlusBadgeEs = "NEW GAME+ I",
                NgPlusFeatureFr = "Defi unique : Fontaines d'eau benite mortelles a esquiver (Bat Dash = Esquive Parfaite).",
                NgPlusFeatureEn = "Unique challenge: Lethal Holy Water Fountains to dodge (Bat Dash = Perfect Dodge).",
                NgPlusFeatureEs = "Reto unico: Fuentes de agua bendita mortales que esquivar (Bat Dash = Esquive Perfecto).",
                DisplayNameFr = "Le Cloitre des Roses Noires",
                DisplayNameEn = "Cloister of Black Roses",
                DisplayNameEs = "Claustro de las Rosas Negras",
                TaglineFr = "Un sanctuaire gothique brumeux aux bassins reflets, haies de roses et breches diagonales.",
                TaglineEn = "A misty gothic rose sanctuary with reflecting pools, trimmed hedges and diagonal breaches.",
                TaglineEs = "Un santuario gotico brumoso con estanques reflejantes, setos de rosas y brechas diagonales.",
                VibeTagsFr = "Anneau concentrique  |  Bassins  |  Jardins",
                VibeTagsEn = "Concentric ring  |  Reflecting pools  |  Gardens",
                VibeTagsEs = "Anillo concentrico  |  Estanques  |  Jardines",
                AccentColor = Hex("#34d399"),
                CameraBgColor = Hex("#060c12"),
                BaseGroundKind = "grass",
                BaseGroundTint = new Color(0.84f, 0.96f, 0.94f, 1f),
                FenceTint = new Color(0.82f, 0.92f, 0.95f, 1f),
                LampGlowColor = new Color(0.98f, 0.82f, 0.46f, 0.38f),
                AltarGlowColor = new Color(0.96f, 0.16f, 0.38f, 0.48f),
                UseClassicCrossLayout = false,
                ShowPerimeterFence = true,
                EnableTrees = true,
                NorthSouthGateGap = 6.2f,
                AltarPos = WorldConfig.AltarPos,
                PlayerStartPos = WorldConfig.PlayerStartPos,
                DefaultZoneFr = "CLOITRE CENTRAL",
                DefaultZoneEn = "CENTRAL CLOISTER",
                DefaultZoneEs = "CLAUSTRO CENTRAL",

                // -------------------------------------------------------------
                // 1. FOUR ASYMMETRIC GOTHIC CORNER PAVILIONS
                //    Secret perimeter garden paths (>= 6.1u) behind every pavilion
                // -------------------------------------------------------------
                Buildings = new BuildingData[]
                {
                    new BuildingData
                    {
                        Id = "glasshouse", DisplayName = "SERRE DE VERRE",
                        Bounds = new Rect(8.0f, 57.2f, 15.0f, 9.0f),
                        RoofColor = Hex("#123c3a"), WallColor = Hex("#1e5450"),
                        TrimColor = Hex("#6ee7b7"), WindowColor = Hex("#a7f3d0")
                    },
                    new BuildingData
                    {
                        Id = "chapel", DisplayName = "CHAPELLE OUBLIEE",
                        Bounds = new Rect(79.0f, 56.8f, 17.0f, 9.5f),
                        RoofColor = Hex("#1f2442"), WallColor = Hex("#31385e"),
                        TrimColor = Hex("#cbd5e1"), WindowColor = Hex("#fde68a")
                    },
                    new BuildingData
                    {
                        Id = "crypt", DisplayName = "CRYPTE AUX LANTERNES",
                        Bounds = new Rect(8.5f, 8.2f, 14.5f, 9.0f),
                        RoofColor = Hex("#2d1f36"), WallColor = Hex("#443052"),
                        TrimColor = Hex("#fda4af"), WindowColor = Hex("#fecdd3")
                    },
                    new BuildingData
                    {
                        Id = "basin_pavilion", DisplayName = "PAVILLON DU BASSIN",
                        Bounds = new Rect(79.5f, 8.2f, 16.0f, 9.0f),
                        RoofColor = Hex("#1b2c3d"), WallColor = Hex("#2b4359"),
                        TrimColor = Hex("#93c5fd"), WindowColor = Hex("#bae6fd")
                    }
                },

                // -------------------------------------------------------------
                // 2. LAYERED GROUND ARCHITECTURE: CONCENTRIC GRAVEL PROMENADE,
                //    PAVILION STONE FORECOURTS, STEPPED DIAGONAL COBBLE CAUSEWAYS,
                //    TWO-TIER SANCTUARY PLAZA, SUNKEN WATER BASINS & STONE KERBS
                // -------------------------------------------------------------
                Surfaces = new MapSurfaceRect[]
                {
                    // Concentric moonlit gravel promenade ring
                    MakeSurface("RingW", 30.80f, 37.54f, 4.20f, 38.20f, "gravel", gravelTint, -9990),
                    MakeSurface("RingE", 73.15f, 37.54f, 4.20f, 38.20f, "gravel", gravelTint, -9990),
                    MakeSurface("RingN", 51.975f, 54.54f, 46.55f, 4.20f, "gravel", gravelTint, -9990),
                    MakeSurface("RingS", 51.975f, 20.54f, 46.55f, 4.20f, "gravel", gravelTint, -9990),

                    // North & South grand gate avenues
                    MakeSurface("AveN", 51.975f, 64.90f, 5.00f, 16.60f, "gravel", gravelTint, -9990),
                    MakeSurface("AveS", 51.975f, 10.20f, 5.00f, 16.60f, "gravel", gravelTint, -9990),

                    // Pavilion gravel feeders linking the ring to all 4 stone forecourts
                    MakeSurface("PavNW", 26.20f, 54.54f, 5.60f, 3.60f, "gravel", gravelTint, -9990),
                    MakeSurface("PavNE", 77.75f, 54.54f, 5.60f, 3.60f, "gravel", gravelTint, -9990),
                    MakeSurface("PavSW", 26.20f, 20.54f, 5.60f, 3.60f, "gravel", gravelTint, -9990),
                    MakeSurface("PavSE", 77.75f, 20.54f, 5.60f, 3.60f, "gravel", gravelTint, -9990),

                    // West & East rose-garden gravel walks framing the sunken fountain basins
                    MakeSurface("GardenPathW_N", 22.60f, 43.20f, 12.60f, 2.80f, "gravel", gravelTint, -9990),
                    MakeSurface("GardenPathW_S", 22.60f, 31.88f, 12.60f, 2.80f, "gravel", gravelTint, -9990),
                    MakeSurface("GardenCourtW", 16.60f, 37.54f, 10.20f, 10.20f, "gravel", gravelTint, -9990),
                    MakeSurface("GardenPathE_N", 81.35f, 43.20f, 12.60f, 2.80f, "gravel", gravelTint, -9990),
                    MakeSurface("GardenPathE_S", 81.35f, 31.88f, 12.60f, 2.80f, "gravel", gravelTint, -9990),
                    MakeSurface("GardenCourtE", 87.35f, 37.54f, 10.20f, 10.20f, "gravel", gravelTint, -9990),

                    // Paved stone forecourts & south plinths grounding all 4 gothic pavilions
                    MakeSurface("ForecourtGlasshouse", 15.50f, 55.20f, 16.40f, 5.20f, "plaza", forecourtTint, -9989),
                    MakeSurface("ForecourtChapel", 87.50f, 54.90f, 18.40f, 5.00f, "plaza", forecourtTint, -9989),
                    MakeSurface("ForecourtCrypt", 15.75f, 19.60f, 15.90f, 5.60f, "plaza", forecourtTint, -9989),
                    MakeSurface("PlinthCryptS", 15.75f, 7.80f, 15.50f, 2.00f, "cobble", cobbleTint, -9989),
                    MakeSurface("ForecourtBasin", 87.50f, 19.60f, 17.40f, 5.60f, "plaza", forecourtTint, -9989),
                    MakeSurface("PlinthBasinS", 87.50f, 7.80f, 16.80f, 2.00f, "cobble", cobbleTint, -9989),

                    // 4 Stepped diagonal cobble causeways through the 4 cloister breaches
                    MakeSurface("BreachNW_In", 42.20f, 46.40f, 4.80f, 4.40f, "cobble", cobbleTint, -9989),
                    MakeSurface("BreachNW_Mid", 38.60f, 49.20f, 5.40f, 4.20f, "cobble", cobbleTint, -9989),
                    MakeSurface("BreachNW_Out", 34.40f, 52.00f, 5.80f, 3.80f, "cobble", cobbleTint, -9989),
                    MakeSurface("BreachNE_In", 61.75f, 46.40f, 4.80f, 4.40f, "cobble", cobbleTint, -9989),
                    MakeSurface("BreachNE_Mid", 65.35f, 49.20f, 5.40f, 4.20f, "cobble", cobbleTint, -9989),
                    MakeSurface("BreachNE_Out", 69.55f, 52.00f, 5.80f, 3.80f, "cobble", cobbleTint, -9989),
                    MakeSurface("BreachSW_In", 42.20f, 28.68f, 4.80f, 4.40f, "cobble", cobbleTint, -9989),
                    MakeSurface("BreachSW_Mid", 38.60f, 25.88f, 5.40f, 4.20f, "cobble", cobbleTint, -9989),
                    MakeSurface("BreachSW_Out", 34.40f, 23.08f, 5.80f, 3.80f, "cobble", cobbleTint, -9989),
                    MakeSurface("BreachSE_In", 61.75f, 28.68f, 4.80f, 4.40f, "cobble", cobbleTint, -9989),
                    MakeSurface("BreachSE_Mid", 65.35f, 25.88f, 5.40f, 4.20f, "cobble", cobbleTint, -9989),
                    MakeSurface("BreachSE_Out", 69.55f, 23.08f, 5.80f, 3.80f, "cobble", cobbleTint, -9989),

                    // Two-tier central sanctuary plaza (outer stone court + inner moonlit dais)
                    MakeSurface("SanctuaryPlazaOuter", 51.975f, 37.5375f, 19.60f, 18.80f, "plaza", plazaTint, -9989),
                    MakeSurface("SanctuaryDaisInner", 51.975f, 37.5375f, 11.60f, 10.80f, "cobble", daisTint, -9988),

                    // Outer sanctuary plaza kerbs (broken cleanly at the 4 diagonal breaches)
                    MakeSurface("KerbPlazaN", 51.975f, 46.94f, 13.20f, 0.50f, "kerb_h", kerbTint, -9988),
                    MakeSurface("KerbPlazaS", 51.975f, 28.14f, 13.20f, 0.50f, "kerb_h", kerbTint, -9988),
                    MakeSurface("KerbPlazaW", 42.18f, 37.54f, 0.50f, 12.20f, "kerb_v", kerbTint, -9988),
                    MakeSurface("KerbPlazaE", 61.78f, 37.54f, 0.50f, 12.20f, "kerb_v", kerbTint, -9988),

                    // Inner sanctuary dais kerbs framing the Altar & its 4 braziers
                    MakeSurface("KerbDaisN", 51.975f, 42.94f, 11.80f, 0.45f, "kerb_h", kerbTint, -9987),
                    MakeSurface("KerbDaisS", 51.975f, 32.14f, 11.80f, 0.45f, "kerb_h", kerbTint, -9987),
                    MakeSurface("KerbDaisW", 46.18f, 37.54f, 0.45f, 10.80f, "kerb_v", kerbTint, -9987),
                    MakeSurface("KerbDaisE", 57.78f, 37.54f, 0.45f, 10.80f, "kerb_v", kerbTint, -9987),

                    // Outer perimeter kerbs of the concentric gravel promenade ring
                    MakeSurface("KerbRingN_L", 39.09f, 56.64f, 20.78f, 0.45f, "kerb_h", kerbTint, -9988),
                    MakeSurface("KerbRingN_R", 64.86f, 56.64f, 20.78f, 0.45f, "kerb_h", kerbTint, -9988),
                    MakeSurface("KerbRingS_L", 39.09f, 18.44f, 20.78f, 0.45f, "kerb_h", kerbTint, -9988),
                    MakeSurface("KerbRingS_R", 64.86f, 18.44f, 20.78f, 0.45f, "kerb_h", kerbTint, -9988),
                    MakeSurface("KerbRingW_Top", 28.70f, 48.67f, 0.45f, 8.14f, "kerb_v", kerbTint, -9988),
                    MakeSurface("KerbRingW_Mid", 28.70f, 37.54f, 0.45f, 8.52f, "kerb_v", kerbTint, -9988),
                    MakeSurface("KerbRingW_Bot", 28.70f, 26.41f, 0.45f, 8.14f, "kerb_v", kerbTint, -9988),
                    MakeSurface("KerbRingE_Top", 75.25f, 48.67f, 0.45f, 8.14f, "kerb_v", kerbTint, -9988),
                    MakeSurface("KerbRingE_Mid", 75.25f, 37.54f, 0.45f, 8.52f, "kerb_v", kerbTint, -9988),
                    MakeSurface("KerbRingE_Bot", 75.25f, 26.41f, 0.45f, 8.14f, "kerb_v", kerbTint, -9988),

                    // Pavilion forecourt front kerb edges
                    MakeSurface("KerbForeGlasshouse", 15.50f, 52.60f, 16.40f, 0.45f, "kerb_h", kerbTint, -9988),
                    MakeSurface("KerbForeChapel", 87.50f, 52.40f, 18.40f, 0.45f, "kerb_h", kerbTint, -9988),
                    MakeSurface("KerbForeCrypt", 15.75f, 22.40f, 15.90f, 0.45f, "kerb_h", kerbTint, -9988),
                    MakeSurface("KerbForeBasin", 87.50f, 22.40f, 17.40f, 0.45f, "kerb_h", kerbTint, -9988),

                    // 2 Sunken shallow lily-pad water gardens + carved stone rims
                    MakeSurface("WestGardenBasin", 16.60f, 37.54f, 6.20f, 4.80f, "water_pond", shallowTint, -9989),
                    MakeSurface("KerbBasinW_N", 16.60f, 39.94f, 6.40f, 0.40f, "kerb_h", kerbTint, -9988),
                    MakeSurface("KerbBasinW_S", 16.60f, 35.14f, 6.40f, 0.40f, "kerb_h", kerbTint, -9988),
                    MakeSurface("KerbBasinW_W", 13.50f, 37.54f, 0.40f, 4.80f, "kerb_v", kerbTint, -9988),
                    MakeSurface("KerbBasinW_E", 19.70f, 37.54f, 0.40f, 4.80f, "kerb_v", kerbTint, -9988),

                    MakeSurface("EastGardenBasin", 87.35f, 37.54f, 6.20f, 4.80f, "water_pond", shallowTint, -9989),
                    MakeSurface("KerbBasinE_N", 87.35f, 39.94f, 6.40f, 0.40f, "kerb_h", kerbTint, -9988),
                    MakeSurface("KerbBasinE_S", 87.35f, 35.14f, 6.40f, 0.40f, "kerb_h", kerbTint, -9988),
                    MakeSurface("KerbBasinE_W", 84.25f, 37.54f, 0.40f, 4.80f, "kerb_v", kerbTint, -9988),
                    MakeSurface("KerbBasinE_E", 90.45f, 37.54f, 0.40f, 4.80f, "kerb_v", kerbTint, -9988)
                },

                // -------------------------------------------------------------
                // 3. RECTANGULAR OBSTACLES: 4 CLOISTER COLONNADES, 4 REFLECTING
                //    PONDS, 8 TRIMMED ROSE HEDGES (min corridor >= 5.0u, 0 dead ends)
                // -------------------------------------------------------------
                RectObstacles = new MapObstacleRect[]
                {
                    // 4 Cloister arch colonnades framing the central sanctuary (9.2u+ diagonal breaches)
                    MakeObstacle("cloister_n", "ARCADE NORD", 45.00f, 49.40f, 14.00f, 2.20f, "cloister_arch", StonePrimary, StoneMoss, StoneTrim, StoneMinimap),
                    MakeObstacle("cloister_s", "ARCADE SUD", 45.00f, 23.20f, 14.00f, 2.20f, "cloister_arch", StonePrimary, StoneMoss, StoneTrim, StoneMinimap),
                    MakeObstacle("cloister_w", "ARCADE OUEST", 35.80f, 32.00f, 2.50f, 11.00f, "cloister_arch", StonePrimary, StoneMoss, StoneTrim, StoneMinimap),
                    MakeObstacle("cloister_e", "ARCADE EST", 65.65f, 32.00f, 2.50f, 11.00f, "cloister_arch", StonePrimary, StoneMoss, StoneTrim, StoneMinimap),

                    // 4 Rectangular reflecting pools in the 4 mid-garden forecourts
                    MakeObstacle("pond_nw", "BASSIN NORD-OUEST", 14.00f, 46.00f, 8.00f, 3.20f, "pond", PondWater, PondLily, PondRim, PondMinimap),
                    MakeObstacle("pond_ne", "BASSIN NORD-EST", 81.95f, 46.00f, 8.00f, 3.20f, "pond", PondWater, PondLily, PondRim, PondMinimap),
                    MakeObstacle("pond_sw", "BASSIN SUD-OUEST", 14.00f, 25.80f, 8.00f, 3.20f, "pond", PondWater, PondLily, PondRim, PondMinimap),
                    MakeObstacle("pond_se", "BASSIN SUD-EST", 81.95f, 25.80f, 8.00f, 3.20f, "pond", PondWater, PondLily, PondRim, PondMinimap),

                    // 8 Trimmed crimson rose hedges forming open garden corridors
                    MakeObstacle("hedge_nw", "HAIE DE ROSES NO", 30.00f, 62.20f, 11.50f, 2.00f, "hedge", HedgeFoliage, HedgeRose, HedgeTrim, HedgeMinimap),
                    MakeObstacle("hedge_ne", "HAIE DE ROSES NE", 61.50f, 62.20f, 11.50f, 2.00f, "hedge", HedgeFoliage, HedgeRose, HedgeTrim, HedgeMinimap),
                    MakeObstacle("hedge_sw", "HAIE DE ROSES SO", 30.00f, 10.80f, 11.50f, 2.00f, "hedge", HedgeFoliage, HedgeRose, HedgeTrim, HedgeMinimap),
                    MakeObstacle("hedge_se", "HAIE DE ROSES SE", 61.50f, 10.80f, 11.50f, 2.00f, "hedge", HedgeFoliage, HedgeRose, HedgeTrim, HedgeMinimap),
                    MakeObstacle("hedge_w_outer", "HAIE OUEST EXT", 7.20f, 32.50f, 2.00f, 10.00f, "hedge", HedgeFoliage, HedgeRose, HedgeTrim, HedgeMinimap),
                    MakeObstacle("hedge_w_inner", "HAIE OUEST INT", 24.00f, 34.00f, 2.00f, 7.00f, "hedge", HedgeFoliage, HedgeRose, HedgeTrim, HedgeMinimap),
                    MakeObstacle("hedge_e_outer", "HAIE EST EXT", 94.75f, 32.50f, 2.00f, 10.00f, "hedge", HedgeFoliage, HedgeRose, HedgeTrim, HedgeMinimap),
                    MakeObstacle("hedge_e_inner", "HAIE EST INT", 77.95f, 34.00f, 2.00f, 7.00f, "hedge", HedgeFoliage, HedgeRose, HedgeTrim, HedgeMinimap)
                },

                // -------------------------------------------------------------
                // 4. TWENTY-FOUR CURATED GOTHIC TREES (0=Grand Sakura,
                //    1=Weeping Sakura, 2=Cypress, 5=Moonlit Willow)
                // -------------------------------------------------------------
                Trees = new CampusSceneryData.ExtraTree[]
                {
                    // NW sanctuary grove (6)
                    new CampusSceneryData.ExtraTree { Pos = new Vector2(4.40f, 69.80f), Style = 2 },
                    new CampusSceneryData.ExtraTree { Pos = new Vector2(15.50f, 70.00f), Style = 1 },
                    new CampusSceneryData.ExtraTree { Pos = new Vector2(26.20f, 69.80f), Style = 2 },
                    new CampusSceneryData.ExtraTree { Pos = new Vector2(32.50f, 70.20f), Style = 0 },
                    new CampusSceneryData.ExtraTree { Pos = new Vector2(44.80f, 69.20f), Style = 0 },
                    new CampusSceneryData.ExtraTree { Pos = new Vector2(5.00f, 50.60f), Style = 5 },

                    // NE sanctuary grove (6)
                    new CampusSceneryData.ExtraTree { Pos = new Vector2(59.15f, 69.20f), Style = 1 },
                    new CampusSceneryData.ExtraTree { Pos = new Vector2(71.45f, 70.20f), Style = 1 },
                    new CampusSceneryData.ExtraTree { Pos = new Vector2(76.50f, 69.80f), Style = 2 },
                    new CampusSceneryData.ExtraTree { Pos = new Vector2(88.00f, 70.00f), Style = 0 },
                    new CampusSceneryData.ExtraTree { Pos = new Vector2(99.50f, 69.80f), Style = 2 },
                    new CampusSceneryData.ExtraTree { Pos = new Vector2(99.00f, 50.60f), Style = 5 },

                    // SW sanctuary grove (6)
                    new CampusSceneryData.ExtraTree { Pos = new Vector2(4.40f, 5.20f), Style = 5 },
                    new CampusSceneryData.ExtraTree { Pos = new Vector2(15.80f, 4.60f), Style = 2 },
                    new CampusSceneryData.ExtraTree { Pos = new Vector2(26.50f, 5.20f), Style = 1 },
                    new CampusSceneryData.ExtraTree { Pos = new Vector2(32.50f, 4.80f), Style = 5 },
                    new CampusSceneryData.ExtraTree { Pos = new Vector2(44.80f, 5.80f), Style = 0 },
                    new CampusSceneryData.ExtraTree { Pos = new Vector2(5.00f, 24.40f), Style = 2 },

                    // SE sanctuary grove (6)
                    new CampusSceneryData.ExtraTree { Pos = new Vector2(59.15f, 5.80f), Style = 1 },
                    new CampusSceneryData.ExtraTree { Pos = new Vector2(71.45f, 4.80f), Style = 5 },
                    new CampusSceneryData.ExtraTree { Pos = new Vector2(76.50f, 5.20f), Style = 0 },
                    new CampusSceneryData.ExtraTree { Pos = new Vector2(88.00f, 4.60f), Style = 2 },
                    new CampusSceneryData.ExtraTree { Pos = new Vector2(99.50f, 5.20f), Style = 5 },
                    new CampusSceneryData.ExtraTree { Pos = new Vector2(99.00f, 24.40f), Style = 2 }
                },

                // -------------------------------------------------------------
                // 5. TWELVE VICTORIAN LAMPS ALONG THE RING & GATE AVENUES
                // -------------------------------------------------------------
                Lamps = new Vector2[]
                {
                    new Vector2(33.60f, 51.60f), new Vector2(70.35f, 51.60f),
                    new Vector2(33.60f, 23.40f), new Vector2(70.35f, 23.40f),
                    new Vector2(48.60f, 61.50f), new Vector2(55.35f, 61.50f),
                    new Vector2(48.60f, 13.50f), new Vector2(55.35f, 13.50f),
                    new Vector2(27.80f, 44.60f), new Vector2(27.80f, 30.50f),
                    new Vector2(76.15f, 44.60f), new Vector2(76.15f, 30.50f)
                },

                // -------------------------------------------------------------
                // 6. CURATED CLOISTER PROPS, LANTERNS, ARCHES, STATUES & DECALS
                // -------------------------------------------------------------
                Props = new CampusSceneryData.PropPlacement[]
                {
                    // 4 Animated crimson ritual braziers framing the Altar dais (+-4.40, +-4.00)
                    MakeProp("brazier", 47.58f, 41.54f, true, 0.55f, false, true, 3, true, BrazierGlow, 3.4f),
                    MakeProp("brazier", 56.37f, 41.54f, true, 0.55f, false, true, 3, true, BrazierGlow, 3.4f),
                    MakeProp("brazier", 47.58f, 33.54f, true, 0.55f, false, true, 3, true, BrazierGlow, 3.4f),
                    MakeProp("brazier", 56.37f, 33.54f, true, 0.55f, false, true, 3, true, BrazierGlow, 3.4f),

                    // 10 Ornate walk-through crimson rose arches: 4 diagonal breaches, N/S avenues, W/E gardens
                    MakeProp("rose_arch", 41.20f, 47.00f, false, 0f),
                    MakeProp("rose_arch", 62.75f, 47.00f, false, 0f),
                    MakeProp("rose_arch", 41.20f, 28.08f, false, 0f),
                    MakeProp("rose_arch", 62.75f, 28.08f, false, 0f),
                    MakeProp("rose_arch", 51.975f, 59.20f, false, 0f),
                    MakeProp("rose_arch", 51.975f, 15.88f, false, 0f),
                    MakeProp("rose_arch", 16.60f, 42.90f, false, 0f),
                    MakeProp("rose_arch", 16.60f, 32.18f, false, 0f),
                    MakeProp("rose_arch", 87.35f, 42.90f, false, 0f),
                    MakeProp("rose_arch", 87.35f, 32.18f, false, 0f),

                    // 6 Moonlit weeping angel statues (4 garden terraces + 2 outer cloister niches)
                    MakeProp("angel_statue", 35.50f, 58.90f, true, 0.65f, false, false, 1, true, AngelGlow, 2.4f),
                    MakeProp("angel_statue", 68.45f, 58.90f, true, 0.65f, false, false, 1, true, AngelGlow, 2.4f),
                    MakeProp("angel_statue", 35.50f, 16.18f, true, 0.65f, false, false, 1, true, AngelGlow, 2.4f),
                    MakeProp("angel_statue", 68.45f, 16.18f, true, 0.65f, false, false, 1, true, AngelGlow, 2.4f),
                    MakeProp("angel_statue", 34.70f, 37.54f, true, 0.65f, false, false, 1, true, AngelGlow, 2.4f),
                    MakeProp("angel_statue", 69.25f, 37.54f, true, 0.65f, false, false, 1, true, AngelGlow, 2.4f),

                    // 12 Warm golden-amber hanging lanterns (8 framing all 4 pavilion doorways + 4 garden alcoves)
                    MakeProp("hanging_lantern", 12.20f, 56.30f, true, 0.35f, false, false, 1, true, LanternGlow, 2.8f),
                    MakeProp("hanging_lantern", 18.80f, 56.30f, true, 0.35f, false, false, 1, true, LanternGlow, 2.8f),
                    MakeProp("hanging_lantern", 83.80f, 56.05f, true, 0.35f, false, false, 1, true, LanternGlow, 2.8f),
                    MakeProp("hanging_lantern", 91.20f, 56.05f, true, 0.35f, false, false, 1, true, LanternGlow, 2.8f),
                    MakeProp("hanging_lantern", 12.40f, 18.00f, true, 0.35f, false, false, 1, true, LanternGlow, 2.8f),
                    MakeProp("hanging_lantern", 19.10f, 18.00f, true, 0.35f, false, false, 1, true, LanternGlow, 2.8f),
                    MakeProp("hanging_lantern", 84.00f, 18.00f, true, 0.35f, false, false, 1, true, LanternGlow, 2.8f),
                    MakeProp("hanging_lantern", 91.00f, 18.00f, true, 0.35f, false, false, 1, true, LanternGlow, 2.8f),
                    MakeProp("hanging_lantern", 23.20f, 40.40f, true, 0.35f, false, false, 1, true, LanternGlow, 2.6f),
                    MakeProp("hanging_lantern", 23.20f, 34.60f, true, 0.35f, false, false, 1, true, LanternGlow, 2.6f),
                    MakeProp("hanging_lantern", 80.75f, 40.40f, true, 0.35f, false, false, 1, true, LanternGlow, 2.6f),
                    MakeProp("hanging_lantern", 80.75f, 34.60f, true, 0.35f, false, false, 1, true, LanternGlow, 2.6f),

                    // 2 Animated moonlit fountains centered inside the West & East sunken water basins
                    MakeProp("fountain", 16.60f, 37.54f, true, 1.15f, false, true, 3, true, FountainGlow, 3.8f),
                    MakeProp("fountain", 87.35f, 37.54f, true, 1.15f, false, true, 3, true, FountainGlow, 3.8f),

                    // 8 Mossy stone & wrought-iron cloister benches (sanctuary alcoves & pond overlooks)
                    MakeProp("bench_h", 48.20f, 48.20f, true, 0.48f),
                    MakeProp("bench_h", 55.75f, 48.20f, true, 0.48f),
                    MakeProp("bench_v", 39.45f, 37.54f, true, 0.48f),
                    MakeProp("bench_v", 64.50f, 37.54f, true, 0.48f),
                    MakeProp("bench_h", 18.00f, 50.20f, true, 0.48f),
                    MakeProp("bench_h", 85.95f, 50.20f, true, 0.48f),
                    MakeProp("bench_h", 18.00f, 24.80f, true, 0.48f),
                    MakeProp("bench_h", 85.95f, 24.80f, true, 0.48f),

                    // 8 Ornamental crimson rose flowerbeds hugging the 4 reflecting pool terraces
                    MakeProp("flowerbed", 11.80f, 50.20f, true, 0.48f),
                    MakeProp("flowerbed", 24.20f, 50.20f, true, 0.48f),
                    MakeProp("flowerbed", 79.75f, 50.20f, true, 0.48f),
                    MakeProp("flowerbed", 92.15f, 50.20f, true, 0.48f),
                    MakeProp("flowerbed", 11.80f, 24.80f, true, 0.48f),
                    MakeProp("flowerbed", 24.20f, 24.80f, true, 0.48f),
                    MakeProp("flowerbed", 79.75f, 24.80f, true, 0.48f),
                    MakeProp("flowerbed", 92.15f, 24.80f, true, 0.48f),

                    // 8 Swaying trimmed boxwood topiaries flanking the gate avenues & rose hedges
                    MakeProp("bush_2", 47.20f, 67.20f, true, 0.40f, false, false, 1, false, null, 0f, true),
                    MakeProp("bush_2", 56.75f, 67.20f, true, 0.40f, false, false, 1, false, null, 0f, true),
                    MakeProp("bush_2", 47.20f, 7.80f, true, 0.40f, false, false, 1, false, null, 0f, true),
                    MakeProp("bush_2", 56.75f, 7.80f, true, 0.40f, false, false, 1, false, null, 0f, true),
                    MakeProp("bush_2", 43.20f, 63.20f, true, 0.40f, false, false, 1, false, null, 0f, true),
                    MakeProp("bush_2", 59.80f, 63.20f, true, 0.40f, false, false, 1, false, null, 0f, true),
                    MakeProp("bush_2", 43.20f, 11.80f, true, 0.40f, false, false, 1, false, null, 0f, true),
                    MakeProp("bush_2", 59.80f, 11.80f, true, 0.40f, false, false, 1, false, null, 0f, true),

                    // 12 Swaying crimson rose bushes enriching lawns, alcoves & pavilion borders
                    MakeProp("bush_1", 11.60f, 44.00f, false, 0f, false, false, 1, false, null, 0f, true),
                    MakeProp("bush_1", 11.60f, 31.08f, false, 0f, false, false, 1, false, null, 0f, true),
                    MakeProp("bush_1", 92.35f, 44.00f, false, 0f, false, false, 1, false, null, 0f, true),
                    MakeProp("bush_1", 92.35f, 31.08f, false, 0f, false, false, 1, false, null, 0f, true),
                    MakeProp("bush_1", 42.60f, 58.60f, false, 0f, false, false, 1, false, null, 0f, true),
                    MakeProp("bush_1", 61.35f, 58.60f, false, 0f, false, false, 1, false, null, 0f, true),
                    MakeProp("bush_1", 42.60f, 16.48f, false, 0f, false, false, 1, false, null, 0f, true),
                    MakeProp("bush_1", 61.35f, 16.48f, false, 0f, false, false, 1, false, null, 0f, true),
                    MakeProp("bush_1", 6.60f, 56.60f, false, 0f, false, false, 1, false, null, 0f, true),
                    MakeProp("bush_1", 97.35f, 56.20f, false, 0f, false, false, 1, false, null, 0f, true),
                    MakeProp("bush_1", 6.80f, 18.40f, false, 0f, false, false, 1, false, null, 0f, true),
                    MakeProp("bush_1", 97.15f, 18.40f, false, 0f, false, false, 1, false, null, 0f, true),

                    // 12 Floating lily pads: 8 in sunken fountain basins + 4 glowing moonlit pads on reflecting pools
                    MakeProp("lily_pad", 14.40f, 38.90f, false, 0f, true),
                    MakeProp("lily_pad", 18.70f, 38.80f, false, 0f, true),
                    MakeProp("lily_pad", 14.60f, 36.10f, false, 0f, true),
                    MakeProp("lily_pad", 18.60f, 36.20f, false, 0f, true),
                    MakeProp("lily_pad", 85.25f, 38.90f, false, 0f, true),
                    MakeProp("lily_pad", 89.55f, 38.80f, false, 0f, true),
                    MakeProp("lily_pad", 85.35f, 36.10f, false, 0f, true),
                    MakeProp("lily_pad", 89.45f, 36.20f, false, 0f, true),
                    MakeProp("lily_pad", 18.00f, 47.60f, false, 0f, true, false, 1, true, PondMoonGlow, 3.2f),
                    MakeProp("lily_pad", 85.95f, 47.60f, false, 0f, true, false, 1, true, PondMoonGlow, 3.2f),
                    MakeProp("lily_pad", 18.00f, 27.40f, false, 0f, true, false, 1, true, PondMoonGlow, 3.2f),
                    MakeProp("lily_pad", 85.95f, 27.40f, false, 0f, true, false, 1, true, PondMoonGlow, 3.2f),

                    // 12 Non-blocking ground decals (crimson petals & moonlit puddle reflections)
                    MakeProp("ground_petals", 49.10f, 43.40f, false, 0f, true),
                    MakeProp("ground_petals", 54.85f, 31.80f, false, 0f, true),
                    MakeProp("ground_petals", 40.60f, 47.40f, false, 0f, true),
                    MakeProp("ground_petals", 63.35f, 27.70f, false, 0f, true),
                    MakeProp("ground_petals", 16.60f, 43.30f, false, 0f, true),
                    MakeProp("ground_petals", 87.35f, 31.80f, false, 0f, true),
                    MakeProp("ground_puddle", 25.40f, 47.60f, false, 0f, true),
                    MakeProp("ground_puddle", 78.55f, 47.60f, false, 0f, true),
                    MakeProp("ground_puddle", 25.40f, 27.40f, false, 0f, true),
                    MakeProp("ground_puddle", 78.55f, 27.40f, false, 0f, true),
                    MakeProp("ground_puddle", 51.975f, 62.40f, false, 0f, true),
                    MakeProp("ground_puddle", 51.975f, 12.60f, false, 0f, true),

                    // 4 Glowing sanctuary pillars & 2 grand cloister entrance gates (strictly in-bounds)
                    MakeProp("fence_pillar", 36.00f, 70.80f, false, 0f, false, false, 1, true, PillarGlow, 2.4f),
                    MakeProp("fence_pillar", 67.95f, 70.80f, false, 0f, false, false, 1, true, PillarGlow, 2.4f),
                    MakeProp("fence_pillar", 36.00f, 4.20f, false, 0f, false, false, 1, true, PillarGlow, 2.4f),
                    MakeProp("fence_pillar", 67.95f, 4.20f, false, 0f, false, false, 1, true, PillarGlow, 2.4f),
                    MakeProp("campus_gate", 51.975f, 70.60f, false, 0f, false, false, 1, true, GateGlow, 4.4f),
                    MakeProp("campus_gate", 51.975f, 4.40f, false, 0f, false, false, 1, true, GateGlow, 4.4f)
                },

                // -------------------------------------------------------------
                // 7. TEN GOTHIC BLOOD SPOTS
                // -------------------------------------------------------------
                BloodSpots = new Vector2[]
                {
                    new Vector2(48.60f, 40.40f), new Vector2(55.30f, 40.10f),
                    new Vector2(48.90f, 34.60f), new Vector2(55.10f, 34.90f),
                    new Vector2(41.80f, 46.20f), new Vector2(62.20f, 46.20f),
                    new Vector2(41.80f, 28.80f), new Vector2(62.20f, 28.80f),
                    new Vector2(16.60f, 43.00f), new Vector2(87.35f, 32.00f)
                },

                // -------------------------------------------------------------
                // 8. NAMED CLOISTER ZONES (DEFAULT = CLOITRE CENTRAL)
                // -------------------------------------------------------------
                Zones = new MapZoneLabel[]
                {
                    new MapZoneLabel { Bounds = new Rect(0f, 47f, 30f, 29f), NameFr = "SERRE DE VERRE", NameEn = "GLASS CONSERVATORY", NameEs = "INVERNADERO DE CRISTAL" },
                    new MapZoneLabel { Bounds = new Rect(74f, 47f, 30f, 29f), NameFr = "CHAPELLE OUBLIEE", NameEn = "FORGOTTEN CHAPEL", NameEs = "CAPILLA OLVIDADA" },
                    new MapZoneLabel { Bounds = new Rect(0f, 0f, 30f, 28f), NameFr = "CRYPTE AUX LANTERNES", NameEn = "LANTERN CRYPT", NameEs = "CRIPTA DE LINTERNAS" },
                    new MapZoneLabel { Bounds = new Rect(74f, 0f, 30f, 28f), NameFr = "PAVILLON DU BASSIN", NameEn = "BASIN PAVILION", NameEs = "PABELLON DEL ESTANQUE" },
                    new MapZoneLabel { Bounds = new Rect(0f, 28f, 28f, 19f), NameFr = "JARDIN OUEST", NameEn = "WEST ROSE GARDEN", NameEs = "JARDIN OESTE" },
                    new MapZoneLabel { Bounds = new Rect(76f, 28f, 28f, 19f), NameFr = "JARDIN EST", NameEn = "EAST ROSE GARDEN", NameEs = "JARDIN ESTE" }
                }
            };

            return _cached;
        }
    }
}
