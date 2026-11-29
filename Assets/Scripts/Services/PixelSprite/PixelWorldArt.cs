using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>World sprites with GothicArt override.</summary>
    internal static class PixelWorldArt
    {
        internal static Sprite GetBloodSplatterSprite(int variant)
        {
            int idx = Mathf.Abs(variant) % 3;
            return PixelArtCache.LoadArtSprite($"World/blood_splatter_{idx}", 24f, new Vector2(0.5f, 0.5f));
        }

        internal static Sprite GetAltarAscensionSprite()
        {
            // EnvironmentSpriteAtlas.GetAltarSigilSprite is 144x144 at ppu 18 (8.0 x 8.0 world units).
            // World/altar_ascension_sigil is 192x192, so ppu = 24f matches 8.0 x 8.0 world units exactly.
            Sprite art = PixelArtCache.LoadArtSprite("World/altar_ascension_sigil", 24f, new Vector2(0.5f, 0.5f));
            return art != null ? art : EnvironmentSpriteAtlas.GetAltarSigilSprite(true);
        }
    }
}
