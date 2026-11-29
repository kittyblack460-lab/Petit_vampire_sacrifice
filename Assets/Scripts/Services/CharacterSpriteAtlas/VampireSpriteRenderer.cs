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

        public VampireSpritePalette(bool hasHair, bool hasCape)
        {
            SkinMid = PixelDraw.Hex("#fff0f4");
            SkinShade = PixelDraw.Hex("#e3c5d1");
            SkinHi = PixelDraw.Hex("#ffffff");

            BootDark = PixelDraw.Hex("#110a1a");
            BootMid = PixelDraw.Hex("#241833");
            BootHi = PixelDraw.Hex("#43305c");
            Silver = PixelDraw.Hex("#d8e1ec");

            CoatDark = hasCape ? PixelDraw.Hex("#170410") : PixelDraw.Hex("#120d1f");
            CoatMid = hasCape ? PixelDraw.Hex("#2b091e") : PixelDraw.Hex("#1f1833");
            CoatHi = hasCape ? PixelDraw.Hex("#4a1233") : PixelDraw.Hex("#352a54");

            CapeOuterDark = PixelDraw.Hex("#210311");
            CapeOuterMid = PixelDraw.Hex("#3e0820");
            CapeOuterHi = PixelDraw.Hex("#611234");
            CapeInDark = PixelDraw.Hex("#780e28");
            CapeInMid = PixelDraw.Hex("#b8183b");
            CapeInHi = PixelDraw.Hex("#e62950");

            CravatLight = PixelDraw.Hex("#f8fafc");
            CravatShade = PixelDraw.Hex("#cbd5e1");
            RubyMid = PixelDraw.Hex("#e11d48");
            RubyHi = PixelDraw.Hex("#ff4d7d");
            RubyDark = PixelDraw.Hex("#881337");

            GoldDark = PixelDraw.Hex("#b45309");
            GoldMid = PixelDraw.Hex("#f59e0b");
            GoldHi = PixelDraw.Hex("#fef08a");

            HairDark = PixelDraw.Hex("#10071a");
            HairMid = PixelDraw.Hex("#1e1030");
            HairHi = hasHair ? PixelDraw.Hex("#7e22ce") : PixelDraw.Hex("#33204d");
            HairSpec = PixelDraw.Hex("#c084fc");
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
            bool isIdle = false)
        {
            int d = WrapIndex(dir, 4);
            int f = isIdle ? WrapIndex(frame, 2) : WrapIndex(frame, 4);

            string key = $"vamp_{hasHair}_{hasEyes}_{hasFangs}_{hasCape}_{hasRose}_{hasWings}_{d}_{f}_{isIdle}";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(36, 44);
            bool mirrorLeft = d == 2;
            int renderDir = mirrorLeft ? 3 : d;

            VampireSpritePalette palette = new VampireSpritePalette(hasHair, hasCape);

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

            float shadowRx = renderDir == 3 ? 7.6f : (hasCape ? 10.2f : 8.5f);
            DrawGroundShadow(tex, 18f, 3.2f, shadowRx, 2.2f, 0.44f);

            if (renderDir == 0 || renderDir == 1)
            {
                VampireSpriteFrontBackRenderer.Draw(
                    tex, renderDir, f, isIdle, bob, capeSway, wingPhase,
                    hasHair, hasEyes, hasFangs, hasCape, hasRose, hasWings, in palette);
            }
            else
            {
                VampireSpriteSideRenderer.Draw(
                    tex, f, isIdle, bob, capeSway, wingPhase,
                    hasHair, hasEyes, hasFangs, hasCape, hasRose, hasWings, in palette);
            }

            if (mirrorLeft)
            {
                FlipHorizontal(tex);
            }

            PixelDraw.AddPixelOutline(tex, OutlineCol, 6);
            Sprite sp = PixelDraw.ToSprite(tex, 25f, new Vector2(0.5f, 0.08f));
            SpriteCache[key] = sp;
            return sp;
        }
    }
}
