using UnityEngine;
using static CrimsonCampus.CharacterSpriteCommon;

namespace CrimsonCampus
{
    /// <summary>Vampire cape drawing (front/back).</summary>
    internal static class VampireSpriteCape
    {
        internal static void DrawVampireCapeFrontBack(
            Texture2D tex, int bob, int sway, bool isBack,
            Color outDark, Color outMid, Color outHi,
            Color inDark, Color inMid, Color inHi, Color gold)
        {
            for (int row = 0; row < 15; row++)
            {
                int y = 9 + bob + row;
                float t = row / 14f;
                int halfW = Mathf.RoundToInt(Mathf.Lerp(11f, 8.5f, t));
                int cx = 18 + Mathf.RoundToInt(sway * (1f - t));
                int x0 = cx - halfW;
                int w = halfW * 2;
                PixelDraw.FillRect(tex, x0, y, w, 1, isBack ? outMid : inMid);
                // Outer velvet trim on edges
                PixelDraw.FillRect(tex, x0, y, 2, 1, outMid);
                PixelDraw.FillRect(tex, x0 + w - 2, y, 2, 1, outDark);
                if (!isBack)
                {
                    PixelDraw.SetPx(tex, x0 + 2, y, inHi);
                    PixelDraw.SetPx(tex, x0 + w - 3, y, inDark);
                }
                else
                {
                    PixelDraw.SetPx(tex, x0 + 2, y, outHi);
                }
            }
            // Golden shoulder clasps
            PixelDraw.SetPx(tex, 10, 23 + bob, gold);
            PixelDraw.SetPx(tex, 25, 23 + bob, gold);
        }
    }
}
