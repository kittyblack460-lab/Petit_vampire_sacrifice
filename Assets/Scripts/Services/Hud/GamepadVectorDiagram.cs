using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Genere un schema de manette style SVG (SDF anti-aliase 440x256) et dessine
    /// les touches/actions directement reliees aux boutons avec surbrillance temps reel.
    /// </summary>
    public static class GamepadVectorDiagram
    {
        private const int TexW = 440;
        private const int TexH = 256;

        private static Texture2D _padTex;
        private static Texture2D _circleTex;
        private static GUIStyle _glyphStyle;
        private static GUIStyle _calloutTitleStyle;
        private static GUIStyle _calloutSubStyle;
        private static GUIStyle _btnTagStyle;

        // Ancres normalisees (u: 0..1 gauche->droite, v: 0..1 haut->bas en coordonnees GUI)
        private static readonly Vector2 AnchorLB = new Vector2(0.22f, 0.16f);
        private static readonly Vector2 AnchorRB = new Vector2(0.78f, 0.16f);
        private static readonly Vector2 AnchorLStick = new Vector2(0.245f, 0.435f);
        private static readonly Vector2 AnchorDpad = new Vector2(0.355f, 0.645f);
        private static readonly Vector2 AnchorSelect = new Vector2(0.425f, 0.435f);
        private static readonly Vector2 AnchorStart = new Vector2(0.575f, 0.435f);
        private static readonly Vector2 AnchorY = new Vector2(0.755f, 0.325f);
        private static readonly Vector2 AnchorX = new Vector2(0.685f, 0.435f);
        private static readonly Vector2 AnchorB = new Vector2(0.825f, 0.435f);
        private static readonly Vector2 AnchorA = new Vector2(0.755f, 0.545f);

        private static Texture2D GetCircleTex()
        {
            if (_circleTex != null) return _circleTex;
            const int s = 32;
            _circleTex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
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

        public static Texture2D GetGamepadVectorTexture()
        {
            if (_padTex != null) return _padTex;

            _padTex = new Texture2D(TexW, TexH, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[TexW * TexH];

            Color rimCol = GameCatalog.Hex("#b81d44");
            Color rimGlow = new Color(0.85f, 0.14f, 0.32f, 0.30f);
            Color shellTop = GameCatalog.Hex("#2b213b");
            Color shellBot = GameCatalog.Hex("#140e1f");
            Color recess = GameCatalog.Hex("#0d0914");
            Color bumperFill = GameCatalog.Hex("#362a4a");
            Color triggerFill = GameCatalog.Hex("#221932");
            Color stickCap = GameCatalog.Hex("#3e3156");
            Color stickRim = GameCatalog.Hex("#181124");
            Color dpadCol = GameCatalog.Hex("#392d50");
            Color pillCol = GameCatalog.Hex("#3a2e52");
            Color rubyCol = GameCatalog.Hex("#e11d48");

            Color colA = GameCatalog.Hex("#22c55e");
            Color colB = GameCatalog.Hex("#ef4444");
            Color colX = GameCatalog.Hex("#3b82f6");
            Color colY = GameCatalog.Hex("#eab308");

            // Geometrie en coordonnees GUI (y=0 en haut, y=TexH en bas)
            Vector2 lbC = new Vector2(AnchorLB.x * TexW, AnchorLB.y * TexH);
            Vector2 rbC = new Vector2(AnchorRB.x * TexW, AnchorRB.y * TexH);
            Vector2 lsC = new Vector2(AnchorLStick.x * TexW, AnchorLStick.y * TexH);
            Vector2 dpC = new Vector2(AnchorDpad.x * TexW, AnchorDpad.y * TexH);
            Vector2 rsC = new Vector2(0.645f * TexW, 0.645f * TexH);
            Vector2 selC = new Vector2(AnchorSelect.x * TexW, AnchorSelect.y * TexH);
            Vector2 stC = new Vector2(AnchorStart.x * TexW, AnchorStart.y * TexH);
            Vector2 yC = new Vector2(AnchorY.x * TexW, AnchorY.y * TexH);
            Vector2 xC = new Vector2(AnchorX.x * TexW, AnchorX.y * TexH);
            Vector2 bC = new Vector2(AnchorB.x * TexW, AnchorB.y * TexH);
            Vector2 aC = new Vector2(AnchorA.x * TexW, AnchorA.y * TexH);
            Vector2 crestC = new Vector2(0.50f * TexW, 0.59f * TexH);

            for (int py = 0; py < TexH; py++)
            {
                // Texture2D y=0 est en bas, GUI y=0 est en haut
                float gy = (TexH - 1) - py;
                for (int px = 0; px < TexW; px++)
                {
                    float gx = px;
                    Vector2 p = new Vector2(gx, gy);
                    Color col = new Color(0f, 0f, 0f, 0f);

                    // 1. Gachettes LT / RT (arriere-plan haut)
                    float dLT = SdRoundedBox(p - new Vector2(lbC.x, lbC.y - 16f), new Vector2(28f, 12f), 7f);
                    float dRT = SdRoundedBox(p - new Vector2(rbC.x, rbC.y - 16f), new Vector2(28f, 12f), 7f);
                    float dTrig = Mathf.Min(dLT, dRT);
                    BlendSdf(ref col, dTrig, triggerFill, rimCol, 1.5f);

                    // 2. Bumpers LB / RB
                    float dLB = SdRoundedBox(p - new Vector2(lbC.x, lbC.y + 3f), new Vector2(44f, 12f), 8f);
                    float dRB = SdRoundedBox(p - new Vector2(rbC.x, rbC.y + 3f), new Vector2(44f, 12f), 8f);
                    float dBump = Mathf.Min(dLB, dRB);
                    BlendSdf(ref col, dBump, bumperFill, rimCol, 1.8f);

                    // 3. Coque principale ergonomique (union lissee des domes + poignees + pont central)
                    float dBody = SdGamepadShell(p);
                    if (dBody < 8f)
                    {
                        // Halo subtil exterieur
                        if (dBody > 0f)
                        {
                            float glowA = Mathf.Clamp01(1f - dBody / 8f);
                            col = AlphaBlend(col, new Color(rimGlow.r, rimGlow.g, rimGlow.b, rimGlow.a * glowA * glowA));
                        }
                        float gradT = Mathf.Clamp01((gy - 40f) / 185f);
                        Color bodyFill = Color.Lerp(shellTop, shellBot, gradT);
                        // Reflet haut discret
                        float topSpec = Mathf.Clamp01(1f - Mathf.Abs(gy - 58f) / 20f) * Mathf.Clamp01(1f - Mathf.Abs(gx - TexW * 0.5f) / 150f);
                        bodyFill = Color.Lerp(bodyFill, new Color(0.32f, 0.24f, 0.44f, 1f), topSpec * 0.35f);
                        BlendSdf(ref col, dBody, bodyFill, rimCol, 2.2f);
                    }

                    // 4. Elements de facade a l'interieur de la coque
                    if (dBody < -1.5f)
                    {
                        // Embleme rubis central gothique
                        float dCrest = Vector2.Distance(p, crestC) - 9.5f;
                        BlendSdf(ref col, dCrest, recess, new Color(0.55f, 0.14f, 0.26f, 0.9f), 1.4f);
                        float dRuby = Vector2.Distance(p, crestC) - 5.2f;
                        BlendSdf(ref col, dRuby, rubyCol, new Color(1f, 0.55f, 0.68f, 0.9f), 1.0f);

                        // Stick gauche
                        DrawStickSdf(ref col, p, lsC, 25f, 18f, recess, stickRim, stickCap);
                        // Stick droit (decoratif)
                        DrawStickSdf(ref col, p, rsC, 20f, 14f, recess, stickRim, new Color(0.18f, 0.14f, 0.25f, 1f));

                        // Croix directionnelle (D-Pad)
                        float dPadWell = Vector2.Distance(p, dpC) - 24f;
                        BlendSdf(ref col, dPadWell, recess, new Color(0.24f, 0.18f, 0.32f, 0.8f), 1.2f);
                        float dCrossH = SdRoundedBox(p - dpC, new Vector2(18f, 6.2f), 2.5f);
                        float dCrossV = SdRoundedBox(p - dpC, new Vector2(6.2f, 18f), 2.5f);
                        float dCross = Mathf.Min(dCrossH, dCrossV);
                        BlendSdf(ref col, dCross, dpadCol, new Color(0.60f, 0.48f, 0.72f, 0.7f), 1.2f);
                        float dCenter = Vector2.Distance(p, dpC) - 4.2f;
                        BlendSdf(ref col, dCenter, stickRim, stickRim, 0f);

                        // Boutons Select & Start (pilules)
                        float dSel = SdRoundedBox(p - selC, new Vector2(15f, 7.5f), 6.5f);
                        BlendSdf(ref col, dSel, pillCol, new Color(0.85f, 0.70f, 0.42f, 0.85f), 1.4f);
                        float dSt = SdRoundedBox(p - stC, new Vector2(15f, 7.5f), 6.5f);
                        BlendSdf(ref col, dSt, pillCol, new Color(0.85f, 0.70f, 0.42f, 0.85f), 1.4f);

                        // Boutons facade A, B, X, Y (puits + pastille coloree)
                        DrawFaceBtnSdf(ref col, p, yC, colY, recess);
                        DrawFaceBtnSdf(ref col, p, xC, colX, recess);
                        DrawFaceBtnSdf(ref col, p, bC, colB, recess);
                        DrawFaceBtnSdf(ref col, p, aC, colA, recess);
                    }

                    pixels[py * TexW + px] = col;
                }
            }

            _padTex.SetPixels(pixels);
            _padTex.Apply(false, false);
            return _padTex;
        }

        private static float SdGamepadShell(Vector2 p)
        {
            float cx = TexW * 0.5f;
            Vector2 sp = new Vector2(Mathf.Abs(p.x - cx), p.y); // symetrique gauche/droite

            // Pont central superieur
            float dBridge = SdRoundedBox(sp - new Vector2(0f, 108f), new Vector2(115f, 52f), 26f);
            // Dome epaule (stick/boutons)
            float dShoulder = Vector2.Distance(sp, new Vector2(110f, 114f)) - 58f;
            // Poignee inclinee (capsule douce vers le bas-exterieur)
            float dGrip = SdCapsule(sp, new Vector2(124f, 132f), new Vector2(156f, 206f), 34f);

            float d = SmoothMin(dBridge, dShoulder, 20f);
            d = SmoothMin(d, dGrip, 18f);

            // Legere echancrure centrale en bas
            float dCut = Vector2.Distance(sp, new Vector2(0f, 224f)) - 66f;
            d = Mathf.Max(d, -dCut);
            return d;
        }

        private static void DrawStickSdf(ref Color col, Vector2 p, Vector2 center, float wellR, float capR, Color wellCol, Color rimCol, Color capCol)
        {
            float dWell = Vector2.Distance(p, center) - wellR;
            BlendSdf(ref col, dWell, wellCol, new Color(0.32f, 0.24f, 0.44f, 0.85f), 1.4f);
            float dCap = Vector2.Distance(p, center) - capR;
            Color shade = Color.Lerp(capCol, rimCol, Mathf.Clamp01((p.y - center.y + capR) / (capR * 2.2f)) * 0.45f);
            BlendSdf(ref col, dCap, shade, new Color(0.75f, 0.65f, 0.85f, 0.65f), 1.3f);
            float dInner = Vector2.Distance(p, center) - (capR - 4.5f);
            BlendSdf(ref col, dInner, Color.Lerp(capCol, wellCol, 0.35f), new Color(0.55f, 0.45f, 0.68f, 0.45f), 1.0f);
        }

        private static void DrawFaceBtnSdf(ref Color col, Vector2 p, Vector2 center, Color accent, Color recess)
        {
            float dWell = Vector2.Distance(p, center) - 14.2f;
            BlendSdf(ref col, dWell, recess, new Color(0.28f, 0.20f, 0.38f, 0.7f), 1.0f);
            float dBtn = Vector2.Distance(p, center) - 11.8f;
            Color fill = Color.Lerp(accent * 0.48f, accent * 0.82f, Mathf.Clamp01(1f - (p.y - (center.y - 12f)) / 24f));
            fill.a = 1f;
            BlendSdf(ref col, dBtn, fill, Color.Lerp(accent, Color.white, 0.35f), 1.5f);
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

        private static void EnsureStyles(GUIStyle boldRef, GUIStyle smallRef)
        {
            if (_glyphStyle != null) return;

            _glyphStyle = new GUIStyle(boldRef)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false
            };
            _glyphStyle.normal.textColor = Color.white;

            _calloutTitleStyle = new GUIStyle(boldRef)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false
            };

            _calloutSubStyle = new GUIStyle(smallRef)
            {
                fontSize = 10,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false
            };

            _btnTagStyle = new GUIStyle(boldRef)
            {
                fontSize = 10,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false
            };
        }

        public static void DrawControlsDiagram(
            Rect area,
            Texture2D whiteTex,
            GUIStyle cardStyle,
            GUIStyle boldStyle,
            GUIStyle smallStyle,
            bool dashUnlocked,
            double dashCost,
            bool pulseUnlocked,
            double pulseCost)
        {
            EnsureStyles(boldStyle, smallStyle);
            Texture2D padTex = GetGamepadVectorTexture();
            Texture2D dotTex = GetCircleTex();

            // 1. Place le schema de la manette au centre de la zone
            float padW = Mathf.Min(316f, area.width * 0.46f);
            float padH = padW * ((float)TexH / TexW);
            float padX = area.x + (area.width - padW) * 0.5f;
            float padY = area.y + (area.height - padH) * 0.5f + 16f;
            Rect padR = new Rect(padX, padY, padW, padH);

            Color prev = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(padR, padTex, ScaleMode.StretchToFill);

            // Positions absolues des ancres sur le schema
            Vector2 pLB = ToRectPt(padR, AnchorLB);
            Vector2 pRB = ToRectPt(padR, AnchorRB);
            Vector2 pLS = ToRectPt(padR, AnchorLStick);
            Vector2 pDP = ToRectPt(padR, AnchorDpad);
            Vector2 pSel = ToRectPt(padR, AnchorSelect);
            Vector2 pSt = ToRectPt(padR, AnchorStart);
            Vector2 pY = ToRectPt(padR, AnchorY);
            Vector2 pX = ToRectPt(padR, AnchorX);
            Vector2 pB = ToRectPt(padR, AnchorB);
            Vector2 pA = ToRectPt(padR, AnchorA);

            // Etat temps reel des touches manette (surbrillance interactive)
            bool liveLB = CrimsonGamepad.GetButton(PadButton.LB) || CrimsonGamepad.GetButton(PadButton.LT);
            bool liveRB = CrimsonGamepad.GetButton(PadButton.RB) || CrimsonGamepad.GetButton(PadButton.RT);
            bool liveStick = CrimsonGamepad.MoveVector.sqrMagnitude > 0.08f;
            bool liveDpad = CrimsonGamepad.GetButton(PadButton.DpadUp) || CrimsonGamepad.GetButton(PadButton.DpadDown)
                         || CrimsonGamepad.GetButton(PadButton.DpadLeft) || CrimsonGamepad.GetButton(PadButton.DpadRight);
            bool liveSel = CrimsonGamepad.GetButton(PadButton.Select);
            bool liveSt = CrimsonGamepad.GetButton(PadButton.Start);
            bool liveY = CrimsonGamepad.GetButton(PadButton.Y);
            bool liveX = CrimsonGamepad.GetButton(PadButton.X);
            bool liveB = CrimsonGamepad.GetButton(PadButton.B);
            bool liveA = CrimsonGamepad.GetButton(PadButton.A);

            // 2. Glyphes nets directement SUR les boutons de la manette
            DrawOnPadGlyph(pLB + new Vector2(0f, 1f), "LB", liveLB, Color.white);
            DrawOnPadGlyph(pRB + new Vector2(0f, 1f), "RB", liveRB, Color.white);
            DrawOnPadGlyph(pLS, "L", liveStick, GameCatalog.Hex("#f5e6e8"));
            DrawOnPadGlyph(pY, "Y", liveY, Color.white);
            DrawOnPadGlyph(pX, "X", liveX, Color.white);
            DrawOnPadGlyph(pB, "B", liveB, Color.white);
            DrawOnPadGlyph(pA, "A", liveA, Color.white);

            // Anneaux lumineux live quand on appuie sur un bouton physique
            DrawLivePulse(pLB, liveLB, GameCatalog.Hex("#c084fc"), dotTex, 15f);
            DrawLivePulse(pRB, liveRB, GameCatalog.Hex("#c084fc"), dotTex, 15f);
            DrawLivePulse(pLS, liveStick, GameCatalog.Hex("#f2cc72"), dotTex, 20f);
            DrawLivePulse(pDP, liveDpad, GameCatalog.Hex("#f2cc72"), dotTex, 18f);
            DrawLivePulse(pSel, liveSel, GameCatalog.Hex("#f2cc72"), dotTex, 14f);
            DrawLivePulse(pSt, liveSt, GameCatalog.Hex("#f2cc72"), dotTex, 14f);
            DrawLivePulse(pY, liveY, GameCatalog.Hex("#eab308"), dotTex, 14f);
            DrawLivePulse(pX, liveX, GameCatalog.Hex("#3b82f6"), dotTex, 14f);
            DrawLivePulse(pB, liveB, GameCatalog.Hex("#ef4444"), dotTex, 14f);
            DrawLivePulse(pA, liveA, GameCatalog.Hex("#22c55e"), dotTex, 14f);

            string dashAction = dashUnlocked ? "Dash" : CrimsonLoc.Pick($"Dash ({GameCatalog.FormatNumber(dashCost)} Sang)", $"Dash ({GameCatalog.FormatNumber(dashCost)} Blood)", $"Dash ({GameCatalog.FormatNumber(dashCost)} Sangre)");
            Color dashCol = dashUnlocked ? GameCatalog.Hex("#c084fc") : GameCatalog.Hex("#a78bfa");
            string pulseAction = pulseUnlocked
                ? CrimsonLoc.Pick("Baiser / OK", "Kiss / OK", "Beso / OK")
                : CrimsonLoc.Pick($"Baiser ({GameCatalog.FormatNumber(pulseCost)} Sang)", $"Kiss ({GameCatalog.FormatNumber(pulseCost)} Blood)", $"Beso ({GameCatalog.FormatNumber(pulseCost)} Sangre)");

            // 3. Callouts haut-centre : SELECT (Grimoire) & START (Pause)
            float topW = 148f;
            float topH = 34f;
            float topY = area.y + 4f;
            Rect selBox = new Rect(padR.center.x - topW - 8f, topY, topW, topH);
            Rect stBox = new Rect(padR.center.x + 8f, topY, topW, topH);

            DrawLeaderLine(new Vector2(pSel.x, selBox.yMax), pSel, GameCatalog.Hex("#f2cc72"), liveSel, whiteTex, dotTex);
            DrawLeaderLine(new Vector2(pSt.x, stBox.yMax), pSt, GameCatalog.Hex("#f2cc72"), liveSt, whiteTex, dotTex);
            DrawCalloutCard(selBox, "SEL", CrimsonLoc.Pick("Grimoire", "Grimoire", "Grimorio"), "B / TAB", GameCatalog.Hex("#f2cc72"), liveSel, cardStyle, whiteTex);
            DrawCalloutCard(stBox, "ST", CrimsonLoc.Pick("Pause", "Pause", "Pausa"), CrimsonLoc.Pick("ECHAP / P", "ESC / P", "ESC / P"), GameCatalog.Hex("#f2cc72"), liveSt, cardStyle, whiteTex);

            // 4. Colonne gauche : LB/LT, Stick Gauche, Croix
            float sideW = Mathf.Clamp((padR.x - area.x) - 18f, 138f, 172f);
            float lx = area.x + 4f;
            float cardH = 38f;

            Rect lbBox = new Rect(lx, padR.y - 6f, sideW, cardH);
            Rect lsBox = new Rect(lx, padR.y + padR.height * 0.36f, sideW, cardH);
            Rect dpBox = new Rect(lx, padR.y + padR.height * 0.72f, sideW, cardH);

            DrawElbowLine(new Vector2(lbBox.xMax, lbBox.center.y), pLB, dashCol, liveLB, whiteTex, dotTex);
            DrawElbowLine(new Vector2(lsBox.xMax, lsBox.center.y), pLS, GameCatalog.Hex("#f5e6e8"), liveStick, whiteTex, dotTex);
            DrawElbowLine(new Vector2(dpBox.xMax, dpBox.center.y), pDP, GameCatalog.Hex("#d4b4be"), liveDpad, whiteTex, dotTex);

            DrawCalloutCard(lbBox, "LB", dashAction, CrimsonLoc.Pick("SHIFT / Onglet", "SHIFT / Tab", "SHIFT / Pestana"), dashCol, liveLB, cardStyle, whiteTex);
            DrawCalloutCard(lsBox, "L", CrimsonLoc.Pick("Deplacer", "Move", "Mover"), CrimsonLoc.Pick("ZQSD / Fleches", "WASD / Arrows", "WASD / Flechas"), GameCatalog.Hex("#f5e6e8"), liveStick, cardStyle, whiteTex);
            DrawCalloutCard(dpBox, "+", CrimsonLoc.Pick("Menus / Bouger", "Menus / Move", "Menus / Mover"), CrimsonLoc.Pick("Fleches", "Arrows", "Flechas"), GameCatalog.Hex("#d4b4be"), liveDpad, cardStyle, whiteTex);

            // 5. Colonne droite : RB/RT, Y, X, B, A
            float rx = area.xMax - sideW - 4f;
            float rCardH = 34f;
            float rGap = 8f;
            float rStartY = padR.y - 12f;

            Rect rbBox = new Rect(rx, rStartY, sideW, rCardH);
            Rect yBox = new Rect(rx, rStartY + (rCardH + rGap) * 1f, sideW, rCardH);
            Rect xBox = new Rect(rx, rStartY + (rCardH + rGap) * 2f, sideW, rCardH);
            Rect bBox = new Rect(rx, rStartY + (rCardH + rGap) * 3f, sideW, rCardH);
            Rect aBox = new Rect(rx, rStartY + (rCardH + rGap) * 4f, sideW, rCardH);

            DrawElbowLine(new Vector2(rbBox.x, rbBox.center.y), pRB, dashCol, liveRB, whiteTex, dotTex);
            DrawElbowLine(new Vector2(yBox.x, yBox.center.y), pY, GameCatalog.Hex("#eab308"), liveY, whiteTex, dotTex);
            DrawElbowLine(new Vector2(xBox.x, xBox.center.y), pX, GameCatalog.Hex("#60a5fa"), liveX, whiteTex, dotTex);
            DrawElbowLine(new Vector2(bBox.x, bBox.center.y), pB, GameCatalog.Hex("#f87171"), liveB, whiteTex, dotTex);
            DrawElbowLine(new Vector2(aBox.x, aBox.center.y), pA, GameCatalog.Hex("#4ade80"), liveA, whiteTex, dotTex);

            DrawCalloutCard(rbBox, "RB", dashAction, CrimsonLoc.Pick("Clic D. / Onglet", "R-Click / Tab", "Clic Der. / Pestana"), dashCol, liveRB, cardStyle, whiteTex);
            DrawCalloutCard(yBox, "Y", CrimsonLoc.Pick("Offrir Lune", "Offer Moon", "Ofrecer Luna"), CrimsonLoc.Pick("G (Autel)", "G (Altar)", "G (Altar)"), GameCatalog.Hex("#eab308"), liveY, cardStyle, whiteTex);
            DrawCalloutCard(xBox, "X", CrimsonLoc.Pick("Sacrifier / Boss", "Sacrifice / Boss", "Sacrificar / Jefe"), "F", GameCatalog.Hex("#60a5fa"), liveX, cardStyle, whiteTex);
            DrawCalloutCard(bBox, "B", CrimsonLoc.Pick("Dash / Retour", "Dash / Back", "Dash / Volver"), CrimsonLoc.Pick("SHIFT / ECHAP", "SHIFT / ESC", "SHIFT / ESC"), GameCatalog.Hex("#f87171"), liveB, cardStyle, whiteTex);
            DrawCalloutCard(aBox, "A", pulseAction, CrimsonLoc.Pick("ESPACE / E", "SPACE / E", "ESPACIO / E"), GameCatalog.Hex("#4ade80"), liveA, cardStyle, whiteTex);

            GUI.color = prev;
        }

        private static Vector2 ToRectPt(Rect r, Vector2 uv)
        {
            return new Vector2(r.x + r.width * uv.x, r.y + r.height * uv.y);
        }

        private static void DrawOnPadGlyph(Vector2 pt, string txt, bool active, Color col)
        {
            Color prev = GUI.color;
            GUI.color = active ? GameCatalog.Hex("#fef08a") : col;
            GUI.Label(new Rect(pt.x - 14f, pt.y - 9f, 28f, 18f), txt, _glyphStyle);
            GUI.color = prev;
        }

        private static void DrawLivePulse(Vector2 pt, bool active, Color col, Texture2D dotTex, float radius)
        {
            if (!active) return;
            float p = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 14f);
            float r = radius * (1.0f + 0.14f * p);
            Color prev = GUI.color;
            GUI.color = new Color(col.r, col.g, col.b, 0.45f * p);
            GUI.DrawTexture(new Rect(pt.x - r, pt.y - r, r * 2f, r * 2f), dotTex);
            GUI.color = prev;
        }

        private static void DrawLeaderLine(Vector2 from, Vector2 to, Color col, bool active, Texture2D whiteTex, Texture2D dotTex)
        {
            Color prev = GUI.color;
            float a = active ? 0.98f : 0.62f;
            float thick = active ? 2.2f : 1.4f;
            GUI.color = new Color(col.r, col.g, col.b, a);

            float y0 = Mathf.Min(from.y, to.y);
            float h = Mathf.Abs(to.y - from.y);
            GUI.DrawTexture(new Rect(to.x - thick * 0.5f, y0, thick, h), whiteTex);

            float dotR = active ? 4.5f : 3.2f;
            GUI.DrawTexture(new Rect(to.x - dotR, to.y - dotR, dotR * 2f, dotR * 2f), dotTex);
            GUI.color = prev;
        }

        private static void DrawElbowLine(Vector2 from, Vector2 to, Color col, bool active, Texture2D whiteTex, Texture2D dotTex)
        {
            Color prev = GUI.color;
            float a = active ? 0.98f : 0.62f;
            float thick = active ? 2.2f : 1.4f;
            GUI.color = new Color(col.r, col.g, col.b, a);

            // Coude propre : horizontal depuis la carte, puis vertical jusqu'au bouton
            float midX = Mathf.Lerp(from.x, to.x, 0.52f);
            // Segment horizontal 1 : from.x -> midX a y=from.y
            float hx0 = Mathf.Min(from.x, midX);
            GUI.DrawTexture(new Rect(hx0, from.y - thick * 0.5f, Mathf.Abs(midX - from.x), thick), whiteTex);
            // Segment vertical : from.y -> to.y a x=midX
            float vy0 = Mathf.Min(from.y, to.y);
            GUI.DrawTexture(new Rect(midX - thick * 0.5f, vy0, thick, Mathf.Abs(to.y - from.y)), whiteTex);
            // Segment horizontal 2 : midX -> to.x a y=to.y
            float hx1 = Mathf.Min(midX, to.x);
            GUI.DrawTexture(new Rect(hx1, to.y - thick * 0.5f, Mathf.Abs(to.x - midX), thick), whiteTex);

            // Point d'ancrage lumineux sur le bouton
            float dotR = active ? 4.5f : 3.0f;
            GUI.DrawTexture(new Rect(to.x - dotR, to.y - dotR, dotR * 2f, dotR * 2f), dotTex);
            GUI.color = prev;
        }

        private static void DrawCalloutCard(
            Rect r,
            string badge,
            string action,
            string kbHint,
            Color accent,
            bool active,
            GUIStyle cardStyle,
            Texture2D whiteTex)
        {
            Color prev = GUI.color;
            GUI.color = active ? new Color(1f, 0.96f, 0.85f, 1f) : new Color(1f, 1f, 1f, 0.94f);
            GUI.Box(r, GUIContent.none, cardStyle);

            // Liseret d'accent gauche + halo actif
            GUI.color = active ? GameCatalog.Hex("#facc15") : accent;
            GUI.DrawTexture(new Rect(r.x, r.y + 2f, active ? 4f : 3f, r.height - 4f), whiteTex);
            if (active)
            {
                GUI.color = new Color(accent.r, accent.g, accent.b, 0.24f);
                GUI.DrawTexture(new Rect(r.x + 3f, r.y + 1f, r.width - 4f, r.height - 2f), whiteTex);
            }

            // Pastille touche manette
            Rect tagR = new Rect(r.x + 7f, r.y + (r.height - 19f) * 0.5f, 28f, 19f);
            GUI.color = new Color(accent.r, accent.g, accent.b, active ? 0.95f : 0.28f);
            GUI.DrawTexture(tagR, whiteTex);
            GUI.color = active ? new Color(0.08f, 0.04f, 0.10f, 1f) : Color.Lerp(accent, Color.white, 0.45f);
            GUI.Label(tagR, badge, _btnTagStyle);

            // Action + rappel clavier
            float tx = tagR.xMax + 6f;
            float tw = r.xMax - tx - 5f;
            GUI.color = active ? GameCatalog.Hex("#fef08a") : GameCatalog.Hex("#f5e6e8");
            GUI.Label(new Rect(tx, r.y + 2f, tw, r.height * 0.54f), action, _calloutTitleStyle);

            GUI.color = GameCatalog.Hex("#bfa3b3");
            GUI.Label(new Rect(tx, r.y + r.height * 0.48f, tw, r.height * 0.48f), kbHint, _calloutSubStyle);

            GUI.color = prev;
        }
    }
}
