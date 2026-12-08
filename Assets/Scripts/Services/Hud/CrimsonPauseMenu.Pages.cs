using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private void DrawPauseMenu()
        {
            GUI.color = new Color(0f, 0f, 0f, 0.76f);
            GUI.DrawTexture(new Rect(0, 0, UiW, UiH), _whiteTex);
            GUI.color = Color.white;

            float maxW = UiW - 32f;
            float maxH = UiH - 32f;
            float targetW = _pausePage == PausePage.Main
                ? 420f
                : (_pausePage == PausePage.Help
                    ? (_pauseHelpTab == 0 ? 748f : 540f)
                    : (_pauseOptionsTab == 2 ? 644f : 596f));
            float targetH = _pausePage == PausePage.Main
                ? 514f
                : (_pausePage == PausePage.Help
                    ? (_pauseHelpTab == 0 ? 506f : 494f)
                    : (_pauseOptionsTab == 0 ? 452f : (_pauseOptionsTab == 1 ? 452f : (_pauseOptionsTab == 2 ? 498f : 396f))));
            float w = Mathf.Min(targetW, maxW);
            float h = Mathf.Min(targetH, maxH);
            Rect r = new Rect((UiW - w) * 0.5f, (UiH - h) * 0.5f, w, h);
            DrawSarcophagusPanel(r, showTopCrest: true, showCornerSkulls: true, showBotGem: true, showCross: false);

            GUIStyle titleStyle = new GUIStyle(_titleStyle) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
            string pageTitle = _pausePage == PausePage.Main
                ? T("PAUSE")
                : (_pausePage == PausePage.Help
                    ? CrimsonLoc.Pick("COMMANDES & AIDE", "CONTROLS & HELP", "CONTROLES Y AYUDA")
                    : T("OPTIONS"));
            GUI.Label(new Rect(r.x + 16f, r.y + 12f, w - 32f, 30f), pageTitle, titleStyle);

            // Filet dore discret sous le titre
            Color prev = GUI.color;
            GUI.color = new Color(0.95f, 0.80f, 0.45f, 0.35f);
            GUI.DrawTexture(new Rect(r.x + 24f, r.y + 46f, w - 48f, 1.5f), _whiteTex);
            GUI.color = prev;

            if (_pausePage == PausePage.Main)
                DrawPauseMainPage(r);
            else if (_pausePage == PausePage.Help)
                DrawPauseHelpPage(r);
            else
                DrawPauseOptionsPage(r);

            // Pied de page discret
            string footer;
            if (_usingGamepad)
            {
                string okBtn = CrimsonGamepadLabels.Confirm();
                string backBtn = CrimsonGamepadLabels.Cancel();
                string lbRb = $"{CrimsonGamepadLabels.LeftBumper()}/{CrimsonGamepadLabels.RightBumper()}";
                footer = _pausePage == PausePage.Main
                    ? CrimsonLoc.Pick(
                        $"[{okBtn}] Valider   [{backBtn}] Reprendre   [{CrimsonGamepadLabels.StartLong()}] Reprendre",
                        $"[{okBtn}] Confirm   [{backBtn}] Resume   [{CrimsonGamepadLabels.StartLong()}] Resume",
                        $"[{okBtn}] Aceptar   [{backBtn}] Reanudar   [{CrimsonGamepadLabels.StartLong()}] Reanudar")
                    : CrimsonLoc.Pick(
                        $"[{lbRb}] Onglet   [{okBtn}] Valider   [{backBtn}] Retour",
                        $"[{lbRb}] Tab   [{okBtn}] Confirm   [{backBtn}] Back",
                        $"[{lbRb}] Pestana   [{okBtn}] Aceptar   [{backBtn}] Volver");
            }
            else
            {
                footer = T("Echap / P : reprendre");
            }
            GUI.Label(new Rect(r.x + 16f, r.yMax - 22f, w - 32f, 18f), footer,
                new GUIStyle(_smallStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 11 });
        }

        private void DrawPauseSubTabs(Rect r, string idPrefix, int active, string label0, string label1, System.Action<int> onChange)
        {
            float padX = 24f;
            float gap = 8f;
            float y = r.y + 54f;
            float tabW = (r.width - padX * 2f - gap) * 0.5f;
            Rect r0 = new Rect(r.x + padX, y, tabW, 28f);
            Rect r1 = new Rect(r.x + padX + tabW + gap, y, tabW, 28f);

            if (DrawBloodyButton(idPrefix + "_0", r0, label0, active == 0 ? _tabActiveStyle : _tabInactiveStyle))
            {
                if (active != 0) onChange(0);
            }
            if (active == 0) DrawLandingStyleFocusGlow(r0, GameCatalog.Hex("#e11d48"), 0.70f);

            if (DrawBloodyButton(idPrefix + "_1", r1, label1, active == 1 ? _tabActiveStyle : _tabInactiveStyle))
            {
                if (active != 1) onChange(1);
            }
            if (active == 1) DrawLandingStyleFocusGlow(r1, GameCatalog.Hex("#e11d48"), 0.70f);
        }

        private void DrawPauseMainPage(Rect r)
        {
            // Statut de sauvegarde en direct sous le titre
            Color prevStatusCol = GUI.color;
            Rect statusR = new Rect(r.x + 20f, r.y + 50f, r.width - 40f, 18f);
            GUIStyle statusStyle = new GUIStyle(_smallStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 11 };
            if (_pauseSaveFeedbackTimer > 0f)
            {
                GUI.color = GameCatalog.Hex("#86efac");
                GUI.Label(statusR, CrimsonLoc.Pick(
                    "Partie sauvegardee ! Tu peux quitter sans rien perdre.",
                    "Game saved! You can stop playing safely.",
                    "Partida guardada! Puedes dejar de jugar sin perder nada."), statusStyle);
            }
            else if (CanSaveCurrentAliveRun() && _hasSavedThisSession)
            {
                int agoSec = Mathf.Max(0, Mathf.FloorToInt(Time.unscaledTime - _lastSaveUnscaledTime));
                string agoTxt = agoSec <= 2
                    ? CrimsonLoc.Pick("Sauvegarde a jour", "Save up to date", "Guardado al dia")
                    : CrimsonLoc.Pick(
                        $"Derniere sauvegarde : il y a {agoSec}s",
                        $"Last saved: {agoSec}s ago",
                        $"Ultimo guardado: hace {agoSec}s");
                GUI.color = new Color(0.84f, 0.76f, 0.80f, 0.86f);
                GUI.Label(statusR, agoTxt, statusStyle);
            }
            GUI.color = prevStatusCol;

            float bx = r.x + 42f;
            float bw = r.width - 84f;
            float y = r.y + 72f;
            float gap = 6f;
            float availH = (r.yMax - 30f) - y;
            float bh = Mathf.Clamp((availH - gap * 8f) / 9f, 29f, 36f);

            if (DrawPauseMenuButton("pm_resume", new Rect(bx, y, bw, bh), T("REPRENDRE"), _pauseFocusIdx == 0 ? _btnRedStyle : _btnDarkStyle, 0))
                SetPaused(false);
            y += bh + gap;

            bool canSave = CanSaveCurrentAliveRun();
            bool justSaved = _pauseSaveFeedbackTimer > 0f;
            string saveLbl = justSaved
                ? CrimsonLoc.Pick("PARTIE SAUVEGARDEE !", "GAME SAVED!", "PARTIDA GUARDADA!")
                : CrimsonLoc.Pick("SAUVEGARDER LA PARTIE", "SAVE GAME", "GUARDAR PARTIDA");
            Rect saveRect = new Rect(bx, y, bw, bh);
            if (canSave)
            {
                GUIStyle saveStyle = justSaved
                    ? _btnGoldStyle
                    : (_pauseFocusIdx == 1 ? _btnRedStyle : _btnDarkStyle);
                if (DrawPauseMenuButton("pm_save_game", saveRect, saveLbl, saveStyle, 1))
                    TriggerSaveFromPause();
            }
            else
            {
                Color prevS = GUI.color;
                GUI.color = new Color(0.55f, 0.48f, 0.56f, 0.42f);
                GUI.Box(saveRect, saveLbl, _btnDarkStyle);
                GUI.color = prevS;
            }
            y += bh + gap;

            int unseenWardrobe = GetWardrobeUnseenCount();
            string wardrobeLbl = unseenWardrobe > 0
                ? CrimsonLoc.Pick($"ARMOIRE (+{unseenWardrobe} NOUVEAU)", $"WARDROBE (+{unseenWardrobe} NEW)", $"ARMARIO (+{unseenWardrobe} NUEVO)")
                : CrimsonLoc.Pick("ARMOIRE DU CHATEAU", "CASTLE WARDROBE", "ARMARIO DEL CASTILLO");
            GUIStyle wardrobeStyle = _pauseFocusIdx == 2
                ? _btnRedStyle
                : (unseenWardrobe > 0 ? _btnGoldStyle : _btnDarkStyle);
            if (DrawPauseMenuButton("pm_wardrobe", new Rect(bx, y, bw, bh), wardrobeLbl, wardrobeStyle, 2))
            {
                SetPaused(false);
                OpenWardrobeModal(returnToPause: true);
            }
            y += bh + gap;

            string mapLbl = CrimsonLoc.Pick("CARTES (MODE TEST)", "MAPS (TEST MODE)", "MAPAS (MODO PRUEBA)");
            if (DrawPauseMenuButton("pm_maps", new Rect(bx, y, bw, bh), mapLbl, _pauseFocusIdx == 3 ? _btnRedStyle : _btnDarkStyle, 3))
            {
                SetPaused(false);
                OpenMapSelectorModal(returnToPause: true);
            }
            y += bh + gap;

            string helpLbl = CrimsonLoc.Pick("COMMANDES & AIDE", "CONTROLS & HELP", "CONTROLES Y AYUDA");
            if (DrawPauseMenuButton("pm_help", new Rect(bx, y, bw, bh), helpLbl, _pauseFocusIdx == 4 ? _btnRedStyle : _btnDarkStyle, 4))
            {
                _pausePage = PausePage.Help;
                _pauseHelpTab = 0;
                _pauseFocusIdx = 1;
                GamepadVectorDiagram.ResetAnimationState();
            }
            y += bh + gap;

            if (DrawPauseMenuButton("pm_options", new Rect(bx, y, bw, bh), T("OPTIONS"), _pauseFocusIdx == 5 ? _btnRedStyle : _btnDarkStyle, 5))
            {
                _pausePage = PausePage.Options;
                _pauseOptionsTab = 0;
                _pauseFocusIdx = 0;
            }
            y += bh + gap;

            string restartLbl = CrimsonLoc.Pick("RECOMMENCER LA RUN", "RESTART RUN", "REINICIAR PARTIDA");
            Rect restartRect = new Rect(bx, y, bw, bh);
            if (!_isDead)
            {
                if (DrawPauseMenuButton("pm_restart_run", restartRect, restartLbl, _pauseFocusIdx == 6 ? _btnRedStyle : _btnDarkStyle, 6))
                    TriggerRestartRunFromPause();
            }
            else
            {
                Color prevR = GUI.color;
                GUI.color = new Color(0.55f, 0.48f, 0.56f, 0.42f);
                GUI.Box(restartRect, restartLbl, _btnDarkStyle);
                GUI.color = prevR;
            }
            y += bh + gap;

            string menuLbl = CrimsonLoc.Pick("SAUVEGARDER & MENU", "SAVE & TITLE MENU", "GUARDAR Y MENU");
            Rect menuRect = new Rect(bx, y, bw, bh);
            if (canSave)
            {
                if (DrawPauseMenuButton("pm_save_menu", menuRect, menuLbl, _pauseFocusIdx == 7 ? _btnRedStyle : _btnDarkStyle, 7))
                    TriggerSaveAndReturnToMenuConfirm();
            }
            else
            {
                Color prevM = GUI.color;
                GUI.color = new Color(0.55f, 0.48f, 0.56f, 0.42f);
                GUI.Box(menuRect, menuLbl, _btnDarkStyle);
                GUI.color = prevM;
            }
            y += bh + gap;

            string quitLbl = canSave
                ? CrimsonLoc.Pick("SAUVEGARDER & QUITTER", "SAVE & QUIT", "GUARDAR Y SALIR")
                : T("QUITTER");
            if (DrawPauseMenuButton("pm_quit", new Rect(bx, y, bw, bh), quitLbl, _pauseFocusIdx == 8 ? _btnRedStyle : _btnDarkStyle, 8))
                TriggerQuitConfirm();
        }

        private void DrawPauseHelpPage(Rect r)
        {
            DrawPauseSubTabs(
                r,
                "phelp_tab",
                _pauseHelpTab,
                T("COMMANDES"),
                CrimsonLoc.Pick("GUIDE RAPIDE", "QUICK GUIDE", "GUIA RAPIDA"),
                next =>
                {
                    _pauseHelpTab = next;
                    _pauseFocusIdx = 0;
                    if (next == 0) GamepadVectorDiagram.ResetAnimationState();
                    _audio?.Play("click");
                });

            if (_pauseHelpTab == 0)
                DrawPauseControlsTab(r);
            else
                DrawPauseQuickGuideTab(r);
        }

        private void DrawPauseControlsTab(Rect r)
        {
            float x = r.x + 18f;
            float w = r.width - 36f;
            float y = r.y + 90f;

            Color prev = GUI.color;
            // Statut live de detection manette + selecteur de style SVG (Auto / Xbox / PS / Deck)
            Rect padBox = new Rect(x, y, w, 26f);
            GUI.Box(padBox, GUIContent.none, _cardStyle);
            string badge = CrimsonSteamDeck.GetPlatformBadge();
            string hapticsWord = CrimsonLoc.Pick("Haptique", "Haptics", "Haptica");
            string featureTag = CrimsonGamepad.HapticsSupported && CrimsonGamepad.LightSupported
                ? hapticsWord + " & LED"
                : (CrimsonGamepad.HapticsSupported ? hapticsWord : (CrimsonGamepad.LightSupported ? "LED" : ""));
            string platformTag = CrimsonGamepad.UsingNativeMacGC
                ? (!string.IsNullOrEmpty(featureTag) ? $" (macOS - {featureTag})" : " (macOS)")
                : (!string.IsNullOrEmpty(badge)
                    ? (!string.IsNullOrEmpty(featureTag) ? $" ({badge} - {featureTag})" : $" ({badge})")
                    : (!string.IsNullOrEmpty(featureTag) ? $" ({featureTag})" : ""));
            string padStatus = CrimsonGamepad.IsConnected
                ? CrimsonLoc.Pick(
                    $"Manette : {CrimsonGamepad.ConnectedName}{platformTag} — Appuie ou survole une commande",
                    $"Controller: {CrimsonGamepad.ConnectedName}{platformTag} — Press or hover any control",
                    $"Mando: {CrimsonGamepad.ConnectedName}{platformTag} — Pulsa o pasa sobre un control")
                : CrimsonLoc.Pick(
                    "Clavier & Manette — Appuie sur une touche ou survole une commande pour l'animer",
                    "Keyboard & Controller — Press any key or hover any control to animate it",
                    "Teclado y Mando — Pulsa una tecla o pasa sobre un control para animarlo");
            GUI.color = CrimsonGamepad.IsConnected ? GameCatalog.Hex("#86efac") : GameCatalog.Hex("#d8c2ce");
            GUI.Label(new Rect(padBox.x + 10f, padBox.y + 3f, padBox.width - 134f, 20f), padStatus, _smallStyle);

            string styleLbl;
            switch (GamepadVectorDiagram.PreviewStyleMode)
            {
                case 1: styleLbl = "SVG: XBOX"; break;
                case 2: styleLbl = "SVG: PS"; break;
                case 3: styleLbl = "SVG: DECK"; break;
                default: styleLbl = "AUTO: " + CrimsonInputPrompt.GetShortTag(GamepadVectorDiagram.ResolveGamepadProfile()); break;
            }
            string styleBtnLbl = _usingGamepad ? $"[{CrimsonGamepadLabels.North()}] {styleLbl}" : styleLbl;
            GUI.color = Color.white;
            if (GUI.Button(new Rect(padBox.xMax - 124f, padBox.y + 3f, 118f, 20f), styleBtnLbl, _btnDarkStyle))
            {
                GamepadVectorDiagram.PreviewStyleMode = (GamepadVectorDiagram.PreviewStyleMode + 1) % 4;
                _audio?.Play("click");
            }
            GUI.color = prev;

            // Schema manette SVG anime avec pieces mobiles, lignes vectorielles et test live
            float diagTop = y + 32f;
            float btnY = r.yMax - 64f;
            Rect diagramArea = new Rect(x, diagTop, w, Mathf.Max(236f, btnY - diagTop - 8f));
            GamepadVectorDiagram.DrawControlsDiagram(
                diagramArea,
                _whiteTex,
                _cardStyle,
                _boldStyle,
                _smallStyle,
                IsDashUnlocked(),
                BatDashUnlockCost,
                IsCharmPulseUnlocked(),
                CharmPulseUnlockCost);

            float halfW = (w - 12f) * 0.5f;
            if (DrawPauseMenuButton("pc_tuto", new Rect(x, btnY, halfW, 34f), T("REJOUER LE TUTORIEL"), _btnPurpleStyle, 0))
            {
                SetPaused(false);
                RestartTutorial();
            }
            if (DrawPauseMenuButton("pc_back", new Rect(x + halfW + 12f, btnY, halfW, 34f), T("RETOUR"), _btnDarkStyle, 1))
            {
                _pausePage = PausePage.Main;
                _pauseFocusIdx = 4;
            }
        }

        private static readonly string[,] QuickGuideEntries =
        {
            { "blood",        "Les 3 Monnaies",  "Sang (Boutique) | Charme (etudiantes) | Roses (Reliques perm.)" },
            { "altar",        "Autel Cramoisi",  "Sacrifice +50% Sang | Ascension volontaire = garde Reliques & Roses" },
            { "eternal_moon", "Objectif 10T",    "Remplis le curseur jusqu'a 10T Sang ! Mourir efface tout (Ascension avant !)" },
            { "hunter",       "Inquisition",     "Chasseur, Limier et Exorciste arrivent quand ta meute grossit" },
            { "wolf",         "Loup-Garou",      "Attire si tu gardes trop de Sang | Enrage pendant la Lune de Sang" },
            { "moon",         "Lune de Sang",    "Jauge pleine = x2 Sang et Vitesse pendant 18s" },
            { "pact",         "Pactes de Sang",  "Defis optionnels (+25% a +100% Roses) dans Eternel > Pactes" }
        };

        private void DrawPauseQuickGuideTab(Rect r)
        {
            float x = r.x + 22f;
            float w = r.width - 44f;
            float y = r.y + 92f;
            Color prev = GUI.color;

            for (int i = 0; i < QuickGuideEntries.GetLength(0); i++)
            {
                Rect rowR = new Rect(x, y, w, 42f);
                GUI.Box(rowR, GUIContent.none, _cardStyle);

                Texture2D ic = ResolveProgressionIcon(QuickGuideEntries[i, 0]);
                if (ic != null) GUI.DrawTexture(new Rect(x + 10f, y + 9f, 24f, 24f), ic);

                GUI.color = GameCatalog.Hex("#f2cc72");
                GUI.Label(new Rect(x + 42f, y + 3f, w - 50f, 18f), T(QuickGuideEntries[i, 1]), _boldStyle);
                GUI.color = GameCatalog.Hex("#e6d2da");
                GUI.Label(new Rect(x + 42f, y + 21f, w - 50f, 18f), T(QuickGuideEntries[i, 2]), _smallStyle);
                GUI.color = prev;
                y += 46f;
            }

            float btnY = r.yMax - 64f;
            string storyLbl = CrimsonLoc.Pick("REVOIR L'HISTOIRE", "REPLAY STORY", "VER HISTORIA");
            if (CanReplayVictoryInPause())
            {
                const float gap = 8f;
                float thirdW = (w - gap * 2f) / 3f;
                string victoryLbl = CrimsonLoc.Pick("REVOIR LA VICTOIRE", "REPLAY VICTORY", "VER VICTORIA");
                if (DrawPauseMenuButton("px_story", new Rect(x, btnY, thirdW, 34f), storyLbl, _btnPurpleStyle, 0))
                {
                    OpenStoryCinematic(true);
                }
                if (DrawPauseMenuButton("px_victory_story", new Rect(x + thirdW + gap, btnY, thirdW, 34f), victoryLbl, _btnGoldStyle, 1))
                {
                    OpenVictoryStoryCinematic(returnToPause: true, returnToVictoryOverlay: false, isReplay: true);
                }
                if (DrawPauseMenuButton("px_back", new Rect(x + (thirdW + gap) * 2f, btnY, thirdW, 34f), T("RETOUR"), _btnRedStyle, 2))
                {
                    _pausePage = PausePage.Main;
                    _pauseFocusIdx = 4;
                }
            }
            else
            {
                float halfW = (w - 12f) * 0.5f;
                if (DrawPauseMenuButton("px_story", new Rect(x, btnY, halfW, 34f), storyLbl, _btnPurpleStyle, 0))
                {
                    OpenStoryCinematic(true);
                }
                if (DrawPauseMenuButton("px_back", new Rect(x + halfW + 12f, btnY, halfW, 34f), T("RETOUR"), _btnRedStyle, 1))
                {
                    _pausePage = PausePage.Main;
                    _pauseFocusIdx = 4;
                }
            }
        }

        private void DrawPauseSubTabs4(
            Rect r,
            string idPrefix,
            int active,
            string label0,
            string label1,
            string label2,
            string label3,
            System.Action<int> onChange)
        {
            float padX = 20f;
            float gap = 6f;
            float y = r.y + 54f;
            float tabW = (r.width - padX * 2f - gap * 3f) / 4f;
            string[] labels = { label0, label1, label2, label3 };

            for (int i = 0; i < 4; i++)
            {
                Rect tabR = new Rect(r.x + padX + i * (tabW + gap), y, tabW, 28f);
                if (DrawBloodyButton(idPrefix + "_" + i, tabR, labels[i], active == i ? _tabActiveStyle : _tabInactiveStyle))
                {
                    if (active != i) onChange(i);
                }
                if (active == i) DrawLandingStyleFocusGlow(tabR, GameCatalog.Hex("#e11d48"), 0.70f);
            }
        }

        private void DrawPauseOptionsPage(Rect r)
        {
            DrawPauseSubTabs4(
                r,
                "popt_tab",
                _pauseOptionsTab,
                T("AUDIO"),
                T("AFFICHAGE & VFX"),
                CrimsonLoc.Pick("HDR & ECRAN", "HDR & DISPLAY", "HDR Y PANTALLA"),
                T("LANGUE & JEU"),
                next =>
                {
                    _pauseHdrCalibrationOpen = false;
                    _pauseOptionsTab = next;
                    _pauseFocusIdx = 0;
                    _audio?.Play("mystery_chime");
                });

            if (_pauseOptionsTab == 0)
                DrawPauseOptionsAudioTab(r);
            else if (_pauseOptionsTab == 1)
                DrawPauseOptionsDisplayVfxTab(r);
            else if (_pauseOptionsTab == 2)
                DrawPauseOptionsHdrDisplayTab(r);
            else
                DrawPauseOptionsLanguageGameTab(r);
        }

        private void DrawAudioSliderRow(
            Rect r,
            float x,
            float y,
            float lw,
            float cx,
            float cw,
            string idPrefix,
            string label,
            float currentVol,
            int focusIdx,
            System.Action onToggleMute,
            System.Action<float> onValueChanged)
        {
            Rect row = new Rect(x - 4f, y - 2f, r.width - 40f, 32f);
            DrawPauseFocusFrame(row, _pauseFocusIdx == focusIdx);
            GUI.Label(new Rect(x, y, lw, 28f), label, _boldStyle);

            bool active = currentVol > 0.001f;
            Rect muteR = new Rect(cx, y, 32f, 28f);
            if (DrawBloodyButton(idPrefix + "_mute", muteR, "", active ? _btnRedStyle : _btnDarkStyle))
            {
                _pauseFocusIdx = focusIdx;
                onToggleMute();
            }
            Texture2D icon = PixelSpriteFactory.GetUiIcon(active ? "sound_on" : "sound_off");
            if (icon != null)
            {
                Color prev = GUI.color;
                GUI.color = active ? Color.white : new Color(0.70f, 0.58f, 0.64f, 0.75f);
                GUI.DrawTexture(new Rect(muteR.x + 7f, muteR.y + 5f, 18f, 18f), icon);
                GUI.color = prev;
            }

            float sliderX = cx + 40f;
            float sliderW = Mathf.Max(60f, cw - 88f);
            float nv = GUI.HorizontalSlider(new Rect(sliderX, y + 8f, sliderW, 20f), currentVol, 0f, 1f);
            GUI.Label(new Rect(cx + cw - 44f, y, 44f, 28f), Mathf.RoundToInt(nv * 100f) + "%", _centerBoldStyle);
            if (!Mathf.Approximately(nv, currentVol))
            {
                _pauseFocusIdx = focusIdx;
                onValueChanged(nv);
            }
        }

        private void DrawPauseOptionsAudioTab(Rect r)
        {
            float x = r.x + 24f;
            float lw = 186f;
            float cx = x + lw;
            float cw = r.width - 48f - lw;
            float y = r.y + 96f;
            float btnY = r.yMax - 64f;
            float availForRows = btnY - y - 10f;
            float stepY = Mathf.Clamp((availForRows - 28f) / 5f, 32f, 40f);

            // 0. Son general (Master)
            DrawAudioSliderRow(
                r, x, y, lw, cx, cw,
                "po_master",
                T("Son general") + " [O]",
                _masterVolume,
                0,
                ToggleMasterMute,
                v => SetMasterVolumeSetting(v, false));

            // 1. Effets sonores (SFX)
            y += stepY;
            DrawAudioSliderRow(
                r, x, y, lw, cx, cw,
                "po_sfx",
                T("Effets sonores (SFX)"),
                _sfxVolume,
                1,
                ToggleSfxMute,
                v => SetSfxVolumeSetting(v, false));

            // 2. Musique
            y += stepY;
            DrawAudioSliderRow(
                r, x, y, lw, cx, cw,
                "po_music",
                T("Musique"),
                _musicVolume,
                2,
                ToggleMusicMute,
                SetMusicVolumeSetting);

            // 3. Alertes Ennemis (telegraphes audio Normal / Renforce +25%)
            y += stepY;
            GUI.Label(new Rect(x, y, lw, 28f), T("Alertes Ennemis"), _boldStyle);
            string alertLbl = _enemyAlertBoostEnabled ? T("Renforce (+25%)") : T("Normal");
            if (DrawPauseMenuButton("po_enemy_alerts", new Rect(cx, y, Mathf.Min(cw, 196f), 28f), alertLbl, _enemyAlertBoostEnabled ? _btnRedStyle : _btnDarkStyle, 3))
            {
                ToggleEnemyAlertBoostSetting(true);
            }

            // 4. Vibrations manette (haptique)
            y += stepY;
            GUI.Label(new Rect(x, y, lw, 28f), T("Vibrations"), _boldStyle);
            if (DrawPauseMenuButton("po_haptics", new Rect(cx, y, 116f, 28f), _hapticsEnabled ? T("OUI") : T("NON"), _hapticsEnabled ? _btnRedStyle : _btnDarkStyle, 4))
            {
                ToggleHapticsSetting();
            }

            // 5. Flag audio : Cascade ascendante lors des sacrifices
            y += stepY;
            bool sacrificeCascadeOn = SacrificeAudioCascade.Enabled;
            GUI.Label(
                new Rect(x, y, lw, 28f),
                CrimsonLoc.Pick6(
                    "Sacrifice ascendant",
                    "Rising sacrifice SFX",
                    "Sacrificio ascendente",
                    "Steigender Opfersound",
                    "Sacrificio ascendente",
                    "Sacrificio ascendente"),
                _boldStyle);
            if (DrawPauseMenuButton("po_sac_cascade", new Rect(cx, y, 116f, 28f), sacrificeCascadeOn ? T("OUI") : T("NON"), sacrificeCascadeOn ? _btnRedStyle : _btnDarkStyle, 5))
            {
                ToggleSacrificeDopamineAudioSetting(true);
            }

            // 6 & 7. Reinitialiser audio + Retour
            float totalW = r.width - 48f;
            float halfW = (totalW - 12f) * 0.5f;
            if (DrawPauseMenuButton("po_audio_reset", new Rect(x, btnY, halfW, 34f), T("Reinitialiser audio"), _btnDarkStyle, 6))
                ResetAudioSettingsToDefault();

            if (DrawPauseMenuButton("po_audio_back", new Rect(x + halfW + 12f, btnY, halfW, 34f), T("RETOUR"), _btnRedStyle, 7))
            {
                _pausePage = PausePage.Main;
                _pauseFocusIdx = 5;
            }
        }

        private void DrawStepperOptionRow(
            Rect r,
            float x,
            float y,
            float lw,
            float cx,
            float cw,
            string idPrefix,
            string label,
            string valueText,
            int focusIdx,
            bool interactive,
            System.Action<int> onStep)
        {
            Rect row = new Rect(x - 4f, y - 2f, r.width - 40f, 32f);
            DrawPauseFocusFrame(row, _pauseFocusIdx == focusIdx);
            GUI.Label(new Rect(x, y, lw, 28f), label, _boldStyle);

            if (!interactive)
            {
                Color prev = GUI.color;
                GUI.color = new Color(0.84f, 0.76f, 0.80f, 0.80f);
                GUI.Label(new Rect(cx, y, cw, 28f), valueText, _centerBoldStyle);
                GUI.color = prev;
                return;
            }

            if (DrawBloodyButton(idPrefix + "_prev", new Rect(cx, y, 32f, 28f), "<", _btnDarkStyle))
            {
                _pauseFocusIdx = focusIdx;
                onStep(-1);
            }
            GUI.Label(new Rect(cx + 34f, y, cw - 68f, 28f), valueText, _centerBoldStyle);
            if (DrawBloodyButton(idPrefix + "_next", new Rect(cx + cw - 32f, y, 32f, 28f), ">", _btnDarkStyle))
            {
                _pauseFocusIdx = focusIdx;
                onStep(1);
            }
        }

        private void DrawPauseOptionsDisplayVfxTab(Rect r)
        {
            float x = r.x + 24f;
            float lw = 186f;
            float cx = x + lw;
            float cw = r.width - 48f - lw;
            float y = r.y + 96f;
            float stepY = 40f;

            // 0. Resolution
            Vector2Int curRes = _resolutions.Count > 0
                ? _resolutions[Mathf.Clamp(_resIndex, 0, _resolutions.Count - 1)]
                : new Vector2Int(Screen.width, Screen.height);
#if UNITY_WEBGL && !UNITY_EDITOR
            DrawStepperOptionRow(
                r, x, y, lw, cx, cw,
                "pause_res",
                T("Resolution"),
                T("Gere par le navigateur"),
                0,
                false,
                null);
#else
            DrawStepperOptionRow(
                r, x, y, lw, cx, cw,
                "pause_res",
                T("Resolution"),
                FormatResolutionLabel(curRes),
                0,
                _resolutions.Count > 0,
                dir => AdjustOptionByStep(0, dir));
#endif

            // 1. Mode d'affichage (Plein ecran fenetre / Plein ecran / Fenetre)
            y += stepY;
            DrawStepperOptionRow(
                r, x, y, lw, cx, cw,
                "pause_dmode",
                T("Mode d'affichage"),
                GetDisplayModeLabel(),
                1,
                true,
                dir => AdjustOptionByStep(1, dir));

            // 2. Effets visuels (VFX)
            y += stepY;
            DrawStepperOptionRow(
                r, x, y, lw, cx, cw,
                "pause_vfx",
                T("Effets visuels (VFX)"),
                CrimsonVfxSettings.GetLevelLabel(),
                2,
                true,
                dir => AdjustOptionByStep(2, dir));

            // 3. Secousses & Flashs ecran
            y += stepY;
            bool shakeOn = CrimsonVfxSettings.ScreenShakeEnabled;
            GUI.Label(new Rect(x, y, lw, 28f), T("Secousses & Flashs"), _boldStyle);
            if (DrawPauseMenuButton("pause_shake", new Rect(cx, y, 116f, 28f), shakeOn ? T("OUI") : T("NON"), shakeOn ? _btnRedStyle : _btnDarkStyle, 3))
            {
                AdjustOptionByStep(3, 1);
            }

            // 4. Echelle UI (Steam Deck / ecrans portables / HiDPI)
            y += stepY;
            DrawStepperOptionRow(
                r, x, y, lw, cx, cw,
                "pause_uiscale",
                T("Echelle UI"),
                CrimsonSteamDeck.GetUiScaleLabel(),
                4,
                true,
                dir => AdjustOptionByStep(4, dir));

            // 5. Limite FPS
            y += stepY;
            DrawStepperOptionRow(
                r, x, y, lw, cx, cw,
                "pause_fps",
                T("Limite FPS"),
                CrimsonSteamDeck.GetFpsCapLabel(),
                5,
                true,
                dir => AdjustOptionByStep(5, dir));

            // 6. Retour
            if (DrawPauseMenuButton("po_disp_back", new Rect(r.x + (r.width - 190f) * 0.5f, r.yMax - 64f, 190f, 34f), T("RETOUR"), _btnRedStyle, 6))
            {
                _pausePage = PausePage.Main;
                _pauseFocusIdx = 5;
            }
        }

        private void DrawPauseOptionsLanguageGameTab(Rect r)
        {
            float x = r.x + 24f;
            float totalW = r.width - 48f;
            float y = r.y + 96f;

            // 0. Langue du jeu (grille 2 x 3 pour 6 langues)
            Rect langHeaderR = new Rect(x - 4f, y - 4f, totalW + 8f, 96f);
            DrawPauseFocusFrame(langHeaderR, _pauseFocusIdx == 0);
            GUI.Label(new Rect(x, y, totalW, 22f), T("Langue du jeu"), _boldStyle);

            string[] langs = CrimsonLoc.LanguageNames;
            const int cols = 3;
            float gapX = 8f;
            float gapY = 6f;
            float cellW = (totalW - gapX * (cols - 1)) / cols;
            float gridY = y + 26f;

            for (int i = 0; i < langs.Length; i++)
            {
                int rowIdx = i / cols;
                int colIdx = i % cols;
                Rect btnR = new Rect(x + colIdx * (cellW + gapX), gridY + rowIdx * (28f + gapY), cellW, 28f);
                string btnLabel = $"[{CrimsonLoc.GetLanguageCode(i)}] {langs[i]}";
                if (DrawBloodyButton("pause_lang_" + i, btnR, btnLabel, _language == i ? _btnRedStyle : _btnDarkStyle))
                {
                    _pauseFocusIdx = 0;
                    SetLanguageSetting(i);
                }
            }

            // 1. God Mode (Immortel)
            float godY = gridY + 74f;
            float lw = 210f;
            GUI.Label(
                new Rect(x, godY, lw, 28f),
                CrimsonLoc.Pick6(
                    "God Mode (Immortel)",
                    "God Mode (Immortal)",
                    "God Mode (Inmortal)",
                    "God Mode (Unsterblich)",
                    "God Mode (Immortale)",
                    "God Mode (Imortal)"),
                _boldStyle);
            if (DrawPauseMenuButton("po_god_mode", new Rect(x + lw, godY, 116f, 28f), _godModeEnabled ? T("OUI") : T("NON"), _godModeEnabled ? _btnGoldStyle : _btnDarkStyle, 1))
            {
                ToggleGodModeSetting();
            }
            Color prevGodHint = GUI.color;
            GUI.color = _godModeEnabled ? GameCatalog.Hex("#fde68a") : new Color(0.84f, 0.76f, 0.80f, 0.75f);
            GUI.Label(
                new Rect(x + lw + 126f, godY + 4f, Mathf.Max(40f, totalW - lw - 126f), 22f),
                CrimsonLoc.Pick6(
                    "Invincible aux ennemis & pieges",
                    "Invincible to enemies & traps",
                    "Invencible ante enemigos y trampas",
                    "Unbesiegbar gegen Feinde & Fallen",
                    "Invincibile a nemici e trappole",
                    "Invencivel a inimigos e armadilhas"),
                _smallStyle);
            GUI.color = prevGodHint;

            // 2. Flag de test : Rose Scellee & Varehim
            float testY = godY + 38f;
            GUI.Label(new Rect(x, testY, lw, 28f), CrimsonLoc.Pick("Test : Rose & Varehim", "Test: Rose & Varehim", "Test: Rosa y Varehim"), _boldStyle);
            if (DrawPauseMenuButton("po_teddy_varehim", new Rect(x + lw, testY, 116f, 28f), _teddyVarehimTestEnabled ? T("OUI") : T("NON"), _teddyVarehimTestEnabled ? _btnRedStyle : _btnDarkStyle, 2))
            {
                ToggleTeddyVarehimTestFlag();
            }

            // 3 & 4. Effacer progression + Retour
            float btnY = r.yMax - 64f;
            float halfW = (totalW - 12f) * 0.5f;
            if (DrawPauseMenuButton("pause_erase", new Rect(x, btnY, halfW, 34f), T("EFFACER PROGRESSION"), _btnDarkStyle, 3))
                TriggerEraseConfirm();

            if (DrawPauseMenuButton("po_lang_back", new Rect(x + halfW + 12f, btnY, halfW, 34f), T("RETOUR"), _btnRedStyle, 4))
            {
                _pausePage = PausePage.Main;
                _pauseFocusIdx = 5;
            }
        }
    }
}
