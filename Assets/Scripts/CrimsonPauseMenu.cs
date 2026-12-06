using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    // Menu pause structure en sous-menus (Reprendre / Commandes / Options / Codex / Quitter).
    // Navigation fluide souris, clavier et manette. Zero emoji.
    public partial class CrimsonCampusManager
    {
        private const string PrefVolume = "cc_volume";
        private const string PrefSfxVolume = "cc_sfx_vol";
        private const string PrefMusicVolume = "cc_music_vol";
        private const string PrefMusic = "cc_music";
        private const string PrefHaptics = "cc_haptics";
        private const string PrefLang = "cc_lang";
        private const string PrefResW = "cc_resw";
        private const string PrefResH = "cc_resh";
        private const string PrefFull = "cc_full";

        private static readonly string[] LanguageNames = { "Francais", "English", "Espanol" };

        private enum PausePage
        {
            Main = 0,
            Help = 1,
            Options = 2
        }

        private bool _paused;
        private PausePage _pausePage = PausePage.Main;
        private int _pauseHelpTab;    // 0 = Commandes, 1 = Guide rapide
        private int _pauseOptionsTab; // 0 = Audio & Jeu, 1 = Affichage
        private int _pauseFocusIdx;
        private float _pausePadRepeatV;
        private float _pausePadRepeatH;
        private bool _pauseMouseHoverLocked;
        private Vector2 _pauseLastHoverMousePos;

        private float _masterVolume = 1f;
        private float _sfxVolume = 1f;
        private float _musicVolume = 1f;
        private bool _hapticsEnabled = true;
        private int _language;                  // 0 = FR, 1 = EN, 2 = ES
        private bool _fullscreen = true;
        private readonly List<Vector2Int> _resolutions = new List<Vector2Int>();
        private int _resIndex;

        // Traductions centralisees dans CrimsonLoc
        private string T(string fr)
        {
            return CrimsonLoc.T(fr);
        }

        private void InitSettings()
        {
            _masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefVolume, 1f));
            _sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefSfxVolume, 1f));
            float defaultMusicVol = PlayerPrefs.GetInt(PrefMusic, 1) == 1 ? 1f : 0f;
            _musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMusicVolume, defaultMusicVol));
            _hapticsEnabled = PlayerPrefs.GetInt(PrefHaptics, 1) == 1;
            CrimsonGamepad.HapticsEnabled = _hapticsEnabled;
            InitTeddyVarehimFlag();
            _language = Mathf.Clamp(PlayerPrefs.GetInt(PrefLang, 0), 0, LanguageNames.Length - 1);
            CrimsonLoc.SetLanguage(_language);
            _fullscreen = PlayerPrefs.GetInt(PrefFull, (Screen.fullScreen || CrimsonSteamDeck.IsSteamDeck) ? 1 : 0) == 1;
            AudioListener.volume = _masterVolume;

            BuildResolutionList();
            int w = PlayerPrefs.GetInt(PrefResW, Screen.width);
            int h = PlayerPrefs.GetInt(PrefResH, Screen.height);
            _resIndex = FindResolution(w, h);
#if !(UNITY_WEBGL && !UNITY_EDITOR)
            if (PlayerPrefs.HasKey(PrefResW) && !CrimsonSteamDeck.IsGamescope) ApplyResolution();
#endif
        }

        private void BuildResolutionList()
        {
            _resolutions.Clear();
            foreach (Resolution r in Screen.resolutions)
            {
                if (r.width < 800 || r.height < 480) continue;
                Vector2Int v = new Vector2Int(r.width, r.height);
                if (!_resolutions.Contains(v)) _resolutions.Add(v);
            }
            Vector2Int cur = new Vector2Int(Screen.width, Screen.height);
            if (!_resolutions.Contains(cur)) _resolutions.Add(cur);
            _resolutions.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
        }

        private int FindResolution(int w, int h)
        {
            for (int i = 0; i < _resolutions.Count; i++)
                if (_resolutions[i].x == w && _resolutions[i].y == h) return i;
            return Mathf.Max(0, _resolutions.Count - 1);
        }

        private void ApplyResolution()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            Screen.fullScreen = _fullscreen;
            PlayerPrefs.SetInt(PrefFull, _fullscreen ? 1 : 0);
            PlayerPrefs.Save();
            return;
