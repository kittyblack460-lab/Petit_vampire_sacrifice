using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Boss 0 - Chasseur-Chef Valen (Grand Inquisitor of Silver and Cyan).
    /// 64x64 procedural gothic pixel-art renderer with 4-frame walk and 4-frame dual-crossbow attack.
    /// </summary>
    internal static class BossValenSprite
    {
        private static readonly Color CoatDeep = PixelDraw.Hex("#1d2236");
        private static readonly Color CoatDark = PixelDraw.Hex("#374463");
        private static readonly Color CoatMid = PixelDraw.Hex("#667999");
        private static readonly Color CoatSilver = PixelDraw.Hex("#b8c7dc");
        private static readonly Color CoatHi = PixelDraw.Hex("#eaf2fb");

        private static readonly Color LeatherDeep = PixelDraw.Hex("#120d1a");
        private static readonly Color LeatherDark = PixelDraw.Hex("#241b30");
        private static readonly Color LeatherMid = PixelDraw.Hex("#3d314d");
        private static readonly Color LeatherHi = PixelDraw.Hex("#5c4d6e");

        private static readonly Color CrimsonDeep = PixelDraw.Hex("#4c0a21");
        private static readonly Color CrimsonDark = PixelDraw.Hex("#881337");
        private static readonly Color CrimsonMid = PixelDraw.Hex("#be123c");
        private static readonly Color CrimsonHi = PixelDraw.Hex("#f43f5e");

        private static readonly Color CyanDeep = PixelDraw.Hex("#0369a1");
        private static readonly Color CyanMid = PixelDraw.Hex("#0ea5e9");
        private static readonly Color CyanGlow = PixelDraw.Hex("#38bdf8");
        private static readonly Color CyanBright = PixelDraw.Hex("#bae6fd");

        private static readonly Color FaceDeep = PixelDraw.Hex("#1a1324");
        private static readonly Color FaceShadow = PixelDraw.Hex("#3c2d3a");
        private static readonly Color FaceMid = PixelDraw.Hex("#5e4954");

        private static readonly int[] WalkBob = { 0, 1, 0, -1 };
        private static readonly int[] WalkSway = { -2, 0, 2, 1 };
        private static readonly int[] WalkScarf = { -2, 1, 3, 0 };
        private static readonly int[] LStepY = { 7, 9, 7, 7 };
        private static readonly int[] RStepY = { 7, 7, 7, 9 };
        private static readonly int[] StrideX = { 0, 1, 0, -1 };
        private static readonly int[] AtkBob = { -2, -1, 0, -1 };
        private static readonly int[] AtkSway = { -1, 1, 3, 2 };
        private static readonly int[] AtkScarf = { -1, 2, 4, 3 };

        internal static void Draw(Texture2D tex, int f, bool attacking)
        {
            int frame = BossSpriteShared.Wrap4(f);
            int bob = attacking ? AtkBob[frame] : WalkBob[frame];
            int coatSway = attacking ? AtkSway[frame] : WalkSway[frame];
            int scarfWave = attacking ? AtkScarf[frame] : WalkScarf[frame];
            int lFootY = attacking ? 7 : LStepY[frame];
            int rFootY = attacking ? 7 : RStepY[frame];
            int lFootX = attacking ? 18 : 22 + StrideX[frame];
            int rFootX = attacking ? 40 : 36 - StrideX[frame];

            // 1. Soft ground shadow (below outline threshold y=6)
            BossSpriteShared.DrawGroundShadow(tex, 32f, 4.2f, attacking ? 18.5f : 15.5f, 3.0f, 0.48f);

            // 2. Trailing crimson inquisitor neck-scarf ribbon billowing behind shoulder
            DrawBackScarfTail(tex, bob, scarfWave, attacking);

            // 3. Inner crimson coat lining behind split tails
            int flare = attacking ? 5 : 2;
            PixelArtShapes.FillTrapezoid(tex, 10 + bob, 14 - flare + coatSway, 50 + flare + coatSway, 25 + bob, 22, 42, CrimsonDeep);
            PixelArtShapes.FillTrapezoid(tex, 11 + bob, 16 - flare + coatSway, 48 + flare + coatSway, 24 + bob, 23, 41, CrimsonDark);

            // 4. High-cuffed leather boots with silver shin guards
            DrawBoot(tex, lFootX, lFootY, true);
            DrawBoot(tex, rFootX, rFootY, false);

            // 5. Monumental split silver-steel armored trenchcoat tails
            DrawCoatTails(tex, bob, coatSway, flare, attacking);

            // 6. Layered silver breastplate, belt, and inquisitor collar
            DrawTorsoAndArmor(tex, bob, frame, attacking);

            // 7. Broad beveled silver shoulder pauldrons with cyan runes
            DrawPauldrons(tex, bob, attacking);

            // 8. Billowing crimson neck-scarf wrap across collar
            DrawFrontScarf(tex, bob, scarfWave);

            // 9. Shadowed face under wide-brim hat & blazing cyan hunter eyes
            DrawHeadAndHat(tex, bob, frame, attacking);

            // 10. Dual massive ornate silver heavy crossbows (left & right arms)
            DrawDualCrossbows(tex, bob, frame, attacking, out Vector2 lTip, out Vector2 rTip);

            // 11. Crisp gothic pixel outline (minY = 6 preserves soft ground shadow)
            PixelDraw.AddPixelOutline(tex, BossSpriteShared.OutlineCol, 6);

            // 12. Post-outline cyan arcane glows, charge rings, and muzzle sparkles
            DrawPostOutlineVfx(tex, bob, frame, attacking, lTip, rTip);
        }

        private static void DrawBackScarfTail(Texture2D tex, int bob, int scarfWave, bool attacking)
        {
            int sy = 36 + bob;
            int tipX = Mathf.Clamp(49 + scarfWave + (attacking ? 4 : 0), 42, 60);
            int tipY = 26 + bob + (scarfWave / 2);

            PixelArtShapes.DrawTaperedLine(tex, 38f, sy, tipX - 2f, tipY + 3f, 3.0f, 1.8f, CrimsonDeep);
            PixelArtShapes.DrawTaperedLine(tex, 39f, sy + 1f, tipX, tipY + 2f, 2.3f, 1.1f, CrimsonMid);
            PixelArtShapes.DrawTaperedLine(tex, 40f, sy + 1.5f, tipX - 1f, tipY + 3f, 1.2f, 0.5f, CrimsonHi);
            PixelArtShapes.FillTriangle(tex, tipX - 2f, tipY + 2f, tipX + 2f, tipY, tipX - 3f, tipY - 2f, CrimsonDark);
            PixelDraw.SetPx(tex, tipX, tipY + 1, CrimsonHi);
        }

        private static void DrawBoot(Texture2D tex, int x, int footY, bool isLeft)
        {
            int topY = footY + 13;
            int dir = isLeft ? -1 : 1;

            PixelArtShapes.FillShadedTrapezoid(
                tex, footY + 2, x - 2, x + 4, topY, x - 2 + (isLeft ? 0 : -1), x + 4 + (isLeft ? 1 : 0),
                LeatherDeep, LeatherDark, LeatherMid);

            PixelDraw.FillRect(tex, x - 2 + (isLeft ? -1 : 0), footY, 7, 3, LeatherDeep);
            PixelDraw.FillRect(tex, x - 1 + (isLeft ? -1 : 0), footY + 1, 5, 2, LeatherDark);
            PixelDraw.SetPx(tex, x + (isLeft ? -1 : 4), footY + 2, LeatherHi);

            // Silver knee cuff and vertical shin guard plate
            PixelArtShapes.FillShadedTrapezoid(tex, footY + 4, x, x + 3, topY - 2, x - 1, x + 3, CoatDark, CoatSilver, CoatHi);
            PixelDraw.FillRect(tex, x - 2, topY - 2, 7, 2, CoatDark);
            PixelDraw.FillRect(tex, x - 1, topY - 1, 5, 1, CoatSilver);
            PixelDraw.SetPx(tex, x + 1 + dir, footY + 7, CoatHi);
            PixelDraw.SetPx(tex, x + 1, footY + 10, CyanGlow);
        }

        private static void DrawCoatTails(Texture2D tex, int bob, int sway, int flare, bool attacking)
        {
            int botY = 10 + bob;
            int midY = 18 + bob;
            int waistY = 25 + bob;

            float lBotOuter = 13 - flare + sway;
            float lBotInner = 27 + (sway * 0.5f);
            PixelArtShapes.FillShadedTrapezoid(tex, botY, lBotOuter, lBotInner, waistY, 21, 30, CoatDeep, CoatMid, CoatSilver);
            PixelArtShapes.DrawDrapedFold(tex, (int)(lBotOuter + 4), botY + 2, midY + 4, CoatDeep, CoatSilver);
            PixelArtShapes.DrawDrapedFold(tex, (int)(lBotOuter + 9), botY + 1, waistY - 2, CoatDark, CoatHi);

            float rBotInner = 37 + (sway * 0.5f);
            float rBotOuter = 51 + flare + sway;
            PixelArtShapes.FillShadedTrapezoid(tex, botY, rBotInner, rBotOuter, waistY, 34, 43, CoatDeep, CoatDark, CoatMid);
            PixelArtShapes.DrawDrapedFold(tex, (int)(rBotInner + 3), botY + 1, waistY - 2, CoatDeep, CoatSilver);
            PixelArtShapes.DrawDrapedFold(tex, (int)(rBotOuter - 6), botY + 2, midY + 4, CoatDeep, CoatMid);

            // Armored silver hem trim & crimson inner edge along split
            PixelDraw.DrawLine(tex, (int)lBotOuter, botY, (int)lBotInner, botY, CoatHi);
            PixelDraw.DrawLine(tex, (int)lBotOuter + 1, botY + 1, (int)lBotInner, botY + 1, CoatSilver);
            PixelDraw.DrawLine(tex, (int)rBotInner, botY, (int)rBotOuter, botY, CoatSilver);
            PixelDraw.DrawLine(tex, (int)rBotInner, botY + 1, (int)rBotOuter - 1, botY + 1, CoatHi);
            PixelDraw.DrawLine(tex, (int)lBotInner, botY + 1, 30, waistY - 1, CrimsonMid);
            PixelDraw.DrawLine(tex, (int)rBotInner, botY + 1, 34, waistY - 1, CrimsonDark);

            // Cyan inquisitor rune pips along hem
            Color runeCol = attacking ? CyanBright : CyanGlow;
            PixelDraw.SetPx(tex, (int)lBotOuter + 3, botY + 2, runeCol);
            PixelDraw.SetPx(tex, (int)lBotOuter + 7, botY + 2, runeCol);
            PixelDraw.SetPx(tex, (int)rBotOuter - 3, botY + 2, runeCol);
            PixelDraw.SetPx(tex, (int)rBotOuter - 7, botY + 2, runeCol);
        }

        private static void DrawTorsoAndArmor(Texture2D tex, int bob, int frame, bool attacking)
        {
            int waistY = 24 + bob;
            int chestTop = 37 + bob;

            PixelArtShapes.FillShadedTrapezoid(tex, waistY, 22, 42, chestTop, 18, 46, CoatDeep, CoatMid, CoatSilver);
            PixelArtShapes.FillShadedTrapezoid(tex, waistY + 3, 24, 40, chestTop - 1, 21, 43, CoatDark, CoatSilver, CoatHi);

            // Layered steel sternum ridge & rib plates
            PixelDraw.FillRect(tex, 31, waistY + 4, 2, 9, CoatHi);
            PixelDraw.DrawLine(tex, 24, waistY + 6, 40, waistY + 6, CoatDark);
            PixelDraw.DrawLine(tex, 23, waistY + 9, 41, waistY + 9, CoatDark);
            PixelDraw.DrawLine(tex, 25, waistY + 7, 39, waistY + 7, CoatHi);
            PixelDraw.DrawLine(tex, 24, waistY + 10, 40, waistY + 10, CoatHi);

            // Engraved glowing cyan inquisitor cross on chestplate
            bool surge = attacking && (frame == 1 || frame == 2);
            Color crossCore = surge ? Color.white : CyanBright;
            Color crossMid = surge ? CyanBright : CyanGlow;
            PixelDraw.FillRect(tex, 31, waistY + 6, 2, 6, crossMid);
            PixelDraw.FillRect(tex, 29, waistY + 9, 6, 2, crossMid);
            PixelDraw.SetPx(tex, 31, waistY + 10, crossCore);
            PixelDraw.SetPx(tex, 32, waistY + 9, crossCore);

            // Heavy leather belt, twin bolt pouches & cyan-silver cross buckle
            PixelDraw.FillRect(tex, 21, waistY, 22, 3, LeatherDeep);
            PixelDraw.FillRect(tex, 22, waistY + 1, 20, 1, LeatherMid);
            PixelDraw.FillRect(tex, 22, waistY - 1, 4, 4, LeatherDark);
            PixelDraw.FillRect(tex, 23, waistY + 1, 2, 1, CoatSilver);
            PixelDraw.FillRect(tex, 38, waistY - 1, 4, 4, LeatherDark);
            PixelDraw.FillRect(tex, 39, waistY + 1, 2, 1, CoatSilver);

            PixelDraw.FillRect(tex, 29, waistY - 1, 6, 5, CoatDark);
            PixelDraw.FillRect(tex, 30, waistY, 4, 3, CoatHi);
            PixelDraw.FillRect(tex, 31, waistY, 2, 3, CyanGlow);
            PixelDraw.FillRect(tex, 30, waistY + 1, 4, 1, surge ? Color.white : CyanBright);
        }

        private static void DrawPauldrons(Texture2D tex, int bob, bool attacking)
        {
            int py = 35 + bob;
            Color rune = attacking ? CyanBright : CyanGlow;

            PixelArtShapes.FillShadedEllipse(tex, 18.5f, py + 1.5f, 5.5f, 3.8f, CoatDeep, CoatSilver, CoatHi);
            PixelArtShapes.FillShadedTrapezoid(tex, py - 2, 14, 22, py + 1, 15, 22, CoatDeep, CoatMid, CoatSilver);
            PixelDraw.DrawLine(tex, 14, py - 1, 22, py - 1, CoatHi);
            PixelDraw.SetPx(tex, 17, py + 2, rune);
            PixelDraw.SetPx(tex, 19, py + 1, rune);

            PixelArtShapes.FillShadedEllipse(tex, 45.5f, py + 1.5f, 5.5f, 3.8f, CoatDeep, CoatMid, CoatSilver);
            PixelArtShapes.FillShadedTrapezoid(tex, py - 2, 42, 50, py + 1, 42, 49, CoatDeep, CoatDark, CoatMid);
            PixelDraw.DrawLine(tex, 42, py - 1, 50, py - 1, CoatSilver);
            PixelDraw.SetPx(tex, 47, py + 2, rune);
            PixelDraw.SetPx(tex, 45, py + 1, rune);

            PixelDraw.FillRect(tex, 21, py - 1, 22, 2, CrimsonDark);
            PixelDraw.FillRect(tex, 22, py, 20, 1, CrimsonMid);
        }

        private static void DrawFrontScarf(Texture2D tex, int bob, int scarfWave)
        {
            int sy = 36 + bob;
            PixelArtShapes.FillShadedTrapezoid(tex, sy, 22, 42, sy + 4, 24, 40, CrimsonDeep, CrimsonMid, CrimsonHi);
            PixelDraw.DrawLine(tex, 24, sy + 1, 37, sy + 3, CrimsonDeep);
            PixelDraw.DrawLine(tex, 25, sy + 2, 38, sy + 4, CrimsonHi);
            PixelDraw.DrawLine(tex, 27, sy, 40, sy + 2, CrimsonDark);

            int penX = 35 + (scarfWave / 2);
            PixelArtShapes.FillTrapezoid(tex, sy - 6, penX - 1, penX + 3, sy, 34, 38, CrimsonDark);
            PixelDraw.DrawLine(tex, penX, sy - 5, 35, sy, CrimsonHi);
            PixelDraw.SetPx(tex, penX + 1, sy - 6, CrimsonMid);
        }

        private static void DrawHeadAndHat(Texture2D tex, int bob, int frame, bool attacking)
        {
            int headY = 40 + bob;

            // Shadowed sculpted face & high gothic collar sides
            PixelArtShapes.FillShadedEllipse(tex, 32f, headY + 3.5f, 6.2f, 4.8f, FaceDeep, FaceShadow, FaceMid);
            PixelArtShapes.FillTriangle(tex, 23f, headY - 1f, 26f, headY + 4f, 26f, headY - 1f, CoatDark);
            PixelArtShapes.FillTriangle(tex, 41f, headY - 1f, 38f, headY + 4f, 38f, headY - 1f, CoatDeep);
            PixelDraw.FillRect(tex, 26, headY + 3, 12, 5, FaceDeep);

            // Twin blazing cyan hunter eyes
            bool flare = attacking && (frame == 1 || frame == 2);
            BossSpriteShared.DrawGlowingEye(tex, 28, headY + 3, CyanBright, CyanGlow, CyanDeep, flare);
            BossSpriteShared.DrawGlowingEye(tex, 34, headY + 3, CyanBright, CyanGlow, CyanDeep, flare);

            // Grand Inquisitor Wide-Brim Hat
            int brimY = headY + 7;
            PixelArtShapes.FillTrapezoid(tex, brimY, 13, 51, brimY + 2, 11, 53, LeatherDeep);
            PixelArtShapes.FillTrapezoid(tex, brimY + 1, 14, 50, brimY + 3, 16, 48, LeatherDark);
            PixelArtShapes.FillTriangle(tex, 10f, brimY + 3f, 14f, brimY + 1f, 15f, brimY + 3f, LeatherMid);
            PixelArtShapes.FillTriangle(tex, 54f, brimY + 3f, 50f, brimY + 1f, 49f, brimY + 3f, LeatherDark);
            PixelDraw.DrawLine(tex, 11, brimY + 2, 22, brimY + 1, CoatSilver);
            PixelDraw.DrawLine(tex, 42, brimY + 1, 53, brimY + 2, CoatMid);
            PixelDraw.SetPx(tex, 10, brimY + 3, CoatHi);
            PixelDraw.SetPx(tex, 54, brimY + 3, CoatSilver);

            // Tall tapered crown, crimson band & cyan-glowing silver sigil
            int crownBot = brimY + 2;
            int crownTop = brimY + 12;
            PixelArtShapes.FillShadedTrapezoid(tex, crownBot, 22, 42, crownTop, 25, 39, LeatherDeep, LeatherDark, LeatherMid);
            PixelDraw.FillRect(tex, 29, crownTop - 1, 6, 2, LeatherDeep);
            PixelDraw.DrawLine(tex, 25, crownBot + 3, 27, crownTop - 1, LeatherHi);

            PixelDraw.FillRect(tex, 22, crownBot, 20, 3, CrimsonDark);
            PixelDraw.FillRect(tex, 23, crownBot + 1, 18, 1, CrimsonHi);
            PixelDraw.FillRect(tex, 29, crownBot, 6, 3, CoatHi);
            PixelDraw.FillRect(tex, 30, crownBot, 4, 3, CoatSilver);
            PixelDraw.FillRect(tex, 31, crownBot, 2, 3, flare ? Color.white : CyanBright);
            PixelDraw.SetPx(tex, 31, crownBot + 1, Color.white);
        }

        private static void DrawDualCrossbows(
            Texture2D tex, int bob, int frame, bool attacking, out Vector2 lTip, out Vector2 rTip)
        {
            int lArmY;
            int rArmY;
            int lOutX;
            int rOutX;

            if (!attacking)
            {
                int[] lBob = { 0, 1, 0, -1 };
                int[] rBob = { 0, -1, 0, 1 };
                lArmY = 26 + bob + lBob[frame];
                rArmY = 26 + bob + rBob[frame];
                lOutX = 11;
                rOutX = 53;
            }
            else
            {
                // 0=draw back, 1=level aim, 2=full peak burst, 3=recoil kick
                int[] outOff = { -2, 2, 3, 1 };
                int[] yOff = { -1, 1, 2, 4 };
                lArmY = 28 + bob + yOff[frame];
                rArmY = 28 + bob + yOff[frame];
                lOutX = Mathf.Clamp(9 - outOff[frame], 6, 13);
                rOutX = Mathf.Clamp(55 + outOff[frame], 51, 58);
            }

            bool charged = attacking && (frame == 1 || frame == 2);

            // Left armored sleeve, gauntlet & crossbow
            PixelArtShapes.DrawTaperedLine(tex, 19f, 34 + bob, lOutX + 5f, lArmY + 1f, 2.8f, 2.2f, CoatMid);
            PixelArtShapes.DrawTaperedLine(tex, 18f, 35 + bob, lOutX + 5f, lArmY + 2f, 1.4f, 1.0f, CoatSilver);
            PixelDraw.FillRect(tex, lOutX + 3, lArmY - 1, 4, 4, LeatherDark);
            PixelDraw.FillRect(tex, lOutX + 4, lArmY + 1, 2, 2, CoatHi);
            DrawSingleCrossbow(tex, lOutX, lArmY + 1, -1, charged, out lTip);

            // Right armored sleeve, gauntlet & crossbow
            PixelArtShapes.DrawTaperedLine(tex, 45f, 34 + bob, rOutX - 5f, rArmY + 1f, 2.8f, 2.2f, CoatDark);
            PixelArtShapes.DrawTaperedLine(tex, 46f, 35 + bob, rOutX - 5f, rArmY + 2f, 1.3f, 0.9f, CoatMid);
            PixelDraw.FillRect(tex, rOutX - 7, rArmY - 1, 4, 4, LeatherDark);
            PixelDraw.FillRect(tex, rOutX - 6, rArmY + 1, 2, 2, CoatSilver);
            DrawSingleCrossbow(tex, rOutX, rArmY + 1, 1, charged, out rTip);
        }

        private static void DrawSingleCrossbow(
            Texture2D tex, int anchorX, int cy, int dir, bool charged, out Vector2 boltTip)
        {
            int minX = Mathf.Min(anchorX - dir * 5, anchorX + dir * 2);
            int maxX = Mathf.Max(anchorX - dir * 5, anchorX + dir * 2);
            PixelDraw.FillRect(tex, minX, cy - 1, maxX - minX + 1, 3, CoatDeep);
            PixelDraw.FillRect(tex, minX + 1, cy, maxX - minX - 1, 1, CoatSilver);

            // Curved ornate silver steel prod limbs & taut bowstring
            int prodX = anchorX + dir;
            int bowBackX = anchorX - dir * 2;
            PixelArtShapes.DrawTaperedLine(tex, prodX, cy, bowBackX, cy - 7, 1.3f, 0.7f, CoatSilver);
            PixelArtShapes.DrawTaperedLine(tex, prodX, cy, bowBackX, cy + 7, 1.3f, 0.7f, CoatSilver);
            PixelDraw.DrawLine(tex, prodX + dir, cy - 1, bowBackX + dir, cy - 6, CoatHi);
            PixelDraw.DrawLine(tex, prodX + dir, cy + 1, bowBackX + dir, cy + 6, CoatHi);
            PixelDraw.SetPx(tex, bowBackX, cy - 7, CoatHi);
            PixelDraw.SetPx(tex, bowBackX, cy + 7, CoatHi);

            int latchX = anchorX - dir * 4;
            PixelDraw.DrawLine(tex, latchX, cy, bowBackX, cy - 6, CoatMid);
            PixelDraw.DrawLine(tex, latchX, cy, bowBackX, cy + 6, CoatMid);

            // Glowing runic cyan-white silver bolt
            int tipX = Mathf.Clamp(anchorX + dir * 4, 3, 60);
            PixelDraw.DrawLine(tex, anchorX - dir * 3, cy, tipX, cy, charged ? Color.white : CyanBright);
            PixelDraw.SetPx(tex, tipX, cy, Color.white);
            PixelDraw.SetPx(tex, tipX - dir, cy - 1, CyanGlow);
            PixelDraw.SetPx(tex, tipX - dir, cy + 1, CyanGlow);
            boltTip = new Vector2(tipX, cy);
        }

        private static void DrawPostOutlineVfx(
            Texture2D tex, int bob, int frame, bool attacking, Vector2 lTip, Vector2 rTip)
        {
            PixelDraw.AddRadialGlow(tex, 32f, 44f + bob, attacking ? 6.5f : 4.2f, PixelDraw.Alpha(CyanMid, attacking ? 0.42f : 0.28f), 2.0f);
            PixelDraw.AddRadialGlow(tex, 32f, 50f + bob, 3.8f, PixelDraw.Alpha(CyanGlow, 0.28f), 2.0f);
            PixelDraw.AddRadialGlow(tex, 32f, 25f + bob, 4.2f, PixelDraw.Alpha(CyanGlow, attacking ? 0.36f : 0.22f), 2.0f);

            if (!attacking)
            {
                PixelDraw.AddRadialGlow(tex, lTip.x, lTip.y, 4.8f, PixelDraw.Alpha(CyanGlow, 0.34f), 1.8f);
                PixelDraw.AddRadialGlow(tex, rTip.x, rTip.y, 4.8f, PixelDraw.Alpha(CyanGlow, 0.34f), 1.8f);
                if (frame == 1 || frame == 3)
                {
                    PixelArtShapes.DrawSparkle(tex, (int)lTip.x, (int)lTip.y, 2, Color.white, CyanGlow);
                    PixelArtShapes.DrawSparkle(tex, (int)rTip.x, (int)rTip.y, 2, Color.white, CyanGlow);
                }
                return;
            }

            if (frame == 0)
            {
                PixelDraw.AddRadialGlow(tex, lTip.x, lTip.y, 5.5f, PixelDraw.Alpha(CyanGlow, 0.45f), 1.8f);
                PixelDraw.AddRadialGlow(tex, rTip.x, rTip.y, 5.5f, PixelDraw.Alpha(CyanGlow, 0.45f), 1.8f);
                PixelArtShapes.DrawSparkle(tex, (int)lTip.x, (int)lTip.y, 2, Color.white, CyanBright);
                PixelArtShapes.DrawSparkle(tex, (int)rTip.x, (int)rTip.y, 2, Color.white, CyanBright);
            }
            else if (frame == 1)
            {
                PixelDraw.AddRadialGlow(tex, lTip.x, lTip.y, 7.5f, PixelDraw.Alpha(CyanGlow, 0.60f), 1.7f);
                PixelDraw.AddRadialGlow(tex, rTip.x, rTip.y, 7.5f, PixelDraw.Alpha(CyanGlow, 0.60f), 1.7f);
                PixelArtShapes.DrawRing(tex, lTip.x, lTip.y, 3.8f, 1.1f, PixelDraw.Alpha(CyanBright, 0.80f));
                PixelArtShapes.DrawRing(tex, rTip.x, rTip.y, 3.8f, 1.1f, PixelDraw.Alpha(CyanBright, 0.80f));
                PixelArtShapes.DrawSparkle(tex, (int)lTip.x, (int)lTip.y, 3, Color.white, CyanGlow);
                PixelArtShapes.DrawSparkle(tex, (int)rTip.x, (int)rTip.y, 3, Color.white, CyanGlow);
            }
            else if (frame == 2)
            {
                PixelDraw.AddRadialGlow(tex, lTip.x, lTip.y, 9.5f, PixelDraw.Alpha(CyanGlow, 0.78f), 1.5f);
                PixelDraw.AddRadialGlow(tex, rTip.x, rTip.y, 9.5f, PixelDraw.Alpha(CyanGlow, 0.78f), 1.5f);
                PixelArtShapes.DrawRing(tex, lTip.x, lTip.y, 5.2f, 1.2f, PixelDraw.Alpha(CyanGlow, 0.72f));
                PixelArtShapes.DrawRing(tex, rTip.x, rTip.y, 5.2f, 1.2f, PixelDraw.Alpha(CyanGlow, 0.72f));
                PixelArtShapes.DrawSparkle(tex, (int)lTip.x, (int)lTip.y, 6, Color.white, CyanGlow);
                PixelArtShapes.DrawSparkle(tex, (int)rTip.x, (int)rTip.y, 6, Color.white, CyanGlow);
                PixelArtShapes.DrawSparkle(tex, 28, 44 + bob, 2, Color.white, CyanGlow);
                PixelArtShapes.DrawSparkle(tex, 35, 44 + bob, 2, Color.white, CyanGlow);
                PixelDraw.AddRadialGlow(tex, 32f, 34f + bob, 6.0f, PixelDraw.Alpha(CyanBright, 0.42f), 1.8f);
            }
            else
            {
                PixelDraw.AddRadialGlow(tex, lTip.x, lTip.y, 6.5f, PixelDraw.Alpha(CyanMid, 0.48f), 1.9f);
                PixelDraw.AddRadialGlow(tex, rTip.x, rTip.y, 6.5f, PixelDraw.Alpha(CyanMid, 0.48f), 1.9f);
                PixelArtShapes.DrawArc(tex, lTip.x + 2f, lTip.y, 4.5f, 5.5f, 115f, 245f, PixelDraw.Alpha(CyanBright, 0.65f), 0.9f);
                PixelArtShapes.DrawArc(tex, rTip.x - 2f, rTip.y, 4.5f, 5.5f, -65f, 65f, PixelDraw.Alpha(CyanBright, 0.65f), 0.9f);
                PixelDraw.BlendPx(tex, (int)lTip.x - 1, (int)lTip.y + 3, PixelDraw.Alpha(CyanBright, 0.8f));
                PixelDraw.BlendPx(tex, (int)rTip.x + 1, (int)rTip.y + 3, PixelDraw.Alpha(CyanBright, 0.8f));
            }
        }
    }
}
