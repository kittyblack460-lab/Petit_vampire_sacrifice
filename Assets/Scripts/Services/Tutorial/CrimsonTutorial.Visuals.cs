using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // RENDU VISUEL DU TUTORIEL ("SHOW, DON'T TELL" : WIDGETS ANIMES & SPOTLIGHTS)
        // =====================================================================
        private struct TutorialFlowNode
        {
            public string IconKey;
            public string Label;
            public Color Accent;
        }

        private struct TutorialStepVisual
        {
            public TutorialPromptAction PromptAction;
            public string ActionVerb;
            public Vector2? WorldHintDir;
            public Color Accent;
            public string FallbackIconKey;
        }

        // Rects UI enregistres a chaque frame pour les spotlights pulsants
        private Rect _tutorialRectGrimoireBtn;
        private Rect _tutorialRectSacrificeSlot;
        private Rect _tutorialRectEternalTab;

        private bool _tutorialVisualStylesInit;
        private GUIStyle _tutorialFlowLabelStyle;
        private GUIStyle _tutorialArrowCharStyle;
        private GUIStyle _tutorialStepTagStyle;
        private GUIStyle _tutorialProfileTagStyle;

        private void EnsureTutorialVisualStyles()
        {
            if (_tutorialVisualStylesInit || !_stylesInit) return;
            _tutorialVisualStylesInit = true;

            _tutorialFlowLabelStyle = new GUIStyle(_keyStyle)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Clip,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            ApplyGothicFont(_tutorialFlowLabelStyle, _gothicBodyBoldFont, FontStyle.Bold);

            _tutorialArrowCharStyle = new GUIStyle(_keyStyle)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };

            _tutorialStepTagStyle = new GUIStyle(_keyStyle)
            {
                fontSize = 10,
                alignment = TextAnchor.MiddleRight,
                wordWrap = false,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };

            _tutorialProfileTagStyle = new GUIStyle(_keyStyle)
            {
                fontSize = 9,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
        }

        private void ResetTutorialFrameRects()
        {
            _tutorialRectGrimoireBtn = Rect.zero;
            _tutorialRectSacrificeSlot = Rect.zero;
            _tutorialRectEternalTab = Rect.zero;
        }

        private bool ShouldDrawTutorialOverlay()
        {
            return _state != null
                && !_state.tutorialCompleted
                && !_isDead
                && !_paused
                && !_showConfirmModal
                && !_showMapSelectorModal
                && !_showWardrobeModal
                && !_showVictoryOverlay
                && !IsVictorySequenceActive()
                && !IsAscensionAnimActive()
                && !IsMorganaOpeningVisitBlocking();
        }

        private bool TutorialStepHasIconFlow(int step)
        {
            return step >= (int)TutorialStep.CharmGirl && step < TutorialTotalSteps;
        }

        private bool TutorialStepHasMiniDiorama(int step)
        {
            return step == (int)TutorialStep.SacrificeAtAltar
                || step == (int)TutorialStep.AscendAtAltar;
        }

        private Rect GetTutorialOverlayRect()
        {
            if (!ShouldDrawTutorialOverlay())
                return Rect.zero;

            int step = ResolveTutorialStep(_state.tutorialStep);
            if (_touchMode) return GetTouchTutorialRect(TutorialStepHasMiniDiorama(step), false);
            Rect dock = GetBottomDockRect();
            float slide = EaseOutCubic(Mathf.Clamp01(_tutorialStepAnimT));
            bool hasDiorama = TutorialStepHasMiniDiorama(step);
            bool hasFlow = TutorialStepHasIconFlow(step);

            InputPromptProfile profile = CrimsonInputPrompt.Resolve(_usingGamepad, GamepadVectorDiagram.PreviewStyleMode);
            bool isPad = profile != InputPromptProfile.KeyboardMouse;

            float shopW = GetDrawerWidth();
            float drawerEase = EaseOutCubic(_drawerAnimT);
            float availW = Mathf.Lerp(HudSafeW - 24f, Mathf.Max(296f, HudSafeW - shopW - 26f), drawerEase);
            float targetW = hasDiorama
                ? (isPad ? 496f : 484f)
                : (hasFlow
                    ? (isPad ? 488f : 476f)
                    : (isPad ? 386f : 368f));
            float pillW = Mathf.Min(targetW, availW);
            float pillH = step == (int)TutorialStep.AscendAtAltar ? 166f : hasDiorama ? 148f : (hasFlow ? 94f : 64f);

            float cx = dock.x + dock.width * 0.5f;
            float minX = HudLeft + 12f;
            float maxX = Mathf.Max(minX, HudRight - shopW * drawerEase - pillW - 14f);
            float px = Mathf.Clamp(cx - pillW * 0.5f, minX, maxX);
            float py = dock.y - pillH - 12f + (1f - slide) * 14f;

            if (HasAnySuperPowerOwned())
            {
                Rect spRect = GetSuperPowersDockRect();
                Rect candidate = new Rect(px, py, pillW, pillH);
                if (spRect.width > 1f && spRect.Overlaps(candidate))
                    py = Mathf.Max(14f, spRect.y - pillH - 10f);
            }
            return new Rect(px, py, pillW, pillH);
        }

        private bool CanShowReplayNextButton(int step)
        {
            if (_state == null || !_state.tutorialStarterGiftsGranted) return false;
            if (step == (int)TutorialStep.UnlockDash && !IsDashUnlocked() && _state.blood < BatDashUnlockCost) return true;
            if (step == (int)TutorialStep.CharmKiss && !IsCharmPulseUnlocked() && _state.blood < CharmPulseUnlockCost) return true;
            if (step == (int)TutorialStep.ClimbTree && (_climbableTrees == null || _climbableTrees.Count == 0)) return true;
            if (step == (int)TutorialStep.UpgradeLook && !HasAffordableSexy() && !HasAffordableRepeatable()) return true;
            if (step == (int)TutorialStep.AscendAtAltar && CrimsonBalance.CalcRunPrestigePoints(_state, IsPlayerAtAltar(), false) < 1) return true;
            if (step == (int)TutorialStep.BuyRelic && !HasAffordableMetaUpgrade()) return true;
            return false;
        }

        private void DrawTutorialOverlay()
        {
            if (!ShouldDrawTutorialOverlay())
            {
                DrawTutorialContextTip();
                return;
            }

            if (!_stylesInit) InitStyles();
            EnsureTutorialVisualStyles();

            int step = ResolveTutorialStep(_state.tutorialStep);
            InputPromptProfile profile = CrimsonInputPrompt.Resolve(_usingGamepad, GamepadVectorDiagram.PreviewStyleMode);
            TutorialStepVisual vis = GetTutorialStepVisual(step, profile);

            float slide = EaseOutCubic(Mathf.Clamp01(_tutorialStepAnimT));
            bool hasDiorama = TutorialStepHasMiniDiorama(step);
            bool hasFlow = TutorialStepHasIconFlow(step);
            Rect r = GetTutorialOverlayRect();
            if (r.width <= 1f || r.height <= 1f) return;

            Color prev = GUI.color;
            Color accent = vis.Accent;
            float pulse = 0.70f + 0.30f * Mathf.Sin(Time.unscaledTime * 6f);

            // Halo subtil autour du panneau pour attirer l'oeil sans encombrer l'ecran
            GUI.color = new Color(accent.r, accent.g, accent.b, 0.14f * pulse * slide);
            GUI.DrawTexture(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), _whiteTex);

            GUI.color = new Color(1f, 1f, 1f, 0.97f * slide);
            GUI.Box(r, GUIContent.none, _panelStyle);

            // Liseret d'accent gauche pulsant
            GUI.color = new Color(accent.r, accent.g, accent.b, pulse * slide);
            GUI.DrawTexture(new Rect(r.x + 2f, r.y + 3f, 3f, r.height - 6f), _whiteTex);

            if (_touchMode)
            {
                DrawTouchTutorialStep(r, step, vis, slide, pulse);
                GUI.color = prev;
                return;
            }

            // Pastille profil detecte + numero d'etape + bouton discret [x] en haut a droite
            string profileTag = CrimsonInputPrompt.GetShortTag(profile);
            float closeX = r.xMax - 27f;
            float stepTagX = closeX - 36f;
            float profTagW = Mathf.Clamp(profileTag.Length * 6.2f + 10f, 32f, 56f);
            float profTagX = stepTagX - profTagW - 4f;

            Rect profPillR = new Rect(profTagX, r.y + 8f, profTagW, 15f);
            GUI.color = new Color(0.08f, 0.03f, 0.11f, 0.84f * slide);
            GUI.DrawTexture(profPillR, _whiteTex);
            GUI.color = new Color(accent.r, accent.g, accent.b, 0.45f * slide);
            GUI.DrawTexture(new Rect(profPillR.x, profPillR.yMax - 1f, profPillR.width, 1f), _whiteTex);
            GUI.color = new Color(0.90f, 0.84f, 0.92f, 0.86f * slide);
            GUI.Label(profPillR, profileTag, _tutorialProfileTagStyle);

            GUI.color = new Color(0.84f, 0.76f, 0.86f, 0.78f * slide);
            GUI.Label(new Rect(stepTagX, r.y + 7f, 33f, 16f), $"{step + 1}/{TutorialTotalSteps}", _tutorialStepTagStyle);

            GUI.color = new Color(1f, 1f, 1f, 0.85f * slide);
            if (GUI.Button(new Rect(closeX, r.y + 6f, 21f, 20f), "x", _btnDarkStyle))
            {
                SkipTutorial();
                GUI.color = prev;
                return;
            }

            float actionRowY = r.y + 6f;
            float actionRowH = 48f;

            // Ligne 1 : Mini-Diorama pixel-art anime (etapes Sacrifice & Ascension) OU Bandeau d'icones
            if (hasDiorama)
            {
                float hdrW = Mathf.Max(100f, profTagX - (r.x + 16f));
                Rect hdrIconR = new Rect(r.x + 10f, r.y + 6f, 16f, 16f);
                bool isAscend = step == (int)TutorialStep.AscendAtAltar;
                DrawTutorialSpriteIcon(isAscend ? "rose_anim" : "sacrifice", hdrIconR, slide);

                string hdrTitle = isAscend
                    ? CrimsonLoc.Pick("ASCENSION -> ROSES -> +FORT", "ASCEND -> ROSES -> +POWER", "ASCENSION -> ROSAS -> +PODER")
                    : CrimsonLoc.Pick("MEUTE -> AUTEL -> SANG", "PACK -> ALTAR -> BLOOD", "CHICAS -> ALTAR -> SANGRE");
                Rect hdrLblR = new Rect(hdrIconR.xMax + 5f, r.y + 5f, Mathf.Max(60f, hdrW - 22f), 18f);
                DrawShadowedLabel(hdrLblR, hdrTitle, _tutorialFlowLabelStyle, new Color(accent.r, accent.g, accent.b, slide), 0.84f * slide);

                Rect dioramaR = new Rect(r.x + 10f, r.y + 26f, r.width - 20f, 68f);
                DrawTutorialDiorama(dioramaR, isAscend, slide);

                // Fin separateur horizontal
                GUI.color = new Color(accent.r, accent.g, accent.b, 0.28f * slide);
                GUI.DrawTexture(new Rect(r.x + 10f, r.y + 96f, r.width - 20f, 1f), _whiteTex);

                actionRowY = r.y + 97f;
                if (isAscend)
                {
                    DrawTutorialAscensionRuleLine(new Rect(r.x + 18f, r.y + 98f, r.width - 34f, 17f), slide);
                    actionRowY += 18f;
                }
                actionRowH = Mathf.Max(42f, r.yMax - 8f - actionRowY);
            }
            else if (hasFlow)
            {
                float flowRight = Mathf.Max(r.x + 120f, profTagX - 6f);
                Rect flowR = new Rect(r.x + 10f, r.y + 5f, flowRight - (r.x + 10f), 28f);
                DrawTutorialIconFlowStrip(step, flowR, accent, slide);

                // Fin separateur horizontal
                GUI.color = new Color(accent.r, accent.g, accent.b, 0.25f * slide);
                GUI.DrawTexture(new Rect(r.x + 10f, r.y + 35f, r.width - 20f, 1f), _whiteTex);

                actionRowY = r.y + 37f;
                actionRowH = Mathf.Max(46f, r.yMax - 9f - actionRowY);
            }

            // Anti-blocage discret en mode Rejouer le tutoriel (souris + manette [Y] / clavier [ENTREE])
            bool showReplayNext = CanShowReplayNextButton(step);
            float nextBtnW = _usingGamepad ? 74f : 52f;
            float rightReserve = showReplayNext ? (nextBtnW + 12f) : (hasFlow ? 10f : (r.xMax - profTagX + 8f));
            if (showReplayNext)
            {
                GUI.color = new Color(1f, 1f, 1f, 0.95f * slide);
                Rect nextR = new Rect(r.xMax - nextBtnW - 8f, actionRowY + (actionRowH - 22f) * 0.5f, nextBtnW, 22f);
                string nextLbl = _usingGamepad ? $"[{CrimsonGamepadLabels.North()}] OK >" : "OK >";
                if (GUI.Button(nextR, nextLbl, _btnGoldStyle))
                {
                    if (step >= TutorialTotalSteps - 1) CompleteTutorial();
                    else AdvanceTutorialStep(step + 1);
                    GUI.color = prev;
                    return;
                }
            }

            // Ligne 2 : Widget vectoriel SDF anime + Verbe d'action court
            Rect promptArea = new Rect(r.x + 10f, actionRowY, Mathf.Min(164f, r.width * 0.44f), actionRowH);
            float usedW = TutorialInputPromptWidget.DrawAnimatedPrompt(
                promptArea,
                vis.PromptAction,
                profile,
                accent,
                slide,
                vis.WorldHintDir);

            float textLeftX;
            if (usedW > 1f)
            {
                textLeftX = promptArea.x + usedW + 8f;
            }
            else
            {
                DrawTutorialSpriteIcon(vis.FallbackIconKey, new Rect(r.x + 11f, actionRowY + (actionRowH - 22f) * 0.5f, 22f, 22f), slide);
                textLeftX = r.x + 38f;
            }

            Rect textR = new Rect(textLeftX, actionRowY + (actionRowH - 24f) * 0.5f, Mathf.Max(60f, r.xMax - textLeftX - rightReserve), 24f);
            GUI.color = Color.white; // sinon le texte herite de la transparence du separateur
            DrawShadowedLabel(textR, vis.ActionVerb, _boldStyle, new Color(accent.r, accent.g, accent.b, slide), 0.86f * slide);

            DrawTutorialProgress(r, step, TutorialTotalSteps, accent, slide, pulse);
            GUI.color = prev;
        }

        private void DrawTutorialDiorama(Rect dioramaR, bool isAscend, float slide)
        {
            bool hasKingRegalia = _state != null && _state.vampireKingUnlocked;
            VampireAppearance appearance = WardrobeCatalog.BuildAppearance(_state);
            bool hasHair = _state != null && _state.upgrades.Contains("hair");
            bool hasEyes = _state != null && _state.upgrades.Contains("eyes");
            bool hasFangs = _state != null && _state.upgrades.Contains("fangs");
            bool hasCape = _state != null && _state.upgrades.Contains("cape");
            bool hasRose = _state != null && _state.upgrades.Contains("rose");
            bool hasWings = _state != null && _state.upgrades.Contains("wings");
            if (isAscend)
            {
                TutorialMiniDioramaPainter.DrawAscensionDiorama(
                    dioramaR, _whiteTex, _boldStyle, _smallStyle, appearance,
                    hasHair, hasEyes, hasFangs, hasCape, hasRose, hasWings, hasKingRegalia, slide, _touchMode);
            }
            else
            {
                TutorialMiniDioramaPainter.DrawSacrificeDiorama(
                    dioramaR, _whiteTex, _boldStyle, _smallStyle, appearance,
                    hasHair, hasEyes, hasFangs, hasCape, hasRose, hasWings, hasKingRegalia, slide, _touchMode);
            }
        }

        private void DrawTutorialProgress(Rect r, int step, int totalSteps, Color accent, float slide, float pulse)
        {
            // Barre de progression fine en bas (jauge mouvement a l'etape 0, un segment par etape ensuite)
            if (step == (int)TutorialStep.Move)
            {
                float frac = Mathf.Clamp01(_tutorialMoveAccum / TutorialMoveTarget);
                Rect barR = new Rect(r.x + 10f, r.yMax - 6f, r.width - 20f, 3f);
                GUI.color = new Color(0.10f, 0.04f, 0.12f, 0.9f * slide);
                GUI.DrawTexture(barR, _whiteTex);
                GUI.color = new Color(accent.r, accent.g, accent.b, slide);
                GUI.DrawTexture(new Rect(barR.x, barR.y, barR.width * frac, barR.height), _whiteTex);
            }
            else
            {
                float dotGap = 4f;
                float dotW = (r.width - 20f - dotGap * (totalSteps - 1)) / totalSteps;
                for (int i = 0; i < totalSteps; i++)
                {
                    if (i < step)
                        GUI.color = new Color(0.95f, 0.80f, 0.45f, 0.95f * slide);
                    else if (i == step)
                        GUI.color = new Color(accent.r, accent.g, accent.b, pulse * slide);
                    else
                        GUI.color = new Color(0.26f, 0.16f, 0.28f, 0.75f * slide);

                    GUI.DrawTexture(new Rect(r.x + 10f + i * (dotW + dotGap), r.yMax - 5f, dotW, 2.5f), _whiteTex);
                }
            }
        }

        private void DrawTutorialIconFlowStrip(int step, Rect area, Color accent, float alpha)
        {
            TutorialFlowNode[] nodes = GetTutorialFlowNodes(step);
            DrawTutorialFlowNodesStrip(nodes, area, accent, alpha);
        }

        private void DrawTutorialFlowNodesStrip(TutorialFlowNode[] nodes, Rect area, Color accent, float alpha)
        {
            if (nodes == null || nodes.Length == 0) return;

            float arrowW = 13f;
            float iconS = 19f;
            float slotW = (area.width - arrowW * (nodes.Length - 1)) / nodes.Length;
            float cy = area.y + area.height * 0.5f;

            Color prev = GUI.color;
            for (int i = 0; i < nodes.Length; i++)
            {
                float sx = area.x + i * (slotW + arrowW);
                Rect nodeR = new Rect(sx, area.y + 1f, slotW, area.height - 2f);

                // Petite pilule sombre derriere chaque etape visuelle
                GUI.color = new Color(0.08f, 0.03f, 0.11f, 0.76f * alpha);
                GUI.DrawTexture(nodeR, _whiteTex);
                GUI.color = new Color(nodes[i].Accent.r, nodes[i].Accent.g, nodes[i].Accent.b, 0.55f * alpha);
                GUI.DrawTexture(new Rect(nodeR.x, nodeR.yMax - 1.5f, nodeR.width, 1.5f), _whiteTex);

                Rect icR = new Rect(nodeR.x + 3f, cy - iconS * 0.5f, iconS, iconS);
                DrawTutorialSpriteIcon(nodes[i].IconKey, icR, alpha);

                Rect lblR = new Rect(icR.xMax + 3f, nodeR.y, Mathf.Max(18f, nodeR.xMax - (icR.xMax + 4f)), nodeR.height);
                GUI.color = Color.white;
                DrawShadowedLabel(
                    lblR,
                    nodes[i].Label,
                    _tutorialFlowLabelStyle,
                    new Color(nodes[i].Accent.r, nodes[i].Accent.g, nodes[i].Accent.b, alpha),
                    0.82f * alpha);

                // Fleche animee vers l'etape suivante
                if (i < nodes.Length - 1)
                {
                    float bounce = Mathf.Sin(Time.unscaledTime * 6f - i * 1.1f) * 1.6f;
                    GUI.color = new Color(accent.r, accent.g, accent.b, (0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 6f)) * alpha);
                    GUI.Label(new Rect(nodeR.xMax + bounce, nodeR.y, arrowW, nodeR.height), ">", _tutorialArrowCharStyle);
                }
            }
            GUI.color = prev;
        }

        private TutorialFlowNode[] GetTutorialFlowNodes(int step)
        {
            switch ((TutorialStep)step)
            {
                case TutorialStep.CharmGirl:
                    return new[]
                    {
                        new TutorialFlowNode { IconKey = "heart", Label = CrimsonLoc.Pick("Approche", "Approach", "Acercate"), Accent = GameCatalog.Hex("#ff8095") },
                        new TutorialFlowNode { IconKey = "girl_sprite", Label = CrimsonLoc.Pick("Charme !", "Charmed!", "Encantada!"), Accent = GameCatalog.Hex("#fde047") }
                    };

                case TutorialStep.SacrificeAtAltar:
                    return new[]
                    {
                        new TutorialFlowNode { IconKey = "girl_sprite", Label = CrimsonLoc.Pick("Meute", "Pack", "Chica"), Accent = GameCatalog.Hex("#ff8095") },
                        new TutorialFlowNode { IconKey = "sacrifice", Label = T("Autel"), Accent = GameCatalog.Hex("#f2cc72") },
                        new TutorialFlowNode { IconKey = "blood_anim", Label = CrimsonLoc.Pick("+50% / Chasse", "+50% / Repels", "+50% / Aleja"), Accent = GameCatalog.Hex("#ff4563") }
                    };

                case TutorialStep.UnlockDash:
                    return new[]
                    {
                        new TutorialFlowNode { IconKey = "blood_anim", Label = T("Sang"), Accent = GameCatalog.Hex("#ff4563") },
                        new TutorialFlowNode { IconKey = "grimoire", Label = CrimsonLoc.Pick("Pouvoirs", "Powers", "Poderes"), Accent = GameCatalog.Hex("#e8d5dc") },
                        new TutorialFlowNode { IconKey = "bat", Label = "Dash", Accent = GameCatalog.Hex("#c084fc") }
                    };

                case TutorialStep.UseDash:
                    return new[]
                    {
                        new TutorialFlowNode { IconKey = "bat", Label = CrimsonLoc.Pick("Chauve-Souris", "Bat Form", "Murcielago"), Accent = GameCatalog.Hex("#c084fc") },
                        new TutorialFlowNode { IconKey = "shield", Label = CrimsonLoc.Pick("Invincible !", "Invincible!", "Invencible!"), Accent = GameCatalog.Hex("#fde047") }
                    };

                case TutorialStep.CharmKiss:
                    return new[]
                    {
                        new TutorialFlowNode { IconKey = "blood_anim", Label = T("Sang"), Accent = GameCatalog.Hex("#ff4563") },
                        new TutorialFlowNode { IconKey = "heart", Label = CrimsonLoc.Pick("Baiser", "Kiss", "Beso"), Accent = GameCatalog.Hex("#ff8095") },
                        new TutorialFlowNode { IconKey = "charm_plus", Label = CrimsonLoc.Pick("Onde Charme !", "Charm Wave!", "Onda Encanto!"), Accent = GameCatalog.Hex("#fde047") }
                    };

                case TutorialStep.ClimbTree:
                    return new[]
                    {
                        new TutorialFlowNode { IconKey = "tree_sprite", Label = CrimsonLoc.Pick("Arbre", "Tree", "Arbol"), Accent = GameCatalog.Hex("#34d399") },
                        new TutorialFlowNode { IconKey = "hourglass", Label = CrimsonLoc.Pick("Refuge 2s", "Refuge 2s", "Refugio 2s"), Accent = GameCatalog.Hex("#a7f3d0") },
                        new TutorialFlowNode { IconKey = "wolf", Label = CrimsonLoc.Pick("Ennemis fuient", "Foes flee", "Huyen"), Accent = GameCatalog.Hex("#fde047") }
                    };

                case TutorialStep.UpgradeLook:
                    return new[]
                    {
                        new TutorialFlowNode { IconKey = "blood_anim", Label = T("Sang"), Accent = GameCatalog.Hex("#ff4563") },
                        new TutorialFlowNode { IconKey = "vampire_look", Label = T("LOOK"), Accent = GameCatalog.Hex("#fb7185") },
                        new TutorialFlowNode { IconKey = "star", Label = "+" + T("Charme"), Accent = GameCatalog.Hex("#fde047") }
                    };

                case TutorialStep.AscendAtAltar:
                    return new[]
                    {
                        new TutorialFlowNode { IconKey = "threat", Label = CrimsonLoc.Pick("Mort = Perdu", "Death = Lost", "Muerte = Fin"), Accent = GameCatalog.Hex("#fb7185") },
                        new TutorialFlowNode { IconKey = "rose_anim", Label = CrimsonLoc.Pick("Ascension = +2 Roses", "Ascend = +2 Roses", "Ascender = +2 Rosas"), Accent = GameCatalog.Hex("#f2cc72") }
                    };

                case TutorialStep.BuyRelic:
                    return new[]
                    {
                        new TutorialFlowNode { IconKey = "rose_anim", Label = T("Roses"), Accent = GameCatalog.Hex("#f2cc72") },
                        new TutorialFlowNode { IconKey = "crown", Label = T("RELIQUES"), Accent = GameCatalog.Hex("#fde047") },
                        new TutorialFlowNode { IconKey = "blood_anim", Label = CrimsonLoc.Pick6("10T en 1 run", "10T in 1 run", "10T en 1 partida", "10T in 1 Lauf", "10T in 1 run", "10T em 1 partida"), Accent = GameCatalog.Hex("#86efac") }
                    };

                default:
                    return null;
            }
        }

        private void DrawTutorialSpriteIcon(string iconKey, Rect r, float alpha)
        {
            Color prev = GUI.color;
            if (iconKey == "blood_anim")
            {
                HudBloodDropPainter.DrawAnimatedBlood(r, _whiteTex, alpha, _bloodPopT, true, false, 0.2f);
                GUI.color = prev;
                return;
            }
            if (iconKey == "rose_anim")
            {
                HudEternalRosePainter.DrawAnimatedRose(r, _whiteTex, alpha, _rosesPopT, true, 0.25f);
                GUI.color = prev;
                return;
            }
            if (iconKey == "tree_sprite")
            {
                Sprite sp = EnvironmentSpriteAtlas.GetTreeSprite(0);
                if (sp != null && sp.texture != null)
                {
                    GUI.color = new Color(1f, 1f, 1f, alpha);
                    GUI.DrawTexture(r, sp.texture, ScaleMode.ScaleToFit);
                }
                GUI.color = prev;
                return;
            }
            if (iconKey == "morgana_sprite")
            {
                Sprite sp = MorganaMageSprite.GetSprite(Mathf.FloorToInt(Time.unscaledTime * 2f) & 1);
                if (sp != null && sp.texture != null)
                {
                    GUI.color = new Color(1f, 1f, 1f, alpha);
                    GUI.DrawTexture(r, sp.texture, ScaleMode.ScaleToFit);
                }
                GUI.color = prev;
                return;
            }
            if (iconKey == "girl_sprite" && GameCatalog.GirlTypes != null && GameCatalog.GirlTypes.Length > 0)
            {
                Sprite sp = PixelSpriteFactory.GetGirlSprite(GameCatalog.GirlTypes[0], true, 0, 0, 0);
                if (sp != null && sp.texture != null)
                {
                    GUI.color = new Color(1f, 1f, 1f, alpha);
                    GUI.DrawTexture(r, sp.texture, ScaleMode.ScaleToFit);
                }
                GUI.color = prev;
                return;
            }
            if (iconKey == "vampire_look")
            {
                bool hasKingRegalia = _state != null && _state.vampireKingUnlocked;
                VampireAppearance appearance = WardrobeCatalog.BuildAppearance(_state);
                bool hasGoldenGothic = appearance.OutfitId == "golden_gothic";
                bool showKingCrown = hasKingRegalia && appearance.ShowCrown;
                Sprite sp = VampireDressArt.GetPose(appearance, 0, true, false, 0f);
                if (sp == null) sp = PixelSpriteFactory.GetVampireSprite(
                    true, true, false, false, false, false, 0, 0, true,
                    showKingCrown, hasKingRegalia, hasGoldenGothic, appearance);
                if (sp != null && sp.texture != null)
                {
                    GUI.color = new Color(1f, 1f, 1f, alpha);
                    GUI.DrawTexture(r, sp.texture, ScaleMode.ScaleToFit);
                }
                GUI.color = prev;
                return;
            }

            Texture2D ic = ResolveProgressionIcon(iconKey);
            if (ic != null)
            {
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.DrawTexture(r, ic, ScaleMode.ScaleToFit);
            }
            GUI.color = prev;
        }

        private Vector2? ComputeTutorialWorldHintDir(Vector2? targetOpt)
        {
            if (!targetOpt.HasValue) return null;
            Vector2 d = targetOpt.Value - _playerPos;
            if (d.sqrMagnitude < 0.04f) return null;
            return d.normalized;
        }

        private TutorialStepVisual GetTutorialStepVisual(int step, InputPromptProfile profile)
        {
            bool isPad = profile != InputPromptProfile.KeyboardMouse;
            TutorialStepVisual vis = new TutorialStepVisual
            {
                PromptAction = TutorialPromptAction.None,
                ActionVerb = "",
                WorldHintDir = null,
                Accent = GameCatalog.Hex("#f5e6e8"),
                FallbackIconKey = "star"
            };

            switch ((TutorialStep)step)
            {
                case TutorialStep.Move:
                    vis.PromptAction = TutorialPromptAction.Move;
                    vis.ActionVerb = T("Bouger");
                    vis.Accent = GameCatalog.Hex("#f5e6e8");
                    vis.FallbackIconKey = "boots";
                    break;

                case TutorialStep.CharmGirl:
                    vis.PromptAction = TutorialPromptAction.Move;
                    vis.ActionVerb = CrimsonLoc.Pick("Approche 1 fille", "Approach 1 girl", "Acercate a 1 chica");
                    vis.WorldHintDir = ComputeTutorialWorldHintDir(FindNearestCharmableGirlPos());
                    vis.Accent = GameCatalog.Hex("#ff8095");
                    vis.FallbackIconKey = "heart";
                    break;

                case TutorialStep.SacrificeAtAltar:
                    vis.FallbackIconKey = "sacrifice";
                    if (GetTotalGirls() <= 0)
                    {
                        vis.PromptAction = TutorialPromptAction.Move;
                        vis.ActionVerb = CrimsonLoc.Pick("Charme 1 fille", "Charm 1 girl", "Encanta 1 chica");
                        vis.WorldHintDir = ComputeTutorialWorldHintDir(FindNearestCharmableGirlPos());
                        vis.Accent = GameCatalog.Hex("#ff8095");
                    }
                    else if (IsPlayerAtAltar())
                    {
                        vis.PromptAction = TutorialPromptAction.Sacrifice;
                        vis.ActionVerb = CrimsonLoc.Pick("Sacrifie a l'Autel !", "Sacrifice at Altar!", "Sacrifica en el Altar!");
                        vis.Accent = GameCatalog.Hex("#f2cc72");
                    }
                    else
                    {
                        vis.PromptAction = TutorialPromptAction.Move;
                        vis.ActionVerb = CrimsonLoc.Pick("Va a l'Autel (centre)", "Go to Altar (center)", "Ve al Altar (centro)");
                        vis.WorldHintDir = ComputeTutorialWorldHintDir(WorldConfig.AltarPos);
                        vis.Accent = GameCatalog.Hex("#f2cc72");
                    }
                    break;

                case TutorialStep.UnlockDash:
                    vis.FallbackIconKey = "bat";
                    vis.Accent = GameCatalog.Hex("#c084fc");
                    if (_drawerOpen && _activeTab == GrimoireTabShop && _shopSubTab == 0)
                    {
                        vis.PromptAction = TutorialPromptAction.Confirm;
                        vis.ActionVerb = CrimsonLoc.Pick("Achete Dash", "Buy Dash", "Compra Dash") + $" ({GameCatalog.FormatNumber(BatDashUnlockCost)})";
                    }
                    else if (_drawerOpen && _activeTab == GrimoireTabShop)
                    {
                        vis.PromptAction = TutorialPromptAction.SubTabSwitch;
                        vis.ActionVerb = CrimsonLoc.Pick("Onglet Pouvoirs -> Dash", "Powers Tab -> Dash", "Pestana Poderes -> Dash");
                    }
                    else if (_drawerOpen)
                    {
                        vis.PromptAction = TutorialPromptAction.TabSwitch;
                        vis.ActionVerb = CrimsonLoc.Pick("Onglet Boutique -> Dash", "Shop Tab -> Dash", "Pestana Tienda -> Dash");
                    }
                    else if (_state != null && _state.blood >= BatDashUnlockCost)
                    {
                        vis.PromptAction = TutorialPromptAction.OpenGrimoire;
                        vis.ActionVerb = CrimsonLoc.Pick("Grimoire -> Dash", "Grimoire -> Dash", "Grimorio -> Dash");
                    }
                    else
                    {
                        vis.PromptAction = TutorialPromptAction.Move;
                        vis.ActionVerb = CrimsonLoc.Pick("Autel -> Sang -> Dash", "Altar -> Blood -> Dash", "Altar -> Sangre -> Dash");
                        vis.WorldHintDir = ComputeTutorialWorldHintDir(GetTotalGirls() > 0 ? (Vector2?)WorldConfig.AltarPos : FindNearestCharmableGirlPos());
                    }
                    break;

                case TutorialStep.UseDash:
                    vis.PromptAction = TutorialPromptAction.Dash;
                    vis.ActionVerb = CrimsonLoc.Pick("Teste le Dash !", "Try Dash!", "Prueba el Dash!");
                    vis.Accent = GameCatalog.Hex("#c084fc");
                    vis.FallbackIconKey = "bat";
                    break;

                case TutorialStep.CharmKiss:
                    vis.FallbackIconKey = "charm_plus";
                    vis.Accent = GameCatalog.Hex("#ff8095");
                    if (!IsCharmPulseUnlocked())
                    {
                        if (_drawerOpen && _activeTab == GrimoireTabShop && _shopSubTab == 0)
                        {
                            vis.PromptAction = TutorialPromptAction.Confirm;
                            vis.ActionVerb = CrimsonLoc.Pick("Achete Baiser", "Buy Charm Kiss", "Compra Beso") + $" ({GameCatalog.FormatNumber(CharmPulseUnlockCost)})";
                        }
                        else if (_drawerOpen && _activeTab == GrimoireTabShop)
                        {
                            vis.PromptAction = TutorialPromptAction.SubTabSwitch;
                            vis.ActionVerb = CrimsonLoc.Pick("Onglet Pouvoirs -> Baiser", "Powers Tab -> Kiss", "Pestana Poderes -> Beso");
                        }
                        else if (_drawerOpen)
                        {
                            vis.PromptAction = TutorialPromptAction.TabSwitch;
                            vis.ActionVerb = CrimsonLoc.Pick("Onglet Boutique -> Baiser", "Shop Tab -> Kiss", "Pestana Tienda -> Beso");
                        }
                        else if (_state != null && _state.blood >= CharmPulseUnlockCost)
                        {
                            vis.PromptAction = TutorialPromptAction.OpenGrimoire;
                            vis.ActionVerb = CrimsonLoc.Pick("Grimoire -> Baiser", "Grimoire -> Charm Kiss", "Grimorio -> Beso");
                        }
                        else
                        {
                            vis.PromptAction = TutorialPromptAction.Move;
                            vis.ActionVerb = CrimsonLoc.Pick("Autel -> Sang -> Baiser", "Altar -> Blood -> Kiss", "Altar -> Sangre -> Beso");
                            vis.WorldHintDir = ComputeTutorialWorldHintDir(GetTotalGirls() > 0 ? (Vector2?)WorldConfig.AltarPos : FindNearestCharmableGirlPos());
                        }
                    }
                    else
                    {
                        vis.PromptAction = TutorialPromptAction.CharmKiss;
                        vis.ActionVerb = CrimsonLoc.Pick("Lance l'Onde de Charme !", "Cast Charm Wave!", "Lanza Onda de Encanto!");
                    }
                    break;

                case TutorialStep.ClimbTree:
                {
                    vis.FallbackIconKey = "tree_sprite";
                    vis.Accent = GameCatalog.Hex("#34d399");
                    ClimbableTreeNode nearestTree = FindNearestClimbableTree(_playerPos, 999f, out float treeDist);
                    if (nearestTree != null && treeDist <= TreeClimbInteractRadius)
                    {
                        vis.PromptAction = TutorialPromptAction.ClimbTree;
                        vis.ActionVerb = CrimsonLoc.Pick("Grimpe dans l'arbre !", "Climb the tree!", "Sube al arbol!");
                    }
                    else
                    {
                        vis.PromptAction = TutorialPromptAction.Move;
                        vis.ActionVerb = CrimsonLoc.Pick("Approche d'un arbre", "Approach a tree", "Acercate a un arbol");
                        vis.WorldHintDir = nearestTree != null ? ComputeTutorialWorldHintDir(nearestTree.Pos) : null;
                    }
                    break;
                }

                case TutorialStep.UpgradeLook:
                    vis.FallbackIconKey = "vampire_look";
                    vis.Accent = GameCatalog.Hex("#fb7185");
                    if (_drawerOpen && _activeTab == GrimoireTabShop && _shopSubTab == 1)
                    {
                        vis.PromptAction = TutorialPromptAction.Confirm;
                        vis.ActionVerb = CrimsonLoc.Pick("Achete 1 Look !", "Buy 1 Look!", "Compra 1 Estilo!");
                    }
                    else if (_drawerOpen && _activeTab == GrimoireTabShop)
                    {
                        vis.PromptAction = TutorialPromptAction.SubTabSwitch;
                        vis.ActionVerb = CrimsonLoc.Pick("Onglet LOOK -> Achete", "LOOK Tab -> Buy", "Pestana ESTILO -> Compra");
                    }
                    else if (_drawerOpen)
                    {
                        vis.PromptAction = TutorialPromptAction.TabSwitch;
                        vis.ActionVerb = CrimsonLoc.Pick("Onglet Boutique -> LOOK", "Shop Tab -> LOOK", "Pestana Tienda -> ESTILO");
                    }
                    else
                    {
                        vis.PromptAction = TutorialPromptAction.OpenGrimoire;
                        vis.ActionVerb = CrimsonLoc.Pick("Optimise ton Vampire", "Upgrade your Vampire", "Mejora tu Vampiro");
                    }
                    break;

                case TutorialStep.AscendAtAltar:
                    vis.FallbackIconKey = "rose_anim";
                    vis.Accent = GameCatalog.Hex("#f2cc72");
                    if (_drawerOpen && _activeTab == GrimoireTabEternal && _prestigeSubTab == 0)
                    {
                        vis.PromptAction = TutorialPromptAction.Confirm;
                        vis.ActionVerb = CrimsonLoc.Pick6("Valide ton Ascension !", "Confirm your Ascension!", "Confirma tu Ascension!", "Bestatige deinen Aufstieg!", "Conferma la tua Ascensione!", "Confirme sua Ascensao!");
                    }
                    else if (_drawerOpen)
                    {
                        vis.PromptAction = TutorialPromptAction.TabSwitch;
                        vis.ActionVerb = CrimsonLoc.Pick("Onglet ETERNEL -> Ascension", "ETERNAL Tab -> Ascend", "Pestana ETERNO -> Ascender");
                    }
                    else
                    {
                        vis.PromptAction = TutorialPromptAction.OpenGrimoire;
                        vis.ActionVerb = CrimsonLoc.Pick6("Grimoire -> Ascension", "Grimoire -> Ascend", "Grimorio -> Ascender", "Grimoire -> Aufstieg", "Grimorio -> Ascendi", "Grimorio -> Ascender");
                    }
                    break;

                default:
                    vis.FallbackIconKey = "rose_anim";
                    vis.Accent = GameCatalog.Hex("#fde047");
                    if (_drawerOpen && _activeTab == GrimoireTabEternal && _prestigeSubTab == 0)
                    {
                        vis.PromptAction = TutorialPromptAction.Confirm;
                        vis.ActionVerb = CrimsonLoc.Pick("Achete 1 Relique (Roses) !", "Buy 1 Relic (Roses)!", "Compra 1 Reliquia (Rosas)!");
                    }
                    else if (_drawerOpen)
                    {
                        vis.PromptAction = TutorialPromptAction.TabSwitch;
                        vis.ActionVerb = CrimsonLoc.Pick("Onglet ETERNEL -> Reliques", "ETERNAL Tab -> Relics", "Pestana ETERNO -> Reliquias");
                    }
                    else
                    {
                        vis.PromptAction = TutorialPromptAction.OpenGrimoire;
                        vis.ActionVerb = CrimsonLoc.Pick("ETERNEL -> Reliques", "ETERNAL -> Relics", "ETERNO -> Reliquias");
                    }
                    break;
            }

            return vis;
        }

        // =====================================================================
        // SPOTLIGHTS PULSANTS SUR LE HUD & LES CARTES DU GRIMOIRE
        // =====================================================================
        private void DrawTutorialHudHighlights()
        {
            if (!ShouldDrawTutorialOverlay()) return;
            int step = ResolveTutorialStep(_state.tutorialStep);

            bool wantGrimoireOpen =
                (step == (int)TutorialStep.UnlockDash && !IsDashUnlocked() && _state.blood >= BatDashUnlockCost)
                || (step == (int)TutorialStep.CharmKiss && !IsCharmPulseUnlocked() && _state.blood >= CharmPulseUnlockCost)
                || (step == (int)TutorialStep.UpgradeLook && (HasAffordableSexy() || HasAffordableRepeatable()))
                || step == (int)TutorialStep.AscendAtAltar
                || (step == (int)TutorialStep.BuyRelic && HasAffordableMetaUpgrade());

            if (wantGrimoireOpen && !_drawerOpen && _tutorialRectGrimoireBtn.width > 4f)
            {
                Color c = (step == (int)TutorialStep.AscendAtAltar || step == (int)TutorialStep.BuyRelic)
                    ? GameCatalog.Hex("#fde047")
                    : GameCatalog.Hex("#ff8095");
                DrawTutorialSpotlightFrame(_tutorialRectGrimoireBtn, c, false, true);
                return;
            }

            if (_drawerOpen)
            {
                if ((step == (int)TutorialStep.AscendAtAltar || step == (int)TutorialStep.BuyRelic)
                    && _activeTab != GrimoireTabEternal
                    && _tutorialRectEternalTab.width > 4f)
                {
                    DrawTutorialSpotlightFrame(_tutorialRectEternalTab, GameCatalog.Hex("#fde047"), true, false);
                }
            }
        }

        private bool IsTutorialHighlightUpgradeCard(string id, bool canBuy)
        {
            if (!ShouldDrawTutorialOverlay() || !canBuy || string.IsNullOrEmpty(id)) return false;
            int step = ResolveTutorialStep(_state.tutorialStep);
            if (step == (int)TutorialStep.UnlockDash && id == "bat_dash") return true;
            if (step == (int)TutorialStep.CharmKiss && !IsCharmPulseUnlocked() && id == "charm_pulse") return true;
            if (step == (int)TutorialStep.UpgradeLook && (id == "hair" || id == "eyes" || id == "rep_glamour")) return true;
            if (step == (int)TutorialStep.BuyRelic && id.StartsWith("meta_")) return true;
            return false;
        }

        private bool IsTutorialHighlightMorganaOffer()
        {
            return false;
        }

        private bool IsTutorialHighlightAscendButton()
        {
            return ShouldDrawTutorialOverlay()
                && _state.tutorialStep == (int)TutorialStep.AscendAtAltar
                && _activeTab == GrimoireTabEternal
                && _prestigeSubTab == 0;
        }

        private void DrawTutorialInlineHighlight(Rect cardR, Rect btnR)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            if (cardR.width <= 4f || cardR.height <= 4f) return;

            Color gold = GameCatalog.Hex("#fde047");
            DrawTutorialSpotlightFrame(cardR, gold, false, false);
            if (btnR.width > 4f && btnR.height > 4f)
                DrawTutorialPointerArrowLeft(btnR, gold);
        }

        private void DrawTutorialInlineButtonHighlight(Rect btnR, Color accent)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            if (btnR.width <= 4f || btnR.height <= 4f) return;

            DrawTutorialSpotlightFrame(btnR, accent, false, false);
        }

        private void DrawTutorialSpotlightFrame(Rect target, Color accent, bool arrowTop, bool arrowLeft)
        {
            if (_whiteTex == null) return;
            Color prev = GUI.color;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7.5f);
            float pad = 2f + pulse * 2.5f;

            // Halo exterieur
            GUI.color = new Color(accent.r, accent.g, accent.b, 0.16f + 0.16f * pulse);
            GUI.DrawTexture(new Rect(target.x - pad, target.y - pad, target.width + pad * 2f, target.height + pad * 2f), _whiteTex);

            // Cadre net 2px pulsant
            GUI.color = new Color(accent.r, accent.g, accent.b, 0.80f + 0.20f * pulse);
            GUI.DrawTexture(new Rect(target.x - 2f, target.y - 2f, target.width + 4f, 2f), _whiteTex);
            GUI.DrawTexture(new Rect(target.x - 2f, target.yMax, target.width + 4f, 2f), _whiteTex);
            GUI.DrawTexture(new Rect(target.x - 2f, target.y - 2f, 2f, target.height + 4f), _whiteTex);
            GUI.DrawTexture(new Rect(target.xMax, target.y - 2f, 2f, target.height + 4f), _whiteTex);

            if (arrowLeft)
                DrawTutorialPointerArrowLeft(target, accent);
            else if (arrowTop)
                DrawTutorialPointerArrowTop(target, accent);

            GUI.color = prev;
        }

        private void DrawTutorialPointerArrowLeft(Rect target, Color accent)
        {
            float bob = Mathf.Sin(Time.unscaledTime * 8.5f) * 3.5f;
            float tipX = target.x - 6f + bob;
            float cy = target.y + target.height * 0.5f;
            GUI.color = accent;
            // Petite fleche pixelisee ">>>" pointant vers la droite (sur le bouton cible)
            GUI.DrawTexture(new Rect(tipX - 11f, cy - 2f, 9f, 4f), _whiteTex);
            GUI.DrawTexture(new Rect(tipX - 5f, cy - 5f, 3f, 10f), _whiteTex);
            GUI.DrawTexture(new Rect(tipX - 2f, cy - 3f, 2f, 6f), _whiteTex);
            GUI.DrawTexture(new Rect(tipX, cy - 1f, 2f, 2f), _whiteTex);
        }

        private void DrawTutorialPointerArrowTop(Rect target, Color accent)
        {
            float bob = Mathf.Sin(Time.unscaledTime * 8.5f) * 3.5f;
            float cx = target.x + target.width * 0.5f;
            float tipY = target.y - 6f + bob;
            GUI.color = accent;
            // Petite fleche pixelisee pointant vers le bas (sur l'element cible)
            GUI.DrawTexture(new Rect(cx - 2f, tipY - 11f, 4f, 9f), _whiteTex);
            GUI.DrawTexture(new Rect(cx - 5f, tipY - 5f, 10f, 3f), _whiteTex);
            GUI.DrawTexture(new Rect(cx - 3f, tipY - 2f, 6f, 2f), _whiteTex);
            GUI.DrawTexture(new Rect(cx - 1f, tipY, 2f, 2f), _whiteTex);
        }
    }
}
