using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural Gothic Violet Eclipse HUD painter for Morgana's final duel.
    /// Builds all textures once on first draw (zero per-frame allocations) and animates
    /// with Time.unscaledTime so motion stays fluid during pause / menu slow-motion.
    /// </summary>
    internal static class MorganaGothicBarPainter
    {
        private const int ConduitFrames = 16;
        private const int ConduitW = 160;
        private const int ConduitH = 16;

        private static bool _initialized;
        private static Texture2D _velvetTile;
        private static Texture2D[] _eclipseFrames;
        private static Texture2D _lunarCrownTex;
        private static Texture2D _cornerFiligreeTex;
        private static Texture2D _bottomGemTex;
        private static Texture2D _shatteredCrackTex;
        private static Texture2D _softGlowTex;
        private static Texture2D _anchorEdgeIconTex;
        private static readonly GUIContent MeasureContent = new GUIContent();
        private static readonly string[] ActRomans = { "III", "II", "I" };

        internal static Texture2D GetEclipseAnchorIcon()
        {
            EnsureAssets();
            return _anchorEdgeIconTex;
        }

        private static void EnsureAssets()
        {
            if (_initialized) return;
            _initialized = true;

            _velvetTile = BuildQuiltedAmethystVelvet(48);
            _eclipseFrames = new Texture2D[ConduitFrames];
            for (int f = 0; f < ConduitFrames; f++)
                _eclipseFrames[f] = BuildEclipseConduitFrame(f);

            _lunarCrownTex = BuildLunarCrownCrest(112, 30);
            _cornerFiligreeTex = BuildCornerFiligree(22);
            _bottomGemTex = BuildBottomAmethystGem(32, 18);
            _shatteredCrackTex = BuildShatteredCrackOverlay(32, 20);
            _softGlowTex = BuildSoftRadialGlow(32);
            _anchorEdgeIconTex = BuildEclipseAnchorIcon(16);
        }

        private static Texture2D CreateTex(int w, int h, FilterMode filter, TextureWrapMode wrap)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = filter, wrapMode = wrap };
        }

        private static Texture2D FinalizeTex(Texture2D tex, Color[] px)
        {
            tex.SetPixels(px);
            tex.Apply(false, false);
            return tex;
        }

        // =====================================================================
        // PROCEDURAL TEXTURES (BUILT ONCE)
        // =====================================================================

        private static Texture2D BuildQuiltedAmethystVelvet(int size)
        {
            Texture2D tex = CreateTex(size, size, FilterMode.Point, TextureWrapMode.Repeat);
            Color cDeep = GameCatalog.Hex("#140722");
            Color cMid = GameCatalog.Hex("#1f0c36");
            Color cHi = GameCatalog.Hex("#2d124d");
            Color cSeam = new Color(0.06f, 0.02f, 0.11f, 1f);
            Color cStitch = GameCatalog.Hex("#6d4c9e");
            Color[] px = new Color[size * size];
            int half = size / 2;

            for (int y = 0; y < size; y++)
            {
                int my = y % half;
                for (int x = 0; x < size; x++)
                {
                    int mx = x % half;
                    int seam = Mathf.Min(Mathf.Abs(mx - my), Mathf.Abs((mx + my) - (half - 1)));
                    Color c;
                    if (seam == 0) c = cSeam;
                    else if (seam == 1) c = (mx + my) < half ? Color.Lerp(cDeep, cMid, 0.55f) : cDeep;
                    else
                    {
                        float cx = (mx - half * 0.5f) / (half * 0.5f);
                        float cy = (my - half * 0.5f) / (half * 0.5f);
                        float sheen = Mathf.Clamp01(1f - (cx * cx + cy * cy) * 0.62f + cy * 0.22f - cx * 0.14f);
                        c = sheen > 0.55f
                            ? Color.Lerp(cMid, cHi, (sheen - 0.55f) / 0.45f)
                            : Color.Lerp(cDeep, cMid, sheen / 0.55f);
                    }

                    bool corner = (mx <= 1 || mx >= half - 1) && (my <= 1 || my >= half - 1);
                    if (corner && (mx == 0 || my == 0)) c = Color.Lerp(c, cStitch, 0.72f);
                    else if (mx == half / 2 && my == half / 2) c = Color.Lerp(c, cStitch, 0.45f);
                    px[y * size + x] = c;
                }
            }
            return FinalizeTex(tex, px);
        }

        private static Texture2D BuildEclipseConduitFrame(int frameIdx)
        {
            Texture2D tex = CreateTex(ConduitW, ConduitH, FilterMode.Bilinear, TextureWrapMode.Repeat);
            Color cTrough = new Color(0.32f, 0.26f, 0.40f, 1f);
            Color cMid = new Color(0.76f, 0.70f, 0.86f, 1f);
            Color cBright = new Color(0.98f, 0.94f, 1.00f, 1f);
            Color cMote = new Color(1.00f, 0.98f, 0.92f, 1f);
            float[] moteX = { 10f, 34f, 62f, 89f, 114f, 141f };
            float[] moteY = { 0.32f, 0.66f, 0.44f, 0.72f, 0.36f, 0.58f };
            float[] moteR = { 2.0f, 1.5f, 2.2f, 1.4f, 1.8f, 1.6f };
            float phase = (frameIdx / (float)ConduitFrames) * Mathf.PI * 2f;
            float shiftX = (frameIdx / (float)ConduitFrames) * ConduitW;
            Color[] px = new Color[ConduitW * ConduitH];

            for (int y = 0; y < ConduitH; y++)
            {
                float ny = (y + 0.5f) / ConduitH;
                for (int x = 0; x < ConduitW; x++)
                {
                    float nx = x / (float)ConduitW;
                    float a1 = nx * Mathf.PI * 4f - phase;
                    float a2 = nx * Mathf.PI * 8f - phase * 2f + 1.3f;
                    float a3 = nx * Mathf.PI * 2f + phase;
                    float swirl = Mathf.Sin(a1 + ny * 2.6f) * 0.48f + Mathf.Sin(a2 - ny * 3.4f) * 0.32f + Mathf.Cos(a3 + ny * 1.6f) * 0.20f;
                    float grad = Mathf.Clamp01(ny * 0.80f + 0.14f + swirl * 0.18f);
                    Color c = grad < 0.50f ? Color.Lerp(cTrough, cMid, grad / 0.50f) : Color.Lerp(cMid, cBright, (grad - 0.50f) / 0.50f);

                    float crestDist = Mathf.Abs(ny - (0.75f + Mathf.Sin(a1) * 0.09f + Mathf.Sin(a2) * 0.04f));
                    if (crestDist < 0.16f) { float s = 1f - crestDist / 0.16f; c = Color.Lerp(c, cMote, s * s * 0.65f); }
                    if (ny < 0.20f) c = Color.Lerp(c, cTrough, (1f - ny / 0.20f) * 0.58f);

                    for (int m = 0; m < moteX.Length; m++)
                    {
                        float mx = (moteX[m] + shiftX) % ConduitW;
                        float my = (moteY[m] + Mathf.Sin(phase + m * 1.4f) * 0.10f) * ConduitH;
                        float dx = Mathf.Abs(x - mx);
                        if (dx > ConduitW * 0.5f) dx = ConduitW - dx;
                        float d = Mathf.Sqrt(dx * dx + ((y + 0.5f) - my) * ((y + 0.5f) - my));
                        if (d < moteR[m]) { float f = 1f - d / moteR[m]; c = Color.Lerp(c, cMote, f * f * 0.82f); }
                    }
                    px[y * ConduitW + x] = c;
                }
            }
            return FinalizeTex(tex, px);
        }

        private static Texture2D BuildLunarCrownCrest(int w, int h)
        {
            Texture2D tex = CreateTex(w, h, FilterMode.Point, TextureWrapMode.Clamp);
            Color[] px = new Color[w * h];
            Color cOut = new Color(0.05f, 0.02f, 0.09f, 1f);
            Color cIronDark = GameCatalog.Hex("#2a1d3d");
            Color cIronMid = GameCatalog.Hex("#564373");
            Color cIronHi = GameCatalog.Hex("#8a74ad");
            Color cGoldDark = GameCatalog.Hex("#9c6f22");
            Color cGoldMid = GameCatalog.Hex("#e0b354");
            Color cGoldHi = GameCatalog.Hex("#fff0b8");
            Color cMoonCore = GameCatalog.Hex("#f3e8ff");
            Color cMoonRim = GameCatalog.Hex("#c084fc");
            float cx = (w - 1) * 0.5f;

            void Plot(int x, int y, Color col) { if (x >= 0 && x < w && y >= 0 && y < h) px[y * w + x] = col; }
            void PlotSym(int ox, int y, Color col) { Plot(Mathf.RoundToInt(cx - ox), y, col); Plot(Mathf.RoundToInt(cx + ox), y, col); }

            // Sweeping dark-iron and antique-gold filigree wings with gothic spires
            for (int ox = 0; ox <= 52; ox++)
            {
                float t = ox / 52f;
                int baseY = 3 + Mathf.RoundToInt(Mathf.Sin(t * Mathf.PI * 0.85f) * 3f);
                int topY = baseY + Mathf.RoundToInt((1f - t * t) * 10f);
                if (ox == 18 || ox == 19) topY += 6;
                else if (ox == 17 || ox == 20) topY += 3;
                if (ox == 32 || ox == 33) topY += 4;
                else if (ox == 31 || ox == 34) topY += 2;
                if (ox == 44) topY += 2;

                for (int y = baseY - 1; y <= topY + 1; y++)
                {
                    if (y < 0 || y >= h) continue;
                    if (y == baseY - 1 || y == topY + 1 || ox == 52) PlotSym(ox, y, cOut);
                    else
                    {
                        float vf = (y - baseY) / (float)Mathf.Max(1, topY - baseY);
                        bool ridge = y == topY || (ox % 9 == 0 && y == baseY + 1);
                        PlotSym(ox, y, ridge ? Color.Lerp(cGoldDark, cGoldHi, 0.45f + vf * 0.55f) : Color.Lerp(cIronDark, cIronHi, vf * 0.78f));
                    }
                }
            }

            // Central gothic bezel framing the Crescent Moon
            int moonCy = 16;
            for (int y = 2; y <= 28; y++)
            {
                float dy = y - moonCy;
                int halfSpan = y > 23 ? Mathf.Max(0, 28 - y) : Mathf.RoundToInt(13f - Mathf.Abs(dy) * 0.48f);
                for (int ox = 0; ox <= halfSpan; ox++)
                {
                    float dist = Mathf.Sqrt(ox * ox + dy * dy);
                    if (dist <= 10.6f && y >= 6 && y <= 26)
                        PlotSym(ox, y, dist > 9.9f ? cOut : (dist > 9.2f ? cGoldMid : cIronDark));
                    else if (ox == halfSpan || y == 2 || y == 28) PlotSym(ox, y, cOut);
                    else if (ox == halfSpan - 1) PlotSym(ox, y, y > 16 ? cGoldHi : cGoldMid);
                    else PlotSym(ox, y, Color.Lerp(cIronDark, cIronMid, y / 28f));
                }
            }

            // Glowing violet-silver Crescent Moon + antique-gold starlet
            int icx = Mathf.RoundToInt(cx);
            for (int y = 7; y <= 25; y++)
            {
                for (int x = icx - 9; x <= icx + 9; x++)
                {
                    float dx = x - cx, dy = y - moonCy;
                    float dOuter = Mathf.Sqrt(dx * dx + dy * dy);
                    float dCut = Mathf.Sqrt((dx - 3.0f) * (dx - 3.0f) + (dy - 1.2f) * (dy - 1.2f));
                    if (dOuter <= 7.4f && dCut >= 5.3f)
                    {
                        Color mc = Color.Lerp(cMoonCore, cMoonRim, Mathf.Clamp01((dOuter - 5.2f) / 2.2f) * 0.65f);
                        if (dy > 2f && dx < 0f) mc = Color.Lerp(mc, Color.white, 0.45f);
                        Plot(x, y, mc);
                    }
                }
            }
            int sx = icx + 3;
            Plot(sx, moonCy + 1, cGoldHi);
            Plot(sx - 1, moonCy + 1, cGoldMid); Plot(sx + 1, moonCy + 1, cGoldMid);
            Plot(sx, moonCy, cGoldMid); Plot(sx, moonCy + 2, cGoldMid);
            return FinalizeTex(tex, px);
        }

        private static Texture2D BuildCornerFiligree(int size)
        {
            Texture2D tex = CreateTex(size, size, FilterMode.Point, TextureWrapMode.Clamp);
            Color[] px = new Color[size * size];
            Color cOut = new Color(0.05f, 0.02f, 0.09f, 1f);
            Color cIron = GameCatalog.Hex("#5d487d");
            Color cIronHi = GameCatalog.Hex("#9b84c2");
            Color cViolet = GameCatalog.Hex("#9333ea");
            Color cGold = GameCatalog.Hex("#f2cc72");
            Color cGoldHi = GameCatalog.Hex("#fff3c4");

            for (int y = 0; y < size; y++)
            {
                int ty = (size - 1) - y;
                for (int x = 0; x < size; x++)
                {
                    bool armH = ty <= 4 && x <= size - 2 - ty;
                    bool armV = x <= 4 && ty <= size - 2 - x;
                    bool scroll = x + ty >= 8 && x + ty <= 11 && x <= 10 && ty <= 10;
                    if (!armH && !armV && !scroll) continue;

                    bool outer = x == 0 || ty == 0 || (armH && ty == 4 && x > 4) || (armV && x == 4 && ty > 4);
                    Color c = outer ? cOut : ((x == 1 || ty == 1) ? cIronHi : (scroll && !armH && !armV ? cViolet : cIron));
                    if ((x >= size - 5 && ty <= 2) || (ty >= size - 5 && x <= 2)) c = cGold;
                    float rd = Mathf.Sqrt((x - 3f) * (x - 3f) + (ty - 3f) * (ty - 3f));
                    if (rd <= 1.8f) c = rd <= 0.9f ? cGoldHi : cGold;
                    px[y * size + x] = c;
                }
            }
            return FinalizeTex(tex, px);
        }

        private static Texture2D BuildBottomAmethystGem(int w, int h)
        {
            Texture2D tex = CreateTex(w, h, FilterMode.Point, TextureWrapMode.Clamp);
            Color[] px = new Color[w * h];
            Color cOut = new Color(0.05f, 0.02f, 0.09f, 1f);
            Color cGold = GameCatalog.Hex("#e0b354"), cGoldHi = GameCatalog.Hex("#fff0b8");
            Color cDark = GameCatalog.Hex("#581c87"), cMid = GameCatalog.Hex("#a855f7"), cHi = GameCatalog.Hex("#f3e8ff");
            float cx = (w - 1) * 0.5f, cy = (h - 1) * 0.5f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float m = Mathf.Abs(x - cx) / (w * 0.46f) + Mathf.Abs(y - cy) / (h * 0.46f);
                    if (m > 1.06f) continue;
                    if (m > 0.92f) px[y * w + x] = cOut;
                    else if (m > 0.74f) px[y * w + x] = y > cy ? cGoldHi : cGold;
                    else
                    {
                        Color c = (x < cx && y >= cy) ? cHi : ((x >= cx && y < cy) ? cDark : cMid);
                        if (m < 0.25f) c = Color.Lerp(c, Color.white, 0.55f);
                        px[y * w + x] = c;
                    }
                }
            }
            return FinalizeTex(tex, px);
        }

        private static Texture2D BuildShatteredCrackOverlay(int w, int h)
        {
            Texture2D tex = CreateTex(w, h, FilterMode.Point, TextureWrapMode.Clamp);
            Color[] px = new Color[w * h];
            Color cCrack = new Color(0.03f, 0.01f, 0.06f, 0.92f);
            Color cEdge = new Color(0.46f, 0.24f, 0.68f, 0.52f);

            void DrawLine(int x0, int y0, int x1, int y1)
            {
                int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
                for (int i = 0; i <= steps && steps > 0; i++)
                {
                    int x = Mathf.RoundToInt(Mathf.Lerp(x0, x1, i / (float)steps));
                    int y = Mathf.RoundToInt(Mathf.Lerp(y0, y1, i / (float)steps));
                    if (x < 0 || x >= w || y < 0 || y >= h) continue;
                    px[y * w + x] = cCrack;
                    if (x + 1 < w && px[y * w + x + 1].a < 0.1f) px[y * w + x + 1] = cEdge;
                }
            }

            DrawLine(4, 17, 13, 10); DrawLine(13, 10, 18, 12); DrawLine(18, 12, 27, 3);
            DrawLine(13, 10, 10, 2); DrawLine(18, 12, 22, 18); DrawLine(8, 13, 2, 7);
            return FinalizeTex(tex, px);
        }

        private static Texture2D BuildSoftRadialGlow(int size)
        {
            Texture2D tex = CreateTex(size, size, FilterMode.Bilinear, TextureWrapMode.Clamp);
            Color[] px = new Color[size * size];
            float c = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(((x - c) / c) * ((x - c) / c) + ((y - c) / c) * ((y - c) / c)));
                    px[y * size + x] = new Color(1f, 1f, 1f, a * a);
                }
            return FinalizeTex(tex, px);
        }

        private static Texture2D BuildEclipseAnchorIcon(int size)
        {
            Texture2D tex = CreateTex(size, size, FilterMode.Point, TextureWrapMode.Clamp);
            Color[] px = new Color[size * size];
            float c = (size - 1) * 0.5f;
            Color cOut = new Color(0.08f, 0.02f, 0.14f, 1f);
            Color cGold = GameCatalog.Hex("#fde047"), cViolet = GameCatalog.Hex("#a855f7");
            Color cCore = GameCatalog.Hex("#fdf4ff"), cEclipse = GameCatalog.Hex("#1e0936");

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c, dy = y - c, d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > 6.8f) continue;
                    if (d > 6.0f) { px[y * size + x] = cOut; continue; }
                    if (d > 4.9f) { px[y * size + x] = cGold; continue; }
                    float cd = Mathf.Sqrt((dx - 1.4f) * (dx - 1.4f) + (dy - 0.5f) * (dy - 0.5f));
                    px[y * size + x] = cd < 3.1f ? cEclipse : ((dx < -1.0f && dy > 0.5f) ? cCore : cViolet);
                }
            }
            return FinalizeTex(tex, px);
        }

        // =====================================================================
        // PUBLIC DRAW 1: GOTHIC VIOLET BOSS BAR
        // =====================================================================

        internal static void DrawGothicVioletBossBar(
            Rect panelR, Texture2D whiteTex, string bossTitle, string phaseBadge, string sealsCountText,
            string objectiveText, Color objectiveColor, int sealsLeft, int maxSeals, int prevSealsGhost,
            float ghostTimer, int duelPhase, float hitFlash, bool isInvuln, bool isDefeated,
            Color primary, Color secondary, Color accent, GUIStyle titleStyle, GUIStyle badgeStyle,
            GUIStyle counterStyle, GUIStyle actRomanStyle, GUIStyle objStyle)
        {
            if (whiteTex == null) return;
            EnsureAssets();

            float t = Time.unscaledTime;
            Color prev = GUI.color;
            float baseAlpha = prev.a;
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * (duelPhase >= 3 ? 6.8f : 3.8f));
            Color themeRim = hitFlash > 0f
                ? Color.Lerp(accent, Color.white, 0.45f)
                : (duelPhase >= 3 ? Color.Lerp(secondary, accent, pulse * 0.35f) : Color.Lerp(primary, accent, pulse * 0.22f));

            // 1. Soft violet outer drop shadow + ambient eclipse glow
            GUI.color = new Color(0.03f, 0.005f, 0.06f, 0.72f * baseAlpha);
            GUI.DrawTexture(new Rect(panelR.x - 4f, panelR.y + 4f, panelR.width + 8f, panelR.height + 5f), whiteTex);
            GUI.color = new Color(themeRim.r, themeRim.g, themeRim.b, (0.14f + 0.10f * pulse + (hitFlash > 0f ? 0.20f : 0f)) * baseAlpha);
            GUI.DrawTexture(new Rect(panelR.x - 6f, panelR.y - 4f, panelR.width + 12f, panelR.height + 8f), whiteTex);

            // 2. Layered gothic violet frame + recessed quilted amethyst velvet + 4 corner brackets
            DrawGothicVioletFrame(panelR, whiteTex, themeRim, baseAlpha, 18f);

            // 3. Top Gothic Lunar Crown Crest + Bottom Amethyst Gem Stud
            if (_lunarCrownTex != null)
            {
                float cw = Mathf.Min(112f, panelR.width * 0.28f), ch = cw * (30f / 112f);
                float cx = panelR.x + (panelR.width - cw) * 0.5f, cy = panelR.y - ch * 0.56f;
                if (_softGlowTex != null)
                {
                    float gs = 40f + pulse * 8f;
                    GUI.color = new Color(themeRim.r, themeRim.g, themeRim.b, (0.34f + 0.18f * pulse) * baseAlpha);
                    GUI.DrawTexture(new Rect(panelR.center.x - gs * 0.5f, cy + ch * 0.45f - gs * 0.5f, gs, gs), _softGlowTex);
                }
                GUI.color = new Color(1f, 1f, 1f, baseAlpha);
                GUI.DrawTexture(new Rect(cx, cy, cw, ch), _lunarCrownTex, ScaleMode.StretchToFill);
            }
            if (_bottomGemTex != null)
            {
                GUI.color = new Color(1f, 1f, 1f, baseAlpha);
                GUI.DrawTexture(new Rect(panelR.center.x - 16f, panelR.yMax - 9.4f, 32f, 18f), _bottomGemTex, ScaleMode.ScaleToFit);
            }

            // 4. Row 1 (Header - zero overlap)
            float padX = 14f, row1Y = panelR.y + 8f, row1H = 22f;
            float badgeW = MeasureWidth(badgeStyle, phaseBadge, 86f, 152f, 24f);
            Rect badgeR = new Rect(panelR.xMax - padX - badgeW, row1Y + 1f, badgeW, row1H - 2f);
            Color badgeRim = isDefeated ? GameCatalog.Hex("#fde047") : (isInvuln ? GameCatalog.Hex("#d8b4fe") : (duelPhase >= 3 ? secondary : accent));
            DrawCarvedPill(badgeR, whiteTex, new Color(0.11f, 0.03f, 0.19f, 0.94f * baseAlpha), badgeRim, baseAlpha);
            DrawShadowedText(badgeR, phaseBadge, badgeStyle, Color.Lerp(badgeRim, Color.white, 0.35f), baseAlpha);

            DrawDiamondPip(panelR.x + padX + 5f, row1Y + row1H * 0.5f, 4.5f, whiteTex, themeRim, Color.white, baseAlpha);
            float titleX = panelR.x + padX + 16f;
            DrawShadowedText(new Rect(titleX, row1Y, Mathf.Max(60f, badgeR.x - titleX - 10f), row1H), bossTitle, titleStyle, GameCatalog.Hex("#f5d0fe"), baseAlpha);

            // 5. Row 2 (Stained-Glass Lunar Seals Gauge + Roman Act rail + Dedicated Counter Capsule)
            int safeMax = Mathf.Max(3, maxSeals), sealsPerAct = Mathf.Max(1, safeMax / 3);
            float counterW = MeasureWidth(counterStyle, sealsCountText, 54f, 76f, 16f);
            float barY = panelR.y + 45f, barH = 23f;
            Rect counterR = new Rect(panelR.xMax - padX - counterW, barY, counterW, barH);
            DrawCarvedPill(counterR, whiteTex, new Color(0.08f, 0.02f, 0.15f, 0.96f * baseAlpha), accent, baseAlpha);
            DrawShadowedText(counterR, sealsCountText, counterStyle, GameCatalog.Hex("#fef08a"), baseAlpha);

            float gaugeX = panelR.x + padX, gaugeW = Mathf.Max(80f, counterR.x - gaugeX - 10f);
            float actGap = 14f, segGap = safeMax > 6 ? 3f : 5f;
            float segW = Mathf.Max(6f, (gaugeW - (actGap * 2f + segGap * Mathf.Max(0, safeMax - 3))) / safeMax);
            int fIdx = Mathf.FloorToInt(t * (duelPhase >= 3 ? 15f : 11f)) % ConduitFrames;
            if (fIdx < 0) fIdx += ConduitFrames;
            Texture2D conduitTex = _eclipseFrames[fIdx];

            float railY = panelR.y + 32f, curX = gaugeX;
            for (int act = 0; act < 3; act++)
            {
                float actStartX = curX;
                bool anyIntact = false;
                for (int s = 0; s < sealsPerAct; s++)
                {
                    int i = act * sealsPerAct + s;
                    if (i >= safeMax) break;
                    if (s > 0) curX += segGap;
                    Rect segR = new Rect(curX, barY, segW, barH);
                    bool intact = i < sealsLeft && !isDefeated;
                    bool isGhost = !intact && ghostTimer > 0.01f && i >= sealsLeft && i < prevSealsGhost;
                    if (intact) anyIntact = true;

                    GUI.color = new Color(0.05f, 0.01f, 0.09f, 0.96f * baseAlpha);
                    GUI.DrawTexture(segR, whiteTex);
                    Rect innerR = new Rect(segR.x + 1.5f, segR.y + 1.5f, segR.width - 3f, segR.height - 3f);

                    if (intact)
                    {
                        Color actTint = GetActConduitTint(act, primary, secondary, accent, hitFlash, pulse);
                        if (_softGlowTex != null)
                        {
                            GUI.color = new Color(actTint.r, actTint.g, actTint.b, (0.20f + 0.10f * pulse) * baseAlpha);
                            GUI.DrawTexture(new Rect(segR.x - 3f, segR.y - 3f, segR.width + 6f, segR.height + 6f), _softGlowTex);
                        }
                        GUI.color = new Color(actTint.r, actTint.g, actTint.b, baseAlpha);
                        GUI.DrawTextureWithTexCoords(innerR, conduitTex, new Rect(i * 0.19f, 0f, Mathf.Max(0.20f, innerR.width / 82f), 1f), true);
                        GUI.color = new Color(1f, 0.96f, 0.90f, 0.34f * baseAlpha);
                        GUI.DrawTexture(new Rect(innerR.x, innerR.y, innerR.width, 3.5f), whiteTex);
                        DrawBevelBorder(segR, new Color(0.84f, 0.72f, 0.98f, 0.78f * baseAlpha), new Color(0.24f, 0.10f, 0.36f, 0.92f * baseAlpha), 1f, whiteTex);
                    }
                    else
                    {
                        GUI.color = new Color(0.11f, 0.04f, 0.18f, 0.78f * baseAlpha);
                        GUI.DrawTexture(innerR, whiteTex);
                        if (_shatteredCrackTex != null)
                        {
                            GUI.color = new Color(1f, 1f, 1f, 0.92f * baseAlpha);
                            GUI.DrawTexture(innerR, _shatteredCrackTex, ScaleMode.StretchToFill);
                        }
                        if (isGhost)
                        {
                            float g = Mathf.Clamp01(ghostTimer / 0.90f);
                            GUI.color = new Color(1f, 0.93f, 0.62f, g * 0.92f * baseAlpha);
                            GUI.DrawTexture(innerR, whiteTex);
                            GUI.color = new Color(1f, 1f, 1f, g * g * 0.78f * baseAlpha);
                            GUI.DrawTexture(new Rect(segR.x - 1f, segR.y - 1f, segR.width + 2f, segR.height + 2f), whiteTex);
                        }
                        GUI.color = new Color(0.32f, 0.20f, 0.44f, 0.55f * baseAlpha);
                        DrawRectBorder(segR, 1f, whiteTex);
                    }
                    curX += segW;
                }

                // Miniature Roman numeral medallion centered above each Act group
                Color railCol = anyIntact ? Color.Lerp(accent, primary, 0.35f) : new Color(0.40f, 0.28f, 0.52f, 1f);
                GUI.color = new Color(railCol.r, railCol.g, railCol.b, (anyIntact ? 0.52f : 0.24f) * baseAlpha);
                GUI.DrawTexture(new Rect(actStartX + 2f, railY + 5.5f, Mathf.Max(2f, curX - actStartX - 4f), 1f), whiteTex);

                Rect romanR = new Rect((actStartX + curX) * 0.5f - 14f, railY - 1f, 28f, 13f);
                GUI.color = new Color(0.08f, 0.02f, 0.14f, 0.95f * baseAlpha);
                GUI.DrawTexture(romanR, whiteTex);
                GUI.color = new Color(railCol.r, railCol.g, railCol.b, (anyIntact ? 0.85f : 0.35f) * baseAlpha);
                DrawRectBorder(romanR, 1f, whiteTex);
                DrawShadowedText(romanR, ActRomans[act], actRomanStyle, anyIntact ? GameCatalog.Hex("#fde68a") : GameCatalog.Hex("#7e6a96"), baseAlpha);

                if (act < 2)
                {
                    DrawGothicActDivider(curX + actGap * 0.5f, barY - 2f, barH + 4f, whiteTex, accent, baseAlpha);
                    curX += actGap;
                }
            }

            // 6. Row 3 (Objective Strip - recessed ribbon with diamond end-caps)
            Rect objR = new Rect(panelR.x + padX, panelR.y + 74f, panelR.width - padX * 2f, 21f);
            GUI.color = new Color(0.05f, 0.015f, 0.095f, 0.86f * baseAlpha);
            GUI.DrawTexture(objR, whiteTex);
            GUI.color = new Color(themeRim.r, themeRim.g, themeRim.b, 0.48f * baseAlpha);
            GUI.DrawTexture(new Rect(objR.x, objR.y, objR.width, 1f), whiteTex);
            GUI.DrawTexture(new Rect(objR.x, objR.yMax - 1f, objR.width, 1f), whiteTex);
            DrawDiamondPip(objR.x + 7f, objR.center.y, 3f, whiteTex, accent, Color.white, baseAlpha * 0.9f);
            DrawDiamondPip(objR.xMax - 7f, objR.center.y, 3f, whiteTex, accent, Color.white, baseAlpha * 0.9f);
            DrawShadowedText(new Rect(objR.x + 14f, objR.y, objR.width - 28f, objR.height), objectiveText, objStyle, objectiveColor, baseAlpha);

            GUI.color = prev;
        }

        // =====================================================================
        // PUBLIC DRAW 2: GOTHIC VIOLET DIALOGUE & 10s INTRO PUNCHLINE BOX
        // =====================================================================

        internal static void DrawGothicVioletDialogueBox(
            Rect panelR, Texture2D whiteTex, Texture2D portraitTex, string speaker, string subBadge,
            string quoteLine1, string quoteLine2, float reveal01, float alpha, float progress01,
            bool furious, Color primary, Color secondary, Color accent,
            GUIStyle speakerStyle, GUIStyle subStyle, GUIStyle quoteStyle)
        {
            if (whiteTex == null || alpha <= 0.005f) return;
            EnsureAssets();

            float t = Time.unscaledTime;
            Color prev = GUI.color;
            float a = Mathf.Clamp01(alpha) * prev.a;
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * (furious ? 7.4f : 3.6f));
            Color rimCol = furious ? Color.Lerp(secondary, accent, 0.35f * pulse) : Color.Lerp(primary, accent, 0.25f * pulse);

            // 1. Outer shadow, ambient eclipse glow, gothic violet velvet frame
            GUI.color = new Color(0.025f, 0.005f, 0.055f, 0.78f * a);
            GUI.DrawTexture(new Rect(panelR.x - 4f, panelR.y + 4f, panelR.width + 8f, panelR.height + 5f), whiteTex);
            GUI.color = new Color(rimCol.r, rimCol.g, rimCol.b, (0.16f + 0.10f * pulse) * a);
            GUI.DrawTexture(new Rect(panelR.x - 5f, panelR.y - 3f, panelR.width + 10f, panelR.height + 6f), whiteTex);
            DrawGothicVioletFrame(panelR, whiteTex, rimCol, a, 15f);

            // 2. Left animated portrait medallion with breathing violet aura
            bool hasTimeline = progress01 >= 0f;
            float bottomReserve = hasTimeline ? 8f : 4f;
            float portH = Mathf.Clamp(panelR.height - 16f - bottomReserve, 48f, 84f);
            float portW = Mathf.Clamp(portH * 0.84f, 44f, 72f);
            Rect portR = new Rect(panelR.x + 12f, panelR.y + (panelR.height - bottomReserve - portH) * 0.5f, portW, portH);

            GUI.color = new Color(0.11f, 0.03f, 0.20f, 0.96f * a);
            GUI.DrawTexture(portR, whiteTex);
            if (_softGlowTex != null)
            {
                float gs = portH * (1.12f + 0.12f * pulse);
                GUI.color = new Color(rimCol.r, rimCol.g, rimCol.b, (0.34f + 0.18f * pulse) * a);
                GUI.DrawTexture(new Rect(portR.center.x - gs * 0.5f, portR.center.y - gs * 0.5f, gs, gs), _softGlowTex);
            }
            if (portraitTex != null)
            {
                float bob = Mathf.Sin(t * 3.1f) * 1.4f;
                GUI.color = new Color(1f, 1f, 1f, a);
                GUI.DrawTexture(new Rect(portR.x + 2f, portR.y + 2f + bob, portR.width - 4f, portR.height - 4f), portraitTex, ScaleMode.ScaleToFit);
            }
            GUI.color = new Color(accent.r, accent.g, accent.b, 0.85f * a);
            DrawRectBorder(portR, 1.5f, whiteTex);
            GUI.color = new Color(1f, 0.95f, 0.78f, 0.85f * a);
            GUI.DrawTexture(new Rect(portR.x + 2f, portR.y + 2f, 2f, 2f), whiteTex);
            GUI.DrawTexture(new Rect(portR.xMax - 4f, portR.y + 2f, 2f, 2f), whiteTex);
            GUI.DrawTexture(new Rect(portR.x + 2f, portR.yMax - 4f, 2f, 2f), whiteTex);
            GUI.DrawTexture(new Rect(portR.xMax - 4f, portR.yMax - 4f, 2f, 2f), whiteTex);

            // 3. Header row (speaker left, carved subBadge pill right - guaranteed zero overlap)
            float textX = portR.xMax + 12f;
            float textW = Mathf.Max(100f, panelR.xMax - textX - 14f);
            float headerY = panelR.y + 8f;
            float quoteTopY;
            Color spkCol = Color.Lerp(rimCol, Color.white, 0.30f);

            if (!string.IsNullOrEmpty(subBadge))
            {
                float badgeW = MeasureWidth(subStyle, subBadge, 64f, textW * 0.46f, 18f);
                float spkAvail = textW - badgeW - 10f;
                if (spkAvail >= 115f)
                {
                    DrawShadowedText(new Rect(textX, headerY, spkAvail, 18f), speaker, speakerStyle, spkCol, a);
                    Rect subPill = new Rect(textX + textW - badgeW, headerY, badgeW, 18f);
                    DrawCarvedPill(subPill, whiteTex, new Color(0.14f, 0.04f, 0.24f, 0.92f * a), accent, a);
                    DrawShadowedText(subPill, subBadge, subStyle, GameCatalog.Hex("#fde68a"), a);
                    quoteTopY = headerY + 23f;
                }
                else
                {
                    DrawShadowedText(new Rect(textX, headerY, textW, 16f), speaker, speakerStyle, spkCol, a);
                    Rect subPill = new Rect(textX, headerY + 17f, Mathf.Min(textW, badgeW), 15f);
                    DrawCarvedPill(subPill, whiteTex, new Color(0.14f, 0.04f, 0.24f, 0.92f * a), accent, a);
                    DrawShadowedText(subPill, subBadge, subStyle, GameCatalog.Hex("#fde68a"), a);
                    quoteTopY = headerY + 35f;
                }
            }
            else
            {
                DrawShadowedText(new Rect(textX, headerY, textW, 18f), speaker, speakerStyle, spkCol, a);
                quoteTopY = headerY + 22f;
            }

            GUI.color = new Color(rimCol.r, rimCol.g, rimCol.b, 0.45f * a);
            GUI.DrawTexture(new Rect(textX, quoteTopY - 3f, textW, 1f), whiteTex);

            // 4. Typewriter-revealed quote text (2-line beat: 0..0.5 = line1, 0.5..1 = line2)
            string shown = BuildRevealedQuote(quoteLine1, quoteLine2, reveal01);
            float quoteH = Mathf.Max(22f, panelR.yMax - bottomReserve - quoteTopY - 2f);
            DrawShadowedText(new Rect(textX, quoteTopY, textW, quoteH), shown, quoteStyle, GameCatalog.Hex("#fdf4ff"), a);

            // 5. Animated amethyst-gold eclipse timeline along bottom rim during 10s intro
            if (hasTimeline)
            {
                Rect tlBg = new Rect(panelR.x + 12f, panelR.yMax - 7.5f, panelR.width - 24f, 3.5f);
                GUI.color = new Color(0.06f, 0.02f, 0.12f, 0.95f * a);
                GUI.DrawTexture(tlBg, whiteTex);
                float fillW = tlBg.width * Mathf.Clamp01(progress01);
                if (fillW > 1f)
                {
                    int fIdx = Mathf.FloorToInt(t * 12f) % ConduitFrames;
                    if (fIdx < 0) fIdx += ConduitFrames;
                    Color tlCol = Color.Lerp(primary, accent, 0.45f + 0.25f * pulse);
                    GUI.color = new Color(tlCol.r, tlCol.g, tlCol.b, a);
                    GUI.DrawTextureWithTexCoords(new Rect(tlBg.x, tlBg.y, fillW, tlBg.height), _eclipseFrames[fIdx], new Rect(0f, 0f, Mathf.Max(0.2f, fillW / 96f), 1f), true);
                    DrawDiamondPip(tlBg.x + fillW, tlBg.center.y, 2.8f, whiteTex, accent, Color.white, a);
                }
            }

            GUI.color = prev;
        }

        // =====================================================================
        // PUBLIC DRAW 3: CINEMATIC LETTERBOX BARS (10s INTRO)
        // =====================================================================

        internal static void DrawIntroLetterbox(float uiW, float uiH, float blend01, Texture2D whiteTex, Color primary, Color accent)
        {
            if (whiteTex == null) return;
            float b = Mathf.Clamp01(blend01);
            if (b <= 0.001f) return;

            float inv = 1f - b;
            float barH = 46f * (1f - inv * inv * inv);
            if (barH <= 0.5f) return;

            Color prev = GUI.color;
            float a = prev.a;
            float shimmer = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.4f);

            GUI.color = new Color(0.025f, 0.006f, 0.048f, 0.96f * b * a);
            GUI.DrawTexture(new Rect(0f, 0f, uiW, barH), whiteTex);
            GUI.DrawTexture(new Rect(0f, uiH - barH, uiW, barH), whiteTex);

            GUI.color = new Color(primary.r, primary.g, primary.b, (0.14f + 0.08f * shimmer) * b * a);
            GUI.DrawTexture(new Rect(0f, barH, uiW, 5f), whiteTex);
            GUI.DrawTexture(new Rect(0f, uiH - barH - 5f, uiW, 5f), whiteTex);

            Color hair = Color.Lerp(primary, accent, 0.45f + 0.30f * shimmer);
            GUI.color = new Color(hair.r, hair.g, hair.b, 0.88f * b * a);
            GUI.DrawTexture(new Rect(0f, barH - 1.5f, uiW, 1.5f), whiteTex);
            GUI.DrawTexture(new Rect(0f, uiH - barH, uiW, 1.5f), whiteTex);

            GUI.color = prev;
        }

        // =====================================================================
        // INTERNAL DRAW HELPERS
        // =====================================================================

        private static void DrawGothicVioletFrame(Rect r, Texture2D whiteTex, Color themeRim, float alpha, float cornerSize)
        {
            GUI.color = new Color(0.04f, 0.01f, 0.075f, 0.98f * alpha);
            GUI.DrawTexture(r, whiteTex);

            Rect rimR = new Rect(r.x + 1.5f, r.y + 1.5f, r.width - 3f, r.height - 3f);
            DrawBevelBorder(rimR, new Color(0.49f, 0.36f, 0.68f, 0.92f * alpha), new Color(0.18f, 0.09f, 0.30f, 0.96f * alpha), 1.5f, whiteTex);

            Rect inner = new Rect(r.x + 4f, r.y + 4f, Mathf.Max(4f, r.width - 8f), Mathf.Max(4f, r.height - 8f));
            if (_velvetTile != null)
            {
                GUI.color = new Color(1f, 1f, 1f, 0.96f * alpha);
                GUI.DrawTextureWithTexCoords(inner, _velvetTile, new Rect(0f, 0f, inner.width / 48f, inner.height / 48f), true);
            }
            GUI.color = new Color(0.05f, 0.01f, 0.10f, 0.24f * alpha);
            GUI.DrawTexture(inner, whiteTex);
            GUI.color = new Color(0.02f, 0.005f, 0.04f, 0.28f * alpha);
            GUI.DrawTexture(new Rect(inner.x, inner.y + inner.height * 0.55f, inner.width, inner.height * 0.45f), whiteTex);

            GUI.color = new Color(themeRim.r, themeRim.g, themeRim.b, 0.78f * alpha);
            DrawRectBorder(inner, 1f, whiteTex);

            if (_cornerFiligreeTex != null && r.width >= 100f && r.height >= 48f)
            {
                float cs = cornerSize;
                GUI.color = new Color(1f, 1f, 1f, 0.96f * alpha);
                GUI.DrawTexture(new Rect(r.x + 2f, r.y + 2f, cs, cs), _cornerFiligreeTex, ScaleMode.StretchToFill);
                GUI.DrawTextureWithTexCoords(new Rect(r.xMax - 2f - cs, r.y + 2f, cs, cs), _cornerFiligreeTex, new Rect(1f, 0f, -1f, 1f), true);
                GUI.DrawTextureWithTexCoords(new Rect(r.x + 2f, r.yMax - 2f - cs, cs, cs), _cornerFiligreeTex, new Rect(0f, 1f, 1f, -1f), true);
                GUI.DrawTextureWithTexCoords(new Rect(r.xMax - 2f - cs, r.yMax - 2f - cs, cs, cs), _cornerFiligreeTex, new Rect(1f, 1f, -1f, -1f), true);
            }
        }

        private static Color GetActConduitTint(int actIdx, Color primary, Color secondary, Color accent, float hitFlash, float pulse)
        {
            if (hitFlash > 0f) return Color.Lerp(accent, Color.white, 0.55f);
            if (actIdx == 0) return Color.Lerp(Color.Lerp(secondary, GameCatalog.Hex("#ef4444"), 0.35f), accent, 0.32f + 0.16f * pulse);
            if (actIdx == 1) return Color.Lerp(primary, secondary, 0.52f + 0.10f * pulse);
            return Color.Lerp(primary, GameCatalog.Hex("#d8b4fe"), 0.22f + 0.10f * pulse);
        }

        private static void DrawGothicActDivider(float cx, float y, float h, Texture2D whiteTex, Color accent, float alpha)
        {
            GUI.color = new Color(0.05f, 0.01f, 0.09f, 0.95f * alpha);
            GUI.DrawTexture(new Rect(cx - 2f, y, 4f, h), whiteTex);
            GUI.color = new Color(0.55f, 0.44f, 0.72f, 0.90f * alpha);
            GUI.DrawTexture(new Rect(cx - 1f, y + 1f, 2f, h - 2f), whiteTex);
            DrawDiamondPip(cx, y + 2f, 2.6f, whiteTex, accent, Color.white, alpha);
            DrawDiamondPip(cx, y + h - 2f, 2.6f, whiteTex, accent, Color.white, alpha);
        }

        private static void DrawCarvedPill(Rect r, Texture2D whiteTex, Color bg, Color rim, float alpha)
        {
            GUI.color = bg;
            GUI.DrawTexture(r, whiteTex);
            GUI.color = new Color(rim.r, rim.g, rim.b, 0.85f * alpha);
            DrawRectBorder(r, 1.2f, whiteTex);
            GUI.color = new Color(1f, 0.94f, 0.75f, 0.45f * alpha);
            GUI.DrawTexture(new Rect(r.x + 2f, r.y + 1.2f, Mathf.Max(0f, r.width - 4f), 1f), whiteTex);
        }

        private static void DrawDiamondPip(float cx, float cy, float rad, Texture2D whiteTex, Color col, Color glint, float alpha)
        {
            GUI.color = new Color(0.04f, 0.01f, 0.08f, 0.92f * alpha);
            GUI.DrawTexture(new Rect(cx - rad - 1f, cy - 1f, (rad + 1f) * 2f, 2f), whiteTex);
            GUI.DrawTexture(new Rect(cx - 1f, cy - rad - 1f, 2f, (rad + 1f) * 2f), whiteTex);
            GUI.color = new Color(col.r, col.g, col.b, alpha);
            GUI.DrawTexture(new Rect(cx - rad, cy - 1f, rad * 2f, 2f), whiteTex);
            GUI.DrawTexture(new Rect(cx - 1f, cy - rad, 2f, rad * 2f), whiteTex);
            GUI.DrawTexture(new Rect(cx - rad * 0.6f, cy - rad * 0.6f, rad * 1.2f, rad * 1.2f), whiteTex);
            GUI.color = new Color(glint.r, glint.g, glint.b, 0.90f * alpha);
            GUI.DrawTexture(new Rect(cx - 1f, cy - 1f, 2f, 2f), whiteTex);
        }

        private static void DrawBevelBorder(Rect r, Color hi, Color lo, float t, Texture2D whiteTex)
        {
            GUI.color = hi;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, t), whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.y, t, r.height), whiteTex);
            GUI.color = lo;
            GUI.DrawTexture(new Rect(r.x, r.yMax - t, r.width, t), whiteTex);
            GUI.DrawTexture(new Rect(r.xMax - t, r.y, t, r.height), whiteTex);
        }

        private static void DrawRectBorder(Rect r, float t, Texture2D whiteTex)
        {
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, t), whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.yMax - t, r.width, t), whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.y, t, r.height), whiteTex);
            GUI.DrawTexture(new Rect(r.xMax - t, r.y, t, r.height), whiteTex);
        }

        private static void DrawShadowedText(Rect r, string text, GUIStyle style, Color col, float alpha)
        {
            if (string.IsNullOrEmpty(text) || style == null) return;
            Color prevGui = GUI.color;
            Color prevStyle = style.normal.textColor;
            style.normal.textColor = Color.white;
            try
            {
                GUI.color = new Color(0.03f, 0.008f, 0.06f, 0.90f * alpha);
                GUI.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), text, style);
                GUI.color = new Color(col.r, col.g, col.b, col.a * alpha);
                GUI.Label(r, text, style);
            }
            finally
            {
                style.normal.textColor = prevStyle;
                GUI.color = prevGui;
            }
        }

        private static float MeasureWidth(GUIStyle style, string text, float minW, float maxW, float pad)
        {
            if (style == null || string.IsNullOrEmpty(text)) return minW;
            MeasureContent.text = text;
            return Mathf.Clamp(style.CalcSize(MeasureContent).x + pad, minW, Mathf.Max(minW, maxW));
        }

        private static string BuildRevealedQuote(string line1, string line2, float reveal01)
        {
            string l1 = line1 ?? "";
            string l2 = line2 ?? "";
            float r = Mathf.Clamp01(reveal01);
            if (string.IsNullOrEmpty(l2))
                return SliceText(l1, r);
            if (r >= 0.999f)
                return l1 + "\n" + l2;
            if (r <= 0.5f)
                return SliceText(l1, r * 2f);
            string s2 = SliceText(l2, (r - 0.5f) * 2f);
            return string.IsNullOrEmpty(s2) ? l1 : (l1 + "\n" + s2);
        }

        private static string SliceText(string text, float frac)
        {
            if (string.IsNullOrEmpty(text) || frac >= 0.999f) return text ?? "";
            int len = Mathf.Clamp(Mathf.RoundToInt(text.Length * Mathf.Clamp01(frac)), 0, text.Length);
            return len <= 0 ? "" : text.Substring(0, len);
        }
    }
}
