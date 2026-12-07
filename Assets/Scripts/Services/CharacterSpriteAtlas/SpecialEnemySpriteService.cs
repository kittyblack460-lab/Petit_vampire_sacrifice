using UnityEngine;
using static CrimsonCampus.CharacterSpriteCommon;

namespace CrimsonCampus
{
    /// <summary>Procedural dark-gothic sprites for PackHound (Limier, 48x38) and Exorcist (Exorciste, 44x54).</summary>
    internal static class SpecialEnemySpriteService
    {
        private readonly struct ExorcistPal
        {
            public readonly Color RobeVoid, RobeDeep, RobeDark, RobeMid, RobeHi, RobeSpec;
            public readonly Color CrimsonDeep, CrimsonMid, CrimsonHi;
            public readonly Color GoldDeep, GoldDark, GoldMid, GoldHi;
            public readonly Color HolyDeep, HolyCyan, HolyBright;
            public readonly Color HoodShadow, HandShadow, HandMid, HandHi;

            public static ExorcistPal Create() => new ExorcistPal(
                PixelDraw.Hex("#171b2e"), PixelDraw.Hex("#2c354f"), PixelDraw.Hex("#52607d"),
                PixelDraw.Hex("#a6b4cc"), PixelDraw.Hex("#e2e8f0"), PixelDraw.Hex("#f8fafc"),
                PixelDraw.Hex("#5e0d1d"), PixelDraw.Hex("#be123c"), PixelDraw.Hex("#fb7185"),
                PixelDraw.Hex("#713f12"), PixelDraw.Hex("#a16207"), PixelDraw.Hex("#eab308"), PixelDraw.Hex("#fef08a"),
                PixelDraw.Hex("#0284c7"), PixelDraw.Hex("#38bdf8"), PixelDraw.Hex("#bae6fd"),
                PixelDraw.Hex("#0c0a18"), PixelDraw.Hex("#8c6558"), PixelDraw.Hex("#d9b09c"), PixelDraw.Hex("#f5d5c6"));

            private ExorcistPal(
                Color rv, Color rdp, Color rdk, Color rm, Color rh, Color rs,
                Color cdp, Color cm, Color ch,
                Color gdp, Color gdk, Color gm, Color gh,
                Color hdp, Color hc, Color hb,
                Color hsh, Color hndS, Color hndM, Color hndH)
            {
                RobeVoid = rv; RobeDeep = rdp; RobeDark = rdk; RobeMid = rm; RobeHi = rh; RobeSpec = rs;
                CrimsonDeep = cdp; CrimsonMid = cm; CrimsonHi = ch;
                GoldDeep = gdp; GoldDark = gdk; GoldMid = gm; GoldHi = gh;
                HolyDeep = hdp; HolyCyan = hc; HolyBright = hb;
                HoodShadow = hsh; HandShadow = hndS; HandMid = hndM; HandHi = hndH;
            }
        }

