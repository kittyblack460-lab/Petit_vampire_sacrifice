using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // RENDU VISUEL DU TUTORIEL ("SHOW, DON'T TELL" : ICONES, FLECHES & SPOTLIGHTS)
        // =====================================================================
        private struct TutorialFlowNode
        {
            public string IconKey;
            public string Label;
            public Color Accent;
        }

        // Rects UI enregistres a chaque frame pour les spotlights pulsants
        private Rect _tutorialRectGrimoireBtn;
        private Rect _tutorialRectSacrificeSlot;
        private Rect _tutorialRectEternalTab;

        private bool _tutorialVisualStylesInit;
        private GUIStyle _tutorialFlowLabelStyle;
        private GUIStyle _tutorialArrowCharStyle;
        private GUIStyle _tutorialStepTagStyle;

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
                && !_showVictoryOverlay
                && !IsAscensionAnimActive();
        }

        private bool TutorialStepHasIconFlow(int step)
        {
            return step == 1 || step == 2 || step == 3 || step == 5 || step == 6 || step == 7 || step == 8;
        }

        private Rect GetTutorialOverlayRect()
        {
            if (!ShouldDrawTutorialOverlay())
                return Rect.zero;

            int step = Mathf.Clamp(_state.tutorialStep, 0, TutorialTotalSteps - 1);
            Rect dock = GetBottomDockRect();
            float slide = EaseOutCubic(Mathf.Clamp01(_tutorialStepAnimT));
            bool hasFlow = TutorialStepHasIconFlow(step);

            float shopW = GetDrawerWidth();
            float availW = Mathf.Lerp(UiW - 24f, Mathf.Max(280f, UiW - shopW - 26f), EaseOutCubic(_drawerAnimT));
            float targetW = hasFlow
                ? (_usingGamepad ? 410f : 386f)
                : (_usingGamepad ? 336f : 292f);
            float pillW = Mathf.Min(targetW, availW);
            float pillH = hasFlow
                ? (_usingGamepad ? 82f : 76f)
                : (_usingGamepad ? 48f : 42f);

            float cx = dock.x + dock.width * 0.5f;
            float px = Mathf.Clamp(cx - pillW * 0.5f, 12f, Mathf.Max(12f, UiW - shopW * EaseOutCubic(_drawerAnimT) - pillW - 14f));
            float py = dock.y - pillH - 12f + (1f - slide) * 14f;
            return new Rect(px, py, pillW, pillH);
        }

        private bool CanShowReplayNextButton(int step)
        {
            if (_state == null || !_state.tutorialStarterGiftsGranted) return false;
            if (step == 5 && !HasAffordableSexy() && !HasAffordableRepeatable()) return true;
            if (step == 6 && _state.blood < 1.0) return true;
            if (step == 7 && CrimsonBalance.CalcRunPrestigePoints(_state, true, false) < 1) return true;
            if (step == 8 && !HasAffordableMetaUpgrade()) return true;
            return false;
        }

        private void DrawTutorialOverlay()
        {
            if (!ShouldDrawTutorialOverlay())
                return;

            if (!_stylesInit) InitStyles();
            EnsureTutorialVisualStyles();

            int step = Mathf.Clamp(_state.tutorialStep, 0, TutorialTotalSteps - 1);
            GetTutorialBadge(step, out string iconKey, out string keyBadge, out string actionVerb, out Color accent, out int padHighlightMask);

            float slide = EaseOutCubic(Mathf.Clamp01(_tutorialStepAnimT));
            bool hasFlow = TutorialStepHasIconFlow(step);
            Rect r = GetTutorialOverlayRect();
            if (r.width <= 1f || r.height <= 1f) return;

            Color prev = GUI.color;
            float pulse = 0.70f + 0.30f * Mathf.Sin(Time.unscaledTime * 6f);

            // Halo subtil autour du panneau pour attirer l'oeil sans encombrer l'ecran
            GUI.color = new Color(accent.r, accent.g, accent.b, 0.14f * pulse * slide);
            GUI.DrawTexture(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), _whiteTex);

            GUI.color = new Color(1f, 1f, 1f, 0.97f * slide);
            GUI.Box(r, GUIContent.none, _panelStyle);

            // Liseret d'accent gauche pulsant
            GUI.color = new Color(accent.r, accent.g, accent.b, pulse * slide);
            GUI.DrawTexture(new Rect(r.x + 2f, r.y + 3f, 3f, r.height - 6f), _whiteTex);

            float actionRowY = r.y + 4f;
            float actionRowH = r.height - 12f;

            // Ligne 1 : Bandeau visuel d'icones [Icone] -> [Icone] (zero paragraphe)
            if (hasFlow)
            {
                Rect flowR = new Rect(r.x + 10f, r.y + 5f, r.width - 54f, 28f);
                DrawTutorialIconFlowStrip(step, flowR, accent, slide);

                // Fin separateur horizontal
                GUI.color = new Color(accent.r, accent.g, accent.b, 0.25f * slide);
                GUI.DrawTexture(new Rect(r.x + 10f, r.y + 34f, r.width - 20f, 1f), _whiteTex);

                actionRowY = r.y + 36f;
                actionRowH = r.yMax - 8f - actionRowY;
            }

            // Numero d'etape discret en haut a droite avant le bouton [x]
            GUI.color = new Color(0.84f, 0.76f, 0.86f, 0.75f * slide);
            GUI.Label(new Rect(r.xMax - 64f, r.y + 6f, 34f, 16f), $"{step + 1}/{TutorialTotalSteps}", _tutorialStepTagStyle);

            // Bouton discret [x] pour passer le tutoriel
            GUI.color = new Color(1f, 1f, 1f, 0.85f * slide);
            if (GUI.Button(new Rect(r.xMax - 27f, r.y + 6f, 21f, 20f), "x", _btnDarkStyle))
            {
                SkipTutorial();
                GUI.color = prev;
                return;
            }

            // Anti-blocage discret en mode Rejouer le tutoriel
            bool showReplayNext = CanShowReplayNextButton(step);
            float rightReserve = showReplayNext ? 56f : (hasFlow ? 10f : 32f);
            if (showReplayNext)
            {
                GUI.color = new Color(1f, 1f, 1f, 0.95f * slide);
                Rect nextR = new Rect(r.xMax - 52f, actionRowY + (actionRowH - 22f) * 0.5f, 44f, 22f);
                if (GUI.Button(nextR, "OK >", _btnGoldStyle))
                {
                    if (step >= TutorialTotalSteps - 1) CompleteTutorial();
                    else AdvanceTutorialStep(step + 1);
                    GUI.color = prev;
                    return;
                }
            }

            // Ligne 2 : Manette animee / Icone + Touche + Verbe ultra-court
            float textLeftX = r.x + 36f;
            if (_usingGamepad && padHighlightMask != 0)
            {
                float padH = Mathf.Min(34f, actionRowH + 2f);
                float padW = padH * (68f / 38f);
                GamepadVectorDiagram.DrawMiniAnimatedGamepad(
                    new Rect(r.x + 9f, actionRowY + (actionRowH - padH) * 0.5f, padW, padH),
                    padHighlightMask,
                    slide);
                textLeftX = r.x + 14f + padW;
            }
            else
            {
                DrawTutorialSpriteIcon(iconKey, new Rect(r.x + 11f, actionRowY + (actionRowH - 20f) * 0.5f, 20f, 20f), slide);
            }

            string line = string.IsNullOrEmpty(keyBadge) ? actionVerb : $"[{keyBadge}]  {actionVerb}";
            Rect textR = new Rect(textLeftX, actionRowY + (actionRowH - 22f) * 0.5f, Mathf.Max(60f, r.xMax - textLeftX - rightReserve), 22f);
            DrawShadowedLabel(textR, line, _boldStyle, new Color(accent.r, accent.g, accent.b, slide), 0.86f * slide);

            // Barre de progression fine en bas (jauge mouvement a l'etape 0, 9 segments ensuite)
            if (step == 0)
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
                float dotW = (r.width - 20f - dotGap * (TutorialTotalSteps - 1)) / TutorialTotalSteps;
                for (int i = 0; i < TutorialTotalSteps; i++)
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

            GUI.color = prev;
        }

        private void DrawTutorialIconFlowStrip(int step, Rect area, Color accent, float alpha)
        {
            TutorialFlowNode[] nodes = GetTutorialFlowNodes(step);
            if (nodes == null || nodes.Length == 0) return;

            float arrowW = 14f;
            float iconS = 20f;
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

                Rect icR = new Rect(nodeR.x + 4f, cy - iconS * 0.5f, iconS, iconS);
                DrawTutorialSpriteIcon(nodes[i].IconKey, icR, alpha);

                Rect lblR = new Rect(icR.xMax + 3f, nodeR.y, Mathf.Max(20f, nodeR.xMax - (icR.xMax + 5f)), nodeR.height);
                DrawShadowedLabel(
                    lblR,
                    nodes[i].Label,
                    _tutorialFlowLabelStyle,
                    new Color(nodes[i].Accent.r, nodes[i].Accent.g, nodes[i].Accent.b, alpha),
                    0.82f * alpha);

                // Fleche animee vers l'etape suivante
                if (i < nodes.Length - 1)
                {
                    float bounce = Mathf.Sin(Time.unscaledTime * 6f - i * 1.1f) * 1.8f;
                    GUI.color = new Color(accent.r, accent.g, accent.b, (0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 6f)) * alpha);
                    GUI.Label(new Rect(nodeR.xMax + bounce, nodeR.y, arrowW, nodeR.height), ">", _tutorialArrowCharStyle);
                }
            }
            GUI.color = prev;
        }

        private TutorialFlowNode[] GetTutorialFlowNodes(int step)
        {
            switch (step)
            {
                case 1:
                    return new[]
                    {
                        new TutorialFlowNode { IconKey = "heart", Label = CrimsonLoc.Pick("Approche", "Approach", "Acercate"), Accent = GameCatalog.Hex("#ff8095") },
                        new TutorialFlowNode { IconKey = "girl_sprite", Label = CrimsonLoc.Pick("Charme !", "Charmed!", "Encantada!"), Accent = GameCatalog.Hex("#fde047") }
                    };

                case 2:
                    return new[]
                    {
                        new TutorialFlowNode { IconKey = "girl_sprite", Label = CrimsonLoc.Pick("Meute", "Pack", "Chica"), Accent = GameCatalog.Hex("#ff8095") },
                        new TutorialFlowNode { IconKey = "sacrifice", Label = T("Autel"), Accent = GameCatalog.Hex("#f2cc72") },
                        new TutorialFlowNode { IconKey = "blood_anim", Label = "+50% " + T("Sang"), Accent = GameCatalog.Hex("#ff4563") }
                    };

                case 3:
                    return new[]
                    {
                        new TutorialFlowNode { IconKey = "blood_anim", Label = T("Sang"), Accent = GameCatalog.Hex("#ff4563") },
                        new TutorialFlowNode { IconKey = "grimoire", Label = CrimsonLoc.Pick("Pouvoirs", "Powers", "Poderes"), Accent = GameCatalog.Hex("#e8d5dc") },
                        new TutorialFlowNode { IconKey = "bat", Label = "Dash", Accent = GameCatalog.Hex("#c084fc") }
                    };

                case 5:
                    return new[]
                    {
                        new TutorialFlowNode { IconKey = "blood_anim", Label = T("Sang"), Accent = GameCatalog.Hex("#ff4563") },
                        new TutorialFlowNode { IconKey = "vampire_look", Label = T("LOOK"), Accent = GameCatalog.Hex("#fb7185") },
                        new TutorialFlowNode { IconKey = "star", Label = "+" + T("Charme"), Accent = GameCatalog.Hex("#fde047") }
                    };

                case 6:
                    return new[]
                    {
                        new TutorialFlowNode { IconKey = "morgana_sprite", Label = "Morgana", Accent = GameCatalog.Hex("#c084fc") },
                        new TutorialFlowNode { IconKey = "blood_anim", Label = T("Sang"), Accent = GameCatalog.Hex("#ff4563") },
                        new TutorialFlowNode { IconKey = "eternal_moon", Label = "5 " + T("SCEAUX"), Accent = GameCatalog.Hex("#e9d5ff") },
                        new TutorialFlowNode { IconKey = "boss", Label = CrimsonLoc.Pick("Boss", "Boss", "Jefes"), Accent = GameCatalog.Hex("#f2cc72") }
                    };

                case 7:
                    return new[]
                    {
                        new TutorialFlowNode { IconKey = "ascend", Label = CrimsonLoc.Pick("Toi-meme", "Yourself", "Tu mismo"), Accent = GameCatalog.Hex("#fb7185") },
                        new TutorialFlowNode { IconKey = "rose_anim", Label = "+2 " + T("Roses"), Accent = GameCatalog.Hex("#f2cc72") },
                        new TutorialFlowNode { IconKey = "crown", Label = CrimsonLoc.Pick("+Fort !", "Stronger!", "+Fuerte!"), Accent = GameCatalog.Hex("#fde047") }
                    };

                case 8:
                    return new[]
                    {
                        new TutorialFlowNode { IconKey = "rose_anim", Label = T("Roses"), Accent = GameCatalog.Hex("#f2cc72") },
                        new TutorialFlowNode { IconKey = "crown", Label = T("RELIQUES"), Accent = GameCatalog.Hex("#fde047") },
                        new TutorialFlowNode { IconKey = "star", Label = CrimsonLoc.Pick("A vie !", "Forever!", "Siempre!"), Accent = GameCatalog.Hex("#86efac") }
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
                Sprite sp = PixelSpriteFactory.GetVampireSprite(true, true, false, false, false, false, 0, 0);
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

        private void GetTutorialBadge(int step, out string iconKey, out string keyBadge, out string actionVerb, out Color accent, out int padHighlightMask)
        {
            string moveKb = CrimsonLoc.Pick("ZQSD", "WASD", "WASD");
            switch (step)
            {
                case 0:
                    iconKey = "boots";
                    keyBadge = _usingGamepad ? "STICK" : moveKb;
                    actionVerb = T("Bouger");
                    accent = GameCatalog.Hex("#f5e6e8");
                    padHighlightMask = 1;
                    break;

                case 1:
                    iconKey = "heart";
                    keyBadge = _usingGamepad ? "STICK" : moveKb;
                    actionVerb = CrimsonLoc.Pick("Approche 1 fille", "Approach 1 girl", "Acercate a 1 chica");
                    accent = GameCatalog.Hex("#ff8095");
                    padHighlightMask = 1;
                    break;

                case 2:
                    iconKey = "sacrifice";
                    if (GetTotalGirls() <= 0)
                    {
                        keyBadge = _usingGamepad ? "STICK" : moveKb;
                        actionVerb = CrimsonLoc.Pick("Charme 1 fille", "Charm 1 girl", "Encanta 1 chica");
                        accent = GameCatalog.Hex("#ff8095");
                        padHighlightMask = 1;
                    }
                    else
                    {
                        keyBadge = GetActionHint("sacrifice");
                        actionVerb = IsPlayerAtAltar()
                            ? T("Sacrifier") + " !"
                            : T("Autel") + " -> " + T("Sacrifier");
                        accent = GameCatalog.Hex("#f2cc72");
                        padHighlightMask = 8;
                    }
                    break;

                case 3:
                    iconKey = "bat";
                    if (_drawerOpen && _activeTab == GrimoireTabShop && _shopSubTab == 0)
                    {
                        keyBadge = _usingGamepad ? CrimsonGamepadLabels.Confirm() : "";
                        actionVerb = CrimsonLoc.Pick("Achete Dash", "Buy Dash", "Compra Dash") + $" ({GameCatalog.FormatNumber(BatDashUnlockCost)})";
                        padHighlightMask = 2;
                    }
                    else if (_state != null && _state.blood >= BatDashUnlockCost)
                    {
                        keyBadge = GetActionHint("grimoire");
                        actionVerb = CrimsonLoc.Pick("Grimoire -> Dash", "Grimoire -> Dash", "Grimorio -> Dash");
                        padHighlightMask = 16;
                    }
                    else
                    {
                        keyBadge = GetActionHint("sacrifice");
                        actionVerb = CrimsonLoc.Pick("Gagne Sang -> Dash", "Earn Blood -> Dash", "Gana Sangre -> Dash");
                        padHighlightMask = 8;
                    }
                    accent = GameCatalog.Hex("#c084fc");
                    break;

                case 4:
                    iconKey = "bat";
                    keyBadge = _usingGamepad ? GetActionHint("dash") : "SHIFT";
                    actionVerb = CrimsonLoc.Pick("Teste le Dash !", "Try Dash!", "Prueba el Dash!");
                    accent = GameCatalog.Hex("#c084fc");
                    padHighlightMask = 4;
                    break;

                case 5:
                    iconKey = "vampire_look";
                    if (_drawerOpen && _activeTab == GrimoireTabShop)
                    {
                        keyBadge = _usingGamepad ? CrimsonGamepadLabels.Confirm() : "";
                        actionVerb = _shopSubTab == 1
                            ? CrimsonLoc.Pick("Achete 1 Look !", "Buy 1 Look!", "Compra 1 Estilo!")
                            : CrimsonLoc.Pick("Onglet LOOK -> Achete", "LOOK Tab -> Buy", "Pestana ESTILO -> Compra");
                        padHighlightMask = 2;
                    }
                    else
                    {
                        keyBadge = GetActionHint("grimoire");
                        actionVerb = CrimsonLoc.Pick("Optimise ton Vampire", "Upgrade your Vampire", "Mejora tu Vampiro");
                        padHighlightMask = 16;
                    }
                    accent = GameCatalog.Hex("#fb7185");
                    break;

                case 6:
                    iconKey = "morgana_sprite";
                    if (_drawerOpen && _activeTab == GrimoireTabMoon)
                    {
                        keyBadge = _usingGamepad ? CrimsonGamepadLabels.Confirm() : "";
                        actionVerb = CrimsonLoc.Pick("Offre 25% a la Lune !", "Offer 25% to Moon!", "Ofrece 25% a la Luna!");
                        padHighlightMask = 2;
                    }
                    else if (Vector2.Distance(_playerPos, GetMorganaPos()) <= MerchantInteractRadius)
                    {
                        keyBadge = GetActionHint("interact");
                        actionVerb = CrimsonLoc.Pick("Parle a Morgana", "Talk to Morgana", "Habla con Morgana");
                        padHighlightMask = 2;
                    }
                    else
                    {
                        keyBadge = _usingGamepad ? "STICK" : moveKb;
                        actionVerb = CrimsonLoc.Pick("Va voir Morgana (Nord)", "Go to Morgana (North)", "Ve con Morgana (Norte)");
                        padHighlightMask = 1;
                    }
                    accent = GameCatalog.Hex("#c084fc");
                    break;

                case 7:
                    iconKey = "rose_anim";
                    if (_drawerOpen && _activeTab == GrimoireTabEternal && _prestigeSubTab == 0)
                    {
                        keyBadge = _usingGamepad ? CrimsonGamepadLabels.Confirm() : "";
                        actionVerb = CrimsonLoc.Pick("Clique SE SACRIFIER !", "Click SACRIFICE!", "Pulsa SACRIFICARSE!");
                        padHighlightMask = 2;
                    }
                    else if (_drawerOpen)
                    {
                        keyBadge = _usingGamepad ? CrimsonGamepadLabels.RightBumper() : "";
                        actionVerb = CrimsonLoc.Pick("Onglet ETERNEL -> Ascend", "ETERNAL Tab -> Ascend", "Pestana ETERNO -> Ascender");
                        padHighlightMask = 4;
                    }
                    else if (IsPlayerAtAltar())
                    {
                        keyBadge = GetActionHint("grimoire");
                        actionVerb = CrimsonLoc.Pick("Grimoire -> Se Sacrifier", "Grimoire -> Ascend", "Grimorio -> Ascender");
                        padHighlightMask = 16;
                    }
                    else
                    {
                        keyBadge = _usingGamepad ? "STICK" : moveKb;
                        actionVerb = CrimsonLoc.Pick("Autel -> Ascension", "Altar -> Ascension", "Altar -> Ascension");
                        padHighlightMask = 1;
                    }
                    accent = GameCatalog.Hex("#f2cc72");
                    break;

                default:
                    iconKey = "rose_anim";
                    if (_drawerOpen && _activeTab == GrimoireTabEternal && _prestigeSubTab == 0)
                    {
                        keyBadge = _usingGamepad ? CrimsonGamepadLabels.Confirm() : "";
                        actionVerb = CrimsonLoc.Pick("Achete 1 Relique (Roses) !", "Buy 1 Relic (Roses)!", "Compra 1 Reliquia (Rosas)!");
                        padHighlightMask = 2;
                    }
                    else
                    {
                        keyBadge = GetActionHint("grimoire");
                        actionVerb = CrimsonLoc.Pick("ETERNEL -> Reliques", "ETERNAL -> Relics", "ETERNO -> Reliquias");
                        padHighlightMask = 16;
                    }
                    accent = GameCatalog.Hex("#fde047");
                    break;
            }
        }

        // =====================================================================
        // SPOTLIGHTS PULSANTS SUR LE HUD & LES CARTES DU GRIMOIRE
        // =====================================================================
        private void DrawTutorialHudHighlights()
        {
            if (!ShouldDrawTutorialOverlay()) return;
            int step = Mathf.Clamp(_state.tutorialStep, 0, TutorialTotalSteps - 1);

            if (step == 2 && !_drawerOpen && IsPlayerAtAltar() && GetTotalGirls() > 0 && _tutorialRectSacrificeSlot.width > 4f)
            {
                DrawTutorialSpotlightFrame(_tutorialRectSacrificeSlot, GameCatalog.Hex("#fde047"), true, false);
                return;
            }

            bool wantGrimoireOpen =
                (step == 3 && !IsDashUnlocked() && _state.blood >= BatDashUnlockCost)
                || (step == 5 && (HasAffordableSexy() || HasAffordableRepeatable()))
                || (step == 7 && IsPlayerAtAltar())
                || (step == 8 && HasAffordableMetaUpgrade());

            if (wantGrimoireOpen && !_drawerOpen && _tutorialRectGrimoireBtn.width > 4f)
            {
                Color c = (step == 7 || step == 8) ? GameCatalog.Hex("#fde047") : GameCatalog.Hex("#ff8095");
                DrawTutorialSpotlightFrame(_tutorialRectGrimoireBtn, c, false, true);
                return;
            }

            if (_drawerOpen)
            {
                if ((step == 7 || step == 8) && _activeTab != GrimoireTabEternal && _tutorialRectEternalTab.width > 4f)
                {
                    DrawTutorialSpotlightFrame(_tutorialRectEternalTab, GameCatalog.Hex("#fde047"), true, false);
                }
            }
        }

        private bool IsTutorialHighlightUpgradeCard(string id, bool canBuy)
        {
            if (!ShouldDrawTutorialOverlay() || !canBuy || string.IsNullOrEmpty(id)) return false;
            int step = _state.tutorialStep;
            if (step == 3 && id == "bat_dash") return true;
            if (step == 5 && (id == "hair" || id == "eyes" || id == "rep_glamour")) return true;
            if (step == 8 && id.StartsWith("meta_")) return true;
            return false;
        }

        private bool IsTutorialHighlightMorganaOffer()
        {
            return ShouldDrawTutorialOverlay() && _state.tutorialStep == 6 && _activeTab == GrimoireTabMoon;
        }

        private bool IsTutorialHighlightAscendButton()
        {
            return ShouldDrawTutorialOverlay() && _state.tutorialStep == 7 && _activeTab == GrimoireTabEternal && _prestigeSubTab == 0;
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
