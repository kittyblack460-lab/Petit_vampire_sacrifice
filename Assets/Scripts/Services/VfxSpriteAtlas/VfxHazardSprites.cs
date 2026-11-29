using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Procedural ground hazard sprites: Exorcist Holy Water zones and Solar Searchlight beams.</summary>
    internal static class VfxHazardSprites
    {
        private static Dictionary<string, Sprite> SpriteCache { get { return VfxSpriteCache.Sprites; } }
        private static Dictionary<string, Texture2D> TextureCache { get { return VfxSpriteCache.Textures; } }

        /// <summary>
        /// Consecrated Holy Water circle (unit radius 1.0 -> scale by desired world radius).
        /// active=false renders a crisp dashed telegraph warning; active=true renders the active holy water sigil.
        /// </summary>
        public static Sprite GetHolyWaterZoneSprite(bool active)
        {
            string key = active ? "holy_water_active" : "holy_water_telegraph";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            const int size = 96;
            Texture2D tex = PixelDraw.CreateBlank(size, size, FilterMode.Point);
            float cx = size * 0.5f;
            float cy = size * 0.5f;
            float rOuter = size * 0.47f;

            Color cyanOuter = PixelDraw.Hex("#38bdf8");
            Color cyanBright = PixelDraw.Hex("#bae6fd");
            Color goldAccent = PixelDraw.Hex("#fef08a");

            for (int y = 0; y < size; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > rOuter) continue;

                    float norm = d / rOuter;
                    float ang = Mathf.Atan2(dy, dx);
                    int seg = Mathf.FloorToInt(((ang + Mathf.PI) / (2f * Mathf.PI)) * 24f);

                    if (!active)
                    {
                        // Telegraph: crisp dashed cyan/gold outer ring + light inner fill
                        if (norm >= 0.89f && (seg & 1) == 0)
                            tex.SetPixel(x, y, new Color(goldAccent.r, goldAccent.g, goldAccent.b, 0.92f));
                        else if (norm >= 0.82f && norm < 0.89f)
                            tex.SetPixel(x, y, new Color(cyanOuter.r, cyanOuter.g, cyanOuter.b, 0.35f));
                        else if (norm < 0.82f)
                            tex.SetPixel(x, y, new Color(cyanOuter.r, cyanOuter.g, cyanOuter.b, 0.08f));
                    }
                    else
                    {
                        // Active: luminous holy water pool + double rune ring + center cross sigil
                        if (norm >= 0.91f)
                        {
                            tex.SetPixel(x, y, new Color(cyanBright.r, cyanBright.g, cyanBright.b, 0.95f));
                        }
                        else if (norm >= 0.84f)
                        {
                            tex.SetPixel(x, y, new Color(cyanOuter.r, cyanOuter.g, cyanOuter.b, 0.78f));
                        }
                        else if (Mathf.Abs(norm - 0.62f) < 0.032f && (seg % 3 != 0))
                        {
                            tex.SetPixel(x, y, new Color(goldAccent.r, goldAccent.g, goldAccent.b, 0.72f));
                        }
                        else
                        {
                            bool ripple = ((x / 2 + y / 2) & 1) == 0;
                            float baseA = Mathf.Lerp(0.32f, 0.14f, norm);
                            if (ripple && norm < 0.78f) baseA += 0.06f;
                            tex.SetPixel(x, y, new Color(cyanOuter.r, cyanOuter.g, cyanOuter.b, baseA));
                        }
                    }
                }
            }

            if (active)
            {
                // Consecrated cross emblem in center
                PixelDraw.FillRect(tex, 46, 30, 4, 36, new Color(cyanBright.r, cyanBright.g, cyanBright.b, 0.70f));
                PixelDraw.FillRect(tex, 32, 46, 32, 4, new Color(cyanBright.r, cyanBright.g, cyanBright.b, 0.70f));
                PixelDraw.FillRect(tex, 47, 32, 2, 32, new Color(1f, 1f, 1f, 0.80f));
                PixelDraw.FillRect(tex, 34, 47, 28, 2, new Color(1f, 1f, 1f, 0.80f));
            }

            Sprite sp = PixelDraw.ToSprite(tex, size * 0.5f, new Vector2(0.5f, 0.5f));
            TextureCache[key] = tex;
            SpriteCache[key] = sp;
            return sp;
        }

        /// <summary>
        /// Sweeping Solar Searchlight cone pointing along +X from pivot (0.0, 0.5).
        /// Unit length = 1.0 along +X, full width at x=1 is 1.0 (half-width 0.5).
        /// Scale by (reach, reach * Mathf.Tan(halfAngleRad) * 2f, 1f) to match exact cone geometry.
        /// </summary>
        public static Sprite GetSolarSpotlightBeamSprite()
        {
            const string key = "solar_spotlight_cone";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            const int w = 128;
            const int h = 128;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Bilinear);

            Color sunCore = PixelDraw.Hex("#fffbeb");
            Color sunMid = PixelDraw.Hex("#fde047");
            Color sunEdge = PixelDraw.Hex("#f59e0b");

            for (int y = 0; y < h; y++)
            {
                float ny = ((y + 0.5f) / h - 0.5f) * 2f; // -1..+1
                for (int x = 0; x < w; x++)
                {
                    float tx = (x + 0.5f) / w; // 0..1 along +X
                    float allowedHalf = Mathf.Max(0.03f, tx);
                    float radial = Mathf.Abs(ny) / allowedHalf;
                    if (radial >= 1f) continue;

                    float lengthFade = Mathf.Clamp01(tx / 0.06f) * Mathf.Pow(1f - tx, 0.55f);
                    float edgeSoft = Mathf.Pow(1f - radial * radial, 1.15f);
                    float rimHighlight = (radial > 0.84f && radial < 0.98f) ? 0.14f : 0f;

                    float alpha = Mathf.Clamp01((lengthFade * edgeSoft * 0.44f + rimHighlight * lengthFade));
                    if (alpha <= 0.004f) continue;

                    Color c = Color.Lerp(sunCore, sunMid, Mathf.Clamp01(tx * 0.65f + radial * 0.45f));
                    c = Color.Lerp(c, sunEdge, Mathf.Clamp01(radial * 0.85f));
                    c.a = alpha;
                    tex.SetPixel(x, y, c);
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, 128f, new Vector2(0f, 0.5f));
            TextureCache[key] = tex;
            SpriteCache[key] = sp;
            return sp;
        }
    }
}
