using UnityEngine;
using static CrimsonCampus.CharacterSpriteCommon;

namespace CrimsonCampus
{
    /// <summary>
    /// Dedicated pixel-art sprites for the live Vampire King Coronation & Solar Absorption endings:
    /// - Levitating vampire with arms stretched wide open in sovereign triumph
    /// - Progressive reveal: bare -> billowing Royal Cape -> Royal Crown & Golden Gothic aura
    /// - Separate floating Royal Crown sprite so it can visibly descend onto the vampire's head.
    /// </summary>
    internal static class VampireCoronationSpriteService
    {
        public static Sprite GetLevitatingKingSprite(
            bool hasHair,
            bool hasEyes,
            bool hasFangs,
            bool showRoyalCape,
            bool showCrown,
            bool goldenGothic,
            int frame,
            VampireAppearance appearance = default)
        {
            int f = WrapIndex(frame, 4);
            ResolvedVampireAppearance resolved = VampireSpriteAppearanceOverlay.Resolve(
                hasHair, hasEyes, showRoyalCape, showCrown, showRoyalCape, goldenGothic, appearance);
            bool effCape = resolved.EffectiveCape;
            bool effGolden = resolved.EffectiveGolden;
            string key = $"vamp_coronation_{hasHair}_{resolved.EffectiveEyes}_{hasFangs}_{effCape}_{showCrown}_{effGolden}_{f}_{resolved.KeySuffix}";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            const int W = 48;
            const int H = 56;
            Texture2D tex = PixelDraw.CreateBlank(W, H);

            VampireSpritePalette p = resolved.Palette;
            int bob = (f == 1 || f == 2) ? 1 : 0;
            int billow = f == 0 ? 0 : (f == 1 ? 2 : (f == 2 ? 1 : -1));
            int cx = W / 2; // 24

            // 1. Wide dramatic billowing Royal Cape spreading behind open arms
            if (effCape)
            {
                for (int row = 0; row < 25; row++)
                {
                    int y = 7 + bob + row;
                    float t = row / 24f;
                    // Flared cape wings sweeping wide at bottom & shoulders
                    float baseHalf = Mathf.Lerp(19f, 11f, t);
                    float wave = Mathf.Sin(t * 4.2f + f * 1.4f) * (1.8f + (1f - t) * 1.4f);
                    int halfW = Mathf.Clamp(Mathf.RoundToInt(baseHalf + wave), 8, 21);
                    int x0 = cx - halfW + (billow / 2);
                    int w = halfW * 2;

                    PixelDraw.FillRect(tex, x0, y, w, 1, p.CapeInMid);
                    PixelDraw.FillRect(tex, x0, y, 3, 1, p.CapeOuterMid);
                    PixelDraw.FillRect(tex, x0 + w - 3, y, 3, 1, p.CapeOuterDark);
                    PixelDraw.SetPx(tex, x0 + 3, y, p.CapeInHi);
                    PixelDraw.SetPx(tex, x0 + w - 4, y, p.CapeInDark);
                    if (row <= 1 && (showRoyalCape || effGolden) && !resolved.MonochromeBowSuit)
                    {
                        // Golden royal border along flowing cape hem
                        PixelDraw.FillRect(tex, x0 + 1, y, w - 2, 1, row == 0 ? p.GoldMid : p.GoldDark);
                    }
                }
                // Tall dramatic aristocratic collar behind head
                Color collarTip = resolved.MonochromeBowSuit ? p.CoatHi : p.GoldMid;
                PixelDraw.FillRect(tex, cx - 10, 29 + bob, 4, 8, p.CapeOuterMid);
                PixelDraw.FillRect(tex, cx - 9, 30 + bob, 3, 7, p.CapeInMid);
                PixelDraw.SetPx(tex, cx - 10, 37 + bob, collarTip);
                PixelDraw.FillRect(tex, cx + 6, 29 + bob, 4, 8, p.CapeOuterMid);
                PixelDraw.FillRect(tex, cx + 6, 30 + bob, 3, 7, p.CapeInMid);
                PixelDraw.SetPx(tex, cx + 9, 37 + bob, collarTip);
            }

            // 2. Levitating legs (slightly parted, floating gracefully off the ground)
            // Left leg
            PixelDraw.FillRect(tex, cx - 6, 11 + bob, 4, 9, p.BootMid);
            PixelDraw.FillRect(tex, cx - 6, 11 + bob, 1, 9, p.BootDark);
            PixelDraw.FillRect(tex, cx - 3, 12 + bob, 1, 7, p.BootHi);
            PixelDraw.FillRect(tex, cx - 7, 9 + bob, 5, 3, p.BootDark);
            PixelDraw.SetPx(tex, cx - 4, 14 + bob, effGolden ? p.GoldHi : p.Silver);

            // Right leg
            PixelDraw.FillRect(tex, cx + 2, 11 + bob, 4, 9, p.BootMid);
            PixelDraw.FillRect(tex, cx + 5, 11 + bob, 1, 9, p.BootDark);
            PixelDraw.FillRect(tex, cx + 2, 12 + bob, 1, 7, p.BootHi);
            PixelDraw.FillRect(tex, cx + 2, 9 + bob, 5, 3, p.BootDark);
            PixelDraw.SetPx(tex, cx + 3, 14 + bob, effGolden ? p.GoldHi : p.Silver);

            // 3. Gothic tailcoat torso (centered at cx=24, y=19..30+bob)
            PixelDraw.FillRect(tex, cx - 8, 19 + bob, 16, 11, p.CoatMid);
            PixelDraw.FillRect(tex, cx - 9, 17 + bob, 18, 4, p.CoatMid);
            PixelDraw.FillRect(tex, cx - 1, 17 + bob, 2, 2, effCape ? p.CapeInDark : p.CoatDark);
            PixelDraw.FillRect(tex, cx - 8, 19 + bob, 2, 10, p.CoatDark);
            PixelDraw.FillRect(tex, cx + 6, 19 + bob, 2, 10, p.CoatDark);
            PixelDraw.FillRect(tex, cx - 7, 27 + bob, 14, 2, p.CoatHi);
            // Waist sash & royal buckle
            PixelDraw.FillRect(tex, cx - 8, 21 + bob, 16, 2, p.RubyDark);
            PixelDraw.FillRect(tex, cx - 3, 21 + bob, 6, 2, p.GoldMid);
            PixelDraw.FillRect(tex, cx - 1, 21 + bob, 2, 2, p.RubyHi);
            // Cravat & lapels
            PixelDraw.FillRect(tex, cx - 3, 24 + bob, 6, 6, p.CravatLight);
            PixelDraw.FillRect(tex, cx - 1, 24 + bob, 2, 5, p.RubyMid);
            PixelDraw.SetPx(tex, cx - 1, 28 + bob, p.RubyHi);
            Color lapelCol = (effGolden || showRoyalCape) ? p.GoldMid : p.CoatHi;
            PixelDraw.DrawLine(tex, cx - 5, 29 + bob, cx - 3, 24 + bob, lapelCol);
            PixelDraw.DrawLine(tex, cx + 4, 29 + bob, cx + 2, 24 + bob, lapelCol);
            // Buttons & shoulder clasps
            Color btnCol = (effGolden || showRoyalCape) ? p.GoldHi : p.Silver;
            PixelDraw.SetPx(tex, cx - 5, 26 + bob, btnCol);
            PixelDraw.SetPx(tex, cx - 5, 24 + bob, btnCol);
            PixelDraw.SetPx(tex, cx + 4, 26 + bob, btnCol);
            PixelDraw.SetPx(tex, cx + 4, 24 + bob, btnCol);
            if ((showRoyalCape || effGolden) && !resolved.MonochromeBowSuit)
            {
                PixelDraw.FillRect(tex, cx - 9, 28 + bob, 4, 2, p.GoldMid);
                PixelDraw.SetPx(tex, cx - 8, 29 + bob, p.RubyHi);
                PixelDraw.FillRect(tex, cx + 5, 28 + bob, 4, 2, p.GoldMid);
                PixelDraw.SetPx(tex, cx + 7, 29 + bob, p.RubyHi);
            }
            VampireSpriteAppearanceOverlay.StampOutfitAccentsFront(tex, cx, 19 + bob, in resolved, armsRaisedOrFlung: true);
            VampireSpriteAppearanceOverlay.StampTorsoAccessoryFront(tex, cx, 19 + bob, in resolved);

            // 4. ARMS STRETCHED WIDE OPEN (raised diagonally outward in triumph!)
            int armLift = (f == 1 || f == 2) ? 1 : 0;
            // Left outstretched arm (from cx-8,28 -> cx-19,34)
            PixelDraw.DrawLine(tex, cx - 8, 28 + bob, cx - 17, 32 + bob + armLift, p.CoatMid, 3);
            PixelDraw.DrawLine(tex, cx - 8, 27 + bob, cx - 17, 31 + bob + armLift, p.CoatDark, 1);
            PixelDraw.FillRect(tex, cx - 18, 31 + bob + armLift, 2, 3, effGolden ? p.GoldMid : p.CravatLight); // cuff
            PixelDraw.FillRect(tex, cx - 21, 32 + bob + armLift, 3, 3, p.SkinMid); // open palm
            PixelDraw.SetPx(tex, cx - 21, 34 + bob + armLift, p.SkinHi);

            // Right outstretched arm (from cx+7,28 -> cx+16,32)
            PixelDraw.DrawLine(tex, cx + 7, 28 + bob, cx + 16, 32 + bob + armLift, p.CoatMid, 3);
            PixelDraw.DrawLine(tex, cx + 7, 27 + bob, cx + 16, 31 + bob + armLift, p.CoatDark, 1);
            PixelDraw.FillRect(tex, cx + 16, 31 + bob + armLift, 2, 3, effGolden ? p.GoldMid : p.CravatLight); // cuff
            PixelDraw.FillRect(tex, cx + 18, 32 + bob + armLift, 3, 3, p.SkinMid); // open palm
            PixelDraw.SetPx(tex, cx + 20, 34 + bob + armLift, p.SkinHi);

            // 5. Head, glowing crimson eyes & triumphant vampire smile (y = 30..41 + bob)
            PixelDraw.FillRect(tex, cx - 2, 29 + bob, 4, 2, p.SkinShade);
            DrawRoundedHead(tex, cx - 7, 30 + bob, 14, 11, p.SkinMid, p.SkinShade, p.SkinHi);
            PixelDraw.FillRect(tex, cx - 8, 34 + bob, 1, 3, p.SkinShade);
            PixelDraw.FillRect(tex, cx + 7, 34 + bob, 1, 3, p.SkinShade);

            // Glowing Vampire King crimson eyes
            Color eyeMain = p.RubyMid;
            Color eyeTop = p.RubyDark;
            Color eyeBot = p.RubyHi;
            PixelDraw.FillRect(tex, cx - 5, 34 + bob, 3, 3, eyeMain);
            PixelDraw.FillRect(tex, cx - 5, 36 + bob, 3, 1, eyeTop);
            PixelDraw.SetPx(tex, cx - 4, 34 + bob, eyeBot);
            PixelDraw.SetPx(tex, cx - 5, 35 + bob, Color.white);

            PixelDraw.FillRect(tex, cx + 2, 34 + bob, 3, 3, eyeMain);
            PixelDraw.FillRect(tex, cx + 2, 36 + bob, 3, 1, eyeTop);
            PixelDraw.SetPx(tex, cx + 3, 34 + bob, eyeBot);
            PixelDraw.SetPx(tex, cx + 2, 35 + bob, Color.white);

            // Smirk & canines
            PixelDraw.FillRect(tex, cx - 2, 31 + bob, 4, 1, p.RubyDark);
            PixelDraw.SetPx(tex, cx - 2, 30 + bob, Color.white);
            PixelDraw.SetPx(tex, cx + 1, 30 + bob, Color.white);
            if (hasFangs)
            {
                PixelDraw.SetPx(tex, cx - 2, 29 + bob, PixelDraw.Hex("#ef1d42"));
                PixelDraw.SetPx(tex, cx + 1, 29 + bob, PixelDraw.Hex("#ef1d42"));
            }

            // Custom wardrobe hairstyle & color anchored at head (cx, 30 + bob)
            VampireSpriteAppearanceOverlay.StampHairFront(
                tex, cx, 30 + bob, hasHair, p.HairDark, p.HairMid, p.HairHi, p.HairSpec, resolved.HairStyleId);

            // 6. Royal Crown seated atop head when revealed, plus non-conflicting wardrobe accessories
            if (showCrown)
            {
                int cy0 = 43 + bob;
                PixelDraw.FillRect(tex, cx - 6, cy0, 12, 2, p.GoldMid);
                PixelDraw.FillRect(tex, cx - 6, cy0, 12, 1, p.GoldDark);
                PixelDraw.FillRect(tex, cx - 6, cy0 + 2, 3, 3, p.GoldMid);
                PixelDraw.SetPx(tex, cx - 5, cy0 + 5, p.GoldHi);
                PixelDraw.FillRect(tex, cx + 3, cy0 + 2, 3, 3, p.GoldMid);
                PixelDraw.SetPx(tex, cx + 4, cy0 + 5, p.GoldHi);
                PixelDraw.FillRect(tex, cx - 2, cy0 + 2, 4, 4, p.GoldMid);
                PixelDraw.FillRect(tex, cx - 1, cy0 + 6, 2, 1, p.GoldHi);
                PixelDraw.FillRect(tex, cx - 1, cy0 + 2, 2, 2, p.RubyMid);
                PixelDraw.SetPx(tex, cx - 1, cy0 + 3, p.RubyHi);
                PixelDraw.SetPx(tex, cx - 5, cy0 + 2, p.RubyMid);
                PixelDraw.SetPx(tex, cx + 4, cy0 + 2, p.RubyMid);

                // Keep glasses visible even when crowned (skip hats that would collide with the crown)
                if (!VampireSpriteAppearanceOverlay.IsHeadwearAccessory(resolved.AccessoryId))
                    VampireSpriteAppearanceOverlay.StampHeadCrownAndAccessoriesFront(tex, cx, 30 + bob, in resolved, overrideCrown: false);
            }
            else
            {
                VampireSpriteAppearanceOverlay.StampHeadCrownAndAccessoriesFront(tex, cx, 30 + bob, in resolved, overrideCrown: false);
            }

            PixelDraw.AddPixelOutline(tex, OutlineCol, 2);
            Sprite sp = PixelDraw.ToSprite(tex, 25f, new Vector2(0.5f, 0.14f));
            SpriteCache[key] = sp;
            return sp;
        }

