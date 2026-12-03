using UnityEngine;
using static CrimsonCampus.EnvSpriteShared;
using static CrimsonCampus.EnvBuildingDecor;

namespace CrimsonCampus
{
    /// <summary>
    /// Museum-grade procedural pixel-art atlas for Map 3 ("Le Bal des Ruines Lunaires" / "ballroom"):
    /// ruined aristocratic manor wings, balustrades &amp; mausoleums, seamless ground tiles, and 8 bespoke props.
    /// </summary>
    internal static class EnvBallroomArt
    {
        private static Color H(string hex) => PixelDraw.Hex(hex);

        private static int ArchInset(int dy, int archStart, int totalH, float halfSpan)
        {
            if (dy < archStart) return 0;
            float at = (dy - archStart) / (float)Mathf.Max(1, totalH - archStart);
            return Mathf.FloorToInt(at * at * halfSpan);
        }

        // =====================================================================
        // PUBLIC / INTERNAL ENTRY POINTS
        // =====================================================================
        internal static bool TryDrawBuilding(string id, Texture2D tex, int w, int h, BuildingData b)
        {
            if (tex == null || b == null || string.IsNullOrEmpty(id)) return false;
            if (id == "ballroom_gallery") { DrawPortraitGallery(tex, w, h, b); return true; }
            if (id == "ballroom_orangery") { DrawGrandOrangery(tex, w, h, b); return true; }
            return false;
        }

        internal static bool TryDrawRectObstacle(Texture2D tex, int w, int h, MapObstacleRect obs)
        {
            if (tex == null || obs == null || string.IsNullOrEmpty(obs.VisualKind)) return false;
            if (obs.VisualKind == "balustrade") { DrawBallroomBalustrade(tex, w, h, obs); return true; }
            if (obs.VisualKind == "mausoleum") { DrawAristocraticMausoleum(tex, w, h, obs); return true; }
            return false;
        }

        internal static Sprite TryGetGroundTileSprite(string kind)
        {
            if (string.IsNullOrEmpty(kind)) return null;
            string key;
            switch (kind)
            {
                case "marble_checker": key = "env_ballroom_marble"; break;
                case "crimson_carpet": key = "env_ballroom_carpet"; break;
                case "dark_soil": key = "env_ballroom_soil"; break;
                case "water_pond": key = "env_ballroom_water"; break;
                case "wood_pier": key = "env_ballroom_pier"; break;
                default: return null;
            }
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Sprite sp = null;
            switch (kind)
            {
                case "marble_checker": sp = CreateMarbleCheckerTile(); break;
                case "crimson_carpet": sp = CreateCrimsonCarpetTile(); break;
                case "dark_soil": sp = CreateDarkSoilTile(); break;
                case "water_pond": sp = CreateWaterPondTile(); break;
                case "wood_pier": sp = CreateWoodPierTile(); break;
            }
            SpriteCache[key] = sp;
            return sp;
        }

        internal static Sprite TryGetPropSprite(string kind, int animFrame)
        {
            if (string.IsNullOrEmpty(kind)) return null;
            int frame = kind == "candelabra" ? Mod(animFrame, 3) : 0;
            string key = $"env_ballroom_prop_{kind}_{frame}";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Sprite sp;
            switch (kind)
            {
                case "candelabra": sp = CreateCandelabra(frame); break;
                case "broken_column": sp = CreateBrokenColumn(); break;
                case "banquet_table": sp = CreateBanquetTable(); break;
                case "tombstone": sp = CreateTombstone(); break;
                case "boulder": sp = CreateBoulder(); break;
                case "glow_mushroom": sp = CreateGlowMushroom(); break;
                case "ball_mask_decal": sp = CreateBallMaskDecal(); break;
                case "fallen_mirror": sp = CreateFallenMirror(); break;
                default: return null;
            }
            SpriteCache[key] = sp;
            return sp;
        }

