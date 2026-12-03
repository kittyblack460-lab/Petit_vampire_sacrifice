using UnityEngine;
using static CrimsonCampus.EnvSpriteShared;
using static CrimsonCampus.EnvBuildingDecor;

namespace CrimsonCampus
{
    /// <summary>
    /// Museum-grade gothic pixel-art renderer for Map 1: "Le Cloitre des Roses Noires" (cloister).
    /// Covers the 4 bespoke sanctuary pavilions, cloister obstacles, moonlit gravel tile, and props.
    /// </summary>
    internal static class EnvCloisterArt
    {
        private static Color H(string hex) => PixelDraw.Hex(hex);

        internal static bool TryDrawBuilding(string id, Texture2D tex, int w, int h, BuildingData b)
        {
            if (tex == null || b == null || string.IsNullOrEmpty(id)) return false;
            switch (id)
            {
                case "glasshouse": DrawGlasshouse(tex, w, h, b); return true;
                case "chapel": DrawChapel(tex, w, h, b); return true;
                case "crypt": DrawCrypt(tex, w, h, b); return true;
                case "basin_pavilion": DrawBasinPavilion(tex, w, h, b); return true;
                default: return false;
            }
        }

        internal static bool TryDrawRectObstacle(Texture2D tex, int w, int h, MapObstacleRect obs)
        {
            if (tex == null || obs == null || string.IsNullOrEmpty(obs.VisualKind)) return false;
            switch (obs.VisualKind)
            {
                case "cloister_arch": DrawCloisterArch(tex, w, h, obs); return true;
                case "hedge": DrawHedge(tex, w, h, obs); return true;
                case "pond": DrawPond(tex, w, h, obs); return true;
                default: return false;
            }
        }

        internal static Sprite TryGetGroundTileSprite(string kind)
        {
            if (kind != "gravel") return null;
            const string key = "env_cloister_gravel";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;
            Sprite sp = CreateCloisterGravelTile();
            SpriteCache[key] = sp;
            return sp;
        }

        internal static Sprite TryGetPropSprite(string kind, int animFrame)
        {
            if (string.IsNullOrEmpty(kind)) return null;
            string key = "env_cloister_prop_" + kind;
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;
            Sprite sp;
            switch (kind)
            {
                case "rose_arch": sp = CreateRoseArch(); break;
                case "angel_statue": sp = CreateAngelStatue(); break;
                case "hanging_lantern": sp = CreateHangingLantern(); break;
                case "lily_pad": sp = CreateLilyPad(); break;
                default: return null;
            }
            SpriteCache[key] = sp;
            return sp;
        }

        // =====================================================================
        // 1. BESPOKE BUILDINGS (12 px/unit)
        // =====================================================================

        /// <summary>Victorian wrought-iron &amp; emerald glass conservatory with barrel vault and cupola.</summary>
        private static void DrawGlasshouse(Texture2D tex, int w, int h, BuildingData b)
        {
            int cx = w / 2;
            int dwarfTop = Mathf.Clamp(Mathf.RoundToInt(h * 0.21f), 16, h - 32);
            int wallTop = Mathf.Clamp(Mathf.RoundToInt(h * 0.58f), dwarfTop + 18, h - 22);
            int vaultTop = Mathf.Clamp(Mathf.RoundToInt(h * 0.78f), wallTop + 10, h - 10);

            Color ironDark = H("#112126"), ironMid = H("#1e3a40"), ironLit = H("#5eead4");
            Color stoneBase = H("#2a3b42"), stoneLit = H("#526b73"), moss = H("#1d5943");
            Color glassDeep = H("#0d2f33"), glassMid = H("#155e63"), glassGlow = H("#2dd4bf"), glassSpec = H("#ccfbf1");

            // Mossy stone dwarf-wall base & plinth
            DrawStoneWallCourses(tex, 4, 4, w - 8, dwarfTop - 4, stoneBase, 6, 14, 1011);
            PixelDraw.FillRect(tex, 2, 0, w - 4, 5, H("#162126")); PixelDraw.FillRect(tex, 2, 4, w - 4, 2, stoneLit);
            PixelDraw.FillRect(tex, 3, dwarfTop - 2, w - 6, 3, stoneLit); PixelDraw.FillRect(tex, 3, dwarfTop + 1, w - 6, 1, OutlineDark);
            for (int mx = 6; mx < w - 10; mx += 9)
                if (PixelDraw.Hash01(mx, 3, 1021) > 0.45f) PixelDraw.FillRect(tex, mx, 3, 5, 4, moss);

            // Tall arched glass bays with glowing warm-teal orchids inside
            int bayCount = 6; float bayW = (w - 12) / (float)bayCount;
            PixelDraw.FillRect(tex, 5, dwarfTop + 2, w - 10, wallTop - dwarfTop - 2, glassDeep);
            for (int i = 0; i < bayCount; i++)
            {
                int bx0 = 6 + Mathf.RoundToInt(i * bayW), bw = Mathf.Max(8, 6 + Mathf.RoundToInt((i + 1) * bayW) - 2 - bx0);
                int by = dwarfTop + 3, bh = wallTop - dwarfTop - 5, ocx = bx0 + bw / 2;
                for (int dy = 0; dy < bh; dy++)
                {
                    float t = dy / (float)Mathf.Max(1, bh - 1);
                    int inset = dy > bh * 0.68f ? Mathf.FloorToInt(Mathf.Pow((dy - bh * 0.68f) / Mathf.Max(1f, bh * 0.32f), 2f) * (bw * 0.44f)) : 0;
                    Color pane = Color.Lerp(glassMid, glassGlow, t * 0.65f);
                    for (int dx = inset; dx < bw - inset; dx++)
                        PixelDraw.SetPx(tex, bx0 + dx, by + dy, (((dx + dy) % 13) == 0 && t > 0.35f) ? PixelDraw.Tint(pane, glassSpec, 0.38f) : pane);
                }
                PixelDraw.FillEllipse(tex, ocx, by + 6, bw * 0.32f, 5.5f, H("#0c4a3e"), false);
                PixelDraw.DrawLine(tex, ocx, by + 3, ocx - 3, by + 13, H("#14532d")); PixelDraw.DrawLine(tex, ocx, by + 3, ocx + 3, by + 12, H("#14532d"));
                if (i != 2 && i != 3)
                {
                    int ox = ocx + ((i % 2 == 0) ? 2 : -2);
                    PixelDraw.DrawLine(tex, ocx, by + 7, ox, by + 19, ironLit);
                    PixelDraw.FillCircle(tex, ox, by + 20, 2.2f, H("#f472b6")); PixelDraw.SetPx(tex, ox, by + 21, Color.white);
                }
                PixelDraw.FillRect(tex, bx0 - 2, dwarfTop + 1, 3, wallTop - dwarfTop, ironMid); PixelDraw.FillRect(tex, bx0 - 2, dwarfTop + 1, 1, wallTop - dwarfTop, ironLit);
                PixelDraw.FillRect(tex, bx0, by + bh / 2, bw, 1, ironDark); PixelDraw.FillRect(tex, bx0 + bw / 2, by, 1, bh - 2, ironDark);
                PixelDraw.AddRadialGlow(tex, ocx, by + bh * 0.45f, 16f, new Color(0.18f, 0.90f, 0.76f, 0.16f), 2.1f);
            }

            // Eaves cornice, cast shadow & curved glass barrel-vault roof
            PixelDraw.FillRect(tex, w - 8, dwarfTop + 1, 3, wallTop - dwarfTop, ironMid);
            PixelDraw.FillRect(tex, 1, wallTop - 3, w - 2, 3, new Color(0.03f, 0.08f, 0.10f, 0.48f), true);
            PixelDraw.FillRect(tex, 2, wallTop, w - 4, 3, ironMid); PixelDraw.FillRect(tex, 2, wallTop + 2, w - 4, 1, ironLit);
            PixelDraw.FillRect(tex, 2, wallTop - 1, w - 4, 1, OutlineDark);
            int vaultH = vaultTop - wallTop, ribStep = Mathf.Max(12, Mathf.RoundToInt(bayW));
            for (int dy = 0; dy < vaultH; dy++)
            {
                float t = dy / (float)Mathf.Max(1, vaultH - 1);
                int inset = Mathf.RoundToInt(Mathf.Pow(t, 1.45f) * 14f), x0 = 4 + inset, x1 = w - 4 - inset, py = wallTop + 3 + dy;
                if (py >= h - 4) break;
                for (int px = x0; px <= x1; px++)
                {
                    float shine = -((px - cx) / Mathf.Max(1f, (x1 - x0) * 0.5f)) * 0.55f + t * 0.65f;
                    Color rc = shine > 0.35f ? glassGlow : (shine > -0.15f ? glassMid : glassDeep);
                    if (shine > 0.55f && ((px + dy) % 3 == 0)) rc = PixelDraw.Tint(rc, glassSpec, 0.45f);
                    if (Mathf.Abs((px - 6) % ribStep) <= 1) rc = ironMid;
                    PixelDraw.SetPx(tex, px, py, (px == x0 || px == x1) ? OutlineDark : rc);
                }
            }
            for (int rx = 18; rx < w - 18; rx += 5) { PixelDraw.FillRect(tex, rx, vaultTop + 2, 2, 4, ironLit); PixelDraw.SetPx(tex, rx, vaultTop + 6, glassSpec); }
            PixelDraw.FillRect(tex, 16, vaultTop + 1, w - 32, 2, ironMid);

            // Central ornate glass dome cupola + lantern finial
            float domeRx = Mathf.Min(30f, w * 0.17f), domeRy = Mathf.Max(16f, h - vaultTop - 7), domeCy = vaultTop - 1f;
            for (int py = vaultTop; py < h - 4; py++)
            {
                float dy = (py - domeCy) / domeRy; if (dy < 0f || dy > 1f) continue;
                float halfW = Mathf.Sqrt(Mathf.Max(0f, 1f - dy * dy)) * domeRx;
                int x0 = Mathf.RoundToInt(cx - halfW), x1 = Mathf.RoundToInt(cx + halfW);
                for (int px = x0; px <= x1; px++)
                {
                    float nx = (px - cx) / Mathf.Max(1f, halfW), lit = -nx * 0.6f + dy * 0.5f;
                    Color dc = lit > 0.35f ? glassSpec : (lit > 0.05f ? glassGlow : (lit > -0.30f ? glassMid : glassDeep));
                    if (Mathf.Abs(nx) < 0.06f || Mathf.Abs(Mathf.Abs(nx) - 0.45f) < 0.05f || Mathf.Abs(Mathf.Abs(nx) - 0.82f) < 0.05f) dc = ironMid;
                    PixelDraw.SetPx(tex, px, py, (px == x0 || px == x1) ? OutlineDark : dc);
                }
            }
            int spireY = Mathf.Clamp(Mathf.RoundToInt(domeCy + domeRy - 1), 0, h - 7);
            PixelDraw.FillRect(tex, cx - 3, spireY, 6, 2, ironLit); PixelDraw.FillRect(tex, cx - 1, spireY + 2, 2, Mathf.Min(7, h - spireY - 2), ironLit);
            PixelDraw.SetPx(tex, cx, Mathf.Min(h - 1, spireY + 6), glassSpec);
            PixelDraw.AddRadialGlow(tex, cx, domeCy + domeRy * 0.45f, 26f, new Color(0.28f, 0.96f, 0.82f, 0.24f), 2.1f);

            // Central glass double portico doors + climbing crimson rose ivy
            int doorW = 26, doorH = Mathf.Clamp(wallTop - 12, 26, 42), dx0 = cx - doorW / 2;
            PixelDraw.FillRect(tex, dx0 - 5, 0, doorW + 10, 4, stoneBase); PixelDraw.FillRect(tex, dx0 - 4, 3, doorW + 8, 2, stoneLit);
            PixelDraw.FillRect(tex, dx0 - 3, 5, doorW + 6, doorH + 3, OutlineDark); PixelDraw.FillRect(tex, dx0 - 2, 5, doorW + 4, doorH + 2, ironMid);
            PixelDraw.FillRect(tex, dx0, 6, doorW, doorH, glassGlow); PixelDraw.FillRect(tex, dx0 + 1, 7, doorW - 2, doorH - 6, glassMid);
            PixelDraw.FillRect(tex, cx - 1, 6, 2, doorH, ironDark); PixelDraw.FillRect(tex, dx0, 6 + doorH / 3, doorW, 1, ironDark);
            PixelDraw.FillRect(tex, dx0, 6 + (doorH * 2) / 3, doorW, 1, ironDark); PixelDraw.FillRect(tex, dx0 + 3, 8, 3, doorH - 12, PixelDraw.Tint(glassSpec, glassGlow, 0.5f));
            PixelDraw.AddRadialGlow(tex, cx, 6 + doorH * 0.5f, 20f, new Color(0.35f, 0.98f, 0.85f, 0.24f), 2.0f);
            int[] ivyX = { 8, 13, w - 9, w - 14, dx0 - 3, dx0 + doorW + 3 }, ivyL = { wallTop - 6, 32, wallTop - 6, 34, 28, 28 };
            for (int k = 0; k < ivyX.Length; k++) DrawIvyCluster(tex, ivyX[k], wallTop - (k % 2 == 0 ? 0 : 3), ivyL[k], 11 + k, true);
            PixelDraw.DrawRectOutline(tex, 4, 0, w - 8, wallTop, OutlineDark);
        }

