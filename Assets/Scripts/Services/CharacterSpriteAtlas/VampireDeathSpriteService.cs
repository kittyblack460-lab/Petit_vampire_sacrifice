using UnityEngine;
using static CrimsonCampus.CharacterSpriteCommon;
using static CrimsonCampus.VampireSpriteWings;

namespace CrimsonCampus
{
    public enum VampireDeathPose
    {
        HitRecoil,
        DropToKnees,
        TippingFall,
        GroundImpact,
        FallenDead
    }

    /// <summary>
    /// Procedural pixel-art sprites (48x52, ppu=25, pivot=(0.5, 0.10)) for the vampire's
    /// lethal hit recoil, collapse to knees, sideways fall, ground impact, and lifeless body
    /// lying in a widening crimson blood pool.
    /// </summary>
    internal static class VampireDeathSpriteService
    {
        private const int CanvasW = 48;
        private const int CanvasH = 52;
        private const float SpritePpu = 25f;
        private static readonly Vector2 SpritePivot = new Vector2(0.5f, 0.10f);

        private static readonly Color BloodAbyss = PixelDraw.Hex("#2b020d");
        private static readonly Color BloodDeep = PixelDraw.Hex("#52061a");
        private static readonly Color BloodDark = PixelDraw.Hex("#88102e");
        private static readonly Color BloodMid = PixelDraw.Hex("#be123c");
        private static readonly Color BloodBright = PixelDraw.Hex("#e11d48");
        private static readonly Color BloodHi = PixelDraw.Hex("#fb7185");
        private static readonly Color BloodSpec = PixelDraw.Hex("#ffd5dc");
        private static readonly Color SlashWhite = PixelDraw.Hex("#fff1f2");

        public static Sprite GetVampireDeathSprite(
            VampireDeathPose pose,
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

            string key = $"vamp_death_{pose}_{f}_{hasHair}_{effEyes}_{hasFangs}_{effCape}_{hasRose}_{hasWings}_{resolved.KeySuffix}";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            int texH = resolved.TallCanvas ? 56 : CanvasH;
            Texture2D tex = PixelDraw.CreateBlank(CanvasW, texH);

            switch (pose)
            {
                case VampireDeathPose.HitRecoil:
                    DrawHitRecoil(tex, f, hasHair, effEyes, hasFangs, effCape, hasRose, hasWings, in resolved);
                    break;
                case VampireDeathPose.DropToKnees:
                    DrawDropToKnees(tex, f, hasHair, effEyes, effCape, hasRose, hasWings, in resolved);
                    break;
                case VampireDeathPose.TippingFall:
                    DrawTippingFall(tex, f, hasHair, effEyes, effCape, hasRose, hasWings, in resolved.Palette);
                    break;
                case VampireDeathPose.GroundImpact:
                    DrawGroundImpact(tex, f, hasHair, effCape, hasRose, hasWings, in resolved);
                    break;
                case VampireDeathPose.FallenDead:
                    DrawFallenDead(tex, f, hasHair, effCape, hasRose, hasWings, in resolved);
                    break;
            }

            PixelDraw.AddPixelOutline(tex, OutlineCol, 4);
            float pivotY = resolved.TallCanvas ? (SpritePivot.y * CanvasH / texH) : SpritePivot.y;
            Sprite sp = PixelDraw.ToSprite(tex, SpritePpu, new Vector2(SpritePivot.x, pivotY));
            SpriteCache[key] = sp;
            return sp;
        }

        public static int GetPoseFrameCount(VampireDeathPose pose)
        {
            switch (pose)
            {
                case VampireDeathPose.HitRecoil: return 2;
                case VampireDeathPose.DropToKnees: return 2;
                case VampireDeathPose.TippingFall: return 2;
                case VampireDeathPose.GroundImpact: return 2;
                case VampireDeathPose.FallenDead: return 3;
                default: return 1;
            }
        }

