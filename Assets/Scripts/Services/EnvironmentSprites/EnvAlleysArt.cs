using UnityEngine;
using static CrimsonCampus.EnvSpriteShared;
using static CrimsonCampus.EnvBuildingDecor;

namespace CrimsonCampus
{
    /// <summary>
    /// Bespoke Victorian nocturnal urban pixel-art renderer for Map 2 ("Les Ruelles de la Lune Rouge" / "alleys").
    /// Renders 7 bespoke city buildings, 2 rect obstacles, 2 seamless ground tiles, and 5 street props.
    /// </summary>
    internal static class EnvAlleysArt
    {
        private static Color H(string hex) => PixelDraw.Hex(hex);
        private static void R(Texture2D t, int x, int y, int w, int h, Color c) => PixelDraw.FillRect(t, x, y, w, h, c);
        private static void O(Texture2D t, int x, int y, int w, int h, Color c) => PixelDraw.DrawRectOutline(t, x, y, w, h, c);
        private static void P(Texture2D t, int x, int y, Color c) => PixelDraw.SetPx(t, x, y, c);
        private static void C(Texture2D t, float x, float y, float r, Color c) => PixelDraw.FillCircle(t, x, y, r, c);
        private static void G(Texture2D t, float x, float y, float r, Color c, float p = 2f) => PixelDraw.AddRadialGlow(t, x, y, r, c, p);

        // --- 1. PUBLIC / INTERNAL DISPATCH API ---
        internal static bool TryDrawBuilding(string id, Texture2D tex, int w, int h, BuildingData b)
        {
            if (string.IsNullOrEmpty(id) || tex == null || b == null) return false;
            switch (id)
            {
                case "bookshop": DrawBookshop(tex, w, h, b); return true;
                case "ballroom_club": DrawBallroomClub(tex, w, h, b); return true;
                case "printshop": DrawPrintshop(tex, w, h, b); return true;
                case "mist_cafe": DrawMistCafe(tex, w, h, b); return true;
                case "residence": DrawResidence(tex, w, h, b); return true;
                case "victorian_dorms": DrawVictorianDorms(tex, w, h, b); return true;
                case "clocktower": DrawClocktower(tex, w, h, b); return true;
                default: return false;
            }
        }

        internal static bool TryDrawRectObstacle(Texture2D tex, int w, int h, MapObstacleRect obs)
        {
            if (tex == null || obs == null) return false;
            switch (obs.VisualKind)
            {
                case "patio_wall": DrawPatioWall(tex, w, h, obs); return true;
                case "stone_wall": DrawUrbanStoneWall(tex, w, h, obs); return true;
                default: return false;
            }
        }

        internal static Sprite TryGetGroundTileSprite(string kind)
        {
            if (kind == "wet_cobble") return GetCached("env_alleys_wetcobble", CreateWetCobbleTile);
            if (kind == "sidewalk") return GetCached("env_alleys_sidewalk", CreateSidewalkTile);
            return null;
        }