        /// <summary>Ruined gothic sanctuary chapel with bell-tower gable, rose window, flying buttresses and ivy.</summary>
        private static void DrawChapel(Texture2D tex, int w, int h, BuildingData b)
        {
            int cx = w / 2, wallTop = Mathf.Clamp(Mathf.RoundToInt(h * 0.60f), 46, h - 30);
            Color stoneLit = H("#64748b"), stoneMid = H("#3d466b"), stoneDark = H("#1d223b"), silverTrim = b.TrimColor;

            DrawStoneWallCourses(tex, 12, 4, w - 24, wallTop - 4, b.WallColor, 8, 16, 2011);
            PixelDraw.FillRect(tex, 8, 0, w - 16, 6, stoneDark);
            PixelDraw.FillRect(tex, 8, 5, w - 16, 2, stoneLit);

            // Stone flying-buttress flanks + pinnacle spires
            for (int side = -1; side <= 1; side += 2)
            {
                int pierX = side < 0 ? 3 : w - 11, ax0 = side < 0 ? pierX + 7 : pierX, ax1 = side < 0 ? pierX + 18 : pierX - 11;
                PixelDraw.FillRect(tex, pierX, 2, 8, wallTop - 8, stoneMid); PixelDraw.FillRect(tex, pierX, 2, 2, wallTop - 8, stoneLit);
                PixelDraw.FillRect(tex, pierX + 6, 2, 2, wallTop - 8, stoneDark); PixelDraw.DrawRectOutline(tex, pierX, 2, 8, wallTop - 8, OutlineDark);
                FillTriangle(tex, pierX, wallTop - 6, pierX + 4, wallTop + 8, pierX + 8, wallTop - 6, silverTrim);
                PixelDraw.DrawLine(tex, ax0, wallTop - 22, ax1, wallTop - 8, OutlineDark, 5); PixelDraw.DrawLine(tex, ax0, wallTop - 22, ax1, wallTop - 8, stoneLit, 3);
                PixelDraw.DrawLine(tex, ax0, wallTop - 36, ax1, wallTop - 22, OutlineDark, 4); PixelDraw.DrawLine(tex, ax0, wallTop - 36, ax1, wallTop - 22, stoneMid, 2);
            }

            // Steep slate roof with mossy patches & eaves shadow
            DrawRoofShingles(tex, 8, wallTop, w - 16, h - wallTop - 12, b.RoofColor, silverTrim, 2027);
            for (int mx = 22; mx < w - 26; mx += 19) PixelDraw.FillEllipse(tex, mx, wallTop + 8 + (mx % 9), 5f, 2.5f, H("#1e4d3b"), false);
            PixelDraw.FillRect(tex, 6, wallTop - 4, w - 12, 4, new Color(0.03f, 0.02f, 0.08f, 0.56f), true);
            PixelDraw.FillRect(tex, 6, wallTop, w - 12, 3, silverTrim); PixelDraw.FillRect(tex, 6, wallTop - 1, w - 12, 1, OutlineDark);

            // Tall central pointed bell-tower gable + belfry bell + iron cross spire
            int gableHalf = Mathf.Min(34, w / 5), gableSpan = Mathf.Max(18, h - wallTop - 6);
            for (int gy = 0; gy < gableSpan; gy++)
            {
                int half = Mathf.RoundToInt(gableHalf * (1f - gy / (float)gableSpan)), y = wallTop - 6 + gy;
                if (y >= h - 8) break;
                PixelDraw.FillRect(tex, cx - half, y, half * 2, 1, (gy % 6 == 0) ? stoneDark : stoneMid);
                PixelDraw.FillRect(tex, cx - half - 2, y, 3, 1, silverTrim); PixelDraw.FillRect(tex, cx + half - 1, y, 3, 1, silverTrim);
                PixelDraw.SetPx(tex, cx - half - 3, y, OutlineDark); PixelDraw.SetPx(tex, cx + half + 2, y, OutlineDark);
            }
            int bellY = wallTop + 4;
            PixelDraw.FillRect(tex, cx - 5, bellY, 10, 14, OutlineDark); PixelDraw.FillCircle(tex, cx, bellY + 13, 5f, OutlineDark);
            PixelDraw.FillEllipse(tex, cx, bellY + 7, 3.2f, 4f, H("#b45309"), false); PixelDraw.FillRect(tex, cx - 4, bellY + 4, 8, 2, H("#fbbf24"));
            PixelDraw.FillRect(tex, cx - 1, h - 14, 2, 13, silverTrim); PixelDraw.FillRect(tex, cx - 5, h - 7, 10, 2, silverTrim); PixelDraw.SetPx(tex, cx, h - 2, Color.white);

            // Glowing crimson-and-amber stained-glass rose window above arched oak doors
            int roseY = Mathf.Clamp(wallTop - 16, 38, wallTop - 12);
            PixelDraw.FillCircle(tex, cx, roseY, 13f, OutlineDark); PixelDraw.FillCircle(tex, cx, roseY, 11.5f, stoneLit); PixelDraw.FillCircle(tex, cx, roseY, 9.5f, H("#9f1239"));
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI * 0.25f;
                PixelDraw.FillCircle(tex, cx + Mathf.Cos(a) * 6f, roseY + Mathf.Sin(a) * 6f, 2.2f, (k % 2 == 0) ? H("#fbbf24") : H("#f43f5e"));
                PixelDraw.DrawLine(tex, cx, roseY, cx + Mathf.RoundToInt(Mathf.Cos(a) * 9.5f), roseY + Mathf.RoundToInt(Mathf.Sin(a) * 9.5f), OutlineDark);
            }
            PixelDraw.FillCircle(tex, cx, roseY, 3.2f, H("#fef08a"));
            PixelDraw.AddRadialGlow(tex, cx, roseY, 20f, new Color(1.00f, 0.35f, 0.28f, 0.28f), 2.0f);

