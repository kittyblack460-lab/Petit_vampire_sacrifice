using UnityEngine;
using static CrimsonCampus.EnvSpriteShared;

namespace CrimsonCampus
{
    /// <summary>
    /// Seamless ground tiles and bespoke rectangular architectural/nature obstacles
    /// for the Crimson Campus map variants. All generated procedurally and cached.
    /// </summary>
    internal static class EnvMapVariantTiles
    {
        public static Sprite GetGroundTileSprite(string kind)
        {
            if (string.IsNullOrEmpty(kind) || kind == "grass")
                return EnvTerrainSprites.GetGrassTileSprite();
            if (kind == "cobble")
                return EnvTerrainSprites.GetCobbleTileSprite(false);
            if (kind == "plaza")
                return EnvTerrainSprites.GetCobbleTileSprite(true);
            if (kind == "kerb_h")
                return EnvTerrainSprites.GetPathBorderSprite(true);
            if (kind == "kerb_v")
                return EnvTerrainSprites.GetPathBorderSprite(false);

            Sprite artTile = EnvCloisterArt.TryGetGroundTileSprite(kind)
                ?? EnvAlleysArt.TryGetGroundTileSprite(kind)
                ?? EnvBallroomArt.TryGetGroundTileSprite(kind);
            if (artTile != null) return artTile;

            string key = "env_vartile_" + kind;
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Sprite sp;
            switch (kind)
            {
                case "marble_checker": sp = CreateMarbleCheckerTile(); break;
                case "crimson_carpet": sp = CreateCrimsonCarpetTile(); break;
                case "water_pond": sp = CreateWaterPondTile(); break;
                case "gravel": sp = CreateGravelTile(); break;
                case "wet_cobble": sp = CreateWetCobbleTile(); break;
                case "sidewalk": sp = CreateSidewalkTile(); break;
                case "dark_soil": sp = CreateDarkSoilTile(); break;
                case "wood_pier": sp = CreateWoodPierTile(); break;
                default: return EnvTerrainSprites.GetCobbleTileSprite(false);
            }

            SpriteCache[key] = sp;
            return sp;
        }

