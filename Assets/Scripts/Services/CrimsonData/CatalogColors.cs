using UnityEngine;

namespace CrimsonCampus
{
    internal static class CatalogColors
    {
        public static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color c)) return c;
            return Color.white;
        }
    }
}
