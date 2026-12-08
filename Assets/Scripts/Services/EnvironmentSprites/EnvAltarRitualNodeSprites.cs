using UnityEngine;
using static CrimsonCampus.EnvSpriteShared;

namespace CrimsonCampus
{
    /// <summary>
    /// Cathedral-grade anti-aliased SDF sprites (FilterMode.Bilinear) for the 8 living octagonal
    /// satellite ritual nodes (outer ring + counter-rotating inner geometry) and ley lines / pulses.
    /// Zero opaque black disks, zero harsh aliased 1px strokes.
    /// </summary>
    internal static class EnvAltarRitualNodeSprites
    {
        private const float TwoPi = Mathf.PI * 2f;

        private static readonly Color DeepCrimson = PixelDraw.Hex("#be123c");
        private static readonly Color Crimson = PixelDraw.Hex("#e11d48");
        private static readonly Color HotRose = PixelDraw.Hex("#fb7185");
        private static readonly Color AmberGold = PixelDraw.Hex("#f59e0b");
        private static readonly Color RoyalGold = PixelDraw.Hex("#fde047");
        private static readonly Color PaleGold = PixelDraw.Hex("#fef08a");
        private static readonly Color Ivory = new Color(1.00f, 0.98f, 0.92f, 1.00f);
        private static readonly Color DeepPurple = PixelDraw.Hex("#7e22ce");
        private static readonly Color Amethyst = PixelDraw.Hex("#a855f7");
        private static readonly Color BrightViolet = PixelDraw.Hex("#d8b4fe");

