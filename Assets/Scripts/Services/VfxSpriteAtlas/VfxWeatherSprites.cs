using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural weather VFX sprites: pixel-art blood/water rain droplets,
    /// 4-frame ground impact splashes, 2.5D puddle ripples, gothic lightning bolts,
    /// ground electric impact pools, and storm silhouette reveal halos.
    /// </summary>
    internal static class VfxWeatherSprites
    {
        private static Dictionary<string, Sprite> SpriteCache { get { return VfxSpriteCache.Sprites; } }
        private static Dictionary<string, Texture2D> TextureCache { get { return VfxSpriteCache.Textures; } }

        // Fast zero-GC caches for hot-path lookups inside AtmosphereWeatherService.Tick
        private static readonly Sprite[] _bloodDropCache = new Sprite[2];
        private static Sprite _waterDropNormCache;
        private static Sprite _waterDropHeavyCache;
        private static readonly Sprite[] _groundSplashBloodCache = new Sprite[4];
        private static readonly Sprite[] _groundSplashWaterCache = new Sprite[4];
        private static readonly Sprite[] _puddleRippleBloodCache = new Sprite[3];
        private static readonly Sprite[] _puddleRippleWaterCache = new Sprite[3];
        private static readonly Sprite[] _lightningBoltCache = new Sprite[3];
        private static Sprite _lightningImpactPoolCache;
        private static Sprite _silhouetteRevealCache;

        private static int Mod(int v, int m)
        {
            int r = v % m;
            return r < 0 ? r + m : r;
        }

        // =====================================================================
        // 1. THIN BLOOD RAIN STREAK (7x44, 2 variants, Bilinear, ppu 34)
        // =====================================================================
        public static Sprite GetBloodRainDropSprite(int variant)
        {
            int idx = variant & 1;
            if (_bloodDropCache[idx] != null) return _bloodDropCache[idx];

            string cacheKey = idx == 0 ? "weather_blood_streak_0" : "weather_blood_streak_1";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached))
            {
                _bloodDropCache[idx] = cached;
                return cached;
            }

            const int w = 7;
            const int h = 44;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Bilinear);

            Color tailCrimson = PixelDraw.Hex("#881337");
            Color deepCrimson = PixelDraw.Hex("#9f1239");
            Color bodyCrimson = PixelDraw.Hex("#dc2626");
            Color midRuby = PixelDraw.Hex("#e11d48");
            Color brightTip = PixelDraw.Hex("#fb7185");
            Color specular = PixelDraw.Hex("#ffe4e6");

            float cx = w * 0.5f;
            float tipY = 2.0f;
            float topY = idx == 0 ? 36.0f : 42.0f;
            float baseHalfWidth = idx == 0 ? 1.04f : 1.28f;

            for (int y = 0; y < h; y++)
            {
                float fy = y + 0.5f;
                if (fy < tipY - 1.2f || fy > topY + 0.5f) continue;

                // v = 0 at leading bottom tip, v = 1 at fading upper tail
                float v = Mathf.Clamp01((fy - tipY) / Mathf.Max(1f, topY - tipY));

                // Crisp leading tip at bottom + slender fading tail toward top
                float bottomLead = Mathf.Clamp01((fy - (tipY - 1.0f)) / 2.2f);
                float tailFade = Mathf.Pow(1f - v, 1.45f);
                float yAlpha = bottomLead * tailFade;
                if (yAlpha <= 0.005f) continue;

                // Needle-thin streak: slightly crisper at the falling tip, tapering to a fine thread
                float halfW = baseHalfWidth * Mathf.Lerp(1.0f, 0.45f, Mathf.Pow(v, 0.72f)) * Mathf.Lerp(0.65f, 1.0f, bottomLead);

                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs((x + 0.5f) - cx);
                    float d = dx / Mathf.Max(0.25f, halfW);
                    if (d >= 1.32f) continue;

                    float core = d < 1.0f ? Mathf.Pow(1f - d * d, 1.35f) : 0f;
                    float edge = Mathf.Pow(Mathf.Clamp01(1f - d / 1.32f), 2.2f) * 0.34f;
                    float radial = Mathf.Clamp01(Mathf.Max(core, edge));
                    float alpha = Mathf.Clamp01(yAlpha * radial);
                    if (alpha <= 0.005f) continue;

                    Color c = Color.Lerp(midRuby, deepCrimson, Mathf.Clamp01(v * 1.15f));
                    c = Color.Lerp(c, tailCrimson, Mathf.Clamp01((v - 0.55f) / 0.45f));
                    c = Color.Lerp(c, bodyCrimson, core * (1f - v * 0.55f) * 0.65f);

                    float tipGlow = Mathf.Clamp01(1f - v / 0.24f) * bottomLead;
                    c = Color.Lerp(c, brightTip, tipGlow * core * 0.68f);

                    float glint = Mathf.Clamp01(1f - Mathf.Abs(v - 0.07f) / 0.08f) * core * core;
                    c = Color.Lerp(c, specular, glint * 0.46f);

                    c.a = alpha;
                    tex.SetPixel(x, y, c);
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, 34f, new Vector2(0.5f, tipY / h));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            _bloodDropCache[idx] = sp;
            return sp;
        }

        // =====================================================================
        // 2. PIXEL-ART WATER RAIN DROPLET (6x14 normal / 8x18 heavy, Point, ppu 18)
        // =====================================================================
        private static readonly string[] WaterDropNormal =
        {
            "..T...",
            "..T...",
            "..t...",
            "..t...",
            "..t...",
            "..te..",
            "..ec..",
            "..cb..",
            ".ecbe.",
            ".ebwe.",
            ".ebwe.",
            ".ewwc.",
            "..ee..",
            "......"
        };

        private static readonly string[] WaterDropHeavy =
        {
            "...T....",
            "...T....",
            "...t....",
            "...t....",
            "...t....",
            "...tt...",
            "...ee...",
            "...ec...",
            "...cb...",
            "..ecbe..",
            "..ecbe..",
            "..ebwe..",
            ".ecbwbe.",
            ".ebwwbe.",
            ".ebwwbe.",
            "..ewwc..",
            "...ee...",
            "........"
        };

        public static Sprite GetWaterRainDropSprite(bool heavy)
        {
            if (heavy && _waterDropHeavyCache != null) return _waterDropHeavyCache;
            if (!heavy && _waterDropNormCache != null) return _waterDropNormCache;

            string cacheKey = heavy ? "weather_water_drop_heavy" : "weather_water_drop_norm";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached))
            {
                if (heavy) _waterDropHeavyCache = cached; else _waterDropNormCache = cached;
                return cached;
            }

            int w = heavy ? 8 : 6;
            int h = heavy ? 18 : 14;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Point);

            Color trailTip = PixelDraw.Alpha(PixelDraw.Hex("#94a3b8"), heavy ? 0.34f : 0.28f);
            Color trailMid = PixelDraw.Alpha(PixelDraw.Hex("#bae6fd"), heavy ? 0.58f : 0.50f);
            Color edgeSilver = PixelDraw.Alpha(PixelDraw.Hex("#7dd3fc"), heavy ? 0.84f : 0.76f);
            Color coreSilver = PixelDraw.Alpha(PixelDraw.Hex("#cbd5e1"), heavy ? 0.92f : 0.86f);
            Color brightSilver = PixelDraw.Alpha(PixelDraw.Hex("#e2e8f0"), 0.96f);
            Color tipSpec = PixelDraw.Hex("#f8fafc");

            string[] pattern = heavy ? WaterDropHeavy : WaterDropNormal;
            DrawPattern(tex, pattern, ch =>
            {
                switch (ch)
                {
                    case 'T': return trailTip;
                    case 't': return trailMid;
                    case 'e': return edgeSilver;
                    case 'c': return coreSilver;
                    case 'b': return brightSilver;
                    case 'w': return tipSpec;
                    default: return Color.clear;
                }
            });

            Sprite sp = PixelDraw.ToSprite(tex, 18f, new Vector2(0.5f, 0.15f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            if (heavy) _waterDropHeavyCache = sp; else _waterDropNormCache = sp;
            return sp;
        }

        // Backward-compatible delegate
        public static Sprite GetRainStreakSprite(bool bloodRain, bool heavy)
        {
            return bloodRain
                ? GetBloodRainDropSprite(heavy ? 1 : 0)
                : GetWaterRainDropSprite(heavy);
        }

        // =====================================================================
        // 3. PIXEL-ART GROUND SPLASH (20x14, 4 frames, Point, ppu 18)
        // =====================================================================
        private static readonly string[] SplashFrame0 =
        {
            "....................",
            "....................",
            "....................",
            "....................",
            "........o..o........",
            ".......oc..co.......",
            ".....oocmbbmcoo.....",
            "....ocmbsbbmbmco....",
            ".....oocmmmmcoo.....",
            ".......oooooo.......",
            "....................",
            "....................",
            "....................",
            "...................."
        };

        private static readonly string[] SplashFrame1 =
        {
            ".........oo.........",
            ".....o...sb...o.....",
            "....ob...mc...bo....",
            "..o..o........o..o..",
            ".ob..............bo.",
            "..o....oo..oo....o..",
            ".....oocmbbmcoo.....",
            "....ocmsw..wmmco....",
            ".....oocm..mcoo.....",
            ".......oooooo.......",
            "....................",
            "....................",
            "....................",
            "...................."
        };

        private static readonly string[] SplashFrame2 =
        {
            "....................",
            "....................",
            "....................",
            "....o..........o....",
            "...oc..........co...",
            ".o................o.",
            "oc...oooddddooo...co",
            ".o..odcmbsbbmcdo..o.",
            "....oodcmmmmcdoo....",
            "...o..oooooooo..o...",
            "...c............c...",
            "....................",
            "....................",
            "...................."
        };

        private static readonly string[] SplashFrame3Blood =
        {
            "....................",
            "....................",
            "....................",
            "....................",
            "....................",
            "......oooooooo......",
            "....oodcmbbmcdoo....",
            "...odcmbsbbmmmdo..c.",
            "...odcmmmmmmmdoo..o.",
            ".c..ooddccdddoo.....",
            ".o....oooooooo......",
            "....................",
            "....................",
            "...................."
        };

        private static readonly string[] SplashFrame3Water =
        {
            "....................",
            "....................",
            "....................",
            "....................",
            "....................",
            "....................",
            "......wwccccww......",
            "....wwcmbsbmmcww....",
            ".....wwccmmccww.....",
            ".......wwwwww.......",
            "....................",
            "....................",
            "....................",
            "...................."
        };

        public static Sprite GetGroundSplashSprite(int frame, bool bloodRain)
        {
            int idx = Mod(frame, 4);
            Sprite[] arr = bloodRain ? _groundSplashBloodCache : _groundSplashWaterCache;
            if (arr[idx] != null) return arr[idx];

            string cacheKey = $"weather_ground_splash_{idx}_{(bloodRain ? "blood" : "water")}";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached))
            {
                arr[idx] = cached;
                return cached;
            }

            const int w = 20;
            const int h = 14;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Point);

            Color outline = bloodRain ? PixelDraw.Alpha(PixelDraw.Hex("#3b0718"), 0.94f) : PixelDraw.Alpha(PixelDraw.Hex("#64748b"), 0.46f);
            Color deepCol = bloodRain ? PixelDraw.Alpha(PixelDraw.Hex("#9f1239"), 0.92f) : PixelDraw.Alpha(PixelDraw.Hex("#7dd3fc"), 0.56f);
            Color bodyCol = bloodRain ? PixelDraw.Alpha(PixelDraw.Hex("#dc2626"), 0.96f) : PixelDraw.Alpha(PixelDraw.Hex("#bae6fd"), 0.70f);
            Color midCol = bloodRain ? PixelDraw.Alpha(PixelDraw.Hex("#e11d48"), 0.98f) : PixelDraw.Alpha(PixelDraw.Hex("#e2e8f0"), 0.80f);
            Color brightCol = bloodRain ? PixelDraw.Hex("#fb7185") : PixelDraw.Alpha(PixelDraw.Hex("#f1f5f9"), 0.88f);
            Color specCol = bloodRain ? PixelDraw.Hex("#fff1f2") : PixelDraw.Alpha(Color.white, 0.94f);
            Color wetRim = bloodRain ? PixelDraw.Alpha(PixelDraw.Hex("#881337"), 0.62f) : PixelDraw.Alpha(PixelDraw.Hex("#94a3b8"), 0.28f);

            string[] pattern;
            switch (idx)
            {
                case 0: pattern = SplashFrame0; break;
                case 1: pattern = SplashFrame1; break;
                case 2: pattern = SplashFrame2; break;
                default: pattern = bloodRain ? SplashFrame3Blood : SplashFrame3Water; break;
            }

            DrawPattern(tex, pattern, ch =>
            {
                switch (ch)
                {
                    case 'o': return outline;
                    case 'd': return deepCol;
                    case 'c': return bodyCol;
                    case 'm': return midCol;
                    case 'b': return brightCol;
                    case 's': return specCol;
                    case 'w': return wetRim;
                    default: return Color.clear;
                }
            });

            Sprite sp = PixelDraw.ToSprite(tex, 18f, new Vector2(0.5f, 0.45f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            arr[idx] = sp;
            return sp;
        }

        // =====================================================================
        // 4. PUDDLE RIPPLE 2.5D (28x16, 3 frames, Bilinear, ppu 18)
        // =====================================================================
        public static Sprite GetPuddleRippleSprite(int frame, bool bloodRain)
        {
            frame = Mod(frame, 3);
            Sprite[] arr = bloodRain ? _puddleRippleBloodCache : _puddleRippleWaterCache;
            if (arr[frame] != null) return arr[frame];

            string cacheKey = $"weather_ripple_{frame}_{(bloodRain ? "blood" : "std")}";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached))
            {
                arr[frame] = cached;
                return cached;
            }

            const int w = 28;
            const int h = 16;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Bilinear);

            Color ringCol = bloodRain ? PixelDraw.Hex("#f43f5e") : PixelDraw.Hex("#bae6fd");
            Color rimHi = bloodRain ? PixelDraw.Hex("#fda4af") : PixelDraw.Hex("#e2e8f0");
            Color deepTint = bloodRain ? PixelDraw.Hex("#be123c") : PixelDraw.Hex("#38bdf8");

            float cx = w * 0.5f;
            float cy = h * 0.5f;
            float maxRx = w * 0.46f;
            float maxRy = h * 0.44f;

            // Frame 0: small dense ring; Frame 1: crisp mid ring; Frame 2: wide thin fading ring
            float radiusFrac = frame == 0 ? 0.36f : (frame == 1 ? 0.64f : 0.89f);
            float halfBand = frame == 0 ? 0.16f : (frame == 1 ? 0.11f : 0.085f);
            float masterAlpha = frame == 0 ? 0.88f : (frame == 1 ? 0.72f : 0.46f);

            for (int y = 0; y < h; y++)
            {
                float ny = ((y + 0.5f) - cy) / maxRy;
                for (int x = 0; x < w; x++)
                {
                    float nx = ((x + 0.5f) - cx) / maxRx;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r >= 1.02f) continue;

                    // Primary expanding ripple ring
                    float distMain = Mathf.Abs(r - radiusFrac) / halfBand;
                    float ringA = distMain < 1f ? Mathf.Pow(1f - distMain * distMain, 1.4f) : 0f;

                    // Secondary echo: tiny splash center on frame 0, faint inner echo on frame 1-2
                    float echoA = 0f;
                    if (frame == 0 && r < 0.18f)
                    {
                        echoA = (1f - r / 0.18f) * 0.55f;
                    }
                    else if (frame > 0)
                    {
                        float innerR = radiusFrac * 0.56f;
                        float distInner = Mathf.Abs(r - innerR) / (halfBand * 1.15f);
                        if (distInner < 1f)
                            echoA = Mathf.Pow(1f - distInner * distInner, 1.6f) * 0.32f;
                    }

                    float totalA = Mathf.Clamp01(ringA + echoA);
                    if (totalA <= 0.005f) continue;

                    // Subtle moonlit specular along front-left crescent
                    float spec = Mathf.Clamp01((-nx * 0.45f - ny * 0.65f) * 0.5f + 0.5f);
                    Color c = Color.Lerp(deepTint, ringCol, 0.55f + 0.45f * ringA);
                    c = Color.Lerp(c, rimHi, spec * ringA * 0.72f + echoA * 0.4f);
                    c.a = Mathf.Clamp01(totalA * masterAlpha);
                    tex.SetPixel(x, y, c);
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, 18f, new Vector2(0.5f, 0.5f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            arr[frame] = sp;
            return sp;
        }

        // =====================================================================
        // 5. GOTHIC LIGHTNING BOLT (32x128, 3 variants, Bilinear, ppu 16, ground pivot)
        // =====================================================================
        public static Sprite GetLightningBoltSprite(int variant)
        {
            variant = Mod(variant, 3);
            if (_lightningBoltCache[variant] != null) return _lightningBoltCache[variant];

            string cacheKey = $"weather_lightning_{variant}";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached))
            {
                _lightningBoltCache[variant] = cached;
                return cached;
            }

            const int w = 32;
            const int h = 128;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Bilinear);

            // Trunk keyframes from top (sky, y=126) down to ground impact (y=3)
            Vector2[] trunk;
            Vector2[] branchA;
            Vector2[] branchB;

            if (variant == 0)
            {
                trunk = new Vector2[]
                {
                    new Vector2(16f, 126f), new Vector2(14f, 110f), new Vector2(19.5f, 95f),
                    new Vector2(12.5f, 78f), new Vector2(18f, 61f), new Vector2(13.5f, 44f),
                    new Vector2(17.5f, 27f), new Vector2(15f, 12f), new Vector2(16f, 3f)
                };
                branchA = new Vector2[]
                {
                    new Vector2(19.5f, 95f), new Vector2(24.5f, 83f), new Vector2(27.5f, 70f)
                };
                branchB = new Vector2[]
                {
                    new Vector2(12.5f, 78f), new Vector2(7f, 65f), new Vector2(4.5f, 52f), new Vector2(6f, 41f)
                };
            }
            else if (variant == 1)
            {
                trunk = new Vector2[]
                {
                    new Vector2(16f, 126f), new Vector2(19f, 112f), new Vector2(13f, 96f),
                    new Vector2(18.5f, 82f), new Vector2(11.5f, 64f), new Vector2(17f, 47f),
                    new Vector2(13f, 31f), new Vector2(17.5f, 15f), new Vector2(15.5f, 3f)
                };
                branchA = new Vector2[]
                {
                    new Vector2(13f, 96f), new Vector2(7.5f, 85f), new Vector2(4.5f, 73f)
                };
                branchB = new Vector2[]
                {
                    new Vector2(17f, 47f), new Vector2(23f, 36f), new Vector2(26.5f, 24f)
                };
            }
            else
            {
                trunk = new Vector2[]
                {
                    new Vector2(16f, 126f), new Vector2(12.5f, 108f), new Vector2(17.5f, 91f),
                    new Vector2(14f, 74f), new Vector2(20.5f, 58f), new Vector2(13f, 41f),
                    new Vector2(16.5f, 23f), new Vector2(14.5f, 10f), new Vector2(16f, 3f)
                };
                branchA = new Vector2[]
                {
                    new Vector2(17.5f, 91f), new Vector2(23.5f, 78f), new Vector2(26f, 66f), new Vector2(28f, 57f)
                };
                branchB = new Vector2[]
                {
                    new Vector2(14f, 74f), new Vector2(8.5f, 60f), new Vector2(5.5f, 49f)
                };
            }

            Color haloCol = PixelDraw.Hex("#38bdf8");
            Color midCol = PixelDraw.Hex("#bae6fd");
            Color coreCol = PixelDraw.Hex("#f8fafc");

            for (int y = 0; y < h; y++)
            {
                float fy = y + 0.5f;
                float yMask = Mathf.Clamp01(fy / 5f) * Mathf.Clamp01((h - fy) / 4f);
                float trunkRadius = Mathf.Lerp(1.15f, 1.85f, fy / h);
                float haloRadius = Mathf.Lerp(4.8f, 7.2f, fy / h);

                for (int x = 0; x < w; x++)
                {
                    float fx = x + 0.5f;
                    Vector2 p = new Vector2(fx, fy);

                    float dTrunk = DistToPolyline(p, trunk, out _);
                    float dBrA = DistToPolyline(p, branchA, out float tBrA);
                    float dBrB = DistToPolyline(p, branchB, out float tBrB);

                    float coreTrunk = Mathf.Clamp01(1f - dTrunk / trunkRadius);
                    float glowTrunk = Mathf.Pow(Mathf.Clamp01(1f - dTrunk / haloRadius), 2.1f);

                    float brARad = Mathf.Lerp(0.95f, 0.35f, tBrA);
                    float brAHalo = Mathf.Lerp(4.2f, 2.0f, tBrA);
                    float coreA = Mathf.Clamp01(1f - dBrA / brARad) * (1f - tBrA * 0.45f);
                    float glowA = Mathf.Pow(Mathf.Clamp01(1f - dBrA / brAHalo), 2.2f) * (1f - tBrA * 0.5f);

                    float brBRad = Mathf.Lerp(0.90f, 0.35f, tBrB);
                    float brBHalo = Mathf.Lerp(4.0f, 2.0f, tBrB);
                    float coreB = Mathf.Clamp01(1f - dBrB / brBRad) * (1f - tBrB * 0.45f);
                    float glowB = Mathf.Pow(Mathf.Clamp01(1f - dBrB / brBHalo), 2.2f) * (1f - tBrB * 0.5f);

                    float core = Mathf.Max(coreTrunk, Mathf.Max(coreA, coreB));
                    float glow = Mathf.Max(glowTrunk, Mathf.Max(glowA, glowB));
                    float alpha = Mathf.Clamp01(Mathf.Max(core, glow * 0.88f)) * yMask;
                    if (alpha <= 0.004f) continue;

                    Color c = Color.Lerp(haloCol, midCol, Mathf.Clamp01(glow * 1.15f));
                    c = Color.Lerp(c, coreCol, Mathf.Pow(core, 0.7f));
                    c.a = alpha;
                    tex.SetPixel(x, y, c);
                }
            }

            // Pivot at ground impact tip (0.5f, 0.04f)
            Sprite sp = PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.04f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            _lightningBoltCache[variant] = sp;
            return sp;
        }

        // =====================================================================
        // 6. LIGHTNING IMPACT GROUND POOL (64x40, Bilinear, ppu 18, pivot 0.5, 0.5)
        // =====================================================================
        public static Sprite GetLightningImpactPoolSprite()
        {
            if (_lightningImpactPoolCache != null) return _lightningImpactPoolCache;

            const string cacheKey = "weather_lightning_impact_pool";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached))
            {
                _lightningImpactPoolCache = cached;
                return cached;
            }

            const int w = 64;
            const int h = 40;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Bilinear);

            Color outerBlue = PixelDraw.Hex("#0284c7");
            Color midCyan = PixelDraw.Hex("#38bdf8");
            Color paleSky = PixelDraw.Hex("#bae6fd");
            Color hotCore = PixelDraw.Hex("#f8fafc");

            float cx = w * 0.5f;
            float cy = h * 0.5f;
            float rx = w * 0.47f;
            float ry = h * 0.45f;

            for (int y = 0; y < h; y++)
            {
                float ny = ((y + 0.5f) - cy) / ry;
                for (int x = 0; x < w; x++)
                {
                    float nx = ((x + 0.5f) - cx) / rx;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    if (d >= 1f) continue;

                    float inv = 1f - d;
                    float outerGlow = inv * inv * (0.72f + 0.28f * inv);
                    float hotCenter = Mathf.Exp(-d * d * 9.5f);
                    float innerRing = Mathf.Exp(-Mathf.Pow((d - 0.52f) / 0.13f, 2f)) * 0.34f;

                    // Subtle electric discharge arcs radiating across the ground oval
                    float ang = Mathf.Atan2(ny, nx);
                    float rays = 0.5f + 0.5f * Mathf.Sin(ang * 7f + d * 6.5f) * Mathf.Cos(ang * 5f - d * 4.2f);
                    float arcGlow = Mathf.Pow(rays, 3f) * Mathf.Clamp01(1f - Mathf.Abs(d - 0.38f) / 0.44f) * 0.26f;

                    float alpha = Mathf.Clamp01(outerGlow * 0.88f + hotCenter * 0.85f + innerRing + arcGlow);
                    if (alpha <= 0.004f) continue;

                    Color c = Color.Lerp(outerBlue, midCyan, Mathf.Clamp01(inv * 1.15f));
                    c = Color.Lerp(c, paleSky, Mathf.Clamp01(innerRing * 1.8f + arcGlow * 2.1f + inv * 0.45f));
                    c = Color.Lerp(c, hotCore, Mathf.Clamp01(hotCenter * 1.15f));
                    c.a = alpha;
                    tex.SetPixel(x, y, c);
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, 18f, new Vector2(0.5f, 0.5f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            _lightningImpactPoolCache = sp;
            return sp;
        }

        // =====================================================================
        // 7. SILHOUETTE REVEAL HALO (48x64, Bilinear, ppu 24)
        // =====================================================================
        public static Sprite GetSilhouetteRevealSprite()
        {
            if (_silhouetteRevealCache != null) return _silhouetteRevealCache;

            const string cacheKey = "weather_silhouette_reveal";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached))
            {
                _silhouetteRevealCache = cached;
                return cached;
            }

            const int w = 48;
            const int h = 64;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Bilinear);

            Color outerCol = PixelDraw.Hex("#38bdf8");
            Color midCol = PixelDraw.Hex("#bae6fd");
            Color rimCol = PixelDraw.Hex("#e0f2fe");

            float cx = w * 0.5f;
            float cy = h * 0.46f;
            float rx = w * 0.46f;
            float ry = h * 0.46f;

            for (int y = 0; y < h; y++)
            {
                float dy = ((y + 0.5f) - cy) / ry;
                for (int x = 0; x < w; x++)
                {
                    float dx = ((x + 0.5f) - cx) / rx;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d >= 1f) continue;

                    // Soft vertical oval aura with clean silhouette-framing electric rim
                    float inv = 1f - d;
                    float body = inv * inv * (0.68f + 0.32f * inv);
                    float rimBand = Mathf.Exp(-Mathf.Pow((d - 0.56f) / 0.16f, 2f)) * 0.38f;
                    float upperBias = Mathf.Lerp(0.82f, 1.12f, Mathf.Clamp01((dy + 1f) * 0.5f));

                    float alpha = Mathf.Clamp01((body * 0.85f + rimBand) * upperBias);
                    if (alpha <= 0.004f) continue;

                    Color c = Color.Lerp(outerCol, midCol, Mathf.Clamp01(inv * 1.1f));
                    c = Color.Lerp(c, rimCol, Mathf.Clamp01(rimBand * 1.9f + Mathf.Clamp01(0.32f - d) * 1.4f));
                    c.a = alpha;
                    tex.SetPixel(x, y, c);
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, 24f, new Vector2(0.5f, 0.35f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            _silhouetteRevealCache = sp;
            return sp;
        }

        private static void DrawPattern(Texture2D tex, string[] rowsTopDown, System.Func<char, Color> mapColor)
        {
            int h = tex.height;
            int w = tex.width;
            int rowCount = Mathf.Min(h, rowsTopDown.Length);
            for (int row = 0; row < rowCount; row++)
            {
                string line = rowsTopDown[row];
                int y = (h - 1) - row;
                int len = Mathf.Min(w, line.Length);
                for (int x = 0; x < len; x++)
                {
                    char ch = line[x];
                    if (ch == '.') continue;
                    Color c = mapColor(ch);
                    if (c.a > 0.001f) tex.SetPixel(x, y, c);
                }
            }
        }

        private static float DistToPolyline(Vector2 p, Vector2[] pts, out float normalizedAlong)
        {
            float bestDist = float.MaxValue;
            float bestT = 0f;
            int segCount = pts.Length - 1;

            for (int i = 0; i < segCount; i++)
            {
                Vector2 a = pts[i];
                Vector2 b = pts[i + 1];
                Vector2 ab = b - a;
                float lenSq = ab.x * ab.x + ab.y * ab.y;
                float t = lenSq > 0.0001f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq) : 0f;
                Vector2 proj = a + ab * t;
                float d = Vector2.Distance(p, proj);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestT = (i + t) / segCount;
                }
            }

            normalizedAlong = bestT;
            return bestDist;
        }
    }
}
