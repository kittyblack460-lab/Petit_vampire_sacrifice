using UnityEngine;
using static CrimsonCampus.CharacterSpriteCommon;

namespace CrimsonCampus
{
    /// <summary>Procedural dark-gothic vampire hunter and elite inquisitor sprites (44x54, 28 ppu).</summary>
    internal static class HunterSpriteService
    {
        public static Sprite GetHunterSprite(int frame, bool isAiming = false, int powerTier = 0)
        {
            return BuildHunterSprite(frame, isAiming, false, powerTier);
        }

        public static Sprite GetHunterEliteSprite(int frame, bool isAiming = false, int powerTier = 0)
        {
            return BuildHunterSprite(frame, isAiming, true, powerTier);
        }

        private static Sprite BuildHunterSprite(int frame, bool isAiming, bool isElite, int powerTier)
        {
            int f = WrapIndex(frame, 4);
            int tier = Mathf.Clamp(powerTier, 0, 2);
            string key = isElite ? $"hunter_elite_{f}_{isAiming}_t{tier}" : $"hunter_{f}_{isAiming}_t{tier}";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(44, 54);

            // Hue-shifted gothic inquisitor palette (midnight-plum shadows to warm weathered slate)
            Color leatherVoid = PixelDraw.Hex("#120b18");
            Color leatherDark = PixelDraw.Hex("#211626");
            Color leatherMid = PixelDraw.Hex("#362838");
            Color leatherHi = PixelDraw.Hex("#544257");
            Color leatherSpec = PixelDraw.Hex("#756078");
            Color coatInner = isElite ? PixelDraw.Hex("#3b1224") : PixelDraw.Hex("#281d2c");

            Color crimsonDeep = PixelDraw.Hex("#5e0d1d");
            Color crimsonDark = PixelDraw.Hex("#8f1428");
            Color crimsonMid = PixelDraw.Hex("#c81e34");
            Color crimsonHi = PixelDraw.Hex("#f43f5e");

            Color silverDark = PixelDraw.Hex("#475569");
            Color silverMid = PixelDraw.Hex("#94a3b8");
            Color silverHi = PixelDraw.Hex("#e2e8f0");
            Color goldDeep = PixelDraw.Hex("#713f12");
            Color goldDark = PixelDraw.Hex("#a16207");
            Color goldMid = PixelDraw.Hex("#eab308");
            Color goldHi = PixelDraw.Hex("#fef08a");

            Color metalDark = isElite ? goldDark : silverDark;
            Color metalMid = isElite ? goldMid : silverMid;
            Color metalHi = isElite ? goldHi : silverHi;

            Color cyanDeep = PixelDraw.Hex("#0284c7");
            Color cyanGlow = PixelDraw.Hex("#38bdf8");
            Color cyanBright = PixelDraw.Hex("#bae6fd");

            Color woodDeep = PixelDraw.Hex("#3b1908");
            Color woodDark = PixelDraw.Hex("#662e11");
            Color woodMid = PixelDraw.Hex("#9a4718");
            Color woodHi = PixelDraw.Hex("#c26526");
            Color woodTip = PixelDraw.Hex("#fde68a");
            Color woodGlint = PixelDraw.Hex("#fefce8");

            Color skinShadow = PixelDraw.Hex("#583d46");
            Color skinMid = PixelDraw.Hex("#d4a696");
            Color skinHi = PixelDraw.Hex("#f0ccb9");

            // 4-frame kinematics: genuine walk stride vs 4-phase aiming sequence
            int bob;
            int coatSway;
            int lStride = 0;
            int rStride = 0;
            int lLift = 0;
            int rLift = 0;

            if (!isAiming)
            {
                bob = (f == 1 || f == 3) ? 1 : 0;
                coatSway = f == 0 ? -1 : (f == 1 ? 1 : (f == 2 ? 2 : -2));
                lStride = f == 0 ? -1 : (f == 2 ? 1 : 0);
                rStride = -lStride;
                lLift = f == 3 ? 2 : 0;
                rLift = f == 1 ? 2 : 0;
            }
            else
            {
                bob = f == 2 ? -2 : -1;
                coatSway = f == 0 ? -2 : (f == 2 ? 0 : -1);
            }

            // Ground shadow
            DrawGroundShadow(tex, 22f, 3.5f, isAiming ? 12.6f : 11.4f, 2.5f, 0.46f);

            // 1. Armored cuffed leather boots (opaque y >= 7)
            int lBootX = (isAiming ? 12 : 14) + lStride;
            int rBootX = (isAiming ? 26 : 24) + rStride;
            DrawInquisitorBoot(tex, lBootX, 7 + lLift, true, leatherVoid, leatherDark, leatherMid, leatherHi, metalDark, metalMid, metalHi);
            DrawInquisitorBoot(tex, rBootX, 7 + rLift, false, leatherVoid, leatherDark, leatherMid, leatherHi, metalDark, metalMid, metalHi);

            // Inner trousers visible in center coat split
            PixelDraw.FillRect(tex, 18, 12 + bob, 8, 6, leatherVoid);
            PixelDraw.FillRect(tex, 19, 13 + bob, 6, 5, coatInner);

            // 2. Sculpted flaring greatcoat tails with vertical draped folds
            int hemY = 10 + bob;
            int waistY = 19 + bob;
            // Inner crimson/dark shadow under-hem peeking at the split
            PixelArtShapes.FillTrapezoid(tex, hemY, 17f + coatSway * 0.5f, 26f + coatSway * 0.5f, waistY - 1, 19f, 24f, isElite ? crimsonDeep : leatherVoid);

            // Left flaring coat tail
            PixelArtShapes.FillShadedTrapezoid(tex, hemY, 9f + coatSway, 20f + coatSway * 0.5f, waistY, 13f, 21f, leatherDark, leatherMid, leatherHi);
            // Right flaring coat tail
            PixelArtShapes.FillShadedTrapezoid(tex, hemY, 23f + coatSway * 0.5f, 34f + coatSway, waistY, 22f, 30f, leatherDark, leatherMid, leatherHi);

            // Draped vertical folds on coat skirts
            PixelArtShapes.DrawDrapedFold(tex, 13 + coatSway / 2, hemY + 1, waistY - 1, leatherVoid, leatherHi);
            PixelArtShapes.DrawDrapedFold(tex, 17 + coatSway / 3, hemY + 1, waistY - 2, leatherDark, leatherHi);
            PixelArtShapes.DrawDrapedFold(tex, 26 + coatSway / 3, hemY + 1, waistY - 2, leatherDark, leatherHi);
            PixelArtShapes.DrawDrapedFold(tex, 30 + coatSway / 2, hemY + 1, waistY - 1, leatherVoid, leatherHi);

            // Coat hem trim (subtle weathered border for standard, crimson & gold filigree for elite)
            int lHemX = 9 + coatSway;
            int rHemX = 23 + coatSway / 2;
            if (isElite)
            {
                PixelDraw.FillRect(tex, lHemX, hemY, 11, 2, crimsonMid);
                PixelDraw.FillRect(tex, lHemX, hemY + 2, 11, 1, goldMid);
                PixelDraw.FillRect(tex, rHemX, hemY, 12, 2, crimsonMid);
                PixelDraw.FillRect(tex, rHemX, hemY + 2, 12, 1, goldMid);
                PixelDraw.SetPx(tex, lHemX + 3, hemY + 2, goldHi);
                PixelDraw.SetPx(tex, lHemX + 8, hemY + 2, goldHi);
                PixelDraw.SetPx(tex, rHemX + 4, hemY + 2, goldHi);
                PixelDraw.SetPx(tex, rHemX + 9, hemY + 2, goldHi);
            }
            else
            {
                PixelDraw.FillRect(tex, lHemX, hemY, 11, 1, leatherVoid);
                PixelDraw.FillRect(tex, rHemX, hemY, 12, 1, leatherVoid);
                PixelDraw.FillRect(tex, 19 + coatSway / 2, hemY + 1, 1, 7, crimsonDark);
                PixelDraw.FillRect(tex, 23 + coatSway / 2, hemY + 1, 1, 7, crimsonDark);

                if (tier >= 2)
                {
                    Color tierCrimson = PixelDraw.Hex("#e11d48");
                    Color tierRose = PixelDraw.Hex("#fb7185");
                    PixelDraw.FillRect(tex, lHemX, hemY, 11, 2, tierCrimson);
                    PixelDraw.FillRect(tex, rHemX, hemY, 12, 2, tierCrimson);
                    PixelDraw.SetPx(tex, lHemX + 2, hemY + 1, tierRose);
                    PixelDraw.SetPx(tex, lHemX + 7, hemY + 1, tierRose);
                    PixelDraw.SetPx(tex, rHemX + 3, hemY + 1, tierRose);
                    PixelDraw.SetPx(tex, rHemX + 8, hemY + 1, tierRose);
                    PixelDraw.FillRect(tex, 19 + coatSway / 2, hemY + 1, 1, 7, tierCrimson);
                    PixelDraw.FillRect(tex, 23 + coatSway / 2, hemY + 1, 1, 7, tierCrimson);
                }
            }

            // 3. Sculpted torso greatcoat & lapels
            PixelArtShapes.FillShadedTrapezoid(tex, waistY, 13f, 30f, 31 + bob, 11f, 32f, leatherDark, leatherMid, leatherHi);
            PixelArtShapes.FillTrapezoid(tex, waistY + 1, 16f, 27f, 30 + bob, 15f, 28f, coatInner);
            // Notched lapels
            PixelArtShapes.DrawTaperedLine(tex, 15f, 30f + bob, 19f, 22f + bob, 1.4f, 0.8f, leatherHi);
            PixelArtShapes.DrawTaperedLine(tex, 28f, 30f + bob, 24f, 22f + bob, 1.4f, 0.8f, leatherDark);
            if (isElite)
            {
                PixelDraw.DrawLine(tex, 15, 29 + bob, 18, 22 + bob, goldMid, 1);
                PixelDraw.DrawLine(tex, 28, 29 + bob, 25, 22 + bob, goldDark, 1);
            }

            // 4. Bandolier with 3 angled carved wooden stakes
            PixelArtShapes.DrawTaperedLine(tex, 13f, 30f + bob, 29f, 20f + bob, 1.5f, 1.4f, woodDeep);
            PixelArtShapes.DrawTaperedLine(tex, 13.5f, 30.5f + bob, 29f, 20.5f + bob, 0.8f, 0.7f, woodDark);
            for (int s = 0; s < 3; s++)
            {
                int sx = 16 + s * 4;
                int sy = 28 - s * 2 + bob;
                PixelDraw.SetPx(tex, sx - 1, sy + 2, woodGlint);
                PixelDraw.SetPx(tex, sx, sy + 1, woodTip);
                PixelDraw.SetPx(tex, sx + 1, sy, woodMid);
                PixelDraw.SetPx(tex, sx + 2, sy - 1, woodDark);
                PixelDraw.SetPx(tex, sx + 1, sy + 1, woodHi);
            }

            // Heavy waist belt & gleaming gothic holy cross buckle
            PixelDraw.FillRect(tex, 13, waistY, 18, 3, leatherVoid);
            PixelDraw.FillRect(tex, 14, waistY + 2, 16, 1, leatherHi);
            int bx = 20;
            int by = waistY - 1;
            PixelDraw.FillRect(tex, bx + 1, by, 2, 5, metalMid);
            PixelDraw.FillRect(tex, bx, by + 2, 4, 2, metalMid);
            PixelDraw.FillRect(tex, bx + 1, by + 1, 2, 3, metalHi);
            PixelDraw.SetPx(tex, bx + 1, by + 2, Color.white);
            PixelDraw.SetPx(tex, bx, by + 1, metalDark);
            PixelDraw.SetPx(tex, bx + 3, by + 1, metalDark);

            // 5. Layered shoulder mantle / capelet & crimson scarf
            PixelArtShapes.FillShadedTrapezoid(tex, 26 + bob, 8f, 35f, 32 + bob, 12f, 31f, leatherDark, leatherMid, leatherHi);
            PixelDraw.FillRect(tex, 9, 26 + bob, 26, 1, leatherVoid);
            PixelDraw.FillRect(tex, 12, 31 + bob, 19, 1, leatherSpec);
            PixelArtShapes.DrawDrapedFold(tex, 12, 27 + bob, 30 + bob, leatherVoid, leatherHi);
            PixelArtShapes.DrawDrapedFold(tex, 30, 27 + bob, 30 + bob, leatherVoid, leatherHi);

            if (isElite)
            {
                // Sculpted gilded inquisitor shoulder pauldrons with specular rim-lights
                PixelArtShapes.FillShadedEllipse(tex, 11.5f, 30.2f + bob, 4.2f, 2.8f, goldDeep, goldMid, goldHi);
                PixelDraw.DrawLine(tex, 8, 28 + bob, 14, 28 + bob, crimsonMid, 1);
                PixelDraw.SetPx(tex, 10, 32 + bob, Color.white);
                PixelDraw.SetPx(tex, 11, 32 + bob, goldHi);

                PixelArtShapes.FillShadedEllipse(tex, 32.5f, 30.2f + bob, 4.2f, 2.8f, goldDeep, goldMid, goldHi);
                PixelDraw.DrawLine(tex, 29, 28 + bob, 35, 28 + bob, crimsonMid, 1);
                PixelDraw.SetPx(tex, 31, 32 + bob, Color.white);
                PixelDraw.SetPx(tex, 32, 32 + bob, goldHi);

                if (tier >= 1)
                {
                    // Reinforced gilded pauldrons with spiked gold-amber bevels
                    Color eliteAmber = PixelDraw.Hex("#f59e0b");
                    Color eliteGoldHi = PixelDraw.Hex("#fde047");
                    PixelArtShapes.FillShadedEllipse(tex, 11.0f, 30.6f + bob, 4.8f, 3.1f, goldDeep, eliteAmber, eliteGoldHi);
                    PixelDraw.DrawLine(tex, 7, 29 + bob, 15, 29 + bob, eliteGoldHi, 1);
                    PixelDraw.SetPx(tex, 7, 31 + bob, eliteGoldHi);
                    PixelDraw.SetPx(tex, 10, 33 + bob, Color.white);

                    PixelArtShapes.FillShadedEllipse(tex, 33.0f, 30.6f + bob, 4.8f, 3.1f, goldDeep, eliteAmber, eliteGoldHi);
                    PixelDraw.DrawLine(tex, 29, 29 + bob, 37, 29 + bob, eliteGoldHi, 1);
                    PixelDraw.SetPx(tex, 36, 31 + bob, eliteGoldHi);
                    PixelDraw.SetPx(tex, 33, 33 + bob, Color.white);
                }

                if (tier >= 2)
                {
                    // Bright crimson inquisitor gem set in gold bezel on upper chest/cloak
                    Color gemGold = PixelDraw.Hex("#fde047");
                    Color gemRed = PixelDraw.Hex("#f43f5e");
                    Color gemCore = PixelDraw.Hex("#fff1f2");
                    PixelDraw.FillRect(tex, 20, 25 + bob, 4, 4, goldDeep);
                    PixelDraw.DrawRectOutline(tex, 20, 25 + bob, 4, 4, gemGold);
                    PixelDraw.FillRect(tex, 21, 26 + bob, 2, 2, gemRed);
                    PixelDraw.SetPx(tex, 21, 27 + bob, gemCore);
                }
            }
            else if (tier >= 1)
            {
                // Copper/amber shoulder pauldron trim for Tier 1+ Hunter
                Color copperDark = PixelDraw.Hex("#b45309");
                Color copperMid = PixelDraw.Hex("#f59e0b");
                Color copperHi = PixelDraw.Hex("#fbbf24");
                PixelArtShapes.FillShadedEllipse(tex, 11.5f, 30.0f + bob, 3.4f, 2.2f, copperDark, copperMid, copperHi);
                PixelDraw.DrawLine(tex, 9, 28 + bob, 14, 28 + bob, copperDark, 1);
                PixelDraw.SetPx(tex, 10, 31 + bob, copperHi);

                PixelArtShapes.FillShadedEllipse(tex, 32.5f, 30.0f + bob, 3.4f, 2.2f, copperDark, copperMid, copperHi);
                PixelDraw.DrawLine(tex, 30, 28 + bob, 35, 28 + bob, copperDark, 1);
                PixelDraw.SetPx(tex, 32, 31 + bob, copperHi);
            }

            // Beveled high collar & crimson inquisitor scarf with trailing wind-tip
            PixelArtShapes.FillShadedTrapezoid(tex, 30 + bob, 14f, 29f, 34 + bob, 15f, 28f, crimsonDeep, crimsonMid, crimsonHi);
            PixelDraw.FillRect(tex, 15, 30 + bob, 14, 1, crimsonDeep);
            int scarfWave = (f == 1 || f == 2) ? -1 : 0;
            PixelArtShapes.DrawTaperedLine(tex, 15f, 31f + bob, 10f + scarfWave, 27f + bob, 1.3f, 0.5f, crimsonMid);
            PixelDraw.SetPx(tex, 12 + scarfWave, 29 + bob, crimsonHi);

            // 6. Left arm & prominent angled carved wooden stake
            int stakeThrust = !isAiming
                ? (f == 3 ? 1 : 0)
                : (f == 0 ? 1 : (f == 2 ? 3 : 2));
            int gripX = 8 - stakeThrust;
            int gripY = (isAiming ? 24 : 22) + bob + (f == 2 && isAiming ? 1 : 0);

            // Left armored sleeve
            PixelArtShapes.DrawTaperedLine(tex, 11f, 29f + bob, gripX + 1.5f, gripY + 0.5f, 2.3f, 1.7f, leatherDark);
            PixelArtShapes.DrawTaperedLine(tex, 11.5f, 29.8f + bob, gripX + 1.5f, gripY + 1.2f, 1.4f, 1.0f, leatherMid);

            // Prominent carved wooden stake (kept at x >= 2 so outline stays clean)
            int buttX = Mathf.Min(13, gripX + 4);
            int buttY = gripY - 7;
            int tipX = Mathf.Max(2, gripX - 3 - (isAiming && f == 2 ? 1 : 0));
            int tipY = Mathf.Min(40, gripY + 11 + (isAiming ? 2 : 0));

            PixelArtShapes.DrawTaperedLine(tex, buttX, buttY, tipX + 1.4f, tipY - 3.5f, 1.9f, 1.4f, woodDeep);
            PixelArtShapes.DrawTaperedLine(tex, buttX - 0.3f, buttY + 0.4f, tipX + 1.2f, tipY - 3.2f, 1.2f, 0.9f, woodMid);
            PixelDraw.DrawLine(tex, buttX - 1, buttY + 2, tipX + 1, tipY - 4, woodHi, 1);

            // Tapered razor-whittled pale wood tip
            PixelArtShapes.FillTriangle(tex, tipX + 2.4f, tipY - 4.2f, tipX + 0.1f, tipY - 2.6f, tipX, tipY + 0.4f, woodTip);
            PixelDraw.DrawLine(tex, tipX + 1, tipY - 3, tipX, tipY, woodGlint, 1);
            PixelDraw.SetPx(tex, tipX, tipY, Color.white);

            // Gloved left hand gripping stake
            PixelArtShapes.FillShadedEllipse(tex, gripX + 0.5f, gripY, 2.2f, 2.1f, leatherVoid, leatherDark, leatherHi);
            PixelDraw.SetPx(tex, gripX + 1, gripY + 1, metalMid);

            // 7. Shadowed chiseled face & blazing cyan eyes
            int faceY = 33 + bob;
            PixelArtShapes.FillShadedTrapezoid(tex, faceY, 17f, 26f, faceY + 6, 15f, 28f, skinShadow, skinMid, skinHi);
            // Grim chiseled jawline & mouth shadow
            PixelDraw.FillRect(tex, 19, faceY + 1, 6, 1, skinShadow);
            PixelDraw.SetPx(tex, 21, faceY, skinShadow);
            PixelDraw.SetPx(tex, 22, faceY, skinShadow);
            // Deep dramatic hat-brim shadow across upper face
            PixelDraw.FillRect(tex, 15, faceY + 3, 14, 4, skinShadow);
            PixelDraw.FillRect(tex, 15, faceY + 5, 14, 2, leatherVoid);

            // Piercing cyan eyes (intensify during aiming frames or Tier 2 Hunter)
            int eyeY = faceY + 4;
            bool hotEye = isAiming && (f == 1 || f == 2);
            PixelDraw.FillRect(tex, 17, eyeY, 3, 2, cyanDeep);
            PixelDraw.FillRect(tex, 24, eyeY, 3, 2, cyanDeep);
            PixelDraw.FillRect(tex, 18, eyeY, 2, 2, cyanGlow);
            PixelDraw.FillRect(tex, 24, eyeY, 2, 2, cyanGlow);
            PixelDraw.SetPx(tex, 18, eyeY + 1, hotEye ? Color.white : cyanBright);
            PixelDraw.SetPx(tex, 25, eyeY + 1, hotEye ? Color.white : cyanBright);
            if (!isElite && tier >= 2)
            {
                Color eyeWhiteCyan = PixelDraw.Hex("#e0f2fe");
                PixelDraw.FillRect(tex, 18, eyeY, 2, 2, eyeWhiteCyan);
                PixelDraw.FillRect(tex, 24, eyeY, 2, 2, eyeWhiteCyan);
                PixelDraw.SetPx(tex, 18, eyeY + 1, Color.white);
                PixelDraw.SetPx(tex, 25, eyeY + 1, Color.white);
            }

            // 8. Sculpted wide-brim gothic inquisitor hat
            int hatY = 39 + bob;
            // Curved wide brim with upturned tips
            PixelArtShapes.DrawTaperedLine(tex, 6f, hatY + 2f, 22f, hatY + 0.5f, 1.1f, 1.7f, leatherVoid);
            PixelArtShapes.DrawTaperedLine(tex, 22f, hatY + 0.5f, 37f, hatY + 2f, 1.7f, 1.1f, leatherVoid);
            PixelArtShapes.DrawTaperedLine(tex, 7f, hatY + 2.5f, 22f, hatY + 1.3f, 0.7f, 1.1f, leatherMid);
            PixelArtShapes.DrawTaperedLine(tex, 22f, hatY + 1.3f, 36f, hatY + 2.5f, 1.1f, 0.7f, leatherMid);
            PixelDraw.SetPx(tex, 7, hatY + 3, leatherSpec);
            PixelDraw.SetPx(tex, 36, hatY + 3, leatherSpec);

            // Tall sculpted tapered crown (y = hatY + 2 .. hatY + 10, max y = 50)
            PixelArtShapes.FillShadedTrapezoid(tex, hatY + 2, 13f, 30f, hatY + 9, 15f, 28f, leatherDark, leatherMid, leatherHi);
            PixelArtShapes.FillShadedTrapezoid(tex, hatY + 9, 15f, 28f, hatY + 10, 17f, 26f, leatherMid, leatherHi, leatherSpec);
            // Subtle crown dent highlight
            PixelDraw.FillRect(tex, 20, hatY + 10, 4, 1, leatherMid);

            // Crimson hatband ribbon & inquisitor buckle
            PixelDraw.FillRect(tex, 13, hatY + 2, 18, 2, crimsonDark);
            PixelDraw.FillRect(tex, 14, hatY + 3, 16, 1, crimsonHi);
            if (!isElite && tier >= 1)
            {
                // Cyan hatband ribbon accent for Tier 1+ Hunter
                PixelDraw.FillRect(tex, 14, hatY + 2, 16, 1, cyanGlow);
                PixelDraw.SetPx(tex, 16, hatY + 2, cyanBright);
                PixelDraw.SetPx(tex, 27, hatY + 2, cyanBright);
            }
            if (!isElite && tier >= 2)
            {
                // Crimson hat brim & crown edge trim for Tier 2 Hunter
                Color hatTrimCrimson = PixelDraw.Hex("#e11d48");
                Color hatTrimRose = PixelDraw.Hex("#fb7185");
                PixelDraw.DrawLine(tex, 7, hatY + 2, 12, hatY + 2, hatTrimCrimson, 1);
                PixelDraw.DrawLine(tex, 31, hatY + 2, 36, hatY + 2, hatTrimCrimson, 1);
                PixelDraw.SetPx(tex, 7, hatY + 3, hatTrimRose);
                PixelDraw.SetPx(tex, 36, hatY + 3, hatTrimRose);
                PixelDraw.FillRect(tex, 16, hatY + 9, 12, 1, hatTrimCrimson);
                PixelDraw.SetPx(tex, 18, hatY + 9, hatTrimRose);
                PixelDraw.SetPx(tex, 25, hatY + 9, hatTrimRose);
            }
            PixelDraw.FillRect(tex, 20, hatY + 2, 4, 3, metalMid);
            PixelDraw.SetPx(tex, 21, hatY + 3, Color.white);
            PixelDraw.SetPx(tex, 22, hatY + 2, metalDark);

            if (isElite)
            {
                // Sweeping crimson inquisitor hat plume waving on f = 0..3
                float plumeLift = f == 1 ? 1.5f : (f == 2 ? 0.5f : (f == 3 ? -1f : 0f));
                PixelArtShapes.DrawTaperedLine(tex, 28f, hatY + 4f, 37f, hatY + 8.0f + plumeLift, 2.2f, 0.7f, crimsonDeep);
                PixelArtShapes.DrawTaperedLine(tex, 28.5f, hatY + 4.8f, 37.5f, hatY + 8.7f + plumeLift, 1.4f, 0.5f, crimsonMid);
                PixelArtShapes.DrawTaperedLine(tex, 29.5f, hatY + 5.6f, 36.5f, hatY + 8.9f + plumeLift, 0.7f, 0.4f, crimsonHi);
                PixelDraw.SetPx(tex, 38, Mathf.Clamp(Mathf.RoundToInt(hatY + 8.5f + plumeLift), 6, 51), crimsonHi);

                if (tier >= 1)
                {
                    // Golden crest & gilded plume accent on hat for Tier 1+ Elite
                    Color crestAmber = PixelDraw.Hex("#f59e0b");
                    Color crestGold = PixelDraw.Hex("#fde047");
                    PixelDraw.FillRect(tex, 21, hatY + 5, 2, 5, crestAmber);
                    PixelDraw.FillRect(tex, 20, hatY + 7, 4, 1, crestGold);
                    PixelDraw.SetPx(tex, 21, hatY + 9, Color.white);
                    PixelArtShapes.DrawTaperedLine(tex, 29.0f, hatY + 5.4f, 37.2f, hatY + 9.2f + plumeLift, 0.8f, 0.45f, crestGold);
                    PixelDraw.SetPx(tex, 38, Mathf.Clamp(Mathf.RoundToInt(hatY + 9.0f + plumeLift), 6, 51), Color.white);
                }
            }

            // 9. Right arm & intricate gothic crossbow
            int cbX = isAiming ? (f == 0 ? 27 : 28) : 26;
            int cbY = isAiming
                ? (25 + bob + (f == 2 ? 1 : 0))
                : (21 + bob + (f == 1 ? 1 : 0));

            // Right sleeve & armored gauntlet
            PixelArtShapes.DrawTaperedLine(tex, 32f, 29f + bob, cbX + 1.5f, cbY + 0.5f, 2.3f, 1.7f, leatherDark);
            PixelArtShapes.DrawTaperedLine(tex, 31.5f, 29.5f + bob, cbX + 1.5f, cbY + 1.2f, 1.3f, 0.9f, leatherMid);
            PixelArtShapes.FillShadedEllipse(tex, cbX + 1.5f, cbY, 2.1f, 2.0f, leatherVoid, leatherDark, leatherHi);

            // Carved crossbow stock (gold-inlaid repeater for Elite)
            PixelDraw.FillRect(tex, cbX, cbY, 9, 3, woodMid);
            PixelDraw.FillRect(tex, cbX, cbY, 9, 1, woodDeep);
            PixelDraw.FillRect(tex, cbX + 1, cbY + 2, 7, 1, woodHi);
            if (isElite)
            {
                // Ornate gold repeater crest & filigree inlay
                PixelDraw.FillRect(tex, cbX + 1, cbY + 3, 5, 2, goldDark);
                PixelDraw.FillRect(tex, cbX + 2, cbY + 3, 3, 2, goldMid);
                PixelDraw.SetPx(tex, cbX + 3, cbY + 4, goldHi);
                PixelDraw.SetPx(tex, cbX + 2, cbY + 1, goldHi);
                PixelDraw.SetPx(tex, cbX + 5, cbY + 1, goldHi);
            }

            // Curved gothic steel bow prod (opaque arc)
            int prodCx = cbX + 4;
            int prodCy = cbY + 1;
            PixelArtShapes.DrawArc(tex, prodCx, prodCy, 3.6f, 6.4f, -72f, 72f, silverDark, 1.3f, false);
            PixelArtShapes.DrawArc(tex, prodCx + 0.6f, prodCy, 3.5f, 6.2f, -68f, 68f, silverMid, 0.9f, false);
            PixelArtShapes.DrawArc(tex, prodCx + 1.0f, prodCy, 3.3f, 5.5f, -55f, 55f, silverHi, 0.55f, false);
            if (isElite)
            {
                PixelDraw.SetPx(tex, prodCx + 2, prodCy - 6, goldHi);
                PixelDraw.SetPx(tex, prodCx + 2, prodCy + 6, goldHi);
            }

            // Taut bowstring (pulled farther back when aiming)
            int stringBackX = isAiming ? cbX : cbX + 2;
            PixelDraw.DrawLine(tex, stringBackX, prodCy, prodCx + 2, prodCy - 6, silverDark, 1);
            PixelDraw.DrawLine(tex, stringBackX, prodCy, prodCx + 2, prodCy + 6, silverDark, 1);

            // Glowing silver-cyan bolt on rail (tip <= 39 so 4px peak sparkle stays unclipped)
            int boltLen = isAiming ? (f == 2 ? 9 : 8) : 7;
            int boltTipX = Mathf.Min(39, cbX + 2 + boltLen);
            PixelDraw.FillRect(tex, cbX + 2, prodCy, boltTipX - (cbX + 2), 1, silverHi);
            PixelDraw.SetPx(tex, cbX + 2, prodCy + 1, crimsonHi); // fletching
            PixelDraw.SetPx(tex, cbX + 2, prodCy - 1, crimsonHi);
            PixelDraw.SetPx(tex, boltTipX - 1, prodCy, cyanGlow);
            PixelDraw.SetPx(tex, boltTipX, prodCy, cyanBright);
            if (isAiming)
            {
                PixelDraw.SetPx(tex, boltTipX - 1, prodCy + 1, cyanGlow);
                PixelDraw.SetPx(tex, boltTipX - 1, prodCy - 1, cyanGlow);
                PixelDraw.SetPx(tex, boltTipX, prodCy, Color.white);
            }
            if (!isElite && tier >= 1)
            {
                // Luminous bolt/arrow tip for Tier 1+ Hunter
                Color tipAmber = PixelDraw.Hex("#fbbf24");
                PixelDraw.SetPx(tex, boltTipX - 1, prodCy + 1, tipAmber);
                PixelDraw.SetPx(tex, boltTipX - 1, prodCy - 1, tipAmber);
                PixelDraw.SetPx(tex, boltTipX, prodCy, Color.white);
                if (tier >= 2)
                {
                    // Double luminous nock glint on crossbow rail
                    Color nockCyan = PixelDraw.Hex("#e0f2fe");
                    PixelDraw.SetPx(tex, cbX + 2, prodCy, nockCyan);
                    PixelDraw.SetPx(tex, cbX + 4, prodCy + 1, cyanGlow);
                    PixelDraw.SetPx(tex, cbX + 4, prodCy - 1, cyanGlow);
                }
            }
            else if (isElite && tier >= 1)
            {
                // Radiant golden weapon tip for Tier 1+ Elite
                Color tipGold = PixelDraw.Hex("#fde047");
                Color tipAmber = PixelDraw.Hex("#f59e0b");
                PixelDraw.SetPx(tex, boltTipX - 2, prodCy, tipAmber);
                PixelDraw.SetPx(tex, boltTipX - 1, prodCy + 1, tipGold);
                PixelDraw.SetPx(tex, boltTipX - 1, prodCy - 1, tipGold);
                PixelDraw.SetPx(tex, boltTipX - 1, prodCy, tipGold);
                PixelDraw.SetPx(tex, boltTipX, prodCy, Color.white);
            }

            // Crisp dark-gothic pixel outline
            PixelDraw.AddPixelOutline(tex, OutlineCol, 6);

            // 10. Post-outline luminous VFX (eye glints, 4-frame aim charge & flare, elite shimmer, power tiers)
            if (isAiming)
            {
                float eyeAlpha = f == 2 ? 0.65f : (f == 1 ? 0.45f : 0.30f);
                PixelDraw.AddRadialGlow(tex, 18.5f, eyeY + 0.5f, f == 2 ? 3.4f : 2.4f, PixelDraw.Alpha(cyanGlow, eyeAlpha), 1.8f);
                PixelDraw.AddRadialGlow(tex, 25.0f, eyeY + 0.5f, f == 2 ? 3.4f : 2.4f, PixelDraw.Alpha(cyanGlow, eyeAlpha), 1.8f);

                if (f == 0)
                {
                    // Brace & draw: tight gathering lock-on glint
                    PixelDraw.AddRadialGlow(tex, boltTipX, prodCy, 3.2f, PixelDraw.Alpha(cyanGlow, 0.45f), 1.8f);
                    PixelArtShapes.DrawSparkle(tex, boltTipX, prodCy, 2, Color.white, cyanGlow);
                }
                else if (f == 1)
                {
                    // Lock-on charge glow + arcane ring + stake tip glint
                    PixelDraw.AddRadialGlow(tex, boltTipX, prodCy, 4.5f, PixelDraw.Alpha(cyanGlow, 0.60f), 1.6f);
                    PixelArtShapes.DrawRing(tex, boltTipX, prodCy, 2.8f, 0.9f, PixelDraw.Alpha(cyanBright, 0.65f), true);
                    PixelArtShapes.DrawSparkle(tex, boltTipX, prodCy, 2, Color.white, cyanBright);
                    PixelArtShapes.DrawSparkle(tex, tipX, tipY, 1, Color.white, woodTip);
                }
                else if (f == 2)
                {
                    // Peak radiant cross-sparkle at bolt tip + sharp stake glint
                    PixelDraw.AddRadialGlow(tex, boltTipX, prodCy, 5.6f, PixelDraw.Alpha(cyanGlow, 0.78f), 1.5f);
                    PixelArtShapes.DrawSparkle(tex, boltTipX, prodCy, 4, Color.white, cyanGlow);
                    PixelArtShapes.DrawSparkle(tex, tipX, tipY, 2, Color.white, woodTip);
                }
                else
                {
                    // Stabilized aim shimmer
                    PixelDraw.AddRadialGlow(tex, boltTipX, prodCy, 3.8f, PixelDraw.Alpha(cyanBright, 0.50f), 1.8f);
                    PixelArtShapes.DrawSparkle(tex, boltTipX, prodCy, 3, Color.white, cyanGlow);
                }
            }
            else if (isElite && f == 2)
            {
                // Subtle golden sheen on elite pauldron during stride
                PixelArtShapes.DrawSparkle(tex, 11, 32 + bob, 1, Color.white, goldHi);
            }

            if (tier >= 1)
            {
                if (!isElite)
                {
                    Color tipAmber = PixelDraw.Hex("#fbbf24");
                    if (!isAiming)
                    {
                        PixelDraw.AddRadialGlow(tex, boltTipX, prodCy, 3.0f, PixelDraw.Alpha(tipAmber, 0.42f), 1.8f);
                        PixelArtShapes.DrawSparkle(tex, boltTipX, prodCy, 1, Color.white, tipAmber);
                    }
                    if (tier >= 2)
                    {
                        // Bright cyan-white eye flare & double luminous nock spark
                        Color eyeWhiteCyan = PixelDraw.Hex("#e0f2fe");
                        PixelDraw.AddRadialGlow(tex, 18.5f, eyeY + 0.5f, 3.0f, PixelDraw.Alpha(cyanGlow, 0.45f), 1.8f);
                        PixelDraw.AddRadialGlow(tex, 25.0f, eyeY + 0.5f, 3.0f, PixelDraw.Alpha(cyanGlow, 0.45f), 1.8f);
                        PixelArtShapes.DrawSparkle(tex, cbX + 2, prodCy, 1, eyeWhiteCyan, cyanGlow);
                        PixelArtShapes.DrawSparkle(tex, boltTipX, prodCy, 2, Color.white, cyanGlow);
                    }
                }
                else
                {
                    // Radiant golden weapon tip flare
                    Color tipGold = PixelDraw.Hex("#fde047");
                    PixelDraw.AddRadialGlow(tex, boltTipX, prodCy, isAiming ? 5.2f : 3.6f, PixelDraw.Alpha(tipGold, 0.52f), 1.6f);
                    PixelArtShapes.DrawSparkle(tex, boltTipX, prodCy, isAiming ? 3 : 2, Color.white, tipGold);

                    if (tier >= 2)
                    {
                        // Hovering golden-crimson inquisition crown/halo above hat + chest gem glint
                        Color crownGold = PixelDraw.Hex("#fde047");
                        Color crownCrimson = PixelDraw.Hex("#f43f5e");
                        int haloY = Mathf.Min(51, hatY + 11);
                        PixelDraw.AddRadialGlow(tex, 22f, haloY + 0.5f, 7.5f, PixelDraw.Alpha(crownGold, 0.34f), 1.9f);
                        PixelDraw.FillRect(tex, 17, haloY, 10, 1, crownGold);
                        PixelDraw.BlendPx(tex, 16, haloY, PixelDraw.Alpha(crownCrimson, 0.90f));
                        PixelDraw.BlendPx(tex, 27, haloY, PixelDraw.Alpha(crownCrimson, 0.90f));
                        PixelDraw.SetPx(tex, 17, Mathf.Min(53, haloY + 1), crownCrimson);
                        PixelDraw.SetPx(tex, 21, Mathf.Min(53, haloY + 1), crownGold);
                        PixelDraw.SetPx(tex, 22, Mathf.Min(53, haloY + 1), crownGold);
                        PixelDraw.SetPx(tex, 21, Mathf.Min(53, haloY + 2), Color.white);
                        PixelDraw.SetPx(tex, 22, Mathf.Min(53, haloY + 2), crownCrimson);
                        PixelDraw.SetPx(tex, 26, Mathf.Min(53, haloY + 1), crownCrimson);
                        PixelDraw.AddRadialGlow(tex, 21.5f, 26.5f + bob, 3.2f, PixelDraw.Alpha(crownCrimson, 0.48f), 1.7f);
                    }
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, 28f, new Vector2(0.5f, 0.08f));
            SpriteCache[key] = sp;
            return sp;
        }

        private static void DrawInquisitorBoot(
            Texture2D tex,
            int x,
            int y,
            bool isLeft,
            Color voidCol,
            Color darkCol,
            Color midCol,
            Color hiCol,
            Color buckleDark,
            Color buckleMid,
            Color buckleHi)
        {
            // Sculpted leather shaft & flared knee cuff
            PixelArtShapes.FillShadedTrapezoid(tex, y + 1, x, x + 5, y + 7, x - 0.5f, x + 5.5f, darkCol, midCol, hiCol);
            // Heavy armored sole & toe cap
            int toeX = isLeft ? x - 1 : x;
            PixelDraw.FillRect(tex, toeX, y, 7, 2, voidCol);
            PixelDraw.FillRect(tex, toeX + (isLeft ? 1 : 2), y + 1, 4, 1, darkCol);
            // Turned-down top cuff & metallic knee buckle
            PixelDraw.FillRect(tex, x - 1, y + 5, 7, 2, darkCol);
            PixelDraw.FillRect(tex, x, y + 6, 5, 1, hiCol);
            PixelDraw.FillRect(tex, x + 2, y + 5, 2, 2, buckleMid);
            PixelDraw.SetPx(tex, x + 2, y + 6, buckleHi);
            PixelDraw.SetPx(tex, x + 3, y + 5, buckleDark);
        }
    }
}
