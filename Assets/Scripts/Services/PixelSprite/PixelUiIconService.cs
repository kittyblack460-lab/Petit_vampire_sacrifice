using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>UI textures and icons (atlas + GothicArt, with fallback).</summary>
    internal static class PixelUiIconService
    {
        private static readonly HashSet<string> AtlasIconKeys = new HashSet<string>
        {
            "blood", "heart", "star", "rose", "eye", "cape", "wings",
            "boots", "hunter", "wolf", "dash", "altar", "moon",
            "stat_aura", "stat_speed", "stat_combo", "stat_tithe", "stat_charm_speed",
            "pact", "sun"
        };

        internal static Texture2D GetUiTexture(string name)
        {
            return PixelArtCache.LoadArtTex("UI/" + name);
        }

        internal static Texture2D GetUiIcon(string iconKey)
        {
            string key = string.IsNullOrEmpty(iconKey) ? "default" : iconKey;
            if (PixelArtCache.IconCache.TryGetValue(key, out Texture2D cached)) return cached;

            Texture2D extIcon = BossMysterySpriteAtlas.GetUiIconExtension(key);
            if (extIcon != null)
            {
                PixelArtCache.IconCache[key] = extIcon;
                return extIcon;
            }

            if (AtlasIconKeys.Contains(key))
            {
                Texture2D atlasIcon = CharacterSpriteAtlas.GetUiIcon(key);
                if (atlasIcon != null)
                {
                    PixelArtCache.IconCache[key] = atlasIcon;
                    return atlasIcon;
                }
            }

            Texture2D art = PixelArtCache.LoadArtTex("UI/icon_" + key);
            if (art != null)
            {
                PixelArtCache.IconCache[key] = art;
                return art;
            }

            Texture2D fallback = CharacterSpriteAtlas.GetUiIcon(key);
            PixelArtCache.IconCache[key] = fallback;
            return fallback;
        }
    }
}
