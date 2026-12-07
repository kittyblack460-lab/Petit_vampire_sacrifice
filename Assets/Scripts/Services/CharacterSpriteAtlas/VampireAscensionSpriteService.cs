using UnityEngine;
using static CrimsonCampus.CharacterSpriteCommon;
using static CrimsonCampus.VampireSpriteWings;
using static CrimsonCampus.VampireSpriteHair;

namespace CrimsonCampus
{
    public enum VampireAscensionPose
    {
        Levitate,
        SlamDown,
        FallenArmUp,
        BloodPool,
        BloodRiseHand,
        BloodReform,
        RebornStand
    }

    /// <summary>
    /// Procedural pixel-art sprites (48x52, ppu=25, pivot=(0.5, 0.10)) for the vampire's
    /// self-sacrifice Ascension (levitate -> slammed onto floor leaving one arm raised up)
    /// and next-run resurrection from a crimson blood pool.
    /// </summary>
    internal static class VampireAscensionSpriteService
    {
        private const int CanvasW = 48;
        private const int CanvasH = 52;
        private const float SpritePpu = 25f;
        private static readonly Vector2 SpritePivot = new Vector2(0.5f, 0.10f);

        private static readonly Color BloodDeep = PixelDraw.Hex("#4c0519");
        private static readonly Color BloodDark = PixelDraw.Hex("#881337");
        private static readonly Color BloodMid = PixelDraw.Hex("#be123c");
        private static readonly Color BloodBright = PixelDraw.Hex("#e11d48");
        private static readonly Color BloodHi = PixelDraw.Hex("#fb7185");
        private static readonly Color BloodGlow = PixelDraw.Hex("#fff1f2");
        private static readonly Color GoldSoft = PixelDraw.Hex("#fde047");

        public static Sprite GetVampireAscensionSprite(
            VampireAscensionPose pose,
            int frame,
            bool hasHair,
            bool hasEyes,
            bool hasFangs,
            bool hasCape,
            bool hasRose,
            bool hasWings,
            bool hasKingCrown = false,
            bool hasRoyalCape = false,
            bool hasGoldenGothic = false,
            VampireAppearance appearance = default)
        {
            int maxFrames = GetPoseFrameCount(pose);
            int f = WrapIndex(frame, maxFrames);
            ResolvedVampireAppearance resolved = VampireSpriteAppearanceOverlay.Resolve(
                hasHair, hasEyes, hasCape, hasKingCrown, hasRoyalCape, hasGoldenGothic, appearance);
            bool effCape = resolved.EffectiveCape;
            bool effEyes = resolved.EffectiveEyes;

            string key = $"vamp_asc_{pose}_{f}_{hasHair}_{effEyes}_{hasFangs}_{effCape}_{hasRose}_{hasWings}_{resolved.KeySuffix}";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            int texH = resolved.TallCanvas ? 56 : CanvasH;
            Texture2D tex = PixelDraw.CreateBlank(CanvasW, texH);
            VampireSpritePalette p = resolved.Palette;

            switch (pose)
            {
                case VampireAscensionPose.Levitate:
                    DrawLevitate(tex, f, hasHair, effEyes, hasFangs, effCape, hasRose, hasWings, in resolved);
                    break;
                case VampireAscensionPose.SlamDown:
                    DrawSlamDown(tex, f, hasHair, effEyes, effCape, hasWings, in p);
                    break;
                case VampireAscensionPose.FallenArmUp:
                    DrawFallenArmUp(tex, f, hasHair, effEyes, effCape, hasRose, hasWings, in p);
                    break;
                case VampireAscensionPose.BloodPool:
                    DrawBloodPoolOnly(tex, f);
                    break;
                case VampireAscensionPose.BloodRiseHand:
                    DrawBloodRiseHand(tex, f, in p);
                    break;
                case VampireAscensionPose.BloodReform:
                    DrawBloodReform(tex, f, hasHair, effEyes, hasFangs, effCape, hasRose, hasWings, in resolved);
                    break;
                case VampireAscensionPose.RebornStand:
                    DrawRebornStand(tex, f, hasHair, effEyes, hasFangs, effCape, hasRose, hasWings, in resolved);
                    break;
            }

            PixelDraw.AddPixelOutline(tex, OutlineCol, 4);
            float pivotY = resolved.TallCanvas ? (SpritePivot.y * CanvasH / texH) : SpritePivot.y;
            Sprite sp = PixelDraw.ToSprite(tex, SpritePpu, new Vector2(SpritePivot.x, pivotY));
            SpriteCache[key] = sp;
            return sp;
        }

        private static int GetPoseFrameCount(VampireAscensionPose pose)
        {
            switch (pose)
            {
                case VampireAscensionPose.Levitate: return 3;
                case VampireAscensionPose.SlamDown: return 2;
                case VampireAscensionPose.FallenArmUp: return 3;
                case VampireAscensionPose.BloodPool: return 2;
                case VampireAscensionPose.BloodRiseHand: return 2;
                case VampireAscensionPose.BloodReform: return 3;
                case VampireAscensionPose.RebornStand: return 2;
                default: return 1;
            }
        }