        // =====================================================================
        // 1. PACK HOUND / LIMIER (48x38, ppu=28, pivot=(0.5, 0.08))
        // =====================================================================
        public static Sprite GetPackHoundSprite(int frame, bool isSprinting = false)
        {
            int f = WrapIndex(frame, 4);
            string key = $"pack_hound_{f}_{isSprinting}";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(48, 38);

            // Hue-shifted Inquisition war-hound palette (midnight-violet fur, crimson iron collar, acid-lime eye)
            Color furVoid = PixelDraw.Hex("#100b18");
            Color furDark = PixelDraw.Hex("#1f162b");
            Color furMid = PixelDraw.Hex("#382848");
            Color furHi = PixelDraw.Hex("#5b4570");
            Color furRim = PixelDraw.Hex("#836a99");
            Color collarDark = PixelDraw.Hex("#7f1d1d");
            Color collarMid = PixelDraw.Hex("#dc2626");
            Color collarHi = PixelDraw.Hex("#f87171");
            Color ironDark = PixelDraw.Hex("#475569");
            Color spikeSilver = PixelDraw.Hex("#e2e8f0");
            Color mawDark = PixelDraw.Hex("#6b0f1a");
            Color mawMid = PixelDraw.Hex("#be123c");
            Color fangCol = PixelDraw.Hex("#f8fafc");
            Color limeDeep = PixelDraw.Hex("#4d7c0f");
            Color limeGlow = PixelDraw.Hex("#a3e635");
            Color limeBright = PixelDraw.Hex("#ecfccb");

            int stretch = isSprinting ? 2 : 0;
            // True 4-frame quadruped gallop: 0=full extension, 1=gathered suspension, 2=drive-off, 3=mid-stride
            int bodyY = (f == 1 ? 17 : (f == 2 ? 16 : 15)) - (isSprinting ? 1 : 0);

            DrawGroundShadow(tex, 24f, 3.3f, isSprinting ? 17.8f : 15.2f, 2.4f, 0.45f);

            float hipX = 14f - stretch;
            float hipY = bodyY + 0.5f;
            float shX = 27f + stretch;
            float shY = bodyY + 1.0f;

            // Gallop paw positions (all paws strictly at y >= 7)
            float farBackX, farBackY, nearBackX, nearBackY;
            float farFrontX, farFrontY, nearFrontX, nearFrontY;
            if (f == 0)
            {
                farBackX = 8f - stretch * 0.5f; farBackY = 8f; nearBackX = 5f; nearBackY = 7f;
                farFrontX = 35f + stretch; farFrontY = 9f; nearFrontX = 38f + stretch; nearFrontY = 7f;
            }
            else if (f == 1)
            {
                farBackX = 18f; farBackY = 10f; nearBackX = 16f; nearBackY = 9f;
                farFrontX = 24f; farFrontY = 10f; nearFrontX = 22f; nearFrontY = 9f;
            }
            else if (f == 2)
            {
                farBackX = 11f; farBackY = 7f; nearBackX = 8f; nearBackY = 8f;
                farFrontX = 33f + stretch; farFrontY = 8f; nearFrontX = 35f + stretch; nearFrontY = 10f;
            }
            else
            {
                farBackX = 15f; farBackY = 9f; nearBackX = 12f; nearBackY = 8f;
                farFrontX = 30f + stretch; farFrontY = 7f; nearFrontX = 28f + stretch; nearFrontY = 8f;
            }

            // 1. Far-side legs (darker silhouettes for depth)
            DrawHoundLeg(tex, hipX + 1.2f, hipY - 0.5f, farBackX, farBackY, true, furVoid, furDark, ironDark);
            DrawHoundLeg(tex, shX - 1.2f, shY - 0.5f, farFrontX, farFrontY, false, furVoid, furDark, ironDark);

            // 2. Animated whip-like hunting tail (left side)
            float tailMidX = 8f - stretch * 0.5f;
            float tailMidY = bodyY + (f == 1 ? 5.5f : (f == 2 ? 2.5f : 4.0f));
            float tailTipY = bodyY + (f == 1 ? 9.0f : (f == 0 ? 5.5f : (f == 2 ? 3.5f : 7.0f)));
            PixelArtShapes.DrawTaperedLine(tex, hipX - 3.5f, bodyY + 2.5f, tailMidX, tailMidY, 1.8f, 1.2f, furDark);
            PixelArtShapes.DrawTaperedLine(tex, tailMidX, tailMidY, 3f, tailTipY, 1.2f, 0.55f, furMid);
            PixelDraw.DrawLine(tex, Mathf.RoundToInt(tailMidX), Mathf.RoundToInt(tailMidY) + 1, 4, Mathf.RoundToInt(tailTipY) + 1, furRim, 1);

            // 3. Sculpted muscular torso: haunches + pinched waist + arched ribcage
            PixelArtShapes.FillShadedEllipse(tex, hipX, bodyY + 1.2f, 5.4f, 4.1f, furVoid, furDark, furMid);
            int waistBot = bodyY - (f == 1 ? 0 : 1);
            PixelArtShapes.FillShadedTrapezoid(tex, waistBot, hipX + 1f, shX - 2f, bodyY + 5, hipX - 1f, shX - 1f, furDark, furMid, furHi);
            PixelArtShapes.FillShadedEllipse(tex, shX - 2f, bodyY + 1.8f, 6.2f, 4.8f, furDark, furMid, furHi);

            // Taut jagged fur tufts along spine (bristled higher when sprinting)
            int hackleH = isSprinting ? 4 : 3;
            for (int t = 0; t < 4; t++)
            {
                float tx = (15f - stretch * 0.5f) + t * 3.8f;
                float ty = bodyY + 5.2f + (t >= 2 ? 0.8f : 0f);
                PixelArtShapes.FillTriangle(tex, tx - 1.5f, ty - 0.5f, tx + 2.2f, ty, tx - 0.8f, ty + hackleH, t >= 2 ? furHi : furMid);
                PixelDraw.SetPx(tex, Mathf.RoundToInt(tx - 0.5f), Mathf.RoundToInt(ty + hackleH - 0.5f), furRim);
            }

            // 4. Near-side muscular legs with gleaming claws
            DrawHoundLeg(tex, hipX - 0.5f, hipY, nearBackX, nearBackY, true, furDark, furMid, spikeSilver);
            DrawHoundLeg(tex, shX, shY, nearFrontX, nearFrontY, false, furDark, furHi, spikeSilver);

            // 5. Crimson spiked Inquisition iron collar
            int colX = 29 + stretch;
            int colY = bodyY + 2;
            PixelArtShapes.DrawTaperedLine(tex, colX - 1f, colY + 5f, colX + 2.5f, colY - 1f, 2.2f, 2.0f, collarDark);
            PixelArtShapes.DrawTaperedLine(tex, colX - 0.3f, colY + 5f, colX + 2.7f, colY - 0.5f, 1.3f, 1.2f, collarMid);
            PixelDraw.DrawLine(tex, colX, colY + 4, colX + 2, colY, collarHi, 1);
            PixelArtShapes.FillTriangle(tex, colX - 1f, colY + 6f, colX + 1.5f, colY + 5.5f, colX + 0.5f, colY + 9.5f, spikeSilver);
            PixelArtShapes.FillTriangle(tex, colX + 1.5f, colY + 3.5f, colX + 3f, colY + 2f, colX + 5.5f, colY + 4.5f, spikeSilver);
            PixelArtShapes.FillTriangle(tex, colX + 1.5f, colY - 0.5f, colX + 3.5f, colY - 1f, colX + 3.5f, colY - 4f, spikeSilver);
            PixelDraw.SetPx(tex, colX + 1, colY + 9, Color.white);
            PixelDraw.SetPx(tex, colX + 5, colY + 4, Color.white);

            // 6. Elongated snarling lupine skull, swept-back ears & ivory fangs (facing right)
            int hx = 32 + stretch;
            int hy = bodyY + 4 - (isSprinting ? 1 : 0);
            PixelArtShapes.FillShadedEllipse(tex, hx + 2.5f, hy + 3.2f, 4.3f, 3.3f, furDark, furMid, furHi);
            PixelArtShapes.FillTriangle(tex, hx - 1f, hy + 2f, hx + 2f, hy + 1f, hx - 1.5f, hy - 0.5f, furMid);

            // Swept-back jagged ears (flattened when sprinting)
            int earTilt = isSprinting ? -2 : 0;
            int earDrop = isSprinting ? 1 : 0;
            PixelArtShapes.FillTriangle(tex, hx - 0.5f, hy + 5.5f, hx + 2.5f, hy + 5.5f, hx - 3.5f + earTilt, hy + 10f - earDrop, furVoid);
            PixelArtShapes.FillTriangle(tex, hx + 0.5f, hy + 5.5f, hx + 3.8f, hy + 5.8f, hx - 1.5f + earTilt, hy + 10.5f - earDrop, furDark);
            PixelDraw.DrawLine(tex, hx + 1, hy + 6, hx - 1 + earTilt, hy + 10 - earDrop, furRim, 1);

            // Elongated upper snout & wet nose tip (max x = 44)
            PixelArtShapes.FillShadedTrapezoid(tex, hy + 1, hx + 5f, hx + 11.5f, hy + 5, hx + 4.5f, hx + 10.5f, furDark, furMid, furHi);
            PixelDraw.FillRect(tex, hx + 10, hy + 3, 2, 2, furVoid);
            PixelDraw.SetPx(tex, hx + 10, hy + 4, furRim);

            // Snarling crimson maw, lower jaw & sharp ivory fangs
            int jawDrop = isSprinting ? 2 : 1;
            PixelArtShapes.FillTriangle(tex, hx + 4.5f, hy + 1.5f, hx + 11f, hy + 1.8f, hx + 9.5f, hy - jawDrop, mawMid);
            PixelDraw.FillRect(tex, hx + 5, hy, 4, 2, mawDark);
            PixelArtShapes.DrawTaperedLine(tex, hx + 4f, hy + 0.5f, hx + 10.5f, hy - jawDrop, 1.2f, 0.7f, furVoid);
            PixelDraw.SetPx(tex, hx + 7, hy + 1, fangCol);
            PixelDraw.SetPx(tex, hx + 9, hy + 1, fangCol);
            PixelDraw.SetPx(tex, hx + 10, hy + 1, Color.white);
            PixelDraw.SetPx(tex, hx + 8, hy - jawDrop + 1, fangCol);

            // Razor-sharp lime-emerald tracker eye
            int eyeX = hx + 4;
            int eyeY = hy + 3;
            PixelDraw.FillRect(tex, eyeX, eyeY, 3, 2, limeDeep);
            PixelDraw.FillRect(tex, eyeX + 1, eyeY, 1, 2, limeGlow);
            PixelDraw.SetPx(tex, eyeX + 2, eyeY + 1, isSprinting ? Color.white : limeBright);

            PixelDraw.AddPixelOutline(tex, OutlineCol, 6);

            // 7. Post-outline lime eye glow & sprint speed wisps
            PixelDraw.AddRadialGlow(tex, eyeX + 1.5f, eyeY + 0.8f, isSprinting ? 3.4f : 2.2f, PixelDraw.Alpha(limeGlow, isSprinting ? 0.55f : 0.30f), 1.8f);
            if (isSprinting)
            {
                PixelArtShapes.DrawTaperedLine(tex, eyeX + 1f, eyeY + 1f, eyeX - 6f, eyeY + 2.5f, 0.9f, 0.4f, PixelDraw.Alpha(limeBright, 0.80f), true);
                PixelArtShapes.DrawTaperedLine(tex, eyeX - 1f, eyeY + 1.3f, eyeX - 8f, eyeY + 3.0f, 0.6f, 0.35f, PixelDraw.Alpha(limeGlow, 0.55f), true);
                int wispShift = f * 2;
                PixelArtShapes.DrawTaperedLine(tex, 18f - wispShift, bodyY + 8f, 4f, bodyY + 9f, 0.8f, 0.35f, PixelDraw.Alpha(limeGlow, 0.58f), true);
                PixelArtShapes.DrawTaperedLine(tex, 25f - wispShift, bodyY - 2f, 10f - wispShift * 0.5f, bodyY - 2f, 0.7f, 0.35f, PixelDraw.Alpha(limeBright, 0.52f), true);
                PixelArtShapes.DrawSparkle(tex, eyeX + 2, eyeY + 1, 2, Color.white, limeGlow);
            }

            Sprite sp = PixelDraw.ToSprite(tex, 28f, new Vector2(0.5f, 0.08f));
            SpriteCache[key] = sp;
            return sp;
        }

