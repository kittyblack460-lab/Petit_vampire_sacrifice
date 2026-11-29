using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Characters with GothicArt override and atlas fallback.</summary>
    internal static class PixelCharacterArt
    {
        internal static Sprite GetHunterEliteSprite(int frame, bool isAiming = false)
        {
            return HunterSpriteService.GetHunterEliteSprite(frame, isAiming);
        }

        internal static Sprite GetWerewolfLungeSprite()
        {
            Sprite art = PixelArtCache.LoadArtSprite("Characters/werewolf_lunge_f0", 30f, new Vector2(0.5f, 0.10f));
            return art != null ? art : CharacterSpriteAtlas.GetWerewolfSprite(0, true);
        }

        internal static Sprite GetWerewolfAlphaSprite(int frame, bool isLunging = false)
        {
            if (isLunging)
            {
                Sprite lungeArt = PixelArtCache.LoadArtSprite("Characters/werewolf_alpha_lunge_f0", 30f, new Vector2(0.5f, 0.10f));
                if (lungeArt != null) return lungeArt;
            }
            else
            {
                int f = ((frame % 2) + 2) % 2;
                Sprite art = PixelArtCache.LoadArtSprite("Characters/werewolf_alpha_f" + f, 30f, new Vector2(0.5f, 0.08f));
                if (art != null) return art;
            }
            return CharacterSpriteAtlas.GetWerewolfSprite(frame, isLunging);
        }
    }
}
