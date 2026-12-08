using UnityEngine;

namespace CrimsonCampus
{
    public enum TutorialPromptAction
    {
        None = 0,
        Move = 1,
        OpenGrimoire = 2,
        Confirm = 3,
        Dash = 4,
        CharmKiss = 5,
        Sacrifice = 6,
        ClimbTree = 7,
        TabSwitch = 8,
        SubTabSwitch = 9,
        SuperPower = 10,
        CycleSuperPower = 11
    }

    /// <summary>
    /// Widgets vectoriels SDF animes en temps reel pour le tutoriel et les micro-tutos.
    /// Gere automatiquement les 4 profils (Clavier/Souris, Xbox, PlayStation, Steam Deck),
    /// reagit aux entrees live joueur et reste fluide en ralenti menu (Time.unscaledTime).
    /// </summary>
    public static class TutorialInputPromptWidget
    {
        private enum FaceSlot
        {
            South = 0, // Xbox A / PS Cross / Deck A
            East = 1,  // Xbox B / PS Circle / Deck B
            West = 2,  // Xbox X / PS Square / Deck X
            North = 3  // Xbox Y / PS Triangle / Deck Y
        }

        private static GUIStyle _glyphStyle;
        private static GUIStyle _smallGlyphStyle;
        private static GUIStyle _sepStyle;

        // Palette coherente avec GamepadVectorDiagram
        private static readonly Color ColGold = GameCatalog.Hex("#fde047");
        private static readonly Color ColEmerald = GameCatalog.Hex("#34d399");
        private static readonly Color ColCream = GameCatalog.Hex("#f5ecee");
        private static readonly Color ColKeyIdle = GameCatalog.Hex("#3c2e52");
        private static readonly Color ColKeyHi = GameCatalog.Hex("#f5c85c");
        private static readonly Color ColMouseIdle = GameCatalog.Hex("#35284a");
        private static readonly Color ColBumperIdle = GameCatalog.Hex("#473763");
        private static readonly Color ColTriggerIdle = GameCatalog.Hex("#3a2b52");
        private static readonly Color ColPsBody = GameCatalog.Hex("#251e36");
        private static readonly Color ColDeckBody = GameCatalog.Hex("#26242f");

        private static readonly Color ColXboxA = GameCatalog.Hex("#22c55e");
        private static readonly Color ColXboxB = GameCatalog.Hex("#ef4444");
        private static readonly Color ColXboxX = GameCatalog.Hex("#3b82f6");
        private static readonly Color ColXboxY = GameCatalog.Hex("#eab308");

        private static readonly Color ColPsCross = GameCatalog.Hex("#60a5fa");
        private static readonly Color ColPsCircle = GameCatalog.Hex("#f87171");
        private static readonly Color ColPsSquare = GameCatalog.Hex("#f472b6");
        private static readonly Color ColPsTriangle = GameCatalog.Hex("#2dd4bf");

        private static void EnsureStyles()
        {
            if (_glyphStyle != null) return;
            Font font = PixelSpriteFactory.GetGothicFont("CrimsonPro-Bold");

            _glyphStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Overflow,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0),
                fontStyle = font != null ? FontStyle.Normal : FontStyle.Bold,
                font = font
            };
            _glyphStyle.normal.textColor = Color.white;