        // =====================================================================
        // 1. LIGHT LEVITATION (floating gently upward, cape & hair billowing)
        // =====================================================================
        private static void DrawLevitate(
            Texture2D tex, int f,
            bool hasHair, bool hasEyes, bool hasFangs, bool hasCape, bool hasRose, bool hasWings,
            in ResolvedVampireAppearance resolved)
        {
            VampireSpritePalette p = resolved.Palette;
            int bob = f == 1 ? 2 : (f == 2 ? 1 : 0);
            int cx = 24;
            int sway = f == 1 ? 1 : (f == 2 ? -1 : 0);

            // Soft crimson-gold ethereal levitation aura wisps (alpha < 0.70 so outline skips them)
            PixelDraw.FillEllipse(tex, cx, 24 + bob, 14.5f, 16.5f, PixelDraw.Alpha(BloodBright, 0.18f), true);
            PixelDraw.FillEllipse(tex, cx, 24 + bob, 9.5f, 12.5f, PixelDraw.Alpha(GoldSoft, 0.14f), true);

            // Rising energy ribbons flanking floating body
            for (int side = -1; side <= 1; side += 2)
            {
                int rx = cx + side * (12 + (f == 1 ? 1 : 0));
                for (int dy = 0; dy < 16; dy++)
                {
                    int py = 8 + bob + dy;
                    int ox = Mathf.RoundToInt(Mathf.Sin((dy + f * 3) * 0.45f) * 1.4f);
                    float a = Mathf.Sin((dy / 15f) * Mathf.PI) * 0.55f;
                    PixelDraw.BlendPx(tex, rx + ox, py, PixelDraw.Alpha(dy % 3 == 0 ? GoldSoft : BloodHi, a));
                }
            }

            // Wings (if unlocked) spread gently behind
            if (hasWings)
            {
                DrawCenteredWings(tex, cx, 25 + bob, f == 1 ? 3 : 1);
            }

            // Floating billowing cape flaring downward and outward
            if (hasCape)
            {
                for (int row = 0; row < 18; row++)
                {
                    int y = 9 + bob + row;
                    float t = row / 17f;
                    int halfW = Mathf.RoundToInt(Mathf.Lerp(13f, 8.5f, t)) + (row < 6 ? (f == 1 ? 1 : 0) : 0);
                    int x0 = cx - halfW + Mathf.RoundToInt(sway * (1f - t));
                    int w = halfW * 2;
                    PixelDraw.FillRect(tex, x0, y, w, 1, p.CapeInMid);
                    PixelDraw.FillRect(tex, x0, y, 2, 1, p.CapeOuterMid);
                    PixelDraw.FillRect(tex, x0 + w - 2, y, 2, 1, p.CapeOuterDark);
                    PixelDraw.SetPx(tex, x0 + 2, y, p.CapeInHi);
                    PixelDraw.SetPx(tex, x0 + w - 3, y, p.CapeInDark);
                    if (row == 0 && (resolved.HasRoyalCape || resolved.EffectiveGolden) && !resolved.MonochromeBowSuit)
                        PixelDraw.FillRect(tex, x0 + 1, y, w - 2, 1, p.GoldMid);
                }
                Color clasp = resolved.MonochromeBowSuit ? p.CoatHi : p.GoldMid;
                PixelDraw.SetPx(tex, cx - 8, 27 + bob, clasp);
                PixelDraw.SetPx(tex, cx + 7, 27 + bob, clasp);
            }

            // Dangling weightless legs & pointed boots (toes drooping downward)
            int lFootY = 8 + bob;
            int rFootY = 9 + bob + (f == 2 ? 1 : 0);
            // Left dangling leg
            PixelDraw.FillRect(tex, cx - 5, lFootY + 1, 4, 8, p.BootMid);
            PixelDraw.FillRect(tex, cx - 5, lFootY + 1, 1, 8, p.BootDark);
            PixelDraw.FillRect(tex, cx - 3, lFootY + 2, 1, 6, p.BootHi);
            PixelDraw.FillRect(tex, cx - 5, lFootY - 1, 4, 3, p.BootDark); // pointed toe down
            PixelDraw.SetPx(tex, cx - 4, lFootY, p.BootHi);
            // Right dangling leg (slightly bent/higher)
            PixelDraw.FillRect(tex, cx + 1, rFootY + 1, 4, 7, p.BootMid);
            PixelDraw.FillRect(tex, cx + 4, rFootY + 1, 1, 7, p.BootDark);
            PixelDraw.FillRect(tex, cx + 2, rFootY + 2, 1, 5, p.BootHi);
            PixelDraw.FillRect(tex, cx + 1, rFootY - 1, 4, 3, p.BootDark);
            PixelDraw.SetPx(tex, cx + 2, rFootY, p.BootHi);

            // Tailored gothic coat torso (centered at cx=24, y=16..28 + bob)
            DrawTorsoAt(tex, cx, 16 + bob, hasCape, hasRose, in resolved, armsRaisedOrFlung: true);

            // Weightless arms drifting lightly outward & upward
            int armLift = f == 1 ? 2 : (f == 2 ? 1 : 0);
            // Left arm drifting out-left
            PixelDraw.DrawLine(tex, cx - 8, 25 + bob, cx - 13, 21 + bob + armLift, p.CoatMid, 3);
            PixelDraw.DrawLine(tex, cx - 8, 26 + bob, cx - 13, 22 + bob + armLift, p.CoatHi, 1);
            PixelDraw.FillRect(tex, cx - 15, 20 + bob + armLift, 2, 2, p.CravatLight); // cuff
            PixelDraw.FillRect(tex, cx - 17, 19 + bob + armLift, 3, 2, p.SkinMid); // pale hand
            PixelDraw.SetPx(tex, cx - 18, 20 + bob + armLift, p.SkinHi);
            // Right arm drifting out-right
            PixelDraw.DrawLine(tex, cx + 7, 25 + bob, cx + 12, 21 + bob + armLift, p.CoatMid, 3);
            PixelDraw.DrawLine(tex, cx + 7, 26 + bob, cx + 12, 22 + bob + armLift, p.CoatHi, 1);
            PixelDraw.FillRect(tex, cx + 13, 20 + bob + armLift, 2, 2, p.CravatLight);
            PixelDraw.FillRect(tex, cx + 14, 19 + bob + armLift, 3, 2, p.SkinMid);
            PixelDraw.SetPx(tex, cx + 17, 20 + bob + armLift, p.SkinHi);

            // Collar + Head tilted slightly up with glowing transcendent eyes
            DrawCollarAndHeadAt(tex, cx, 28 + bob, hasHair, true, hasFangs, hasCape, true, in resolved);
        }

