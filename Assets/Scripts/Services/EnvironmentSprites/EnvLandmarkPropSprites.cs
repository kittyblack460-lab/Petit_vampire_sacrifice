using UnityEngine;
using static CrimsonCampus.EnvSpriteShared;

namespace CrimsonCampus
{
    /// <summary>Procedural campus landmark props (fountain, statue, brazier).</summary>
    internal static class EnvLandmarkPropSprites
    {
        internal static Sprite CreateFountain(int frame)
        {
            Texture2D tex = PixelDraw.CreateBlank(48, 44);
            DrawSoftOvalShadow(tex, 24f, 6.5f, 21f, 6.2f, 0.42f);

            Color stoneDark = PixelDraw.Hex("#261f36");
            Color stoneMid = PixelDraw.Hex("#44395c");
            Color stoneLit = PixelDraw.Hex("#6e608a");
            Color stoneHighlight = PixelDraw.Hex("#9587b3");
            Color waterDeep = PixelDraw.Hex("#163a5c");
            Color waterMid = PixelDraw.Hex("#2a6f97");
            Color waterFoam = PixelDraw.Hex("#bae6fd");
            Color sparkle = Color.white;

            // Outer stone basin wall & rim
            PixelDraw.FillEllipse(tex, 24f, 12f, 20f, 8.5f, stoneDark);
            PixelDraw.FillEllipse(tex, 24f, 14f, 20f, 8.5f, stoneMid);
            PixelDraw.FillEllipse(tex, 24f, 16f, 20f, 8.2f, stoneLit);
            PixelDraw.FillEllipse(tex, 24f, 16f, 17f, 6.4f, waterDeep);
            PixelDraw.FillEllipse(tex, 24f, 16.5f, 15f, 5.2f, waterMid);

            // Animated basin water ripples
            float rippleR = 6f + frame * 3.2f;
            for (int a = 0; a < 36; a++)
            {
                float rad = a * (Mathf.PI * 2f / 36f);
                int rx = Mathf.RoundToInt(24f + Mathf.Cos(rad) * rippleR);
                int ry = Mathf.RoundToInt(16.2f + Mathf.Sin(rad) * (rippleR * 0.35f));
                if ((a + frame) % 3 == 0) PixelDraw.SetPx(tex, rx, ry, waterFoam);
            }

            // Central carved pedestal column
            PixelDraw.FillRect(tex, 20, 15, 8, 12, stoneMid);
            PixelDraw.FillRect(tex, 20, 15, 2, 12, stoneHighlight);
            PixelDraw.FillRect(tex, 26, 15, 2, 12, stoneDark);

            // Upper carved bowl
            PixelDraw.FillEllipse(tex, 24f, 27f, 10f, 4.2f, stoneDark);
            PixelDraw.FillEllipse(tex, 24f, 28.5f, 10f, 3.8f, stoneLit);
            PixelDraw.FillEllipse(tex, 24f, 29f, 8f, 2.5f, waterMid);

            // Top finial spire
            PixelDraw.FillRect(tex, 22, 29, 4, 8, stoneMid);
            PixelDraw.FillRect(tex, 22, 29, 1, 8, stoneHighlight);
            PixelDraw.FillCircle(tex, 24f, 37.5f, 2.2f, stoneHighlight);

            // 3-frame animated moonlit water arcs spraying from apex & cascading from upper bowl!
            int arcShift = frame;
            for (int side = -1; side <= 1; side += 2)
            {
                // Top spray arcs into upper bowl
                for (int i = 0; i < 9; i++)
                {
                    float t = i / 8f;
                    int wx = Mathf.RoundToInt(24f + side * (1.5f + t * 7.5f));
                    int wy = Mathf.RoundToInt(38.5f + Mathf.Sin(t * Mathf.PI) * 3.2f - t * 9.5f);
                    Color wc = ((i + arcShift) % 3 == 0) ? sparkle : waterFoam;
                    PixelDraw.SetPx(tex, wx, wy, wc);
                }

                // Lower cascades from upper bowl into main basin
                for (int i = 0; i < 12; i++)
                {
                    float t = i / 11f;
                    int wx = Mathf.RoundToInt(24f + side * (8.5f + t * 5.2f));
                    int wy = Mathf.RoundToInt(28f - t * t * 12f);
                    Color wc = ((i + arcShift) % 3 == 0) ? sparkle : (((i + arcShift) % 3 == 1) ? waterFoam : waterMid);
                    PixelDraw.FillRect(tex, wx, wy, 2, 1, wc);
                }
            }

            // Splash droplets around impact points
            int splashY = 17 + (frame % 2);
            PixelDraw.SetPx(tex, 10 + frame, splashY, sparkle);
            PixelDraw.SetPx(tex, 38 - frame, splashY, sparkle);
            PixelDraw.SetPx(tex, 24, 41 + (frame == 1 ? 1 : 0), sparkle);

            PixelDraw.AddPixelOutline(tex, OutlineDark, 6);
            PixelDraw.AddRadialGlow(tex, 24f, 22f, 14f, new Color(0.55f, 0.85f, 1f, 0.16f), 2.2f);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.12f));
        }

        internal static Sprite CreateStatue()
        {
            Texture2D tex = PixelDraw.CreateBlank(32, 48);
            DrawSoftOvalShadow(tex, 16f, 4.5f, 12f, 3.8f, 0.44f);

            Color stoneDeep = PixelDraw.Hex("#252033");
            Color stoneMid = PixelDraw.Hex("#47405c");
            Color stoneLit = PixelDraw.Hex("#736b8c");
            Color marble = PixelDraw.Hex("#a39bb8");
            Color crimson = PixelDraw.Hex("#be123c");

            // Carved stepped stone pedestal
            PixelDraw.FillRect(tex, 6, 4, 20, 4, stoneMid);
            PixelDraw.FillRect(tex, 6, 7, 20, 1, stoneLit);
            PixelDraw.FillRect(tex, 8, 8, 16, 9, stoneMid);
            PixelDraw.FillRect(tex, 8, 8, 2, 9, stoneLit);
            PixelDraw.FillRect(tex, 22, 8, 2, 9, stoneDeep);
            // Tiny crimson rose plaque on pedestal
            PixelDraw.FillRect(tex, 12, 10, 8, 5, stoneDeep);
            PixelDraw.FillRect(tex, 15, 11, 2, 3, crimson);
            PixelDraw.FillRect(tex, 7, 17, 18, 2, marble);

            // Spread gothic stone angel wings behind figure
            FillTriangle(tex, 14, 24, 3, 39, 13, 36, stoneMid);
            FillTriangle(tex, 14, 26, 5, 38, 12, 35, stoneLit);
            FillTriangle(tex, 18, 24, 29, 39, 19, 36, stoneDeep);
            FillTriangle(tex, 18, 26, 27, 38, 20, 35, stoneMid);
            // Wing feather notches
            PixelDraw.DrawLine(tex, 5, 36, 12, 29, stoneDeep);
            PixelDraw.DrawLine(tex, 27, 36, 20, 29, stoneDeep);

            // Draped robed gothic angel figure
            FillTriangle(tex, 10, 19, 22, 19, 16, 36, stoneMid);
            PixelDraw.FillRect(tex, 12, 19, 8, 16, stoneMid);
            PixelDraw.FillRect(tex, 12, 19, 3, 15, stoneLit);
            PixelDraw.FillRect(tex, 18, 19, 2, 15, stoneDeep);
            // Robe folds
            PixelDraw.DrawLine(tex, 14, 19, 15, 32, marble);
            PixelDraw.DrawLine(tex, 17, 19, 17, 31, stoneDeep);

            // Clasped hands & chalice
            PixelDraw.FillRect(tex, 14, 28, 4, 4, marble);

            // Hooded head & serene stone halo
            PixelDraw.FillCircle(tex, 16f, 39f, 4.2f, stoneLit);
            PixelDraw.FillCircle(tex, 15.5f, 39.5f, 3.0f, marble);
            PixelDraw.FillRect(tex, 14, 37, 4, 3, stoneDeep); // Shadowed hood face
            PixelDraw.SetPx(tex, 15, 39, stoneLit);

            PixelDraw.AddPixelOutline(tex, OutlineDark, 5);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.12f));
        }

        internal static Sprite CreateBrazier(int frame)
        {
            Texture2D tex = PixelDraw.CreateBlank(26, 36);
            DrawSoftOvalShadow(tex, 13f, 3.8f, 9.5f, 3.0f, 0.42f);

            Color stoneDark = PixelDraw.Hex("#261e36");
            Color stoneMid = PixelDraw.Hex("#403457");
            Color stoneLit = PixelDraw.Hex("#6b5c87");
            Color ironDark = PixelDraw.Hex("#140b1f");
            Color ironLit = PixelDraw.Hex("#473961");

            // Carved gothic stone pedestal
            PixelDraw.FillRect(tex, 6, 4, 14, 3, stoneMid);
            PixelDraw.FillRect(tex, 6, 6, 14, 1, stoneLit);
            PixelDraw.FillRect(tex, 8, 7, 10, 9, stoneMid);
            PixelDraw.FillRect(tex, 8, 7, 2, 9, stoneLit);
            PixelDraw.FillRect(tex, 16, 7, 2, 9, stoneDark);
            PixelDraw.FillRect(tex, 7, 16, 12, 2, stoneLit);

            // Wrought-iron spiked ritual fire bowl
            PixelDraw.FillRect(tex, 5, 18, 16, 4, ironDark);
            PixelDraw.FillRect(tex, 4, 21, 18, 2, ironLit);
            PixelDraw.FillRect(tex, 6, 18, 14, 2, PixelDraw.Hex("#281a38"));
            // Bowl gothic spikes
            PixelDraw.SetPx(tex, 4, 23, ironLit);
            PixelDraw.SetPx(tex, 21, 23, ironLit);
            PixelDraw.SetPx(tex, 12, 18, ironLit);

            // Glowing crimson-gold ember bed
            PixelDraw.FillRect(tex, 6, 22, 14, 2, PixelDraw.Hex("#be123c"));
            PixelDraw.FillRect(tex, 8, 23, 10, 1, PixelDraw.Hex("#f97316"));

            // 3-frame animated flickering crimson-gold ritual flames!
            Color flameOuter = PixelDraw.Hex("#e11d48");
            Color flameMid = PixelDraw.Hex("#f97316");
            Color flameGold = PixelDraw.Hex("#fde047");
            Color flameCore = PixelDraw.Hex("#fffbeb");

            int swayMain = frame == 0 ? -1 : (frame == 1 ? 1 : 0);
            int tallBonus = frame == 1 ? 2 : (frame == 2 ? 1 : 0);

            // Outer crimson flame tongues
            FillTriangle(tex, 6, 23, 19, 23, 13 + swayMain, 33 + tallBonus, flameOuter);
            FillTriangle(tex, 6, 23, 12, 23, 8 - swayMain, 30, flameOuter);
            FillTriangle(tex, 14, 23, 20, 23, 17 + swayMain, 29 + (frame == 2 ? 2 : 0), flameOuter);

            // Mid orange-gold flame
            FillTriangle(tex, 8, 23, 18, 23, 13 + swayMain, 30 + tallBonus, flameMid);
            FillTriangle(tex, 10, 23, 16, 23, 13, 28 + tallBonus, flameGold);
            PixelDraw.FillRect(tex, 12, 24, 2, 3, flameCore);

            // Rising sparks varying per frame
            PixelDraw.SetPx(tex, 9 + frame * 3, 33 + (frame % 2), flameGold);
            PixelDraw.SetPx(tex, 17 - frame * 2, 31 + ((frame + 1) % 2), flameOuter);

            PixelDraw.AddPixelOutline(tex, OutlineDark, 4);
            // Warm flickering fire glow after outline
            PixelDraw.AddRadialGlow(tex, 13f, 26f, 11.5f + tallBonus * 0.6f, new Color(1f, 0.42f, 0.18f, 0.36f), 2.0f);

            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.12f));
        }

    }
}