            DrawGrandEntrance(tex, cx, 26, 26, stoneLit, H("#3b1c26"), H("#eab308"), true, false);
            int[] winXs = { 24, 52, w - 68, w - 40 }, ivyX = { 15, 20, w - 16, w - 21, cx - 26, cx + 26 }, ivyL = { 52, 34, 54, 36, 24, 24 };
            for (int i = 0; i < winXs.Length; i++)
                DrawGothicWindow(tex, winXs[i], 16, 15, 36, stoneDark, silverTrim,
                    (i == 1 || i == 2) ? H("#e11d48") : H("#f59e0b"), (i == 1 || i == 2) ? H("#fde047") : H("#fef3c7"), true, false);
            for (int k = 0; k < ivyX.Length; k++) DrawIvyCluster(tex, ivyX[k], wallTop - 2, ivyL[k], 21 + k, k != 1 && k != 3);
            PixelDraw.DrawRectOutline(tex, 12, 0, w - 24, wallTop, OutlineDark);
        }

        /// <summary>Ancient dark-stone mausoleum-hall with stepped pediment, iron portico gate, and twin lanterns.</summary>
        private static void DrawCrypt(Texture2D tex, int w, int h, BuildingData b)
        {
            int cx = w / 2, wallTop = Mathf.Clamp(Mathf.RoundToInt(h * 0.63f), 46, h - 26);
            Color stoneDark = H("#1f1526"), stoneMid = b.WallColor, stoneLit = H("#6d557d"), roseGold = b.TrimColor, moss = H("#1e4f3c");

            DrawStoneWallCourses(tex, 6, 5, w - 12, wallTop - 5, stoneMid, 8, 16, 3011);
            PixelDraw.FillRect(tex, 2, 0, w - 4, 6, stoneDark);
            PixelDraw.FillRect(tex, 4, 5, w - 8, 2, stoneLit);
            for (int qy = 7; qy < wallTop - 4; qy += 8)
            {
                int qw = ((qy / 8) % 2 == 0) ? 9 : 6;
                PixelDraw.FillRect(tex, 6, qy, qw, 7, stoneLit); PixelDraw.FillRect(tex, 6, qy, qw, 1, stoneDark);
                PixelDraw.FillRect(tex, w - 6 - qw, qy, qw, 7, stoneLit); PixelDraw.FillRect(tex, w - 6 - qw, qy, qw, 1, stoneDark);
            }

            // Carved skull/gargoyle cornice frieze & corner gargoyles
            PixelDraw.FillRect(tex, 4, wallTop - 6, w - 8, 6, stoneDark); PixelDraw.FillRect(tex, 3, wallTop - 1, w - 6, 3, stoneLit); PixelDraw.FillRect(tex, 3, wallTop + 2, w - 6, 1, roseGold);
            for (int sx = 16; sx < w - 16; sx += 18)
            {
                PixelDraw.FillRect(tex, sx, wallTop - 5, 5, 4, stoneLit);
                PixelDraw.SetPx(tex, sx + 1, wallTop - 3, OutlineDark); PixelDraw.SetPx(tex, sx + 3, wallTop - 3, OutlineDark); PixelDraw.SetPx(tex, sx + 2, wallTop - 5, OutlineDark);
            }
            foreach (int gx in new[] { 7, w - 13 })
            {
                PixelDraw.FillRect(tex, gx, wallTop + 3, 6, 7, stoneLit); PixelDraw.FillRect(tex, gx + 1, wallTop + 10, 4, 3, stoneLit);
                PixelDraw.SetPx(tex, gx + 2, wallTop + 11, roseGold); PixelDraw.DrawRectOutline(tex, gx, wallTop + 3, 6, 7, OutlineDark);
            }

            // Stepped mausoleum roof & gothic pediment
            DrawRoofShingles(tex, 8, wallTop + 3, w - 16, Mathf.Max(10, h - wallTop - 15), b.RoofColor, stoneLit, 3023);
            int pedSteps = 6, pedMaxHalf = Mathf.Min(42, w / 3), stepH = Mathf.Max(4, (h - wallTop - 10) / pedSteps);
            for (int s = 0; s < pedSteps; s++)
            {
                int half = pedMaxHalf - s * (pedMaxHalf / (pedSteps + 1)), py = wallTop + 2 + s * stepH;
                PixelDraw.FillRect(tex, cx - half, py, half * 2, stepH, stoneMid); PixelDraw.FillRect(tex, cx - half, py + stepH - 2, half * 2, 2, stoneLit);
                PixelDraw.DrawRectOutline(tex, cx - half, py, half * 2, stepH, OutlineDark);
            }
            PixelDraw.FillCircle(tex, cx, wallTop + 11, 5.5f, OutlineDark); PixelDraw.FillCircle(tex, cx, wallTop + 11, 4.0f, H("#9f1239")); PixelDraw.FillCircle(tex, cx, wallTop + 11, 2.0f, roseGold);
            int apexY = Mathf.Min(h - 9, wallTop + 2 + pedSteps * stepH);
            PixelDraw.FillRect(tex, cx - 2, apexY, 4, 5, stoneLit); PixelDraw.FillRect(tex, cx - 1, apexY + 5, 2, 4, roseGold);

            // Recessed wrought-iron portico gate & twin hanging brass lanterns
            int gateW = 30, gateH = Mathf.Clamp(wallTop - 18, 28, 42), gx0 = cx - gateW / 2;
            PixelDraw.FillRect(tex, gx0 - 8, 0, gateW + 16, 4, stoneDark); PixelDraw.FillRect(tex, gx0 - 6, 4, gateW + 12, 3, stoneLit);
            PixelDraw.FillRect(tex, gx0 - 6, 7, 6, gateH + 2, stoneLit); PixelDraw.FillRect(tex, gx0 + gateW, 7, 6, gateH + 2, stoneLit);
            PixelDraw.DrawRectOutline(tex, gx0 - 6, 7, 6, gateH + 2, OutlineDark); PixelDraw.DrawRectOutline(tex, gx0 + gateW, 7, 6, gateH + 2, OutlineDark);
            PixelDraw.FillRect(tex, gx0 - 8, 7 + gateH, gateW + 16, 4, stoneLit); PixelDraw.FillRect(tex, gx0 - 8, 10 + gateH, gateW + 16, 1, roseGold);
            PixelDraw.FillRect(tex, gx0, 7, gateW, gateH, H("#0a050f"));
            PixelDraw.AddRadialGlow(tex, cx, 7 + gateH * 0.45f, 15f, new Color(0.96f, 0.45f, 0.58f, 0.24f), 1.9f);
            for (int bx = gx0 + 3; bx < gx0 + gateW - 1; bx += 4) { PixelDraw.FillRect(tex, bx, 7, 1, gateH - 2, H("#524861")); PixelDraw.SetPx(tex, bx, 7 + gateH - 3, roseGold); }
            PixelDraw.FillRect(tex, gx0, 7 + gateH / 2, gateW, 2, H("#3a3247")); PixelDraw.FillRect(tex, gx0, 7 + gateH - 5, gateW, 1, H("#3a3247"));

            int lanY = 30;
            foreach (int lx in new[] { gx0 - 11, gx0 + gateW + 10 })
            {
                int bx = lx < cx ? lx : lx - 5;
                PixelDraw.FillRect(tex, bx, lanY + 9, 6, 2, OutlineDark); PixelDraw.FillRect(tex, bx, lanY + 10, 6, 1, H("#92400e"));
                PixelDraw.FillRect(tex, lx, lanY + 6, 2, 4, H("#d97706")); PixelDraw.FillRect(tex, lx - 3, lanY - 1, 8, 8, OutlineDark);
                PixelDraw.FillRect(tex, lx - 2, lanY, 6, 6, H("#f59e0b")); PixelDraw.FillRect(tex, lx - 1, lanY + 1, 4, 4, H("#fef08a")); PixelDraw.SetPx(tex, lx, lanY + 2, Color.white);
                PixelDraw.AddRadialGlow(tex, lx + 0.5f, lanY + 3f, 17f, new Color(1.00f, 0.72f, 0.25f, 0.36f), 1.9f);
            }
            foreach (int sx in new[] { 22, 42, w - 50, w - 30 })
                DrawGothicWindow(tex, sx, 19, 8, 30, stoneDark, stoneLit, H("#fb7185"), H("#fff1f2"), true, false);
            PixelDraw.FillRect(tex, 12, 5, 10, 4, moss); PixelDraw.FillRect(tex, w - 24, 5, 11, 4, moss);
            DrawIvyCluster(tex, 12, wallTop - 4, 40, 31, true); DrawIvyCluster(tex, w - 13, wallTop - 4, 42, 32, true);
            PixelDraw.DrawRectOutline(tex, 6, 0, w - 12, wallTop, OutlineDark);
        }

