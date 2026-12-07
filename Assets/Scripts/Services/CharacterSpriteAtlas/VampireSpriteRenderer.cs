using UnityEngine;
using static CrimsonCampus.CharacterSpriteCommon;

namespace CrimsonCampus
{
    /// <summary>Shared color palette for vampire sprite rendering.</summary>
    internal readonly struct VampireSpritePalette
    {
        public readonly Color SkinMid, SkinShade, SkinHi;
        public readonly Color BootDark, BootMid, BootHi, Silver;
        public readonly Color CoatDark, CoatMid, CoatHi;
        public readonly Color CapeOuterDark, CapeOuterMid, CapeOuterHi;
        public readonly Color CapeInDark, CapeInMid, CapeInHi;
        public readonly Color CravatLight, CravatShade;
        public readonly Color RubyMid, RubyHi, RubyDark;
        public readonly Color GoldDark, GoldMid, GoldHi;
        public readonly Color HairDark, HairMid, HairHi, HairSpec;

        public VampireSpritePalette(bool hasHair, bool hasCape, bool hasRoyalCape = false, bool hasGoldenGothic = false)
        {
            SkinMid = PixelDraw.Hex("#fff0f4");
            SkinShade = PixelDraw.Hex("#e3c5d1");
            SkinHi = PixelDraw.Hex("#ffffff");

            BootDark = hasGoldenGothic ? PixelDraw.Hex("#16100d") : PixelDraw.Hex("#110a1a");
            BootMid = hasGoldenGothic ? PixelDraw.Hex("#2b1e16") : PixelDraw.Hex("#241833");
            BootHi = hasGoldenGothic ? PixelDraw.Hex("#6b4f26") : PixelDraw.Hex("#43305c");
            Silver = hasGoldenGothic ? PixelDraw.Hex("#fde047") : PixelDraw.Hex("#d8e1ec");

            if (hasGoldenGothic)
            {
                // Golden Gothic Suit: rich obsidian-charcoal & warm antique bronze/gold highlights (true gothic vampire royalty)
                CoatDark = PixelDraw.Hex("#140d0a");
                CoatMid = PixelDraw.Hex("#261912");
                CoatHi = PixelDraw.Hex("#5c4020");
            }
            else
            {
                bool regalCoat = hasCape || hasRoyalCape;
                CoatDark = regalCoat ? PixelDraw.Hex("#170410") : PixelDraw.Hex("#120d1f");
                CoatMid = regalCoat ? PixelDraw.Hex("#2b091e") : PixelDraw.Hex("#1f1833");
                CoatHi = regalCoat ? PixelDraw.Hex("#4a1233") : PixelDraw.Hex("#352a54");
            }

            if (hasGoldenGothic)
            {
                CapeOuterDark = PixelDraw.Hex("#1e130b");
                CapeOuterMid = PixelDraw.Hex("#3d2614");
                CapeOuterHi = PixelDraw.Hex("#785224");
                CapeInDark = PixelDraw.Hex("#881128");
                CapeInMid = PixelDraw.Hex("#cf1b3f");
                CapeInHi = PixelDraw.Hex("#ff476c");
            }
            else if (hasRoyalCape)
            {
                CapeOuterDark = PixelDraw.Hex("#24020e");
                CapeOuterMid = PixelDraw.Hex("#4c061f");
                CapeOuterHi = PixelDraw.Hex("#7c0f33");
                CapeInDark = PixelDraw.Hex("#8a0d26");
                CapeInMid = PixelDraw.Hex("#d91b42");
                CapeInHi = PixelDraw.Hex("#ff4769");
            }
            else
            {
                CapeOuterDark = PixelDraw.Hex("#210311");
                CapeOuterMid = PixelDraw.Hex("#3e0820");
                CapeOuterHi = PixelDraw.Hex("#611234");
                CapeInDark = PixelDraw.Hex("#780e28");
                CapeInMid = PixelDraw.Hex("#b8183b");
                CapeInHi = PixelDraw.Hex("#e62950");
            }

            CravatLight = hasGoldenGothic ? PixelDraw.Hex("#fef3c7") : PixelDraw.Hex("#f8fafc");
            CravatShade = hasGoldenGothic ? PixelDraw.Hex("#d9b978") : PixelDraw.Hex("#cbd5e1");
            RubyMid = PixelDraw.Hex("#e11d48");
            RubyHi = PixelDraw.Hex("#ff4d7d");
            RubyDark = PixelDraw.Hex("#881337");

            GoldDark = PixelDraw.Hex("#b45309");
            GoldMid = PixelDraw.Hex("#f59e0b");
            GoldHi = PixelDraw.Hex("#fef08a");

            HairDark = PixelDraw.Hex("#10071a");
            HairMid = PixelDraw.Hex("#1e1030");
            HairHi = hasGoldenGothic ? PixelDraw.Hex("#a16207") : (hasHair ? PixelDraw.Hex("#7e22ce") : PixelDraw.Hex("#33204d"));
            HairSpec = hasGoldenGothic ? PixelDraw.Hex("#fde047") : PixelDraw.Hex("#c084fc");
        }
    }