        // =====================================================================
        // 1. MANOR WING: GALERIE DES PORTRAITS ("ballroom_gallery")
        // =====================================================================
        private static void DrawPortraitGallery(Texture2D tex, int w, int h, BuildingData b)
        {
            int cx = w / 2, wallTop = Mathf.Clamp(Mathf.RoundToInt(h * 0.62f), 26, Mathf.Max(26, h - 20)), roofH = h - wallTop;
            Color stoneBase = b.WallColor, stoneLit = PixelDraw.Tint(stoneBase, H("#d8c8e8"), 0.28f), stoneDark = PixelDraw.Shade(stoneBase, 0.56f);
            Color marbleStep = H("#6a5878"), marbleLit = H("#a998ba"), gold = b.TrimColor, goldLit = H("#fef08a"), goldDark = H("#9a6b24");
            Color velvet = H("#881337"), velvetLit = H("#be123c");

            // Ground shadow, ashlar facade, plinth & corner quoins
            PixelDraw.FillRect(tex, 1, 0, w - 2, 4, new Color(0.02f, 0.01f, 0.05f, 0.55f), true);
            DrawStoneWallCourses(tex, 4, 5, w - 8, wallTop - 5, stoneBase, 8, 16, 311);
            PixelDraw.FillRect(tex, 2, 2, w - 4, 5, stoneDark);
            PixelDraw.FillRect(tex, 2, 6, w - 4, 2, marbleStep);
            PixelDraw.FillRect(tex, 3, 7, w - 6, 1, marbleLit);
            for (int qy = 8; qy < wallTop - 4; qy += 7)
            {
                int qw = ((qy / 7) % 2 == 0) ? 7 : 5;
                PixelDraw.FillRect(tex, 4, qy, qw, 6, stoneLit); PixelDraw.FillRect(tex, 4, qy, qw, 1, stoneDark);
                PixelDraw.FillRect(tex, w - 4 - qw, qy, qw, 6, stoneLit); PixelDraw.FillRect(tex, w - 4 - qw, qy, qw, 1, stoneDark);
            }

            // Steep dark-velvet shingle roof with partially crumbled ruin notches & rafters
            int roofTopH = Mathf.Max(10, roofH - 9);
            DrawRoofShingles(tex, 2, wallTop, w - 4, roofTopH, b.RoofColor, gold, 317);
            int[] breachXs = { Mathf.Max(18, w / 9), w - Mathf.Max(28, w / 9) };
            foreach (int bx in breachXs)
            {
                for (int dx = 0; dx < 14; dx++)
                {
                    int depth = 5 + Mathf.RoundToInt(Mathf.Sin(dx / 13f * Mathf.PI) * 7f);
                    for (int dy = 0; dy < depth; dy++)
                    {
                        int py = wallTop + roofTopH - 1 - dy;
                        if (py > wallTop + 6) PixelDraw.SetPx(tex, bx + dx, py, (dy == depth - 1) ? OutlineDark : Color.clear);
                    }
                }
                PixelDraw.DrawLine(tex, bx + 3, wallTop + roofTopH - 9, bx + 5, wallTop + roofTopH - 2, stoneDark);
                PixelDraw.DrawLine(tex, bx + 9, wallTop + roofTopH - 10, bx + 8, wallTop + roofTopH - 3, stoneDark);
            }

            // Gilded cornice, dentil molding & eaves cast shadow
            PixelDraw.FillRect(tex, 4, wallTop - 6, w - 8, 4, new Color(0.04f, 0.01f, 0.08f, 0.52f), true);
            PixelDraw.FillRect(tex, 1, wallTop - 2, w - 2, 4, stoneLit);
            PixelDraw.FillRect(tex, 1, wallTop + 1, w - 2, 2, gold);
            PixelDraw.FillRect(tex, 1, wallTop + 2, w - 2, 1, goldLit);
            PixelDraw.FillRect(tex, 1, wallTop - 3, w - 2, 1, OutlineDark);
            for (int dx = 6; dx < w - 6; dx += 5) PixelDraw.FillRect(tex, dx, wallTop - 2, 2, 2, goldDark);

            // Tall classical-gothic arched gallery windows (3 left wing, 3 right wing)
            int winW = Mathf.Clamp(w / 18, 14, 20), winH = Mathf.Clamp(wallTop - 22, 24, 44), wingSpan = Mathf.Max(40, cx - 34);
            int[] winC = new int[6];
            for (int i = 0; i < 3; i++)
            {
                int off = Mathf.RoundToInt(28f + ((i + 0.5f) / 3f) * (wingSpan - 20f));
                winC[i] = Mathf.Clamp(cx - off, 14, Mathf.Max(14, cx - 24));
                winC[i + 3] = Mathf.Clamp(cx + off, Mathf.Min(w - 14, cx + 24), Mathf.Max(14, w - 14));
            }
            foreach (int wcx in winC)
                DrawGalleryWindow(tex, wcx - winW / 2, 14, winW, winH, stoneLit, gold, velvet, velvetLit);

            // Fluted classical stone pilasters with gilded capitals
            int[] pilXs = { 12, (winC[0] + winC[1]) / 2, (winC[1] + winC[2]) / 2, cx - 26, cx + 22, (winC[3] + winC[4]) / 2, (winC[4] + winC[5]) / 2, w - 18 };
            foreach (int px in pilXs)
                DrawFlutedPilaster(tex, px, 8, wallTop - 10, stoneLit, stoneBase, stoneDark, gold, goldLit);

            // Grand central triangular pediment with golden crescent crest & apex spire
            int pedHalf = Mathf.Min(48, w / 4), pedH = Mathf.Clamp(roofH - 7, 18, 34), pedBaseY = wallTop - 1;
            for (int gy = 0; gy < pedH; gy++)
            {
                float t = gy / (float)Mathf.Max(1, pedH - 1);
                int halfSpan = Mathf.RoundToInt(pedHalf * (1f - t)), py = pedBaseY + gy;
                if (py >= h - 2) break;
                PixelDraw.FillRect(tex, cx - halfSpan, py, halfSpan * 2, 1, Color.Lerp(H("#3a1b3d"), H("#240e29"), t));
                PixelDraw.FillRect(tex, cx - halfSpan - 3, py, 4, 1, gold);
                PixelDraw.FillRect(tex, cx + halfSpan - 1, py, 4, 1, gold);
                PixelDraw.SetPx(tex, cx - halfSpan - 2, py, goldLit);
                PixelDraw.SetPx(tex, cx - halfSpan - 4, py, OutlineDark);
                PixelDraw.SetPx(tex, cx + halfSpan + 3, py, OutlineDark);
            }
            PixelDraw.FillRect(tex, cx - pedHalf - 3, pedBaseY, (pedHalf + 3) * 2, 3, gold);
            PixelDraw.FillRect(tex, cx - pedHalf - 3, pedBaseY + 2, (pedHalf + 3) * 2, 1, goldLit);
            PixelDraw.FillRect(tex, cx - pedHalf - 4, pedBaseY - 1, (pedHalf + 4) * 2, 1, OutlineDark);

            int crestY = pedBaseY + Mathf.Max(7, pedH / 3), apexY = Mathf.Min(h - 7, pedBaseY + pedH - 1);
            PixelDraw.FillCircle(tex, cx, crestY, 6.2f, gold);
            PixelDraw.FillCircle(tex, cx + 2.5f, crestY + 1f, 4.8f, H("#2c1230"));
            PixelDraw.SetPx(tex, cx - 3, crestY + 2, goldLit); PixelDraw.SetPx(tex, cx + 4, crestY + 1, goldLit);
            PixelDraw.AddRadialGlow(tex, cx, crestY, 13f, new Color(1f, 0.86f, 0.45f, 0.25f), 2f);
            PixelDraw.FillRect(tex, cx - 1, apexY, 2, h - apexY - 1, gold);
            PixelDraw.FillRect(tex, cx - 3, apexY + 2, 6, 2, goldLit);

            // Grand portico steps with crimson velvet runner, arched palace doors & twin wall sconces
            int doorW = Mathf.Clamp(w / 10, 26, 36), doorH = Mathf.Clamp(wallTop - 22, 26, 38);
            DrawGrandEntrance(tex, cx, doorW, doorH, marbleLit, H("#3a1222"), gold, true, true);
            PixelDraw.FillRect(tex, cx - 7, 0, 14, 6, velvet); PixelDraw.FillRect(tex, cx - 5, 0, 10, 6, velvetLit);
            PixelDraw.FillRect(tex, cx - 7, 0, 1, 6, gold); PixelDraw.FillRect(tex, cx + 6, 0, 1, 6, gold);
            foreach (int sx in new[] { cx - doorW / 2 - 7, cx + doorW / 2 + 6 })
            {
                PixelDraw.FillRect(tex, sx, 24, 2, 6, goldDark);
                PixelDraw.FillRect(tex, sx - 1, 30, 4, 3, goldLit);
                PixelDraw.AddRadialGlow(tex, sx + 1, 31, 9f, new Color(1f, 0.78f, 0.34f, 0.32f), 2f);
            }

            // Creeping ivy & crimson roses draping ruined roof & walls
            DrawIvyCluster(tex, 10, wallTop + 2, Mathf.Min(48, wallTop - 4), 11, true);
            DrawIvyCluster(tex, breachXs[0] + 6, wallTop + roofTopH - 7, 36, 12, true);
            DrawIvyCluster(tex, breachXs[1] + 5, wallTop + roofTopH - 7, 40, 13, true);
            DrawIvyCluster(tex, w - 12, wallTop + 2, Mathf.Min(50, wallTop - 4), 14, true);
            DrawIvyCluster(tex, cx - pedHalf + 2, wallTop - 1, 24, 15, true);
            DrawIvyCluster(tex, cx + pedHalf - 2, wallTop - 1, 26, 16, true);
            PixelDraw.DrawRectOutline(tex, 4, 2, w - 8, wallTop - 2, OutlineDark);
        }

        private static void DrawGalleryWindow(Texture2D tex, int x, int y, int w, int h, Color sillCol, Color gold, Color drapeDark, Color drapeLit)
        {
            Color frame = H("#24122b"), gBot = H("#d97706"), gMid = H("#fbbf24"), gTop = H("#fef9c3");
            int archStart = (h * 2) / 3;
            PixelDraw.FillRect(tex, x - 2, y - 2, w + 4, h + 3, OutlineDark);
            PixelDraw.FillRect(tex, x - 1, y - 1, w + 2, h + 1, frame);

            for (int dy = 0; dy < h; dy++)
            {
                float t = dy / (float)Mathf.Max(1, h - 1);
                Color glass = t < 0.5f ? Color.Lerp(gBot, gMid, t * 2f) : Color.Lerp(gMid, gTop, (t - 0.5f) * 2f);
                int inset = ArchInset(dy, archStart, h, w * 0.5f), drapeW = dy > h / 2 ? 3 : 2;
                for (int dx = inset; dx < w - inset; dx++)
                {
                    Color c = glass;
                    if (dx < inset + drapeW || dx >= w - inset - drapeW)
                        c = (dx == inset + drapeW - 1 || dx == w - inset - drapeW) ? drapeLit : drapeDark;
                    PixelDraw.SetPx(tex, x + dx, y + dy, c);
                }
            }
            PixelDraw.FillRect(tex, x + 1, y + h / 2, 2, 1, gold); PixelDraw.FillRect(tex, x + w - 3, y + h / 2, 2, 1, gold);
            PixelDraw.FillRect(tex, x + w / 2, y, 1, h - 2, frame);
            PixelDraw.FillRect(tex, x, y + h / 3, w, 1, frame); PixelDraw.FillRect(tex, x, y + archStart, w, 1, frame);
            PixelDraw.SetPx(tex, x + w / 2 - 2, y + h / 2 + 2, Color.white); PixelDraw.SetPx(tex, x + w / 2 + 2, y + h / 2 + 2, Color.white);
            PixelDraw.FillRect(tex, x + w / 2 - 2, y + h - 1, 4, 3, gold);
            PixelDraw.FillRect(tex, x - 3, y - 4, w + 6, 4, sillCol); PixelDraw.FillRect(tex, x - 3, y - 4, w + 6, 1, OutlineDark);
            PixelDraw.FillRect(tex, x - 2, y - 1, w + 4, 1, gold);
            PixelDraw.AddRadialGlow(tex, x + w * 0.5f, y + h * 0.45f, Mathf.Max(w, h) * 0.95f, new Color(1f, 0.78f, 0.28f, 0.22f), 2.1f);
        }