        // =====================================================================
        // 2. SLAMMED / PUSHED DOWN ONTO THE FLOOR
        // =====================================================================
        private static void DrawSlamDown(
            Texture2D tex, int f,
            bool hasHair, bool hasEyes, bool hasCape, bool hasWings,
            in VampireSpritePalette p)
        {
            int cx = 24;
            if (f == 0)
            {
                // Frame 0: Pushed violently downward! Downward pressure streaks + cape whipping UP!
                for (int i = -2; i <= 2; i++)
                {
                    int lx = cx + i * 5;
                    for (int dy = 0; dy < 14; dy++)
                    {
                        float a = Mathf.Lerp(0.12f, 0.72f, dy / 13f);
                        PixelDraw.BlendPx(tex, lx, 34 + dy, PixelDraw.Alpha(i == 0 ? GoldSoft : BloodBright, a));
                        PixelDraw.BlendPx(tex, lx + 1, 34 + dy, PixelDraw.Alpha(BloodDark, a * 0.65f));
                    }
                }

                // Cape whipping upward behind shoulders from rapid downward force
                if (hasCape)
                {
                    for (int row = 0; row < 15; row++)
                    {
                        int y = 24 + row;
                        float t = row / 14f;
                        int halfW = Mathf.RoundToInt(Mathf.Lerp(9f, 14f, t));
                        PixelDraw.FillRect(tex, cx - halfW, y, halfW * 2, 1, p.CapeInMid);
                        PixelDraw.FillRect(tex, cx - halfW, y, 2, 1, p.CapeOuterMid);
                        PixelDraw.FillRect(tex, cx + halfW - 2, y, 2, 1, p.CapeOuterDark);
                    }
                }
                if (hasWings)
                {
                    DrawCenteredWings(tex, cx, 26, 6);
                }

                // Bent/tucked boots being forced down
                PixelDraw.FillRect(tex, cx - 7, 10, 5, 6, p.BootMid);
                PixelDraw.FillRect(tex, cx - 8, 9, 6, 2, p.BootDark);
                PixelDraw.FillRect(tex, cx + 2, 10, 5, 6, p.BootMid);
                PixelDraw.FillRect(tex, cx + 2, 9, 6, 2, p.BootDark);

                // Compressed torso pitched forward
                PixelDraw.FillRect(tex, cx - 8, 15, 16, 10, p.CoatMid);
                PixelDraw.FillRect(tex, cx - 8, 15, 2, 10, p.CoatDark);
                PixelDraw.FillRect(tex, cx + 6, 15, 2, 10, p.CoatDark);
                PixelDraw.FillRect(tex, cx - 3, 18, 6, 5, p.CravatLight);
                PixelDraw.FillRect(tex, cx - 1, 18, 2, 4, p.RubyMid);

                // Arms thrown upward as body is pushed down
                PixelDraw.DrawLine(tex, cx - 8, 23, cx - 13, 30, p.CoatMid, 3);
                PixelDraw.FillRect(tex, cx - 15, 30, 3, 3, p.SkinMid);
                PixelDraw.DrawLine(tex, cx + 7, 23, cx + 13, 31, p.CoatMid, 3);
                PixelDraw.FillRect(tex, cx + 12, 31, 3, 3, p.SkinMid);

                // Head pressed down low between shoulders
                DrawRoundedHead(tex, cx - 7, 23, 14, 10, p.SkinMid, p.SkinShade, p.SkinHi);
                PixelDraw.FillRect(tex, cx - 5, 26, 3, 2, p.RubyMid);
                PixelDraw.FillRect(tex, cx + 2, 26, 3, 2, p.RubyMid);
                // Swept hair flying up
                PixelDraw.FillRect(tex, cx - 8, 31, 16, 5, p.HairMid);
                PixelDraw.FillRect(tex, cx - 6, 35, 12, 3, p.HairDark);
                PixelDraw.FillRect(tex, cx - 4, 33, 5, 1, p.HairHi);
            }
            else
            {
                // Frame 1: Impact squash flat onto the floor + shock burst!
                DrawGroundShadow(tex, cx, 7.5f, 18.5f, 4.0f, 0.55f);
                // Impact crimson/stone splash arcs
                PixelDraw.FillEllipse(tex, cx, 8.5f, 19.5f, 4.5f, PixelDraw.Alpha(BloodBright, 0.40f), true);
                for (int side = -1; side <= 1; side += 2)
                {
                    PixelDraw.DrawLine(tex, cx + side * 14, 9, cx + side * 20, 14, PixelDraw.Alpha(BloodHi, 0.75f));
                    PixelDraw.DrawLine(tex, cx + side * 12, 11, cx + side * 17, 17, PixelDraw.Alpha(GoldSoft, 0.65f));
                }

                // Cape splayed wide flat on the floor
                if (hasCape)
                {
                    PixelDraw.FillEllipse(tex, cx, 9.5f, 17.0f, 4.6f, p.CapeOuterMid);
                    PixelDraw.FillEllipse(tex, cx, 9.8f, 13.5f, 3.2f, p.CapeInMid);
                    PixelDraw.FillEllipse(tex, cx, 9.2f, 9.5f, 2.0f, p.CapeInDark);
                }

                // Squashed horizontal body slamming onto floor
                PixelDraw.FillRect(tex, 9, 7, 8, 4, p.BootDark);
                PixelDraw.FillRect(tex, 10, 8, 6, 2, p.BootMid);
                PixelDraw.FillRect(tex, 16, 7, 14, 6, p.CoatMid);
                PixelDraw.FillRect(tex, 16, 7, 14, 2, p.CoatDark);
                PixelDraw.FillRect(tex, 20, 11, 5, 2, p.CravatLight);
                PixelDraw.FillRect(tex, 29, 7, 9, 8, p.SkinMid);
                PixelDraw.FillRect(tex, 31, 11, 8, 4, p.HairMid);
                PixelDraw.FillRect(tex, 33, 13, 5, 2, p.HairHi);

                // Right arm bouncing upward from impact!
                PixelDraw.DrawLine(tex, 25, 12, 26, 23, p.CoatMid, 3);
                PixelDraw.FillRect(tex, 25, 23, 3, 2, p.CravatLight);
                PixelDraw.FillRect(tex, 25, 25, 3, 4, p.SkinMid);
                PixelDraw.SetPx(tex, 25, 29, p.SkinHi);
                PixelDraw.SetPx(tex, 27, 29, p.SkinHi);
            }
        }

