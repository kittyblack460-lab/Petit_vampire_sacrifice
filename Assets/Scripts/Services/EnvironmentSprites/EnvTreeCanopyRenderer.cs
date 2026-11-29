using UnityEngine;
using static CrimsonCampus.EnvSpriteShared;

namespace CrimsonCampus
{
    /// <summary>Procedural tree trunk and canopy renderers.</summary>
    internal static class EnvTreeCanopyRenderer
    {
        internal static void DrawTreeTrunk(Texture2D tex, int cx, int y0, int trunkH, int baseW, Color dark, Color mid, Color lit, bool withForks)
        {
            // Flared roots
            PixelDraw.FillRect(tex, cx - baseW / 2 - 2, y0, baseW + 4, 3, dark);
            PixelDraw.FillRect(tex, cx - baseW / 2 - 1, y0 + 1, baseW + 2, 2, mid);

            for (int dy = 0; dy < trunkH; dy++)
            {
                float t = dy / (float)Mathf.Max(1, trunkH);
                int w = Mathf.Max(3, Mathf.RoundToInt(Mathf.Lerp(baseW, baseW * 0.65f, t)));
                int x0 = cx - w / 2;
                PixelDraw.FillRect(tex, x0, y0 + dy, w, 1, mid);
                PixelDraw.SetPx(tex, x0, y0 + dy, lit);
                if (w >= 5) PixelDraw.SetPx(tex, x0 + 1, y0 + dy, ((dy % 3) == 0) ? lit : mid);
                PixelDraw.SetPx(tex, x0 + w - 1, y0 + dy, dark);
                if (w >= 5) PixelDraw.SetPx(tex, x0 + w - 2, y0 + dy, dark);
            }

            if (withForks)
            {
                int topY = y0 + trunkH - 3;
                PixelDraw.DrawLine(tex, cx - 1, topY, cx - 9, topY + 8, mid, 3);
                PixelDraw.DrawLine(tex, cx + 1, topY, cx + 9, topY + 8, dark, 3);
                PixelDraw.DrawLine(tex, cx, topY, cx, topY + 9, mid, 2);
            }
        }

        internal static void DrawSakuraCanopy(Texture2D tex, bool weeping)
        {
            Color deep = PixelDraw.Hex("#6b0f2b");
            Color mid = PixelDraw.Hex("#be123c");
            Color bright = PixelDraw.Hex("#f43f5e");
            Color blush = PixelDraw.Hex("#fda4af");
            Color petalWhite = PixelDraw.Hex("#ffe4e6");

            if (!weeping)
            {
                // Grand spreading sakura crown
                FillDitherEllipse(tex, 13f, 32f, 11f, 9f, mid, deep, bright, 11);
                FillDitherEllipse(tex, 35f, 32f, 11f, 9f, mid, deep, bright, 12);
                FillDitherEllipse(tex, 24f, 35f, 15f, 12f, mid, deep, bright, 13);
                FillDitherEllipse(tex, 16f, 41f, 10f, 8.5f, bright, mid, blush, 14);
                FillDitherEllipse(tex, 32f, 41f, 10f, 8.5f, bright, mid, blush, 15);
                FillDitherEllipse(tex, 24f, 45f, 12f, 8.5f, bright, mid, blush, 16);

                // Moonlit blossom cluster highlights
                for (int i = 0; i < 24; i++)
                {
                    int px = 10 + Mathf.FloorToInt(PixelDraw.Hash01(i, 1, 801) * 28);
                    int py = 33 + Mathf.FloorToInt(PixelDraw.Hash01(i, 2, 801) * 19);
                    if (tex.GetPixel(px, py).a > 0.5f)
                    {
                        PixelDraw.SetPx(tex, px, py, (i % 3 == 0) ? petalWhite : blush);
                        PixelDraw.SetPx(tex, px + 1, py, blush);
                    }
                }
            }
            else
            {
                // Weeping crimson sakura: high dome + graceful cascading blossom tendrils
                FillDitherEllipse(tex, 24f, 43f, 16f, 10f, mid, deep, bright, 21);
                FillDitherEllipse(tex, 16f, 45f, 10f, 8f, bright, mid, blush, 22);
                FillDitherEllipse(tex, 31f, 44f, 10f, 8f, bright, mid, blush, 23);
                FillDitherEllipse(tex, 24f, 48f, 11f, 6.5f, blush, bright, petalWhite, 24);

                int[] tendrilXs = { 8, 12, 16, 20, 28, 32, 36, 40 };
                int[] tendrilLens = { 17, 22, 19, 14, 14, 20, 23, 16 };
                for (int i = 0; i < tendrilXs.Length; i++)
                {
                    int tx = tendrilXs[i];
                    int len = tendrilLens[i];
                    for (int dy = 0; dy < len; dy++)
                    {
                        int py = 40 - dy;
                        int sway = Mathf.RoundToInt(Mathf.Sin(dy * 0.35f + i) * 1.1f);
                        float frac = dy / (float)len;
                        Color c = frac < 0.35f ? mid : (frac < 0.72f ? bright : blush);
                        PixelDraw.FillRect(tex, tx + sway, py, 2, 1, c);
                        if (dy % 4 == 1) PixelDraw.SetPx(tex, tx + sway + (i < 4 ? -1 : 2), py, (dy % 8 == 1) ? petalWhite : deep);
                    }
                }
            }
        }

