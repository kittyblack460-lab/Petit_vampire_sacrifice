using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Shared sprite cache, colours and drawing helpers for the environment atlas.</summary>
    internal static class EnvSpriteShared
    {
        internal static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>();

        internal static readonly Color OutlineDark = PixelDraw.Hex("#0d0514");
        internal static readonly Color ShadowSoft = new Color(0.03f, 0.01f, 0.06f, 0.40f);

        // =====================================================================
        // WRAP & GEOMETRY HELPERS
        // =====================================================================
        internal static int Mod(int v, int m)
        {
            int r = v % m;
            return r < 0 ? r + m : r;
        }

        internal static void SetPxWrap(Texture2D tex, int x, int y, Color c)
        {
            tex.SetPixel(Mod(x, tex.width), Mod(y, tex.height), c);
        }

        internal static void FillTriangle(Texture2D tex, float x0, float y0, float x1, float y1, float x2, float y2, Color c)
        {
            int minX = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(x0, Mathf.Min(x1, x2))), 0, tex.width - 1);
            int maxX = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(x0, Mathf.Max(x1, x2))), 0, tex.width - 1);
            int minY = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(y0, Mathf.Min(y1, y2))), 0, tex.height - 1);
            int maxY = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(y0, Mathf.Max(y1, y2))), 0, tex.height - 1);

            float denom = (y1 - y2) * (x0 - x2) + (x2 - x1) * (y0 - y2);
            if (Mathf.Abs(denom) < 0.0001f) return;

            for (int py = minY; py <= maxY; py++)
            {
                float fy = py + 0.5f;
                for (int px = minX; px <= maxX; px++)
                {
                    float fx = px + 0.5f;
                    float a = ((y1 - y2) * (fx - x2) + (x2 - x1) * (fy - y2)) / denom;
                    float b = ((y2 - y0) * (fx - x2) + (x0 - x2) * (fy - y2)) / denom;
                    float g = 1f - a - b;
                    if (a >= 0f && b >= 0f && g >= 0f)
                        tex.SetPixel(px, py, c);
                }
            }
        }

        internal static void FillDitherEllipse(Texture2D tex, float cx, float cy, float rx, float ry, Color mainCol, Color darkCol, Color lightCol, int seed = 0)
        {
            if (rx <= 0.1f || ry <= 0.1f) return;
            int x0 = Mathf.Clamp(Mathf.FloorToInt(cx - rx - 1), 0, tex.width - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(cx + rx + 1), 0, tex.width - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(cy - ry - 1), 0, tex.height - 1);
            int y1 = Mathf.Clamp(Mathf.CeilToInt(cy + ry + 1), 0, tex.height - 1);
            float invRx2 = 1f / (rx * rx);
            float invRy2 = 1f / (ry * ry);

            for (int py = y0; py <= y1; py++)
            {
                float dy = (py + 0.5f) - cy;
                float ny = dy / ry;
                for (int px = x0; px <= x1; px++)
                {
                    float dx = (px + 0.5f) - cx;
                    float nx = dx / rx;
                    float dist = dx * dx * invRx2 + dy * dy * invRy2;
                    if (dist > 1f) continue;

                    // Directional moonlight from top-left (-0.6, +0.8)
                    float light = (-nx * 0.45f + ny * 0.65f) + (PixelDraw.Hash01(px, py, seed) - 0.5f) * 0.35f;
                    bool checker = ((px + py) & 1) == 0;
                    Color col = mainCol;
                    if (light > 0.36f && (light > 0.55f || checker))
                        col = lightCol;
                    else if (light < -0.22f && (light < -0.45f || checker))
                        col = darkCol;

                    tex.SetPixel(px, py, col);
                }
            }
        }

        internal static void DrawSoftOvalShadow(Texture2D tex, float cx, float cy, float rx, float ry, float alpha = 0.38f)
        {
            PixelDraw.FillEllipse(tex, cx, cy, rx, ry, new Color(0.02f, 0.01f, 0.05f, alpha * 0.55f), true);
            PixelDraw.FillEllipse(tex, cx, cy, rx * 0.72f, ry * 0.72f, new Color(0.02f, 0.01f, 0.05f, alpha * 0.65f), true);
        }

        internal static float ValueNoiseWrap(int x, int y, int period, int cellSize, int seed)
        {
            int gx = Mod(x, period);
            int gy = Mod(y, period);
            int cells = Mathf.Max(1, period / cellSize);
            float fx = (gx / (float)cellSize);
            float fy = (gy / (float)cellSize);
            int ix = Mathf.FloorToInt(fx);
            int iy = Mathf.FloorToInt(fy);
            float tx = fx - ix;
            float ty = fy - iy;
            tx = tx * tx * (3f - 2f * tx);
            ty = ty * ty * (3f - 2f * ty);

            int ix0 = Mod(ix, cells);
            int iy0 = Mod(iy, cells);
            int ix1 = Mod(ix + 1, cells);
            int iy1 = Mod(iy + 1, cells);

            float v00 = PixelDraw.Hash01(ix0, iy0, seed);
            float v10 = PixelDraw.Hash01(ix1, iy0, seed);
            float v01 = PixelDraw.Hash01(ix0, iy1, seed);
            float v11 = PixelDraw.Hash01(ix1, iy1, seed);

            float a = Mathf.Lerp(v00, v10, tx);
            float b = Mathf.Lerp(v01, v11, tx);
            return Mathf.Lerp(a, b, ty);
        }
    }
}