        // =====================================================================
        // 3. COLLAPSED ON THE FLOOR WITH ONE ARM LEFT RAISED UP
        // =====================================================================
        private static void DrawFallenArmUp(
            Texture2D tex, int f,
            bool hasHair, bool hasEyes, bool hasCape, bool hasRose, bool hasWings,
            in VampireSpritePalette p)
        {
            // Spreading blood pool beneath the fallen vampire (grows across frames 0 -> 1 -> 2)
            float poolRx = f == 0 ? 12.5f : (f == 1 ? 16.5f : 19.5f);
            float poolRy = f == 0 ? 3.2f : (f == 1 ? 4.4f : 5.4f);
            PixelDraw.FillEllipse(tex, 24f, 8.2f, poolRx, poolRy, BloodDeep);
            PixelDraw.FillEllipse(tex, 24f, 8.4f, poolRx * 0.80f, poolRy * 0.78f, BloodDark);
            PixelDraw.FillEllipse(tex, 24.5f, 8.7f, poolRx * 0.56f, poolRy * 0.55f, BloodMid);
            if (f >= 1)
            {
                PixelDraw.FillEllipse(tex, 28f, 9.2f, 4.2f, 1.4f, PixelDraw.Alpha(BloodBright, 0.75f), true);
                PixelDraw.FillEllipse(tex, 18f, 7.6f, 3.6f, 1.1f, PixelDraw.Alpha(BloodBright, 0.65f), true);
            }

            // Wings folded limp on ground if unlocked
            if (hasWings)
            {
                PixelDraw.FillEllipse(tex, 21f, 11.5f, 8.5f, 3.2f, PixelDraw.Hex("#5c0922"));
                PixelDraw.DrawLine(tex, 14, 12, 23, 14, PixelDraw.Hex("#200516"), 2);
                PixelDraw.DrawLine(tex, 23, 14, 29, 11, PixelDraw.Hex("#200516"), 2);
            }

            // Spread velvet cape draped across the floor around the fallen vampire
            if (hasCape)
            {
                PixelDraw.FillEllipse(tex, 22f, 9.6f, 14.5f, 4.2f, p.CapeOuterMid);
                PixelDraw.FillEllipse(tex, 21f, 10.0f, 11.5f, 2.9f, p.CapeInMid);
                PixelDraw.FillRect(tex, 12, 8, 18, 2, p.CapeOuterDark);
                PixelDraw.SetPx(tex, 18, 11, p.CapeInHi);
                PixelDraw.SetPx(tex, 25, 11, p.GoldMid);
            }

            // Stretched legs & boots lying flat to the left (x = 7..17, y = 7..12)
            PixelDraw.FillRect(tex, 7, 8, 5, 4, p.BootDark);
            PixelDraw.FillRect(tex, 8, 9, 4, 2, p.BootMid);
            PixelDraw.SetPx(tex, 9, 10, p.BootHi);
            PixelDraw.FillRect(tex, 11, 7, 7, 5, p.BootMid);
            PixelDraw.FillRect(tex, 11, 7, 7, 1, p.BootDark);
            PixelDraw.FillRect(tex, 12, 10, 5, 1, p.BootHi);
            PixelDraw.SetPx(tex, 14, 9, p.Silver);

            // Collapsed torso lying sideways on the floor (x = 17..29, y = 7..14)
            PixelDraw.FillRect(tex, 17, 7, 13, 7, p.CoatMid);
            PixelDraw.FillRect(tex, 17, 7, 13, 2, p.CoatDark);
            PixelDraw.FillRect(tex, 19, 12, 10, 2, p.CoatHi);
            // Waist belt vertical across lying torso
            PixelDraw.FillRect(tex, 19, 7, 2, 7, hasCape ? p.RubyDark : p.CoatDark);
            PixelDraw.FillRect(tex, 19, 10, 2, 2, p.GoldMid);
            // Cravat & ruby near chest
            PixelDraw.FillRect(tex, 26, 9, 4, 4, p.CravatLight);
            PixelDraw.FillRect(tex, 27, 10, 2, 2, p.RubyMid);
            if (hasRose)
            {
                PixelDraw.FillRect(tex, 24, 11, 2, 2, p.RubyHi);
                PixelDraw.SetPx(tex, 23, 12, PixelDraw.Hex("#22c55e"));
            }

            // Other arm collapsed limp on the floor in front
            PixelDraw.FillRect(tex, 27, 6, 7, 2, p.CoatDark);
            PixelDraw.FillRect(tex, 34, 6, 3, 2, p.SkinShade);

            // Head resting sideways on the floor to the right (x = 30..39, y = 7..16)
            DrawRoundedHead(tex, 30, 8, 9, 8, p.SkinMid, p.SkinShade, p.SkinHi);
            // Half-closed / fading eyes on sideways face
            Color eyeCol = hasEyes ? (f == 2 ? p.RubyDark : p.RubyMid) : PixelDraw.Hex("#1e1b2e");
            PixelDraw.FillRect(tex, 32, 11, 2, 1, eyeCol);
            PixelDraw.FillRect(tex, 35, 10, 2, 1, eyeCol);
            if (f == 0 && hasEyes) PixelDraw.SetPx(tex, 33, 11, p.RubyHi);

            // Swept hair resting & splayed on the ground behind/around head
            PixelDraw.FillRect(tex, 32, 14, 8, 3, p.HairMid);
            PixelDraw.FillRect(tex, 36, 9, 5, 7, p.HairMid);
            PixelDraw.FillRect(tex, 38, 8, 4, 6, p.HairDark);
            PixelDraw.FillRect(tex, 34, 15, 4, 1, p.HairHi);
            if (hasHair)
            {
                PixelDraw.FillRect(tex, 39, 7, 4, 5, p.HairDark);
                PixelDraw.SetPx(tex, 37, 14, p.HairSpec);
                PixelDraw.SetPx(tex, 40, 11, p.HairHi);
            }

            // === THE ICONIC RAISED ARM REACHING STRAIGHT UP FROM THE FLOOR ===
            int trembleX = f == 1 ? 1 : 0;
            int handTopY = f == 0 ? 35 : (f == 1 ? 36 : 34);
            int armBaseX = 25;
            int armX = 25 + trembleX;

            // Shoulder & upper coat sleeve rising straight up (y = 13..28)
            PixelDraw.DrawLine(tex, armBaseX, 13, armX, 27, p.CoatMid, 4);
            PixelDraw.DrawLine(tex, armBaseX - 1, 14, armX - 1, 26, p.CoatDark, 1);
            PixelDraw.DrawLine(tex, armBaseX + 1, 15, armX + 1, 27, p.CoatHi, 1);

            // Crisp white aristocratic cuff at wrist (y = 28..29)
            PixelDraw.FillRect(tex, armX - 2, 28, 5, 2, p.CravatLight);
            PixelDraw.SetPx(tex, armX - 2, 28, p.CravatShade);
            PixelDraw.SetPx(tex, armX + 2, 28, p.CravatShade);

            // Pale slender vampire hand & outstretched reaching fingers (y = 30..handTopY)
            PixelDraw.FillRect(tex, armX - 1, 30, 4, 4, p.SkinMid);
            PixelDraw.SetPx(tex, armX - 1, 30, p.SkinShade);
            PixelDraw.SetPx(tex, armX + 1, 32, p.SkinHi);
            // Thumb reaching slightly left
            PixelDraw.FillRect(tex, armX - 3, 31, 2, 2, p.SkinMid);
            PixelDraw.SetPx(tex, armX - 3, 33, p.SkinHi);
            // Four slender reaching fingers pointing skyward
            PixelDraw.FillRect(tex, armX - 1, 34, 1, handTopY - 33, p.SkinHi);
            PixelDraw.FillRect(tex, armX + 0, 34, 1, handTopY - 32, p.SkinHi);
            PixelDraw.FillRect(tex, armX + 1, 34, 1, handTopY - 33, p.SkinMid);
            PixelDraw.FillRect(tex, armX + 2, 33, 1, handTopY - 33, p.SkinShade);

            // Rising crimson & golden soul motes floating upward from the outstretched hand
            int moteShift = f * 3;
            PixelDraw.BlendPx(tex, armX, Mathf.Min(49, handTopY + 3 + moteShift), PixelDraw.Alpha(GoldSoft, 0.85f));
            PixelDraw.BlendPx(tex, armX - 3, Mathf.Min(49, handTopY + 5 + (moteShift / 2)), PixelDraw.Alpha(BloodHi, 0.75f));
            PixelDraw.BlendPx(tex, armX + 3, Mathf.Min(49, handTopY + 2 + moteShift), PixelDraw.Alpha(BloodBright, 0.78f));
            if (f >= 1)
            {
                PixelDraw.BlendPx(tex, armX - 1, Mathf.Min(49, handTopY + 8), PixelDraw.Alpha(GoldSoft, 0.65f));
                PixelDraw.BlendPx(tex, armX + 2, Mathf.Min(49, handTopY + 10), PixelDraw.Alpha(BloodHi, 0.55f));
            }
        }