        // =====================================================================
        // 1. SATELLITE NODE OUTER RING (128x128 Bilinear, ppu 52, tiers 0/1/2)
        // =====================================================================
        public static Sprite GetSatelliteNodeOuterSprite(int tierKind)
        {
            tierKind = Mathf.Clamp(tierKind, 0, 2);
            string key = $"env_altar_sat_outer_t{tierKind}_128";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            const int size = 128;
            const float cx = 64f;
            const float cy = 64f;
            Texture2D tex = PixelDraw.CreateBlank(size, size, FilterMode.Bilinear);

            SampleTierPalette(tierKind, out Color haloCol, out Color rimMain, out Color rimSub, out Color jewelCol, out Color spireBase);

            float rOuter = tierKind == 0 ? 46.5f : (tierKind == 1 ? 47.5f : 48.0f);
            float rInner = tierKind == 0 ? 39.0f : (tierKind == 1 ? 38.2f : 37.2f);
            float rMid = (rOuter + rInner) * 0.5f;
            float rSeal = 32.5f;

            int lobeCount = tierKind == 0 ? 4 : 8;
            float lobeAmp = tierKind == 0 ? 3.5f : (tierKind == 1 ? 3.4f : 3.8f);
            float haloWidth = tierKind == 0 ? 7.2f : (tierKind == 1 ? 8.4f : 9.4f);
            float haloAlpha = tierKind == 0 ? 0.44f : (tierKind == 1 ? 0.52f : 0.58f);
            float majorSpireLen = tierKind == 0 ? 7.2f : (tierKind == 1 ? 7.4f : 10.6f);
            float minorSpireLen = tierKind == 2 ? 6.4f : 0f;

            float stepLobe = TwoPi / lobeCount;
            const float step8 = TwoPi / 8f;
            const float step12 = TwoPi / 12f;
            const float step16 = TwoPi / 16f;
            const float step24 = TwoPi / 24f;

            for (int y = 0; y < size; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d < 26.0f || d > 63.2f) continue;

                    float ang = Mathf.Atan2(dy, dx);
                    if (ang < 0f) ang += TwoPi;

                    float petal = Mathf.Pow(0.5f + 0.5f * Mathf.Cos(ang * lobeCount), 2.2f);
                    float rContour = rOuter + petal * lobeAmp - 0.9f;
                    float rInnerMod = rInner + petal * (lobeAmp * 0.35f) - 0.3f;

                    Color acc = Color.clear;

                    // Subtle translucent luminous sheen inside the ring band only (never opaque dark)
                    if (d >= rInnerMod - 1.5f && d <= rContour + 0.5f)
                    {
                        float bandT = Mathf.Clamp01((d - rInnerMod) / Mathf.Max(1f, rContour - rInnerMod));
                        float sheen = (0.045f + 0.085f * Mathf.Sin(bandT * Mathf.PI)) * (1f + tierKind * 0.16f);
                        acc = new Color(haloCol.r, haloCol.g, haloCol.b, sheen);
                    }

                    // Gothic outer spires (4 cardinal ogives at T0, 8 petals at T1, 8 major + 8 minor imperial spires at T2)
                    if (d >= rContour - 1.2f && d <= rContour + majorSpireLen + 3.0f)
                    {
                        float phaseL = FoldAngle(ang, stepLobe);
                        float arcL = phaseL * d;
                        float outDist = d - rContour;
                        if (outDist >= -0.8f && outDist <= majorSpireLen + 2.8f)
                        {
                            float sFrac = Mathf.Clamp01(outDist / Mathf.Max(0.5f, majorSpireLen));
                            float halfW = Mathf.Lerp(tierKind == 2 ? 3.2f : 2.7f, 0.25f, Mathf.Pow(sFrac, 0.82f));
                            float edgeDist = arcL - halfW;
                            float haloD = Mathf.Max(0f, edgeDist) + Mathf.Max(0f, outDist - majorSpireLen);
                            if (haloD < 3.0f)
                            {
                                float hg = Mathf.Pow(1f - haloD / 3.0f, 1.9f);
                                acc = AlphaOver(acc, new Color(haloCol.r, haloCol.g, haloCol.b, hg * 0.55f));
                            }
                            if (outDist <= majorSpireLen && edgeDist < 1.0f)
                            {
                                float body = Mathf.Clamp01(1f - Mathf.Max(0f, edgeDist) / 1.0f);
                                float ridge = Mathf.Clamp01(1f - arcL / Mathf.Max(0.45f, halfW * 0.62f));
                                Color spCol = Color.Lerp(spireBase, jewelCol, Mathf.Pow(sFrac, 0.68f));
                                spCol = Color.Lerp(spCol, Ivory, ridge * 0.42f);
                                spCol.a = body * 0.95f;
                                acc = AlphaOver(acc, spCol);
                            }
                        }
                    }

                    // Alternating ruby-violet minor finials at Tier 2 (Eclipse Seal)
                    if (minorSpireLen > 0.1f && d >= rContour - 0.8f && d <= rContour + minorSpireLen + 2.2f)
                    {
                        float angOff = (ang + step8 * 0.5f) % TwoPi;
                        float arcOff = FoldAngle(angOff, step8) * d;
                        float outDist = d - rContour;
                        if (outDist >= -0.4f && outDist <= minorSpireLen + 1.8f)
                        {
                            float sFrac = Mathf.Clamp01(outDist / minorSpireLen);
                            float halfW = Mathf.Lerp(1.9f, 0.20f, Mathf.Pow(sFrac, 0.85f));
                            float edgeDist = arcOff - halfW;
                            float haloD = Mathf.Max(0f, edgeDist) + Mathf.Max(0f, outDist - minorSpireLen);
                            if (haloD < 2.2f)
                            {
                                float hg = Mathf.Pow(1f - haloD / 2.2f, 2f);
                                acc = AlphaOver(acc, new Color(Crimson.r, Crimson.g, Crimson.b, hg * 0.48f));
                            }
                            if (outDist <= minorSpireLen && edgeDist < 0.9f)
                            {
                                float body = Mathf.Clamp01(1f - Mathf.Max(0f, edgeDist) / 0.9f);
                                Color finCol = Color.Lerp(Crimson, BrightViolet, sFrac * 0.55f);
                                finCol = Color.Lerp(finCol, Ivory, (1f - sFrac * 0.5f) * 0.22f);
                                finCol.a = body * 0.90f;
                                acc = AlphaOver(acc, finCol);
                            }
                        }
                    }

                    // Soft radial halo around the sculpted outer contour
                    float distOut = Mathf.Abs(d - rContour);
                    if (distOut < haloWidth)
                    {
                        float g = Mathf.Pow(1f - distOut / haloWidth, 1.9f);
                        acc = AlphaOver(acc, new Color(haloCol.r, haloCol.g, haloCol.b, g * haloAlpha));
                    }

                    // Primary crisp anti-aliased outer ring
                    float rimW = tierKind == 2 ? 2.15f : 1.90f;
                    if (distOut < rimW)
                    {
                        float edge = Mathf.Clamp01(1f - distOut / rimW);
                        Color rc = Color.Lerp(rimMain, Ivory, edge * 0.40f);
                        rc.a = edge * 0.96f;
                        acc = AlphaOver(acc, rc);
                    }

                    // Concentric inner companion ring
                    float distIn = Mathf.Abs(d - rInnerMod);
                    if (distIn < 1.55f)
                    {
                        float edge = Mathf.Clamp01(1f - distIn / 1.55f);
                        Color ic = Color.Lerp(rimSub, Ivory, edge * 0.24f);
                        ic.a = edge * (tierKind == 0 ? 0.68f : 0.84f);
                        acc = AlphaOver(acc, ic);
                    }

                    // Third delicate celestial hair-ring at Tier 2
                    if (tierKind == 2)
                    {
                        float distSeal = Mathf.Abs(d - rSeal);
                        if (distSeal < 1.25f)
                        {
                            float edge = Mathf.Clamp01(1f - distSeal / 1.25f);
                            acc = AlphaOver(acc, new Color(BrightViolet.r, BrightViolet.g, BrightViolet.b, edge * 0.56f));
                        }
                    }

                    // Interlaced gothic filigree arches inside the ring band (T1 single strand, T2 double braided strands)
                    if (tierKind >= 1 && d > rInner - 2.0f && d < rOuter + 2.0f)
                    {
                        float waveAmp = tierKind == 2 ? 3.85f : 3.35f;
                        float sin8 = Mathf.Sin(ang * 8f);
                        float dw1 = Mathf.Abs(d - (rMid + sin8 * waveAmp));
                        if (dw1 < 1.35f)
                        {
                            float e1 = Mathf.Clamp01(1f - dw1 / 1.35f);
                            Color strand1 = tierKind == 2 ? Crimson : rimSub;
                            acc = AlphaOver(acc, new Color(strand1.r, strand1.g, strand1.b, e1 * 0.76f));
                        }
                        if (tierKind == 2)
                        {
                            float dw2 = Mathf.Abs(d - (rMid - sin8 * waveAmp));
                            if (dw2 < 1.30f)
                            {
                                float e2 = Mathf.Clamp01(1f - dw2 / 1.30f);
                                Color strand2 = Color.Lerp(RoyalGold, Ivory, 0.25f);
                                acc = AlphaOver(acc, new Color(strand2.r, strand2.g, strand2.b, e2 * 0.74f));
                            }
                        }
                    }

                    // Runic graduations and faceted compass diamonds along rMid
                    float radMid = Mathf.Abs(d - rMid);
                    if (radMid < 4.2f)
                    {
                        float arcJewel = FoldAngle(ang, stepLobe) * rMid;
                        float jewelSize = tierKind == 0 ? 3.1f : (tierKind == 1 ? 3.4f : 3.7f);
                        if (arcJewel + radMid < jewelSize)
                        {
                            float pip = Mathf.Clamp01(1f - (arcJewel + radMid) / jewelSize);
                            Color jc = Color.Lerp(jewelCol, Ivory, 0.35f + pip * 0.50f);
                            jc.a = pip * 0.96f;
                            acc = AlphaOver(acc, jc);
                        }
                        else if (radMid < 2.3f)
                        {
                            float tickStep = tierKind == 0 ? step12 : (tierKind == 1 ? step24 : step16);
                            float tickArc = FoldAngle(ang, tickStep) * rMid;
                            float tickW = tierKind == 0 ? 1.15f : 1.05f;
                            if (tickArc < tickW)
                            {
                                float tk = (1f - tickArc / tickW) * (1f - radMid / 2.3f);
                                Color tc = Color.Lerp(jewelCol, rimSub, 0.35f);
                                acc = AlphaOver(acc, new Color(tc.r, tc.g, tc.b, tk * 0.74f));
                            }
                        }
                    }

                    if (acc.a > 0.001f)
                        tex.SetPixel(x, y, acc);
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, 52f, new Vector2(0.5f, 0.5f));
            SpriteCache[key] = sp;
            return sp;
        }