        /// <summary>Moonlit romantic lakeside stone veranda/gazebo with curved roof and shimmering open gallery.</summary>
        private static void DrawBasinPavilion(Texture2D tex, int w, int h, BuildingData b)
        {
            int cx = w / 2, deckTop = 14, wallTop = Mathf.Clamp(Mathf.RoundToInt(h * 0.59f), 44, h - 30);
            Color stoneDark = H("#1b2b3d"), stoneMid = b.WallColor, stoneLit = H("#64829e"), silverTrim = b.TrimColor;
            Color waterDeep = H("#0c2438"), waterMid = H("#184463"), waterMoon = H("#7dd3fc"), waterSpec = H("#e0f2fe");

            // Stone terrace foundation & wide lakeside steps
            PixelDraw.FillRect(tex, 6, 4, w - 12, deckTop - 4, stoneMid);
            PixelDraw.FillRect(tex, 6, deckTop - 2, w - 12, 2, silverTrim);
            PixelDraw.FillRect(tex, 4, 2, w - 8, 4, stoneDark);
            int stepW = Mathf.Min(56, w / 3);
            PixelDraw.FillRect(tex, cx - stepW / 2 - 4, 0, stepW + 8, 3, stoneDark); PixelDraw.FillRect(tex, cx - stepW / 2 - 4, 2, stepW + 8, 1, stoneLit);
            PixelDraw.FillRect(tex, cx - stepW / 2 - 2, 3, stepW + 4, 3, stoneMid); PixelDraw.FillRect(tex, cx - stepW / 2 - 2, 5, stepW + 4, 1, silverTrim);
            PixelDraw.FillRect(tex, cx - stepW / 2, 6, stepW, 3, stoneLit); PixelDraw.FillRect(tex, cx - stepW / 2, 8, stepW, 1, waterSpec);

            // Open arched gallery interior with moonlit lakeside water shimmer
            int galH = wallTop - deckTop;
            for (int dy = 0; dy < galH; dy++)
            {
                float t = dy / (float)Mathf.Max(1, galH - 1);
                for (int px = 10; px < w - 10; px++)
                {
                    Color c;
                    if (dy < galH * 0.45f)
                    {
                        c = Color.Lerp(waterMid, waterDeep, dy / (galH * 0.45f));
                        if ((dy % 4 == 1) && PixelDraw.Hash01(px / 3, dy, 4019) > 0.56f) c = (Mathf.Abs(px - cx) < 28) ? waterSpec : waterMoon;
                    }
                    else c = Color.Lerp(H("#0e1f30"), H("#1e3b54"), (t - 0.45f) / 0.55f);
                    PixelDraw.SetPx(tex, px, deckTop + dy, c);
                }
            }
            PixelDraw.AddRadialGlow(tex, cx, deckTop + 14f, 34f, new Color(0.55f, 0.85f, 1.00f, 0.25f), 2.0f);

            // Colonnaded pointed gothic arches, hanging moon-lanterns & fluted stone columns
            int bays = 5;
            float span = (w - 20) / (float)bays;
            for (int i = 0; i < bays; i++)
            {
                int bx0 = 10 + Mathf.RoundToInt(i * span), bx1 = 10 + Mathf.RoundToInt((i + 1) * span), bMid = (bx0 + bx1) / 2, bw = bx1 - bx0;
                for (int dy = galH - 14; dy < galH; dy++)
                {
                    int open = Mathf.RoundToInt((1f - Mathf.Pow((dy - (galH - 14)) / 14f, 2f)) * (bw * 0.44f));
                    for (int px = bx0; px < bx1; px++)
                        if (Mathf.Abs(px - bMid) > open)
                            PixelDraw.SetPx(tex, px, deckTop + dy, (Mathf.Abs(Mathf.Abs(px - bMid) - open) <= 1) ? silverTrim : stoneMid);
                }
                if (i % 2 == 0)
                {
                    int ly = wallTop - 13;
                    PixelDraw.FillRect(tex, bMid, ly + 4, 1, 7, OutlineDark);
                    PixelDraw.FillRect(tex, bMid - 2, ly, 5, 5, OutlineDark);
                    PixelDraw.FillRect(tex, bMid - 1, ly + 1, 3, 3, waterSpec);
                    PixelDraw.AddRadialGlow(tex, bMid, ly + 2f, 11f, new Color(0.65f, 0.90f, 1.00f, 0.28f), 2.0f);
                }
                if (i != 2)
                {
                    PixelDraw.FillRect(tex, bx0 + 3, deckTop + 7, bw - 6, 2, silverTrim);
                    for (int rx = bx0 + 5; rx < bx1 - 4; rx += 5) PixelDraw.FillRect(tex, rx, deckTop, 2, 7, stoneLit);
                }
            }
            for (int i = 0; i <= bays; i++)
            {
                int px = 10 + Mathf.RoundToInt(i * span) - 3;
                PixelDraw.FillRect(tex, px, deckTop, 6, galH, stoneMid); PixelDraw.FillRect(tex, px + 1, deckTop, 2, galH, stoneLit);
                PixelDraw.FillRect(tex, px + 5, deckTop, 1, galH, stoneDark); PixelDraw.FillRect(tex, px - 1, deckTop, 8, 3, silverTrim);
                PixelDraw.FillRect(tex, px - 1, wallTop - 3, 8, 3, silverTrim); PixelDraw.DrawRectOutline(tex, px, deckTop, 6, galH, OutlineDark);
            }

            // Curved pagoda-gothic slate roof with upturned eaves & silver cresting
            int roofH = h - wallTop - 10;
            PixelDraw.FillRect(tex, 4, wallTop - 3, w - 8, 3, new Color(0.02f, 0.04f, 0.10f, 0.50f), true);
            PixelDraw.FillRect(tex, 2, wallTop, w - 4, 3, silverTrim);
            for (int dy = 0; dy < roofH; dy++)
            {
                float t = dy / (float)Mathf.Max(1, roofH - 1);
                int inset = Mathf.RoundToInt(Mathf.Pow(t, 0.72f) * (w * 0.28f)), x0 = 2 + inset, x1 = w - 2 - inset, py = wallTop + 3 + dy;
                if (py >= h - 8) break;
                for (int px = x0; px <= x1; px++)
                {
                    Color rc = Color.Lerp(PixelDraw.Shade(b.RoofColor, 0.75f), stoneLit, t * 0.65f);
                    if (dy % 4 == 0) rc = PixelDraw.Shade(rc, 0.72f); else if (((px + (dy / 4) * 4) % 8) == 0) rc = PixelDraw.Shade(rc, 0.84f);
                    if (px <= x0 + 2 || px >= x1 - 2) rc = silverTrim;
                    PixelDraw.SetPx(tex, px, py, (px == x0 || px == x1) ? OutlineDark : rc);
                }
            }
            PixelDraw.DrawLine(tex, 1, wallTop + 5, 6, wallTop + 1, silverTrim, 2); PixelDraw.DrawLine(tex, w - 2, wallTop + 5, w - 7, wallTop + 1, silverTrim, 2);
            int ridgeY = Mathf.Clamp(wallTop + 3 + roofH, wallTop + 10, h - 9), ridgeHalf = Mathf.Max(12, w / 2 - Mathf.RoundToInt(w * 0.28f) - 2);
            PixelDraw.FillRect(tex, cx - ridgeHalf, ridgeY - 1, ridgeHalf * 2, 2, silverTrim);
            for (int rx = cx - ridgeHalf + 2; rx < cx + ridgeHalf - 2; rx += 5) PixelDraw.FillRect(tex, rx, ridgeY + 1, 1, 3, waterSpec);
            PixelDraw.FillRect(tex, cx - 5, ridgeY, 10, 3, stoneLit); PixelDraw.FillRect(tex, cx - 1, ridgeY + 3, 2, Mathf.Min(8, h - ridgeY - 3), silverTrim);
            PixelDraw.FillCircle(tex, cx, Mathf.Min(h - 3, ridgeY + 6), 2.2f, waterSpec);
            DrawWeepingPaleIvy(tex, 12, wallTop, 38, 41); DrawWeepingPaleIvy(tex, 18, wallTop - 2, 26, 42);
            DrawWeepingPaleIvy(tex, w - 13, wallTop, 40, 43); DrawWeepingPaleIvy(tex, w - 19, wallTop - 2, 28, 44);
            PixelDraw.DrawRectOutline(tex, 6, 4, w - 12, wallTop - 4, OutlineDark);
        }

