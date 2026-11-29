using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Pixel-exact "Petit Vampires" landing / title screen with layered gothic pixel art,
    /// flapping sky bats, breathing blood-dripping title crest, animated 9-character chase
    /// passing behind the right-side coffin menu, and 4 interactive coffin buttons.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private bool _onLandingScreen = true;
        private bool _landingClosedThisFrame;
        private bool _landingSoloChoiceOpen;
        private int _landingSoloChoiceIdx;
        private bool _landingMultiplayerOpen;
        private bool _landingSettingsOpen;
        private int _landingFocusIdx;
        private float _landingPadRepeatV;
        private float _landingTime;

        private LandingAmbientFx _landingAmbient;
        private LandingChaseAnimation _landingChase;
        private LandingGothicTitle _landingTitle;

        private bool CanContinueSavedRun()
        {
            return _state != null
                && !_isDead
                && _state.runInProgressAlive
                && (_state.runSurvivalTimeSec >= 0.5f || _state.runBlood > 0.0 || GetTotalGirls() > 0);
        }

        private void InitLandingScreen()
        {
            LandingArtCatalog.EnsureLoaded();

            _onLandingScreen = true;
            _landingClosedThisFrame = false;
            _landingSoloChoiceOpen = false;
            _landingSoloChoiceIdx = 0;
            _landingMultiplayerOpen = false;
            _landingSettingsOpen = false;
            _landingFocusIdx = 0; // SOLO focused by default (exact reference layout)
            _landingPadRepeatV = 0f;
            _landingTime = 0f;

            _landingAmbient = new LandingAmbientFx();
            _landingAmbient.Initialize();

            _landingChase = new LandingChaseAnimation();
            _landingChase.Initialize();

            _landingTitle = new LandingGothicTitle();
            _landingTitle.Reset();
        }

        private void UpdateLandingScreen(float udt)
        {
            float step = Mathf.Min(0.06f, Mathf.Max(0f, udt));
            _landingTime += step;

            _landingAmbient?.Update(step);
            _landingTitle?.Update(step);
            _landingChase?.Update(step);

            if (!Mathf.Approximately(Time.timeScale, 1f))
                Time.timeScale = 1f;

            // Keep campus ambient atmosphere gently alive behind the landing screen
            if (_cam != null)
                _fx?.Tick(step, new Vector2(_cam.transform.position.x, _cam.transform.position.y), true);

            // Settings sub-panel delegates cleanly to the existing Pause Options menu
            if (_landingSettingsOpen)
            {
                HandlePauseInput();
                if (!_paused || _pausePage != PausePage.Options)
                {
                    _landingSettingsOpen = false;
                    _paused = false;
                }
                return;
            }

            // Prevent confirm-modal close input from bleeding into landing menu actions
            if (_showConfirmModal || _modalClosedThisFrame)
                return;

            // Solo Continue / New Game choice modal
            if (_landingSoloChoiceOpen)
            {
                UpdateLandingSoloChoiceModal(step);
                return;
            }

            // Multiplayer coming-soon modal
            if (_landingMultiplayerOpen)
            {
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Return) ||
                    Input.GetKeyDown(KeyCode.Space) || PadDown(PadButton.A) || PadDown(PadButton.B))
                {
                    _landingMultiplayerOpen = false;
                    _audio?.Play("buy");
                }
                return;
            }

            int navV = PollLandingVerticalNav(step);
            if (navV != 0)
            {
                int prev = _landingFocusIdx;
                _landingFocusIdx = (_landingFocusIdx + navV + LandingArtCatalog.ButtonCount) % LandingArtCatalog.ButtonCount;
                if (_landingFocusIdx != prev)
                    _audio?.Play("woo");
            }

            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) ||
                PadDown(PadButton.A) || PadDown(PadButton.Start))
            {
                Rect stage = LandingArtCatalog.ComputeStageRect(UiW, UiH);
                Rect btnRect = LandingArtCatalog.RefToGui(stage, LandingArtCatalog.ButtonRects[_landingFocusIdx]);
                ActivateLandingButton(_landingFocusIdx, btnRect);
            }
        }

        private void UpdateLandingSoloChoiceModal(float step)
        {
            if (Input.GetKeyDown(KeyCode.Escape) || PadDown(PadButton.B))
            {
                _landingSoloChoiceOpen = false;
                _audio?.Play("buy");
                return;
            }

            int navV = PollLandingVerticalNav(step);
            if (navV != 0)
            {
                int prev = _landingSoloChoiceIdx;
                _landingSoloChoiceIdx = (_landingSoloChoiceIdx + navV + 3) % 3;
                if (_landingSoloChoiceIdx != prev)
                    _audio?.Play("woo");
            }

            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) ||
                PadDown(PadButton.A) || PadDown(PadButton.Start))
            {
                ActivateLandingSoloChoice(_landingSoloChoiceIdx);
            }
        }

        private int PollLandingVerticalNav(float step)
        {
            if (_landingPadRepeatV > 0f)
                _landingPadRepeatV = Mathf.Max(0f, _landingPadRepeatV - step);

            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) ||
                Input.GetKeyDown(KeyCode.Z) || PadDown(PadButton.DpadUp))
            {
                _landingPadRepeatV = 0.22f;
                return -1;
            }
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S) ||
                PadDown(PadButton.DpadDown))
            {
                _landingPadRepeatV = 0.22f;
                return 1;
            }

            float av = CrimsonGamepad.MoveVector.y;
            if (Mathf.Abs(av) > 0.55f)
            {
                if (_landingPadRepeatV <= 0f)
                {
                    _landingPadRepeatV = 0.20f;
                    return av > 0f ? -1 : 1;
                }
                return 0;
            }

            _landingPadRepeatV = 0f;
            return 0;
        }

        private void ActivateLandingButton(int index, Rect buttonRect)
        {
            SpawnHudBloodBurst(buttonRect, 6);

            switch (index)
            {
                case 0: // SOLO
                    if (CanContinueSavedRun())
                    {
                        _landingSoloChoiceOpen = true;
                        _landingSoloChoiceIdx = 0;
                        _audio?.Play("buy");
                    }
                    else
                    {
                        StartSoloFromLanding(true);
                    }
                    break;
                case 1: // MULTIPLAYER
                    _landingMultiplayerOpen = true;
                    _audio?.Play("buy");
                    break;
                case 2: // SETTINGS
                    _landingSettingsOpen = true;
                    _paused = true;
                    _pausePage = PausePage.Options;
                    _pauseFocusIdx = 0;
                    _audio?.Play("buy");
                    break;
                case 3: // QUIT
                    _audio?.Play("buy");
                    TriggerQuitConfirm();
                    break;
            }
        }

        private void ActivateLandingSoloChoice(int choiceIdx)
        {
            switch (choiceIdx)
            {
                case 0: // REPRENDRE
                    StartSoloFromLanding(false);
                    break;
                case 1: // NOUVELLE PARTIE
                    StartSoloFromLanding(true);
                    break;
                case 2: // RETOUR
                    _landingSoloChoiceOpen = false;
                    _audio?.Play("buy");
                    break;
            }
        }

        private void StartSoloFromLanding(bool startFreshRun)
        {
            if (startFreshRun)
            {
                ResetRunKeepMeta();
                SaveGame(false);
            }
            _onLandingScreen = false;
            _landingClosedThisFrame = true;
            _landingSoloChoiceOpen = false;
            _landingMultiplayerOpen = false;
            _landingSettingsOpen = false;
            _paused = false;
            _pointerTarget = null;
            _audio?.Play("pulse");
        }

        private void DrawLandingScreen()
        {
            Rect stage = LandingArtCatalog.ComputeStageRect(UiW, UiH);
            Color prevColor = GUI.color;

            // 1. Dark #07040d letterbox fill behind stage (for non-16:9 / 16:10 / ultrawide)
            if (_whiteTex != null)
            {
                GUI.color = LandingArtCatalog.LetterboxColor;
                GUI.DrawTexture(new Rect(0f, 0f, UiW, UiH), _whiteTex);
            }

            // 2. Clean gothic nocturnal campus backdrop across stage
            Texture2D bgTex = LandingArtCatalog.BgClean;
            if (bgTex != null)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(stage, bgTex, ScaleMode.StretchToFill);
            }

            // 3. Ambient sky effects (pulsing full moon aura, stars, flapping sky bats)
            _landingAmbient?.DrawSky(stage, _whiteTex);

            // 4. Exact extracted "Petit Vampires" gothic title crest + 8 animated crimson drips
            _landingTitle?.Draw(stage, _whiteTex);

            // 5. Animated Vampire & 8 Charmed Students + hearts (drawn BEHIND the coffin!)
            _landingChase?.Draw(stage, _whiteTex);

            // 6. Exact gothic coffin panel on the RIGHT (drawn IN FRONT OF chasing characters!)
            Texture2D coffinTex = LandingSarcophagusArt.GetSarcophagusTexture();
            if (coffinTex != null)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(LandingArtCatalog.RefToGui(stage, LandingArtCatalog.CoffinRect), coffinTex, ScaleMode.StretchToFill);
            }

            // 7. 4 exact interactive coffin buttons (SOLO, MULTIPLAYER, SETTINGS, QUIT)
            bool subModalOpen = _landingSoloChoiceOpen || _landingMultiplayerOpen || _landingSettingsOpen || _showConfirmModal;
            bool prevEnabled = GUI.enabled;
            if (subModalOpen) GUI.enabled = false;

            DrawLandingCoffinButtons(stage, subModalOpen);

            GUI.enabled = prevEnabled;

            // 8. Subtle gargoyle & skull eye glints
            _landingAmbient?.DrawForegroundGlints(stage, _whiteTex);

            // 9. Exact gothic stone border frame ON TOP so chasing characters vanish cleanly behind it
            Texture2D borderTex = LandingArtCatalog.BorderFrame;
            if (borderTex != null)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(stage, borderTex, ScaleMode.StretchToFill);
            }

            GUI.color = prevColor;

            // 10. Sub-modals & blood click particles on top
            if (_landingSoloChoiceOpen)
                DrawLandingSoloChoiceModal();

            if (_landingMultiplayerOpen)
                DrawLandingMultiplayerModal();

            if (_landingSettingsOpen)
            {
                if (_paused && _pausePage == PausePage.Options)
                {
                    DrawPauseMenu();
                }
                else
                {
                    _landingSettingsOpen = false;
                    _paused = false;
                }
            }

            if (_showConfirmModal)
                DrawConfirmModal();

            DrawHudBloodParticles();
        }

        private void DrawLandingCoffinButtons(Rect stage, bool subModalOpen)
        {
            Color prev = GUI.color;
            float scaleY = stage.height / LandingArtCatalog.RefH;
            Event ev = Event.current;
            Vector2 mousePos = ev != null ? ev.mousePosition : new Vector2(-9999f, -9999f);

            for (int i = 0; i < LandingArtCatalog.ButtonCount; i++)
            {
                Rect btnRect = LandingArtCatalog.RefToGui(stage, LandingArtCatalog.ButtonRects[i]);
                bool hovered = !subModalOpen && btnRect.Contains(mousePos);

                if (hovered && ev != null && ev.type == EventType.Repaint && _landingFocusIdx != i)
                {
                    _landingFocusIdx = i;
                    _audio?.Play("woo");
                }

                bool isActive = (_landingFocusIdx == i);
                float liftPx = hovered ? (-1.5f * scaleY) : 0f;
                Rect drawRect = new Rect(btnRect.x, btnRect.y + liftPx, btnRect.width, btnRect.height);

                Texture2D btnTex = LandingArtCatalog.GetButtonTex(i, isActive);
                if (btnTex != null)
                {
                    GUI.color = Color.white;
                    GUI.DrawTexture(drawRect, btnTex, ScaleMode.StretchToFill);
                }

                // Subtle pulsing crimson inner glow on focused/hovered button
                if (isActive && _whiteTex != null)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(_landingTime * 4.4f);
                    float glowAlpha = (hovered ? 0.24f : 0.14f) + 0.10f * pulse;
                    float pad = Mathf.Max(2f, 4f * scaleY);
                    float t = Mathf.Max(1.2f, 2f * scaleY);
                    GUI.color = new Color(0.95f, 0.16f, 0.28f, glowAlpha);
                    GUI.DrawTexture(new Rect(drawRect.x + pad, drawRect.y + pad, drawRect.width - pad * 2f, t), _whiteTex);
                    GUI.DrawTexture(new Rect(drawRect.x + pad, drawRect.yMax - pad - t, drawRect.width - pad * 2f, t), _whiteTex);
                    GUI.DrawTexture(new Rect(drawRect.x + pad, drawRect.y + pad, t, drawRect.height - pad * 2f), _whiteTex);
                    GUI.DrawTexture(new Rect(drawRect.xMax - pad - t, drawRect.y + pad, t, drawRect.height - pad * 2f), _whiteTex);
                }

                // Invisible crisp hit button matching exact pixel-art rect
                if (!subModalOpen && GUI.Button(btnRect, GUIContent.none, GUIStyle.none))
                {
                    _landingFocusIdx = i;
                    ActivateLandingButton(i, btnRect);
                }
            }

            GUI.color = prev;
        }

        private void DrawLandingSoloChoiceModal()
        {
            Color prev = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.74f);
            GUI.DrawTexture(new Rect(0f, 0f, UiW, UiH), _whiteTex);
            GUI.color = Color.white;

            float w = Mathf.Min(390f, UiW - 36f);
            float h = 248f;
            Rect r = new Rect((UiW - w) * 0.5f, (UiH - h) * 0.5f, w, h);
            DrawSarcophagusPanel(r, showTopCrest: true, showCornerSkulls: true, showBotGem: true, showCross: false);

            GUIStyle titleSt = new GUIStyle(_titleStyle) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
            GUI.color = CatalogColors.Hex("#f2cc72");
            GUI.Label(new Rect(r.x + 16f, r.y + 16f, w - 32f, 30f),
                CrimsonLoc.Pick("PARTIE SOLO", "SOLO RUN", "PARTIDA SOLO"), titleSt);

            GUI.color = new Color(0.95f, 0.80f, 0.45f, 0.35f);
            GUI.DrawTexture(new Rect(r.x + 28f, r.y + 50f, w - 56f, 1.5f), _whiteTex);
            GUI.color = prev;

            string[] labels =
            {
                CrimsonLoc.Pick("REPRENDRE", "CONTINUE", "CONTINUAR"),
                CrimsonLoc.Pick("NOUVELLE PARTIE", "NEW GAME", "PARTIDA NUEVA"),
                T("RETOUR")
            };
            GUIStyle[] styles = { _btnGoldStyle, _btnRedStyle, _btnDarkStyle };

            float bw = w - 76f;
            float bh = 40f;
            float gap = 12f;
            float bx = r.x + (w - bw) * 0.5f;
            float by = r.y + 68f;
            Event ev = Event.current;

            for (int i = 0; i < 3; i++)
            {
                Rect br = new Rect(bx, by + i * (bh + gap), bw, bh);
                if (ev != null && ev.type == EventType.Repaint && br.Contains(ev.mousePosition) && _landingSoloChoiceIdx != i)
                {
                    _landingSoloChoiceIdx = i;
                    _audio?.Play("woo");
                }
                if (DrawBloodyButton("land_solo_choice_" + i, br, labels[i], styles[i]))
                {
                    _landingSoloChoiceIdx = i;
                    ActivateLandingSoloChoice(i);
                }
                DrawPauseFocusFrame(br, _landingSoloChoiceIdx == i);
            }
        }

        private void DrawLandingMultiplayerModal()
        {
            Color prev = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.72f);
            GUI.DrawTexture(new Rect(0f, 0f, UiW, UiH), _whiteTex);
            GUI.color = Color.white;

            float w = Mathf.Min(430f, UiW - 36f);
            float h = 210f;
            Rect r = new Rect((UiW - w) * 0.5f, (UiH - h) * 0.5f, w, h);
            DrawSarcophagusPanel(r, showTopCrest: true, showCornerSkulls: true, showBotGem: true, showCross: false);

            GUIStyle titleSt = new GUIStyle(_titleStyle) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
            GUI.color = CatalogColors.Hex("#f2cc72");
            GUI.Label(new Rect(r.x + 16f, r.y + 18f, w - 32f, 30f),
                CrimsonLoc.Pick("MULTIJOUEUR", "MULTIPLAYER", "MULTIJUGADOR"), titleSt);

            GUI.color = new Color(0.95f, 0.80f, 0.45f, 0.35f);
            GUI.DrawTexture(new Rect(r.x + 28f, r.y + 52f, w - 56f, 1.5f), _whiteTex);

            GUI.color = CatalogColors.Hex("#ede0d8");
            GUI.Label(new Rect(r.x + 24f, r.y + 66f, w - 48f, 66f),
                CrimsonLoc.Pick(
                    "Le mode Multijoueur arrive bientot !\nEn attendant, lance une partie Solo pour charmer le campus.",
                    "Multiplayer mode is coming soon!\nIn the meantime, launch a Solo run to charm the campus.",
                    "El modo Multijugador llegara pronto!\nMientras tanto, inicia una partida Solo para encantar el campus."),
                _centerBoldStyle);
            GUI.color = prev;

            Rect backR = new Rect(r.x + (w - 170f) * 0.5f, r.yMax - 54f, 170f, 36f);
            if (DrawBloodyButton("land_multi_back", backR, T("RETOUR"), _btnRedStyle))
            {
                _landingMultiplayerOpen = false;
                _audio?.Play("buy");
            }
            DrawPauseFocusFrame(backR, true);
        }
    }
}
