using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// High-craft procedural pixel-art character sprite atlas and 16x16 UI icon library.
    /// Facade: delegates to the sub-services in Services/CharacterSpriteAtlas.
    /// </summary>
    public static class CharacterSpriteAtlas
    {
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
            return VampireSpriteService.GetVampireSprite(
                hasHair, hasEyes, hasFangs, hasCape, hasRose, hasWings, dir, frame, isIdle,
                hasKingCrown, hasRoyalCape, hasGoldenGothic, appearance);
        }

        public static Sprite GetBatDashSprite(int frame)
        {
            return BatDashSpriteService.GetBatDashSprite(frame);
        }

        public static Sprite GetBloodFormSprite(int dir, int frame, bool isIdle = false)
        {
            return BloodFormSpriteService.GetBloodFormSprite(dir, frame, isIdle);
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
            return VampireAscensionSpriteService.GetVampireAscensionSprite(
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
            return VampireDeathSpriteService.GetVampireDeathSprite(
                pose, frame, hasHair, hasEyes, hasFangs, hasCape, hasRose, hasWings,
                hasKingCrown, hasRoyalCape, hasGoldenGothic, appearance);
        }

        public static Sprite GetDeathFloorBloodPoolSprite()
        {
            return VampireDeathSpriteService.GetDeathFloorBloodPoolSprite();
        }

        public static Sprite GetGirlSprite(GirlArchetype type, bool isFollowing, int dir, int frame, int variant = 0)
        {
            return GirlSpriteService.GetGirlSprite(type, isFollowing, dir, frame, variant);
        }

        public static Sprite GetHunterSprite(int frame, bool isAiming = false, int powerTier = 0)
        {
            return HunterSpriteService.GetHunterSprite(frame, isAiming, powerTier);
        }

        public static Sprite GetWerewolfSprite(int frame, bool isLunging = false, int powerTier = 0)
        {
            return WerewolfSpriteService.GetWerewolfSprite(frame, isLunging, powerTier);
        }

        public static Sprite GetPackHoundSprite(int frame, bool isSprinting = false)
        {
            return SpecialEnemySpriteService.GetPackHoundSprite(frame, isSprinting);
        }

        public static Sprite GetExorcistSprite(int frame, bool isCasting = false, int powerTier = 0)
        {
            return SpecialEnemySpriteService.GetExorcistSprite(frame, isCasting, powerTier);
        }

        public static Sprite GetTeddyBearSprite(bool isDark)
        {
            return TeddyVarehimSpriteService.GetTeddyBearSprite(isDark);
        }

        public static Sprite GetSealedRoseSprite(int wiltStage, int animFrame)
        {
            return SealedRoseVarehimSpriteService.GetSealedRoseSprite(wiltStage, animFrame);
        }

        public static Sprite GetVarehimSprite(int frame)
        {
            return TeddyVarehimSpriteService.GetVarehimSprite(frame);
        }

        public static Sprite GetVarehimRunicCircleSprite(int frame)
        {
            return TeddyVarehimSpriteService.GetVarehimRunicCircleSprite(frame);
        }

        public static Texture2D GetUiIcon(string iconKey)
        {
            return UiIconService.GetUiIcon(iconKey);
        }
    }
}