        private static void DrawWeepingPaleIvy(Texture2D tex, int x, int y, int length, int seed)
        {
            Color vine = H("#14532d"), leaf = H("#2d7a5b"), paleRose = H("#fbcfe8"), paleLit = H("#fff1f2");
            int cx = x;
            for (int i = 0; i < length; i++)
            {
                int cy = y - i;
                if (i % 4 == 0) cx += (PixelDraw.Hash01(i, seed, 4091) > 0.5f) ? 1 : -1;
                PixelDraw.SetPx(tex, cx, cy, vine);
                if (i % 2 == 0) PixelDraw.FillRect(tex, cx + ((i % 4 == 0) ? -1 : 1), cy, 2, 2, leaf);
                if (i % 8 == 3) { PixelDraw.FillRect(tex, cx - 1, cy, 3, 2, paleRose); PixelDraw.SetPx(tex, cx, cy + 1, paleLit); }
            }
        }

        // =====================================================================
        // 2. BESPOKE CLOISTER RECTANGULAR OBSTACLES (12 px/unit)
        // =====================================================================

        private static void DrawPointedArchVoid(Texture2D tex, int x0, int y0, int aw, int ah, Color edgeCol, Color botCol)
        {
            for (int dy = 0; dy < ah; dy++)
            {
                int inset = dy > ah / 2 ? Mathf.FloorToInt(Mathf.Pow((dy - ah / 2f) / Mathf.Max(1f, ah - ah / 2f), 2f) * (aw * 0.46f)) : 0;
                for (int dx = inset; dx < aw - inset; dx++)
                {
                    bool edge = (dx == inset || dx == aw - inset - 1 || dy == ah - 1);
                    PixelDraw.SetPx(tex, x0 + dx, y0 + dy, edge ? edgeCol : (dy < 3 ? botCol : OutlineDark));
                }
            }
        }

        /// <summary>Weathered gothic cloister arcade with pointed arches, carved piers, ivy &amp; warm sconces.</summary>
        private static void DrawCloisterArch(Texture2D tex, int w, int h, MapObstacleRect obs)
        {
            Color stone = obs.PrimaryColor, stoneDark = PixelDraw.Shade(stone, 0.58f), stoneLit = PixelDraw.Shade(stone, 1.28f);
            Color moss = obs.AccentColor, trim = obs.TrimColor, rose = H("#e11d48"), archDeep = H("#121521");

            PixelDraw.FillRect(tex, 1, 0, w - 2, 4, new Color(0.02f, 0.01f, 0.06f, 0.52f), true);
            DrawStoneWallCourses(tex, 2, 3, w - 4, h - 6, stone, 6, 12, 5011);
            PixelDraw.FillRect(tex, 1, h - 5, w - 2, 3, stoneLit); PixelDraw.FillRect(tex, 1, h - 3, w - 2, 2, trim); PixelDraw.FillRect(tex, 1, h - 6, w - 2, 1, stoneDark);

            if (w >= h)
            {
                int archH = Mathf.Clamp(h - 11, 8, 16), idx = 0;
                for (int px = 4; px < w - 12; px += 24, idx++)
                {
                    PixelDraw.FillRect(tex, px, 3, 6, h - 7, stoneLit); PixelDraw.FillRect(tex, px, 3, 2, h - 7, trim);
                    PixelDraw.FillRect(tex, px + 5, 3, 1, h - 7, stoneDark); PixelDraw.FillRect(tex, px - 1, 3, 8, 2, stoneDark);
                    int ax0 = px + 7, aw = Mathf.Min(15, w - ax0 - 5);
                    if (aw >= 8) { DrawPointedArchVoid(tex, ax0, 4, aw, archH, stoneDark, archDeep); PixelDraw.FillRect(tex, ax0 + aw / 2 - 1, 4 + archH, 3, 2, trim); }
                    if (idx % 2 == 1)
                    {
                        int sy = Mathf.Clamp(h / 2, 9, h - 8);
                        PixelDraw.FillRect(tex, px + 2, sy - 2, 2, 2, H("#92400e")); PixelDraw.FillRect(tex, px + 2, sy, 2, 2, H("#fde047")); PixelDraw.SetPx(tex, px + 2, sy + 1, Color.white);
                        PixelDraw.AddRadialGlow(tex, px + 2.5f, sy + 0.5f, 7f, new Color(1.00f, 0.78f, 0.30f, 0.34f), 2.0f);
                    }
                    else { PixelDraw.FillRect(tex, px + 1, h - 8, 5, 4, moss); PixelDraw.FillRect(tex, px + 2, h - 11, 3, 4, PixelDraw.Shade(moss, 1.25f)); PixelDraw.SetPx(tex, px + 3, h - 8, rose); }
                }
            }
            else
            {
                int idx = 0;
                for (int py = 8; py < h - 16; py += 22, idx++)
                {
                    PixelDraw.FillRect(tex, 2, py, w - 4, 6, stoneLit); PixelDraw.FillRect(tex, 2, py + 4, w - 4, 2, trim); PixelDraw.FillRect(tex, 2, py, w - 4, 1, stoneDark);
                    int nh = Mathf.Min(13, h - py - 10), nw = Mathf.Max(8, w - 12);
                    if (nh >= 6) DrawPointedArchVoid(tex, (w - nw) / 2, py + 6, nw, nh, stoneDark, OutlineDark);
                    if (idx % 2 == 0)
                    {
                        int sx = w / 2;
                        PixelDraw.FillRect(tex, sx - 1, py + 2, 2, 2, H("#fde047")); PixelDraw.SetPx(tex, sx, py + 3, Color.white);
                        PixelDraw.AddRadialGlow(tex, sx, py + 2.5f, 7f, new Color(1.00f, 0.78f, 0.30f, 0.34f), 2.0f);
                    }
                    else { PixelDraw.FillRect(tex, 3, py + 1, 6, 5, moss); PixelDraw.FillRect(tex, w - 9, py + 2, 5, 4, moss); PixelDraw.SetPx(tex, 5, py + 3, rose); PixelDraw.SetPx(tex, w - 7, py + 4, rose); }
                }
            }
            for (int mx = 4; mx < w - 6; mx += 11)
                if (PixelDraw.Hash01(mx, h, 5039) > 0.55f) PixelDraw.FillRect(tex, mx, h - 5, 4, 2, moss);
            PixelDraw.DrawRectOutline(tex, 2, 3, w - 4, h - 5, OutlineDark);
        }

