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
                : (_pausePage == PausePage.Help && _pauseHelpTab == 0 ? 748f : 540f);
            float targetH = _pausePage == PausePage.Main
                ? 474f
                : (_pausePage == PausePage.Help
                    ? (_pauseHelpTab == 0 ? 506f : 494f)
                    : (_pauseOptionsTab == 0 ? 450f : 334f));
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
            float gap = 7f;
            float availH = (r.yMax - 30f) - y;
            float bh = Mathf.Clamp((availH - gap * 7f) / 8f, 30f, 38f);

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

            string mapLbl = CrimsonLoc.Pick("CARTES (MODE TEST)", "MAPS (TEST MODE)", "MAPAS (MODO PRUEBA)");
            if (DrawPauseMenuButton("pm_maps", new Rect(bx, y, bw, bh), mapLbl, _pauseFocusIdx == 2 ? _btnRedStyle : _btnDarkStyle, 2))
            {
                SetPaused(false);
                OpenMapSelectorModal();
            }
            y += bh + gap;

            string helpLbl = CrimsonLoc.Pick("COMMANDES & AIDE", "CONTROLS & HELP", "CONTROLES Y AYUDA");
            if (DrawPauseMenuButton("pm_help", new Rect(bx, y, bw, bh), helpLbl, _pauseFocusIdx == 3 ? _btnRedStyle : _btnDarkStyle, 3))
            {
                _pausePage = PausePage.Help;
                _pauseHelpTab = 0;
                _pauseFocusIdx = 0;
                GamepadVectorDiagram.ResetAnimationState();
            }
            y += bh + gap;

            if (DrawPauseMenuButton("pm_options", new Rect(bx, y, bw, bh), T("OPTIONS"), _pauseFocusIdx == 4 ? _btnRedStyle : _btnDarkStyle, 4))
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
                if (DrawPauseMenuButton("pm_restart_run", restartRect, restartLbl, _pauseFocusIdx == 5 ? _btnRedStyle : _btnDarkStyle, 5))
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
                if (DrawPauseMenuButton("pm_save_menu", menuRect, menuLbl, _pauseFocusIdx == 6 ? _btnRedStyle : _btnDarkStyle, 6))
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
            if (DrawPauseMenuButton("pm_quit", new Rect(bx, y, bw, bh), quitLbl, _pauseFocusIdx == 7 ? _btnRedStyle : _btnDarkStyle, 7))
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
            // Statut live de detection manette + selecteur de style SVG (Auto / Xbox / PS)
            Rect padBox = new Rect(x, y, w, 26f);
            GUI.Box(padBox, GUIContent.none, _cardStyle);
            string badge = CrimsonSteamDeck.GetPlatformBadge();
            string platformTag = CrimsonGamepad.UsingNativeMacGC
                ? (CrimsonGamepad.HapticsSupported ? " (macOS - Haptique)" : " (macOS)")
                : (!string.IsNullOrEmpty(badge) ? $" ({badge})" : "");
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
            GUI.Label(new Rect(padBox.x + 10f, padBox.y + 3f, padBox.width - 122f, 20f), padStatus, _smallStyle);

            string styleLbl = GamepadVectorDiagram.PreviewStyleMode == 0
                ? (GamepadVectorDiagram.ResolvePlayStationStyle() ? "SVG: PS" : "SVG: XBOX")
                : (GamepadVectorDiagram.PreviewStyleMode == 1 ? "SVG: XBOX" : "SVG: PS");
            GUI.color = Color.white;
            if (GUI.Button(new Rect(padBox.xMax - 104f, padBox.y + 3f, 98f, 20f), styleLbl, _btnDarkStyle))
            {
                GamepadVectorDiagram.PreviewStyleMode = (GamepadVectorDiagram.PreviewStyleMode + 1) % 3;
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
                _pauseFocusIdx = 3;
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
                    _pauseFocusIdx = 3;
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
                    _pauseFocusIdx = 3;
                }
            }
        }

        private void DrawPauseOptionsPage(Rect r)
        {
            DrawPauseSubTabs(
                r,
                "popt_tab",
                _pauseOptionsTab,
                CrimsonLoc.Pick("AUDIO & JEU", "AUDIO & GAME", "AUDIO Y JUEGO"),
                CrimsonLoc.Pick("AFFICHAGE", "DISPLAY", "PANTALLA"),
                next =>
                {
                    _pauseOptionsTab = next;
                    _pauseFocusIdx = 0;
                    _audio?.Play("click");
                });

            if (_pauseOptionsTab == 0)
                DrawPauseOptionsAudioGameTab(r);
            else
                DrawPauseOptionsDisplayTab(r);
        }

        private void DrawPauseOptionsAudioGameTab(Rect r)
        {
            float x = r.x + 24f;
            float lw = 168f;
            float cx = x + lw;
            float cw = r.width - 48f - lw;
            float y = r.y + 96f;
            float stepY = 40f;

            // 0. Volume global
            Rect volRow = new Rect(x - 4f, y - 2f, r.width - 40f, 32f);
            DrawPauseFocusFrame(volRow, _pauseFocusIdx == 0);
            GUI.Label(new Rect(x, y, lw, 28f), CrimsonLoc.Pick("Volume global", "Master volume", "Volumen global"), _boldStyle);
            float nv = GUI.HorizontalSlider(new Rect(cx, y + 8f, cw - 48f, 20f), _masterVolume, 0f, 1f);
            GUI.Label(new Rect(cx + cw - 42f, y, 42f, 28f), Mathf.RoundToInt(nv * 100f) + "%", _boldStyle);
            if (!Mathf.Approximately(nv, _masterVolume))
            {
                _pauseFocusIdx = 0;
                _masterVolume = nv;
                AudioListener.volume = nv;
                PlayerPrefs.SetFloat(PrefVolume, nv);
            }

            // 1. Volume SFX (bruitages & ambiance)
            y += stepY;
            Rect sfxRow = new Rect(x - 4f, y - 2f, r.width - 40f, 32f);
            DrawPauseFocusFrame(sfxRow, _pauseFocusIdx == 1);
            GUI.Label(new Rect(x, y, lw, 28f), CrimsonLoc.Pick("Volume SFX", "SFX volume", "Volumen SFX"), _boldStyle);
            float nsfx = GUI.HorizontalSlider(new Rect(cx, y + 8f, cw - 48f, 20f), _sfxVolume, 0f, 1f);
            GUI.Label(new Rect(cx + cw - 42f, y, 42f, 28f), Mathf.RoundToInt(nsfx * 100f) + "%", _boldStyle);
            if (!Mathf.Approximately(nsfx, _sfxVolume))
            {
                _pauseFocusIdx = 1;
                SetSfxVolumeSetting(nsfx, false);
            }

            // 2. Volume musique
            y += stepY;
            Rect musRow = new Rect(x - 4f, y - 2f, r.width - 40f, 32f);
            DrawPauseFocusFrame(musRow, _pauseFocusIdx == 2);
            GUI.Label(new Rect(x, y, lw, 28f), CrimsonLoc.Pick("Volume musique", "Music volume", "Volumen musica"), _boldStyle);
            float nmus = GUI.HorizontalSlider(new Rect(cx, y + 8f, cw - 48f, 20f), _musicVolume, 0f, 1f);
            GUI.Label(new Rect(cx + cw - 42f, y, 42f, 28f), Mathf.RoundToInt(nmus * 100f) + "%", _boldStyle);
            if (!Mathf.Approximately(nmus, _musicVolume))
            {
                _pauseFocusIdx = 2;
                SetMusicVolumeSetting(nmus);
            }

            // 3. Vibrations manette (haptique)
            y += stepY;
            GUI.Label(new Rect(x, y, lw, 28f), T("Vibrations"), _boldStyle);
            if (DrawPauseMenuButton("po_haptics", new Rect(cx, y, 108f, 28f), _hapticsEnabled ? T("OUI") : T("NON"), _hapticsEnabled ? _btnRedStyle : _btnDarkStyle, 3))
            {
                ToggleHapticsSetting();
            }

            // 4. Langue
            y += stepY;
            Rect langRow = new Rect(x - 4f, y - 2f, r.width - 40f, 32f);
            DrawPauseFocusFrame(langRow, _pauseFocusIdx == 4);
            GUI.Label(new Rect(x, y, lw, 28f), T("Langue"), _boldStyle);
            float bw = (cw - 8f) / LanguageNames.Length;
            for (int i = 0; i < LanguageNames.Length; i++)
            {
                if (DrawBloodyButton("pause_lang_" + i, new Rect(cx + i * (bw + 4f), y, bw, 28f), LanguageNames[i], _language == i ? _btnRedStyle : _btnDarkStyle))
                {
                    _pauseFocusIdx = 4;
                    _language = i;
                    CrimsonLoc.SetLanguage(i);
                }
            }

            // 5. Flag de test : Rose Scellee & Varehim
            y += stepY;
            GUI.Label(new Rect(x, y, lw, 28f), CrimsonLoc.Pick("Test : Rose & Varehim", "Test: Rose & Varehim", "Test: Rosa y Varehim"), _boldStyle);
            if (DrawPauseMenuButton("po_teddy_varehim", new Rect(cx, y, 108f, 28f), _teddyVarehimTestEnabled ? T("OUI") : T("NON"), _teddyVarehimTestEnabled ? _btnRedStyle : _btnDarkStyle, 5))
            {
                ToggleTeddyVarehimTestFlag();
            }

            // 6 & 7. Effacer progression + Retour
            float btnY = r.yMax - 64f;
            float totalW = r.width - 48f;
            float halfW = (totalW - 12f) * 0.5f;
            if (DrawPauseMenuButton("pause_erase", new Rect(x, btnY, halfW, 34f), T("EFFACER PROGRESSION"), _btnDarkStyle, 6))
                TriggerEraseConfirm();

            if (DrawPauseMenuButton("po_back", new Rect(x + halfW + 12f, btnY, halfW, 34f), T("RETOUR"), _btnRedStyle, 7))
            {
                _pausePage = PausePage.Main;
                _pauseFocusIdx = 4;
            }
        }

        private void DrawPauseOptionsDisplayTab(Rect r)
        {
            float x = r.x + 24f;
            float lw = 148f;
            float cx = x + lw;
            float cw = r.width - 48f - lw;
            float y = r.y + 96f;
            float stepY = 40f;

            // 0. Resolution
            Rect resRow = new Rect(x - 4f, y - 2f, r.width - 40f, 32f);
            DrawPauseFocusFrame(resRow, _pauseFocusIdx == 0);
            GUI.Label(new Rect(x, y, lw, 28f), T("Resolution"), _boldStyle);
            if (DrawBloodyButton("pause_res_prev", new Rect(cx, y, 32f, 28f), "<", _btnDarkStyle) && _resolutions.Count > 0)
            {
                _pauseFocusIdx = 0;
                _resIndex = (_resIndex - 1 + _resolutions.Count) % _resolutions.Count;
                ApplyResolution();
            }
            Vector2Int cur = _resolutions.Count > 0 ? _resolutions[Mathf.Clamp(_resIndex, 0, _resolutions.Count - 1)] : new Vector2Int(Screen.width, Screen.height);
            GUI.Label(new Rect(cx + 32f, y, cw - 64f, 28f), cur.x + " x " + cur.y, _centerBoldStyle);
            if (DrawBloodyButton("pause_res_next", new Rect(cx + cw - 32f, y, 32f, 28f), ">", _btnDarkStyle) && _resolutions.Count > 0)
            {
                _pauseFocusIdx = 0;
                _resIndex = (_resIndex + 1) % _resolutions.Count;
                ApplyResolution();
            }

            // 1. Plein ecran
            y += stepY;
            GUI.Label(new Rect(x, y, lw, 28f), T("Plein ecran"), _boldStyle);
            if (DrawPauseMenuButton("pause_full", new Rect(cx, y, 108f, 28f), _fullscreen ? T("OUI") : T("NON"), _fullscreen ? _btnRedStyle : _btnDarkStyle, 1))
            {
                _fullscreen = !_fullscreen;
                ApplyResolution();
            }

            // 2. Echelle UI (Steam Deck / ecrans portables)
            y += stepY;
            Rect uiScaleRow = new Rect(x - 4f, y - 2f, r.width - 40f, 32f);
            DrawPauseFocusFrame(uiScaleRow, _pauseFocusIdx == 2);
            GUI.Label(new Rect(x, y, lw, 28f), CrimsonLoc.Pick("Echelle UI", "UI Scale", "Escala UI"), _boldStyle);
            if (DrawBloodyButton("pause_uiscale_prev", new Rect(cx, y, 32f, 28f), "<", _btnDarkStyle))
            {
                _pauseFocusIdx = 2;
                int count = CrimsonSteamDeck.UiScaleMultipliers.Length;
                CrimsonSteamDeck.SetUiScaleMode((CrimsonSteamDeck.UiScaleMode - 1 + count) % count);
            }
            GUI.Label(new Rect(cx + 32f, y, cw - 64f, 28f), CrimsonSteamDeck.GetUiScaleLabel(), _centerBoldStyle);
            if (DrawBloodyButton("pause_uiscale_next", new Rect(cx + cw - 32f, y, 32f, 28f), ">", _btnDarkStyle))
            {
                _pauseFocusIdx = 2;
                int count = CrimsonSteamDeck.UiScaleMultipliers.Length;
                CrimsonSteamDeck.SetUiScaleMode((CrimsonSteamDeck.UiScaleMode + 1) % count);
            }

            // 3. Limite FPS
            y += stepY;
            Rect fpsRow = new Rect(x - 4f, y - 2f, r.width - 40f, 32f);
            DrawPauseFocusFrame(fpsRow, _pauseFocusIdx == 3);
            GUI.Label(new Rect(x, y, lw, 28f), CrimsonLoc.Pick("Limite FPS", "FPS Limit", "Limite FPS"), _boldStyle);
            if (DrawBloodyButton("pause_fps_prev", new Rect(cx, y, 32f, 28f), "<", _btnDarkStyle))
            {
                _pauseFocusIdx = 3;
                int count = CrimsonSteamDeck.FpsCapValues.Length;
                CrimsonSteamDeck.SetFpsCapMode((CrimsonSteamDeck.FpsCapMode - 1 + count) % count);
            }
            GUI.Label(new Rect(cx + 32f, y, cw - 64f, 28f), CrimsonSteamDeck.GetFpsCapLabel(), _centerBoldStyle);
            if (DrawBloodyButton("pause_fps_next", new Rect(cx + cw - 32f, y, 32f, 28f), ">", _btnDarkStyle))
            {
                _pauseFocusIdx = 3;
                int count = CrimsonSteamDeck.FpsCapValues.Length;
                CrimsonSteamDeck.SetFpsCapMode((CrimsonSteamDeck.FpsCapMode + 1) % count);
            }

            // 4. Retour
            if (DrawPauseMenuButton("po_disp_back", new Rect(r.x + (r.width - 180f) * 0.5f, r.yMax - 64f, 180f, 34f), T("RETOUR"), _btnRedStyle, 4))
            {
                _pausePage = PausePage.Main;
                _pauseFocusIdx = 4;
            }
        }
    }
}
