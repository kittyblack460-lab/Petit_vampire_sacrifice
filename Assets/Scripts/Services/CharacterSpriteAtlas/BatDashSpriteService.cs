using System.Collections.Generic;
using UnityEngine;
using static CrimsonCampus.CharacterSpriteCommon;

namespace CrimsonCampus
{
    /// <summary>Procedural bat dash sprite.</summary>
    internal static class BatDashSpriteService
    {
        // =====================================================================
        // 2. BAT DASH SPRITE (36x28, ppu=22, pivot=(0.5, 0.22))
        // =====================================================================
        public static Sprite GetBatDashSprite(int frame)
        {
            int f = WrapIndex(frame, 4);
            string key = $"bat_dash_{f}";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(36, 28);

            Color bodyDark = PixelDraw.Hex("#170621");
            Color bodyMid = PixelDraw.Hex("#2b0d3d");
            Color bodyHi = PixelDraw.Hex("#4c1d69");
            Color boneDark = PixelDraw.Hex("#210519");
            Color boneHi = PixelDraw.Hex("#6b1443");
            Color memDark = PixelDraw.Hex("#6e0d28");
            Color memMid = PixelDraw.Hex("#b81640");
            Color memHi = PixelDraw.Hex("#f43f5e");
            Color eyeGlow = PixelDraw.Hex("#ff2a6d");

            // Ground shadow below outline minY=5
            DrawGroundShadow(tex, 18f, 2.5f, f == 1 ? 9.5f : 7.5f, 1.8f, 0.34f);

            int bodyY = f == 0 ? 10 : (f == 1 ? 12 : (f == 2 ? 13 : 11));

            // 4-frame wing articulation parameters
            // 0: high upstroke, 1: wide mid-up, 2: downstroke sweep, 3: tucked glide
            int elbowDx, elbowDy, tipDx, tipDy, botOffset;
            switch (f)
            {
                case 0: // high upstroke
                    elbowDx = 7; elbowDy = 10; tipDx = 14; tipDy = 12; botOffset = 2;
                    break;
                case 1: // mid-up outstretched
                    elbowDx = 8; elbowDy = 6; tipDx = 16; tipDy = 4; botOffset = 0;
                    break;
                case 2: // forceful downstroke
                    elbowDx = 8; elbowDy = 1; tipDx = 15; tipDy = -5; botOffset = -5;
                    break;
                default: // tucked glide
                    elbowDx = 6; elbowDy = 3; tipDx = 11; tipDy = -1; botOffset = -2;
                    break;
            }

            // Symmetric ribbed bat wings
            for (int side = -1; side <= 1; side += 2)
            {
                int sx = 18 + side * 3;
                int sy = bodyY + 4;
                int ex = Mathf.Clamp(18 + side * elbowDx, 2, 33);
                int ey = Mathf.Clamp(bodyY + 4 + elbowDy, 7, 26);
                int tx = Mathf.Clamp(18 + side * tipDx, 1, 34);
                int ty = Mathf.Clamp(bodyY + 4 + tipDy, 7, 26);

                int minX = Mathf.Min(sx, tx);
                int maxX = Mathf.Max(sx, tx);
                for (int px = minX; px <= maxX; px++)
                {
                    float u = Mathf.Abs(px - sx) / (float)Mathf.Max(1, Mathf.Abs(tx - sx));
                    int topY = u < 0.5f
                        ? Mathf.RoundToInt(Mathf.Lerp(sy, ey, u * 2f))
                        : Mathf.RoundToInt(Mathf.Lerp(ey, ty, (u - 0.5f) * 2f));
                    float arch = Mathf.Sin(u * Mathf.PI * 2f);
                    int baseBot = Mathf.RoundToInt(Mathf.Lerp(bodyY + 1, bodyY + 1 + botOffset, u));
                    int botY = Mathf.Clamp(Mathf.RoundToInt(baseBot + (arch > 0f ? 2.4f * arch : 0f)), 6, topY);

                    for (int py = botY; py <= topY; py++)
                    {
                        Color mc = py == topY ? boneDark : (py >= topY - 1 ? memHi : (py <= botY + 1 ? memDark : memMid));
                        PixelDraw.SetPx(tex, px, py, mc);
                    }
                }

                // Articulated bone edge + claw thumb + crimson ribs
                PixelDraw.DrawLine(tex, sx, sy, ex, ey, boneDark);
                PixelDraw.DrawLine(tex, ex, ey, tx, ty, boneDark);
                PixelDraw.SetPx(tex, ex, Mathf.Min(26, ey + 1), boneHi);
                int rib1X = 18 + side * Mathf.RoundToInt(elbowDx * 0.9f);
                int rib1Y = Mathf.Clamp(bodyY + 1 + botOffset / 2, 6, 24);
                PixelDraw.DrawLine(tex, ex, ey, rib1X, rib1Y, boneDark);
                int rib2X = 18 + side * Mathf.RoundToInt(tipDx * 0.78f);
                int rib2Y = Mathf.Clamp(bodyY + 1 + botOffset, 6, 24);
                PixelDraw.DrawLine(tex, ex, ey, rib2X, rib2Y, boneHi);
            }

            // Central sleek furry bat body
            PixelDraw.FillEllipse(tex, 18f, bodyY + 3.5f, 4.3f, 4.8f, bodyMid);
            PixelDraw.FillEllipse(tex, 18f, bodyY + 4.2f, 2.5f, 3.0f, bodyHi);
            PixelDraw.FillRect(tex, 14, bodyY + 1, 8, 2, bodyDark);

            // Little tucked hind claws
            PixelDraw.SetPx(tex, 16, bodyY - 1, boneHi);
            PixelDraw.SetPx(tex, 19, bodyY - 1, boneHi);

            // Pointed tufted ears
            PixelDraw.FillRect(tex, 14, bodyY + 7, 2, 4, bodyDark);
            PixelDraw.SetPx(tex, 14, bodyY + 11, bodyMid);
            PixelDraw.SetPx(tex, 15, bodyY + 9, memMid);

            PixelDraw.FillRect(tex, 20, bodyY + 7, 2, 4, bodyDark);
            PixelDraw.SetPx(tex, 21, bodyY + 11, bodyMid);
            PixelDraw.SetPx(tex, 20, bodyY + 9, memMid);

            // Glowing ruby eyes + specular
            PixelDraw.FillRect(tex, 15, bodyY + 5, 2, 2, eyeGlow);
            PixelDraw.FillRect(tex, 19, bodyY + 5, 2, 2, eyeGlow);
            PixelDraw.SetPx(tex, 15, bodyY + 6, Color.white);
            PixelDraw.SetPx(tex, 19, bodyY + 6, Color.white);

            // Snarl + twin ivory fangs
            PixelDraw.FillRect(tex, 16, bodyY + 2, 4, 1, memDark);
            PixelDraw.SetPx(tex, 16, bodyY + 2, Color.white);
            PixelDraw.SetPx(tex, 19, bodyY + 2, Color.white);

            PixelDraw.AddPixelOutline(tex, OutlineCol, 5);
            Sprite sp = PixelDraw.ToSprite(tex, 22f, new Vector2(0.5f, 0.22f));
            SpriteCache[key] = sp;
            return sp;
        }
    }
}
