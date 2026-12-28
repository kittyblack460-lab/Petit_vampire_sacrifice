using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Facade: public API unchanged, implementation delegated to Services/PixelSprite/*.
    /// </summary>
    public static class PixelSpriteFactory
    {
        public static Texture2D CreateBlankTex(int w, int h)
        {
            return PixelDrawing.CreateBlankTex(w, h);
        }

        public static Texture2D GetUiTexture(string name)
        {
            return PixelUiIconService.GetUiTexture(name);
        }

        public static Font GetGothicFont(string name)
        {
            return PixelFontService.GetGothicFont(name);
        }

        // =====================================================================
        // 1. CHARACTERS (DELEGATED TO CharacterSpriteAtlas)
        // =====================================================================
        public static Sprite GetVampireSprite(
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
            return CharacterSpriteAtlas.GetVampireSprite(
                hasHair, hasEyes, hasFangs, hasCape, hasRose, hasWings, dir, frame, isIdle,
                hasKingCrown, hasRoyalCape, hasGoldenGothic, appearance);
        }

        public static Sprite GetVampireSprite(
            bool hasHair,
            bool hasEyes,
            bool hasCape,
            bool hasRose,
            bool hasWings,
            int dir,
            int frame)
        {
            return CharacterSpriteAtlas.GetVampireSprite(
                hasHair, hasEyes, false, hasCape, hasRose, hasWings, dir, frame, false);
        }

        public static Sprite GetBatDashSprite(int frame)
        {
            return CharacterSpriteAtlas.GetBatDashSprite(frame);
        }

        public static Sprite GetBloodFormSprite(int dir, int frame, bool isIdle = false)
        {
            return CharacterSpriteAtlas.GetBloodFormSprite(dir, frame, isIdle);
        }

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
            return CharacterSpriteAtlas.GetVampireAscensionSprite(
                pose, frame, hasHair, hasEyes, hasFangs, hasCape, hasRose, hasWings,
                hasKingCrown, hasRoyalCape, hasGoldenGothic, appearance);
        }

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
            return CharacterSpriteAtlas.GetVampireDeathSprite(
                pose, frame, hasHair, hasEyes, hasFangs, hasCape, hasRose, hasWings,
                hasKingCrown, hasRoyalCape, hasGoldenGothic, appearance);
        }

        public static Sprite GetDeathFloorBloodPoolSprite()
        {
            return CharacterSpriteAtlas.GetDeathFloorBloodPoolSprite();
        }

        public static Sprite GetGirlSprite(GirlArchetype type, bool isFollowing, int dir, int frame, int variant = 0)
        {
            Sprite design = CharacterDesignArt.GetGirl(CharacterDesignArt.Mode, type.Index, isFollowing, dir == 2, frame * 2, frame == 0);
            if (design != null) return design;
            return CharacterSpriteAtlas.GetGirlSprite(type, isFollowing, dir, frame, variant);
        }

        public static Sprite GetHunterSprite(int frame, bool isAiming = false, int powerTier = 0)
        {
            return CharacterSpriteAtlas.GetHunterSprite(frame, isAiming, powerTier);
        }

        public static Sprite GetHunterEliteSprite(int frame, bool isAiming = false, int powerTier = 0)
        {
            return PixelCharacterArt.GetHunterEliteSprite(frame, isAiming, powerTier);
        }

        public static Sprite GetWerewolfSprite(int frame, bool isLunging = false, int powerTier = 0)
        {
            Sprite design = CharacterDesignArt.GetWerewolf(CharacterDesignArt.Mode, false, frame * 2);
            if (design != null) return design;
            return CharacterSpriteAtlas.GetWerewolfSprite(frame, isLunging, powerTier);
        }

        public static Sprite GetWerewolfLungeSprite()
        {
            Sprite design = CharacterDesignArt.GetWerewolf(CharacterDesignArt.Mode, false, 2);
            if (design != null) return design;
            return PixelCharacterArt.GetWerewolfLungeSprite();
        }

        public static Sprite GetWerewolfLungeSprite(int frame, int powerTier = 0)
        {
            Sprite design = CharacterDesignArt.GetWerewolf(CharacterDesignArt.Mode, false, frame * 2);
            if (design != null) return design;
            return PixelCharacterArt.GetWerewolfLungeSprite(frame, powerTier);
        }

        public static Sprite GetWerewolfAlphaSprite(int frame, bool isLunging = false, int powerTier = 0)
        {
            Sprite design = CharacterDesignArt.GetWerewolf(CharacterDesignArt.Mode, true, frame * 2);
            if (design != null) return design;
            return PixelCharacterArt.GetWerewolfAlphaSprite(frame, isLunging, powerTier);
        }

        public static Sprite GetPackHoundSprite(int frame, bool isSprinting = false)
        {
            return CharacterSpriteAtlas.GetPackHoundSprite(frame, isSprinting);
        }

        public static Sprite GetExorcistSprite(int frame, bool isCasting = false, int powerTier = 0)
        {
            Sprite design = CharacterDesignArt.GetPriest(CharacterDesignArt.Mode, frame * 2);
            if (design != null) return design;
            return CharacterSpriteAtlas.GetExorcistSprite(frame, isCasting, powerTier);
        }

        public static Sprite GetTeddyBearSprite(bool isDark)
        {
            return CharacterSpriteAtlas.GetTeddyBearSprite(isDark);
        }

        public static Sprite GetSealedRoseSprite(int wiltStage, int animFrame)
        {
            return CharacterSpriteAtlas.GetSealedRoseSprite(wiltStage, animFrame);
        }

        public static Sprite GetVarehimSprite(int frame)
        {
            return CharacterSpriteAtlas.GetVarehimSprite(frame);
        }

        public static Sprite GetVarehimRunicCircleSprite(int frame)
        {
            return CharacterSpriteAtlas.GetVarehimRunicCircleSprite(frame);
        }

        // =====================================================================
        // 2. CAMPUS WORLD & ARCHITECTURE (DELEGATED TO EnvironmentSpriteAtlas)
        // =====================================================================
        public static Sprite GetSolidRectSprite(string key, int w, int h, Color c, float ppu = 16f)
        {
            return PixelProceduralSprites.GetSolidRectSprite(key, w, h, c, ppu);
        }

        public static Sprite GetGrassTileSprite()
        {
            return EnvironmentSpriteAtlas.GetGrassTileSprite();
        }

        public static Sprite GetCobbleTileSprite(bool isPlaza = false)
        {
            return EnvironmentSpriteAtlas.GetCobbleTileSprite(isPlaza);
        }

        public static Sprite GetBloodSplatterSprite(int variant)
        {
            return PixelWorldArt.GetBloodSplatterSprite(variant);
        }

        public static Sprite GetBuildingSprite(BuildingData b)
        {
            return EnvironmentSpriteAtlas.GetBuildingSprite(b);
        }

        public static Sprite GetTreeSprite(int style)
        {
            return EnvironmentSpriteAtlas.GetTreeSprite(style);
        }

        public static Sprite GetTreeSprite(bool crimson)
        {
            return EnvironmentSpriteAtlas.GetTreeSprite(crimson ? 0 : 2);
        }

        public static Sprite GetLampSprite()
        {
            return EnvironmentSpriteAtlas.GetLampSprite();
        }

        public static Sprite GetAltarSprite()
        {
            return EnvironmentSpriteAtlas.GetAltarSigilSprite(false);
        }

        public static Sprite GetAltarAscensionSprite()
        {
            return PixelWorldArt.GetAltarAscensionSprite();
        }

        // =====================================================================
        // 3. VFX, AURA & SIGILS (DELEGATED TO VfxSpriteAtlas + GEOMETRIC HELPERS)
        // =====================================================================
        public static Sprite GetCharmAuraSprite(bool bloodMoon = false)
        {
            return VfxSpriteAtlas.GetCharmAuraSprite(bloodMoon);
        }

        public static Sprite GetCharmAuraSprite(float power01)
        {
            return VfxSpriteAtlas.GetCharmAuraSprite(power01);
        }

        public static Sprite GetLightBeamSprite()
        {
            return VfxSpriteAtlas.GetLightBeamSprite();
        }

        public static Sprite GetPixelHeartSprite(Color col)
        {
            return VfxSpriteAtlas.GetPixelHeartSprite(col);
        }

        public static Sprite GetBloodOrbSprite()
        {
            return VfxSpriteAtlas.GetBloodOrbSprite();
        }

        public static Sprite GetFangBiteSprite()
        {
            return PixelVfxArt.GetFangBiteSprite();
        }

        public static Sprite GetLungeTelegraphSprite()
        {
            return PixelVfxArt.GetLungeTelegraphSprite();
        }

        public static Sprite GetSilverBoltSprite()
        {
            return PixelVfxArt.GetSilverBoltSprite();
        }

        public static Sprite GetBloodShieldSprite()
        {
            return PixelVfxArt.GetBloodShieldSprite();
        }

        public static Sprite GetPerfectDodgeRingSprite()
        {
            return PixelVfxArt.GetPerfectDodgeRingSprite();
        }

        public static Sprite GetAscensionBeamSprite()
        {
            return PixelVfxArt.GetAscensionBeamSprite();
        }

        public static Sprite GetThreatSkullAuraSprite()
        {
            return PixelVfxArt.GetThreatSkullAuraSprite();
        }

        public static Sprite GetMiniBatParticleSprite(int frame = 0)
        {
            return VfxSpriteAtlas.GetMiniBatSprite(frame);
        }

        public static Sprite GetRingSprite(string key, int size, Color fill, Color border, float borderThickness = 2f)
        {
            return PixelProceduralSprites.GetRingSprite(key, size, fill, border, borderThickness);
        }

        public static Sprite GetPentagramSigilSprite(string key, int size, Color mainColor, Color accentColor)
        {
            return PixelProceduralSprites.GetPentagramSigilSprite(key, size, mainColor, accentColor);
        }

        // =====================================================================
        // 4. UI ICONS (16x16 NEON PIXEL ATLAS + GOTHICART UI ICONS, ZERO EMOJI)
        // =====================================================================
        public static Texture2D GetUiIcon(string iconKey)
        {
            return PixelUiIconService.GetUiIcon(iconKey);
        }

        public static Texture2D GetEternalRoseTexture(float speedFps = 5.5f, float phaseOffset = 0f)
        {
            return EternalRoseAnimService.GetAnimatedTexture(speedFps, phaseOffset);
        }

        public static Sprite GetEternalRoseSprite(float ppu = 52f, float speedFps = 5.5f, float phaseOffset = 0f)
        {
            return EternalRoseAnimService.GetAnimatedSprite(speedFps, ppu, phaseOffset);
        }

        public static Texture2D GetBloodDropTexture(float speedFps = 9.5f, float phaseOffset = 0f)
        {
            return BloodDropAnimService.GetAnimatedTexture(speedFps, phaseOffset);
        }

        public static Sprite GetBloodDropSprite(float ppu = 32f, float speedFps = 9.5f, float phaseOffset = 0f)
        {
            return BloodDropAnimService.GetAnimatedSprite(speedFps, ppu, phaseOffset);
        }
    }
}
