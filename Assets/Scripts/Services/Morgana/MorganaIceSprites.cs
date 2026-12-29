using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Blocs de glace violet-cyan de las apariciones de Morgana : silhouette a facettes,
    /// translucide, avec 4 paliers de fissures (0 = intact, 3 = pret a eclater).
    /// </summary>
    internal static class MorganaIceSprites
    {
        public const int VariantCount = 2;
        public const int MaxCrackStage = 3;
        private const int W = 40;
        private const int H = 52;
        private const float Ppu = 24f;

        private static readonly Dictionary<int, Sprite> Cache = new Dictionary<int, Sprite>(8);
        private static Sprite _eyesSprite;

        // Contour du bloc (base large, pics irreguliers au sommet)
        private static readonly Vector2[] Outline =
        {
            new Vector2(3f, 4f), new Vector2(2f, 14f), new Vector2(5f, 26f), new Vector2(4f, 36f),
            new Vector2(8f, 42f), new Vector2(13f, 44f), new Vector2(18f, 50f), new Vector2(23f, 43f),
            new Vector2(28f, 47f), new Vector2(33f, 39f), new Vector2(35f, 30f), new Vector2(34f, 20f),
            new Vector2(37f, 12f), new Vector2(36f, 4f), new Vector2(20f, 2f)
        };

        private static readonly int[][] Cracks =
        {
            new[] { 20, 26, 15, 31, 17, 37, 12, 42 },
            new[] { 20, 26, 26, 29, 25, 35, 31, 41 },
            new[] { 20, 26, 22, 19, 17, 13, 20, 5 },
            new[] { 15, 31, 8, 28, 4, 31 },
            new[] { 22, 19, 29, 16, 35, 9 },
            new[] { 17, 13, 10, 12, 5, 6 }
        };

        public static Sprite GetIceberg(int variant, int crackStage)
        {
            int v = Mathf.Abs(variant) % VariantCount;
            int stage = Mathf.Clamp(crackStage, 0, MaxCrackStage);
            int key = v * 10 + stage;
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;
            Sprite sp = Build(v == 1, stage);
            Cache[key] = sp;
            return sp;
        }

        /// <summary>Yeux rubis lumineux de la vampire, alignes sur son sprite de face.</summary>
        public static Sprite GetGlowingEyes()
        {
            if (_eyesSprite != null) return _eyesSprite;
            Texture2D tex = PixelDraw.CreateBlank(20, 10);
            Color halo = PixelDraw.Hex("#ff1f4b");
            Color core = PixelDraw.Hex("#ff8da1");
            for (int i = 0; i < 2; i++)
            {
                float cx = i == 0 ? 6f : 13f;
                PixelDraw.FillEllipse(tex, cx, 4.5f, 4.6f, 3.6f, PixelDraw.Alpha(halo, 0.30f), true);
                PixelDraw.FillRect(tex, (int)cx - 1, 4, 3, 2, halo);
                PixelDraw.SetPx(tex, (int)cx, 4, core);
            }
            _eyesSprite = PixelDraw.ToSprite(tex, 25f, new Vector2(0.5f, 0.5f));
            return _eyesSprite;
        }

        private static bool Inside(float x, float y)
        {
            bool inside = false;
            for (int i = 0, j = Outline.Length - 1; i < Outline.Length; j = i++)
            {
                Vector2 a = Outline[i];
                Vector2 b = Outline[j];
                if ((a.y > y) != (b.y > y) && x < (b.x - a.x) * (y - a.y) / (b.y - a.y) + a.x)
                    inside = !inside;
            }
            return inside;
        }

        private static Sprite Build(bool mirrored, int stage)
        {
            Texture2D tex = PixelDraw.CreateBlank(W, H);
            Color top = PixelDraw.Hex("#d6f0ff");
            Color mid = PixelDraw.Hex("#6eb0f6");
            Color bot = PixelDraw.Hex("#845ce0");
            Color rim = PixelDraw.Hex("#e2f4ff");
            Color rimLow = PixelDraw.Hex("#a896fa");
            Color edge = PixelDraw.Hex("#26185c");
            Color shine = PixelDraw.Hex("#f5fcff");

            bool[,] mask = new bool[W, H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    mask[x, y] = Inside(x + 0.5f, y + 0.5f);

            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    bool n4 = Has(mask, x - 1, y) && Has(mask, x + 1, y) && Has(mask, x, y - 1) && Has(mask, x, y + 1);
                    bool any = Has(mask, x - 1, y) || Has(mask, x + 1, y) || Has(mask, x, y - 1) || Has(mask, x, y + 1);
                    int px = mirrored ? W - 1 - x : x;
                    if (!mask[x, y])
                    {
                        if (any) tex.SetPixel(px, y, PixelDraw.Alpha(edge, 0.92f));
                        continue;
                    }
                    if (!n4)
                    {
                        tex.SetPixel(px, y, y < 9 ? rimLow : rim);
                        continue;
                    }
                    float t = 1f - y / 50f;
                    Color c = t < 0.5f ? Color.Lerp(top, mid, t * 2f) : Color.Lerp(mid, bot, (t - 0.5f) * 2f);
                    int facet = Mathf.FloorToInt((x + (H - y) * 0.55f) / 11f) % 3;
                    float a = facet == 1 ? 0.52f : (facet == 2 ? 0.36f : 0.43f);
                    tex.SetPixel(px, y, PixelDraw.Alpha(facet == 1 ? Color.Lerp(c, Color.white, 0.12f) : c, a));
                }
            }

            // Reflets diagonaux du verre
            Line(tex, mask, mirrored, 7, 22, 12, 40, PixelDraw.Alpha(shine, 0.78f));
            Line(tex, mask, mirrored, 8, 22, 13, 40, PixelDraw.Alpha(shine, 0.78f));
            Line(tex, mask, mirrored, 12, 24, 16, 38, PixelDraw.Alpha(shine, 0.55f));
            Line(tex, mask, mirrored, 28, 24, 32, 38, PixelDraw.Alpha(shine, 0.50f));

            // Petits cristaux au sol
            for (int i = 0; i < 7; i++)
            {
                int cx = 2 + i * 6;
                int h = 4 + (i * 5) % 4;
                for (int y = 0; y < h; y++)
                {
                    int half = (h - y) / 3;
                    for (int x = cx - half; x <= cx + half; x++)
                        PixelDraw.SetPx(tex, mirrored ? W - 1 - x : x, y + 1, y == h - 1 ? Color.white : PixelDraw.Hex("#bcdeff"));
                }
            }

            int crackCount = stage * 2;
            for (int c = 0; c < crackCount; c++)
            {
                int[] p = Cracks[c];
                for (int i = 0; i + 3 < p.Length; i += 2)
                {
                    Line(tex, mask, mirrored, p[i] + 1, p[i + 1], p[i + 2] + 1, p[i + 3], edge);
                    Line(tex, mask, mirrored, p[i], p[i + 1], p[i + 2], p[i + 3], Color.white);
                }
            }
            return PixelDraw.ToSprite(tex, Ppu, new Vector2(0.5f, 0.06f));
        }

        private static bool Has(bool[,] mask, int x, int y)
        {
            return x >= 0 && x < W && y >= 0 && y < H && mask[x, y];
        }

        private static void Line(Texture2D tex, bool[,] mask, bool mirrored, int x0, int y0, int x1, int y1, Color c)
        {
            int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
            for (int i = 0; i <= steps; i++)
            {
                float t = steps == 0 ? 0f : i / (float)steps;
                int x = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t));
                int y = Mathf.RoundToInt(Mathf.Lerp(y0, y1, t));
                if (Has(mask, x, y)) tex.SetPixel(mirrored ? W - 1 - x : x, y, c);
            }
        }
    }
}