        public static Sprite GetDeathFloorBloodPoolSprite()
        {
            const string key = "vamp_death_floor_blood_pool";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            const int w = 72;
            const int h = 36;
            Texture2D tex = PixelDraw.CreateBlank(w, h);
            float cx = w * 0.5f;
            float cy = h * 0.5f;

            // Organic spreading multi-lobe crimson puddle with deep edges and glossy arterial sheen
            PixelDraw.FillEllipse(tex, cx, cy, 31f, 11.5f, PixelDraw.Alpha(BloodAbyss, 0.92f), true);
            PixelDraw.FillEllipse(tex, cx - 14f, cy - 3.5f, 12f, 5.2f, PixelDraw.Alpha(BloodAbyss, 0.88f), true);
            PixelDraw.FillEllipse(tex, cx + 16f, cy + 2.8f, 13f, 5.6f, PixelDraw.Alpha(BloodAbyss, 0.90f), true);
            PixelDraw.FillEllipse(tex, cx + 8f, cy - 6.5f, 9f, 3.8f, PixelDraw.Alpha(BloodDeep, 0.86f), true);

            PixelDraw.FillEllipse(tex, cx, cy + 0.4f, 25f, 9.0f, BloodDeep);
            PixelDraw.FillEllipse(tex, cx - 11f, cy - 2.2f, 9.5f, 4.0f, BloodDeep);
            PixelDraw.FillEllipse(tex, cx + 13f, cy + 2.0f, 10.5f, 4.4f, BloodDeep);

            PixelDraw.FillEllipse(tex, cx + 1f, cy + 0.6f, 18.5f, 6.6f, BloodDark);
            PixelDraw.FillEllipse(tex, cx + 10f, cy + 1.4f, 7.2f, 3.0f, BloodDark);
            PixelDraw.FillEllipse(tex, cx - 8f, cy - 1.5f, 6.8f, 2.7f, BloodDark);

            PixelDraw.FillEllipse(tex, cx + 1.5f, cy + 0.9f, 11.8f, 4.2f, BloodMid);
            PixelDraw.FillEllipse(tex, cx + 7f, cy + 1.8f, 4.6f, 1.8f, BloodBright);
            PixelDraw.FillEllipse(tex, cx - 6f, cy - 1.0f, 3.8f, 1.4f, BloodBright);
            PixelDraw.FillEllipse(tex, cx + 6f, cy + 2.2f, 2.0f, 0.9f, PixelDraw.Alpha(BloodHi, 0.80f), true);
            PixelDraw.SetPx(tex, (int)(cx + 5f), (int)(cy + 2.5f), BloodSpec);

            Sprite sp = PixelDraw.ToSprite(tex, 24f, new Vector2(0.5f, 0.5f));
            SpriteCache[key] = sp;
            return sp;
        }