        private static void DrawHoundLeg(
            Texture2D tex, float jointX, float jointY, float pawX, float pawY,
            bool isHind, Color darkCol, Color midCol, Color clawCol)
        {
            float kneeX = Mathf.Lerp(jointX, pawX, 0.52f) + (isHind ? -2.2f : 1.6f);
            float kneeY = Mathf.Lerp(jointY, pawY, 0.48f) + (isHind ? 0.8f : -0.4f);
            PixelArtShapes.DrawTaperedLine(tex, jointX, jointY, kneeX, kneeY, isHind ? 2.5f : 2.1f, 1.3f, darkCol);
            PixelArtShapes.DrawTaperedLine(tex, jointX + 0.5f, jointY + 0.4f, kneeX + 0.4f, kneeY + 0.3f, isHind ? 1.5f : 1.2f, 0.8f, midCol);
            PixelArtShapes.DrawTaperedLine(tex, kneeX, kneeY, pawX, pawY, 1.3f, 0.95f, darkCol);
            PixelArtShapes.DrawTaperedLine(tex, kneeX + 0.4f, kneeY, pawX + 0.3f, pawY + 0.3f, 0.8f, 0.55f, midCol);

            int px = Mathf.RoundToInt(pawX);
            int py = Mathf.Max(7, Mathf.RoundToInt(pawY));
            PixelDraw.FillRect(tex, px - 1, py, 4, 2, darkCol);
            PixelDraw.SetPx(tex, px + 2, py, clawCol);
            PixelDraw.SetPx(tex, px + 3, py, clawCol);
        }

