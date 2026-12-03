using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Radial light pools and window spills.
    /// </summary>
    internal static class VfxLightSprites
    {
        private static Dictionary<string, Sprite> SpriteCache { get { return VfxSpriteCache.Sprites; } }
        private static Dictionary<string, Texture2D> TextureCache { get { return VfxSpriteCache.Textures; } }

        /// <summary>
        /// Smooth radial light pool with soft quadratic falloff and bright warm core
        /// for lamps, braziers, altar illumination, and aura blooms.
        /// </summary>
        public static Sprite GetSoftGlowSprite(string key, Color color, int size = 64)
        {
            size = Mathf.Clamp(size, 8, 256);
            string cacheKey = $"soft_glow_{key}_{ColorUtility.ToHtmlStringRGBA(color)}_{size}";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(size, size, FilterMode.Bilinear);
            float cx = size * 0.5f;
            float cy = size * 0.5f;
            float radius = size * 0.49f;
            Color warmCenter = Color.Lerp(color, new Color(1f, 0.96f, 0.88f, color.a), 0.52f);

            for (int y = 0; y < size; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / radius;
                    if (d >= 1f) continue;

                    float inv = 1f - d;
                    float falloff = inv * inv * (0.72f + 0.28f * inv);
                    float coreMix = Mathf.Clamp01((0.42f - d) / 0.42f);
                    coreMix *= coreMix;

                    Color c = Color.Lerp(color, warmCenter, coreMix);
                    c.a = Mathf.Clamp01(color.a * falloff);
                    tex.SetPixel(x, y, c);
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, 32f, new Vector2(0.5f, 0.5f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            return sp;
        }

        /// <summary>
        /// Soft glowing trapezoidal/elliptical light spill cast onto the ground in front of windows and doors.
        /// Pivot (0.5, 0.85) anchors near the window base so light spills downward.
        /// </summary>
        public static Sprite GetWindowSpillSprite(Color color)
        {
            string cacheKey = $"window_spill_{ColorUtility.ToHtmlStringRGBA(color)}";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            const int w = 48;
            const int h = 32;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Bilinear);
            Color hotSill = Color.Lerp(color, new Color(1f, 0.98f, 0.90f, color.a), 0.48f);

            for (int y = 0; y < h; y++)
            {
                // tDown = 0 right under sill (top of texture), 1 at far ground edge (bottom)
                float tDown = 1f - (y + 0.5f) / h;

                // Soft fade-in at top edge so it doesn't clip harshly, soft quadratic fade downward
                float topEdge = Mathf.Clamp01(tDown / 0.14f);
                float botFade = Mathf.Pow(1f - tDown, 1.55f);
                float vFade = topEdge * botFade;

                // Trapezoidal half-width widens as light falls outward
                float halfWidth = Mathf.Lerp(w * 0.20f, w * 0.48f, Mathf.Pow(tDown, 0.78f));

                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs((x + 0.5f) - w * 0.5f);
                    float nx = dx / Mathf.Max(1f, halfWidth);
                    if (nx >= 1f) continue;

                    // Elliptical horizontal softness
                    float hFade = Mathf.Pow(1f - nx * nx, 1.45f);
                    float intensity = vFade * hFade;
                    if (intensity <= 0.002f) continue;

                    float coreGlow = Mathf.Clamp01(1f - tDown * 1.4f) * Mathf.Clamp01(1f - nx * 1.2f);
                    Color c = Color.Lerp(color, hotSill, coreGlow * 0.65f);
                    c.a = Mathf.Clamp01(color.a * intensity);
                    tex.SetPixel(x, y, c);
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.85f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            return sp;
        }

        /// <summary>
        /// Crisp pixel-art radial halo with bright ring crest and dithered inner glow (Point).
        /// Great for snappy pixel-authentic impact flashes, dodge pops, and ritual flares.
        /// </summary>
        public static Sprite GetPixelHaloSprite(string key, Color color, int size = 32)
        {
            size = Mathf.Clamp(size, 12, 96);
            string cacheKey = $"pixel_halo_{key}_{ColorUtility.ToHtmlStringRGBA(color)}_{size}";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(size, size, FilterMode.Point);
            float cx = size * 0.5f;
            float cy = size * 0.5f;
            float rOuter = size * 0.46f;
            Color hotCore = Color.Lerp(color, Color.white, 0.68f);

            for (int y = 0; y < size; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > rOuter) continue;

                    float norm = d / rOuter;
                    bool checker = ((x + y) & 1) == 0;

                    if (norm <= 0.28f)
                    {
                        Color c = Color.Lerp(hotCore, color, norm / 0.28f);
                        c.a = Mathf.Clamp01(color.a * 0.92f);
                        tex.SetPixel(x, y, c);
                    }
                    else if (Mathf.Abs(norm - 0.86f) <= 0.085f)
                    {
                        Color c = Color.Lerp(color, hotCore, 0.5f);
                        c.a = Mathf.Clamp01(color.a * 0.95f);
                        tex.SetPixel(x, y, c);
                    }
                    else if (norm < 0.78f && (checker || norm < 0.52f))
                    {
                        float stepAlpha = norm < 0.52f ? 0.42f : 0.22f;
                        tex.SetPixel(x, y, new Color(color.r, color.g, color.b, Mathf.Clamp01(color.a * stepAlpha)));
                    }
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, size / 2f, new Vector2(0.5f, 0.5f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            return sp;
        }

        /// <summary>
        /// Elliptical blood-red glowing light pool cast on the campus ground during the victory climax,
        /// with incandescent rose-white center, crimson rune halo, and smooth feathered edge.
        /// </summary>
        public static Sprite GetCrimsonGroundPoolSprite()
        {
            const string cacheKey = "victory_crimson_ground_pool";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            const int w = 96;
            const int h = 56;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Bilinear);
            float cx = w * 0.5f;
            float cy = h * 0.5f;
            float rx = w * 0.48f;
            float ry = h * 0.46f;

            Color deepCrimson = new Color(0.74f, 0.04f, 0.16f, 1f);
            Color brightCrimson = new Color(0.98f, 0.14f, 0.28f, 1f);
            Color hotCore = new Color(1.00f, 0.78f, 0.80f, 1f);

            for (int y = 0; y < h; y++)
            {
                float dy = ((y + 0.5f) - cy) / ry;
                for (int x = 0; x < w; x++)
                {
                    float dx = ((x + 0.5f) - cx) / rx;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d >= 1f) continue;

                    float inv = 1f - d;
                    float softPool = inv * inv * (0.65f + 0.35f * inv);
                    float core = Mathf.Exp(-d * d * 7.5f);
                    float ang = Mathf.Atan2(dy, dx);
                    float runeBand = Mathf.Exp(-Mathf.Pow((d - 0.72f) / 0.055f, 2f));
                    float runeDash = 0.58f + 0.42f * Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 6f)), 3f);
                    float ringGlow = runeBand * runeDash * 0.58f;

                    Color col = Color.Lerp(deepCrimson, brightCrimson, Mathf.Clamp01(inv * 1.15f + ringGlow * 0.4f));
                    col = Color.Lerp(col, hotCore, Mathf.Clamp01(core * 0.85f + ringGlow * 0.22f));
                    col.a = Mathf.Clamp01(softPool * 0.82f + core * 0.45f + ringGlow * 0.55f);
                    tex.SetPixel(x, y, col);
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, 24f, new Vector2(0.5f, 0.5f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            return sp;
        }

        /// <summary>
        /// Volumetric blood-red light beam descending from the sky onto a ground pool.
        /// Pivot (0.5, 0.04) anchors the beam base right on the ground impact point.
        /// </summary>
        public static Sprite GetCrimsonSkyBeamSprite()
        {
            const string cacheKey = "victory_crimson_sky_beam";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            const int w = 64;
            const int h = 160;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Bilinear);

            Color outerCrimson = new Color(0.84f, 0.06f, 0.20f, 1f);
            Color midScarlet = new Color(1.00f, 0.22f, 0.34f, 1f);
            Color hotCore = new Color(1.00f, 0.84f, 0.86f, 1f);

            for (int y = 0; y < h; y++)
            {
                // tUp = 0 at ground impact (bottom), 1 high in the sky (top)
                float tUp = (y + 0.5f) / h;
                float baseFade = Mathf.Clamp01(tUp / 0.08f);
                float topFade = Mathf.Pow(Mathf.Clamp01((1f - tUp) / 0.88f), 0.72f);
                float vFade = baseFade * (0.18f + 0.82f * topFade);

                // Gently widens toward the upper sky for a volumetric cathedral-beam silhouette
                float halfW = Mathf.Lerp(w * 0.26f, w * 0.47f, Mathf.Pow(tUp, 0.85f));

                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs((x + 0.5f) - w * 0.5f);
                    float nx = dx / Mathf.Max(1f, halfW);
                    if (nx >= 1f) continue;

                    float edgeSoft = Mathf.Pow(1f - nx * nx, 1.85f);
                    float coreBeam = Mathf.Exp(-nx * nx * 10.5f);
                    float groundBloom = Mathf.Exp(-tUp * 4.5f) * Mathf.Exp(-nx * nx * 3.5f);

                    Color col = Color.Lerp(outerCrimson, midScarlet, Mathf.Clamp01(edgeSoft * 0.9f));
                    col = Color.Lerp(col, hotCore, Mathf.Clamp01(coreBeam * 0.78f + groundBloom * 0.42f));
                    col.a = Mathf.Clamp01((edgeSoft * 0.64f + coreBeam * 0.52f + groundBloom * 0.34f) * vFade);
                    tex.SetPixel(x, y, col);
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.04f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            return sp;
        }
    }
}