        // =====================================================================
        // 1. HIT RECOIL (struck by lethal blow, reeling back, arterial spray)
        // =====================================================================
        private static void DrawHitRecoil(
            Texture2D tex, int f,
            bool hasHair, bool hasEyes, bool hasFangs, bool hasCape, bool hasRose, bool hasWings,
            in ResolvedVampireAppearance resolved)
        {
            VampireSpritePalette p = resolved.Palette;
            int cx = f == 0 ? 23 : 21;
            int lean = f == 0 ? -1 : -3;

            DrawGroundShadow(tex, cx + 1, 7.2f, 10.5f, 2.7f, 0.45f);

            if (hasWings)
                VampireAscensionSpriteService.DrawCenteredWings(tex, cx + lean, 24, f == 0 ? 4 : 6);

            // Cape whipping violently behind the recoiling vampire
            if (hasCape)
            {
                for (int row = 0; row < 16; row++)
                {
                    int y = 10 + row;
                    float t = row / 15f;
                    int xOff = Mathf.RoundToInt(Mathf.Lerp(-7f, -2f, t)) + lean;
                    int halfW = Mathf.RoundToInt(Mathf.Lerp(11f, 7f, t));
                    PixelDraw.FillRect(tex, cx + xOff - halfW / 2, y, halfW + 4, 1, p.CapeInMid);
                    PixelDraw.FillRect(tex, cx + xOff - halfW / 2, y, 2, 1, p.CapeOuterMid);
                    PixelDraw.FillRect(tex, cx + xOff + halfW / 2 + 2, y, 2, 1, p.CapeOuterDark);
                }
            }

            // Staggering boots planted wide
            PixelDraw.FillRect(tex, cx - 7, 8, 5, 8, p.BootMid);
            PixelDraw.FillRect(tex, cx - 8, 8, 6, 2, p.BootDark);
            PixelDraw.FillRect(tex, cx + 2, 8, 5, 8, p.BootMid);
            PixelDraw.FillRect(tex, cx + 2, 8, 6, 2, p.BootDark);

            // Torso arched backward from impact
            int tx = cx + lean;
            PixelDraw.FillRect(tex, tx - 7, 15, 14, 11, p.CoatMid);
            PixelDraw.FillRect(tex, tx - 7, 15, 2, 11, p.CoatDark);
            PixelDraw.FillRect(tex, tx + 5, 15, 2, 11, p.CoatDark);
            PixelDraw.FillRect(tex, tx - 3, 20, 6, 5, p.CravatLight);
            PixelDraw.FillRect(tex, tx - 1, 20, 2, 4, BloodBright);
            if (hasRose)
            {
                PixelDraw.FillRect(tex, tx + 3, 20, 2, 2, p.RubyHi);
            }
            VampireSpriteAppearanceOverlay.StampOutfitAccentsFront(tex, tx, 15, in resolved, armsRaisedOrFlung: true, minSrcX: 11, maxSrcX: 24);
            VampireSpriteAppearanceOverlay.StampTorsoAccessoryFront(tex, tx, 15, in resolved);

            // Lethal crimson chest wound + blood spurt
            PixelDraw.FillEllipse(tex, tx + 2, 22, 3.6f, 2.4f, BloodDark);
            PixelDraw.FillEllipse(tex, tx + 2, 22, 2.2f, 1.4f, BloodBright);
            PixelDraw.DrawLine(tex, tx - 4, 26, tx + 7, 18, f == 0 ? SlashWhite : BloodHi, 1);

            // Arms flung outward / clutching chest
            PixelDraw.DrawLine(tex, tx - 7, 24, tx - 13, 28 + f, p.CoatMid, 3);
            PixelDraw.FillRect(tex, tx - 15, 28 + f, 3, 2, p.SkinMid);
            PixelDraw.DrawLine(tex, tx + 6, 23, tx + 11, 26 - f, p.CoatMid, 3);
            PixelDraw.FillRect(tex, tx + 10, 26 - f, 3, 2, p.SkinMid);

            // Head snapped backward, eyes wide in shock
            int hx = tx - 1;
            int hy = 26 + (f == 0 ? 1 : 0);
            DrawRoundedHead(tex, hx - 7, hy, 14, 11, p.SkinMid, p.SkinShade, p.SkinHi);
            Color eyeCol = hasEyes ? BloodHi : PixelDraw.Hex("#e2e8f0");
            PixelDraw.FillRect(tex, hx - 4, hy + 5, 3, 3, eyeCol);
            PixelDraw.SetPx(tex, hx - 3, hy + 6, BloodDeep);
            PixelDraw.FillRect(tex, hx + 2, hy + 5, 3, 3, eyeCol);
            PixelDraw.SetPx(tex, hx + 3, hy + 6, BloodDeep);
            // Open mouth gasping with blood trickle
            PixelDraw.FillRect(tex, hx - 2, hy + 1, 4, 2, BloodAbyss);
            if (hasFangs)
            {
                PixelDraw.SetPx(tex, hx - 2, hy + 2, Color.white);
                PixelDraw.SetPx(tex, hx + 1, hy + 2, Color.white);
            }
            PixelDraw.SetPx(tex, hx + 1, hy, BloodBright);
            VampireSpriteAppearanceOverlay.StampHairFront(
                tex, hx, hy, hasHair, p.HairDark, p.HairMid, p.HairHi, p.HairSpec, resolved.HairStyleId);
            VampireSpriteAppearanceOverlay.StampHeadCrownAndAccessoriesFront(tex, hx, hy, in resolved);

            // Spraying crimson droplets bursting away from the fatal strike
            int spShift = f * 3;
            PixelDraw.FillRect(tex, tx + 8 + spShift, 24, 2, 2, BloodBright);
            PixelDraw.SetPx(tex, tx + 11 + spShift, 27, BloodHi);
            PixelDraw.SetPx(tex, tx + 10 + spShift, 20, BloodMid);
            PixelDraw.SetPx(tex, tx + 6 + spShift, 15, BloodBright);
            PixelDraw.BlendPx(tex, tx + 13 + spShift, 22, PixelDraw.Alpha(BloodBright, 0.78f));
        }