        // =====================================================================
        // 2. SATELLITE NODE INNER GEOMETRY (128x128 Bilinear, ppu 52, tiers 0/1/2)
        // Counter-rotating star + openwork lunar crescent + radiant heart.
        // =====================================================================
        public static Sprite GetSatelliteNodeInnerSprite(int tierKind)
        {
            tierKind = Mathf.Clamp(tierKind, 0, 2);
            string key = $"env_altar_sat_inner_t{tierKind}_128";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            const int size = 128;
            const float cx = 64f;
            const float cy = 64f;
            Texture2D tex = PixelDraw.CreateBlank(size, size, FilterMode.Bilinear);

            SampleTierPalette(tierKind, out Color haloCol, out Color rimMain, out Color rimSub, out Color jewelCol, out _);

            // Precompute gothic star line segments (zero allocations in pixel loop)
            float starR = tierKind == 0 ? 29.5f : (tierKind == 1 ? 30.5f : 31.5f);
            float innerRingR = starR - 1.5f;
            int segCount = tierKind == 0 ? 8 : (tierKind == 1 ? 6 : 8);
            Vector2[] segA = new Vector2[segCount];
            Vector2[] segB = new Vector2[segCount];

            if (tierKind == 0)
            {
                // 4-pointed slender gothic diamond star (4 outer tips connected to 4 tight inner waists)
                float waistR = 9.2f;
                for (int i = 0; i < 4; i++)
                {
                    float aTip = i * (Mathf.PI * 0.5f) + Mathf.PI * 0.5f;
                    float aPrev = aTip - Mathf.PI * 0.25f;
                    float aNext = aTip + Mathf.PI * 0.25f;
                    Vector2 tip = new Vector2(cx + Mathf.Cos(aTip) * starR, cy + Mathf.Sin(aTip) * starR);
                    Vector2 wPrev = new Vector2(cx + Mathf.Cos(aPrev) * waistR, cy + Mathf.Sin(aPrev) * waistR);
                    Vector2 wNext = new Vector2(cx + Mathf.Cos(aNext) * waistR, cy + Mathf.Sin(aNext) * waistR);
                    segA[i * 2] = wPrev; segB[i * 2] = tip;
                    segA[i * 2 + 1] = tip; segB[i * 2 + 1] = wNext;
                }
            }
            else if (tierKind == 1)
            {
                // 6-pointed interlaced gothic hexagram (2 counter-oriented triangles)
                for (int t = 0; t < 2; t++)
                {
                    float offset = t * (Mathf.PI / 3f) + Mathf.PI * 0.5f;
                    for (int e = 0; e < 3; e++)
                    {
                        float a0 = offset + e * (TwoPi / 3f);
                        float a1 = offset + ((e + 1) % 3) * (TwoPi / 3f);
                        int idx = t * 3 + e;
                        segA[idx] = new Vector2(cx + Mathf.Cos(a0) * starR, cy + Mathf.Sin(a0) * starR);
                        segB[idx] = new Vector2(cx + Mathf.Cos(a1) * starR, cy + Mathf.Sin(a1) * starR);
                    }
                }
            }
            else
            {
                // 8-pointed imperial octagram (2 interlaced squares rotated 45 deg)
                for (int sq = 0; sq < 2; sq++)
                {
                    float offset = sq * (Mathf.PI * 0.25f);
                    for (int e = 0; e < 4; e++)
                    {
                        float a0 = offset + e * (Mathf.PI * 0.5f);
                        float a1 = offset + ((e + 1) % 4) * (Mathf.PI * 0.5f);
                        int idx = sq * 4 + e;
                        segA[idx] = new Vector2(cx + Mathf.Cos(a0) * starR, cy + Mathf.Sin(a0) * starR);
                        segB[idx] = new Vector2(cx + Mathf.Cos(a1) * starR, cy + Mathf.Sin(a1) * starR);
                    }
                }
            }

            float crescentR = tierKind == 0 ? 11.2f : (tierKind == 1 ? 12.6f : 13.8f);
            float crescentAngle = 0.58f;
            float step8 = TwoPi / 8f;

            for (int y = 0; y < size; y++)
            {
                float fy = y + 0.5f;
                float dy = fy - cy;
                for (int x = 0; x < size; x++)
                {
                    float fx = x + 0.5f;
                    float dx = fx - cx;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > starR + 6.5f) continue;

                    Color acc = Color.clear;

                    // 1. Soft radiant center aura (translucent, never opaque black)
                    if (d < 22f)
                    {
                        float cg = Mathf.Pow(1f - d / 22f, 2.2f);
                        acc = new Color(haloCol.r, haloCol.g, haloCol.b, cg * (0.26f + tierKind * 0.06f));
                    }

                    // 2. Fine hairline containment circle linking the star tips
                    float distRing = Mathf.Abs(d - innerRingR);
                    if (distRing < 3.0f)
                    {
                        float rg = Mathf.Pow(1f - distRing / 3.0f, 2f);
                        acc = AlphaOver(acc, new Color(haloCol.r, haloCol.g, haloCol.b, rg * 0.28f));
                        if (distRing < 1.2f)
                        {
                            float re = 1f - distRing / 1.2f;
                            acc = AlphaOver(acc, new Color(rimSub.r, rimSub.g, rimSub.b, re * 0.64f));
                        }
                    }

                    // 3. Analytical SDF gothic star strokes (crisp anti-aliased glowing lines)
                    float minSegD = 999f;
                    for (int s = 0; s < segCount; s++)
                    {
                        float sd = SdSegment(fx, fy, segA[s].x, segA[s].y, segB[s].x, segB[s].y);
                        if (sd < minSegD) minSegD = sd;
                    }
                    if (minSegD < 4.4f)
                    {
                        float sg = Mathf.Pow(1f - minSegD / 4.4f, 2.1f);
                        acc = AlphaOver(acc, new Color(haloCol.r, haloCol.g, haloCol.b, sg * 0.44f));
                        if (minSegD < 1.55f)
                        {
                            float se = Mathf.Clamp01(1f - minSegD / 1.55f);
                            Color sc = Color.Lerp(rimMain, Ivory, se * 0.48f);
                            sc.a = se * 0.94f;
                            acc = AlphaOver(acc, sc);
                        }
                    }

                    // 4. Openwork luminous lunar crescent (100% ajoure, zero black fill!)
                    if (d < crescentR + 5.5f)
                    {
                        EvalOpenworkCrescent(fx, fy, cx, cy, crescentR, crescentAngle, 0.38f, 0.86f, out float cBody, out float cGlow);
                        if (cGlow > 0.005f)
                        {
                            acc = AlphaOver(acc, new Color(jewelCol.r, jewelCol.g, jewelCol.b, cGlow * 0.34f));
                        }
                        if (cBody > 0.005f)
                        {
                            Color cc = Color.Lerp(jewelCol, Ivory, 0.35f + cBody * 0.45f);
                            cc.a = cBody * 0.92f;
                            acc = AlphaOver(acc, cc);
                        }
                    }

                    // 5. Tier 2 subtle 8-fold celestial micro-sparks around r = 21.5px
                    if (tierKind == 2 && d > 17.5f && d < 25.5f)
                    {
                        float ang = Mathf.Atan2(dy, dx);
                        if (ang < 0f) ang += TwoPi;
                        float arc8 = FoldAngle(ang + step8 * 0.5f, step8) * 21.5f;
                        float rad21 = Mathf.Abs(d - 21.5f);
                        float dPip = arc8 + rad21;
                        if (dPip < 2.6f)
                        {
                            float p = 1f - dPip / 2.6f;
                            Color pc = Color.Lerp(BrightViolet, Ivory, p * 0.65f);
                            pc.a = p * 0.88f;
                            acc = AlphaOver(acc, pc);
                        }
                    }

                    // 6. Radiant diamond heart at the center (4-point star glint)
                    float ax = Mathf.Abs(dx);
                    float ay = Mathf.Abs(dy);
                    float starCore = (ax + ay) * 0.82f + Mathf.Min(ax, ay) * 0.65f;
                    float coreSize = tierKind == 2 ? 6.8f : (tierKind == 1 ? 6.0f : 5.2f);
                    if (starCore < coreSize)
                    {
                        float k = Mathf.Pow(1f - starCore / coreSize, 1.45f);
                        Color hc = Color.Lerp(jewelCol, Ivory, 0.45f + k * 0.55f);
                        hc.a = Mathf.Clamp01(k * 1.15f);
                        acc = AlphaOver(acc, hc);
                    }

                    if (acc.a > 0.001f)
                        tex.SetPixel(x, y, acc);
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, 52f, new Vector2(0.5f, 0.5f));
            SpriteCache[key] = sp;
            return sp;
        }