        internal static void DrawCypressCanopy(Texture2D tex)
        {
            Color dark = PixelDraw.Hex("#0b1f24");
            Color mid = PixelDraw.Hex("#13383a");
            Color lit = PixelDraw.Hex("#205c58");
            Color moon = PixelDraw.Hex("#479186");

            // Slender gothic spire profile from y=14 to y=55
            for (int py = 14; py <= 55; py++)
            {
                float t = (py - 14f) / 41f; // 0..1
                float profile = Mathf.Sin(Mathf.Pow(t, 0.72f) * Mathf.PI) * 9.5f;
                if (t < 0.12f) profile = Mathf.Lerp(5.5f, 8.8f, t / 0.12f);
                int halfW = Mathf.Max(1, Mathf.RoundToInt(profile));

                for (int dx = -halfW; dx <= halfW; dx++)
                {
                    float nx = dx / Mathf.Max(1f, (float)halfW);
                    float n = PixelDraw.Hash01(24 + dx, py, 303);
                    // Organic tufted edge
                    if (Mathf.Abs(dx) == halfW && n > 0.65f && py > 18) continue;

                    Color col;
                    if (nx < -0.35f && (n > 0.3f || ((py + dx) & 1) == 0)) col = (nx < -0.65f && n > 0.45f) ? moon : lit;
                    else if (nx > 0.30f) col = dark;
                    else col = (n > 0.55f) ? mid : dark;

                    PixelDraw.SetPx(tex, 24 + dx, py, col);
                }
            }
        }

        internal static void DrawNocturnalPineCanopy(Texture2D tex)
        {
            Color deep = PixelDraw.Hex("#0c241d");
            Color mid = PixelDraw.Hex("#143f31");
            Color lit = PixelDraw.Hex("#1f6149");
            Color moon = PixelDraw.Hex("#459475");

            // 4 tiered triangular evergreen boughs
            int[] tierYs = { 16, 26, 36, 45 };
            int[] tierWidths = { 19, 16, 13, 8 };
            int[] tierHeights = { 14, 13, 12, 11 };

            for (int t = 0; t < 4; t++)
            {
                int by = tierYs[t];
                int hw = tierWidths[t];
                int th = tierHeights[t];

                for (int dy = 0; dy < th; dy++)
                {
                    float frac = dy / (float)th;
                    int span = Mathf.Max(1, Mathf.RoundToInt(hw * (1f - frac * 0.88f)));
                    for (int dx = -span; dx <= span; dx++)
                    {
                        // Jagged drooping bough bottom edge
                        if (dy == 0 && (Mathf.Abs(dx) % 4 == 2)) continue;
                        float nx = dx / Mathf.Max(1f, (float)span);
                        float h = PixelDraw.Hash01(24 + dx, by + dy, 405 + t);
                        Color c;
                        if (dy <= 1) c = deep;
                        else if (nx < -0.25f && frac > 0.25f) c = (nx < -0.55f && h > 0.4f) ? moon : lit;
                        else if (nx > 0.35f) c = deep;
                        else c = (h > 0.45f) ? mid : deep;

                        PixelDraw.SetPx(tex, 24 + dx, by + dy, c);
                    }
                }
            }
        }

