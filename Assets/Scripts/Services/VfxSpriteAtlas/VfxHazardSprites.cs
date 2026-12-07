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

        /// <summary>
        /// Crisp dashed aim telegraph line pointing along +X from left pivot (0.0, 0.5).
        /// Unit length = 1.0 along +X (64x10 @ 64 ppu, FilterMode.Point) in pure white so
        /// SpriteRenderer.color tints it cleanly to gold, cyan, or crimson when scaled by (length, thickness, 1).
        /// </summary>
        public static Sprite GetAimLineSprite()
        {
            const string key = "enemy_aim_line";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            const int w = 64;
            const int h = 10;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Point);

            for (int x = 0; x < w; x++)
            {
                bool inDash = (x % 8) < 5;
                float endFade = x < 2 ? (x + 1) * 0.45f : (x >= w - 2 ? (w - x) * 0.45f : 1f);

                if (inDash)
                {
                    // Crisp bright core (y = 4..5) + soft halo edge (y = 2..3, 6..7)
                    PixelDraw.SetPx(tex, x, 4, new Color(1f, 1f, 1f, 1f * endFade));
                    PixelDraw.SetPx(tex, x, 5, new Color(1f, 1f, 1f, 1f * endFade));
                    PixelDraw.SetPx(tex, x, 3, new Color(1f, 1f, 1f, 0.56f * endFade));
                    PixelDraw.SetPx(tex, x, 6, new Color(1f, 1f, 1f, 0.56f * endFade));
                    PixelDraw.SetPx(tex, x, 2, new Color(1f, 1f, 1f, 0.22f * endFade));
                    PixelDraw.SetPx(tex, x, 7, new Color(1f, 1f, 1f, 0.22f * endFade));
                    PixelDraw.SetPx(tex, x, 1, new Color(1f, 1f, 1f, 0.08f * endFade));
                    PixelDraw.SetPx(tex, x, 8, new Color(1f, 1f, 1f, 0.08f * endFade));
                }
                else
                {
                    // Subtle continuous guide thread between dashes so long lines remain legible
                    PixelDraw.SetPx(tex, x, 4, new Color(1f, 1f, 1f, 0.24f * endFade));
                    PixelDraw.SetPx(tex, x, 5, new Color(1f, 1f, 1f, 0.24f * endFade));
                    PixelDraw.SetPx(tex, x, 3, new Color(1f, 1f, 1f, 0.10f * endFade));
                    PixelDraw.SetPx(tex, x, 6, new Color(1f, 1f, 1f, 0.10f * endFade));
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, 64f, new Vector2(0f, 0.5f));
            TextureCache[key] = tex;
            SpriteCache[key] = sp;
            return sp;
        }

        /// <summary>
        /// Pixel-art 120-degree sector (-60..+60 deg) of 3 glowing crimson/orange claw slashes
        /// oriented along +X (64x64 @ 32 ppu, pivot (0.5, 0.5), unit world radius = 1.0).
        /// Scale by desired world radius so the slash sweeps r = 0.45..1.0 forward in +X.
        /// </summary>
        public static Sprite GetClawSlashArcSprite()
        {
            const string key = "wolf_claw_slash_arc";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            const int size = 64;
            Texture2D tex = PixelDraw.CreateBlank(size, size, FilterMode.Point);
            float cx = size * 0.5f;
            float cy = size * 0.5f;
            float maxR = size * 0.5f; // 32px -> 1.0 world unit at 32 ppu

            Color sectorTint = PixelDraw.Hex("#be123c");
            Color crimsonOuter = PixelDraw.Hex("#e11d48");
            Color fieryOrange = PixelDraw.Hex("#f97316");
            Color hotGold = PixelDraw.Hex("#fde047");
            Color whiteHot = PixelDraw.Hex("#fffbeb");

            float sectorHalfRad = 60f * Mathf.Deg2Rad;

            // Soft crimson sector wash so the 120-deg hit zone reads cleanly
            for (int y = 0; y < size; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float rNorm = dist / maxR;
                    if (rNorm < 0.36f || rNorm > 0.99f) continue;

                    float ang = Mathf.Atan2(dy, dx);
                    float absAng = Mathf.Abs(ang);
                    if (absAng > sectorHalfRad) continue;

                    float angFade = Mathf.Clamp01((sectorHalfRad - absAng) / (18f * Mathf.Deg2Rad));
                    float radFade = Mathf.Clamp01((rNorm - 0.36f) / 0.16f) * Mathf.Clamp01((0.99f - rNorm) / 0.14f);
                    float washA = angFade * radFade * 0.20f;
                    if (washA > 0.01f)
                        tex.SetPixel(x, y, PixelDraw.Alpha(sectorTint, washA));
                }
            }

            // 3 crisp glowing concentric claw arcs sweeping forward from r = 0.45..0.96
            float[] clawR = { 0.52f * maxR, 0.72f * maxR, 0.90f * maxR };
            float[] clawSpanDeg = { 54f, 60f, 57f };
            float[] clawThick = { 2.0f, 2.6f, 2.3f };
            float[] clawOffsetDeg = { -4f, 0f, 4f };

            for (int c = 0; c < 3; c++)
            {
                float targetR = clawR[c];
                float halfSpan = clawSpanDeg[c] * Mathf.Deg2Rad;
                float baseThick = clawThick[c];
                float angBias = clawOffsetDeg[c] * Mathf.Deg2Rad;

                for (int y = 0; y < size; y++)
                {
                    float dy = (y + 0.5f) - cy;
                    for (int x = 0; x < size; x++)
                    {
                        float dx = (x + 0.5f) - cx;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        float ang = Mathf.Atan2(dy, dx) - angBias;
                        float absAng = Mathf.Abs(ang);
                        if (absAng > halfSpan) continue;

                        float tipT = 1f - absAng / halfSpan;
                        float taper = Mathf.Pow(Mathf.Clamp01(tipT), 0.58f);
                        float dr = Mathf.Abs(dist - targetR);
                        float outerBand = baseThick * taper + 1.4f;
                        if (dr > outerBand) continue;

                        if (dr <= baseThick * 0.34f * taper && tipT > 0.16f)
                        {
                            PixelDraw.SetPx(tex, x, y, Color.Lerp(hotGold, whiteHot, taper));
                        }
                        else if (dr <= baseThick * 0.72f * taper)
                        {
                            PixelDraw.BlendPx(tex, x, y, Color.Lerp(fieryOrange, hotGold, taper * 0.85f));
                        }
                        else
                        {
                            float glowT = Mathf.Clamp01(1f - (dr - baseThick * 0.65f * taper) / 1.7f) * taper;
                            PixelDraw.BlendPx(tex, x, y, PixelDraw.Alpha(crimsonOuter, 0.82f * glowT));
                        }
                    }
                }
            }

            // Crisp ember spark flecks along the leading slash edge
            PixelArtShapes.DrawSparkle(tex, 57, 32, 2, whiteHot, fieryOrange);
            PixelArtShapes.DrawSparkle(tex, 52, 46, 1, whiteHot, crimsonOuter);
            PixelArtShapes.DrawSparkle(tex, 52, 18, 1, whiteHot, crimsonOuter);

            Sprite sp = PixelDraw.ToSprite(tex, 32f, new Vector2(0.5f, 0.5f));
            TextureCache[key] = tex;
            SpriteCache[key] = sp;
            return sp;
        }

        /// <summary>
        /// Small glowing runic gold-crimson ember crest/crown (32x20 @ 24 ppu, FilterMode.Point)
        /// placed above Chef Fenrir's head at Tier 1+.
        /// </summary>
        public static Sprite GetBossPowerCrestSprite()
        {
            const string key = "boss_power_crest";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            const int w = 32;
            const int h = 20;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Point);

            Color outline = PixelDraw.Hex("#180610");
            Color goldDeep = PixelDraw.Hex("#92400e");
            Color goldMid = PixelDraw.Hex("#f59e0b");
            Color goldHi = PixelDraw.Hex("#fde047");
            Color crimsonDeep = PixelDraw.Hex("#9f1239");
            Color crimsonMid = PixelDraw.Hex("#e11d48");
            Color crimsonHi = PixelDraw.Hex("#fb7185");
            Color whiteHot = PixelDraw.Hex("#fffbeb");

            // Subtle warm ember aura behind crest
            PixelDraw.AddRadialGlow(tex, 16f, 9.5f, 11.5f, PixelDraw.Alpha(crimsonMid, 0.34f), 2.0f);
            PixelDraw.AddRadialGlow(tex, 16f, 10.5f, 7.5f, PixelDraw.Alpha(goldMid, 0.30f), 1.8f);

            // Curved runic crown base band
            PixelArtShapes.FillShadedTrapezoid(tex, 4, 8f, 23f, 7, 7f, 24f, goldDeep, goldMid, goldHi);
            PixelDraw.FillRect(tex, 9, 5, 14, 1, crimsonDeep);
            PixelDraw.FillRect(tex, 10, 6, 12, 1, goldHi);

            // Left & right swept runic horn prongs
            PixelArtShapes.FillTriangle(tex, 7f, 7f, 11f, 7f, 5f, 14f, goldMid);
            PixelArtShapes.FillTriangle(tex, 8f, 7f, 10f, 7f, 6f, 13f, goldHi);
            PixelDraw.SetPx(tex, 6, 13, whiteHot);
            PixelDraw.DrawLine(tex, 8, 7, 7, 11, crimsonMid, 1);

            PixelArtShapes.FillTriangle(tex, 20f, 7f, 24f, 7f, 26f, 14f, goldMid);
            PixelArtShapes.FillTriangle(tex, 21f, 7f, 23f, 7f, 25f, 13f, goldHi);
            PixelDraw.SetPx(tex, 25, 13, whiteHot);
            PixelDraw.DrawLine(tex, 23, 7, 24, 11, crimsonMid, 1);

            // Secondary inner crown spikes
            PixelArtShapes.FillTriangle(tex, 11f, 7f, 13.5f, 7f, 11.5f, 12.5f, goldMid);
            PixelDraw.SetPx(tex, 11, 12, goldHi);
            PixelArtShapes.FillTriangle(tex, 17.5f, 7f, 20f, 7f, 19.5f, 12.5f, goldMid);
            PixelDraw.SetPx(tex, 20, 12, goldHi);

            // Tall central ember-rune spire
            PixelArtShapes.FillTriangle(tex, 13.5f, 7f, 17.5f, 7f, 15.5f, 16.5f, goldMid);
            PixelArtShapes.FillTriangle(tex, 14.5f, 8f, 16.5f, 8f, 15.5f, 15.5f, goldHi);
            PixelDraw.DrawLine(tex, 15, 9, 15, 13, crimsonHi, 1);
            PixelDraw.DrawLine(tex, 16, 9, 16, 13, crimsonMid, 1);
            PixelDraw.SetPx(tex, 15, 15, whiteHot);
            PixelDraw.SetPx(tex, 16, 15, goldHi);

            // Central glowing crimson ember jewel
            PixelDraw.FillRect(tex, 14, 5, 4, 4, crimsonDeep);
            PixelDraw.FillRect(tex, 15, 6, 2, 2, crimsonHi);
            PixelDraw.SetPx(tex, 15, 7, whiteHot);

            PixelDraw.AddPixelOutline(tex, outline, 0);

            // Post-outline ember sparkles hovering above the spires
            PixelArtShapes.DrawSparkle(tex, 16, 17, 2, whiteHot, goldHi);
            PixelDraw.BlendPx(tex, 5, 16, PixelDraw.Alpha(crimsonHi, 0.85f));
            PixelDraw.BlendPx(tex, 26, 16, PixelDraw.Alpha(crimsonHi, 0.85f));
            PixelDraw.BlendPx(tex, 11, 15, PixelDraw.Alpha(goldHi, 0.78f));
            PixelDraw.BlendPx(tex, 20, 15, PixelDraw.Alpha(goldHi, 0.78f));

            Sprite sp = PixelDraw.ToSprite(tex, 24f, new Vector2(0.5f, 0.5f));
            TextureCache[key] = tex;
            SpriteCache[key] = sp;
            return sp;
        }
    }
}
