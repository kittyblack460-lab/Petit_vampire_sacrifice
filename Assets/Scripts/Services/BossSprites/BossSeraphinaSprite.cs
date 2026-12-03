using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Boss 2 - Inquisitrice Seraphina (Gothic Valkyrie in White-Gold Plate, Broken Halo and Radiant Spear).
    /// 64x64 procedural gothic pixel-art renderer with 4-frame hovering stride and 4-frame radiant spear lunge.
    /// </summary>
    internal static class BossSeraphinaSprite
    {
        private static readonly Color ArmorDeep = PixelDraw.Hex("#3b4861");
        private static readonly Color ArmorShade = PixelDraw.Hex("#64748b");
        private static readonly Color ArmorMid = PixelDraw.Hex("#cbd5e1");
        private static readonly Color ArmorBright = PixelDraw.Hex("#e2e8f0");
        private static readonly Color ArmorHi = PixelDraw.Hex("#ffffff");

        private static readonly Color GoldDeep = PixelDraw.Hex("#78350f");
        private static readonly Color GoldDark = PixelDraw.Hex("#b45309");
        private static readonly Color GoldMid = PixelDraw.Hex("#f59e0b");
        private static readonly Color GoldBright = PixelDraw.Hex("#fde047");
        private static readonly Color GoldPale = PixelDraw.Hex("#fef9c3");

        private static readonly Color CrimsonDeep = PixelDraw.Hex("#4c0a21");
        private static readonly Color CrimsonDark = PixelDraw.Hex("#881337");
        private static readonly Color CrimsonMid = PixelDraw.Hex("#be123c");
        private static readonly Color CrimsonHi = PixelDraw.Hex("#e11d48");

        private static readonly Color HairShade = PixelDraw.Hex("#94a3b8");
        private static readonly Color HairMid = PixelDraw.Hex("#cbd5e1");
        private static readonly Color HairHi = PixelDraw.Hex("#f8fafc");

        private static readonly Color SkinShade = PixelDraw.Hex("#cfa395");
        private static readonly Color SkinMid = PixelDraw.Hex("#f5d6c6");

        private static readonly int[] WalkBob = { 0, 1, 2, 1 };
        private static readonly int[] WalkSway = { -2, 0, 2, 1 };
        private static readonly int[] LStepY = { 8, 9, 8, 7 };
        private static readonly int[] RStepY = { 7, 8, 9, 8 };
        private static readonly int[] WalkHaloBob = { 0, 1, 1, 0 };
        private static readonly int[] AtkBob = { 1, -1, -1, 1 };
        private static readonly int[] AtkSway = { -3, -2, -4, -1 };
        private static readonly int[] AtkHaloBob = { 1, 0, 1, 1 };

        internal static void Draw(Texture2D tex, int f, bool attacking)
        {
            int frame = BossSpriteShared.Wrap4(f);
            int bob = attacking ? AtkBob[frame] : WalkBob[frame];
            int capeSway = attacking ? AtkSway[frame] : WalkSway[frame];
            int lFootY = attacking ? 7 : LStepY[frame];
            int rFootY = attacking ? 7 : RStepY[frame];
            int haloBob = attacking ? AtkHaloBob[frame] : WalkHaloBob[frame];

            // 1. Soft cathedral ground shadow
            BossSpriteShared.DrawGroundShadow(tex, 32f, 4.0f, attacking ? 16.5f : 14.0f, 2.6f, 0.42f);

            // 2. Sweeping crimson velvet cape lined with ornate gold brocade
            DrawVelvetCape(tex, bob, capeSway, attacking);

            // 3. Fluted white-silver armored greaves with golden knee-cops
            DrawGreave(tex, attacking ? 20 : 23, lFootY, true);
            DrawGreave(tex, attacking ? 39 : 36, rFootY, false);

            // 4. Layered armored skirt tassets and central crimson-gold cathedral tabard
            DrawTassetsAndTabard(tex, bob, capeSway);

            // 5. Sculpted fluted white-gold gothic breastplate and winged pauldrons
            DrawBreastplateAndPauldrons(tex, bob, attacking);

            // 6. Left armored arm (poised on hip/guard when walking)
            if (!attacking)
            {
                int off = (frame == 1 || frame == 2) ? 1 : 0;
                PixelArtShapes.DrawTaperedLine(tex, 19f, 34 + bob, 16f, 25 + bob + off, 2.5f, 2.0f, ArmorMid);
                PixelArtShapes.DrawTaperedLine(tex, 18f, 35 + bob, 15.5f, 26 + bob + off, 1.2f, 0.9f, ArmorHi);
                PixelDraw.FillRect(tex, 14, 22 + bob + off, 4, 4, GoldDark);
                PixelDraw.FillRect(tex, 15, 23 + bob + off, 2, 2, GoldBright);
            }

            // 7. Flowing silver-white hair, stern alabaster face, visor-circlet helm & golden eyes
            int headY = 38 + bob;
            DrawHeadAndCrown(tex, headY, frame, attacking);

            // 8. Floating fractured/broken golden halo with orbiting light shards
            int haloY = headY + 14 + haloBob;
            DrawBrokenHalo(tex, haloY, frame, attacking);

            // 9. Tall ornate gothic radiant halberd/spear and weapon arm(s)
            DrawSpearAndArms(tex, bob, frame, attacking, out Vector2 spearTip);

            // 10. Crisp gothic pixel outline (minY = 6 preserves soft ground shadow)
            PixelDraw.AddPixelOutline(tex, BossSpriteShared.OutlineCol, 6);

            // 11. Post-outline translucent spectral golden wings, halo radiance & spearhead bursts
            DrawPostOutlineVfx(tex, bob, headY, haloY, frame, attacking, spearTip);
        }

        private static void DrawVelvetCape(Texture2D tex, int bob, int sway, bool attacking)
        {
            int botY = 9 + bob;
            int topY = 38 + bob;
            int extraFlare = attacking ? 4 : 0;
            float xBotL = Mathf.Clamp(14 - extraFlare + sway, 5f, 22f);
            float xBotR = Mathf.Clamp(50 + extraFlare + sway, 42f, 59f);

            // Inner gold brocade lining & sweeping crimson velvet body
            PixelArtShapes.FillTrapezoid(tex, botY - 1, xBotL - 1f, xBotR + 1f, topY - 4, 21f, 43f, GoldDark);
            PixelArtShapes.FillTrapezoid(tex, botY, xBotL, xBotR, topY - 2, 22f, 42f, GoldMid);
            PixelArtShapes.FillShadedTrapezoid(tex, botY + 2, xBotL + 1.5f, xBotR - 1.5f, topY, 22f, 42f, CrimsonDeep, CrimsonMid, CrimsonHi);

            // Vertical velvet folds
            PixelArtShapes.DrawDrapedFold(tex, (int)(xBotL + 5f), botY + 3, topY - 8, CrimsonDeep, CrimsonHi);
            PixelArtShapes.DrawDrapedFold(tex, (int)(xBotL + 10f), botY + 3, topY - 4, CrimsonDark, CrimsonHi);
            PixelArtShapes.DrawDrapedFold(tex, (int)(xBotR - 6f), botY + 3, topY - 8, CrimsonDeep, CrimsonMid);
            PixelArtShapes.DrawDrapedFold(tex, (int)(xBotR - 11f), botY + 3, topY - 4, CrimsonDeep, CrimsonMid);

            // Gold brocade hem trim & cathedral filigree pips
            PixelDraw.DrawLine(tex, (int)xBotL, botY, (int)xBotR, botY, GoldBright);
            PixelDraw.DrawLine(tex, (int)xBotL + 1, botY + 1, (int)xBotR - 1, botY + 1, GoldDark);
            for (int px = (int)xBotL + 3; px <= (int)xBotR - 3; px += 4)
            {
                PixelDraw.SetPx(tex, px, botY + 2, GoldMid);
                PixelDraw.SetPx(tex, px + 1, botY + 3, GoldBright);
            }
        }

        private static void DrawGreave(Texture2D tex, int x, int footY, bool isLeft)
        {
            int topY = footY + 13;
            PixelArtShapes.FillShadedTrapezoid(tex, footY + 2, x - 2, x + 3, topY, x - 2, x + 4, ArmorDeep, ArmorMid, ArmorHi);

            PixelDraw.FillRect(tex, x - 2 + (isLeft ? -1 : 0), footY, 6, 3, ArmorShade);
            PixelDraw.FillRect(tex, x - 1 + (isLeft ? -1 : 0), footY + 1, 4, 2, ArmorBright);
            PixelDraw.SetPx(tex, x + (isLeft ? -1 : 3), footY + 1, GoldMid);

            PixelDraw.DrawLine(tex, x + 1, footY + 3, x + 1, topY - 2, ArmorHi);
            PixelDraw.DrawLine(tex, x + (isLeft ? -2 : 3), footY + 3, x + (isLeft ? -2 : 3), topY - 2, ArmorDeep);
            PixelArtShapes.FillShadedEllipse(tex, x + 0.5f, footY + 8.5f, 2.8f, 2.2f, GoldDeep, GoldMid, GoldBright);
            PixelDraw.SetPx(tex, x, footY + 9, GoldPale);
        }

        private static void DrawTassetsAndTabard(Texture2D tex, int bob, int sway)
        {
            int botY = 15 + bob;
            int topY = 25 + bob;

            PixelArtShapes.FillShadedTrapezoid(tex, botY, 17, 29, topY, 22, 30, ArmorDeep, ArmorBright, ArmorHi);
            PixelArtShapes.FillShadedTrapezoid(tex, botY, 35, 47, topY, 34, 42, ArmorDeep, ArmorMid, ArmorBright);
            PixelArtShapes.DrawDrapedFold(tex, 21, botY + 2, topY - 1, ArmorShade, ArmorHi);
            PixelArtShapes.DrawDrapedFold(tex, 25, botY + 2, topY - 1, ArmorShade, ArmorHi);
            PixelArtShapes.DrawDrapedFold(tex, 38, botY + 2, topY - 1, ArmorDeep, ArmorBright);
            PixelArtShapes.DrawDrapedFold(tex, 42, botY + 2, topY - 1, ArmorDeep, ArmorBright);

            PixelDraw.DrawLine(tex, 17, botY, 29, botY, GoldMid);
            PixelDraw.DrawLine(tex, 18, botY + 1, 28, botY + 1, GoldBright);
            PixelDraw.DrawLine(tex, 35, botY, 47, botY, GoldDark);
            PixelDraw.DrawLine(tex, 36, botY + 1, 46, botY + 1, GoldMid);

            // Central hanging crimson cathedral tabard with gold cross
            int tabBot = 12 + bob;
            float tabOff = sway * 0.35f;
            PixelArtShapes.FillShadedTrapezoid(tex, tabBot, 28f + tabOff, 36f + tabOff, topY + 1, 29f, 35f, CrimsonDeep, CrimsonMid, CrimsonHi);
            PixelDraw.DrawLine(tex, (int)(28f + tabOff), tabBot, 29, topY, GoldMid);
            PixelDraw.DrawLine(tex, (int)(36f + tabOff), tabBot, 35, topY, GoldDark);
            PixelDraw.DrawLine(tex, (int)(28f + tabOff), tabBot, (int)(36f + tabOff), tabBot, GoldBright);

            int cx = Mathf.RoundToInt(32f + tabOff * 0.5f);
            PixelDraw.FillRect(tex, cx - 1, tabBot + 2, 2, 10, GoldMid);
            PixelDraw.FillRect(tex, cx - 3, tabBot + 8, 6, 2, GoldBright);
            PixelDraw.SetPx(tex, cx - 1, tabBot + 9, GoldPale);
            PixelDraw.SetPx(tex, cx, tabBot + 8, GoldPale);
        }

        private static void DrawBreastplateAndPauldrons(Texture2D tex, int bob, bool attacking)
        {
            int waistY = 24 + bob;
            int neckY = 38 + bob;

            PixelArtShapes.FillShadedTrapezoid(tex, waistY, 23, 41, neckY, 20, 44, ArmorDeep, ArmorBright, ArmorHi);
            PixelArtShapes.FillShadedEllipse(tex, 32f, waistY + 8.5f, 8.8f, 5.2f, ArmorShade, ArmorBright, ArmorHi);

            // Gilded filigree, waist girdle & cathedral gorget collar
            PixelDraw.FillRect(tex, 31, waistY + 3, 2, 10, GoldMid);
            PixelDraw.DrawLine(tex, 26, waistY + 9, 38, waistY + 9, GoldBright);
            PixelDraw.DrawLine(tex, 25, waistY + 6, 31, waistY + 4, GoldDark);
            PixelDraw.DrawLine(tex, 39, waistY + 6, 33, waistY + 4, GoldDark);
            PixelDraw.SetPx(tex, 31, waistY + 9, GoldPale);

            PixelDraw.FillRect(tex, 22, waistY, 20, 3, GoldDeep);
            PixelDraw.FillRect(tex, 23, waistY + 1, 18, 1, GoldBright);
            PixelDraw.FillRect(tex, 30, waistY - 1, 4, 4, GoldMid);
            PixelDraw.FillRect(tex, 31, waistY, 2, 2, CrimsonHi);
            PixelDraw.SetPx(tex, 31, waistY + 1, GoldPale);
            PixelArtShapes.FillShadedTrapezoid(tex, neckY - 2, 26, 38, neckY + 1, 27, 37, GoldDeep, GoldMid, GoldBright);

            // Upturned winged gothic white-gold shoulder pauldrons
            int py = 35 + bob;
            PixelArtShapes.FillShadedTrapezoid(tex, py - 2, 16, 25, py + 3, 18, 25, ArmorDeep, ArmorBright, ArmorHi);
            PixelArtShapes.FillTriangle(tex, 15f, py + 1f, 20f, py + 3f, 14f, py + 6f, GoldBright);
            PixelDraw.DrawLine(tex, 16, py - 2, 24, py - 2, GoldMid);
            PixelDraw.SetPx(tex, 14, py + 6, GoldPale);

            PixelArtShapes.FillShadedTrapezoid(tex, py - 2, 39, 48, py + 3, 39, 46, ArmorDeep, ArmorMid, ArmorBright);
            PixelArtShapes.FillTriangle(tex, 49f, py + 1f, 44f, py + 3f, 50f, py + 6f, GoldMid);
            PixelDraw.DrawLine(tex, 40, py - 2, 48, py - 2, GoldDark);
            PixelDraw.SetPx(tex, 50, py + 6, GoldBright);

            if (attacking)
            {
                PixelDraw.SetPx(tex, 17, py + 4, GoldPale);
                PixelDraw.SetPx(tex, 47, py + 4, GoldPale);
            }
        }

        private static void DrawHeadAndCrown(Texture2D tex, int headY, int frame, bool attacking)
        {
            int hairSway = (frame == 1 ? 1 : (frame == 3 ? -1 : 0)) + (attacking ? -1 : 0);

            PixelArtShapes.FillShadedEllipse(tex, 32f, headY + 4f, 8.6f, 6.8f, HairShade, HairMid, HairHi);
            PixelArtShapes.DrawTaperedLine(tex, 25f, headY + 4f, 22f + hairSway, headY - 5f, 2.4f, 0.9f, HairMid);
            PixelArtShapes.DrawTaperedLine(tex, 24.5f, headY + 3f, 22f + hairSway, headY - 4f, 1.1f, 0.4f, HairHi);
            PixelArtShapes.DrawTaperedLine(tex, 39f, headY + 4f, 42f + hairSway, headY - 5f, 2.4f, 0.9f, HairShade);
            PixelArtShapes.DrawTaperedLine(tex, 39.5f, headY + 3f, 41.5f + hairSway, headY - 4f, 1.0f, 0.4f, HairMid);

            // Stern alabaster face, visor brow shadow & piercing golden-white eyes
            PixelArtShapes.FillShadedEllipse(tex, 32f, headY + 3.5f, 5.2f, 4.8f, SkinShade, SkinMid, SkinMid);
            PixelDraw.FillRect(tex, 27, headY + 5, 10, 2, ArmorDeep);

            bool flare = attacking && (frame == 1 || frame == 2);
            BossSpriteShared.DrawGlowingEye(tex, 28, headY + 3, GoldPale, GoldBright, GoldMid, flare);
            BossSpriteShared.DrawGlowingEye(tex, 34, headY + 3, GoldPale, GoldBright, GoldMid, flare);

            // Ornate white-gold gothic valkyrie tiara-helm & spire crest
            PixelArtShapes.FillShadedTrapezoid(tex, headY + 6, 25, 39, headY + 10, 27, 37, ArmorShade, ArmorBright, ArmorHi);
            PixelDraw.FillRect(tex, 25, headY + 1, 2, 6, ArmorMid);
            PixelDraw.SetPx(tex, 25, headY + 2, GoldMid);
            PixelDraw.FillRect(tex, 37, headY + 1, 2, 6, ArmorShade);
            PixelDraw.SetPx(tex, 38, headY + 2, GoldDark);

            PixelDraw.FillRect(tex, 25, headY + 6, 14, 2, GoldMid);
            PixelDraw.FillRect(tex, 27, headY + 7, 10, 1, GoldBright);
            PixelArtShapes.FillTriangle(tex, 30f, headY + 7f, 34f, headY + 7f, 32f, headY + 12.5f, GoldBright);
            PixelDraw.SetPx(tex, 32, headY + 12, GoldPale);
            PixelDraw.SetPx(tex, 32, headY + 8, CrimsonHi);
        }

        private static void DrawBrokenHalo(Texture2D tex, int haloY, int frame, bool attacking)
        {
            float cx = 32f;
            float cy = Mathf.Min(56f, haloY);
            bool blaze = attacking && (frame == 1 || frame == 2);
            Color outerCol = blaze ? GoldBright : GoldMid;
            Color coreCol = blaze ? Color.white : GoldPale;

            // Main tilted fractured golden halo arc + detached cracked right arc segment
            PixelArtShapes.DrawArc(tex, cx - 0.5f, cy, 11.5f, 4.2f, 52f, 225f, GoldDark, 1.5f, false);
            PixelArtShapes.DrawArc(tex, cx - 0.5f, cy + 0.3f, 11.2f, 3.8f, 54f, 220f, outerCol, 1.0f, false);
            PixelArtShapes.DrawArc(tex, cx - 0.5f, cy + 0.5f, 10.9f, 3.5f, 65f, 200f, coreCol, 0.5f, false);

            float offY = (frame == 1 || frame == 2) ? 1.0f : 0f;
            PixelArtShapes.DrawArc(tex, cx + 1.5f, cy + offY, 11.0f, 4.0f, -22f, 28f, GoldDark, 1.4f, false);
            PixelArtShapes.DrawArc(tex, cx + 1.5f, cy + 0.3f + offY, 10.7f, 3.6f, -18f, 25f, outerCol, 0.9f, false);

            // 3 drifting golden light shards orbiting the fracture across f=0..3
            int[] sh0X = { 38, 39, 40, 39 };
            int[] sh0Y = { 4, 5, 4, 3 };
            int[] sh1X = { 43, 44, 43, 42 };
            int[] sh1Y = { 2, 1, 3, 2 };
            int[] sh2X = { 22, 21, 22, 23 };
            int[] sh2Y = { 3, 4, 3, 2 };
            DrawHaloShard(tex, sh0X[frame], Mathf.Min(60, (int)cy + sh0Y[frame]), outerCol, coreCol);
            DrawHaloShard(tex, sh1X[frame], Mathf.Min(60, (int)cy + sh1Y[frame]), outerCol, coreCol);
            DrawHaloShard(tex, sh2X[frame], Mathf.Min(60, (int)cy + sh2Y[frame]), outerCol, coreCol);
        }

        private static void DrawHaloShard(Texture2D tex, int x, int y, Color col, Color core)
        {
            PixelDraw.SetPx(tex, x, y, core);
            PixelDraw.SetPx(tex, x + 1, y, col);
            PixelDraw.SetPx(tex, x, y - 1, col);
        }

        private static void DrawSpearAndArms(
            Texture2D tex, int bob, int frame, bool attacking, out Vector2 spearTip)
        {
            if (!attacking)
            {
                int armBob = (frame == 2 ? 1 : 0);
                PixelArtShapes.DrawTaperedLine(tex, 45f, 34 + bob, 49f, 26 + bob + armBob, 2.5f, 2.0f, ArmorMid);
                PixelArtShapes.DrawTaperedLine(tex, 44.5f, 35 + bob, 48.5f, 27 + bob + armBob, 1.2f, 0.9f, ArmorHi);

                int sx = 50;
                int guardY = 43 + armBob;
                int tipY = 59;

                PixelDraw.FillRect(tex, sx, 8, 2, guardY - 8, GoldDeep);
                PixelDraw.FillRect(tex, sx + 1, 8, 1, guardY - 8, GoldMid);
                PixelDraw.FillRect(tex, sx - 1, 24 + bob + armBob, 4, 4, GoldDark);
                PixelDraw.FillRect(tex, sx, 25 + bob + armBob, 2, 2, GoldBright);
                PixelArtShapes.FillTriangle(tex, sx - 1f, 9f, sx + 2f, 9f, sx + 0.5f, 7f, GoldMid);

                PixelArtShapes.FillTriangle(tex, sx - 4f, guardY + 2f, sx + 1f, guardY, sx - 1f, guardY - 2f, GoldMid);
                PixelArtShapes.FillTriangle(tex, sx + 5f, guardY + 2f, sx + 1f, guardY, sx + 2f, guardY - 2f, GoldMid);
                PixelDraw.FillRect(tex, sx - 2, guardY, 6, 2, GoldBright);

                PixelArtShapes.FillTriangle(tex, sx - 2.5f, guardY + 3f, sx + 3.5f, guardY + 3f, sx + 0.5f, tipY, GoldBright);
                PixelArtShapes.FillTriangle(tex, sx - 1.2f, guardY + 2f, sx + 2.2f, guardY + 2f, sx + 0.5f, tipY - 1f, ArmorHi);
                PixelDraw.SetPx(tex, sx, tipY, GoldPale);
                PixelDraw.SetPx(tex, sx + 1, tipY, GoldPale);
                spearTip = new Vector2(sx + 0.5f, tipY - 2f);
                return;
            }

            // 4-frame diagonal radiant spear lunge: 0=windup, 1=surge, 2=peak extension, 3=recovery
            Vector2[] buttPts = { new Vector2(12f, 18f + bob), new Vector2(15f, 17f + bob), new Vector2(17f, 18f + bob), new Vector2(16f, 22f + bob) };
            Vector2[] tipPts = { new Vector2(49f, 41f + bob), new Vector2(56f, 46f + bob), new Vector2(59f, 49f + bob), new Vector2(54f, 52f + bob) };

            Vector2 butt = buttPts[frame];
            Vector2 tip = tipPts[frame];
            Vector2 dir = (tip - butt).normalized;
            Vector2 perp = new Vector2(-dir.y, dir.x);
            Vector2 guard = tip - dir * 13.5f;
            Vector2 lGrip = Vector2.Lerp(butt, guard, 0.38f);
            Vector2 rGrip = Vector2.Lerp(butt, guard, 0.72f);

            PixelArtShapes.DrawTaperedLine(tex, 19f, 34 + bob, lGrip.x, lGrip.y, 2.6f, 2.0f, ArmorMid);
            PixelArtShapes.DrawTaperedLine(tex, 44f, 34 + bob, rGrip.x, rGrip.y, 2.6f, 2.0f, ArmorBright);
            PixelArtShapes.DrawTaperedLine(tex, butt.x, butt.y, guard.x, guard.y, 1.3f, 1.3f, GoldDeep);
            PixelArtShapes.DrawTaperedLine(tex, butt.x + perp.x * 0.6f, butt.y + perp.y * 0.6f, guard.x + perp.x * 0.6f, guard.y + perp.y * 0.6f, 0.7f, 0.7f, GoldBright);

            PixelArtShapes.FillShadedEllipse(tex, lGrip.x, lGrip.y, 2.2f, 2.0f, GoldDeep, GoldMid, GoldBright);
            PixelArtShapes.FillShadedEllipse(tex, rGrip.x, rGrip.y, 2.4f, 2.1f, GoldDeep, GoldMid, GoldBright);

            Vector2 gL = guard + perp * 4.8f + dir * 1.4f;
            Vector2 gR = guard - perp * 4.8f + dir * 1.4f;
            PixelArtShapes.DrawTaperedLine(tex, gL.x, gL.y, gR.x, gR.y, 1.4f, 1.4f, GoldMid);
            PixelArtShapes.DrawTaperedLine(tex, guard.x + perp.x * 3.2f, guard.y + perp.y * 3.2f, guard.x - perp.x * 3.2f, guard.y - perp.y * 3.2f, 0.9f, 0.9f, GoldPale);

            Vector2 bL = guard + dir * 2.5f + perp * 3.1f;
            Vector2 bR = guard + dir * 2.5f - perp * 3.1f;
            PixelArtShapes.FillTriangle(tex, bL.x, bL.y, bR.x, bR.y, tip.x, tip.y, GoldBright);
            Vector2 cL = guard + dir * 2.0f + perp * 1.5f;
            Vector2 cR = guard + dir * 2.0f - perp * 1.5f;
            PixelArtShapes.FillTriangle(tex, cL.x, cL.y, cR.x, cR.y, tip.x, tip.y, Color.white);
            spearTip = tip;
        }

        private static void DrawPostOutlineVfx(
            Texture2D tex, int bob, int headY, int haloY, int frame, bool attacking, Vector2 spearTip)
        {
            DrawSpectralWings(tex, bob, frame, attacking);

            float haloGlowA = attacking ? (frame == 2 ? 0.62f : 0.44f) : 0.32f;
            PixelDraw.AddRadialGlow(tex, 32f, Mathf.Min(56f, haloY), attacking ? 11.5f : 8.5f, PixelDraw.Alpha(GoldBright, haloGlowA), 2.0f);
            PixelDraw.AddRadialGlow(tex, 32f, headY + 4f, 4.5f, PixelDraw.Alpha(GoldPale, 0.25f), 2.0f);

            int tx = Mathf.Clamp(Mathf.RoundToInt(spearTip.x), 3, 60);
            int ty = Mathf.Clamp(Mathf.RoundToInt(spearTip.y), 7, 60);

            if (!attacking)
            {
                PixelDraw.AddRadialGlow(tex, spearTip.x, spearTip.y, 7.0f, PixelDraw.Alpha(GoldBright, 0.45f), 1.8f);
                if (frame == 1 || frame == 2)
                {
                    PixelArtShapes.DrawSparkle(tex, tx, ty, 3, Color.white, GoldBright);
                }
                return;
            }

            if (frame == 0)
            {
                PixelDraw.AddRadialGlow(tex, spearTip.x, spearTip.y, 8.0f, PixelDraw.Alpha(GoldBright, 0.55f), 1.7f);
                PixelArtShapes.DrawRing(tex, spearTip.x, spearTip.y, 4.0f, 1.0f, PixelDraw.Alpha(GoldPale, 0.72f));
                PixelArtShapes.DrawSparkle(tex, tx, ty, 3, Color.white, GoldBright);
            }
            else if (frame == 1)
            {
                PixelDraw.AddRadialGlow(tex, spearTip.x, spearTip.y, 9.5f, PixelDraw.Alpha(GoldBright, 0.68f), 1.6f);
                PixelArtShapes.DrawArc(tex, 42f, 36f + bob, 16f, 12f, -15f, 75f, PixelDraw.Alpha(GoldBright, 0.85f), 1.5f);
                PixelArtShapes.DrawArc(tex, 43f, 36f + bob, 13.5f, 10f, -10f, 70f, PixelDraw.Alpha(Color.white, 0.80f), 0.8f);
                PixelArtShapes.DrawSparkle(tex, tx, ty, 4, Color.white, GoldBright);
            }
            else if (frame == 2)
            {
                PixelDraw.AddRadialGlow(tex, spearTip.x, spearTip.y, 12.5f, PixelDraw.Alpha(GoldBright, 0.82f), 1.4f);
                PixelArtShapes.DrawArc(tex, 44f, 38f + bob, 18f, 14f, -25f, 82f, PixelDraw.Alpha(GoldMid, 0.82f), 1.8f);
                PixelArtShapes.DrawArc(tex, 45f, 39f + bob, 15.5f, 12f, -20f, 76f, PixelDraw.Alpha(GoldPale, 0.92f), 1.1f);
                PixelArtShapes.DrawRing(tex, spearTip.x - 2f, spearTip.y - 1f, 5.5f, 1.2f, PixelDraw.Alpha(GoldPale, 0.82f));
                PixelArtShapes.DrawSparkle(tex, tx, ty, 7, Color.white, GoldBright);
                PixelArtShapes.DrawSparkle(tex, 32, Mathf.Min(60, haloY + 4), 4, Color.white, GoldBright);
            }
            else
            {
                PixelDraw.AddRadialGlow(tex, spearTip.x, spearTip.y, 8.0f, PixelDraw.Alpha(GoldMid, 0.50f), 1.8f);
                PixelArtShapes.DrawArc(tex, 44f, 40f + bob, 14f, 11f, 5f, 75f, PixelDraw.Alpha(GoldPale, 0.58f), 1.0f);
                PixelArtShapes.DrawSparkle(tex, tx, ty, 3, Color.white, GoldBright);
                PixelDraw.BlendPx(tex, 48, 36 + bob, PixelDraw.Alpha(GoldPale, 0.85f));
                PixelDraw.BlendPx(tex, 52, 41 + bob, PixelDraw.Alpha(GoldBright, 0.75f));
                PixelDraw.BlendPx(tex, 45, 46 + bob, PixelDraw.Alpha(GoldPale, 0.70f));
            }
        }

        private static void DrawSpectralWings(Texture2D tex, int bob, int frame, bool attacking)
        {
            int sy = 36 + bob;
            int flutter = (frame == 1 ? 1 : (frame == 2 ? 2 : (frame == 3 ? 1 : 0)));
            float spread = attacking ? (13f + flutter * 1.5f) : (7.5f + flutter * 0.9f);
            Color wingOuter = PixelDraw.Alpha(GoldBright, attacking ? 0.56f : 0.30f);
            Color wingCore = PixelDraw.Alpha(GoldPale, attacking ? 0.72f : 0.40f);

            float[] yRise = { 10f, 5f, 0f };
            float[] lenScale = { 1.0f, 0.84f, 0.66f };
            for (int i = 0; i < 3; i++)
            {
                float reach = spread * lenScale[i];
                float rise = yRise[i] + flutter;
                float ly0 = sy + 1f - i * 2f;

                float lx1 = Mathf.Max(2f, 18f - reach);
                float ly1 = Mathf.Min(59f, ly0 + rise);
                PixelArtShapes.DrawTaperedLine(tex, 18f, ly0, lx1, ly1, attacking ? 2.1f : 1.4f, 0.45f, wingOuter, true);
                PixelArtShapes.DrawTaperedLine(tex, 18f, ly0 + 0.5f, lx1 + 1f, ly1 - 0.5f, attacking ? 1.0f : 0.7f, 0.3f, wingCore, true);

                float rx1 = Mathf.Min(61f, 46f + reach);
                float ry1 = Mathf.Min(59f, ly0 + rise);
                PixelArtShapes.DrawTaperedLine(tex, 46f, ly0, rx1, ry1, attacking ? 2.1f : 1.4f, 0.45f, wingOuter, true);
                PixelArtShapes.DrawTaperedLine(tex, 46f, ly0 + 0.5f, rx1 - 1f, ry1 - 0.5f, attacking ? 1.0f : 0.7f, 0.3f, wingCore, true);
            }
        }
    }
}
