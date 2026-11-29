using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Procedurally generated (cached) sprites: solid rects, rings, sigils, fallback bolt.</summary>
    internal static class PixelProceduralSprites
    {
        internal static Sprite GetSolidRectSprite(string key, int w, int h, Color c, float ppu = 16f)
        {
            if (PixelArtCache.SpriteCache.TryGetValue(key, out Sprite cached)) return cached;
            Texture2D tex = PixelDrawing.CreateBlankTex(w, h);
            PixelDrawing.FillRect(tex, 0, 0, w, h, c);
            Sprite sp = PixelDrawing.ToSprite(tex, ppu, new Vector2(0.5f, 0.5f));
            PixelArtCache.SpriteCache[key] = sp;
            return sp;
        }

        internal static Sprite GetRingSprite(string key, int size, Color fill, Color border, float borderThickness = 2f)
        {
            if (PixelArtCache.SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDrawing.CreateBlankTex(size, size);
            float r = size * 0.48f;
            float cx = size * 0.5f;
            float cy = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    if (d <= r && d >= r - borderThickness)
                        tex.SetPixel(x, y, border);
                    else if (d < r - borderThickness && fill.a > 0f)
                        tex.SetPixel(x, y, fill);
                }
            }
            Sprite sp = PixelDrawing.ToSprite(tex, size / 2f, new Vector2(0.5f, 0.5f));
            PixelArtCache.SpriteCache[key] = sp;
            return sp;
        }

        internal static Sprite GetPentagramSigilSprite(string key, int size, Color mainColor, Color accentColor)
        {
            if (PixelArtCache.SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDrawing.CreateBlankTex(size, size);
            float cx = size * 0.5f;
            float cy = size * 0.5f;
            float rOuter = size * 0.46f;
            float rInner = size * 0.38f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    if (Mathf.Abs(d - rOuter) < 1.6f)
                        tex.SetPixel(x, y, mainColor);
                    else if (Mathf.Abs(d - rInner) < 1.1f)
                        tex.SetPixel(x, y, accentColor);
                    else if (d < rInner)
                        tex.SetPixel(x, y, new Color(mainColor.r, mainColor.g, mainColor.b, 0.14f));
                }
            }

            Vector2[] pts = new Vector2[5];
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.PI * 0.5f + i * (2f * Mathf.PI / 5f);
                pts[i] = new Vector2(cx + Mathf.Cos(a) * rInner, cy + Mathf.Sin(a) * rInner);
            }
            for (int i = 0; i < 5; i++)
                PixelDrawing.DrawLine(tex, pts[i], pts[(i + 2) % 5], mainColor);

            PixelDrawing.DrawMiniHeart5x4(tex, size / 2 - 2, size / 2 - 2, accentColor, Color.white);

            Sprite sp = PixelDrawing.ToSprite(tex, size / 2f, new Vector2(0.5f, 0.5f));
            PixelArtCache.SpriteCache[key] = sp;
            return sp;
        }

        internal static Sprite GetSilverBoltFallbackSprite()
        {
            const string fallbackKey = "fallback_silver_bolt";
            if (PixelArtCache.SpriteCache.TryGetValue(fallbackKey, out Sprite cached)) return cached;

            Texture2D tex = PixelDrawing.CreateBlankTex(32, 12);
            Color crimson = new Color(0.77f, 0.07f, 0.18f, 1f);
            Color silver = new Color(0.86f, 0.92f, 0.98f, 1f);
            Color cyan = new Color(0.55f, 0.92f, 1f, 1f);
            PixelDrawing.FillRect(tex, 2, 3, 6, 2, crimson);
            PixelDrawing.FillRect(tex, 2, 7, 6, 2, crimson);
            PixelDrawing.FillRect(tex, 5, 5, 19, 2, silver);
            PixelDrawing.FillRect(tex, 22, 3, 5, 6, silver);
            PixelDrawing.FillRect(tex, 26, 4, 4, 4, Color.white);
            PixelDrawing.FillRect(tex, 29, 5, 2, 2, cyan);

            Sprite sp = PixelDrawing.ToSprite(tex, 24f, new Vector2(0.5f, 0.5f));
            PixelArtCache.SpriteCache[fallbackKey] = sp;
            return sp;
        }
    }
}