        public static Sprite GetFloatingCrownSprite()
        {
            const string key = "vamp_floating_royal_crown";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(24, 18);
            Color gDark = PixelDraw.Hex("#b45309");
            Color gMid = PixelDraw.Hex("#f59e0b");
            Color gHi = PixelDraw.Hex("#fef08a");
            Color rMid = PixelDraw.Hex("#e11d48");
            Color rHi = PixelDraw.Hex("#ff6b8b");

            // Base band
            PixelDraw.FillRect(tex, 4, 3, 16, 3, gMid);
            PixelDraw.FillRect(tex, 4, 3, 16, 1, gDark);
            PixelDraw.FillRect(tex, 6, 5, 12, 1, gHi);

            // 3 Gothic spires
            PixelDraw.FillRect(tex, 4, 6, 4, 4, gMid);
            PixelDraw.FillRect(tex, 5, 10, 2, 2, gHi);
            PixelDraw.FillRect(tex, 16, 6, 4, 4, gMid);
            PixelDraw.FillRect(tex, 17, 10, 2, 2, gHi);

            PixelDraw.FillRect(tex, 9, 6, 6, 6, gMid);
            PixelDraw.FillRect(tex, 10, 12, 4, 2, gHi);
            PixelDraw.FillRect(tex, 11, 14, 2, 1, Color.white);

            // Rubies
            PixelDraw.FillRect(tex, 10, 7, 4, 3, rMid);
            PixelDraw.FillRect(tex, 11, 8, 2, 2, rHi);
            PixelDraw.SetPx(tex, 11, 9, Color.white);
            PixelDraw.FillRect(tex, 5, 7, 2, 2, rMid);
            PixelDraw.SetPx(tex, 5, 8, rHi);
            PixelDraw.FillRect(tex, 17, 7, 2, 2, rMid);
            PixelDraw.SetPx(tex, 17, 8, rHi);

            PixelDraw.AddPixelOutline(tex, OutlineCol, 1);
            Sprite sp = PixelDraw.ToSprite(tex, 25f, new Vector2(0.5f, 0.5f));
            SpriteCache[key] = sp;
            return sp;
        }
    }
}
