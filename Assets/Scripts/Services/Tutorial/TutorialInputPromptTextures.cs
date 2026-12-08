using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Generateur et cache de textures SDF vectorielles anti-aliasees (haute nettete Retina)
    /// pour les widgets de commandes animees du tutoriel : touches clavier 3D, souris gothique,
    /// icone View (deux fenetres), pave tactile DualSense, bumpers/gachettes zoomes,
    /// stick directionnel, D-pad et symboles PlayStation vectoriels purs.
    /// </summary>
    public static class TutorialInputPromptTextures
    {
        private static Texture2D _keycapTex;
        private static Texture2D _keycapWideTex;
        private static Texture2D _mouseBodyTex;
        private static Texture2D _mouseLeftClickTex;
        private static Texture2D _mouseRightClickTex;
        private static Texture2D _viewWindowsTex;
        private static Texture2D _psTouchpadTex;
        private static Texture2D _psTouchpadLedTex;
        private static Texture2D _promptBumperTex;
        private static Texture2D _promptTriggerTex;
        private static Texture2D _stickWellTex;
        private static Texture2D _stickCapTex;
        private static Texture2D _dirArrowTex;
        private static Texture2D _faceButtonTex;
        private static Texture2D _ringTex;
        private static Texture2D _softGlowTex;
        private static Texture2D _dpadCrossTex;
        private static Texture2D _dpadArmGlowTex;
        private static Texture2D _psCrossTex;
        private static Texture2D _psCircleTex;
        private static Texture2D _psSquareTex;
        private static Texture2D _psTriangleTex;

        private static Texture2D CreateSdfTex(int w, int h)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
        }

        public static Texture2D GetKeycapTex()
        {
            if (_keycapTex != null) return _keycapTex;
            _keycapTex = BuildKeycapTexture(64, 64, 24.5f, 23.5f, 8.5f, 5.5f);
            return _keycapTex;
        }

        public static Texture2D GetKeycapWideTex()
        {
            if (_keycapWideTex != null) return _keycapWideTex;
            _keycapWideTex = BuildKeycapTexture(128, 56, 56.0f, 20.0f, 8.0f, 5.0f);
            return _keycapWideTex;
        }

        private static Texture2D BuildKeycapTexture(int w, int h, float halfW, float halfH, float radius, float skirtDrop)
        {
            Texture2D tex = CreateSdfTex(w, h);
            Color[] px = new Color[w * h];
            float cx = (w - 1) * 0.5f;
            float baseCy = (h - 1) * 0.5f + skirtDrop * 0.35f;
            float topCy = baseCy - skirtDrop * 0.65f;

            for (int y = 0; y < h; y++)
            {
                float gy = (h - 1) - y;
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x, gy);
                    Color col = Color.clear;

                    // Ombre douce sous la touche
                    float dShadow = SdRoundedBox(p - new Vector2(cx, baseCy + 2.2f), new Vector2(halfW + 1.0f, halfH + 0.5f), radius + 1f);
                    if (dShadow < 4.5f)
                    {
                        float shA = Mathf.Clamp01(1f - Mathf.Max(0f, dShadow) / 4.5f) * 0.42f;
                        col = AlphaBlend(col, new Color(0.02f, 0.01f, 0.04f, shA));
                    }

                    // Socle 3D inferieur (jupe biseautee neutre teintable)
                    float dSkirt = SdRoundedBox(p - new Vector2(cx, baseCy), new Vector2(halfW, halfH), radius);
                    float skirtGrad = Mathf.Clamp01((gy - (baseCy - halfH)) / (halfH * 2f));
                    Color skirtFill = Color.Lerp(new Color(0.62f, 0.60f, 0.68f, 1f), new Color(0.38f, 0.36f, 0.44f, 1f), skirtGrad);
                    BlendSdf(ref col, dSkirt, skirtFill, new Color(0.92f, 0.90f, 0.96f, 0.85f), 1.6f);

                    // Face superieure surelevee
                    float topHalfW = halfW - 3.0f;
                    float topHalfH = halfH - 3.6f;
                    float dTop = SdRoundedBox(p - new Vector2(cx, topCy), new Vector2(topHalfW, topHalfH), Mathf.Max(4f, radius - 2.2f));
                    float topGrad = Mathf.Clamp01((gy - (topCy - topHalfH)) / Mathf.Max(1f, topHalfH * 2f));
                    Color topFill = Color.Lerp(new Color(0.98f, 0.97f, 1.00f, 1f), new Color(0.78f, 0.76f, 0.84f, 1f), topGrad);
                    BlendSdf(ref col, dTop, topFill, new Color(1f, 1f, 1f, 0.55f), 1.2f);

                    // Fin reflet speculaire sur le bord superieur interne
                    if (dTop < -0.5f && dTop > -4.2f && gy < topCy - topHalfH * 0.25f)
                    {
                        float hiA = Mathf.Clamp01(1f - Mathf.Abs(dTop + 1.8f) / 1.8f) * 0.42f;
                        col = AlphaBlend(col, new Color(1f, 1f, 1f, hiA));
                    }

                    px[y * w + x] = col;
                }
            }

            tex.SetPixels(px);
            tex.Apply(false, false);
            return tex;
        }

        private static float SdMouseSilhouette(Vector2 p, int w, int h)
        {
            Vector2 c = new Vector2((w - 1) * 0.5f, (h - 1) * 0.5f);
            Vector2 q = p - c;
            // Profil ergonomique : partie haute legerement plus large, bas arrondi doux
            float taper = Mathf.Lerp(1.02f, 0.90f, Mathf.Clamp01((q.y + 38f) / 76f));
            Vector2 qs = new Vector2(q.x / taper, q.y);
            return SdRoundedBox(qs, new Vector2(23.5f, 38.5f), 20.5f) * 0.96f;
        }

        public static Texture2D GetMouseBodyTex()
        {
            if (_mouseBodyTex != null) return _mouseBodyTex;
            const int w = 64;
            const int h = 96;
            _mouseBodyTex = CreateSdfTex(w, h);
            Color[] px = new Color[w * h];
            float cx = (w - 1) * 0.5f;
            float splitY = h * 0.44f;

            for (int y = 0; y < h; y++)
            {
                float gy = (h - 1) - y;
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x, gy);
                    Color col = Color.clear;

                    float dBody = SdMouseSilhouette(p, w, h);
                    if (dBody < 5f)
                    {
                        if (dBody > 0f)
                        {
                            float sh = Mathf.Clamp01(1f - dBody / 5f) * 0.35f;
                            col = AlphaBlend(col, new Color(0.02f, 0.01f, 0.04f, sh));
                        }

                        float grad = Mathf.Clamp01((gy - 8f) / 80f);
                        Color fill = Color.Lerp(new Color(0.90f, 0.87f, 0.96f, 1f), new Color(0.50f, 0.45f, 0.62f, 1f), grad);
                        // Reflet central doux sur la coque inferieure
                        float dome = Mathf.Clamp01(1f - Vector2.Distance(p, new Vector2(cx, h * 0.66f)) / 24f);
                        fill = Color.Lerp(fill, new Color(0.96f, 0.94f, 1f, 1f), dome * 0.18f);

                        BlendSdf(ref col, dBody, fill, Color.white, 2.0f);
                    }

                    if (dBody < -1.5f)
                    {
                        // Rainure horizontale separant boutons et paume
                        float dHoriz = Mathf.Abs(gy - splitY) - 1.0f;
                        BlendSdf(ref col, dHoriz, new Color(0.18f, 0.14f, 0.26f, 0.85f), Color.clear, 0f);

                        // Rainure verticale entre clic gauche et clic droit
                        if (gy < splitY + 0.5f)
                        {
                            float dVert = Mathf.Abs(x - cx) - 1.0f;
                            BlendSdf(ref col, dVert, new Color(0.18f, 0.14f, 0.26f, 0.85f), Color.clear, 0f);
                        }

                        // Molette centrale encastree
                        float dWheelWell = SdRoundedBox(p - new Vector2(cx, h * 0.29f), new Vector2(4.8f, 10.2f), 4.2f);
                        BlendSdf(ref col, dWheelWell, new Color(0.14f, 0.10f, 0.22f, 0.95f), new Color(0.85f, 0.82f, 0.92f, 0.55f), 0.9f);

                        float dWheel = SdRoundedBox(p - new Vector2(cx, h * 0.29f), new Vector2(3.1f, 7.6f), 2.8f);
                        BlendSdf(ref col, dWheel, new Color(0.86f, 0.84f, 0.94f, 1f), Color.white, 0.8f);
                    }

                    px[y * w + x] = col;
                }
            }

            _mouseBodyTex.SetPixels(px);
            _mouseBodyTex.Apply(false, false);
            return _mouseBodyTex;
        }

        public static Texture2D GetMouseLeftClickTex()
        {
            if (_mouseLeftClickTex != null) return _mouseLeftClickTex;
            _mouseLeftClickTex = BuildMouseButtonOverlay(true);
            return _mouseLeftClickTex;
        }

        public static Texture2D GetMouseRightClickTex()
        {
            if (_mouseRightClickTex != null) return _mouseRightClickTex;
            _mouseRightClickTex = BuildMouseButtonOverlay(false);
            return _mouseRightClickTex;
        }

        private static Texture2D BuildMouseButtonOverlay(bool isLeft)
        {
            const int w = 64;
            const int h = 96;
            Texture2D tex = CreateSdfTex(w, h);
            Color[] px = new Color[w * h];
            float cx = (w - 1) * 0.5f;
            float splitY = h * 0.44f;

            for (int y = 0; y < h; y++)
            {
                float gy = (h - 1) - y;
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x, gy);
                    float dBody = SdMouseSilhouette(p, w, h) + 2.2f;
                    float dSide = isLeft ? (x - (cx - 1.8f)) : ((cx + 1.8f) - x);
                    float dBot = gy - (splitY - 1.8f);
                    float dWheelCut = SdRoundedBox(p - new Vector2(cx, h * 0.29f), new Vector2(5.6f, 11.0f), 4.8f);

                    float dBtn = Mathf.Max(Mathf.Max(dBody, dSide), dBot);
                    dBtn = Mathf.Max(dBtn, -dWheelCut);

                    float a = Mathf.Clamp01(0.55f - dBtn);
                    float grad = Mathf.Clamp01((gy - 10f) / 34f);
                    float lum = Mathf.Lerp(1.0f, 0.80f, grad);
                    px[y * w + x] = new Color(lum, lum, lum, a);
                }
            }

            tex.SetPixels(px);
            tex.Apply(false, false);
            return tex;
        }

        public static Texture2D GetViewWindowsTex()
        {
            if (_viewWindowsTex != null) return _viewWindowsTex;
            const int s = 48;
            _viewWindowsTex = CreateSdfTex(s, s);
            Color[] px = new Color[s * s];

            Vector2 backC = new Vector2(18.5f, 18.5f);
            Vector2 frontC = new Vector2(29.5f, 29.5f);
            Vector2 halfExt = new Vector2(10.2f, 8.2f);

            for (int y = 0; y < s; y++)
            {
                float gy = (s - 1) - y;
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x, gy);
                    float dFrontBox = SdRoundedBox(p - frontC, halfExt, 2.2f);
                    float dFrontStroke = Mathf.Abs(dFrontBox) - 1.75f;

                    float dBackBox = SdRoundedBox(p - backC, halfExt, 2.2f);
                    float dBackStroke = Mathf.Abs(dBackBox) - 1.75f;
                    // Masque la partie de la fenetre arriere couverte par la fenetre avant
                    float dBackMasked = Mathf.Max(dBackStroke, -(dFrontBox - 1.8f));

                    float d = Mathf.Min(dFrontStroke, dBackMasked);
                    float a = Mathf.Clamp01(0.60f - d);
                    px[y * s + x] = new Color(1f, 1f, 1f, a);
                }
            }

            _viewWindowsTex.SetPixels(px);
            _viewWindowsTex.Apply(false, false);
            return _viewWindowsTex;
        }

        public static Texture2D GetPsTouchpadTex()
        {
            if (_psTouchpadTex != null) return _psTouchpadTex;
            const int w = 112;
            const int h = 64;
            _psTouchpadTex = CreateSdfTex(w, h);
            Color[] px = new Color[w * h];
            float cx = (w - 1) * 0.5f;
            float cy = (h - 1) * 0.5f;

            for (int y = 0; y < h; y++)
            {
                float gy = (h - 1) - y;
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x, gy);
                    Color col = Color.clear;

                    // Legere conicite DualSense (plus large en haut, affinee en bas)
                    float tY = Mathf.Clamp01((gy - 6f) / 52f);
                    float taper = Mathf.Lerp(1.03f, 0.92f, tY);
                    Vector2 q = new Vector2((p.x - cx) / taper, p.y - cy);
                    float dPad = SdRoundedBox(q, new Vector2(48f, 25f), 8.5f) * 0.96f;

                    if (dPad < 5f)
                    {
                        if (dPad > 0f)
                        {
                            float shA = Mathf.Clamp01(1f - dPad / 5f) * 0.35f;
                            col = AlphaBlend(col, new Color(0.02f, 0.01f, 0.05f, shA));
                        }

                        Color fill = Color.Lerp(new Color(0.86f, 0.85f, 0.94f, 1f), new Color(0.56f, 0.54f, 0.68f, 1f), tY);
                        BlendSdf(ref col, dPad, fill, new Color(1f, 1f, 1f, 0.92f), 1.8f);
                    }

                    // Micro-points de texture DualSense dans la zone centrale
                    if (dPad < -5.5f && gy > 16f && gy < h - 10f)
                    {
                        float gx = Mathf.Repeat(x + 2f, 7f) - 3.5f;
                        float my = Mathf.Repeat(gy + 1f, 7f) - 3.5f;
                        float dotD = Mathf.Sqrt(gx * gx + my * my) - 0.95f;
                        if (dotD < 0.6f)
                        {
                            float dotA = Mathf.Clamp01(0.6f - dotD) * 0.24f;
                            col = AlphaBlend(col, new Color(0.18f, 0.16f, 0.26f, dotA));
                        }
                    }

                    // Rainure de barre lumineuse LED en haut
                    if (dPad < -2.2f)
                    {
                        float dSlot = SdRoundedBox(new Vector2(p.x - cx, p.y - 10.5f), new Vector2(36f, 2.2f), 2.0f);
                        BlendSdf(ref col, dSlot, new Color(0.18f, 0.20f, 0.30f, 0.90f), Color.clear, 0f);
                    }

                    px[y * w + x] = col;
                }
            }

            _psTouchpadTex.SetPixels(px);
            _psTouchpadTex.Apply(false, false);
            return _psTouchpadTex;
        }

        public static Texture2D GetPsTouchpadLedTex()
        {
            if (_psTouchpadLedTex != null) return _psTouchpadLedTex;
            const int w = 112;
            const int h = 64;
            _psTouchpadLedTex = CreateSdfTex(w, h);
            Color[] px = new Color[w * h];
            float cx = (w - 1) * 0.5f;

            for (int y = 0; y < h; y++)
            {
                float gy = (h - 1) - y;
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x, gy);
                    float dBar = SdRoundedBox(new Vector2(p.x - cx, p.y - 10.5f), new Vector2(35.5f, 2.0f), 1.8f);
                    float core = Mathf.Clamp01(0.6f - dBar);
                    float halo = Mathf.Clamp01(1f - Mathf.Max(0f, dBar) / 6.5f);
                    float a = Mathf.Clamp01(core + halo * halo * 0.45f);
                    px[y * w + x] = new Color(1f, 1f, 1f, a);
                }
            }

            _psTouchpadLedTex.SetPixels(px);
            _psTouchpadLedTex.Apply(false, false);
            return _psTouchpadLedTex;
        }

        public static Texture2D GetPromptBumperTex()
        {
            if (_promptBumperTex != null) return _promptBumperTex;
            const int w = 112;
            const int h = 48;
            _promptBumperTex = CreateSdfTex(w, h);
            Color[] px = new Color[w * h];
            float cx = (w - 1) * 0.5f;
            float cy = (h - 1) * 0.5f + 2f;

            for (int y = 0; y < h; y++)
            {
                float gy = (h - 1) - y;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x - cx) / 50f;
                    // Courbure d'epaule ergonomique (arche douce vers le haut au centre)
                    float arch = nx * nx * 5.2f;
                    Vector2 q = new Vector2(x - cx, (gy - cy) - arch);
                    Color col = Color.clear;

                    float d = SdRoundedBox(q, new Vector2(49f, 15.5f), 11.5f);
                    if (d < 4f)
                    {
                        if (d > 0f)
                        {
                            float shA = Mathf.Clamp01(1f - d / 4f) * 0.35f;
                            col = AlphaBlend(col, new Color(0.02f, 0.01f, 0.04f, shA));
                        }
                        float grad = Mathf.Clamp01((q.y + 15.5f) / 31f);
                        Color fill = Color.Lerp(new Color(0.95f, 0.93f, 1f, 1f), new Color(0.56f, 0.52f, 0.68f, 1f), grad);
                        BlendSdf(ref col, d, fill, Color.white, 2.0f);

                        if (d < -1.0f && d > -4.0f && q.y < -4f)
                        {
                            float hiA = Mathf.Clamp01(1f - Mathf.Abs(d + 2.2f) / 1.5f) * 0.42f;
                            col = AlphaBlend(col, new Color(1f, 1f, 1f, hiA));
                        }
                    }

                    px[y * w + x] = col;
                }
            }

            _promptBumperTex.SetPixels(px);
            _promptBumperTex.Apply(false, false);
            return _promptBumperTex;
        }

        public static Texture2D GetPromptTriggerTex()
        {
            if (_promptTriggerTex != null) return _promptTriggerTex;
            const int w = 84;
            const int h = 56;
            _promptTriggerTex = CreateSdfTex(w, h);
            Color[] px = new Color[w * h];
            float cx = (w - 1) * 0.5f;
            float cy = (h - 1) * 0.5f;

            for (int y = 0; y < h; y++)
            {
                float gy = (h - 1) - y;
                for (int x = 0; x < w; x++)
                {
                    Color col = Color.clear;
                    // Forme gachette distinctive : sommet bombe, base plus large courbee
                    float tY = Mathf.Clamp01((gy - 6f) / 44f);
                    float widthScale = Mathf.Lerp(0.82f, 1.06f, tY);
                    Vector2 q = new Vector2((x - cx) / widthScale, gy - cy);
                    float d = SdRoundedBox(q, new Vector2(32f, 21.5f), 13.5f) * 0.95f;

                    if (d < 4f)
                    {
                        if (d > 0f)
                        {
                            float shA = Mathf.Clamp01(1f - d / 4f) * 0.36f;
                            col = AlphaBlend(col, new Color(0.02f, 0.01f, 0.04f, shA));
                        }
                        Color fill = Color.Lerp(new Color(0.92f, 0.88f, 1f, 1f), new Color(0.46f, 0.41f, 0.58f, 1f), tY);
                        BlendSdf(ref col, d, fill, Color.white, 2.0f);

                        // Nervure horizontale de gachette
                        if (d < -3f)
                        {
                            float ridge = Mathf.Abs(gy - (h * 0.68f)) - 1.1f;
                            if (ridge < 1.2f)
                            {
                                float rA = Mathf.Clamp01(0.6f - ridge) * 0.30f;
                                col = AlphaBlend(col, new Color(1f, 1f, 1f, rA));
                            }
                        }
                    }

                    px[y * w + x] = col;
                }
            }

            _promptTriggerTex.SetPixels(px);
            _promptTriggerTex.Apply(false, false);
            return _promptTriggerTex;
        }

        public static Texture2D GetStickWellTex()
        {
            if (_stickWellTex != null) return _stickWellTex;
            const int s = 96;
            _stickWellTex = CreateSdfTex(s, s);
            Color[] px = new Color[s * s];
            Vector2 c = new Vector2((s - 1) * 0.5f, (s - 1) * 0.5f);

            for (int y = 0; y < s; y++)
            {
                float gy = (s - 1) - y;
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x, gy);
                    Vector2 rel = p - c;
                    float dist = rel.magnitude;
                    Color col = Color.clear;

                    // Anneau exterieur biseaute gothique
                    float dOuter = dist - 42.5f;
                    Color outerFill = Color.Lerp(new Color(0.28f, 0.21f, 0.38f, 1f), new Color(0.14f, 0.09f, 0.22f, 1f), Mathf.Clamp01((gy - 8f) / 80f));
                    BlendSdf(ref col, dOuter, outerFill, new Color(0.86f, 0.74f, 0.94f, 0.80f), 1.8f);

                    // Puits profond interieur
                    float dWell = dist - 36.5f;
                    float wellT = Mathf.Clamp01(dist / 36.5f);
                    Color wellFill = Color.Lerp(new Color(0.05f, 0.03f, 0.09f, 1f), new Color(0.12f, 0.08f, 0.19f, 1f), wellT * wellT);
                    BlendSdf(ref col, dWell, wellFill, new Color(0.50f, 0.38f, 0.64f, 0.65f), 1.2f);

                    // Cercle grave interne
                    float dGuide = Mathf.Abs(dist - 27.5f) - 0.7f;
                    BlendSdf(ref col, dGuide, new Color(0.45f, 0.35f, 0.58f, 0.38f), Color.clear, 0f);

                    // 4 encoches cardinales subtiles (N/S/E/O)
                    if (dist > 31f && dist < 36.5f)
                    {
                        float dTickH = Mathf.Abs(rel.y) - 1.3f;
                        float dTickV = Mathf.Abs(rel.x) - 1.3f;
                        float dTick = Mathf.Min(dTickH, dTickV);
                        BlendSdf(ref col, dTick, new Color(0.75f, 0.64f, 0.88f, 0.45f), Color.clear, 0f);
                    }

                    px[y * s + x] = col;
                }
            }

            _stickWellTex.SetPixels(px);
            _stickWellTex.Apply(false, false);
            return _stickWellTex;
        }

        public static Texture2D GetStickCapTex()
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

                    float dSh = Vector2.Distance(p, c + new Vector2(0f, 3.8f)) - 27.0f;
                    if (dSh < 4.5f)
                    {
                        float shA = Mathf.Clamp01(1f - Mathf.Max(0f, dSh) / 4.5f) * 0.48f;
                        col = AlphaBlend(col, new Color(0.02f, 0.01f, 0.04f, shA));
                    }

                    float dOuter = Vector2.Distance(p, c) - 25.8f;
                    float grad = Mathf.Clamp01((gy - (c.y - 25f)) / 50f);
                    Color outerFill = Color.Lerp(new Color(0.92f, 0.90f, 0.98f, 1f), new Color(0.48f, 0.44f, 0.60f, 1f), grad);
                    BlendSdf(ref col, dOuter, outerFill, Color.white, 2.0f);

                    // Creux concave central
                    float dInner = Vector2.Distance(p, c) - 18.2f;
                    Color innerFill = Color.Lerp(new Color(0.50f, 0.46f, 0.64f, 1f), new Color(0.84f, 0.80f, 0.94f, 1f), grad);
                    BlendSdf(ref col, dInner, innerFill, new Color(1f, 1f, 1f, 0.62f), 1.3f);

                    px[y * s + x] = col;
                }
            }

            _stickCapTex.SetPixels(px);
            _stickCapTex.Apply(false, false);
            return _stickCapTex;
        }

        /// <summary>
        /// Chevron directionnel pointant vers la DROITE (+X, 0 deg) pour rotation propre via GUIUtility.RotateAroundPivot.
        /// </summary>
        public static Texture2D GetDirArrowTex()
        {
            if (_dirArrowTex != null) return _dirArrowTex;
            const int s = 48;
            _dirArrowTex = CreateSdfTex(s, s);
            Color[] px = new Color[s * s];

            Vector2 tip = new Vector2(36.0f, 23.5f);
            Vector2 topWing = new Vector2(15.5f, 10.5f);
            Vector2 botWing = new Vector2(15.5f, 36.5f);
            Vector2 notch = new Vector2(21.5f, 23.5f);

            for (int y = 0; y < s; y++)
            {
                float gy = (s - 1) - y;
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x, gy);
                    float dTop = SdSegment(p, topWing, tip);
                    float dBot = SdSegment(p, botWing, tip);
                    float dChev = Mathf.Min(dTop, dBot) - 3.6f;

                    // Petit remplissage interne pointant vers la pointe pour une silhouette pleine nette
                    float dTri1 = SdTriangle(p, tip, topWing, notch);
                    float dTri2 = SdTriangle(p, tip, notch, botWing);
                    float dFill = Mathf.Min(dTri1, dTri2) - 0.6f;
                    float d = Mathf.Min(dChev, dFill);

                    float a = Mathf.Clamp01(0.65f - d);
                    px[y * s + x] = new Color(1f, 1f, 1f, a);
                }
            }

            _dirArrowTex.SetPixels(px);
            _dirArrowTex.Apply(false, false);
            return _dirArrowTex;
        }

        public static Texture2D GetFaceButtonTex()
        {
            if (_faceButtonTex != null) return _faceButtonTex;
            const int s = 64;
            _faceButtonTex = CreateSdfTex(s, s);
            Color[] px = new Color[s * s];
            Vector2 c = new Vector2((s - 1) * 0.5f, (s - 1) * 0.5f - 1.0f);

            for (int y = 0; y < s; y++)
            {
                float gy = (s - 1) - y;
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x, gy);
                    Color col = Color.clear;

                    // Base 3D legere sous le bouton
                    float dBase = Vector2.Distance(p, c + new Vector2(0f, 3.2f)) - 25.0f;
                    if (dBase < 3.5f)
                    {
                        float shA = Mathf.Clamp01(1f - Mathf.Max(0f, dBase) / 3.5f) * 0.45f;
                        col = AlphaBlend(col, new Color(0.03f, 0.02f, 0.06f, shA));
                    }

                    float d = Vector2.Distance(p, c) - 24.8f;
                    float grad = Mathf.Clamp01((gy - (c.y - 25f)) / 50f);
                    Color fill = Color.Lerp(new Color(0.98f, 0.98f, 1f, 1f), new Color(0.56f, 0.54f, 0.64f, 1f), grad);
                    BlendSdf(ref col, d, fill, Color.white, 2.2f);

                    // Reflet croissant superieur
                    float dSpec = Vector2.Distance(p, c + new Vector2(0f, -9.5f)) - 13.0f;
                    if (d < -1.8f && dSpec < 0f)
                    {
                        float specA = Mathf.Clamp01(-dSpec / 13f) * 0.30f;
                        col = AlphaBlend(col, new Color(1f, 1f, 1f, specA));
                    }

                    px[y * s + x] = col;
                }
            }

            _faceButtonTex.SetPixels(px);
            _faceButtonTex.Apply(false, false);
            return _faceButtonTex;
        }

        public static Texture2D GetRingTex()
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

        public static Texture2D GetSoftGlowTex()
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

        public static Texture2D GetDpadCrossTex()
        {
            if (_dpadCrossTex != null) return _dpadCrossTex;
            const int s = 84;
            _dpadCrossTex = CreateSdfTex(s, s);
            Color[] px = new Color[s * s];
            Vector2 c = new Vector2((s - 1) * 0.5f, (s - 1) * 0.5f);
            Color dpadTop = GameCatalog.Hex("#584778");
            Color dpadBot = GameCatalog.Hex("#2b2040");
            Color rim = new Color(0.84f, 0.74f, 0.96f, 0.90f);

            for (int y = 0; y < s; y++)
            {
                float gy = (s - 1) - y;
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x, gy);
                    Color col = Color.clear;
                    float dH = SdRoundedBox(p - c, new Vector2(31f, 10.5f), 4.2f);
                    float dV = SdRoundedBox(p - c, new Vector2(10.5f, 31f), 4.2f);
                    float dCross = Mathf.Min(dH, dV);
                    float grad = Mathf.Clamp01((gy - 10f) / 64f);
                    BlendSdf(ref col, dCross, Color.Lerp(dpadTop, dpadBot, grad), rim, 1.7f);

                    float dCenter = Vector2.Distance(p, c) - 6.8f;
                    BlendSdf(ref col, dCenter, GameCatalog.Hex("#181126"), new Color(0.60f, 0.50f, 0.78f, 0.55f), 1.1f);
                    px[y * s + x] = col;
                }
            }

            _dpadCrossTex.SetPixels(px);
            _dpadCrossTex.Apply(false, false);
            return _dpadCrossTex;
        }

        public static Texture2D GetDpadArmGlowTex()
        {
            if (_dpadArmGlowTex != null) return _dpadArmGlowTex;
            const int s = 40;
            _dpadArmGlowTex = CreateSdfTex(s, s);
            Color[] px = new Color[s * s];
            Vector2 c = new Vector2((s - 1) * 0.5f, (s - 1) * 0.5f);

            for (int y = 0; y < s; y++)
            {
                float gy = (s - 1) - y;
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x, gy);
                    Color col = Color.clear;
                    float d = SdRoundedBox(p - c, new Vector2(12.5f, 12.5f), 4.5f);
                    BlendSdf(ref col, d, new Color(1f, 1f, 1f, 0.95f), Color.white, 1.2f);
                    px[y * s + x] = col;
                }
            }

            _dpadArmGlowTex.SetPixels(px);
            _dpadArmGlowTex.Apply(false, false);
            return _dpadArmGlowTex;
        }

        public static Texture2D GetPsCrossTex()
        {
            if (_psCrossTex != null) return _psCrossTex;
            const int s = 48;
            _psCrossTex = CreateSdfTex(s, s);
            Color[] px = new Color[s * s];
            Vector2 a0 = new Vector2(11.5f, 11.5f);
            Vector2 a1 = new Vector2(35.5f, 35.5f);
            Vector2 b0 = new Vector2(35.5f, 11.5f);
            Vector2 b1 = new Vector2(11.5f, 35.5f);

            for (int y = 0; y < s; y++)
            {
                float gy = (s - 1) - y;
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x, gy);
                    float d = Mathf.Min(SdSegment(p, a0, a1), SdSegment(p, b0, b1)) - 2.6f;
                    px[y * s + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.65f - d));
                }
            }

            _psCrossTex.SetPixels(px);
            _psCrossTex.Apply(false, false);
            return _psCrossTex;
        }

        public static Texture2D GetPsCircleTex()
        {
            if (_psCircleTex != null) return _psCircleTex;
            const int s = 48;
            _psCircleTex = CreateSdfTex(s, s);
            Color[] px = new Color[s * s];
            Vector2 center = new Vector2(23.5f, 23.5f);

            for (int y = 0; y < s; y++)
            {
                float gy = (s - 1) - y;
                for (int x = 0; x < s; x++)
                {
                    float d = Mathf.Abs(Vector2.Distance(new Vector2(x, gy), center) - 12.8f) - 2.5f;
                    px[y * s + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.65f - d));
                }
            }

            _psCircleTex.SetPixels(px);
            _psCircleTex.Apply(false, false);
            return _psCircleTex;
        }

        public static Texture2D GetPsSquareTex()
        {
            if (_psSquareTex != null) return _psSquareTex;
            const int s = 48;
            _psSquareTex = CreateSdfTex(s, s);
            Color[] px = new Color[s * s];
            Vector2 center = new Vector2(23.5f, 23.5f);

            for (int y = 0; y < s; y++)
            {
                float gy = (s - 1) - y;
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x, gy) - center;
                    float d = Mathf.Abs(SdRoundedBox(p, new Vector2(12.2f, 12.2f), 2.2f)) - 2.4f;
                    px[y * s + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.65f - d));
                }
            }

            _psSquareTex.SetPixels(px);
            _psSquareTex.Apply(false, false);
            return _psSquareTex;
        }

        public static Texture2D GetPsTriangleTex()
        {
            if (_psTriangleTex != null) return _psTriangleTex;
            const int s = 48;
            _psTriangleTex = CreateSdfTex(s, s);
            Color[] px = new Color[s * s];
            Vector2 a = new Vector2(23.5f, 9.0f);
            Vector2 b = new Vector2(37.5f, 35.5f);
            Vector2 c = new Vector2(9.5f, 35.5f);

            for (int y = 0; y < s; y++)
            {
                float gy = (s - 1) - y;
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x, gy);
                    float d = Mathf.Min(SdSegment(p, a, b), Mathf.Min(SdSegment(p, b, c), SdSegment(p, c, a))) - 2.5f;
                    px[y * s + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.65f - d));
                }
            }

            _psTriangleTex.SetPixels(px);
            _psTriangleTex.Apply(false, false);
            return _psTriangleTex;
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

        private static float SdTriangle(Vector2 p, Vector2 p0, Vector2 p1, Vector2 p2)
        {
            Vector2 e0 = p1 - p0, e1 = p2 - p1, e2 = p0 - p2;
            Vector2 v0 = p - p0, v1 = p - p1, v2 = p - p2;
            Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Mathf.Max(0.0001f, Vector2.Dot(e0, e0)));
            Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Mathf.Max(0.0001f, Vector2.Dot(e1, e1)));
            Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Mathf.Max(0.0001f, Vector2.Dot(e2, e2)));
            float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
            Vector2 d = Vector2.Min(
                Vector2.Min(
                    new Vector2(Vector2.Dot(pq0, pq0), s * (v0.x * e0.y - v0.y * e0.x)),
                    new Vector2(Vector2.Dot(pq1, pq1), s * (v1.x * e1.y - v1.y * e1.x))),
                new Vector2(Vector2.Dot(pq2, pq2), s * (v2.x * e2.y - v2.y * e2.x)));
            return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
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
