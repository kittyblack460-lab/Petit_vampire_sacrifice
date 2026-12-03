using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Characters delegated directly to high-craft procedural sprite services.</summary>
    internal static class PixelCharacterArt
    {
        internal static Sprite GetHunterEliteSprite(int frame, bool isAiming = false)
        {
            return HunterSpriteService.GetHunterEliteSprite(frame, isAiming);
        }

        internal static Sprite GetWerewolfLungeSprite()
        {
            return WerewolfSpriteService.GetWerewolfLungeSprite(0);
        }

        internal static Sprite GetWerewolfLungeSprite(int frame)
        {
            return WerewolfSpriteService.GetWerewolfLungeSprite(frame);
        }

        internal static Sprite GetWerewolfAlphaSprite(int frame, bool isLunging = false)
        {
            return WerewolfSpriteService.GetWerewolfAlphaSprite(frame, isLunging);
        }
    }
}