        // =====================================================================
        // 2. DROP TO KNEES (knees buckling, body sinking, blood dripping)
        // =====================================================================
        private static void DrawDropToKnees(
            Texture2D tex, int f,
            bool hasHair, bool hasEyes, bool hasCape, bool hasRose, bool hasWings,
            in ResolvedVampireAppearance resolved)
        {
            VampireSpritePalette p = resolved.Palette;
            int cx = f == 0 ? 22 : 21;
            int drop = f == 0 ? 0 : 4;

            // Small dark blood stain starting on the stone under knees
            DrawGroundShadow(tex, cx, 7.5f, 12.0f, 3.0f, 0.48f);
            PixelDraw.FillEllipse(tex, cx + 2, 8.0f, 5.5f + f * 2.5f, 1.7f + f * 0.5f, BloodDeep);
            PixelDraw.FillEllipse(tex, cx + 2, 8.2f, 3.5f + f * 1.6f, 1.1f + f * 0.3f, BloodMid);

            if (hasWings)
                VampireAscensionSpriteService.DrawCenteredWings(tex, cx - 1, 20 - drop, 2);

            // Cape pooling around collapsing knees
            if (hasCape)
            {
                for (int row = 0; row < 12; row++)
                {
                    int y = 8 + row;
                    int halfW = Mathf.RoundToInt(Mathf.Lerp(13f, 8f, row / 11f));
                    PixelDraw.FillRect(tex, cx - halfW - 1, y, halfW * 2, 1, p.CapeInMid);
                    PixelDraw.FillRect(tex, cx - halfW - 1, y, 2, 1, p.CapeOuterMid);
                    PixelDraw.FillRect(tex, cx + halfW - 3, y, 2, 1, p.CapeOuterDark);
                }
            }

            // Bent kneeling boots/shins on ground
            PixelDraw.FillRect(tex, cx - 8, 7, 7, 4, p.BootDark);
            PixelDraw.FillRect(tex, cx - 7, 9, 5, 4, p.BootMid);
            PixelDraw.FillRect(tex, cx + 1, 7, 7, 4, p.BootDark);
            PixelDraw.FillRect(tex, cx + 1, 9, 5, 4, p.BootMid);

            // Hunched torso leaning forward
            int ty = 13 - drop / 2;
            PixelDraw.FillRect(tex, cx - 7, ty, 14, 10, p.CoatMid);
            PixelDraw.FillRect(tex, cx - 7, ty, 2, 10, p.CoatDark);
            PixelDraw.FillRect(tex, cx + 5, ty, 2, 10, p.CoatDark);
            PixelDraw.FillRect(tex, cx - 2, ty + 3, 5, 4, p.CravatLight);
            if (hasRose)
                PixelDraw.FillRect(tex, cx + 3, ty + 4, 2, 2, p.RubyMid);
            VampireSpriteAppearanceOverlay.StampOutfitAccentsFront(tex, cx, ty, in resolved, armsRaisedOrFlung: true, minSrcX: 11, maxSrcX: 24);
            VampireSpriteAppearanceOverlay.StampTorsoAccessoryFront(tex, cx, ty, in resolved);
            PixelDraw.FillRect(tex, cx - 1, ty + 3, 3, 3, BloodDark);
            PixelDraw.SetPx(tex, cx, ty + 4, BloodBright);

            // Arms drooping weakly toward floor
            PixelDraw.DrawLine(tex, cx - 7, ty + 7, cx - 10, 9 + (1 - f) * 2, p.CoatMid, 3);
            PixelDraw.FillRect(tex, cx - 11, 8 + (1 - f) * 2, 3, 2, p.SkinShade);
            PixelDraw.DrawLine(tex, cx + 6, ty + 7, cx + 10, 10 + (1 - f) * 2, p.CoatMid, 3);
            PixelDraw.FillRect(tex, cx + 9, 9 + (1 - f) * 2, 3, 2, p.SkinShade);

            // Head bowed downward, eyes half-closing
            int hy = ty + 8;
            DrawRoundedHead(tex, cx - 6, hy, 13, 10, p.SkinMid, p.SkinShade, p.SkinHi);
            Color eyeCol = hasEyes ? BloodDark : PixelDraw.Hex("#1e1b2e");
            PixelDraw.FillRect(tex, cx - 4, hy + 3, 3, 1, eyeCol);
            PixelDraw.FillRect(tex, cx + 1, hy + 3, 3, 1, eyeCol);
            PixelDraw.SetPx(tex, cx + 1, hy + 1, BloodBright);
            VampireSpriteAppearanceOverlay.StampHairFront(
                tex, cx, hy - 1, hasHair, p.HairDark, p.HairMid, p.HairHi, p.HairSpec, resolved.HairStyleId);
            VampireSpriteAppearanceOverlay.StampHeadCrownAndAccessoriesFront(tex, cx, hy - 1, in resolved);

            // Dripping blood falling from chest/chin
            PixelDraw.SetPx(tex, cx + 1, 11 + (1 - f) * 3, BloodBright);
            PixelDraw.SetPx(tex, cx + 4, 10 + f * 2, BloodHi);
        }