        /// <summary>Layered sculpted gothic boxwood hedge with iron trellis posts and crimson &amp; black roses.</summary>
        private static void DrawHedge(Texture2D tex, int w, int h, MapObstacleRect obs)
        {
            Color baseC = obs.PrimaryColor, deep = PixelDraw.Shade(baseC, 0.48f), dark = PixelDraw.Shade(baseC, 0.72f);
            Color lit = H("#28785a"), moonRim = H("#5eead4"), iron = H("#1c1a2e"), ironLit = H("#474566");
            Color crimson = obs.AccentColor, crimsonLit = H("#fda4af"), blackRose = H("#24091c"), blackRoseRim = H("#881337");

            PixelDraw.FillRect(tex, 2, 0, w - 4, 4, new Color(0.02f, 0.01f, 0.05f, 0.52f), true);
            for (int y = 3; y < h - 1; y++)
            {
                for (int x = 2; x < w - 2; x++)
                {
                    int wave = Mathf.RoundToInt(Mathf.Sin(x * 0.42f) * 1.2f);
                    if (y > h - 3 + wave) continue;
                    float n = PixelDraw.Hash01(x, y, 5101), clump = ValueNoiseWrap(x, y, 64, 4, 5113);
                    Color c;
                    if (y < 7) c = n > 0.55f ? dark : deep;
                    else if ((y == h - 3 + wave || y == h - 4 + wave) && n > 0.35f) c = PixelDraw.Tint(lit, moonRim, 0.32f);
                    else if (y >= h - 7 + wave) c = (clump > 0.45f || n > 0.52f) ? lit : baseC;
                    else c = clump > 0.65f ? lit : (clump < 0.32f ? dark : baseC);
                    PixelDraw.SetPx(tex, x, y, c);
                }
            }
            if (w >= h)
            {
                for (int px = 12; px < w - 10; px += 28)
                {
                    PixelDraw.FillRect(tex, px, 3, 3, h - 4, iron); PixelDraw.FillRect(tex, px, 3, 1, h - 5, ironLit);
                    PixelDraw.FillRect(tex, px - 1, h - 3, 5, 2, ironLit); PixelDraw.SetPx(tex, px + 1, h - 1, H("#cbd5e1"));
                }
            }
            else
            {
                for (int py = 12; py < h - 12; py += 26)
                {
                    PixelDraw.FillRect(tex, 2, py, w - 4, 3, iron); PixelDraw.FillRect(tex, 2, py + 2, w - 4, 1, ironLit);
                    PixelDraw.FillRect(tex, w / 2 - 2, py - 1, 4, 5, ironLit);
                }
            }
            int clusters = Mathf.Max(6, (w * h) / 180);
            for (int i = 0; i < clusters; i++)
            {
                int rx = 5 + Mathf.FloorToInt(PixelDraw.Hash01(i, 1, 5153) * Mathf.Max(1, w - 10));
                int ry = 7 + Mathf.FloorToInt(PixelDraw.Hash01(i, 2, 5153) * Mathf.Max(1, h - 13));
                bool isBlack = (i % 3 == 0);
                PixelDraw.FillRect(tex, rx - 1, ry - 1, 4, 3, deep);
                PixelDraw.FillRect(tex, rx, ry, 3, 2, isBlack ? blackRose : crimson);
                PixelDraw.SetPx(tex, rx + 1, ry + 1, isBlack ? blackRoseRim : crimsonLit);
            }
            PixelDraw.DrawRectOutline(tex, 2, 3, w - 4, h - 5, OutlineDark);
        }

        /// <summary>Carved gothic stone reflecting pool with shimmering moonlit water, ripples, lilies &amp; spouts.</summary>
        private static void DrawPond(Texture2D tex, int w, int h, MapObstacleRect obs)
        {
            Color rimMid = obs.TrimColor, rimDark = PixelDraw.Shade(rimMid, 0.56f), rimLit = PixelDraw.Tint(rimMid, H("#e2e8f0"), 0.35f);
            Color waterMid = obs.PrimaryColor, waterDeep = PixelDraw.Shade(waterMid, 0.55f), waterBright = H("#256280");
            Color moonSilver = H("#bae6fd"), moss = H("#265c44"), padDark = H("#154734"), padLit = obs.AccentColor;

            PixelDraw.FillRect(tex, 0, 0, w, 3, new Color(0.02f, 0.01f, 0.06f, 0.48f), true);
            PixelDraw.FillRect(tex, 1, 1, w - 2, h - 2, rimDark);
            PixelDraw.FillRect(tex, 2, 2, w - 4, h - 4, rimMid);
            PixelDraw.FillRect(tex, 2, h - 4, w - 4, 2, rimLit);
            PixelDraw.FillRect(tex, 2, 2, 2, h - 4, rimLit);
            for (int x = 10; x < w - 10; x += 12) { PixelDraw.FillRect(tex, x, 2, 1, 4, rimDark); PixelDraw.FillRect(tex, x, h - 6, 1, 4, rimDark); }
            for (int y = 8; y < h - 8; y += 10) { PixelDraw.FillRect(tex, 2, y, 4, 1, rimDark); PixelDraw.FillRect(tex, w - 6, y, 4, 1, rimDark); }

            int ix0 = 6, iy0 = 6, ix1 = w - 6, iy1 = h - 6;
            float wCx = w * 0.5f, wCy = h * 0.5f;
            for (int y = iy0; y < iy1; y++)
            {
                for (int x = ix0; x < ix1; x++)
                {
                    int edge = Mathf.Min(Mathf.Min(x - ix0, ix1 - 1 - x), Mathf.Min(y - iy0, iy1 - 1 - y));
                    Color wc = edge < 2 ? waterDeep : (ValueNoiseWrap(x, y, 64, 8, 5209) > 0.62f ? waterBright : waterMid);
                    if (y >= iy1 - 3) wc = PixelDraw.Shade(wc, 0.65f);
                    float dx = (x - wCx) / Mathf.Max(1f, w * 0.35f), dy = (y - wCy) / Mathf.Max(1f, h * 0.35f);
                    if ((dx * dx + dy * dy < 0.85f) && (y % 4 == 0) && ((x + y * 2) % 9 < 4)) wc = Color.Lerp(waterBright, moonSilver, 0.70f);
                    else if ((y % 6 == 2) && (PixelDraw.Hash01(x / 3, y, 5231) > 0.78f)) wc = Color.Lerp(wc, moonSilver, 0.45f);
                    PixelDraw.SetPx(tex, x, y, wc);
                }
            }
            PixelDraw.AddRadialGlow(tex, wCx, wCy, Mathf.Min(w, h) * 0.45f, new Color(0.58f, 0.86f, 1.00f, 0.16f), 2.0f);

            int lilyCount = Mathf.Max(3, (w * h) / 620);
            for (int i = 0; i < lilyCount; i++)
            {
                int lx = ix0 + 6 + Mathf.FloorToInt(PixelDraw.Hash01(i, 3, 5273) * Mathf.Max(1, (ix1 - ix0) - 12));
                int ly = iy0 + 5 + Mathf.FloorToInt(PixelDraw.Hash01(i, 5, 5273) * Mathf.Max(1, (iy1 - iy0) - 10));
                PixelDraw.FillEllipse(tex, lx, ly - 1, 4.0f, 2.8f, waterDeep, false);
                PixelDraw.FillEllipse(tex, lx, ly, 3.8f, 2.5f, padDark, false);
                PixelDraw.FillEllipse(tex, lx - 0.5f, ly + 0.4f, 2.8f, 1.8f, padLit, false);
                PixelDraw.SetPx(tex, lx + 2, ly, waterMid); PixelDraw.SetPx(tex, lx + 3, ly, waterMid);
                if (i % 2 == 0) { PixelDraw.FillRect(tex, lx - 1, ly, 3, 2, (i % 4 == 0) ? H("#fbcfe8") : Color.white); PixelDraw.SetPx(tex, lx, ly + 1, H("#fde047")); }
            }
            int[,] corners = { { 1, 1 }, { w - 7, 1 }, { 1, h - 7 }, { w - 7, h - 7 } };
            for (int c = 0; c < 4; c++)
            {
                int cx0 = corners[c, 0], cy0 = corners[c, 1];
                PixelDraw.FillRect(tex, cx0, cy0, 6, 6, rimLit);
                PixelDraw.DrawRectOutline(tex, cx0, cy0, 6, 6, OutlineDark);
                PixelDraw.FillRect(tex, cx0 + 1, cy0 + 1, 3, 2, moss);
                PixelDraw.FillRect(tex, cx0 < w / 2 ? cx0 + 6 : cx0 - 2, cy0 < h / 2 ? cy0 + 5 : cy0 - 1, 2, 2, moonSilver);
            }
            PixelDraw.DrawRectOutline(tex, 1, 1, w - 2, h - 2, OutlineDark);
            PixelDraw.DrawRectOutline(tex, ix0 - 1, iy0 - 1, (ix1 - ix0) + 2, (iy1 - iy0) + 2, rimDark);
        }

