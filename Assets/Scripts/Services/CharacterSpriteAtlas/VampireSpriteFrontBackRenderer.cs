using UnityEngine;
using static CrimsonCampus.CharacterSpriteCommon;
using static CrimsonCampus.VampireSpriteWings;
using static CrimsonCampus.VampireSpriteCape;
using static CrimsonCampus.VampireSpriteHair;

namespace CrimsonCampus
{
    /// <summary>Front and back view rendering for the vampire sprite.</summary>
    internal static class VampireSpriteFrontBackRenderer
    {
        internal static void Draw(
            Texture2D tex,
            int renderDir,
            int f,
            bool isIdle,
            int bob,
            int capeSway,
            int wingPhase,
            bool hasHair,
            bool hasEyes,
            bool hasFangs,
            bool hasCape,
            bool hasRose,
            bool hasWings,
            in VampireSpritePalette p,
            bool hasKingCrown = false,
            bool hasRoyalCape = false,
            bool hasGoldenGothic = false,
            string outfitId = "classic",
            string hairStyleId = "classic",
            string headAccessoryId = "none",
            string faceAccessoryId = "none",
            string neckAccessoryId = "none")
        {
            Color skinMid = p.SkinMid;
            Color skinShade = p.SkinShade;
            Color skinHi = p.SkinHi;
            Color bootDark = p.BootDark;
            Color bootMid = p.BootMid;
            Color bootHi = p.BootHi;
            Color silver = p.Silver;
            Color coatDark = p.CoatDark;
            Color coatMid = p.CoatMid;
            Color coatHi = p.CoatHi;
            Color capeOuterDark = p.CapeOuterDark;
            Color capeOuterMid = p.CapeOuterMid;
            Color capeOuterHi = p.CapeOuterHi;
            Color capeInDark = p.CapeInDark;
            Color capeInMid = p.CapeInMid;
            Color capeInHi = p.CapeInHi;
            Color cravatLight = p.CravatLight;
            Color cravatShade = p.CravatShade;
            Color rubyMid = p.RubyMid;
            Color rubyHi = p.RubyHi;
            Color rubyDark = p.RubyDark;
            Color goldDark = p.GoldDark;
            Color goldMid = p.GoldMid;
            Color goldHi = p.GoldHi;
            Color hairDark = p.HairDark;
            Color hairMid = p.HairMid;
            Color hairHi = p.HairHi;
            Color hairSpec = p.HairSpec;
                // Front (0) or Back (1)
                bool isBack = renderDir == 1;

                // 1. Bat wings (behind body on front view; layered over upper cape on back view below)
                if (hasWings && !isBack)
                {
                    DrawVampireWingsFront(tex, bob, wingPhase, isIdle);
                }

                // 2. Cape back layer (behind legs/torso)
                if (hasCape)
                {
                    bool monochromeBowSuit = outfitId == "cloister_sovereign" || outfitId == "black_rose_lord";
                    DrawVampireCapeFrontBack(tex, bob, capeSway, isBack, capeOuterDark, capeOuterMid, capeOuterHi, capeInDark, capeInMid, capeInHi, monochromeBowSuit ? coatHi : goldMid);
                    if ((hasRoyalCape || hasGoldenGothic) && !monochromeBowSuit)
                        VampireSpriteCrown.DrawRoyalCapeTrimFrontBack(tex, bob, capeSway, isBack, in p);
                }

                // 3. Legs & tailored boots (y >= 7 so y=6 gets outline)
                int lFootY = isIdle ? 7 : (f == 1 ? 8 : 7);
                int rFootY = isIdle ? 7 : (f == 3 ? 8 : 7);
                int lLegH = 8 - (lFootY - 7);
                int rLegH = 8 - (rFootY - 7);

                // Left leg
                PixelDraw.FillRect(tex, 12, lFootY, 5, lLegH, bootMid);
                PixelDraw.FillRect(tex, 12, lFootY, 1, lLegH, bootDark);
                PixelDraw.FillRect(tex, 15, lFootY + 1, 1, lLegH - 2, bootHi);
                PixelDraw.FillRect(tex, 11, lFootY, 6, 2, bootDark);
                PixelDraw.SetPx(tex, 13, lFootY + 1, bootHi);
                if (!isBack) PixelDraw.SetPx(tex, 14, lFootY + 3, silver);

                // Right leg
                PixelDraw.FillRect(tex, 19, rFootY, 5, rLegH, bootMid);
                PixelDraw.FillRect(tex, 23, rFootY, 1, rLegH, bootDark);
                PixelDraw.FillRect(tex, 20, rFootY + 1, 1, rLegH - 2, bootHi);
                PixelDraw.FillRect(tex, 19, rFootY, 6, 2, bootDark);
                PixelDraw.SetPx(tex, 21, rFootY + 1, bootHi);
                if (!isBack) PixelDraw.SetPx(tex, 21, rFootY + 3, silver);

                // 4. Tailored gothic coat torso (y = 13..24 + bob)
                PixelDraw.FillRect(tex, 10, 14 + bob, 16, 11, coatMid);
                PixelDraw.FillRect(tex, 9, 12 + bob, 18, 4, coatMid); // flared coat tails
                PixelDraw.FillRect(tex, 17, 12 + bob, 2, 2, hasCape ? capeInDark : coatDark); // tail vent
                // 3-tone coat shading
                PixelDraw.FillRect(tex, 10, 14 + bob, 2, 10, coatDark);
                PixelDraw.FillRect(tex, 24, 14 + bob, 2, 10, coatDark);
                PixelDraw.FillRect(tex, 11, 22 + bob, 14, 2, coatHi);
                PixelDraw.FillRect(tex, 9, 12 + bob, 18, 1, coatDark);

                // Belt / waist sash
                PixelDraw.FillRect(tex, 10, 16 + bob, 16, 2, hasCape ? rubyDark : coatDark);
                if (!isBack)
                {
                    PixelDraw.FillRect(tex, 16, 16 + bob, 4, 2, goldMid);
                    PixelDraw.SetPx(tex, 17, 17 + bob, goldHi);

                    // Crisp cravat & lapels
                    PixelDraw.FillRect(tex, 15, 19 + bob, 6, 6, cravatLight);
                    PixelDraw.FillRect(tex, 16, 18 + bob, 4, 2, cravatShade);
                    PixelDraw.SetPx(tex, 15, 20 + bob, cravatShade);
                    PixelDraw.SetPx(tex, 20, 20 + bob, cravatShade);

                    // Lapel edges
                    PixelDraw.DrawLine(tex, 13, 24 + bob, 15, 19 + bob, coatHi);
                    PixelDraw.DrawLine(tex, 22, 24 + bob, 20, 19 + bob, coatHi);

                    // Crimson tie / cravat gem
                    PixelDraw.FillRect(tex, 17, 19 + bob, 2, 5, hasCape ? rubyMid : rubyDark);
                    PixelDraw.SetPx(tex, 17, 23 + bob, rubyHi);

                    // Double-breasted buttons
                    Color btnCol = hasCape ? goldMid : silver;
                    PixelDraw.SetPx(tex, 13, 21 + bob, btnCol);
                    PixelDraw.SetPx(tex, 13, 19 + bob, btnCol);
                    PixelDraw.SetPx(tex, 22, 21 + bob, btnCol);
                    PixelDraw.SetPx(tex, 22, 19 + bob, btnCol);

                    // Rose brooch & golden medallion
                    if (hasRose)
                    {
                        // Golden chain & medallion
                        PixelDraw.SetPx(tex, 15, 24 + bob, goldMid);
                        PixelDraw.SetPx(tex, 20, 24 + bob, goldMid);
                        PixelDraw.SetPx(tex, 16, 23 + bob, goldDark);
                        PixelDraw.SetPx(tex, 19, 23 + bob, goldDark);
                        PixelDraw.FillRect(tex, 16, 20 + bob, 4, 3, goldMid);
                        PixelDraw.SetPx(tex, 17, 22 + bob, goldHi);
                        PixelDraw.SetPx(tex, 18, 21 + bob, rubyHi);
                        PixelDraw.SetPx(tex, 17, 20 + bob, goldDark);

                        // Enchanted crimson rose on lapel
                        PixelDraw.FillRect(tex, 21, 19 + bob, 3, 3, rubyMid);
                        PixelDraw.SetPx(tex, 22, 21 + bob, rubyHi);
                        PixelDraw.SetPx(tex, 23, 19 + bob, rubyDark);
                        PixelDraw.SetPx(tex, 21, 18 + bob, PixelDraw.Hex("#16a34a"));
                        PixelDraw.SetPx(tex, 23, 22 + bob, PixelDraw.Hex("#22c55e"));
                    }
                }
                else
                {
                    // Back coat seam & cape shoulders
                    PixelDraw.FillRect(tex, 17, 14 + bob, 2, 10, coatDark);
                    if (hasCape)
                    {
                        // Full velvet mantle sweeping over shoulders & back
                        int s = capeSway;
                        PixelDraw.FillRect(tex, 8 + s, 10 + bob, 20, 14, capeOuterMid);
                        PixelDraw.FillRect(tex, 9 + s, 11 + bob, 4, 12, capeOuterDark);
                        PixelDraw.FillRect(tex, 15 + s, 11 + bob, 2, 12, capeOuterDark);
                        PixelDraw.FillRect(tex, 22 + s, 11 + bob, 3, 12, capeOuterDark);
                        PixelDraw.FillRect(tex, 13 + s, 12 + bob, 2, 10, capeOuterHi);
                        PixelDraw.FillRect(tex, 19 + s, 12 + bob, 3, 10, capeOuterHi);
                        PixelDraw.FillRect(tex, 8 + s, 10 + bob, 20, 1, capeInMid); // crimson lining peek at hem
                        PixelDraw.FillRect(tex, 10, 23 + bob, 16, 2, capeOuterHi);
                        PixelDraw.SetPx(tex, 12, 24 + bob, goldMid);
                        PixelDraw.SetPx(tex, 23, 24 + bob, goldMid);
                    }
                }

                // 5. Arms with swinging stride
                int lArmY = 14 + bob + (!isIdle && f == 3 ? 1 : 0);
                int rArmY = 14 + bob + (!isIdle && f == 1 ? 1 : 0);
                if (!isBack || !hasCape)
                {
                    // Left arm
                    PixelDraw.FillRect(tex, 7, lArmY + 1, 3, 8, coatMid);
                    PixelDraw.FillRect(tex, 7, lArmY + 1, 1, 8, coatDark);
                    PixelDraw.FillRect(tex, 9, lArmY + 2, 1, 6, coatHi);
                    PixelDraw.FillRect(tex, 7, lArmY, 3, 1, cravatLight); // cuff
                    PixelDraw.FillRect(tex, 7, lArmY - 2, 3, 2, skinMid);
                    PixelDraw.SetPx(tex, 7, lArmY - 2, skinShade);

                    // Right arm
                    PixelDraw.FillRect(tex, 26, rArmY + 1, 3, 8, coatMid);
                    PixelDraw.FillRect(tex, 28, rArmY + 1, 1, 8, coatDark);
                    PixelDraw.FillRect(tex, 26, rArmY + 2, 1, 6, coatHi);
                    PixelDraw.FillRect(tex, 26, rArmY, 3, 1, cravatLight); // cuff
                    PixelDraw.FillRect(tex, 26, rArmY - 2, 3, 2, skinMid);
                    PixelDraw.SetPx(tex, 28, rArmY - 2, skinShade);
                }

                // 6. High vampire collar (if hasCape)
                if (hasCape)
                {
                    // Dramatic pointed velvet collar flanking neck/cheeks
                    PixelDraw.FillRect(tex, 8, 24 + bob, 4, 6, capeOuterMid);
                    PixelDraw.FillRect(tex, 9, 25 + bob, 3, 5, isBack ? capeOuterHi : capeInMid);
                    PixelDraw.SetPx(tex, 8, 30 + bob, capeOuterHi);
                    PixelDraw.SetPx(tex, 9, 30 + bob, isBack ? capeOuterMid : capeInHi);

                    PixelDraw.FillRect(tex, 24, 24 + bob, 4, 6, capeOuterMid);
                    PixelDraw.FillRect(tex, 24, 25 + bob, 3, 5, isBack ? capeOuterHi : capeInMid);
                    PixelDraw.SetPx(tex, 27, 30 + bob, capeOuterHi);
                    PixelDraw.SetPx(tex, 26, 30 + bob, isBack ? capeOuterMid : capeInHi);
                }

                // 7. Neck & Head (y = 25..36 + bob)
                PixelDraw.FillRect(tex, 16, 24 + bob, 4, 2, skinShade);
                DrawRoundedHead(tex, 11, 25 + bob, 14, 11, skinMid, skinShade, skinHi);

                // Ears
                PixelDraw.FillRect(tex, 10, 29 + bob, 1, 3, skinShade);
                PixelDraw.FillRect(tex, 25, 29 + bob, 1, 3, skinShade);

                // 8. Face OR Back Hair
                if (!isBack)
                {
                    // Eyes (custom wardrobe eye color + run upgrade luminous boost)
                    Color eyeMain;
                    Color eyeTop;
                    Color eyeBot;
                    if (hasEyes)
                    {
                        eyeMain = p.EyeMid;
                        eyeTop = p.EyeDark;
                        eyeBot = p.EyeHi;
                    }
                    else if (p.HasCustomEyes)
                    {
                        eyeMain = Color.Lerp(PixelDraw.Hex("#1e1b2e"), p.EyeMid, 0.78f);
                        eyeTop = p.EyeDark;
                        eyeBot = Color.Lerp(p.EyeMid, p.EyeHi, 0.55f);
                    }
                    else
                    {
                        eyeMain = PixelDraw.Hex("#1e1b2e");
                        eyeTop = PixelDraw.Hex("#0d0514");
                        eyeBot = PixelDraw.Hex("#334155");
                    }

                    // Left eye (x=13..15)
                    PixelDraw.FillRect(tex, 13, 29 + bob, 3, 3, eyeMain);
                    PixelDraw.FillRect(tex, 13, 31 + bob, 3, 1, eyeTop);
                    PixelDraw.SetPx(tex, 14, 29 + bob, eyeBot);
                    PixelDraw.SetPx(tex, 13, 30 + bob, Color.white);
                    // Right eye (x=20..22)
                    PixelDraw.FillRect(tex, 20, 29 + bob, 3, 3, eyeMain);
                    PixelDraw.FillRect(tex, 20, 31 + bob, 3, 1, eyeTop);
                    PixelDraw.SetPx(tex, 21, 29 + bob, eyeBot);
                    PixelDraw.SetPx(tex, 20, 30 + bob, Color.white);

                    if (hasEyes)
                    {
                        // Subtle colored glow on cheek right under eyes
                        PixelDraw.BlendPx(tex, 14, 28 + bob, PixelDraw.Alpha(p.EyeHi, 0.35f));
                        PixelDraw.BlendPx(tex, 21, 28 + bob, PixelDraw.Alpha(p.EyeHi, 0.35f));
                        PixelDraw.SetPx(tex, 15, 29 + bob, Color.white);
                        PixelDraw.SetPx(tex, 22, 29 + bob, Color.white);
                    }

                    // Nose hint & aristocratic smirk with vampire canines
                    PixelDraw.SetPx(tex, 18, 28 + bob, skinShade);
                    PixelDraw.FillRect(tex, 16, 26 + bob, 4, 1, rubyDark);
                    PixelDraw.SetPx(tex, 20, 27 + bob, rubyMid); // confident smirk corner
                    // Base twin ivory vampire canines
                    PixelDraw.SetPx(tex, 16, 25 + bob, Color.white);
                    PixelDraw.SetPx(tex, 19, 25 + bob, Color.white);

                    if (hasFangs)
                    {
                        // Elongated gleaming vampire canines with arterial blood tips
                        PixelDraw.SetPx(tex, 16, 26 + bob, Color.white);
                        PixelDraw.SetPx(tex, 19, 26 + bob, Color.white);
                        PixelDraw.SetPx(tex, 16, 25 + bob, Color.white);
                        PixelDraw.SetPx(tex, 19, 25 + bob, PixelDraw.Hex("#f1f5f9"));
                        PixelDraw.SetPx(tex, 16, 24 + bob, PixelDraw.Hex("#ef1d42"));
                        PixelDraw.SetPx(tex, 19, 24 + bob, PixelDraw.Hex("#ef1d42"));
                    }

                    // Front Hair
                    DrawVampireHairFront(tex, bob, hasHair, hairDark, hairMid, hairHi, hairSpec, hairStyleId);
                }
                else
                {
                    // Back Hair
                    DrawVampireHairBack(tex, bob, hasHair, hairDark, hairMid, hairHi, hairSpec, hairStyleId);
                }

                // Wardrobe custom outfit details (Campus, Crimson Noble, Ivory, Amethyst, Cloister, Black Rose)
                if (!hasGoldenGothic)
                {
                    VampireSpriteOutfitAccents.DrawFrontBack(tex, bob, isBack, outfitId, in p);
                }

                // Golden Gothic Suit ornate filigree & pauldrons (dark gothic vampire royalty)
                if (hasGoldenGothic)
                {
                    VampireSpriteCrown.DrawGoldenGothicAccentsFrontBack(tex, bob, isBack, in p);
                }

                // Back wings drawn cleanly over cape mantle so wings remain bold from behind
                if (hasWings && isBack)
                {
                    DrawVampireWingsFront(tex, bob, wingPhase, isIdle);
                }

                // Wardrobe accessories in depth order: Neck -> Face -> Head (Crown or Hat)
                VampireSpriteAccessories.DrawFrontBack(tex, bob, isBack, neckAccessoryId, in p);
                VampireSpriteAccessories.DrawFrontBack(tex, bob, isBack, faceAccessoryId, in p);
                if (hasKingCrown)
                {
                    VampireSpriteCrown.DrawCrownFrontBack(tex, bob, isBack, in p);
                }
                else
                {
                    VampireSpriteAccessories.DrawFrontBack(tex, bob, isBack, headAccessoryId, in p);
                }
        }
    }
}