        private static void DrawFlutedPilaster(Texture2D tex, int x, int y, int h, Color lit, Color mid, Color dark, Color gold, Color goldLit)
        {
            if (h < 10) return;
            PixelDraw.FillRect(tex, x - 1, y, 8, h, OutlineDark);
            PixelDraw.FillRect(tex, x, y, 6, h, mid); PixelDraw.FillRect(tex, x, y, 1, h, lit);
            PixelDraw.FillRect(tex, x + 2, y + 3, 1, h - 7, dark); PixelDraw.FillRect(tex, x + 4, y + 3, 1, h - 7, dark);
            PixelDraw.FillRect(tex, x - 1, y, 8, 3, lit); PixelDraw.FillRect(tex, x - 1, y, 8, 1, dark);
            PixelDraw.FillRect(tex, x - 2, y + h - 4, 10, 4, gold); PixelDraw.FillRect(tex, x - 2, y + h - 1, 10, 1, goldLit);
            PixelDraw.SetPx(tex, x - 1, y + h - 3, dark); PixelDraw.SetPx(tex, x + 6, y + h - 3, dark);
        }

        // =====================================================================
        // 2. MANOR WING: GRANDE ORANGERIE ("ballroom_orangery")
        // =====================================================================
        private static void DrawGrandOrangery(Texture2D tex, int w, int h, BuildingData b)
        {
            int cx = w / 2, terraceH = 14, wallTop = Mathf.Clamp(Mathf.RoundToInt(h * 0.60f), 26, Mathf.Max(26, h - 22));
            Color ironDark = H("#131c2e"), ironMid = b.WallColor, ironLit = H("#647c9e");
            Color lime = H("#7c879c"), limeLit = H("#b7c2d6"), limeDark = H("#3d4759");
            Color gold = b.TrimColor, goldLit = H("#fef08a"), gBot = H("#7dd3fc"), gMid = H("#dbeafe"), gWarm = H("#fef3c7");
            Color plantDark = H("#134e4a"), plantMid = H("#1d6f5f"), citrus = H("#fbbf24");

            // Limestone terrace plinth & iron conservatory frame
            PixelDraw.FillRect(tex, 1, 0, w - 2, 4, new Color(0.02f, 0.01f, 0.05f, 0.50f), true);
            DrawStoneWallCourses(tex, 4, 3, w - 8, terraceH, lime, 5, 14, 419);
            PixelDraw.FillRect(tex, 2, 2, w - 4, 3, limeDark);
            PixelDraw.FillRect(tex, 2, terraceH + 2, w - 4, 3, limeLit);
            PixelDraw.FillRect(tex, 2, terraceH + 4, w - 4, 1, gold);
            PixelDraw.FillRect(tex, 6, terraceH + 4, w - 12, wallTop - terraceH - 4, ironDark);
            PixelDraw.FillRect(tex, 7, terraceH + 5, w - 14, wallTop - terraceH - 6, ironMid);

            // Sloping Victorian conservatory glass side roofs with gilded ridge cresting
            int sideRoofH = Mathf.Clamp((h - wallTop) / 2, 12, 20);
            for (int ry = 0; ry < sideRoofH; ry++)
            {
                float t = ry / (float)Mathf.Max(1, sideRoofH - 1);
                int inset = Mathf.RoundToInt(t * 14f), y = wallTop + ry;
                if (y >= h - 3) break;
                PixelDraw.FillRect(tex, 4 + inset, y, w - 8 - inset * 2, 1, Color.Lerp(H("#385d82"), H("#93c5fd"), t * 0.8f));
                for (int rx = 12 + inset; rx < w - 12 - inset; rx += 14) PixelDraw.SetPx(tex, rx, y, ironDark);
                PixelDraw.SetPx(tex, 4 + inset, y, OutlineDark); PixelDraw.SetPx(tex, w - 5 - inset, y, OutlineDark);
            }
            int ridgeY = Mathf.Min(h - 4, wallTop + sideRoofH);
            PixelDraw.FillRect(tex, 16, ridgeY, w - 32, 2, ironLit);
            for (int rx = 18; rx < w - 18; rx += 6) PixelDraw.FillRect(tex, rx, ridgeY + 2, 2, 3, gold);

            // Sweeping arched conservatory glass bays (4 left, 4 right)
            int baysHalf = w >= 240 ? 4 : 2, spanL = Mathf.Max(36, (cx - 32) - 12);
            int bayStep = Mathf.Max(18, spanL / baysHalf), bayW = Mathf.Clamp(bayStep - 6, 12, 24), bayH = Mathf.Clamp(wallTop - terraceH - 10, 22, 42);
            for (int i = 0; i < baysHalf; i++)
            {
                int lx = 12 + i * bayStep + 3, rx = w - lx - bayW;
                DrawOrangeryGlassBay(tex, lx, terraceH + 6, bayW, bayH, ironDark, ironLit, gBot, gMid, gWarm, plantDark, plantMid, citrus, i * 17);
                DrawOrangeryGlassBay(tex, rx, terraceH + 6, bayW, bayH, ironDark, ironLit, gBot, gMid, gWarm, plantDark, plantMid, citrus, i * 17 + 7);
            }
            PixelDraw.FillRect(tex, 4, wallTop - 2, w - 8, 4, ironMid); PixelDraw.FillRect(tex, 4, wallTop + 1, w - 8, 2, ironLit);
            PixelDraw.FillRect(tex, 4, wallTop - 2, w - 8, 1, OutlineDark); PixelDraw.FillRect(tex, 4, wallTop + 2, w - 8, 1, gold);

            // Central vaulted Victorian glass pavilion cupola
            float domeRx = Mathf.Min(48f, w * 0.16f), domeRy = Mathf.Max(20f, h - wallTop - 8f), domeCy = wallTop - 1f;
            for (int py = wallTop - 1; py < h - 5; py++)
            {
                float dy = (py - domeCy) / domeRy;
                if (dy < 0f || dy > 1f) continue;
                float halfW = Mathf.Sqrt(1f - dy * dy) * domeRx;
                int x0 = Mathf.RoundToInt(cx - halfW), x1 = Mathf.RoundToInt(cx + halfW);
                for (int px = x0; px <= x1; px++)
                {
                    float nx = (px - cx) / Mathf.Max(1f, halfW);
                    Color pane = Color.Lerp(gWarm, gMid, Mathf.Clamp01(dy * 0.9f + Mathf.Abs(nx) * 0.25f));
                    if (nx < -0.15f && dy > 0.25f && dy < 0.78f && ((px + py) % 9 < 2)) pane = Color.white;
                    if (dy < 0.36f && PixelDraw.Hash01(px / 2, py / 2, 431) > 0.55f) pane = PixelDraw.Tint(pane, plantMid, 0.38f);
                    if (Mathf.Abs(nx) < 0.035f || Mathf.Abs(Mathf.Abs(nx) - 0.34f) < 0.03f || Mathf.Abs(Mathf.Abs(nx) - 0.68f) < 0.03f) pane = ironDark;
                    if ((py - wallTop) % 10 == 0) pane = ironMid;
                    if (px == x0 || px == x1) pane = OutlineDark;
                    PixelDraw.SetPx(tex, px, py, pane);
                }
            }
            int crownY = Mathf.Min(h - 9, Mathf.RoundToInt(domeCy + domeRy) - 2);
            PixelDraw.FillRect(tex, cx - 7, crownY, 14, 4, ironDark); PixelDraw.FillRect(tex, cx - 5, crownY + 1, 10, 2, gWarm);
            PixelDraw.FillRect(tex, cx - 6, crownY + 4, 12, 2, gold); PixelDraw.FillRect(tex, cx - 1, crownY + 6, 2, Mathf.Max(2, h - crownY - 7), goldLit);
            PixelDraw.AddRadialGlow(tex, cx, domeCy + domeRy * 0.48f, domeRx * 1.15f, new Color(0.75f, 0.90f, 1f, 0.24f), 2.1f);

            // Grand central double glass conservatory doors & limestone steps
            int doorW = 30, doorH = Mathf.Clamp(wallTop - 10, 30, 48), dx0 = cx - doorW / 2;
            PixelDraw.FillRect(tex, dx0 - 8, 0, doorW + 16, 4, limeDark); PixelDraw.FillRect(tex, dx0 - 8, 3, doorW + 16, 1, limeLit);
            PixelDraw.FillRect(tex, dx0 - 5, 4, doorW + 10, 4, lime); PixelDraw.FillRect(tex, dx0 - 5, 7, doorW + 10, 1, limeLit);
            PixelDraw.FillRect(tex, dx0 - 3, 8, doorW + 6, doorH + 2, OutlineDark);
            PixelDraw.FillRect(tex, dx0 - 2, 8, doorW + 4, doorH + 1, ironLit);
            for (int dy = 0; dy < doorH; dy++)
            {
                int inset = ArchInset(dy, doorH - 10, doorH, doorW * 0.42f);
                Color g = Color.Lerp(gWarm, gMid, (dy / (float)Mathf.Max(1, doorH - 1)) * 0.7f);
                for (int dx = inset; dx < doorW - inset; dx++) PixelDraw.SetPx(tex, dx0 + dx, 8 + dy, g);
            }
            PixelDraw.FillRect(tex, cx, 8, 2, doorH - 1, ironDark);
            PixelDraw.FillRect(tex, dx0 + 7, 8, 1, doorH - 4, ironMid); PixelDraw.FillRect(tex, dx0 + doorW - 8, 8, 1, doorH - 4, ironMid);
            for (int my = 16; my < 8 + doorH - 8; my += 9) PixelDraw.FillRect(tex, dx0, my, doorW, 1, ironDark);
            PixelDraw.FillRect(tex, cx - 3, 21, 2, 4, goldLit); PixelDraw.FillRect(tex, cx + 3, 21, 2, 4, goldLit);
            PixelDraw.AddRadialGlow(tex, cx, 8 + doorH * 0.5f, 24f, new Color(1f, 0.92f, 0.66f, 0.24f), 2.1f);

            // Carved limestone terrace balustrades, urns & subtle ivy
            for (int bx = 8; bx < dx0 - 10; bx += 5) { PixelDraw.FillRect(tex, bx, 6, 2, 8, limeLit); PixelDraw.FillRect(tex, bx + 2, 6, 1, 8, limeDark); }
            for (int bx = dx0 + doorW + 10; bx < w - 10; bx += 5) { PixelDraw.FillRect(tex, bx, 6, 2, 8, limeLit); PixelDraw.FillRect(tex, bx + 2, 6, 1, 8, limeDark); }
            foreach (int ux in new[] { dx0 - 8, dx0 + doorW + 6 })
            {
                PixelDraw.FillRect(tex, ux - 1, 14, 5, 5, limeLit); PixelDraw.FillRect(tex, ux, 19, 3, 2, gold);
                PixelDraw.FillEllipse(tex, ux + 1, 22, 2.5f, 2f, plantMid);
            }
            DrawIvyCluster(tex, 8, terraceH + 14, 16, 21, false);
            DrawIvyCluster(tex, w - 10, terraceH + 14, 16, 22, false);
            PixelDraw.DrawRectOutline(tex, 4, 2, w - 8, wallTop - 2, OutlineDark);
        }

