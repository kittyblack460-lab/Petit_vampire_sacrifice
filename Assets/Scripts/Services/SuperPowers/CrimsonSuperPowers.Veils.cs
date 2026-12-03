using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Voiles, vignettes et halos en espace monde (visibles en jeu + capture GIF, sous le vampire)
        private SpriteRenderer _invisVeilSr;
        private SpriteRenderer _invisVigSr;
        private SpriteRenderer _invisShroudSr;
        private SpriteRenderer _invisHaloSr;
        private SpriteRenderer _slowMoVeilSr;
        private SpriteRenderer _slowMoDistortSr;
        private SpriteRenderer _slowMoClockFaceSr;
        private SpriteRenderer _slowMoClockHandSr;
        private SpriteRenderer _freezeVeilSr;
        private SpriteRenderer _freezeVigSr;
        private static Sprite _superSolidVeilSprite;
        private static Sprite _superInvisVigSprite;
        private static Sprite _superInvisShroudSprite;
        private static Sprite _superDistortLensSprite;
        private static Sprite _superSlowMoClockFaceSprite;
        private static Sprite _superSlowMoClockHandSprite;
        private static Sprite _superFreezeVigSprite;
        private static Sprite _icePrisonSprite;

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
            Color astralDeep = new Color(0.11f, 0.10f, 0.28f, 1f);      // indigo astral brumeux
            Color etherLavender = new Color(0.70f, 0.65f, 0.98f, 1f);   // lavande etheree
            Color moonPearl = new Color(0.86f, 0.94f, 1.00f, 1f);       // perle lunaire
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
                    float softHalo = Mathf.Exp(-Mathf.Pow((rw - 0.78f) / 0.14f, 2f)) * 0.48f;
                    float a = Mathf.Clamp01(mistEdge * 0.84f + softHalo * 0.52f);
                    float pearlWave = 0.5f + 0.5f * Mathf.Sin(ang * 2f + r * 3.5f);
                    Color rimCol = Color.Lerp(etherLavender, moonPearl, pearlWave * 0.65f);
                    float rimMix = Mathf.Clamp01(softHalo / Mathf.Max(0.001f, mistEdge * 0.7f + softHalo));
                    Color c = Color.Lerp(astralDeep, rimCol, 0.30f + rimMix * 0.62f);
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
            Color mistLavender = new Color(0.68f, 0.62f, 0.98f, 1f);
            Color mistAqua = new Color(0.66f, 0.94f, 1.00f, 1f);
            Color mistPearl = new Color(0.95f, 0.97f, 1.00f, 1f);
            for (int y = 0; y < s; y++)
            {
                float ny = ((y + 0.5f) / s) * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float nx = ((x + 0.5f) / s) * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r > 1f) continue;
                    float ang = Mathf.Atan2(ny, nx);

                    // Volutes etherees en spirale vaporeuse (aucune ligne dure)
                    float swirl1 = 0.5f + 0.5f * Mathf.Sin(ang * 3f - r * 7.5f);
                    float swirl2 = 0.5f + 0.5f * Mathf.Cos(ang * 5f + r * 5.2f);
                    float coreGlow = Mathf.Exp(-Mathf.Pow(r / 0.48f, 2f)) * 0.42f;
                    float vaporRing = Mathf.Exp(-Mathf.Pow((r - 0.58f) / 0.20f, 2f)) * (0.20f + 0.50f * swirl1);
                    float outerWisp = Mathf.Exp(-Mathf.Pow((r - 0.78f) / 0.14f, 2f)) * (0.10f + 0.34f * swirl2);
                    float fadeEdge = Mathf.Clamp01((1f - r) / 0.16f);

                    float a = Mathf.Clamp01((coreGlow + vaporRing + outerWisp) * fadeEdge);
                    Color baseCol = Color.Lerp(mistLavender, mistAqua, 0.5f + 0.5f * Mathf.Sin(ang * 2f + r * 4f));
                    Color c = Color.Lerp(baseCol, mistPearl, Mathf.Clamp01(coreGlow * 1.4f + swirl1 * 0.25f));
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
            Color chronoCyan = new Color(0.26f, 0.82f, 1.0f, 1f);
            Color chronoViolet = new Color(0.62f, 0.36f, 0.98f, 1f);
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
                    Color c = Color.Lerp(chronoCyan, chronoViolet, 0.5f + 0.5f * Mathf.Sin(ang * 2f + r * 5f));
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
            Color chronoGold = new Color(0.984f, 0.749f, 0.141f, 1f);   // #fbbf24
            Color paleGold = new Color(0.996f, 0.941f, 0.541f, 1f);     // #fef08a
            Color chronoCyan = new Color(0.220f, 0.741f, 0.973f, 1f);   // #38bdf8
            Color chronoViolet = new Color(0.659f, 0.333f, 0.969f, 1f); // #a855f7
            Color dialMist = new Color(0.10f, 0.12f, 0.28f, 1f);

            for (int y = 0; y < s; y++)
            {
                float ny = ((y + 0.5f) / s) * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float nx = ((x + 0.5f) / s) * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r > 1.0f) continue;

                    // Angle 0 a midi (+Y), croissant dans le sens horaire
                    float ang = Mathf.Atan2(nx, ny);
                    float deg = ang * Mathf.Rad2Deg;
                    if (deg < 0f) deg += 360f;

                    // Disque de cadran translucide
                    float baseA = r < 0.93f ? (0.04f + 0.11f * Mathf.Pow(r / 0.93f, 2.2f)) : 0f;
                    Color acc = new Color(dialMist.r, dialMist.g, dialMist.b, baseA);

                    // Double anneau gothique externe + filigrane 12 lobes
                    float outerRing = Mathf.Exp(-Mathf.Pow((r - 0.93f) / 0.022f, 2f));
                    float innerBezel = Mathf.Exp(-Mathf.Pow((r - 0.84f) / 0.016f, 2f)) * 0.82f;
                    float filigreeR = 0.885f + 0.022f * Mathf.Cos(ang * 12f);
                    float filigree = Mathf.Exp(-Mathf.Pow((r - filigreeR) / 0.014f, 2f)) * 0.52f;
                    float innerOrbit = Mathf.Exp(-Mathf.Pow((r - 0.52f) / 0.015f, 2f)) * 0.62f;

                    float ringStrength = Mathf.Clamp01(outerRing + innerBezel);
                    if (ringStrength > 0.01f)
                    {
                        Color ringCol = Color.Lerp(chronoCyan, chronoGold, 0.52f + 0.48f * Mathf.Cos(ang * 4f));
                        acc = BlendClockLayer(acc, ringCol, ringStrength * 0.90f);
                    }
                    if (filigree > 0.01f)
                        acc = BlendClockLayer(acc, chronoViolet, filigree * 0.72f);
                    if (innerOrbit > 0.01f)
                        acc = BlendClockLayer(acc, Color.Lerp(chronoViolet, chronoCyan, 0.5f), innerOrbit * 0.75f);

                    // 12 graduations horaires (12 / 3 / 6 / 9 plus marquees en or)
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
                            {
                                Color cTick = Color.Lerp(chronoGold, paleGold, tickA);
                                acc = BlendClockLayer(acc, cTick, tickA * 0.98f);
                            }
                        }
                        // Croix gothique discrete a l'interieur du cadran
                        if (r >= 0.11f && r <= 0.51f && perpHour < 0.014f)
                        {
                            float spokeA = Mathf.Clamp01(1f - perpHour / 0.014f) * 0.36f;
                            acc = BlendClockLayer(acc, Color.Lerp(chronoViolet, chronoGold, 0.45f), spokeA);
                        }
                    }
                    else if (r >= 0.71f && r <= 0.84f)
                    {
                        float tickA = Mathf.Clamp01(1f - perpHour / 0.016f);
                        if (tickA > 0.01f)
                        {
                            Color cTick = Color.Lerp(chronoCyan, chronoGold, 0.45f);
                            acc = BlendClockLayer(acc, cTick, tickA * 0.88f);
                        }
                    }

                    // 60 micro-graduations sur la couronne externe
                    if (r >= 0.855f && r <= 0.895f)
                    {
                        int nearestMin = Mathf.RoundToInt(deg / 6f) % 60;
                        float dMinDeg = Mathf.Abs(Mathf.DeltaAngle(deg, nearestMin * 6f));
                        float perpMin = (dMinDeg * Mathf.Deg2Rad) * r;
                        if (perpMin < 0.009f)
                        {
                            float minA = Mathf.Clamp01(1f - perpMin / 0.009f) * 0.42f;
                            acc = BlendClockLayer(acc, chronoCyan, minA);
                        }
                    }

                    // Pivot central dore
                    if (r < 0.095f)
                    {
                        float hubA = Mathf.Clamp01(1f - r / 0.095f);
                        Color hubCol = r < 0.048f ? paleGold : chronoGold;
                        acc = BlendClockLayer(acc, hubCol, Mathf.Clamp01(hubA * 1.4f));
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
            Color chronoGold = new Color(0.984f, 0.749f, 0.141f, 1f); // #fbbf24
            Color paleGold = new Color(0.996f, 0.941f, 0.541f, 1f);   // #fef08a
            Color chronoCyan = new Color(0.220f, 0.741f, 0.973f, 1f); // #38bdf8

            for (int y = 0; y < s; y++)
            {
                float ny = ((y + 0.5f) / s) * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float nx = ((x + 0.5f) / s) * 2f - 1f;
                    float ax = Mathf.Abs(nx);
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    Color acc = new Color(0f, 0f, 0f, 0f);

                    // Aiguille gothique pointant vers 12h (+Y) avec losange ornemental et contrepoids
                    if (ny >= -0.22f && ny <= 0.83f)
                    {
                        float halfW;
                        if (ny < 0f)
                        {
                            // Contrepoids en losange sous le pivot
                            float tTail = 1f - Mathf.Abs((ny + 0.11f) / 0.11f);
                            halfW = 0.012f + 0.032f * Mathf.Clamp01(tTail);
                        }
                        else
                        {
                            // Fût effile + losange gothique vers ny = 0.58
                            float taper = Mathf.Lerp(0.036f, 0.005f, ny / 0.83f);
                            float diamond = 0.052f * Mathf.Clamp01(1f - Mathf.Abs(ny - 0.58f) / 0.10f);
                            halfW = Mathf.Max(taper, diamond);
                        }

                        // Halo lumineux cyan autour de l'aiguille
                        float glowW = halfW + 0.042f;
                        if (ax < glowW)
                        {
                            float glow = Mathf.Exp(-Mathf.Pow(Mathf.Max(0f, ax - halfW * 0.6f) / 0.026f, 2f));
                            acc = BlendClockLayer(acc, chronoCyan, glow * 0.62f);
                        }

                        // Lame doree centrale
                        if (ax < halfW)
                        {
                            float core = Mathf.Clamp01(1f - ax / Mathf.Max(0.004f, halfW));
                            Color bladeCol = Color.Lerp(chronoGold, paleGold, core * 0.85f);
                            if (ny > 0.52f && ny < 0.64f && ax < 0.018f)
                                bladeCol = Color.Lerp(chronoCyan, Color.white, 0.55f);
                            acc = BlendClockLayer(acc, bladeCol, Mathf.Clamp01(core * 1.6f));
                        }
                    }

                    // Cabochon central brillant
                    if (r < 0.072f)
                    {
                        float hub = Mathf.Clamp01(1f - r / 0.072f);
                        Color hubCol = r < 0.036f ? Color.white : chronoGold;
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
            Color deepGlacier = new Color(0.008f, 0.518f, 0.780f, 1f);  // #0284c7
            Color brightIce = new Color(0.220f, 0.741f, 0.973f, 1f);    // #38bdf8
            Color frostWhite = new Color(0.878f, 0.949f, 0.996f, 1f);   // #e0f2fe

            for (int y = 0; y < s; y++)
            {
                float ny = ((y + 0.5f) / s) * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float nx = ((x + 0.5f) / s) * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float ang = Mathf.Atan2(ny, nx);

                    // Ondulations cristallines de givre le long du bord
                    float crystalSpikes = 0.042f * Mathf.Sin(ang * 12f)
                        + 0.024f * Mathf.Cos(ang * 24f + 0.7f)
                        + 0.022f * Mathf.Sin(ang * 7f - 0.5f);
                    float rf = r + crystalSpikes;

                    float t = Mathf.Clamp01((rf - 0.58f) / 0.64f);
                    float edgeFill = t * t * (3f - 2f * t);
                    float frostRim = Mathf.Exp(-Mathf.Pow((rf - 0.80f) / 0.075f, 2f)) * 0.56f;
                    float sparkle = PixelDraw.Hash01(x / 2, y / 2, 71) > 0.84f ? 0.22f * t : 0f;

                    float alpha = Mathf.Clamp01(edgeFill * 0.90f + frostRim * 0.64f + sparkle);
                    if (alpha <= 0.002f) continue;

                    Color baseCol = Color.Lerp(brightIce, deepGlacier, Mathf.Clamp01(t * 0.85f));
                    float whiteMix = Mathf.Clamp01(frostRim * 0.75f + sparkle * 2.2f);
                    Color c = Color.Lerp(baseCol, frostWhite, whiteMix);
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
            const int w = 40;
            const int h = 48;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Point);

            Color borderDeep = PixelDraw.Hex("#0284c7");
            Color borderMid = PixelDraw.Hex("#38bdf8");
            Color borderHi = PixelDraw.Hex("#7dd3fc");
            Color facetLight = PixelDraw.Hex("#bae6fd");
            Color facetMid = PixelDraw.Hex("#7dd3fc");
            Color facetShade = PixelDraw.Hex("#0ea5e9");
            Color frostWhite = PixelDraw.Hex("#e0f2fe");

            // 1. Socle de givre semi-transparent au sol
            PixelDraw.FillEllipse(tex, 20f, 6.5f, 16.5f, 4.2f, PixelDraw.Alpha(borderMid, 0.34f), true);
            PixelDraw.FillEllipse(tex, 20f, 7.2f, 13.8f, 3.0f, PixelDraw.Alpha(facetLight, 0.44f), true);

            // 2. Masque geometrique du bloc de glace cristallin facette + pics + eclats de base
            bool[,] mask = new bool[w, h];
            for (int y = 6; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool inside = false;

                    // Corps prismatique principal (y = 7..38)
                    if (y >= 7 && y <= 38)
                    {
                        int left;
                        int right;
                        if (y < 11)
                        {
                            int d = 11 - y;
                            left = 6 + d;
                            right = 33 - d;
                        }
                        else if (y > 30)
                        {
                            int d = (y - 30) / 2;
                            left = 6 + d;
                            right = 33 - d;
                        }
                        else
                        {
                            left = 6;
                            right = 33;
                        }
                        if (x >= left && x <= right) inside = true;
                    }

                    // 3 pics de givre cristallins au sommet (y = 37..46)
                    if (y >= 37 && y <= 43)
                    {
                        float halfL = Mathf.Max(0f, (43.5f - y) * 0.55f);
                        if (Mathf.Abs(x - 12f) <= halfL) inside = true;
                    }
                    if (y >= 37 && y <= 46)
                    {
                        float halfC = Mathf.Max(0f, (46.5f - y) * 0.60f);
                        if (Mathf.Abs(x - 20f) <= halfC) inside = true;
                    }
                    if (y >= 37 && y <= 44)
                    {
                        float halfR = Mathf.Max(0f, (44.5f - y) * 0.55f);
                        if (Mathf.Abs(x - 28f) <= halfR) inside = true;
                    }

                    // Petits eclats de glace ancres sur les cotes de la base (y = 6..14)
                    if (y >= 6 && y <= 14)
                    {
                        float halfSL = Mathf.Max(0f, (14.5f - y) * 0.34f);
                        if (Mathf.Abs(x - 4.5f) <= halfSL) inside = true;
                        float halfSR = Mathf.Max(0f, (13.8f - y) * 0.34f);
                        if (Mathf.Abs(x - 34.5f) <= halfSR) inside = true;
                    }

                    mask[x, y] = inside;
                }
            }

            // 3. Remplissage translucide a facettes (alpha 0.36..0.55 pour garder l'ennemi reconnaissable)
            for (int y = 6; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (!mask[x, y]) continue;

                    Color fill;
                    if (y >= 38)
                    {
                        fill = x <= 19 ? PixelDraw.Alpha(facetLight, 0.54f) : PixelDraw.Alpha(facetMid, 0.50f);
                    }
                    else if (y <= 11)
                    {
                        fill = PixelDraw.Alpha(facetLight, 0.54f);
                    }
                    else if (x <= 10)
                    {
                        fill = PixelDraw.Alpha(facetLight, 0.46f);
                    }
                    else if (x >= 29)
                    {
                        fill = PixelDraw.Alpha(facetShade, 0.48f);
                    }
                    else
                    {
                        // Fenetre centrale tres lisible avec subtiles facettes diagonales
                        bool upperFacet = (x - y) < -6;
                        fill = upperFacet ? PixelDraw.Alpha(facetLight, 0.40f) : PixelDraw.Alpha(facetMid, 0.36f);
                    }

                    // Aretes internes de facettes cristallines
                    if (x == 11 && y >= 10 && y <= 37)
                        fill = PixelDraw.Alpha(frostWhite, 0.58f);
                    else if (x == 28 && y >= 10 && y <= 37)
                        fill = PixelDraw.Alpha(borderMid, 0.56f);
                    else if (y == 37 && x >= 10 && x <= 29)
                        fill = PixelDraw.Alpha(frostWhite, 0.55f);

                    // Reflets diagonaux blancs brillants sur la face avant
                    int diag = x + y;
                    if (y >= 19 && y <= 35 && diag >= 42 && diag <= 44)
                        fill = PixelDraw.Alpha(Color.white, diag == 43 ? 0.80f : 0.62f);
                    else if (y >= 23 && y <= 36 && diag == 47)
                        fill = PixelDraw.Alpha(frostWhite, 0.64f);
                    else if (y >= 11 && y <= 18 && diag == 29)
                        fill = PixelDraw.Alpha(frostWhite, 0.58f);

                    PixelDraw.BlendPx(tex, x, y, fill);
                }
            }

            // 4. Bordures cristallines vives sur tout le pourtour du bloc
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

                    Color rim;
                    if (edgeTop || edgeLeft)
                        rim = PixelDraw.Alpha(borderHi, 0.94f);
                    else if (edgeBot)
                        rim = PixelDraw.Alpha(borderDeep, 0.92f);
                    else
                        rim = PixelDraw.Alpha(borderMid, 0.94f);

                    tex.SetPixel(x, y, rim);

                    // Fin contour exterieur bleu profond sur droite/bas pour detacher du sol sombre
                    if (edgeRight && x + 1 < w && !mask[x + 1, y])
                        PixelDraw.BlendPx(tex, x + 1, y, PixelDraw.Alpha(borderDeep, 0.72f));
                    if (edgeBot && y - 1 >= 0 && !mask[x, y - 1])
                        PixelDraw.BlendPx(tex, x, y - 1, PixelDraw.Alpha(borderDeep, 0.72f));
                }
            }

            // 5. Pointes de givre blanches brillantes et eclats de glace
            PixelDraw.SetPx(tex, 12, 43, Color.white);
            PixelDraw.SetPx(tex, 20, 46, Color.white);
            PixelDraw.SetPx(tex, 20, 45, frostWhite);
            PixelDraw.SetPx(tex, 28, 44, Color.white);
            PixelDraw.SetPx(tex, 4, 14, Color.white);
            PixelDraw.SetPx(tex, 35, 13, Color.white);
            PixelDraw.SetPx(tex, 11, 37, Color.white);
            PixelDraw.SetPx(tex, 28, 37, frostWhite);
            PixelDraw.SetPx(tex, 8, 28, Color.white);
            PixelDraw.SetPx(tex, 31, 18, frostWhite);

            tex.Apply(false, false);
            _icePrisonSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.28f), 26f, 0, SpriteMeshType.FullRect);
            return _icePrisonSprite;
        }

        private void EnsureSuperWorldVeils()
        {
            if (_cam == null) return;
            if (_invisVeilSr == null)
            {
                GameObject go = new GameObject("SuperInvisVeil");
                _invisVeilSr = go.AddComponent<SpriteRenderer>();
                _invisVeilSr.sprite = GetSuperSolidVeilSprite();
                _invisVeilSr.sortingOrder = 5145;
                _invisVeilSr.enabled = false;
            }
            if (_invisVigSr == null)
            {
                GameObject go = new GameObject("SuperInvisVignette");
                _invisVigSr = go.AddComponent<SpriteRenderer>();
                _invisVigSr.sprite = GetSuperInvisVigSprite();
                _invisVigSr.sortingOrder = 5675;
                _invisVigSr.enabled = false;
            }
            if (_invisShroudSr == null)
            {
                GameObject go = new GameObject("SuperInvisShroud");
                _invisShroudSr = go.AddComponent<SpriteRenderer>();
                _invisShroudSr.sprite = GetSuperInvisShroudSprite();
                _invisShroudSr.sortingOrder = 5595;
                _invisShroudSr.enabled = false;
            }
            if (_invisHaloSr == null)
            {
                GameObject go = new GameObject("SuperInvisEtherHalo");
                _invisHaloSr = go.AddComponent<SpriteRenderer>();
                _invisHaloSr.sprite = GetSuperInvisShroudSprite();
                _invisHaloSr.sortingOrder = 5603;
                _invisHaloSr.enabled = false;
            }
            if (_slowMoVeilSr == null)
            {
                GameObject go = new GameObject("SuperSlowMoVeil");
                _slowMoVeilSr = go.AddComponent<SpriteRenderer>();
                _slowMoVeilSr.sprite = GetSuperSolidVeilSprite();
                _slowMoVeilSr.sortingOrder = 5150;
                _slowMoVeilSr.enabled = false;
            }
            if (_slowMoClockFaceSr == null)
            {
                GameObject go = new GameObject("SuperSlowMoClockFace");
                _slowMoClockFaceSr = go.AddComponent<SpriteRenderer>();
                _slowMoClockFaceSr.sprite = GetSuperSlowMoClockFaceSprite();
                _slowMoClockFaceSr.sortingOrder = 5155;
                _slowMoClockFaceSr.enabled = false;
            }
            if (_slowMoClockHandSr == null)
            {
                GameObject go = new GameObject("SuperSlowMoClockHand");
                _slowMoClockHandSr = go.AddComponent<SpriteRenderer>();
                _slowMoClockHandSr.sprite = GetSuperSlowMoClockHandSprite();
                _slowMoClockHandSr.sortingOrder = 5158;
                _slowMoClockHandSr.enabled = false;
            }
            if (_slowMoDistortSr == null)
            {
                GameObject go = new GameObject("SuperSlowMoDistort");
                _slowMoDistortSr = go.AddComponent<SpriteRenderer>();
                _slowMoDistortSr.sprite = GetSuperDistortLensSprite();
                _slowMoDistortSr.sortingOrder = 5160;
                _slowMoDistortSr.enabled = false;
            }
            if (_freezeVeilSr == null)
            {
                GameObject go = new GameObject("SuperFreezeVeil");
                _freezeVeilSr = go.AddComponent<SpriteRenderer>();
                _freezeVeilSr.sprite = GetSuperSolidVeilSprite();
                _freezeVeilSr.sortingOrder = 5150;
                _freezeVeilSr.enabled = false;
            }
            if (_freezeVigSr == null)
            {
                GameObject go = new GameObject("SuperFreezeVignette");
                _freezeVigSr = go.AddComponent<SpriteRenderer>();
                _freezeVigSr.sprite = GetSuperFreezeVigSprite();
                _freezeVigSr.sortingOrder = 5680;
                _freezeVigSr.enabled = false;
            }
        }

        private void HideSuperWorldVeils()
        {
            if (_invisVeilSr != null) _invisVeilSr.enabled = false;
            if (_invisVigSr != null) _invisVigSr.enabled = false;
            if (_invisShroudSr != null) _invisShroudSr.enabled = false;
            if (_invisHaloSr != null) _invisHaloSr.enabled = false;
            if (_slowMoVeilSr != null) _slowMoVeilSr.enabled = false;
            if (_slowMoClockFaceSr != null) _slowMoClockFaceSr.enabled = false;
            if (_slowMoClockHandSr != null) _slowMoClockHandSr.enabled = false;
            if (_slowMoDistortSr != null) _slowMoDistortSr.enabled = false;
            if (_freezeVeilSr != null) _freezeVeilSr.enabled = false;
            if (_freezeVigSr != null) _freezeVigSr.enabled = false;
        }

        private void UpdateSuperWorldVeils()
        {
            bool invisOn = IsPlayerInvisible();
            bool slowOn = IsSlowMoSuperActive();
            bool freezeOn = IsFreezeSuperActive();
            if (!invisOn && !slowOn && !freezeOn)
            {
                HideSuperWorldVeils();
                return;
            }
            if (_cam == null) return;
            EnsureSuperWorldVeils();

            Vector3 camPos = _cam.transform.position;
            float camH = _cam.orthographicSize * 2.35f;
            float camW = camH * Mathf.Max(1.2f, _cam.aspect);

            if (_invisVeilSr != null)
            {
                _invisVeilSr.enabled = invisOn;
                if (invisOn)
                {
                    float drift = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.1f);
                    _invisVeilSr.transform.position = new Vector3(camPos.x, camPos.y, 0f);
                    _invisVeilSr.transform.localScale = new Vector3(camW, camH, 1f);
                    // Lavis astral doux indigo-lavande nacree
                    _invisVeilSr.color = new Color(0.14f, 0.12f, 0.30f, 0.16f + 0.04f * drift);
                }
            }

            if (_invisVigSr != null)
            {
                _invisVigSr.enabled = invisOn;
                if (invisOn)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.4f);
                    float vigScale = 1.04f - 0.03f * pulse;
                    _invisVigSr.transform.position = new Vector3(camPos.x, camPos.y, 0f);
                    _invisVigSr.transform.localScale = new Vector3(camW * vigScale, camH * vigScale, 1f);
                    _invisVigSr.color = new Color(0.92f, 0.94f, 1f, 0.52f + 0.14f * pulse);
                }
            }

            if (_invisShroudSr != null)
            {
                _invisShroudSr.enabled = invisOn;
                if (invisOn)
                {
                    float t = Time.unscaledTime;
                    float breathe = 0.5f + 0.5f * Mathf.Sin(t * 2.8f);
                    float hoverY = Mathf.Sin(t * 3.6f) * 0.08f;
                    float sScale = 1.18f + 0.16f * breathe;
                    _invisShroudSr.transform.position = new Vector3(_playerPos.x, _playerPos.y + 0.45f + hoverY, 0f);
                    _invisShroudSr.transform.localScale = new Vector3(sScale, sScale * 0.92f, 1f);
                    _invisShroudSr.transform.rotation = Quaternion.Euler(0f, 0f, -t * 22f);
                    _invisShroudSr.color = new Color(0.84f, 0.88f, 1f, 0.58f + 0.16f * breathe);
                }
            }

            if (_invisHaloSr != null)
            {
                _invisHaloSr.enabled = invisOn;
                if (invisOn)
                {
                    float t = Time.unscaledTime;
                    float breathe2 = 0.5f + 0.5f * Mathf.Sin(t * 2.3f + 1.6f);
                    float hoverY = Mathf.Sin(t * 3.6f) * 0.08f;
                    float hScale = 0.86f + 0.14f * breathe2;
                    _invisHaloSr.transform.position = new Vector3(_playerPos.x, _playerPos.y + 0.52f + hoverY, 0f);
                    _invisHaloSr.transform.localScale = new Vector3(hScale, hScale * 1.12f, 1f);
                    _invisHaloSr.transform.rotation = Quaternion.Euler(0f, 0f, t * 18f);
                    _invisHaloSr.color = new Color(0.95f, 0.92f, 1f, 0.34f + 0.14f * breathe2);
                }
            }

            float clockPulse = Mathf.Clamp01(_slowMoClockPulse);

            if (_slowMoVeilSr != null)
            {
                _slowMoVeilSr.enabled = slowOn;
                if (slowOn)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5.0f);
                    _slowMoVeilSr.transform.position = new Vector3(camPos.x, camPos.y, 0f);
                    _slowMoVeilSr.transform.localScale = new Vector3(camW, camH, 1f);
                    // Voile sombre ardoise-indigo desature qui preserve l'ambiance gothique tout en figeant le monde
                    _slowMoVeilSr.color = new Color(0.24f, 0.30f, 0.42f, 0.36f + 0.04f * pulse);
                }
            }

            if (_slowMoClockFaceSr != null)
            {
                _slowMoClockFaceSr.enabled = slowOn;
                if (slowOn)
                {
                    float breathe = 0.02f * Mathf.Sin(Time.unscaledTime * 3.5f);
                    float faceScale = 1.00f + 0.09f * clockPulse + breathe;
                    _slowMoClockFaceSr.transform.position = new Vector3(_playerPos.x, _playerPos.y + 0.35f, 0f);
                    _slowMoClockFaceSr.transform.localScale = new Vector3(faceScale, faceScale, 1f);
                    _slowMoClockFaceSr.transform.rotation = Quaternion.identity;
                    _slowMoClockFaceSr.color = Color.Lerp(
                        new Color(0.84f, 0.92f, 1f, 0.56f),
                        new Color(1f, 0.96f, 0.80f, 0.90f),
                        clockPulse);
                }
            }

            if (_slowMoClockHandSr != null)
            {
                _slowMoClockHandSr.enabled = slowOn;
                if (slowOn)
                {
                    // Saut net par crans de 30 degres dans le sens horaire + micro-rebond mecanique sur chaque tic/tac
                    float bounce = Mathf.Sin((1f - clockPulse) * Mathf.PI * 2.2f) * clockPulse * 5.0f;
                    float handAngleDeg = -(_slowMoTickIndex * 30f + bounce);
                    float handScale = 1.00f + 0.11f * clockPulse;
                    _slowMoClockHandSr.transform.position = new Vector3(_playerPos.x, _playerPos.y + 0.35f, 0f);
                    _slowMoClockHandSr.transform.localScale = new Vector3(handScale, handScale, 1f);
                    _slowMoClockHandSr.transform.rotation = Quaternion.Euler(0f, 0f, handAngleDeg);
                    _slowMoClockHandSr.color = Color.Lerp(
                        new Color(0.84f, 0.94f, 1f, 0.82f),
                        new Color(1f, 0.97f, 0.78f, 1f),
                        clockPulse);
                }
            }

            if (_slowMoDistortSr != null)
            {
                _slowMoDistortSr.enabled = slowOn;
                if (slowOn)
                {
                    float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7.5f);
                    float scale = 1.05f + 0.12f * wave + 0.06f * clockPulse;
                    _slowMoDistortSr.transform.position = new Vector3(_playerPos.x, _playerPos.y + 0.45f, 0f);
                    _slowMoDistortSr.transform.localScale = new Vector3(scale, scale, 1f);
                    _slowMoDistortSr.transform.rotation = Quaternion.Euler(0f, 0f, Time.unscaledTime * 42f);
                    _slowMoDistortSr.color = new Color(0.76f, 0.86f, 1f, 0.28f + 0.09f * wave + 0.09f * clockPulse);
                }
            }

            if (_freezeVeilSr != null)
            {
                _freezeVeilSr.enabled = freezeOn;
                if (freezeOn)
                {
                    float shimmer = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.4f);
                    _freezeVeilSr.transform.position = new Vector3(camPos.x, camPos.y, 0f);
                    _freezeVeilSr.transform.localScale = new Vector3(camW, camH, 1f);
                    _freezeVeilSr.color = new Color(0.08f, 0.36f, 0.62f, 0.14f + 0.03f * shimmer);
                }
            }

            if (_freezeVigSr != null)
            {
                _freezeVigSr.enabled = freezeOn;
                if (freezeOn)
                {
                    float shimmer = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.4f);
                    float vigScale = 1.02f - 0.025f * shimmer;
                    _freezeVigSr.transform.position = new Vector3(camPos.x, camPos.y, 0f);
                    _freezeVigSr.transform.localScale = new Vector3(camW * vigScale, camH * vigScale, 1f);
                    _freezeVigSr.color = new Color(0.92f, 0.98f, 1f, 0.66f + 0.12f * shimmer);
                }
            }
        }
    }
}
