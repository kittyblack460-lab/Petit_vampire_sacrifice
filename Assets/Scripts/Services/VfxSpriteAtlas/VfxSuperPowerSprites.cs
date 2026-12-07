using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural VFX sprites dedicated to the 3 active super-powers:
    /// Ethereal Invisibility (lunar mist wisps, gothic confusion mark),
    /// Chrono Slow-Mo (horological gold diamond sparks),
    /// Glacial Freeze (hexagonal frost flakes, faceted angular ice shards).
    /// </summary>
    internal static class VfxSuperPowerSprites
    {
        private static Dictionary<string, Sprite> SpriteCache { get { return VfxSpriteCache.Sprites; } }
        private static Dictionary<string, Texture2D> TextureCache { get { return VfxSpriteCache.Textures; } }

        /// <summary>
        /// 2 organic curved lunar mist wisp variants (0..1, 16x16, Bilinear).
        /// Neutral luminous pearl-silver palette so SpriteRenderer.color tints cleanly.
        /// </summary>
        public static Sprite GetEtherWispSprite(int variant)
        {
            int v = ((variant % 2) + 2) % 2;
            string cacheKey = $"sp_ether_wisp_{v}";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            const int size = 16;
            Texture2D tex = PixelDraw.CreateBlank(size, size, FilterMode.Bilinear);
            Color coreCol = new Color(1.00f, 1.00f, 1.00f, 1f);
            Color midCol = new Color(0.90f, 0.96f, 0.98f, 1f);
            Color edgeCol = new Color(0.76f, 0.90f, 0.96f, 1f);

            float dirSign = v == 0 ? 1f : -1f;
            const int samples = 24;

            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f) / size;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size;

                    // Compute smooth distance to a tapered sinuous lunar mist ribbon
                    float bestStrength = 0f;
                    float bestRidge = 0f;

                    for (int s = 0; s <= samples; s++)
                    {
                        float u = s / (float)samples;
                        float cx;
                        float cy;
                        float radius;

                        if (v == 0)
                        {
                            // Ascending S-curved silk wisp with curled upper tip
                            cy = Mathf.Lerp(0.14f, 0.88f, u);
                            cx = 0.50f + dirSign * (Mathf.Sin(u * Mathf.PI * 1.65f - 0.35f) * 0.22f - u * 0.06f);
                            radius = Mathf.Lerp(0.10f, 0.24f, Mathf.Sin(u * Mathf.PI)) * (1.05f - 0.32f * u);
                        }
                        else
                        {
                            // Sweeping lunar crescent curl with tapering tail
                            float ang = Mathf.Lerp(-0.75f, 2.35f, u);
                            cx = 0.52f + Mathf.Cos(ang) * (0.28f - 0.07f * u) * dirSign;
                            cy = 0.48f + Mathf.Sin(ang) * (0.28f + 0.06f * u);
                            radius = Mathf.Lerp(0.08f, 0.22f, Mathf.Sin(u * Mathf.PI));
                        }

                        float dx = nx - cx;
                        float dy = ny - cy;
                        float d = Mathf.Sqrt(dx * dx + dy * dy) / Mathf.Max(0.04f, radius);
                        if (d < 1f)
                        {
                            float falloff = 1f - d;
                            float body = falloff * falloff;
                            float ridge = Mathf.Pow(falloff, 3.2f);
                            if (body > bestStrength) bestStrength = body;
                            if (ridge > bestRidge) bestRidge = ridge;
                        }
                    }

                    if (bestStrength <= 0.005f) continue;

                    // Guarantee clean zero at texture edges
                    float edgeMask = Mathf.Sin(nx * Mathf.PI) * Mathf.Sin(ny * Mathf.PI);
                    edgeMask = Mathf.Pow(Mathf.Clamp01(edgeMask), 0.35f);

                    float alpha = Mathf.Clamp01(bestStrength * edgeMask * 0.94f);
                    Color col = Color.Lerp(edgeCol, midCol, Mathf.Clamp01(bestStrength * 1.15f));
                    col = Color.Lerp(col, coreCol, Mathf.Clamp01(bestRidge * 1.35f));
                    col.a = alpha;
                    tex.SetPixel(x, y, col);
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            return sp;
        }

        /// <summary>
        /// 2 true hexagonal 6-branch frost snowflake variants (0..1, 14x14, Point)
        /// in diamond-white and very pale boreal cyan.
        /// </summary>
        public static Sprite GetFrostFlakeSprite(int variant)
        {
            int v = ((variant % 2) + 2) % 2;
            string cacheKey = $"sp_frost_flake_{v}";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            const int size = 14;
            Texture2D tex = PixelDraw.CreateBlank(size, size, FilterMode.Point);
            Color core = Color.white;
            Color diamond = PixelDraw.Hex("#f0f9ff");
            Color paleCyan = PixelDraw.Hex("#cffafe");
            Color iceCyan = PixelDraw.Hex("#7dd3fc");
            Color glow = PixelDraw.Alpha(PixelDraw.Hex("#bae6fd"), 0.28f);

            const int c = 7;
            PixelDraw.AddRadialGlow(tex, c + 0.5f, c + 0.5f, 5.4f, glow, 2.2f);

            if (v == 0)
            {
                // Ornate 6-branch stellar snowflake with crystalline barbs
                // Vertical axis (90 & 270 deg)
                for (int d = 1; d <= 6; d++)
                {
                    Color col = d <= 2 ? diamond : (d <= 4 ? paleCyan : iceCyan);
                    PixelDraw.SetPx(tex, c, c + d, col);
                    PixelDraw.SetPx(tex, c, c - d, col);
                }
                // Barbs on vertical arms
                PixelDraw.SetPx(tex, c - 1, c + 4, paleCyan);
                PixelDraw.SetPx(tex, c + 1, c + 4, paleCyan);
                PixelDraw.SetPx(tex, c - 1, c - 4, paleCyan);
                PixelDraw.SetPx(tex, c + 1, c - 4, paleCyan);
                PixelDraw.SetPx(tex, c, c + 6, diamond);
                PixelDraw.SetPx(tex, c, c - 6, diamond);

                // Four 60-degree diagonal arms (30, 150, 210, 330 deg)
                int[] ax = { 1, 2, 3, 4, 5 };
                int[] ay = { 1, 1, 2, 2, 3 };
                for (int i = 0; i < ax.Length; i++)
                {
                    Color col = i <= 1 ? diamond : (i <= 3 ? paleCyan : iceCyan);
                    int ox = ax[i];
                    int oy = ay[i];
                    PixelDraw.SetPx(tex, c + ox, c + oy, col);
                    PixelDraw.SetPx(tex, c - ox, c + oy, col);
                    PixelDraw.SetPx(tex, c + ox, c - oy, col);
                    PixelDraw.SetPx(tex, c - ox, c - oy, col);
                }

                // Crisp barbs on 60-degree arms
                PixelDraw.SetPx(tex, c + 3, c + 3, paleCyan);
                PixelDraw.SetPx(tex, c - 3, c + 3, paleCyan);
                PixelDraw.SetPx(tex, c + 3, c - 3, paleCyan);
                PixelDraw.SetPx(tex, c - 3, c - 3, paleCyan);
                PixelDraw.SetPx(tex, c + 4, c + 1, iceCyan);
                PixelDraw.SetPx(tex, c - 4, c + 1, iceCyan);
                PixelDraw.SetPx(tex, c + 4, c - 1, iceCyan);
                PixelDraw.SetPx(tex, c - 4, c - 1, iceCyan);

                // Glowing diamond center
                PixelDraw.SetPx(tex, c, c, core);
                PixelDraw.SetPx(tex, c - 1, c, diamond);
                PixelDraw.SetPx(tex, c + 1, c, diamond);
                PixelDraw.SetPx(tex, c, c - 1, core);
                PixelDraw.SetPx(tex, c, c + 1, core);
            }
            else
            {
                // Faceted hexagonal crystal star with luminous inner ring
                for (int d = 1; d <= 5; d++)
                {
                    Color col = d <= 2 ? core : (d <= 4 ? paleCyan : diamond);
                    PixelDraw.SetPx(tex, c, c + d, col);
                    PixelDraw.SetPx(tex, c, c - d, col);
                }

                int[] ax = { 1, 2, 3, 4, 5 };
                int[] ay = { 0, 1, 2, 2, 3 };
                for (int i = 0; i < ax.Length; i++)
                {
                    Color col = i <= 1 ? diamond : (i <= 3 ? paleCyan : diamond);
                    int ox = ax[i];
                    int oy = ay[i];
                    PixelDraw.SetPx(tex, c + ox, c + oy, col);
                    PixelDraw.SetPx(tex, c - ox, c + oy, col);
                    PixelDraw.SetPx(tex, c + ox, c - oy, col);
                    PixelDraw.SetPx(tex, c - ox, c - oy, col);
                }

                // Inner hexagonal crystalline ring
                PixelDraw.SetPx(tex, c - 2, c, paleCyan);
                PixelDraw.SetPx(tex, c + 2, c, paleCyan);
                PixelDraw.SetPx(tex, c - 1, c + 2, iceCyan);
                PixelDraw.SetPx(tex, c + 1, c + 2, iceCyan);
                PixelDraw.SetPx(tex, c - 1, c - 2, iceCyan);
                PixelDraw.SetPx(tex, c + 1, c - 2, iceCyan);
                PixelDraw.SetPx(tex, c - 2, c + 1, diamond);
                PixelDraw.SetPx(tex, c + 2, c + 1, diamond);
                PixelDraw.SetPx(tex, c - 2, c - 1, diamond);
                PixelDraw.SetPx(tex, c + 2, c - 1, diamond);

                // Jewel core
                PixelDraw.SetPx(tex, c, c, core);
                PixelDraw.SetPx(tex, c, c + 1, core);
                PixelDraw.SetPx(tex, c, c - 1, core);
                PixelDraw.SetPx(tex, c - 1, c, core);
                PixelDraw.SetPx(tex, c + 1, c, core);
            }

            Sprite sp = PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            return sp;
        }

        /// <summary>
        /// 3 faceted angular ice shard variants (0..2, 12x12, Point):
        /// 0: sharp triangular spike, 1: beveled crystal diamond, 2: pointed jagged ice splinter.
        /// </summary>
        public static Sprite GetIceShardSprite(int variant)
        {
            int v = ((variant % 3) + 3) % 3;
            string cacheKey = $"sp_ice_shard_{v}";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(12, 12, FilterMode.Point);
            Color spec = Color.white;
            Color bright = PixelDraw.Hex("#f0f9ff");
            Color mid = PixelDraw.Hex("#bae6fd");
            Color facet = PixelDraw.Hex("#38bdf8");
            Color deep = PixelDraw.Hex("#0284c7");

            if (v == 0)
            {
                // Sharp triangular glacier spike pointing upper-right
                PixelDraw.DrawLine(tex, 2, 2, 10, 9, deep);
                PixelDraw.DrawLine(tex, 2, 3, 9, 9, facet);
                PixelDraw.DrawLine(tex, 3, 4, 9, 8, facet);
                PixelDraw.DrawLine(tex, 2, 4, 8, 8, mid);
                PixelDraw.DrawLine(tex, 3, 5, 8, 8, mid);
                PixelDraw.DrawLine(tex, 3, 6, 7, 8, bright);
                PixelDraw.DrawLine(tex, 2, 5, 6, 7, bright);
                PixelDraw.SetPx(tex, 2, 3, deep);
                PixelDraw.SetPx(tex, 2, 4, mid);
                PixelDraw.SetPx(tex, 2, 5, bright);
                PixelDraw.SetPx(tex, 3, 6, spec);
                PixelDraw.SetPx(tex, 4, 7, spec);
                PixelDraw.SetPx(tex, 5, 7, spec);
                PixelDraw.SetPx(tex, 10, 9, bright);
                PixelDraw.SetPx(tex, 9, 9, spec);
            }
            else if (v == 1)
            {
                // Faceted diamond / rhombus crystal shard
                // Top-left bright facet, bottom-right deeper facet
                for (int y = 1; y <= 10; y++)
                {
                    int distY = Mathf.Abs(y - 5);
                    int halfW = Mathf.Max(0, 4 - distY);
                    if (y == 10) halfW = 0;
                    for (int x = 6 - halfW; x <= 6 + halfW; x++)
                    {
                        bool isEdge = (x == 6 - halfW || x == 6 + halfW || y == 1 || y == 10);
                        Color col;
                        if (isEdge) col = x <= 6 ? bright : deep;
                        else if (x < 6 && y >= 5) col = spec;
                        else if (x <= 6) col = mid;
                        else if (y >= 5) col = bright;
                        else col = facet;
                        PixelDraw.SetPx(tex, x, y, col);
                    }
                }
                PixelDraw.SetPx(tex, 5, 7, spec);
                PixelDraw.SetPx(tex, 6, 8, spec);
                PixelDraw.SetPx(tex, 6, 10, spec);
                PixelDraw.SetPx(tex, 6, 1, deep);
            }
            else
            {
                // Slender pointed splinter chip
                PixelDraw.DrawLine(tex, 1, 5, 10, 7, deep);
                PixelDraw.DrawLine(tex, 2, 6, 10, 7, facet);
                PixelDraw.DrawLine(tex, 2, 6, 9, 6, mid);
                PixelDraw.DrawLine(tex, 3, 7, 8, 7, bright);
                PixelDraw.SetPx(tex, 3, 5, deep);
                PixelDraw.SetPx(tex, 4, 5, deep);
                PixelDraw.SetPx(tex, 5, 5, facet);
                PixelDraw.SetPx(tex, 6, 5, facet);
                PixelDraw.SetPx(tex, 4, 7, spec);
                PixelDraw.SetPx(tex, 5, 7, spec);
                PixelDraw.SetPx(tex, 6, 7, bright);
                PixelDraw.SetPx(tex, 10, 7, spec);
                PixelDraw.SetPx(tex, 1, 5, mid);
            }

            Sprite sp = PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            return sp;
        }

        /// <summary>
        /// Golden 4-pointed horological diamond star spark (12x12, Point).
        /// </summary>
        public static Sprite GetChronoSparkSprite()
        {
            const string cacheKey = "sp_chrono_spark";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            const int size = 12;
            Texture2D tex = PixelDraw.CreateBlank(size, size, FilterMode.Point);
            Color whiteHot = PixelDraw.Hex("#fffbeb");
            Color paleGold = PixelDraw.Hex("#fde68a");
            Color gold = PixelDraw.Hex("#fbbf24");
            Color bronze = PixelDraw.Hex("#d97706");
            Color glow = PixelDraw.Alpha(gold, 0.34f);

            const int c = 6;
            PixelDraw.AddRadialGlow(tex, c + 0.5f, c + 0.5f, 4.6f, glow, 2.2f);

            // Elongated 4 cardinal horological points
            for (int d = 1; d <= 5; d++)
            {
                Color col = d == 1 ? whiteHot : (d <= 3 ? paleGold : (d == 4 ? gold : bronze));
                PixelDraw.SetPx(tex, c, c + d, col);
                PixelDraw.SetPx(tex, c, c - d, col);
                PixelDraw.SetPx(tex, c + d, c, col);
                PixelDraw.SetPx(tex, c - d, c, col);
            }

            // Faceted golden diamond core
            PixelDraw.SetPx(tex, c - 1, c - 1, gold);
            PixelDraw.SetPx(tex, c + 1, c - 1, gold);
            PixelDraw.SetPx(tex, c - 1, c + 1, paleGold);
            PixelDraw.SetPx(tex, c + 1, c + 1, paleGold);

            // Delicate diagonal clock-glint accents
            Color glint = PixelDraw.Alpha(paleGold, 0.68f);
            PixelDraw.SetPx(tex, c - 2, c - 2, glint);
            PixelDraw.SetPx(tex, c + 2, c - 2, glint);
            PixelDraw.SetPx(tex, c - 2, c + 2, glint);
            PixelDraw.SetPx(tex, c + 2, c + 2, glint);

            // Brilliant center jewel
            PixelDraw.SetPx(tex, c, c, Color.white);

            Sprite sp = PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            return sp;
        }

        /// <summary>
        /// Stylized gothic silver/opal question mark "?" with fine dark outline (16x18, Point),
        /// highly readable above confused enemies.
        /// </summary>
        public static Sprite GetConfusionMarkSprite()
        {
            const string cacheKey = "sp_confusion_mark";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(16, 18, FilterMode.Point);
            Color hi = PixelDraw.Hex("#f8fafc");
            Color silver = PixelDraw.Hex("#e2e8f0");
            Color opal = PixelDraw.Hex("#cbd5e1");
            Color mintShade = PixelDraw.Hex("#99f6e4");
            Color outline = PixelDraw.Hex("#0f172a");

            // Upper gothic crown arch (y = 14..15)
            PixelDraw.SetPx(tex, 6, 15, hi);
            PixelDraw.SetPx(tex, 7, 15, Color.white);
            PixelDraw.SetPx(tex, 8, 15, hi);
            PixelDraw.SetPx(tex, 9, 15, silver);

            PixelDraw.SetPx(tex, 5, 14, hi);
            PixelDraw.SetPx(tex, 6, 14, Color.white);
            PixelDraw.SetPx(tex, 7, 14, silver);
            PixelDraw.SetPx(tex, 8, 14, silver);
            PixelDraw.SetPx(tex, 9, 14, hi);
            PixelDraw.SetPx(tex, 10, 14, opal);

            // Left gothic hook finial (y = 12..13)
            PixelDraw.SetPx(tex, 4, 13, hi);
            PixelDraw.SetPx(tex, 5, 13, silver);
            PixelDraw.SetPx(tex, 6, 13, opal);
            PixelDraw.SetPx(tex, 4, 12, silver);
            PixelDraw.SetPx(tex, 5, 12, mintShade);

            // Right sweeping curve down into stem (y = 9..13)
            PixelDraw.SetPx(tex, 9, 13, silver);
            PixelDraw.SetPx(tex, 10, 13, hi);
            PixelDraw.SetPx(tex, 11, 13, opal);

            PixelDraw.SetPx(tex, 10, 12, hi);
            PixelDraw.SetPx(tex, 11, 12, opal);

            PixelDraw.SetPx(tex, 9, 11, hi);
            PixelDraw.SetPx(tex, 10, 11, silver);
            PixelDraw.SetPx(tex, 11, 11, mintShade);

            PixelDraw.SetPx(tex, 8, 10, hi);
            PixelDraw.SetPx(tex, 9, 10, silver);
            PixelDraw.SetPx(tex, 10, 10, mintShade);

            PixelDraw.SetPx(tex, 7, 9, hi);
            PixelDraw.SetPx(tex, 8, 9, silver);
            PixelDraw.SetPx(tex, 9, 9, opal);

            // Sleek stem (y = 7..8)
            PixelDraw.SetPx(tex, 7, 8, hi);
            PixelDraw.SetPx(tex, 8, 8, opal);
            PixelDraw.SetPx(tex, 7, 7, silver);
            PixelDraw.SetPx(tex, 8, 7, mintShade);

            // Bottom gothic gem dot (y = 2..3, cleanly separated from stem)
            PixelDraw.SetPx(tex, 7, 3, Color.white);
            PixelDraw.SetPx(tex, 8, 3, silver);
            PixelDraw.SetPx(tex, 7, 2, silver);
            PixelDraw.SetPx(tex, 8, 2, mintShade);

            // Crisp 1px dark midnight outline for maximum readability over any background
            PixelDraw.AddPixelOutline(tex, outline, 0);

            Sprite sp = PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            return sp;
        }
    }
}
