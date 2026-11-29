using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Shared caches, colors and drawing helpers for the character sprite services.</summary>
    internal static class CharacterSpriteCommon
    {
        internal static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>();
        internal static readonly Dictionary<string, Texture2D> IconCache = new Dictionary<string, Texture2D>();

        internal static readonly Color OutlineCol = PixelDraw.Hex("#0d0514");
        internal static readonly Color ShadowCol = new Color(0.05f, 0.01f, 0.10f, 1f);

        internal static int WrapIndex(int value, int count)
        {
            if (count <= 0) return 0;
            int m = value % count;
            return m < 0 ? m + count : m;
        }

        internal static void DrawGroundShadow(Texture2D tex, float cx, float cy, float rx, float ry, float alpha = 0.40f)
        {
            PixelDraw.FillEllipse(tex, cx, cy, rx, ry, PixelDraw.Alpha(ShadowCol, alpha * 0.55f), true);
            PixelDraw.FillEllipse(tex, cx, cy, rx * 0.72f, ry * 0.72f, PixelDraw.Alpha(ShadowCol, alpha * 0.65f), true);
        }

        internal static void FlipHorizontal(Texture2D tex)
        {
            int w = tex.width;
            int h = tex.height;
            Color[] src = tex.GetPixels();
            Color[] dst = new Color[src.Length];
            for (int y = 0; y < h; y++)
            {
                int row = y * w;
                for (int x = 0; x < w; x++)
                {
                    dst[row + (w - 1 - x)] = src[row + x];
                }
            }
            tex.SetPixels(dst);
        }

        internal static void DrawRoundedHead(Texture2D tex, int x, int y, int w, int h, Color mid, Color shade, Color hi)
        {
            // Tapered chin (bottom row) & rounded crown (top row)
            PixelDraw.FillRect(tex, x + 2, y, w - 4, 1, shade);
            PixelDraw.FillRect(tex, x + 1, y + 1, w - 2, 1, shade);
            PixelDraw.FillRect(tex, x, y + 2, w, h - 3, mid);
            PixelDraw.FillRect(tex, x + 1, y + h - 1, w - 2, 1, hi);
            // Subtle side/jaw shading
            PixelDraw.FillRect(tex, x, y + 2, 1, h - 4, shade);
            PixelDraw.FillRect(tex, x + w - 1, y + 2, 1, h - 4, shade);
            // Soft forehead highlight
            PixelDraw.FillRect(tex, x + 2, y + h - 2, Mathf.Max(2, w / 2 - 1), 1, hi);
        }
    }
}
