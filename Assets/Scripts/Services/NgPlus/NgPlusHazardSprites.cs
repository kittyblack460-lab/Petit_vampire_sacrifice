using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural pixel-art sprites for Post-Game / New Game+ hazards, projectiles, and Varehim's Altar Seal.
    /// Zero external assets, zero emoji, cached in VfxSpriteCache.
    /// </summary>
    internal static class NgPlusHazardSprites
    {
        private static Dictionary<string, Sprite> SpriteCache { get { return VfxSpriteCache.Sprites; } }
        private static Dictionary<string, Texture2D> TextureCache { get { return VfxSpriteCache.Textures; } }

        /// <summary>Bright consecrated holy water jet bolt pointing along +X.</summary>
        public static Sprite GetHolyWaterJetSprite()
        {
            const string key = "ngplus_holy_water_jet";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            const int w = 28;
            const int h = 14;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Point);

            Color deepCyan = PixelDraw.Hex("#0284c7");
            Color midCyan = PixelDraw.Hex("#38bdf8");
            Color brightCyan = PixelDraw.Hex("#bae6fd");
            Color whiteCore = PixelDraw.Hex("#f0f9ff");
            Color goldSpark = PixelDraw.Hex("#fef08a");

            // Tail droplets
            PixelDraw.FillRect(tex, 1, 6, 4, 2, PixelDraw.Alpha(midCyan, 0.55f));
            PixelDraw.FillRect(tex, 5, 5, 5, 4, PixelDraw.Alpha(midCyan, 0.80f));
            PixelDraw.SetPx(tex, 3, 4, PixelDraw.Alpha(goldSpark, 0.75f));
            PixelDraw.SetPx(tex, 6, 9, PixelDraw.Alpha(brightCyan, 0.80f));

            // Main teardrop jet head
            PixelDraw.FillRect(tex, 9, 4, 10, 6, deepCyan);
            PixelDraw.FillRect(tex, 11, 3, 10, 8, midCyan);
            PixelDraw.FillRect(tex, 14, 4, 9, 6, brightCyan);
            PixelDraw.FillRect(tex, 17, 5, 7, 4, whiteCore);
            PixelDraw.FillRect(tex, 23, 6, 3, 2, whiteCore);
            PixelDraw.SetPx(tex, 26, 6, goldSpark);
            PixelDraw.SetPx(tex, 26, 7, goldSpark);

            // Subtle top gleam
            PixelDraw.FillRect(tex, 13, 8, 6, 1, whiteCore);
            PixelDraw.SetPx(tex, 16, 2, PixelDraw.Alpha(goldSpark, 0.85f));
            PixelDraw.SetPx(tex, 16, 11, PixelDraw.Alpha(goldSpark, 0.85f));

            Sprite sp = PixelDraw.ToSprite(tex, 20f, new Vector2(0.55f, 0.5f));
            TextureCache[key] = tex;
            SpriteCache[key] = sp;
            return sp;
        }

        /// <summary>Fast wooden hunting arrow pointing along +X.</summary>
        public static Sprite GetWoodenArrowSprite()
        {
            const string key = "ngplus_wooden_arrow";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            const int w = 28;
            const int h = 12;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Point);

            Color woodDark = PixelDraw.Hex("#5c3317");
            Color woodMid = PixelDraw.Hex("#9a5b2c");
            Color woodLight = PixelDraw.Hex("#c68642");
            Color feather = PixelDraw.Hex("#f5e6d3");
            Color featherRed = PixelDraw.Hex("#e11d48");
            Color tipSteel = PixelDraw.Hex("#e2e8f0");
            Color tipShadow = PixelDraw.Hex("#64748b");

            // Fletching feathers at tail
            PixelDraw.FillRect(tex, 1, 3, 4, 2, feather);
            PixelDraw.FillRect(tex, 1, 7, 4, 2, feather);
            PixelDraw.FillRect(tex, 3, 4, 3, 1, featherRed);
            PixelDraw.FillRect(tex, 3, 7, 3, 1, featherRed);

            // Wooden shaft
            PixelDraw.FillRect(tex, 4, 5, 16, 2, woodMid);
            PixelDraw.FillRect(tex, 4, 6, 16, 1, woodLight);
            PixelDraw.FillRect(tex, 4, 4, 15, 1, PixelDraw.Alpha(woodDark, 0.75f));

            // Sharp arrowhead
            PixelDraw.FillRect(tex, 19, 3, 2, 6, tipShadow);
            PixelDraw.FillRect(tex, 20, 4, 3, 4, tipSteel);
            PixelDraw.FillRect(tex, 23, 5, 3, 2, tipSteel);
            PixelDraw.SetPx(tex, 26, 5, Color.white);
            PixelDraw.SetPx(tex, 26, 6, Color.white);

            Sprite sp = PixelDraw.ToSprite(tex, 20f, new Vector2(0.55f, 0.5f));
            TextureCache[key] = tex;
            SpriteCache[key] = sp;
            return sp;
        }

        /// <summary>Heavy sharpened wooden spear / stake pointing along +X with crimson cloth binding.</summary>
        public static Sprite GetWoodenSpearSprite()
        {
            const string key = "ngplus_wooden_spear";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            const int w = 40;
            const int h = 14;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Point);

            Color barkDark = PixelDraw.Hex("#45210e");
            Color woodMid = PixelDraw.Hex("#8a4b22");
            Color woodHi = PixelDraw.Hex("#c9884c");
            Color pointWood = PixelDraw.Hex("#e7c391");
            Color wrapRed = PixelDraw.Hex("#dc2626");
            Color wrapGold = PixelDraw.Hex("#f59e0b");

            // Heavy carved shaft
            PixelDraw.FillRect(tex, 2, 5, 25, 4, barkDark);
            PixelDraw.FillRect(tex, 2, 6, 25, 2, woodMid);
            PixelDraw.FillRect(tex, 3, 7, 23, 1, woodHi);

            // Crimson hunter binding & tail ribbon
            PixelDraw.FillRect(tex, 22, 4, 4, 6, wrapRed);
            PixelDraw.FillRect(tex, 23, 5, 2, 4, wrapGold);
            PixelDraw.FillRect(tex, 1, 4, 3, 2, PixelDraw.Alpha(wrapRed, 0.85f));

            // Long sharpened wooden stake tip
            PixelDraw.FillRect(tex, 26, 4, 4, 6, woodMid);
            PixelDraw.FillRect(tex, 27, 5, 5, 4, woodHi);
            PixelDraw.FillRect(tex, 31, 5, 4, 4, pointWood);
            PixelDraw.FillRect(tex, 35, 6, 3, 2, pointWood);
            PixelDraw.SetPx(tex, 38, 6, Color.white);
            PixelDraw.SetPx(tex, 38, 7, Color.white);

            Sprite sp = PixelDraw.ToSprite(tex, 18f, new Vector2(0.55f, 0.5f));
            TextureCache[key] = tex;
            SpriteCache[key] = sp;
            return sp;
        }

        /// <summary>
        /// Floor wooden spike trap sprites (unit-friendly ~3.4u visual footprint):
        /// stage 0 = armed floor slots, stage 1 = glowing telegraph with peeking tips, stage 2 = erupted lethal stakes.
        /// </summary>
        public static Sprite GetFloorSpikeTrapSprite(int stage)
        {
            int s = Mathf.Clamp(stage, 0, 2);
            string key = "ngplus_floor_spikes_" + s;
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            const int size = 72;
            Texture2D tex = PixelDraw.CreateBlank(size, size, FilterMode.Point);

            Color holeDark = PixelDraw.Hex("#12090d");
            Color rimStone = PixelDraw.Hex("#473b49");
            Color warnRed = PixelDraw.Hex("#f43f5e");
            Color warnAmber = PixelDraw.Hex("#fbbf24");
            Color woodDark = PixelDraw.Hex("#5c2d14");
            Color woodMid = PixelDraw.Hex("#9c5828");
            Color woodTip = PixelDraw.Hex("#f3d5a5");
            Color bloodTip = PixelDraw.Hex("#e11d48");

            float cx = size * 0.5f;
            float cy = size * 0.44f;
            float rad = 28f;

            // Base circular wooden/iron trap plate on the floor
            for (int y = 0; y < size; y++)
            {
                float dy = (y - cy) * 1.18f;
                for (int x = 0; x < size; x++)
                {
                    float dx = x - cx;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > rad) continue;
                    float norm = d / rad;
                    if (norm >= 0.90f)
                    {
                        Color border = s == 0
                            ? PixelDraw.Alpha(rimStone, 0.72f)
                            : (s == 1 ? PixelDraw.Alpha(warnAmber, 0.95f) : PixelDraw.Alpha(warnRed, 0.95f));
                        tex.SetPixel(x, y, border);
                    }
                    else if (norm >= 0.80f && s > 0)
                    {
                        tex.SetPixel(x, y, PixelDraw.Alpha(s == 1 ? warnRed : warnAmber, 0.45f));
                    }
                    else
                    {
                        float bgA = s == 0 ? 0.36f : (s == 1 ? 0.46f : 0.52f);
                        tex.SetPixel(x, y, PixelDraw.Alpha(holeDark, bgA));
                    }
                }
            }

            // 7 spike socket positions across the plate
            int[] sx = { 20, 36, 52, 26, 46, 22, 50 };
            int[] sy = { 28, 25, 28, 36, 36, 44, 44 };
            int[] heights = { 20, 24, 20, 23, 23, 18, 18 };

            for (int i = 0; i < sx.Length; i++)
            {
                int bx = sx[i];
                int by = sy[i];

                // Dark floor hole
                PixelDraw.FillRect(tex, bx - 4, by - 2, 8, 4, holeDark);
                if (s == 1)
                {
                    // Glowing warning crack around socket
                    PixelDraw.FillRect(tex, bx - 5, by - 1, 10, 2, PixelDraw.Alpha(warnAmber, 0.78f));
                    // Peeking wooden tip
                    PixelDraw.FillRect(tex, bx - 2, by, 4, 4, woodMid);
                    PixelDraw.FillRect(tex, bx - 1, by + 3, 2, 3, woodTip);
                }
                else if (s == 2)
                {
                    // Full erupted sharpened wooden stake!
                    int h = heights[i];
                    for (int row = 0; row < h; row++)
                    {
                        float frac = row / (float)h;
                        int halfW = Mathf.Max(1, Mathf.RoundToInt(Mathf.Lerp(3.2f, 0.5f, frac)));
                        for (int dx = -halfW; dx <= halfW; dx++)
                        {
                            Color c;
                            if (frac > 0.78f) c = (dx == 0) ? Color.white : woodTip;
                            else if (frac > 0.62f && (i % 2 == 0)) c = Color.Lerp(woodTip, bloodTip, 0.45f);
                            else if (dx == -halfW) c = woodDark;
                            else if (dx >= halfW - 1) c = woodTip;
                            else c = woodMid;
                            PixelDraw.SetPx(tex, bx + dx, by + row, c);
                        }
                    }
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, 18f, new Vector2(0.5f, 0.44f));
            TextureCache[key] = tex;
            SpriteCache[key] = sp;
            return sp;
        }

        /// <summary>Pulsing cyan-gold ring for Holy Water Fountain telegraph/eruption (unit radius 1.0).</summary>
        public static Sprite GetHolyFountainRingSprite(bool active)
        {
            string key = active ? "ngplus_fountain_ring_active" : "ngplus_fountain_ring_tele";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            const int size = 96;
            Texture2D tex = PixelDraw.CreateBlank(size, size, FilterMode.Point);
            float cx = size * 0.5f;
            float cy = size * 0.5f;
            float rOuter = size * 0.48f;

            Color cyan = PixelDraw.Hex("#38bdf8");
            Color bright = PixelDraw.Hex("#e0f2fe");
            Color gold = PixelDraw.Hex("#fde047");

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
                    int seg = Mathf.FloorToInt(((ang + Mathf.PI) / (2f * Mathf.PI)) * 16f);

                    if (!active)
                    {
                        if (norm >= 0.88f && (seg & 1) == 0)
                            tex.SetPixel(x, y, PixelDraw.Alpha(gold, 0.92f));
                        else if (norm >= 0.80f)
                            tex.SetPixel(x, y, PixelDraw.Alpha(cyan, 0.35f));
                        else if (norm < 0.80f)
                            tex.SetPixel(x, y, PixelDraw.Alpha(cyan, 0.08f));
                    }
                    else
                    {
                        if (norm >= 0.88f)
                            tex.SetPixel(x, y, PixelDraw.Alpha(bright, 0.96f));
                        else if (norm >= 0.76f)
                            tex.SetPixel(x, y, PixelDraw.Alpha(cyan, 0.72f));
                        else
                        {
                            float alpha = Mathf.Lerp(0.42f, 0.16f, norm);
                            tex.SetPixel(x, y, PixelDraw.Alpha(cyan, alpha));
                        }
                    }
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, size * 0.5f, new Vector2(0.5f, 0.5f));
            TextureCache[key] = tex;
            SpriteCache[key] = sp;
            return sp;
        }

        /// <summary>Arcane magenta-violet seal circle drawn over the Altar when Varehim 'Despierto' locks it.</summary>
        public static Sprite GetVarehimAltarSealSprite()
        {
            const string key = "ngplus_varehim_altar_seal";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            const int size = 128;
            Texture2D tex = PixelDraw.CreateBlank(size, size, FilterMode.Point);
            float cx = size * 0.5f;
            float cy = size * 0.5f;
            float rOuter = size * 0.48f;

            Color deepPurple = PixelDraw.Hex("#581c87");
            Color magenta = PixelDraw.Hex("#d946ef");
            Color hotPink = PixelDraw.Hex("#f472b6");
            Color crimson = PixelDraw.Hex("#ef1d42");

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

                    if (norm >= 0.92f)
                    {
                        tex.SetPixel(x, y, (seg & 1) == 0 ? PixelDraw.Alpha(hotPink, 0.96f) : PixelDraw.Alpha(magenta, 0.85f));
                    }
                    else if (norm >= 0.84f)
                    {
                        tex.SetPixel(x, y, PixelDraw.Alpha(crimson, 0.62f));
                    }
                    else if (Mathf.Abs(norm - 0.64f) < 0.03f)
                    {
                        tex.SetPixel(x, y, PixelDraw.Alpha(magenta, 0.85f));
                    }
                    else
                    {
                        // Diagonal forbidden X chains across the Altar
                        float diag1 = Mathf.Abs(dx - dy);
                        float diag2 = Mathf.Abs(dx + dy);
                        if ((diag1 < 2.6f || diag2 < 2.6f) && norm < 0.86f)
                            tex.SetPixel(x, y, PixelDraw.Alpha(hotPink, 0.82f));
                        else
                            tex.SetPixel(x, y, PixelDraw.Alpha(deepPurple, Mathf.Lerp(0.32f, 0.14f, norm)));
                    }
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, size * 0.5f, new Vector2(0.5f, 0.5f));
            TextureCache[key] = tex;
            SpriteCache[key] = sp;
            return sp;
        }

        /// <summary>
        /// Solar Ray ground circle (unit radius 1.0 -> scale by desired radius).
        /// active=false: crisp golden-white dashed target telegraph; active=true: blazing sun scorch pool.
        /// </summary>
        public static Sprite GetSolarRayGroundSprite(bool active)
        {
            string key = active ? "ngplus_solar_ground_active" : "ngplus_solar_ground_tele";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            const int size = 96;
            Texture2D tex = PixelDraw.CreateBlank(size, size, FilterMode.Point);
            float cx = size * 0.5f;
            float cy = size * 0.5f;
            float rOuter = size * 0.48f;

            Color sunWhite = PixelDraw.Hex("#fffbeb");
            Color sunGold = PixelDraw.Hex("#fde047");
            Color sunAmber = PixelDraw.Hex("#f59e0b");
            Color sunOrange = PixelDraw.Hex("#ea580c");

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
                    int seg = Mathf.FloorToInt(((ang + Mathf.PI) / (2f * Mathf.PI)) * 20f);

                    if (!active)
                    {
                        if (norm >= 0.88f && (seg & 1) == 0)
                            tex.SetPixel(x, y, PixelDraw.Alpha(sunGold, 0.94f));
                        else if (norm >= 0.80f && norm < 0.88f)
                            tex.SetPixel(x, y, PixelDraw.Alpha(sunAmber, 0.42f));
                        else
                            tex.SetPixel(x, y, PixelDraw.Alpha(sunGold, Mathf.Lerp(0.18f, 0.06f, norm)));
                    }
                    else
                    {
                        if (norm >= 0.90f)
                            tex.SetPixel(x, y, PixelDraw.Alpha(sunWhite, 0.96f));
                        else if (norm >= 0.78f)
                            tex.SetPixel(x, y, PixelDraw.Alpha(sunGold, 0.86f));
                        else if (norm >= 0.48f)
                            tex.SetPixel(x, y, PixelDraw.Alpha(Color.Lerp(sunGold, sunAmber, (norm - 0.48f) / 0.30f), 0.72f));
                        else
                            tex.SetPixel(x, y, PixelDraw.Alpha(Color.Lerp(sunWhite, sunGold, norm / 0.48f), 0.85f));

                        // Sunburst rays etched on active disc
                        if (norm > 0.32f && norm < 0.86f && (seg % 2 == 0) && Mathf.Abs(Mathf.Sin(ang * 5f)) < 0.14f)
                            tex.SetPixel(x, y, PixelDraw.Alpha(sunOrange, 0.55f));
                    }
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, size * 0.5f, new Vector2(0.5f, 0.5f));
            TextureCache[key] = tex;
            SpriteCache[key] = sp;
            return sp;
        }

        /// <summary>
        /// Vertical sky-to-ground blazing sunbeam column (pivot at bottom-center (0.5, 0.0)).
        /// Width ~1.0u, Height ~1.0u -> scale X by diameter, Y by beam height (e.g. 16u).
        /// </summary>
        public static Sprite GetSolarRayColumnSprite()
        {
            const string key = "ngplus_solar_column";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            const int w = 64;
            const int h = 128;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Bilinear);

            Color sunCore = PixelDraw.Hex("#fffef2");
            Color sunGold = PixelDraw.Hex("#fde047");
            Color sunAmber = PixelDraw.Hex("#f59e0b");

            for (int y = 0; y < h; y++)
            {
                float ty = (y + 0.5f) / h; // 0 = ground, 1 = sky
                float vertFade = Mathf.Clamp01(ty / 0.05f) * Mathf.Lerp(1.0f, 0.25f, Mathf.Pow(ty, 1.35f));
                for (int x = 0; x < w; x++)
                {
                    float nx = Mathf.Abs(((x + 0.5f) / w - 0.5f) * 2f); // 0 = center, 1 = edge
                    if (nx >= 1f) continue;

                    float radial = Mathf.Pow(1f - nx * nx, 1.45f);
                    float coreBoost = nx < 0.36f ? Mathf.Pow(1f - nx / 0.36f, 1.2f) * 0.45f : 0f;
                    float alpha = Mathf.Clamp01((radial * 0.58f + coreBoost) * vertFade);
                    if (alpha <= 0.004f) continue;

                    Color c = Color.Lerp(sunCore, sunGold, Mathf.Clamp01(nx * 1.15f));
                    c = Color.Lerp(c, sunAmber, Mathf.Clamp01((nx - 0.45f) * 1.6f));
                    c.a = alpha;
                    tex.SetPixel(x, y, c);
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, 64f, new Vector2(0.5f, 0f));
            TextureCache[key] = tex;
            SpriteCache[key] = sp;
            return sp;
        }
    }
}