        internal static void DrawBloodMapleCanopy(Texture2D tex)
        {
            Color deep = PixelDraw.Hex("#5c0b16");
            Color crimson = PixelDraw.Hex("#991b1b");
            Color scarlet = PixelDraw.Hex("#dc2626");
            Color amber = PixelDraw.Hex("#f59e0b");
            Color gold = PixelDraw.Hex("#fde047");

            FillDitherEllipse(tex, 13f, 30f, 10.5f, 8.5f, crimson, deep, scarlet, 41);
            FillDitherEllipse(tex, 35f, 31f, 10.5f, 8.5f, crimson, deep, scarlet, 42);
            FillDitherEllipse(tex, 24f, 34f, 14.5f, 11.5f, crimson, deep, scarlet, 43);
            FillDitherEllipse(tex, 16f, 41f, 10f, 8f, scarlet, crimson, amber, 44);
            FillDitherEllipse(tex, 31f, 40f, 10f, 8f, scarlet, crimson, amber, 45);
            FillDitherEllipse(tex, 23f, 46f, 11.5f, 8f, scarlet, crimson, amber, 46);

            // Fiery amber-gold autumn leaf highlights
            for (int i = 0; i < 20; i++)
            {
                int px = 11 + Mathf.FloorToInt(PixelDraw.Hash01(i, 5, 909) * 26);
                int py = 35 + Mathf.FloorToInt(PixelDraw.Hash01(i, 9, 909) * 18);
                if (tex.GetPixel(px, py).a > 0.5f)
                {
                    PixelDraw.SetPx(tex, px, py, (i % 3 == 0) ? gold : amber);
                    PixelDraw.SetPx(tex, px - 1, py + 1, amber);
                }
            }
        }

        internal static void DrawTwistedWillow(Texture2D tex)
        {
            Color barkDark = PixelDraw.Hex("#1e1b2e");
            Color barkMid = PixelDraw.Hex("#36314d");
            Color barkLit = PixelDraw.Hex("#5b5478");

            // Gnarled curved willow trunk & exposed twisting roots
            PixelDraw.DrawLine(tex, 24, 7, 16, 8, barkMid, 2);
            PixelDraw.DrawLine(tex, 24, 7, 32, 8, barkDark, 2);
            for (int dy = 0; dy < 24; dy++)
            {
                int sway = Mathf.RoundToInt(Mathf.Sin(dy * 0.22f) * 2.5f);
                int w = Mathf.Max(4, 8 - dy / 6);
                PixelDraw.FillRect(tex, 24 + sway - w / 2, 7 + dy, w, 1, barkMid);
                PixelDraw.SetPx(tex, 24 + sway - w / 2, 7 + dy, barkLit);
                PixelDraw.SetPx(tex, 24 + sway + w / 2 - 1, 7 + dy, barkDark);
            }

            Color deep = PixelDraw.Hex("#122138");
            Color mid = PixelDraw.Hex("#1d3b54");
            Color teal = PixelDraw.Hex("#2b6175");
            Color silver = PixelDraw.Hex("#7dd3fc");

            // Crown
            FillDitherEllipse(tex, 24f, 42f, 17f, 10f, mid, deep, teal, 51);
            FillDitherEllipse(tex, 18f, 46f, 11f, 7f, teal, mid, silver, 52);
            FillDitherEllipse(tex, 30f, 45f, 10f, 7f, mid, deep, teal, 53);

            // Long drooping moonlit willow curtains
            int[] curtainXs = { 6, 10, 14, 18, 22, 27, 31, 35, 39 };
            int[] curtainLens = { 21, 26, 23, 18, 15, 17, 24, 25, 19 };
            for (int i = 0; i < curtainXs.Length; i++)
            {
                int cx = curtainXs[i];
                int len = curtainLens[i];
                for (int dy = 0; dy < len; dy++)
                {
                    int py = 40 - dy;
                    int sway = Mathf.RoundToInt(Mathf.Sin(dy * 0.28f + i * 0.7f) * 1.2f);
                    Color c = (i < 4) ? (dy > len - 6 ? silver : teal) : (dy > len - 6 ? teal : mid);
                    if (dy % 5 == 0) c = deep;
                    PixelDraw.FillRect(tex, cx + sway, py, 2, 1, c);
                }
            }
        }

        // =====================================================================
        // 9. THREE BUSH STYLES (28x24, ppu=16, pivot 0.5, 0.15)
        // =====================================================================
    }
}