        private static Sprite CreateMarbleCheckerTile()
        {
            const int S = 64;
            Texture2D tex = PixelDraw.CreateBlank(S, S, FilterMode.Point, TextureWrapMode.Repeat);
            Color darkA = PixelDraw.Hex("#16101c");
            Color darkB = PixelDraw.Hex("#1e1627");
            Color darkVein = PixelDraw.Hex("#2e223a");
            Color lightA = PixelDraw.Hex("#473a4c");
            Color lightB = PixelDraw.Hex("#58495e");
            Color lightVein = PixelDraw.Hex("#6d5c74");
            Color grout = PixelDraw.Hex("#0b0710");

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    int tx = x / 16;
                    int ty = y / 16;
                    int lx = x % 16;
                    int ly = y % 16;
                    if (lx == 0 || ly == 0)
                    {
                        tex.SetPixel(x, y, grout);
                        continue;
                    }
                    bool isLight = ((tx + ty) & 1) == 0;
                    float n = PixelDraw.Hash01(x, y, 71);
                    bool vein = ((x + y * 2) % 13 == 0 && n > 0.58f);
                    if (isLight)
                        tex.SetPixel(x, y, vein ? lightVein : (n > 0.52f ? lightB : lightA));
                    else
                        tex.SetPixel(x, y, vein ? darkVein : (n > 0.55f ? darkB : darkA));
                }
            }
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
        }

        private static Sprite CreateCrimsonCarpetTile()
        {
            const int S = 64;
            Texture2D tex = PixelDraw.CreateBlank(S, S, FilterMode.Point, TextureWrapMode.Repeat);
            Color baseRed = PixelDraw.Hex("#6b1024");
            Color midRed = PixelDraw.Hex("#84162e");
            Color darkRed = PixelDraw.Hex("#4c0a19");
            Color gold = PixelDraw.Hex("#d4a448");
            Color goldDark = PixelDraw.Hex("#99722d");

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float n = PixelDraw.Hash01(x, y, 131);
                    Color c = n > 0.65f ? midRed : (n < 0.25f ? darkRed : baseRed);
                    // Subtle gothic diamond weave
                    int dx = Mathf.Abs((x % 16) - 8);
                    int dy = Mathf.Abs((y % 16) - 8);
                    if (dx + dy == 6) c = darkRed;
                    else if (dx + dy == 5) c = midRed;
                    // Gold trim along top and bottom borders of tile
                    if (y == 1 || y == 2 || y == S - 2 || y == S - 3)
                        c = ((x / 2) % 2 == 0) ? gold : goldDark;
                    else if (y == 0 || y == S - 1)
                        c = darkRed;
                    tex.SetPixel(x, y, c);
                }
            }
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
        }

        private static Sprite CreateWaterPondTile()
        {
            const int S = 64;
            Texture2D tex = PixelDraw.CreateBlank(S, S, FilterMode.Point, TextureWrapMode.Repeat);
            Color deep = PixelDraw.Hex("#0c1c2e");
            Color mid = PixelDraw.Hex("#132b44");
            Color sheen = PixelDraw.Hex("#1e4266");
            Color moon = PixelDraw.Hex("#5b8fb8");

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float w = ValueNoiseWrap(x, y, S, 16, 17);
                    float r = ValueNoiseWrap(x * 2, y, S, 8, 53);
                    Color c = w < 0.42f ? deep : (w < 0.72f ? mid : sheen);
                    if (r > 0.76f && (y % 4 == 0)) c = moon;
                    tex.SetPixel(x, y, c);
                }
            }
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
        }

        private static Sprite CreateGravelTile()
        {
            const int S = 64;
            Texture2D tex = PixelDraw.CreateBlank(S, S, FilterMode.Point, TextureWrapMode.Repeat);
            Color g0 = PixelDraw.Hex("#2a2632");
            Color g1 = PixelDraw.Hex("#35303f");
            Color g2 = PixelDraw.Hex("#433d4e");
            Color pebble = PixelDraw.Hex("#585166");

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float n = PixelDraw.Hash01(x, y, 211);
                    float m = ValueNoiseWrap(x, y, S, 8, 223);
                    Color c = m < 0.4f ? g0 : (m < 0.75f ? g1 : g2);
                    if (n > 0.88f) c = pebble;
                    else if (n < 0.12f) c = g0;
                    tex.SetPixel(x, y, c);
                }
            }
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
        }

        private static Sprite CreateWetCobbleTile()
        {
            const int S = 64;
            Texture2D tex = PixelDraw.CreateBlank(S, S, FilterMode.Point, TextureWrapMode.Repeat);
            Color mortar = PixelDraw.Hex("#0d111a");
            Color s0 = PixelDraw.Hex("#1b2232");
            Color s1 = PixelDraw.Hex("#252e42");
            Color s2 = PixelDraw.Hex("#313c54");
            Color glint = PixelDraw.Hex("#647aa3");

            for (int y = 0; y < S; y++)
            {
                int row = y / 8;
                int ly = y % 8;
                int xOff = (row % 2) * 6;
                for (int x = 0; x < S; x++)
                {
                    int sx = (x + xOff) % S;
                    int colIdx = sx / 12;
                    int lx = sx % 12;
                    if (ly == 0 || lx == 0)
                    {
                        tex.SetPixel(x, y, mortar);
                        continue;
                    }
                    float h = PixelDraw.Hash01(colIdx, row, 307);
                    Color c = h < 0.35f ? s0 : (h < 0.72f ? s1 : s2);
                    if (ly == 6 && lx > 1 && lx < 9 && h > 0.52f) c = glint;
                    tex.SetPixel(x, y, c);
                }
            }
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
        }

        private static Sprite CreateSidewalkTile()
        {
            const int S = 64;
            Texture2D tex = PixelDraw.CreateBlank(S, S, FilterMode.Point, TextureWrapMode.Repeat);
            Color seam = PixelDraw.Hex("#161522");
            Color p0 = PixelDraw.Hex("#302c3d");
            Color p1 = PixelDraw.Hex("#3b374a");
            Color hi = PixelDraw.Hex("#4c475e");

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    int lx = x % 16;
                    int ly = y % 16;
                    if (lx == 0 || ly == 0) { tex.SetPixel(x, y, seam); continue; }
                    float n = PixelDraw.Hash01(x / 16, y / 16, 401);
                    Color c = n > 0.5f ? p1 : p0;
                    if (ly == 14 || lx == 1) c = hi;
                    tex.SetPixel(x, y, c);
                }
            }
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
        }

        private static Sprite CreateDarkSoilTile()
        {
            const int S = 64;
            Texture2D tex = PixelDraw.CreateBlank(S, S, FilterMode.Point, TextureWrapMode.Repeat);
            Color d0 = PixelDraw.Hex("#111319");
            Color d1 = PixelDraw.Hex("#181c22");
            Color d2 = PixelDraw.Hex("#20262b");
            Color moss = PixelDraw.Hex("#1a3228");

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float v = ValueNoiseWrap(x, y, S, 12, 503);
                    float f = PixelDraw.Hash01(x, y, 509);
                    Color c = v < 0.38f ? d0 : (v < 0.70f ? d1 : d2);
                    if (v > 0.64f && f > 0.55f) c = moss;
                    tex.SetPixel(x, y, c);
                }
            }
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
        }

        private static Sprite CreateWoodPierTile()
        {
            const int S = 64;
            Texture2D tex = PixelDraw.CreateBlank(S, S, FilterMode.Point, TextureWrapMode.Repeat);
            Color gap = PixelDraw.Hex("#120b09");
            Color w0 = PixelDraw.Hex("#3a241b");
            Color w1 = PixelDraw.Hex("#4a2f24");
            Color w2 = PixelDraw.Hex("#5c3c2e");

            for (int y = 0; y < S; y++)
            {
                int plank = y / 8;
                int ly = y % 8;
                for (int x = 0; x < S; x++)
                {
                    if (ly == 0) { tex.SetPixel(x, y, gap); continue; }
                    float h = PixelDraw.Hash01(x / 4, plank, 601);
                    Color c = h < 0.35f ? w0 : (h < 0.72f ? w1 : w2);
                    if (ly == 6) c = w2;
                    if (x % 32 == 0 && (plank % 2 == 0)) c = gap;
                    tex.SetPixel(x, y, c);
                }
            }
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
        }

        // =====================================================================
        // BESPOKE RECTANGULAR OBSTACLE SPRITES (12 px/unit, pivot 0,0)
        // =====================================================================
        public static Sprite GetRectObstacleSprite(MapObstacleRect obs)
        {
            if (obs == null) return null;
            int w = Mathf.Max(20, Mathf.RoundToInt(obs.Bounds.width * 12f));
            int h = Mathf.Max(20, Mathf.RoundToInt(obs.Bounds.height * 12f));
            string key = $"env_obs_{obs.VisualKind}_{w}x{h}_{ColorUtility.ToHtmlStringRGB(obs.PrimaryColor)}_{ColorUtility.ToHtmlStringRGB(obs.AccentColor)}";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(w, h);
            if (!EnvCloisterArt.TryDrawRectObstacle(tex, w, h, obs) &&
                !EnvAlleysArt.TryDrawRectObstacle(tex, w, h, obs) &&
                !EnvBallroomArt.TryDrawRectObstacle(tex, w, h, obs))
            {
                switch (obs.VisualKind)
                {
                    case "hedge": DrawHedge(tex, w, h, obs); break;
                    case "cloister_arch": DrawCloisterArch(tex, w, h, obs); break;
                    case "balustrade": DrawBalustrade(tex, w, h, obs); break;
                    case "pond": DrawPond(tex, w, h, obs); break;
                    case "mausoleum": DrawMausoleum(tex, w, h, obs); break;
                    case "patio_wall": DrawPatioWall(tex, w, h, obs); break;
                    default: DrawStoneWall(tex, w, h, obs); break;
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, 12f, new Vector2(0f, 0f));
            SpriteCache[key] = sp;
            return sp;
        }

        private static void DrawHedge(Texture2D tex, int w, int h, MapObstacleRect obs)
        {
            Color dark = PixelDraw.Shade(obs.PrimaryColor, 0.58f);
            Color baseC = obs.PrimaryColor;
            Color lit = PixelDraw.Shade(obs.PrimaryColor, 1.32f);
            Color rose = obs.AccentColor;

            // Shadow at base
            PixelDraw.FillRect(tex, 2, 0, w - 4, 4, new Color(0.02f, 0.01f, 0.05f, 0.48f), true);
            for (int y = 3; y < h - 2; y++)
            {
                for (int x = 2; x < w - 2; x++)
                {
                    float n = PixelDraw.Hash01(x, y, 701);
                    bool topEdge = y > h - 8;
                    bool botEdge = y < 8;
                    Color c = botEdge ? dark : (topEdge && n > 0.42f ? lit : (n > 0.62f ? lit : (n < 0.28f ? dark : baseC)));
                    tex.SetPixel(x, y, c);
                }
            }
            // Scattered rose blossoms on top
            int roseCount = Mathf.Max(4, (w * h) / 260);
            for (int i = 0; i < roseCount; i++)
            {
                int rx = 5 + Mathf.FloorToInt(PixelDraw.Hash01(i, 1, 719) * Mathf.Max(1, w - 10));
                int ry = 7 + Mathf.FloorToInt(PixelDraw.Hash01(i, 2, 719) * Mathf.Max(1, h - 12));
                PixelDraw.FillRect(tex, rx, ry, 2, 2, rose);
            }
            PixelDraw.DrawRectOutline(tex, 2, 3, w - 4, h - 5, OutlineDark);
        }

        private static void DrawCloisterArch(Texture2D tex, int w, int h, MapObstacleRect obs)
        {
            Color stone = obs.PrimaryColor;
            Color stoneDark = PixelDraw.Shade(stone, 0.62f);
            Color stoneLit = PixelDraw.Shade(stone, 1.25f);
            Color moss = obs.AccentColor;
            Color trim = obs.TrimColor;

            PixelDraw.FillRect(tex, 1, 0, w - 2, 4, new Color(0.02f, 0.01f, 0.05f, 0.50f), true);
            for (int y = 3; y < h - 2; y++)
            {
                for (int x = 2; x < w - 2; x++)
                {
                    bool mortar = (y % 6 == 0) || ((x + (y / 6) * 5) % 12 == 0);
                    float n = PixelDraw.Hash01(x, y, 733);
                    Color c = mortar ? stoneDark : (y > h - 7 ? stoneLit : (n > 0.7f ? stoneLit : stone));
                    if (n > 0.84f && (y > h - 10 || y < 9)) c = moss;
                    tex.SetPixel(x, y, c);
                }
            }
            // Carved gothic recessed arches along face
            int step = 22;
            for (int ax = 8; ax < w - 16; ax += step)
            {
                int ah = Mathf.Min(h - 10, 14);
                if (ah >= 6)
                {
                    PixelDraw.FillRect(tex, ax, 5, 10, ah, stoneDark);
                    PixelDraw.FillRect(tex, ax + 1, 6, 8, ah - 2, OutlineDark);
                    PixelDraw.FillRect(tex, ax, 5 + ah, 10, 2, trim);
                }
            }
            PixelDraw.DrawRectOutline(tex, 2, 3, w - 4, h - 5, OutlineDark);
        }

        private static void DrawBalustrade(Texture2D tex, int w, int h, MapObstacleRect obs)
        {
            Color marble = obs.PrimaryColor;
            Color shade = PixelDraw.Shade(marble, 0.65f);
            Color gold = obs.TrimColor;
            Color dark = OutlineDark;

            PixelDraw.FillRect(tex, 1, 0, w - 2, 3, new Color(0.02f, 0.01f, 0.05f, 0.45f), true);
            // Top & bottom rails
            PixelDraw.FillRect(tex, 2, 3, w - 4, 4, shade);
            PixelDraw.FillRect(tex, 2, h - 7, w - 4, 5, marble);
            PixelDraw.FillRect(tex, 2, h - 3, w - 4, 1, gold);

            if (w >= h)
            {
                for (int x = 4; x < w - 6; x += 8)
                {
                    PixelDraw.FillRect(tex, x, 6, 4, Mathf.Max(2, h - 13), marble);
                    PixelDraw.FillRect(tex, x + 3, 6, 1, Mathf.Max(2, h - 13), shade);
                }
            }
            else
            {
                for (int y = 6; y < h - 8; y += 8)
                {
                    PixelDraw.FillRect(tex, 4, y, Mathf.Max(2, w - 8), 4, marble);
                    PixelDraw.FillRect(tex, 4, y, Mathf.Max(2, w - 8), 1, shade);
                }
            }
            // End pillars
            PixelDraw.FillRect(tex, 2, 3, 7, h - 5, marble);
            PixelDraw.FillRect(tex, w - 9, 3, 7, h - 5, marble);
            PixelDraw.DrawRectOutline(tex, 2, 3, w - 4, h - 5, dark);
        }

        private static void DrawPond(Texture2D tex, int w, int h, MapObstacleRect obs)
        {
            Color rim = obs.TrimColor;
            Color rimDark = PixelDraw.Shade(rim, 0.62f);
            Color water = obs.PrimaryColor;
            Color waterLit = PixelDraw.Shade(water, 1.38f);
            Color lily = obs.AccentColor;

            PixelDraw.FillRect(tex, 1, 1, w - 2, h - 2, rimDark);
            PixelDraw.FillRect(tex, 2, 2, w - 4, h - 4, rim);
            for (int y = 5; y < h - 5; y++)
            {
                for (int x = 5; x < w - 5; x++)
                {
                    float n = PixelDraw.Hash01(x / 2, y / 2, 761);
                    bool ripple = (y % 7 == 0 && (x + y) % 5 < 3);
                    tex.SetPixel(x, y, ripple ? waterLit : (n > 0.65f ? PixelDraw.Shade(water, 1.15f) : water));
                }
            }
            // Small floating lilies
            int lilies = Mathf.Max(2, (w * h) / 700);
            for (int i = 0; i < lilies; i++)
            {
                int lx = 8 + Mathf.FloorToInt(PixelDraw.Hash01(i, 3, 773) * Mathf.Max(1, w - 16));
                int ly = 8 + Mathf.FloorToInt(PixelDraw.Hash01(i, 5, 773) * Mathf.Max(1, h - 16));
                PixelDraw.FillEllipse(tex, lx, ly, 3.2f, 2.2f, lily, false);
                PixelDraw.SetPx(tex, lx, ly + 1, Color.white);
            }
            PixelDraw.DrawRectOutline(tex, 1, 1, w - 2, h - 2, OutlineDark);
        }

        private static void DrawMausoleum(Texture2D tex, int w, int h, MapObstacleRect obs)
        {
            Color stone = obs.PrimaryColor;
            Color roof = obs.AccentColor;
            Color trim = obs.TrimColor;
            int wallH = (h * 3) / 5;

            PixelDraw.FillRect(tex, 2, 0, w - 4, 4, new Color(0.02f, 0.01f, 0.05f, 0.55f), true);
            EnvBuildingDecor.DrawStoneWallCourses(tex, 4, 3, w - 8, wallH, stone, 6, 12, 811);
            EnvBuildingDecor.DrawRoofShingles(tex, 2, wallH + 2, w - 4, h - wallH - 4, roof, trim, 823);
            // Iron crypt door in center
            int dw = Mathf.Min(16, w / 3);
            int dh = Mathf.Min(wallH - 6, 22);
            int dx = (w - dw) / 2;
            PixelDraw.FillRect(tex, dx, 3, dw, dh, OutlineDark);
            for (int bx = dx + 3; bx < dx + dw - 2; bx += 3)
                PixelDraw.FillRect(tex, bx, 4, 1, dh - 2, trim);
            PixelDraw.DrawRectOutline(tex, dx - 1, 3, dw + 2, dh + 1, trim);
            PixelDraw.DrawRectOutline(tex, 3, 3, w - 6, h - 5, OutlineDark);
        }

        private static void DrawPatioWall(Texture2D tex, int w, int h, MapObstacleRect obs)
        {
            Color brick = obs.PrimaryColor;
            Color iron = obs.AccentColor;
            Color cap = obs.TrimColor;

            PixelDraw.FillRect(tex, 1, 0, w - 2, 3, new Color(0.02f, 0.01f, 0.05f, 0.45f), true);
            int baseH = Mathf.Max(6, h / 2);
            EnvBuildingDecor.DrawStoneWallCourses(tex, 2, 3, w - 4, baseH, brick, 4, 8, 853);
            PixelDraw.FillRect(tex, 2, 3 + baseH, w - 4, 2, cap);
            // Iron railings above low brick wall
            int railH = Mathf.Max(2, h - baseH - 7);
            for (int x = 4; x < w - 4; x += 5)
                PixelDraw.FillRect(tex, x, 5 + baseH, 1, railH, iron);
            PixelDraw.FillRect(tex, 2, h - 3, w - 4, 2, iron);
            PixelDraw.DrawRectOutline(tex, 2, 3, w - 4, h - 5, OutlineDark);
        }

        private static void DrawStoneWall(Texture2D tex, int w, int h, MapObstacleRect obs)
        {
            PixelDraw.FillRect(tex, 1, 0, w - 2, 3, new Color(0.02f, 0.01f, 0.05f, 0.45f), true);
            EnvBuildingDecor.DrawStoneWallCourses(tex, 2, 3, w - 4, h - 5, obs.PrimaryColor, 6, 12, 877);
            PixelDraw.FillRect(tex, 2, h - 4, w - 4, 2, obs.TrimColor);
            PixelDraw.DrawRectOutline(tex, 2, 3, w - 4, h - 5, OutlineDark);
        }
    }
}
