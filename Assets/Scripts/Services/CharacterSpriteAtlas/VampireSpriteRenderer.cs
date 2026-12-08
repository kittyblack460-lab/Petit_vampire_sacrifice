using UnityEngine;
using static CrimsonCampus.CharacterSpriteCommon;

namespace CrimsonCampus
{
    /// <summary>Shared color palette for vampire sprite rendering (outfits + hair + eye colors).</summary>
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
        public readonly Color EyeDark, EyeMid, EyeHi;
        public readonly bool HasCustomEyes;

        public VampireSpritePalette(
            bool hasHair,
            bool hasCape,
            bool hasRoyalCape = false,
            bool hasGoldenGothic = false,
            string outfitId = "classic",
            string hairColorId = "midnight",
            string eyeColorId = "default")
        {
            SkinMid = PixelDraw.Hex("#fff0f4");
            SkinShade = PixelDraw.Hex("#e3c5d1");
            SkinHi = PixelDraw.Hex("#ffffff");

            RubyMid = PixelDraw.Hex("#e11d48");
            RubyHi = PixelDraw.Hex("#ff4d7d");
            RubyDark = PixelDraw.Hex("#881337");

            GoldDark = PixelDraw.Hex("#b45309");
            GoldMid = PixelDraw.Hex("#f59e0b");
            GoldHi = PixelDraw.Hex("#fef08a");

            string effectiveOutfit = string.IsNullOrEmpty(outfitId)
                ? (hasGoldenGothic ? "golden_gothic" : WardrobeCatalog.DefaultOutfitId)
                : outfitId;
            bool isGolden = effectiveOutfit == "golden_gothic" || hasGoldenGothic;

            // Boots & metal defaults
            BootDark = isGolden ? PixelDraw.Hex("#16100d") : PixelDraw.Hex("#110a1a");
            BootMid = isGolden ? PixelDraw.Hex("#2b1e16") : PixelDraw.Hex("#241833");
            BootHi = isGolden ? PixelDraw.Hex("#6b4f26") : PixelDraw.Hex("#43305c");
            Silver = isGolden ? PixelDraw.Hex("#fde047") : PixelDraw.Hex("#d8e1ec");
            CravatLight = isGolden ? PixelDraw.Hex("#fef3c7") : PixelDraw.Hex("#f8fafc");
            CravatShade = isGolden ? PixelDraw.Hex("#d9b978") : PixelDraw.Hex("#cbd5e1");

            // Outfit coat & cape palette
            switch (effectiveOutfit)
            {
                case "campus":
                    CoatDark = PixelDraw.Hex("#0d1736");
                    CoatMid = PixelDraw.Hex("#172554");
                    CoatHi = PixelDraw.Hex("#2b458f");
                    CapeOuterDark = PixelDraw.Hex("#0b132b");
                    CapeOuterMid = PixelDraw.Hex("#16244f");
                    CapeOuterHi = PixelDraw.Hex("#294180");
                    CapeInDark = PixelDraw.Hex("#7f1d1d");
                    CapeInMid = PixelDraw.Hex("#b91c1c");
                    CapeInHi = PixelDraw.Hex("#ef4444");
                    break;

                case "crimson_noble":
                    CoatDark = PixelDraw.Hex("#360715");
                    CoatMid = PixelDraw.Hex("#630e27");
                    CoatHi = PixelDraw.Hex("#991b3e");
                    CapeOuterDark = PixelDraw.Hex("#290410");
                    CapeOuterMid = PixelDraw.Hex("#4f091f");
                    CapeOuterHi = PixelDraw.Hex("#7d1233");
                    CapeInDark = PixelDraw.Hex("#78350f");
                    CapeInMid = PixelDraw.Hex("#b45309");
                    CapeInHi = PixelDraw.Hex("#f59e0b");
                    CravatLight = PixelDraw.Hex("#fef3c7");
                    CravatShade = PixelDraw.Hex("#e2cfa5");
                    break;

                case "ivory_prince":
                    CoatDark = PixelDraw.Hex("#a89f8d");
                    CoatMid = PixelDraw.Hex("#dcd4c3");
                    CoatHi = PixelDraw.Hex("#f5f0e6");
                    CapeOuterDark = PixelDraw.Hex("#7a7265");
                    CapeOuterMid = PixelDraw.Hex("#bfb6a4");
                    CapeOuterHi = PixelDraw.Hex("#ebe5d8");
                    CapeInDark = PixelDraw.Hex("#7a0b24");
                    CapeInMid = PixelDraw.Hex("#be123c");
                    CapeInHi = PixelDraw.Hex("#f43f5e");
                    BootDark = PixelDraw.Hex("#140d14");
                    BootMid = PixelDraw.Hex("#261926");
                    BootHi = PixelDraw.Hex("#4a334a");
                    break;

                case "amethyst_goth":
                    CoatDark = PixelDraw.Hex("#0f051c");
                    CoatMid = PixelDraw.Hex("#210d3d");
                    CoatHi = PixelDraw.Hex("#4c1d95");
                    CapeOuterDark = PixelDraw.Hex("#110421");
                    CapeOuterMid = PixelDraw.Hex("#2e1065");
                    CapeOuterHi = PixelDraw.Hex("#581c87");
                    CapeInDark = PixelDraw.Hex("#581c87");
                    CapeInMid = PixelDraw.Hex("#9333ea");
                    CapeInHi = PixelDraw.Hex("#c084fc");
                    Silver = PixelDraw.Hex("#e9d5ff");
                    break;

                case "cloister_sovereign":
                    // Full deep dark emerald green suit & cape (with red neck bow accent)
                    BootDark = PixelDraw.Hex("#031710");
                    BootMid = PixelDraw.Hex("#072e21");
                    BootHi = PixelDraw.Hex("#115942");
                    CoatDark = PixelDraw.Hex("#05241b");
                    CoatMid = PixelDraw.Hex("#0b4232");
                    CoatHi = PixelDraw.Hex("#166e54");
                    CapeOuterDark = PixelDraw.Hex("#041c15");
                    CapeOuterMid = PixelDraw.Hex("#083628");
                    CapeOuterHi = PixelDraw.Hex("#135c46");
                    CapeInDark = PixelDraw.Hex("#093d2d");
                    CapeInMid = PixelDraw.Hex("#126149");
                    CapeInHi = PixelDraw.Hex("#1e8767");
                    CravatLight = PixelDraw.Hex("#0b4232");
                    CravatShade = PixelDraw.Hex("#05241b");
                    Silver = PixelDraw.Hex("#34d399");
                    break;

                case "black_rose_lord":
                    // Full deep dark purple suit & cape (with red neck bow accent)
                    BootDark = PixelDraw.Hex("#10041c");
                    BootMid = PixelDraw.Hex("#200a38");
                    BootHi = PixelDraw.Hex("#3d1666");
                    CoatDark = PixelDraw.Hex("#18072b");
                    CoatMid = PixelDraw.Hex("#2e0f52");
                    CoatHi = PixelDraw.Hex("#501f85");
                    CapeOuterDark = PixelDraw.Hex("#130521");
                    CapeOuterMid = PixelDraw.Hex("#250c42");
                    CapeOuterHi = PixelDraw.Hex("#431970");
                    CapeInDark = PixelDraw.Hex("#2a0e4a");
                    CapeInMid = PixelDraw.Hex("#491b7a");
                    CapeInHi = PixelDraw.Hex("#6e2eb0");
                    CravatLight = PixelDraw.Hex("#2e0f52");
                    CravatShade = PixelDraw.Hex("#18072b");
                    Silver = PixelDraw.Hex("#c084fc");
                    break;

                case "golden_gothic":
                    // Full gleaming solid gold royal suit & cape (encrusted with multicolored gemstones)
                    BootDark = PixelDraw.Hex("#6b3c06");
                    BootMid = PixelDraw.Hex("#a6630a");
                    BootHi = PixelDraw.Hex("#eab308");
                    CoatDark = PixelDraw.Hex("#854d0e");
                    CoatMid = PixelDraw.Hex("#d4930d");
                    CoatHi = PixelDraw.Hex("#fde047");
                    CapeOuterDark = PixelDraw.Hex("#784209");
                    CapeOuterMid = PixelDraw.Hex("#ba750c");
                    CapeOuterHi = PixelDraw.Hex("#f5c22c");
                    CapeInDark = PixelDraw.Hex("#9c5a09");
                    CapeInMid = PixelDraw.Hex("#e09f18");
                    CapeInHi = PixelDraw.Hex("#fef08a");
                    CravatLight = PixelDraw.Hex("#fef08a");
                    CravatShade = PixelDraw.Hex("#eab308");
                    Silver = PixelDraw.Hex("#fef9c3");
                    break;

                default:
                    bool regalCoat = hasCape || hasRoyalCape;
                    CoatDark = regalCoat ? PixelDraw.Hex("#170410") : PixelDraw.Hex("#120d1f");
                    CoatMid = regalCoat ? PixelDraw.Hex("#2b091e") : PixelDraw.Hex("#1f1833");
                    CoatHi = regalCoat ? PixelDraw.Hex("#4a1233") : PixelDraw.Hex("#352a54");
                    if (hasRoyalCape)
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
                    break;
            }

            // Hair color ramp from WardrobeCatalog (preserving golden sheen on midnight + golden gothic)
            string effectiveColor = string.IsNullOrEmpty(hairColorId) ? WardrobeCatalog.DefaultHairColorId : hairColorId;
            if (effectiveColor == WardrobeCatalog.DefaultHairColorId)
            {
                HairDark = PixelDraw.Hex("#10071a");
                HairMid = PixelDraw.Hex("#1e1030");
                HairHi = isGolden ? PixelDraw.Hex("#a16207") : (hasHair ? PixelDraw.Hex("#7e22ce") : PixelDraw.Hex("#33204d"));
                HairSpec = isGolden ? PixelDraw.Hex("#fde047") : PixelDraw.Hex("#c084fc");
            }
            else
            {
                WardrobeHairColorDef hc = WardrobeCatalog.FindHairColor(effectiveColor);
                HairDark = PixelDraw.Hex(hc.DarkHex);
                HairMid = PixelDraw.Hex(hc.MidHex);
                HairHi = PixelDraw.Hex(hc.HiHex);
                HairSpec = PixelDraw.Hex(hc.SpecHex);
            }

            // Custom eye color ramp from WardrobeCatalog
            string effectiveEyeColor = string.IsNullOrEmpty(eyeColorId) ? WardrobeCatalog.DefaultEyeColorId : eyeColorId;
            WardrobeEyeColorDef eyeDef = WardrobeCatalog.FindEyeColor(effectiveEyeColor);
            HasCustomEyes = !string.IsNullOrEmpty(eyeColorId)
                && eyeColorId != WardrobeCatalog.DefaultEyeColorId
                && eyeDef != null
                && eyeDef.Id != WardrobeCatalog.DefaultEyeColorId;
            EyeDark = PixelDraw.Hex(eyeDef.DarkHex);
            EyeMid = PixelDraw.Hex(eyeDef.MidHex);
            EyeHi = PixelDraw.Hex(eyeDef.HiHex);
        }
    }

    /// <summary>Vampire sprite composition (4 directions, animated, wardrobe-aware).</summary>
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
            bool hasGoldenGothic = false,
            VampireAppearance appearance = default)
        {
            int d = WrapIndex(dir, 4);
            int f = isIdle ? WrapIndex(frame, 2) : WrapIndex(frame, 4);

            string outfitId = string.IsNullOrEmpty(appearance.OutfitId)
                ? (hasGoldenGothic ? "golden_gothic" : WardrobeCatalog.DefaultOutfitId)
                : appearance.OutfitId;
            string hairStyleId = string.IsNullOrEmpty(appearance.HairStyleId)
                ? WardrobeCatalog.DefaultHairStyleId
                : appearance.HairStyleId;
            string hairColorId = string.IsNullOrEmpty(appearance.HairColorId)
                ? WardrobeCatalog.DefaultHairColorId
                : appearance.HairColorId;
            string headAccessoryId = string.IsNullOrEmpty(appearance.HeadAccessoryId)
                ? WardrobeCatalog.DefaultAccessoryId
                : appearance.HeadAccessoryId;
            string faceAccessoryId = string.IsNullOrEmpty(appearance.FaceAccessoryId)
                ? WardrobeCatalog.DefaultAccessoryId
                : appearance.FaceAccessoryId;
            string neckAccessoryId = string.IsNullOrEmpty(appearance.NeckAccessoryId)
                ? WardrobeCatalog.DefaultAccessoryId
                : appearance.NeckAccessoryId;
            if (headAccessoryId == WardrobeCatalog.DefaultAccessoryId
                && faceAccessoryId == WardrobeCatalog.DefaultAccessoryId
                && neckAccessoryId == WardrobeCatalog.DefaultAccessoryId
                && !string.IsNullOrEmpty(appearance.AccessoryId)
                && appearance.AccessoryId != WardrobeCatalog.DefaultAccessoryId)
            {
                WardrobeAccessorySlot legacySlot = WardrobeCatalog.GetSlotForAccessoryId(appearance.AccessoryId);
                if (legacySlot == WardrobeAccessorySlot.Head) headAccessoryId = appearance.AccessoryId;
                else if (legacySlot == WardrobeAccessorySlot.Face) faceAccessoryId = appearance.AccessoryId;
                else neckAccessoryId = appearance.AccessoryId;
            }
            string eyeColorId = string.IsNullOrEmpty(appearance.EyeColorId)
                ? WardrobeCatalog.DefaultEyeColorId
                : appearance.EyeColorId;

            WardrobeOutfitDef outfitDef = WardrobeCatalog.FindOutfit(outfitId);
            bool effectiveGolden = outfitId == "golden_gothic" || (string.IsNullOrEmpty(appearance.OutfitId) && hasGoldenGothic);
            bool effectiveCape = hasCape || hasRoyalCape || effectiveGolden || (outfitDef != null && outfitDef.ForcesCape);
            bool effectiveEyes = hasEyes || effectiveGolden;
            bool effectiveCrown = headAccessoryId == "royal_crown"
                || (hasKingCrown && (string.IsNullOrEmpty(headAccessoryId) || headAccessoryId == WardrobeCatalog.DefaultAccessoryId));
            bool tallCanvas = effectiveCrown || VampireSpriteAccessories.NeedsTallCanvas(headAccessoryId);

            string key = $"vamp_{hasHair}_{effectiveEyes}_{hasFangs}_{effectiveCape}_{hasRose}_{hasWings}_{d}_{f}_{isIdle}_{effectiveCrown}_{hasRoyalCape}_{effectiveGolden}_{outfitId}_{hairStyleId}_{hairColorId}_{headAccessoryId}_{faceAccessoryId}_{neckAccessoryId}_{eyeColorId}";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            int texH = tallCanvas ? 48 : 44;
            Texture2D tex = PixelDraw.CreateBlank(36, texH);
            bool mirrorLeft = d == 2;
            int renderDir = mirrorLeft ? 3 : d;

            VampireSpritePalette palette = new VampireSpritePalette(
                hasHair, effectiveCape, hasRoyalCape, effectiveGolden, outfitId, hairColorId, eyeColorId);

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
                    effectiveCrown, hasRoyalCape, effectiveGolden, outfitId, hairStyleId,
                    headAccessoryId, faceAccessoryId, neckAccessoryId);
            }
            else
            {
                VampireSpriteSideRenderer.Draw(
                    tex, f, isIdle, bob, capeSway, wingPhase,
                    hasHair, effectiveEyes, hasFangs, effectiveCape, hasRose, hasWings, in palette,
                    effectiveCrown, hasRoyalCape, effectiveGolden, outfitId, hairStyleId,
                    headAccessoryId, faceAccessoryId, neckAccessoryId);
            }

            if (mirrorLeft)
            {
                FlipHorizontal(tex);
            }

            PixelDraw.AddPixelOutline(tex, OutlineCol, 6);
            float pivotY = tallCanvas ? (0.08f * 44f / 48f) : 0.08f;
            Sprite sp = PixelDraw.ToSprite(tex, 25f, new Vector2(0.5f, pivotY));
            SpriteCache[key] = sp;
            return sp;
        }
    }
}
