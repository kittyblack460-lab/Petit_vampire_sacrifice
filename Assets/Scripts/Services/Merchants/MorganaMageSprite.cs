using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural pixel-art sprite entry point for Morgana, the Vampire Lunar Mage NPC
    /// stationed north of the Crimson Altar. Delegates to the unified MorganaDuelSpriteAtlas.
    /// </summary>
    internal static class MorganaMageSprite
    {
        public static Sprite GetSprite(int frame)
        {
            return MorganaDuelSpriteAtlas.GetSprite(MorganaAnimPose.IdleHover, frame, false);
        }
    }
}
