using UnityEngine;
using static CrimsonCampus.EnvSpriteShared;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural altar evolution sprites: cold-stone tier 0 base, animated ritual candles,
    /// incandescent fissures (tier 2), eclipse crown halo (tier 3), and ground memory marks.
    /// </summary>
    internal static class EnvAltarEvolutionSprites
    {
        private static readonly Color Crimson = PixelDraw.Hex("#e11d48");
        private static readonly Color Gold = PixelDraw.Hex("#fde047");
        private static readonly Color Rose = PixelDraw.Hex("#fda4af");
        private static readonly Color Purple = PixelDraw.Hex("#a855f7");

        // 1. COLD STONE OCTAGONAL ALTAR BASE (TIER 0, 144x144, ppu 18)
        public static Sprite GetAltarColdStoneBaseSprite()
        {
            const string key = "env_altar_cold_base_144";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            const int S = 144;
            Texture2D tex = PixelDraw.CreateBlank(S, S);
            float cx = 72f, cy = 72f;
            Color shadow = new Color(0.02f, 0.02f, 0.06f, 0.50f);
            Color outerDark = PixelDraw.Hex("#151226"), outerMid = PixelDraw.Hex("#242138"), outerLit = PixelDraw.Hex("#3b3957");
            Color innerMid = PixelDraw.Hex("#1c1930"), innerLit = PixelDraw.Hex("#32304d");
            Color deadDark = PixelDraw.Hex("#1b1e33"), deadSlate = PixelDraw.Hex("#2f334f");
            Color medDim = PixelDraw.Hex("#2b2a42"), medGlint = PixelDraw.Hex("#474969");

            for (int y = 0; y < S; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = 0; x < S; x++)
                {
                    float dx = (x + 0.5f) - cx, ax = Mathf.Abs(dx), ay = Mathf.Abs(dy);
                    float octDist = Mathf.Max(Mathf.Max(ax, ay), (ax + ay) * 0.70710678f);
                    if (octDist > 69f) continue;

                    if (octDist > 64.5f)
                    {
                        tex.SetPixel(x, y, PixelDraw.Alpha(shadow, shadow.a * Mathf.Clamp01((69f - octDist) / 4.5f)));
                        continue;
                    }

                    bool topLeft = (dy - dx) > 0f;
                    float sector = Mathf.Abs(Mathf.Sin(Mathf.Atan2(dy, dx) * 4f));
                    Color c;
                    if (octDist > 56f)
                    {
                        c = outerMid;
                        if (octDist > 63.2f) c = OutlineDark;
                        else if (octDist > 61.5f) c = topLeft ? outerLit : outerDark;
                        else if (sector < 0.045f) c = OutlineDark;
                        else if (PixelDraw.Hash01(x / 2, y / 2, 1001) > 0.83f) c = outerDark;
                    }
                    else if (octDist > 48f)
                    {
                        c = innerMid;
                        if (octDist > 54.8f) c = OutlineDark;
                        else if (octDist > 53.2f) c = topLeft ? innerLit : OutlineDark;
                        else if (sector < 0.055f) c = OutlineDark;
                    }
                    else
                    {
                        bool checker = ((Mathf.FloorToInt((x - cx) / 12f) + Mathf.FloorToInt((y - cy) / 12f)) & 1) == 0;
                        c = checker ? outerDark : outerMid;
                        if (octDist > 46.5f) c = OutlineDark;
                        else if (Mathf.Abs(octDist - 45.2f) < 0.9f) c = deadDark;
                        else if (sector < 0.038f && octDist > 16f) c = (octDist > 34f) ? deadSlate : deadDark;
                    }
                    tex.SetPixel(x, y, c);
                }
            }

            // 8 unlit cold-slate corner medallions matching EnvAltarSprites vertices
            for (int k = 0; k < 8; k++)
            {
                float a = k * (Mathf.PI * 0.25f) + (Mathf.PI * 0.125f);
                float mx = cx + Mathf.Cos(a) * 52f, my = cy + Mathf.Sin(a) * 52f;
                PixelDraw.FillCircle(tex, mx, my, 3.2f, OutlineDark);
                PixelDraw.FillCircle(tex, mx, my, 2.1f, medDim);
                PixelDraw.SetPx(tex, Mathf.RoundToInt(mx), Mathf.RoundToInt(my), medGlint);
            }

            Sprite sp = PixelDraw.ToSprite(tex, 18f, new Vector2(0.5f, 0.5f));
            SpriteCache[key] = sp;
            return sp;
        }

        // 2. GOTHIC RITUAL CANDLE (16x24, 3 animated flame frames, ppu 18)
        public static Sprite GetAltarCandleSprite(int frame)
        {
            frame = Mod(frame, 3);
            string key = $"env_altar_candle_{frame}";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(16, 24);
            Color ironDark = PixelDraw.Hex("#1b1726"), ironMid = PixelDraw.Hex("#322c45"), ironLit = PixelDraw.Hex("#554d70");
            Color waxDark = PixelDraw.Hex("#5c162e"), waxMid = PixelDraw.Hex("#881d40");
            Color waxIvory = PixelDraw.Hex("#e8dcc8"), waxShade = PixelDraw.Hex("#c7b299");
            Color flameOuter = PixelDraw.Hex("#ef4444"), flameMid = PixelDraw.Hex("#f59e0b"), flameCore = PixelDraw.Hex("#fffbeb");

            DrawSoftOvalShadow(tex, 8f, 2.2f, 5.2f, 1.8f, 0.42f);

            // Wrought-iron candlestick foot & drip saucer
            PixelDraw.FillRect(tex, 4, 2, 8, 2, ironDark); PixelDraw.FillRect(tex, 5, 3, 6, 1, ironMid);
            PixelDraw.FillRect(tex, 7, 4, 2, 2, ironMid); PixelDraw.FillRect(tex, 4, 5, 8, 2, ironDark);
            PixelDraw.FillRect(tex, 5, 6, 6, 1, ironMid);
            PixelDraw.SetPx(tex, 5, 3, ironLit); PixelDraw.SetPx(tex, 7, 4, ironLit); PixelDraw.SetPx(tex, 5, 6, ironLit);

            // Burgundy-ivory melted candle pillar with wax drips
            PixelDraw.FillRect(tex, 5, 7, 6, 8, waxMid); PixelDraw.FillRect(tex, 9, 7, 2, 8, waxDark);
            PixelDraw.FillRect(tex, 6, 12, 4, 3, waxIvory);
            PixelDraw.FillRect(tex, 5, 13, 1, 2, waxShade); PixelDraw.FillRect(tex, 10, 12, 1, 2, waxShade);
            PixelDraw.FillRect(tex, 5, 9, 1, 4, waxIvory); PixelDraw.SetPx(tex, 5, 8, waxShade);
            PixelDraw.FillRect(tex, 9, 10, 1, 3, waxShade);
            PixelDraw.SetPx(tex, 10, 11, waxIvory); PixelDraw.SetPx(tex, 7, 11, waxIvory);

            PixelDraw.AddPixelOutline(tex, OutlineDark, 2);
            PixelDraw.FillRect(tex, 7, 15, 2, 1, PixelDraw.Hex("#140d1a"));

            // Animated flame (0=left lean, 1=tall center, 2=right lean)
            int lean = frame == 0 ? -1 : (frame == 2 ? 1 : 0);
            int topY = frame == 1 ? 22 : 21;
            PixelDraw.AddRadialGlow(tex, 7.8f + lean * 0.6f, 18.4f, 6.2f, new Color(1f, 0.48f, 0.14f, 0.36f), 1.8f);
            PixelDraw.FillEllipse(tex, 7.5f + lean * 0.35f, 17.8f, 2.1f, 2.5f, flameOuter, true);
            PixelDraw.FillRect(tex, 7 + lean, topY - 1, 2, 1, flameOuter);
            PixelDraw.SetPx(tex, 7 + lean, topY, PixelDraw.Alpha(flameOuter, 0.82f));
            PixelDraw.FillEllipse(tex, 7.5f + lean * 0.25f, 17.5f, 1.4f, 1.9f, flameMid);
            PixelDraw.SetPx(tex, 7 + lean, 19, Gold);
            PixelDraw.SetPx(tex, 7, 17, flameCore); PixelDraw.SetPx(tex, 8, 17, Gold); PixelDraw.SetPx(tex, 7, 18, flameCore);

            Sprite sp = PixelDraw.ToSprite(tex, 18f, new Vector2(0.5f, 0.12f));
            SpriteCache[key] = sp;
            return sp;
        }

        // 3. INCANDESCENT FISSURES OVERLAY (TIER 2, 144x144, ppu 18)
        public static Sprite GetAltarFissuresOverlaySprite()
        {
            const string key = "env_altar_fissures_144";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            const int S = 144;
            Texture2D tex = PixelDraw.CreateBlank(S, S);
            float cx = 72f, cy = 72f;
            Color magmaRed = PixelDraw.Hex("#dc2626"), magmaOrange = PixelDraw.Hex("#f97316");
            Color magmaWhite = new Color(1f, 0.98f, 0.92f, 1f);

            // Cracked central caldera ring
            for (int y = 0; y < S; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = 0; x < S; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r < 9f || r > 27f) continue;

                    float ang = Mathf.Atan2(dy, dx);
                    float dr = Mathf.Abs(r - (17.5f + Mathf.Sin(ang * 8f) * 1.4f + Mathf.Cos(ang * 13f + 0.7f) * 0.85f));
                    if (dr > 4.2f) continue;

                    Color c = dr < 0.85f ? magmaWhite : (dr < 1.75f ? Gold : (dr < 2.8f ? magmaOrange : magmaRed));
                    c.a = Mathf.Clamp01(dr < 1.2f ? 0.96f : Mathf.Pow(1f - dr / 4.2f, 2f) * 0.85f);
                    PixelDraw.BlendPx(tex, x, y, c);
                }
            }

            // 8 jagged radiating fissures with forked micro-cracks
            for (int k = 0; k < 8; k++)
            {
                float baseAng = k * (Mathf.PI * 0.25f) + (Mathf.PI * 0.125f);
                float dirX = Mathf.Cos(baseAng), dirY = Mathf.Sin(baseAng);
                float rStart = 17.2f, rEnd = (k & 1) == 0 ? 60.5f : 56.5f;
                Vector2 prev = new Vector2(cx + dirX * rStart, cy + dirY * rStart);

                for (int s = 1; s <= 6; s++)
                {
                    float t = s / 6f, r = Mathf.Lerp(rStart, rEnd, t);
                    float off = s == 6 ? 0f : (PixelDraw.Hash01(k * 17 + s, 404, 71) - 0.5f) * 7.5f;
                    Vector2 next = new Vector2(cx + dirX * r - dirY * off, cy + dirY * r + dirX * off);
                    DrawMoltenCrack(tex, prev, next, Mathf.Lerp(1.65f, 0.75f, t), magmaRed, magmaOrange, Gold, magmaWhite);

                    if (s == 3 || s == 4)
                    {
                        float fa = baseAng + (((k + s) & 1) == 0 ? 0.48f : -0.48f);
                        float fl = s == 3 ? 11f : 8f;
                        DrawMoltenCrack(tex, next, new Vector2(next.x + Mathf.Cos(fa) * fl, next.y + Mathf.Sin(fa) * fl), 0.78f, magmaRed, magmaOrange, Gold, magmaWhite);
                    }
                    prev = next;
                }
                PixelDraw.AddRadialGlow(tex, cx + dirX * rStart, cy + dirY * rStart, 4.6f, new Color(1f, 0.55f, 0.12f, 0.55f), 1.6f);
            }

            Sprite sp = PixelDraw.ToSprite(tex, 18f, new Vector2(0.5f, 0.5f));
            SpriteCache[key] = sp;
            return sp;
        }

        // 4. GOTHIC ECLIPSE HALO CROWN (TIER 3 OUTER LAYER, 256x256 Bilinear, ppu 30)
        public static Sprite GetAltarEclipseHaloSprite()
        {
            const string key = "env_altar_eclipse_halo_256";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            const int size = 256;
            const float cx = 128f;
            const float cy = 128f;
            const float rOuter = 111.5f;
            const float rInner = 100.5f;
            const float rMid = 106.0f;
            const float twoPi = Mathf.PI * 2f;
            const float step8 = twoPi / 8f;
            const float step32 = twoPi / 32f;

            Texture2D tex = PixelDraw.CreateBlank(size, size, FilterMode.Bilinear);

            Color purpleGlow = PixelDraw.Hex("#9333ea");
            Color crimsonRim = PixelDraw.Hex("#f43f5e");
            Color goldMain = PixelDraw.Hex("#f59e0b");
            Color paleGold = PixelDraw.Hex("#fef08a");
            Color brightViolet = PixelDraw.Hex("#d8b4fe");
            Color ivory = new Color(1.00f, 0.98f, 0.92f, 1.00f);

            for (int y = 0; y < size; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    // Keep the interior 100% transparent (zero opaque black center disk)
                    if (d < 90.0f || d > 127.4f) continue;

                    float ang = Mathf.Atan2(dy, dx);
                    if (ang < 0f) ang += twoPi;

                    // Sculpted 8-ogive gothic outer silhouette
                    float petal = Mathf.Pow(0.5f + 0.5f * Mathf.Cos(ang * 8f), 2.3f);
                    float rContour = rOuter + petal * 3.8f - 1.0f;
                    float rInnerMod = rInner + petal * 1.4f - 0.4f;

                    Color acc = Color.clear;

                    // 1. Subtle translucent amethyst-crimson sheen strictly inside the ring band
                    if (d >= rInnerMod - 1.5f && d <= rContour + 0.5f)
                    {
                        float bandT = Mathf.Clamp01((d - rInnerMod) / Mathf.Max(1f, rContour - rInnerMod));
                        float sheen = 0.045f + 0.095f * Mathf.Sin(bandT * Mathf.PI);
                        Color sheenCol = Color.Lerp(purpleGlow, Crimson, 0.45f);
                        acc = new Color(sheenCol.r, sheenCol.g, sheenCol.b, sheen);
                    }

                    // 2. 8 Major Gothic cathedral spires at k * 45 deg
                    const float majorLen = 13.0f;
                    if (d >= rContour - 1.2f && d <= rContour + majorLen + 3.2f)
                    {
                        float arc8 = EnvAltarRitualNodeSprites.FoldAngle(ang, step8) * d;
                        float outDist = d - rContour;
                        if (outDist >= -0.8f && outDist <= majorLen + 3.0f)
                        {
                            float sFrac = Mathf.Clamp01(outDist / majorLen);
                            float halfW = Mathf.Lerp(4.2f, 0.30f, Mathf.Pow(sFrac, 0.80f));
                            float edgeDist = arc8 - halfW;
                            float haloD = Mathf.Max(0f, edgeDist) + Mathf.Max(0f, outDist - majorLen);
                            if (haloD < 3.6f)
                            {
                                float hg = Mathf.Pow(1f - haloD / 3.6f, 1.9f);
                                Color hCol = Color.Lerp(purpleGlow, crimsonRim, sFrac * 0.6f);
                                acc = EnvAltarRitualNodeSprites.AlphaOver(acc, new Color(hCol.r, hCol.g, hCol.b, hg * 0.56f));
                            }
                            if (outDist <= majorLen && edgeDist < 1.1f)
                            {
                                float body = Mathf.Clamp01(1f - Mathf.Max(0f, edgeDist) / 1.1f);
                                float ridge = Mathf.Clamp01(1f - arc8 / Mathf.Max(0.55f, halfW * 0.60f));
                                Color spCol = Color.Lerp(Purple, Gold, Mathf.Pow(sFrac, 0.65f));
                                spCol = Color.Lerp(spCol, ivory, ridge * 0.48f);
                                spCol.a = body * 0.96f;
                                acc = EnvAltarRitualNodeSprites.AlphaOver(acc, spCol);
                            }
                        }
                    }

                    // 3. 8 Alternating ruby-violet minor finials at k * 45 + 22.5 deg
                    const float minorLen = 7.8f;
                    if (d >= rContour - 0.8f && d <= rContour + minorLen + 2.4f)
                    {
                        float angOff = (ang + step8 * 0.5f) % twoPi;
                        float arcOff = EnvAltarRitualNodeSprites.FoldAngle(angOff, step8) * d;
                        float outDist = d - rContour;
                        if (outDist >= -0.4f && outDist <= minorLen + 2.0f)
                        {
                            float sFrac = Mathf.Clamp01(outDist / minorLen);
                            float halfW = Mathf.Lerp(2.5f, 0.22f, Mathf.Pow(sFrac, 0.85f));
                            float edgeDist = arcOff - halfW;
                            float haloD = Mathf.Max(0f, edgeDist) + Mathf.Max(0f, outDist - minorLen);
                            if (haloD < 2.6f)
                            {
                                float hg = Mathf.Pow(1f - haloD / 2.6f, 2f);
                                acc = EnvAltarRitualNodeSprites.AlphaOver(acc, new Color(Crimson.r, Crimson.g, Crimson.b, hg * 0.48f));
                            }
                            if (outDist <= minorLen && edgeDist < 1.0f)
                            {
                                float body = Mathf.Clamp01(1f - Mathf.Max(0f, edgeDist) / 1.0f);
                                Color finCol = Color.Lerp(crimsonRim, brightViolet, sFrac * 0.52f);
                                finCol = Color.Lerp(finCol, ivory, (1f - sFrac * 0.5f) * 0.25f);
                                finCol.a = body * 0.90f;
                                acc = EnvAltarRitualNodeSprites.AlphaOver(acc, finCol);
                            }
                        }
                    }

                    // 4. Soft radiant purple-crimson outer halo hugging the sculpted contour
                    float distOut = Mathf.Abs(d - rContour);
                    if (distOut < 10.2f)
                    {
                        float g = Mathf.Pow(1f - distOut / 10.2f, 1.9f);
                        Color glowCol = Color.Lerp(purpleGlow, crimsonRim, 0.42f);
                        acc = EnvAltarRitualNodeSprites.AlphaOver(acc, new Color(glowCol.r, glowCol.g, glowCol.b, g * 0.54f));
                    }

                    // 5. Fine dual rings (gleaming gold outer rim + crimson-violet inner companion ring)
                    if (distOut < 2.45f)
                    {
                        float edge = Mathf.Clamp01(1f - distOut / 2.45f);
                        Color rim = Color.Lerp(goldMain, ivory, edge * 0.46f);
                        rim.a = edge * 0.97f;
                        acc = EnvAltarRitualNodeSprites.AlphaOver(acc, rim);
                    }

                    float distIn = Mathf.Abs(d - rInnerMod);
                    if (distIn < 1.75f)
                    {
                        float edge = Mathf.Clamp01(1f - distIn / 1.75f);
                        Color inCol = Color.Lerp(crimsonRim, paleGold, edge * 0.40f);
                        inCol.a = edge * 0.86f;
                        acc = EnvAltarRitualNodeSprites.AlphaOver(acc, inCol);
                    }

                    // 6. Double interlaced gothic filigree arches weaving between inner and outer rings
                    if (d > rInner - 2.2f && d < rOuter + 2.2f)
                    {
                        float sin8 = Mathf.Sin(ang * 8f);
                        float dw1 = Mathf.Abs(d - (rMid + sin8 * 4.35f));
                        if (dw1 < 1.55f)
                        {
                            float e1 = Mathf.Clamp01(1f - dw1 / 1.55f);
                            Color strand1 = Color.Lerp(crimsonRim, Purple, 0.42f);
                            acc = EnvAltarRitualNodeSprites.AlphaOver(acc, new Color(strand1.r, strand1.g, strand1.b, e1 * 0.78f));
                        }
                        float dw2 = Mathf.Abs(d - (rMid - sin8 * 4.35f));
                        if (dw2 < 1.45f)
                        {
                            float e2 = Mathf.Clamp01(1f - dw2 / 1.45f);
                            Color strand2 = Color.Lerp(Gold, ivory, 0.28f);
                            acc = EnvAltarRitualNodeSprites.AlphaOver(acc, new Color(strand2.r, strand2.g, strand2.b, e2 * 0.74f));
                        }
                    }

                    // 7. 8 Faceted ogive jewels & 32 fine arcane perimeter ticks along rMid
                    float radMid = Mathf.Abs(d - rMid);
                    if (radMid < 4.8f)
                    {
                        float arc8 = EnvAltarRitualNodeSprites.FoldAngle(ang, step8) * rMid;
                        if (arc8 + radMid < 4.5f)
                        {
                            float pip = Mathf.Clamp01(1f - (arc8 + radMid) / 4.5f);
                            Color jc = Color.Lerp(paleGold, ivory, 0.35f + pip * 0.55f);
                            jc.a = pip * 0.96f;
                            acc = EnvAltarRitualNodeSprites.AlphaOver(acc, jc);
                        }
                        else if (radMid < 2.4f)
                        {
                            float arc32 = EnvAltarRitualNodeSprites.FoldAngle(ang, step32) * rMid;
                            if (arc32 < 1.25f)
                            {
                                float tk = (1f - arc32 / 1.25f) * (1f - radMid / 2.4f);
                                Color tc = Color.Lerp(brightViolet, paleGold, 0.45f);
                                acc = EnvAltarRitualNodeSprites.AlphaOver(acc, new Color(tc.r, tc.g, tc.b, tk * 0.72f));
                            }
                        }
                    }

                    if (acc.a > 0.001f)
                        tex.SetPixel(x, y, acc);
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, 30f, new Vector2(0.5f, 0.5f));
            SpriteCache[key] = sp;
            return sp;
        }

        // 5. COUNTER-ROTATING INNER ECLIPSE CROWN (TIER 3 INNER LAYER, 256x256 Bilinear, ppu 34)
        // 16 fine micro-glyphs + 8 openwork luminous lunar crescents, zero opaque black disk.
        public static Sprite GetAltarInnerCrownSprite()
        {
            const string key = "env_altar_inner_crown_256";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            const int size = 256;
            const float cx = 128f;
            const float cy = 128f;
            const float rOuter = 119.5f;
            const float rInner = 106.5f;
            const float rMid = 113.0f;
            const float twoPi = Mathf.PI * 2f;
            const float step24 = twoPi / 24f;

            Texture2D tex = PixelDraw.CreateBlank(size, size, FilterMode.Bilinear);

            Color violetGlow = PixelDraw.Hex("#a855f7");
            Color brightViolet = PixelDraw.Hex("#e9d5ff");
            Color paleGold = PixelDraw.Hex("#fef08a");
            Color roseGold = Rose;
            Color ivory = new Color(1.00f, 0.98f, 0.93f, 1.00f);

            for (int y = 0; y < size; y++)
            {
                float fy = y + 0.5f;
                float dy = fy - cy;
                for (int x = 0; x < size; x++)
                {
                    float fx = x + 0.5f;
                    float dx = fx - cx;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    // Open interior so candles and dais remain completely unobstructed
                    if (d < 98.0f || d > 127.4f) continue;

                    float ang = Mathf.Atan2(dy, dx);
                    if (ang < 0f) ang += twoPi;

                    Color acc = Color.clear;

                    // 1. Delicate gossamer outer and inner containment rings
                    float dOut = Mathf.Abs(d - rOuter);
                    if (dOut < 4.2f)
                    {
                        float g = Mathf.Pow(1f - dOut / 4.2f, 2.1f);
                        acc = new Color(violetGlow.r, violetGlow.g, violetGlow.b, g * 0.30f);
                        if (dOut < 1.45f)
                        {
                            float e = 1f - dOut / 1.45f;
                            Color rc = Color.Lerp(brightViolet, ivory, e * 0.35f);
                            rc.a = e * 0.78f;
                            acc = EnvAltarRitualNodeSprites.AlphaOver(acc, rc);
                        }
                    }

                    float dIn = Mathf.Abs(d - rInner);
                    if (dIn < 4.0f)
                    {
                        float g = Mathf.Pow(1f - dIn / 4.0f, 2.1f);
                        acc = EnvAltarRitualNodeSprites.AlphaOver(acc, new Color(roseGold.r, roseGold.g, roseGold.b, g * 0.28f));
                        if (dIn < 1.35f)
                        {
                            float e = 1f - dIn / 1.35f;
                            Color ic = Color.Lerp(paleGold, ivory, e * 0.30f);
                            ic.a = e * 0.72f;
                            acc = EnvAltarRitualNodeSprites.AlphaOver(acc, ic);
                        }
                    }

                    // 2. 24 evenly spaced orbital slots: 8 openwork crescents (slot % 3 == 0) + 16 micro-glyphs
                    float radMid = d - rMid;
                    float absRadMid = Mathf.Abs(radMid);
                    if (absRadMid < 8.5f)
                    {
                        int slot = Mathf.FloorToInt((ang + step24 * 0.5f) / step24) % 24;
                        if (slot < 0) slot += 24;
                        float slotAng = slot * step24;

                        if (slot % 3 == 0)
                        {
                            // Openwork luminous lunar crescent (100% ajoure, zero dark disk)
                            float mcx = cx + Mathf.Cos(slotAng) * rMid;
                            float mcy = cy + Mathf.Sin(slotAng) * rMid;
                            EnvAltarRitualNodeSprites.EvalOpenworkCrescent(
                                fx, fy, mcx, mcy,
                                5.35f, slotAng + 0.42f, 0.38f, 0.85f,
                                out float cBody, out float cGlow);

                            if (cGlow > 0.005f)
                            {
                                acc = EnvAltarRitualNodeSprites.AlphaOver(acc, new Color(violetGlow.r, violetGlow.g, violetGlow.b, cGlow * 0.36f));
                            }
                            if (cBody > 0.005f)
                            {
                                Color cc = Color.Lerp(paleGold, ivory, 0.32f + cBody * 0.52f);
                                cc.a = cBody * 0.94f;
                                acc = EnvAltarRitualNodeSprites.AlphaOver(acc, cc);
                            }
                        }
                        else
                        {
                            // 16 fine gothic micro-glyphs (alternating 4-point star rune & twin-chevron sigil)
                            float dAng = ang - slotAng;
                            if (dAng > Mathf.PI) dAng -= twoPi;
                            else if (dAng < -Mathf.PI) dAng += twoPi;
                            float uArc = dAng * rMid;
                            float absArc = Mathf.Abs(uArc);

                            if (absArc < 5.5f && absRadMid < 5.5f)
                            {
                                float glyphSd;
                                if ((slot & 1) == 0)
                                {
                                    // Crisp 4-point gothic star + center diamond
                                    float sdV = EnvAltarRitualNodeSprites.SdSegment(uArc, radMid, 0f, -4.1f, 0f, 4.1f);
                                    float sdH = EnvAltarRitualNodeSprites.SdSegment(uArc, radMid, -3.1f, 0f, 3.1f, 0f);
                                    float sdD = (absArc + absRadMid) * 0.62f - 1.15f;
                                    glyphSd = Mathf.Min(Mathf.Min(sdV, sdH), Mathf.Max(0f, sdD));
                                }
                                else
                                {
                                    // Delicate vertical rune spine with twin gothic chevrons
                                    float sdSpine = EnvAltarRitualNodeSprites.SdSegment(uArc, radMid, 0f, -4.0f, 0f, 4.0f);
                                    float sdUp = EnvAltarRitualNodeSprites.SdSegment(absArc, radMid, 0f, 3.8f, 2.7f, 1.0f);
                                    float sdDn = EnvAltarRitualNodeSprites.SdSegment(absArc, radMid, 0f, -1.2f, 2.5f, -3.6f);
                                    glyphSd = Mathf.Min(sdSpine, Mathf.Min(sdUp, sdDn));
                                }

                                if (glyphSd < 3.0f)
                                {
                                    float gg = Mathf.Pow(1f - glyphSd / 3.0f, 2.1f);
                                    acc = EnvAltarRitualNodeSprites.AlphaOver(acc, new Color(violetGlow.r, violetGlow.g, violetGlow.b, gg * 0.34f));
                                    if (glyphSd < 1.25f)
                                    {
                                        float ge = 1f - glyphSd / 1.25f;
                                        Color gc = (slot & 1) == 0
                                            ? Color.Lerp(paleGold, ivory, ge * 0.55f)
                                            : Color.Lerp(roseGold, ivory, ge * 0.50f);
                                        gc.a = ge * 0.90f;
                                        acc = EnvAltarRitualNodeSprites.AlphaOver(acc, gc);
                                    }
                                }
                            }
                        }
                    }

                    if (acc.a > 0.001f)
                        tex.SetPixel(x, y, acc);
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, 34f, new Vector2(0.5f, 0.5f));
            SpriteCache[key] = sp;
            return sp;
        }

        // 6. SATELLITE RITUAL NODES & LEY LINES (DELEGATED TO EnvAltarRitualNodeSprites)
        public static Sprite GetSatelliteNodeOuterSprite(int tierKind)
            => EnvAltarRitualNodeSprites.GetSatelliteNodeOuterSprite(tierKind);

        public static Sprite GetSatelliteNodeInnerSprite(int tierKind)
            => EnvAltarRitualNodeSprites.GetSatelliteNodeInnerSprite(tierKind);

        public static Sprite GetLeyLineSegmentSprite()
            => EnvAltarRitualNodeSprites.GetLeyLineSegmentSprite();

        public static Sprite GetLeyEnergyPulseSprite()
            => EnvAltarRitualNodeSprites.GetLeyEnergyPulseSprite();

        // 7. PERSISTENT GROUND MEMORY MARKS (BACKWARD-COMPATIBLE FACADE)
        public static Sprite GetGroundMemorySprite(int kind, int variant)
        {
            kind = Mod(kind, 4);
            if (kind >= 1)
                return GetSatelliteNodeOuterSprite(kind - 1);

            variant = Mod(variant, 3);
            string key = $"env_altar_memory_petals_v{variant}_32";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = BuildBlackPetalsBilinear(variant);
            Sprite sp = PixelDraw.ToSprite(tex, 26f, new Vector2(0.5f, 0.5f));
            SpriteCache[key] = sp;
            return sp;
        }

        // Delicate Bilinear SDF clusters of dark obsidian-crimson rose petals bordering dais steps & nodes
        private static Texture2D BuildBlackPetalsBilinear(int variant)
        {
            const int size = 32;
            Texture2D tex = PixelDraw.CreateBlank(size, size, FilterMode.Bilinear);

            Color shadowCol = new Color(0.03f, 0.01f, 0.05f, 0.42f);
            Color obsidian = PixelDraw.Hex("#1a0612");
            Color darkBurgundy = PixelDraw.Hex("#520d28");
            Color crimsonRim = PixelDraw.Hex("#9f1239");
            Color roseGlint = PixelDraw.Hex("#e11d48");

            int count = variant == 0 ? 5 : (variant == 1 ? 6 : 4);
            for (int i = 0; i < count; i++)
            {
                float clusterAng = (i / (float)count) * Mathf.PI * 2f + variant * 1.05f;
                float dist = 3.8f + PixelDraw.Hash01(i, variant, 311) * 6.4f;
                float pcx = 16f + Mathf.Cos(clusterAng) * dist;
                float pcy = 16f + Mathf.Sin(clusterAng) * dist;
                float rot = clusterAng + 0.65f + PixelDraw.Hash01(i, variant, 353) * 1.4f;
                float cosR = Mathf.Cos(rot), sinR = Mathf.Sin(rot);
                float rx = 3.2f + PixelDraw.Hash01(i, variant, 317) * 1.6f;
                float ry = 2.0f + PixelDraw.Hash01(i, variant, 331) * 1.0f;

                int x0 = Mathf.Clamp(Mathf.FloorToInt(pcx - rx - 3f), 0, size - 1);
                int x1 = Mathf.Clamp(Mathf.CeilToInt(pcx + rx + 3f), 0, size - 1);
                int y0 = Mathf.Clamp(Mathf.FloorToInt(pcy - rx - 3f), 0, size - 1);
                int y1 = Mathf.Clamp(Mathf.CeilToInt(pcy + rx + 3f), 0, size - 1);

                for (int py = y0; py <= y1; py++)
                {
                    float fy = py + 0.5f;
                    for (int px = x0; px <= x1; px++)
                    {
                        float fx = px + 0.5f;

                        // Soft drop shadow slightly offset
                        float sdx = (fx - (pcx + 0.7f)) * cosR + (fy - (pcy - 0.7f)) * sinR;
                        float sdy = -(fx - (pcx + 0.7f)) * sinR + (fy - (pcy - 0.7f)) * cosR;
                        float sNorm = Mathf.Sqrt((sdx / (rx + 0.6f)) * (sdx / (rx + 0.6f)) + (sdy / (ry + 0.6f)) * (sdy / (ry + 0.6f)));
                        if (sNorm < 1.0f)
                        {
                            float sa = EnvAltarRitualNodeSprites.SmoothStep(1.0f, 0.35f, sNorm) * shadowCol.a;
                            PixelDraw.BlendPx(tex, px, py, new Color(shadowCol.r, shadowCol.g, shadowCol.b, sa));
                        }

                        // Curved teardrop rose petal SDF
                        float ldx = (fx - pcx) * cosR + (fy - pcy) * sinR;
                        float ldy = -(fx - pcx) * sinR + (fy - pcy) * cosR;
                        float nx = ldx / rx;
                        float taper = Mathf.Lerp(0.68f, 1.12f, Mathf.Clamp01(0.5f + nx * 0.5f));
                        float ny = ldy / (ry * taper);
                        float pDist = Mathf.Sqrt(nx * nx + ny * ny);
                        if (pDist >= 1.15f) continue;

                        float alpha = EnvAltarRitualNodeSprites.SmoothStep(1.12f, 0.72f, pDist);
                        if (alpha <= 0.005f) continue;

                        float lit = Mathf.Clamp01(0.5f + (-nx * 0.35f + ny * 0.65f) * 0.6f);
                        Color pCol = Color.Lerp(obsidian, (i & 1) == 0 ? darkBurgundy : crimsonRim, lit);
                        if (pDist > 0.62f && ny > 0.1f)
                        {
                            float rim = EnvAltarRitualNodeSprites.SmoothStep(0.62f, 0.94f, pDist);
                            pCol = Color.Lerp(pCol, roseGlint, rim * 0.48f);
                        }
                        pCol.a = alpha * 0.94f;
                        PixelDraw.BlendPx(tex, px, py, pCol);
                    }
                }
            }

            return tex;
        }

        private static void DrawMoltenCrack(Texture2D tex, Vector2 a, Vector2 b, float width, Color outerCol, Color midCol, Color hotCol, Color coreCol)
        {
            float pad = width * 2.6f + 2f, glowRad = width * 2.5f + 1.1f;
            int x0 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.x, b.x) - pad), 0, tex.width - 1), x1 = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.x, b.x) + pad), 0, tex.width - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.y, b.y) - pad), 0, tex.height - 1), y1 = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.y, b.y) + pad), 0, tex.height - 1);
            Vector2 ab = b - a;
            float lenSq = ab.x * ab.x + ab.y * ab.y;
            for (int py = y0; py <= y1; py++)
                for (int px = x0; px <= x1; px++)
                {
                    float fx = px + 0.5f, fy = py + 0.5f;
                    float t = lenSq > 0.0001f ? Mathf.Clamp01(((fx - a.x) * ab.x + (fy - a.y) * ab.y) / lenSq) : 0f;
                    float dx = fx - (a.x + ab.x * t), dy = fy - (a.y + ab.y * t), d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d >= glowRad) continue;
                    Color c = d < width * 0.42f ? coreCol
                        : (d < width * 0.85f ? hotCol
                        : (d < width * 1.45f ? PixelDraw.Alpha(midCol, 0.90f)
                        : PixelDraw.Alpha(outerCol, Mathf.Pow(1f - d / glowRad, 1.8f) * 0.72f)));
                    PixelDraw.BlendPx(tex, px, py, c);
                }
        }
    }
}