            _smallGlyphStyle = new GUIStyle(_glyphStyle) { fontSize = 10 };
            _sepStyle = new GUIStyle(_glyphStyle) { fontSize = 11 };
        }

        /// <summary>
        /// Dessine l'indicateur d'entree anime adapte au profil actif et renvoie
        /// la largeur horizontale consommee (en pixels UI) pour aligner le verbe d'action.
        /// </summary>
        public static float DrawAnimatedPrompt(
            Rect area, TutorialPromptAction action, InputPromptProfile profile, Color accent, float alpha, Vector2? worldHintDir = null)
        {
            if (alpha <= 0.01f || action == TutorialPromptAction.None || area.width < 8f || area.height < 12f)
                return 0f;

            EnsureStyles();
            Color prevColor = GUI.color;
            Matrix4x4 prevMatrix = GUI.matrix;
            float now = Time.unscaledTime;
            bool isKb = profile == InputPromptProfile.KeyboardMouse;

            try
            {
                switch (action)
                {
                    case TutorialPromptAction.Move:
                        return isKb ? DrawKeyboardMovePrompt(area, accent, alpha, now, worldHintDir)
                                    : DrawGamepadMovePrompt(area, profile, accent, alpha, now, worldHintDir);
                    case TutorialPromptAction.OpenGrimoire:
                        return DrawOpenGrimoirePrompt(area, profile, accent, alpha, now);
                    case TutorialPromptAction.Confirm:
                        return isKb ? DrawMousePrompt(area, true, false, accent, alpha, now, Input.GetMouseButton(0), 0f)
                                    : DrawFaceActionPrompt(area, FaceSlot.South, PadButton.A, profile, accent, alpha, now, ColGold);
                    case TutorialPromptAction.Dash:
                        return DrawDashPrompt(area, profile, accent, alpha, now);
                    case TutorialPromptAction.CharmKiss:
                        return isKb ? DrawWideKeyActionPrompt(area, CrimsonLoc.Pick("ESPACE", "SPACE", "ESPACIO"), KeyCode.Space, accent, alpha, now, 66f)
                                    : DrawFaceActionPrompt(area, FaceSlot.South, PadButton.A, profile, accent, alpha, now, accent);
                    case TutorialPromptAction.Sacrifice:
                        return isKb ? DrawSingleKeyActionPrompt(area, "F", KeyCode.F, accent, alpha, now)
                                    : DrawFaceActionPrompt(area, FaceSlot.North, PadButton.Y, profile, accent, alpha, now, ColGold);
                    case TutorialPromptAction.ClimbTree:
                        return isKb ? DrawSingleKeyActionPrompt(area, "E", KeyCode.E, accent, alpha, now)
                                    : DrawFaceActionPrompt(area, FaceSlot.South, PadButton.A, profile, accent, alpha, now, ColEmerald);
                    case TutorialPromptAction.TabSwitch:
                        return isKb ? DrawMousePrompt(area, true, false, accent, alpha, now, Input.GetMouseButton(0), 0f)
                                    : DrawShoulderPairPrompt(area, profile, false, accent, alpha, now);
                    case TutorialPromptAction.SubTabSwitch:
                        return isKb ? DrawMousePrompt(area, true, false, accent, alpha, now, Input.GetMouseButton(0), 0f)
                                    : DrawShoulderPairPrompt(area, profile, true, accent, alpha, now);
                    case TutorialPromptAction.SuperPower:
                        return isKb ? DrawSingleKeyActionPrompt(area, "X", KeyCode.X, accent, alpha, now)
                                    : DrawFaceActionPrompt(area, FaceSlot.West, PadButton.X, profile, accent, alpha, now, accent);
                    case TutorialPromptAction.CycleSuperPower:
                        return isKb ? DrawMousePrompt(area, true, false, accent, alpha, now, Input.GetMouseButton(0), 0f)
                                    : DrawDpadCyclePrompt(area, accent, alpha, now);
                    default:
                        return 0f;
                }
            }
            finally
            {
                GUI.matrix = prevMatrix;
                GUI.color = prevColor;
            }
        }

        // =====================================================================
        // 1. MOVE : STICK ANIME (MANETTES) & CROIX ZQSD/WASD/FLECHES + SOURIS
        // =====================================================================

        private static float DrawGamepadMovePrompt(
            Rect area, InputPromptProfile profile, Color accent, float alpha, float now, Vector2? worldHintDir)
        {
            float cy = area.y + area.height * 0.5f;
            float miniH = Mathf.Clamp(area.height * 0.88f, 26f, 38f);
            float miniAspect = profile == InputPromptProfile.SteamDeck ? 1.88f : 1.66f;
            float miniW = miniH * miniAspect;

            Rect miniR = new Rect(area.x, cy - miniH * 0.5f, miniW, miniH);
            GamepadVectorDiagram.DrawMiniAnimatedGamepad(miniR, 1, alpha, profile, worldHintDir);

            float wellS = Mathf.Clamp(area.height * 0.94f, 32f, 40f);
            float xWell = miniR.xMax + 7f;
            Vector2 wellC = new Vector2(xWell + wellS * 0.5f, cy);

            // Puits du stick zoome
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(new Rect(wellC.x - wellS * 0.5f, wellC.y - wellS * 0.5f, wellS, wellS), TutorialInputPromptTextures.GetStickWellTex());

            float maxTravel = wellS * 0.25f;
            Vector2 liveMove = CrimsonGamepad.MoveVector;
            bool isLive = liveMove.sqrMagnitude > 0.04f;
            Vector2 guiOffset;
            Color capTint;

            if (isLive)
            {
                Vector2 clamped = liveMove.sqrMagnitude > 1f ? liveMove.normalized : liveMove;
                // Inversion Y : monde +Y = haut, GUI +Y = bas
                guiOffset = new Vector2(clamped.x, -clamped.y) * maxTravel;
                capTint = Color.Lerp(ColEmerald, ColGold, 0.45f);

                float glowS = wellS * 1.18f;
                GUI.color = new Color(ColEmerald.r, ColEmerald.g, ColEmerald.b, 0.42f * alpha);
                GUI.DrawTexture(new Rect(wellC.x + guiOffset.x - glowS * 0.5f, wellC.y + guiOffset.y - glowS * 0.5f, glowS, glowS), TutorialInputPromptTextures.GetSoftGlowTex());
            }
            else if (worldHintDir.HasValue && worldHintDir.Value.sqrMagnitude > 0.0001f)
            {
                Vector2 dir = worldHintDir.Value.normalized;
                Vector2 guiDir = new Vector2(dir.x, -dir.y);
                float push = EvalDirectionalPush(now);
                guiOffset = guiDir * (maxTravel * push);
                capTint = Color.Lerp(GameCatalog.Hex("#9f86c0"), Color.Lerp(accent, ColGold, 0.5f), 0.35f + 0.65f * push);

                // Halo directionnel doux
                float glowS = wellS * (0.95f + 0.22f * push);
                GUI.color = new Color(accent.r, accent.g, accent.b, (0.18f + 0.28f * push) * alpha);
                GUI.DrawTexture(new Rect(wellC.x + guiOffset.x - glowS * 0.5f, wellC.y + guiOffset.y - glowS * 0.5f, glowS, glowS), TutorialInputPromptTextures.GetSoftGlowTex());

                // Chevron directionnel oriente vers la cible exacte
                float arrowDist = wellS * 0.48f + push * 3.5f;
                Vector2 arrowPos = wellC + guiDir * arrowDist;
                float arrowS = Mathf.Clamp(wellS * 0.36f, 11f, 15f);
                float deg = Mathf.Atan2(guiDir.y, guiDir.x) * Mathf.Rad2Deg;
                Color arrowCol = Color.Lerp(accent, ColGold, 0.4f + 0.4f * push);
                DrawRotatedTexture(arrowPos, arrowS, arrowS, deg, TutorialInputPromptTextures.GetDirArrowTex(), new Color(arrowCol.r, arrowCol.g, arrowCol.b, (0.55f + 0.45f * push) * alpha));
            }
            else
            {
                // Orbite 360 deg fluide + trainee douce + micro-fleches cardinales
                float ang = now * 3.1f;
                Vector2 orbitDir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                guiOffset = orbitDir * (maxTravel * 0.86f);
                capTint = Color.Lerp(GameCatalog.Hex("#a88fd0"), ColGold, 0.55f);

                // Micro-fleches cardinales discretes autour du puits
                float cardDist = wellS * 0.47f;
                float cardS = 8.5f;
                for (int i = 0; i < 4; i++)
                {
                    float cAng = i * 90f;
                    float rad = cAng * Mathf.Deg2Rad;
                    Vector2 cDir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                    float align = Mathf.Clamp01(Vector2.Dot(orbitDir, cDir));
                    float cAlpha = (0.20f + 0.55f * align * align) * alpha;
                    DrawRotatedTexture(wellC + cDir * cardDist, cardS, cardS, cAng, TutorialInputPromptTextures.GetDirArrowTex(), new Color(ColGold.r, ColGold.g, ColGold.b, cAlpha));
                }

                // Point de trainee derriere le stick
                float trailAng = ang - 0.60f;
                Vector2 trailPos = wellC + new Vector2(Mathf.Cos(trailAng), Mathf.Sin(trailAng)) * (maxTravel * 0.86f);
                float trailS = wellS * 0.24f;
                GUI.color = new Color(ColGold.r, ColGold.g, ColGold.b, 0.34f * alpha);
                GUI.DrawTexture(new Rect(trailPos.x - trailS * 0.5f, trailPos.y - trailS * 0.5f, trailS, trailS), TutorialInputPromptTextures.GetSoftGlowTex());
            }

            // Capuchon du stick mobile + glyphe L
            Vector2 capC = wellC + guiOffset;
            float capS = wellS * 0.62f;
            GUI.color = new Color(capTint.r, capTint.g, capTint.b, alpha);
            GUI.DrawTexture(new Rect(capC.x - capS * 0.5f, capC.y - capS * 0.5f, capS, capS), TutorialInputPromptTextures.GetStickCapTex());
            DrawCenteredText(capC, 16f, 14f, "L", _smallGlyphStyle, new Color(ColCream.r, ColCream.g, ColCream.b, 0.92f * alpha));

            return (xWell + wellS) - area.x + 8f;
        }

        private static float DrawKeyboardMovePrompt(
            Rect area, Color accent, float alpha, float now, Vector2? worldHintDir)
        {
            KeyboardMoveLayout layout = CrimsonInputPrompt.ActiveKeyboardLayout;
            float ks = Mathf.Clamp(area.height * 0.47f, 15.5f, 20.0f);
            float gap = 2.0f;
            float clusterW = ks * 3f + gap * 2f;
            float clusterH = ks * 2f + gap;
            float topY = area.y + (area.height - clusterH) * 0.5f;

            // Etat live des touches directionnelles
            bool liveUp = Input.GetKey(KeyCode.Z) || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
            bool liveLeft = Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
            bool liveDown = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
            bool liveRight = Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
            bool anyLive = liveUp || liveLeft || liveDown || liveRight;

            float pUp = 0f, pLeft = 0f, pDown = 0f, pRight = 0f;
            if (anyLive)
            {
                pUp = liveUp ? 1f : 0f;
                pLeft = liveLeft ? 1f : 0f;
                pDown = liveDown ? 1f : 0f;
                pRight = liveRight ? 1f : 0f;
            }
            else if (worldHintDir.HasValue && worldHintDir.Value.sqrMagnitude > 0.01f)
            {
                Vector2 dir = worldHintDir.Value.normalized;
                float pulse = EvalPressEnvelope(now, 1.05f, 0f, out _);
                if (dir.y > 0.30f) pUp = pulse;
                if (dir.y < -0.30f) pDown = pulse;
                if (dir.x < -0.30f) pLeft = pulse;
                if (dir.x > 0.30f) pRight = pulse;
            }
            else
            {
                // Onde fluide horaire Haut -> Droite -> Bas -> Gauche
                float phase = Mathf.Repeat(now * 1.45f, 4f);
                pUp = EvalWaveSlot(phase, 0f);
                pRight = EvalWaveSlot(phase, 1f);
                pDown = EvalWaveSlot(phase, 2f);
                pLeft = EvalWaveSlot(phase, 3f);
            }

            bool useArrows = layout == KeyboardMoveLayout.Arrows;
            string lblUp = layout == KeyboardMoveLayout.QwertyWasd ? "W" : "Z";
            string lblLeft = layout == KeyboardMoveLayout.QwertyWasd ? "A" : "Q";
            const string lblDown = "S";
            const string lblRight = "D";

            Rect rUp = new Rect(area.x + ks + gap, topY, ks, ks);
            Rect rLeft = new Rect(area.x, topY + ks + gap, ks, ks);
            Rect rDown = new Rect(area.x + ks + gap, topY + ks + gap, ks, ks);
            Rect rRight = new Rect(area.x + (ks + gap) * 2f, topY + ks + gap, ks, ks);

            DrawMiniMoveKey(rUp, lblUp, useArrows, -90f, pUp, anyLive && liveUp, accent, alpha);
            DrawMiniMoveKey(rLeft, lblLeft, useArrows, 180f, pLeft, anyLive && liveLeft, accent, alpha);
            DrawMiniMoveKey(rDown, lblDown, useArrows, 90f, pDown, anyLive && liveDown, accent, alpha);
            DrawMiniMoveKey(rRight, lblRight, useArrows, 0f, pRight, anyLive && liveRight, accent, alpha);

            // Separateur + petite souris clic gauche en alternative
            float sepX = area.x + clusterW + 2f;
            float cy = area.y + area.height * 0.5f;
            DrawCenteredText(new Vector2(sepX + 4f, cy), 10f, 16f, "/", _sepStyle, new Color(0.75f, 0.66f, 0.80f, 0.65f * alpha));

            float mouseX = sepX + 9f;
            float mouseH = Mathf.Clamp(area.height * 0.84f, 24f, 34f);
            float mouseW = mouseH * (64f / 96f);
            Rect mouseArea = new Rect(mouseX, cy - mouseH * 0.5f, mouseW, mouseH);
            DrawMouseBodyAndClick(mouseArea, true, false, accent, alpha, now, Input.GetMouseButton(0), 0.35f);

            return (mouseX + mouseW) - area.x + 8f;
        }

        private static void DrawMiniMoveKey(
            Rect r, string label, bool isArrow, float arrowDeg, float press, bool isLive, Color accent, float alpha)
        {
            float drop = press * 1.8f;
            float squishY = 1f - press * 0.08f;
            float drawH = r.height * squishY;
            Rect drawR = new Rect(r.x, r.y + (r.height - drawH) + drop * 0.5f, r.width, drawH);

            Color hiCol = isLive ? ColEmerald : Color.Lerp(accent, ColGold, 0.55f);
            if (press > 0.10f)
            {
                float gs = r.width * 1.45f;
                Vector2 c = drawR.center;
                GUI.color = new Color(hiCol.r, hiCol.g, hiCol.b, 0.36f * press * alpha);
                GUI.DrawTexture(new Rect(c.x - gs * 0.5f, c.y - gs * 0.5f, gs, gs), TutorialInputPromptTextures.GetSoftGlowTex());
            }

            Color tint = Color.Lerp(ColKeyIdle, hiCol, press * 0.85f);
            GUI.color = new Color(tint.r, tint.g, tint.b, alpha);
            GUI.DrawTexture(drawR, TutorialInputPromptTextures.GetKeycapTex());

            Vector2 textC = new Vector2(drawR.center.x, drawR.center.y - 1.0f);
            Color fg = Color.Lerp(ColCream, new Color(0.10f, 0.06f, 0.14f, 1f), press * 0.85f);
            fg.a = alpha;

            if (isArrow)
            {
                float arrowS = r.width * 0.54f;
                DrawRotatedTexture(textC, arrowS, arrowS, arrowDeg, TutorialInputPromptTextures.GetDirArrowTex(), fg);
            }
            else
            {
                DrawCenteredText(textC, r.width, r.height, label, _smallGlyphStyle, fg);
            }
        }

        // =====================================================================
        // 2. OPEN GRIMOIRE : VIEW (XBOX/DECK) | TOUCHPAD (PS) | KEY B (KB)
        // =====================================================================

        private static float DrawOpenGrimoirePrompt(
            Rect area, InputPromptProfile profile, Color accent, float alpha, float now)
        {
            if (profile == InputPromptProfile.KeyboardMouse)
                return DrawSingleKeyActionPrompt(area, "B", KeyCode.B, accent, alpha, now);

            float cy = area.y + area.height * 0.5f;
            float miniH = Mathf.Clamp(area.height * 0.86f, 26f, 36f);
            float miniAspect = profile == InputPromptProfile.SteamDeck ? 1.88f : 1.66f;
            float miniW = miniH * miniAspect;

            Rect miniR = new Rect(area.x, cy - miniH * 0.5f, miniW, miniH);
            GamepadVectorDiagram.DrawMiniAnimatedGamepad(miniR, 16, alpha, profile);

            bool live = CrimsonGamepad.GetButton(PadButton.Select);
            float press = EvalLiveOrPulse(live, now, 1.30f, 0f, out float rippleT);

            float xZoom = miniR.xMax + 7f;
            if (profile == InputPromptProfile.PlayStation)
            {
                // Gros plan Pave Tactile DualSense avec barre LED pulsante et pression centrale
                float padW = Mathf.Clamp(area.height * 1.18f, 40f, 52f);
                float padH = padW * (64f / 112f);
                Vector2 c = new Vector2(xZoom + padW * 0.5f, cy);

                float scale = 1f - press * 0.08f;
                float dropY = press * 2.2f;
                float dw = padW * scale;
                float dh = padH * scale;
                Rect padR = new Rect(c.x - dw * 0.5f, c.y - dh * 0.5f + dropY, dw, dh);

                // Halo arriere + onde concentrique
                float ledPulse = 0.5f + 0.5f * Mathf.Sin(now * 5.2f);
                Color ledCol = Color.Lerp(ColPsCross, ColGold, 0.35f + 0.45f * press);
                DrawGlow(c, padW * 1.15f, ledCol, (0.20f + 0.30f * press) * alpha);
                DrawRipple(c, padH * 0.45f, padW * 0.92f, rippleT, ColGold, alpha);

                Color padTint = Color.Lerp(GameCatalog.Hex("#3a334d"), GameCatalog.Hex("#6e658e"), press * 0.65f);
                GUI.color = new Color(padTint.r, padTint.g, padTint.b, alpha);
                GUI.DrawTexture(padR, TutorialInputPromptTextures.GetPsTouchpadTex());

                GUI.color = new Color(ledCol.r, ledCol.g, ledCol.b, (0.65f + 0.35f * ledPulse) * alpha);
                GUI.DrawTexture(padR, TutorialInputPromptTextures.GetPsTouchpadLedTex());

                return (xZoom + padW) - area.x + 8f;
            }
            else
            {
                // Gros plan bouton View (Xbox & Steam Deck : icone SDF deux fenetres, ZERO texte [SEL])
                float btnS = Mathf.Clamp(area.height * 0.84f, 28f, 34f);
                Vector2 c = new Vector2(xZoom + btnS * 0.5f, cy);

                float scale = 1f - press * 0.10f;
                float dropY = press * 2.2f;
                float ds = btnS * scale;
                Vector2 dc = new Vector2(c.x, c.y + dropY);

                Color ringCol = Color.Lerp(accent, ColGold, 0.6f);
                DrawGlow(c, btnS * 1.45f, ringCol, (0.22f + 0.36f * press) * alpha);
                DrawRipple(c, btnS * 0.42f, btnS * 0.95f, rippleT, ColGold, alpha);

                Color bodyCol = profile == InputPromptProfile.SteamDeck
                    ? Color.Lerp(ColDeckBody, GameCatalog.Hex("#504a63"), press * 0.7f)
                    : Color.Lerp(GameCatalog.Hex("#2e2640"), GameCatalog.Hex("#60507c"), press * 0.75f);
                GUI.color = new Color(bodyCol.r, bodyCol.g, bodyCol.b, alpha);
                GUI.DrawTexture(new Rect(dc.x - ds * 0.5f, dc.y - ds * 0.5f, ds, ds), TutorialInputPromptTextures.GetFaceButtonTex());

                // Anneau dore autour du bouton View
                GUI.color = new Color(ColGold.r, ColGold.g, ColGold.b, (0.45f + 0.55f * press) * alpha);
                GUI.DrawTexture(new Rect(dc.x - ds * 0.52f, dc.y - ds * 0.52f, ds * 1.04f, ds * 1.04f), TutorialInputPromptTextures.GetRingTex());

                // Icone SDF pure deux fenetres superposees
                float iconS = ds * 0.58f;
                Color iconCol = Color.Lerp(ColCream, ColGold, press * 0.85f);
                GUI.color = new Color(iconCol.r, iconCol.g, iconCol.b, alpha);
                GUI.DrawTexture(new Rect(dc.x - iconS * 0.5f, dc.y - iconS * 0.5f - 0.5f, iconS, iconS), TutorialInputPromptTextures.GetViewWindowsTex());

                return (xZoom + btnS) - area.x + 8f;
            }
        }

        // =====================================================================
        // 3. DASH : ALTERNANCE PRIMAIRE / SECONDAIRE
        // =====================================================================

        private static float DrawDashPrompt(
            Rect area, InputPromptProfile profile, Color accent, float alpha, float now)
        {
            float cy = area.y + area.height * 0.5f;

            if (profile == InputPromptProfile.KeyboardMouse)
            {
                bool liveShift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                bool liveRmb = Input.GetMouseButton(1);
                float pShift = EvalLiveOrPulse(liveShift, now, 1.50f, 0.0f, out float rShift);
                float pRmb = EvalLiveOrPulse(liveRmb, now, 1.50f, 0.5f, out float rRmb);

                float keyW = Mathf.Clamp(area.height * 1.38f, 48f, 58f);
                float keyH = Mathf.Clamp(area.height * 0.76f, 24f, 30f);
                Rect keyR = new Rect(area.x, cy - keyH * 0.5f, keyW, keyH);
                DrawKeycapVisual(keyR, true, "SHIFT", pShift, rShift, liveShift, accent, alpha);

                float sepX = keyR.xMax + 3f;
                DrawCenteredText(new Vector2(sepX + 4f, cy), 10f, 16f, "/", _sepStyle, new Color(0.75f, 0.66f, 0.80f, 0.65f * alpha));

                float mouseX = sepX + 10f;
                float mouseH = Mathf.Clamp(area.height * 0.88f, 26f, 36f);
                float mouseW = mouseH * (64f / 96f);
                Rect mouseR = new Rect(mouseX, cy - mouseH * 0.5f, mouseW, mouseH);
                DrawMouseBodyAndClick(mouseR, false, true, accent, alpha, now, liveRmb, 0.5f, pRmb, rRmb);

                return (mouseX + mouseW) - area.x + 8f;
            }
            else
            {
                bool liveB = CrimsonGamepad.GetButton(PadButton.B);
                bool liveLb = CrimsonGamepad.GetButton(PadButton.LB);
                float pB = EvalLiveOrPulse(liveB, now, 1.50f, 0.0f, out float rB);
                float pLb = EvalLiveOrPulse(liveLb, now, 1.50f, 0.5f, out float rLb);

                float btnS = Mathf.Clamp(area.height * 0.82f, 28f, 34f);
                Vector2 btnC = new Vector2(area.x + btnS * 0.5f, cy);
                DrawFaceButtonVisual(btnC, btnS, FaceSlot.East, profile, pB, rB, liveB, accent, alpha);

                float sepX = area.x + btnS + 3f;
                DrawCenteredText(new Vector2(sepX + 4f, cy), 10f, 16f, "/", _sepStyle, new Color(0.75f, 0.66f, 0.80f, 0.65f * alpha));

                float bumpX = sepX + 10f;
                float bumpW = Mathf.Clamp(area.height * 1.02f, 36f, 44f);
                float bumpH = bumpW * (48f / 112f);
                string lbLabel = profile == InputPromptProfile.Xbox ? "LB" : "L1";
                DrawShoulderVisual(new Vector2(bumpX + bumpW * 0.5f, cy), bumpW, bumpH, false, lbLabel, pLb, rLb, liveLb, accent, alpha);

                return (bumpX + bumpW) - area.x + 8f;
            }
        }

        // =====================================================================
        // 4. BUMPERS (LB/RB | L1/R1), TRIGGERS (LT/RT | L2/R2), D-PAD CYCLE
        // =====================================================================

        private static float DrawShoulderPairPrompt(
            Rect area, InputPromptProfile profile, bool isTrigger, Color accent, float alpha, float now)
        {
            float cy = area.y + area.height * 0.5f;
            bool liveL = CrimsonGamepad.GetButton(isTrigger ? PadButton.LT : PadButton.LB);
            bool liveR = CrimsonGamepad.GetButton(isTrigger ? PadButton.RT : PadButton.RB);
            float pL = EvalLiveOrPulse(liveL, now, 1.40f, 0.0f, out float rL);
            float pR = EvalLiveOrPulse(liveR, now, 1.40f, 0.5f, out float rR);

            float w = isTrigger ? Mathf.Clamp(area.height * 0.88f, 30f, 38f) : Mathf.Clamp(area.height * 1.02f, 36f, 44f);
            float h = w * (isTrigger ? (56f / 84f) : (48f / 112f));
            bool isXbox = profile == InputPromptProfile.Xbox;
            string leftTxt = isTrigger ? (isXbox ? "LT" : "L2") : (isXbox ? "LB" : "L1");
            string rightTxt = isTrigger ? (isXbox ? "RT" : "R2") : (isXbox ? "RB" : "R1");

            float x1 = area.x;
            float x2 = x1 + w + 6f;
            DrawShoulderVisual(new Vector2(x1 + w * 0.5f, cy), w, h, isTrigger, leftTxt, pL, rL, liveL, accent, alpha);
            DrawShoulderVisual(new Vector2(x2 + w * 0.5f, cy), w, h, isTrigger, rightTxt, pR, rR, liveR, accent, alpha);
            return (x2 + w) - area.x + 8f;
        }

        private static float DrawDpadCyclePrompt(Rect area, Color accent, float alpha, float now)
        {
            float cy = area.y + area.height * 0.5f;
            bool liveL = CrimsonGamepad.GetButton(PadButton.DpadLeft);
            bool liveR = CrimsonGamepad.GetButton(PadButton.DpadRight);
            float pL = liveL ? 1f : EvalPressEnvelope(now, 1.40f, 0.0f, out _);
            float pR = liveR ? 1f : EvalPressEnvelope(now, 1.40f, 0.5f, out _);

            float arrowS = Mathf.Clamp(area.height * 0.34f, 10f, 14f);
            float dpadS = Mathf.Clamp(area.height * 0.90f, 30f, 38f);

            float leftArrowX = area.x + arrowS * 0.5f;
            Vector2 dpadC = new Vector2(area.x + arrowS + 4f + dpadS * 0.5f, cy);
            float rightArrowX = dpadC.x + dpadS * 0.5f + 4f + arrowS * 0.5f;

            // Bascule subtile de la croix vers le bras presse
            Vector2 tiltC = dpadC + new Vector2((pR - pL) * 1.8f, 0f);
            float any = Mathf.Max(pL, pR);
            if (any > 0.05f)
            {
                DrawGlow(tiltC, dpadS * 1.25f, accent, 0.34f * any * alpha);
            }

            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(new Rect(tiltC.x - dpadS * 0.5f, tiltC.y - dpadS * 0.5f, dpadS, dpadS), TutorialInputPromptTextures.GetDpadCrossTex());

            float armS = dpadS * 0.28f;
            float armOff = dpadS * 0.28f;
            Color hiCol = Color.Lerp(accent, ColGold, 0.45f);
            if (pL > 0.05f)
            {
                GUI.color = new Color(hiCol.r, hiCol.g, hiCol.b, 0.92f * pL * alpha);
                GUI.DrawTexture(new Rect(tiltC.x - armOff - armS * 0.5f, tiltC.y - armS * 0.5f, armS, armS), TutorialInputPromptTextures.GetDpadArmGlowTex());
            }
            if (pR > 0.05f)
            {
                GUI.color = new Color(hiCol.r, hiCol.g, hiCol.b, 0.92f * pR * alpha);
                GUI.DrawTexture(new Rect(tiltC.x + armOff - armS * 0.5f, tiltC.y - armS * 0.5f, armS, armS), TutorialInputPromptTextures.GetDpadArmGlowTex());
            }

            // Fleches directionnelles exterieures gauche / droite
            Color colL = Color.Lerp(new Color(0.75f, 0.68f, 0.84f, 1f), ColGold, pL);
            Color colR = Color.Lerp(new Color(0.75f, 0.68f, 0.84f, 1f), ColGold, pR);
            DrawRotatedTexture(new Vector2(leftArrowX - pL * 2.2f, cy), arrowS, arrowS, 180f, TutorialInputPromptTextures.GetDirArrowTex(), new Color(colL.r, colL.g, colL.b, (0.45f + 0.55f * pL) * alpha));
            DrawRotatedTexture(new Vector2(rightArrowX + pR * 2.2f, cy), arrowS, arrowS, 0f, TutorialInputPromptTextures.GetDirArrowTex(), new Color(colR.r, colR.g, colR.b, (0.45f + 0.55f * pR) * alpha));

            return (rightArrowX + arrowS * 0.5f) - area.x + 8f;
        }

        // =====================================================================
        // 5. ACTIONS SIMPLES (BOUTON FACADE / TOUCHE 3D / SOURIS)
        // =====================================================================

        private static float DrawFaceActionPrompt(
            Rect area, FaceSlot slot, PadButton padBtn, InputPromptProfile profile, Color accent, float alpha, float now, Color deckRingColor)
        {
            float cy = area.y + area.height * 0.5f;
            float btnS = Mathf.Clamp(area.height * 0.86f, 28f, 36f);
            Vector2 c = new Vector2(area.x + btnS * 0.5f + 2f, cy);

            bool live = CrimsonGamepad.GetButton(padBtn);
            float press = EvalLiveOrPulse(live, now, 1.25f, 0f, out float rippleT);

            Color ringCol = profile == InputPromptProfile.SteamDeck ? deckRingColor : accent;
            DrawFaceButtonVisual(c, btnS, slot, profile, press, rippleT, live, ringCol, alpha);
            return (c.x + btnS * 0.5f) - area.x + 8f;
        }

        private static float DrawSingleKeyActionPrompt(
            Rect area, string label, KeyCode key, Color accent, float alpha, float now)
        {
            float cy = area.y + area.height * 0.5f;
            float keyS = Mathf.Clamp(area.height * 0.84f, 28f, 34f);
            bool live = Input.GetKey(key);
            float press = EvalLiveOrPulse(live, now, 1.25f, 0f, out float rippleT);

            Rect r = new Rect(area.x + 2f, cy - keyS * 0.5f, keyS, keyS);
            DrawKeycapVisual(r, false, label, press, rippleT, live, accent, alpha);
            return (r.xMax) - area.x + 8f;
        }

        private static float DrawWideKeyActionPrompt(
            Rect area, string label, KeyCode key, Color accent, float alpha, float now, float targetW)
        {
            float cy = area.y + area.height * 0.5f;
            float keyH = Mathf.Clamp(area.height * 0.78f, 24f, 30f);
            float keyW = Mathf.Clamp(targetW, 54f, Mathf.Max(54f, area.width * 0.45f));
            bool live = Input.GetKey(key);
            float press = EvalLiveOrPulse(live, now, 1.25f, 0f, out float rippleT);

            Rect r = new Rect(area.x + 2f, cy - keyH * 0.5f, keyW, keyH);
            DrawKeycapVisual(r, true, label, press, rippleT, live, accent, alpha);
            return (r.xMax) - area.x + 8f;
        }

        private static float DrawMousePrompt(
            Rect area, bool pulseLeft, bool pulseRight, Color accent, float alpha, float now, bool live, float phaseOffset)
        {
            float cy = area.y + area.height * 0.5f;
            float mouseH = Mathf.Clamp(area.height * 0.92f, 28f, 38f);
            float mouseW = mouseH * (64f / 96f);
            Rect r = new Rect(area.x + 3f, cy - mouseH * 0.5f, mouseW, mouseH);
            DrawMouseBodyAndClick(r, pulseLeft, pulseRight, accent, alpha, now, live, phaseOffset);
            return (r.xMax) - area.x + 8f;
        }

        // =====================================================================
        // PRIMITIVES DE DESSIN ANIMEES
        // =====================================================================

        private static void DrawFaceButtonVisual(
            Vector2 center, float size, FaceSlot slot, InputPromptProfile profile,
            float press, float rippleT, bool isLive, Color accentRing, float alpha)
        {
            Color btnColor = GetFaceColor(slot, profile);
            Color fxColor = isLive ? ColEmerald : (profile == InputPromptProfile.SteamDeck ? accentRing : btnColor);

            DrawGlow(center, size * (1.28f + 0.25f * press), fxColor, (0.20f + 0.36f * press) * alpha);
            DrawRipple(center, size * 0.42f, size * 0.96f, rippleT, fxColor, alpha);

            float scale = 1f - press * 0.11f;
            float dropY = press * 2.4f;
            float ds = size * scale;
            Vector2 dc = new Vector2(center.x, center.y + dropY);

            Color bodyFill;
            if (profile == InputPromptProfile.PlayStation)
                bodyFill = Color.Lerp(ColPsBody, btnColor, 0.22f + 0.48f * press);
            else if (profile == InputPromptProfile.SteamDeck)
                bodyFill = Color.Lerp(ColDeckBody, Color.Lerp(ColDeckBody, accentRing, 0.45f), press);
            else
                bodyFill = Color.Lerp(btnColor * 0.85f, Color.Lerp(btnColor, Color.white, 0.38f), press);
            bodyFill.a = alpha;

            GUI.color = bodyFill;
            GUI.DrawTexture(new Rect(dc.x - ds * 0.5f, dc.y - ds * 0.5f, ds, ds), TutorialInputPromptTextures.GetFaceButtonTex());

            if (profile == InputPromptProfile.PlayStation)
            {
                Texture2D sym = GetPsSymbolTex(slot);
                float symS = ds * 0.58f;
                Color symCol = Color.Lerp(btnColor, Color.white, 0.25f + 0.65f * press);
                GUI.color = new Color(symCol.r, symCol.g, symCol.b, alpha);
                GUI.DrawTexture(new Rect(dc.x - symS * 0.5f, dc.y - symS * 0.5f - 0.5f, symS, symS), sym);
            }
            else if (profile == InputPromptProfile.SteamDeck)
            {
                // Anneau lumineux or/accent + lettre blanche gravee fidele au Steam Deck
                GUI.color = new Color(fxColor.r, fxColor.g, fxColor.b, (0.48f + 0.52f * press) * alpha);
                GUI.DrawTexture(new Rect(dc.x - ds * 0.52f, dc.y - ds * 0.52f, ds * 1.04f, ds * 1.04f), TutorialInputPromptTextures.GetRingTex());
                DrawCenteredText(new Vector2(dc.x, dc.y - 0.5f), ds, ds, GetFaceLetter(slot), _glyphStyle, new Color(1f, 1f, 1f, alpha));
            }
            else
            {
                Color txtCol = Color.Lerp(ColCream, Color.white, press);
                DrawCenteredText(new Vector2(dc.x, dc.y - 0.5f), ds, ds, GetFaceLetter(slot), _glyphStyle, new Color(txtCol.r, txtCol.g, txtCol.b, alpha));
            }
        }

        private static void DrawShoulderVisual(
            Vector2 center, float w, float h, bool isTrigger, string label,
            float press, float rippleT, bool isLive, Color accent, float alpha)
        {
            Color fxCol = isLive ? ColEmerald : Color.Lerp(accent, ColGold, 0.45f);
            DrawGlow(center, Mathf.Max(w, h) * 1.25f, fxCol, (0.14f + 0.34f * press) * alpha);
            DrawRipple(center, h * 0.42f, Mathf.Max(w, h) * 0.78f, rippleT, fxCol, alpha);

            float dropY = press * (isTrigger ? 3.2f : 2.6f);
            float scale = 1f - press * 0.07f;
            float dw = w * scale;
            float dh = h * scale;
            Vector2 dc = new Vector2(center.x, center.y + dropY);

            Color baseCol = isTrigger ? ColTriggerIdle : ColBumperIdle;
            Color fill = Color.Lerp(baseCol, fxCol, press * 0.85f);
            GUI.color = new Color(fill.r, fill.g, fill.b, alpha);
            Texture2D tex = isTrigger ? TutorialInputPromptTextures.GetPromptTriggerTex() : TutorialInputPromptTextures.GetPromptBumperTex();
            GUI.DrawTexture(new Rect(dc.x - dw * 0.5f, dc.y - dh * 0.5f, dw, dh), tex);

            Color fg = Color.Lerp(ColCream, new Color(0.10f, 0.06f, 0.14f, 1f), press * 0.78f);
            DrawCenteredText(new Vector2(dc.x, dc.y + (isTrigger ? -0.5f : 0.5f)), dw, dh, label, _smallGlyphStyle, new Color(fg.r, fg.g, fg.b, alpha));
        }

        private static void DrawKeycapVisual(
            Rect r, bool wide, string label, float press, float rippleT, bool isLive, Color accent, float alpha)
        {
            Color hiCol = isLive ? ColEmerald : Color.Lerp(accent, ColKeyHi, 0.55f);
            Vector2 c = r.center;

            DrawGlow(c, Mathf.Max(r.width, r.height) * 1.25f, hiCol, (0.16f + 0.34f * press) * alpha);
            DrawRipple(c, r.height * 0.42f, Mathf.Max(r.width, r.height) * 0.76f, rippleT, hiCol, alpha);

            // Compression verticale du socle 3D lors de l'enfoncement
            float drop = press * 2.2f;
            float squishY = 1f - press * 0.09f;
            float drawH = r.height * squishY;
            Rect drawR = new Rect(r.x, r.y + (r.height - drawH) + drop * 0.55f, r.width, drawH);

            Color tint = Color.Lerp(ColKeyIdle, hiCol, press * 0.85f);
            GUI.color = new Color(tint.r, tint.g, tint.b, alpha);
            Texture2D tex = wide ? TutorialInputPromptTextures.GetKeycapWideTex() : TutorialInputPromptTextures.GetKeycapTex();
            GUI.DrawTexture(drawR, tex);

            Color fg = Color.Lerp(ColCream, new Color(0.09f, 0.05f, 0.13f, 1f), press * 0.85f);
            GUIStyle st = wide && label.Length > 4 ? _smallGlyphStyle : _glyphStyle;
            DrawCenteredText(new Vector2(drawR.center.x, drawR.center.y - 1.5f), drawR.width, drawR.height, label, st, new Color(fg.r, fg.g, fg.b, alpha));
        }

        private static void DrawMouseBodyAndClick(
            Rect r, bool pulseLeft, bool pulseRight, Color accent, float alpha, float now, bool live, float phaseOffset,
            float? pressOverride = null, float? rippleOverride = null)
        {
            float press;
            float rippleT;
            if (pressOverride.HasValue)
            {
                press = pressOverride.Value;
                rippleT = rippleOverride ?? -1f;
            }
            else if (live)
            {
                press = 1f;
                rippleT = Mathf.Repeat(now * 1.8f, 1f);
            }
            else
            {
                press = EvalPressEnvelope(now, 1.30f, phaseOffset, out rippleT);
            }

            Color clickCol = live ? ColEmerald : Color.Lerp(accent, ColGold, 0.50f);
            float dropY = press * 1.4f;
            Rect drawR = new Rect(r.x, r.y + dropY, r.width, r.height);

            // Corps de la souris gothique
            GUI.color = new Color(ColMouseIdle.r, ColMouseIdle.g, ColMouseIdle.b, alpha);
            GUI.DrawTexture(drawR, TutorialInputPromptTextures.GetMouseBodyTex());

            // Zone bouton gauche ou droit illuminee + onde sur le bouton actif
            if (pulseLeft)
            {
                Vector2 btnPt = new Vector2(drawR.x + drawR.width * 0.28f, drawR.y + drawR.height * 0.24f);
                DrawGlow(btnPt, drawR.width * 1.15f, clickCol, (0.22f + 0.40f * press) * alpha);
                GUI.color = new Color(clickCol.r, clickCol.g, clickCol.b, (0.35f + 0.65f * press) * alpha);
                GUI.DrawTexture(drawR, TutorialInputPromptTextures.GetMouseLeftClickTex());
                DrawRipple(btnPt, drawR.width * 0.18f, drawR.width * 0.78f, rippleT, clickCol, alpha);
            }

            if (pulseRight)
            {
                Vector2 btnPt = new Vector2(drawR.x + drawR.width * 0.72f, drawR.y + drawR.height * 0.24f);
                DrawGlow(btnPt, drawR.width * 1.15f, clickCol, (0.22f + 0.40f * press) * alpha);
                GUI.color = new Color(clickCol.r, clickCol.g, clickCol.b, (0.35f + 0.65f * press) * alpha);
                GUI.DrawTexture(drawR, TutorialInputPromptTextures.GetMouseRightClickTex());
                DrawRipple(btnPt, drawR.width * 0.18f, drawR.width * 0.78f, rippleT, clickCol, alpha);
            }
        }

        // =====================================================================
        // UTILITAIRES MATHEMATIQUES, ROTATION & HALOS
        // =====================================================================

        private static float EvalLiveOrPulse(bool live, float now, float period, float phaseOffset, out float rippleT)
        {
            if (live)
            {
                rippleT = Mathf.Repeat(now * 1.8f, 1f);
                return 1f;
            }
            return EvalPressEnvelope(now, period, phaseOffset, out rippleT);
        }

        /// <summary>
        /// Enveloppe mecanique realiste d'appui bouton (enfoncement vif -> maintien bref -> relachement souple).
        /// </summary>
        private static float EvalPressEnvelope(float now, float period, float phaseOffset, out float rippleT)
        {
            float t = Mathf.Repeat(now / period + phaseOffset, 1f);
            rippleT = (t >= 0.10f && t < 0.56f) ? (t - 0.10f) / 0.46f : -1f;
            if (t < 0.10f) { float u = t / 0.10f; return u * u * (3f - 2f * u); }
            if (t < 0.28f) return 1f;
            if (t < 0.48f) { float u = (t - 0.28f) / 0.20f; return 1f - u * u * (3f - 2f * u); }
            return 0f;
        }

        /// <summary>
        /// Impulsion elastique aller-retour pour pousser le stick vers une cible precise.
        /// </summary>
        private static float EvalDirectionalPush(float now)
        {
            float t = Mathf.Repeat(now * 0.92f, 1f);
            if (t < 0.24f) { float inv = 1f - t / 0.24f; return Mathf.Clamp01(1f - inv * inv * inv); }
            if (t < 0.56f) return 1f;
            if (t < 0.80f) { float u = (t - 0.56f) / 0.24f; return 1f - u * u * (3f - 2f * u); }
            return 0f;
        }

        private static float EvalWaveSlot(float phase, float targetSlot)
        {
            float d = Mathf.Abs(phase - targetSlot);
            if (d > 2f) d = 4f - d;
            float v = Mathf.Clamp01(1f - d / 0.72f);
            return v * v * (3f - 2f * v);
        }

        private static void DrawGlow(Vector2 center, float size, Color col, float a)
        {
            if (a <= 0.005f) return;
            GUI.color = new Color(col.r, col.g, col.b, a);
            GUI.DrawTexture(new Rect(center.x - size * 0.5f, center.y - size * 0.5f, size, size), TutorialInputPromptTextures.GetSoftGlowTex());
        }

        private static void DrawRipple(Vector2 center, float minR, float maxR, float rippleT, Color col, float alpha)
        {
            if (rippleT < 0f || rippleT >= 1f) return;
            float ease = 1f - (1f - rippleT) * (1f - rippleT);
            float rad = Mathf.Lerp(minR, maxR, ease);
            float a = (1f - rippleT) * (1f - rippleT) * 0.82f * alpha;
            if (a <= 0.01f) return;
            GUI.color = new Color(col.r, col.g, col.b, a);
            GUI.DrawTexture(new Rect(center.x - rad, center.y - rad, rad * 2f, rad * 2f), TutorialInputPromptTextures.GetRingTex());
        }

        private static void DrawRotatedTexture(Vector2 center, float w, float h, float angleDeg, Texture2D tex, Color col)
        {
            Matrix4x4 savedMatrix = GUI.matrix;
            Color savedColor = GUI.color;
            GUIUtility.RotateAroundPivot(angleDeg, center);
            GUI.color = col;
            GUI.DrawTexture(new Rect(center.x - w * 0.5f, center.y - h * 0.5f, w, h), tex);
            GUI.color = savedColor;
            GUI.matrix = savedMatrix;
        }

        private static void DrawCenteredText(Vector2 center, float w, float h, string text, GUIStyle style, Color col)
        {
            Color savedColor = GUI.color;
            GUI.color = col;
            GUI.Label(new Rect(center.x - w * 0.5f, center.y - h * 0.5f, w, h), text, style);
            GUI.color = savedColor;
        }

        private static Color GetFaceColor(FaceSlot slot, InputPromptProfile profile)
        {
            if (profile == InputPromptProfile.PlayStation)
                return slot == FaceSlot.South ? ColPsCross : (slot == FaceSlot.East ? ColPsCircle : (slot == FaceSlot.West ? ColPsSquare : ColPsTriangle));
            return slot == FaceSlot.South ? ColXboxA : (slot == FaceSlot.East ? ColXboxB : (slot == FaceSlot.West ? ColXboxX : ColXboxY));
        }

        private static string GetFaceLetter(FaceSlot slot)
        {
            return slot == FaceSlot.South ? "A" : (slot == FaceSlot.East ? "B" : (slot == FaceSlot.West ? "X" : "Y"));
        }

        private static Texture2D GetPsSymbolTex(FaceSlot slot)
        {
            return slot == FaceSlot.South ? TutorialInputPromptTextures.GetPsCrossTex()
                 : (slot == FaceSlot.East ? TutorialInputPromptTextures.GetPsCircleTex()
                 : (slot == FaceSlot.West ? TutorialInputPromptTextures.GetPsSquareTex()
                 : TutorialInputPromptTextures.GetPsTriangleTex()));
        }
    }
}
