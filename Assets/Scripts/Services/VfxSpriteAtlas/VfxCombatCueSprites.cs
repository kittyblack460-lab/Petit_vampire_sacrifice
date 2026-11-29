using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Claw slash and silver glint combat cue sprites.
    /// </summary>
    internal static class VfxCombatCueSprites
    {
        private static Dictionary<string, Sprite> SpriteCache { get { return VfxSpriteCache.Sprites; } }
        private static Dictionary<string, Texture2D> TextureCache { get { return VfxSpriteCache.Textures; } }

        /// <summary>
        /// Dramatic triple curved claw slash arc (32x32), glowing crimson/amber with white-hot inner edges.
        /// Oriented facing right (+X) so rotating by atan2(dir.y, dir.x) aligns cleanly with lunge direction.
        /// </summary>
        public static Sprite GetClawSlashSprite()
        {
            const string cacheKey = "claw_slash_arc";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            const int size = 32;
            Texture2D tex = PixelDraw.CreateBlank(size, size, FilterMode.Point);

            Color glowCrimson = PixelDraw.Alpha(PixelDraw.Hex("#e11d48"), 0.55f);
            Color midAmber = PixelDraw.Hex("#f97316");
            Color hotGold = PixelDraw.Hex("#fde047");
            Color whiteHot = PixelDraw.Hex("#fffbeb");

            // 3 concentric crescent arcs shifted slightly to look like parallel werewolf claws sweeping right
            float[] radii = { 13.0f, 10.0f, 7.2f };
            float[] xOffsets = { 6.5f, 8.2f, 9.6f };
            float[] thicks = { 2.0f, 2.3f, 1.8f };
            float[] angSpans = { 1.18f, 1.28f, 1.08f };

            for (int c = 0; c < 3; c++)
            {
                float cx = xOffsets[c];
                float cy = 16f + (c - 1) * 1.1f;
                float r = radii[c];
                float halfSpan = angSpans[c];
                float baseThick = thicks[c];

                for (int y = 0; y < size; y++)
                {
                    float dy = (y + 0.5f) - cy;
                    for (int x = 0; x < size; x++)
                    {
                        float dx = (x + 0.5f) - cx;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        float ang = Mathf.Atan2(dy, dx);
                        if (Mathf.Abs(ang) > halfSpan) continue;

                        // Taper thickness smoothly to razor tips at both ends
                        float tipT = 1f - Mathf.Abs(ang) / halfSpan;
                        float taper = Mathf.Pow(Mathf.Clamp01(tipT), 0.65f);
                        float dr = Mathf.Abs(dist - r);
                        float outerBand = baseThick * taper + 1.1f;
                        if (dr > outerBand) continue;

                        if (dr <= baseThick * 0.36f * taper && tipT > 0.18f)
                        {
                            PixelDraw.SetPx(tex, x, y, whiteHot);
                        }
                        else if (dr <= baseThick * 0.72f * taper)
                        {
                            PixelDraw.BlendPx(tex, x, y, Color.Lerp(midAmber, hotGold, taper));
                        }
                        else
                        {
                            float gAlpha = Mathf.Clamp01(1f - (dr - baseThick * 0.65f * taper) / 1.45f) * taper;
                            PixelDraw.BlendPx(tex, x, y, PixelDraw.Alpha(glowCrimson, glowCrimson.a * gAlpha));
                        }
                    }
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            return sp;
        }

        /// <summary>
        /// Sharp cross-star silver-cyan glint (24x24) for vampire hunter crossbow/sightline cues.
        /// </summary>
        public static Sprite GetSilverGlintSprite()
        {
            const string cacheKey = "silver_glint";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            const int size = 24;
            Texture2D tex = PixelDraw.CreateBlank(size, size, FilterMode.Point);
            float c = size * 0.5f;

            Color cyanGlow = PixelDraw.Hex("#38bdf8");
            Color silverIce = PixelDraw.Hex("#bae6fd");
            Color whiteCore = Color.white;

            // Subtle icy halo at center
            PixelDraw.AddRadialGlow(tex, c, c, 7.5f, PixelDraw.Alpha(cyanGlow, 0.55f), 2.1f);

            // Sharp elongated cardinal beams
            for (int y = 0; y < size; y++)
            {
                float dy = Mathf.Abs((y + 0.5f) - c);
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs((x + 0.5f) - c);

                    // Horizontal spike
                    if (dx < 11.5f)
                    {
                        float t = 1f - dx / 11.5f;
                        float halfW = 0.45f + t * t * 1.75f;
                        if (dy <= halfW)
                        {
                            Color col = dy <= halfW * 0.45f && t > 0.25f ? whiteCore : Color.Lerp(cyanGlow, silverIce, t);
                            PixelDraw.BlendPx(tex, x, y, PixelDraw.Alpha(col, Mathf.Clamp01(t * 1.25f)));
                        }
                    }

                    // Vertical spike
                    if (dy < 11.5f)
                    {
                        float t = 1f - dy / 11.5f;
                        float halfW = 0.45f + t * t * 1.75f;
                        if (dx <= halfW)
                        {
                            Color col = dx <= halfW * 0.45f && t > 0.25f ? whiteCore : Color.Lerp(cyanGlow, silverIce, t);
                            PixelDraw.BlendPx(tex, x, y, PixelDraw.Alpha(col, Mathf.Clamp01(t * 1.25f)));
                        }
                    }

                    // Shorter 45-degree diagonal glints
                    float diagDist = (dx + dy) * 0.7071f;
                    float diagOff = Mathf.Abs(dx - dy) * 0.7071f;
                    if (diagDist < 6.8f && diagOff <= 0.75f)
                    {
                        float dt = 1f - diagDist / 6.8f;
                        Color dcol = Color.Lerp(cyanGlow, whiteCore, dt * 0.75f);
                        PixelDraw.BlendPx(tex, x, y, PixelDraw.Alpha(dcol, dt * 0.85f));
                    }
                }
            }

            // Crisp bright diamond center
            PixelDraw.FillCircle(tex, c, c, 2.1f, whiteCore, false);

            Sprite sp = PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            return sp;
        }

        /// <summary>
        /// High-contrast directional danger chevron (32x32, Point) pointing +X.
        /// Communicates imminent enemy lunge / shot trajectory without text.
        /// </summary>
        public static Sprite GetLungeChevronSprite()
        {
            const string cacheKey = "lunge_chevron_cue";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            const int size = 32;
            Texture2D tex = PixelDraw.CreateBlank(size, size, FilterMode.Point);
            Color glow = PixelDraw.Alpha(PixelDraw.Hex("#e11d48"), 0.48f);
            Color crimson = PixelDraw.Hex("#f43f5e");
            Color gold = PixelDraw.Hex("#fde047");
            Color hot = PixelDraw.Hex("#fffbeb");

            PixelDraw.AddRadialGlow(tex, 17f, 16f, 12.5f, glow, 1.9f);

            // Leading bold chevron pointing +X (tip at x=28, y=16)
            PixelDraw.DrawLine(tex, 14, 6, 27, 16, crimson, 3);
            PixelDraw.DrawLine(tex, 14, 26, 27, 16, crimson, 3);
            PixelDraw.DrawLine(tex, 16, 8, 26, 16, gold, 1);
            PixelDraw.DrawLine(tex, 16, 24, 26, 16, gold, 1);
            PixelDraw.SetPx(tex, 27, 16, hot);
            PixelDraw.SetPx(tex, 26, 16, hot);

            // Trailing echo chevron (tip at x=19, y=16)
            PixelDraw.DrawLine(tex, 7, 9, 17, 16, PixelDraw.Alpha(crimson, 0.85f), 2, true);
            PixelDraw.DrawLine(tex, 7, 23, 17, 16, PixelDraw.Alpha(crimson, 0.85f), 2, true);
            PixelDraw.SetPx(tex, 17, 16, gold);

            Sprite sp = PixelDraw.ToSprite(tex, 24f, new Vector2(0.5f, 0.5f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            return sp;
        }

        /// <summary>
        /// Crisp procedural vampire fang chomp sprite (28x24, Point) with crimson glint.
        /// </summary>
        public static Sprite GetFangBiteProceduralSprite()
        {
            const string cacheKey = "fang_bite_procedural";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(28, 24, FilterMode.Point);
            Color outline = PixelDraw.Hex("#2a0414");
            Color ivory = PixelDraw.Hex("#fff7ed");
            Color shade = PixelDraw.Hex("#cbd5e1");
            Color crimson = PixelDraw.Hex("#e11d48");
            Color hot = PixelDraw.Hex("#fb7185");

            PixelDraw.AddRadialGlow(tex, 14f, 12f, 11.5f, PixelDraw.Alpha(crimson, 0.45f), 1.8f);

            // Upper left & right vampire fangs pointing down
            int[] upperX = { 7, 18 };
            for (int f = 0; f < 2; f++)
            {
                int bx = upperX[f];
                PixelDraw.FillRect(tex, bx, 17, 4, 4, ivory);
                PixelDraw.FillRect(tex, bx + 1, 13, 2, 4, ivory);
                PixelDraw.SetPx(tex, bx + 2, 16, shade);
                PixelDraw.SetPx(tex, bx + 2, 14, shade);
                PixelDraw.SetPx(tex, bx + 1, 12, crimson);
                PixelDraw.SetPx(tex, bx + 2, 12, hot);
                PixelDraw.SetPx(tex, bx + 1, 11, crimson);
            }

            // Smaller central upper incisors
            PixelDraw.FillRect(tex, 12, 18, 2, 3, ivory);
            PixelDraw.FillRect(tex, 15, 18, 2, 3, ivory);

            // Lower left & right fangs pointing up
            int[] lowerX = { 8, 17 };
            for (int f = 0; f < 2; f++)
            {
                int bx = lowerX[f];
                PixelDraw.FillRect(tex, bx, 3, 3, 3, ivory);
                PixelDraw.FillRect(tex, bx + 1, 6, 2, 2, shade);
                PixelDraw.SetPx(tex, bx + 1, 8, crimson);
            }

            PixelDraw.AddPixelOutline(tex, outline, 0);

            Sprite sp = PixelDraw.ToSprite(tex, 24f, new Vector2(0.5f, 0.5f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            return sp;
        }
    }
}