        // =====================================================================
        // 3. TIPPING FALL (body toppling sideways/flat toward the ground)
        // =====================================================================
        private static void DrawTippingFall(
            Texture2D tex, int f,
            bool hasHair, bool hasEyes, bool hasCape, bool hasRose, bool hasWings,
            in VampireSpritePalette p)
        {
            DrawGroundShadow(tex, 24f, 7.6f, 15.5f, 3.6f, 0.50f);
            PixelDraw.FillEllipse(tex, 25f, 8.0f, 8.5f, 2.4f, BloodDeep);
            PixelDraw.FillEllipse(tex, 25f, 8.2f, 5.5f, 1.5f, BloodDark);

            int lift = f == 0 ? 5 : 2;

            // Cape trailing upward in the air during the fall
            if (hasCape)
            {
                PixelDraw.DrawLine(tex, 15, 11 + lift, 30, 21 + lift, p.CapeOuterMid, 6);
                PixelDraw.DrawLine(tex, 16, 12 + lift, 28, 19 + lift, p.CapeInMid, 4);
            }

            if (hasWings)
            {
                PixelDraw.DrawLine(tex, 19, 15 + lift, 12, 23 + lift, PixelDraw.Hex("#5c0922"), 3);
                PixelDraw.DrawLine(tex, 24, 17 + lift, 29, 25 + lift, PixelDraw.Hex("#5c0922"), 3);
            }

            // Boots lifting slightly on the left as torso tilts right & down
            PixelDraw.FillRect(tex, 9, 9 + (f == 0 ? 2 : 0), 7, 4, p.BootMid);
            PixelDraw.FillRect(tex, 8, 9 + (f == 0 ? 2 : 0), 3, 4, p.BootDark);
            PixelDraw.FillRect(tex, 12, 8, 6, 4, p.BootMid);

            // Diagonal tilting torso (x=15..29, tilting down-right)
            PixelDraw.DrawLine(tex, 16, 11 + lift / 2, 28, 16 + lift, p.CoatMid, 7);
            PixelDraw.DrawLine(tex, 16, 10 + lift / 2, 28, 14 + lift, p.CoatDark, 2);
            PixelDraw.FillRect(tex, 23, 14 + lift, 4, 3, p.CravatLight);
            PixelDraw.FillRect(tex, 24, 14 + lift, 2, 2, BloodBright);
            if (hasRose)
                PixelDraw.SetPx(tex, 22, 16 + lift, p.RubyHi);

            // Limp arms flailing behind/below
            PixelDraw.DrawLine(tex, 23, 16 + lift, 18, 22 + lift, p.CoatMid, 2);
            PixelDraw.FillRect(tex, 16, 22 + lift, 3, 2, p.SkinMid);
            PixelDraw.DrawLine(tex, 26, 14 + lift, 33, 9 + lift / 2, p.CoatDark, 2);
            PixelDraw.FillRect(tex, 33, 8 + lift / 2, 3, 2, p.SkinShade);

            // Head falling toward right-bottom
            int hx = f == 0 ? 29 : 31;
            int hy = f == 0 ? 17 : 12;
            DrawRoundedHead(tex, hx, hy, 9, 8, p.SkinMid, p.SkinShade, p.SkinHi);
            PixelDraw.FillRect(tex, hx + 2, hy + 3, 2, 1, hasEyes ? BloodDark : OutlineCol);
            PixelDraw.FillRect(tex, hx + 5, hy + 2, 2, 1, hasEyes ? BloodDark : OutlineCol);
            PixelDraw.FillRect(tex, hx + 2, hy + 6, 8, 3, p.HairMid);
            PixelDraw.FillRect(tex, hx + 6, hy + 2, 4, 6, p.HairDark);

            // Airborne blood trail behind falling body
            PixelDraw.SetPx(tex, 26, 22 + lift, BloodBright);
            PixelDraw.SetPx(tex, 31, 21 + lift, BloodHi);
            PixelDraw.SetPx(tex, 21, 19 + lift, BloodMid);
        }