        private static void DrawOrangeryGlassBay(
            Texture2D tex, int x, int y, int w, int h,
            Color ironDark, Color ironLit, Color gBot, Color gMid, Color gWarm,
            Color plantDark, Color plantMid, Color citrus, int seed)
        {
            PixelDraw.FillRect(tex, x - 2, y - 1, w + 4, h + 2, ironDark);
            PixelDraw.FillRect(tex, x - 1, y, w + 2, h, ironLit);
            int archStart = (h * 2) / 3;
            for (int dy = 0; dy < h; dy++)
            {
                float t = dy / (float)Mathf.Max(1, h - 1);
                Color g = Color.Lerp(gWarm, Color.Lerp(gMid, gBot, t), t * 0.78f);
                int inset = ArchInset(dy, archStart, h, w * 0.46f);
                for (int dx = inset; dx < w - inset; dx++)
                    PixelDraw.SetPx(tex, x + dx, y + dy, ((dx + dy) == w / 2 + h / 2 || (dx + dy) == w / 2 + h / 2 + 1) ? Color.white : g);
            }
            // Moonlit botanical citrus tree silhouette inside glass bay
            int tx = x + w / 2 + (seed % 3) - 1;
            PixelDraw.FillRect(tex, tx - 2, y + 1, 4, 4, H("#3d2522"));
            PixelDraw.FillRect(tex, tx, y + 5, 1, h / 3, plantDark);
            PixelDraw.FillEllipse(tex, tx, y + h / 3 + 5, w * 0.34f, h * 0.20f, plantDark);
            PixelDraw.FillEllipse(tex, tx - 1, y + h / 3 + 6, w * 0.24f, h * 0.13f, plantMid);
            PixelDraw.SetPx(tex, tx - 2, y + h / 3 + 5, citrus); PixelDraw.SetPx(tex, tx + 2, y + h / 3 + 7, citrus);
            PixelDraw.FillRect(tex, x + w / 2, y, 1, h - 1, ironDark);
            PixelDraw.FillRect(tex, x, y + h / 3, w, 1, ironDark); PixelDraw.FillRect(tex, x, y + archStart, w, 1, ironDark);
            PixelDraw.AddRadialGlow(tex, x + w * 0.5f, y + h * 0.52f, Mathf.Max(w, h) * 0.75f, new Color(0.76f, 0.90f, 1f, 0.16f), 2.2f);
        }

        // =====================================================================
        // 3. BESPOKE RECT OBSTACLES: BALUSTRADE & MAUSOLEUM
        // =====================================================================
        private static void DrawBallroomBalustrade(Texture2D tex, int w, int h, MapObstacleRect obs)
        {
            Color m = obs.PrimaryColor, mLit = PixelDraw.Tint(m, Color.white, 0.26f), mMid = PixelDraw.Shade(m, 0.80f), mDark = PixelDraw.Shade(m, 0.52f);
            Color gold = obs.TrimColor, goldLit = H("#fef08a"), moss = H("#285943");
            PixelDraw.FillRect(tex, 1, 0, w - 2, 3, new Color(0.02f, 0.01f, 0.05f, 0.48f), true);

            if (w >= h)
            {
                int botH = Mathf.Max(3, h / 5), topH = Mathf.Max(4, h / 4), topY = h - topH - 1, midY = 2 + botH, midH = Mathf.Max(3, topY - midY);
                PixelDraw.FillRect(tex, 4, midY, w - 8, midH, new Color(0.08f, 0.06f, 0.12f, 0.55f), true);
                for (int bx = 11; bx < w - 13; bx += 8)
                {
                    PixelDraw.FillRect(tex, bx, midY, 5, midH, mMid);
                    PixelDraw.FillRect(tex, bx + 1, midY, 2, midH, mLit);
                    PixelDraw.FillRect(tex, bx + 4, midY, 1, midH, mDark);
                    if (midH >= 5) { PixelDraw.SetPx(tex, bx, midY + midH / 2, mDark); PixelDraw.SetPx(tex, bx + 4, midY + midH / 2, OutlineDark); }
                    PixelDraw.FillRect(tex, bx + 1, midY + midH - 1, 3, 1, gold);
                }
                PixelDraw.FillRect(tex, 2, 2, w - 4, botH, mDark); PixelDraw.FillRect(tex, 3, 2 + botH - 1, w - 6, 1, mLit);
                PixelDraw.FillRect(tex, 2, topY, w - 4, topH, m); PixelDraw.FillRect(tex, 2, topY + topH - 1, w - 4, 1, mLit);
                PixelDraw.FillRect(tex, 3, topY + 1, w - 6, 1, gold); PixelDraw.FillRect(tex, 3, topY, w - 6, 1, mDark);
                DrawBalustradeNewelPost(tex, 2, 2, 9, h - 3, m, mLit, mDark, gold, goldLit);
                DrawBalustradeNewelPost(tex, w - 11, 2, 9, h - 3, m, mLit, mDark, gold, goldLit);
                if (w >= 110) DrawBalustradeNewelPost(tex, w / 2 - 4, 2, 8, h - 3, m, mLit, mDark, gold, goldLit);
            }
            else
            {
                int sideW = Mathf.Max(4, w / 4), innerW = Mathf.Max(4, w - 4 - sideW * 2);
                PixelDraw.FillRect(tex, 2, 3, w - 4, h - 5, mDark);
                PixelDraw.FillRect(tex, 3, 3, sideW, h - 5, mLit); PixelDraw.FillRect(tex, w - 3 - sideW, 3, sideW, h - 5, m);
                PixelDraw.FillRect(tex, 2 + sideW, 4, innerW, h - 7, mMid);
                PixelDraw.FillRect(tex, w / 2, 4, 2, h - 7, gold); PixelDraw.FillRect(tex, w / 2, 4, 1, h - 7, goldLit);
                for (int by = 11; by < h - 12; by += 8)
                {
                    PixelDraw.FillRect(tex, 3, by, w - 6, 3, m); PixelDraw.FillRect(tex, 3, by + 2, w - 6, 1, mLit); PixelDraw.FillRect(tex, 3, by, w - 6, 1, mDark);
                }
                DrawBalustradeNewelPost(tex, 2, 2, w - 4, 9, m, mLit, mDark, gold, goldLit);
                DrawBalustradeNewelPost(tex, 2, h - 11, w - 4, 10, m, mLit, mDark, gold, goldLit);
            }

            // Hairline age cracks & subtle moss
            int cracks = Mathf.Max(2, (w + h) / 48);
            for (int i = 0; i < cracks; i++)
            {
                int cx = 6 + Mathf.FloorToInt(PixelDraw.Hash01(i, 1, 881) * Mathf.Max(1, w - 12));
                int cy = 4 + Mathf.FloorToInt(PixelDraw.Hash01(i, 2, 881) * Mathf.Max(1, h - 8));
                PixelDraw.DrawLine(tex, cx, cy, cx + 3, cy - 2, OutlineDark);
                if (i % 2 == 0) PixelDraw.FillRect(tex, cx - 1, Mathf.Max(3, cy - 2), 3, 2, moss);
            }
            PixelDraw.DrawRectOutline(tex, 2, 2, w - 4, h - 3, OutlineDark);
        }

