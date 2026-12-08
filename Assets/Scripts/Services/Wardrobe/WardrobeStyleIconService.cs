using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural 32x32 pixel-art icons for the expanded Castle Wardrobe styles:
    /// - 4 new Gothic accessories (gold_monocle, masquerade_mask, crimson_scarf, black_rose_brooch),
    ///   delegating all existing accessories cleanly to WardrobeItemIconService;
    /// - Almond vampiric eye-color thumbnails with feline slit pupil & specular gleams;
    /// - Swirling gothic aura orb/vortex thumbnails with orbiting pixel-art sparks.
    /// Zero imported assets, zero emoji.
    /// </summary>
    internal static class WardrobeStyleIconService
    {
        private static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();
        private static readonly Color OutlineCol = PixelDraw.Hex("#0a0410");

        public static Texture2D GetAccessoryThumbnail(string accessoryId)
        {
            string id = string.IsNullOrEmpty(accessoryId) ? WardrobeCatalog.DefaultAccessoryId : accessoryId;
            if (id != "gold_monocle" && id != "masquerade_mask" && id != "crimson_scarf" && id != "black_rose_brooch")
            {
                return WardrobeItemIconService.GetAccessoryThumbnail(accessoryId);
            }

            string key = "wd_style_acc_" + id;
            if (Cache.TryGetValue(key, out Texture2D cached) && cached != null) return cached;

            Texture2D tex = PixelDraw.CreateBlank(32, 32);
            switch (id)
            {
                case "gold_monocle":
                    DrawGoldMonocle(tex);
                    break;
                case "masquerade_mask":
                    DrawMasqueradeMask(tex);
                    break;
                case "crimson_scarf":
                    DrawCrimsonScarf(tex);
                    break;
                case "black_rose_brooch":
                    DrawBlackRoseBrooch(tex);
                    break;
            }

            PixelDraw.AddPixelOutline(tex, OutlineCol, 2);
            tex.Apply();
            Cache[key] = tex;
            return tex;
        }

        public static Texture2D GetEyeColorThumbnail(string eyeColorId, string darkHex, string midHex, string hiHex)
        {
            string id = string.IsNullOrEmpty(eyeColorId) ? "crimson" : eyeColorId;
            string dHex = string.IsNullOrEmpty(darkHex) ? "#7f1d1d" : darkHex;
            string mHex = string.IsNullOrEmpty(midHex) ? "#e11d48" : midHex;
            string hHex = string.IsNullOrEmpty(hiHex) ? "#fda4af" : hiHex;

            string key = $"wd_style_eye_{id}_{dHex}_{mHex}_{hHex}";
            if (Cache.TryGetValue(key, out Texture2D cached) && cached != null) return cached;

            Color irisDark = ParseHexSafe(dHex, "#7f1d1d");
            Color irisMid = ParseHexSafe(mHex, "#e11d48");
            Color irisHi = ParseHexSafe(hHex, "#fda4af");

            Color lashDark = PixelDraw.Hex("#0d0617");
            Color lashMid = PixelDraw.Hex("#2a1940");
            Color scleraBright = PixelDraw.Hex("#f1ecfa");
            Color scleraShade = PixelDraw.Hex("#bfb6d4");
            Color scleraDeep = PixelDraw.Hex("#887ba6");
            Color pupilCol = PixelDraw.Hex("#07030d");

            Texture2D tex = PixelDraw.CreateBlank(32, 32);
            const float cx = 15.5f;
            const float cy = 15.5f;

            // 1. Almond vampiric eye shape (sclera + upper lid shadow)
            for (int y = 6; y <= 25; y++)
            {
                for (int x = 3; x <= 28; x++)
                {
                    float dx = (x + 0.5f - cx) / 11.6f; // -1..1
                    if (Mathf.Abs(dx) >= 1f) continue;

                    // Pointed almond curve: slightly upturned outer corner for aristocratic vampire gaze
                    float arch = Mathf.Cos(dx * Mathf.PI * 0.5f);
                    float skew = dx * 0.85f;
                    float topY = cy + 6.4f * Mathf.Pow(arch, 0.85f) + skew;
                    float botY = cy - 5.6f * Mathf.Pow(arch, 0.92f) + skew * 0.35f;

                    float fy = y + 0.5f;
                    if (fy >= botY && fy <= topY)
                    {
                        float distFromTop = topY - fy;
                        Color sc = distFromTop < 1.6f ? scleraDeep : (distFromTop < 3.0f ? scleraShade : scleraBright);
                        tex.SetPixel(x, y, sc);
                    }
                    // Thick stylized dark gothic upper lash line
                    else if (fy > topY && fy <= topY + 2.2f)
                    {
                        tex.SetPixel(x, y, fy <= topY + 1.1f ? lashDark : lashMid);
                    }
                    // Delicate lower lash rim
                    else if (fy < botY && fy >= botY - 1.2f && Mathf.Abs(dx) < 0.88f)
                    {
                        tex.SetPixel(x, y, lashDark);
                    }
                }
            }

            // Winged outer corner gothic eyeliner flicks (right & subtle left inner tear peak)
            PixelDraw.DrawLine(tex, 25, 17, 29, 21, lashDark, 2);
            PixelDraw.DrawLine(tex, 26, 16, 29, 18, lashMid, 1);
            PixelDraw.SetPx(tex, 29, 21, lashDark);
            PixelDraw.DrawLine(tex, 21, 21, 25, 24, lashDark, 1);
            PixelDraw.DrawLine(tex, 15, 22, 18, 25, lashDark, 1);
            PixelDraw.DrawLine(tex, 10, 21, 12, 24, lashDark, 1);
            PixelDraw.FillRect(tex, 3, 14, 2, 2, lashDark);

            // 2. Luminous shaded iris clipped strictly inside the almond opening
            const float irisR = 5.6f;
            for (int y = 9; y <= 23; y++)
            {
                for (int x = 9; x <= 22; x++)
                {
                    // Only draw iris over existing sclera pixels
                    Color existing = tex.GetPixel(x, y);
                    if (existing.a < 0.9f || existing == lashDark || existing == lashMid) continue;

                    float idx = (x + 0.5f) - cx;
                    float idy = (y + 0.5f) - (cy + 0.2f);
                    float dist = Mathf.Sqrt(idx * idx + idy * idy);
                    if (dist > irisR) continue;

                    Color ic;
                    if (dist > irisR - 1.0f)
                    {
                        ic = PixelDraw.Shade(irisDark, 0.72f); // dark limbal ring
                    }
                    else if (idy > 1.8f)
                    {
                        ic = irisDark; // upper eyelid shadow cast onto iris
                    }
                    else if (idy < -1.3f && dist < irisR - 1.1f)
                    {
                        ic = irisHi; // jewel-like glowing lower crescent
                    }
                    else
                    {
                        float t = Mathf.Clamp01(dist / irisR);
                        ic = Color.Lerp(irisHi, irisMid, t);
                    }
                    tex.SetPixel(x, y, ic);
                }
            }

            // 3. Vertical feline/vampiric slit pupil
            PixelDraw.FillEllipse(tex, cx, cy + 0.2f, 1.35f, 4.1f, pupilCol);
            PixelDraw.FillRect(tex, 15, 12, 2, 7, pupilCol);

            // 4. Double crisp white specular catchlights + subtle rim gleam
            PixelDraw.FillRect(tex, 12, 18, 2, 2, Color.white);
            PixelDraw.SetPx(tex, 14, 19, Color.white);
            PixelDraw.SetPx(tex, 18, 13, Color.white);
            PixelDraw.SetPx(tex, 17, 12, Color.Lerp(irisHi, Color.white, 0.65f));

            PixelDraw.AddPixelOutline(tex, OutlineCol, 2);
            tex.Apply();
            Cache[key] = tex;
            return tex;
        }

        public static Texture2D GetAuraColorThumbnail(string auraColorId, string primaryHex, string secondaryHex)
        {
            string id = string.IsNullOrEmpty(auraColorId) ? "crimson" : auraColorId;
            string pHex = string.IsNullOrEmpty(primaryHex) ? "#e11d48" : primaryHex;
            string sHex = string.IsNullOrEmpty(secondaryHex) ? "#7c3aed" : secondaryHex;

            string key = $"wd_style_aura_{id}_{pHex}_{sHex}";
            if (Cache.TryGetValue(key, out Texture2D cached) && cached != null) return cached;

            Color primary = ParseHexSafe(pHex, "#e11d48");
            Color secondary = ParseHexSafe(sHex, "#7c3aed");
            Color coreBright = Color.Lerp(primary, Color.white, 0.72f);
            Color deepCore = PixelDraw.Shade(secondary, 0.55f);

            const int sz = 32;
            Texture2D tex = PixelDraw.CreateBlank(sz, sz);
            const float cx = 15.5f;
            const float cy = 15.5f;

            // 1. Soft atmospheric outer halo tinted with secondary
            PixelDraw.AddRadialGlow(tex, cx, cy, 15.0f, new Color(secondary.r, secondary.g, secondary.b, 0.55f), 1.9f);
            PixelDraw.AddRadialGlow(tex, cx, cy, 10.5f, new Color(primary.r, primary.g, primary.b, 0.45f), 1.6f);

            // 2. Swirling gothic vortex energy ring (dual spiral arms in primary & secondary)
            for (int y = 2; y < sz - 2; y++)
            {
                for (int x = 2; x < sz - 2; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float dy = (y + 0.5f) - cy;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r < 4.5f || r > 12.6f) continue;

                    float ang = Mathf.Atan2(dy, dx);
                    float spiral = Mathf.Sin(ang * 2f - r * 0.62f);
                    float ringDist = Mathf.Abs(r - 8.8f);

                    if (ringDist < 1.55f)
                    {
                        Color rc = spiral > 0.15f ? primary : (spiral > -0.45f ? secondary : deepCore);
                        float a = Mathf.Clamp01(1f - ringDist / 1.75f);
                        PixelDraw.BlendPx(tex, x, y, new Color(rc.r, rc.g, rc.b, Mathf.Max(0.75f, a)));
                    }
                    else if (spiral > 0.62f && r < 11.8f)
                    {
                        float a = Mathf.Clamp01((spiral - 0.62f) / 0.38f) * 0.85f;
                        Color wc = Color.Lerp(secondary, primary, 0.6f);
                        PixelDraw.BlendPx(tex, x, y, new Color(wc.r, wc.g, wc.b, a));
                    }
                }
            }

            // 3. Radiant inner energy orb core
            PixelDraw.FillCircle(tex, cx, cy, 5.4f, secondary);
            PixelDraw.FillCircle(tex, cx, cy, 4.3f, primary);
            PixelDraw.FillCircle(tex, cx - 0.3f, cy + 0.3f, 2.8f, coreBright);
            PixelDraw.FillRect(tex, 14, 15, 3, 2, Color.white);
            PixelDraw.SetPx(tex, 15, 17, Color.white);

            // 4. Crisp orbiting pixel-art sparkles & wisps around the vortex (6 sparks)
            DrawTinyStarSpark(tex, 6, 24, coreBright, Color.white);
            DrawTinyStarSpark(tex, 25, 22, primary, Color.white);
            DrawTinyStarSpark(tex, 24, 7, coreBright, Color.white);
            DrawTinyStarSpark(tex, 7, 8, secondary, coreBright);
            PixelDraw.SetPx(tex, 16, 28, coreBright);
            PixelDraw.SetPx(tex, 15, 3, primary);

            tex.Apply();
            Cache[key] = tex;
            return tex;
        }

        // ---- Private accessory icon builders ----

        private static void DrawGoldMonocle(Texture2D tex)
        {
            Color goldDark = PixelDraw.Hex("#92400e");
            Color goldMid = PixelDraw.Hex("#f59e0b");
            Color goldHi = PixelDraw.Hex("#fef08a");
            Color lensDeep = PixelDraw.Hex("#6b0922");
            Color lensMid = PixelDraw.Hex("#be123c");
            Color lensAmber = PixelDraw.Hex("#f59e0b");
            Color lensGlow = PixelDraw.Hex("#fde68a");

            const float cx = 13.5f;
            const float cy = 18.5f;

            // Golden monocle rim
            PixelDraw.FillCircle(tex, cx, cy, 9.2f, goldDark);
            PixelDraw.FillCircle(tex, cx, cy, 8.3f, goldMid);
            PixelDraw.FillCircle(tex, cx - 0.4f, cy + 0.4f, 7.6f, goldHi);
            PixelDraw.FillCircle(tex, cx, cy, 6.7f, goldDark);

            // Lustrous amber-ruby tinted monocle glass
            PixelDraw.FillCircle(tex, cx, cy, 6.0f, lensDeep);
            PixelDraw.FillCircle(tex, cx - 0.4f, cy + 0.6f, 5.1f, lensMid);
            PixelDraw.FillEllipse(tex, cx - 1.0f, cy + 1.2f, 3.6f, 3.2f, Color.Lerp(lensMid, lensAmber, 0.55f));
            PixelDraw.FillEllipse(tex, cx + 1.5f, cy - 1.6f, 2.2f, 1.8f, Color.Lerp(lensMid, lensGlow, 0.45f));

            // Crisp diagonal white glass specular streak
            PixelDraw.DrawLine(tex, 9, 20, 12, 23, Color.white, 1);
            PixelDraw.FillRect(tex, 10, 21, 2, 2, Color.white);
            PixelDraw.SetPx(tex, 17, 15, lensGlow);

            // Side clasp lug on right edge of monocle rim
            PixelDraw.FillRect(tex, 22, 17, 3, 3, goldDark);
            PixelDraw.FillRect(tex, 22, 18, 3, 2, goldMid);
            PixelDraw.SetPx(tex, 23, 19, goldHi);

            // Fine draped golden chain cascading smoothly down the right side
            int[] chainX = { 24, 25, 26, 26, 25, 24, 24, 25, 26, 25, 24, 22, 20 };
            int[] chainY = { 17, 16, 15, 13, 12, 11, 9, 8, 6, 5, 4, 3, 3 };
            for (int i = 0; i < chainX.Length; i++)
            {
                Color c = (i % 3 == 0) ? goldHi : (i % 2 == 0 ? goldMid : goldDark);
                PixelDraw.SetPx(tex, chainX[i], chainY[i], c);
                if (i < chainX.Length - 1)
                {
                    int mx = (chainX[i] + chainX[i + 1]) / 2;
                    int my = (chainY[i] + chainY[i + 1]) / 2;
                    PixelDraw.SetPx(tex, mx, my, goldMid);
                }
            }
            // Tiny decorative gold clasp bead at chain end
            PixelDraw.FillRect(tex, 19, 2, 2, 2, goldHi);
        }

        private static void DrawMasqueradeMask(Texture2D tex)
        {
            Color vDeep = PixelDraw.Hex("#450616");
            Color vMid = PixelDraw.Hex("#880e2b");
            Color vBright = PixelDraw.Hex("#be123c");
            Color vHi = PixelDraw.Hex("#e11d48");
            Color goldDark = PixelDraw.Hex("#92400e");
            Color goldMid = PixelDraw.Hex("#f59e0b");
            Color goldHi = PixelDraw.Hex("#fef08a");
            Color rubyMid = PixelDraw.Hex("#ff2e63");
            Color rubyHi = PixelDraw.Hex("#ffc2d4");

            // Venetian gothic mask silhouette with dramatic upturned temple wings
            for (int y = 9; y <= 24; y++)
            {
                for (int x = 3; x <= 28; x++)
                {
                    float dx = Mathf.Abs(x - 15.5f); // 0..12.5
                    float topY;
                    float botY;

                    if (dx < 2.2f)
                    {
                        // Raised gothic brow peak at center bridge
                        topY = 23.0f - dx * 1.1f;
                        botY = 12.2f + dx * 0.4f;
                    }
                    else if (dx < 8.8f)
                    {
                        // Sculpted cheek & arched brow contour
                        float t = (dx - 2.2f) / 6.6f;
                        topY = Mathf.Lerp(20.6f, 22.8f, t);
                        botY = Mathf.Lerp(13.0f, 11.4f, Mathf.Sin(t * Mathf.PI));
                    }
                    else
                    {
                        // Swept upturned Venetian wing tips
                        float t = (dx - 8.8f) / 3.8f;
                        topY = Mathf.Lerp(22.8f, 24.4f, t);
                        botY = Mathf.Lerp(13.2f, 21.8f, t * t);
                    }

                    if (y < botY || y > topY) continue;

                    bool onBorder = (y >= topY - 1.2f) || (y <= botY + 1.1f) || (dx >= 11.4f);
                    if (onBorder)
                    {
                        tex.SetPixel(x, y, ((x + y) % 3 == 0) ? goldHi : goldMid);
                    }
                    else
                    {
                        Color mc = y > 18 ? vHi : (y > 14 ? vBright : (dx > 7.5f ? vMid : vDeep));
                        tex.SetPixel(x, y, mc);
                    }
                }
            }

            // Elegant almond eye cutouts (clear interior with crisp gold rim!)
            CarveMaskEyeCutout(tex, 10.2f, 16.5f, 3.3f, 2.1f, -0.18f, goldDark, goldMid, goldHi);
            CarveMaskEyeCutout(tex, 20.8f, 16.5f, 3.3f, 2.1f, 0.18f, goldDark, goldMid, goldHi);

            // Ornate center forehead gold filigree & glowing ruby gem
            PixelDraw.FillRect(tex, 14, 18, 4, 4, goldDark);
            PixelDraw.FillRect(tex, 15, 19, 2, 3, rubyMid);
            PixelDraw.SetPx(tex, 15, 21, rubyHi);
            PixelDraw.SetPx(tex, 15, 23, goldHi);
            PixelDraw.SetPx(tex, 16, 23, goldHi);
            // Delicate gold cheek scrollwork accents
            PixelDraw.SetPx(tex, 7, 13, goldMid);
            PixelDraw.SetPx(tex, 24, 13, goldMid);
            PixelDraw.SetPx(tex, 5, 21, goldHi);
            PixelDraw.SetPx(tex, 26, 21, goldHi);
        }

        private static void CarveMaskEyeCutout(
            Texture2D tex, float cx, float cy, float rx, float ry, float tilt,
            Color goldDark, Color goldMid, Color goldHi)
        {
            for (int y = 12; y <= 21; y++)
            {
                for (int x = 5; x <= 26; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float dy = (y + 0.5f) - (cy + dx * tilt);
                    float d = Mathf.Sqrt((dx * dx) / (rx * rx) + (dy * dy) / (ry * ry));
                    if (d <= 0.92f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                    else if (d <= 1.28f)
                    {
                        tex.SetPixel(x, y, dy > 0.3f ? goldHi : (dx < 0f ? goldMid : goldDark));
                    }
                }
            }
        }

        private static void DrawCrimsonScarf(Texture2D tex)
        {
            Color vDeep = PixelDraw.Hex("#450616");
            Color vDark = PixelDraw.Hex("#6b0922");
            Color vMid = PixelDraw.Hex("#880e2b");
            Color vBright = PixelDraw.Hex("#be123c");
            Color vHi = PixelDraw.Hex("#e11d48");
            Color goldDark = PixelDraw.Hex("#92400e");
            Color goldMid = PixelDraw.Hex("#f59e0b");
            Color goldHi = PixelDraw.Hex("#fef08a");

            // Back hanging scarf tail (left-front)
            PixelArtShapes.FillTrapezoid(tex, 5, 8f, 15f, 18, 9f, 15f, vDark);
            PixelArtShapes.FillTrapezoid(tex, 6, 9f, 13f, 17, 10f, 14f, vMid);
            PixelDraw.FillRect(tex, 9, 7, 6, 1, goldDark);
            PixelDraw.FillRect(tex, 9, 6, 6, 1, goldMid);
            // Left tail golden fringe
            for (int x = 8; x <= 14; x += 2)
                PixelDraw.FillRect(tex, x, 3, 1, 3, x == 10 ? goldHi : goldMid);

            // Front longer hanging scarf tail (right-front)
            PixelArtShapes.FillTrapezoid(tex, 4, 15f, 23f, 19, 14f, 21f, vMid);
            PixelArtShapes.FillTrapezoid(tex, 5, 16f, 21f, 18, 15f, 19f, vBright);
            PixelDraw.FillRect(tex, 15, 5, 1, 13, vDeep); // fold shadow
            PixelDraw.FillRect(tex, 18, 7, 2, 10, vHi);
            PixelDraw.FillRect(tex, 15, 6, 8, 1, goldDark);
            PixelDraw.FillRect(tex, 15, 5, 8, 1, goldMid);
            PixelDraw.SetPx(tex, 18, 5, goldHi);
            // Right tail golden fringe
            for (int x = 15; x <= 22; x += 2)
                PixelDraw.FillRect(tex, x, 2, 1, 3, x == 19 ? goldHi : goldMid);

            // Plush wrapped velvet neck loop (y=17..26)
            PixelDraw.FillEllipse(tex, 15.5f, 21.8f, 10.6f, 4.9f, vDeep);
            PixelDraw.FillEllipse(tex, 15.5f, 22.0f, 9.6f, 4.1f, vMid);
            PixelDraw.FillEllipse(tex, 15.5f, 22.8f, 8.4f, 2.8f, vBright);
            // Inner neck opening shadow
            PixelDraw.FillEllipse(tex, 15.5f, 23.6f, 5.2f, 1.7f, vDeep);
            // Draped diagonal velvet wrap folds & specular highlights
            PixelDraw.DrawLine(tex, 8, 20, 22, 22, vDeep, 1);
            PixelDraw.DrawLine(tex, 8, 21, 22, 23, vHi, 1);
            PixelDraw.DrawLine(tex, 10, 18, 20, 19, vDark, 1);
            // Subtle gold clasp accent near front knot
            PixelDraw.FillRect(tex, 14, 18, 4, 2, goldMid);
            PixelDraw.SetPx(tex, 15, 19, goldHi);
        }

        private static void DrawBlackRoseBrooch(Texture2D tex)
        {
            Color leafDark = PixelDraw.Hex("#0d221c");
            Color leafMid = PixelDraw.Hex("#1a4236");
            Color leafHi = PixelDraw.Hex("#2c6957");
            Color goldDark = PixelDraw.Hex("#92400e");
            Color goldMid = PixelDraw.Hex("#f59e0b");
            Color goldHi = PixelDraw.Hex("#fef08a");
            Color silver = PixelDraw.Hex("#cbd5e1");
            Color petalDeep = PixelDraw.Hex("#0f0818");
            Color petalDark = PixelDraw.Hex("#201433");
            Color petalMid = PixelDraw.Hex("#392554");
            Color petalHi = PixelDraw.Hex("#5d4282");
            Color rubyDark = PixelDraw.Hex("#880e2b");
            Color rubyMid = PixelDraw.Hex("#e11d48");
            Color rubyHi = PixelDraw.Hex("#ff6b93");

            const float cx = 15.5f;
            const float cy = 16.0f;

            // 1. Two sculpted dark gothic leaves peeking below & behind the brooch ring
            PixelArtShapes.FillTriangle(tex, 13f, 12f, 4f, 7f, 10f, 5f, leafDark);
            PixelDraw.DrawLine(tex, 11, 10, 6, 7, leafMid);
            PixelDraw.SetPx(tex, 8, 8, leafHi);

            PixelArtShapes.FillTriangle(tex, 18f, 12f, 27f, 7f, 21f, 5f, leafDark);
            PixelDraw.DrawLine(tex, 20, 10, 25, 7, leafMid);
            PixelDraw.SetPx(tex, 23, 8, leafHi);

            // 2. Ornate antique gold & silver filigree medallion ring
            PixelDraw.FillCircle(tex, cx, cy, 10.6f, goldDark);
            PixelDraw.FillCircle(tex, cx, cy, 9.7f, goldMid);
            PixelDraw.FillCircle(tex, cx, cy, 8.6f, silver);
            PixelDraw.FillCircle(tex, cx, cy, 7.8f, petalDeep);
            // Cardinal filigree jewels/studs on the gold ring
            PixelDraw.FillRect(tex, 15, 25, 2, 2, goldHi);
            PixelDraw.FillRect(tex, 15, 5, 2, 2, goldHi);
            PixelDraw.FillRect(tex, 5, 15, 2, 2, goldHi);
            PixelDraw.FillRect(tex, 25, 15, 2, 2, goldHi);

            // 3. Sculpted layered gothic black rose petals
            // Outer dark velvet petals (5 overlapping lobes)
            for (int i = 0; i < 5; i++)
            {
                float ang = i * (Mathf.PI * 2f / 5f) + 0.3f;
                float px = cx + Mathf.Cos(ang) * 4.2f;
                float py = cy + Mathf.Sin(ang) * 4.2f;
                PixelDraw.FillCircle(tex, px, py, 3.6f, petalDark);
                PixelDraw.FillCircle(tex, px + Mathf.Cos(ang) * 0.8f, py + Mathf.Sin(ang) * 0.8f, 2.2f, petalMid);
            }
            // Inner curled petals with crisp violet-slate edge highlights
            for (int i = 0; i < 4; i++)
            {
                float ang = i * (Mathf.PI * 0.5f) + 0.7f;
                float px = cx + Mathf.Cos(ang) * 2.4f;
                float py = cy + Mathf.Sin(ang) * 2.4f;
                PixelDraw.FillCircle(tex, px, py, 2.3f, petalDeep);
                PixelDraw.FillCircle(tex, px + Mathf.Cos(ang) * 0.5f, py + Mathf.Sin(ang) * 0.5f, 1.5f, petalHi);
            }

            // 4. Glowing faceted crimson ruby heart at center of the black rose
            PixelDraw.FillCircle(tex, cx, cy, 2.5f, rubyDark);
            PixelDraw.FillCircle(tex, cx, cy, 1.8f, rubyMid);
            PixelDraw.SetPx(tex, 15, 17, rubyHi);
            PixelDraw.SetPx(tex, 14, 17, Color.white);
        }

        private static void DrawTinyStarSpark(Texture2D tex, int x, int y, Color outerCol, Color coreCol)
        {
            PixelDraw.SetPx(tex, x, y, coreCol);
            PixelDraw.SetPx(tex, x - 1, y, outerCol);
            PixelDraw.SetPx(tex, x + 1, y, outerCol);
            PixelDraw.SetPx(tex, x, y - 1, outerCol);
            PixelDraw.SetPx(tex, x, y + 1, outerCol);
        }

        private static Color ParseHexSafe(string hex, string fallbackHex)
        {
            if (string.IsNullOrEmpty(hex)) return PixelDraw.Hex(fallbackHex);
            string normalized = hex[0] == '#' ? hex : ("#" + hex);
            return PixelDraw.Hex(normalized);
        }
    }
}