        // =====================================================================
        // 2. EXORCIST / EXORCISTE DE ZONE (44x54, ppu=28, pivot=(0.5, 0.08))
        // =====================================================================
        public static Sprite GetExorcistSprite(int frame, bool isCasting = false, int powerTier = 0)
        {
            int f = WrapIndex(frame, 4);
            int tier = Mathf.Clamp(powerTier, 0, 2);
            string key = $"exorcist_{f}_{isCasting}_t{tier}";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(44, 54);
            ExorcistPal p = ExorcistPal.Create();

            int bob = isCasting ? (f == 0 || f == 1 ? 1 : 0) : ((f == 1 || f == 3) ? 1 : 0);
            int hemShift = isCasting
                ? (f == 0 ? -1 : (f == 2 || f == 3 ? 2 : 0))
                : (f == 0 ? -1 : (f == 1 ? 1 : (f == 2 ? 2 : -2)));

            DrawGroundShadow(tex, 22f, 3.5f, 11.8f, 2.5f, 0.46f);

            // 1. Dark boots peeking beneath vestments (y >= 7)
            int lFootX = 15 + (f == 0 && !isCasting ? -1 : 0);
            int rFootX = 25 + (f == 2 && !isCasting ? 1 : 0);
            PixelDraw.FillRect(tex, lFootX, 7, 4, 3, p.RobeVoid);
            PixelDraw.FillRect(tex, rFootX, 7, 4, 3, p.RobeVoid);
            PixelDraw.SetPx(tex, lFootX + 1, 8, p.RobeDeep);
            PixelDraw.SetPx(tex, rFootX + 1, 8, p.RobeDeep);

            // 2. Sweeping ivory-slate cathedral vestments with crimson inner shadow & draped folds
            int hemY = 9 + bob;
            PixelArtShapes.FillTrapezoid(tex, hemY - 1, 12f + hemShift * 0.6f, 31f + hemShift * 0.6f, hemY + 2, 13f + hemShift * 0.5f, 30f + hemShift * 0.5f, p.CrimsonDeep);
            PixelDraw.FillRect(tex, 13 + hemShift / 2, hemY - 1, 18, 1, p.CrimsonMid);

            PixelArtShapes.FillShadedTrapezoid(tex, hemY, 10f + hemShift, 33f + hemShift, 23 + bob, 14f, 29f, p.RobeDark, p.RobeMid, p.RobeHi);
            PixelArtShapes.DrawDrapedFold(tex, 14 + hemShift / 2, hemY + 1, 22 + bob, p.RobeDeep, p.RobeSpec);
            PixelArtShapes.DrawDrapedFold(tex, 17 + hemShift / 3, hemY + 1, 22 + bob, p.RobeDark, p.RobeSpec);
            PixelArtShapes.DrawDrapedFold(tex, 26 + hemShift / 3, hemY + 1, 22 + bob, p.RobeDark, p.RobeHi);
            PixelArtShapes.DrawDrapedFold(tex, 29 + hemShift / 2, hemY + 1, 22 + bob, p.RobeDeep, p.RobeHi);
            PixelDraw.FillRect(tex, 11 + hemShift, hemY + 1, 22, 1, p.GoldMid);
            PixelDraw.FillRect(tex, 11 + hemShift, hemY, 22, 1, p.RobeDeep);
            if (tier >= 2)
            {
                // Luminous gold robe hem trim for Tier 2 Exorcist
                Color lumGold = PixelDraw.Hex("#fbbf24");
                PixelDraw.FillRect(tex, 11 + hemShift, hemY, 22, 2, lumGold);
                PixelDraw.FillRect(tex, 12 + hemShift, hemY + 1, 20, 1, p.GoldHi);
                PixelDraw.SetPx(tex, 15 + hemShift, hemY + 1, Color.white);
                PixelDraw.SetPx(tex, 28 + hemShift, hemY + 1, Color.white);
            }

            // Upper cassock & broad cathedral mantle (mozzetta)
            PixelArtShapes.FillShadedTrapezoid(tex, 22 + bob, 14f, 29f, 33 + bob, 12f, 31f, p.RobeDark, p.RobeMid, p.RobeHi);
            PixelArtShapes.FillShadedTrapezoid(tex, 27 + bob, 10f, 33f, 33 + bob, 13f, 30f, p.RobeDeep, p.RobeMid, p.RobeSpec);
            PixelDraw.FillRect(tex, 11, 27 + bob, 22, 1, p.CrimsonMid);
            PixelDraw.FillRect(tex, 12, 28 + bob, 20, 1, tier >= 2 ? PixelDraw.Hex("#fbbf24") : p.GoldMid);
            PixelArtShapes.DrawDrapedFold(tex, 14, 28 + bob, 32 + bob, p.RobeDark, p.RobeSpec);
            PixelArtShapes.DrawDrapedFold(tex, 29, 28 + bob, 32 + bob, p.RobeDeep, p.RobeHi);

            // 3. Gilded cathedral stole & ornate golden cross emblem
            PixelDraw.FillRect(tex, 19, hemY + 1, 6, 22, p.GoldDeep);
            PixelDraw.FillRect(tex, 20, hemY + 2, 4, 21, p.GoldMid);
            PixelDraw.FillRect(tex, 21, hemY + 2, 2, 20, p.GoldHi);
            PixelDraw.SetPx(tex, 20, hemY, p.GoldHi);
            PixelDraw.SetPx(tex, 22, hemY, p.GoldHi);
            PixelDraw.SetPx(tex, 23, hemY, p.GoldMid);

            int crossY = 25 + bob;
            PixelDraw.FillRect(tex, 17, crossY, 10, 2, p.GoldMid);
            PixelDraw.FillRect(tex, 18, crossY + 1, 8, 1, p.GoldHi);
            PixelDraw.FillRect(tex, 21, crossY - 2, 2, 7, p.GoldHi);
            PixelDraw.SetPx(tex, 17, crossY - 1, p.GoldDark);
            PixelDraw.SetPx(tex, 26, crossY - 1, p.GoldDark);
            PixelDraw.SetPx(tex, 21, crossY + 1, Color.white);
            PixelDraw.SetPx(tex, 22, crossY + 1, p.HolyBright);
            if (tier >= 1)
            {
                // Radiant cyan-white central cross for Tier 1+ Exorcist
                Color crossIce = PixelDraw.Hex("#e0f2fe");
                Color crossSky = PixelDraw.Hex("#7dd3fc");
                PixelDraw.FillRect(tex, 18, crossY, 8, 1, crossSky);
                PixelDraw.FillRect(tex, 18, crossY + 1, 8, 1, crossIce);
                PixelDraw.FillRect(tex, 21, crossY - 2, 2, 7, crossIce);
                PixelDraw.FillRect(tex, 21, crossY, 2, 2, Color.white);
            }

            // 4. Sculpted pointed cathedral cowl/hood & piercing holy cyan eyes
            int headY = 33 + bob;
            if (tier >= 2)
            {
                // Sacred cyan-gold halo arc drawn behind hood (alpha < 0.75 so outline hugs hood, not light)
                Color haloGold = PixelDraw.Hex("#fde047");
                Color haloCyan = PixelDraw.Hex("#38bdf8");
                PixelArtShapes.DrawArc(tex, 21.5f, headY + 9.2f, 11.4f, 8.8f, -15f, 195f, PixelDraw.Alpha(haloCyan, 0.70f), 1.35f, true);
                PixelArtShapes.DrawArc(tex, 21.5f, headY + 9.2f, 9.8f, 7.6f, -10f, 190f, PixelDraw.Alpha(haloGold, 0.74f), 0.95f, true);
            }
            PixelArtShapes.FillShadedTrapezoid(tex, headY, 13f, 30f, headY + 9, 14f, 29f, p.RobeDeep, p.RobeMid, p.RobeSpec);
            PixelArtShapes.FillShadedTrapezoid(tex, headY + 9, 14f, 29f, headY + 14, 18f, 25f, p.RobeDark, p.RobeHi, p.RobeSpec);
            int hoodLean = f == 1 ? 1 : (f == 3 ? -1 : 0);
            PixelArtShapes.FillTriangle(tex, 18f, headY + 13.5f, 25f, headY + 13.5f, 21.5f + hoodLean, headY + 17f, p.RobeHi);
            PixelDraw.DrawLine(tex, 18, headY + 14, 21 + hoodLean, headY + 17, p.RobeSpec, 1);

            PixelArtShapes.FillShadedEllipse(tex, 21.8f, headY + 5.2f, 5.4f, 5.0f, p.HoodShadow, p.HoodShadow, p.RobeVoid);
            PixelDraw.DrawLine(tex, 16, headY + 2, 16, headY + 9, p.RobeSpec, 1);
            PixelDraw.DrawLine(tex, 27, headY + 2, 27, headY + 9, p.RobeDeep, 1);
            if (tier >= 1)
            {
                // Luminous sky-blue hood embroidery along cowl rim & peak seams
                Color embCyan = PixelDraw.Hex("#38bdf8");
                Color embSky = PixelDraw.Hex("#7dd3fc");
                PixelDraw.DrawLine(tex, 15, headY + 2, 15, headY + 9, embCyan, 1);
                PixelDraw.DrawLine(tex, 28, headY + 2, 28, headY + 9, embCyan, 1);
                PixelDraw.SetPx(tex, 16, headY + 4, embSky);
                PixelDraw.SetPx(tex, 16, headY + 7, embSky);
                PixelDraw.SetPx(tex, 27, headY + 4, embSky);
                PixelDraw.SetPx(tex, 27, headY + 7, embSky);
                PixelDraw.DrawLine(tex, 15, headY + 9, 20 + hoodLean, headY + 15, embCyan, 1);
                PixelDraw.DrawLine(tex, 28, headY + 9, 23 + hoodLean, headY + 15, embCyan, 1);
                PixelDraw.SetPx(tex, 18, headY + 12, embSky);
                PixelDraw.SetPx(tex, 25, headY + 12, embSky);
            }

            int eyeY = headY + 5;
            bool flareEyes = isCasting && (f == 0 || f == 2);
            PixelDraw.FillRect(tex, 18, eyeY, 3, 2, p.HolyDeep);
            PixelDraw.FillRect(tex, 23, eyeY, 3, 2, p.HolyDeep);
            PixelDraw.FillRect(tex, 19, eyeY, 2, 2, p.HolyCyan);
            PixelDraw.FillRect(tex, 23, eyeY, 2, 2, p.HolyCyan);
            PixelDraw.SetPx(tex, 19, eyeY + 1, flareEyes ? Color.white : p.HolyBright);
            PixelDraw.SetPx(tex, 24, eyeY + 1, flareEyes ? Color.white : p.HolyBright);
            if (tier >= 2)
            {
                // Radiant white-cyan eyes for Tier 2 Exorcist
                Color radiantEye = PixelDraw.Hex("#f0f9ff");
                PixelDraw.FillRect(tex, 19, eyeY, 2, 2, radiantEye);
                PixelDraw.FillRect(tex, 23, eyeY, 2, 2, radiantEye);
                PixelDraw.SetPx(tex, 19, eyeY + 1, Color.white);
                PixelDraw.SetPx(tex, 24, eyeY + 1, Color.white);
            }

            // 5. Left arm holding clasped gilded grimoire/scripture with crimson bookmark ribbon
            int bookLift = isCasting && (f == 1 || f == 2) ? 2 : (f == 3 && !isCasting ? 1 : 0);
            int bookY = 18 + bob + bookLift;
            PixelArtShapes.DrawTaperedLine(tex, 12f, 29f + bob, 10f, bookY + 3f, 2.8f, 2.2f, p.RobeMid);
            PixelArtShapes.DrawTaperedLine(tex, 12f, 29.8f + bob, 10f, bookY + 3.8f, 1.6f, 1.2f, p.RobeHi);
            PixelDraw.FillRect(tex, 9, bookY + 2, 3, 1, p.GoldMid);
            PixelDraw.FillRect(tex, 6, bookY, 7, 8, p.GoldDeep);
            PixelDraw.FillRect(tex, 7, bookY + 1, 5, 6, p.CrimsonDeep);
            PixelDraw.FillRect(tex, 8, bookY + 2, 3, 4, p.GoldMid);
            PixelDraw.SetPx(tex, 9, bookY + 4, p.GoldHi);
            PixelDraw.FillRect(tex, 12, bookY + 1, 1, 6, p.RobeSpec);
            int ribbonSway = (f == 1 || f == 2) ? -1 : 0;
            PixelDraw.DrawLine(tex, 9, bookY, 8 + ribbonSway, bookY - 3, p.CrimsonMid, 1);
            PixelDraw.SetPx(tex, 8 + ribbonSway, bookY - 3, p.CrimsonHi);

            // 6. Right arm & radiant sacred crystal phial / holy-water censer
            DrawExorcistRightArm(tex, p, f, bob, isCasting, out int phialX, out int phialY);

            PixelDraw.AddPixelOutline(tex, OutlineCol, 6);

            // 7. Post-outline holy glow, arcane halo ring, splash arc & sacred runes
            DrawExorcistPostOutlineVfx(tex, p, f, bob, isCasting, eyeY, phialX, phialY, tier);

            Sprite sp = PixelDraw.ToSprite(tex, 28f, new Vector2(0.5f, 0.08f));
            SpriteCache[key] = sp;
            return sp;
        }

