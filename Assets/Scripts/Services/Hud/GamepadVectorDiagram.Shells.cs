using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Silhouettes vectorielles SDF (PlayStation DualSense &amp; Steam Deck),
    /// ancres normalisees par profil et textures dediees (pave tactile LED, icone View).
    /// </summary>
    public static partial class GamepadVectorDiagram
    {
        private struct DiagramAnchors
        {
            public Vector2 LT;
            public Vector2 RT;
            public Vector2 LB;
            public Vector2 RB;
            public Vector2 LStick;
            public Vector2 RStick;
            public Vector2 Dpad;
            public Vector2 Select;
            public Vector2 Start;
            public Vector2 Crest;
            public Vector2 Y;
            public Vector2 X;
            public Vector2 B;
            public Vector2 A;
            public float TriggerW;
            public float TriggerH;
            public float BumperW;
            public float BumperH;
            public float LStickSize;
            public float RStickSize;
            public float DpadSize;
            public float FaceBtnSize;
            public float PillW;
            public float PillH;
            public float CrestSize;
            public bool HasTouchpad;
            public bool HasScreen;
            public Rect ScreenUvRect;
        }

        private static Texture2D _psShellTex;
        private static Texture2D _steamDeckShellTex;
        private static Texture2D _psTouchpadTex;
        private static Texture2D _viewIconTex;

        private static readonly DiagramAnchors AnchorsXbox = new DiagramAnchors
        {
            LT = AnchorLT,
            RT = AnchorRT,
            LB = AnchorLB,
            RB = AnchorRB,
            LStick = AnchorLStick,
            RStick = AnchorRStick,
            Dpad = AnchorDpad,
            Select = AnchorSelect,
            Start = AnchorStart,
            Crest = AnchorCrest,
            Y = AnchorY,
            X = AnchorX,
            B = AnchorB,
            A = AnchorA,
            TriggerW = 64f,
            TriggerH = 30f,
            BumperW = 102f,
            BumperH = 30f,
            LStickSize = 46f,
            RStickSize = 36f,
            DpadSize = 54f,
            FaceBtnSize = 28.5f,
            PillW = 36f,
            PillH = 19f,
            CrestSize = 24f,
            HasTouchpad = false,
            HasScreen = false,
            ScreenUvRect = new Rect(0f, 0f, 0f, 0f)
        };

        private static readonly DiagramAnchors AnchorsPlayStation = new DiagramAnchors
        {
            LT = new Vector2(0.215f, 0.088f),
            RT = new Vector2(0.785f, 0.088f),
            LB = new Vector2(0.220f, 0.165f),
            RB = new Vector2(0.780f, 0.165f),
            LStick = new Vector2(0.370f, 0.635f),
            RStick = new Vector2(0.630f, 0.635f),
            Dpad = new Vector2(0.225f, 0.425f),
            Select = new Vector2(0.500f, 0.365f),
            Start = new Vector2(0.648f, 0.305f),
            Crest = new Vector2(0.500f, 0.625f),
            Y = new Vector2(0.775f, 0.320f),
            X = new Vector2(0.708f, 0.425f),
            B = new Vector2(0.842f, 0.425f),
            A = new Vector2(0.775f, 0.530f),
            TriggerW = 62f,
            TriggerH = 29f,
            BumperW = 98f,
            BumperH = 28f,
            LStickSize = 44f,
            RStickSize = 38f,
            DpadSize = 52f,
            FaceBtnSize = 27.5f,
            PillW = 24f,
            PillH = 16f,
            CrestSize = 21f,
            HasTouchpad = true,
            HasScreen = false,
            ScreenUvRect = new Rect(0f, 0f, 0f, 0f)
        };

        private static readonly DiagramAnchors AnchorsSteamDeck = new DiagramAnchors
        {
            LT = new Vector2(0.140f, 0.145f),
            RT = new Vector2(0.860f, 0.145f),
            LB = new Vector2(0.155f, 0.212f),
            RB = new Vector2(0.845f, 0.212f),
            LStick = new Vector2(0.244f, 0.395f),
            RStick = new Vector2(0.756f, 0.395f),
            Dpad = new Vector2(0.112f, 0.395f),
            Select = new Vector2(0.268f, 0.272f),
            Start = new Vector2(0.732f, 0.272f),
            Crest = new Vector2(0.500f, 0.507f),
            Y = new Vector2(0.888f, 0.308f),
            X = new Vector2(0.836f, 0.395f),
            B = new Vector2(0.940f, 0.395f),
            A = new Vector2(0.888f, 0.482f),
            TriggerW = 58f,
            TriggerH = 24f,
            BumperW = 86f,
            BumperH = 24f,
            LStickSize = 37f,
            RStickSize = 33f,
            DpadSize = 43f,
            FaceBtnSize = 22.5f,
            PillW = 24f,
            PillH = 14f,
            CrestSize = 24f,
            HasTouchpad = false,
            HasScreen = true,
            ScreenUvRect = new Rect(152f / TexW, 91f / TexH, 176f / TexW, 110f / TexH)
        };

        private static DiagramAnchors GetAnchors(InputPromptProfile profile)
        {
            switch (profile)
            {
                case InputPromptProfile.PlayStation: return AnchorsPlayStation;
                case InputPromptProfile.SteamDeck: return AnchorsSteamDeck;
                default: return AnchorsXbox;
            }
        }

        public static Texture2D GetShellTextureFor(InputPromptProfile profile)
        {
            switch (profile)
            {
                case InputPromptProfile.PlayStation: return GetPsShellTexture();
                case InputPromptProfile.SteamDeck: return GetSteamDeckShellTexture();
                default: return GetGamepadShellTexture();
            }
        }

        public static Texture2D GetPsShellTexture()
        {
            if (_psShellTex != null) return _psShellTex;

            _psShellTex = CreateSdfTex(TexW, TexH);
            Color[] pixels = new Color[TexW * TexH];

            Color rimCol = GameCatalog.Hex("#c81d4a");
            Color rimHi = new Color(1f, 0.52f, 0.66f, 0.52f);
            Color rimGlow = new Color(0.88f, 0.14f, 0.34f, 0.34f);
            Color shellTop = GameCatalog.Hex("#36294c");
            Color shellMid = GameCatalog.Hex("#221933");
            Color shellBot = GameCatalog.Hex("#130c20");
            Color chinFill = GameCatalog.Hex("#120b1d");
            Color recess = GameCatalog.Hex("#090610");
            Color wellRim = new Color(0.42f, 0.30f, 0.58f, 0.85f);

            DiagramAnchors a = AnchorsPlayStation;
            Vector2 lsC = new Vector2(a.LStick.x * TexW, a.LStick.y * TexH);
            Vector2 rsC = new Vector2(a.RStick.x * TexW, a.RStick.y * TexH);
            Vector2 dpC = new Vector2(a.Dpad.x * TexW, a.Dpad.y * TexH);
            Vector2 tpC = new Vector2(a.Select.x * TexW, a.Select.y * TexH);
            Vector2 crC = new Vector2((1f - a.Start.x) * TexW, a.Start.y * TexH);
            Vector2 stC = new Vector2(a.Start.x * TexW, a.Start.y * TexH);
            Vector2 yC = new Vector2(a.Y.x * TexW, a.Y.y * TexH);
            Vector2 xC = new Vector2(a.X.x * TexW, a.X.y * TexH);
            Vector2 bC = new Vector2(a.B.x * TexW, a.B.y * TexH);
            Vector2 aC = new Vector2(a.A.x * TexW, a.A.y * TexH);
            Vector2 crestC = new Vector2(a.Crest.x * TexW, a.Crest.y * TexH);

            for (int py = 0; py < TexH; py++)
            {
                float gy = (TexH - 1) - py;
                for (int px = 0; px < TexW; px++)
                {
                    Vector2 p = new Vector2(px, gy);
                    Color col = new Color(0f, 0f, 0f, 0f);

                    float dBody = SdPsShell(p);
                    if (dBody < 10f)
                    {
                        if (dBody > 0f)
                        {
                            float glowA = Mathf.Clamp01(1f - dBody / 10f);
                            col = AlphaBlend(col, new Color(rimGlow.r, rimGlow.g, rimGlow.b, rimGlow.a * glowA * glowA));
                        }

                        float gradT = Mathf.Clamp01((gy - 42f) / 215f);
                        Color bodyFill = gradT < 0.5f
                            ? Color.Lerp(shellTop, shellMid, gradT * 2f)
                            : Color.Lerp(shellMid, shellBot, (gradT - 0.5f) * 2f);

                        // Bi-ton DualSense : plastron central inferieur plus sombre autour des sticks symetriques
                        float dChin = SdRoundedBox(p - new Vector2(TexW * 0.5f, 186f), new Vector2(96f, 40f), 28f);
                        float chinMask = Mathf.Clamp01(0.5f - dChin * 0.35f);
                        bodyFill = Color.Lerp(bodyFill, chinFill, chinMask * 0.68f);

                        // Reflet superieur courbe
                        float topSpec = Mathf.Clamp01(1f - Mathf.Abs(gy - 64f) / 22f)
                                      * Mathf.Clamp01(1f - Mathf.Abs(px - TexW * 0.5f) / 180f);
                        bodyFill = Color.Lerp(bodyFill, new Color(0.46f, 0.34f, 0.64f, 1f), topSpec * 0.38f);

                        // Ligne de decoupe DualSense le long des poignees
                        float gripSeam = Mathf.Clamp01(1f - Mathf.Abs(dBody + 10.5f) / 2.0f);
                        bodyFill = Color.Lerp(bodyFill, new Color(0.52f, 0.20f, 0.38f, 1f), gripSeam * 0.28f);

                        BlendSdf(ref col, dBody, bodyFill, rimCol, 2.4f);

                        // Filet speculaire superieur interne
                        if (dBody < -1.2f && dBody > -4.2f && gy < TexH * 0.54f)
                        {
                            float hiA = Mathf.Clamp01(1f - Mathf.Abs(dBody + 2.6f) / 1.4f) * Mathf.Clamp01(1f - (gy - 42f) / 108f);
                            col = AlphaBlend(col, new Color(rimHi.r, rimHi.g, rimHi.b, rimHi.a * hiA));
                        }
                    }

                    if (dBody < -1.8f)
                    {
                        // Puits du pave tactile central rectangulaire (haut-centre)
                        float dTpWell = SdRoundedBox(p - tpC, new Vector2(51f, 25f), 7f);
                        BlendSdf(ref col, dTpWell, recess, new Color(0.58f, 0.24f, 0.44f, 0.82f), 1.5f);

                        // Puits discret Create (gauche) & Options (droite)
                        float dCrWell = SdRoundedBox(p - crC, new Vector2(9.5f, 6.2f), 4.5f);
                        BlendSdf(ref col, dCrWell, recess, new Color(0.40f, 0.30f, 0.52f, 0.58f), 1.0f);
                        float dStWell = SdRoundedBox(p - stC, new Vector2(12.5f, 7.5f), 5.5f);
                        BlendSdf(ref col, dStWell, recess, new Color(0.48f, 0.36f, 0.60f, 0.72f), 1.1f);

                        // Socle du rubis gothique central entre les 2 sticks symetriques
                        float dCrestWell = Vector2.Distance(p, crestC) - 12.0f;
                        BlendSdf(ref col, dCrestWell, recess, new Color(0.62f, 0.16f, 0.30f, 0.85f), 1.4f);

                        // Puits D-Pad (haut-gauche)
                        float dDpWell = Vector2.Distance(p, dpC) - 27.0f;
                        BlendSdf(ref col, dDpWell, recess, new Color(0.32f, 0.24f, 0.44f, 0.85f), 1.4f);

                        // Puits sticks symetriques (bas-centre)
                        float dLsWell = Vector2.Distance(p, lsC) - 27.5f;
                        BlendSdf(ref col, dLsWell, recess, wellRim, 1.6f);
                        float dLsRing = Mathf.Abs(Vector2.Distance(p, lsC) - 22.5f) - 0.7f;
                        BlendSdf(ref col, dLsRing, new Color(0.30f, 0.22f, 0.44f, 0.55f), Color.clear, 0f);

                        float dRsWell = Vector2.Distance(p, rsC) - 24.5f;
                        BlendSdf(ref col, dRsWell, recess, new Color(0.32f, 0.24f, 0.46f, 0.78f), 1.4f);

                        // Puits boutons facade (haut-droite)
                        BlendSdf(ref col, Vector2.Distance(p, yC) - 15.2f, recess, wellRim, 1.2f);
                        BlendSdf(ref col, Vector2.Distance(p, xC) - 15.2f, recess, wellRim, 1.2f);
                        BlendSdf(ref col, Vector2.Distance(p, bC) - 15.2f, recess, wellRim, 1.2f);
                        BlendSdf(ref col, Vector2.Distance(p, aC) - 15.2f, recess, wellRim, 1.2f);
                    }

                    pixels[py * TexW + px] = col;
                }
            }

            _psShellTex.SetPixels(pixels);
            _psShellTex.Apply(false, false);
            return _psShellTex;
        }

        public static Texture2D GetSteamDeckShellTexture()
        {
            if (_steamDeckShellTex != null) return _steamDeckShellTex;

            _steamDeckShellTex = CreateSdfTex(TexW, TexH);
            Color[] pixels = new Color[TexW * TexH];

            Color rimCol = GameCatalog.Hex("#c81d4a");
            Color rimHi = new Color(1f, 0.48f, 0.62f, 0.48f);
            Color rimGlow = new Color(0.88f, 0.14f, 0.34f, 0.32f);
            Color shellTop = GameCatalog.Hex("#2c243a");
            Color shellMid = GameCatalog.Hex("#1b1526");
            Color shellBot = GameCatalog.Hex("#100b18");
            Color recess = GameCatalog.Hex("#08050e");
            Color wellRim = new Color(0.40f, 0.32f, 0.52f, 0.84f);
            Color bezelCol = GameCatalog.Hex("#0c0814");
            Color bezelRim = new Color(0.68f, 0.20f, 0.36f, 0.85f);
            Color screenTop = GameCatalog.Hex("#1b1026");
            Color screenBot = GameCatalog.Hex("#0b0612");

            DiagramAnchors a = AnchorsSteamDeck;
            Vector2 lsC = new Vector2(a.LStick.x * TexW, a.LStick.y * TexH);
            Vector2 rsC = new Vector2(a.RStick.x * TexW, a.RStick.y * TexH);
            Vector2 dpC = new Vector2(a.Dpad.x * TexW, a.Dpad.y * TexH);
            Vector2 selC = new Vector2(a.Select.x * TexW, a.Select.y * TexH);
            Vector2 stC = new Vector2(a.Start.x * TexW, a.Start.y * TexH);
            Vector2 yC = new Vector2(a.Y.x * TexW, a.Y.y * TexH);
            Vector2 xC = new Vector2(a.X.x * TexW, a.X.y * TexH);
            Vector2 bC = new Vector2(a.B.x * TexW, a.B.y * TexH);
            Vector2 aC = new Vector2(a.A.x * TexW, a.A.y * TexH);
            Vector2 screenC = new Vector2(TexW * 0.5f, 146f);
            Vector2 lPadC = new Vector2(0.182f * TexW, 0.638f * TexH);
            Vector2 rPadC = new Vector2(0.818f * TexW, 0.638f * TexH);

            for (int py = 0; py < TexH; py++)
            {
                float gy = (TexH - 1) - py;
                for (int px = 0; px < TexW; px++)
                {
                    Vector2 p = new Vector2(px, gy);
                    Color col = new Color(0f, 0f, 0f, 0f);

                    float dBody = SdSteamDeckShell(p);
                    if (dBody < 10f)
                    {
                        if (dBody > 0f)
                        {
                            float glowA = Mathf.Clamp01(1f - dBody / 10f);
                            col = AlphaBlend(col, new Color(rimGlow.r, rimGlow.g, rimGlow.b, rimGlow.a * glowA * glowA));
                        }

                        float gradT = Mathf.Clamp01((gy - 58f) / 184f);
                        Color bodyFill = gradT < 0.5f
                            ? Color.Lerp(shellTop, shellMid, gradT * 2f)
                            : Color.Lerp(shellMid, shellBot, (gradT - 0.5f) * 2f);

                        // Reflet superieur console portable
                        float topSpec = Mathf.Clamp01(1f - Mathf.Abs(gy - 70f) / 18f)
                                      * Mathf.Clamp01(1f - Mathf.Abs(px - TexW * 0.5f) / 205f);
                        bodyFill = Color.Lerp(bodyFill, new Color(0.40f, 0.32f, 0.54f, 1f), topSpec * 0.35f);

                        // Ligne ergonomique sur les poignees laterales
                        float gripSeam = Mathf.Clamp01(1f - Mathf.Abs(dBody + 9.5f) / 2.0f)
                                       * Mathf.Clamp01((Mathf.Abs(px - TexW * 0.5f) - 125f) / 40f);
                        bodyFill = Color.Lerp(bodyFill, new Color(0.50f, 0.18f, 0.34f, 1f), gripSeam * 0.30f);

                        BlendSdf(ref col, dBody, bodyFill, rimCol, 2.3f);

                        if (dBody < -1.2f && dBody > -4.0f && gy < 120f)
                        {
                            float hiA = Mathf.Clamp01(1f - Mathf.Abs(dBody + 2.5f) / 1.4f) * Mathf.Clamp01(1f - (gy - 58f) / 68f);
                            col = AlphaBlend(col, new Color(rimHi.r, rimHi.g, rimHi.b, rimHi.a * hiA));
                        }
                    }

                    if (dBody < -1.8f)
                    {
                        // Cadre ecran central gothique + dalle 16:10 + lueur cramoisie subtile
                        float dBezel = SdRoundedBox(p - screenC, new Vector2(96f, 63f), 7f);
                        BlendSdf(ref col, dBezel, bezelCol, bezelRim, 1.6f);

                        float dScreen = SdRoundedBox(p - screenC, new Vector2(88f, 55f), 4f);
                        if (dScreen < 1.5f)
                        {
                            float sGrad = Mathf.Clamp01((gy - 91f) / 110f);
                            Color sCol = Color.Lerp(screenTop, screenBot, sGrad);
                            // Lueur cramoisie interne douce au centre de l'ecran
                            float cDist = Vector2.Distance(p, screenC) / 86f;
                            float cGlow = Mathf.Clamp01(1f - cDist);
                            sCol = Color.Lerp(sCol, new Color(0.42f, 0.08f, 0.20f, 1f), cGlow * cGlow * 0.55f);
                            // Reflet diagonal discret sur le verre
                            float diag = Mathf.Clamp01(1f - Mathf.Abs((px - screenC.x) * 0.55f + (gy - screenC.y) + 26f) / 22f);
                            sCol = Color.Lerp(sCol, new Color(0.52f, 0.38f, 0.64f, 1f), diag * 0.12f);
                            BlendSdf(ref col, dScreen, sCol, new Color(0.76f, 0.18f, 0.36f, 0.52f), 1.0f);
                        }

                        // Grilles haut-parleurs discretes sous l'ecran
                        for (int sIdx = -1; sIdx <= 1; sIdx += 2)
                        {
                            Vector2 spkC = new Vector2(TexW * 0.5f + sIdx * 62f, 217f);
                            float dSpk = SdRoundedBox(p - spkC, new Vector2(18f, 2.2f), 2f);
                            BlendSdf(ref col, dSpk, recess, new Color(0.35f, 0.25f, 0.45f, 0.45f), 0.7f);
                        }

                        // Pave tactiles carres caracteristiques du Steam Deck (decoratifs)
                        float dLPad = SdRoundedBox(p - lPadC, new Vector2(18f, 18f), 4f);
                        BlendSdf(ref col, dLPad, new Color(0.08f, 0.06f, 0.12f, 0.92f), new Color(0.36f, 0.26f, 0.48f, 0.68f), 1.1f);
                        float dRPad = SdRoundedBox(p - rPadC, new Vector2(18f, 18f), 4f);
                        BlendSdf(ref col, dRPad, new Color(0.08f, 0.06f, 0.12f, 0.92f), new Color(0.36f, 0.26f, 0.48f, 0.68f), 1.1f);

                        // Puits D-Pad (gauche)
                        float dDpWell = Vector2.Distance(p, dpC) - 22.5f;
                        BlendSdf(ref col, dDpWell, recess, new Color(0.30f, 0.22f, 0.40f, 0.84f), 1.3f);

                        // Puits sticks symetriques hauts pres des bords de l'ecran
                        float dLsWell = Vector2.Distance(p, lsC) - 20.5f;
                        BlendSdf(ref col, dLsWell, recess, wellRim, 1.5f);
                        float dRsWell = Vector2.Distance(p, rsC) - 19.5f;
                        BlendSdf(ref col, dRsWell, recess, new Color(0.32f, 0.24f, 0.44f, 0.78f), 1.3f);

                        // Puits View (haut-gauche ecran) & Menu (haut-droite ecran)
                        float dSelWell = SdRoundedBox(p - selC, new Vector2(12.5f, 7.2f), 5f);
                        BlendSdf(ref col, dSelWell, recess, new Color(0.46f, 0.36f, 0.58f, 0.72f), 1.0f);
                        float dStWell = SdRoundedBox(p - stC, new Vector2(12.5f, 7.2f), 5f);
                        BlendSdf(ref col, dStWell, recess, new Color(0.46f, 0.36f, 0.58f, 0.72f), 1.0f);

                        // Puits boutons ABXY (droite)
                        BlendSdf(ref col, Vector2.Distance(p, yC) - 12.4f, recess, wellRim, 1.1f);
                        BlendSdf(ref col, Vector2.Distance(p, xC) - 12.4f, recess, wellRim, 1.1f);
                        BlendSdf(ref col, Vector2.Distance(p, bC) - 12.4f, recess, wellRim, 1.1f);
                        BlendSdf(ref col, Vector2.Distance(p, aC) - 12.4f, recess, wellRim, 1.1f);
                    }

                    pixels[py * TexW + px] = col;
                }
            }

            _steamDeckShellTex.SetPixels(pixels);
            _steamDeckShellTex.Apply(false, false);
            return _steamDeckShellTex;
        }

        /// <summary>
        /// Pave tactile vectoriel SDF pour DualSense avec barre LED lumineuse superieure
        /// et texture micro-points subtile. Teinte neutre blanche/grise pour coloration via GUI.color.
        /// </summary>
        public static Texture2D GetPsTouchpadTexture()
        {
            if (_psTouchpadTex != null) return _psTouchpadTex;
            const int w = 128;
            const int h = 64;
            _psTouchpadTex = CreateSdfTex(w, h);
            Color[] px = new Color[w * h];
            Vector2 c = new Vector2((w - 1) * 0.5f, (h - 1) * 0.5f);

            for (int y = 0; y < h; y++)
            {
                float gy = (h - 1) - y;
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x, gy);
                    Color col = Color.clear;

                    float dPad = SdRoundedBox(p - c, new Vector2(56f, 25f), 7.5f);
                    float grad = Mathf.Clamp01((gy - 7f) / 50f);
                    Color fill = Color.Lerp(new Color(0.86f, 0.84f, 0.94f, 1f), new Color(0.56f, 0.52f, 0.68f, 1f), grad);

                    // Micro-points tactiles discrets au centre
                    if (dPad < -5f && gy > 18f && gy < 48f && x > 18 && x < w - 18)
                    {
                        float gx = Mathf.Abs(Mathf.Repeat(x, 8f) - 4f);
                        float gyy = Mathf.Abs(Mathf.Repeat(gy, 8f) - 4f);
                        if (gx * gx + gyy * gyy < 1.3f)
                        {
                            fill = Color.Lerp(fill, Color.white, 0.20f);
                        }
                    }

                    BlendSdf(ref col, dPad, fill, Color.white, 1.8f);

                    // Barre LED lumineuse DualSense sur le bord superieur
                    float dLed = SdRoundedBox(p - new Vector2(c.x, 12.5f), new Vector2(40f, 2.3f), 2.2f);
                    if (dPad < -1.5f)
                    {
                        BlendSdf(ref col, dLed, Color.white, Color.clear, 0f);
                    }

                    px[y * w + x] = col;
                }
            }

            _psTouchpadTex.SetPixels(px);
            _psTouchpadTex.Apply(false, false);
            return _psTouchpadTex;
        }

        /// <summary>
        /// Icone View (deux fenetres superposees) en SDF pur pour Xbox et Steam Deck.
        /// </summary>
        public static Texture2D GetViewIconTexture()
        {
            if (_viewIconTex != null) return _viewIconTex;
            const int s = 40;
            _viewIconTex = CreateSdfTex(s, s);
            Color[] px = new Color[s * s];

            Vector2 backC = new Vector2(16.5f, 15.5f);
            Vector2 frontC = new Vector2(23.5f, 23.5f);
            Vector2 boxHalf = new Vector2(7.5f, 6.2f);

            for (int y = 0; y < s; y++)
            {
                float gy = (s - 1) - y;
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x, gy);
                    float dFrontFill = SdRoundedBox(p - frontC, boxHalf, 1.8f);
                    float dFrontStroke = Mathf.Abs(dFrontFill) - 1.55f;
                    float dBackStroke = Mathf.Abs(SdRoundedBox(p - backC, boxHalf, 1.8f)) - 1.55f;

                    // Masquer le coin arriere qui passe derriere la fenetre avant
                    float backA = dFrontFill < 1.2f ? 0f : Mathf.Clamp01(0.6f - dBackStroke);
                    float frontA = Mathf.Clamp01(0.6f - dFrontStroke);
                    float a = Mathf.Max(backA, frontA);
                    px[y * s + x] = new Color(1f, 1f, 1f, a);
                }
            }

            _viewIconTex.SetPixels(px);
            _viewIconTex.Apply(false, false);
            return _viewIconTex;
        }

        private static float SdPsShell(Vector2 p)
        {
            float cx = TexW * 0.5f;
            Vector2 sp = new Vector2(Mathf.Abs(p.x - cx), p.y);

            // Pont central + epaules arrondies + pods sticks symetriques + poignees affinees DualSense
            float dBridge = SdRoundedBox(sp - new Vector2(0f, 118f), new Vector2(124f, 62f), 26f);
            float dShoulder = Vector2.Distance(sp, new Vector2(126f, 122f)) - 62f;
            float dStickPod = Vector2.Distance(sp, new Vector2(66f, 180f)) - 38f;
            float dGripUpper = SdCapsule(sp, new Vector2(138f, 134f), new Vector2(166f, 204f), 34f);
            float dGripTip = SdCapsule(sp, new Vector2(162f, 198f), new Vector2(174f, 240f), 24f);

            float d = SmoothMin(dBridge, dShoulder, 20f);
            d = SmoothMin(d, dStickPod, 16f);
            d = SmoothMin(d, dGripUpper, 16f);
            d = SmoothMin(d, dGripTip, 14f);

            // Decoupe inferieure douce entre les deux poignees
            float dCut = Vector2.Distance(sp, new Vector2(0f, 272f)) - 70f;
            d = Mathf.Max(d, -dCut);
            return d;
        }

        private static float SdSteamDeckShell(Vector2 p)
        {
            float cx = TexW * 0.5f;
            Vector2 sp = new Vector2(Mathf.Abs(p.x - cx), p.y);

            // Corps horizontal large abritant l'ecran 16:10 + poignees laterales ergonomiques
            float dBody = SdRoundedBox(sp - new Vector2(0f, 146f), new Vector2(190f, 82f), 20f);
            float dUpperGrip = Vector2.Distance(sp, new Vector2(192f, 128f)) - 42f;
            float dLowerGrip = SdCapsule(sp, new Vector2(192f, 138f), new Vector2(198f, 204f), 38f);

            float d = SmoothMin(dBody, dUpperGrip, 16f);
            d = SmoothMin(d, dLowerGrip, 14f);
            return d;
        }
    }
}
