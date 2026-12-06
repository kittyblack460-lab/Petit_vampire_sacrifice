using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private static Sprite _superSolidVeilSprite;
        private static Sprite _superInvisVigSprite;
        private static Sprite _superInvisShroudSprite;
        private static Sprite _superDistortLensSprite;
        private static Sprite _superSlowMoClockFaceSprite;
        private static Sprite _superSlowMoClockHandSprite;
        private static Sprite _superFreezeVigSprite;
        private static Sprite _icePrisonSprite;
        private static Sprite _icePrisonCrackedSprite;
        private static Sprite _projectileFrostHaloSprite;

        private static Sprite GetSuperSolidVeilSprite()
        {
            if (_superSolidVeilSprite != null) return _superSolidVeilSprite;
            Texture2D tex = PixelDraw.CreateBlank(4, 4, FilterMode.Point);
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                    tex.SetPixel(x, y, Color.white);
            tex.Apply(false, false);
            _superSolidVeilSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            return _superSolidVeilSprite;
        }

        private static Sprite GetSuperInvisVigSprite()
        {
            if (_superInvisVigSprite != null) return _superInvisVigSprite;
            const int s = 128;
            Texture2D tex = PixelDraw.CreateBlank(s, s, FilterMode.Bilinear);
            Color nightSilver = PixelDraw.Hex("#1e1b4b");  // bleu-nuit argente
            Color moonPearl = PixelDraw.Hex("#e2e8f0");    // nacre lunaire
            Color paleOpal = PixelDraw.Hex("#99f6e4");     // opale turquoise pale
            for (int y = 0; y < s; y++)
            {
                float ny = ((y + 0.5f) / s) * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float nx = ((x + 0.5f) / s) * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float ang = Mathf.Atan2(ny, nx);
                    float cloudWarp = 0.055f * Mathf.Sin(ang * 3f + r * 4f) + 0.032f * Mathf.Cos(ang * 5f - r * 3f);
                    float rw = r + cloudWarp;

                    float t = Mathf.Clamp01((rw - 0.54f) / 0.68f);
                    float mistEdge = t * t * (3f - 2f * t);
                    float softHalo = Mathf.Exp(-Mathf.Pow((rw - 0.78f) / 0.14f, 2f)) * 0.46f;
                    float a = Mathf.Clamp01(mistEdge * 0.82f + softHalo * 0.50f);
                    float opalWave = 0.5f + 0.5f * Mathf.Sin(ang * 2f + r * 3.5f);
                    Color rimCol = Color.Lerp(moonPearl, paleOpal, opalWave * 0.58f);
                    float rimMix = Mathf.Clamp01(softHalo / Mathf.Max(0.001f, mistEdge * 0.7f + softHalo));
                    Color c = Color.Lerp(nightSilver, rimCol, 0.28f + rimMix * 0.64f);
                    c.a = a;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply(false, false);
            _superInvisVigSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
            return _superInvisVigSprite;
        }

        private static Sprite GetSuperInvisShroudSprite()
        {
            if (_superInvisShroudSprite != null) return _superInvisShroudSprite;
            const int s = 96;
            Texture2D tex = PixelDraw.CreateBlank(s, s, FilterMode.Bilinear);
            Color nightMist = new Color(0.24f, 0.28f, 0.48f, 1f); // brume bleu-nuit argentee
            Color paleOpal = PixelDraw.Hex("#99f6e4");            // opale turquoise pale
            Color moonPearl = PixelDraw.Hex("#e2e8f0");           // nacre lunaire
            for (int y = 0; y < s; y++)
            {
                float ny = ((y + 0.5f) / s) * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float nx = ((x + 0.5f) / s) * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r > 1f) continue;
                    float ang = Mathf.Atan2(ny, nx);

                    float swirl1 = 0.5f + 0.5f * Mathf.Sin(ang * 3f - r * 7.5f);
                    float swirl2 = 0.5f + 0.5f * Mathf.Cos(ang * 5f + r * 5.2f);
                    float coreGlow = Mathf.Exp(-Mathf.Pow(r / 0.48f, 2f)) * 0.40f;
                    float vaporRing = Mathf.Exp(-Mathf.Pow((r - 0.58f) / 0.20f, 2f)) * (0.20f + 0.50f * swirl1);
                    float outerWisp = Mathf.Exp(-Mathf.Pow((r - 0.78f) / 0.14f, 2f)) * (0.10f + 0.34f * swirl2);
                    float fadeEdge = Mathf.Clamp01((1f - r) / 0.16f);

                    float a = Mathf.Clamp01((coreGlow + vaporRing + outerWisp) * fadeEdge);
                    Color baseCol = Color.Lerp(nightMist, paleOpal, 0.42f + 0.48f * Mathf.Sin(ang * 2f + r * 4f));
                    Color c = Color.Lerp(baseCol, moonPearl, Mathf.Clamp01(coreGlow * 1.45f + swirl1 * 0.32f));
                    c.a = a;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply(false, false);
            _superInvisShroudSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 32f);
            return _superInvisShroudSprite;
        }

        private static Sprite GetSuperDistortLensSprite()
        {
            if (_superDistortLensSprite != null) return _superDistortLensSprite;
            const int s = 128;
            Texture2D tex = PixelDraw.CreateBlank(s, s, FilterMode.Bilinear);
            Color antiqueGold = PixelDraw.Hex("#fbbf24");
            Color paleGold = PixelDraw.Hex("#fde68a");
            Color darkAmethyst = PixelDraw.Hex("#9333ea");
            Color brightAmethyst = PixelDraw.Hex("#c084fc");
            for (int y = 0; y < s; y++)
            {
                float ny = ((y + 0.5f) / s) * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float nx = ((x + 0.5f) / s) * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float ang = Mathf.Atan2(ny, nx);
                    float warp = Mathf.Sin(ang * 4f) * 0.022f;
                    float rw = r + warp;

                    float arc1 = Mathf.Clamp01(0.25f + 0.75f * Mathf.Sin(ang * 2f + 0.6f));
                    float arc2 = Mathf.Clamp01(0.20f + 0.80f * Mathf.Sin(ang * 3f - 1.1f));
                    float arc3 = Mathf.Clamp01(0.15f + 0.85f * Mathf.Sin(ang * 2f + 2.3f));

                    float ring1 = arc1 * Mathf.Exp(-Mathf.Pow((rw - 0.36f) / 0.024f, 2f));
                    float ring2 = 0.82f * arc2 * Mathf.Exp(-Mathf.Pow((rw - 0.60f) / 0.028f, 2f));
                    float ring3 = 0.68f * arc3 * Mathf.Exp(-Mathf.Pow((rw - 0.84f) / 0.032f, 2f));
                    float a = Mathf.Clamp01(ring1 + ring2 + ring3);
                    float blend = 0.5f + 0.5f * Mathf.Sin(ang * 2f + r * 5f);
                    Color goldCol = Color.Lerp(antiqueGold, paleGold, 0.35f * ring1);
                    Color amethCol = Color.Lerp(darkAmethyst, brightAmethyst, 0.5f + 0.5f * Mathf.Cos(ang * 3f));
                    Color c = Color.Lerp(goldCol, amethCol, blend);
                    c.a = a;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply(false, false);
            _superDistortLensSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s * 0.10f);
            return _superDistortLensSprite;
        }

        private static Sprite GetSuperSlowMoClockFaceSprite()
        {
            if (_superSlowMoClockFaceSprite != null) return _superSlowMoClockFaceSprite;
            const int s = 128;
            Texture2D tex = PixelDraw.CreateBlank(s, s, FilterMode.Bilinear);
            Color antiqueGold = PixelDraw.Hex("#fbbf24");
            Color paleGold = PixelDraw.Hex("#fde68a");
            Color darkAmethyst = PixelDraw.Hex("#9333ea");
            Color brightAmethyst = PixelDraw.Hex("#c084fc");
            Color dialMist = new Color(0.15f, 0.09f, 0.22f, 1f);

            for (int y = 0; y < s; y++)
            {
                float ny = ((y + 0.5f) / s) * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float nx = ((x + 0.5f) / s) * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r > 1.0f) continue;

                    float ang = Mathf.Atan2(nx, ny);
                    float deg = ang * Mathf.Rad2Deg;
                    if (deg < 0f) deg += 360f;

                    float baseA = r < 0.93f ? (0.04f + 0.11f * Mathf.Pow(r / 0.93f, 2.2f)) : 0f;
                    Color acc = new Color(dialMist.r, dialMist.g, dialMist.b, baseA);

                    float outerRing = Mathf.Exp(-Mathf.Pow((r - 0.93f) / 0.022f, 2f));
                    float innerBezel = Mathf.Exp(-Mathf.Pow((r - 0.84f) / 0.016f, 2f)) * 0.82f;
                    float filigreeR = 0.885f + 0.022f * Mathf.Cos(ang * 12f);
                    float filigree = Mathf.Exp(-Mathf.Pow((r - filigreeR) / 0.014f, 2f)) * 0.55f;
                    float innerOrbit = Mathf.Exp(-Mathf.Pow((r - 0.52f) / 0.015f, 2f)) * 0.62f;

                    float ringStrength = Mathf.Clamp01(outerRing + innerBezel);
                    if (ringStrength > 0.01f)
                    {
                        Color ringCol = Color.Lerp(brightAmethyst, antiqueGold, 0.58f + 0.42f * Mathf.Cos(ang * 4f));
                        acc = BlendClockLayer(acc, ringCol, ringStrength * 0.92f);
                    }
                    if (filigree > 0.01f)
                        acc = BlendClockLayer(acc, darkAmethyst, filigree * 0.74f);
                    if (innerOrbit > 0.01f)
                        acc = BlendClockLayer(acc, Color.Lerp(darkAmethyst, antiqueGold, 0.42f), innerOrbit * 0.76f);

                    int nearestHour = Mathf.RoundToInt(deg / 30f) % 12;
                    float dHourDeg = Mathf.Abs(Mathf.DeltaAngle(deg, nearestHour * 30f));
                    float perpHour = (dHourDeg * Mathf.Deg2Rad) * Mathf.Max(0.05f, r);
                    bool isCardinal = (nearestHour % 3) == 0;

                    if (isCardinal)
                    {
                        if (r >= 0.61f && r <= 0.84f)
                        {
                            float halfW = 0.022f + 0.012f * Mathf.Exp(-Mathf.Pow((r - 0.72f) / 0.055f, 2f));
                            float tickA = Mathf.Clamp01(1f - perpHour / halfW);
                            if (tickA > 0.01f)
                                acc = BlendClockLayer(acc, Color.Lerp(antiqueGold, paleGold, tickA), tickA * 0.98f);
                        }
                        if (r >= 0.11f && r <= 0.51f && perpHour < 0.014f)
                        {
                            float spokeA = Mathf.Clamp01(1f - perpHour / 0.014f) * 0.38f;
                            acc = BlendClockLayer(acc, Color.Lerp(darkAmethyst, antiqueGold, 0.50f), spokeA);
                        }
                    }
                    else if (r >= 0.71f && r <= 0.84f)
                    {
                        float tickA = Mathf.Clamp01(1f - perpHour / 0.016f);
                        if (tickA > 0.01f)
                            acc = BlendClockLayer(acc, Color.Lerp(brightAmethyst, antiqueGold, 0.62f), tickA * 0.88f);
                    }

                    if (r >= 0.855f && r <= 0.895f)
                    {
                        int nearestMin = Mathf.RoundToInt(deg / 6f) % 60;
                        float dMinDeg = Mathf.Abs(Mathf.DeltaAngle(deg, nearestMin * 6f));
                        float perpMin = (dMinDeg * Mathf.Deg2Rad) * r;
                        if (perpMin < 0.009f)
                        {
                            float minA = Mathf.Clamp01(1f - perpMin / 0.009f) * 0.44f;
                            acc = BlendClockLayer(acc, Color.Lerp(paleGold, brightAmethyst, 0.35f), minA);
                        }
                    }

                    if (r < 0.095f)
                    {
                        float hubA = Mathf.Clamp01(1f - r / 0.095f);
                        acc = BlendClockLayer(acc, r < 0.048f ? paleGold : antiqueGold, Mathf.Clamp01(hubA * 1.4f));
                    }

                    if (acc.a > 0.002f)
                        tex.SetPixel(x, y, acc);
                }
            }

            tex.Apply(false, false);
            _superSlowMoClockFaceSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 24f);
            return _superSlowMoClockFaceSprite;
        }

        private static Sprite GetSuperSlowMoClockHandSprite()
        {
            if (_superSlowMoClockHandSprite != null) return _superSlowMoClockHandSprite;
            const int s = 128;
            Texture2D tex = PixelDraw.CreateBlank(s, s, FilterMode.Bilinear);
            Color antiqueGold = PixelDraw.Hex("#fbbf24");
            Color paleGold = PixelDraw.Hex("#fde68a");
            Color brightAmethyst = PixelDraw.Hex("#c084fc");
            Color glowTint = Color.Lerp(brightAmethyst, antiqueGold, 0.45f);

            for (int y = 0; y < s; y++)
            {
                float ny = ((y + 0.5f) / s) * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float nx = ((x + 0.5f) / s) * 2f - 1f;
                    float ax = Mathf.Abs(nx);
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    Color acc = new Color(0f, 0f, 0f, 0f);

                    if (ny >= -0.22f && ny <= 0.83f)
                    {
                        float halfW;
                        if (ny < 0f)
                        {
                            float tTail = 1f - Mathf.Abs((ny + 0.11f) / 0.11f);
                            halfW = 0.012f + 0.032f * Mathf.Clamp01(tTail);
                        }
                        else
                        {
                            float taper = Mathf.Lerp(0.036f, 0.005f, ny / 0.83f);
                            float diamond = 0.052f * Mathf.Clamp01(1f - Mathf.Abs(ny - 0.58f) / 0.10f);
                            halfW = Mathf.Max(taper, diamond);
                        }

                        float glowW = halfW + 0.042f;
                        if (ax < glowW)
                        {
                            float glow = Mathf.Exp(-Mathf.Pow(Mathf.Max(0f, ax - halfW * 0.6f) / 0.026f, 2f));
                            acc = BlendClockLayer(acc, glowTint, glow * 0.62f);
                        }

                        if (ax < halfW)
                        {
                            float core = Mathf.Clamp01(1f - ax / Mathf.Max(0.004f, halfW));
                            Color bladeCol = Color.Lerp(antiqueGold, paleGold, core * 0.85f);
                            if (ny > 0.52f && ny < 0.64f && ax < 0.018f)
                                bladeCol = Color.Lerp(brightAmethyst, Color.white, 0.55f);
                            acc = BlendClockLayer(acc, bladeCol, Mathf.Clamp01(core * 1.6f));
                        }
                    }

                    if (r < 0.072f)
                    {
                        float hub = Mathf.Clamp01(1f - r / 0.072f);
                        Color hubCol = r < 0.036f ? Color.white : antiqueGold;
                        acc = BlendClockLayer(acc, hubCol, Mathf.Clamp01(hub * 1.8f));
                    }

                    if (acc.a > 0.002f)
                        tex.SetPixel(x, y, acc);
                }
            }

            tex.Apply(false, false);
            _superSlowMoClockHandSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 24f);
            return _superSlowMoClockHandSprite;
        }

        private static Color BlendClockLayer(Color dst, Color src, float srcA)
        {
            float a = Mathf.Clamp01(srcA);
            if (a <= 0.0001f) return dst;
            float outA = a + dst.a * (1f - a);
            if (outA <= 0.0001f) return dst;
            return new Color(
                (src.r * a + dst.r * dst.a * (1f - a)) / outA,
                (src.g * a + dst.g * dst.a * (1f - a)) / outA,
                (src.b * a + dst.b * dst.a * (1f - a)) / outA,
                outA);
        }

        private static Sprite GetSuperFreezeVigSprite()
        {
            if (_superFreezeVigSprite != null) return _superFreezeVigSprite;
            const int s = 128;
            Texture2D tex = PixelDraw.CreateBlank(s, s, FilterMode.Bilinear);
            Color abyssBlue = PixelDraw.Hex("#082f49");   // Bleu Abysse
            Color borealIce = PixelDraw.Hex("#38bdf8");   // Glace Boreale
            Color mintWhite = PixelDraw.Hex("#cffafe");   // Blanc-Menthe

            for (int y = 0; y < s; y++)
            {
                float ny = ((y + 0.5f) / s) * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float nx = ((x + 0.5f) / s) * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float ang = Mathf.Atan2(ny, nx);

                    float crystalSpikes = 0.042f * Mathf.Sin(ang * 12f)
                        + 0.024f * Mathf.Cos(ang * 24f + 0.7f)
                        + 0.022f * Mathf.Sin(ang * 7f - 0.5f);
                    float rf = r + crystalSpikes;

                    float t = Mathf.Clamp01((rf - 0.60f) / 0.62f);
                    float edgeFill = t * t * (3f - 2f * t);
                    float frostRim = Mathf.Exp(-Mathf.Pow((rf - 0.81f) / 0.072f, 2f)) * 0.54f;
                    float sparkle = PixelDraw.Hash01(x / 2, y / 2, 71) > 0.84f ? 0.24f * t : 0f;

                    float alpha = Mathf.Clamp01(edgeFill * 0.86f + frostRim * 0.62f + sparkle);
                    if (alpha <= 0.002f) continue;

                    Color baseCol = Color.Lerp(borealIce, abyssBlue, Mathf.Clamp01(t * 0.85f));
                    float whiteMix = Mathf.Clamp01(frostRim * 0.78f + sparkle * 2.2f);
                    Color c = Color.Lerp(baseCol, mintWhite, whiteMix);
                    c.a = alpha;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply(false, false);
            _superFreezeVigSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
            return _superFreezeVigSprite;
        }

        private static Sprite GetIcePrisonSprite()
        {
            if (_icePrisonSprite != null) return _icePrisonSprite;
            _icePrisonSprite = BuildIcePrisonSprite(false);
            return _icePrisonSprite;
        }

        private static Sprite GetIcePrisonCrackedSprite()
        {
            if (_icePrisonCrackedSprite != null) return _icePrisonCrackedSprite;
            _icePrisonCrackedSprite = BuildIcePrisonSprite(true);
            return _icePrisonCrackedSprite;
        }

        private static Sprite BuildIcePrisonSprite(bool cracked)
        {
            const int w = 40;
            const int h = 48;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Point);

            Color borderAbyss = PixelDraw.Hex("#082f49");
            Color borderDeep = PixelDraw.Hex("#0284c7");
            Color borderMid = PixelDraw.Hex("#38bdf8");
            Color borderHi = PixelDraw.Hex("#cffafe");
            Color facetLight = PixelDraw.Hex("#cffafe");
            Color facetMid = PixelDraw.Hex("#7dd3fc");
            Color facetShade = PixelDraw.Hex("#0ea5e9");
            Color diamondWhite = Color.white;

            // 1. Socle de givre semi-transparent au sol
            PixelDraw.FillEllipse(tex, 20f, 6.5f, 16.5f, 4.2f, PixelDraw.Alpha(borderMid, 0.34f), true);
            PixelDraw.FillEllipse(tex, 20f, 7.2f, 13.8f, 3.0f, PixelDraw.Alpha(facetLight, 0.48f), true);

            // 2. Masque geometrique du bloc cristallin facette + pics + eclats de base
            bool[,] mask = new bool[w, h];
            for (int y = 6; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool inside = false;
                    if (y >= 7 && y <= 38)
                    {
                        int left = y < 11 ? 6 + (11 - y) : (y > 30 ? 6 + (y - 30) / 2 : 6);
                        int right = y < 11 ? 33 - (11 - y) : (y > 30 ? 33 - (y - 30) / 2 : 33);
                        if (x >= left && x <= right) inside = true;
                    }
                    if (y >= 37 && y <= 43 && Mathf.Abs(x - 12f) <= Mathf.Max(0f, (43.5f - y) * 0.55f)) inside = true;
                    if (y >= 37 && y <= 46 && Mathf.Abs(x - 20f) <= Mathf.Max(0f, (46.5f - y) * 0.60f)) inside = true;
                    if (y >= 37 && y <= 44 && Mathf.Abs(x - 28f) <= Mathf.Max(0f, (44.5f - y) * 0.55f)) inside = true;
                    if (y >= 6 && y <= 14)
                    {
                        if (Mathf.Abs(x - 4.5f) <= Mathf.Max(0f, (14.5f - y) * 0.34f)) inside = true;
                        if (Mathf.Abs(x - 34.5f) <= Mathf.Max(0f, (13.8f - y) * 0.34f)) inside = true;
                    }
                    mask[x, y] = inside;
                }
            }

            // 3. Remplissage translucide a facettes avec reflets blanc-diamant et menthe pale nets
            float glintBoost = cracked ? 0.14f : 0f;
            for (int y = 6; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (!mask[x, y]) continue;

                    Color fill;
                    if (y >= 38)
                        fill = x <= 19 ? PixelDraw.Alpha(facetLight, 0.56f) : PixelDraw.Alpha(facetMid, 0.50f);
                    else if (y <= 11)
                        fill = PixelDraw.Alpha(facetLight, 0.56f);
                    else if (x <= 10)
                        fill = PixelDraw.Alpha(facetLight, 0.48f);
                    else if (x >= 29)
                        fill = PixelDraw.Alpha(facetShade, 0.48f);
                    else
                        fill = (x - y) < -6 ? PixelDraw.Alpha(facetLight, 0.42f) : PixelDraw.Alpha(facetMid, 0.36f);

                    if (x == 11 && y >= 10 && y <= 37)
                        fill = PixelDraw.Alpha(borderHi, 0.68f + glintBoost);
                    else if (x == 28 && y >= 10 && y <= 37)
                        fill = PixelDraw.Alpha(borderMid, 0.62f + glintBoost);
                    else if (y == 37 && x >= 10 && x <= 29)
                        fill = PixelDraw.Alpha(borderHi, 0.64f + glintBoost);

                    int diag = x + y;
                    if (y >= 18 && y <= 36 && diag >= 42 && diag <= 44)
                        fill = PixelDraw.Alpha(diamondWhite, Mathf.Clamp01((diag == 43 ? 0.88f : 0.68f) + glintBoost));
                    else if (y >= 22 && y <= 36 && diag == 47)
                        fill = PixelDraw.Alpha(borderHi, Mathf.Clamp01(0.76f + glintBoost));
                    else if (y >= 11 && y <= 19 && diag == 29)
                        fill = PixelDraw.Alpha(borderHi, Mathf.Clamp01(0.68f + glintBoost));
                    else if (y >= 13 && y <= 24 && diag == 36)
                        fill = PixelDraw.Alpha(diamondWhite, Mathf.Clamp01(0.52f + glintBoost));

                    PixelDraw.BlendPx(tex, x, y, fill);
                }
            }

            // 4. Fissures lumineuses blanc-diamant / cyan sur la variante fissuree
            if (cracked)
            {
                Color crackGlow = PixelDraw.Alpha(borderMid, 0.80f);
                Color crackCore = PixelDraw.Alpha(diamondWhite, 0.98f);
                Color crackMint = PixelDraw.Alpha(borderHi, 0.94f);

                DrawIceCrackSeg(tex, mask, 8, 34, 14, 28, crackGlow, crackCore);
                DrawIceCrackSeg(tex, mask, 14, 28, 21, 24, crackGlow, crackCore);
                DrawIceCrackSeg(tex, mask, 14, 28, 12, 21, crackGlow, crackMint);

                DrawIceCrackSeg(tex, mask, 20, 41, 19, 34, crackGlow, crackCore);
                DrawIceCrackSeg(tex, mask, 19, 34, 22, 27, crackGlow, crackCore);
                DrawIceCrackSeg(tex, mask, 22, 27, 18, 19, crackGlow, crackMint);

                DrawIceCrackSeg(tex, mask, 31, 31, 26, 25, crackGlow, crackCore);
                DrawIceCrackSeg(tex, mask, 26, 25, 21, 22, crackGlow, crackCore);
                DrawIceCrackSeg(tex, mask, 26, 25, 29, 17, crackGlow, crackMint);

                DrawIceCrackSeg(tex, mask, 10, 16, 17, 14, crackGlow, crackCore);
                DrawIceCrackSeg(tex, mask, 17, 14, 24, 10, crackGlow, crackMint);

                PixelDraw.SetPx(tex, 14, 28, diamondWhite);
                PixelDraw.SetPx(tex, 21, 24, diamondWhite);
                PixelDraw.SetPx(tex, 26, 25, diamondWhite);
                PixelDraw.SetPx(tex, 19, 34, diamondWhite);
            }

            // 5. Bordures cristallines vives + contour exterieur Bleu Abysse
            for (int y = 6; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (!mask[x, y]) continue;
                    bool edgeLeft = x == 0 || !mask[x - 1, y];
                    bool edgeRight = x == w - 1 || !mask[x + 1, y];
                    bool edgeTop = y == h - 1 || !mask[x, y + 1];
                    bool edgeBot = y == 0 || !mask[x, y - 1];
                    if (!edgeLeft && !edgeRight && !edgeTop && !edgeBot) continue;

                    Color rim = (edgeTop || edgeLeft)
                        ? PixelDraw.Alpha(borderHi, 0.96f)
                        : (edgeBot ? PixelDraw.Alpha(borderDeep, 0.92f) : PixelDraw.Alpha(borderMid, 0.94f));
                    tex.SetPixel(x, y, rim);

                    if (edgeRight && x + 1 < w && !mask[x + 1, y])
                        PixelDraw.BlendPx(tex, x + 1, y, PixelDraw.Alpha(borderAbyss, 0.80f));
                    if (edgeBot && y - 1 >= 0 && !mask[x, y - 1])
                        PixelDraw.BlendPx(tex, x, y - 1, PixelDraw.Alpha(borderAbyss, 0.80f));
                }
            }

            // 6. Pointes de givre blanc-diamant
            PixelDraw.SetPx(tex, 12, 43, diamondWhite);
            PixelDraw.SetPx(tex, 20, 46, diamondWhite);
            PixelDraw.SetPx(tex, 20, 45, borderHi);
            PixelDraw.SetPx(tex, 28, 44, diamondWhite);
            PixelDraw.SetPx(tex, 4, 14, diamondWhite);
            PixelDraw.SetPx(tex, 35, 13, diamondWhite);
            PixelDraw.SetPx(tex, 11, 37, diamondWhite);
            PixelDraw.SetPx(tex, 28, 37, borderHi);
            PixelDraw.SetPx(tex, 8, 28, diamondWhite);
            PixelDraw.SetPx(tex, 31, 18, borderHi);

            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.28f), 26f, 0, SpriteMeshType.FullRect);
        }

        private static void DrawIceCrackSeg(
            Texture2D tex,
            bool[,] mask,
            int x0,
            int y0,
            int x1,
            int y1,
            Color glowCol,
            Color coreCol)
        {
            int w = tex.width;
            int h = tex.height;
            int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
            if (steps <= 0) return;

            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                int px = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t));
                int py = Mathf.RoundToInt(Mathf.Lerp(y0, y1, t));
                if (px < 1 || px >= w - 1 || py < 7 || py >= h - 1 || !mask[px, py]) continue;

                if (mask[px - 1, py]) PixelDraw.BlendPx(tex, px - 1, py, glowCol);
                if (mask[px + 1, py]) PixelDraw.BlendPx(tex, px + 1, py, glowCol);
                if (mask[px, py - 1]) PixelDraw.BlendPx(tex, px, py - 1, glowCol);
                if (mask[px, py + 1]) PixelDraw.BlendPx(tex, px, py + 1, glowCol);
                PixelDraw.BlendPx(tex, px, py, coreCol);
            }
        }

        private static Sprite GetProjectileFrostHaloSprite()
        {
            if (_projectileFrostHaloSprite != null) return _projectileFrostHaloSprite;
            const int s = 24;
            Texture2D tex = PixelDraw.CreateBlank(s, s, FilterMode.Point);

            Color abyssBlue = PixelDraw.Hex("#082f49");
            Color borealIce = PixelDraw.Hex("#38bdf8");
            Color mintWhite = PixelDraw.Hex("#cffafe");
            Color diamondWhite = Color.white;

            float cx = (s - 1) * 0.5f;
            float cy = (s - 1) * 0.5f;

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r < 3.4f || r > 11.4f) continue;

                    float adx = Mathf.Abs(dx);
                    float ady = Mathf.Abs(dy);

                    // Anneau de givre translucide autour du projectile
                    float ringDist = Mathf.Abs(r - 6.8f);
                    bool inRing = ringDist <= 1.25f;

                    // 4 pointes cardinales + 4 pointes diagonales en etoile de cristal
                    bool cardinalSpike = (adx <= 1.15f && ady >= 5.2f && ady <= 11.0f)
                        || (ady <= 1.15f && adx >= 5.2f && adx <= 11.0f);
                    float diagDiff = Mathf.Abs(adx - ady);
                    bool diagSpike = diagDiff <= 1.05f && r >= 5.5f && r <= 9.6f;

                    if (!inRing && !cardinalSpike && !diagSpike) continue;

                    Color c;
                    if (cardinalSpike && (adx <= 0.6f || ady <= 0.6f))
                    {
                        float tipT = Mathf.Clamp01((r - 6.0f) / 4.8f);
                        c = Color.Lerp(mintWhite, diamondWhite, tipT);
                        c.a = Mathf.Lerp(0.82f, 0.98f, tipT);
                    }
                    else if (diagSpike && diagDiff <= 0.55f)
                    {
                        float tipT = Mathf.Clamp01((r - 5.5f) / 4.0f);
                        c = Color.Lerp(borealIce, mintWhite, tipT);
                        c.a = Mathf.Lerp(0.66f, 0.90f, tipT);
                    }
                    else if (inRing)
                    {
                        float rim = 1f - ringDist / 1.25f;
                        c = Color.Lerp(abyssBlue, borealIce, 0.55f + 0.45f * rim);
                        c.a = 0.28f + 0.36f * rim;
                    }
                    else
                    {
                        c = PixelDraw.Alpha(borealIce, 0.54f);
                    }

                    PixelDraw.BlendPx(tex, x, y, c);
                }
            }

            // Eclats blanc-diamant sur les 4 pointes principales
            PixelDraw.SetPx(tex, 11, 0, diamondWhite);
            PixelDraw.SetPx(tex, 12, 0, diamondWhite);
            PixelDraw.SetPx(tex, 11, 23, diamondWhite);
            PixelDraw.SetPx(tex, 12, 23, diamondWhite);
            PixelDraw.SetPx(tex, 0, 11, diamondWhite);
            PixelDraw.SetPx(tex, 0, 12, diamondWhite);
            PixelDraw.SetPx(tex, 23, 11, diamondWhite);
            PixelDraw.SetPx(tex, 23, 12, diamondWhite);

            tex.Apply(false, false);
            _projectileFrostHaloSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 26f, 0, SpriteMeshType.FullRect);
            return _projectileFrostHaloSprite;
        }
    }
}
