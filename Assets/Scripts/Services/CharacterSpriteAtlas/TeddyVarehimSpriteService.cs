using UnityEngine;
using static CrimsonCampus.CharacterSpriteCommon;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural pixel-art sprites and 16x16 UI icons for the experimental
    /// Teddy Bear student indicator (normal & dark/cursed) and the Varehim predator.
    /// Zero external assets, zero emoji.
    /// </summary>
    internal static class TeddyVarehimSpriteService
    {
        // =====================================================================
        // 1. TEDDY BEAR WORLD INDICATOR (24x24, ppu=24, pivot=(0.5, 0.5))
        // =====================================================================
        public static Sprite GetTeddyBearSprite(bool isDark)
        {
            string key = isDark ? "teddy_bear_world_dark" : "teddy_bear_world_normal";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(24, 24);

            if (!isDark)
            {
                Color furDark = PixelDraw.Hex("#8c5228");
                Color furMid = PixelDraw.Hex("#c98a55");
                Color furHi = PixelDraw.Hex("#e3aa74");
                Color creamShade = PixelDraw.Hex("#dfb582");
                Color cream = PixelDraw.Hex("#f3d2a2");
                Color creamHi = PixelDraw.Hex("#fff0d4");
                Color earInner = PixelDraw.Hex("#eab68a");
                Color eyeCol = PixelDraw.Hex("#1a0c18");
                Color noseCol = PixelDraw.Hex("#422014");
                Color ribbonDark = PixelDraw.Hex("#9f1239");
                Color ribbonMid = PixelDraw.Hex("#e11d48");
                Color ribbonHi = PixelDraw.Hex("#fda4af");

                // Ears
                PixelDraw.FillCircle(tex, 6.5f, 18.2f, 3.0f, furDark);
                PixelDraw.FillCircle(tex, 6.5f, 18.4f, 2.2f, furMid);
                PixelDraw.FillCircle(tex, 6.6f, 18.2f, 1.1f, earInner);

                PixelDraw.FillCircle(tex, 17.5f, 18.2f, 3.0f, furDark);
                PixelDraw.FillCircle(tex, 17.5f, 18.4f, 2.2f, furMid);
                PixelDraw.FillCircle(tex, 17.4f, 18.2f, 1.1f, earInner);

                // Torso & little limbs
                PixelDraw.FillEllipse(tex, 12f, 6.6f, 5.2f, 4.4f, furDark);
                PixelDraw.FillEllipse(tex, 12f, 6.9f, 4.4f, 3.7f, furMid);
                PixelDraw.FillEllipse(tex, 12f, 6.8f, 2.6f, 2.5f, cream);
                PixelDraw.SetPx(tex, 11, 8, creamHi);

                // Paws (arms + feet)
                PixelDraw.FillCircle(tex, 6.2f, 8.2f, 2.0f, furMid);
                PixelDraw.FillCircle(tex, 17.8f, 8.2f, 2.0f, furMid);
                PixelDraw.FillCircle(tex, 8.2f, 3.3f, 2.1f, furDark);
                PixelDraw.FillCircle(tex, 8.2f, 3.5f, 1.4f, creamShade);
                PixelDraw.FillCircle(tex, 15.8f, 3.3f, 2.1f, furDark);
                PixelDraw.FillCircle(tex, 15.8f, 3.5f, 1.4f, creamShade);

                // Neck ribbon
                PixelDraw.FillRect(tex, 9, 10, 6, 2, ribbonDark);
                PixelDraw.FillRect(tex, 10, 10, 4, 2, ribbonMid);
                PixelDraw.SetPx(tex, 11, 11, ribbonHi);

                // Head
                PixelDraw.FillEllipse(tex, 12f, 15.0f, 5.6f, 4.8f, furDark);
                PixelDraw.FillEllipse(tex, 12f, 15.3f, 4.9f, 4.2f, furMid);
                PixelDraw.FillRect(tex, 9, 18, 5, 1, furHi);
                PixelDraw.SetPx(tex, 10, 19, furHi);

                // Muzzle & nose
                PixelDraw.FillEllipse(tex, 12f, 13.4f, 2.7f, 1.9f, cream);
                PixelDraw.SetPx(tex, 11, 14, creamHi);
                PixelDraw.FillRect(tex, 11, 14, 2, 1, noseCol);
                PixelDraw.SetPx(tex, 11, 12, noseCol);
                PixelDraw.SetPx(tex, 12, 12, noseCol);

                // Cute button eyes
                PixelDraw.FillRect(tex, 9, 15, 2, 2, eyeCol);
                PixelDraw.FillRect(tex, 13, 15, 2, 2, eyeCol);
                PixelDraw.SetPx(tex, 9, 16, Color.white);
                PixelDraw.SetPx(tex, 13, 16, Color.white);
            }
            else
            {
                Color furVoid = PixelDraw.Hex("#140c1c");
                Color furDark = PixelDraw.Hex("#23172d");
                Color furMid = PixelDraw.Hex("#362344");
                Color furRim = PixelDraw.Hex("#543a68");
                Color stitch = PixelDraw.Hex("#c4b5d6");
                Color muzzleDark = PixelDraw.Hex("#2e1e3a");
                Color redHalo = new Color(1f, 0.10f, 0.24f, 0.38f);
                Color redGlow = PixelDraw.Hex("#ff2244");
                Color redCore = PixelDraw.Hex("#ffd1dc");

                // Subtle crimson aura behind cursed bear
                PixelDraw.FillCircle(tex, 12f, 13.5f, 8.8f, new Color(0.75f, 0.05f, 0.18f, 0.16f), true);

                // Tattered ears (right ear slightly notched)
                PixelDraw.FillCircle(tex, 6.5f, 18.2f, 3.0f, furVoid);
                PixelDraw.FillCircle(tex, 6.5f, 18.4f, 2.1f, furDark);
                PixelDraw.SetPx(tex, 6, 19, furRim);

                PixelDraw.FillCircle(tex, 17.5f, 18.2f, 3.0f, furVoid);
                PixelDraw.FillCircle(tex, 17.5f, 18.4f, 2.1f, furDark);
                PixelDraw.SetPx(tex, 19, 19, Color.clear); // torn ear notch

                // Torso & stitches
                PixelDraw.FillEllipse(tex, 12f, 6.6f, 5.2f, 4.4f, furVoid);
                PixelDraw.FillEllipse(tex, 12f, 6.9f, 4.4f, 3.7f, furDark);
                PixelDraw.FillEllipse(tex, 12f, 6.8f, 2.5f, 2.4f, furMid);
                // Pale X-stitch on chest
                PixelDraw.SetPx(tex, 11, 8, stitch);
                PixelDraw.SetPx(tex, 13, 8, stitch);
                PixelDraw.SetPx(tex, 12, 7, stitch);
                PixelDraw.SetPx(tex, 11, 6, stitch);
                PixelDraw.SetPx(tex, 13, 6, stitch);

                // Limbs
                PixelDraw.FillCircle(tex, 6.2f, 8.2f, 2.0f, furDark);
                PixelDraw.FillCircle(tex, 17.8f, 8.2f, 2.0f, furDark);
                PixelDraw.FillCircle(tex, 8.2f, 3.3f, 2.0f, furVoid);
                PixelDraw.FillCircle(tex, 15.8f, 3.3f, 2.0f, furVoid);

                // Head
                PixelDraw.FillEllipse(tex, 12f, 15.0f, 5.6f, 4.8f, furVoid);
                PixelDraw.FillEllipse(tex, 12f, 15.3f, 4.9f, 4.2f, furDark);
                PixelDraw.FillRect(tex, 9, 18, 5, 1, furMid);
                // Forehead stitch scar
                PixelDraw.SetPx(tex, 14, 18, stitch);
                PixelDraw.SetPx(tex, 15, 17, stitch);

                // Dark muzzle with grim stitched mouth
                PixelDraw.FillEllipse(tex, 12f, 13.2f, 2.6f, 1.8f, muzzleDark);
                PixelDraw.FillRect(tex, 10, 12, 4, 1, furVoid);
                PixelDraw.SetPx(tex, 10, 13, stitch);
                PixelDraw.SetPx(tex, 12, 12, stitch);
                PixelDraw.SetPx(tex, 14, 13, stitch);

                // Glowing crimson eyes + halo
                PixelDraw.FillCircle(tex, 9.5f, 15.5f, 2.1f, redHalo, true);
                PixelDraw.FillCircle(tex, 14.5f, 15.5f, 2.1f, redHalo, true);
                PixelDraw.FillRect(tex, 9, 15, 2, 2, redGlow);
                PixelDraw.FillRect(tex, 13, 15, 2, 2, redGlow);
                PixelDraw.SetPx(tex, 9, 16, redCore);
                PixelDraw.SetPx(tex, 14, 16, redCore);
            }

            PixelDraw.AddPixelOutline(tex, OutlineCol, 0);
            Sprite sp = PixelDraw.ToSprite(tex, 24f, new Vector2(0.5f, 0.5f));
            SpriteCache[key] = sp;
            return sp;
        }

        // =====================================================================
        // 2. VAREHIM PREDATOR SPRITE (48x54, 4 frames, ppu=28, pivot=(0.5, 0.08))
        // =====================================================================
        public static Sprite GetVarehimSprite(int frame)
        {
            int f = WrapIndex(frame, 4);
            string key = $"varehim_predator_{f}";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(48, 54);

            Color voidBlack = PixelDraw.Hex("#09040e");
            Color cloakDeep = PixelDraw.Hex("#170a24");
            Color cloakMid = PixelDraw.Hex("#2e1142");
            Color cloakHi = PixelDraw.Hex("#581c78");
            Color trimCrimson = PixelDraw.Hex("#9f1239");
            Color trimBright = PixelDraw.Hex("#ef1d42");
            Color wispCol = new Color(0.58f, 0.10f, 0.42f, 0.55f);
            Color maskDark = PixelDraw.Hex("#1b1024");
            Color maskPale = PixelDraw.Hex("#cfc2da");
            Color eyeGlow = PixelDraw.Hex("#ff1e42");
            Color eyeCore = PixelDraw.Hex("#fff1f2");
            Color clawDark = PixelDraw.Hex("#3b0724");
            Color clawEdge = PixelDraw.Hex("#ff385c");

            // Fast forward-leaning hover bob & cape billow
            int hoverY = (f == 1 ? 2 : (f == 3 ? 1 : 0));
            int billow = (f == 0 ? 0 : (f == 1 ? 2 : (f == 2 ? -1 : 1)));
            int clawReach = (f == 1 || f == 2) ? 2 : 0;

            // Shadow pool under Varehim
            DrawGroundShadow(tex, 24f, 4.0f, 13.5f, 2.8f, 0.52f);

            // Trailing shadow wisps sweeping backward (left)
            for (int w = 0; w < 3; w++)
            {
                int wy = 10 + w * 9 + hoverY + (f % 2 == 0 ? 1 : -1);
                int wx = 4 + w * 2 - (f == 1 ? 2 : 0);
                PixelDraw.FillRectBlend(tex, wx, wy, 10 - w, 2, wispCol);
                PixelDraw.FillRectBlend(tex, wx - 2, wy + 1, 5, 1, new Color(0.92f, 0.11f, 0.28f, 0.35f));
            }

            // Flowing tattered mantle swept backward
            int hemY = 7 + hoverY;
            for (int row = 0; row < 29; row++)
            {
                float t = row / 28f;
                int y = hemY + row;
                int leftX = Mathf.RoundToInt(Mathf.Lerp(7f + billow, 18f, t));
                int rightX = Mathf.RoundToInt(Mathf.Lerp(29f, 33f, t));
                int w = Mathf.Max(3, rightX - leftX);
                Color col = t < 0.25f ? voidBlack : (t < 0.65f ? cloakDeep : cloakMid);
                PixelDraw.FillRect(tex, leftX, y, w, 1, col);
                if (row > 5 && row < 25)
                {
                    PixelDraw.SetPx(tex, rightX - 1, y, trimCrimson);
                    if (row % 3 == 0) PixelDraw.SetPx(tex, leftX + 2, y, cloakHi);
                }
            }

            // Jagged shadow tendrils at bottom of cloak
            PixelDraw.DrawLine(tex, 9 + billow, hemY + 2, 5 + billow, hemY - 2, voidBlack);
            PixelDraw.DrawLine(tex, 15 + billow, hemY + 2, 12 + billow, hemY - 3, cloakDeep);
            PixelDraw.DrawLine(tex, 22, hemY + 2, 20, hemY - 2, voidBlack);
            PixelDraw.DrawLine(tex, 28, hemY + 2, 27, hemY - 1, cloakDeep);

            // High gothic spiked shoulders / collar leaning forward
            int shY = 33 + hoverY;
            PixelDraw.FillRect(tex, 16, shY, 18, 6, cloakDeep);
            PixelDraw.FillRect(tex, 18, shY + 2, 14, 4, cloakMid);
            // Left high collar spike
            PixelDraw.FillRect(tex, 15, shY + 4, 4, 6, cloakDeep);
            PixelDraw.FillRect(tex, 14, shY + 8, 3, 4, voidBlack);
            PixelDraw.SetPx(tex, 16, shY + 9, trimBright);
            // Right collar spike
            PixelDraw.FillRect(tex, 30, shY + 4, 4, 5, cloakDeep);
            PixelDraw.SetPx(tex, 32, shY + 8, trimBright);

            // Crimson chest sigil / glowing slit
            PixelDraw.FillRect(tex, 25, 23 + hoverY, 2, 9, trimCrimson);
            PixelDraw.FillRect(tex, 26, 25 + hoverY, 1, 5, trimBright);

            // Hooded shadow head + pale spectral half-mask
            int headY = 38 + hoverY;
            PixelDraw.FillEllipse(tex, 26.5f, headY + 5.2f, 6.2f, 6.4f, voidBlack);
            PixelDraw.FillEllipse(tex, 26.0f, headY + 5.6f, 5.2f, 5.4f, cloakDeep);
            // Pointed hood crown sweeping back
            PixelDraw.DrawLine(tex, 24, headY + 11, 17 + billow, headY + 13, cloakDeep);
            PixelDraw.DrawLine(tex, 25, headY + 10, 18 + billow, headY + 12, cloakMid);

            // Shadow face cavity & pale cracked mask rim
            PixelDraw.FillEllipse(tex, 28.0f, headY + 4.4f, 3.8f, 4.2f, voidBlack);
            PixelDraw.FillRect(tex, 25, headY + 7, 6, 1, maskDark);
            PixelDraw.SetPx(tex, 26, headY + 2, maskPale);
            PixelDraw.SetPx(tex, 28, headY + 1, maskPale);
            PixelDraw.SetPx(tex, 30, headY + 2, maskPale);

            // Blazing blood-red eyes with streak trail
            PixelDraw.FillCircle(tex, 27.0f, headY + 5.0f, 1.8f, new Color(1f, 0.10f, 0.24f, 0.35f), true);
            PixelDraw.FillCircle(tex, 30.2f, headY + 5.0f, 1.8f, new Color(1f, 0.10f, 0.24f, 0.35f), true);
            PixelDraw.FillRect(tex, 26, headY + 4, 2, 2, eyeGlow);
            PixelDraw.FillRect(tex, 29, headY + 4, 2, 2, eyeGlow);
            PixelDraw.SetPx(tex, 27, headY + 5, eyeCore);
            PixelDraw.SetPx(tex, 30, headY + 5, eyeCore);
            // Eye energy trail sweeping left
            PixelDraw.FillRectBlend(tex, 22, headY + 5, 4, 1, new Color(1f, 0.18f, 0.36f, 0.65f));

            // Outstretched predatory shadow claws reaching forward (right)
            int armY = 27 + hoverY;
            // Upper arm & blade claws
            PixelDraw.DrawLine(tex, 28, armY + 4, 37 + clawReach, armY + 5, cloakDeep);
            PixelDraw.DrawLine(tex, 28, armY + 3, 37 + clawReach, armY + 4, clawDark);
            PixelDraw.DrawLine(tex, 37 + clawReach, armY + 5, 44 + clawReach / 2, armY + 7, clawEdge);
            PixelDraw.DrawLine(tex, 37 + clawReach, armY + 4, 45 + clawReach / 2, armY + 4, clawEdge);
            PixelDraw.DrawLine(tex, 37 + clawReach, armY + 3, 43 + clawReach / 2, armY + 1, trimCrimson);

            // Lower secondary claw reaching forward
            PixelDraw.DrawLine(tex, 26, armY - 1, 35 + clawReach, armY - 3, voidBlack);
            PixelDraw.DrawLine(tex, 35 + clawReach, armY - 3, 42 + clawReach / 2, armY - 2, clawEdge);
            PixelDraw.DrawLine(tex, 35 + clawReach, armY - 4, 41 + clawReach / 2, armY - 5, trimCrimson);

            PixelDraw.AddPixelOutline(tex, OutlineCol, 0);
            Sprite sp = PixelDraw.ToSprite(tex, 28f, new Vector2(0.5f, 0.08f));
            SpriteCache[key] = sp;
            return sp;
        }

        // =====================================================================
        // 3. 16x16 UI ICONS ("teddy", "teddy_dark", "varehim")
        // =====================================================================
        public static bool TryDrawTeddyVarehimUiIcon(string iconKey, Texture2D tex)
        {
            switch (iconKey)
            {
                case "teddy":
                {
                    Color furDark = PixelDraw.Hex("#8c5228");
                    Color furMid = PixelDraw.Hex("#c98a55");
                    Color furHi = PixelDraw.Hex("#e3aa74");
                    Color cream = PixelDraw.Hex("#f3d2a2");
                    Color eye = PixelDraw.Hex("#1a0c18");
                    Color nose = PixelDraw.Hex("#422014");
                    Color bow = PixelDraw.Hex("#e11d48");

                    // Ears
                    PixelDraw.FillRect(tex, 2, 11, 3, 3, furDark);
                    PixelDraw.SetPx(tex, 3, 12, cream);
                    PixelDraw.FillRect(tex, 11, 11, 3, 3, furDark);
                    PixelDraw.SetPx(tex, 12, 12, cream);
                    // Body
                    PixelDraw.FillRect(tex, 4, 2, 8, 5, furDark);
                    PixelDraw.FillRect(tex, 5, 2, 6, 4, furMid);
                    PixelDraw.FillRect(tex, 6, 3, 4, 2, cream);
                    PixelDraw.FillRect(tex, 6, 6, 4, 1, bow);
                    // Head
                    PixelDraw.FillRect(tex, 4, 7, 8, 6, furMid);
                    PixelDraw.FillRect(tex, 5, 12, 6, 1, furHi);
                    PixelDraw.FillRect(tex, 6, 7, 4, 3, cream);
                    PixelDraw.FillRect(tex, 7, 9, 2, 1, nose);
                    // Eyes
                    PixelDraw.SetPx(tex, 5, 10, eye);
                    PixelDraw.SetPx(tex, 10, 10, eye);
                    PixelDraw.SetPx(tex, 5, 11, Color.white);
                    PixelDraw.SetPx(tex, 10, 11, Color.white);
                    return true;
                }
                case "teddy_dark":
                {
                    Color furVoid = PixelDraw.Hex("#140c1c");
                    Color furDark = PixelDraw.Hex("#261733");
                    Color furMid = PixelDraw.Hex("#3d2552");
                    Color stitch = PixelDraw.Hex("#c4b5d6");
                    Color redEye = PixelDraw.Hex("#ff2244");
                    Color redCore = PixelDraw.Hex("#ffd1dc");

                    // Ears
                    PixelDraw.FillRect(tex, 2, 11, 3, 3, furVoid);
                    PixelDraw.FillRect(tex, 11, 11, 3, 3, furVoid);
                    PixelDraw.SetPx(tex, 13, 13, Color.clear);
                    // Body
                    PixelDraw.FillRect(tex, 4, 2, 8, 5, furVoid);
                    PixelDraw.FillRect(tex, 5, 2, 6, 4, furDark);
                    PixelDraw.SetPx(tex, 7, 4, stitch);
                    PixelDraw.SetPx(tex, 8, 4, stitch);
                    // Head
                    PixelDraw.FillRect(tex, 4, 7, 8, 6, furDark);
                    PixelDraw.FillRect(tex, 5, 12, 6, 1, furMid);
                    PixelDraw.FillRect(tex, 6, 7, 4, 2, furVoid);
                    PixelDraw.SetPx(tex, 7, 8, stitch);
                    PixelDraw.SetPx(tex, 9, 8, stitch);
                    // Glowing red eyes
                    PixelDraw.FillRect(tex, 5, 10, 2, 2, redEye);
                    PixelDraw.FillRect(tex, 9, 10, 2, 2, redEye);
                    PixelDraw.SetPx(tex, 5, 11, redCore);
                    PixelDraw.SetPx(tex, 10, 11, redCore);
                    return true;
                }
                case "varehim":
                {
                    Color hoodVoid = PixelDraw.Hex("#0b0512");
                    Color hoodMid = PixelDraw.Hex("#2e1142");
                    Color hoodHi = PixelDraw.Hex("#6d2899");
                    Color rimRed = PixelDraw.Hex("#ef1d42");
                    Color eyeRed = PixelDraw.Hex("#ff1e42");
                    Color eyeCore = PixelDraw.Hex("#fff1f2");

                    // Pointed shadow hood silhouette
                    PixelDraw.FillRect(tex, 3, 2, 10, 10, hoodVoid);
                    PixelDraw.FillRect(tex, 4, 11, 8, 2, hoodMid);
                    PixelDraw.FillRect(tex, 6, 13, 4, 2, hoodMid);
                    PixelDraw.FillRect(tex, 7, 14, 2, 1, hoodHi);
                    // Crimson mantle edges
                    PixelDraw.FillRect(tex, 2, 2, 2, 7, hoodMid);
                    PixelDraw.FillRect(tex, 12, 2, 2, 7, hoodMid);
                    PixelDraw.SetPx(tex, 3, 4, rimRed);
                    PixelDraw.SetPx(tex, 12, 4, rimRed);
                    // Glowing red eyes inside void hood
                    PixelDraw.FillRect(tex, 5, 7, 2, 2, eyeRed);
                    PixelDraw.FillRect(tex, 9, 7, 2, 2, eyeRed);
                    PixelDraw.SetPx(tex, 6, 8, eyeCore);
                    PixelDraw.SetPx(tex, 10, 8, eyeCore);
                    // Subtle crimson fang/slash below
                    PixelDraw.FillRect(tex, 6, 4, 4, 1, rimRed);
                    return true;
                }
                default:
                    return false;
            }
        }
    }
}
