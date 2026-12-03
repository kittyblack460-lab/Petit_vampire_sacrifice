using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Couche de generation vectorielle SDF anti-aliasee (style SVG haute nettete)
    /// pour la manette animee : coque gothique, gachettes, bumpers, sticks mobiles,
    /// croix directionnelle, boutons facade, symboles PlayStation vectoriels et halos.
    /// </summary>
    public static partial class GamepadVectorDiagram
    {
        private const int TexW = 480;
        private const int TexH = 288;

        private static Texture2D _shellTex;
        private static Texture2D _triggerTex;
        private static Texture2D _bumperTex;
        private static Texture2D _stickCapTex;
        private static Texture2D _dpadCrossTex;
        private static Texture2D _dpadArmTex;
        private static Texture2D _pillTex;
        private static Texture2D _faceBtnTex;
        private static Texture2D _rubyGemTex;
        private static Texture2D _ringTex;
        private static Texture2D _softGlowTex;
        private static Texture2D _circleTex;
        private static Texture2D _psTriangleTex;
        private static Texture2D _psSquareTex;
        private static Texture2D _psCircleTex;
        private static Texture2D _psCrossTex;

        // Ancres normalisees (u: 0..1 gauche->droite, v: 0..1 haut->bas en coordonnees GUI)
        private static readonly Vector2 AnchorLT = new Vector2(0.215f, 0.088f);
        private static readonly Vector2 AnchorRT = new Vector2(0.785f, 0.088f);
        private static readonly Vector2 AnchorLB = new Vector2(0.220f, 0.168f);
        private static readonly Vector2 AnchorRB = new Vector2(0.780f, 0.168f);
        private static readonly Vector2 AnchorLStick = new Vector2(0.245f, 0.440f);
        private static readonly Vector2 AnchorRStick = new Vector2(0.645f, 0.648f);
        private static readonly Vector2 AnchorDpad = new Vector2(0.355f, 0.648f);
        private static readonly Vector2 AnchorSelect = new Vector2(0.425f, 0.435f);
        private static readonly Vector2 AnchorStart = new Vector2(0.575f, 0.435f);
        private static readonly Vector2 AnchorCrest = new Vector2(0.500f, 0.600f);
        private static readonly Vector2 AnchorY = new Vector2(0.755f, 0.325f);
        private static readonly Vector2 AnchorX = new Vector2(0.685f, 0.435f);
        private static readonly Vector2 AnchorB = new Vector2(0.825f, 0.435f);
        private static readonly Vector2 AnchorA = new Vector2(0.755f, 0.545f);

        private static Texture2D CreateSdfTex(int w, int h)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
        }

        private static Texture2D GetCircleTex()
        {
            if (_circleTex != null) return _circleTex;
            const int s = 32;
            _circleTex = CreateSdfTex(s, s);
            Color[] px = new Color[s * s];
            float c = (s - 1) * 0.5f;
            float r = s * 0.44f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) - r;
                    float a = Mathf.Clamp01(0.5f - d);
                    px[y * s + x] = new Color(1f, 1f, 1f, a);
                }
            }
            _circleTex.SetPixels(px);
            _circleTex.Apply(false, false);
            return _circleTex;
        }

        private static Texture2D GetRingTex()
        {
            if (_ringTex != null) return _ringTex;
            const int s = 96;
            _ringTex = CreateSdfTex(s, s);
            Color[] px = new Color[s * s];
            float c = (s - 1) * 0.5f;
            float radius = s * 0.43f;
            float halfThick = 2.6f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dist = Mathf.Abs(Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) - radius);
                    float a = Mathf.Clamp01(0.65f - (dist - halfThick));
                    px[y * s + x] = new Color(1f, 1f, 1f, a);
                }
            }
            _ringTex.SetPixels(px);
            _ringTex.Apply(false, false);
            return _ringTex;
        }

        private static Texture2D GetSoftGlowTex()
        {
            if (_softGlowTex != null) return _softGlowTex;
            const int s = 96;
            _softGlowTex = CreateSdfTex(s, s);
            Color[] px = new Color[s * s];
            float c = (s - 1) * 0.5f;
            float maxR = s * 0.48f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float t = Mathf.Clamp01(1f - Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / maxR);
                    float a = t * t * (3f - 2f * t);
                    px[y * s + x] = new Color(1f, 1f, 1f, a);
                }
            }
            _softGlowTex.SetPixels(px);
            _softGlowTex.Apply(false, false);
            return _softGlowTex;
        }

        public static Texture2D GetGamepadShellTexture()
        {
            if (_shellTex != null) return _shellTex;

            _shellTex = CreateSdfTex(TexW, TexH);
            Color[] pixels = new Color[TexW * TexH];

            Color rimCol = GameCatalog.Hex("#c81d4a");
            Color rimHi = new Color(1f, 0.48f, 0.62f, 0.50f);
            Color rimGlow = new Color(0.88f, 0.14f, 0.34f, 0.34f);
            Color shellTop = GameCatalog.Hex("#302444");
            Color shellMid = GameCatalog.Hex("#1e162e");
            Color shellBot = GameCatalog.Hex("#110b1c");
            Color recess = GameCatalog.Hex("#0b0712");
            Color wellRim = new Color(0.38f, 0.28f, 0.52f, 0.85f);

            float sx = TexW / 440f;
            float sy = TexH / 256f;

            Vector2 lsC = new Vector2(AnchorLStick.x * TexW, AnchorLStick.y * TexH);
            Vector2 rsC = new Vector2(AnchorRStick.x * TexW, AnchorRStick.y * TexH);
            Vector2 dpC = new Vector2(AnchorDpad.x * TexW, AnchorDpad.y * TexH);
            Vector2 selC = new Vector2(AnchorSelect.x * TexW, AnchorSelect.y * TexH);
            Vector2 stC = new Vector2(AnchorStart.x * TexW, AnchorStart.y * TexH);
            Vector2 yC = new Vector2(AnchorY.x * TexW, AnchorY.y * TexH);
            Vector2 xC = new Vector2(AnchorX.x * TexW, AnchorX.y * TexH);
            Vector2 bC = new Vector2(AnchorB.x * TexW, AnchorB.y * TexH);
            Vector2 aC = new Vector2(AnchorA.x * TexW, AnchorA.y * TexH);
            Vector2 crestC = new Vector2(AnchorCrest.x * TexW, AnchorCrest.y * TexH);

            for (int py = 0; py < TexH; py++)
            {
                float gy = (TexH - 1) - py;
                for (int px = 0; px < TexW; px++)
                {
                    Vector2 p = new Vector2(px, gy);
                    Vector2 pRef = new Vector2(px / sx, gy / sy);
                    Color col = new Color(0f, 0f, 0f, 0f);

                    float dBody = SdGamepadShell(pRef) * sx;
                    if (dBody < 10f)
                    {
                        if (dBody > 0f)
                        {
                            float glowA = Mathf.Clamp01(1f - dBody / 10f);
                            col = AlphaBlend(col, new Color(rimGlow.r, rimGlow.g, rimGlow.b, rimGlow.a * glowA * glowA));
                        }

                        float gradT = Mathf.Clamp01((gy - 44f) / 205f);
                        Color bodyFill = gradT < 0.5f
                            ? Color.Lerp(shellTop, shellMid, gradT * 2f)
                            : Color.Lerp(shellMid, shellBot, (gradT - 0.5f) * 2f);

                        // Reflet courbe superieur style vectoriel SVG
                        float topSpec = Mathf.Clamp01(1f - Mathf.Abs(gy - 66f) / 22f)
                                      * Mathf.Clamp01(1f - Mathf.Abs(px - TexW * 0.5f) / 172f);
                        bodyFill = Color.Lerp(bodyFill, new Color(0.42f, 0.31f, 0.58f, 1f), topSpec * 0.40f);

                        // Nervure interieure subtile sur les poignees
                        float gripContour = Mathf.Clamp01(1f - Mathf.Abs(dBody + 10f) / 2.2f);
                        bodyFill = Color.Lerp(bodyFill, new Color(0.46f, 0.18f, 0.34f, 1f), gripContour * 0.25f);

                        BlendSdf(ref col, dBody, bodyFill, rimCol, 2.4f);

                        // Fine ligne speculaire interne sur le bord superieur
                        if (dBody < -1.2f && dBody > -4.2f && gy < TexH * 0.56f)
                        {
                            float hiA = Mathf.Clamp01(1f - Mathf.Abs(dBody + 2.6f) / 1.4f) * Mathf.Clamp01(1f - (gy - 45f) / 110f);
                            col = AlphaBlend(col, new Color(rimHi.r, rimHi.g, rimHi.b, rimHi.a * hiA));
                        }
                    }

                    // Puits encastres a l'interieur de la coque (les pieces mobiles sont dessinees animees par-dessus)
                    if (dBody < -1.8f)
                    {
                        // Socle central du rubis gothique
                        float dCrestWell = Vector2.Distance(p, crestC) - 13.5f;
                        BlendSdf(ref col, dCrestWell, recess, new Color(0.62f, 0.16f, 0.30f, 0.85f), 1.5f);

                        // Puits stick gauche + anneau directionnel grave
                        float dLsWell = Vector2.Distance(p, lsC) - 29.5f;
                        BlendSdf(ref col, dLsWell, recess, wellRim, 1.6f);
                        float dLsRing = Mathf.Abs(Vector2.Distance(p, lsC) - 24f) - 0.7f;
                        BlendSdf(ref col, dLsRing, new Color(0.28f, 0.20f, 0.40f, 0.55f), Color.clear, 0f);

                        // Puits stick droit (decoratif)
                        float dRsWell = Vector2.Distance(p, rsC) - 23.0f;
                        BlendSdf(ref col, dRsWell, recess, new Color(0.30f, 0.22f, 0.42f, 0.75f), 1.4f);

                        // Puits croix directionnelle (D-Pad)
                        float dDpWell = Vector2.Distance(p, dpC) - 27.5f;
                        BlendSdf(ref col, dDpWell, recess, new Color(0.28f, 0.21f, 0.38f, 0.85f), 1.4f);

                        // Puits Select & Start
                        float dSelWell = SdRoundedBox(p - selC, new Vector2(18.5f, 9.5f), 8f);
                        BlendSdf(ref col, dSelWell, recess, new Color(0.45f, 0.34f, 0.56f, 0.65f), 1.1f);
                        float dStWell = SdRoundedBox(p - stC, new Vector2(18.5f, 9.5f), 8f);
                        BlendSdf(ref col, dStWell, recess, new Color(0.45f, 0.34f, 0.56f, 0.65f), 1.1f);

                        // Puits des 4 boutons facade
                        BlendSdf(ref col, Vector2.Distance(p, yC) - 16.0f, recess, wellRim, 1.2f);
                        BlendSdf(ref col, Vector2.Distance(p, xC) - 16.0f, recess, wellRim, 1.2f);
                        BlendSdf(ref col, Vector2.Distance(p, bC) - 16.0f, recess, wellRim, 1.2f);
                        BlendSdf(ref col, Vector2.Distance(p, aC) - 16.0f, recess, wellRim, 1.2f);
                    }

                    pixels[py * TexW + px] = col;
                }
            }

            _shellTex.SetPixels(pixels);
            _shellTex.Apply(false, false);
            return _shellTex;
        }

        private static Texture2D GetTriggerTexture()
        {
            if (_triggerTex != null) return _triggerTex;
            const int w = 72;
            const int h = 36;
            _triggerTex = CreateSdfTex(w, h);
            Color[] px = new Color[w * h];
            Vector2 c = new Vector2(w * 0.5f, h * 0.54f);
            for (int y = 0; y < h; y++)
            {
                float gy = (h - 1) - y;
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x, gy);
                    Color col = Color.clear;
                    float d = SdRoundedBox(p - c, new Vector2(30f, 13f), 8.5f);
                    float grad = Mathf.Clamp01((gy - 4f) / 26f);
                    Color fill = Color.Lerp(new Color(0.75f, 0.72f, 0.85f, 1f), new Color(0.42f, 0.38f, 0.52f, 1f), grad);
                    BlendSdf(ref col, d, fill, Color.white, 1.8f);
                    px[y * w + x] = col;
                }
            }
            _triggerTex.SetPixels(px);
            _triggerTex.Apply(false, false);
            return _triggerTex;
        }

        private static Texture2D GetBumperTexture()
        {
            if (_bumperTex != null) return _bumperTex;
            const int w = 112;
            const int h = 36;
            _bumperTex = CreateSdfTex(w, h);
            Color[] px = new Color[w * h];
            Vector2 c = new Vector2(w * 0.5f, h * 0.52f);
            for (int y = 0; y < h; y++)
            {
                float gy = (h - 1) - y;
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x, gy);
                    Color col = Color.clear;
                    float d = SdRoundedBox(p - c, new Vector2(50f, 13.5f), 9.5f);
                    float grad = Mathf.Clamp01((gy - 4f) / 26f);
                    Color fill = Color.Lerp(new Color(0.88f, 0.85f, 0.96f, 1f), new Color(0.50f, 0.45f, 0.62f, 1f), grad);
                    BlendSdf(ref col, d, fill, Color.white, 1.9f);
                    px[y * w + x] = col;
                }
            }
            _bumperTex.SetPixels(px);
            _bumperTex.Apply(false, false);
            return _bumperTex;
        }

        private static Texture2D GetStickCapTexture()
        {
            if (_stickCapTex != null) return _stickCapTex;
            const int s = 72;
            _stickCapTex = CreateSdfTex(s, s);
            Color[] px = new Color[s * s];
            Vector2 c = new Vector2((s - 1) * 0.5f, (s - 1) * 0.5f);
            for (int y = 0; y < s; y++)
            {
                float gy = (s - 1) - y;
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x, gy);
                    Color col = Color.clear;
                    // Ombre portee douce sous le stick
                    float dSh = Vector2.Distance(p, c + new Vector2(0f, 3.5f)) - 27f;
                    if (dSh < 4f)
                    {
                        float shA = Mathf.Clamp01(1f - Mathf.Max(0f, dSh) / 4f) * 0.45f;
                        col = AlphaBlend(col, new Color(0.02f, 0.01f, 0.04f, shA));
                    }
                    // Calotte principale
                    float dOuter = Vector2.Distance(p, c) - 25.5f;
                    float grad = Mathf.Clamp01((gy - (c.y - 25f)) / 50f);
                    Color outerFill = Color.Lerp(new Color(0.86f, 0.82f, 0.95f, 1f), new Color(0.45f, 0.40f, 0.58f, 1f), grad);
                    BlendSdf(ref col, dOuter, outerFill, Color.white, 1.8f);
                    // Creux concave interieur
                    float dInner = Vector2.Distance(p, c) - 18.5f;
                    Color innerFill = Color.Lerp(new Color(0.48f, 0.43f, 0.62f, 1f), new Color(0.76f, 0.72f, 0.88f, 1f), grad);
                    BlendSdf(ref col, dInner, innerFill, new Color(0.92f, 0.88f, 1f, 0.55f), 1.2f);
                    px[y * s + x] = col;
                }
            }
            _stickCapTex.SetPixels(px);
            _stickCapTex.Apply(false, false);
            return _stickCapTex;
        }

        private static Texture2D GetDpadCrossTexture()
        {
            if (_dpadCrossTex != null) return _dpadCrossTex;
            const int s = 76;
            _dpadCrossTex = CreateSdfTex(s, s);
            Color[] px = new Color[s * s];
            Vector2 c = new Vector2((s - 1) * 0.5f, (s - 1) * 0.5f);
            Color dpadTop = GameCatalog.Hex("#4d3e6b");
            Color dpadBot = GameCatalog.Hex("#281e3b");
            Color rim = new Color(0.70f, 0.58f, 0.84f, 0.80f);
            for (int y = 0; y < s; y++)
            {
                float gy = (s - 1) - y;
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x, gy);
                    Color col = Color.clear;
                    float dH = SdRoundedBox(p - c, new Vector2(27f, 9.2f), 3.6f);
                    float dV = SdRoundedBox(p - c, new Vector2(9.2f, 27f), 3.6f);
                    float dCross = Mathf.Min(dH, dV);
                    float grad = Mathf.Clamp01((gy - 10f) / 56f);
                    BlendSdf(ref col, dCross, Color.Lerp(dpadTop, dpadBot, grad), rim, 1.5f);
                    float dCenter = Vector2.Distance(p, c) - 6.0f;
                    BlendSdf(ref col, dCenter, GameCatalog.Hex("#181126"), new Color(0.55f, 0.45f, 0.70f, 0.45f), 1.0f);
                    px[y * s + x] = col;
                }
            }
            _dpadCrossTex.SetPixels(px);
            _dpadCrossTex.Apply(false, false);
            return _dpadCrossTex;
        }

        private static Texture2D GetDpadArmTexture()
        {
            if (_dpadArmTex != null) return _dpadArmTex;
            const int s = 36;
            _dpadArmTex = CreateSdfTex(s, s);
            Color[] px = new Color[s * s];
            Vector2 c = new Vector2((s - 1) * 0.5f, (s - 1) * 0.5f);
            for (int y = 0; y < s; y++)
            {
                float gy = (s - 1) - y;
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x, gy);
                    Color col = Color.clear;
                    float d = SdRoundedBox(p - c, new Vector2(11.5f, 11.5f), 4f);
                    BlendSdf(ref col, d, new Color(1f, 1f, 1f, 0.92f), Color.white, 1.2f);
                    px[y * s + x] = col;
                }
            }
            _dpadArmTex.SetPixels(px);
            _dpadArmTex.Apply(false, false);
            return _dpadArmTex;
        }

        private static Texture2D GetPillTexture()
        {
            if (_pillTex != null) return _pillTex;
            const int w = 52;
            const int h = 28;
            _pillTex = CreateSdfTex(w, h);
            Color[] px = new Color[w * h];
            Vector2 c = new Vector2((w - 1) * 0.5f, (h - 1) * 0.5f);
            for (int y = 0; y < h; y++)
            {
                float gy = (h - 1) - y;
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x, gy);
                    Color col = Color.clear;
                    float d = SdRoundedBox(p - c, new Vector2(21f, 10f), 9f);
                    float grad = Mathf.Clamp01((gy - 4f) / 20f);
                    Color fill = Color.Lerp(new Color(0.92f, 0.88f, 0.98f, 1f), new Color(0.55f, 0.48f, 0.66f, 1f), grad);
                    BlendSdf(ref col, d, fill, Color.white, 1.7f);
                    px[y * w + x] = col;
                }
            }
            _pillTex.SetPixels(px);
            _pillTex.Apply(false, false);
            return _pillTex;
        }

        private static Texture2D GetFaceBtnTexture()
        {
            if (_faceBtnTex != null) return _faceBtnTex;
            const int s = 52;
            _faceBtnTex = CreateSdfTex(s, s);
            Color[] px = new Color[s * s];
            Vector2 c = new Vector2((s - 1) * 0.5f, (s - 1) * 0.5f);
            for (int y = 0; y < s; y++)
            {
                float gy = (s - 1) - y;
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x, gy);
                    Color col = Color.clear;
                    float d = Vector2.Distance(p, c) - 21f;
                    float grad = Mathf.Clamp01((gy - (c.y - 21f)) / 42f);
                    Color fill = Color.Lerp(new Color(0.96f, 0.96f, 1f, 1f), new Color(0.52f, 0.52f, 0.60f, 1f), grad);
                    BlendSdf(ref col, d, fill, Color.white, 2.0f);
                    // Reflet brillant superieur style bouton vectoriel
                    float dSpec = Vector2.Distance(p, c + new Vector2(0f, -8f)) - 11f;
                    if (d < -1.5f && dSpec < 0f)
                    {
                        float specA = Mathf.Clamp01(-dSpec / 11f) * 0.28f;
                        col = AlphaBlend(col, new Color(1f, 1f, 1f, specA));
                    }
                    px[y * s + x] = col;
                }
            }
            _faceBtnTex.SetPixels(px);
            _faceBtnTex.Apply(false, false);
            return _faceBtnTex;
        }

        private static Texture2D GetRubyGemTexture()
        {
            if (_rubyGemTex != null) return _rubyGemTex;
            const int s = 44;
            _rubyGemTex = CreateSdfTex(s, s);
            Color[] px = new Color[s * s];
            Vector2 c = new Vector2((s - 1) * 0.5f, (s - 1) * 0.5f);
            Color rubyDark = GameCatalog.Hex("#9f1239");
            Color rubyBright = GameCatalog.Hex("#fb7185");
            for (int y = 0; y < s; y++)
            {
                float gy = (s - 1) - y;
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x, gy) - c;
                    Color col = Color.clear;
                    // Losange gothique taille
                    float dDiamond = (Mathf.Abs(p.x) * 1.12f + Mathf.Abs(p.y) * 0.95f) - 14.5f;
                    float facet = Mathf.Clamp01(0.5f - (p.x * 0.03f + p.y * 0.04f));
                    Color fill = Color.Lerp(rubyDark, rubyBright, facet);
                    BlendSdf(ref col, dDiamond, fill, new Color(1f, 0.78f, 0.84f, 0.95f), 1.4f);
                    float dCore = (Mathf.Abs(p.x) * 1.12f + Mathf.Abs(p.y) * 0.95f) - 6.5f;
                    BlendSdf(ref col, dCore, new Color(1f, 0.88f, 0.92f, 0.55f), Color.clear, 0f);
                    px[y * s + x] = col;
                }
            }
            _rubyGemTex.SetPixels(px);
            _rubyGemTex.Apply(false, false);
            return _rubyGemTex;
        }

        private static Texture2D GetPsTriangleTex()
        {
            if (_psTriangleTex != null) return _psTriangleTex;
            const int s = 40;
            _psTriangleTex = CreateSdfTex(s, s);
            Color[] px = new Color[s * s];
            Vector2 a = new Vector2(20f, 7.5f);
            Vector2 b = new Vector2(31.5f, 29.5f);
            Vector2 c = new Vector2(8.5f, 29.5f);
            for (int y = 0; y < s; y++)
            {
                float gy = (s - 1) - y;
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x, gy);
                    float d = Mathf.Min(SdSegment(p, a, b), Mathf.Min(SdSegment(p, b, c), SdSegment(p, c, a))) - 2.1f;
                    px[y * s + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.6f - d));
                }
            }
            _psTriangleTex.SetPixels(px);
            _psTriangleTex.Apply(false, false);
            return _psTriangleTex;
        }

        private static Texture2D GetPsSquareTex()
        {
            if (_psSquareTex != null) return _psSquareTex;
            const int s = 40;
            _psSquareTex = CreateSdfTex(s, s);
            Color[] px = new Color[s * s];
            Vector2 center = new Vector2(19.5f, 19.5f);
            for (int y = 0; y < s; y++)
            {
                float gy = (s - 1) - y;
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x, gy) - center;
                    float d = Mathf.Abs(SdRoundedBox(p, new Vector2(10.2f, 10.2f), 2.0f)) - 2.0f;
                    px[y * s + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.6f - d));
                }
            }
            _psSquareTex.SetPixels(px);
            _psSquareTex.Apply(false, false);
            return _psSquareTex;
        }

        private static Texture2D GetPsCircleTex()
        {
            if (_psCircleTex != null) return _psCircleTex;
            const int s = 40;
            _psCircleTex = CreateSdfTex(s, s);
            Color[] px = new Color[s * s];
            Vector2 center = new Vector2(19.5f, 19.5f);
            for (int y = 0; y < s; y++)
            {
                float gy = (s - 1) - y;
                for (int x = 0; x < s; x++)
                {
                    float d = Mathf.Abs(Vector2.Distance(new Vector2(x, gy), center) - 10.5f) - 2.1f;
                    px[y * s + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.6f - d));
                }
            }
            _psCircleTex.SetPixels(px);
            _psCircleTex.Apply(false, false);
            return _psCircleTex;
        }

        private static Texture2D GetPsCrossTex()
        {
            if (_psCrossTex != null) return _psCrossTex;
            const int s = 40;
            _psCrossTex = CreateSdfTex(s, s);
            Color[] px = new Color[s * s];
            Vector2 a0 = new Vector2(9.5f, 9.5f);
            Vector2 a1 = new Vector2(29.5f, 29.5f);
            Vector2 b0 = new Vector2(29.5f, 9.5f);
            Vector2 b1 = new Vector2(9.5f, 29.5f);
            for (int y = 0; y < s; y++)
            {
                float gy = (s - 1) - y;
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x, gy);
                    float d = Mathf.Min(SdSegment(p, a0, a1), SdSegment(p, b0, b1)) - 2.2f;
                    px[y * s + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.6f - d));
                }
            }
            _psCrossTex.SetPixels(px);
            _psCrossTex.Apply(false, false);
            return _psCrossTex;
        }

        private static float SdGamepadShell(Vector2 p)
        {
            float cx = 220f;
            Vector2 sp = new Vector2(Mathf.Abs(p.x - cx), p.y);

            float dBridge = SdRoundedBox(sp - new Vector2(0f, 108f), new Vector2(115f, 52f), 26f);
            float dShoulder = Vector2.Distance(sp, new Vector2(110f, 114f)) - 58f;
            float dGrip = SdCapsule(sp, new Vector2(124f, 132f), new Vector2(156f, 206f), 34f);

            float d = SmoothMin(dBridge, dShoulder, 20f);
            d = SmoothMin(d, dGrip, 18f);

            float dCut = Vector2.Distance(sp, new Vector2(0f, 224f)) - 66f;
            d = Mathf.Max(d, -dCut);
            return d;
        }

        private static float SdSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 pa = p - a;
            Vector2 ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(0.0001f, Vector2.Dot(ba, ba)));
            return (pa - ba * h).magnitude;
        }

        private static float SdRoundedBox(Vector2 p, Vector2 b, float r)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - b + new Vector2(r, r);
            return Mathf.Min(Mathf.Max(q.x, q.y), 0f) + new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude - r;
        }

        private static float SdCapsule(Vector2 p, Vector2 a, Vector2 b, float r)
        {
            Vector2 pa = p - a;
            Vector2 ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(0.0001f, Vector2.Dot(ba, ba)));
            return (pa - ba * h).magnitude - r;
        }

        private static float SmoothMin(float a, float b, float k)
        {
            float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k);
            return Mathf.Lerp(b, a, h) - k * h * (1f - h);
        }

        private static void BlendSdf(ref Color dst, float d, Color fill, Color stroke, float strokeW)
        {
            float fillAlpha = Mathf.Clamp01(0.5f - d);
            if (fillAlpha > 0.001f)
            {
                dst = AlphaBlend(dst, new Color(fill.r, fill.g, fill.b, fill.a * fillAlpha));
            }
            if (strokeW > 0.05f)
            {
                float edgeDist = Mathf.Abs(d) - strokeW * 0.5f;
                float strokeAlpha = Mathf.Clamp01(0.5f - edgeDist);
                if (strokeAlpha > 0.001f)
                {
                    dst = AlphaBlend(dst, new Color(stroke.r, stroke.g, stroke.b, stroke.a * strokeAlpha));
                }
            }
        }

        private static Color AlphaBlend(Color dst, Color src)
        {
            float a = src.a + dst.a * (1f - src.a);
            if (a < 0.0001f) return new Color(0f, 0f, 0f, 0f);
            float r = (src.r * src.a + dst.r * dst.a * (1f - src.a)) / a;
            float g = (src.g * src.a + dst.g * dst.a * (1f - src.a)) / a;
            float b = (src.b * src.a + dst.b * dst.a * (1f - src.a)) / a;
            return new Color(r, g, b, a);
        }
    }
}