        // =====================================================================
        // 4. GROUND IMPACT (heavy flat slam + arterial impact splash)
        // =====================================================================
        private static void DrawGroundImpact(
            Texture2D tex, int f,
            bool hasHair, bool hasCape, bool hasRose, bool hasWings,
            in ResolvedVampireAppearance resolved)
        {
            // Impact blood ring & splashes bursting outward
            float rx = f == 0 ? 15.5f : 18.0f;
            float ry = f == 0 ? 4.2f : 4.8f;
            PixelDraw.FillEllipse(tex, 24f, 8.2f, rx, ry, BloodAbyss);
            PixelDraw.FillEllipse(tex, 24f, 8.4f, rx * 0.80f, ry * 0.78f, BloodDark);
            PixelDraw.FillEllipse(tex, 24.5f, 8.6f, rx * 0.52f, ry * 0.52f, BloodMid);

            // Dramatic upward blood impact arcs on frame 0
            if (f == 0)
            {
                PixelDraw.DrawLine(tex, 13, 10, 7, 16, BloodBright, 1);
                PixelDraw.DrawLine(tex, 35, 10, 41, 16, BloodBright, 1);
                PixelDraw.DrawLine(tex, 22, 12, 19, 19, BloodHi, 1);
                PixelDraw.DrawLine(tex, 29, 12, 33, 18, BloodHi, 1);
                PixelDraw.SetPx(tex, 6, 18, BloodSpec);
                PixelDraw.SetPx(tex, 42, 17, BloodSpec);
            }
            else
            {
                PixelDraw.SetPx(tex, 9, 13, BloodBright);
                PixelDraw.SetPx(tex, 39, 13, BloodBright);
                PixelDraw.SetPx(tex, 25, 16, BloodHi);
            }

            DrawCollapsedBody(tex, f == 0 ? 1 : 0, hasHair, hasCape, hasRose, hasWings, in resolved);
        }

