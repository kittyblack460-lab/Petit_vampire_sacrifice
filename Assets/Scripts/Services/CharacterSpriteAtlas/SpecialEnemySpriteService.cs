using UnityEngine;
using static CrimsonCampus.CharacterSpriteCommon;

namespace CrimsonCampus
{
    /// <summary>Procedural pixel-art sprites for PackHound (Limier) and Exorcist (Exorciste).</summary>
    internal static class SpecialEnemySpriteService
    {
        // =====================================================================
        // 1. PACK HOUND / LIMIER (38x32, ppu=23, pivot=(0.5, 0.08))
        // =====================================================================
        public static Sprite GetPackHoundSprite(int frame, bool isSprinting = false)
        {
            int f = WrapIndex(frame, 4);
            string key = $"pack_hound_{f}_{isSprinting}";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(38, 32);

            Color coatDeep = PixelDraw.Hex("#17131c");
            Color coatDark = PixelDraw.Hex("#2b2133");
            Color coatMid = PixelDraw.Hex("#47354f");
            Color coatHi = PixelDraw.Hex("#70597a");
            Color collarRed = PixelDraw.Hex("#dc2626");
            Color spikeSilver = PixelDraw.Hex("#e2e8f0");
            Color eyeLime = PixelDraw.Hex("#a3e635");
            Color eyeBright = PixelDraw.Hex("#ecfccb");
            Color fangCol = PixelDraw.Hex("#f8fafc");
            Color mawCol = PixelDraw.Hex("#b91c1c");

            int bob = isSprinting ? -1 : ((f == 1 || f == 3) ? 1 : 0);
            int strideA = (f == 0) ? 3 : (f == 2 ? -3 : 0);
            int strideB = -strideA;

            DrawGroundShadow(tex, 19f, 3.0f, isSprinting ? 14f : 12f, 2.2f, 0.44f);

            // Whip-like hunting tail (left)
            int tailY = 14 + bob + (f == 1 ? 2 : 0);
            PixelDraw.DrawLine(tex, 8, 13 + bob, 2, tailY + 4, coatDark, 2);
            PixelDraw.SetPx(tex, 2, tailY + 5, coatHi);

            // Back legs (quadruped gallop)
            int backX = 10 + strideB / 2;
            PixelDraw.DrawLine(tex, 11, 12 + bob, backX - 2, 5, coatDeep, 3);
            PixelDraw.DrawLine(tex, 13, 12 + bob, backX + 2, 5 + (f == 1 ? 2 : 0), coatDark, 2);
            PixelDraw.FillRect(tex, backX - 3, 4, 3, 2, coatDeep);

            // Front legs
            int frontX = 24 + strideA / 2;
            PixelDraw.DrawLine(tex, 23, 12 + bob, frontX + 3, 5, coatDark, 3);
            PixelDraw.DrawLine(tex, 21, 12 + bob, frontX - 1, 5 + (f == 3 ? 2 : 0), coatMid, 2);
            PixelDraw.FillRect(tex, frontX + 2, 4, 3, 2, coatDeep);

            // Lean muscular hound body
            PixelDraw.FillEllipse(tex, 17f, 13f + bob, 8.8f, 4.4f, coatDark);
            PixelDraw.FillEllipse(tex, 18f, 14f + bob, 7.2f, 3.2f, coatMid);
            PixelDraw.FillRect(tex, 12, 16 + bob, 11, 2, coatHi);

            // Spiked Inquisition collar around neck
            PixelDraw.FillRect(tex, 22, 13 + bob, 4, 6, collarRed);
            PixelDraw.SetPx(tex, 23, 19 + bob, spikeSilver);
            PixelDraw.SetPx(tex, 25, 18 + bob, spikeSilver);
            PixelDraw.SetPx(tex, 24, 13 + bob, spikeSilver);

            // Sleek pointed hound head & snout (facing right)
            int hx = 25;
            int hy = 15 + bob + (isSprinting ? -1 : 0);
            PixelDraw.FillRect(tex, hx, hy, 8, 6, coatDark);
            PixelDraw.FillRect(tex, hx + 1, hy + 2, 6, 4, coatMid);
            // Snout + snarling teeth
            PixelDraw.FillRect(tex, hx + 6, hy + 1, 5, 4, coatDeep);
            PixelDraw.FillRect(tex, hx + 7, hy + 3, 4, 2, coatMid);
            PixelDraw.FillRect(tex, hx + 6, hy, 4, 2, mawCol);
            PixelDraw.SetPx(tex, hx + 8, hy + 1, fangCol);
            PixelDraw.SetPx(tex, hx + 10, hy + 1, fangCol);

            // Swept-back pointed ears
            PixelDraw.FillRect(tex, hx - 1, hy + 5, 3, 4, coatDeep);
            PixelDraw.FillRect(tex, hx + 2, hy + 5, 3, 3, coatDark);
            PixelDraw.SetPx(tex, hx, hy + 8, coatHi);

            // Blazing lime-yellow tracker eye
            PixelDraw.FillRect(tex, hx + 4, hy + 3, 2, 2, eyeLime);
            PixelDraw.SetPx(tex, hx + 5, hy + 4, isSprinting ? Color.white : eyeBright);
            if (isSprinting)
            {
                PixelDraw.BlendPx(tex, hx + 3, hy + 4, PixelDraw.Alpha(eyeLime, 0.65f));
                PixelDraw.BlendPx(tex, hx + 2, hy + 4, PixelDraw.Alpha(eyeLime, 0.35f));
            }

            PixelDraw.AddPixelOutline(tex, OutlineCol, 5);
            Sprite sp = PixelDraw.ToSprite(tex, 23f, new Vector2(0.5f, 0.08f));
            SpriteCache[key] = sp;
            return sp;
        }