    /// <summary>Vampire sprite composition (4 directions, animated).</summary>
    internal static class VampireSpriteRenderer
    {
        internal static Sprite GetVampireSprite(
            bool hasHair,
            bool hasEyes,
            bool hasFangs,
            bool hasCape,
            bool hasRose,
            bool hasWings,
            int dir,
            int frame,
            bool isIdle = false,
            bool hasKingCrown = false,
            bool hasRoyalCape = false,
            bool hasGoldenGothic = false)
        {
            int d = WrapIndex(dir, 4);
            int f = isIdle ? WrapIndex(frame, 2) : WrapIndex(frame, 4);
            bool effectiveCape = hasCape || hasRoyalCape || hasGoldenGothic;
            bool effectiveEyes = hasEyes || hasGoldenGothic;

            string key = $"vamp_{hasHair}_{effectiveEyes}_{hasFangs}_{effectiveCape}_{hasRose}_{hasWings}_{d}_{f}_{isIdle}_{hasKingCrown}_{hasRoyalCape}_{hasGoldenGothic}";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            int texH = hasKingCrown ? 48 : 44;
            Texture2D tex = PixelDraw.CreateBlank(36, texH);
            bool mirrorLeft = d == 2;
            int renderDir = mirrorLeft ? 3 : d;

            VampireSpritePalette palette = new VampireSpritePalette(hasHair, effectiveCape, hasRoyalCape, hasGoldenGothic);

            int bob;
            int capeSway;
            int wingPhase;
            if (isIdle)
            {
                bob = f == 1 ? 1 : 0;
                capeSway = f == 1 ? 1 : 0;
                wingPhase = f == 1 ? 1 : 0;
            }
            else
            {
                bob = (f == 1 || f == 3) ? 1 : 0;
                capeSway = f == 1 ? 1 : (f == 3 ? -1 : 0);
                wingPhase = f;
            }

            float shadowRx = renderDir == 3 ? 7.6f : (effectiveCape ? 10.2f : 8.5f);
            DrawGroundShadow(tex, 18f, 3.2f, shadowRx, 2.2f, 0.44f);

            if (renderDir == 0 || renderDir == 1)
            {
                VampireSpriteFrontBackRenderer.Draw(
                    tex, renderDir, f, isIdle, bob, capeSway, wingPhase,
                    hasHair, effectiveEyes, hasFangs, effectiveCape, hasRose, hasWings, in palette,
                    hasKingCrown, hasRoyalCape, hasGoldenGothic);
            }
            else
            {
                VampireSpriteSideRenderer.Draw(
                    tex, f, isIdle, bob, capeSway, wingPhase,
                    hasHair, effectiveEyes, hasFangs, effectiveCape, hasRose, hasWings, in palette,
                    hasKingCrown, hasRoyalCape, hasGoldenGothic);
            }

            if (mirrorLeft)
            {
                FlipHorizontal(tex);
            }

            PixelDraw.AddPixelOutline(tex, OutlineCol, 6);
            float pivotY = hasKingCrown ? (0.08f * 44f / 48f) : 0.08f;
            Sprite sp = PixelDraw.ToSprite(tex, 25f, new Vector2(0.5f, pivotY));
            SpriteCache[key] = sp;
            return sp;
        }
    }
}