        // =====================================================================
        // 5. FALLEN DEAD (lifeless on ground while blood pool steadily expands)
        // =====================================================================
        private static void DrawFallenDead(
            Texture2D tex, int f,
            bool hasHair, bool hasCape, bool hasRose, bool hasWings,
            in ResolvedVampireAppearance resolved)
        {
            // Steadily widening dark crimson blood pool beneath the lifeless vampire
            float rx = f == 0 ? 17.5f : (f == 1 ? 20.5f : 22.8f);
            float ry = f == 0 ? 4.6f : (f == 1 ? 5.6f : 6.4f);

            PixelDraw.FillEllipse(tex, 24f, 8.2f, rx, ry, BloodAbyss);
            PixelDraw.FillEllipse(tex, 24f, 8.4f, rx * 0.84f, ry * 0.82f, BloodDeep);
            PixelDraw.FillEllipse(tex, 24.5f, 8.6f, rx * 0.66f, ry * 0.64f, BloodDark);
            PixelDraw.FillEllipse(tex, 25.0f, 8.8f, rx * 0.44f, ry * 0.44f, BloodMid);

            // Asymmetric organic puddles & glossy highlights on the blood surface
            PixelDraw.FillEllipse(tex, 32.5f, 7.2f, 4.5f + f * 1.4f, 1.6f + f * 0.4f, BloodDeep);
            PixelDraw.FillEllipse(tex, 15.0f, 9.8f, 3.8f + f * 1.1f, 1.3f + f * 0.3f, BloodDark);
            PixelDraw.FillEllipse(tex, 27.5f, 6.2f, 3.5f + f * 0.8f, 1.0f, BloodBright);
            PixelDraw.SetPx(tex, 26 + f, 6, BloodHi);
            PixelDraw.SetPx(tex, 18 - f, 8, BloodHi);
            if (f >= 1)
            {
                PixelDraw.FillEllipse(tex, 35.5f, 8.2f, 3.0f + f * 0.7f, 1.1f, BloodMid);
                PixelDraw.SetPx(tex, 34, 8, BloodSpec);
            }

            DrawCollapsedBody(tex, 0, hasHair, hasCape, hasRose, hasWings, in resolved);

            // Crimson stain seeping across the vampire's fallen coat & cheek
            PixelDraw.FillRect(tex, 24, 9, 4, 2, BloodDark);
            PixelDraw.SetPx(tex, 25, 10, BloodBright);
            PixelDraw.SetPx(tex, 33, 9, BloodMid);
        }