        // =====================================================================
        // 4. NEXT RUN: BUBBLING CRIMSON BLOOD POOL
        // =====================================================================
        private static void DrawBloodPoolOnly(Texture2D tex, int f)
        {
            float pulse = f == 1 ? 1.5f : 0f;
            DrawBloodPoolBase(tex, 24f, 9.5f, 15.5f + pulse, 4.8f + pulse * 0.35f, f);

            // Bubbling crimson domes & popping blood splashes
            int b1x = f == 0 ? 19 : 21;
            int b2x = f == 0 ? 28 : 26;
            PixelDraw.FillCircle(tex, b1x, 11 + f, 2.3f, BloodBright);
            PixelDraw.SetPx(tex, b1x - 1, 12 + f, BloodGlow);
            PixelDraw.FillCircle(tex, b2x, 10 + (1 - f), 1.9f, BloodMid);
            PixelDraw.SetPx(tex, b2x, 11 + (1 - f), BloodHi);

            // Rising crimson droplets & eerie glow over pool
            PixelDraw.FillEllipse(tex, 24f, 12f, 10f, 3.8f, PixelDraw.Alpha(BloodBright, 0.28f), true);
            PixelDraw.SetPx(tex, 24, 15 + f * 3, BloodHi);
            PixelDraw.SetPx(tex, 20, 17 + (1 - f) * 2, BloodBright);
            PixelDraw.SetPx(tex, 29, 16 + f * 2, BloodHi);
        }

        // =====================================================================
        // 5. NEXT RUN: BLOOD-DRENCHED ARM BURSTING UP OUT OF THE BLOOD POOL
        // =====================================================================
        private static void DrawBloodRiseHand(Texture2D tex, int f, in VampireSpritePalette p)
        {
            DrawBloodPoolBase(tex, 24f, 9.5f, 17.0f, 5.2f, f);

            // Erupting splash crown at pool center
            PixelDraw.FillEllipse(tex, 24f, 12.2f, 6.5f, 2.8f, BloodMid);
            PixelDraw.FillEllipse(tex, 24f, 12.6f, 4.5f, 2.0f, BloodBright);

            int reach = f == 0 ? 24 : 33;
            int armX = 24;

            // Rising forearm drenched in dripping scarlet blood
            int wristY = reach - 6;
            if (wristY > 11)
            {
                PixelDraw.FillRect(tex, armX - 2, 11, 5, wristY - 11, p.CoatDark);
                PixelDraw.FillRect(tex, armX - 1, 12, 3, wristY - 12, BloodDark);
                PixelDraw.FillRect(tex, armX, 13, 2, wristY - 13, BloodBright);
                // Wet crimson cuff
                PixelDraw.FillRect(tex, armX - 2, wristY, 5, 2, BloodHi);
                PixelDraw.SetPx(tex, armX, wristY + 1, p.CravatLight);
            }

            // Pale hand emerging from blood, fingers clawing/reaching skyward
            int palmY = Mathf.Max(13, reach - 4);
            PixelDraw.FillRect(tex, armX - 2, palmY, 5, 4, p.SkinMid);
            PixelDraw.FillRect(tex, armX - 2, palmY, 2, 3, BloodBright); // blood coating palm edge
            PixelDraw.SetPx(tex, armX + 1, palmY + 2, p.SkinHi);
            // Thumb + outstretched fingers
            PixelDraw.FillRect(tex, armX - 3, palmY + 1, 2, 2, BloodMid);
            PixelDraw.FillRect(tex, armX - 2, palmY + 4, 1, 3, BloodHi);
            PixelDraw.FillRect(tex, armX - 1, palmY + 4, 1, 4, p.SkinHi);
            PixelDraw.FillRect(tex, armX + 0, palmY + 4, 1, 4, BloodBright);
            PixelDraw.FillRect(tex, armX + 1, palmY + 4, 1, 3, p.SkinMid);
            PixelDraw.FillRect(tex, armX + 2, palmY + 3, 1, 3, BloodMid);

            // Dripping blood trails falling off the hand back into the pool
            PixelDraw.DrawLine(tex, armX - 3, palmY, armX - 4, 12, BloodBright);
            PixelDraw.DrawLine(tex, armX + 3, palmY + 1, armX + 4, 13, BloodMid);
            PixelDraw.SetPx(tex, armX - 6, 16 + f * 3, BloodHi);
            PixelDraw.SetPx(tex, armX + 6, 18 + f * 2, BloodBright);
            PixelDraw.SetPx(tex, armX + 1, reach + 3, BloodGlow);
        }