#else
            if (_resolutions.Count == 0) return;
            Vector2Int r = _resolutions[Mathf.Clamp(_resIndex, 0, _resolutions.Count - 1)];
            Screen.SetResolution(r.x, r.y, _fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
            PlayerPrefs.SetInt(PrefResW, r.x);
            PlayerPrefs.SetInt(PrefResH, r.y);
            PlayerPrefs.SetInt(PrefFull, _fullscreen ? 1 : 0);
            PlayerPrefs.Save();
#endif
        }

        private void SetPaused(bool p)
        {
            _paused = p;
            _pausePage = PausePage.Main;
            _pauseHelpTab = 0;
            _pauseOptionsTab = 0;
            _pauseFocusIdx = 0;
            _pausePadRepeatV = 0f;
            _pausePadRepeatH = 0f;
            if (p) CrimsonGamepad.StopHaptics();
            else PlayerPrefs.Save();
        }

        private void SetSfxVolumeSetting(float v, bool playPreview)
        {
            _sfxVolume = Mathf.Clamp01(v);
            if (_audio != null) _audio.SfxVolume = _sfxVolume;
            PlayerPrefs.SetFloat(PrefSfxVolume, _sfxVolume);
            if (playPreview && _sfxVolume > 0.001f) _audio?.Play("mystery_chime");
        }

        private void SetMusicVolumeSetting(float v)
        {
            _musicVolume = Mathf.Clamp01(v);
            if (_audio != null) _audio.MusicVolume = _musicVolume;
            PlayerPrefs.SetFloat(PrefMusicVolume, _musicVolume);
            PlayerPrefs.SetInt(PrefMusic, _musicVolume > 0.001f ? 1 : 0);
        }

        private void ToggleHapticsSetting()
        {
            _hapticsEnabled = !_hapticsEnabled;
            CrimsonGamepad.HapticsEnabled = _hapticsEnabled;
            PlayerPrefs.SetInt(PrefHaptics, _hapticsEnabled ? 1 : 0);
            PlayerPrefs.Save();
            if (_hapticsEnabled) TriggerHapticOptionConfirm();
        }

        private bool CanReplayVictoryInPause()
        {
            return _state != null && _state.eternalNightAchieved;
        }

        private int GetPausePageItemCount()
        {
            switch (_pausePage)
            {
                case PausePage.Main: return 8;
                case PausePage.Help: return (_pauseHelpTab == 1 && CanReplayVictoryInPause()) ? 3 : 2;
                case PausePage.Options: return _pauseOptionsTab == 0 ? 8 : 5;
                default: return 1;
            }
        }

        private void StepPauseSubTab(int delta)
        {
            if (_pausePage == PausePage.Help)
            {
                _pauseHelpTab = (_pauseHelpTab + delta + 2) % 2;
                _pauseFocusIdx = 0;
                if (_pauseHelpTab == 0) GamepadVectorDiagram.ResetAnimationState();
                _audio?.Play("click");
            }
            else if (_pausePage == PausePage.Options)
            {
                _pauseOptionsTab = (_pauseOptionsTab + delta + 2) % 2;
                _pauseFocusIdx = 0;
                _audio?.Play("click");
            }
        }

        private void HandlePauseInput()
        {
            if (_isDead || _showConfirmModal || _modalClosedThisFrame || _showMapSelectorModal || _mapSelectorClosedThisFrame || IsVictorySequenceActive()) return;

            bool toggleKey = Input.GetKeyDown(KeyCode.P) || PadDown(PadButton.Start);
            bool escOrBack = Input.GetKeyDown(KeyCode.Escape) || (_paused && PadDown(PadButton.B));

            if (!_paused)
            {
                if (_drawerOpen && Input.GetKeyDown(KeyCode.Escape))
                {
                    CloseDrawerAndMerchant();
                    return;
                }
                if (toggleKey || escOrBack) SetPaused(true);
                return;
            }

            if (toggleKey)
            {
                SetPaused(false);
                return;
            }

            if (escOrBack)
            {
                if (_pausePage != PausePage.Main)
                {
                    _pausePage = PausePage.Main;
                    _pauseFocusIdx = 0;
                }
                else
                {
                    SetPaused(false);
                }
                return;
            }

            float udt = Mathf.Min(0.06f, Time.unscaledDeltaTime);
            if (_pausePadRepeatV > 0f) _pausePadRepeatV = Mathf.Max(0f, _pausePadRepeatV - udt);
            if (_pausePadRepeatH > 0f) _pausePadRepeatH = Mathf.Max(0f, _pausePadRepeatH - udt);

            int itemCount = GetPausePageItemCount();
            Vector2 padMove = CrimsonGamepad.MoveVector;

            int navV = 0;
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.Z) || PadDown(PadButton.DpadUp))
            {
                navV = -1;
                _pausePadRepeatV = 0.22f;
            }
            else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S) || PadDown(PadButton.DpadDown))
            {
                navV = 1;
                _pausePadRepeatV = 0.22f;
            }
            else
            {
                float av = padMove.y;
                if (Mathf.Abs(av) > 0.55f)
                {
                    if (_pausePadRepeatV <= 0f)
                    {
                        navV = av > 0f ? -1 : 1;
                        _pausePadRepeatV = 0.20f;
                    }
                }
                else _pausePadRepeatV = 0f;
            }

            if (navV != 0 && itemCount > 0)
            {
                _pauseFocusIdx = (_pauseFocusIdx + navV + itemCount) % itemCount;
                _pauseMouseHoverLocked = true;
            }

            int navH = 0;
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.Q) || PadDown(PadButton.DpadLeft))
            {
                navH = -1;
                _pausePadRepeatH = 0.22f;
            }
            else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D) || PadDown(PadButton.DpadRight))
            {
                navH = 1;
                _pausePadRepeatH = 0.22f;
            }
            else
            {
                float ah = padMove.x;
                if (Mathf.Abs(ah) > 0.55f)
                {
                    if (_pausePadRepeatH <= 0f)
                    {
                        navH = ah > 0f ? 1 : -1;
                        _pausePadRepeatH = 0.20f;
                    }
                }
                else _pausePadRepeatH = 0f;
            }

            if (_pausePage == PausePage.Help || _pausePage == PausePage.Options)
            {
                if (PadDown(PadButton.LB) || PadDown(PadButton.LT) || Input.GetKeyDown(KeyCode.PageUp))
                {
                    StepPauseSubTab(-1);
                    return;
                }
                if (PadDown(PadButton.RB) || PadDown(PadButton.RT) || Input.GetKeyDown(KeyCode.PageDown))
                {
                    StepPauseSubTab(1);
                    return;
                }
            }

            if (navH != 0)
            {
                _pauseMouseHoverLocked = true;
                if (_pausePage == PausePage.Options)
                    AdjustOptionByStep(_pauseFocusIdx, navH);
                else if (_pausePage == PausePage.Help)
                    StepPauseSubTab(navH);
            }

            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space) || PadDown(PadButton.A))
            {
                ActivateFocusedPauseItem();
            }
        }

        private void AdjustOptionByStep(int idx, int dir)
        {
            if (_pauseOptionsTab == 0)
            {
                if (idx == 0)
                {
                    _masterVolume = Mathf.Clamp01(Mathf.Round((_masterVolume + dir * 0.1f) * 10f) / 10f);
                    AudioListener.volume = _masterVolume;
                    PlayerPrefs.SetFloat(PrefVolume, _masterVolume);
                }
                else if (idx == 1)
                {
                    float nextSfx = Mathf.Clamp01(Mathf.Round((_sfxVolume + dir * 0.1f) * 10f) / 10f);
                    SetSfxVolumeSetting(nextSfx, true);
                }
                else if (idx == 2)
                {
                    float nextMusic = Mathf.Clamp01(Mathf.Round((_musicVolume + dir * 0.1f) * 10f) / 10f);
                    SetMusicVolumeSetting(nextMusic);
                }
                else if (idx == 3)
                {
                    ToggleHapticsSetting();
                }
                else if (idx == 4)
                {
                    _language = (_language + dir + LanguageNames.Length) % LanguageNames.Length;
                    CrimsonLoc.SetLanguage(_language);
                }
                else if (idx == 5)
                {
                    ToggleTeddyVarehimTestFlag();
                }
            }
            else
            {
                if (idx == 0 && _resolutions.Count > 0)
                {
                    _resIndex = (_resIndex + dir + _resolutions.Count) % _resolutions.Count;
                    ApplyResolution();
                }
                else if (idx == 1)
                {
                    _fullscreen = !_fullscreen;
                    ApplyResolution();
                }
                else if (idx == 2)
                {
                    int count = CrimsonSteamDeck.UiScaleMultipliers.Length;
                    CrimsonSteamDeck.SetUiScaleMode((CrimsonSteamDeck.UiScaleMode + dir + count) % count);
                }
                else if (idx == 3)
                {
                    int count = CrimsonSteamDeck.FpsCapValues.Length;
                    CrimsonSteamDeck.SetFpsCapMode((CrimsonSteamDeck.FpsCapMode + dir + count) % count);
                }
            }
        }

        private void ActivateFocusedPauseItem()
        {
            if (_pausePage == PausePage.Main)
            {
                switch (_pauseFocusIdx)
                {
                    case 0: SetPaused(false); break;
                    case 1: TriggerSaveFromPause(); break;
                    case 2: SetPaused(false); OpenMapSelectorModal(); break;
                    case 3: _pausePage = PausePage.Help; _pauseHelpTab = 0; _pauseFocusIdx = 0; GamepadVectorDiagram.ResetAnimationState(); break;
                    case 4: _pausePage = PausePage.Options; _pauseOptionsTab = 0; _pauseFocusIdx = 0; break;
                    case 5: TriggerRestartRunFromPause(); break;
                    case 6: TriggerSaveAndReturnToMenuConfirm(); break;
                    case 7: TriggerQuitConfirm(); break;
                }
            }
            else if (_pausePage == PausePage.Help)
            {
                if (_pauseHelpTab == 0)
                {
                    if (_pauseFocusIdx == 0)
                    {
                        SetPaused(false);
                        RestartTutorial();
                    }
                    else
                    {
                        _pausePage = PausePage.Main;
                        _pauseFocusIdx = 3;
                    }
                }
                else
                {
                    bool hasVictoryReplay = CanReplayVictoryInPause();
                    if (_pauseFocusIdx == 0)
                    {
                        OpenStoryCinematic(true);
                    }
                    else if (hasVictoryReplay && _pauseFocusIdx == 1)
                    {
                        OpenVictoryStoryCinematic(returnToPause: true, returnToVictoryOverlay: false, isReplay: true);
                    }
                    else
                    {
                        _pausePage = PausePage.Main;
                        _pauseFocusIdx = 3;
                    }
                }
            }
            else if (_pausePage == PausePage.Options)
            {
                if (_pauseOptionsTab == 0)
                {
                    if (_pauseFocusIdx == 1) SetSfxVolumeSetting(_sfxVolume > 0.001f ? 0f : 1f, true);
                    else if (_pauseFocusIdx == 2) SetMusicVolumeSetting(_musicVolume > 0.001f ? 0f : 1f);
                    else if (_pauseFocusIdx == 3 || _pauseFocusIdx == 4 || _pauseFocusIdx == 5) AdjustOptionByStep(_pauseFocusIdx, 1);
                    else if (_pauseFocusIdx == 6) TriggerEraseConfirm();
                    else if (_pauseFocusIdx == 7) { _pausePage = PausePage.Main; _pauseFocusIdx = 4; }
                }
                else
                {
                    if (_pauseFocusIdx >= 0 && _pauseFocusIdx <= 3) AdjustOptionByStep(_pauseFocusIdx, 1);
                    else if (_pauseFocusIdx == 4) { _pausePage = PausePage.Main; _pauseFocusIdx = 4; }
                }
            }
        }

        private void TriggerRestartRunFromPause()
        {
            if (_isDead) return;
            SetPaused(false);
            OpenConfirm(
                CrimsonLoc.Pick("Recommencer la run ?", "Restart run?", "Reiniciar partida?"),
                CrimsonLoc.Pick(
                    "Recommencer cette run a zero ? Tes Roses Eternelles et tes Reliques sont conservees.",
                    "Restart this run from scratch? Your Eternal Roses and Relics are kept.",
                    "Reiniciar esta partida desde cero? Tus Rosas Eternas y Reliquias se conservan."),
                () =>
                {
                    ResetRunKeepMeta();
                    SaveGame(false);
                    ShowToast(CrimsonLoc.Pick(
                        "Nouvelle partie commencee !",
                        "New run started!",
                        "Partida reiniciada!"));
                });
        }

        private void TriggerEraseConfirm()
        {
            SetPaused(false);
            OpenConfirm(
                T("Reinitialiser ?"),
                T("Tout effacer (Sang, Meute, Ameliorations et Roses) pour repartir de zero ?"),
                () =>
                {
                    ResetEverythingInternal();
                    ShowToast(T("Partie reinitialisee."));
                });
        }

        private void TriggerSaveFromPause()
        {
            if (!CanSaveCurrentAliveRun()) return;
            SaveAliveRunManually();
            TriggerHapticOptionConfirm();
        }

        private void TriggerSaveAndReturnToMenuConfirm()
        {
            if (!CanSaveCurrentAliveRun()) return;
            SetPaused(false);
            OpenConfirm(
                CrimsonLoc.Pick(
                    "Sauvegarder et quitter la partie ?",
                    "Save and return to menu?",
                    "Guardar y volver al menu?"),
                CrimsonLoc.Pick(
                    "Ta partie en cours sera sauvegardee. Tu pourras la reprendre plus tard avec CONTINUER.",
                    "Your current run will be saved. You can resume it later via CONTINUE.",
                    "Tu partida actual se guardara. Podras retomarla mas tarde desde CONTINUAR."),
                SaveAliveRunAndReturnToLanding);
        }

        private void TriggerQuitConfirm()
        {
            bool savingLiveRun = CanSaveCurrentAliveRun();
            SetPaused(false);
            if (savingLiveRun)
            {
                OpenConfirm(
                    CrimsonLoc.Pick(
                        "Sauvegarder et quitter le jeu ?",
                        "Save and quit game?",
                        "Guardar y salir del juego?"),
                    CrimsonLoc.Pick(
                        "Ta partie en cours sera sauvegardee. Tu la retrouveras en cliquant sur CONTINUER.",
                        "Your current run will be saved. Click CONTINUE next time to pick up where you left off.",
                        "Tu partida actual se guardara. Podras retomarla al pulsar CONTINUAR."),
                    () =>
                    {
                        CaptureAliveRunSnapshotToState();
                        SaveGame(false);
#if UNITY_WEBGL && !UNITY_EDITOR
                        SaveAliveRunAndReturnToLanding();
#else
                        Application.Quit();
#endif
                    });
                return;
            }

            OpenConfirm(
                T("Quitter le jeu ?"),
                T("Ta progression est sauvegardee automatiquement."),
                () =>
                {
                    SaveGame(false);
#if UNITY_WEBGL && !UNITY_EDITOR
                    ShowToast(CrimsonLoc.Pick(
                        "Sauvegarde OK ! Fermez l'onglet et la fenetre noire pour quitter.",
                        "Saved! Close this tab and the console window to exit.",
                        "Guardado! Cierra la pestana y la ventana consola para salir."));
#else
                    Application.Quit();
#endif
                });
        }

        private void DrawPauseFocusFrame(Rect r, bool focused)
        {
            if (!focused) return;
            Color prev = GUI.color;
            float p = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 8f);
            GUI.color = new Color(0.92f, 0.78f, 0.80f, p * 0.88f);
            GUI.DrawTexture(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, 2f), _whiteTex);
            GUI.DrawTexture(new Rect(r.x - 2f, r.yMax, r.width + 4f, 2f), _whiteTex);
            GUI.DrawTexture(new Rect(r.x - 2f, r.y - 2f, 2f, r.height + 4f), _whiteTex);
            GUI.DrawTexture(new Rect(r.xMax, r.y - 2f, 2f, r.height + 4f), _whiteTex);
            GUI.color = prev;
        }

        private bool DrawPauseMenuButton(string id, Rect r, string label, GUIStyle style, int focusIndex)
        {
            if (!_usingGamepad && Event.current != null && Event.current.type == EventType.Repaint)
            {
                Vector2 mp = Event.current.mousePosition;
                if ((mp - _pauseLastHoverMousePos).sqrMagnitude >= 4f)
                {
                    _pauseLastHoverMousePos = mp;
                    _pauseMouseHoverLocked = false;
                }
                if (!_pauseMouseHoverLocked && r.Contains(mp))
                    _pauseFocusIdx = focusIndex;
            }

            bool clicked = DrawBloodyButton(id, r, label, style);
            DrawPauseFocusFrame(r, _pauseFocusIdx == focusIndex);
            return clicked;
        }
    }
}