        internal static Sprite TryGetPropSprite(string kind, int animFrame)
        {
            if (string.IsNullOrEmpty(kind)) return null;
            string key = "env_alleys_prop_" + kind;
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;
            Sprite sp;
            switch (kind)
            {
                case "double_lamp": sp = CreateDoubleLamp(); break;
                case "vintage_carriage": sp = CreateVintageCarriage(); break;
                case "kiosk": sp = CreateKiosk(); break;
                case "street_cart": sp = CreateStreetCart(); break;
                case "steam_grate": sp = CreateSteamGrate(); break;
                default: return null;
            }
            SpriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetCached(string key, System.Func<Sprite> build)
        {
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;
            Sprite sp = build();
            SpriteCache[key] = sp;
            return sp;
        }

        // --- 2. BESPOKE VICTORIAN NOCTURNAL BUILDINGS (12 px/unit) ---

        // 2A. LIBRAIRIE D'ANGLE: gothic corner bookshop with amber bookshelf bay-windows,
        // burgundy awning, stone plinth, dormer gable roof & hanging gilded book signboard.
        private static void DrawBookshop(Texture2D tex, int w, int h, BuildingData b)
        {
            int wallTop = Mathf.Clamp(Mathf.RoundToInt(h * 0.63f), 46, h - 24), cx = w / 2;
            Color plinth = H("#3d3547"), stoneLit = H("#786d8a"), oakDark = H("#2e131e"), oakMid = H("#4f2230");
            Color gold = H("#f59e0b"), goldLit = H("#fde68a");

            DrawStoneWallCourses(tex, 4, 7, w - 8, wallTop - 7, b.WallColor, 6, 12, 1101);
            R(tex, 2, 0, w - 4, 7, plinth); R(tex, 2, 6, w - 4, 2, stoneLit);
            DrawCornerQuoins(tex, 4, w - 4, 8, wallTop - 2, stoneLit, plinth);

            DrawTaperedRoof(tex, 1, wallTop, w - 2, h - wallTop - 2, b.RoofColor, b.TrimColor, 1109, 10, false, oakDark);
            PixelDraw.FillRectBlend(tex, 4, wallTop - 3, w - 8, 3, new Color(0.04f, 0.01f, 0.06f, 0.55f));
            R(tex, 2, wallTop - 1, w - 4, 3, oakMid); R(tex, 2, wallTop + 1, w - 4, 1, gold);
            DrawDormerWindow(tex, cx, wallTop + 4, 24, 18, stoneLit, b.RoofColor, gold, gold, H("#fef08a"));
            R(tex, cx, Mathf.Min(h - 3, wallTop + 31), 1, 3, goldLit);

            // Wide glowing amber bay-windows showing dark bookshelf rows + burgundy awnings
            int bayW = Mathf.Clamp((w - 64) / 2, 34, 58);
            foreach (int bx in new[] { 14, w - 14 - bayW })
            {
                DrawBookshopBayWindow(tex, bx, 12, bayW, 30, oakDark, stoneLit);
                DrawStripedAwning(tex, bx - 2, 43, bayW + 4, 11, H("#881337"), H("#be123c"), gold, oakDark, 6);
                DrawGothicWindow(tex, bx + bayW / 2 - 9, 56, 18, Mathf.Max(10, wallTop - 60), oakDark, stoneLit, gold, H("#fef3c7"), false, true);
            }

            // Arched oak entrance + gilded bookshop fascia plaque
            DrawGrandEntrance(tex, cx, 26, 30, stoneLit, oakDark, goldLit, true, true);
            R(tex, cx - 18, 43, 36, 9, oakDark); O(tex, cx - 17, 44, 34, 7, gold);
            R(tex, cx - 12, 47, 24, 1, goldLit); R(tex, cx - 8, 46, 16, 1, gold);

            // Hanging gilded open-book signboard on wrought-iron bracket
            int sx = Mathf.Min(w - 28, cx + 22), sy = wallTop - 16;
            R(tex, sx - 2, sy + 12, 16, 2, OutlineDark);
            R(tex, sx + 1, sy + 9, 1, 3, OutlineDark); R(tex, sx + 10, sy + 9, 1, 3, OutlineDark);
            R(tex, sx - 1, sy, 14, 10, OutlineDark); R(tex, sx, sy + 1, 12, 8, H("#2b0d1f"));
            O(tex, sx, sy + 1, 12, 8, gold);
            R(tex, sx + 2, sy + 3, 4, 4, goldLit); R(tex, sx + 7, sy + 3, 4, 4, goldLit); R(tex, sx + 6, sy + 2, 1, 5, gold);
            G(tex, sx + 6f, sy + 5f, 10f, new Color(1f, 0.78f, 0.28f, 0.34f));

            DrawIvyCluster(tex, 7, wallTop - 4, wallTop - 14, 1121, true);
            O(tex, 4, 0, w - 8, wallTop, OutlineDark);
        }

        // 2B. CLUB DE BAL: opulent velvet ballroom club with crimson-and-gold marquee canopy,
        // glowing marquee bulb dots, gilded pilasters, arched rose-gold windows & mansard cresting.
        private static void DrawBallroomClub(Texture2D tex, int w, int h, BuildingData b)
        {
            int wallTop = Mathf.Clamp(Mathf.RoundToInt(h * 0.67f), 52, h - 24), cx = w / 2;
            Color goldDark = H("#92400e"), gold = H("#eab308"), goldLit = H("#fef08a");
            Color velvetDark = H("#3b0a22"), velvetCrim = H("#9f1239");

            DrawStoneWallCourses(tex, 4, 6, w - 8, wallTop - 6, b.WallColor, 8, 16, 1201);
            R(tex, 2, 0, w - 4, 6, velvetDark); R(tex, 2, 5, w - 4, 2, gold);

            foreach (int px in new[] { 6, 46, cx - 36, cx + 30, w - 52, w - 12 })
            {
                if (px < 4 || px > w - 10) continue;
                R(tex, px, 6, 6, wallTop - 6, goldDark); R(tex, px + 1, 6, 3, wallTop - 6, gold);
                R(tex, px + 1, 6, 1, wallTop - 6, goldLit);
                R(tex, px - 1, wallTop - 5, 8, 3, gold); R(tex, px - 1, 6, 8, 2, goldDark);
            }
            R(tex, 4, 40, w - 8, 4, goldDark); R(tex, 4, 41, w - 8, 2, gold); R(tex, 4, 43, w - 8, 1, goldLit);
            DrawTaperedRoof(tex, 2, wallTop, w - 4, h - wallTop - 7, b.RoofColor, gold, 1213, (h - wallTop - 7) / 3, true, goldDark);

            // Arched upper ballroom windows with warm rose-gold glow & chandelier glints
            foreach (int wx in new[] { 18, 60, cx - 22, cx + 6, w - 76, w - 34 })
            {
                if (wx < 12 || wx + 16 > w - 12) continue;
                DrawGothicWindow(tex, wx, 47, 16, 22, velvetDark, gold, H("#fb7185"), goldLit, true, true);
                R(tex, wx + 6, 61, 4, 2, goldLit); P(tex, wx + 8, 63, Color.white);
            }
            foreach (int wx in new[] { 18, w - 36 })
                DrawGothicWindow(tex, wx, 13, 18, 23, velvetDark, gold, H("#f43f5e"), H("#fde68a"), true, true);

            // Grand velvet double doors + crimson carpet runner on steps
            DrawGrandEntrance(tex, cx, 32, 29, gold, velvetDark, goldLit, true, true);
            R(tex, cx - 9, 0, 18, 6, velvetCrim); R(tex, cx - 10, 0, 1, 6, gold); R(tex, cx + 9, 0, 1, 6, gold);

            // Ornate Crimson-and-Gold Marquee Canopy with glowing marquee bulb dots
            int mqW = Mathf.Min(82, w - 56), mqX = cx - mqW / 2, mqY = 34, mqH = 12;
            PixelDraw.FillRectBlend(tex, mqX + 2, mqY - 4, mqW - 4, 4, new Color(0.03f, 0.01f, 0.05f, 0.55f));
            R(tex, mqX - 1, mqY - 1, mqW + 2, mqH + 2, OutlineDark);
            PixelDraw.FillRectShaded(tex, mqX, mqY, mqW, mqH, velvetCrim, H("#e11d48"), H("#6b0d26"));
            O(tex, mqX, mqY, mqW, mqH, gold); O(tex, mqX + 1, mqY + 1, mqW - 2, mqH - 2, goldDark);
            FillTriangle(tex, cx - 14, mqY + mqH, cx + 14, mqY + mqH, cx, mqY + mqH + 7, gold);
            FillTriangle(tex, cx - 9, mqY + mqH + 1, cx + 9, mqY + mqH + 1, cx, mqY + mqH + 5, velvetCrim);
            C(tex, cx, mqY + mqH + 7, 2f, goldLit);
            for (int bx = mqX + 3; bx <= mqX + mqW - 4; bx += 5)
            {
                R(tex, bx, mqY + 1, 2, 2, goldLit); P(tex, bx, mqY + 2, Color.white);
                R(tex, bx, mqY + mqH - 3, 2, 2, goldLit);
                if (((bx - mqX) / 5) % 2 == 0) G(tex, bx + 1f, mqY + 2f, 5.5f, new Color(1f, 0.88f, 0.45f, 0.28f));
            }
            R(tex, cx - 22, mqY + 5, 44, 2, goldLit);
            R(tex, 2, wallTop - 2, w - 4, 3, gold); O(tex, 4, 0, w - 8, wallTop, OutlineDark);
        }

        // 2C. IMPRIMERIE NOCTURNE: Victorian brick-and-slate printworks with twin smoking
        // dark-brick chimneys, pitched skylight roof glowing pale yellow & arched iron-mullion windows.
        private static void DrawPrintshop(Texture2D tex, int w, int h, BuildingData b)
        {
            int wallTop = Mathf.Clamp(Mathf.RoundToInt(h * 0.60f), 54, h - 34), roofH = h - wallTop, cx = w / 2;
            Color slateDark = H("#1c202b"), stoneTrim = H("#7e8a9c"), iron = H("#141821");
            Color paleGlow = H("#fef08a"), gasWarm = H("#eab308");

            foreach (int chx in new[] { 14, w - 26 })
                DrawBrickChimney(tex, chx, wallTop - 2, h - 9, H("#47242c"), H("#6b3640"), slateDark, true, 1307 + chx);

            DrawStoneWallCourses(tex, 4, 6, w - 8, wallTop - 6, b.WallColor, 6, 12, 1301);
            R(tex, 2, 0, w - 4, 6, slateDark); R(tex, 2, 5, w - 4, 2, stoneTrim);
            R(tex, 4, 41, w - 8, 3, slateDark); R(tex, 4, 43, w - 8, 1, stoneTrim);
            for (int rx = 12; rx < w - 12; rx += 26) { R(tex, rx, 41, 4, 4, iron); P(tex, rx + 1, 42, stoneTrim); }

            // Pitched industrial skylight roof glowing pale yellow with dark iron mullions
            DrawTaperedRoof(tex, 2, wallTop, w - 4, roofH - 12, b.RoofColor, stoneTrim, 1319, 12, false, slateDark);
            int skyW = Mathf.Clamp(w - 58, 42, 84), skyH = Mathf.Clamp(roofH - 22, 14, 22);
            int skyX = cx - skyW / 2, skyY = wallTop + 8;
            R(tex, skyX - 2, skyY - 2, skyW + 4, skyH + 5, OutlineDark);
            R(tex, skyX - 1, skyY + skyH, skyW + 2, 3, slateDark); R(tex, skyX - 2, skyY + skyH + 2, skyW + 4, 2, stoneTrim);
            PixelDraw.FillRectShaded(tex, skyX, skyY, skyW, skyH, paleGlow, H("#fffbeb"), gasWarm);
            for (int mx = skyX + 8; mx < skyX + skyW - 2; mx += 8) R(tex, mx, skyY, 1, skyH, iron);
            R(tex, skyX, skyY + skyH / 2, skyW, 1, iron);
            G(tex, cx, skyY + skyH * 0.5f, skyW * 0.65f, new Color(1f, 0.96f, 0.62f, 0.22f));

            // Arched iron-mullion workshop windows
            int upH = Mathf.Max(14, wallTop - 52);
            foreach (int wx in new[] { 14, w - 38 })
            {
                DrawIronMullionWindow(tex, wx, 13, 24, 24, iron, stoneTrim, gasWarm, paleGlow);
                DrawIronMullionWindow(tex, wx + 2, 48, 20, upH, iron, stoneTrim, gasWarm, paleGlow);
            }
            DrawIronMullionWindow(tex, cx - 13, 48, 26, upH, iron, stoneTrim, gasWarm, paleGlow);

            // Heavy double timber doors with iron strap hinges & overhead gas sconce
            DrawGrandEntrance(tex, cx, 30, 30, stoneTrim, H("#2b1c18"), H("#94a3b8"), false, false);
            for (int hy = 12; hy <= 28; hy += 12)
            {
                R(tex, cx - 14, hy, 8, 2, iron); P(tex, cx - 12, hy, stoneTrim);
                R(tex, cx + 6, hy, 8, 2, iron); P(tex, cx + 11, hy, stoneTrim);
            }
            R(tex, cx - 3, 37, 6, 4, iron); R(tex, cx - 2, 38, 4, 2, paleGlow);
            G(tex, cx, 39f, 9f, new Color(1f, 0.92f, 0.55f, 0.32f));
            R(tex, 2, wallTop - 2, w - 4, 3, stoneTrim); O(tex, 4, 0, w - 8, wallTop, OutlineDark);
        }

        // 2D. CAFE DES BRUMES: Parisian/Victorian midnight bistro with crimson-and-cream striped
        // awning, warm orange storefront windows with candle silhouettes, iron cresting & hanging lantern.
        private static void DrawMistCafe(Texture2D tex, int w, int h, BuildingData b)
        {
            int wallTop = Mathf.Clamp(Mathf.RoundToInt(h * 0.65f), 48, h - 24), roofH = h - wallTop, cx = w / 2;
            Color woodDark = H("#36131f"), woodMid = H("#5c2234"), brass = H("#f59e0b"), cream = H("#fff1f2"), crim = H("#be123c");

            DrawStoneWallCourses(tex, 4, 5, w - 8, 38, b.WallColor, 6, 12, 1401);
            DrawStoneWallCourses(tex, 4, 43, w - 8, wallTop - 43, H("#632638"), 7, 14, 1409);
            R(tex, 2, 0, w - 4, 5, woodDark); R(tex, 2, 4, w - 4, 1, brass);
            foreach (int px in new[] { 5, cx - 18, cx + 14, w - 9 }) { R(tex, px, 5, 4, wallTop - 5, woodDark); R(tex, px, 5, 1, wallTop - 5, woodMid); }

            DrawTaperedRoof(tex, 2, wallTop, w - 4, roofH - 7, b.RoofColor, b.TrimColor, 1423, (roofH - 7) / 3, true, woodDark);
            int medY = wallTop + roofH / 2 - 2;
            C(tex, cx, medY, 8f, woodDark); C(tex, cx, medY, 6.2f, H("#fb923c")); C(tex, cx, medY, 4.2f, H("#fff7ed"));
            G(tex, cx, medY, 11f, new Color(1f, 0.65f, 0.30f, 0.30f));

            // Warm orange bistro storefront windows with silhouettes & candle warmth
            int winW = Mathf.Clamp((w - 58) / 2, 26, 48);
            foreach (int wx in new[] { 12, w - 12 - winW })
            {
                DrawGothicWindow(tex, wx, 11, winW, 27, woodDark, H("#d6a5a5"), H("#ea580c"), H("#ffedd5"), false, true);
                R(tex, wx + 6, 12, 2, 6, woodDark); R(tex, wx + winW - 9, 12, 2, 5, woodDark);
                R(tex, wx + winW / 2 - 1, 13, 2, 4, cream); R(tex, wx + winW / 2 - 1, 17, 2, 2, H("#fde047"));
                G(tex, wx + winW * 0.5f, 22f, winW * 0.55f, new Color(1f, 0.52f, 0.18f, 0.24f));
            }

            // Recessed bistro door with glowing panes + striped awning
            DrawGrandEntrance(tex, cx, 24, 28, woodMid, woodDark, brass, true, true);
            R(tex, cx - 7, 17, 5, 9, H("#fb923c")); R(tex, cx + 2, 17, 5, 9, H("#fb923c"));
            R(tex, cx - 6, 19, 3, 5, H("#fef3c7")); R(tex, cx + 3, 19, 3, 5, H("#fef3c7"));
            DrawStripedAwning(tex, 6, 40, w - 12, 13, crim, cream, brass, woodDark, 7);

            foreach (int ux in new[] { 22, cx - 8, w - 38 })
                DrawGothicWindow(tex, ux, 55, 16, Mathf.Max(10, wallTop - 58), woodDark, H("#d6a5a5"), H("#f97316"), H("#fef3c7"), true, true);

            // Tiny hanging wrought-iron cafe lantern on right bracket
            int lx = w - 14, ly = wallTop - 13;
            R(tex, lx - 2, ly + 9, 11, 2, OutlineDark); R(tex, lx + 6, ly + 5, 2, 4, OutlineDark);
            R(tex, lx + 4, ly, 6, 6, OutlineDark); R(tex, lx + 5, ly + 1, 4, 4, H("#fb923c")); R(tex, lx + 6, ly + 2, 2, 2, H("#fffbeb"));
            G(tex, lx + 7f, ly + 3f, 9f, new Color(1f, 0.72f, 0.30f, 0.36f));

            R(tex, 2, wallTop - 1, w - 4, 2, b.TrimColor); O(tex, 4, 0, w - 8, wallTop, OutlineDark);
        }

        // 2E. RESIDENCE ETUDIANTE: multi-story Victorian townhouse with wrought-iron Juliet balconies,
        // blooming crimson window flowerboxes, steep slate mansard roof with dormers & stone quoins.
        private static void DrawResidence(Texture2D tex, int w, int h, BuildingData b)
        {
            int wallTop = Mathf.Clamp(Mathf.RoundToInt(h * 0.67f), 52, h - 24), roofH = h - wallTop, cx = w / 2;
            Color stoneLit = H("#b8b2cf"), stoneShade = H("#6d6885"), frameDark = H("#1e1b33");

            DrawStoneWallCourses(tex, 4, 6, w - 8, wallTop - 6, b.WallColor, 7, 14, 1501);
            R(tex, 2, 0, w - 4, 6, H("#26273d")); R(tex, 2, 5, w - 4, 2, stoneLit);
            DrawCornerQuoins(tex, 4, w - 4, 7, wallTop - 2, stoneLit, stoneShade);
            R(tex, 4, 38, w - 8, 3, stoneLit); R(tex, 4, 37, w - 8, 1, OutlineDark);

            DrawTaperedRoof(tex, 2, wallTop, w - 4, roofH - 7, b.RoofColor, b.TrimColor, 1511, (roofH - 7) / 3, true, stoneShade);
            foreach (int dx in new[] { w / 3, (w * 2) / 3 })
                DrawDormerWindow(tex, dx, wallTop + 4, 22, 16, stoneLit, b.RoofColor, b.TrimColor, H("#fbbf24"), H("#fef3c7"));

            foreach (int wx in new[] { 18, 52, w - 70, w - 36 })
            {
                if (wx < 12 || wx + 18 > w - 12) continue;
                DrawGothicWindow(tex, wx, 13, 18, 21, frameDark, stoneLit, H("#f59e0b"), H("#fef3c7"), false, true);
                DrawFlowerbox(tex, wx - 1, 10, 20, 1530 + wx);
                DrawGothicWindow(tex, wx, 46, 18, 23, frameDark, stoneLit, H("#fbbf24"), H("#fffbeb"), false, true);
                DrawJulietBalcony(tex, wx - 3, 43, 24, 9);
                DrawFlowerbox(tex, wx + 1, 45, 16, 1560 + wx);
            }

            DrawGrandEntrance(tex, cx, 24, 28, stoneLit, H("#251b38"), H("#fde68a"), true, true);
            DrawGothicWindow(tex, cx - 9, 46, 18, 23, frameDark, stoneLit, H("#fde047"), H("#fffbeb"), true, true);
            DrawJulietBalcony(tex, cx - 13, 43, 26, 9);
            R(tex, 2, wallTop - 2, w - 4, 3, stoneLit); O(tex, 4, 0, w - 8, wallTop, OutlineDark);
        }

        // 2F. DORTOIRS VICTORIENS: collegiate red-brick rowhouse with twin pointed dormers,
        // ornate arched limestone doorway, glowing golden curtained windows & brick chimneys.
        private static void DrawVictorianDorms(Texture2D tex, int w, int h, BuildingData b)
        {
            int wallTop = Mathf.Clamp(Mathf.RoundToInt(h * 0.66f), 50, h - 26), roofH = h - wallTop, cx = w / 2;
            Color lime = H("#f2dec9"), limeShade = H("#a88974"), frame = H("#380e19");

            foreach (int chx in new[] { 16, w - 28 })
                DrawBrickChimney(tex, chx, wallTop, h - 7, H("#6b1f27"), limeShade, H("#b45309"), false, 1601 + chx);

            DrawStoneWallCourses(tex, 4, 6, w - 8, wallTop - 6, b.WallColor, 6, 12, 1609);
            R(tex, 2, 0, w - 4, 6, H("#47131c")); R(tex, 2, 5, w - 4, 2, lime);
            DrawCornerQuoins(tex, 4, w - 4, 7, wallTop - 2, lime, limeShade);
            R(tex, 4, 39, w - 8, 3, lime); R(tex, 4, 38, w - 8, 1, OutlineDark);
            for (int dx = 6; dx < w - 8; dx += 6) R(tex, dx, wallTop - 4, 3, 2, lime);

            DrawTaperedRoof(tex, 2, wallTop, w - 4, roofH - 4, b.RoofColor, lime, 1619, 12, false, frame);
            foreach (int dx in new[] { w / 4 + 4, (w * 3) / 4 - 4 })
                DrawDormerWindow(tex, dx, wallTop + 3, 26, 18, lime, b.RoofColor, H("#fde047"), H("#f59e0b"), H("#fef08a"));

            foreach (int wx in new[] { 18, 56, w - 76, w - 38 })
            {
                if (wx < 12 || wx + 20 > w - 12) continue;
                DrawGothicWindow(tex, wx, 13, 19, 22, frame, lime, H("#f59e0b"), H("#fef08a"), false, true);
                DrawGothicWindow(tex, wx, 46, 19, 23, frame, lime, H("#fbbf24"), H("#fef9c3"), false, true);
            }

            // Ornate arched limestone portal with keystone + Palladian window above
            R(tex, cx - 22, 6, 44, 34, limeShade); R(tex, cx - 20, 6, 40, 32, lime);
            PixelDraw.FillEllipse(tex, cx, 36, 20f, 9f, lime, false); R(tex, cx - 3, 41, 6, 5, H("#fff7ed"));
            DrawGrandEntrance(tex, cx, 28, 30, lime, H("#3d0f18"), H("#fde047"), true, true);
            DrawGothicWindow(tex, cx - 11, 47, 22, 22, frame, lime, H("#fbbf24"), H("#fffbeb"), true, true);

            DrawIvyCluster(tex, cx - 23, wallTop - 5, wallTop - 16, 1641, true);
            DrawIvyCluster(tex, cx + 23, wallTop - 5, wallTop - 16, 1647, true);
            R(tex, 2, wallTop - 2, w - 4, 3, lime); O(tex, 4, 0, w - 8, wallTop, OutlineDark);
        }

        // 2G. TOUR DE L'HORLOGE: landmark Victorian clocktower with tall stepped stone buttresses,
        // soaring dark-slate steeple with gold finial & HUGE glowing golden midnight clock face!
        private static void DrawClocktower(Texture2D tex, int w, int h, BuildingData b)
        {
            int wingTop = Mathf.Clamp(Mathf.RoundToInt(h * 0.44f), 42, 62);
            int belfryTop = Mathf.Clamp(Mathf.RoundToInt(h * 0.72f), wingTop + 26, h - 28), cx = w / 2;
            Color stoneDark = H("#1b2333"), stoneLit = H("#64748b"), gold = H("#fbbf24"), goldDark = H("#b45309");
            Color goldLit = H("#fef9c3"), slate = H("#162840"), slateLit = H("#334e73");

            // Flanking lower wings + lancet windows
            DrawStoneWallCourses(tex, 6, 5, w - 12, wingTop - 5, b.WallColor, 7, 14, 1701);
            R(tex, 4, 0, w - 8, 5, stoneDark); R(tex, 4, 4, w - 8, 2, stoneLit);
            DrawTaperedRoof(tex, 4, wingTop, w - 8, 12, slate, stoneLit, 1709, 6, false, stoneDark);
            R(tex, 4, wingTop - 2, w - 8, 3, stoneLit);
            foreach (int wx in new[] { 16, w - 32 })
                DrawGothicWindow(tex, wx, 13, 16, Mathf.Max(18, wingTop - 19), stoneDark, stoneLit, H("#f59e0b"), H("#fef08a"), true, false);

            // Central rising tower shaft + stepped stone buttresses + corner pinnacles
            int shaftHalf = Mathf.Clamp(w / 4 - 8, 28, 36), sL = cx - shaftHalf, sW = shaftHalf * 2;
            DrawStoneWallCourses(tex, sL, 5, sW, belfryTop - 5, PixelDraw.Tint(b.WallColor, stoneLit, 0.14f), 6, 12, 1721);
            int[] bTops = { wingTop + 8, belfryTop - 6 }, bWs = { 10, 6 };
            for (int step = 0; step < 2; step++)
            {
                int bw = bWs[step], bt = bTops[step], lx = sL - bw + step * 4, rx = sL + sW - step * 4;
                DrawStoneWallCourses(tex, lx, 5, bw, bt - 5, stoneDark, 6, 6, 1731 + step);
                DrawStoneWallCourses(tex, rx, 5, bw, bt - 5, stoneDark, 6, 6, 1737 + step);
                R(tex, lx - 1, bt, bw + 2, 2, stoneLit); R(tex, rx - 1, bt, bw + 2, 2, stoneLit);
                R(tex, lx, bt + 2, bw, 1, gold); R(tex, rx, bt + 2, bw, 1, gold);
            }
            foreach (int px in new[] { sL - 1, sL + sW - 5 })
            {
                R(tex, px, belfryTop, 6, 12, stoneLit);
                FillTriangle(tex, px - 1, belfryTop + 12, px + 7, belfryTop + 12, px + 3, belfryTop + 21, slate);
                R(tex, px + 2, belfryTop + 21, 2, 2, gold);
            }
            DrawGrandEntrance(tex, cx, 26, 28, stoneLit, stoneDark, gold, true, true);

            // Soaring dark-slate steeple rising at center with gold finial
            int spireTip = h - 7, spireSpan = Mathf.Max(14, spireTip - belfryTop);
            for (int py = belfryTop; py <= spireTip; py++)
            {
                float t = (py - belfryTop) / (float)spireSpan, halfW = Mathf.Lerp(shaftHalf - 2f, 1.5f, Mathf.Pow(t, 0.85f));
                int x0 = Mathf.RoundToInt(cx - halfW), x1 = Mathf.RoundToInt(cx + halfW);
                for (int px = x0; px <= x1; px++)
                {
                    float nx = (px - cx) / Mathf.Max(1f, halfW);
                    Color c = nx < -0.15f ? slateLit : (nx > 0.35f ? stoneDark : slate);
                    if ((py - belfryTop) % 5 == 0) c = PixelDraw.Shade(c, 0.78f);
                    if (px == x0 || px == x1) c = OutlineDark;
                    P(tex, px, py, c);
                }
            }
            R(tex, sL - 3, belfryTop - 2, sW + 6, 3, stoneLit); R(tex, sL - 2, belfryTop + 1, sW + 4, 2, gold);
            R(tex, cx, spireTip, 1, 6, goldLit); R(tex, cx - 2, spireTip + 3, 5, 1, gold);
            C(tex, cx, spireTip + 1, 2.2f, gold); P(tex, cx, spireTip + 6, Color.white);

            // HUGE glowing golden midnight clock face with Roman-tick rim, hands & golden radial glow
            int clockY = (wingTop + belfryTop) / 2 + 2;
            float clockR = Mathf.Clamp((belfryTop - wingTop) * 0.44f, 12f, 18f);
            G(tex, cx, clockY, clockR * 2.2f, new Color(1f, 0.78f, 0.25f, 0.36f), 2.1f);
            C(tex, cx, clockY, clockR + 3f, OutlineDark); C(tex, cx, clockY, clockR + 2f, goldDark); C(tex, cx, clockY, clockR + 0.8f, gold);
            C(tex, cx, clockY, clockR - 1f, gold); C(tex, cx, clockY, clockR - 2.6f, H("#fde68a")); C(tex, cx, clockY, clockR * 0.62f, goldLit);
            for (int hr = 0; hr < 12; hr++)
            {
                float ang = (90f - hr * 30f) * Mathf.Deg2Rad;
                float rIn = (hr % 3 == 0) ? (clockR - 4.5f) : (clockR - 3.2f), rOut = clockR - 1.5f;
                PixelDraw.DrawLine(tex, Mathf.RoundToInt(cx + Mathf.Cos(ang) * rIn), Mathf.RoundToInt(clockY + Mathf.Sin(ang) * rIn),
                    Mathf.RoundToInt(cx + Mathf.Cos(ang) * rOut), Mathf.RoundToInt(clockY + Mathf.Sin(ang) * rOut), OutlineDark, (hr % 3 == 0) ? 2 : 1);
            }
            float hAng = 105f * Mathf.Deg2Rad, mAng = 120f * Mathf.Deg2Rad;
            PixelDraw.DrawLine(tex, cx, clockY, Mathf.RoundToInt(cx + Mathf.Cos(hAng) * clockR * 0.52f), Mathf.RoundToInt(clockY + Mathf.Sin(hAng) * clockR * 0.52f), OutlineDark, 2);
            PixelDraw.DrawLine(tex, cx, clockY, Mathf.RoundToInt(cx + Mathf.Cos(mAng) * clockR * 0.76f), Mathf.RoundToInt(clockY + Mathf.Sin(mAng) * clockR * 0.76f), OutlineDark, 1);
            C(tex, cx, clockY, 2f, goldDark); P(tex, cx, clockY, Color.white);

            O(tex, 6, 0, w - 12, wingTop, OutlineDark); O(tex, sL, 5, sW, belfryTop - 5, OutlineDark);
        }

        // --- 3. SHARED VICTORIAN ARCHITECTURAL HELPERS ---
        private static void DrawCornerQuoins(Texture2D tex, int leftX, int rightX, int y0, int y1, Color light, Color shade)
        {
            for (int y = y0, idx = 0; y < y1 - 3; y += 5, idx++)
            {
                int qw = (idx % 2 == 0) ? 6 : 4;
                R(tex, leftX, y, qw, 4, light); R(tex, leftX, y, qw, 1, shade);
                R(tex, rightX - qw, y, qw, 4, light); R(tex, rightX - qw, y, qw, 1, shade);
            }
        }

        private static void DrawBrickChimney(Texture2D tex, int chx, int y0, int chTop, Color brick, Color cap, Color potOrTop, bool smoke, int seed)
        {
            DrawStoneWallCourses(tex, chx, y0, 12, chTop - y0, brick, 4, 6, seed);
            R(tex, chx - 1, chTop - 2, 14, 3, cap);
            if (smoke)
            {
                R(tex, chx - 2, chTop, 16, 2, potOrTop);
                PixelDraw.FillEllipse(tex, chx + 7f, chTop + 3.5f, 4.5f, 2.5f, new Color(0.68f, 0.74f, 0.85f, 0.36f), true);
                PixelDraw.FillEllipse(tex, chx + 11f, chTop + 6.5f, 5.5f, 2.5f, new Color(0.74f, 0.80f, 0.90f, 0.24f), true);
            }
            else { R(tex, chx + 2, chTop + 1, 3, 4, potOrTop); R(tex, chx + 7, chTop + 1, 3, 4, potOrTop); }
            O(tex, chx, y0, 12, chTop - y0, OutlineDark);
        }

        private static void DrawTaperedRoof(Texture2D tex, int x, int y, int w, int h, Color roofCol, Color trimCol, int seed, int maxInset, bool cresting, Color crestShade)
        {
            DrawRoofShingles(tex, x, y, w, h, roofCol, trimCol, seed);
            int cap = Mathf.Min(maxInset, w / 4);
            for (int dy = 0; dy < h; dy++)
            {
                int inset = Mathf.RoundToInt((dy / (float)Mathf.Max(1, h - 1)) * cap);
                if (inset > 0) { R(tex, 0, y + dy, x + inset, 1, Color.clear); R(tex, x + w - inset, y + dy, tex.width - (x + w - inset), 1, Color.clear); }
                P(tex, x + inset, y + dy, trimCol); P(tex, x + w - 1 - inset, y + dy, trimCol);
            }
            if (!cresting) return;
            int cy = y + h, cL = x + cap, cW = Mathf.Max(4, w - cap * 2);
            R(tex, cL, cy, cW, 2, OutlineDark); R(tex, cL, cy + 1, cW, 1, crestShade);
            for (int cx = cL + 2; cx < cL + cW - 2; cx += 5) { R(tex, cx, cy + 2, 1, 4, OutlineDark); P(tex, cx, cy + 6, trimCol); }
        }

        private static void DrawDormerWindow(Texture2D tex, int cx, int y, int w, int h, Color wallCol, Color roofCol, Color trimCol, Color glowBot, Color glowTop)
        {
            int x0 = cx - w / 2;
            R(tex, x0, y, w, h, wallCol); O(tex, x0, y, w, h, OutlineDark);
            DrawGothicWindow(tex, cx - (w / 2 - 4), y + 2, w - 8, h - 4, OutlineDark, PixelDraw.Shade(wallCol, 0.72f), glowBot, glowTop, false, true);
            FillTriangle(tex, x0 - 3, y + h, x0 + w + 3, y + h, cx, y + h + 10, roofCol);
            PixelDraw.DrawLine(tex, x0 - 3, y + h, cx, y + h + 10, trimCol, 2);
            PixelDraw.DrawLine(tex, x0 + w + 3, y + h, cx, y + h + 10, trimCol, 2);
        }

        private static void DrawStripedAwning(Texture2D tex, int x, int y, int w, int h, Color colA, Color colB, Color fringe, Color barCol, int stripeW)
        {
            Color aDark = PixelDraw.Shade(colA, 0.68f), bDark = PixelDraw.Shade(colB, 0.78f);
            PixelDraw.FillRectBlend(tex, x + 1, y - 3, w - 2, 3, new Color(0.03f, 0.01f, 0.05f, 0.45f));
            for (int ax = 0; ax < w; ax++)
            {
                bool isA = ((ax / stripeW) % 2) == 0;
                int local = ax % stripeW, scallop = (local == 0 || local == stripeW - 1) ? 1 : 0;
                for (int dy = scallop; dy < h; dy++)
                {
                    float t = dy / (float)Mathf.Max(1, h - 1);
                    Color c = isA ? Color.Lerp(aDark, colA, t) : Color.Lerp(bDark, colB, t);
                    if (dy == scallop) c = OutlineDark;
                    else if (dy == scallop + 1) c = fringe;
                    else if (dy == h - 1) c = PixelDraw.Tint(c, Color.white, 0.16f);
                    P(tex, x + ax, y + dy, c);
                }
            }
            R(tex, x - 1, y + h, w + 2, 2, barCol);
        }

        private static void DrawBookshopBayWindow(Texture2D tex, int x, int y, int w, int h, Color oak, Color sill)
        {
            R(tex, x - 2, y - 2, w + 4, h + 4, OutlineDark); R(tex, x - 1, y - 1, w + 2, h + 2, oak);
            PixelDraw.FillRectShaded(tex, x, y, w, h, H("#fbbf24"), H("#fef3c7"), H("#d97706"));
            Color shelf = H("#451a12");
            Color[] spines = { H("#9f1239"), H("#1e3a5f"), H("#14532d"), H("#78350f") };
            for (int sy = y + 4; sy < y + h - 4; sy += 7)
            {
                R(tex, x + 2, sy, w - 4, 1, shelf);
                for (int bx = x + 3; bx < x + w - 4; bx += 3)
                {
                    float r = PixelDraw.Hash01(bx, sy, 1187);
                    if (r < 0.18f) continue;
                    R(tex, bx, sy + 1, 2, r > 0.65f ? 5 : 4, spines[(int)(r * 16f) % spines.Length]);
                }
            }
            int third = w / 3;
            R(tex, x + third, y, 2, h, oak); R(tex, x + w - third - 1, y, 2, h, oak); R(tex, x, y + h / 2, w, 1, oak);
            P(tex, x + 3, y + h - 4, Color.white);
            R(tex, x - 3, y - 3, w + 6, 3, sill); R(tex, x - 3, y - 3, w + 6, 1, OutlineDark);
            G(tex, x + w * 0.5f, y + h * 0.45f, w * 0.65f, new Color(1f, 0.68f, 0.20f, 0.24f));
        }

        private static void DrawIronMullionWindow(Texture2D tex, int x, int y, int w, int h, Color iron, Color sill, Color glowBot, Color glowTop)
        {
            DrawGothicWindow(tex, x, y, w, h, iron, sill, glowBot, glowTop, true, false);
            R(tex, x + w / 4, y, 1, h - 4, iron); R(tex, x + (w * 3) / 4, y, 1, h - 4, iron);
        }

        private static void DrawJulietBalcony(Texture2D tex, int x, int y, int w, int h)
        {
            Color ironLit = H("#64748b");
            R(tex, x, y, w, 2, OutlineDark); R(tex, x, y + h - 2, w, 2, OutlineDark); R(tex, x + 1, y + h - 1, w - 2, 1, ironLit);
            for (int rx = x + 1; rx < x + w - 1; rx += 4)
            {
                R(tex, rx, y + 2, 1, h - 4, OutlineDark);
                if (((rx - x) / 4) % 2 == 0) P(tex, rx + 2, y + h / 2, ironLit);
            }
        }

        private static void DrawFlowerbox(Texture2D tex, int x, int y, int w, int seed)
        {
            Color leaf = H("#166534"), leafLit = H("#22c55e"), rose = H("#e11d48"), blush = H("#fda4af");
            R(tex, x, y, w, 3, H("#3d1c24")); O(tex, x, y, w, 3, OutlineDark);
            for (int fx = x + 1; fx < x + w - 1; fx += 2)
            {
                R(tex, fx, y + 3, 2, 2, leaf);
                if (PixelDraw.Hash01(fx, y, seed) > 0.42f) { P(tex, fx, y + 4, rose); P(tex, fx + 1, y + 5, blush); }
                else P(tex, fx, y + 4, leafLit);
            }
        }

        // --- 4. BESPOKE RECT OBSTACLES ("patio_wall", "stone_wall") ---
        private static void DrawPatioWall(Texture2D tex, int w, int h, MapObstacleRect obs)
        {
            Color brick = obs.PrimaryColor, iron = H("#181624"), ironLit = H("#475569");
            Color lime = H("#cbd5e1"), limeShade = H("#64748b"), brass = H("#f59e0b"), core = H("#fef9c3");

            PixelDraw.FillRectBlend(tex, 1, 0, w - 2, 3, new Color(0.02f, 0.01f, 0.05f, 0.48f));
            int dwarfH = Mathf.Clamp(h / 2 - 1, 6, 10), copeY = 2 + dwarfH, railTop = h - 3;
            DrawStoneWallCourses(tex, 3, 2, w - 6, dwarfH, brick, 3, 7, 2101);
            R(tex, 2, copeY, w - 4, 2, lime); R(tex, 2, copeY, w - 4, 1, limeShade);

            // Wrought-iron spear-tip railings above coping
            int railH = Mathf.Max(2, railTop - (copeY + 2));
            R(tex, 4, railTop - 1, w - 8, 2, iron); R(tex, 4, railTop, w - 8, 1, ironLit);
            for (int rx = 10; rx < w - 10; rx += 5)
            {
                R(tex, rx, copeY + 2, 1, railH, iron); P(tex, rx, railTop + 1, ironLit);
                if (rx + 2 < w - 10 && railH >= 4) P(tex, rx + 2, copeY + 3, ironLit);
            }

            // Brick corner piers topped with limestone caps & glowing brass lantern spheres
            int pierW = Mathf.Min(8, w / 5);
            foreach (int px in new[] { 2, w - 2 - pierW })
            {
                DrawStoneWallCourses(tex, px, 2, pierW, h - 7, PixelDraw.Shade(brick, 0.90f), 3, 6, 2113 + px);
                R(tex, px - 1, h - 6, pierW + 2, 2, lime); O(tex, px, 2, pierW, h - 7, OutlineDark);
                int lx = px + pierW / 2, ly = h - 3;
                R(tex, lx - 2, ly - 1, 4, 3, brass); R(tex, lx - 1, ly, 2, 2, core);
                G(tex, lx, ly + 0.5f, 5.5f, new Color(1f, 0.78f, 0.30f, 0.36f));
            }
            for (int ix = 14; ix < w - 14; ix += 18)
            {
                R(tex, ix, copeY - 2, 3, 2, H("#166534")); P(tex, ix + 1, copeY - 1, H("#22c55e"));
                if ((ix / 18) % 2 == 0) P(tex, ix + 2, copeY - 2, H("#e11d48"));
            }
            O(tex, 2, 2, w - 4, copeY - 1, OutlineDark);
        }

        private static void DrawUrbanStoneWall(Texture2D tex, int w, int h, MapObstacleRect obs)
        {
            Color stone = obs.PrimaryColor, dark = PixelDraw.Shade(stone, 0.58f);
            Color lit = PixelDraw.Tint(obs.TrimColor, Color.white, 0.10f), moss = H("#22543d"), mossLit = H("#38805c"), iron = H("#141521");

            PixelDraw.FillRectBlend(tex, 1, 0, w - 2, 3, new Color(0.02f, 0.01f, 0.05f, 0.48f));
            if (w >= h)
            {
                DrawStoneWallCourses(tex, 2, 2, w - 4, h - 6, stone, 5, 11, 2201);
                for (int px = 11; px < w - 15; px += 12)
                {
                    int ph = Mathf.Max(4, h - 11);
                    R(tex, px, 4, 7, ph, dark); O(tex, px, 4, 7, ph, PixelDraw.Shade(stone, 0.75f));
                }
                for (int mx = 6; mx < w - 6; mx += 9)
                    if (PixelDraw.Hash01(mx, h, 2213) > 0.45f) { R(tex, mx, 3, 3, 2, moss); P(tex, mx + 1, 4, mossLit); }
                R(tex, 1, h - 5, w - 2, 3, lit); R(tex, 1, h - 5, w - 2, 1, dark);
                R(tex, 2, 2, 6, h - 5, lit); R(tex, w - 8, 2, 6, h - 5, lit);
                for (int ix = 9; ix < w - 9; ix += 4) R(tex, ix, h - 2, 1, 2, iron);
                O(tex, 2, 2, w - 4, h - 5, OutlineDark);
            }
            else
            {
                DrawStoneWallCourses(tex, 3, 2, w - 6, h - 4, stone, 7, 8, 2237);
                R(tex, 2, 2, 2, h - 4, dark); R(tex, w - 4, 2, 2, h - 4, lit);
                for (int py = 9; py < h - 9; py += 10)
                {
                    R(tex, 6, py, w - 12, 5, dark); R(tex, 7, py + 1, w - 14, 3, iron);
                    if (PixelDraw.Hash01(py, w, 2243) > 0.45f) { R(tex, 4, py + 5, 3, 2, moss); P(tex, 5, py + 6, mossLit); }
                }
                R(tex, 2, 2, w - 4, 6, lit); R(tex, 2, h - 8, w - 4, 6, lit); O(tex, 2, 2, w - 4, h - 4, OutlineDark);
            }
        }

        // --- 5. SEAMLESS 64x64 GROUND TILES ("wet_cobble", "sidewalk") ---
        private static Sprite CreateWetCobbleTile()
        {
            const int S = 64;
            Texture2D tex = PixelDraw.CreateBlank(S, S, FilterMode.Point, TextureWrapMode.Repeat);
            Color mortar = H("#090d16"), s0 = H("#161d2c"), s1 = H("#1e273a"), s2 = H("#26324a"), s3 = H("#2f3d59");
            Color moonSpec = H("#6e88b8"), moonBright = H("#9ab4e0"), amberRefl = H("#8a5832"), amberGlint = H("#c48447");

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    int arcY = ((x % 16) >= 4 && (x % 16) <= 11) ? 1 : 0;
                    int sy = Mod(y + arcY, S), row = sy / 8, ly = sy % 8;
                    int sx = Mod(x + ((row % 2 == 0) ? 0 : 4), S), col = sx / 8, lx = sx % 8;
                    if (ly == 0 || lx == 0 || ((lx == 1 || lx == 7) && (ly == 1 || ly == 7))) { tex.SetPixel(x, y, mortar); continue; }

                    float h = PixelDraw.Hash01(col, row, 3109), wet = ValueNoiseWrap(x, y, S, 16, 3119);
                    Color c = h < 0.28f ? s0 : (h < 0.62f ? s1 : (h < 0.85f ? s2 : s3));
                    if (ly == 1) c = PixelDraw.Shade(c, 0.78f);
                    else if (ly == 6 && lx >= 2 && lx <= 6)
                    {
                        if (wet > 0.56f && h > 0.45f) c = (lx == 3 || lx == 4) ? moonBright : moonSpec;
                        else if (wet < 0.34f && h > 0.64f) c = (lx == 4) ? amberGlint : amberRefl;
                        else c = PixelDraw.Tint(c, moonSpec, 0.25f);
                    }
                    else if (ly == 5 && lx == 2 && wet > 0.66f) c = moonSpec;
                    else if (ly == 4 && lx == 5 && wet < 0.28f && h > 0.72f) c = amberRefl;
                    tex.SetPixel(x, y, c);
                }
            }
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
        }

