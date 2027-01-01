using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>UI textures and icons (atlas + GothicArt, with fallback).</summary>
    internal static class PixelUiIconService
    {
        private static readonly HashSet<string> AtlasIconKeys = new HashSet<string>
        {
            "blood", "heart", "girl", "star", "rose", "eye", "cape", "wings",
            "boots", "hunter", "wolf", "dash", "altar", "moon",
            "stat_aura", "stat_speed", "stat_combo", "stat_tithe", "stat_charm_speed", "stat_spawn",
            "pact", "sun", "lure",
            "double_dash", "charm_plus", "super_invis", "super_slowmo", "super_freeze", "super_cd",
            "fov", "teddy", "teddy_dark", "varehim"
        };

        internal static Texture2D GetUiTexture(string name)
        {
            return PixelArtCache.LoadArtTex("UI/" + name);
        }

        internal static Texture2D GetUiIcon(string iconKey)
        {
            string key = string.IsNullOrEmpty(iconKey) ? "default" : iconKey;
            if (key == "prestige")
            {
                Texture2D animRose = EternalRoseAnimService.GetAnimatedTexture();
                if (animRose != null) return animRose;
            }
            if (key == "blood")
            {
                Texture2D animBlood = BloodDropAnimService.GetAnimatedTexture();
                if (animBlood != null) return animBlood;
            }
            if (PixelArtCache.IconCache.TryGetValue(key, out Texture2D cached)) return cached;

            if (key == "book" || key == "super" ||
                (Application.isMobilePlatform && (key == "dash" || key == "super_invis" ||
                    key == "super_slowmo" || key == "super_freeze")))
            {
                Texture2D mobile = PixelArtCache.LoadArtTex("MobileIcons/" + key);
                if (mobile != null) return PixelArtCache.IconCache[key] = mobile;
            }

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