        // =====================================================================
        // 2. EXORCIST / EXORCISTE DE ZONE (36x44, ppu=24, pivot=(0.5, 0.08))
        // =====================================================================
        public static Sprite GetExorcistSprite(int frame, bool isCasting = false)
        {
            int f = WrapIndex(frame, 4);
            string key = $"exorcist_{f}_{isCasting}";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(36, 44);

            Color robeDeep = PixelDraw.Hex("#1e293b");
            Color robeDark = PixelDraw.Hex("#475569");
            Color robeMid = PixelDraw.Hex("#cbd5e1");
            Color robeHi = PixelDraw.Hex("#f8fafc");
            Color stoleGold = PixelDraw.Hex("#eab308");
            Color stoleBright = PixelDraw.Hex("#fef08a");
            Color holyCyan = PixelDraw.Hex("#38bdf8");
            Color holyDeep = PixelDraw.Hex("#0284c7");
            Color holyBright = PixelDraw.Hex("#e0f2fe");
            Color handCol = PixelDraw.Hex("#e8bfa3");
            Color shadowFace = PixelDraw.Hex("#0f172a");

            int bob = isCasting ? (f == 1 || f == 2 ? 1 : 0) : ((f == 1 || f == 3) ? 1 : 0);
            int sway = isCasting ? (f == 0 ? -1 : (f == 2 ? 1 : 0)) : (f == 1 ? 1 : (f == 3 ? -1 : 0));

            DrawGroundShadow(tex, 18f, 3.2f, 10.2f, 2.3f, 0.45f);

            // Flowing clerical hem & dark boots
            PixelDraw.FillRect(tex, 12, 6, 4, 3, robeDeep);
            PixelDraw.FillRect(tex, 20, 6, 4, 3, robeDeep);
            PixelDraw.FillRect(tex, 9 + sway, 8 + bob, 18, 10, robeDark);
            PixelDraw.FillRect(tex, 10 + sway, 9 + bob, 16, 9, robeMid);
            PixelDraw.FillRect(tex, 12 + sway, 10 + bob, 12, 8, robeHi);

            // Upper cassock & mantle
            PixelDraw.FillRect(tex, 10, 17 + bob, 16, 10, robeMid);
            PixelDraw.FillRect(tex, 11, 18 + bob, 14, 8, robeHi);
            PixelDraw.FillRect(tex, 8, 22 + bob, 20, 4, robeDark);
            PixelDraw.FillRect(tex, 9, 23 + bob, 18, 3, robeMid);

            // Golden clerical stole & cross down center
            PixelDraw.FillRect(tex, 16, 9 + bob, 4, 16, stoleGold);
            PixelDraw.FillRect(tex, 17, 10 + bob, 2, 14, stoleBright);
            PixelDraw.FillRect(tex, 14, 19 + bob, 8, 2, stoleBright);

            // Hooded head & luminous holy eyes
            int headY = 26 + bob;
            PixelDraw.FillRect(tex, 11, headY, 14, 11, robeDark);
            PixelDraw.FillRect(tex, 12, headY + 1, 12, 9, robeMid);
            PixelDraw.FillRect(tex, 13, headY + 9, 10, 3, robeHi);
            PixelDraw.FillRect(tex, 14, headY + 11, 8, 2, robeHi);
            // Shadowed hood interior
            PixelDraw.FillRect(tex, 13, headY + 2, 10, 6, shadowFace);
            // Glowing holy cyan eyes
            PixelDraw.FillRect(tex, 15, headY + 4, 2, 2, holyCyan);
            PixelDraw.FillRect(tex, 19, headY + 4, 2, 2, holyCyan);
            PixelDraw.SetPx(tex, 15, headY + 5, isCasting ? Color.white : holyBright);
            PixelDraw.SetPx(tex, 19, headY + 5, isCasting ? Color.white : holyBright);

            // Left arm holding holy scripture
            PixelDraw.FillRect(tex, 6, 17 + bob, 4, 6, robeMid);
            PixelDraw.FillRect(tex, 5, 16 + bob, 4, 4, stoleGold);

            // Right arm & hand holding / throwing Holy Water Vial
            if (!isCasting)
            {
                int censerY = 18 + bob + (f == 1 ? 1 : 0);
                PixelDraw.FillRect(tex, 25, censerY - 2, 4, 6, robeMid);
                PixelDraw.FillRect(tex, 26, censerY - 1, 2, 4, robeHi);
                PixelDraw.FillRect(tex, 27, censerY - 1, 2, 2, handCol);
                // Glowing holy water vial
                PixelDraw.FillRect(tex, 28, censerY + 1, 2, 1, stoleGold);
                PixelDraw.FillCircle(tex, 29f, censerY + 3f, 2.3f, holyCyan);
                PixelDraw.FillCircle(tex, 29f, censerY + 3f, 1.3f, holyBright);
                PixelDraw.SetPx(tex, 29, censerY + 4, Color.white);
            }
            else if (f == 0)
            {
                // Frame 0: Wind-up — right arm/hand pulled high holding glowing holy water vial
                PixelDraw.DrawLine(tex, 25, 24 + bob, 26, 30 + bob, robeMid, 3);
                PixelDraw.DrawLine(tex, 25, 25 + bob, 26, 30 + bob, robeHi, 1);
                PixelDraw.FillRect(tex, 25, 30 + bob, 3, 1, stoleGold);
                PixelDraw.FillRect(tex, 25, 31 + bob, 3, 2, handCol);
                // Raised vial/aspergillum above hand
                PixelDraw.FillRect(tex, 25, 33 + bob, 3, 1, stoleGold);
                PixelDraw.FillCircle(tex, 26.5f, 36f + bob, 2.4f, holyCyan);
                PixelDraw.FillCircle(tex, 26.5f, 36f + bob, 1.3f, holyBright);
                PixelDraw.SetPx(tex, 26, 37 + bob, Color.white);
            }
            else if (f == 1)
            {
                // Frame 1: Forward swing — arm arcing forward/outward, vial tilting out
                PixelDraw.DrawLine(tex, 25, 24 + bob, 29, 27 + bob, robeMid, 3);
                PixelDraw.DrawLine(tex, 25, 25 + bob, 29, 28 + bob, robeHi, 1);
                PixelDraw.FillRect(tex, 28, 26 + bob, 1, 3, stoleGold);
                PixelDraw.FillRect(tex, 29, 26 + bob, 2, 3, handCol);
                // Tilted vial releasing initial droplets
                PixelDraw.SetPx(tex, 30, 28 + bob, stoleGold);
                PixelDraw.FillCircle(tex, 31.5f, 29f + bob, 1.8f, holyCyan);
                PixelDraw.SetPx(tex, 31, 29 + bob, holyBright);
                PixelDraw.SetPx(tex, 32, 29 + bob, Color.white);
            }
            else if (f == 2)
            {
                // Frame 2: Full throw / release — arm extended forward with open throwing hand
                PixelDraw.FillRect(tex, 25, 22 + bob, 5, 3, robeMid);
                PixelDraw.FillRect(tex, 25, 24 + bob, 5, 1, robeHi);
                PixelDraw.FillRect(tex, 29, 22 + bob, 1, 3, stoleGold);
                PixelDraw.FillRect(tex, 30, 22 + bob, 2, 3, handCol);
                PixelDraw.SetPx(tex, 31, 24 + bob, handCol);
                // Small vial lip in hand
                PixelDraw.SetPx(tex, 30, 21 + bob, holyDeep);
            }
            else
            {
                // Frame 3: Follow-through — arm lowered slightly forward after splash
                PixelDraw.DrawLine(tex, 25, 23 + bob, 29, 19 + bob, robeMid, 3);
                PixelDraw.DrawLine(tex, 25, 24 + bob, 29, 20 + bob, robeHi, 1);
                PixelDraw.FillRect(tex, 28, 19 + bob, 1, 2, stoleGold);
                PixelDraw.FillRect(tex, 29, 18 + bob, 2, 2, handCol);
                PixelDraw.SetPx(tex, 30, 17 + bob, holyDeep);
            }

            PixelDraw.AddPixelOutline(tex, OutlineCol, 6);

            // Luminous holy water droplets & splash arcs drawn after outline so they glow crisply
            if (isCasting)
            {
                if (f == 0)
                {
                    // Charge sparkles around raised vial
                    PixelDraw.SetPx(tex, 23, 37 + bob, holyBright);
                    PixelDraw.SetPx(tex, 30, 38 + bob, holyBright);
                    PixelDraw.SetPx(tex, 26, 39 + bob, Color.white);
                    PixelDraw.BlendPx(tex, 24, 36 + bob, PixelDraw.Alpha(holyCyan, 0.55f));
                    PixelDraw.BlendPx(tex, 29, 36 + bob, PixelDraw.Alpha(holyCyan, 0.55f));
                }
                else if (f == 1)
                {
                    // Motion streak + initial droplets leaving the hand
                    PixelDraw.BlendPx(tex, 27, 32 + bob, PixelDraw.Alpha(holyCyan, 0.50f));
                    PixelDraw.BlendPx(tex, 28, 31 + bob, PixelDraw.Alpha(holyBright, 0.65f));
                    PixelDraw.BlendPx(tex, 29, 30 + bob, PixelDraw.Alpha(holyCyan, 0.55f));
                    PixelDraw.SetPx(tex, 32, 31 + bob, holyCyan);
                    PixelDraw.SetPx(tex, 33, 31 + bob, holyBright);
                    PixelDraw.SetPx(tex, 34, 30 + bob, Color.white);
                    PixelDraw.SetPx(tex, 33, 28 + bob, holyCyan);
                    PixelDraw.SetPx(tex, 34, 27 + bob, holyBright);
                }
                else if (f == 2)
                {
                    // Full splashing arc of glowing cyan/white holy water droplets spraying forward
                    PixelDraw.BlendPx(tex, 31, 25 + bob, PixelDraw.Alpha(holyCyan, 0.65f));
                    PixelDraw.SetPx(tex, 32, 26 + bob, holyBright);
                    PixelDraw.SetPx(tex, 32, 27 + bob, Color.white);
                    PixelDraw.SetPx(tex, 33, 29 + bob, holyCyan);
                    PixelDraw.SetPx(tex, 34, 30 + bob, holyBright);
                    PixelDraw.SetPx(tex, 35, 29 + bob, Color.white);

                    // Mid splash stream
                    PixelDraw.SetPx(tex, 32, 24 + bob, holyCyan);
                    PixelDraw.SetPx(tex, 33, 25 + bob, Color.white);
                    PixelDraw.SetPx(tex, 34, 25 + bob, holyBright);
                    PixelDraw.SetPx(tex, 35, 24 + bob, Color.white);
                    PixelDraw.SetPx(tex, 33, 23 + bob, holyCyan);
                    PixelDraw.SetPx(tex, 34, 23 + bob, holyBright);

                    // Lower splash droplets
                    PixelDraw.SetPx(tex, 32, 21 + bob, holyBright);
                    PixelDraw.SetPx(tex, 33, 20 + bob, holyCyan);
                    PixelDraw.SetPx(tex, 34, 20 + bob, holyBright);
                    PixelDraw.SetPx(tex, 35, 21 + bob, holyCyan);
                    PixelDraw.BlendPx(tex, 33, 27 + bob, PixelDraw.Alpha(holyCyan, 0.50f));
                    PixelDraw.BlendPx(tex, 34, 27 + bob, PixelDraw.Alpha(holyBright, 0.60f));
                }
                else
                {
                    // Trailing sparkles & falling droplets
                    PixelDraw.SetPx(tex, 33, 24 + bob, Color.white);
                    PixelDraw.SetPx(tex, 32, 24 + bob, holyBright);
                    PixelDraw.SetPx(tex, 34, 24 + bob, holyBright);
                    PixelDraw.SetPx(tex, 33, 25 + bob, holyCyan);
                    PixelDraw.SetPx(tex, 33, 23 + bob, holyCyan);

                    PixelDraw.SetPx(tex, 31, 21 + bob, holyBright);
                    PixelDraw.SetPx(tex, 32, 19 + bob, holyCyan);
                    PixelDraw.SetPx(tex, 34, 18 + bob, holyBright);
                    PixelDraw.SetPx(tex, 33, 15 + bob, holyCyan);
                    PixelDraw.BlendPx(tex, 31, 26 + bob, PixelDraw.Alpha(holyBright, 0.65f));
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, 24f, new Vector2(0.5f, 0.08f));
            SpriteCache[key] = sp;
            return sp;
        }
    }
}