        // =====================================================================
        // 6. NEXT RUN: RESURRECTING & REFORMING OUT OF SWIRLING BLOOD
        // =====================================================================
        private static void DrawBloodReform(
            Texture2D tex, int f,
            bool hasHair, bool hasEyes, bool hasFangs, bool hasCape, bool hasRose, bool hasWings,
            in ResolvedVampireAppearance resolved)
        {
            VampireSpritePalette p = resolved.Palette;
            int cx = 24;
            // Pool shrinks slightly as blood coalesces into the vampire's body
            float poolRx = f == 0 ? 17.5f : (f == 1 ? 15.0f : 12.0f);
            float poolRy = f == 0 ? 5.2f : (f == 1 ? 4.2f : 3.2f);
            DrawBloodPoolBase(tex, cx, 9.2f, poolRx, poolRy, f);

            if (f == 0)
            {
                // Frame 0: Surging crimson blood pillar + head & shoulders emerging, eyes blazing!
                for (int row = 0; row < 20; row++)
                {
                    int y = 10 + row;
                    float t = row / 19f;
                    int halfW = Mathf.RoundToInt(Mathf.Lerp(11f, 6.5f, t) + Mathf.Sin(row * 0.7f) * 1.4f);
                    PixelDraw.FillRect(tex, cx - halfW, y, halfW * 2, 1, row % 3 == 0 ? BloodBright : BloodMid);
                    PixelDraw.FillRect(tex, cx - halfW, y, 2, 1, BloodDark);
                    PixelDraw.FillRect(tex, cx + halfW - 2, y, 2, 1, BloodDark);
                    if (row > 4) PixelDraw.SetPx(tex, cx - halfW + 3, y, BloodHi);
                }

                // Head emerging at y = 22..32 tinted with living blood
                DrawRoundedHead(tex, cx - 7, 22, 14, 10, PixelDraw.Hex("#f5b8c6"), BloodMid, BloodHi);
                // Glowing ruby/white eyes igniting!
                PixelDraw.FillRect(tex, cx - 5, 26, 3, 2, BloodGlow);
                PixelDraw.SetPx(tex, cx - 4, 26, BloodBright);
                PixelDraw.FillRect(tex, cx + 2, 26, 3, 2, BloodGlow);
                PixelDraw.SetPx(tex, cx + 3, 26, BloodBright);
                // Hair silhouette dripping blood (respecting custom hairstyle)
                VampireSpriteAppearanceOverlay.StampHairFront(
                    tex, cx, 22, hasHair, BloodDeep, p.HairDark, BloodBright, BloodHi, resolved.HairStyleId);

                // Swirling scarlet splash arcs
                PixelDraw.DrawLine(tex, cx - 10, 14, cx - 15, 24, BloodBright, 2);
                PixelDraw.DrawLine(tex, cx + 10, 14, cx + 15, 25, BloodBright, 2);
            }
            else if (f == 1)
            {
                // Frame 1: Torso & arms risen out of blood; flesh & velvet solidifying while blood cascades down!
                if (hasWings) DrawCenteredWings(tex, cx, 22, 1);

                // Lower blood vortex column around waist/legs
                for (int row = 0; row < 12; row++)
                {
                    int y = 9 + row;
                    int halfW = Mathf.RoundToInt(Mathf.Lerp(12f, 8.5f, row / 11f));
                    PixelDraw.FillRect(tex, cx - halfW, y, halfW * 2, 1, row % 2 == 0 ? BloodMid : BloodDark);
                    PixelDraw.SetPx(tex, cx - halfW + 2, y, BloodBright);
                    PixelDraw.SetPx(tex, cx + halfW - 3, y, BloodHi);
                }

                if (hasCape)
                {
                    for (int row = 0; row < 12; row++)
                    {
                        int y = 14 + row;
                        int halfW = Mathf.RoundToInt(Mathf.Lerp(12f, 9f, row / 11f));
                        PixelDraw.FillRect(tex, cx - halfW, y, halfW * 2, 1, p.CapeInMid);
                        PixelDraw.FillRect(tex, cx - halfW, y, 2, 1, p.CapeOuterMid);
                        PixelDraw.FillRect(tex, cx + halfW - 2, y, 2, 1, p.CapeOuterDark);
                    }
                }

                DrawTorsoAt(tex, cx, 15, hasCape, hasRose, in resolved, armsRaisedOrFlung: true);

                // Arms rising outward as blood streams off sleeves
                PixelDraw.DrawLine(tex, cx - 8, 24, cx - 12, 19, p.CoatMid, 3);
                PixelDraw.FillRect(tex, cx - 14, 17, 3, 3, p.SkinMid);
                PixelDraw.DrawLine(tex, cx - 13, 16, cx - 13, 11, BloodBright); // blood dripping down
                PixelDraw.DrawLine(tex, cx + 7, 24, cx + 12, 19, p.CoatMid, 3);
                PixelDraw.FillRect(tex, cx + 11, 17, 3, 3, p.SkinMid);
                PixelDraw.DrawLine(tex, cx + 13, 16, cx + 13, 11, BloodBright);

                // Head mostly solidified with crimson sheen & blazing eyes
                DrawCollarAndHeadAt(tex, cx, 26, hasHair, true, hasFangs, hasCape, true, in resolved);

                // Cascading blood streaks across coat
                PixelDraw.DrawLine(tex, cx - 5, 22, cx - 6, 12, BloodBright);
                PixelDraw.DrawLine(tex, cx + 4, 21, cx + 5, 11, BloodHi);
            }
            else
            {
                // Frame 2: Almost fully standing over shrinking blood pool, crimson droplets shedding off!
                DrawStandingVampireBody(tex, cx, 0, hasHair, true, hasFangs, hasCape, hasRose, hasWings, true, in resolved);

                // Last blood strands dripping from coat hem & sleeves into pool
                PixelDraw.DrawLine(tex, cx - 10, 18, cx - 11, 10, BloodBright);
                PixelDraw.DrawLine(tex, cx + 10, 18, cx + 11, 10, BloodBright);
                PixelDraw.SetPx(tex, cx - 7, 13, BloodHi);
                PixelDraw.SetPx(tex, cx + 6, 12, BloodHi);
                PixelDraw.FillEllipse(tex, cx, 10f, 11f, 3.0f, PixelDraw.Alpha(BloodBright, 0.35f), true);
            }
        }

        // =====================================================================
        // 7. NEXT RUN: REBORN HEROIC STANCE (empowered, glowing eyes)
        // =====================================================================
        private static void DrawRebornStand(
            Texture2D tex, int f,
            bool hasHair, bool hasEyes, bool hasFangs, bool hasCape, bool hasRose, bool hasWings,
            in ResolvedVampireAppearance resolved)
        {
            int cx = 24;
            int bob = f == 1 ? 1 : 0;

            DrawGroundShadow(tex, cx, 7.2f, hasCape ? 10.8f : 9.0f, 2.6f, 0.46f);
            // Fading crimson rebirth ripple at feet
            PixelDraw.FillEllipse(tex, cx, 7.8f, f == 0 ? 11.5f : 8.5f, 2.6f, PixelDraw.Alpha(BloodBright, f == 0 ? 0.36f : 0.18f), true);

            DrawStandingVampireBody(tex, cx, bob, hasHair, hasEyes || f == 0, hasFangs, hasCape, hasRose, hasWings, f == 0, in resolved);

            // Subtle golden-crimson rebirth sparks
            PixelDraw.BlendPx(tex, cx - 13, 24 + bob * 2, PixelDraw.Alpha(GoldSoft, 0.80f));
            PixelDraw.BlendPx(tex, cx + 13, 28 + bob * 2, PixelDraw.Alpha(BloodHi, 0.80f));
            PixelDraw.BlendPx(tex, cx - 9, 39 + bob, PixelDraw.Alpha(BloodBright, 0.72f));
            PixelDraw.BlendPx(tex, cx + 10, 36 + bob, PixelDraw.Alpha(GoldSoft, 0.72f));
        }

