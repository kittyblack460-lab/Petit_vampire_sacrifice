using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural directional enemy light cones and HDR-ready contrasted halos.
    /// </summary>
    internal static class VfxMoonlightSprites
    {
        private static Dictionary<string, Sprite> SpriteCache { get { return VfxSpriteCache.Sprites; } }
        private static Dictionary<string, Texture2D> TextureCache { get { return VfxSpriteCache.Textures; } }

        // =====================================================================
        // 1. ENEMY DIRECTIONAL LIGHT CONE (96x64, Bilinear, ppu 18)
        //    Pivot (0.06, 0.50) pointing toward +X
        // =====================================================================
        public static Sprite GetEnemyLightConeSprite()
        {
            const string cacheKey = "moonlight_enemy_cone";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            const int w = 96;
            const int h = 64;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Bilinear);

            float ox = w * 0.06f;
            float oy = h * 0.50f;
            float maxLen = w - ox - 2f;
            float maxAngle = 0.36f; // ~20.6 degrees half-angle, fits cleanly inside 64px height

            for (int y = 0; y < h; y++)
            {
                float dy = (y + 0.5f) - oy;
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f) - ox;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist >= maxLen) continue;

                    // Crisp small radial lantern source at the apex
                    float bulb = Mathf.Clamp01(1f - dist / 6.2f);
                    bulb = bulb * bulb * 0.92f;

                    float cone = 0f;
                    if (dx > -2.5f)
                    {
                        float forwardDist = Mathf.Max(0f, dx);
                        float nd = dist / maxLen;
                        // Smooth cone half-width starting slightly rounded at origin
                        float halfSpan = 2.6f + forwardDist * Mathf.Tan(maxAngle);
                        float lateral = Mathf.Abs(dy) / halfSpan;

                        if (lateral < 1f)
                        {
                            float angFade = Mathf.Pow(1f - lateral * lateral, 1.65f);
                            float distFade = Mathf.Pow(1f - nd, 1.45f);
                            float entryFade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((dx + 2.5f) / 5.5f));
                            float axisBoost = 0.78f + 0.22f * Mathf.Exp(-lateral * lateral * 3.8f);
                            cone = angFade * distFade * entryFade * axisBoost * 0.78f;
                        }
                    }

                    float alpha = Mathf.Clamp01(Mathf.Max(bulb, cone));
                    if (alpha <= 0.004f) continue;

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, 18f, new Vector2(0.06f, 0.50f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            return sp;
        }

        // =====================================================================
        // 4. CONTRASTED HALO FOR HDR/OLED (size x size, Bilinear, ppu 24)
        // =====================================================================
        public static Sprite GetContrastedHaloSprite(string key, Color color, int size = 64)
        {
            size = Mathf.Clamp(size, 16, 256);
            string cacheKey = $"moonlight_contrasted_halo_{key}_{ColorUtility.ToHtmlStringRGBA(color)}_{size}";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(size, size, FilterMode.Bilinear);
            float cx = size * 0.5f;
            float cy = size * 0.5f;
            float radius = size * 0.48f;

            Color brightRim = Color.Lerp(color, Color.white, 0.58f);
            Color warmCore = Color.Lerp(color, new Color(1f, 0.97f, 0.92f, color.a), 0.36f);

            for (int y = 0; y < size; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / radius;
                    if (d >= 1f) continue;

                    // Soft radial interior core that recedes slightly before the crisp outer ring
                    float coreFalloff = d < 0.74f ? Mathf.Pow(1f - d / 0.74f, 1.55f) * 0.62f : 0f;

                    // Crisp contrasted outer ring around d = 0.82 with clean outer cutoff
                    float ringDelta = (d - 0.82f) / 0.075f;
                    float outerRing = Mathf.Exp(-ringDelta * ringDelta);
                    float edgeGuard = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01((d - 0.91f) / 0.09f));
                    outerRing *= edgeGuard;

                    // Subtle secondary inner glow sheen bridging core and ring
                    float bridge = Mathf.Pow(1f - d, 2.2f) * 0.22f;

                    float intensity = Mathf.Clamp01(Mathf.Max(outerRing * 0.96f, coreFalloff + bridge));
                    if (intensity <= 0.004f) continue;

                    Color c = Color.Lerp(color, warmCore, Mathf.Clamp01(coreFalloff * 1.25f));
                    c = Color.Lerp(c, brightRim, Mathf.Clamp01(outerRing * 0.85f));
                    c.a = Mathf.Clamp01(color.a * intensity);
                    tex.SetPixel(x, y, c);
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, 24f, new Vector2(0.5f, 0.5f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            return sp;
        }
    }
}
