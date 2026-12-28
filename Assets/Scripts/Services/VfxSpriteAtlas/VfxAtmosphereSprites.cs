using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Mist, shockwave, light beam sprites and vignette texture.
    /// </summary>
    internal static class VfxAtmosphereSprites
    {
        private static Dictionary<string, Sprite> SpriteCache { get { return VfxSpriteCache.Sprites; } }
        private static Dictionary<string, Texture2D> TextureCache { get { return VfxSpriteCache.Textures; } }

        /// <summary>
        /// Soft wide drifting midnight-violet fog band (96x40, Bilinear, ppu 14).
        /// </summary>
        public static Sprite GetMistWispSprite()
        {
            const string cacheKey = "mist_wisp_band";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            const int w = 96;
            const int h = 40;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Bilinear);

            // Base luminous pale-lavender/violet tone so tinting toward midnight violet or Blood Moon crimson looks lush
            Color baseMist = new Color(0.76f, 0.66f, 0.92f, 1f);
            Color coreMist = new Color(0.88f, 0.80f, 0.98f, 1f);

            // Multi-lobe overlapping cloud puffs for organic fog silhouette
            Vector4[] lobes =
            {
                new Vector4(0.50f, 0.50f, 0.44f, 0.38f),
                new Vector4(0.28f, 0.46f, 0.28f, 0.30f),
                new Vector4(0.72f, 0.54f, 0.28f, 0.30f),
                new Vector4(0.40f, 0.60f, 0.22f, 0.24f),
                new Vector4(0.62f, 0.40f, 0.24f, 0.24f)
            };

            for (int y = 0; y < h; y++)
            {
                float ny = (y + 0.5f) / h;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f) / w;

                    float density = 0f;
                    for (int i = 0; i < lobes.Length; i++)
                    {
                        float dx = (nx - lobes[i].x) / lobes[i].z;
                        float dy = (ny - lobes[i].y) / lobes[i].w;
                        float d2 = dx * dx + dy * dy;
                        if (d2 < 1f)
                        {
                            float f = 1f - d2;
                            density += f * f * 0.48f;
                        }
                    }

                    if (density <= 0.002f) continue;

                    // Gentle wispy wave striations
                    float wisp = 0.80f + 0.20f * Mathf.Sin(nx * 14.5f + Mathf.Sin(ny * 8.2f) * 1.4f);
                    // Guarantee clean zero at texture borders
                    float edgeX = Mathf.Sin(nx * Mathf.PI);
                    float edgeY = Mathf.Sin(ny * Mathf.PI);
                    float edgeMask = Mathf.Pow(Mathf.Clamp01(edgeX * edgeY), 0.55f);

                    float alpha = Mathf.Clamp01(density * wisp * edgeMask * 0.72f);
                    Color c = Color.Lerp(baseMist, coreMist, Mathf.Clamp01(density * 0.75f));
                    c.a = alpha;
                    tex.SetPixel(x, y, c);
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, 14f, new Vector2(0.5f, 0.5f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            return sp;
        }

        /// <summary>
        /// Crisp double-edged glowing expanding shockwave ring (ppu = size / 2f, pivot 0.5, 0.5).
        /// At localScale = Vector3.one * radius, ring radius matches world radius 1:1.
        /// </summary>
        public static Sprite GetShockwaveRingSprite(string key, Color col, int size = 96)
        {
            size = Mathf.Clamp(size, 16, 256);
            string cacheKey = $"shockwave_{key}_{ColorUtility.ToHtmlStringRGBA(col)}_{size}";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(size, size, FilterMode.Bilinear);
            float cx = size * 0.5f;
            float cy = size * 0.5f;
            float rMax = size * 0.485f;
            float rOuter = rMax * 0.94f;
            float rInner = rMax * 0.77f;
            Color crestHot = Color.Lerp(col, Color.white, 0.62f);

            for (int y = 0; y < size; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > rMax) continue;

                    Color acc = Color.clear;

                    // Soft luminous band trailing inward behind outer shockwave
                    float outerDelta = rOuter - d;
                    if (outerDelta >= -2.2f && outerDelta <= size * 0.14f)
                    {
                        float glow = outerDelta < 0f
                            ? Mathf.Clamp01(1f + outerDelta / 2.2f)
                            : Mathf.Pow(1f - outerDelta / (size * 0.14f), 2.1f);
                        acc = AlphaOver(acc, new Color(col.r, col.g, col.b, glow * 0.55f));
                    }

                    // Primary crisp bright shockwave edge
                    float dOuter = Mathf.Abs(d - rOuter);
                    float wOuter = Mathf.Max(1.6f, size * 0.024f);
                    if (dOuter < wOuter)
                    {
                        float t = 1f - dOuter / wOuter;
                        Color c = Color.Lerp(col, crestHot, t);
                        c.a = Mathf.Clamp01(t * 1.1f);
                        acc = AlphaOver(acc, c);
                    }

                    // Secondary inner echo ring
                    float dInner = Mathf.Abs(d - rInner);
                    float wInner = Mathf.Max(1.1f, size * 0.016f);
                    if (dInner < wInner)
                    {
                        float t = 1f - dInner / wInner;
                        Color c = Color.Lerp(col, crestHot, t * 0.45f);
                        c.a = t * 0.58f;
                        acc = AlphaOver(acc, c);
                    }

                    if (acc.a > 0.001f)
                        tex.SetPixel(x, y, acc);
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, size / 2f, new Vector2(0.5f, 0.5f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            return sp;
        }

        /// <summary>
        /// Single thin, delicate, eye-friendly expanding ring (no inner echo ring, no white-hot glare).
        /// </summary>
        public static Sprite GetDelicateSingleRingSprite(string key, Color col, int size = 96)
        {
            size = Mathf.Clamp(size, 16, 256);
            string cacheKey = $"delicate_ring_{key}_{ColorUtility.ToHtmlStringRGBA(col)}_{size}";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(size, size, FilterMode.Bilinear);
            float cx = size * 0.5f;
            float cy = size * 0.5f;
            float rMax = size * 0.485f;
            float rRing = rMax * 0.92f;
            float halfCore = Mathf.Max(1.1f, size * 0.015f);
            float softHalo = Mathf.Max(3.0f, size * 0.048f);

            for (int y = 0; y < size; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > rMax) continue;

                    float dist = Mathf.Abs(d - rRing);
                    if (dist >= softHalo) continue;

                    float core = dist < halfCore ? (1f - dist / halfCore) : 0f;
                    float feather = Mathf.Pow(1f - dist / softHalo, 2.2f);
                    float alpha = Mathf.Clamp01(core * 0.72f + feather * 0.34f);
                    if (alpha > 0.002f)
                        tex.SetPixel(x, y, new Color(col.r, col.g, col.b, alpha));
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, size / 2f, new Vector2(0.5f, 0.5f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            return sp;
        }

        /// <summary>
        /// Upgraded 18x72 dramatic vertical ritual light pillar with bright golden-crimson core
        /// and vertical rune shimmer (ppu 16, pivot 0.5, 0).
        /// </summary>
        public static Sprite GetLightBeamSprite()
        {
            const string cacheKey = "ritual_light_beam_v2";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            const int w = 18;
            const int h = 72;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Bilinear);

            Color deepCrimson = PixelDraw.Hex("#be123c");
            Color brightCrimson = PixelDraw.Hex("#f43f5e");
            Color ritualGold = PixelDraw.Hex("#fde047");
            Color whiteHot = PixelDraw.Hex("#fffbeb");

            float midX = w * 0.5f;
            for (int y = 0; y < h; y++)
            {
                float vy = y / (float)(h - 1);
                // Bright ground flare at base, tapering gracefully toward the sky
                float vFade = Mathf.Pow(1f - vy, 0.85f);
                float baseFlare = Mathf.Exp(-vy * 10f);
                float halfWidth = Mathf.Lerp(w * 0.48f, w * 0.34f, vy) + baseFlare * 1.4f;

                // Subtle arcane horizontal shimmer bands rising through the beam
                float runeBand = 0.86f + 0.14f * Mathf.Sin(vy * 36f);

                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs((x + 0.5f) - midX);
                    float nx = dx / Mathf.Max(1f, halfWidth);
                    if (nx >= 1f) continue;

                    float core = 1f - nx;
                    float corePow = core * core;

                    // Vertical energy filaments on left & right of center
                    float filament = Mathf.Exp(-Mathf.Pow((dx - 3.2f) * 0.9f, 2f)) * (0.45f + 0.55f * Mathf.Sin(vy * 28f + x));

                    Color col;
                    if (core > 0.68f)
                        col = Color.Lerp(ritualGold, whiteHot, (core - 0.68f) / 0.32f);
                    else if (core > 0.32f)
                        col = Color.Lerp(brightCrimson, ritualGold, (core - 0.32f) / 0.36f);
                    else
                        col = Color.Lerp(deepCrimson, brightCrimson, core / 0.32f);

                    col = Color.Lerp(col, ritualGold, filament * 0.32f);
                    float alpha = Mathf.Clamp01((corePow * 0.88f + core * 0.25f + baseFlare * 0.35f * core) * vFade * runeBand);
                    col.a = alpha;
                    tex.SetPixel(x, y, col);
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            return sp;
        }

        /// <summary>
        /// Smooth 128x128 screen vignette texture (FilterMode.Bilinear, transparent center,
        /// atmospheric dark gothic edge fade).
        /// </summary>
        public static Texture2D GetVignetteTexture()
        {
            const string cacheKey = "screen_vignette";
            if (TextureCache.TryGetValue(cacheKey, out Texture2D cached)) return cached;

            const int size = 128;
            Texture2D tex = PixelDraw.CreateBlank(size, size, FilterMode.Bilinear);
            Color gothicEdge = new Color(0.035f, 0.012f, 0.075f, 1f);

            for (int y = 0; y < size; y++)
            {
                float ny = ((y + 0.5f) / size) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = ((x + 0.5f) / size) * 2f - 1f;
                    // Smooth elliptical radial distance (0 at center, 1 at edge midpoints, ~1.414 at corners)
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float t = Mathf.Clamp01((r - 0.52f) / 0.88f);
                    float alpha = t * t * (3f - 2f * t) * 0.86f;
                    tex.SetPixel(x, y, new Color(gothicEdge.r, gothicEdge.g, gothicEdge.b, alpha));
                }
            }

            tex.Apply(false, false);
            TextureCache[cacheKey] = tex;
            return tex;
        }

        private static Color AlphaOver(Color dst, Color src)
        {
            return VfxSpriteCache.AlphaOver(dst, src);
        }
    }
}
