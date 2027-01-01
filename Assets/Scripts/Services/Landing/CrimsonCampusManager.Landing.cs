using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Pixel-exact gothic landing / title screen with layered pixel art,
    /// flapping sky bats, breathing blood-dripping title crest, animated 9-character chase
    /// passing behind the right-side coffin menu, and interactive coffin buttons
    /// (CONTINUE / NEW GAME / WARDROBE / SETTINGS / QUIT when a save exists, or NEW GAME / WARDROBE / SETTINGS / QUIT when fresh).
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private enum LandingAction
        {
            Continue = 0,
            NewGame = 1,
            Wardrobe = 2,
            Settings = 3,
            Quit = 4
        }

        private static readonly LandingAction[] LandingActionsWithSave =
        {
            LandingAction.Continue,
            LandingAction.NewGame,
            LandingAction.Wardrobe,
            LandingAction.Settings,
#if !UNITY_IOS || UNITY_EDITOR
            LandingAction.Quit
#endif
        };

        private static readonly LandingAction[] LandingActionsFresh =
        {
            LandingAction.NewGame,
            LandingAction.Wardrobe,
            LandingAction.Settings,
#if !UNITY_IOS || UNITY_EDITOR
            LandingAction.Quit
#endif
        };

        private const float LandingFadeInDuration = 0.40f;

        private bool _onLandingScreen = true;
        private bool _landingClosedThisFrame;
        private bool _landingSettingsOpen;
        private bool _landingLastHadSave;
        private bool _landingLastCanContinue;
        private int _landingFocusIdx;
        private float _landingPadRepeatV;
        private float _landingTime;
        private float _landingFadeInTimer;
        private bool _landingMouseHoverLocked;
        private Vector2 _landingLastHoverMousePos;
        private GUIStyle _landingBtnLabelStyle;
        private GUIStyle _landingBadgeStyle;

        private LandingAmbientFx _landingAmbient;
        private LandingChaseAnimation _landingChase;
        private LandingGothicTitle _landingTitle;

        private bool HasExistingSave()
        {
            if (_state == null) return false;
            if (_state.runInProgressAlive) return true;
            if (_state.runSurvivalTimeSec >= 0.5f || _state.totalPlayTimeSec >= 1.0f) return true;
            if (_state.runBlood > 0.0 || _state.lifetimeBlood > 0.0 || _state.eternalMoonBlood > 0.0) return true;
            if (GetTotalGirls() > 0 || _state.lifetimeGirls > 0 || _state.lifetimeSacrificed > 0) return true;
            if (_state.totalRuns > 0 || _state.semesters > 0 || _state.roses > 0 || _state.lifetimeRoses > 0) return true;
            if (_state.lunarSealsBroken > 0 || _state.completedStoryMissions > 0 || _state.currentStoryMissionIndex > 0) return true;
            if (_state.tutorialCompleted || _state.upgrades.Count > 0 || _state.metaUpgrades.Count > 0) return true;
            if (_state.repGlamour > 0 || _state.repBoots > 0 || _state.repParty > 0 || _state.repLure > 0 ||
                _state.repRitual > 0 || _state.repWard > 0 || _state.repTithe > 0) return true;
            return false;
        }

        private bool CanContinueInProgressRun()
        {
            return _state != null
                && !_isDead
                && _state.runInProgressAlive
                && (_state.hasSavedPlayerPos || _state.runSurvivalTimeSec >= 0.5f || _state.runBlood > 0.0 || GetTotalGirls() > 0);
        }

        private static LandingAction[] GetLandingActions(bool hasSave)
        {
            return hasSave ? LandingActionsWithSave : LandingActionsFresh;
        }

        private static string GetLandingActionLabel(LandingAction action)
        {
            switch (action)
            {
                case LandingAction.Continue:
                    return CrimsonLoc.Pick("CONTINUER", "CONTINUE", "CONTINUAR");
                case LandingAction.NewGame:
                    return CrimsonLoc.Pick("NOUVELLE PARTIE", "NEW GAME", "NUEVA PARTIDA");
                case LandingAction.Wardrobe:
                    return CrimsonLoc.Pick("ARMOIRE", "WARDROBE", "ARMARIO");
                case LandingAction.Settings:
                    return CrimsonLoc.Pick("OPTIONS", "SETTINGS", "OPCIONES");
                case LandingAction.Quit:
                    return CrimsonLoc.Pick("QUITTER", "QUIT", "SALIR");
                default:
                    return string.Empty;
            }
        }

        private static bool IsLandingActionDisabled(LandingAction action, bool canContinue)
        {
            return action == LandingAction.Continue && !canContinue;
        }

        private static int GetDefaultLandingFocusIdx(LandingAction[] actions, bool canContinue)
        {
            for (int i = 0; i < actions.Length; i++)
            {
                if (!IsLandingActionDisabled(actions[i], canContinue))
                    return i;
            }
            return 0;
        }

        private void SyncLandingSaveState(out bool hasSave, out bool canContinue, out LandingAction[] actions, out Rect[] rects)
        {
            hasSave = HasExistingSave();
            canContinue = CanContinueInProgressRun();
            actions = GetLandingActions(hasSave);
            rects = actions.Length == 3 ? LandingArtCatalog.ButtonRects :
                actions.Length == 4 ? LandingArtCatalog.ButtonRects4 : LandingArtCatalog.ButtonRects5;
            if (hasSave != _landingLastHadSave || canContinue != _landingLastCanContinue)
            {
                _landingLastHadSave = hasSave;
                _landingLastCanContinue = canContinue;
                _landingFocusIdx = GetDefaultLandingFocusIdx(actions, canContinue);
            }
            if (_landingFocusIdx < 0 || _landingFocusIdx >= actions.Length || IsLandingActionDisabled(actions[_landingFocusIdx], canContinue))
                _landingFocusIdx = GetDefaultLandingFocusIdx(actions, canContinue);
        }

        private void InitLandingScreen()
        {
            LandingArtCatalog.EnsureLoaded();

            _onLandingScreen = true;
            _landingClosedThisFrame = false;
            _landingSettingsOpen = false;
            _landingLastHadSave = HasExistingSave();
            _landingLastCanContinue = CanContinueInProgressRun();
            _landingFocusIdx = GetDefaultLandingFocusIdx(GetLandingActions(_landingLastHadSave), _landingLastCanContinue);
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
            if (_landingFadeInTimer > 0f)
                _landingFadeInTimer = Mathf.Max(0f, _landingFadeInTimer - step);

            _landingAmbient?.Update(step);
            _landingTitle?.Update(step);
            _landingChase?.Update(step);

            if (!Mathf.Approximately(Time.timeScale, 1f))
                Time.timeScale = 1f;

            for (int i = _toasts.Count - 1; i >= 0; i--)
            {
                float nt = _toasts[i].time - step;
                if (nt <= 0f) _toasts.RemoveAt(i);
                else _toasts[i] = (_toasts[i].msg, nt);
            }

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
                    PlayerPrefs.Save();
                }
                return;
            }

            // Castle Wardrobe sub-modal opened directly from the landing coffin menu
            if (_showWardrobeModal)
            {
                HandleWardrobeModalInput();
                return;
            }
            if (_wardrobeClosedThisFrame)
            {
                _wardrobeClosedThisFrame = false;
                return;
            }

            // Prevent confirm-modal close input from bleeding into landing menu actions
            if (_showConfirmModal || _modalClosedThisFrame)
                return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                _audio?.Play("buy");
                TriggerQuitConfirm();
                return;
            }

            SyncLandingSaveState(out _, out bool canContinue, out LandingAction[] actions, out Rect[] rects);

            int navV = PollLandingVerticalNav(step);
            if (navV != 0)
            {
                int prev = _landingFocusIdx;
                int next = _landingFocusIdx;
                for (int stepTry = 0; stepTry < actions.Length; stepTry++)
                {
                    next = (next + navV + actions.Length) % actions.Length;
                    if (!IsLandingActionDisabled(actions[next], canContinue))
                    {
                        _landingFocusIdx = next;
                        break;
                    }
                }
                _landingMouseHoverLocked = true;
                if (_landingFocusIdx != prev)
                    _audio?.Play("woo");
            }

            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space) ||
                PadDown(PadButton.A) || PadDown(PadButton.Start))
            {
                if (!IsLandingActionDisabled(actions[_landingFocusIdx], canContinue))
                {
                    Rect stage = LandingArtCatalog.ComputeStageRect(UiW, UiH);
                    Rect btnRect = LandingArtCatalog.RefToGui(stage, rects[_landingFocusIdx]);
                    ActivateLandingAction(actions[_landingFocusIdx], btnRect);
                }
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

        private void ActivateLandingAction(LandingAction action, Rect buttonRect)
        {
            if (IsLandingActionDisabled(action, CanContinueInProgressRun()))
                return;

            SpawnHudBloodBurst(buttonRect, 6);

            switch (action)
            {
                case LandingAction.Continue:
                    ContinueFromLanding();
                    break;
                case LandingAction.NewGame:
                    TriggerNewGameFromLanding();
                    break;
                case LandingAction.Wardrobe:
                    OpenWardrobeModal(returnToPause: false, returnToLanding: true);
                    break;
                case LandingAction.Settings:
                    _landingSettingsOpen = true;
                    SetPaused(true);
                    OpenPauseOptionsPage();
                    _audio?.Play("buy");
                    break;
                case LandingAction.Quit:
                    _audio?.Play("buy");
                    TriggerQuitConfirm();
                    break;
            }
        }

        private void SaveAliveRunAndReturnToLanding()
        {
            if (_isDead) return;
            CaptureAliveRunSnapshotToState();
            SaveGame(false);

            _paused = false;
            _pausePage = PausePage.Main;
            _drawerOpen = false;
            _drawerAnimT = 0f;
            _showConfirmModal = false;
            _showMapSelectorModal = false;
            _showWardrobeModal = false;
            _showVictoryOverlay = false;
            _pointerTarget = null;
            _playerVelocity = Vector2.zero;
            _prevPlayerPosForVel = _playerPos;
            _altarMoonOfferHolding = false;
            ResetGrimoireHoldState();
            CrimsonGamepad.StopHaptics();
            _audio?.SetSuperPowerAudioState(false, false);

            _onLandingScreen = true;
            _landingClosedThisFrame = false;
            _landingSettingsOpen = false;
            _landingFadeInTimer = LandingFadeInDuration;
            _landingLastHadSave = HasExistingSave();
            _landingLastCanContinue = CanContinueInProgressRun();
            _landingFocusIdx = GetDefaultLandingFocusIdx(GetLandingActions(_landingLastHadSave), _landingLastCanContinue);
            _landingPadRepeatV = 0f;
            _landingTitle?.Reset();
            _landingChase?.Reset();
            Time.timeScale = 1f;
            _audio?.Play("mystery_chime");
        }

        private void ContinueFromLanding()
        {
            if (!CanContinueInProgressRun())
                return;

            // Short spawn grace when resuming so no enemy ambushes on frame 1
            _postSacrificeSpawnGraceTimer = Mathf.Max(_postSacrificeSpawnGraceTimer, 3.0f);
            CloseLandingAndEnterGame();
            ShowToast(CrimsonLoc.Pick(
                "Partie reprise !",
                "Run resumed!",
                "Partida reanudada!"));
        }

        private void TriggerNewGameFromLanding()
        {
            if (!HasExistingSave())
            {
                StartFreshNewGameFromLanding();
                return;
            }

            if (!CanContinueInProgressRun())
            {
                StartNewRunAfterDeathFromLanding();
                return;
            }

            _audio?.Play("buy");
            OpenConfirm(
                CrimsonLoc.Pick("Nouvelle partie ?", "New game?", "Nueva partida?"),
                CrimsonLoc.Pick(
                    "Tout effacer (Sang, Meute, Ameliorations, Roses et Missions) pour repartir a zero ?",
                    "Erase all saved progress (Blood, Pack, Upgrades, Roses and Missions) and start fresh?",
                    "Borrar todo el progreso (Sangre, Manada, Mejoras, Rosas y Misiones) y empezar de cero?"),
                StartFreshNewGameFromLanding,
                null);
        }

        private void StartNewRunAfterDeathFromLanding()
        {
            ResetRunKeepMeta();
            SaveGame(false);
            CloseLandingAndEnterGame();
        }

        private void StartFreshNewGameFromLanding()
        {
            ResetEverythingInternal();
            CloseLandingAndEnterGame();
        }

        private void CloseLandingAndEnterGame()
        {
            _onLandingScreen = false;
            _landingClosedThisFrame = true;
            _landingSettingsOpen = false;
            _showConfirmModal = false;
            _showMapSelectorModal = false;
            _showWardrobeModal = false;
            _paused = false;
            _pointerTarget = null;
            if (_state != null && _state.eternalNightAchieved && !_state.victoryModalDismissed)
                OpenVictoryOverlayModal();
            _audio?.Play("pulse");
        }

        private void DrawLandingScreen()
        {
            Rect stage = LandingArtCatalog.ComputeStageRect(UiW, UiH);
            Color prevColor = GUI.color;

            // 1. Fond Ultrawide & OLED : noir pur sur OLED ou ciel nocturne gothique subtil sur les ailes 21:9 / 32:9
            if (_whiteTex != null)
            {
                Color baseBg = CrimsonDisplayProfile.GetBackdropColor(LandingArtCatalog.LetterboxColor);
                GUI.color = baseBg;
                GUI.DrawTexture(new Rect(0f, 0f, UiW, UiH), _whiteTex);

                if (stage.x > 2f && !CrimsonDisplayProfile.IsOledProfileActive)
                {
                    DrawLandingUltrawideFlanks(stage);
                }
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

            // 4. Gothic title crest + 8 animated crimson drips
            _landingTitle?.Draw(stage, _whiteTex);

            // 5. Animated Vampire & 8 Charmed Students + hearts (drawn BEHIND the coffin!)
            _landingChase?.Draw(stage, _state);

            // 6. Exact gothic coffin panel on the RIGHT (drawn IN FRONT OF chasing characters!)
            Texture2D coffinTex = LandingSarcophagusArt.GetSarcophagusTexture();
            if (coffinTex != null)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(LandingArtCatalog.RefToGui(stage, LandingArtCatalog.CoffinRect), coffinTex, ScaleMode.StretchToFill);
            }

            // 7. Interactive coffin buttons (CONTINUE / NEW GAME / WARDROBE / SETTINGS / QUIT)
            bool subModalOpen = _landingSettingsOpen || _showConfirmModal || _showWardrobeModal;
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

            // 9a. Subtle gamepad hint on title screen (Steam Deck / controller mode)
            if (_usingGamepad && !subModalOpen && _whiteTex != null && _keyStyle != null)
            {
                string okBtn = CrimsonGamepadLabels.Confirm();
                string hint = CrimsonLoc.Pick6(
                    $"[STICK / CROIX] Naviguer    [{okBtn}] Valider",
                    $"[STICK / D-PAD] Navigate    [{okBtn}] Confirm",
                    $"[STICK / CRUZ] Navegar    [{okBtn}] Aceptar",
                    $"[STICK / KREUZ] Navigieren    [{okBtn}] Bestatigen",
                    $"[STICK / CROCE] Naviga    [{okBtn}] Conferma",
                    $"[STICK / D-PAD] Navegar    [{okBtn}] Confirmar");
                float hintW = Mathf.Min(360f, stage.width - 40f);
                Rect hintBg = new Rect(stage.x + (stage.width - hintW) * 0.5f, stage.yMax - 28f, hintW, 22f);
                GUI.color = new Color(0.05f, 0.02f, 0.07f, 0.78f);
                GUI.DrawTexture(hintBg, _whiteTex);
                GUI.color = GameCatalog.Hex("#f2cc72");
                GUI.Label(hintBg, hint, _keyStyle);
            }

            GUI.color = prevColor;

            // 10. Sub-modals & blood click particles on top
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

            if (_showWardrobeModal)
                DrawWardrobeModal();

            if (_toasts.Count > 0)
            {
                Color prevToastCol = GUI.color;
                for (int i = 0; i < _toasts.Count; i++)
                {
                    float age = 2.6f - _toasts[i].time;
                    float slideIn = EaseOutCubic(Mathf.Clamp01(age * 4.5f));
                    float fadeOut = Mathf.Clamp01(_toasts[i].time * 1.4f);
                    float tx = Mathf.Lerp(HudLeft - 260f, HudLeft + 14f, slideIn);
                    GUI.color = new Color(1f, 1f, 1f, slideIn * fadeOut * 0.92f);
                    Rect tr = new Rect(tx, UiH - 48f - i * 34f, Mathf.Min(360f, HudSafeW * 0.36f), 30f);
                    GUI.Box(tr, _toasts[i].msg, _cardStyle);
                    GUI.color = new Color(0.92f, 0.10f, 0.24f, slideIn * fadeOut * 0.9f);
                    GUI.DrawTexture(new Rect(tr.x, tr.y + 2f, 3f, tr.height - 4f), _whiteTex);
                }
                GUI.color = prevToastCol;
            }

            DrawHudBloodParticles();

            // 11. Smooth fade-in veil from #0d0305 after the splash screen finishes
            if (_landingFadeInTimer > 0f && _whiteTex != null)
            {
                float t = Mathf.Clamp01(_landingFadeInTimer / LandingFadeInDuration);
                float veilAlpha = t * t * (3f - 2f * t);
                Color prevFadeCol = GUI.color;
                Color bg = LandingArtCatalog.LetterboxColor;
                GUI.color = new Color(bg.r, bg.g, bg.b, veilAlpha);
                GUI.DrawTexture(new Rect(0f, 0f, UiW, UiH), _whiteTex);
                GUI.color = prevFadeCol;
            }
        }

        private void EnsureLandingButtonLabelStyle()
        {
            if (_landingBtnLabelStyle == null)
            {
                _landingBtnLabelStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = false,
                    clipping = TextClipping.Overflow
                };
                _landingBtnLabelStyle.normal.textColor = Color.white;
                ApplyGothicFont(_landingBtnLabelStyle, _gothicDisplayFont, FontStyle.Bold);
            }

            if (_landingBadgeStyle == null)
            {
                _landingBadgeStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = false,
                    clipping = TextClipping.Overflow
                };
                _landingBadgeStyle.normal.textColor = Color.white;
                ApplyGothicFont(_landingBadgeStyle, _gothicDisplayFont, FontStyle.Bold);
            }
        }

        private void DrawLandingCoffinButtons(Rect stage, bool subModalOpen)
        {
            EnsureLandingButtonLabelStyle();
            SyncLandingSaveState(out _, out bool canContinue, out LandingAction[] actions, out Rect[] rects);

            Color prev = GUI.color;
            float scaleX = stage.width / LandingArtCatalog.RefW;
            float scaleY = stage.height / LandingArtCatalog.RefH;
            bool compactLayout = actions.Length >= 5;
            int wardrobeUnseen = GetWardrobeUnseenCount();
            Event ev = Event.current;
            Vector2 mousePos = ev != null ? ev.mousePosition : new Vector2(-9999f, -9999f);
            if (!_usingGamepad && ev != null && ev.type == EventType.Repaint && (mousePos - _landingLastHoverMousePos).sqrMagnitude >= 4f)
            {
                _landingLastHoverMousePos = mousePos;
                _landingMouseHoverLocked = false;
            }

            Color activeTextCol = CatalogColors.Hex("#f5dfe4");
            Color idleTextCol = CatalogColors.Hex("#e3cdd3");
            Color disabledTextCol = new Color(0.64f, 0.64f, 0.68f, 0.82f);
            Color shadowCol = new Color(0.05f, 0.01f, 0.03f, 0.90f);
            Color disabledShadowCol = new Color(0.12f, 0.12f, 0.14f, 0.70f);
            Color disabledPlateTint = new Color(0.62f, 0.62f, 0.65f, 0.96f);
            Color disabledPlateWash = new Color(0.38f, 0.38f, 0.42f, 0.56f);

            for (int i = 0; i < actions.Length; i++)
            {
                Rect btnRect = LandingArtCatalog.RefToGui(stage, rects[i]);
                bool isDisabled = IsLandingActionDisabled(actions[i], canContinue);
                bool hovered = !subModalOpen && !isDisabled && !_usingGamepad && !_landingMouseHoverLocked && btnRect.Contains(mousePos);

                if (hovered && !_landingMouseHoverLocked && ev != null && ev.type == EventType.Repaint && _landingFocusIdx != i)
                {
                    _landingFocusIdx = i;
                    _audio?.Play("woo");
                }

                bool isPrimary = (i == 0);
                bool isActive = !isDisabled && (_landingFocusIdx == i);
                float liftPx = hovered ? (-1.5f * scaleY) : 0f;
                Rect drawRect = new Rect(btnRect.x, btnRect.y + liftPx, btnRect.width, btnRect.height);

                Texture2D plateTex = LandingArtCatalog.GetButtonPlateTex(isPrimary && !isDisabled, isActive);
                if (plateTex != null)
                {
                    GUI.color = isDisabled ? disabledPlateTint : Color.white;
                    GUI.DrawTexture(drawRect, plateTex, ScaleMode.StretchToFill);
                }

                // Wash disabled plate interior to muted ash grey so it clearly reads as greyed-out on top of the crimson velvet coffin
                if (isDisabled && _whiteTex != null)
                {
                    float padX = Mathf.Max(3f, 5f * scaleX);
                    float padY = Mathf.Max(3f, 4f * scaleY);
                    GUI.color = disabledPlateWash;
                    GUI.DrawTexture(
                        new Rect(drawRect.x + padX, drawRect.y + padY, drawRect.width - padX * 2f, drawRect.height - padY * 2f),
                        _whiteTex);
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

                // Crisp gothic localized label centered inside plate (scaled cleanly for 5-button layout)
                string label = GetLandingActionLabel(actions[i]);
                float compactScale = compactLayout ? (isPrimary ? 0.93f : 0.91f) : 1.0f;
                float baseFont = (label.Length >= 13
                    ? (isPrimary ? 18.0f : 16.5f)
                    : (isPrimary ? 22.0f : 19.5f)) * compactScale;
                _landingBtnLabelStyle.fontSize = Mathf.Max(11, Mathf.RoundToInt(baseFont * scaleY * (_touchMode ? 1.2f : 1f)));

                bool showWardrobeBadge = actions[i] == LandingAction.Wardrobe && wardrobeUnseen > 0;
                string badgeText = showWardrobeBadge
                    ? (wardrobeUnseen > 99 ? "+99" : ("+" + wardrobeUnseen))
                    : string.Empty;
                float pillH = showWardrobeBadge ? Mathf.Clamp(drawRect.height * 0.44f, 14f, 21f * scaleY) : 0f;
                float pillW = showWardrobeBadge
                    ? Mathf.Max(pillH * 1.40f, (badgeText.Length >= 3 ? 34f : 27f) * scaleX)
                    : 0f;

                float insetX = 12f * scaleY;
                float rightReserve = showWardrobeBadge ? (pillW * 0.62f) : 0f;
                Rect textRect = new Rect(
                    drawRect.x + insetX,
                    drawRect.y - 1f * scaleY,
                    drawRect.width - insetX * 2f - rightReserve,
                    drawRect.height);
                float shX = Mathf.Max(1f, 1.3f * scaleY);
                float shY = Mathf.Max(1f, 1.6f * scaleY);

                GUI.color = isDisabled ? disabledShadowCol : shadowCol;
                GUI.Label(new Rect(textRect.x + shX, textRect.y + shY, textRect.width, textRect.height), label, _landingBtnLabelStyle);
                GUI.color = isDisabled ? disabledTextCol : (isActive ? activeTextCol : idleTextCol);
                GUI.Label(textRect, label, _landingBtnLabelStyle);

                // Compact golden +N badge inside the right side of the Wardrobe button when unseen unlocks exist
                if (showWardrobeBadge && _whiteTex != null)
                {
                    float marginR = 9f * scaleX;
                    Rect pillRect = new Rect(
                        drawRect.xMax - pillW - marginR,
                        drawRect.y + (drawRect.height - pillH) * 0.5f,
                        pillW,
                        pillH);
                    DrawLandingWardrobeBadge(pillRect, badgeText, isActive);
                }

                // Invisible crisp hit button matching exact pixel-art rect
                if (!subModalOpen && !isDisabled && GUI.Button(btnRect, GUIContent.none, GUIStyle.none))
                {
                    _landingFocusIdx = i;
                    ActivateLandingAction(actions[i], btnRect);
                }
            }

            GUI.color = prev;
        }

        private void DrawLandingWardrobeBadge(Rect pillRect, string badgeText, bool buttonActive)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(_landingTime * 3.8f);
            float border = Mathf.Max(1f, pillRect.height * 0.08f);

            // Subtle dark bronze rim so the golden pill pops against both dark and crimson plates
            GUI.color = CatalogColors.Hex("#3a1908");
            GUI.DrawTexture(new Rect(pillRect.x - border, pillRect.y - border, pillRect.width + border * 2f, pillRect.height + border * 2f), _whiteTex);

            // Warm gothic gold fill
            float goldBlend = buttonActive ? (0.55f + 0.35f * pulse) : (0.25f + 0.25f * pulse);
            GUI.color = Color.Lerp(CatalogColors.Hex("#cfa03c"), CatalogColors.Hex("#f2ca6b"), goldBlend);
            GUI.DrawTexture(pillRect, _whiteTex);

            // Crisp top highlight sheen
            GUI.color = new Color(1.0f, 0.95f, 0.78f, 0.52f);
            GUI.DrawTexture(new Rect(pillRect.x, pillRect.y, pillRect.width, border), _whiteTex);

            _landingBadgeStyle.fontSize = Mathf.Max(9, Mathf.RoundToInt(pillRect.height * 0.68f));
            GUI.color = CatalogColors.Hex("#1a070b");
            GUI.Label(new Rect(pillRect.x, pillRect.y - 0.5f, pillRect.width, pillRect.height), badgeText, _landingBadgeStyle);
        }

        private void DrawLandingUltrawideFlanks(Rect stage)
        {
            if (_whiteTex == null || stage.x <= 2f) return;
            Color prev = GUI.color;
            float leftW = stage.x;
            float rightX = stage.xMax;
            float rightW = Mathf.Max(0f, UiW - rightX);

            // Leger halo cramoisi-nuit prolongeant l'atmosphere du ciel autour du cadre de pierre
            Color topTint = new Color(0.11f, 0.03f, 0.09f, 0.55f);
            Color botTint = new Color(0.05f, 0.01f, 0.04f, 0.72f);
            GUI.color = topTint;
            GUI.DrawTexture(new Rect(0f, 0f, leftW, UiH * 0.52f), _whiteTex);
            GUI.DrawTexture(new Rect(rightX, 0f, rightW, UiH * 0.52f), _whiteTex);
            GUI.color = botTint;
            GUI.DrawTexture(new Rect(0f, UiH * 0.52f, leftW, UiH * 0.48f), _whiteTex);
            GUI.DrawTexture(new Rect(rightX, UiH * 0.52f, rightW, UiH * 0.48f), _whiteTex);

            // Liseret dore/cramoisi discret a la jonction du cadre en pierre
            GUI.color = new Color(0.65f, 0.14f, 0.24f, 0.32f);
            GUI.DrawTexture(new Rect(leftW - 2f, stage.y, 2f, stage.height), _whiteTex);
            GUI.DrawTexture(new Rect(rightX, stage.y, 2f, stage.height), _whiteTex);

            // Etoiles nocturnes subtiles dans les ailes ultrawide
            for (int i = 0; i < 24; i++)
            {
                bool onLeft = (i % 2) == 0;
                float flankW = onLeft ? leftW : rightW;
                if (flankW < 18f) continue;
                float u = ((i * 0.371f) % 0.84f) + 0.08f;
                float v = ((i * 0.613f) % 0.66f) + 0.06f;
                float sx = onLeft ? (u * flankW) : (rightX + u * flankW);
                float sy = v * UiH;
                float tw = 0.25f + 0.55f * (0.5f + 0.5f * Mathf.Sin(_landingTime * (1.8f + (i % 4) * 0.6f) + i * 2.1f));
                float sz = (i % 3 == 0) ? 2.5f : 1.5f;
                GUI.color = (i % 5 == 0)
                    ? new Color(0.95f, 0.42f, 0.52f, tw * 0.65f)
                    : new Color(0.96f, 0.90f, 0.94f, tw * 0.55f);
                GUI.DrawTexture(new Rect(sx, sy, sz, sz), _whiteTex);
            }

            GUI.color = prev;
        }
    }
}
