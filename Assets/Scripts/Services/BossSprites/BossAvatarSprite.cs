using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Boss 4: L'Avatar de l'Aube - Final Seal Boss.
    /// 64x64 incandescent seraphic entity of rose-gold dawn with four sweeping feathered wings,
    /// concentric sacred halo with 4 orbiting star-motes, levitating alabaster-gold vestments,
    /// veiled angelic mask, and radiant judgment arcs.
    /// </summary>
    internal static class BossAvatarSprite
    {
        private static readonly Color AvatarOutline = PixelDraw.Hex("#2a0d24");

        private static readonly Color RoseAbyss = PixelDraw.Hex("#4c0524");
        private static readonly Color RoseDeep = PixelDraw.Hex("#9f1239");
        private static readonly Color RoseMid = PixelDraw.Hex("#e11d48");
        private static readonly Color CoralMid = PixelDraw.Hex("#fb7185");
        private static readonly Color RoseHi = PixelDraw.Hex("#fda4af");
        private static readonly Color RosePale = PixelDraw.Hex("#ffe4e6");

        private static readonly Color GoldShade = PixelDraw.Hex("#92400e");
        private static readonly Color GoldDark = PixelDraw.Hex("#d97706");
        private static readonly Color GoldMid = PixelDraw.Hex("#f59e0b");
        private static readonly Color GoldBright = PixelDraw.Hex("#facc15");
        private static readonly Color GoldHi = PixelDraw.Hex("#fef08a");

        private static readonly Color Alabaster = PixelDraw.Hex("#fef3c7");
        private static readonly Color WarmCore = PixelDraw.Hex("#fffbeb");
        private static readonly Color CoreWhite = PixelDraw.Hex("#ffffff");

        private static readonly int[] HoverWalk = { 0, 2, 3, 1 };
        private static readonly int[] UpLiftWalk = { -2, 2, 4, 1 };
        private static readonly int[] UpSpanWalk = { -1, 1, 2, 0 };
        private static readonly int[] LowLiftWalk = { 1, -1, -2, 0 };
        private static readonly int[] RibWalk = { -2, 0, 2, 0 };

        private static readonly int[] HoverAtk = { 1, 3, 4, 2 };
        private static readonly int[] UpLiftAtk = { 3, 6, 8, 5 };
        private static readonly int[] UpSpanAtk = { 1, 4, 5, 3 };
        private static readonly int[] LowLiftAtk = { 0, 2, 3, 1 };
        private static readonly int[] RibAtk = { -1, 1, 0, -1 };

        internal static void Draw(Texture2D tex, int f, bool attacking)
        {
            int frame = BossSpriteShared.Wrap4(f);
            const float cx = 32f;
            const int cxi = 32;

            int hover = attacking ? HoverAtk[frame] : HoverWalk[frame];
            int upperLift = attacking ? UpLiftAtk[frame] : UpLiftWalk[frame];
            int upperSpan = attacking ? UpSpanAtk[frame] : UpSpanWalk[frame];
            int lowerLift = attacking ? LowLiftAtk[frame] : LowLiftWalk[frame];
            int ribbonWave = attacking ? RibAtk[frame] : RibWalk[frame];

            // 1. Radiant golden-rose ground sigil & soft levitation shadow (y < 6)
            DrawGroundSigil(tex, cx, frame, attacking);

            // 2. Concentric sacred celestial halo behind head & shoulders
            float haloY = 41f + hover;
            DrawSacredHalo(tex, cx, haloY, frame, attacking);

            // 3. Four grand sweeping feathered seraphic wings (upper majestic + lower sweeping pairs)
            DrawSeraphWingPair(tex, cx, hover, upperLift, upperSpan, lowerLift, -1, attacking);
            DrawSeraphWingPair(tex, cx, hover, upperLift, upperSpan, lowerLift, 1, attacking);

            // 4. Levitating alabaster-gold core body & flowing rose-crimson/gold celestial ribbons
            DrawSeraphBodyAndRibbons(tex, cxi, hover, ribbonWave, frame, attacking);

            // 5. Seraphic arms (graceful hover -> raised celestial decree)
            DrawSeraphArms(tex, cxi, hover, frame, attacking, out int lPalmX, out int rPalmX, out int palmY);

            // 6. Faceless / veiled incandescent angelic visage & radiant crown-crest
            DrawAngelicVisage(tex, cxi, hover, frame, attacking, out int headTopY);

            // 7. Crisp plum-gold gothic outline on solid wings, core & halo (skipping ground sigil)
            PixelDraw.AddPixelOutline(tex, AvatarOutline, 6);

            // 8. Lavish post-outline celestial aura, 4 orbiting star-motes & judgment attack VFX
            DrawPostOutlineDawnVfx(tex, cx, haloY, hover, headTopY, lPalmX, rPalmX, palmY, frame, attacking);
        }

        private static void DrawGroundSigil(Texture2D tex, float cx, int frame, bool attacking)
        {
            BossSpriteShared.DrawGroundShadow(tex, cx, 3.2f, attacking ? 15.5f : 13.0f, 2.2f, 0.28f);
            float pulse = attacking ? (frame == 2 ? 0.50f : 0.36f) : (frame == 1 || frame == 2 ? 0.30f : 0.22f);
            float rx = attacking ? 15.0f : 12.0f;
            PixelDraw.AddRadialGlow(tex, cx, 3.8f, rx, PixelDraw.Alpha(GoldBright, pulse * 0.75f), 2.0f);
            PixelArtShapes.DrawArc(tex, cx, 3.4f, rx * 0.85f, 1.9f, 0f, 360f, PixelDraw.Alpha(RoseHi, pulse), 0.7f, true);
            PixelArtShapes.DrawArc(tex, cx, 3.4f, rx * 0.48f, 1.1f, 0f, 360f, PixelDraw.Alpha(GoldHi, pulse * 1.15f), 0.6f, true);
        }

        private static void DrawSacredHalo(Texture2D tex, float cx, float haloY, int frame, bool attacking)
        {
            float outerR = attacking ? (frame == 2 ? 13.8f : 13.0f) : 11.8f;
            float innerR = outerR - 3.2f;

            // Outer ornate golden solar ring & inner rose-gold mystic ring
            PixelArtShapes.DrawRing(tex, cx, haloY, outerR, 1.6f, GoldDark, false);
            PixelArtShapes.DrawRing(tex, cx, haloY, outerR, 0.95f, GoldBright, false);
            PixelArtShapes.DrawRing(tex, cx, haloY, outerR - 0.35f, 0.45f, GoldHi, false);
            PixelArtShapes.DrawRing(tex, cx, haloY, innerR, 1.0f, RoseMid, false);
            PixelArtShapes.DrawRing(tex, cx, haloY, innerR, 0.5f, RoseHi, false);

            // 4 cardinal gothic cross-beams (top, left, right, bottom-faint) clamped inside y <= 61
            int cxi = Mathf.RoundToInt(cx);
            int hyi = Mathf.RoundToInt(haloY);
            int topTip = Mathf.Min(61, Mathf.RoundToInt(haloY + outerR + 3.2f));
            int topBase = Mathf.Min(59, Mathf.RoundToInt(haloY + outerR - 1.5f));
            PixelArtShapes.FillTriangle(tex, cx - 1.8f, topBase, cx + 1.8f, topBase, cx, topTip, GoldBright);
            PixelDraw.DrawLine(tex, cxi, topBase, cxi, topTip, CoreWhite);

            int sideSpan = Mathf.RoundToInt(outerR + 3.0f);
            int sideBase = Mathf.RoundToInt(outerR - 1.5f);
            for (int dir = -1; dir <= 1; dir += 2)
            {
                float tipX = Mathf.Clamp(cx + dir * sideSpan, 3f, 60f);
                PixelArtShapes.FillTriangle(tex, cx + dir * sideBase, haloY - 1.5f, cx + dir * sideBase, haloY + 1.5f, tipX, haloY, GoldBright);
                PixelDraw.DrawLine(tex, cxi + dir * sideBase, hyi, Mathf.RoundToInt(tipX), hyi, GoldHi);
            }

            // Diagonal golden filigree ticks on outer ring
            for (int d = 0; d < 4; d++)
            {
                float ang = (45f + d * 90f) * Mathf.Deg2Rad;
                float tx0 = cx + Mathf.Cos(ang) * (innerR - 0.3f);
                float ty0 = haloY + Mathf.Sin(ang) * (innerR - 0.3f);
                float tx1 = cx + Mathf.Cos(ang) * (outerR + 1.2f);
                float ty1 = haloY + Mathf.Sin(ang) * (outerR + 1.2f);
                if (ty1 <= 60f)
                    PixelArtShapes.DrawTaperedLine(tex, tx0, ty0, tx1, ty1, 0.75f, 0.4f, GoldHi);
            }
        }

        private static void DrawSeraphWingPair(
            Texture2D tex, float cx, int hover, int upperLift, int upperSpan, int lowerLift, int dir, bool attacking)
        {
            // Lower sweeping seraphic wing (drawn behind upper wing)
            float lRootX = cx + dir * 4.5f;
            float lRootY = 28.5f + hover;
            float lTipX = Mathf.Clamp(cx + dir * (21f + upperSpan * 0.7f), 4f, 59f);
            float lTipY = Mathf.Clamp(17f + hover + lowerLift, 9f, 40f);
            float lMidX = Mathf.Lerp(lRootX, lTipX, 0.55f);
            float lMidY = lRootY - 3.5f + lowerLift * 0.5f;

            PixelArtShapes.FillTriangle(tex, lRootX, lRootY + 2f, lTipX, lTipY, lMidX - dir * 2f, lTipY - 4f, RoseAbyss);
            PixelArtShapes.FillTriangle(tex, lRootX, lRootY + 1.5f, lTipX - dir * 1f, lTipY + 1f, lMidX, lTipY - 2f, RoseDeep);

            for (int i = 0; i < 4; i++)
            {
                float t = i / 3f;
                float fx0 = Mathf.Lerp(lRootX + dir * 2f, lMidX + dir * 3f, t);
                float fy0 = Mathf.Lerp(lRootY - 1f, lMidY, t);
                float fx1 = Mathf.Clamp(Mathf.Lerp(cx + dir * 11f, lTipX, 0.32f + t * 0.68f), 4f, 59f);
                float fy1 = Mathf.Clamp(Mathf.Lerp(12f + hover, lTipY, t * 0.85f) - (1f - t) * 1.5f, 8f, 44f);
                PixelArtShapes.FillTriangle(tex, fx0, fy0 + 2.2f, fx0, fy0 - 1.5f, fx1, fy1, i >= 2 ? CoralMid : RoseMid);
                PixelArtShapes.DrawTaperedLine(tex, fx0, fy0 + 1.2f, fx1, fy1, 1.0f, 0.45f, i == 3 ? GoldHi : RoseHi);
                PixelDraw.SetPx(tex, Mathf.RoundToInt(fx1), Mathf.RoundToInt(fy1), CoreWhite);
            }
            PixelArtShapes.DrawTaperedLine(tex, lRootX, lRootY + 1.5f, lTipX, lTipY + 0.5f, 1.2f, 0.55f, GoldBright);

            // Upper majestic seraphic wing
            float uRootX = cx + dir * 4.5f;
            float uRootY = 34.5f + hover;
            float uArchX = Mathf.Clamp(cx + dir * (14f + upperSpan * 0.45f), 8f, 55f);
            float uArchY = Mathf.Clamp(43f + hover + upperLift * 0.7f, 34f, 58f);
            float uTipX = Mathf.Clamp(cx + dir * (23.5f + upperSpan), 4f, 59f);
            float uTipY = Mathf.Clamp(45f + hover + upperLift, 34f, 60f);

            PixelArtShapes.FillTriangle(tex, uRootX, uRootY + 2f, uArchX, uArchY, cx + dir * 16f, 27f + hover, RoseAbyss);
            PixelArtShapes.FillTriangle(tex, uRootX, uRootY + 2f, uTipX, uTipY, cx + dir * 18f, 31f + hover + upperLift * 0.3f, RoseDeep);
            PixelArtShapes.FillTriangle(tex, uRootX + dir * 1f, uRootY + 2.5f, uArchX, uArchY - 0.5f, cx + dir * 17f, 33f + hover + upperLift * 0.2f, RoseMid);

            // 5 sweeping sculpted primary feathers (rose -> coral -> burnished gold -> white-hot tips)
            for (int i = 0; i < 5; i++)
            {
                float t = i / 4f;
                float bx = Mathf.Lerp(uRootX + dir * 2.5f, uArchX + dir * 2f, t);
                float by = Mathf.Lerp(uRootY + 1.5f, uArchY - 1f, t);
                float tipX = Mathf.Clamp(Mathf.Lerp(cx + dir * 13f, uTipX, 0.25f + t * 0.75f), 4f, 59f);
                float tipY = Mathf.Clamp(Mathf.Lerp(26f + hover, uTipY, t * 0.95f) + (attacking ? 1.5f : 0f), 14f, 60f);

                PixelArtShapes.FillTriangle(tex, bx, by + 2.4f, bx - dir * 1.2f, by - 2.0f, tipX, tipY, i < 2 ? RoseMid : CoralMid);
                PixelArtShapes.DrawTaperedLine(tex, bx, by + 1.0f, tipX, tipY, 1.15f, 0.45f, i >= 3 ? GoldBright : RoseHi);
                PixelArtShapes.DrawTaperedLine(tex, Mathf.Lerp(bx, tipX, 0.72f), Mathf.Lerp(by, tipY, 0.72f), tipX, tipY,
                    0.75f, 0.35f, i >= 2 ? GoldHi : RosePale);
                PixelDraw.SetPx(tex, Mathf.RoundToInt(tipX), Mathf.RoundToInt(tipY), CoreWhite);
            }

            // Sculpted liquid-gold upper wing-crest arch
            PixelArtShapes.DrawTaperedLine(tex, uRootX, uRootY + 2.2f, uArchX, uArchY, 1.8f, 1.3f, GoldDark);
            PixelArtShapes.DrawTaperedLine(tex, uRootX, uRootY + 2.6f, uArchX, uArchY + 0.5f, 1.2f, 0.9f, GoldBright);
            PixelArtShapes.DrawTaperedLine(tex, uArchX, uArchY + 0.4f, uTipX, uTipY, 1.1f, 0.5f, GoldHi);
            PixelDraw.SetPx(tex, Mathf.RoundToInt(uArchX), Mathf.RoundToInt(uArchY + 1f), CoreWhite);
        }

        private static void DrawSeraphBodyAndRibbons(Texture2D tex, int cx, int hover, int ribbonWave, int frame, bool attacking)
        {
            // Flowing luminous lower light-trail ribbons (floating cleanly above y = 7, no feet)
            int rBaseY = 17 + hover;
            for (int dir = -1; dir <= 1; dir += 2)
            {
                float wave = dir < 0 ? ribbonWave : -ribbonWave;
                PixelArtShapes.DrawTaperedLine(tex, cx + dir * 4.5f, rBaseY, cx + dir * 7.5f + wave, 9 + hover, 2.2f, 0.55f, RoseDeep);
                PixelArtShapes.DrawTaperedLine(tex, cx + dir * 4.0f, rBaseY, cx + dir * 6.8f + wave, 9.5f + hover, 1.2f, 0.4f, CoralMid);
                PixelArtShapes.DrawTaperedLine(tex, cx + dir * 2.2f, rBaseY, cx + dir * 3.5f - wave * 0.5f, 8 + hover, 1.8f, 0.45f, GoldBright);
            }
            int centerTailY = Mathf.Max(7, 7 + hover);
            PixelArtShapes.FillTriangle(tex, cx - 3.2f, rBaseY + 2, cx + 3.2f, rBaseY + 2, cx + ribbonWave * 0.6f, centerTailY, GoldHi);
            PixelArtShapes.FillTriangle(tex, cx - 1.8f, rBaseY + 2, cx + 1.8f, rBaseY + 2, cx + ribbonWave * 0.5f, centerTailY + 2, CoreWhite);

            // Flowing rose-crimson ceremonial hip-mantle & incandescent alabaster-gold torso
            PixelArtShapes.FillShadedTrapezoid(tex, 15 + hover, cx - 6.5f, cx + 6.5f, 26 + hover, cx - 4.8f, cx + 4.8f, RoseAbyss, RoseDeep, CoralMid);
            PixelArtShapes.FillTrapezoid(tex, 16 + hover, cx - 4.2f, cx + 4.2f, 26 + hover, cx - 3.4f, cx + 3.4f, GoldMid);
            PixelArtShapes.FillTrapezoid(tex, 17 + hover, cx - 2.5f, cx + 2.5f, 26 + hover, cx - 2.2f, cx + 2.2f, Alabaster);

            PixelArtShapes.FillShadedTrapezoid(tex, 25 + hover, cx - 4.8f, cx + 4.8f, 37 + hover, cx - 6.8f, cx + 6.8f, GoldDark, GoldBright, Alabaster);
            PixelArtShapes.FillShadedTrapezoid(tex, 26 + hover, cx - 3.4f, cx + 3.4f, 36 + hover, cx - 4.8f, cx + 4.8f, GoldHi, WarmCore, CoreWhite);

            // Ornate liquid-gold chevron waist sash
            PixelArtShapes.FillTriangle(tex, cx - 5.5f, 26 + hover, cx + 5.5f, 26 + hover, cx, 21.5f + hover, GoldDark);
            PixelArtShapes.FillTriangle(tex, cx - 4.5f, 25.5f + hover, cx + 4.5f, 25.5f + hover, cx, 22.5f + hover, GoldHi);
            PixelDraw.SetPx(tex, cx, 24 + hover, RoseMid);

            // Incandescent Sacred Chest Star-Core
            float starY = 32f + hover;
            float starR = (attacking && frame == 2) ? 3.2f : 2.3f;
            PixelDraw.FillCircle(tex, cx, starY, starR, CoralMid);
            PixelDraw.FillCircle(tex, cx, starY, starR * 0.72f, GoldHi);
            PixelDraw.FillCircle(tex, cx, starY, starR * 0.45f, CoreWhite);
            int syi = 32 + hover;
            PixelDraw.SetPx(tex, cx, syi + 3, CoreWhite);
            PixelDraw.SetPx(tex, cx, syi - 3, CoreWhite);
            PixelDraw.SetPx(tex, cx - 3, syi, CoreWhite);
            PixelDraw.SetPx(tex, cx + 3, syi, CoreWhite);

            // Sculpted celestial golden shoulder-mantle wings
            for (int dir = -1; dir <= 1; dir += 2)
            {
                PixelArtShapes.FillShadedEllipse(tex, cx + dir * 6.5f, 36f + hover, 3.2f, 2.2f, GoldShade, GoldBright, GoldHi);
                PixelDraw.SetPx(tex, cx + dir * 7, 37 + hover, CoreWhite);
            }
        }

        private static void DrawSeraphArms(
            Texture2D tex, int cx, int hover, int frame, bool attacking, out int lPalmX, out int rPalmX, out int palmY)
        {
            int shY = 35 + hover;
            if (!attacking)
            {
                int armDrift = frame == 1 || frame == 2 ? 1 : 0;
                lPalmX = cx - 12;
                rPalmX = cx + 12;
                palmY = 26 + hover + armDrift;
                for (int dir = -1; dir <= 1; dir += 2)
                {
                    int px = dir < 0 ? lPalmX : rPalmX;
                    PixelArtShapes.DrawTaperedLine(tex, cx + dir * 6.5f, shY, px, palmY, 2.0f, 1.2f, GoldBright);
                    PixelArtShapes.DrawTaperedLine(tex, cx + dir * 6.0f, shY + 0.5f, px, palmY + 0.5f, 1.0f, 0.6f, WarmCore);
                    PixelArtShapes.FillTriangle(tex, cx + dir * 9f, 30 + hover, px, palmY, cx + dir * 11f, 20 + hover, RoseMid);
                    PixelArtShapes.DrawTaperedLine(tex, px, palmY, cx + dir * 11f, 20 + hover, 0.7f, 0.4f, GoldHi);
                    PixelDraw.FillCircle(tex, px, palmY, 1.4f, CoreWhite);
                }
                return;
            }

            // Arms raised in celestial judgment decree across f=0..3
            int[] spanOff = { 12, 15, 16, 14 };
            int[] yOff = { 35, 41, 45, 39 };
            lPalmX = cx - spanOff[frame];
            rPalmX = cx + spanOff[frame];
            palmY = Mathf.Min(54, yOff[frame] + hover);
            float orbR = frame == 2 ? 2.8f : 2.1f;

            for (int dir = -1; dir <= 1; dir += 2)
            {
                int px = dir < 0 ? lPalmX : rPalmX;
                PixelArtShapes.DrawTaperedLine(tex, cx + dir * 6.5f, shY, px, palmY, 2.1f, 1.3f, GoldHi);
                PixelArtShapes.DrawTaperedLine(tex, cx + dir * 6.0f, shY + 0.5f, px, palmY + 0.5f, 1.0f, 0.7f, CoreWhite);
                PixelArtShapes.FillTriangle(tex, cx + dir * 9f, shY - 1, px - dir, palmY - 1, px - dir * 2, palmY - 9, CoralMid);
                PixelDraw.FillCircle(tex, px, palmY + 1, orbR, GoldHi);
                PixelDraw.FillCircle(tex, px, palmY + 1, orbR * 0.58f, CoreWhite);
            }
        }

        private static void DrawAngelicVisage(Texture2D tex, int cx, int hover, int frame, bool attacking, out int headTopY)
        {
            int headCy = 42 + hover;

            // Luminous veiled golden-alabaster seraphic helm / mask
            PixelArtShapes.FillShadedEllipse(tex, cx, headCy, 4.6f, 5.7f, GoldDark, GoldHi, CoreWhite);
            PixelArtShapes.FillShadedEllipse(tex, cx, headCy + 0.2f, 3.3f, 4.4f, Alabaster, WarmCore, CoreWhite);
            PixelDraw.DrawLine(tex, cx - 4, headCy - 2, cx - 3, headCy + 3, GoldMid);
            PixelDraw.DrawLine(tex, cx + 4, headCy - 2, cx + 3, headCy + 3, GoldDark);
            PixelDraw.DrawLine(tex, cx, headCy - 3, cx, headCy + 4, CoralMid);
            PixelDraw.SetPx(tex, cx, headCy + 1, CoreWhite);
            PixelDraw.SetPx(tex, cx, headCy + 2, GoldHi);

            // Serene blazing white-gold eyes
            bool flare = attacking && (frame == 1 || frame == 2);
            BossSpriteShared.DrawGlowingEye(tex, cx - 3, headCy, CoreWhite, GoldHi, CoralMid, flare);
            BossSpriteShared.DrawGlowingEye(tex, cx + 2, headCy, CoreWhite, GoldHi, CoralMid, flare);

            // Radiant crown-crest perched atop helm (safely bounded y <= 58)
            int crestBase = headCy + 5;
            headTopY = Mathf.Min(58, crestBase + 5);
            PixelArtShapes.FillTriangle(tex, cx - 2.2f, crestBase, cx + 2.2f, crestBase, cx, headTopY, GoldBright);
            PixelDraw.DrawLine(tex, cx, crestBase, cx, headTopY, CoreWhite);
            PixelArtShapes.DrawTaperedLine(tex, cx - 2.5f, crestBase - 0.5f, cx - 5.5f, crestBase + 3f, 0.95f, 0.4f, GoldHi);
            PixelArtShapes.DrawTaperedLine(tex, cx + 2.5f, crestBase - 0.5f, cx + 5.5f, crestBase + 3f, 0.95f, 0.4f, GoldHi);
            PixelDraw.SetPx(tex, cx, crestBase + 1, RoseMid);
        }

        private static void DrawPostOutlineDawnVfx(
            Texture2D tex, float cx, float haloY, int hover, int headTopY, int lPalmX, int rPalmX, int palmY, int frame, bool attacking)
        {
            int cxi = Mathf.RoundToInt(cx);

            // Lavish golden-rose seraphic ambient glow
            PixelDraw.AddRadialGlow(tex, cx, 32f + hover, attacking ? (frame == 2 ? 20f : 16f) : 13.5f,
                PixelDraw.Alpha(GoldHi, attacking ? (frame == 2 ? 0.42f : 0.30f) : 0.22f), 2.1f);
            PixelDraw.AddRadialGlow(tex, cx, haloY, attacking ? 14f : 10f,
                PixelDraw.Alpha(CoralMid, attacking ? 0.36f : 0.24f), 1.9f);

            // 4 Orbiting Star-Motes rotating cleanly across f = 0, 1, 2, 3
            float orbitR = attacking ? (frame == 2 ? 15.8f : 14.8f) : 13.2f;
            float baseAng = frame * 90f + 22f;
            for (int i = 0; i < 4; i++)
            {
                float ang = (baseAng + i * 90f) * Mathf.Deg2Rad;
                float mx = Mathf.Clamp(cx + Mathf.Cos(ang) * orbitR, 2f, 61f);
                float my = Mathf.Clamp(haloY + Mathf.Sin(ang) * orbitR, 8f, 61f);
                Color moteGlow = (i & 1) == 0 ? GoldHi : RoseHi;
                PixelDraw.AddRadialGlow(tex, mx, my, attacking ? 3.8f : 2.8f, PixelDraw.Alpha(moteGlow, 0.65f), 1.7f);
                if (i == 0 || (attacking && i == 2))
                    PixelArtShapes.DrawSparkle(tex, Mathf.RoundToInt(mx), Mathf.RoundToInt(my), attacking ? 3 : 2, CoreWhite, moteGlow);
                else
                    PixelDraw.FillCircle(tex, mx, my, 1.0f, CoreWhite);
            }

            if (!attacking)
            {
                if (frame == 1 || frame == 2)
                    PixelArtShapes.DrawSparkle(tex, cxi, 32 + hover, frame == 2 ? 3 : 2, CoreWhite, GoldHi);
                if (frame == 0 || frame == 2)
                    PixelArtShapes.DrawSparkle(tex, cxi, headTopY, 2, CoreWhite, RoseHi);
                return;
            }

            // Radiant palm glows & 4-frame celestial judgment attack sequence
            float palmGlowR = frame == 2 ? 8.5f : 6.0f;
            PixelDraw.AddRadialGlow(tex, lPalmX, palmY + 1f, palmGlowR, PixelDraw.Alpha(GoldHi, 0.62f), 1.7f);
            PixelDraw.AddRadialGlow(tex, rPalmX, palmY + 1f, palmGlowR, PixelDraw.Alpha(GoldHi, 0.62f), 1.7f);

            if (frame == 0)
            {
                PixelArtShapes.DrawRing(tex, cx, 32f + hover, 6.2f, 0.9f, PixelDraw.Alpha(GoldHi, 0.72f), true);
                PixelArtShapes.DrawRing(tex, lPalmX, palmY + 1f, 4.0f, 0.75f, PixelDraw.Alpha(RoseHi, 0.68f), true);
                PixelArtShapes.DrawRing(tex, rPalmX, palmY + 1f, 4.0f, 0.75f, PixelDraw.Alpha(RoseHi, 0.68f), true);
                PixelArtShapes.DrawSparkle(tex, cxi, 32 + hover, 3, CoreWhite, GoldHi);
            }
            else if (frame == 1)
            {
                PixelArtShapes.DrawArc(tex, cx, 34f + hover, 17.5f, 15.0f, 115f, 225f, PixelDraw.Alpha(CoralMid, 0.85f), 1.3f, true);
                PixelArtShapes.DrawArc(tex, cx, 34f + hover, 17.5f, 15.0f, -45f, 65f, PixelDraw.Alpha(CoralMid, 0.85f), 1.3f, true);
                PixelArtShapes.DrawArc(tex, cx, 35f + hover, 14.5f, 12.5f, 125f, 215f, PixelDraw.Alpha(GoldHi, 0.82f), 0.95f, true);
                PixelArtShapes.DrawArc(tex, cx, 35f + hover, 14.5f, 12.5f, -35f, 55f, PixelDraw.Alpha(GoldHi, 0.82f), 0.95f, true);
                PixelArtShapes.DrawSparkle(tex, cxi, 32 + hover, 4, CoreWhite, GoldHi);
                PixelArtShapes.DrawSparkle(tex, lPalmX, palmY + 1, 3, CoreWhite, RoseHi);
                PixelArtShapes.DrawSparkle(tex, rPalmX, palmY + 1, 3, CoreWhite, RoseHi);
            }
            else if (frame == 2)
            {
                PixelArtShapes.DrawRing(tex, cx, haloY, 16.5f, 1.1f, PixelDraw.Alpha(GoldHi, 0.78f), true);
                PixelArtShapes.DrawArc(tex, cx, 34f + hover, 19.0f, 16.5f, 105f, 235f, PixelDraw.Alpha(RoseHi, 0.90f), 1.4f, true);
                PixelArtShapes.DrawArc(tex, cx, 34f + hover, 19.0f, 16.5f, -55f, 75f, PixelDraw.Alpha(RoseHi, 0.90f), 1.4f, true);
                PixelArtShapes.DrawArc(tex, cx, 34f + hover, 16.5f, 14.5f, 115f, 225f, PixelDraw.Alpha(CoreWhite, 0.78f), 0.95f, true);
                PixelArtShapes.DrawArc(tex, cx, 34f + hover, 16.5f, 14.5f, -45f, 65f, PixelDraw.Alpha(CoreWhite, 0.78f), 0.95f, true);
                PixelArtShapes.DrawSparkle(tex, cxi, 32 + hover, 6, CoreWhite, GoldHi);
                PixelArtShapes.DrawSparkle(tex, cxi, Mathf.Min(60, headTopY + 1), 5, CoreWhite, RoseHi);
                PixelArtShapes.DrawSparkle(tex, lPalmX, palmY + 1, 4, CoreWhite, GoldHi);
                PixelArtShapes.DrawSparkle(tex, rPalmX, palmY + 1, 4, CoreWhite, GoldHi);
            }
            else
            {
                PixelArtShapes.DrawRing(tex, cx, haloY, 15.2f, 0.85f, PixelDraw.Alpha(RoseHi, 0.52f), true);
                PixelArtShapes.DrawSparkle(tex, cxi, 32 + hover, 3, CoreWhite, GoldBright);
                int[] sx = { 9, 16, 22, 42, 48, 55 };
                int[] sy = { 29, 19, 13, 14, 21, 31 };
                for (int i = 0; i < sx.Length; i++)
                {
                    Color sc = (i & 1) == 0 ? GoldHi : RoseHi;
                    PixelDraw.AddRadialGlow(tex, sx[i], sy[i], 2.8f, PixelDraw.Alpha(sc, 0.58f), 1.8f);
                    PixelDraw.SetPx(tex, sx[i], sy[i], CoreWhite);
                }
            }
        }
    }
}