        private static Sprite CreateSidewalkTile()
        {
            const int S = 64;
            Texture2D tex = PixelDraw.CreateBlank(S, S, FilterMode.Point, TextureWrapMode.Repeat);
            Color seam = H("#13121f"), p0 = H("#2c293a"), p1 = H("#353145"), p2 = H("#3e3a50");
            Color hiBevel = H("#55506b"), loBevel = H("#211f2e"), sheen = H("#6b698a");

            for (int y = 0; y < S; y++)
            {
                int row = y / 16, ly = y % 16, xOff = (row % 2 == 0) ? 0 : 8;
                for (int x = 0; x < S; x++)
                {
                    int sx = Mod(x + xOff, S), col = sx / 16, lx = sx % 16;
                    if (lx == 0 || ly == 0) { tex.SetPixel(x, y, seam); continue; }

                    float slabH = PixelDraw.Hash01(col, row, 3203), grain = PixelDraw.Hash01(x, y, 3209);
                    float damp = ValueNoiseWrap(x, y, S, 16, 3217);
                    Color c = slabH < 0.34f ? p0 : (slabH < 0.72f ? p1 : p2);
                    if (ly == 15 || lx == 1) c = hiBevel;
                    else if (ly == 1 || lx == 15) c = loBevel;
                    else
                    {
                        if (grain > 0.86f) c = PixelDraw.Tint(c, hiBevel, 0.35f);
                        else if (grain < 0.10f) c = loBevel;
                        if (slabH > 0.76f && lx >= 4 && lx <= 10 && ly == 6 + (lx - 4) / 2) c = loBevel;
                        if (damp > 0.68f && ly >= 11 && ly <= 13 && grain > 0.45f) c = Color.Lerp(c, sheen, 0.45f);
                    }
                    tex.SetPixel(x, y, c);
                }
            }
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
        }

