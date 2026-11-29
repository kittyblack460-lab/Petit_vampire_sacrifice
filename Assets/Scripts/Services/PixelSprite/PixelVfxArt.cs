using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>VFX sprites with GothicArt override and procedural/atlas fallback.</summary>
    internal static class PixelVfxArt
    {
        internal static Sprite GetFangBiteSprite()
        {
            Sprite art = PixelArtCache.LoadArtSprite("FX/fang_bite", 28f, new Vector2(0.5f, 0.5f));
            return art != null ? art : VfxSpriteAtlas.GetFangBiteProceduralSprite();
        }

        internal static Sprite GetLungeTelegraphSprite()
        {
            Sprite art = PixelArtCache.LoadArtSprite("FX/lunge_telegraph", 32f, new Vector2(0.5f, 0.5f));
            if (art != null) return art;
            return VfxSpriteAtlas.GetLungeChevronSprite();
        }

        internal static Sprite GetSilverBoltSprite()
        {
            Sprite art = PixelArtCache.LoadArtSprite("FX/silver_bolt", 24f, new Vector2(0.5f, 0.5f));
            if (art != null) return art;
            return PixelProceduralSprites.GetSilverBoltFallbackSprite();
        }

        internal static Sprite GetBloodShieldSprite()
        {
            Sprite art = PixelArtCache.LoadArtSprite("FX/blood_shield", 36f, new Vector2(0.5f, 0.5f));
            if (art != null) return art;
            return VfxSpriteAtlas.GetShockwaveRingSprite(
                "fallback_blood_shield",
                new Color(0.92f, 0.22f, 0.36f, 0.92f),
                72);
        }

        internal static Sprite GetPerfectDodgeRingSprite()
        {
            Sprite art = PixelArtCache.LoadArtSprite("FX/perfect_dodge_ring", 48f, new Vector2(0.5f, 0.5f));
            if (art != null) return art;
            return VfxSpriteAtlas.GetShockwaveRingSprite(
                "fallback_perfect_dodge",
                new Color(0.98f, 0.85f, 0.36f, 1f),
                96);
        }

        internal static Sprite GetAscensionBeamSprite()
        {
            Sprite art = PixelArtCache.LoadArtSprite("FX/ascension_beam", 32f, new Vector2(0.5f, 0f));
            return art != null ? art : VfxSpriteAtlas.GetLightBeamSprite();
        }

        internal static Sprite GetThreatSkullAuraSprite()
        {
            Sprite art = PixelArtCache.LoadArtSprite("FX/threat_skull_aura", 24f, new Vector2(0.5f, 0.5f));
            if (art != null) return art;
            return VfxSpriteAtlas.GetPixelHaloSprite(
                "fallback_threat_skull_aura",
                new Color(0.88f, 0.10f, 0.24f, 0.78f),
                48);
        }
    }
}
