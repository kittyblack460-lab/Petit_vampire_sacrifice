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
        // 2. VAREHIM PREDATOR SPRITE & ELLIPTICAL RUNIC CIRCLE (VarehimPixelArtService)
        // =====================================================================
        public static Sprite GetVarehimSprite(int frame)
        {
            return VarehimPixelArtService.GetVarehimSprite(frame);
        }

        public static Sprite GetVarehimRunicCircleSprite(int frame)
        {
            return VarehimPixelArtService.GetVarehimRunicCircleSprite(frame);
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
                    Color voidBlack = PixelDraw.Hex("#08020d");
                    Color hoodDark = PixelDraw.Hex("#1e0a2f");
                    Color hoodMid = PixelDraw.Hex("#3b1559");
                    Color hoodRim = PixelDraw.Hex("#a84bc4");
                    Color trimRed = PixelDraw.Hex("#cc143a");
                    Color trimBright = PixelDraw.Hex("#f4244e");
                    Color eyeRed = PixelDraw.Hex("#ff1e3e");
                    Color eyeCore = PixelDraw.Hex("#ffe6ef");
                    Color fangCol = PixelDraw.Hex("#f5c6d8");
                    Color clawRed = PixelDraw.Hex("#e01538");
                    Color clawHi = PixelDraw.Hex("#ff6b86");

                    // Cloak & shoulder base
                    PixelDraw.FillRect(tex, 4, 1, 9, 4, hoodDark);
                    PixelDraw.FillRect(tex, 5, 2, 6, 2, hoodMid);
                    // Crimson collar & back cloak trim
                    PixelDraw.FillRect(tex, 5, 4, 8, 1, trimRed);
                    PixelDraw.FillRect(tex, 12, 2, 1, 7, trimRed);
                    PixelDraw.SetPx(tex, 13, 6, trimBright);
                    PixelDraw.SetPx(tex, 13, 7, trimRed);

                    // Pointed curved gothic hood with luminous violet-plum rim
                    PixelDraw.FillRect(tex, 4, 5, 8, 7, hoodDark);
                    PixelDraw.FillRect(tex, 5, 11, 6, 2, hoodMid);
                    PixelDraw.FillRect(tex, 7, 13, 5, 2, hoodMid);
                    // Violet-plum highlight rim along front arch & pointed tip
                    PixelDraw.FillRect(tex, 4, 7, 1, 4, hoodRim);
                    PixelDraw.SetPx(tex, 5, 11, hoodRim);
                    PixelDraw.SetPx(tex, 6, 12, hoodRim);
                    PixelDraw.FillRect(tex, 7, 14, 5, 1, hoodRim);
                    PixelDraw.SetPx(tex, 12, 13, hoodRim);

                    // Deep void face cavity
                    PixelDraw.FillRect(tex, 5, 5, 6, 6, voidBlack);
                    // Blazing red eyes with pink-white cores
                    PixelDraw.FillRect(tex, 5, 8, 2, 2, eyeRed);
                    PixelDraw.FillRect(tex, 9, 8, 2, 2, eyeRed);
                    PixelDraw.SetPx(tex, 6, 8, eyeCore);
                    PixelDraw.SetPx(tex, 10, 8, eyeCore);
                    // 2 pale rose-white fangs right beneath the eyes
                    PixelDraw.SetPx(tex, 6, 6, fangCol);
                    PixelDraw.SetPx(tex, 9, 6, fangCol);

                    // Reaching blood-red demon claw glint at lower-left
                    PixelDraw.FillRect(tex, 2, 3, 3, 2, clawRed);
                    PixelDraw.SetPx(tex, 1, 4, clawHi);
                    PixelDraw.SetPx(tex, 1, 2, clawRed);
                    PixelDraw.SetPx(tex, 3, 4, clawHi);
                    return true;
                }
                default:
                    return false;
            }
        }
    }
}