        // =====================================================================
        // 3. LEY LINE SEGMENT (96x16 Bilinear, ppu 24, pivot (0.0f, 0.5f))
        // Smooth glowing energy vein connecting dais rim to satellite node.
        // =====================================================================
        public static Sprite GetLeyLineSegmentSprite()
        {
            const string key = "env_altar_ley_line_96x16";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            const int w = 96;
            const int h = 16;
            const float cy = h * 0.5f;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Bilinear);

            for (int y = 0; y < h; y++)
            {
                float dy = (y + 0.5f) - cy;
                float ay = Mathf.Abs(dy);
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w;
                    // Smooth anchor fade at both ends (zero harsh rectangle seam)
                    float endFade = SmoothStep(0.00f, 0.09f, u) * SmoothStep(1.00f, 0.89f, u);
                    if (endFade <= 0.001f) continue;

                    Color acc = Color.clear;

                    // Soft crimson-purple ambient channel glow
                    if (ay < 7.4f)
                    {
                        float g = Mathf.Pow(1f - ay / 7.4f, 2.05f);
                        Color auraCol = Color.Lerp(DeepPurple, Crimson, 0.55f + 0.25f * Mathf.Sin(u * TwoPi * 2f));
                        acc = new Color(auraCol.r, auraCol.g, auraCol.b, g * 0.48f * endFade);
                    }

                    // Dual gently braided filigree energy strands
                    float wave = Mathf.Sin(u * TwoPi * 3.0f) * 2.15f;
                    float dStrand1 = Mathf.Abs(dy - wave);
                    if (dStrand1 < 1.35f)
                    {
                        float e1 = 1f - dStrand1 / 1.35f;
                        Color s1 = Color.Lerp(Amethyst, HotRose, 0.50f);
                        acc = AlphaOver(acc, new Color(s1.r, s1.g, s1.b, e1 * 0.56f * endFade));
                    }
                    float dStrand2 = Mathf.Abs(dy + wave);
                    if (dStrand2 < 1.35f)
                    {
                        float e2 = 1f - dStrand2 / 1.35f;
                        Color s2 = Color.Lerp(HotRose, RoyalGold, 0.55f);
                        acc = AlphaOver(acc, new Color(s2.r, s2.g, s2.b, e2 * 0.52f * endFade));
                    }

                    // Incandescent core filament with subtle harmonic beading
                    float bead = 0.84f + 0.16f * Mathf.Cos(u * TwoPi * 6.0f);
                    float coreW = 1.85f * bead;
                    if (ay < coreW)
                    {
                        float c = Mathf.Clamp01(1f - ay / coreW);
                        Color coreCol = Color.Lerp(HotRose, PaleGold, Mathf.Pow(c, 0.7f));
                        coreCol = Color.Lerp(coreCol, Ivory, Mathf.Pow(c, 2.2f) * 0.72f);
                        coreCol.a = c * 0.94f * endFade;
                        acc = AlphaOver(acc, coreCol);
                    }

                    if (acc.a > 0.001f)
                        tex.SetPixel(x, y, acc);
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, 24f, new Vector2(0.0f, 0.5f));
            SpriteCache[key] = sp;
            return sp;
        }

        // =====================================================================
        // 4. LEY ENERGY PULSE (32x16 Bilinear, ppu 24, pivot (0.5f, 0.5f))
        // Elongated luminous comet spark oriented with bright head toward +X.
        // =====================================================================
        public static Sprite GetLeyEnergyPulseSprite()
        {
            const string key = "env_altar_ley_pulse_32x16";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            const int w = 32;
            const int h = 16;
            const float headX = 22.5f;
            const float cy = h * 0.5f;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Bilinear);

            for (int y = 0; y < h; y++)
            {
                float dy = (y + 0.5f) - cy;
                float ay = Mathf.Abs(dy);
                for (int x = 0; x < w; x++)
                {
                    float fx = x + 0.5f;
                    float dx = fx - headX;

                    // Asymmetric teardrop: sharp glowing head toward +X, graceful tapering tail toward -X
                    float rx = dx >= 0f ? 6.8f : 19.5f;
                    float nx = dx / rx;
                    float tailTaper = dx < 0f ? Mathf.Lerp(1.0f, 0.28f, Mathf.Clamp01(-dx / 19.5f)) : 1.0f;
                    float ny = dy / (5.8f * tailTaper);
                    float ell = Mathf.Sqrt(nx * nx + ny * ny);
                    if (ell >= 1.15f) continue;

                    Color acc = Color.clear;

                    // Soft rose-gold outer bloom
                    if (ell < 1.12f)
                    {
                        float g = Mathf.Pow(Mathf.Clamp01(1f - ell / 1.12f), 1.85f);
                        Color halo = Color.Lerp(Crimson, AmberGold, 0.45f + 0.35f * Mathf.Clamp01(1f - Mathf.Abs(nx)));
                        acc = new Color(halo.r, halo.g, halo.b, g * 0.72f);
                    }

                    // Elongated incandescent core streak
                    float coreEll = Mathf.Sqrt((dx / (dx >= 0f ? 3.8f : 12.5f)) * (dx / (dx >= 0f ? 3.8f : 12.5f)) + (dy / (2.3f * tailTaper)) * (dy / (2.3f * tailTaper)));
                    if (coreEll < 1.0f)
                    {
                        float c = Mathf.Pow(1f - coreEll, 1.35f);
                        Color coreCol = Color.Lerp(RoyalGold, Ivory, c * 0.85f);
                        coreCol.a = Mathf.Clamp01(c * 1.15f);
                        acc = AlphaOver(acc, coreCol);
                    }

                    // Crisp 4-point star glint at the leading head
                    float hDist = (Mathf.Abs(dx) * 0.78f + ay * 0.92f) + Mathf.Min(Mathf.Abs(dx), ay) * 0.55f;
                    if (hDist < 4.6f)
                    {
                        float spk = Mathf.Pow(1f - hDist / 4.6f, 1.6f);
                        acc = AlphaOver(acc, new Color(Ivory.r, Ivory.g, Ivory.b, spk * 0.96f));
                    }

                    if (acc.a > 0.001f)
                        tex.SetPixel(x, y, acc);
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, 24f, new Vector2(0.5f, 0.5f));
            SpriteCache[key] = sp;
            return sp;
        }

        // =====================================================================
        // SHARED SDF UTILITIES (REUSED BY EnvAltarEvolutionSprites)
        // =====================================================================
        internal static Color AlphaOver(Color dst, Color src)
        {
            if (src.a <= 0.0001f) return dst;
            if (dst.a <= 0.0001f) return src;
            float invA = 1f - src.a;
            float outA = src.a + dst.a * invA;
            if (outA <= 0.0001f) return Color.clear;
            return new Color(
                (src.r * src.a + dst.r * dst.a * invA) / outA,
                (src.g * src.a + dst.g * dst.a * invA) / outA,
                (src.b * src.a + dst.b * dst.a * invA) / outA,
                outA);
        }

        internal static float SmoothStep(float e0, float e1, float x)
        {
            float u = Mathf.Clamp01((x - e0) / (Mathf.Abs(e1 - e0) < 0.0001f ? 0.0001f : (e1 - e0)));
            return u * u * (3f - 2f * u);
        }

        internal static float FoldAngle(float ang, float step)
        {
            float m = (ang + step * 0.5f) % step;
            if (m < 0f) m += step;
            return Mathf.Abs(m - step * 0.5f);
        }

        internal static float SdSegment(float px, float py, float ax, float ay, float bx, float by)
        {
            float pax = px - ax;
            float pay = py - ay;
            float bax = bx - ax;
            float bay = by - ay;
            float lenSq = bax * bax + bay * bay;
            float h = lenSq > 0.0001f ? Mathf.Clamp01((pax * bax + pay * bay) / lenSq) : 0f;
            float dx = pax - bax * h;
            float dy = pay - bay * h;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>
        /// Evaluates an openwork (ajoure) luminous lunar crescent via boolean SDF difference.
        /// Produces crisp anti-aliased crescent body + soft glow, with 100% transparent cutout (zero black fill).
        /// </summary>
        internal static void EvalOpenworkCrescent(
            float px, float py,
            float cx, float cy,
            float r, float angleRad,
            float occOffsetRatio, float occRadiusRatio,
            out float body, out float glow)
        {
            float dMain = Mathf.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy)) - r;
            float ox = cx + Mathf.Cos(angleRad) * (r * occOffsetRatio);
            float oy = cy + Mathf.Sin(angleRad) * (r * occOffsetRatio);
            float occR = r * occRadiusRatio;
            float dOcc = Mathf.Sqrt((px - ox) * (px - ox) + (py - oy) * (py - oy)) - occR;

            float sd = Mathf.Max(dMain, -dOcc);
            body = SmoothStep(1.05f, -0.35f, sd);
            glow = sd <= 0f ? 1f : (sd < 3.6f ? Mathf.Pow(1f - sd / 3.6f, 2.0f) : 0f);
        }

        private static void SampleTierPalette(
            int tierKind,
            out Color haloCol,
            out Color rimMain,
            out Color rimSub,
            out Color jewelCol,
            out Color spireBase)
        {
            if (tierKind == 0)
            {
                haloCol = Crimson;
                rimMain = HotRose;
                rimSub = AmberGold;
                jewelCol = PaleGold;
                spireBase = DeepCrimson;
            }
            else if (tierKind == 1)
            {
                haloCol = Crimson;
                rimMain = RoyalGold;
                rimSub = HotRose;
                jewelCol = PaleGold;
                spireBase = Crimson;
            }
            else
            {
                haloCol = Amethyst;
                rimMain = RoyalGold;
                rimSub = BrightViolet;
                jewelCol = PaleGold;
                spireBase = DeepPurple;
            }
        }
    }
}
