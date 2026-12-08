using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Normalized wardrobe appearance parameters shared across gameplay, ascension, death,
    /// and victory coronation sprite services so custom outfits, hairstyles, hair colors,
    /// and accessories render consistently everywhere without reverting to the base skin.
    /// </summary>
    internal readonly struct ResolvedVampireAppearance
    {
        public readonly string OutfitId;
        public readonly string HairStyleId;
        public readonly string HairColorId;
        public readonly string AccessoryId;
        public readonly string HeadAccessoryId;
        public readonly string FaceAccessoryId;
        public readonly string NeckAccessoryId;
        public readonly string EyeColorId;
        public readonly string AuraColorId;
        public readonly bool EffectiveGolden;
        public readonly bool EffectiveCape;
        public readonly bool EffectiveEyes;
        public readonly bool EffectiveCrown;
        public readonly bool HasRoyalCape;
        public readonly bool MonochromeBowSuit;
        public readonly bool TallCanvas;
        public readonly VampireSpritePalette Palette;
        public readonly string KeySuffix;

        public ResolvedVampireAppearance(
            string outfitId,
            string hairStyleId,
            string hairColorId,
            string accessoryId,
            string headAccessoryId,
            string faceAccessoryId,
            string neckAccessoryId,
            string eyeColorId,
            string auraColorId,
            bool effectiveGolden,
            bool effectiveCape,
            bool effectiveEyes,
            bool effectiveCrown,
            bool hasRoyalCape,
            bool monochromeBowSuit,
            bool tallCanvas,
            in VampireSpritePalette palette)
        {
            OutfitId = outfitId;
            HairStyleId = hairStyleId;
            HairColorId = hairColorId;
            AccessoryId = accessoryId;
            HeadAccessoryId = headAccessoryId;
            FaceAccessoryId = faceAccessoryId;
            NeckAccessoryId = neckAccessoryId;
            EyeColorId = eyeColorId;
            AuraColorId = auraColorId;
            EffectiveGolden = effectiveGolden;
            EffectiveCape = effectiveCape;
            EffectiveEyes = effectiveEyes;
            EffectiveCrown = effectiveCrown;
            HasRoyalCape = hasRoyalCape;
            MonochromeBowSuit = monochromeBowSuit;
            TallCanvas = tallCanvas;
            Palette = palette;
            KeySuffix = $"{effectiveCrown}_{hasRoyalCape}_{effectiveGolden}_{outfitId}_{hairStyleId}_{hairColorId}_{headAccessoryId}_{faceAccessoryId}_{neckAccessoryId}_{eyeColorId}_{auraColorId}";
        }
    }

    /// <summary>
    /// Resolves <see cref="VampireAppearance"/> identically to <see cref="VampireSpriteRenderer"/>
    /// and stamps standard 36x48 front-facing wardrobe layers (hair, outfit accents, crown, accessories)
    /// onto larger animation canvases (ascension, death, coronation) at any pixel offset.
    /// </summary>
    internal static class VampireSpriteAppearanceOverlay
    {
        private const int LayerW = 36;
        private const int LayerH = 48;
        private static Texture2D _scratchLayer;
        private static readonly Color[] ClearBuffer = new Color[LayerW * LayerH];

        internal static ResolvedVampireAppearance Resolve(
            bool hasHair,
            bool hasEyes,
            bool hasCape,
            bool hasKingCrown,
            bool hasRoyalCape,
            bool hasGoldenGothic,
            VampireAppearance appearance)
        {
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
            string accessoryId = WardrobeCatalog.ResolvePrimaryLegacyAccessoryId(
                headAccessoryId, faceAccessoryId, neckAccessoryId);
            string eyeColorId = string.IsNullOrEmpty(appearance.EyeColorId)
                ? WardrobeCatalog.DefaultEyeColorId
                : appearance.EyeColorId;
            string auraColorId = string.IsNullOrEmpty(appearance.AuraColorId)
                ? WardrobeCatalog.DefaultAuraColorId
                : appearance.AuraColorId;

            WardrobeOutfitDef outfitDef = WardrobeCatalog.FindOutfit(outfitId);
            bool effectiveGolden = outfitId == "golden_gothic" || (string.IsNullOrEmpty(appearance.OutfitId) && hasGoldenGothic);
            bool effectiveCape = hasCape || hasRoyalCape || effectiveGolden || (outfitDef != null && outfitDef.ForcesCape);
            bool effectiveEyes = hasEyes || effectiveGolden;
            bool effectiveCrown = headAccessoryId == "royal_crown"
                || (hasKingCrown && (string.IsNullOrEmpty(headAccessoryId) || headAccessoryId == WardrobeCatalog.DefaultAccessoryId));
            bool monochromeBowSuit = outfitId == "cloister_sovereign" || outfitId == "black_rose_lord";
            bool tallCanvas = effectiveCrown || VampireSpriteAccessories.NeedsTallCanvas(headAccessoryId);

            VampireSpritePalette palette = new VampireSpritePalette(
                hasHair, effectiveCape, hasRoyalCape, effectiveGolden, outfitId, hairColorId, eyeColorId);

            return new ResolvedVampireAppearance(
                outfitId, hairStyleId, hairColorId, accessoryId,
                headAccessoryId, faceAccessoryId, neckAccessoryId,
                eyeColorId, auraColorId,
                effectiveGolden, effectiveCape, effectiveEyes, effectiveCrown,
                hasRoyalCape, monochromeBowSuit, tallCanvas, in palette);
        }

        internal static bool IsHeadwearAccessory(string accessoryId)
        {
            if (string.IsNullOrEmpty(accessoryId) || accessoryId == "none") return false;
            WardrobeAccessoryDef def = WardrobeCatalog.FindAccessory(accessoryId);
            return def != null && def.IsHeadwear;
        }

        private static Texture2D AcquireScratch()
        {
            if (_scratchLayer == null)
            {
                _scratchLayer = new Texture2D(LayerW, LayerH, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
            }
            _scratchLayer.SetPixels(ClearBuffer);
            return _scratchLayer;
        }

        private static void BlitScratch(
            Texture2D dst, Texture2D src, int dx, int dy,
            int minSrcX = 0, int maxSrcX = LayerW - 1,
            int minSrcY = 0, int maxSrcY = LayerH - 1,
            bool skipLowArmCuffs = false)
        {
            int x0 = Mathf.Clamp(minSrcX, 0, LayerW - 1);
            int x1 = Mathf.Clamp(maxSrcX, 0, LayerW - 1);
            int y0 = Mathf.Clamp(minSrcY, 0, LayerH - 1);
            int y1 = Mathf.Clamp(maxSrcY, 0, LayerH - 1);

            for (int y = y0; y <= y1; y++)
            {
                int ty = y + dy;
                if (ty < 0 || ty >= dst.height) continue;
                for (int x = x0; x <= x1; x++)
                {
                    // Skip low hanging arm cuffs (x=7..9 & x=26..28, y<20) on poses with raised/flung arms
                    if (skipLowArmCuffs && y < 20 && (x < 10 || x > 25))
                        continue;

                    Color c = src.GetPixel(x, y);
                    if (c.a <= 0.001f) continue;
                    int tx = x + dx;
                    if (tx < 0 || tx >= dst.width) continue;
                    if (c.a >= 0.999f) dst.SetPixel(tx, ty, c);
                    else PixelDraw.BlendPx(dst, tx, ty, c);
                }
            }
        }

        /// <summary>Stamps front-facing custom hairstyle anchored to a head whose bottom-center is (cx, headY).</summary>
        internal static void StampHairFront(
            Texture2D dst, int cx, int headY, bool hasHair,
            Color dark, Color mid, Color hi, Color spec,
            string hairStyleId)
        {
            Texture2D layer = AcquireScratch();
            VampireSpriteHair.DrawVampireHairFront(layer, 0, hasHair, dark, mid, hi, spec, hairStyleId);
            BlitScratch(dst, layer, cx - 18, headY - 25);
        }

        /// <summary>Stamps front-facing outfit accents (or Golden Gothic filigree) anchored to torso (cx, torsoY).</summary>
        internal static void StampOutfitAccentsFront(
            Texture2D dst, int cx, int torsoY,
            in ResolvedVampireAppearance resolved,
            bool armsRaisedOrFlung = false,
            int minSrcX = 0, int maxSrcX = LayerW - 1)
        {
            if (resolved.OutfitId == WardrobeCatalog.DefaultOutfitId && !resolved.EffectiveGolden)
                return;

            Texture2D layer = AcquireScratch();
            if (resolved.EffectiveGolden)
                VampireSpriteCrown.DrawGoldenGothicAccentsFrontBack(layer, 0, false, in resolved.Palette);
            else
                VampireSpriteOutfitAccents.DrawFrontBack(layer, 0, false, resolved.OutfitId, in resolved.Palette);

            BlitScratch(dst, layer, cx - 18, torsoY - 14, minSrcX, maxSrcX, 0, LayerH - 1, armsRaisedOrFlung);
        }

        /// <summary>Stamps front-facing neck accessory (bat necklace, crimson scarf, black rose brooch) anchored to torso (cx, torsoY).</summary>
        internal static void StampTorsoAccessoryFront(
            Texture2D dst, int cx, int torsoY,
            in ResolvedVampireAppearance resolved)
        {
            string neckId = resolved.NeckAccessoryId;
            if (string.IsNullOrEmpty(neckId) || neckId == WardrobeCatalog.DefaultAccessoryId)
                return;
            Texture2D layer = AcquireScratch();
            VampireSpriteAccessories.DrawFrontBack(layer, 0, false, neckId, in resolved.Palette);
            BlitScratch(dst, layer, cx - 18, torsoY - 14);
        }

        /// <summary>Stamps front-facing face accessories, then Royal Crown or head accessories (hats) anchored to (cx, headY).</summary>
        internal static void StampHeadCrownAndAccessoriesFront(
            Texture2D dst, int cx, int headY,
            in ResolvedVampireAppearance resolved,
            bool? overrideCrown = null)
        {
            bool drawCrown = overrideCrown ?? resolved.EffectiveCrown;
            int dx = cx - 18;
            int dy = headY - 25;

            // 1. Face accessory first (glasses, gold monocle, masquerade mask)
            string faceId = resolved.FaceAccessoryId;
            if (!string.IsNullOrEmpty(faceId) && faceId != WardrobeCatalog.DefaultAccessoryId)
            {
                Texture2D faceLayer = AcquireScratch();
                VampireSpriteAccessories.DrawFrontBack(faceLayer, 0, false, faceId, in resolved.Palette);
                BlitScratch(dst, faceLayer, dx, dy);
            }

            // 2. Head slot: Royal Crown OR headwear accessory (never overlapping)
            if (drawCrown)
            {
                Texture2D crownLayer = AcquireScratch();
                VampireSpriteCrown.DrawCrownFrontBack(crownLayer, 0, false, in resolved.Palette);
                BlitScratch(dst, crownLayer, dx, dy);
                return;
            }

            string headId = resolved.HeadAccessoryId;
            if (string.IsNullOrEmpty(headId) || headId == WardrobeCatalog.DefaultAccessoryId || headId == "royal_crown")
                return;

            Texture2D headLayer = AcquireScratch();
            VampireSpriteAccessories.DrawFrontBack(headLayer, 0, false, headId, in resolved.Palette);
            BlitScratch(dst, headLayer, dx, dy);
        }
    }
}
