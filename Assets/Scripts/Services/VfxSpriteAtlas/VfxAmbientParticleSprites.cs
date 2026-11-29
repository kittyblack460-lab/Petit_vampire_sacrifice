using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Sakura, sparkle, firefly, dust and ember particle sprites.
    /// </summary>
    internal static class VfxAmbientParticleSprites
    {
        private static Dictionary<string, Sprite> SpriteCache { get { return VfxSpriteCache.Sprites; } }
        private static Dictionary<string, Texture2D> TextureCache { get { return VfxSpriteCache.Textures; } }

        /// <summary>
        /// 3 crisp pixel-art blossom petal variants (0..2), rose/blush shaded (8x8).
        /// </summary>
        public static Sprite GetSakuraPetalSprite(int variant)
        {
            int v = ((variant % 3) + 3) % 3;
            string cacheKey = $"sakura_petal_{v}";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(8, 8, FilterMode.Point);
            Color deep = PixelDraw.Hex("#be123c");
            Color mid = PixelDraw.Hex("#fb7185");
            Color soft = PixelDraw.Hex("#fda4af");
            Color blush = PixelDraw.Hex("#ffe4e6");

            if (v == 0)
            {
                // Diagonal notched sakura petal
                PixelDraw.SetPx(tex, 1, 2, deep);
                PixelDraw.SetPx(tex, 2, 1, deep);
                PixelDraw.SetPx(tex, 2, 2, mid);
                PixelDraw.SetPx(tex, 3, 2, mid);
                PixelDraw.SetPx(tex, 2, 3, soft);
                PixelDraw.SetPx(tex, 3, 3, soft);
                PixelDraw.SetPx(tex, 4, 3, mid);
                PixelDraw.SetPx(tex, 3, 4, blush);
                PixelDraw.SetPx(tex, 4, 4, soft);
                PixelDraw.SetPx(tex, 5, 4, mid);
                PixelDraw.SetPx(tex, 4, 5, blush);
                PixelDraw.SetPx(tex, 5, 5, soft);
                PixelDraw.SetPx(tex, 6, 5, mid);
                PixelDraw.SetPx(tex, 4, 6, soft);
                PixelDraw.SetPx(tex, 6, 6, deep); // notch at (5,6)
            }
            else if (v == 1)
            {
                // Cupped drifting horizontal petal
                PixelDraw.SetPx(tex, 1, 4, deep);
                PixelDraw.SetPx(tex, 2, 3, deep);
                PixelDraw.SetPx(tex, 3, 2, deep);
                PixelDraw.SetPx(tex, 4, 2, mid);
                PixelDraw.SetPx(tex, 5, 3, mid);
                PixelDraw.SetPx(tex, 2, 4, mid);
                PixelDraw.SetPx(tex, 3, 3, soft);
                PixelDraw.SetPx(tex, 4, 3, blush);
                PixelDraw.SetPx(tex, 5, 4, soft);
                PixelDraw.SetPx(tex, 6, 4, mid);
                PixelDraw.SetPx(tex, 3, 4, blush);
                PixelDraw.SetPx(tex, 4, 4, blush);
                PixelDraw.SetPx(tex, 6, 5, soft);
            }
            else
            {
                // Tumbling slender blossom petal
                PixelDraw.SetPx(tex, 3, 1, deep);
                PixelDraw.SetPx(tex, 4, 1, deep);
                PixelDraw.SetPx(tex, 2, 2, deep);
                PixelDraw.SetPx(tex, 3, 2, mid);
                PixelDraw.SetPx(tex, 4, 2, soft);
                PixelDraw.SetPx(tex, 5, 2, mid);
                PixelDraw.SetPx(tex, 2, 3, mid);
                PixelDraw.SetPx(tex, 3, 3, blush);
                PixelDraw.SetPx(tex, 4, 3, blush);
                PixelDraw.SetPx(tex, 5, 3, soft);
                PixelDraw.SetPx(tex, 3, 4, soft);
                PixelDraw.SetPx(tex, 4, 4, blush);
                PixelDraw.SetPx(tex, 3, 5, mid);
                PixelDraw.SetPx(tex, 4, 5, soft);
                PixelDraw.SetPx(tex, 3, 6, deep);
            }

            Sprite sp = PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            return sp;
        }

        /// <summary>
        /// 3-frame twinkling 4-point pixel star glint (0..2, 11x11).
        /// Crafted in neutral luminous white/pale-warm tones so SpriteRenderer.color tints cleanly.
        /// </summary>
        public static Sprite GetSparkleSprite(int frame)
        {
            int f = ((frame % 3) + 3) % 3;
            string cacheKey = $"sparkle_{f}";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(11, 11, FilterMode.Point);
            Color core = Color.white;
            Color mid = new Color(1f, 0.96f, 0.92f, 0.88f);
            Color tip = new Color(1f, 0.90f, 0.95f, 0.50f);
            const int c = 5;

            if (f == 0)
            {
                // Compact nascent glint
                PixelDraw.SetPx(tex, c, c, core);
                PixelDraw.SetPx(tex, c - 1, c, mid);
                PixelDraw.SetPx(tex, c + 1, c, mid);
                PixelDraw.SetPx(tex, c, c - 1, mid);
                PixelDraw.SetPx(tex, c, c + 1, mid);
                PixelDraw.SetPx(tex, c - 2, c, tip);
                PixelDraw.SetPx(tex, c + 2, c, tip);
                PixelDraw.SetPx(tex, c, c - 2, tip);
                PixelDraw.SetPx(tex, c, c + 2, tip);
            }
            else if (f == 1)
            {
                // Full radiant 4-point star peak
                PixelDraw.FillRect(tex, c - 1, c - 1, 3, 3, mid);
                PixelDraw.SetPx(tex, c, c, core);
                PixelDraw.SetPx(tex, c - 1, c, core);
                PixelDraw.SetPx(tex, c + 1, c, core);
                PixelDraw.SetPx(tex, c, c - 1, core);
                PixelDraw.SetPx(tex, c, c + 1, core);

                for (int d = 2; d <= 5; d++)
                {
                    Color col = d <= 3 ? mid : tip;
                    PixelDraw.SetPx(tex, c - d, c, col);
                    PixelDraw.SetPx(tex, c + d, c, col);
                    PixelDraw.SetPx(tex, c, c - d, col);
                    PixelDraw.SetPx(tex, c, c + d, col);
                }

                // Delicate diagonal sparkle accents
                PixelDraw.SetPx(tex, c - 2, c - 2, tip);
                PixelDraw.SetPx(tex, c + 2, c - 2, tip);
                PixelDraw.SetPx(tex, c - 2, c + 2, tip);
                PixelDraw.SetPx(tex, c + 2, c + 2, tip);
            }
            else
            {
                // Shimmering diagonal/cross fade
                PixelDraw.SetPx(tex, c, c, core);
                PixelDraw.SetPx(tex, c - 1, c, mid);
                PixelDraw.SetPx(tex, c + 1, c, mid);
                PixelDraw.SetPx(tex, c, c - 1, mid);
                PixelDraw.SetPx(tex, c, c + 1, mid);

                PixelDraw.SetPx(tex, c - 2, c, tip);
                PixelDraw.SetPx(tex, c + 2, c, tip);
                PixelDraw.SetPx(tex, c, c - 2, tip);
                PixelDraw.SetPx(tex, c, c + 2, tip);
                PixelDraw.SetPx(tex, c - 3, c, PixelDraw.Alpha(tip, 0.28f));
                PixelDraw.SetPx(tex, c + 3, c, PixelDraw.Alpha(tip, 0.28f));
                PixelDraw.SetPx(tex, c, c - 3, PixelDraw.Alpha(tip, 0.28f));
                PixelDraw.SetPx(tex, c, c + 3, PixelDraw.Alpha(tip, 0.28f));

                PixelDraw.SetPx(tex, c - 1, c - 1, mid);
                PixelDraw.SetPx(tex, c + 1, c - 1, mid);
                PixelDraw.SetPx(tex, c - 1, c + 1, mid);
                PixelDraw.SetPx(tex, c + 1, c + 1, mid);
            }

            Sprite sp = PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            return sp;
        }

        /// <summary>
        /// Tiny luminous warm dot with soft halo (12x12, Bilinear, ppu 18).
        /// </summary>
        public static Sprite GetFireflySprite()
        {
            const string cacheKey = "firefly_dot";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            const int size = 12;
            Texture2D tex = PixelDraw.CreateBlank(size, size, FilterMode.Bilinear);
            Color outer = PixelDraw.Hex("#f59e0b");
            Color mid = PixelDraw.Hex("#fde047");
            Color core = PixelDraw.Hex("#fffbeb");

            float c = size * 0.5f;
            float r = size * 0.48f;
            for (int y = 0; y < size; y++)
            {
                float dy = (y + 0.5f) - c;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / r;
                    if (d >= 1f) continue;

                    float inv = 1f - d;
                    float a = inv * inv;
                    Color col = d < 0.28f
                        ? Color.Lerp(core, mid, d / 0.28f)
                        : Color.Lerp(mid, outer, (d - 0.28f) / 0.72f);
                    col.a = Mathf.Clamp01(d < 0.22f ? 1f : a * 0.92f);
                    tex.SetPixel(x, y, col);
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, 18f, new Vector2(0.5f, 0.5f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            return sp;
        }

        /// <summary>
        /// 3-frame expanding and dissipating pixel dust cloud (0..2, 12x12).
        /// </summary>
        public static Sprite GetDustPuffSprite(int frame)
        {
            int f = ((frame % 3) + 3) % 3;
            string cacheKey = $"dust_puff_{f}";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(12, 12, FilterMode.Point);
            Color hi = new Color(0.96f, 0.92f, 1f, 0.85f);
            Color mid = new Color(0.80f, 0.74f, 0.88f, 0.70f);
            Color low = new Color(0.58f, 0.50f, 0.68f, 0.45f);

            if (f == 0)
            {
                // Tight plump puff
                PixelDraw.FillCircle(tex, 6f, 5.5f, 2.8f, low, true);
                PixelDraw.FillCircle(tex, 5.5f, 6.2f, 2.1f, mid, true);
                PixelDraw.FillCircle(tex, 5.0f, 6.8f, 1.3f, hi, true);
            }
            else if (f == 1)
            {
                // Expanded multi-lobe cloud
                PixelDraw.FillCircle(tex, 4.2f, 5.2f, 2.8f, low, true);
                PixelDraw.FillCircle(tex, 7.6f, 5.0f, 2.6f, low, true);
                PixelDraw.FillCircle(tex, 6.0f, 7.2f, 2.9f, mid, true);
                PixelDraw.FillCircle(tex, 4.8f, 7.0f, 1.8f, hi, true);
                PixelDraw.FillCircle(tex, 7.2f, 6.6f, 1.5f, hi, true);
            }
            else
            {
                // Dissipating wispy fragments
                Color wispA = PixelDraw.Alpha(mid, 0.48f);
                Color wispB = PixelDraw.Alpha(low, 0.34f);
                PixelDraw.FillCircle(tex, 3.0f, 4.5f, 1.9f, wispB, true);
                PixelDraw.FillCircle(tex, 8.8f, 4.2f, 1.8f, wispB, true);
                PixelDraw.FillCircle(tex, 6.0f, 8.6f, 2.0f, wispA, true);
                PixelDraw.SetPx(tex, 2, 7, wispB);
                PixelDraw.SetPx(tex, 9, 7, wispB);
                PixelDraw.SetPx(tex, 5, 3, wispB);
                PixelDraw.SetPx(tex, 6, 9, PixelDraw.Alpha(hi, 0.55f));
            }

            Sprite sp = PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            return sp;
        }

        /// <summary>
        /// Rising glowing crimson-gold spark ember (8x8).
        /// </summary>
        public static Sprite GetEmberSprite()
        {
            const string cacheKey = "ember_spark";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(8, 8, FilterMode.Point);
            Color glow = PixelDraw.Alpha(PixelDraw.Hex("#e11d48"), 0.55f);
            Color flame = PixelDraw.Hex("#f97316");
            Color gold = PixelDraw.Hex("#fde047");
            Color hot = PixelDraw.Hex("#fffbeb");

            PixelDraw.AddRadialGlow(tex, 4f, 4.5f, 3.6f, glow, 1.6f);
            PixelDraw.SetPx(tex, 3, 1, PixelDraw.Alpha(PixelDraw.Hex("#be123c"), 0.72f));
            PixelDraw.SetPx(tex, 4, 2, flame);
            PixelDraw.FillRect(tex, 3, 3, 2, 3, flame);
            PixelDraw.SetPx(tex, 3, 4, gold);
            PixelDraw.SetPx(tex, 4, 4, gold);
            PixelDraw.SetPx(tex, 3, 5, gold);
            PixelDraw.SetPx(tex, 4, 5, hot);

            Sprite sp = PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            return sp;
        }

        /// <summary>
        /// Directional pixel-art spark needle oriented along +X (14x5, Point).
        /// Neutral white-hot core with tapered tail so SpriteRenderer.color tints cleanly.
        /// </summary>
        public static Sprite GetSparkStreakSprite()
        {
            const string cacheKey = "spark_streak_needle";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(14, 5, FilterMode.Point);
            Color core = Color.white;
            Color warm = new Color(1f, 0.96f, 0.88f, 0.95f);
            Color mid = new Color(1f, 0.88f, 0.82f, 0.72f);
            Color tail = new Color(1f, 0.80f, 0.78f, 0.36f);

            // Tapered horizontal streak along y = 2, head on right (+X)
            PixelDraw.SetPx(tex, 0, 2, PixelDraw.Alpha(tail, 0.22f));
            PixelDraw.SetPx(tex, 1, 2, tail);
            PixelDraw.SetPx(tex, 2, 2, tail);
            PixelDraw.SetPx(tex, 3, 2, mid);
            PixelDraw.SetPx(tex, 4, 2, mid);
            PixelDraw.SetPx(tex, 5, 2, warm);
            PixelDraw.SetPx(tex, 6, 2, warm);
            PixelDraw.FillRect(tex, 7, 2, 5, 1, core);
            PixelDraw.SetPx(tex, 12, 2, warm);
            PixelDraw.SetPx(tex, 13, 2, mid);

            // Thickened luminous head + soft glow halo
            PixelDraw.FillRect(tex, 8, 1, 4, 1, warm);
            PixelDraw.FillRect(tex, 8, 3, 4, 1, warm);
            PixelDraw.SetPx(tex, 10, 1, core);
            PixelDraw.SetPx(tex, 10, 3, core);
            PixelDraw.SetPx(tex, 6, 1, mid);
            PixelDraw.SetPx(tex, 6, 3, mid);
            PixelDraw.SetPx(tex, 7, 1, mid);
            PixelDraw.SetPx(tex, 7, 3, mid);
            PixelDraw.SetPx(tex, 12, 1, tail);
            PixelDraw.SetPx(tex, 12, 3, tail);
            PixelDraw.SetPx(tex, 10, 0, tail);
            PixelDraw.SetPx(tex, 10, 4, tail);

            Sprite sp = PixelDraw.ToSprite(tex, 16f, new Vector2(0.55f, 0.5f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            return sp;
        }

        /// <summary>
        /// 2 gothic shadow-crimson plume/feather variants (0..1, 10x10, Point) for Bat Dash &amp; shadow trails.
        /// </summary>
        public static Sprite GetFeatherSprite(int variant)
        {
            int v = ((variant % 2) + 2) % 2;
            string cacheKey = $"gothic_feather_{v}";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(10, 10, FilterMode.Point);
            Color obsidian = PixelDraw.Hex("#1e092b");
            Color plum = PixelDraw.Hex("#581c87");
            Color crimson = PixelDraw.Hex("#e11d48");
            Color gleam = PixelDraw.Hex("#fda4af");

            if (v == 0)
            {
                // Curved diagonal gothic plume
                PixelDraw.SetPx(tex, 1, 1, obsidian);
                PixelDraw.SetPx(tex, 2, 2, obsidian);
                PixelDraw.SetPx(tex, 3, 2, plum);
                PixelDraw.SetPx(tex, 2, 3, obsidian);
                PixelDraw.SetPx(tex, 3, 3, plum);
                PixelDraw.SetPx(tex, 4, 3, plum);
                PixelDraw.SetPx(tex, 3, 4, obsidian);
                PixelDraw.SetPx(tex, 4, 4, crimson);
                PixelDraw.SetPx(tex, 5, 4, plum);
                PixelDraw.SetPx(tex, 4, 5, plum);
                PixelDraw.SetPx(tex, 5, 5, crimson);
                PixelDraw.SetPx(tex, 6, 5, crimson);
                PixelDraw.SetPx(tex, 5, 6, plum);
                PixelDraw.SetPx(tex, 6, 6, crimson);
                PixelDraw.SetPx(tex, 7, 6, gleam);
                PixelDraw.SetPx(tex, 6, 7, obsidian);
                PixelDraw.SetPx(tex, 7, 7, crimson);
                PixelDraw.SetPx(tex, 8, 8, gleam);
                // Quill notch detail
                PixelDraw.SetPx(tex, 4, 6, obsidian);
                PixelDraw.SetPx(tex, 6, 4, obsidian);
            }
            else
            {
                // Sleek horizontal drifting feather
                PixelDraw.SetPx(tex, 1, 4, obsidian);
                PixelDraw.SetPx(tex, 2, 4, obsidian);
                PixelDraw.SetPx(tex, 3, 4, plum);
                PixelDraw.SetPx(tex, 3, 5, obsidian);
                PixelDraw.SetPx(tex, 4, 3, obsidian);
                PixelDraw.SetPx(tex, 4, 4, plum);
                PixelDraw.SetPx(tex, 4, 5, plum);
                PixelDraw.SetPx(tex, 5, 3, plum);
                PixelDraw.SetPx(tex, 5, 4, crimson);
                PixelDraw.SetPx(tex, 5, 5, crimson);
                PixelDraw.SetPx(tex, 6, 4, crimson);
                PixelDraw.SetPx(tex, 6, 5, gleam);
                PixelDraw.SetPx(tex, 7, 4, crimson);
                PixelDraw.SetPx(tex, 7, 5, crimson);
                PixelDraw.SetPx(tex, 8, 5, gleam);
                PixelDraw.SetPx(tex, 6, 3, obsidian);
            }

            Sprite sp = PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            return sp;
        }
    }
}
