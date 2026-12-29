using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Schema de manette style SVG anime en temps reel (coque + pieces mobiles separees) :
    /// stick gauche mobile, gachettes/bumpers/boutons qui s'enfoncent, ondes concentriques,
    /// flux lumineux le long des lignes vectorielles, test live manette/clavier,
    /// survol interactif des cartes et demonstration guidee automatique.
    /// </summary>
    public static partial class GamepadVectorDiagram
    {
        private enum DiagBtn
        {
            LT = 0,
            RT = 1,
            LB = 2,
            RB = 3,
            LStick = 4,
            DpadUp = 5,
            DpadRight = 6,
            DpadDown = 7,
            DpadLeft = 8,
            Select = 9,
            Start = 10,
            Y = 11,
            X = 12,
            B = 13,
            A = 14,
            Count = 15
        }

        private struct SvgRipple
        {
            public Vector2 Uv;
            public Color Col;
            public float Age;
            public float MaxAge;
            public float MaxRadius;
        }

        // 0 = Auto (selon manette), 1 = Xbox, 2 = PlayStation, 3 = Steam Deck
        public static int PreviewStyleMode;

        private static GUIStyle _glyphStyle;
        private static GUIStyle _glyphSmallStyle;
        private static GUIStyle _calloutTitleStyle;
        private static GUIStyle _calloutSubStyle;
        private static GUIStyle _btnTagStyle;
        private static GUIStyle _btnTagSmallStyle;
        private static GUIStyle _demoBadgeStyle;

        private static readonly float[] PressT = new float[(int)DiagBtn.Count];
        private static readonly bool[] PrevPressed = new bool[(int)DiagBtn.Count];
        private static readonly List<SvgRipple> Ripples = new List<SvgRipple>(16);

        private static float _lastAnimTime = -1f;
        private static Vector2 _animStick;
        private static Vector2 _shellNudge;
        private static float _idleTourClock;
        private static int _lastTourStep = -1;
        private static float _crestFlash;
        private static int _hoveredCardId = -1;
        private static int _clickedCardId = -1;
        private static float _clickedCardTimer;

        public static InputPromptProfile ResolveGamepadProfile()
        {
            return CrimsonInputPrompt.ResolveGamepadOnly(PreviewStyleMode);
        }

        public static bool ResolvePlayStationStyle()
        {
            return ResolveGamepadProfile() == InputPromptProfile.PlayStation;
        }

        public static void ResetAnimationState()
        {
            _lastAnimTime = -1f;
            _idleTourClock = 1.6f;
            _lastTourStep = -1;
            _hoveredCardId = -1;
            _clickedCardId = -1;
            _clickedCardTimer = 0f;
            _animStick = Vector2.zero;
            _shellNudge = Vector2.zero;
            _crestFlash = 0f;
            Ripples.Clear();
            for (int i = 0; i < PressT.Length; i++)
            {
                PressT[i] = 0f;
                PrevPressed[i] = false;
            }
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

            _glyphSmallStyle = new GUIStyle(boldRef)
            {
                fontSize = 9,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false
            };
            _glyphSmallStyle.normal.textColor = Color.white;

            _calloutTitleStyle = new GUIStyle(boldRef)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Clip
            };

            _calloutSubStyle = new GUIStyle(smallRef)
            {
                fontSize = 10,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Clip
            };

            _btnTagStyle = new GUIStyle(boldRef)
            {
                fontSize = 10,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false
            };

            _btnTagSmallStyle = new GUIStyle(boldRef)
            {
                fontSize = 8,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false
            };

            _demoBadgeStyle = new GUIStyle(smallRef)
            {
                fontSize = 10,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false
            };
        }

        private static void SpawnRipple(Vector2 uv, Color col, float maxRadius = 26f, float maxAge = 0.62f)
        {
            if (Ripples.Count >= 14) Ripples.RemoveAt(0);
            Ripples.Add(new SvgRipple
            {
                Uv = uv,
                Col = col,
                Age = 0f,
                MaxAge = maxAge,
                MaxRadius = maxRadius
            });
        }

        private static Vector2 GetAnchorFor(DiagBtn b, InputPromptProfile profile)
        {
            DiagramAnchors a = GetAnchors(profile);
            switch (b)
            {
                case DiagBtn.LT: return a.LT;
                case DiagBtn.RT: return a.RT;
                case DiagBtn.LB: return a.LB;
                case DiagBtn.RB: return a.RB;
                case DiagBtn.LStick: return a.LStick;
                case DiagBtn.DpadUp:
                case DiagBtn.DpadRight:
                case DiagBtn.DpadDown:
                case DiagBtn.DpadLeft: return a.Dpad;
                case DiagBtn.Select: return a.Select;
                case DiagBtn.Start: return a.Start;
                case DiagBtn.Y: return a.Y;
                case DiagBtn.X: return a.X;
                case DiagBtn.B: return a.B;
                default: return a.A;
            }
        }

        private static Color GetColorFor(DiagBtn b, InputPromptProfile profile)
        {
            bool isPs = profile == InputPromptProfile.PlayStation;
            switch (b)
            {
                case DiagBtn.LT:
                case DiagBtn.RT:
                case DiagBtn.LB:
                case DiagBtn.RB: return GameCatalog.Hex("#c084fc");
                case DiagBtn.LStick: return GameCatalog.Hex("#f2cc72");
                case DiagBtn.DpadUp:
                case DiagBtn.DpadRight:
                case DiagBtn.DpadDown:
                case DiagBtn.DpadLeft: return GameCatalog.Hex("#67e8f9");
                case DiagBtn.Select:
                case DiagBtn.Start: return GameCatalog.Hex("#f2cc72");
                case DiagBtn.Y: return isPs ? GameCatalog.Hex("#2dd4bf") : GameCatalog.Hex("#eab308");
                case DiagBtn.X: return isPs ? GameCatalog.Hex("#f472b6") : GameCatalog.Hex("#60a5fa");
                case DiagBtn.B: return GameCatalog.Hex("#f87171");
                default: return isPs ? GameCatalog.Hex("#60a5fa") : GameCatalog.Hex("#4ade80");
            }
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
            InputPromptProfile profile = ResolveGamepadProfile();
            DiagramAnchors anchors = GetAnchors(profile);
            bool isPs = profile == InputPromptProfile.PlayStation;
            bool isDeck = profile == InputPromptProfile.SteamDeck;
            bool useL1R1 = isPs || isDeck;
            bool isRepaint = Event.current != null && Event.current.type == EventType.Repaint;
            float now = Time.unscaledTime;

            // 1. Geometrie des zones : manette centree + 2 callouts haut + colonne gauche + colonne droite
            float padW = Mathf.Min(332f, area.width * 0.455f);
            float padH = padW * ((float)TexH / TexW);
            float basePadX = area.x + (area.width - padW) * 0.5f;
            float basePadY = area.y + (area.height - padH) * 0.5f + 12f;

            float topW = Mathf.Min(isPs ? 178f : 162f, area.width * 0.44f);
            float topH = 34f;
            float topY = area.y + 2f;
            Rect selBox = new Rect(basePadX + padW * 0.5f - topW - 8f, topY, topW, topH);
            Rect stBox = new Rect(basePadX + padW * 0.5f + 8f, topY, topW, topH);

            float sideW = Mathf.Clamp((basePadX - area.x) - 18f, 142f, 180f);
            float lx = area.x + 2f;
            float cardH = 40f;
            Rect lbBox = new Rect(lx, basePadY - 4f, sideW, cardH);
            // Sur DualSense le D-Pad est en haut-gauche et le Stick gauche en bas-centre : on inverse les cartes pour eviter les croisements
            Rect lsBox = new Rect(lx, basePadY + padH * (isPs ? 0.72f : 0.36f), sideW, cardH);
            Rect dpBox = new Rect(lx, basePadY + padH * (isPs ? 0.36f : 0.72f), sideW, cardH);

            float rx = area.xMax - sideW - 2f;
            float rCardH = 35f;
            float rGap = 8f;
            float rStartY = basePadY - 12f;
            Rect rbBox = new Rect(rx, rStartY, sideW, rCardH);
            Rect yBox = new Rect(rx, rStartY + (rCardH + rGap) * 1f, sideW, rCardH);
            Rect xBox = new Rect(rx, rStartY + (rCardH + rGap) * 2f, sideW, rCardH);
            Rect bBox = new Rect(rx, rStartY + (rCardH + rGap) * 3f, sideW, rCardH);
            Rect aBox = new Rect(rx, rStartY + (rCardH + rGap) * 4f, sideW, rCardH);

            // Flottement doux + micro-recul tactile de la coque SVG
            float floatY = Mathf.Sin(now * 2.3f) * 2.4f;
            Rect padR = new Rect(
                basePadX + _shellNudge.x,
                basePadY + floatY + _shellNudge.y,
                padW,
                padH);

            // Zone cliquable du pave tactile DualSense sur la coque
            Rect psTouchpadHit = new Rect(0f, 0f, 0f, 0f);
            if (anchors.HasTouchpad)
            {
                Vector2 tpPt = ToRectPt(padR, anchors.Select);
                float tpW = 96f * (padW / TexW);
                float tpH = 46f * (padH / TexH);
                psTouchpadHit = new Rect(tpPt.x - tpW * 0.5f, tpPt.y - tpH * 0.5f, tpW, tpH);
            }

            // Detection survol / clic sur les 10 cartes (+ pave tactile DualSense cliquable)
            Vector2 mp = Event.current != null ? Event.current.mousePosition : new Vector2(-9999f, -9999f);
            int curHover = -1;
            if (selBox.Contains(mp) || (anchors.HasTouchpad && psTouchpadHit.Contains(mp))) curHover = 0;
            else if (stBox.Contains(mp)) curHover = 1;
            else if (lbBox.Contains(mp)) curHover = 2;
            else if (lsBox.Contains(mp)) curHover = 3;
            else if (dpBox.Contains(mp)) curHover = 4;
            else if (rbBox.Contains(mp)) curHover = 5;
            else if (yBox.Contains(mp)) curHover = 6;
            else if (xBox.Contains(mp)) curHover = 7;
            else if (bBox.Contains(mp)) curHover = 8;
            else if (aBox.Contains(mp)) curHover = 9;
            _hoveredCardId = curHover;

            if (Event.current != null && Event.current.type == EventType.MouseDown && Event.current.button == 0 && curHover >= 0)
            {
                _clickedCardId = curHover;
                _clickedCardTimer = 0.45f;
                SpawnCardClickRipple(curHover, profile);
            }

            // 2. Lecture entrees live (Manette + Clavier)
            bool[] live = new bool[(int)DiagBtn.Count];
            Vector2 liveStick = SampleLiveInputs(live, out bool anyLiveInput);

            // 3. Mise a jour physique des animations (1x par frame sur Repaint)
            bool demoModeActive = false;
            int activeTourStep = -1;
            if (isRepaint)
            {
                StepDiagramAnimation(now, live, liveStick, anyLiveInput, profile, out demoModeActive, out activeTourStep);
            }
            else
            {
                demoModeActive = !anyLiveInput && _hoveredCardId < 0 && _clickedCardTimer <= 0f && _idleTourClock >= 1.2f;
                if (demoModeActive)
                    activeTourStep = Mathf.FloorToInt((_idleTourClock - 1.2f) / 1.85f) % 8;
            }

            // Recalcul apres mise a jour eventuelle de _shellNudge
            padR = new Rect(
                basePadX + _shellNudge.x,
                basePadY + floatY + _shellNudge.y,
                padW,
                padH);

            // 4. Dessin de la manette SVG multi-couches animee
            DrawAnimatedSvgController(padR, profile, now, whiteTex);

            // Ancres absolues alignees sur la coque flottante
            Vector2 pLB = ToRectPt(padR, anchors.LB);
            Vector2 pRB = ToRectPt(padR, anchors.RB);
            Vector2 pLS = ToRectPt(padR, anchors.LStick);
            Vector2 pDP = ToRectPt(padR, anchors.Dpad);
            Vector2 pSel = ToRectPt(padR, anchors.Select);
            Vector2 pSt = ToRectPt(padR, anchors.Start);
            Vector2 pY = ToRectPt(padR, anchors.Y);
            Vector2 pX = ToRectPt(padR, anchors.X);
            Vector2 pB = ToRectPt(padR, anchors.B);
            Vector2 pA = ToRectPt(padR, anchors.A);

            // Intensites d'activation (0..1) par carte (combinant live, survol et demo auto)
            float actSel = Mathf.Max(PressT[(int)DiagBtn.Select], _hoveredCardId == 0 ? 0.9f : 0f);
            float actSt = Mathf.Max(PressT[(int)DiagBtn.Start], _hoveredCardId == 1 ? 0.9f : 0f);
            float actLB = Mathf.Max(Mathf.Max(PressT[(int)DiagBtn.LB], PressT[(int)DiagBtn.LT]), _hoveredCardId == 2 ? 0.9f : 0f);
            float actLS = Mathf.Max(PressT[(int)DiagBtn.LStick], _hoveredCardId == 3 ? 0.9f : 0f);
            float actDP = Mathf.Max(
                Mathf.Max(Mathf.Max(PressT[(int)DiagBtn.DpadUp], PressT[(int)DiagBtn.DpadRight]),
                          Mathf.Max(PressT[(int)DiagBtn.DpadDown], PressT[(int)DiagBtn.DpadLeft])),
                _hoveredCardId == 4 ? 0.9f : 0f);
            float actRB = Mathf.Max(Mathf.Max(PressT[(int)DiagBtn.RB], PressT[(int)DiagBtn.RT]), _hoveredCardId == 5 ? 0.9f : 0f);
            float actY = Mathf.Max(PressT[(int)DiagBtn.Y], _hoveredCardId == 6 ? 0.9f : 0f);
            float actX = Mathf.Max(PressT[(int)DiagBtn.X], _hoveredCardId == 7 ? 0.9f : 0f);
            float actB = Mathf.Max(PressT[(int)DiagBtn.B], _hoveredCardId == 8 ? 0.9f : 0f);
            float actA = Mathf.Max(PressT[(int)DiagBtn.A], _hoveredCardId == 9 ? 0.9f : 0f);

            string lblLB = useL1R1 ? "L1/L2" : "LB/LT";
            string lblRB = useL1R1 ? "R1/R2" : "RB/RT";
            string lblSel = isPs ? CrimsonLoc.Pick("PAVE TACTILE", "TOUCHPAD", "PANEL TACTIL") : "VIEW";
            string lblSt = isPs ? "OPTIONS" : "MENU";
            string lblY = isPs ? "TRI" : "Y";
            string lblX = isPs ? CrimsonLoc.Pick("CAR", "SQR", "CUA") : "X";
            string lblB = isPs ? "O" : "B";
            string lblA = isPs ? "X" : "A";

            string dashAction = dashUnlocked
                ? "Dash"
                : CrimsonLoc.Pick6($"Dash ({GameCatalog.FormatNumber(dashCost)} Sang)", $"Dash ({GameCatalog.FormatNumber(dashCost)} Blood)", $"Dash ({GameCatalog.FormatNumber(dashCost)} Sangre)", $"Dash ({GameCatalog.FormatNumber(dashCost)} Blut)", $"Scatto ({GameCatalog.FormatNumber(dashCost)} Sangue)", $"Dash ({GameCatalog.FormatNumber(dashCost)} Sangue)");
            Color dashCol = dashUnlocked ? GameCatalog.Hex("#c084fc") : GameCatalog.Hex("#a78bfa");
            string pulseAction = pulseUnlocked
                ? CrimsonLoc.Pick("Baiser / OK", "Kiss / OK", "Beso / OK")
                : CrimsonLoc.Pick6($"Baiser ({GameCatalog.FormatNumber(pulseCost)} Sang)", $"Kiss ({GameCatalog.FormatNumber(pulseCost)} Blood)", $"Beso ({GameCatalog.FormatNumber(pulseCost)} Sangre)", $"Kuss ({GameCatalog.FormatNumber(pulseCost)} Blut)", $"Bacio ({GameCatalog.FormatNumber(pulseCost)} Sangue)", $"Beijo ({GameCatalog.FormatNumber(pulseCost)} Sangue)");

            Color colY = GetColorFor(DiagBtn.Y, profile);
            Color colX = GetColorFor(DiagBtn.X, profile);
            Color colB = GetColorFor(DiagBtn.B, profile);
            Color colA = GetColorFor(DiagBtn.A, profile);
            Color goldCol = GameCatalog.Hex("#f2cc72");
            Color stickCol = GameCatalog.Hex("#f5e6e8");
            Color dpadCol = GameCatalog.Hex("#67e8f9");

            Texture2D dotTex = GetCircleTex();

            // 5. Lignes vectorielles animees + impulsions lumineuses
            Vector2 selLineTo = isPs
                ? ToRectPt(padR, new Vector2(anchors.Select.x - 0.055f, anchors.Select.y - 0.045f))
                : pSel;
            Vector2 selLineFrom = new Vector2(Mathf.Clamp(selLineTo.x, selBox.x + 14f, selBox.xMax - 12f), selBox.yMax);
            Vector2 stLineFrom = new Vector2(Mathf.Clamp(pSt.x, stBox.x + 12f, stBox.xMax - 14f), stBox.yMax);
            DrawLeaderLine(selLineFrom, selLineTo, goldCol, actSel, now, whiteTex, dotTex);
            DrawLeaderLine(stLineFrom, pSt, goldCol, actSt, now, whiteTex, dotTex);

            DrawElbowLine(new Vector2(lbBox.xMax, lbBox.center.y), pLB, dashCol, actLB, now, whiteTex, dotTex);
            DrawElbowLine(new Vector2(lsBox.xMax, lsBox.center.y), pLS, stickCol, actLS, now, whiteTex, dotTex);
            DrawElbowLine(new Vector2(dpBox.xMax, dpBox.center.y), pDP, dpadCol, actDP, now, whiteTex, dotTex);

            DrawElbowLine(new Vector2(rbBox.x, rbBox.center.y), pRB, dashCol, actRB, now, whiteTex, dotTex);
            DrawElbowLine(new Vector2(yBox.x, yBox.center.y), pY, colY, actY, now, whiteTex, dotTex);
            DrawElbowLine(new Vector2(xBox.x, xBox.center.y), pX, colX, actX, now, whiteTex, dotTex);
            DrawElbowLine(new Vector2(bBox.x, bBox.center.y), pB, colB, actB, now, whiteTex, dotTex);
            DrawElbowLine(new Vector2(aBox.x, aBox.center.y), pA, colA, actA, now, whiteTex, dotTex);

            // 6. Cartes d'actions interactives (survolables & cliquables)
            DrawCalloutCard(selBox, lblSel, CrimsonLoc.Pick("Grimoire", "Grimoire", "Grimorio"), "B / TAB", goldCol, actSel, cardStyle, whiteTex);
            DrawCalloutCard(stBox, lblSt, CrimsonLoc.Pick("Pause", "Pause", "Pausa"), CrimsonLoc.Pick("ECHAP / P", "ESC / P", "ESC / P"), goldCol, actSt, cardStyle, whiteTex);

            DrawCalloutCard(lbBox, lblLB, dashAction, CrimsonLoc.Pick("SHIFT / Onglet", "SHIFT / Tab", "SHIFT / Pestana"), dashCol, actLB, cardStyle, whiteTex);
            DrawCalloutCard(lsBox, "L", CrimsonLoc.Pick("Deplacer", "Move", "Mover"), CrimsonLoc.Pick("ZQSD / Clic G.", "WASD / L-Click", "WASD / Clic I."), stickCol, actLS, cardStyle, whiteTex);
            DrawCalloutCard(dpBox, "+", CrimsonLoc.Pick("Changer Pouvoir", "Switch Power", "Cambiar Poder"), CrimsonLoc.Pick6("Haut tenu : Trailer", "Hold up: Trailer", "Arriba: Trailer", "Hoch halten: Trailer", "Su tenuto: Trailer", "Cima: Trailer"), dpadCol, actDP, cardStyle, whiteTex);

            DrawCalloutCard(rbBox, lblRB, dashAction, CrimsonLoc.Pick("Clic D. / Onglet", "R-Click / Tab", "Clic Der. / Pestana"), dashCol, actRB, cardStyle, whiteTex);
            DrawCalloutCard(yBox, lblY, CrimsonLoc.Pick("Sacrifier", "Sacrifice", "Sacrificar"), "F", colY, actY, cardStyle, whiteTex);
            DrawCalloutCard(xBox, lblX, CrimsonLoc.Pick("Super Pouvoir", "Super Power", "Super Poder"), "X", colX, actX, cardStyle, whiteTex);
            DrawCalloutCard(bBox, lblB, CrimsonLoc.Pick("Dash / Retour", "Dash / Back", "Dash / Volver"), CrimsonLoc.Pick("SHIFT / ECHAP", "SHIFT / ESC", "SHIFT / ESC"), colB, actB, cardStyle, whiteTex);
            DrawCalloutCard(aBox, lblA, pulseAction, CrimsonLoc.Pick("ESPACE / E", "SPACE / E", "ESPACIO / E"), colA, actA, cardStyle, whiteTex);

            // 7. Discret indicateur de mode anime + rappel des raccourcis clavier sous la manette
            float pillW = Mathf.Min(250f, padW);
            Rect modeR = new Rect(basePadX + (padW - pillW) * 0.5f, Mathf.Min(area.yMax - 32f, basePadY + padH + 4f), pillW, 15f);
            Color prev = GUI.color;
            string modeTxt;
            Color modeCol;
            if (anyLiveInput)
            {
                modeTxt = CrimsonLoc.Pick("TEST EN DIRECT ACTIF", "LIVE INPUT ACTIVE", "PRUEBA EN VIVO ACTIVA");
                modeCol = GameCatalog.Hex("#86efac");
            }
            else if (_hoveredCardId >= 0)
            {
                modeTxt = CrimsonLoc.Pick("APERCU INTERACTIF (CLIQUE POUR TESTER)", "INTERACTIVE PREVIEW (CLICK TO TEST)", "VISTA INTERACTIVA (CLIC PARA PROBAR)");
                modeCol = GameCatalog.Hex("#fde047");
            }
            else
            {
                modeTxt = CrimsonLoc.Pick("ANIMATION AUTO  |  SURVOLE OU APPUIE", "AUTO PREVIEW  |  HOVER OR PRESS", "VISTA AUTO  |  PASA O PULSA");
                modeCol = new Color(0.84f, 0.72f, 0.80f, 0.85f);
            }
            GUI.color = modeCol;
            GUI.Label(modeR, modeTxt, _demoBadgeStyle);

            Rect kbStripR = new Rect(area.x + 8f, Mathf.Min(area.yMax - 16f, modeR.yMax + 1f), area.width - 16f, 15f);
            GUI.color = new Color(0.95f, 0.82f, 0.54f, 0.90f);
            string kbStripTxt = CrimsonLoc.Pick(
                "Clavier : [B / TAB] Grimoire  |  [ECHAP / P] Pause  |  [O] Son  |  [M] Cartes",
                "Keyboard: [B / TAB] Grimoire  |  [ESC / P] Pause  |  [O] Sound  |  [M] Maps",
                "Teclado: [B / TAB] Grimorio  |  [ESC / P] Pausa  |  [O] Sonido  |  [M] Mapas");
            GUI.Label(kbStripR, kbStripTxt + "  |  [T] Trailer", _demoBadgeStyle);
            GUI.color = prev;
        }

        private static Vector2 SampleLiveInputs(bool[] live, out bool anyLive)
        {
            live[(int)DiagBtn.LT] = CrimsonGamepad.GetButton(PadButton.LT);
            live[(int)DiagBtn.RT] = CrimsonGamepad.GetButton(PadButton.RT);
            live[(int)DiagBtn.LB] = CrimsonGamepad.GetButton(PadButton.LB) || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            live[(int)DiagBtn.RB] = CrimsonGamepad.GetButton(PadButton.RB) || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || Input.GetMouseButton(1);
            live[(int)DiagBtn.DpadUp] = CrimsonGamepad.GetButton(PadButton.DpadUp);
            live[(int)DiagBtn.DpadRight] = CrimsonGamepad.GetButton(PadButton.DpadRight);
            live[(int)DiagBtn.DpadLeft] = CrimsonGamepad.GetButton(PadButton.DpadLeft);
            live[(int)DiagBtn.DpadDown] = CrimsonGamepad.GetButton(PadButton.DpadDown);
            live[(int)DiagBtn.Select] = CrimsonGamepad.GetButton(PadButton.Select) || Input.GetKey(KeyCode.Tab) || Input.GetKey(KeyCode.B);
            live[(int)DiagBtn.Start] = CrimsonGamepad.GetButton(PadButton.Start) || Input.GetKey(KeyCode.P);
            live[(int)DiagBtn.Y] = CrimsonGamepad.GetButton(PadButton.Y) || Input.GetKey(KeyCode.F);
            live[(int)DiagBtn.X] = CrimsonGamepad.GetButton(PadButton.X) || Input.GetKey(KeyCode.X);
            live[(int)DiagBtn.B] = CrimsonGamepad.GetButton(PadButton.B) || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            live[(int)DiagBtn.A] = CrimsonGamepad.GetButton(PadButton.A) || Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.E);

            Vector2 stick = CrimsonGamepad.MoveVector;
            if (stick.sqrMagnitude < 0.04f)
            {
                float kx = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                         - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
                float ky = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.Z) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f)
                         - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
                Vector2 kv = new Vector2(kx, ky);
                if (kv.sqrMagnitude > 0.01f) stick = kv.normalized;
            }
            live[(int)DiagBtn.LStick] = stick.sqrMagnitude > 0.06f;

            anyLive = false;
            for (int i = 0; i < live.Length; i++)
            {
                if (live[i])
                {
                    anyLive = true;
                    break;
                }
            }
            return stick;
        }

        private static void SpawnCardClickRipple(int cardId, InputPromptProfile profile)
        {
            DiagBtn btn = DiagBtn.A;
            switch (cardId)
            {
                case 0: btn = DiagBtn.Select; break;
                case 1: btn = DiagBtn.Start; break;
                case 2: btn = DiagBtn.LB; break;
                case 3: btn = DiagBtn.LStick; break;
                case 4: btn = DiagBtn.DpadUp; break;
                case 5: btn = DiagBtn.RB; break;
                case 6: btn = DiagBtn.Y; break;
                case 7: btn = DiagBtn.X; break;
                case 8: btn = DiagBtn.B; break;
                case 9: btn = DiagBtn.A; break;
            }
            SpawnRipple(GetAnchorFor(btn, profile), GetColorFor(btn, profile), 30f, 0.58f);
            _crestFlash = 0.85f;
        }

        private static void StepDiagramAnimation(
            float now,
            bool[] live,
            Vector2 liveStick,
            bool anyLiveInput,
            InputPromptProfile profile,
            out bool demoModeActive,
            out int activeTourStep)
        {
            float dt = _lastAnimTime < 0f ? 0.016f : Mathf.Clamp(now - _lastAnimTime, 0f, 0.06f);
            _lastAnimTime = now;

            if (_clickedCardTimer > 0f)
                _clickedCardTimer = Mathf.Max(0f, _clickedCardTimer - dt);

            bool[] target = new bool[(int)DiagBtn.Count];
            for (int i = 0; i < live.Length; i++) target[i] = live[i];

            Vector2 targetStick = liveStick;
            demoModeActive = false;
            activeTourStep = -1;

            int interactiveCard = _clickedCardTimer > 0f ? _clickedCardId : _hoveredCardId;
            if (anyLiveInput || interactiveCard >= 0)
            {
                _idleTourClock = 0f;
                _lastTourStep = -1;
            }
            else
            {
                _idleTourClock += dt;
            }

            if (!anyLiveInput && interactiveCard >= 0)
            {
                ApplyCardPreviewToTargets(interactiveCard, now, target, ref targetStick);
            }
            else if (!anyLiveInput && _idleTourClock >= 1.2f)
            {
                demoModeActive = true;
                float tourT = _idleTourClock - 1.2f;
                activeTourStep = Mathf.FloorToInt(tourT / 1.85f) % 8;
                float stepFrac = Mathf.Repeat(tourT, 1.85f) / 1.85f;
                bool pressWindow = stepFrac < 0.72f;

                if (activeTourStep != _lastTourStep)
                {
                    _lastTourStep = activeTourStep;
                    SpawnTourStepRipple(activeTourStep, profile);
                }

                if (pressWindow)
                {
                    ApplyTourStepToTargets(activeTourStep, now, stepFrac, target, ref targetStick);
                }
            }

            // Mise a jour fluide des ressorts de pression & ondes de choc
            Vector2 nudgeTarget = Vector2.zero;
            for (int i = 0; i < (int)DiagBtn.Count; i++)
            {
                bool isDown = target[i];
                if (isDown && !PrevPressed[i] && (anyLiveInput || interactiveCard >= 0))
                {
                    DiagBtn b = (DiagBtn)i;
                    SpawnRipple(GetAnchorFor(b, profile), GetColorFor(b, profile), b == DiagBtn.LStick ? 30f : 24f, 0.55f);
                    _crestFlash = Mathf.Max(_crestFlash, 0.75f);
                }
                PrevPressed[i] = isDown;

                float spd = isDown ? 18f : 7.5f;
                PressT[i] = Mathf.MoveTowards(PressT[i], isDown ? 1f : 0f, dt * spd);

                if (PressT[i] > 0.05f)
                {
                    DiagBtn b = (DiagBtn)i;
                    Vector2 a = GetAnchorFor(b, profile);
                    nudgeTarget.x += (a.x - 0.5f) * PressT[i] * 3.4f;
                    nudgeTarget.y += (a.y < 0.25f ? 1.8f : 0.7f) * PressT[i];
                }
            }

            nudgeTarget.x = Mathf.Clamp(nudgeTarget.x, -3.5f, 3.5f);
            nudgeTarget.y = Mathf.Clamp(nudgeTarget.y, -2.0f, 3.2f);
            _shellNudge = Vector2.Lerp(_shellNudge, nudgeTarget, Mathf.Min(1f, dt * 12f));
            _animStick = Vector2.Lerp(_animStick, targetStick, Mathf.Min(1f, dt * 14f));
            _crestFlash = Mathf.Max(0f, _crestFlash - dt * 2.2f);

            for (int i = Ripples.Count - 1; i >= 0; i--)
            {
                SvgRipple rp = Ripples[i];
                rp.Age += dt;
                if (rp.Age >= rp.MaxAge) Ripples.RemoveAt(i);
                else Ripples[i] = rp;
            }
        }

        private static void ApplyCardPreviewToTargets(int cardId, float now, bool[] target, ref Vector2 stick)
        {
            switch (cardId)
            {
                case 0: target[(int)DiagBtn.Select] = true; break;
                case 1: target[(int)DiagBtn.Start] = true; break;
                case 2:
                    target[(int)DiagBtn.LB] = true;
                    target[(int)DiagBtn.LT] = Mathf.Sin(now * 6f) > 0f;
                    break;
                case 3:
                    target[(int)DiagBtn.LStick] = true;
                    stick = new Vector2(Mathf.Cos(now * 3.2f), Mathf.Sin(now * 3.2f)) * 0.92f;
                    break;
                case 4:
                    if (Mathf.FloorToInt(now * 2.4f) % 2 == 0) target[(int)DiagBtn.DpadLeft] = true;
                    else target[(int)DiagBtn.DpadRight] = true;
                    break;
                case 5:
                    target[(int)DiagBtn.RB] = true;
                    target[(int)DiagBtn.RT] = Mathf.Sin(now * 6f) > 0f;
                    break;
                case 6: target[(int)DiagBtn.Y] = true; break;
                case 7: target[(int)DiagBtn.X] = true; break;
                case 8: target[(int)DiagBtn.B] = true; break;
                case 9: target[(int)DiagBtn.A] = true; break;
            }
        }

        private static void ApplyTourStepToTargets(int step, float now, float frac, bool[] target, ref Vector2 stick)
        {
            switch (step)
            {
                case 0: // Deplacer (stick gauche en orbite fluide)
                    target[(int)DiagBtn.LStick] = true;
                    float ang = frac * Mathf.PI * 2.4f;
                    stick = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 0.90f;
                    break;
                case 1: // Baiser / OK (A)
                    target[(int)DiagBtn.A] = true;
                    break;
                case 2: // Super Pouvoir (X)
                    target[(int)DiagBtn.X] = true;
                    break;
                case 3: // Dash (B + LB + RB)
                    target[(int)DiagBtn.B] = true;
                    target[(int)DiagBtn.LB] = frac < 0.45f;
                    target[(int)DiagBtn.RB] = frac >= 0.25f;
                    break;
                case 4: // Changer Pouvoir (Croix Gauche / Droite)
                    if (frac < 0.50f) target[(int)DiagBtn.DpadLeft] = true;
                    else target[(int)DiagBtn.DpadRight] = true;
                    break;
                case 5: // Sacrifier (Y)
                    target[(int)DiagBtn.Y] = true;
                    break;
                case 6: // Grimoire (Select)
                    target[(int)DiagBtn.Select] = true;
                    break;
                case 7: // Pause (Start)
                    target[(int)DiagBtn.Start] = true;
                    break;
            }
        }

        private static void SpawnTourStepRipple(int step, InputPromptProfile profile)
        {
            DiagBtn b = DiagBtn.A;
            switch (step)
            {
                case 0: b = DiagBtn.LStick; break;
                case 1: b = DiagBtn.A; break;
                case 2: b = DiagBtn.X; break;
                case 3: b = DiagBtn.B; break;
                case 4: b = DiagBtn.DpadUp; break;
                case 5: b = DiagBtn.Y; break;
                case 6: b = DiagBtn.Select; break;
                case 7: b = DiagBtn.Start; break;
            }
            SpawnRipple(GetAnchorFor(b, profile), GetColorFor(b, profile), 28f, 0.65f);
            _crestFlash = 0.55f;
        }
    }
}