        private static void DrawBalustradeNewelPost(Texture2D tex, int x, int y, int pw, int ph, Color m, Color lit, Color dark, Color gold, Color goldLit)
        {
            PixelDraw.FillRect(tex, x, y, pw, ph, m); PixelDraw.FillRect(tex, x, y, 2, ph, lit); PixelDraw.FillRect(tex, x + pw - 2, y, 2, ph, dark);
            PixelDraw.FillRect(tex, x + 1, y + ph - 3, pw - 2, 2, gold);
            PixelDraw.FillRect(tex, x + pw / 2 - 1, y + ph - 2, 3, 2, goldLit);
            PixelDraw.DrawRectOutline(tex, x, y, pw, ph, OutlineDark);
        }

        private static void DrawAristocraticMausoleum(Texture2D tex, int w, int h, MapObstacleRect obs)
        {
            Color stone = obs.PrimaryColor, sLit = PixelDraw.Tint(stone, Color.white, 0.24f), sDark = PixelDraw.Shade(stone, 0.56f);
            Color roof = obs.AccentColor, trim = obs.TrimColor, moss = H("#1e4d3a"), mossLit = H("#317357"), iron = H("#161522");
            int cx = w / 2, wallH = Mathf.Clamp((h * 56) / 100, 12, Mathf.Max(12, h - 14));

            PixelDraw.FillRect(tex, 1, 0, w - 2, 4, new Color(0.02f, 0.01f, 0.05f, 0.58f), true);
            PixelDraw.FillRect(tex, 3, 2, w - 6, 4, sDark); PixelDraw.FillRect(tex, 4, 5, w - 8, 1, sLit);
            DrawStoneWallCourses(tex, 5, 5, w - 10, wallH - 3, stone, 6, 12, 811);
            PixelDraw.FillRect(tex, 5, 5, 5, wallH - 3, sLit); PixelDraw.FillRect(tex, 9, 5, 1, wallH - 3, sDark);
            PixelDraw.FillRect(tex, w - 10, 5, 5, wallH - 3, sLit); PixelDraw.FillRect(tex, w - 10, 5, 1, wallH - 3, sDark);

            // Stepped peaked slate roof & carved pediment with iron cross finial
            int roofY = wallH + 2, roofH = Mathf.Max(12, h - roofY - 4);
            for (int ry = 0; ry < roofH; ry++)
            {
                float t = ry / (float)Mathf.Max(1, roofH - 1);
                int halfSpan = Mathf.RoundToInt((w * 0.48f) * (1f - t * 0.84f)), py = roofY + ry;
                if (py >= h - 3) break;
                Color rCol = Color.Lerp(PixelDraw.Shade(roof, 0.72f), PixelDraw.Tint(roof, trim, 0.16f), t);
                if (ry % 4 == 0) rCol = PixelDraw.Shade(rCol, 0.78f);
                PixelDraw.FillRect(tex, cx - halfSpan, py, halfSpan * 2, 1, rCol);
                PixelDraw.FillRect(tex, cx - halfSpan - 2, py, 3, 1, trim); PixelDraw.FillRect(tex, cx + halfSpan - 1, py, 3, 1, trim);
                PixelDraw.SetPx(tex, cx - halfSpan - 3, py, OutlineDark); PixelDraw.SetPx(tex, cx + halfSpan + 2, py, OutlineDark);
            }
            PixelDraw.FillRect(tex, 3, roofY - 1, w - 6, 3, trim); PixelDraw.FillRect(tex, 3, roofY - 2, w - 6, 1, OutlineDark);
            int peakY = Mathf.Min(h - 8, roofY + roofH - 2);
            PixelDraw.FillRect(tex, cx - 1, peakY, 2, Mathf.Max(4, h - peakY - 1), iron);
            PixelDraw.FillRect(tex, cx - 4, peakY + 3, 8, 2, iron); PixelDraw.SetPx(tex, cx, peakY + 4, trim);
            PixelDraw.FillCircle(tex, cx, roofY + 6, 3.6f, sDark); PixelDraw.FillCircle(tex, cx, roofY + 6, 2.2f, trim);

            // Arched wrought-iron crypt gate revealing warm candle glow inside
            int gateW = Mathf.Clamp(w / 3, 10, Mathf.Max(10, Mathf.Min(26, w - 10)));
            int gateH = Mathf.Clamp(wallH - 7, 8, Mathf.Max(8, Mathf.Min(28, wallH - 4)));
            int gx = cx - gateW / 2, gy = 5, archStart = (gateH * 2) / 3;
            PixelDraw.FillRect(tex, gx - 2, gy, gateW + 4, gateH + 2, sLit);
            PixelDraw.FillRect(tex, gx - 3, gy, 1, gateH + 2, OutlineDark); PixelDraw.FillRect(tex, gx + gateW + 2, gy, 1, gateH + 2, OutlineDark);
            for (int dy = 0; dy < gateH; dy++)
            {
                int inset = ArchInset(dy, archStart, gateH, gateW * 0.48f);
                for (int dx = inset; dx < gateW - inset; dx++)
                {
                    float dist = Vector2.Distance(new Vector2(dx, dy), new Vector2(gateW * 0.5f, 5f));
                    Color inner = dist < 7f ? Color.Lerp(H("#f59e0b"), H("#1c0f14"), dist / 7f) : H("#09060f");
                    PixelDraw.SetPx(tex, gx + dx, gy + dy, inner);
                }
            }
            PixelDraw.FillRect(tex, cx - 1, gy + 2, 2, 3, H("#fef3c7")); PixelDraw.SetPx(tex, cx, gy + 5, H("#fde047"));
            for (int bx = gx + 3; bx < gx + gateW - 2; bx += 3) PixelDraw.FillRect(tex, bx, gy + 1, 1, gateH - 3, iron);
            PixelDraw.FillRect(tex, gx + 1, gy + gateH / 2, gateW - 2, 1, iron);
            PixelDraw.AddRadialGlow(tex, cx, gy + 6, 12f, new Color(1f, 0.65f, 0.22f, 0.24f), 2.1f);

            // Creeping moss patches
            PixelDraw.FillRect(tex, 5, 5, 7, 4, moss); PixelDraw.FillRect(tex, 6, 8, 4, 2, mossLit);
            PixelDraw.FillRect(tex, w - 12, 5, 7, 3, moss);
            PixelDraw.FillRect(tex, 6, roofY - 1, 6, 2, moss); PixelDraw.FillRect(tex, w - 13, roofY - 1, 5, 2, mossLit);
            PixelDraw.DrawRectOutline(tex, 4, 2, w - 8, wallH, OutlineDark);
        }

