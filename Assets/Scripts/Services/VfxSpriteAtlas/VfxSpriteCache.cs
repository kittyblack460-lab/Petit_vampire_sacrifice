using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Shared caches and color helpers for the VFX sprite generators.
    /// </summary>
    internal static class VfxSpriteCache
    {
        internal static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
        internal static readonly Dictionary<string, Texture2D> Textures = new Dictionary<string, Texture2D>();

        internal static Color AlphaOver(Color dst, Color src)
        {
            if (src.a <= 0.0001f) return dst;
            float outA = src.a + dst.a * (1f - src.a);
            if (outA <= 0.0001f) return Color.clear;
            return new Color(
                (src.r * src.a + dst.r * dst.a * (1f - src.a)) / outA,
                (src.g * src.a + dst.g * dst.a * (1f - src.a)) / outA,
                (src.b * src.a + dst.b * dst.a * (1f - src.a)) / outA,
                outA
            );
        }
    }
}
