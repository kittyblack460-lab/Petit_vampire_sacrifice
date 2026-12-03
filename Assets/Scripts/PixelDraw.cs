using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Shared procedural pixel-art drawing primitives for characters, environments, and VFX.
    /// Zero external assets; all textures are crisp RGBA32 generated in code.
    /// </summary>
    public static class PixelDraw
    {
        public static Texture2D CreateBlank(int w, int h, FilterMode filter = FilterMode.Point, TextureWrapMode wrap = TextureWrapMode.Clamp)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = filter;
            tex.wrapMode = wrap;
            Color[] clear = new Color[w * h];
            tex.SetPixels(clear);
            return tex;
        }

        public static Sprite ToSprite(Texture2D tex, float ppu, Vector2? pivot = null)
        {
            tex.Apply(false, false);
            Vector2 pv = pivot ?? new Vector2(0.5f, 0.08f);
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pv, ppu, 0, SpriteMeshType.FullRect);
        }

        public static Color Hex(string hex) => GameCatalog.Hex(hex);

        public static Color Shade(Color c, float factor)
        {
            return new Color(
                Mathf.Clamp01(c.r * factor),
                Mathf.Clamp01(c.g * factor),
                Mathf.Clamp01(c.b * factor),
                c.a
            );
        }

        public static Color Tint(Color a, Color b, float t)
        {
            return new Color(
                Mathf.Lerp(a.r, b.r, t),
                Mathf.Lerp(a.g, b.g, t),
                Mathf.Lerp(a.b, b.b, t),
                a.a
            );
        }

        public static Color Alpha(Color c, float a) => new Color(c.r, c.g, c.b, Mathf.Clamp01(a));

        public static void SetPx(Texture2D tex, int x, int y, Color c)
        {
            if (x >= 0 && x < tex.width && y >= 0 && y < tex.height)
                tex.SetPixel(x, y, c);
        }

        public static void BlendPx(Texture2D tex, int x, int y, Color src)
        {
            if (x < 0 || x >= tex.width || y < 0 || y >= tex.height || src.a <= 0.001f) return;
            Color dst = tex.GetPixel(x, y);
            float outA = src.a + dst.a * (1f - src.a);
            if (outA <= 0.0001f) return;
            Color res = new Color(
                (src.r * src.a + dst.r * dst.a * (1f - src.a)) / outA,
                (src.g * src.a + dst.g * dst.a * (1f - src.a)) / outA,
                (src.b * src.a + dst.b * dst.a * (1f - src.a)) / outA,
                outA
            );
            tex.SetPixel(x, y, res);
        }

        public static void AddPx(Texture2D tex, int x, int y, Color src)
        {
            if (x < 0 || x >= tex.width || y < 0 || y >= tex.height || src.a <= 0.001f) return;
            Color dst = tex.GetPixel(x, y);
            Color res = new Color(
                Mathf.Clamp01(dst.r + src.r * src.a),
                Mathf.Clamp01(dst.g + src.g * src.a),
                Mathf.Clamp01(dst.b + src.b * src.a),
                Mathf.Clamp01(Mathf.Max(dst.a, src.a))
            );
            tex.SetPixel(x, y, res);
        }

        public static void FillRect(Texture2D tex, int x, int y, int w, int h, Color c)
        {
            int x0 = Mathf.Clamp(x, 0, tex.width);
            int y0 = Mathf.Clamp(y, 0, tex.height);
            int x1 = Mathf.Clamp(x + w, 0, tex.width);
            int y1 = Mathf.Clamp(y + h, 0, tex.height);
            for (int py = y0; py < y1; py++)
                for (int px = x0; px < x1; px++)
                    tex.SetPixel(px, py, c);
        }

        public static void FillRect(Texture2D tex, int x, int y, int w, int h, Color c, bool blend)
        {
            if (blend) FillRectBlend(tex, x, y, w, h, c);
            else FillRect(tex, x, y, w, h, c);
        }

        public static void FillRectBlend(Texture2D tex, int x, int y, int w, int h, Color c)
        {
            int x0 = Mathf.Clamp(x, 0, tex.width);
            int y0 = Mathf.Clamp(y, 0, tex.height);
            int x1 = Mathf.Clamp(x + w, 0, tex.width);
            int y1 = Mathf.Clamp(y + h, 0, tex.height);
            for (int py = y0; py < y1; py++)
                for (int px = x0; px < x1; px++)
                    BlendPx(tex, px, py, c);
        }

        public static void FillRectShaded(Texture2D tex, int x, int y, int w, int h, Color midCol, Color topCol, Color botCol)
        {
            int x0 = Mathf.Clamp(x, 0, tex.width);
            int y0 = Mathf.Clamp(y, 0, tex.height);
            int x1 = Mathf.Clamp(x + w, 0, tex.width);
            int y1 = Mathf.Clamp(y + h, 0, tex.height);
            int hh = Mathf.Max(1, h - 1);
            for (int py = y0; py < y1; py++)
            {
                float t = (py - y) / (float)hh;
                Color c = t < 0.5f ? Color.Lerp(botCol, midCol, t * 2f) : Color.Lerp(midCol, topCol, (t - 0.5f) * 2f);
                for (int px = x0; px < x1; px++)
                    tex.SetPixel(px, py, c);
            }
        }

        public static void FillRectDither(Texture2D tex, int x, int y, int w, int h, Color c1, Color c2, int pattern = 0)
        {
            int x0 = Mathf.Clamp(x, 0, tex.width);
            int y0 = Mathf.Clamp(y, 0, tex.height);
            int x1 = Mathf.Clamp(x + w, 0, tex.width);
            int y1 = Mathf.Clamp(y + h, 0, tex.height);
            for (int py = y0; py < y1; py++)
            {
                for (int px = x0; px < x1; px++)
                {
                    bool pick2 = pattern == 0
                        ? ((px + py) & 1) == 0
                        : ((px & 1) == 0 && (py & 1) == 0);
                    tex.SetPixel(px, py, pick2 ? c2 : c1);
                }
            }
        }

        public static void DrawRectOutline(Texture2D tex, int x, int y, int w, int h, Color c)
        {
            FillRect(tex, x, y, w, 1, c);
            FillRect(tex, x, y + h - 1, w, 1, c);
            FillRect(tex, x, y, 1, h, c);
            FillRect(tex, x + w - 1, y, 1, h, c);
        }

        public static void FillEllipse(Texture2D tex, float cx, float cy, float rx, float ry, Color c, bool blend = false)
        {
            if (rx <= 0.01f || ry <= 0.01f) return;
            int x0 = Mathf.Clamp(Mathf.FloorToInt(cx - rx - 1), 0, tex.width - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(cx + rx + 1), 0, tex.width - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(cy - ry - 1), 0, tex.height - 1);
            int y1 = Mathf.Clamp(Mathf.CeilToInt(cy + ry + 1), 0, tex.height - 1);
            float invRx2 = 1f / (rx * rx);
            float invRy2 = 1f / (ry * ry);

            for (int py = y0; py <= y1; py++)
            {
                float dy = (py + 0.5f) - cy;
                float dy2 = dy * dy * invRy2;
                for (int px = x0; px <= x1; px++)
                {
                    float dx = (px + 0.5f) - cx;
                    if (dx * dx * invRx2 + dy2 <= 1f)
                    {
                        if (blend) BlendPx(tex, px, py, c);
                        else tex.SetPixel(px, py, c);
                    }
                }
            }
        }

        public static void FillCircle(Texture2D tex, float cx, float cy, float r, Color c, bool blend = false)
        {
            FillEllipse(tex, cx, cy, r, r, c, blend);
        }

        public static void DrawLine(Texture2D tex, int x0, int y0, int x1, int y1, Color c, int thickness = 1, bool blend = false)
        {
            int steps = Mathf.Max(1, Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)));
            int half = thickness / 2;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                int px = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t));
                int py = Mathf.RoundToInt(Mathf.Lerp(y0, y1, t));
                for (int oy = -half; oy <= thickness - 1 - half; oy++)
                {
                    for (int ox = -half; ox <= thickness - 1 - half; ox++)
                    {
                        if (blend) BlendPx(tex, px + ox, py + oy, c);
                        else SetPx(tex, px + ox, py + oy, c);
                    }
                }
            }
        }

        public static void DrawHeart5x4(Texture2D tex, int x, int y, Color mainColor, Color glintColor)
        {
            SetPx(tex, x + 1, y + 3, mainColor);
            SetPx(tex, x + 3, y + 3, mainColor);
            for (int dx = 0; dx < 5; dx++) SetPx(tex, x + dx, y + 2, mainColor);
            for (int dx = 1; dx <= 3; dx++) SetPx(tex, x + dx, y + 1, mainColor);
            SetPx(tex, x + 2, y, mainColor);
            SetPx(tex, x + 1, y + 2, glintColor);
        }

        public static void DrawHeart7x6(Texture2D tex, int x, int y, Color mainCol, Color darkCol, Color glintCol)
        {
            FillRect(tex, x + 1, y + 4, 2, 2, mainCol);
            FillRect(tex, x + 4, y + 4, 2, 2, mainCol);
            FillRect(tex, x, y + 3, 7, 2, mainCol);
            FillRect(tex, x + 1, y + 2, 5, 1, mainCol);
            FillRect(tex, x + 2, y + 1, 3, 1, darkCol);
            SetPx(tex, x + 3, y, darkCol);
            SetPx(tex, x + 5, y + 2, darkCol);
            SetPx(tex, x + 6, y + 3, darkCol);
            SetPx(tex, x + 1, y + 4, glintCol);
            SetPx(tex, x + 2, y + 4, glintCol);
        }

        /// <summary>
        /// Adds a crisp 1px outline around opaque pixels (alpha >= 0.75f) into near-transparent neighbors.
        /// Pixels below minY are skipped so ground shadows stay soft and un-outlined.
        /// </summary>
        public static void AddPixelOutline(Texture2D tex, Color outlineColor, int minY = 0)
        {
            int w = tex.width;
            int h = tex.height;
            Color[] src = tex.GetPixels();
            Color[] dst = (Color[])src.Clone();

            int[] dx = { -1, 1, 0, 0 };
            int[] dy = { 0, 0, -1, 1 };

            for (int y = minY; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int idx = y * w + x;
                    if (src[idx].a >= 0.75f) continue;

                    bool touchesOpaque = false;
                    for (int k = 0; k < 4; k++)
                    {
                        int nx = x + dx[k];
                        int ny = y + dy[k];
                        if (nx >= 0 && nx < w && ny >= minY && ny < h)
                        {
                            if (src[ny * w + nx].a >= 0.75f)
                            {
                                touchesOpaque = true;
                                break;
                            }
                        }
                    }

                    if (touchesOpaque)
                    {
                        if (dst[idx].a > 0.05f)
                        {
                            // Blend outline over existing semi-transparent shadow
                            float a = outlineColor.a;
                            dst[idx] = new Color(
                                Mathf.Lerp(dst[idx].r, outlineColor.r, a),
                                Mathf.Lerp(dst[idx].g, outlineColor.g, a),
                                Mathf.Lerp(dst[idx].b, outlineColor.b, a),
                                Mathf.Max(dst[idx].a, a)
                            );
                        }
                        else
                        {
                            dst[idx] = outlineColor;
                        }
                    }
                }
            }
            tex.SetPixels(dst);
        }

        public static void AddRadialGlow(Texture2D tex, float cx, float cy, float radius, Color centerColor, float power = 2f)
        {
            if (radius <= 0.01f) return;
            int x0 = Mathf.Clamp(Mathf.FloorToInt(cx - radius), 0, tex.width - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(cx + radius), 0, tex.width - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(cy - radius), 0, tex.height - 1);
            int y1 = Mathf.Clamp(Mathf.CeilToInt(cy + radius), 0, tex.height - 1);

            for (int py = y0; py <= y1; py++)
            {
                float dy = (py + 0.5f) - cy;
                for (int px = x0; px <= x1; px++)
                {
                    float dx = (px + 0.5f) - cx;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / radius;
                    if (d >= 1f) continue;
                    float f = Mathf.Pow(1f - d, power);
                    BlendPx(tex, px, py, new Color(centerColor.r, centerColor.g, centerColor.b, centerColor.a * f));
                }
            }
        }

        public static float Hash01(int x, int y, int seed = 0)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h = h ^ (h >> 16);
                return (h & 0x00FFFFFFu) / 16777216f;
            }
        }
    }
}