        private static void DrawExorcistRightArm(
            Texture2D tex, in ExorcistPal p, int f, int bob, bool isCasting, out int phialX, out int phialY)
        {
            if (!isCasting)
            {
                int hy = 22 + bob + (f == 1 ? 1 : (f == 3 ? -1 : 0));
                PixelArtShapes.DrawTaperedLine(tex, 31f, 29f + bob, 33f, hy + 1f, 2.7f, 2.2f, p.RobeMid);
                PixelArtShapes.DrawTaperedLine(tex, 31f, 29.8f + bob, 33f, hy + 1.8f, 1.5f, 1.1f, p.RobeSpec);
                PixelDraw.FillRect(tex, 32, hy, 3, 2, p.GoldMid);
                PixelArtShapes.FillShadedEllipse(tex, 34.5f, hy + 0.5f, 1.8f, 1.7f, p.HandShadow, p.HandMid, p.HandHi);
                phialX = 36;
                phialY = hy + 5;
                DrawSacredPhial(tex, p, phialX, phialY);
            }
            else if (f == 0)
            {
                // f=0: Raising glowing crystal phial high with consecration poise
                int hy = 36 + bob;
                PixelArtShapes.DrawTaperedLine(tex, 31f, 29f + bob, 33f, hy - 1f, 2.8f, 2.0f, p.RobeMid);
                PixelArtShapes.DrawTaperedLine(tex, 30.5f, 29.5f + bob, 32.5f, hy - 0.5f, 1.4f, 1.0f, p.RobeSpec);
                PixelDraw.FillRect(tex, 31, hy - 2, 4, 2, p.GoldMid);
                PixelArtShapes.FillShadedEllipse(tex, 33f, hy + 0.5f, 1.9f, 1.8f, p.HandShadow, p.HandMid, p.HandHi);
                phialX = 34;
                phialY = hy + 5;
                DrawSacredPhial(tex, p, phialX, phialY);
            }
            else if (f == 1)
            {
                // f=1: Forward arc swing, phial tilting forward
                int hy = 31 + bob;
                PixelArtShapes.DrawTaperedLine(tex, 31f, 29f + bob, 34f, hy, 2.7f, 2.0f, p.RobeMid);
                PixelArtShapes.DrawTaperedLine(tex, 31f, 29.8f + bob, 34f, hy + 0.8f, 1.5f, 1.1f, p.RobeSpec);
                PixelDraw.FillRect(tex, 33, hy - 1, 2, 3, p.GoldMid);
                PixelArtShapes.FillShadedEllipse(tex, 35.5f, hy, 1.8f, 1.8f, p.HandShadow, p.HandMid, p.HandHi);
                phialX = 37;
                phialY = hy + 2;
                PixelDraw.FillRect(tex, 36, hy + 1, 2, 2, p.GoldMid);
                PixelArtShapes.FillShadedEllipse(tex, phialX + 0.5f, phialY + 0.5f, 2.5f, 2.2f, p.HolyDeep, p.HolyCyan, p.HolyBright);
                PixelDraw.SetPx(tex, phialX + 1, phialY + 1, Color.white);
            }
            else if (f == 2)
            {
                // f=2: Full release -- arm extended forward, open blessing hand
                int hy = 26 + bob;
                PixelArtShapes.DrawTaperedLine(tex, 31f, 28f + bob, 35f, hy, 2.7f, 1.9f, p.RobeMid);
                PixelArtShapes.DrawTaperedLine(tex, 31f, 28.8f + bob, 35f, hy + 0.8f, 1.4f, 1.0f, p.RobeSpec);
                PixelDraw.FillRect(tex, 34, hy - 1, 2, 3, p.GoldMid);
                PixelArtShapes.FillShadedEllipse(tex, 36.5f, hy, 2.0f, 1.7f, p.HandShadow, p.HandMid, p.HandHi);
                PixelDraw.SetPx(tex, 38, hy + 1, p.HandHi);
                PixelDraw.FillRect(tex, 36, hy - 2, 2, 2, p.GoldDark);
                phialX = 38;
                phialY = hy;
            }
            else
            {
                // f=3: Graceful downward follow-through
                int hy = 20 + bob;
                PixelArtShapes.DrawTaperedLine(tex, 31f, 28f + bob, 34f, hy + 1f, 2.6f, 1.9f, p.RobeDark);
                PixelArtShapes.DrawTaperedLine(tex, 31f, 28.8f + bob, 34f, hy + 1.8f, 1.4f, 1.0f, p.RobeHi);
                PixelDraw.FillRect(tex, 33, hy, 2, 3, p.GoldMid);
                PixelArtShapes.FillShadedEllipse(tex, 35.5f, hy, 1.8f, 1.6f, p.HandShadow, p.HandMid, p.HandHi);
                PixelDraw.SetPx(tex, 36, hy - 2, p.HolyDeep);
                phialX = 37;
                phialY = hy + 2;
            }
        }

