using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Shared caches + Resources loading of GothicArt textures/sprites.</summary>
    internal static class PixelArtCache
    {
        internal static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>();
        internal static readonly Dictionary<string, Texture2D> IconCache = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, Texture2D> ResourceTexCache = new Dictionary<string, Texture2D>();

        private const string ArtRoot = "GothicArt/";

        internal static Texture2D LoadArtTex(string relPath)
        {
            if (ResourceTexCache.TryGetValue(relPath, out Texture2D cached)) return cached;
            Texture2D tex = Resources.Load<Texture2D>(ArtRoot + relPath);
            ResourceTexCache[relPath] = tex;
            return tex;
        }

        internal static Sprite LoadArtSprite(string relPath, float ppu, Vector2? pivot = null)
        {
            Vector2 pv = pivot ?? new Vector2(0.5f, 0.08f);
            string key = "art_" + relPath + "_" + ppu.ToString("0.00") + "_" + pv.x.ToString("0.00") + "_" + pv.y.ToString("0.00");
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = LoadArtTex(relPath);
            if (tex == null) return null;

            Sprite sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pv, ppu, 0, SpriteMeshType.FullRect);
            SpriteCache[key] = sp;
            return sp;
        }
    }
}