        // --- 6. MUSEUM-GRADE VICTORIAN URBAN PROPS ---
        private static Sprite CreateDoubleLamp()
        {
            Texture2D tex = PixelDraw.CreateBlank(38, 52);
            Color ironDark = H("#141220"), ironMid = H("#28253d"), ironLit = H("#5c5a7a");
            Color brass = H("#d97706"), warm = H("#f59e0b"), gold = H("#fef08a"), core = H("#fffbeb");

            DrawSoftOvalShadow(tex, 19f, 3.5f, 8f, 2.8f, 0.46f);
            R(tex, 14, 3, 10, 4, ironDark); R(tex, 15, 4, 8, 3, ironMid);
            R(tex, 16, 7, 6, 4, ironMid); R(tex, 16, 7, 2, 4, ironLit); R(tex, 15, 11, 8, 2, ironDark);
            R(tex, 17, 13, 4, 24, ironMid); R(tex, 17, 13, 1, 24, ironLit); R(tex, 20, 13, 1, 24, ironDark);
            R(tex, 16, 22, 6, 2, brass); R(tex, 16, 33, 6, 2, brass);
            R(tex, 18, 37, 2, 7, ironMid); P(tex, 18, 44, brass);
            R(tex, 7, 35, 24, 2, ironDark); R(tex, 8, 36, 22, 1, ironLit);
            PixelDraw.DrawLine(tex, 17, 30, 11, 35, ironMid, 1); PixelDraw.DrawLine(tex, 21, 30, 27, 35, ironMid, 1);

            foreach (int gx in new[] { 9, 29 })
            {
                R(tex, gx - 2, 37, 4, 2, brass);
                PixelDraw.FillEllipse(tex, gx, 42, 4.4f, 4.8f, warm, false);
                PixelDraw.FillEllipse(tex, gx, 42, 3.0f, 3.5f, gold, false);
                PixelDraw.FillEllipse(tex, gx, 42.5f, 1.6f, 2.0f, core, false);
                R(tex, gx - 4, 41, 1, 4, ironDark); R(tex, gx + 3, 41, 1, 4, ironDark);
                R(tex, gx - 4, 46, 8, 2, ironDark); R(tex, gx - 2, 48, 4, 2, ironMid); P(tex, gx, 50, brass);
            }
            PixelDraw.AddPixelOutline(tex, OutlineDark, 4);
            G(tex, 9f, 42f, 9f, new Color(1f, 0.72f, 0.28f, 0.38f));
            G(tex, 29f, 42f, 9f, new Color(1f, 0.72f, 0.28f, 0.38f));
            return PixelDraw.ToSprite(tex, 18f, new Vector2(0.5f, 0.08f));
        }

