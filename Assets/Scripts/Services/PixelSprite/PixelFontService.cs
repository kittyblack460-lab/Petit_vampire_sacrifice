using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Gothic font loading from Resources with caching.</summary>
    internal static class PixelFontService
    {
        private static readonly Dictionary<string, Font> FontCache = new Dictionary<string, Font>();

        private const string ArtRoot = "GothicArt/";

        internal static Font GetGothicFont(string name)
        {
            if (FontCache.TryGetValue(name, out Font cached)) return cached;
            Font font = Resources.Load<Font>(ArtRoot + "Fonts/" + name);
            FontCache[name] = font;
            return font;
        }
    }
}