        // =====================================================================
        // SHARED COMPOSING HELPERS (MATCHING VAMPIRE FRONT SPRITE EXACTLY)
        // =====================================================================
        private static void DrawBloodPoolBase(Texture2D tex, float cx, float cy, float rx, float ry, int f)
        {
            PixelDraw.FillEllipse(tex, cx, cy, rx, ry, BloodDeep);
            PixelDraw.FillEllipse(tex, cx, cy + 0.3f, rx * 0.84f, ry * 0.80f, BloodDark);
            PixelDraw.FillEllipse(tex, cx, cy + 0.5f, rx * 0.62f, ry * 0.60f, BloodMid);
            // Glossy swirling crimson specular bands
            float sx = f == 0 ? -3.5f : 3.2f;
            PixelDraw.FillEllipse(tex, cx + sx, cy + 0.9f, rx * 0.30f, ry * 0.28f, BloodBright);
            PixelDraw.FillEllipse(tex, cx - sx * 0.7f, cy - 0.3f, rx * 0.22f, ry * 0.22f, BloodHi);
        }

        private static void DrawStandingVampireBody(
            Texture2D tex, int cx, int bob,
            bool hasHair, bool hasEyes, bool hasFangs, bool hasCape, bool hasRose, bool hasWings,
            bool dramaticEyes, in ResolvedVampireAppearance resolved)
        {
            VampireSpritePalette p = resolved.Palette;
            if (hasWings) DrawCenteredWings(tex, cx, 24 + bob, bob == 1 ? 2 : 0);

            if (hasCape)
            {
                for (int row = 0; row < 16; row++)
                {
                    int y = 10 + bob + row;
                    float t = row / 15f;
                    int halfW = Mathf.RoundToInt(Mathf.Lerp(12f, 8.5f, t));
                    int x0 = cx - halfW;
                    int w = halfW * 2;
                    PixelDraw.FillRect(tex, x0, y, w, 1, p.CapeInMid);
                    PixelDraw.FillRect(tex, x0, y, 2, 1, p.CapeOuterMid);
                    PixelDraw.FillRect(tex, x0 + w - 2, y, 2, 1, p.CapeOuterDark);
                    PixelDraw.SetPx(tex, x0 + 2, y, p.CapeInHi);
                    PixelDraw.SetPx(tex, x0 + w - 3, y, p.CapeInDark);
                    if (row == 0 && (resolved.HasRoyalCape || resolved.EffectiveGolden) && !resolved.MonochromeBowSuit)
                        PixelDraw.FillRect(tex, x0 + 1, y, w - 2, 1, p.GoldMid);
                }
                Color clasp = resolved.MonochromeBowSuit ? p.CoatHi : p.GoldMid;
                PixelDraw.SetPx(tex, cx - 8, 25 + bob, clasp);
                PixelDraw.SetPx(tex, cx + 7, 25 + bob, clasp);
            }

            // Legs & boots
            PixelDraw.FillRect(tex, cx - 6, 8, 5, 8, p.BootMid);
            PixelDraw.FillRect(tex, cx - 6, 8, 1, 8, p.BootDark);
            PixelDraw.FillRect(tex, cx - 3, 9, 1, 6, p.BootHi);
            PixelDraw.FillRect(tex, cx - 7, 8, 6, 2, p.BootDark);
            PixelDraw.SetPx(tex, cx - 4, 11, p.Silver);

            PixelDraw.FillRect(tex, cx + 1, 8, 5, 8, p.BootMid);
            PixelDraw.FillRect(tex, cx + 5, 8, 1, 8, p.BootDark);
            PixelDraw.FillRect(tex, cx + 2, 9, 1, 6, p.BootHi);
            PixelDraw.FillRect(tex, cx + 1, 8, 6, 2, p.BootDark);
            PixelDraw.SetPx(tex, cx + 3, 11, p.Silver);

            // Confident arms slightly flared out (drawn before outfit accents so custom cuffs sit cleanly on sleeves)
            PixelDraw.FillRect(tex, cx - 11, 16 + bob, 3, 8, p.CoatMid);
            PixelDraw.FillRect(tex, cx - 11, 16 + bob, 1, 8, p.CoatDark);
            PixelDraw.FillRect(tex, cx - 11, 15 + bob, 3, 1, p.CravatLight);
            PixelDraw.FillRect(tex, cx - 11, 13 + bob, 3, 2, p.SkinMid);

            PixelDraw.FillRect(tex, cx + 8, 16 + bob, 3, 8, p.CoatMid);
            PixelDraw.FillRect(tex, cx + 10, 16 + bob, 1, 8, p.CoatDark);
            PixelDraw.FillRect(tex, cx + 8, 15 + bob, 3, 1, p.CravatLight);
            PixelDraw.FillRect(tex, cx + 8, 13 + bob, 3, 2, p.SkinMid);

            DrawTorsoAt(tex, cx, 15 + bob, hasCape, hasRose, in resolved, armsRaisedOrFlung: false);

            DrawCollarAndHeadAt(tex, cx, 26 + bob, hasHair, hasEyes, hasFangs, hasCape, dramaticEyes, in resolved);
        }

        private static void DrawTorsoAt(
            Texture2D tex, int cx, int baseY, bool hasCape, bool hasRose,
            in ResolvedVampireAppearance resolved, bool armsRaisedOrFlung)
        {
            VampireSpritePalette p = resolved.Palette;
            PixelDraw.FillRect(tex, cx - 8, baseY, 16, 11, p.CoatMid);
            PixelDraw.FillRect(tex, cx - 9, baseY - 2, 18, 4, p.CoatMid);
            PixelDraw.FillRect(tex, cx - 1, baseY - 2, 2, 2, hasCape ? p.CapeInDark : p.CoatDark);
            PixelDraw.FillRect(tex, cx - 8, baseY, 2, 10, p.CoatDark);
            PixelDraw.FillRect(tex, cx + 6, baseY, 2, 10, p.CoatDark);
            PixelDraw.FillRect(tex, cx - 7, baseY + 8, 14, 2, p.CoatHi);
            PixelDraw.FillRect(tex, cx - 9, baseY - 2, 18, 1, p.CoatDark);

            // Waist sash & gold buckle
            PixelDraw.FillRect(tex, cx - 8, baseY + 2, 16, 2, hasCape ? p.RubyDark : p.CoatDark);
            PixelDraw.FillRect(tex, cx - 2, baseY + 2, 4, 2, p.GoldMid);
            PixelDraw.SetPx(tex, cx - 1, baseY + 3, p.GoldHi);

            // Cravat & crimson tie
            PixelDraw.FillRect(tex, cx - 3, baseY + 5, 6, 6, p.CravatLight);
            PixelDraw.FillRect(tex, cx - 2, baseY + 4, 4, 2, p.CravatShade);
            PixelDraw.FillRect(tex, cx - 1, baseY + 5, 2, 5, hasCape ? p.RubyMid : p.RubyDark);
            PixelDraw.SetPx(tex, cx - 1, baseY + 9, p.RubyHi);

            // Buttons
            Color btnCol = hasCape ? p.GoldMid : p.Silver;
            PixelDraw.SetPx(tex, cx - 5, baseY + 7, btnCol);
            PixelDraw.SetPx(tex, cx - 5, baseY + 5, btnCol);
            PixelDraw.SetPx(tex, cx + 4, baseY + 7, btnCol);
            PixelDraw.SetPx(tex, cx + 4, baseY + 5, btnCol);

            if (hasRose)
            {
                PixelDraw.FillRect(tex, cx + 3, baseY + 5, 3, 3, p.RubyMid);
                PixelDraw.SetPx(tex, cx + 4, baseY + 7, p.RubyHi);
                PixelDraw.SetPx(tex, cx + 3, baseY + 4, PixelDraw.Hex("#16a34a"));
            }

            VampireSpriteAppearanceOverlay.StampOutfitAccentsFront(tex, cx, baseY, in resolved, armsRaisedOrFlung);
            VampireSpriteAppearanceOverlay.StampTorsoAccessoryFront(tex, cx, baseY, in resolved);
        }

