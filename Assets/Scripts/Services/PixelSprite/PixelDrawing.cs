using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Low-level pixel drawing helpers.</summary>
    internal static class PixelDrawing
    {
        internal static Texture2D CreateBlankTex(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] clear = new Color[w * h];
            tex.SetPixels(clear);
            return tex;
        }

        internal static void FillRect(Texture2D tex, int x, int y, int w, int h, Color c)
        {
            int x0 = Mathf.Clamp(x, 0, tex.width);
            int y0 = Mathf.Clamp(y, 0, tex.height);
            int x1 = Mathf.Clamp(x + w, 0, tex.width);
            int y1 = Mathf.Clamp(y + h, 0, tex.height);
            for (int py = y0; py < y1; py++)
                for (int px = x0; px < x1; px++)
                    tex.SetPixel(px, py, c);
        }

        internal static void SetPx(Texture2D tex, int x, int y, Color c)
        {
            if (x >= 0 && x < tex.width && y >= 0 && y < tex.height)
                tex.SetPixel(x, y, c);
        }

        internal static void DrawMiniHeart5x4(Texture2D tex, int x, int y, Color mainColor, Color glintColor)
        {
            SetPx(tex, x + 1, y + 3, mainColor);
            SetPx(tex, x + 3, y + 3, mainColor);
            for (int dx = 0; dx < 5; dx++) SetPx(tex, x + dx, y + 2, mainColor);
            for (int dx = 1; dx <= 3; dx++) SetPx(tex, x + dx, y + 1, mainColor);
            SetPx(tex, x + 2, y, mainColor);
            SetPx(tex, x + 1, y + 2, glintColor);
        }

        internal static Sprite ToSprite(Texture2D tex, float ppu = 24f, Vector2? pivot = null)
        {
            tex.Apply();
            Vector2 pv = pivot ?? new Vector2(0.5f, 0.08f);
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pv, ppu, 0, SpriteMeshType.FullRect);
        }

        internal static void DrawLine(Texture2D tex, Vector2 a, Vector2 b, Color col)
        {
            int steps = Mathf.CeilToInt(Vector2.Distance(a, b) * 1.5f);
            for (int i = 0; i <= steps; i++)
            {
                Vector2 p = Vector2.Lerp(a, b, i / (float)Mathf.Max(1, steps));
                SetPx(tex, Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), col);
            }
        }
    }
}