        private static void DrawSacredPhial(Texture2D tex, in ExorcistPal p, int cx, int cy)
        {
            PixelDraw.FillRect(tex, cx - 1, cy - 3, 3, 1, p.GoldDark);
            PixelDraw.FillRect(tex, cx - 1, cy + 3, 3, 1, p.GoldMid);
            PixelDraw.SetPx(tex, cx, cy + 4, p.GoldHi);
            PixelArtShapes.FillShadedEllipse(tex, cx + 0.2f, cy, 2.8f, 3.0f, p.HolyDeep, p.HolyCyan, p.HolyBright);
            PixelDraw.FillRect(tex, cx - 1, cy, 2, 2, p.HolyBright);
            PixelDraw.SetPx(tex, cx - 1, cy + 1, Color.white);
        }

        private static void DrawExorcistPostOutlineVfx(
            Texture2D tex, in ExorcistPal p, int f, int bob, bool isCasting, int eyeY, int phialX, int phialY, int tier)
        {
            if (tier >= 1)
            {
                // Subtle radiant cross gleam for Tier 1+ Exorcist
                PixelDraw.AddRadialGlow(tex, 21.5f, 26f + bob, 4.2f, PixelDraw.Alpha(PixelDraw.Hex("#7dd3fc"), 0.34f), 1.8f);
            }
            if (tier >= 2)
            {
                // Radiant white-cyan eye glow & halo crest sparkles for Tier 2 Exorcist
                Color haloGold = PixelDraw.Hex("#fde047");
                Color haloCyan = PixelDraw.Hex("#38bdf8");
                PixelDraw.AddRadialGlow(tex, 19.5f, eyeY + 0.5f, 2.8f, PixelDraw.Alpha(PixelDraw.Hex("#f0f9ff"), 0.50f), 1.7f);
                PixelDraw.AddRadialGlow(tex, 24.5f, eyeY + 0.5f, 2.8f, PixelDraw.Alpha(PixelDraw.Hex("#f0f9ff"), 0.50f), 1.7f);
                int haloTopY = Mathf.Min(52, 50 + bob);
                PixelArtShapes.DrawSparkle(tex, 11, 44 + bob, 1, Color.white, haloGold);
                PixelArtShapes.DrawSparkle(tex, 32, 44 + bob, 1, Color.white, haloGold);
                PixelDraw.BlendPx(tex, 21, haloTopY, PixelDraw.Alpha(haloGold, 0.90f));
                PixelDraw.BlendPx(tex, 22, haloTopY, PixelDraw.Alpha(haloCyan, 0.85f));
            }

            if (!isCasting)
            {
                float pulseR = (f == 1 || f == 2) ? 4.8f : 3.6f;
                PixelDraw.AddRadialGlow(tex, phialX, phialY, pulseR, PixelDraw.Alpha(p.HolyCyan, 0.42f), 1.8f);
                if (f == 2) PixelArtShapes.DrawSparkle(tex, phialX, phialY + 2, 2, Color.white, p.HolyBright);
                return;
            }

            PixelDraw.AddRadialGlow(tex, 19.5f, eyeY + 0.5f, 2.8f, PixelDraw.Alpha(p.HolyCyan, 0.48f), 1.8f);
            PixelDraw.AddRadialGlow(tex, 24.5f, eyeY + 0.5f, 2.8f, PixelDraw.Alpha(p.HolyCyan, 0.48f), 1.8f);

            if (f == 0)
            {
                // Consecration halo ring & sacred sparkles around raised phial
                PixelDraw.AddRadialGlow(tex, phialX, phialY, 6.2f, PixelDraw.Alpha(p.HolyCyan, 0.58f), 1.6f);
                PixelArtShapes.DrawRing(tex, phialX, phialY, 4.8f, 1.0f, PixelDraw.Alpha(p.HolyBright, 0.75f), true);
                PixelArtShapes.DrawRing(tex, phialX, phialY, 3.6f, 0.8f, PixelDraw.Alpha(p.GoldHi, 0.45f), true);
                PixelArtShapes.DrawSparkle(tex, phialX - 3, phialY + 3, 2, Color.white, p.HolyBright);
                PixelArtShapes.DrawSparkle(tex, phialX + 4, phialY + 2, 2, Color.white, p.GoldHi);
                PixelArtShapes.DrawSparkle(tex, phialX, phialY + 5, 2, Color.white, p.HolyCyan);
            }
            else if (f == 1)
            {
                // Forward swing arc & streaking luminous droplets
                PixelDraw.AddRadialGlow(tex, phialX + 1f, phialY, 5.2f, PixelDraw.Alpha(p.HolyCyan, 0.55f), 1.6f);
                PixelArtShapes.DrawArc(tex, 31f, 33f + bob, 7.5f, 7.2f, -15f, 75f, PixelDraw.Alpha(p.HolyBright, 0.72f), 1.0f, true);
                PixelArtShapes.DrawTaperedLine(tex, phialX + 1f, phialY + 1f, 42f, phialY + 4f, 1.1f, 0.45f, PixelDraw.Alpha(p.HolyBright, 0.88f), true);
                PixelArtShapes.DrawTaperedLine(tex, phialX + 1f, phialY - 1f, 41f, phialY - 3f, 0.9f, 0.4f, PixelDraw.Alpha(p.HolyCyan, 0.80f), true);
                PixelArtShapes.DrawSparkle(tex, 41, phialY + 3, 2, Color.white, p.HolyCyan);
            }
            else if (f == 2)
            {
                // Full release crescent splash arc of holy cyan-white water & sacred sparkles
                PixelDraw.AddRadialGlow(tex, 39f, 27f + bob, 6.5f, PixelDraw.Alpha(p.HolyCyan, 0.62f), 1.5f);
                PixelArtShapes.DrawArc(tex, 33f, 26f + bob, 8.8f, 9.2f, -52f, 58f, PixelDraw.Alpha(p.HolyCyan, 0.85f), 1.4f, true);
                PixelArtShapes.DrawArc(tex, 34f, 26f + bob, 7.6f, 8.0f, -44f, 50f, PixelDraw.Alpha(p.HolyBright, 0.92f), 0.9f, true);
                PixelDraw.SetPx(tex, 41, 33 + bob, Color.white);
                PixelDraw.SetPx(tex, 42, 31 + bob, p.HolyBright);
                PixelDraw.SetPx(tex, 42, 27 + bob, Color.white);
                PixelDraw.SetPx(tex, 41, 22 + bob, p.HolyBright);
                PixelDraw.SetPx(tex, 39, 19 + bob, p.HolyCyan);
                PixelArtShapes.DrawSparkle(tex, 40, 30 + bob, 3, Color.white, p.HolyCyan);
                PixelArtShapes.DrawSparkle(tex, 40, 23 + bob, 2, Color.white, p.GoldHi);
            }
            else
            {
                // Shimmering falling holy mist droplets & lingering sacred runes
                PixelDraw.AddRadialGlow(tex, 38f, 24f + bob, 5.0f, PixelDraw.Alpha(p.HolyCyan, 0.35f), 1.8f);
                PixelArtShapes.DrawSparkle(tex, 40, 29 + bob, 2, Color.white, p.HolyBright);
                PixelArtShapes.DrawSparkle(tex, 38, 22 + bob, 2, Color.white, p.GoldHi);
                PixelDraw.BlendPx(tex, 41, 25 + bob, PixelDraw.Alpha(p.HolyBright, 0.85f));
                PixelDraw.BlendPx(tex, 42, 23 + bob, PixelDraw.Alpha(p.HolyCyan, 0.75f));
                PixelDraw.BlendPx(tex, 39, 18 + bob, PixelDraw.Alpha(p.HolyBright, 0.80f));
                PixelDraw.BlendPx(tex, 41, 16 + bob, PixelDraw.Alpha(p.HolyDeep, 0.70f));
                PixelDraw.BlendPx(tex, 37, 26 + bob, PixelDraw.Alpha(p.HolyCyan, 0.65f));
            }
        }
    }
}