        private static Sprite CreateVintageCarriage()
        {
            Texture2D tex = PixelDraw.CreateBlank(58, 38);
            Color plumDark = H("#1c0a1e"), plumMid = H("#331438"), plumLit = H("#592461");
            Color brass = H("#eab308"), brassDark = H("#92400e"), winBot = H("#f59e0b"), winTop = H("#fef3c7"), curtain = H("#881337");

            DrawSoftOvalShadow(tex, 29f, 4.5f, 23f, 4.2f, 0.52f);
            R(tex, 10, 9, 38, 3, plumDark);
            PixelDraw.FillRectShaded(tex, 9, 12, 31, 17, plumMid, plumLit, plumDark); R(tex, 11, 28, 27, 3, plumLit);
            R(tex, 12, 31, 25, 1, brass); P(tex, 14, 32, brass); P(tex, 34, 32, brass);
            R(tex, 40, 12, 9, 10, plumDark); R(tex, 41, 19, 6, 4, plumMid); R(tex, 47, 15, 2, 8, brassDark);
            R(tex, 9, 17, 31, 1, brass); R(tex, 24, 12, 1, 16, plumDark); R(tex, 26, 15, 2, 2, brass);

            foreach (int wx in new[] { 12, 27 })
            {
                R(tex, wx - 1, 18, 11, 9, plumDark);
                PixelDraw.FillRectShaded(tex, wx, 19, 9, 7, winBot, winTop, H("#d97706"));
                R(tex, wx, 21, 2, 5, curtain); R(tex, wx + 7, 21, 2, 5, curtain); P(tex, wx + 3, 24, Color.white);
            }
            DrawSpokedWheel(tex, 16, 9, 6.2f, plumDark, brassDark, brass);
            DrawSpokedWheel(tex, 41, 8, 5.2f, plumDark, brassDark, brass);

            R(tex, 48, 20, 4, 5, brassDark); R(tex, 49, 21, 3, 3, winTop);
            R(tex, 6, 21, 3, 4, brassDark); R(tex, 6, 22, 2, 2, H("#fb7185"));
            PixelDraw.AddPixelOutline(tex, OutlineDark, 4);
            G(tex, 51f, 22.5f, 7f, new Color(1f, 0.85f, 0.42f, 0.38f));
            G(tex, 24f, 22f, 10f, new Color(1f, 0.72f, 0.26f, 0.22f));
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.14f));
        }

        private static void DrawSpokedWheel(Texture2D tex, int cx, int cy, float r, Color tire, Color rim, Color hub)
        {
            C(tex, cx, cy, r, tire); C(tex, cx, cy, r - 1.3f, rim); C(tex, cx, cy, r - 2.3f, new Color(0.06f, 0.03f, 0.10f, 0.88f));
            int ir = Mathf.RoundToInt(r - 1.5f), d = Mathf.RoundToInt(ir * 0.7f);
            PixelDraw.DrawLine(tex, cx - ir, cy, cx + ir, cy, rim, 1); PixelDraw.DrawLine(tex, cx, cy - ir, cx, cy + ir, rim, 1);
            PixelDraw.DrawLine(tex, cx - d, cy - d, cx + d, cy + d, rim, 1); PixelDraw.DrawLine(tex, cx - d, cy + d, cx + d, cy - d, rim, 1);
            C(tex, cx, cy, 1.5f, hub);
        }

        private static Sprite CreateKiosk()
        {
            Texture2D tex = PixelDraw.CreateBlank(40, 48);
            Color gDark = H("#0f2e2b"), gMid = H("#1a4d46"), gLit = H("#2f7a6e");
            Color goldDark = H("#a16207"), gold = H("#eab308"), goldLit = H("#fef08a");

            DrawSoftOvalShadow(tex, 20f, 4f, 14f, 4f, 0.48f);
            R(tex, 8, 4, 24, 4, gDark); R(tex, 9, 5, 22, 3, gMid); R(tex, 8, 8, 24, 1, gold);
            R(tex, 10, 9, 20, 20, gDark); R(tex, 11, 9, 18, 20, gMid); R(tex, 11, 9, 3, 20, gLit);

            // Colorful Parisian vintage playbills plastered on drum
            R(tex, 12, 11, 7, 10, H("#fef3c7")); R(tex, 12, 19, 7, 2, H("#be123c")); R(tex, 13, 15, 5, 1, gDark); R(tex, 13, 13, 4, 1, goldDark);
            R(tex, 21, 12, 7, 9, H("#fda4af")); R(tex, 21, 19, 7, 2, H("#3b0764")); R(tex, 22, 15, 5, 2, H("#fff1f2"));
            R(tex, 16, 22, 8, 6, H("#fde68a")); R(tex, 17, 26, 6, 1, H("#9f1239")); R(tex, 17, 24, 5, 1, gDark);

            // Gilded scalloped frieze + ribbed emerald cupola + spire
            R(tex, 6, 28, 28, 4, goldDark); R(tex, 6, 30, 28, 2, gold);
            for (int fx = 7; fx < 33; fx += 4) R(tex, fx, 27, 2, 2, goldLit);
            PixelDraw.FillEllipse(tex, 20f, 33f, 13f, 7.5f, gMid, false);
            PixelDraw.FillEllipse(tex, 17f, 35f, 7.5f, 4.5f, gLit, false);
            PixelDraw.DrawLine(tex, 20, 32, 20, 40, gold, 1);
            PixelDraw.DrawLine(tex, 13, 32, 17, 39, gDark, 1); PixelDraw.DrawLine(tex, 27, 32, 23, 39, gDark, 1);
            C(tex, 20, 41, 2.2f, gold); R(tex, 19, 42, 2, 5, goldLit); P(tex, 20, 47, Color.white);

            PixelDraw.AddPixelOutline(tex, OutlineDark, 4);
            G(tex, 20f, 26f, 10f, new Color(1f, 0.84f, 0.45f, 0.24f));
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.12f));
        }

        private static Sprite CreateStreetCart()
        {
            Texture2D tex = PixelDraw.CreateBlank(44, 32);
            Color wDark = H("#361914"), wMid = H("#592d22"), wLit = H("#7c4334");
            Color crim = H("#be123c"), cream = H("#fff1f2"), brass = H("#eab308");

            DrawSoftOvalShadow(tex, 22f, 4f, 16f, 3.6f, 0.46f);
            PixelDraw.DrawLine(tex, 4, 14, 9, 12, wMid, 2); R(tex, 33, 5, 2, 6, wDark);
            R(tex, 9, 9, 27, 9, wMid); R(tex, 9, 16, 27, 2, wLit); R(tex, 9, 12, 27, 1, wDark); R(tex, 9, 9, 27, 1, wDark);
            R(tex, 9, 9, 2, 9, brass); R(tex, 34, 9, 2, 9, brass);

            for (int rx = 10; rx <= 23; rx += 3) { R(tex, rx, 17, 3, 3, H("#166534")); R(tex, rx, 19, 3, 2, H("#e11d48")); P(tex, rx + 1, 20, H("#fda4af")); }
            R(tex, 25, 18, 9, 2, H("#1e3a5f")); R(tex, 26, 20, 8, 2, H("#881337")); R(tex, 27, 22, 6, 2, H("#fef3c7"));
            R(tex, 25, 19, 1, 1, brass); R(tex, 26, 21, 1, 1, brass);
            R(tex, 10, 18, 1, 7, brass); R(tex, 34, 18, 1, 7, brass);
            DrawStripedAwning(tex, 6, 23, 33, 7, crim, cream, brass, wDark, 4);
            R(tex, 35, 19, 3, 4, H("#fde047")); P(tex, 36, 21, Color.white);
            DrawSpokedWheel(tex, 17, 8, 5.2f, OutlineDark, wMid, brass);

            PixelDraw.AddPixelOutline(tex, OutlineDark, 4);
            G(tex, 36f, 21f, 6.5f, new Color(1f, 0.78f, 0.30f, 0.36f));
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.14f));
        }

        private static Sprite CreateSteamGrate()
        {
            Texture2D tex = PixelDraw.CreateBlank(28, 18);
            Color ironDark = H("#121622"), ironMid = H("#242b3d"), ironLit = H("#4b5875"), abyss = H("#06080e");

            R(tex, 2, 2, 24, 13, ironDark); R(tex, 3, 3, 22, 11, ironMid);
            R(tex, 3, 13, 22, 1, ironLit); R(tex, 3, 3, 1, 11, ironLit);
            P(tex, 4, 4, ironLit); P(tex, 23, 4, ironLit); P(tex, 4, 12, ironLit); P(tex, 23, 12, ironLit);
            for (int gx = 5; gx <= 21; gx += 3) { R(tex, gx, 4, 2, 9, abyss); P(tex, gx + 2, 12, ironLit); }
            R(tex, 4, 8, 20, 1, ironMid); O(tex, 2, 2, 24, 13, OutlineDark);

            // Soft layered moonlit mist / steam glow rising gently from the grate
            PixelDraw.FillEllipse(tex, 14f, 9.5f, 9.5f, 4.8f, new Color(0.76f, 0.85f, 0.98f, 0.22f), true);
            PixelDraw.FillEllipse(tex, 12f, 11.5f, 6.5f, 3.6f, new Color(0.86f, 0.92f, 1.00f, 0.24f), true);
            PixelDraw.FillEllipse(tex, 16.5f, 12.0f, 5.0f, 3.0f, new Color(0.82f, 0.90f, 1.00f, 0.20f), true);
            G(tex, 14f, 10.5f, 10f, new Color(0.78f, 0.88f, 1.00f, 0.22f));
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
        }
    }
}
