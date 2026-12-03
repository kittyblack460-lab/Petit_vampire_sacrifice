using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// High-craft procedural pixel-art drawing primitives (tapered forms, cel-shaded ellipses,
    /// trapezoids, triangles, arcs, sparkles, rings) shared by enemies and seal bosses.
    /// </summary>
    internal static class PixelArtShapes
    {
        internal static void FillTriangle(Texture2D tex, float x0, float y0, float x1, float y1, float x2, float y2, Color col, bool blend = false)
        {
            int minX = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(x0, Mathf.Min(x1, x2))), 0, tex.width - 1);
            int maxX = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(x0, Mathf.Max(x1, x2))), 0, tex.width - 1);
            int minY = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(y0, Mathf.Min(y1, y2))), 0, tex.height - 1);
            int maxY = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(y0, Mathf.Max(y1, y2))), 0, tex.height - 1);

            float denom = (y1 - y2) * (x0 - x2) + (x2 - x1) * (y0 - y2);
            if (Mathf.Abs(denom) < 0.0001f) return;
            float invDenom = 1f / denom;

            for (int py = minY; py <= maxY; py++)
            {
                float fy = py + 0.5f;
                for (int px = minX; px <= maxX; px++)
                {
                    float fx = px + 0.5f;
                    float a = ((y1 - y2) * (fx - x2) + (x2 - x1) * (fy - y2)) * invDenom;
                    float b = ((y2 - y0) * (fx - x2) + (x0 - x2) * (fy - y2)) * invDenom;
                    float c = 1f - a - b;
                    if (a >= -0.001f && b >= -0.001f && c >= -0.001f)
                    {
                        if (blend) PixelDraw.BlendPx(tex, px, py, col);
                        else tex.SetPixel(px, py, col);
                    }
                }
            }
        }

        internal static void FillTrapezoid(
            Texture2D tex,
            int yBot,
            float xBotL,
            float xBotR,
            int yTop,
            float xTopL,
            float xTopR,
            Color col,
            bool blend = false)
        {
            if (yTop < yBot)
            {
                int ty = yBot; yBot = yTop; yTop = ty;
                float tl = xBotL; xBotL = xTopL; xTopL = tl;
                float tr = xBotR; xBotR = xTopR; xTopR = tr;
            }
            int span = Mathf.Max(1, yTop - yBot);
            int startY = Mathf.Clamp(yBot, 0, tex.height - 1);
            int endY = Mathf.Clamp(yTop, 0, tex.height - 1);

            for (int py = startY; py <= endY; py++)
            {
                float t = Mathf.Clamp01((py - yBot) / (float)span);
                int lx = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(xBotL, xTopL, t)), 0, tex.width - 1);
                int rx = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(xBotR, xTopR, t)), 0, tex.width - 1);
                if (rx < lx) continue;
                for (int px = lx; px <= rx; px++)
                {
                    if (blend) PixelDraw.BlendPx(tex, px, py, col);
                    else tex.SetPixel(px, py, col);
                }
            }
        }

        internal static void FillShadedTrapezoid(
            Texture2D tex,
            int yBot,
            float xBotL,
            float xBotR,
            int yTop,
            float xTopL,
            float xTopR,
            Color darkCol,
            Color midCol,
            Color hiCol)
        {
            if (yTop < yBot)
            {
                int ty = yBot; yBot = yTop; yTop = ty;
                float tl = xBotL; xBotL = xTopL; xTopL = tl;
                float tr = xBotR; xBotR = xTopR; xTopR = tr;
            }
            int span = Mathf.Max(1, yTop - yBot);
            int startY = Mathf.Clamp(yBot, 0, tex.height - 1);
            int endY = Mathf.Clamp(yTop, 0, tex.height - 1);

            for (int py = startY; py <= endY; py++)
            {
                float tv = Mathf.Clamp01((py - yBot) / (float)span);
                int lx = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(xBotL, xTopL, tv)), 0, tex.width - 1);
                int rx = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(xBotR, xTopR, tv)), 0, tex.width - 1);
                int w = Mathf.Max(1, rx - lx);
                for (int px = lx; px <= rx; px++)
                {
                    float th = (px - lx) / (float)w;
                    // Top-left lit 3-band cel shading
                    float shade = (1f - th) * 0.52f + tv * 0.48f;
                    Color c = shade > 0.68f ? hiCol : (shade < 0.30f ? darkCol : midCol);
                    tex.SetPixel(px, py, c);
                }
            }
        }

        internal static void FillShadedEllipse(
            Texture2D tex,
            float cx,
            float cy,
            float rx,
            float ry,
            Color darkCol,
            Color midCol,
            Color hiCol,
            float lightX = -0.55f,
            float lightY = 0.72f)
        {
            if (rx <= 0.01f || ry <= 0.01f) return;
            int x0 = Mathf.Clamp(Mathf.FloorToInt(cx - rx - 1), 0, tex.width - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(cx + rx + 1), 0, tex.width - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(cy - ry - 1), 0, tex.height - 1);
            int y1 = Mathf.Clamp(Mathf.CeilToInt(cy + ry + 1), 0, tex.height - 1);
            float invRx = 1f / rx;
            float invRy = 1f / ry;

            for (int py = y0; py <= y1; py++)
            {
                float ny = ((py + 0.5f) - cy) * invRy;
                float ny2 = ny * ny;
                for (int px = x0; px <= x1; px++)
                {
                    float nx = ((px + 0.5f) - cx) * invRx;
                    if (nx * nx + ny2 <= 1f)
                    {
                        float l = nx * lightX + ny * lightY;
                        Color c = l > 0.32f ? hiCol : (l < -0.26f ? darkCol : midCol);
                        tex.SetPixel(px, py, c);
                    }
                }
            }
        }

        internal static void DrawTaperedLine(
            Texture2D tex,
            float x0,
            float y0,
            float x1,
            float y1,
            float r0,
            float r1,
            Color col,
            bool blend = false)
        {
            float dist = Mathf.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0));
            int steps = Mathf.Max(2, Mathf.CeilToInt(dist * 1.6f));
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float x = Mathf.Lerp(x0, x1, t);
                float y = Mathf.Lerp(y0, y1, t);
                float r = Mathf.Lerp(r0, r1, t);
                if (r <= 0.6f)
                {
                    int px = Mathf.RoundToInt(x);
                    int py = Mathf.RoundToInt(y);
                    if (blend) PixelDraw.BlendPx(tex, px, py, col);
                    else PixelDraw.SetPx(tex, px, py, col);
                }
                else
                {
                    PixelDraw.FillCircle(tex, x, y, r, col, blend);
                }
            }
        }

        internal static void DrawArc(
            Texture2D tex,
            float cx,
            float cy,
            float rx,
            float ry,
            float degStart,
            float degEnd,
            Color col,
            float radius = 0.8f,
            bool blend = true)
        {
            int steps = Mathf.Max(8, Mathf.CeilToInt(Mathf.Abs(degEnd - degStart) * 0.4f));
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float ang = Mathf.Lerp(degStart, degEnd, t) * Mathf.Deg2Rad;
                float px = cx + Mathf.Cos(ang) * rx;
                float py = cy + Mathf.Sin(ang) * ry;
                float taper = Mathf.Sin(t * Mathf.PI);
                float r = Mathf.Max(0.45f, radius * (0.35f + 0.65f * taper));
                if (r <= 0.6f)
                {
                    int ix = Mathf.RoundToInt(px);
                    int iy = Mathf.RoundToInt(py);
                    if (blend) PixelDraw.BlendPx(tex, ix, iy, col);
                    else PixelDraw.SetPx(tex, ix, iy, col);
                }
                else
                {
                    PixelDraw.FillCircle(tex, px, py, r, col, blend);
                }
            }
        }

        internal static void DrawRing(Texture2D tex, float cx, float cy, float radius, float thickness, Color c, bool blend = true)
        {
            int x0 = Mathf.Clamp(Mathf.FloorToInt(cx - radius - thickness - 1), 0, tex.width - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(cx + radius + thickness + 1), 0, tex.width - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(cy - radius - thickness - 1), 0, tex.height - 1);
            int y1 = Mathf.Clamp(Mathf.CeilToInt(cy + radius + thickness + 1), 0, tex.height - 1);
            float halfT = thickness * 0.5f;

            for (int py = y0; py <= y1; py++)
            {
                float dy = (py + 0.5f) - cy;
                for (int px = x0; px <= x1; px++)
                {
                    float dx = (px + 0.5f) - cx;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (Mathf.Abs(dist - radius) <= halfT)
                    {
                        if (blend) PixelDraw.BlendPx(tex, px, py, c);
                        else tex.SetPixel(px, py, c);
                    }
                }
            }
        }

        internal static void DrawSparkle(Texture2D tex, int cx, int cy, int arm, Color coreCol, Color glowCol)
        {
            PixelDraw.SetPx(tex, cx, cy, coreCol);
            for (int d = 1; d <= arm; d++)
            {
                Color c = d == 1 ? coreCol : PixelDraw.Alpha(glowCol, 1f - (d - 1f) / (arm + 0.5f));
                PixelDraw.BlendPx(tex, cx + d, cy, c);
                PixelDraw.BlendPx(tex, cx - d, cy, c);
                PixelDraw.BlendPx(tex, cx, cy + d, c);
                PixelDraw.BlendPx(tex, cx, cy - d, c);
            }
            if (arm >= 2)
            {
                Color diag = PixelDraw.Alpha(glowCol, 0.55f);
                PixelDraw.BlendPx(tex, cx + 1, cy + 1, diag);
                PixelDraw.BlendPx(tex, cx - 1, cy + 1, diag);
                PixelDraw.BlendPx(tex, cx + 1, cy - 1, diag);
                PixelDraw.BlendPx(tex, cx - 1, cy - 1, diag);
            }
        }

        internal static void DrawDrapedFold(Texture2D tex, int x, int yBot, int yTop, Color shadeCol, Color hiCol)
        {
            for (int y = yBot; y <= yTop; y++)
            {
                PixelDraw.SetPx(tex, x, y, shadeCol);
                PixelDraw.SetPx(tex, x + 1, y, hiCol);
            }
        }
    }
}
