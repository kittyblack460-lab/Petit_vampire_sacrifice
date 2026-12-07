using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Characters delegated directly to high-craft procedural sprite services.</summary>
    internal static class PixelCharacterArt
    {
        internal static Sprite GetHunterEliteSprite(int frame, bool isAiming = false, int powerTier = 0)
        {
            return HunterSpriteService.GetHunterEliteSprite(frame, isAiming, powerTier);
        }

        internal static Sprite GetWerewolfLungeSprite()
        {
            return WerewolfSpriteService.GetWerewolfLungeSprite(0, 0);
        }

        internal static Sprite GetWerewolfLungeSprite(int frame, int powerTier = 0)
        {
            return WerewolfSpriteService.GetWerewolfLungeSprite(frame, powerTier);
        }

        internal static Sprite GetWerewolfAlphaSprite(int frame, bool isLunging = false, int powerTier = 0)
        {
            return WerewolfSpriteService.GetWerewolfAlphaSprite(frame, isLunging, powerTier);
        }
    }
}
