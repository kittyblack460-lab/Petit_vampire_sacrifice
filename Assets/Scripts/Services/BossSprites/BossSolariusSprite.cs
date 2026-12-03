using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Boss 3: Seigneur Solarius - Sovereign of the Crimson Sun.
    /// 64x64 gothic sun-king inquisitor with billowing crimson-and-gold royal cape,
    /// flared sunburst collar, golden cuirass, spiked 7-ray Sun Crown, and caged-sun Radiant Staff.
    /// </summary>
    internal static class BossSolariusSprite
    {
        private static readonly Color CapeAbyss = PixelDraw.Hex("#350412");
        private static readonly Color CapeDeep = PixelDraw.Hex("#4c0519");
        private static readonly Color CapeMid = PixelDraw.Hex("#9f1239");
        private static readonly Color CapeBright = PixelDraw.Hex("#dc2626");
        private static readonly Color CapeHi = PixelDraw.Hex("#f43f5e");

        private static readonly Color GoldShade = PixelDraw.Hex("#78350f");
        private static readonly Color GoldDark = PixelDraw.Hex("#92400e");
        private static readonly Color GoldMid = PixelDraw.Hex("#d97706");
        private static readonly Color GoldBright = PixelDraw.Hex("#f59e0b");
        private static readonly Color GoldHi = PixelDraw.Hex("#fde047");
        private static readonly Color GoldWhite = PixelDraw.Hex("#fef9c3");

        private static readonly Color TunicDeep = PixelDraw.Hex("#160b21");
        private static readonly Color TunicMid = PixelDraw.Hex("#2b1433");
        private static readonly Color TunicHi = PixelDraw.Hex("#4a1d44");

        private static readonly Color SkinDark = PixelDraw.Hex("#b87c66");
        private static readonly Color SkinMid = PixelDraw.Hex("#eabca0");
        private static readonly Color SkinHi = PixelDraw.Hex("#fde0cc");

        private static readonly Color BeardDark = PixelDraw.Hex("#64748b");
        private static readonly Color BeardMid = PixelDraw.Hex("#cbd5e1");
        private static readonly Color BeardHi = PixelDraw.Hex("#f8fafc");

        private static readonly Color SolarCore = PixelDraw.Hex("#fffbeb");
        private static readonly Color SolarFlame = PixelDraw.Hex("#fb923c");

        private static readonly int[] BobWalk = { 0, 1, 0, -1 };
        private static readonly int[] SpreadWalk = { 0, 1, 2, 1 };
        private static readonly int[] SwayWalk = { -2, 0, 2, 0 };
        private static readonly int[] LeftFeetWalk = { 7, 8, 7, 6 };
        private static readonly int[] RightFeetWalk = { 7, 6, 7, 8 };

        private static readonly int[] BobAtk = { -1, 1, 2, 0 };
        private static readonly int[] SpreadAtk = { 5, 8, 10, 6 };
        private static readonly int[] SwayAtk = { -1, 0, 0, 1 };

        internal static void Draw(Texture2D tex, int f, bool attacking)
        {
            int frame = BossSpriteShared.Wrap4(f);
            const int cx = 32;

            int bob = attacking ? BobAtk[frame] : BobWalk[frame];
            int capeSpread = attacking ? SpreadAtk[frame] : SpreadWalk[frame];
            int capeSway = attacking ? SwayAtk[frame] : SwayWalk[frame];
            int lFootY = attacking ? (frame == 2 ? 8 : 7) : LeftFeetWalk[frame];
            int rFootY = attacking ? (frame == 1 ? 8 : 7) : RightFeetWalk[frame];

            // 1. Soft ground shadow + faint solar reflection during attack
            BossSpriteShared.DrawGroundShadow(tex, cx, 3.5f, attacking ? 20.5f : 16.5f, 3.2f, 0.48f);
            if (attacking)
                PixelDraw.AddRadialGlow(tex, cx, 4.2f, 14f, PixelDraw.Alpha(GoldBright, frame == 2 ? 0.34f : 0.20f), 2.0f);

            // 2. Vast sweeping royal crimson-and-gold solar cape & flared sunburst collar
            DrawRoyalCape(tex, cx, bob, capeSpread, capeSway, frame, attacking);
            DrawSolarCollar(tex, cx, bob, attacking, frame);

            // 3. Armored royal boots, liturgical tunic, golden cuirass & chest sun emblem
            DrawRoyalBoots(tex, cx, lFootY, rFootY, bob);
            DrawTorsoAndCuirass(tex, cx, bob, frame, attacking);

            // 4. Left arm (regal stance -> weaving solar fire in attack)
            DrawLeftArm(tex, cx, bob, frame, attacking, out int leftHandX, out int leftHandY);

            // 5. Aristocratic visage, sculpted silver-white beard & spiked 7-ray Sun Crown
            DrawHeadAndCrown(tex, cx, bob, frame, attacking, out int crownY);

            // 6. Right arm & towering ornate Radiant Solar Staff (caged sun finial)
            DrawRightArmAndStaff(tex, cx, bob, frame, attacking, out float staffOrbX, out float staffOrbY);

            // 7. Crisp dark-gothic outline (skipping ground shadow below y=6)
            PixelDraw.AddPixelOutline(tex, BossSpriteShared.OutlineCol, 6);

            // 8. Post-outline luminous solar VFX (corona, arcs, supernova burst, embers)
            DrawPostOutlineSolarVfx(tex, cx, crownY, staffOrbX, staffOrbY, leftHandX, leftHandY, frame, attacking);
        }

        private static void DrawRoyalCape(Texture2D tex, int cx, int bob, int spread, int sway, int frame, bool attacking)
        {
            int yBot = 9 + bob;
            int yTop = 38 + bob;
            float botL = Mathf.Clamp(cx - 17 - spread + sway, 4f, 20f);
            float botR = Mathf.Clamp(cx + 17 + spread + sway, 44f, 60f);
            float topL = cx - 11f;
            float topR = cx + 11f;

            // Main velvet body
            PixelArtShapes.FillTrapezoid(tex, yBot, botL, botR, yTop, topL, topR, CapeDeep);
            PixelArtShapes.FillTrapezoid(tex, yBot + 2, botL + 2f, botR - 2f, yTop - 1, topL + 1f, topR - 1f, CapeMid);

            // Wing-like upper solar flare when attacking
            if (attacking)
            {
                float flareOutL = Mathf.Max(4f, botL - 2f);
                float flareOutR = Mathf.Min(60f, botR + 2f);
                int flareY = 28 + bob + (frame == 2 ? 4 : 2);
                PixelArtShapes.FillTriangle(tex, topL, yTop - 1, flareOutL, flareY, botL + 2f, yBot + 6, CapeDeep);
                PixelArtShapes.FillTriangle(tex, topL + 1f, yTop - 2, flareOutL + 2f, flareY - 1, botL + 4f, yBot + 7, CapeBright);
                PixelArtShapes.FillTriangle(tex, topR, yTop - 1, flareOutR, flareY, botR - 2f, yBot + 6, CapeDeep);
                PixelArtShapes.FillTriangle(tex, topR - 1f, yTop - 2, flareOutR - 2f, flareY - 1, botR - 4f, yBot + 7, CapeBright);
                PixelArtShapes.DrawTaperedLine(tex, topL, yTop - 1, flareOutL, flareY, 1.0f, 0.7f, GoldBright);
                PixelArtShapes.DrawTaperedLine(tex, topR, yTop - 1, flareOutR, flareY, 1.0f, 0.7f, GoldBright);
            }

            // Sculpted sunlit scarlet pleats and deep draped velvet folds
            int foldShift = frame == 1 ? 1 : (frame == 3 ? -1 : 0);
            PixelArtShapes.FillTrapezoid(tex, yBot + 3, botL + 5f, botL + 10f, yTop - 3, topL + 2f, topL + 5f, CapeBright);
            PixelArtShapes.FillTrapezoid(tex, yBot + 3, botR - 10f, botR - 5f, yTop - 3, topR - 5f, topR - 2f, CapeBright);
            PixelArtShapes.DrawDrapedFold(tex, Mathf.RoundToInt(botL + 6) + foldShift, yBot + 3, yTop - 5, CapeAbyss, CapeHi);
            PixelArtShapes.DrawDrapedFold(tex, cx - 10 + foldShift, yBot + 3, yTop - 4, CapeAbyss, CapeBright);
            PixelArtShapes.DrawDrapedFold(tex, cx + 9 + foldShift, yBot + 3, yTop - 4, CapeAbyss, CapeBright);
            PixelArtShapes.DrawDrapedFold(tex, Mathf.RoundToInt(botR - 7) + foldShift, yBot + 3, yTop - 5, CapeAbyss, CapeHi);

            // Bold gilded gold brocade border along hem and outer edges
            PixelArtShapes.FillTrapezoid(tex, yBot, botL, botR, yBot + 2, botL + 0.5f, botR - 0.5f, GoldDark);
            PixelArtShapes.FillTrapezoid(tex, yBot + 1, botL + 1f, botR - 1f, yBot + 2, botL + 1f, botR - 1f, GoldBright);
            int hemEnd = Mathf.RoundToInt(botR) - 2;
            for (int hx = Mathf.RoundToInt(botL) + 2; hx <= hemEnd; hx += 4)
            {
                PixelDraw.SetPx(tex, hx, yBot + 1, GoldHi);
                PixelDraw.SetPx(tex, hx + 2, yBot + 2, CapeAbyss);
            }
            PixelArtShapes.DrawTaperedLine(tex, botL + 0.5f, yBot + 1, topL, yTop - 1, 1.1f, 0.9f, GoldMid);
            PixelArtShapes.DrawTaperedLine(tex, botR - 0.5f, yBot + 1, topR, yTop - 1, 1.1f, 0.9f, GoldMid);
            PixelArtShapes.DrawTaperedLine(tex, botL + 1.2f, yBot + 2, topL + 1f, yTop - 1, 0.55f, 0.5f, GoldHi);
            PixelArtShapes.DrawTaperedLine(tex, botR - 1.2f, yBot + 2, topR - 1f, yTop - 1, 0.55f, 0.5f, GoldHi);
        }

        private static void DrawSolarCollar(Texture2D tex, int cx, int bob, bool attacking, int frame)
        {
            int yBot = 35 + bob;
            int yTop = 46 + bob;
            float spread = attacking ? 14f : 12f;

            PixelArtShapes.FillTrapezoid(tex, yBot, cx - 9f, cx + 9f, yTop, cx - spread, cx + spread, CapeAbyss);
            PixelArtShapes.FillTrapezoid(tex, yBot + 1, cx - 8f, cx + 8f, yTop - 1, cx - spread + 1.5f, cx + spread - 1.5f, CapeMid);
            PixelArtShapes.FillTrapezoid(tex, yBot + 2, cx - 7f, cx + 7f, yTop - 2, cx - spread + 3f, cx + spread - 3f, CapeBright);

            for (int dir = -1; dir <= 1; dir += 2)
            {
                PixelArtShapes.DrawTaperedLine(tex, cx + dir * 5f, yBot + 1, cx + dir * (spread - 1f), yTop, 0.6f, 0.5f, GoldBright);
                PixelArtShapes.DrawTaperedLine(tex, cx + dir * 8f, yBot + 2, cx + dir * spread, yTop - 4, 0.55f, 0.45f, GoldMid);
            }

            int lx = Mathf.RoundToInt(cx - spread);
            int rx = Mathf.RoundToInt(cx + spread);
            PixelDraw.DrawLine(tex, lx, yTop, rx, yTop, GoldBright, 1);
            Color rimHi = (attacking || frame == 1) ? GoldWhite : GoldHi;
            for (int rxPos = lx; rxPos <= rx; rxPos += 3)
                PixelDraw.SetPx(tex, rxPos, yTop + 1, rimHi);
        }

        private static void DrawRoyalBoots(Texture2D tex, int cx, int lFootY, int rFootY, int bob)
        {
            for (int s = 0; s < 2; s++)
            {
                int dir = s == 0 ? -1 : 1;
                int fy = s == 0 ? lFootY : rFootY;
                float xIn = cx + dir * 3f;
                float xOut = cx + dir * 9f;
                PixelArtShapes.FillShadedTrapezoid(tex, fy, Mathf.Min(xIn, xOut), Mathf.Max(xIn, xOut), 16 + bob,
                    Mathf.Min(cx + dir * 4f, cx + dir * 8f), Mathf.Max(cx + dir * 4f, cx + dir * 8f), TunicDeep, TunicMid, TunicHi);
                int bx = s == 0 ? cx - 9 : cx + 3;
                PixelDraw.FillRect(tex, bx, fy, 6, 2, TunicDeep);
                PixelDraw.FillRect(tex, bx + 1, fy + 5, 4, 2, GoldMid);
                PixelDraw.SetPx(tex, bx + 2, fy + 6, GoldHi);
                PixelDraw.SetPx(tex, s == 0 ? cx - 8 : cx + 7, fy + 1, GoldDark);
            }
        }

        private static void DrawTorsoAndCuirass(Texture2D tex, int cx, int bob, int frame, bool attacking)
        {
            // Lower liturgical tunic & swaying crimson-gold stole
            PixelArtShapes.FillShadedTrapezoid(tex, 11 + bob, cx - 9f, cx + 9f, 23 + bob, cx - 7f, cx + 7f, TunicDeep, TunicMid, TunicHi);
            int stoleSway = attacking ? 0 : (frame == 1 ? 1 : (frame == 3 ? -1 : 0));
            PixelArtShapes.FillTrapezoid(tex, 10 + bob, cx - 2.5f + stoleSway, cx + 2.5f + stoleSway, 23 + bob, cx - 2f, cx + 2f, CapeMid);
            PixelDraw.FillRect(tex, cx - 2 + stoleSway, 10 + bob, 5, 2, GoldBright);
            PixelDraw.SetPx(tex, cx + stoleSway, 11 + bob, GoldHi);
            PixelDraw.DrawLine(tex, cx - 2, 22 + bob, cx - 2 + stoleSway, 11 + bob, GoldMid);
            PixelDraw.DrawLine(tex, cx + 2, 22 + bob, cx + 2 + stoleSway, 11 + bob, GoldMid);

            // Upper armored cuirass & gilded breastplate overlay
            PixelArtShapes.FillShadedTrapezoid(tex, 23 + bob, cx - 7.5f, cx + 7.5f, 38 + bob, cx - 10.5f, cx + 10.5f, TunicDeep, TunicMid, TunicHi);
            PixelArtShapes.FillShadedTrapezoid(tex, 26 + bob, cx - 6f, cx + 6f, 37 + bob, cx - 8.5f, cx + 8.5f, GoldShade, GoldMid, GoldBright);
            PixelDraw.FillRect(tex, cx - 5, 28 + bob, 10, 7, CapeDeep);

            // Blazing sun emblem embossed on chest
            float sunY = 31.5f + bob;
            PixelDraw.FillCircle(tex, cx, sunY, 3.6f, GoldBright);
            PixelDraw.FillCircle(tex, cx, sunY, 2.2f, GoldHi);
            PixelDraw.FillCircle(tex, cx, sunY, 1.1f, attacking && frame == 2 ? Color.white : SolarCore);
            int syi = 31 + bob;
            PixelDraw.SetPx(tex, cx, syi + 5, GoldHi);
            PixelDraw.SetPx(tex, cx, syi - 4, GoldHi);
            PixelDraw.SetPx(tex, cx - 4, syi, GoldHi);
            PixelDraw.SetPx(tex, cx + 4, syi, GoldHi);
            for (int dx = -3; dx <= 3; dx += 6)
            {
                PixelDraw.SetPx(tex, cx + dx, syi + 3, GoldBright);
                PixelDraw.SetPx(tex, cx + dx, syi - 2, GoldBright);
            }

            // Gilded royal sash, clasp chain & layered golden pauldrons
            PixelDraw.FillRect(tex, cx - 8, 22 + bob, 16, 3, GoldDark);
            PixelDraw.FillRect(tex, cx - 7, 23 + bob, 14, 1, GoldBright);
            PixelDraw.FillRect(tex, cx - 2, 22 + bob, 5, 3, GoldHi);
            PixelDraw.SetPx(tex, cx, 23 + bob, CapeBright);
            PixelDraw.DrawLine(tex, cx - 8, 37 + bob, cx, 35 + bob, GoldHi);
            PixelDraw.DrawLine(tex, cx + 8, 37 + bob, cx, 35 + bob, GoldHi);

            for (int dir = -1; dir <= 1; dir += 2)
            {
                PixelArtShapes.FillShadedEllipse(tex, cx + dir * 10.5f, 36.5f + bob, 4.4f, 3.2f, GoldShade, GoldBright, GoldHi);
                PixelDraw.FillRect(tex, dir < 0 ? cx - 13 : cx + 9, 34 + bob, 5, 1, CapeBright);
                PixelDraw.SetPx(tex, cx + dir * 10, 38 + bob, GoldWhite);
            }
        }

        private static void DrawLeftArm(Texture2D tex, int cx, int bob, int frame, bool attacking, out int handX, out int handY)
        {
            int shX = cx - 11;
            int shY = 34 + bob;
            if (!attacking)
            {
                int swing = frame == 1 ? 1 : (frame == 3 ? -1 : 0);
                int elbX = cx - 15;
                int elbY = 27 + bob + swing;
                handX = cx - 17;
                handY = 21 + bob + swing;
                PixelArtShapes.DrawTaperedLine(tex, shX, shY, elbX, elbY, 2.4f, 2.0f, CapeMid);
                PixelArtShapes.DrawTaperedLine(tex, shX - 0.5f, shY + 0.5f, elbX - 0.5f, elbY + 0.5f, 1.1f, 0.9f, CapeHi);
                PixelArtShapes.DrawTaperedLine(tex, elbX, elbY, handX, handY, 2.0f, 1.6f, GoldMid);
                PixelDraw.FillCircle(tex, handX, handY, 1.8f, GoldBright);
                PixelDraw.SetPx(tex, handX - 1, handY + 1, GoldHi);
                return;
            }

            int[] hxOff = { -14, -19, -20, -17 };
            int[] hyOff = { 28, 34, 40, 31 };
            handX = cx + hxOff[frame];
            handY = hyOff[frame] + bob;
            int aElbX = (shX + handX) / 2 - 1;
            int aElbY = (shY + handY) / 2 - 2;
            PixelArtShapes.DrawTaperedLine(tex, shX, shY, aElbX, aElbY, 2.5f, 2.1f, CapeBright);
            PixelArtShapes.DrawTaperedLine(tex, aElbX, aElbY, handX, handY, 2.0f, 1.5f, GoldBright);
            PixelDraw.FillCircle(tex, handX, handY, 2.0f, GoldHi);

            float flameR = frame == 2 ? 3.2f : (frame == 1 ? 2.5f : 1.8f);
            PixelDraw.FillCircle(tex, handX, handY + 2, flameR, SolarFlame);
            PixelDraw.FillCircle(tex, handX, handY + 2, flameR * 0.65f, GoldHi);
            PixelDraw.SetPx(tex, handX, handY + 2, Color.white);
        }

        private static void DrawHeadAndCrown(Texture2D tex, int cx, int bob, int frame, bool attacking, out int crownY)
        {
            int headY = 39 + bob;

            // Sculpted aristocratic visage & silver side-locks
            PixelArtShapes.FillShadedEllipse(tex, cx, headY + 4.0f, 5.2f, 5.5f, SkinDark, SkinMid, SkinHi);
            PixelDraw.FillRect(tex, cx - 4, headY + 6, 8, 1, SkinDark);
            PixelDraw.DrawLine(tex, cx, headY + 3, cx, headY + 5, SkinHi);
            PixelDraw.FillRect(tex, cx - 5, headY + 2, 1, 5, BeardMid);
            PixelDraw.FillRect(tex, cx + 5, headY + 2, 1, 5, BeardDark);

            // Flowing sculpted silver-white beard & swept mustache
            PixelArtShapes.FillTriangle(tex, cx - 5f, headY + 2f, cx + 5f, headY + 2f, cx, headY - 5.5f, BeardDark);
            PixelArtShapes.FillTriangle(tex, cx - 4f, headY + 2f, cx + 4f, headY + 2f, cx, headY - 4.5f, BeardMid);
            PixelArtShapes.FillTriangle(tex, cx - 2.5f, headY + 1.5f, cx + 2f, headY + 1.5f, cx - 0.5f, headY - 3.5f, BeardHi);
            PixelDraw.DrawLine(tex, cx - 4, headY + 1, cx - 1, headY + 2, BeardHi);
            PixelDraw.DrawLine(tex, cx + 1, headY + 2, cx + 4, headY + 1, BeardMid);

            // Blazing solar-gold eyes
            bool eyeFlare = attacking && (frame == 1 || frame == 2);
            BossSpriteShared.DrawGlowingEye(tex, cx - 4, headY + 4, SolarCore, GoldHi, SolarFlame, eyeFlare);
            BossSpriteShared.DrawGlowingEye(tex, cx + 2, headY + 4, SolarCore, GoldHi, SolarFlame, eyeFlare);

            // Magnificent Spiked Gothic Sun Crown (diadem + 7 sculpted pulsing golden rays)
            crownY = headY + 7;
            PixelArtShapes.FillShadedTrapezoid(tex, crownY, cx - 6f, cx + 6f, crownY + 3, cx - 7f, cx + 7f, GoldDark, GoldBright, GoldHi);
            PixelDraw.FillRect(tex, cx - 6, crownY + 1, 13, 1, GoldHi);
            PixelDraw.FillRect(tex, cx - 1, crownY + 1, 3, 2, CapeBright);
            PixelDraw.SetPx(tex, cx, crownY + 2, CapeHi);

            int pulse = (attacking && frame == 2) ? 2 : (frame == 1 || frame == 2 ? 1 : 0);
            Color tipCol = (attacking && frame >= 1) ? Color.white : GoldWhite;
            int topCenter = Mathf.Min(60, crownY + 10 + pulse);
            PixelArtShapes.DrawTaperedLine(tex, cx, crownY + 3, cx, topCenter, 1.3f, 0.45f, GoldBright);
            PixelDraw.DrawLine(tex, cx, crownY + 4, cx, topCenter, tipCol);

            int innerTop = Mathf.Min(59, crownY + 8 + (frame == 2 ? 1 : 0));
            int midTop = Mathf.Min(58, crownY + 7 + (frame == 1 ? 1 : 0));
            int outerTop = Mathf.Min(56, crownY + 5);
            for (int dir = -1; dir <= 1; dir += 2)
            {
                PixelArtShapes.DrawTaperedLine(tex, cx + dir * 2.5f, crownY + 3, cx + dir * 4.5f, innerTop, 1.0f, 0.4f, GoldHi);
                PixelArtShapes.DrawTaperedLine(tex, cx + dir * 4.5f, crownY + 3, cx + dir * 8.5f, midTop, 0.95f, 0.4f, GoldBright);
                PixelDraw.SetPx(tex, cx + dir * 8, midTop, tipCol);
                PixelArtShapes.DrawTaperedLine(tex, cx + dir * 6f, crownY + 2, cx + dir * 11.5f, outerTop, 0.85f, 0.4f, GoldMid);
                PixelDraw.SetPx(tex, cx + dir * 11, outerTop, GoldHi);
            }
        }

        private static void DrawRightArmAndStaff(Texture2D tex, int cx, int bob, int frame, bool attacking, out float orbX, out float orbY)
        {
            int shX = cx + 11;
            int shY = 34 + bob;
            int[] sxAtk = { 49, 52, 53, 51 };
            int[] baseAtk = { 9, 11, 13, 10 };
            int[] topAtk = { 48, 51, 53, 50 };
            int[] gripAtk = { 28, 32, 35, 30 };

            int staffX = attacking ? sxAtk[frame] : 49;
            int staffBaseY = attacking ? baseAtk[frame] : 7;
            int staffTopY = attacking ? topAtk[frame] : (47 + (frame == 1 || frame == 2 ? 1 : 0));
            int gripY = (attacking ? gripAtk[frame] : 25) + bob;

            // Right arm extending to grip staff
            int elbX = (shX + staffX) / 2;
            int elbY = (shY + gripY) / 2 - 2;
            PixelArtShapes.DrawTaperedLine(tex, shX, shY, elbX, elbY, 2.5f, 2.0f, CapeMid);
            PixelArtShapes.DrawTaperedLine(tex, shX, shY + 0.6f, elbX, elbY + 0.6f, 1.0f, 0.8f, CapeHi);
            PixelArtShapes.DrawTaperedLine(tex, elbX, elbY, staffX - 1, gripY, 2.0f, 1.5f, GoldMid);

            // Towering ornate shaft & grip rings
            int shaftTop = staffTopY - 6;
            PixelDraw.FillRect(tex, staffX - 1, staffBaseY, 3, shaftTop - staffBaseY, GoldShade);
            PixelDraw.FillRect(tex, staffX, staffBaseY, 2, shaftTop - staffBaseY, GoldMid);
            PixelDraw.FillRect(tex, staffX, staffBaseY + 2, 1, shaftTop - staffBaseY - 3, GoldHi);
            PixelArtShapes.FillTriangle(tex, staffX - 1f, staffBaseY, staffX + 2f, staffBaseY, staffX + 0.5f, Mathf.Max(6f, staffBaseY - 2f), GoldDark);
            PixelDraw.FillRect(tex, staffX - 2, gripY - 3, 5, 2, GoldBright);
            PixelDraw.FillRect(tex, staffX - 2, gripY + 3, 5, 2, GoldBright);
            PixelDraw.FillRect(tex, staffX - 2, shaftTop - 1, 5, 2, GoldHi);
            PixelDraw.FillCircle(tex, staffX, gripY, 2.1f, GoldBright);
            PixelDraw.SetPx(tex, staffX - 1, gripY + 1, GoldWhite);

            // Miniature Caged Sun finial (crescent cradle + astrolabe ring + incandescent solar orb)
            orbX = staffX + 0.5f;
            orbY = staffTopY;
            float cageR = attacking && frame == 2 ? 5.6f : 5.0f;
            PixelArtShapes.DrawArc(tex, orbX, orbY - 0.5f, cageR + 1.2f, cageR + 0.8f, 200f, 340f, GoldBright, 1.2f, false);
            PixelArtShapes.DrawRing(tex, orbX, orbY, cageR, 1.2f, GoldMid, false);
            PixelArtShapes.DrawRing(tex, orbX, orbY, cageR - 0.4f, 0.6f, GoldHi, false);

            int ox = Mathf.RoundToInt(orbX);
            int oy = Mathf.RoundToInt(orbY);
            PixelDraw.DrawLine(tex, ox, Mathf.RoundToInt(orbY + cageR), ox, Mathf.Min(60, Mathf.RoundToInt(orbY + cageR + 2.5f)), GoldHi);
            PixelDraw.DrawLine(tex, Mathf.RoundToInt(orbX - cageR), oy, Mathf.RoundToInt(orbX - cageR - 2), oy, GoldHi);
            PixelDraw.DrawLine(tex, Mathf.RoundToInt(orbX + cageR), oy, Mathf.Min(60, Mathf.RoundToInt(orbX + cageR + 2)), oy, GoldHi);

            float orbR = attacking
                ? (frame == 2 ? 3.8f : (frame == 1 ? 3.2f : 2.7f))
                : (frame == 1 || frame == 2 ? 2.7f : 2.3f);
            PixelDraw.FillCircle(tex, orbX, orbY, orbR, SolarFlame);
            PixelDraw.FillCircle(tex, orbX, orbY, orbR * 0.78f, GoldHi);
            PixelDraw.FillCircle(tex, orbX, orbY, orbR * 0.48f, Color.white);
        }

        private static void DrawPostOutlineSolarVfx(
            Texture2D tex, int cx, int crownY, float orbX, float orbY, int leftHandX, int leftHandY, int frame, bool attacking)
        {
            float coronaR = attacking ? (frame == 2 ? 13.5f : 10.5f) : (frame == 1 || frame == 2 ? 8.5f : 7.0f);
            float coronaA = attacking ? (frame == 2 ? 0.78f : 0.56f) : 0.42f;
            PixelDraw.AddRadialGlow(tex, orbX, orbY, coronaR, PixelDraw.Alpha(GoldHi, coronaA), 1.6f);
            PixelDraw.AddRadialGlow(tex, orbX, orbY, coronaR * 0.55f, PixelDraw.Alpha(SolarCore, coronaA * 0.85f), 1.4f);
            PixelDraw.AddRadialGlow(tex, cx, crownY + 5f, attacking ? 10.5f : 7.5f,
                PixelDraw.Alpha(GoldBright, attacking ? 0.42f : (frame == 2 ? 0.30f : 0.20f)), 2.0f);

            int ox = Mathf.RoundToInt(orbX);
            int oy = Mathf.RoundToInt(orbY);
            if (!attacking)
            {
                if (frame == 1 || frame == 2)
                    PixelArtShapes.DrawSparkle(tex, ox, oy, frame == 2 ? 4 : 3, Color.white, GoldHi);
                if (frame == 0 || frame == 2)
                    PixelArtShapes.DrawSparkle(tex, cx, Mathf.Min(60, crownY + 10), 2, Color.white, GoldBright);
                return;
            }

            PixelDraw.AddRadialGlow(tex, leftHandX, leftHandY + 2f, frame == 2 ? 9.5f : 6.5f, PixelDraw.Alpha(SolarFlame, 0.62f), 1.7f);
            if (frame == 0)
            {
                PixelArtShapes.DrawRing(tex, orbX, orbY, 7.5f, 0.9f, PixelDraw.Alpha(GoldHi, 0.72f), true);
                PixelArtShapes.DrawRing(tex, leftHandX, leftHandY + 2f, 4.5f, 0.8f, PixelDraw.Alpha(SolarFlame, 0.65f), true);
                PixelArtShapes.DrawSparkle(tex, ox, oy, 3, Color.white, GoldHi);
            }
            else if (frame == 1)
            {
                PixelArtShapes.DrawArc(tex, orbX, orbY, 8.5f, 8.5f, 35f, 210f, PixelDraw.Alpha(GoldHi, 0.85f), 1.1f, true);
                PixelArtShapes.DrawArc(tex, orbX, orbY, 7.0f, 7.0f, 220f, 360f, PixelDraw.Alpha(SolarFlame, 0.78f), 1.0f, true);
                PixelArtShapes.DrawArc(tex, leftHandX, leftHandY + 2f, 6.2f, 6.2f, 80f, 260f, PixelDraw.Alpha(GoldHi, 0.82f), 1.0f, true);
                PixelArtShapes.DrawSparkle(tex, ox, oy, 5, Color.white, GoldHi);
                PixelArtShapes.DrawSparkle(tex, leftHandX, leftHandY + 2, 3, Color.white, SolarFlame);
            }
            else if (frame == 2)
            {
                PixelArtShapes.DrawRing(tex, orbX, orbY, 9.2f, 1.2f, PixelDraw.Alpha(GoldHi, 0.82f), true);
                PixelArtShapes.DrawRing(tex, orbX, orbY, 6.2f, 1.0f, PixelDraw.Alpha(Color.white, 0.72f), true);
                PixelArtShapes.DrawSparkle(tex, ox, oy, 7, Color.white, GoldHi);
                PixelArtShapes.DrawSparkle(tex, leftHandX, leftHandY + 2, 5, Color.white, SolarFlame);
                PixelArtShapes.DrawSparkle(tex, cx, Mathf.Min(60, crownY + 11), 4, Color.white, GoldHi);
                PixelArtShapes.DrawArc(tex, cx, 36f, 19f, 12f, 15f, 165f, PixelDraw.Alpha(GoldHi, 0.45f), 0.9f, true);
            }
            else
            {
                PixelArtShapes.DrawRing(tex, orbX, orbY, 8.2f, 0.8f, PixelDraw.Alpha(SolarFlame, 0.50f), true);
                PixelArtShapes.DrawSparkle(tex, ox, oy, 3, GoldWhite, GoldBright);
                int[] ex = { 10, 17, 25, 43, 55, 48 };
                int[] ey = { 24, 16, 49, 20, 34, 14 };
                for (int i = 0; i < ex.Length; i++)
                {
                    Color ec = (i & 1) == 0 ? GoldHi : SolarFlame;
                    PixelDraw.AddRadialGlow(tex, ex[i], ey[i], 2.8f, PixelDraw.Alpha(ec, 0.55f), 1.8f);
                    PixelDraw.SetPx(tex, ex[i], ey[i], Color.white);
                }
            }
        }
    }
}
