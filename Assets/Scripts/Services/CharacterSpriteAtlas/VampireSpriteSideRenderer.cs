using UnityEngine;
using static CrimsonCampus.CharacterSpriteCommon;
using static CrimsonCampus.VampireSpriteWings;
using static CrimsonCampus.VampireSpriteCape;
using static CrimsonCampus.VampireSpriteHair;

namespace CrimsonCampus
{
    /// <summary>Side view rendering for the vampire sprite.</summary>
    internal static class VampireSpriteSideRenderer
    {
        internal static void Draw(
            Texture2D tex,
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
                // True Right-Facing Side Profile (dir == 3, mirrored for dir == 2)
                int legStride = isIdle ? 0 : (f == 0 ? 3 : (f == 2 ? -3 : 0));
                int frontLift = isIdle ? 0 : (f == 1 ? 1 : 0);
                int backLift = isIdle ? 0 : (f == 3 ? 1 : 0);

                // 1. Swept-back bat wing behind torso
                if (hasWings)
                {
                    DrawVampireWingSide(tex, bob, wingPhase, isIdle);
                }

                // 2. Flowing side cape billowing behind
                if (hasCape)
                {
                    int billow = isIdle ? (f == 1 ? 1 : 0) : (f == 1 ? 2 : (f == 3 ? 0 : 1));
                    // Outer dark velvet back cape
                    for (int row = 0; row < 15; row++)
                    {
                        int y = 9 + bob + row;
                        float t = row / 14f;
                        int leftX = Mathf.RoundToInt(Mathf.Lerp(7 - billow, 13, t));
                        int rightX = Mathf.RoundToInt(Mathf.Lerp(17, 19, t));
                        PixelDraw.FillRect(tex, leftX, y, rightX - leftX, 1, capeOuterMid);
                        PixelDraw.SetPx(tex, leftX, y, capeOuterDark);
                        PixelDraw.SetPx(tex, leftX + 1, y, capeOuterHi);
                        if (row < 10)
                        {
                            PixelDraw.FillRect(tex, rightX - 3, y, 3, 1, capeInMid);
                            PixelDraw.SetPx(tex, rightX - 1, y, capeInHi);
                        }
                    }
                    // High side collar behind head
                    PixelDraw.FillRect(tex, 11, 24 + bob, 4, 7, capeOuterMid);
                    PixelDraw.FillRect(tex, 13, 25 + bob, 2, 6, capeInMid);
                    PixelDraw.SetPx(tex, 11, 31 + bob, capeOuterHi);
                    PixelDraw.SetPx(tex, 13, 31 + bob, capeInHi);
                }

                // 3. Back leg & Front leg (true side stride)
                int backLegX = 16 - legStride;
                int frontLegX = 17 + legStride;
                // Back leg (darker)
                PixelDraw.FillRect(tex, backLegX, 7 + backLift, 4, 8 - backLift, bootDark);
                PixelDraw.FillRect(tex, backLegX + 1, 7 + backLift, 4, 2, bootDark);
                // Front leg
                PixelDraw.FillRect(tex, frontLegX, 7 + frontLift, 4, 8 - frontLift, bootMid);
                PixelDraw.FillRect(tex, frontLegX, 7 + frontLift, 1, 7 - frontLift, bootDark);
                PixelDraw.FillRect(tex, frontLegX + 2, 8 + frontLift, 1, 5, bootHi);
                PixelDraw.FillRect(tex, frontLegX, 7 + frontLift, 6, 2, bootDark);
                PixelDraw.FillRect(tex, frontLegX + 1, 8 + frontLift, 4, 1, bootMid);
                PixelDraw.SetPx(tex, frontLegX + 3, 9 + frontLift, silver);

                // 4. Tailored torso profile
                PixelDraw.FillRect(tex, 13, 14 + bob, 10, 11, coatMid);
                PixelDraw.FillRect(tex, 12, 12 + bob, 11, 3, coatMid);
                PixelDraw.FillRect(tex, 13, 14 + bob, 2, 10, coatDark);
                PixelDraw.FillRect(tex, 20, 15 + bob, 3, 9, coatHi);
                // Front cravat peek
                PixelDraw.FillRect(tex, 21, 19 + bob, 2, 5, cravatLight);
                PixelDraw.FillRect(tex, 22, 20 + bob, 1, 3, hasCape ? rubyMid : rubyDark);
                // Waist belt
                PixelDraw.FillRect(tex, 13, 16 + bob, 10, 2, hasCape ? rubyDark : coatDark);
                PixelDraw.SetPx(tex, 22, 17 + bob, goldHi);

                // Rose brooch & medallion on chest profile
                if (hasRose)
                {
                    PixelDraw.FillRect(tex, 22, 21 + bob, 2, 2, goldMid);
                    PixelDraw.SetPx(tex, 23, 22 + bob, goldHi);
                    PixelDraw.FillRect(tex, 20, 19 + bob, 2, 2, rubyHi);
                    PixelDraw.SetPx(tex, 19, 19 + bob, PixelDraw.Hex("#16a34a"));
                }

                // 5. Swinging side arm
                int armSwing = isIdle ? 0 : (f == 0 ? -2 : (f == 2 ? 2 : 0));
                int armX = 16 + armSwing;
                PixelDraw.FillRect(tex, armX, 15 + bob, 4, 8, coatMid);
                PixelDraw.FillRect(tex, armX, 15 + bob, 1, 8, coatDark);
                PixelDraw.FillRect(tex, armX + 2, 16 + bob, 1, 6, coatHi);
                PixelDraw.FillRect(tex, armX, 14 + bob, 4, 1, cravatLight);
                PixelDraw.FillRect(tex, armX + 1, 12 + bob, 3, 2, skinMid);

                // 6. Side Profile Head (x = 13..24, y = 25..36 + bob)
                PixelDraw.FillRect(tex, 16, 24 + bob, 4, 2, skinShade);
                DrawRoundedHead(tex, 13, 25 + bob, 11, 11, skinMid, skinShade, skinHi);
                // Profile nose tip
                PixelDraw.SetPx(tex, 24, 28 + bob, skinMid);
                PixelDraw.SetPx(tex, 24, 27 + bob, skinShade);
                // Ear
                PixelDraw.FillRect(tex, 15, 29 + bob, 2, 2, skinShade);

                // Side Eye (custom wardrobe eye color + run upgrade luminous boost)
                Color eyeMain;
                Color eyeTop;
                if (hasEyes)
                {
                    eyeMain = p.EyeMid;
                    eyeTop = p.EyeDark;
                }
                else if (p.HasCustomEyes)
                {
                    eyeMain = Color.Lerp(PixelDraw.Hex("#1e1b2e"), p.EyeMid, 0.78f);
                    eyeTop = p.EyeDark;
                }
                else
                {
                    eyeMain = PixelDraw.Hex("#1e1b2e");
                    eyeTop = PixelDraw.Hex("#0d0514");
                }
                PixelDraw.FillRect(tex, 20, 29 + bob, 3, 3, eyeMain);
                PixelDraw.FillRect(tex, 20, 31 + bob, 3, 1, eyeTop);
                PixelDraw.SetPx(tex, 21, 30 + bob, Color.white);
                if (hasEyes)
                {
                    PixelDraw.SetPx(tex, 22, 29 + bob, p.EyeHi);
                    PixelDraw.BlendPx(tex, 21, 28 + bob, PixelDraw.Alpha(p.EyeHi, 0.35f));
                }
                else if (p.HasCustomEyes)
                {
                    PixelDraw.SetPx(tex, 22, 29 + bob, Color.Lerp(p.EyeMid, p.EyeHi, 0.55f));
                }

                // Side smirk + vampire canine glint
                PixelDraw.FillRect(tex, 21, 26 + bob, 3, 1, rubyDark);
                PixelDraw.SetPx(tex, 22, 25 + bob, Color.white);
                if (hasFangs)
                {
                    PixelDraw.SetPx(tex, 22, 26 + bob, Color.white);
                    PixelDraw.SetPx(tex, 22, 25 + bob, Color.white);
                    PixelDraw.SetPx(tex, 22, 24 + bob, PixelDraw.Hex("#ef1d42"));
                }

                // Side Hair (swept back or custom wardrobe style)
                DrawVampireHairSide(tex, bob, hasHair, hairDark, hairMid, hairHi, hairSpec, hairStyleId);

                // Royal Cape gilded hem on side profile
                bool monochromeBowSuit = outfitId == "cloister_sovereign" || outfitId == "black_rose_lord";
                if ((hasRoyalCape || hasGoldenGothic) && !monochromeBowSuit)
                {
                    int billow = isIdle ? (f == 1 ? 1 : 0) : (f == 1 ? 2 : (f == 3 ? 0 : 1));
                    PixelDraw.FillRect(tex, 7 - billow, 9 + bob, 10 + billow, 1, goldMid);
                    PixelDraw.SetPx(tex, 10 - billow, 9 + bob, goldHi);
                }

                // Wardrobe custom outfit details
                if (!hasGoldenGothic)
                {
                    VampireSpriteOutfitAccents.DrawSide(tex, bob, outfitId, in p);
                }

                // Golden Gothic Suit ornate filigree
                if (hasGoldenGothic)
                {
                    VampireSpriteCrown.DrawGoldenGothicAccentsSide(tex, bob, in p);
                }

                // Wardrobe accessories in depth order: Neck -> Face -> Head (Crown or Hat)
                VampireSpriteAccessories.DrawSide(tex, bob, neckAccessoryId, in p);
                VampireSpriteAccessories.DrawSide(tex, bob, faceAccessoryId, in p);
                if (hasKingCrown)
                {
                    VampireSpriteCrown.DrawCrownSide(tex, bob, in p);
                }
                else
                {
                    VampireSpriteAccessories.DrawSide(tex, bob, headAccessoryId, in p);
                }
        }
    }
}