        // =====================================================================
        // 3. SEAMLESS MOONLIT CLOISTER GRAVEL TILE (64x64, Repeat, ppu=16)
        // =====================================================================
        private static Sprite CreateCloisterGravelTile()
        {
            const int S = 64;
            Texture2D tex = PixelDraw.CreateBlank(S, S, FilterMode.Point, TextureWrapMode.Repeat);
            Color gDeep = H("#221f2d"), gBase = H("#2c293a"), gMid = H("#383449"), gLit = H("#49445c");
            Color pebLit = H("#6f6a87"), pebMoon = H("#938ead"), mossDark = H("#1b4235"), mossLit = H("#2d6a4f");
            Color petalDark = H("#9f1239"), petalLit = H("#f43f5e");

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float macro = ValueNoiseWrap(x, y, S, 16, 6011), fine = PixelDraw.Hash01(x, y, 6029);
                    float rake = Mathf.Sin(((y + Mathf.Sin((x / (float)S) * Mathf.PI * 2f) * 1.4f) / (float)S) * Mathf.PI * 16f);
                    Color c = macro < 0.35f ? gBase : (macro < 0.72f ? gMid : gLit);
                    if (rake < -0.62f) c = PixelDraw.Shade(c, 0.82f);
                    else if (rake > 0.68f) c = PixelDraw.Tint(c, pebLit, 0.16f);
                    if (fine < 0.14f) c = gDeep;
                    else if (fine > 0.88f) c = gLit;
                    if (macro < 0.28f && fine > 0.76f) c = (fine > 0.88f) ? mossLit : mossDark;
                    tex.SetPixel(x, y, c);
                }
            }
            for (int i = 0; i < 36; i++)
            {
                int px = Mathf.FloorToInt(PixelDraw.Hash01(i, 1, 6067) * S), py = Mathf.FloorToInt(PixelDraw.Hash01(i, 2, 6067) * S);
                SetPxWrap(tex, px, py - 1, gDeep); SetPxWrap(tex, px, py, (i % 5 == 0) ? pebMoon : pebLit);
                if (i % 5 == 0) { SetPxWrap(tex, px + 1, py, pebLit); SetPxWrap(tex, px + 1, py - 1, gDeep); }
            }
            for (int i = 0; i < 12; i++)
            {
                int px = Mathf.FloorToInt(PixelDraw.Hash01(i, 7, 6101) * S), py = Mathf.FloorToInt(PixelDraw.Hash01(i, 9, 6101) * S);
                SetPxWrap(tex, px, py, petalDark); SetPxWrap(tex, px + 1, py, petalLit);
                if (i % 3 == 0) SetPxWrap(tex, px, py + 1, petalLit);
            }
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
        }

        // =====================================================================
        // 4. SIGNATURE CLOISTER PROPS
        // =====================================================================

        /// <summary>Ornate gothic wrought-iron rose arch with scrollwork, lush ivy, crimson &amp; black roses.</summary>
        private static Sprite CreateRoseArch()
        {
            Texture2D tex = PixelDraw.CreateBlank(48, 50);
            Color stoneDark = H("#363b4d"), stoneLit = H("#78809c"), ironDark = H("#161324"), ironLit = H("#4c4669");
            Color vineDark = H("#0f3d28"), vineMid = H("#1d6342"), vineLit = H("#34a873");
            Color roseDark = H("#881337"), roseMid = H("#e11d48"), roseLit = H("#fda4af"), blackRose = H("#2a0a1e");

            DrawSoftOvalShadow(tex, 8f, 3.2f, 5.5f, 2.2f, 0.45f);
            DrawSoftOvalShadow(tex, 40f, 3.2f, 5.5f, 2.2f, 0.45f);
            foreach (int px in new[] { 5, 37 })
            {
                PixelDraw.FillRect(tex, px, 3, 6, 5, stoneDark);
                PixelDraw.FillRect(tex, px + 1, 4, 4, 3, stoneLit);
                PixelDraw.FillRect(tex, px, 7, 6, 1, stoneLit);
            }
            foreach (int px in new[] { 6, 38 })
            {
                PixelDraw.FillRect(tex, px, 8, 4, 22, ironDark); PixelDraw.FillRect(tex, px + 1, 8, 1, 22, ironLit);
                for (int y = 11; y < 27; y += 5)
                {
                    int ox = (px < 24) ? 4 : -1;
                    PixelDraw.SetPx(tex, px + ox, y, ironLit); PixelDraw.SetPx(tex, px + ox + (px < 24 ? 1 : -1), y + 1, ironDark); PixelDraw.SetPx(tex, px + ox, y + 2, ironLit);
                }
            }
            for (int a = 0; a <= 180; a += 3)
            {
                float rad = a * Mathf.Deg2Rad, peak = Mathf.Pow(Mathf.Sin(rad), 2.4f) * 3.5f;
                int ax = Mathf.RoundToInt(24f + Mathf.Cos(rad) * 16f), ay = Mathf.RoundToInt(29f + Mathf.Sin(rad) * 14f + peak);
                PixelDraw.FillRect(tex, ax - 1, ay - 1, 3, 3, ironDark); PixelDraw.SetPx(tex, ax, ay + 1, ironLit);
                if (a >= 18 && a <= 162 && a % 24 == 0)
                    PixelDraw.FillCircle(tex, 24f + Mathf.Cos(rad) * 12.5f, 29f + Mathf.Sin(rad) * 10.5f + peak * 0.7f, 1.5f, ironLit);
            }
            PixelDraw.FillRect(tex, 23, 45, 2, 4, ironLit); PixelDraw.SetPx(tex, 24, 48, H("#cbd5e1"));
            for (int a = 0; a <= 180; a += 8)
            {
                float rad = a * Mathf.Deg2Rad, peak = Mathf.Pow(Mathf.Sin(rad), 2.4f) * 3.5f;
                int vx = Mathf.RoundToInt(24f + Mathf.Cos(rad) * 16.2f), vy = Mathf.RoundToInt(29f + Mathf.Sin(rad) * 14.2f + peak);
                PixelDraw.FillCircle(tex, vx, vy, 2.6f, vineDark); PixelDraw.FillCircle(tex, vx - 0.4f, vy + 0.5f, 1.8f, vineMid);
                if (a % 16 == 0) PixelDraw.SetPx(tex, vx, vy + 1, vineLit);
            }
            for (int y = 9; y < 29; y += 3)
            {
                int j = ((y / 3) % 2 == 0) ? -1 : 1;
                PixelDraw.FillRect(tex, 5 + j, y, 5, 3, vineDark); PixelDraw.FillRect(tex, 6 + j, y + 1, 3, 2, vineMid);
                PixelDraw.FillRect(tex, 38 - j, y, 5, 3, vineDark); PixelDraw.FillRect(tex, 39 - j, y + 1, 3, 2, vineMid);
            }
            int[,] roses = { { 7, 13 }, { 6, 21 }, { 9, 28 }, { 13, 36 }, { 19, 42 }, { 24, 44 }, { 29, 42 }, { 35, 36 }, { 39, 28 }, { 41, 20 }, { 40, 12 } };
            for (int i = 0; i < roses.GetLength(0); i++)
            {
                int rx = roses[i, 0], ry = roses[i, 1];
                bool darkVelvet = (i == 3 || i == 7);
                PixelDraw.FillRect(tex, rx - 1, ry - 1, 3, 3, darkVelvet ? blackRose : roseDark);
                PixelDraw.FillRect(tex, rx, ry, 2, 2, darkVelvet ? roseDark : roseMid);
                PixelDraw.SetPx(tex, rx, ry + 1, darkVelvet ? roseMid : roseLit);
            }
            PixelDraw.AddPixelOutline(tex, OutlineDark, 4);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.08f));
        }

        /// <summary>Carved weeping angel statue with feathered wings, robed drapery, moss plinth &amp; moonlit rim.</summary>
        private static Sprite CreateAngelStatue()
        {
            Texture2D tex = PixelDraw.CreateBlank(34, 48);
            Color sDeep = H("#363a4d"), sDark = H("#525870"), sMid = H("#8289a6"), sLit = H("#bac2db"), sRim = H("#e8eefc"), moss = H("#245c44");

            DrawSoftOvalShadow(tex, 17f, 3.5f, 10.5f, 3.2f, 0.46f);
            PixelDraw.FillRect(tex, 7, 3, 20, 3, sDeep); PixelDraw.FillRect(tex, 8, 6, 18, 7, sDark);
            PixelDraw.FillRect(tex, 9, 7, 16, 5, sMid); PixelDraw.DrawRectOutline(tex, 11, 7, 12, 5, sDeep);
            PixelDraw.FillRect(tex, 8, 12, 18, 2, sLit); PixelDraw.FillRect(tex, 9, 13, 16, 1, sRim);
            PixelDraw.FillRect(tex, 8, 4, 5, 3, moss); PixelDraw.SetPx(tex, 10, 7, moss);

            FillTriangle(tex, 14, 33, 2, 39, 7, 15, sMid); FillTriangle(tex, 14, 34, 4, 38, 8, 21, sLit);
            FillTriangle(tex, 20, 33, 32, 39, 27, 15, sDark); FillTriangle(tex, 20, 34, 30, 38, 25, 22, sMid);
            for (int fy = 18; fy <= 34; fy += 4)
            {
                PixelDraw.DrawLine(tex, 13, fy + 3, 5, fy, sDeep); PixelDraw.DrawLine(tex, 13, fy + 4, 6, fy + 1, sRim);
                PixelDraw.DrawLine(tex, 21, fy + 3, 29, fy, sDeep); PixelDraw.DrawLine(tex, 21, fy + 4, 28, fy + 1, sLit);
            }
            FillTriangle(tex, 10, 14, 17, 36, 24, 14, sMid);
            PixelDraw.FillRect(tex, 12, 14, 10, 18, sMid); PixelDraw.FillRect(tex, 12, 14, 4, 18, sLit);
            PixelDraw.FillRect(tex, 13, 15, 1, 16, sRim); PixelDraw.FillRect(tex, 15, 14, 1, 15, sDark);
            PixelDraw.FillRect(tex, 18, 14, 1, 16, sDark); PixelDraw.FillRect(tex, 20, 14, 2, 17, sDeep);
            PixelDraw.FillEllipse(tex, 17f, 35.5f, 4.5f, 5.2f, sLit, false);
            PixelDraw.FillEllipse(tex, 16f, 36.5f, 3.2f, 3.8f, sRim, false);
            PixelDraw.FillEllipse(tex, 17f, 34.5f, 2.8f, 3.0f, sDark, false);
            PixelDraw.FillRect(tex, 14, 31, 6, 4, sLit); PixelDraw.SetPx(tex, 17, 32, sDeep);

            PixelDraw.AddPixelOutline(tex, OutlineDark, 4);
            PixelDraw.AddRadialGlow(tex, 17f, 35f, 10f, new Color(0.75f, 0.88f, 1.00f, 0.20f), 2.1f);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.10f));
        }

        /// <summary>Ornate Victorian wrought-iron hanging lantern post with warm amber glow halo.</summary>
        private static Sprite CreateHangingLantern()
        {
            Texture2D tex = PixelDraw.CreateBlank(28, 46);
            Color ironDark = H("#161224"), ironMid = H("#2e2745"), ironLit = H("#5d5480");
            Color brass = H("#d97706"), amber = H("#f59e0b"), glow = H("#fde047"), core = H("#fffbeb");

            DrawSoftOvalShadow(tex, 10f, 3f, 5.5f, 2.2f, 0.42f);
            PixelDraw.FillRect(tex, 7, 3, 6, 4, ironDark); PixelDraw.FillRect(tex, 8, 4, 4, 3, ironMid);
            PixelDraw.FillRect(tex, 8, 7, 4, 3, ironLit); PixelDraw.FillRect(tex, 9, 10, 3, 27, ironDark);
            PixelDraw.FillRect(tex, 9, 10, 1, 27, ironLit); PixelDraw.FillRect(tex, 8, 18, 5, 2, ironLit);
            PixelDraw.FillRect(tex, 8, 30, 5, 2, ironLit); PixelDraw.FillRect(tex, 10, 37, 9, 2, ironDark);
            PixelDraw.FillRect(tex, 10, 38, 8, 1, ironLit); PixelDraw.FillRect(tex, 18, 33, 2, 5, ironDark);
            PixelDraw.DrawLine(tex, 12, 32, 16, 36, ironLit); PixelDraw.SetPx(tex, 15, 34, ironLit);

            PixelDraw.FillRect(tex, 18, 31, 2, 2, brass); FillTriangle(tex, 14, 28, 19, 32, 24, 28, ironMid);
            PixelDraw.FillRect(tex, 15, 20, 8, 8, ironDark); PixelDraw.FillRect(tex, 16, 21, 6, 6, amber);
            PixelDraw.FillRect(tex, 17, 22, 4, 4, glow); PixelDraw.FillRect(tex, 18, 23, 2, 2, core);
            PixelDraw.FillRect(tex, 18, 20, 1, 8, ironDark); PixelDraw.FillRect(tex, 17, 18, 4, 2, ironMid);
            PixelDraw.SetPx(tex, 19, 17, brass);

            PixelDraw.AddPixelOutline(tex, OutlineDark, 4);
            PixelDraw.AddRadialGlow(tex, 19f, 24f, 11f, new Color(1.00f, 0.78f, 0.30f, 0.40f), 1.8f);
            PixelDraw.AddRadialGlow(tex, 19f, 24f, 6f, new Color(1.00f, 0.94f, 0.65f, 0.32f), 2.2f);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.38f, 0.08f));
        }

        /// <summary>Moonlit notched emerald lily pads with detailed pink-and-ivory blooming lotus flower.</summary>
        private static Sprite CreateLilyPad()
        {
            Texture2D tex = PixelDraw.CreateBlank(24, 18);
            Color waterShadow = new Color(0.03f, 0.08f, 0.14f, 0.45f), clear = new Color(0, 0, 0, 0);
            Color padDeep = H("#113b2d"), padMid = H("#1f6147"), padLit = H("#348c68"), padRim = H("#6ee7b7");
            Color lotusDark = H("#db2777"), lotusPink = H("#f9a8d4"), lotusIvory = H("#fff1f2"), stamen = H("#fde047");

            PixelDraw.FillEllipse(tex, 10.5f, 8.0f, 7.6f, 5.0f, waterShadow, true);
            PixelDraw.FillEllipse(tex, 18.2f, 5.8f, 3.6f, 2.5f, waterShadow, true);
            PixelDraw.FillEllipse(tex, 18.0f, 6.4f, 3.3f, 2.2f, padDeep, false);
            PixelDraw.FillEllipse(tex, 17.6f, 6.8f, 2.4f, 1.5f, padMid, false); PixelDraw.SetPx(tex, 20, 6, clear);

            PixelDraw.FillEllipse(tex, 10.5f, 9.0f, 7.2f, 4.8f, padDeep, false);
            PixelDraw.FillEllipse(tex, 10.0f, 9.4f, 6.2f, 4.0f, padMid, false);
            PixelDraw.FillEllipse(tex, 9.2f, 10.0f, 4.4f, 2.6f, padLit, false);
            PixelDraw.SetPx(tex, 6, 11, padRim); PixelDraw.SetPx(tex, 7, 12, padRim); PixelDraw.SetPx(tex, 8, 12, padRim);
            PixelDraw.DrawLine(tex, 10, 9, 5, 8, padDeep); PixelDraw.DrawLine(tex, 10, 9, 7, 12, padDeep);
            PixelDraw.DrawLine(tex, 10, 9, 13, 12, padDeep); PixelDraw.DrawLine(tex, 10, 9, 12, 6, padDeep);
            PixelDraw.DrawLine(tex, 13, 9, 17, 8, clear); PixelDraw.DrawLine(tex, 14, 9, 17, 10, clear);
            PixelDraw.SetPx(tex, 16, 9, clear); PixelDraw.SetPx(tex, 17, 9, clear);

            PixelDraw.FillEllipse(tex, 10.0f, 10.2f, 3.2f, 2.4f, lotusDark, false);
            PixelDraw.FillRect(tex, 7, 10, 6, 2, lotusPink); PixelDraw.FillRect(tex, 9, 8, 2, 5, lotusPink);
            PixelDraw.SetPx(tex, 8, 11, lotusIvory); PixelDraw.SetPx(tex, 11, 11, lotusIvory); PixelDraw.SetPx(tex, 10, 12, lotusIvory);
            PixelDraw.SetPx(tex, 9, 10, stamen); PixelDraw.SetPx(tex, 10, 10, stamen); PixelDraw.SetPx(tex, 10, 11, Color.white);

            PixelDraw.AddPixelOutline(tex, OutlineDark, 2);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
        }
    }
}