        // =====================================================================
        // SHARED COLLAPSED BODY HELPER
        // =====================================================================
        private static void DrawCollapsedBody(
            Texture2D tex, int bounceY,
            bool hasHair, bool hasCape, bool hasRose, bool hasWings,
            in ResolvedVampireAppearance resolved)
        {
            VampireSpritePalette p = resolved.Palette;
            if (hasWings)
            {
                PixelDraw.FillEllipse(tex, 21f, 11.5f + bounceY, 8.5f, 3.0f, PixelDraw.Hex("#470619"));
                PixelDraw.DrawLine(tex, 13, 12 + bounceY, 22, 14 + bounceY, PixelDraw.Hex("#1b0412"), 2);
                PixelDraw.DrawLine(tex, 22, 14 + bounceY, 29, 11 + bounceY, PixelDraw.Hex("#1b0412"), 2);
            }

            // Velvet cape sprawled lifelessly across the stone floor
            if (hasCape)
            {
                PixelDraw.FillEllipse(tex, 21.5f, 9.6f + bounceY, 15.0f, 4.3f, p.CapeOuterMid);
                PixelDraw.FillEllipse(tex, 21.0f, 10.0f + bounceY, 11.8f, 3.0f, p.CapeInMid);
                PixelDraw.FillRect(tex, 11, 8 + bounceY, 19, 2, p.CapeOuterDark);
                PixelDraw.SetPx(tex, 18, 11 + bounceY, p.CapeInHi);
                PixelDraw.SetPx(tex, 25, 11 + bounceY, resolved.MonochromeBowSuit ? p.CoatHi : p.GoldMid);
            }

            // Stretched legs & boots lying flat on the left
            PixelDraw.FillRect(tex, 7, 8 + bounceY, 5, 4, p.BootDark);
            PixelDraw.FillRect(tex, 8, 9 + bounceY, 4, 2, p.BootMid);
            PixelDraw.SetPx(tex, 9, 10 + bounceY, p.BootHi);
            PixelDraw.FillRect(tex, 11, 7 + bounceY, 7, 5, p.BootMid);
            PixelDraw.FillRect(tex, 11, 7 + bounceY, 7, 1, p.BootDark);
            PixelDraw.FillRect(tex, 12, 10 + bounceY, 5, 1, p.BootHi);
            PixelDraw.SetPx(tex, 14, 9 + bounceY, p.Silver);

            // Fallen torso lying motionless on the ground
            PixelDraw.FillRect(tex, 17, 7 + bounceY, 13, 7, p.CoatMid);
            PixelDraw.FillRect(tex, 17, 7 + bounceY, 13, 2, p.CoatDark);
            PixelDraw.FillRect(tex, 19, 12 + bounceY, 10, 2, p.CoatHi);
            PixelDraw.FillRect(tex, 19, 7 + bounceY, 2, 7, resolved.MonochromeBowSuit ? p.CoatDark : (hasCape ? p.RubyDark : p.CoatDark));
            PixelDraw.FillRect(tex, 19, 10 + bounceY, 2, 2, resolved.MonochromeBowSuit ? p.CoatHi : p.GoldMid);
            if (resolved.MonochromeBowSuit)
            {
                // Crimson bow resting cleanly at the throat of the monochrome emerald/purple suit
                PixelDraw.FillRect(tex, 27, 9 + bounceY, 3, 4, p.RubyMid);
                PixelDraw.SetPx(tex, 28, 11 + bounceY, p.RubyHi);
            }
            else
            {
                PixelDraw.FillRect(tex, 26, 9 + bounceY, 4, 4, p.CravatLight);
                PixelDraw.FillRect(tex, 27, 10 + bounceY, 2, 2, BloodMid);
            }
            if (resolved.EffectiveGolden)
            {
                PixelDraw.SetPx(tex, 22, 11 + bounceY, PixelDraw.Hex("#2563eb"));
                PixelDraw.SetPx(tex, 24, 12 + bounceY, PixelDraw.Hex("#10b981"));
            }
            if (hasRose)
            {
                PixelDraw.FillRect(tex, 24, 11 + bounceY, 2, 2, p.RubyMid);
                PixelDraw.SetPx(tex, 23, 12 + bounceY, PixelDraw.Hex("#166534"));
            }

            // Both arms collapsed limp on the floor
            PixelDraw.FillRect(tex, 25, 6 + bounceY, 9, 2, p.CoatDark);
            PixelDraw.FillRect(tex, 34, 6 + bounceY, 3, 2, p.SkinShade);
            PixelDraw.DrawLine(tex, 22, 13 + bounceY, 28, 16 + bounceY, p.CoatMid, 2);
            PixelDraw.FillRect(tex, 28, 16 + bounceY, 3, 2, p.SkinMid);

            // Pale lifeless head resting sideways on the floor
            DrawRoundedHead(tex, 30, 8 + bounceY, 9, 8, p.SkinMid, p.SkinShade, p.SkinHi);
            // Closed eyes (dark horizontal lashes)
            PixelDraw.FillRect(tex, 32, 11 + bounceY, 2, 1, OutlineCol);
            PixelDraw.FillRect(tex, 35, 10 + bounceY, 2, 1, OutlineCol);

            // Hair splayed flat against the ground
            PixelDraw.FillRect(tex, 32, 14 + bounceY, 8, 3, p.HairMid);
            PixelDraw.FillRect(tex, 36, 9 + bounceY, 5, 7, p.HairMid);
            PixelDraw.FillRect(tex, 38, 8 + bounceY, 4, 6, p.HairDark);
            PixelDraw.FillRect(tex, 34, 15 + bounceY, 4, 1, p.HairHi);
            if (hasHair)
            {
                PixelDraw.FillRect(tex, 39, 7 + bounceY, 4, 5, p.HairDark);
                PixelDraw.SetPx(tex, 37, 14 + bounceY, p.HairSpec);
            }
        }
    }
}
