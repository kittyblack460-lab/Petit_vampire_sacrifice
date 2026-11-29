using System.Collections.Generic;
using UnityEngine;
using static CrimsonCampus.CharacterSpriteCommon;

namespace CrimsonCampus
{
    /// <summary>Procedural vampire hunter sprite.</summary>
    internal static class HunterSpriteService
    {
        // =====================================================================
        // 4. VAMPIRE HUNTER SPRITE (36x44, ppu=24, pivot=(0.5, 0.08))
        // =====================================================================
        public static Sprite GetHunterSprite(int frame, bool isAiming = false)
        {
            return BuildHunterSprite(frame, isAiming, false);
        }

        public static Sprite GetHunterEliteSprite(int frame, bool isAiming = false)
        {
            return BuildHunterSprite(frame, isAiming, true);
        }

        private static Sprite BuildHunterSprite(int frame, bool isAiming, bool isElite)
        {
            int f = WrapIndex(frame, 4);
            string key = isElite ? $"hunter_elite_{f}_{isAiming}" : $"hunter_{f}_{isAiming}";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(36, 44);

            Color leatherDark = PixelDraw.Hex("#161214");
            Color leatherMid = PixelDraw.Hex("#2b2326");
            Color leatherHi = PixelDraw.Hex("#473b40");
            Color coatInner = PixelDraw.Hex("#3d3338");
            Color crimsonDark = PixelDraw.Hex("#7f1d1d");
            Color crimsonMid = PixelDraw.Hex("#b91c1c");
            Color crimsonHi = PixelDraw.Hex("#ef4444");
            Color silverDark = PixelDraw.Hex("#64748b");
            Color silverMid = PixelDraw.Hex("#cbd5e1");
            Color silverHi = PixelDraw.Hex("#f8fafc");
            Color goldDark = PixelDraw.Hex("#a16207");
            Color goldMid = PixelDraw.Hex("#eab308");
            Color goldHi = PixelDraw.Hex("#fef08a");
            Color cyanGlow = PixelDraw.Hex("#38bdf8");
            Color cyanBright = PixelDraw.Hex("#bae6fd");
            Color woodDark = PixelDraw.Hex("#5c2d0c");
            Color woodMid = PixelDraw.Hex("#92400e");
            Color woodHi = PixelDraw.Hex("#b45309");
            Color woodTip = PixelDraw.Hex("#fde68a");
            Color woodGlint = PixelDraw.Hex("#fefce8");
            Color skinMid = PixelDraw.Hex("#e8bfa3");
            Color skinShadow = PixelDraw.Hex("#5e433a");

            int bob = isAiming ? -1 : ((f == 1 || f == 3) ? 1 : 0);
            int sway = f == 1 ? 1 : (f == 3 ? -1 : 0);

            DrawGroundShadow(tex, 18f, 3.2f, 9.8f, 2.3f, 0.46f);

            // 1. Heavy cuffed inquisitor boots (y >= 7)
            int lFootY = isAiming ? 7 : (f == 1 ? 8 : 7);
            int rFootY = isAiming ? 7 : (f == 3 ? 8 : 7);
            int lX = isAiming ? 10 : 11;
            int rX = isAiming ? 20 : 19;

            PixelDraw.FillRect(tex, lX, lFootY, 5, 8 - (lFootY - 7), leatherMid);
            PixelDraw.FillRect(tex, lX, lFootY, 1, 8 - (lFootY - 7), leatherDark);
            PixelDraw.FillRect(tex, lX - 1, lFootY, 6, 2, leatherDark);
            PixelDraw.SetPx(tex, lX + 2, lFootY + 4, isElite ? goldMid : silverMid);

            PixelDraw.FillRect(tex, rX, rFootY, 5, 8 - (rFootY - 7), leatherMid);
            PixelDraw.FillRect(tex, rX + 4, rFootY, 1, 8 - (rFootY - 7), leatherDark);
            PixelDraw.FillRect(tex, rX, rFootY, 6, 2, leatherDark);
            PixelDraw.SetPx(tex, rX + 2, rFootY + 4, isElite ? goldMid : silverMid);

            // 2. Layered Leather Trenchcoat
            // Lower coat tails flaring with stride
            PixelDraw.FillRect(tex, 8 + sway, 11 + bob, 20, 6, leatherDark);
            PixelDraw.FillRect(tex, 9 + sway, 12 + bob, 18, 5, leatherMid);
            if (isElite)
                PixelDraw.FillRect(tex, 9 + sway, 11 + bob, 18, 1, crimsonMid);
            PixelDraw.FillRect(tex, 16, 11 + bob, 4, 4, leatherDark); // center split
            // Torso coat
            PixelDraw.FillRect(tex, 9, 16 + bob, 18, 10, leatherMid);
            PixelDraw.FillRect(tex, 11, 16 + bob, 14, 9, coatInner);
            PixelDraw.FillRect(tex, 9, 16 + bob, 2, 10, leatherDark);
            PixelDraw.FillRect(tex, 25, 16 + bob, 2, 10, leatherDark);
            // Shoulder mantle / capelet
            PixelDraw.FillRect(tex, 7, 22 + bob, 22, 4, leatherMid);
            PixelDraw.FillRect(tex, 8, 24 + bob, 20, 2, leatherHi);
            PixelDraw.FillRect(tex, 7, 22 + bob, 22, 1, leatherDark);
            if (isElite)
            {
                // Gilded inquisitor pauldrons
                PixelDraw.FillRect(tex, 7, 23 + bob, 4, 3, goldDark);
                PixelDraw.FillRect(tex, 8, 24 + bob, 3, 2, goldMid);
                PixelDraw.SetPx(tex, 9, 25 + bob, goldHi);
                PixelDraw.FillRect(tex, 25, 23 + bob, 4, 3, goldDark);
                PixelDraw.FillRect(tex, 25, 24 + bob, 3, 2, goldMid);
                PixelDraw.SetPx(tex, 26, 25 + bob, goldHi);
            }

            // Diagonal wooden-stake bandolier across chest
            PixelDraw.DrawLine(tex, 11, 24 + bob, 23, 17 + bob, woodDark, 2);
            // 3 sharpened wooden stakes tucked in bandolier
            for (int s = 0; s < 3; s++)
            {
                int sx = 13 + s * 3;
                int sy = 22 - s * 2 + bob;
                PixelDraw.SetPx(tex, sx, sy + 1, woodTip);
                PixelDraw.SetPx(tex, sx + 1, sy, woodMid);
                PixelDraw.SetPx(tex, sx + 2, sy - 1, woodDark);
            }

            // Heavy belt with gleaming cross buckle
            PixelDraw.FillRect(tex, 9, 16 + bob, 18, 2, leatherDark);
            Color buckleMid = isElite ? goldMid : silverMid;
            Color buckleHi = isElite ? goldHi : silverHi;
            Color buckleDark = isElite ? goldDark : silverDark;
            PixelDraw.FillRect(tex, 16, 15 + bob, 4, 4, buckleMid);
            PixelDraw.FillRect(tex, 17, 15 + bob, 2, 4, buckleHi);
            PixelDraw.FillRect(tex, 16, 16 + bob, 4, 2, buckleHi);
            PixelDraw.SetPx(tex, 16, 15 + bob, buckleDark);
            PixelDraw.SetPx(tex, 19, 18 + bob, buckleDark);

            // Crimson inquisitor collar scarf
            PixelDraw.FillRect(tex, 11, 24 + bob, 14, 3, crimsonMid);
            PixelDraw.FillRect(tex, 12, 26 + bob, 12, 1, crimsonHi);
            PixelDraw.FillRect(tex, 13, 24 + bob, 10, 1, crimsonDark);

            // Left arm & prominent sharpened wooden stake (estaca de madera)
            int lArmY = isAiming ? (19 + bob) : (17 + bob + (f == 3 ? 1 : 0));
            int gripX = isAiming ? 4 : 5;
            int gripY = lArmY;

            // Left sleeve from shoulder to gloved hand
            PixelDraw.DrawLine(tex, 8, 23 + bob, gripX + 1, gripY + 1, leatherMid, 3);
            PixelDraw.DrawLine(tex, 7, 22 + bob, gripX, gripY + 1, leatherDark, 1);

            // Prominent sharpened wooden stake gripped in left hand (thrust forward when aiming)
            int buttX = isAiming ? 7 : 8;
            int buttY = isAiming ? (15 + bob) : (12 + bob);
            int tipX = isAiming ? 1 : 2;
            int tipY = isAiming ? (29 + bob) : (27 + bob);

            // Thick dark wood backing + rich warm brown shaft + highlight edge
            PixelDraw.DrawLine(tex, buttX, buttY, tipX + 1, tipY - 3, woodDark, 3);
            PixelDraw.DrawLine(tex, buttX, buttY + 1, tipX + 1, tipY - 2, woodMid, 2);
            PixelDraw.DrawLine(tex, buttX - 1, buttY + 1, tipX + 1, tipY - 3, woodHi, 1);

            // Whittled pale wooden point tapering to a razor-sharp tip
            PixelDraw.DrawLine(tex, tipX + 2, tipY - 4, tipX, tipY, woodTip, 2);
            PixelDraw.SetPx(tex, tipX + 1, tipY - 2, woodGlint);
            PixelDraw.SetPx(tex, tipX, tipY, woodGlint);
            if (isAiming)
            {
                // Sharp combat glint on the thrust wooden stake tip
                PixelDraw.SetPx(tex, tipX, tipY + 1, woodTip);
                PixelDraw.SetPx(tex, tipX + 1, tipY, woodGlint);
            }

            // Gloved left hand wrapped firmly over the wooden stake shaft
            PixelDraw.FillRect(tex, gripX, gripY - 1, 3, 3, leatherDark);
            PixelDraw.SetPx(tex, gripX + 1, gripY + 1, leatherHi);
            PixelDraw.SetPx(tex, gripX + 2, gripY, leatherMid);

            // 3. Shadowed Face under brim
            PixelDraw.FillRect(tex, 12, 27 + bob, 12, 7, skinMid);
            // Deep hat brim shadow over upper face
            PixelDraw.FillRect(tex, 12, 30 + bob, 12, 4, skinShadow);
            PixelDraw.FillRect(tex, 12, 32 + bob, 12, 2, leatherDark);
            // Piercing glowing cyan eyes
            PixelDraw.FillRect(tex, 14, 30 + bob, 2, 2, cyanGlow);
            PixelDraw.FillRect(tex, 20, 30 + bob, 2, 2, cyanGlow);
            PixelDraw.SetPx(tex, 14, 31 + bob, isAiming ? Color.white : cyanBright);
            PixelDraw.SetPx(tex, 20, 31 + bob, isAiming ? Color.white : cyanBright);
            if (isAiming)
            {
                PixelDraw.BlendPx(tex, 15, 29 + bob, PixelDraw.Alpha(cyanGlow, 0.55f));
                PixelDraw.BlendPx(tex, 21, 29 + bob, PixelDraw.Alpha(cyanGlow, 0.55f));
            }
            // Grim jaw shadow
            PixelDraw.FillRect(tex, 15, 28 + bob, 6, 1, skinShadow);

            // 4. Wide-brim Gothic Inquisitor Hat
            int hatY = 33 + bob;
            // Curved wide brim
            PixelDraw.FillRect(tex, 5, hatY, 26, 2, leatherDark);
            PixelDraw.FillRect(tex, 6, hatY + 1, 24, 1, leatherMid);
            PixelDraw.SetPx(tex, 4, hatY + 1, leatherDark);
            PixelDraw.SetPx(tex, 31, hatY + 1, leatherDark);
            PixelDraw.SetPx(tex, 5, hatY + 2, leatherHi);
            PixelDraw.SetPx(tex, 30, hatY + 2, leatherHi);
            // Tall tapered crown
            PixelDraw.FillRect(tex, 10, hatY + 2, 16, 5, leatherMid);
            PixelDraw.FillRect(tex, 11, hatY + 7, 14, 2, leatherHi);
            PixelDraw.FillRect(tex, 10, hatY + 2, 2, 5, leatherDark);
            PixelDraw.FillRect(tex, 24, hatY + 2, 2, 5, leatherDark);
            // Crimson hat ribbon & buckle
            PixelDraw.FillRect(tex, 10, hatY + 2, 16, 2, crimsonMid);
            PixelDraw.FillRect(tex, 11, hatY + 3, 14, 1, crimsonHi);
            PixelDraw.FillRect(tex, 17, hatY + 2, 2, 2, isElite ? goldHi : silverHi);
            if (isElite)
            {
                // Crimson inquisitor plume on hat
                PixelDraw.DrawLine(tex, 24, hatY + 4, 29, hatY + 8, crimsonDark, 3);
                PixelDraw.DrawLine(tex, 25, hatY + 5, 29, hatY + 8, crimsonHi, 1);
            }

            // 5. Right Arm & Detailed Silver Crossbow
            int cbY = isAiming ? (20 + bob) : (16 + bob + (f == 1 ? 1 : 0));
            int cbX = isAiming ? 25 : 24;

            // Right arm holding crossbow
            PixelDraw.FillRect(tex, 26, cbY - 1, 3, 6, leatherMid);
            PixelDraw.FillRect(tex, 26, cbY - 1, 3, 2, leatherDark); // glove

            // Wooden crossbow stock
            PixelDraw.FillRect(tex, cbX, cbY, 7, 3, woodMid);
            PixelDraw.FillRect(tex, cbX, cbY, 7, 1, woodDark);
            // Curved steel bow prod
            PixelDraw.FillRect(tex, cbX + 4, cbY - 4, 2, 11, silverMid);
            PixelDraw.FillRect(tex, cbX + 5, cbY - 3, 1, 9, silverHi);
            PixelDraw.SetPx(tex, cbX + 3, cbY - 4, silverDark);
            PixelDraw.SetPx(tex, cbX + 3, cbY + 6, silverDark);
            // Bowstring
            PixelDraw.DrawLine(tex, cbX + 1, cbY + 1, cbX + 4, cbY - 4, silverDark);
            PixelDraw.DrawLine(tex, cbX + 1, cbY + 1, cbX + 4, cbY + 6, silverDark);
            // Glowing silver bolt
            int boltLen = isAiming ? 7 : 5;
            PixelDraw.FillRect(tex, cbX + 2, cbY + 1, boltLen, 1, silverHi);
            PixelDraw.SetPx(tex, Mathf.Min(33, cbX + 2 + boltLen), cbY + 1, cyanBright);

            if (isAiming)
            {
                // Crisp cyan-white aiming glint at bolt tip!
                int gx = Mathf.Min(33, cbX + 2 + boltLen);
                int gy = cbY + 1;
                PixelDraw.SetPx(tex, gx, gy, Color.white);
                PixelDraw.SetPx(tex, gx - 1, gy, cyanBright);
                PixelDraw.SetPx(tex, gx + 1, gy, cyanBright);
                PixelDraw.SetPx(tex, gx, gy + 1, cyanBright);
                PixelDraw.SetPx(tex, gx, gy - 1, cyanBright);
                PixelDraw.SetPx(tex, gx, gy + 2, cyanGlow);
                PixelDraw.SetPx(tex, gx, gy - 2, cyanGlow);
            }

            PixelDraw.AddPixelOutline(tex, OutlineCol, 6);
            Sprite sp = PixelDraw.ToSprite(tex, 24f, new Vector2(0.5f, 0.08f));
            SpriteCache[key] = sp;
            return sp;
        }
    }
}
