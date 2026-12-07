using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Procedural vampire sprite (4 directions, animated).</summary>
    internal static class VampireSpriteService
    {
        // =====================================================================
        // 1. VAMPIRE SPRITE (36x44, ppu=25, pivot=(0.5, 0.08))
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
            return VampireSpriteRenderer.GetVampireSprite(
                hasHair, hasEyes, hasFangs, hasCape, hasRose, hasWings, dir, frame, isIdle,
                hasKingCrown, hasRoyalCape, hasGoldenGothic, appearance);
        }
    }
}
