using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Charm aura ring sprite.
    /// </summary>
    internal static class VfxCharmAuraSprites
    {
        private static Dictionary<string, Sprite> SpriteCache { get { return VfxSpriteCache.Sprites; } }
        private static Dictionary<string, Texture2D> TextureCache { get { return VfxSpriteCache.Textures; } }

        private const int AuraPowerSteps = 20;

        /// <summary>
        /// Ornate 128x128 translucent charm aura ring with subtle glowing edge,
        /// inner dotted rune-ring ticks, and soft radial sheen.
        /// ppu = 64f, pivot (0.5, 0.5) so localScale = Vector3.one * radius matches world radius 1:1.
        /// </summary>
        public static Sprite GetCharmAuraSprite(bool bloodMoon)
        {
            return GetCharmAuraSprite(bloodMoon ? 1f : 0f);
        }

        /// <summary>
        /// Progressive 256x256 charm aura sprite evolving in both color AND shape/design:
        /// - power01 = 0.00 : Simple clean sapphire-blue ring (minimal conversion power)
        /// - power01 = 0.25 : Indigo-violet double ring with 4 cardinal diamonds &amp; delicate ticks
        /// - power01 = 0.50 : Purple-magenta 8-petal Gothic ring with 8 jewels &amp; filigree arch
        /// - power01 = 0.75 : Crimson with gold runes, 8 Gothic crown spikes &amp; braided arches
        /// - power01 = 1.00 : Imperial Red &amp; Gold 16-point Gothic crown, triple rings, braided filigree &amp; sunburst
        /// ppu = 108f (= rOuter), pivot (0.5, 0.5) so localScale = Vector3.one * radius matches world radius 1:1.
        /// </summary>
        public static Sprite GetCharmAuraSprite(float power01)
        {
            int step = Mathf.RoundToInt(Mathf.Clamp01(power01) * AuraPowerSteps);
            string cacheKey = "charm_aura_p" + step;
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            float t = step / (float)AuraPowerSteps;

            const int size = 256;
            const float cx = size * 0.5f;
            const float cy = size * 0.5f;
            const float rOuter = 108.0f;
            const float rInner = 94.5f;
            const float rRune = 101.25f;
            const float rInner2 = 86.0f;

            Texture2D tex = PixelDraw.CreateBlank(size, size, FilterMode.Bilinear);

            SampleCharmAuraPalette(t, out Color fillTint, out Color rimMain, out Color rimGlow, out Color runeCol, out Color accentRed);

            // Progressive design & shape activation weights (all 0 at t = 0 -> simple pure blue circle)
            float innerRingW = SmoothStep(0.10f, 0.28f, t);
            float cardPipW = SmoothStep(0.12f, 0.28f, t);
            float ticks16W = SmoothStep(0.14f, 0.34f, t);
            float diagPipW = SmoothStep(0.32f, 0.52f, t);
            float ticks32W = SmoothStep(0.36f, 0.58f, t);
            float shapeW = SmoothStep(0.26f, 0.88f, t);
            float arch1W = SmoothStep(0.34f, 0.66f, t);
            float majorSpikeW = SmoothStep(0.52f, 0.92f, t);
            float thirdRingW = SmoothStep(0.60f, 0.88f, t);
            float arch2W = SmoothStep(0.66f, 0.94f, t);
            float raysW = SmoothStep(0.66f, 1.00f, t);
            float minorSpikeW = SmoothStep(0.76f, 1.00f, t);
            float goldBlend = SmoothStep(0.74f, 1.00f, t);

            float sheenBase = Mathf.Lerp(0.032f, 0.055f, t);
            float sheenRim = Mathf.Lerp(0.085f, 0.185f, t);
            float haloWidth = Mathf.Lerp(5.8f, 11.5f, t);
            float haloAlpha = Mathf.Lerp(0.36f, 0.72f, t);
            float rimWidth = Mathf.Lerp(2.15f, 3.15f, t);
            float rimAlpha = Mathf.Lerp(0.86f, 0.98f, t);
            float majorSpikeLen = majorSpikeW * 13.8f;
            float minorSpikeLen = minorSpikeW * 8.2f;

            const float twoPi = Mathf.PI * 2f;
            const float step4 = twoPi / 4f;
            const float step8 = twoPi / 8f;
            const float step16 = twoPi / 16f;
            const float step32 = twoPi / 32f;

            for (int y = 0; y < size; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > 127.2f) continue;

                    float ang = Mathf.Atan2(dy, dx);
                    if (ang < 0f) ang += twoPi;

                    // Evolving outer silhouette: pure circle at t=0 -> sculpted 8-lobe Gothic ogive at high t
                    float cos8 = Mathf.Cos(ang * 8f);
                    float petal = Mathf.Pow(0.5f + 0.5f * cos8, 2.2f);
                    float rContour = rOuter + shapeW * (petal * 3.8f - 1.2f);

                    Color acc = Color.clear;

                    // 1. Soft radial interior wash + imperial sunburst rays at high power
                    if (d < rContour)
                    {
                        float norm = d / rContour;
                        float sheen = sheenBase + sheenRim * Mathf.Pow(norm, Mathf.Lerp(3.0f, 2.4f, t));
                        acc = new Color(fillTint.r, fillTint.g, fillTint.b, sheen);

                        if (raysW > 0.001f && norm > 0.42f)
                        {
                            float beam = Mathf.Pow(0.5f + 0.5f * Mathf.Cos(ang * 16f), 4.2f);
                            float radialFade = SmoothStep(0.42f, 0.90f, norm) * (1f - SmoothStep(0.95f, 1.0f, norm));
                            float rayA = raysW * beam * radialFade * 0.20f;
                            if (rayA > 0.002f)
                            {
                                Color rayCol = Color.Lerp(accentRed, rimMain, 0.30f);
                                acc = AlphaOver(acc, new Color(rayCol.r, rayCol.g, rayCol.b, rayA));
                            }
                        }
                    }

                    // 2. Outer Gothic crown spikes (8 major spires from t>=0.52, +8 crimson-ruby minor finials from t>=0.76)
                    if (majorSpikeLen > 0.2f && d >= rContour - 1.5f && d <= rContour + majorSpikeLen + 3.5f)
                    {
                        float phase8 = Mathf.Abs(((ang + step8 * 0.5f) % step8) - step8 * 0.5f);
                        float arc8 = phase8 * d;
                        float outDist = d - rContour;

                        if (outDist >= -1.0f && outDist <= majorSpikeLen + 3.0f)
                        {
                            float sFrac = Mathf.Clamp01(outDist / Mathf.Max(0.5f, majorSpikeLen));
                            float halfW = Mathf.Lerp(4.5f, 0.35f, Mathf.Pow(sFrac, 0.82f));
                            float edgeDist = arc8 - halfW;

                            if (outDist <= majorSpikeLen + 2.5f && edgeDist < 3.8f)
                            {
                                // Rich fiery crimson halo behind each spike
                                float haloD = Mathf.Max(0f, edgeDist) + Mathf.Max(0f, outDist - majorSpikeLen);
                                if (haloD < 4.0f)
                                {
                                    float hg = Mathf.Pow(1f - haloD / 4.0f, 1.85f) * majorSpikeW;
                                    acc = AlphaOver(acc, new Color(accentRed.r, accentRed.g, accentRed.b, hg * 0.64f));
                                }

                                // Crisp Gothic spire: crimson base transitioning into gleaming gold tip at max
                                if (outDist <= majorSpikeLen && edgeDist < 1.1f)
                                {
                                    float body = Mathf.Clamp01(1f - Mathf.Max(0f, edgeDist) / 1.1f);
                                    float ridge = Mathf.Clamp01(1f - arc8 / Mathf.Max(0.6f, halfW * 0.65f));
                                    Color baseCol = Color.Lerp(rimMain, accentRed, goldBlend * 0.65f * (1f - sFrac));
                                    Color tipCol = Color.Lerp(rimMain, runeCol, 0.55f);
                                    Color spCol = Color.Lerp(baseCol, tipCol, Mathf.Pow(sFrac, 0.7f));
                                    spCol = Color.Lerp(spCol, Color.white, ridge * 0.38f);
                                    spCol.a = body * majorSpikeW * 0.96f;
                                    acc = AlphaOver(acc, spCol);
                                }
                            }
                        }
                    }

                    if (minorSpikeLen > 0.2f && d >= rContour - 1.0f && d <= rContour + minorSpikeLen + 2.5f)
                    {
                        // Offset by half of step8 (22.5 deg) — ruby-crimson finials alternating with the gold major spires
                        float angOff = (ang + step8 * 0.5f) % twoPi;
                        float phase8Off = Mathf.Abs(((angOff + step8 * 0.5f) % step8) - step8 * 0.5f);
                        float arcOff = phase8Off * d;
                        float outDist = d - rContour;

                        if (outDist >= -0.5f && outDist <= minorSpikeLen + 2.0f)
                        {
                            float sFrac = Mathf.Clamp01(outDist / Mathf.Max(0.5f, minorSpikeLen));
                            float halfW = Mathf.Lerp(2.7f, 0.25f, Mathf.Pow(sFrac, 0.85f));
                            float edgeDist = arcOff - halfW;
                            float haloD = Mathf.Max(0f, edgeDist) + Mathf.Max(0f, outDist - minorSpikeLen);
                            if (haloD < 2.8f)
                            {
                                float hg = Mathf.Pow(1f - haloD / 2.8f, 2f) * minorSpikeW;
                                acc = AlphaOver(acc, new Color(accentRed.r, accentRed.g, accentRed.b, hg * 0.55f));
                            }
                            if (outDist <= minorSpikeLen && edgeDist < 1.0f)
                            {
                                float body = Mathf.Clamp01(1f - Mathf.Max(0f, edgeDist) / 1.0f);
                                Color finCol = Color.Lerp(accentRed, rimMain, sFrac * 0.35f);
                                finCol = Color.Lerp(finCol, Color.white, (1f - sFrac * 0.5f) * 0.20f);
                                finCol.a = body * minorSpikeW * 0.92f;
                                acc = AlphaOver(acc, finCol);
                            }
                        }
                    }

                    // 3. Soft outer glow halo hugging the evolving contour (fiery ruby-crimson at high/max)
                    float distOuter = Mathf.Abs(d - rContour);
                    if (distOuter < haloWidth)
                    {
                        float g = Mathf.Pow(1f - distOuter / haloWidth, 1.85f);
                        acc = AlphaOver(acc, new Color(rimGlow.r, rimGlow.g, rimGlow.b, g * haloAlpha));
                    }

                    // 4. Crisp glowing primary outer border (dual-tone red-kissed gold at max)
                    if (distOuter < rimWidth)
                    {
                        float edge = Mathf.Clamp01(1f - distOuter / rimWidth);
                        Color rim = Color.Lerp(rimMain, Color.white, edge * 0.34f);
                        rim.a = edge * rimAlpha;
                        acc = AlphaOver(acc, rim);
                    }

                    // 5. Inner concentric ring (crimson-tinted inner ring contrasting with gold border at max)
                    if (innerRingW > 0.001f)
                    {
                        float rInnerMod = rInner + shapeW * (petal * 1.4f - 0.5f);
                        float distInner = Mathf.Abs(d - rInnerMod);
                        if (distInner < 1.65f)
                        {
                            float edge = Mathf.Clamp01(1f - distInner / 1.65f);
                            Color innerCol = Color.Lerp(runeCol, accentRed, goldBlend * 0.72f);
                            acc = AlphaOver(acc, new Color(innerCol.r, innerCol.g, innerCol.b, edge * innerRingW * Mathf.Lerp(0.58f, 0.78f, goldBlend)));
                        }
                    }

                    // 6. Third fine arcane seal ring (luminous crimson-gold seal at Tier 4-5)
                    if (thirdRingW > 0.001f)
                    {
                        float distInner2 = Mathf.Abs(d - rInner2);
                        if (distInner2 < 1.35f)
                        {
                            float edge = Mathf.Clamp01(1f - distInner2 / 1.35f);
                            Color sealCol = Color.Lerp(accentRed, runeCol, 0.35f);
                            acc = AlphaOver(acc, new Color(sealCol.r, sealCol.g, sealCol.b, edge * thirdRingW * 0.56f));
                        }
                    }

                    // 7. Interlaced Gothic filigree arches (at max: one strand Crimson Red, counter-strand Royal Gold!)
                    if (arch1W > 0.001f && d > rInner - 2f && d < rOuter + 2f)
                    {
                        float sin8 = Mathf.Sin(ang * 8f);
                        float rWave1 = rRune + sin8 * 4.3f;
                        float dw1 = Mathf.Abs(d - rWave1);
                        if (dw1 < 1.55f)
                        {
                            float e1 = Mathf.Clamp01(1f - dw1 / 1.55f);
                            Color archCol = Color.Lerp(Color.Lerp(rimMain, runeCol, 0.60f), accentRed, goldBlend * 0.85f);
                            acc = AlphaOver(acc, new Color(archCol.r, archCol.g, archCol.b, e1 * arch1W * Mathf.Lerp(0.54f, 0.78f, goldBlend)));
                        }

                        if (arch2W > 0.001f)
                        {
                            float rWave2 = rRune - sin8 * 4.3f;
                            float dw2 = Mathf.Abs(d - rWave2);
                            if (dw2 < 1.45f)
                            {
                                float e2 = Mathf.Clamp01(1f - dw2 / 1.45f);
                                Color archCol2 = Color.Lerp(runeCol, Color.white, 0.22f);
                                acc = AlphaOver(acc, new Color(archCol2.r, archCol2.g, archCol2.b, e2 * arch2W * 0.66f));
                            }
                        }
                    }

                    // 8. Runic ticks (16 -> 32) and compass diamond jewels (4 cardinal -> 8 ornate gems)
                    float radRune = Mathf.Abs(d - rRune);
                    if (cardPipW > 0.001f && radRune < 5.5f)
                    {
                        float phase4 = Mathf.Abs(((ang + step4 * 0.5f) % step4) - step4 * 0.5f);
                        float arc4 = phase4 * rRune;
                        float phase8 = Mathf.Abs(((ang + step8 * 0.5f) % step8) - step8 * 0.5f);
                        float arc8 = phase8 * rRune;

                        bool isCardinal = arc4 < arc8 + 0.5f;
                        float pipW = isCardinal ? cardPipW : diagPipW;
                        float pipSize = Mathf.Lerp(3.2f, 4.8f, t);

                        if (pipW > 0.001f && (arc8 + radRune) < pipSize)
                        {
                            float pip = Mathf.Clamp01(1f - (arc8 + radRune) / pipSize);
                            Color pipCol = Color.Lerp(runeCol, Color.white, 0.35f + pip * 0.45f);
                            pipCol.a = pip * pipW * 0.94f;
                            acc = AlphaOver(acc, pipCol);
                        }
                        else if (ticks16W > 0.001f && radRune < 2.6f)
                        {
                            float phase16 = Mathf.Abs(((ang + step16 * 0.5f) % step16) - step16 * 0.5f);
                            float arc16 = phase16 * rRune;
                            float phase32 = Mathf.Abs(((ang + step32 * 0.5f) % step32) - step32 * 0.5f);
                            float arc32 = phase32 * rRune;

                            bool isMainTick = arc16 < arc32 + 0.5f;
                            float tickW = isMainTick ? ticks16W : ticks32W;
                            if (tickW > 0.001f && arc32 < 1.55f && radRune < 2.35f)
                            {
                                float dot = (1f - arc32 / 1.55f) * (1f - radRune / 2.35f);
                                acc = AlphaOver(acc, new Color(runeCol.r, runeCol.g, runeCol.b, dot * tickW * 0.68f));
                            }
                        }
                    }

                    if (acc.a > 0.001f)
                        tex.SetPixel(x, y, acc);
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, rOuter, new Vector2(0.5f, 0.5f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            return sp;
        }

        private static float SmoothStep(float e0, float e1, float x)
        {
            float u = Mathf.Clamp01((x - e0) / Mathf.Max(0.0001f, e1 - e0));
            return u * u * (3f - 2f * u);
        }

        private static void SampleCharmAuraPalette(float t, out Color fillTint, out Color rimMain, out Color rimGlow, out Color runeCol, out Color accentRed)
        {
            // 5 stops: 0.00 Blue -> 0.25 Indigo/Violet -> 0.50 Magenta -> 0.78 Deep Crimson+Gold -> 1.00 Imperial Red & Gold
            if (t <= 0.25f)
            {
                float k = t / 0.25f;
                fillTint = Color.Lerp(PixelDraw.Hex("#2563eb"), PixelDraw.Hex("#4f46e5"), k);
                rimGlow = Color.Lerp(PixelDraw.Hex("#38bdf8"), PixelDraw.Hex("#818cf8"), k);
                rimMain = Color.Lerp(PixelDraw.Hex("#60a5fa"), PixelDraw.Hex("#a78bfa"), k);
                runeCol = Color.Lerp(PixelDraw.Hex("#bae6fd"), PixelDraw.Hex("#ddd6fe"), k);
                accentRed = rimGlow;
            }
            else if (t <= 0.50f)
            {
                float k = (t - 0.25f) / 0.25f;
                fillTint = Color.Lerp(PixelDraw.Hex("#4f46e5"), PixelDraw.Hex("#be185d"), k);
                rimGlow = Color.Lerp(PixelDraw.Hex("#818cf8"), PixelDraw.Hex("#ec4899"), k);
                rimMain = Color.Lerp(PixelDraw.Hex("#a78bfa"), PixelDraw.Hex("#f472b6"), k);
                runeCol = Color.Lerp(PixelDraw.Hex("#ddd6fe"), PixelDraw.Hex("#fbcfe8"), k);
                accentRed = rimGlow;
            }
            else if (t <= 0.78f)
            {
                float k = (t - 0.50f) / 0.28f;
                fillTint = Color.Lerp(PixelDraw.Hex("#be185d"), PixelDraw.Hex("#b91c1c"), k);
                rimGlow = Color.Lerp(PixelDraw.Hex("#ec4899"), PixelDraw.Hex("#ef1d42"), k);
                rimMain = Color.Lerp(PixelDraw.Hex("#f472b6"), PixelDraw.Hex("#f43f5e"), k);
                runeCol = Color.Lerp(PixelDraw.Hex("#fbcfe8"), PixelDraw.Hex("#fcd34d"), k);
                accentRed = Color.Lerp(PixelDraw.Hex("#ec4899"), PixelDraw.Hex("#ef1d42"), k);
            }
            else
            {
                float k = (t - 0.78f) / 0.22f;
                fillTint = Color.Lerp(PixelDraw.Hex("#b91c1c"), PixelDraw.Hex("#dc2626"), k);
                rimGlow = PixelDraw.Hex("#ef1d42");
                rimMain = Color.Lerp(PixelDraw.Hex("#f43f5e"), PixelDraw.Hex("#fbbf24"), k);
                runeCol = Color.Lerp(PixelDraw.Hex("#fcd34d"), PixelDraw.Hex("#fef08a"), k);
                accentRed = PixelDraw.Hex("#ef1d42");
            }
        }

        /// <summary>
        /// Ornate 160x160 protective sanctuary aura &amp; sacrifice-zone contour around the Crimson Altar.
        /// ppu = 80f, pivot (0.5, 0.5) so localScale = Vector3.one * WorldConfig.AltarSanctuaryRadius matches 1:1.
        /// </summary>
        public static Sprite GetAltarSanctuaryAuraSprite()
        {
            const string cacheKey = "altar_sanctuary_aura";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            const int size = 160;
            Texture2D tex = PixelDraw.CreateBlank(size, size, FilterMode.Bilinear);
            float cx = size * 0.5f;
            float cy = size * 0.5f;
            float rOuter = 76.5f;
            float rInner = 68.5f;
            float rRune = 72.5f;

            Color wardWash = PixelDraw.Hex("#be123c");
            Color goldRim = PixelDraw.Hex("#f2cc72");
            Color crimsonRim = PixelDraw.Hex("#fb7185");
            Color paleGold = PixelDraw.Hex("#fef08a");

            for (int y = 0; y < size; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > 79.5f) continue;

                    Color acc = Color.clear;

                    // Subtle protective barrier sheen concentrated near the outer rim
                    if (d < rOuter)
                    {
                        float norm = d / rOuter;
                        float sheen = 0.02f + 0.14f * Mathf.Pow(norm, 4.2f);
                        acc = new Color(wardWash.r, wardWash.g, wardWash.b, sheen);
                    }

                    // Soft outer protective glow halo
                    float distOuter = Mathf.Abs(d - rOuter);
                    if (distOuter < 4.5f)
                    {
                        float g = Mathf.Pow(1f - distOuter / 4.5f, 2.0f);
                        Color halo = new Color(crimsonRim.r, crimsonRim.g, crimsonRim.b, g * 0.48f);
                        acc = AlphaOver(acc, halo);
                    }

                    // Crisp luminous golden-crimson outer contour marking the sacrifice & sanctuary boundary
                    if (distOuter < 1.85f)
                    {
                        float edge = Mathf.Clamp01(1f - distOuter / 1.85f);
                        Color rim = Color.Lerp(goldRim, Color.white, edge * 0.42f);
                        rim.a = edge * 0.96f;
                        acc = AlphaOver(acc, rim);
                    }

                    // Secondary inner ward ring
                    float distInner = Mathf.Abs(d - rInner);
                    if (distInner < 1.25f)
                    {
                        float edge = 1f - distInner / 1.25f;
                        acc = AlphaOver(acc, new Color(crimsonRim.r, crimsonRim.g, crimsonRim.b, edge * 0.62f));
                    }

                    // 12 sacred diamond ward sigils + 36 arcane perimeter ticks between inner & outer rings
                    float radDist = Mathf.Abs(d - rRune);
                    if (radDist < 2.8f)
                    {
                        float ang = Mathf.Atan2(dy, dx);
                        if (ang < 0f) ang += Mathf.PI * 2f;

                        float majorStep = (Mathf.PI * 2f) / 12f;
                        float majorPhase = Mathf.Abs(((ang + majorStep * 0.5f) % majorStep) - majorStep * 0.5f);
                        float majorArc = majorPhase * rRune;

                        float tickStep = (Mathf.PI * 2f) / 36f;
                        float tickPhase = Mathf.Abs(((ang + tickStep * 0.5f) % tickStep) - tickStep * 0.5f);
                        float tickArc = tickPhase * rRune;

                        if (majorArc + radDist < 2.8f)
                        {
                            float pip = Mathf.Clamp01(1f - (majorArc + radDist) / 2.8f);
                            Color pipCol = Color.Lerp(goldRim, Color.white, pip * 0.55f);
                            pipCol.a = pip * 0.94f;
                            acc = AlphaOver(acc, pipCol);
                        }
                        else if (tickArc < 1.0f && radDist < 1.8f)
                        {
                            float tick = (1f - tickArc / 1.0f) * (1f - radDist / 1.8f);
                            acc = AlphaOver(acc, new Color(paleGold.r, paleGold.g, paleGold.b, tick * 0.62f));
                        }
                    }

                    if (acc.a > 0.001f)
                        tex.SetPixel(x, y, acc);
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, 80f, new Vector2(0.5f, 0.5f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            return sp;
        }

        private static Color AlphaOver(Color dst, Color src)
        {
            return VfxSpriteCache.AlphaOver(dst, src);
        }
    }
}