        private static void DrawCollarAndHeadAt(
            Texture2D tex, int cx, int headY,
            bool hasHair, bool hasEyes, bool hasFangs, bool hasCape, bool dramaticEyes,
            in ResolvedVampireAppearance resolved)
        {
            VampireSpritePalette p = resolved.Palette;
            if (hasCape)
            {
                PixelDraw.FillRect(tex, cx - 10, headY - 1, 4, 6, p.CapeOuterMid);
                PixelDraw.FillRect(tex, cx - 9, headY, 3, 5, p.CapeInMid);
                PixelDraw.SetPx(tex, cx - 10, headY + 5, p.CapeOuterHi);
                PixelDraw.SetPx(tex, cx - 9, headY + 5, p.CapeInHi);

                PixelDraw.FillRect(tex, cx + 6, headY - 1, 4, 6, p.CapeOuterMid);
                PixelDraw.FillRect(tex, cx + 6, headY, 3, 5, p.CapeInMid);
                PixelDraw.SetPx(tex, cx + 9, headY + 5, p.CapeOuterHi);
                PixelDraw.SetPx(tex, cx + 8, headY + 5, p.CapeInHi);
            }

            // Neck & rounded head
            PixelDraw.FillRect(tex, cx - 2, headY - 1, 4, 2, p.SkinShade);
            DrawRoundedHead(tex, cx - 7, headY, 14, 11, p.SkinMid, p.SkinShade, p.SkinHi);
            PixelDraw.FillRect(tex, cx - 8, headY + 4, 1, 3, p.SkinShade);
            PixelDraw.FillRect(tex, cx + 7, headY + 4, 1, 3, p.SkinShade);

            // Eyes
            Color eyeMain = dramaticEyes ? BloodBright : (hasEyes ? p.RubyMid : PixelDraw.Hex("#1e1b2e"));
            Color eyeTop = dramaticEyes ? BloodDark : (hasEyes ? p.RubyDark : PixelDraw.Hex("#0d0514"));
            Color eyeBot = dramaticEyes ? BloodGlow : (hasEyes ? p.RubyHi : PixelDraw.Hex("#334155"));

            PixelDraw.FillRect(tex, cx - 5, headY + 4, 3, 3, eyeMain);
            PixelDraw.FillRect(tex, cx - 5, headY + 6, 3, 1, eyeTop);
            PixelDraw.SetPx(tex, cx - 4, headY + 4, eyeBot);
            PixelDraw.SetPx(tex, cx - 5, headY + 5, Color.white);

            PixelDraw.FillRect(tex, cx + 2, headY + 4, 3, 3, eyeMain);
            PixelDraw.FillRect(tex, cx + 2, headY + 6, 3, 1, eyeTop);
            PixelDraw.SetPx(tex, cx + 3, headY + 4, eyeBot);
            PixelDraw.SetPx(tex, cx + 2, headY + 5, Color.white);

            // Mouth & canines
            PixelDraw.FillRect(tex, cx - 2, headY + 1, 4, 1, p.RubyDark);
            PixelDraw.SetPx(tex, cx - 2, headY, Color.white);
            PixelDraw.SetPx(tex, cx + 1, headY, Color.white);
            if (hasFangs)
            {
                PixelDraw.SetPx(tex, cx - 2, headY - 1, BloodBright);
                PixelDraw.SetPx(tex, cx + 1, headY - 1, BloodBright);
            }

            VampireSpriteAppearanceOverlay.StampHairFront(
                tex, cx, headY, hasHair, p.HairDark, p.HairMid, p.HairHi, p.HairSpec, resolved.HairStyleId);
            VampireSpriteAppearanceOverlay.StampHeadCrownAndAccessoriesFront(tex, cx, headY, in resolved);
        }

        internal static void DrawCenteredWings(Texture2D tex, int cx, int shoulderY, int lift)
        {
            Color boneDark = PixelDraw.Hex("#200516");
            Color boneMid = PixelDraw.Hex("#470d30");
            Color memDark = PixelDraw.Hex("#5c0922");
            Color memMid = PixelDraw.Hex("#8f1236");
            Color memHi = PixelDraw.Hex("#be1b49");

            for (int side = -1; side <= 1; side += 2)
            {
                int sx = cx + side * 6;
                int ex = sx + side * 6;
                int ey = Mathf.Clamp(shoulderY + 4 + lift, 10, CanvasH - 4);
                int tx = Mathf.Clamp(sx + side * 12, 2, CanvasW - 3);
                int ty = Mathf.Clamp(shoulderY + 1 + lift, 10, CanvasH - 6);

                int minX = Mathf.Min(sx, tx);
                int maxX = Mathf.Max(sx, tx);
                for (int px = minX; px <= maxX; px++)
                {
                    float u = Mathf.Abs(px - sx) / (float)Mathf.Max(1, Mathf.Abs(tx - sx));
                    int topY = u < 0.55f
                        ? Mathf.RoundToInt(Mathf.Lerp(shoulderY, ey, u / 0.55f))
                        : Mathf.RoundToInt(Mathf.Lerp(ey, ty, (u - 0.55f) / 0.45f));
                    int botY = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(shoulderY - 7, shoulderY - 8 + lift / 2, u)), 6, topY);
                    for (int py = botY; py <= topY; py++)
                    {
                        Color mc = py == topY ? boneMid : (py > topY - 2 ? memHi : (py < botY + 2 ? memDark : memMid));
                        PixelDraw.SetPx(tex, px, py, mc);
                    }
                }
                PixelDraw.DrawLine(tex, sx, shoulderY, ex, ey, boneDark);
                PixelDraw.DrawLine(tex, ex, ey, tx, ty, boneDark);
            }
        }
    }
}