        // =====================================================================
        // 4. SEAMLESS 64x64 LUXURY GROUND TILES
        // =====================================================================
        private static Sprite CreateMarbleCheckerTile()
        {
            const int S = 64;
            Texture2D tex = PixelDraw.CreateBlank(S, S, FilterMode.Point, TextureWrapMode.Repeat);
            Color obsA = H("#130e1c"), obsB = H("#1b1426"), obsVein = H("#322645"), obsHi = H("#261d36");
            Color ivA = H("#4d4257"), ivB = H("#5f526b"), ivLit = H("#766885"), ivVein = H("#3a3044");
            Color grout = H("#09060e"), gold = H("#c99d45"), goldDark = H("#826124");

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    int lx = x % 16, ly = y % 16;
                    if (lx == 0 || ly == 0) { tex.SetPixel(x, y, grout); continue; }
                    bool isIvory = (((x / 16) + (y / 16)) & 1) == 0;
                    float n = ValueNoiseWrap(x, y, S, 8, 701), fine = PixelDraw.Hash01(x, y, 709);
                    bool vein = Mathf.Abs(Mathf.Sin(((x * 2 + y) % S) / (float)S * Mathf.PI * 4f + n * 3.1f)) < 0.085f && fine > 0.35f;

                    Color c = isIvory
                        ? (vein ? ivVein : (ly == 15 || lx == 1 ? ivLit : (n > 0.56f ? ivB : ivA)))
                        : (vein ? obsVein : (ly == 15 && fine > 0.45f ? obsHi : (n > 0.54f ? obsB : obsA)));
                    if ((lx == 2 || lx == 14) && (ly == 2 || ly == 14)) c = gold;
                    else if ((lx == 1 || lx == 15) && (ly == 1 || ly == 15)) c = goldDark;
                    tex.SetPixel(x, y, c);
                }
            }
            PixelDraw.DrawLine(tex, 4, 11, 10, 6, grout); PixelDraw.DrawLine(tex, 10, 6, 13, 8, grout);
            PixelDraw.DrawLine(tex, 38, 44, 44, 37, grout);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
        }

        private static Sprite CreateCrimsonCarpetTile()
        {
            const int S = 64;
            Texture2D tex = PixelDraw.CreateBlank(S, S, FilterMode.Point, TextureWrapMode.Repeat);
            Color deep = H("#470817"), baseR = H("#690f24"), midR = H("#851530"), sheen = H("#9e1c3a");
            Color gold = H("#ddb04e"), goldLit = H("#f7dc88"), goldDark = H("#8f6722");

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float n = ValueNoiseWrap(x, y, S, 16, 131), grain = PixelDraw.Hash01(x, y, 137);
                    Color c = n > 0.62f ? midR : (n < 0.30f ? deep : baseR);
                    if (grain > 0.86f && n > 0.5f) c = sheen;
                    int dx = Mathf.Abs((x % 16) - 8), dy = Mathf.Abs((y % 16) - 8), man = dx + dy;
                    if (man == 7) c = deep; else if (man == 6) c = midR; else if (man <= 2 && (dx == 0 || dy == 0)) c = sheen;

                    if (y == 0 || y == S - 1 || y == 4 || y == S - 5) c = deep;
                    else if (y == 1 || y == S - 2 || y == 5 || y == S - 6) c = ((x & 1) == 0) ? gold : goldDark;
                    else if (y == 2 || y == 3 || y == S - 3 || y == S - 4)
                    {
                        int mx = x % 8;
                        bool scroll = mx == 1 || mx == 2 || mx == 5 || mx == 6;
                        bool bright = (y == 2 || y == S - 3) && (mx == 2 || mx == 5);
                        c = bright ? goldLit : (scroll ? gold : deep);
                    }
                    tex.SetPixel(x, y, c);
                }
            }
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
        }

        private static Sprite CreateDarkSoilTile()
        {
            const int S = 64;
            Texture2D tex = PixelDraw.CreateBlank(S, S, FilterMode.Point, TextureWrapMode.Repeat);
            Color d0 = H("#0e1017"), d1 = H("#151921"), d2 = H("#1e232d");
            Color mossD = H("#152e26"), mossL = H("#20473a"), pebble = H("#474d5e"), twig = H("#2d221f");

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float v = ValueNoiseWrap(x, y, S, 16, 503), m = ValueNoiseWrap(x, y, S, 8, 521), f = PixelDraw.Hash01(x, y, 509);
                    bool dither = ((x + y) & 1) == 0;
                    Color c = v < 0.36f ? d0 : (v < 0.68f ? d1 : d2);
                    if (v < 0.44f && dither) c = d0;
                    if (v > 0.62f && m > 0.46f) c = (m > 0.68f && dither) ? mossL : mossD;
                    if (f > 0.985f) c = pebble;
                    tex.SetPixel(x, y, c);
                }
            }
            int[] tx = { 10, 36, 52 }, ty = { 14, 46, 24 };
            for (int i = 0; i < tx.Length; i++)
                for (int k = 0; k < 4; k++) SetPxWrap(tex, tx[i] + k, ty[i] + (k / 2), twig);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
        }

        private static Sprite CreateWaterPondTile()
        {
            const int S = 64;
            Texture2D tex = PixelDraw.CreateBlank(S, S, FilterMode.Point, TextureWrapMode.Repeat);
            Color abyss = H("#081424"), deep = H("#0e2138"), mid = H("#153454"), sheen = H("#214c75"), silver = H("#7bb3d9"), glint = H("#cfe8ff");

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float w = ValueNoiseWrap(x, y, S, 16, 17), r = ValueNoiseWrap(x * 2, y, S, 8, 53), s = PixelDraw.Hash01(x, y, 61);
                    Color c = w < 0.28f ? abyss : (w < 0.56f ? deep : (w < 0.78f ? mid : sheen));
                    if ((y % 5 == 0) && r > 0.70f) c = r > 0.84f ? silver : sheen;
                    else if ((y % 10 == 2) && r > 0.86f && s > 0.55f) c = glint;
                    tex.SetPixel(x, y, c);
                }
            }
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
        }

        private static Sprite CreateWoodPierTile()
        {
            const int S = 64;
            Texture2D tex = PixelDraw.CreateBlank(S, S, FilterMode.Point, TextureWrapMode.Repeat);
            Color gap = H("#0e0807"), w0 = H("#2f1c16"), w1 = H("#42281f"), w2 = H("#543528"), wLit = H("#6b4636"), nail = H("#16151f"), moss = H("#1f4536");

            for (int y = 0; y < S; y++)
            {
                int plank = y / 8, ly = y % 8, jointX = (plank % 2 == 0) ? 16 : 44;
                for (int x = 0; x < S; x++)
                {
                    if (ly == 0 || x == jointX) { tex.SetPixel(x, y, gap); continue; }
                    float tone = PixelDraw.Hash01(plank, x / 16, 601), grain = ValueNoiseWrap(x, y * 2, S, 8, 607);
                    Color c = (tone + grain * 0.4f) < 0.55f ? w0 : (grain > 0.66f ? w2 : w1);
                    if (ly == 7) c = wLit; else if (ly == 1) c = w0;
                    if ((x == Mod(jointX - 2, S) || x == Mod(jointX + 2, S)) && (ly == 2 || ly == 5)) c = nail;
                    if ((ly == 1 || ly == 2) && ValueNoiseWrap(x, y, S, 16, 619) > 0.78f) c = moss;
                    tex.SetPixel(x, y, c);
                }
            }
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
        }

        // =====================================================================
        // 5. ULTRA-DETAILED PROPS (8 TYPES, CANDELABRA ANIMATED 3 FRAMES)
        // =====================================================================
        private static Sprite CreateCandelabra(int frame)
        {
            Texture2D tex = PixelDraw.CreateBlank(30, 46);
            Color gDark = H("#7c5316"), gold = H("#dca93f"), gLit = H("#fef08a"), wax = H("#f5f0e6"), waxS = H("#cbd5e1");
            Color fOut = frame == 1 ? H("#f97316") : H("#fb923c"), fMid = H("#fde047");

            DrawSoftOvalShadow(tex, 15f, 3.5f, 8.5f, 2.8f, 0.46f);
            PixelDraw.FillRect(tex, 9, 3, 12, 2, gDark); PixelDraw.FillRect(tex, 10, 5, 10, 2, gold); PixelDraw.FillRect(tex, 12, 7, 6, 2, gLit);
            PixelDraw.FillRect(tex, 14, 9, 2, 21, gold); PixelDraw.FillRect(tex, 14, 9, 1, 21, gLit);
            PixelDraw.FillRect(tex, 13, 14, 4, 2, gDark); PixelDraw.FillRect(tex, 13, 21, 4, 2, gLit);
            PixelDraw.DrawLine(tex, 14, 24, 7, 27, gDark, 2); PixelDraw.DrawLine(tex, 14, 25, 7, 28, gold, 1);
            PixelDraw.DrawLine(tex, 16, 24, 23, 27, gDark, 2); PixelDraw.DrawLine(tex, 16, 25, 23, 28, gold, 1);
            PixelDraw.SetPx(tex, 10, 24, gLit); PixelDraw.SetPx(tex, 20, 24, gLit);

            int[] cx = { 7, 15, 23 }, cy = { 28, 30, 28 };
            for (int i = 0; i < 3; i++)
            {
                PixelDraw.FillRect(tex, cx[i] - 2, cy[i] - 1, 5, 2, gold); PixelDraw.FillRect(tex, cx[i] - 1, cy[i], 3, 1, gLit);
                PixelDraw.FillRect(tex, cx[i] - 1, cy[i] + 1, 3, 6, wax); PixelDraw.FillRect(tex, cx[i] + 1, cy[i] + 1, 1, 6, waxS);
                PixelDraw.SetPx(tex, cx[i] - 1, cy[i] + 4, waxS);
                int sway = ((frame + i) % 3) - 1, extraH = ((frame + i) % 2 == 0) ? 1 : 0, fy = cy[i] + 7;
                PixelDraw.FillRect(tex, cx[i] - 1, fy, 3, 3 + extraH, fOut);
                PixelDraw.FillRect(tex, cx[i] + sway, fy + 1, 1, 3 + extraH, fMid);
                PixelDraw.SetPx(tex, cx[i], fy + 1, Color.white);
                if (extraH == 1) PixelDraw.SetPx(tex, cx[i] + sway, fy + 4, fOut);
            }
            if (frame == 2) PixelDraw.SetPx(tex, 16, 43, fMid);
            PixelDraw.AddPixelOutline(tex, OutlineDark, 4);
            PixelDraw.AddRadialGlow(tex, 15f, 36f, frame == 1 ? 12.5f : 11.2f, new Color(1f, 0.80f, 0.32f, 0.38f), 2f);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.08f));
        }

        private static Sprite CreateBrokenColumn()
        {
            Texture2D tex = PixelDraw.CreateBlank(32, 40);
            Color mDark = H("#494257"), mMid = H("#7e7591"), mLit = H("#bdb4cf"), mBr = H("#dfd8eb"), gold = H("#cfa246"), moss = H("#265942");

            DrawSoftOvalShadow(tex, 16f, 4.5f, 11.5f, 3.6f, 0.48f);
            PixelDraw.FillRect(tex, 6, 4, 20, 4, mDark); PixelDraw.FillRect(tex, 7, 7, 18, 2, mLit);
            PixelDraw.FillRect(tex, 8, 9, 16, 2, mMid); PixelDraw.FillRect(tex, 9, 10, 14, 1, gold);
            PixelDraw.FillRect(tex, 9, 11, 14, 20, mMid);
            PixelDraw.FillRect(tex, 9, 11, 2, 20, mBr); PixelDraw.FillRect(tex, 12, 11, 2, 19, mLit);
            PixelDraw.FillRect(tex, 15, 11, 2, 18, mDark); PixelDraw.FillRect(tex, 18, 11, 2, 17, mLit); PixelDraw.FillRect(tex, 21, 11, 2, 15, mDark);
            FillTriangle(tex, 9, 31, 13, 37, 23, 26, mBr); FillTriangle(tex, 13, 37, 17, 33, 23, 26, mLit);
            PixelDraw.DrawLine(tex, 12, 26, 15, 22, mDark); PixelDraw.DrawLine(tex, 15, 22, 14, 19, mDark);
            PixelDraw.FillRect(tex, 8, 8, 4, 3, moss);
            PixelDraw.FillRect(tex, 3, 4, 4, 3, mMid); PixelDraw.SetPx(tex, 4, 6, mBr);
            PixelDraw.FillRect(tex, 25, 4, 5, 4, mMid); PixelDraw.FillRect(tex, 26, 7, 3, 1, mBr); PixelDraw.FillRect(tex, 23, 3, 3, 2, mDark);
            PixelDraw.AddPixelOutline(tex, OutlineDark, 4);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.12f));
        }

        private static Sprite CreateBanquetTable()
        {
            Texture2D tex = PixelDraw.CreateBlank(52, 30);
            Color woodD = H("#2b1512"), wood = H("#47241e"), cDark = H("#5c0a22"), cloth = H("#8a1136"), cLit = H("#be1847");
            Color gold = H("#e0b248"), gLit = H("#fef08a"), silver = H("#cbd5e1"), wine = H("#7f0920");

            DrawSoftOvalShadow(tex, 26f, 4.5f, 22.5f, 4.5f, 0.48f);
            PixelDraw.FillRect(tex, 7, 4, 4, 7, woodD); PixelDraw.FillRect(tex, 8, 4, 2, 7, wood);
            PixelDraw.FillRect(tex, 41, 4, 4, 7, woodD); PixelDraw.FillRect(tex, 42, 4, 2, 7, wood);
            PixelDraw.FillRect(tex, 5, 7, 42, 14, cloth); PixelDraw.FillRect(tex, 6, 15, 40, 7, cLit);
            for (int px = 9; px < 45; px += 6) { PixelDraw.FillRect(tex, px, 7, 2, 8, cDark); PixelDraw.FillRect(tex, px + 2, 8, 1, 7, cLit); }
            PixelDraw.FillRect(tex, 5, 13, 42, 2, gold);
            for (int tx = 6; tx < 46; tx += 4) PixelDraw.SetPx(tex, tx, 12, gLit);

            PixelDraw.FillEllipse(tex, 25f, 18.5f, 5.5f, 2.2f, silver); PixelDraw.FillEllipse(tex, 25f, 19f, 3.5f, 1.3f, Color.white);
            PixelDraw.FillRect(tex, 13, 17, 3, 5, gold); PixelDraw.FillRect(tex, 13, 21, 3, 1, gLit);
            PixelDraw.FillEllipse(tex, 38f, 17.5f, 3.8f, 1.8f, wine);
            PixelDraw.FillRect(tex, 33, 17, 4, 3, gold); PixelDraw.SetPx(tex, 34, 19, gLit);
            PixelDraw.FillRect(tex, 18, 18, 2, 4, H("#f8fafc")); PixelDraw.FillRect(tex, 18, 22, 2, 2, H("#fde047")); PixelDraw.SetPx(tex, 19, 23, Color.white);
            PixelDraw.AddPixelOutline(tex, OutlineDark, 4);
            PixelDraw.AddRadialGlow(tex, 19f, 23f, 7f, new Color(1f, 0.78f, 0.30f, 0.32f), 2f);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.16f));
        }

        private static Sprite CreateTombstone()
        {
            Texture2D tex = PixelDraw.CreateBlank(26, 32);
            Color sDark = H("#2c3140"), sMid = H("#50576b"), sLit = H("#7e87a1"), sBr = H("#a5aec7"), moss = H("#1f4f3c"), mossL = H("#32785b");

            DrawSoftOvalShadow(tex, 13f, 3.8f, 9f, 2.8f, 0.46f);
            PixelDraw.FillRect(tex, 4, 3, 18, 4, sDark); PixelDraw.FillRect(tex, 5, 6, 16, 1, sLit);
            for (int dy = 0; dy < 20; dy++)
            {
                int lean = dy / 9, inset = ArchInset(dy, 14, 20, 6f), x0 = 6 + lean + inset, x1 = 19 + lean - inset;
                for (int px = x0; px <= x1; px++)
                {
                    if (dy >= 15 && dy <= 17 && px >= x1 - 1) continue;
                    Color c = px == x0 ? sBr : (px >= x1 - 2 ? sDark : (px <= x0 + 3 ? sLit : sMid));
                    PixelDraw.SetPx(tex, px, 7 + dy, c);
                }
            }
            PixelDraw.FillRect(tex, 13, 15, 2, 8, sDark); PixelDraw.FillRect(tex, 10, 20, 8, 2, sDark);
            PixelDraw.FillRect(tex, 10, 11, 7, 1, sDark); PixelDraw.FillRect(tex, 11, 9, 5, 1, sDark);
            PixelDraw.FillRect(tex, 5, 4, 6, 4, moss); PixelDraw.FillRect(tex, 6, 7, 4, 2, mossL); PixelDraw.FillRect(tex, 17, 5, 4, 2, moss);
            PixelDraw.FillRect(tex, 19, 4, 2, 4, H("#f8fafc")); PixelDraw.FillRect(tex, 19, 8, 2, 2, H("#fde047"));
            PixelDraw.AddPixelOutline(tex, OutlineDark, 3);
            PixelDraw.AddRadialGlow(tex, 20f, 9f, 6.5f, new Color(1f, 0.76f, 0.30f, 0.30f), 2f);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.12f));
        }

        private static Sprite CreateBoulder()
        {
            Texture2D tex = PixelDraw.CreateBlank(36, 28);
            Color rDark = H("#1e2330"), rMid = H("#384054"), rLit = H("#5d6885"), rBr = H("#828fad"), mDark = H("#194233"), mLit = H("#2b6e55");

            DrawSoftOvalShadow(tex, 18f, 4.5f, 14.5f, 4f, 0.50f);
            FillDitherEllipse(tex, 17f, 12.5f, 12.5f, 9f, rMid, rDark, rLit, 911);
            FillDitherEllipse(tex, 24f, 10f, 6.5f, 5.5f, rDark, rDark, rMid, 919);
            FillTriangle(tex, 9, 17, 16, 21, 21, 15, rBr);
            PixelDraw.DrawLine(tex, 14, 15, 19, 10, rDark, 2); PixelDraw.DrawLine(tex, 19, 10, 23, 12, rDark, 1);
            PixelDraw.FillEllipse(tex, 13.5f, 18.5f, 6f, 3f, mDark); PixelDraw.FillEllipse(tex, 12.5f, 19.2f, 4.2f, 2f, mLit);
            PixelDraw.FillEllipse(tex, 22f, 14.5f, 3f, 1.8f, mDark);
            PixelDraw.FillRect(tex, 4, 5, 4, 3, rMid); PixelDraw.SetPx(tex, 5, 7, rLit); PixelDraw.FillRect(tex, 29, 5, 3, 2, rDark);
            PixelDraw.AddPixelOutline(tex, OutlineDark, 4);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.16f));
        }

        private static Sprite CreateGlowMushroom()
        {
            Texture2D tex = PixelDraw.CreateBlank(24, 22);
            Color sDark = H("#94a3b8"), sLit = H("#e2e8f0"), gill = H("#67e8f9"), cDark = H("#0284c7"), cMid = H("#22d3ee");

            DrawSoftOvalShadow(tex, 12f, 3f, 8f, 2.2f, 0.38f);
            PixelDraw.FillRect(tex, 5, 3, 2, 6, sLit); PixelDraw.FillRect(tex, 6, 3, 1, 6, sDark);
            PixelDraw.FillEllipse(tex, 6f, 10f, 4.2f, 2.6f, cDark); PixelDraw.FillEllipse(tex, 5.5f, 10.6f, 3.2f, 1.8f, cMid); PixelDraw.SetPx(tex, 5, 11, Color.white);

            PixelDraw.FillRect(tex, 11, 3, 3, 9, sLit); PixelDraw.FillRect(tex, 13, 3, 1, 9, sDark);
            PixelDraw.FillEllipse(tex, 12.5f, 12f, 4.8f, 1.6f, gill);
            PixelDraw.FillEllipse(tex, 12.5f, 13.8f, 5.4f, 3.4f, cDark); PixelDraw.FillEllipse(tex, 12f, 14.6f, 4.2f, 2.4f, cMid);
            PixelDraw.SetPx(tex, 10, 15, Color.white); PixelDraw.SetPx(tex, 13, 16, Color.white); PixelDraw.SetPx(tex, 15, 14, Color.white);

            PixelDraw.FillRect(tex, 17, 3, 2, 5, sLit); PixelDraw.FillEllipse(tex, 18f, 9f, 3.4f, 2.2f, cMid); PixelDraw.SetPx(tex, 17, 10, Color.white);
            PixelDraw.AddPixelOutline(tex, OutlineDark, 3);
            PixelDraw.SetPx(tex, 8, 19, gill); PixelDraw.SetPx(tex, 16, 18, Color.white);
            PixelDraw.AddRadialGlow(tex, 12f, 12f, 10.5f, new Color(0.18f, 0.88f, 1f, 0.36f), 1.9f);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.16f));
        }

        private static Sprite CreateBallMaskDecal()
        {
            Texture2D tex = PixelDraw.CreateBlank(26, 18);
            Color gDark = H("#996b1f"), gold = H("#eab308"), gLit = H("#fef08a"), crim = H("#be123c"), crimL = H("#fb7185"), sil = H("#e2e8f0");

            DrawSoftOvalShadow(tex, 12f, 8.5f, 9f, 4.8f, 0.36f);
            PixelDraw.DrawLine(tex, 17, 9, 23, 12, crim, 2); PixelDraw.DrawLine(tex, 23, 12, 21, 15, crimL, 1); PixelDraw.DrawLine(tex, 5, 8, 2, 5, crim, 2);
            PixelDraw.FillEllipse(tex, 11.5f, 9f, 7.2f, 4.0f, gold);
            PixelDraw.FillEllipse(tex, 11.5f, 10f, 6.2f, 2.6f, gLit); PixelDraw.FillEllipse(tex, 11.5f, 7.2f, 5.5f, 1.8f, gDark);
            PixelDraw.FillRect(tex, 4, 11, 2, 2, gLit); PixelDraw.FillRect(tex, 18, 11, 2, 2, gLit);
            PixelDraw.FillEllipse(tex, 8.2f, 9.2f, 2.1f, 1.3f, OutlineDark); PixelDraw.FillEllipse(tex, 14.8f, 9.2f, 2.1f, 1.3f, OutlineDark);
            PixelDraw.SetPx(tex, 11, 11, crim); PixelDraw.SetPx(tex, 12, 11, crimL); PixelDraw.SetPx(tex, 11, 8, sil); PixelDraw.SetPx(tex, 12, 8, sil);
            PixelDraw.FillRect(tex, 4, 3, 2, 2, crim); PixelDraw.SetPx(tex, 5, 4, crimL); PixelDraw.FillRect(tex, 20, 4, 2, 2, crimL);
            PixelDraw.AddPixelOutline(tex, OutlineDark, 2);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
        }

        private static Sprite CreateFallenMirror()
        {
            Texture2D tex = PixelDraw.CreateBlank(34, 22);
            Color gDark = H("#855717"), gold = H("#d4a437"), gLit = H("#fef08a"), glDark = H("#475569"), glMid = H("#94a3b8"), glLit = H("#e2e8f0");

            DrawSoftOvalShadow(tex, 17f, 10f, 14f, 7.2f, 0.38f);
            PixelDraw.FillEllipse(tex, 16.5f, 11f, 12.8f, 7.2f, gDark);
            PixelDraw.FillEllipse(tex, 16.5f, 11.4f, 11.8f, 6.4f, gold); PixelDraw.FillEllipse(tex, 15.5f, 12.4f, 10.2f, 5.2f, gLit);
            PixelDraw.FillCircle(tex, 3.8f, 11.2f, 2.4f, gold); PixelDraw.SetPx(tex, 3, 12, gLit);

            PixelDraw.FillEllipse(tex, 16.5f, 11f, 9.6f, 4.8f, glDark); PixelDraw.FillEllipse(tex, 16.2f, 11.4f, 8.8f, 4.1f, glMid);
            PixelDraw.DrawLine(tex, 10, 14, 17, 8, glLit, 2); PixelDraw.DrawLine(tex, 14, 15, 21, 9, Color.white, 1);
            PixelDraw.DrawLine(tex, 19, 11, 10, 9, OutlineDark); PixelDraw.DrawLine(tex, 19, 11, 24, 14, OutlineDark);
            PixelDraw.DrawLine(tex, 19, 11, 22, 7, OutlineDark); PixelDraw.DrawLine(tex, 19, 11, 15, 15, OutlineDark);
            PixelDraw.SetPx(tex, 19, 11, Color.white);
            FillTriangle(tex, 28, 4, 32, 6, 29, 8, glLit); PixelDraw.SetPx(tex, 30, 6, Color.white);

            PixelDraw.AddPixelOutline(tex, OutlineDark, 2);
            PixelDraw.AddRadialGlow(tex, 17f, 12f, 9f, new Color(0.80f, 0.90f, 1f, 0.22f), 2.1f);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
        }
    }
}
