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
        private const string PrefEnemyAlertBoost = "cc_enemy_alert_boost";
        private const string PrefHaptics = "cc_haptics";
        private const string PrefLang = "cc_lang";
        private const string PrefResW = "cc_resw";
        private const string PrefResH = "cc_resh";
        private const string PrefFull = "cc_full";
        private const string PrefDisplayMode = "cc_display_mode"; // 0 = Borderless, 1 = Fullscreen, 2 = Windowed

        private static readonly Vector2Int[] StandardResolutions =
        {
            new Vector2Int(1024, 768),
            new Vector2Int(1280, 720),
            new Vector2Int(1280, 800),
            new Vector2Int(1366, 768),
            new Vector2Int(1440, 900),
            new Vector2Int(1600, 900),
            new Vector2Int(1920, 1080),
            new Vector2Int(1920, 1200),
            new Vector2Int(2560, 1080),
            new Vector2Int(2560, 1440),
            new Vector2Int(2560, 1600),
            new Vector2Int(3440, 1440),
            new Vector2Int(3840, 1600),
            new Vector2Int(3840, 2160),
            new Vector2Int(5120, 1440)
        };

        private enum PausePage
        {
            Main = 0,
            Help = 1,
            Options = 2
        }

        private bool _paused;
        private PausePage _pausePage = PausePage.Main;
        private int _pauseHelpTab;    // 0 = Commandes, 1 = Guide rapide
        private int _pauseOptionsTab; // 0 = Audio, 1 = Affichage & VFX, 2 = Langue & Jeu
        private int _pauseFocusIdx;
        private float _pausePadRepeatV;
        private float _pausePadRepeatH;
        private bool _pauseMouseHoverLocked;
        private Vector2 _pauseLastHoverMousePos;

        private float _masterVolume = 1f;
        private float _sfxVolume = 1f;
        private float _musicVolume = 1f;
        private float _lastNonZeroMasterVol = 1f;
        private float _lastNonZeroSfxVol = 1f;
        private float _lastNonZeroMusicVol = 1f;
        private float _lastAudioPreviewTime = -10f;
        private bool _enemyAlertBoostEnabled;
        private float _enemyAlertBoost = 1f;
        private bool _hapticsEnabled = true;

        private float GetEnemyAlertBoostMultiplier() => _enemyAlertBoostEnabled ? 1.25f : 1.0f;
        private int _language;                  // 0=FR, 1=EN, 2=ES, 3=DE, 4=IT, 5=PT
        private int _displayMode;               // 0=Borderless, 1=Fullscreen, 2=Windowed
        private bool _fullscreen = true;
        private readonly List<Vector2Int> _resolutions = new List<Vector2Int>();
        private Vector2Int _nativeResolution = new Vector2Int(1920, 1080);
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
            _lastNonZeroMasterVol = _masterVolume > 0.05f ? _masterVolume : 1f;
            _lastNonZeroSfxVol = _sfxVolume > 0.05f ? _sfxVolume : 1f;
            _lastNonZeroMusicVol = _musicVolume > 0.05f ? _musicVolume : 1f;

            _enemyAlertBoostEnabled = PlayerPrefs.GetInt(PrefEnemyAlertBoost, 0) == 1;
            _enemyAlertBoost = GetEnemyAlertBoostMultiplier();
            _hapticsEnabled = PlayerPrefs.GetInt(PrefHaptics, 1) == 1;
            CrimsonGamepad.HapticsEnabled = _hapticsEnabled;
            CrimsonVfxSettings.Initialize();
            SacrificeAudioCascade.Initialize();
            InitTeddyVarehimFlag();
            InitGodModeFlag();

            _language = CrimsonLoc.Language;
            CrimsonLoc.SetLanguage(_language);

            int defaultDisplayMode = (Screen.fullScreen || CrimsonSteamDeck.IsSteamDeck) ? 0 : 2;
            if (PlayerPrefs.HasKey(PrefDisplayMode))
                _displayMode = Mathf.Clamp(PlayerPrefs.GetInt(PrefDisplayMode, defaultDisplayMode), 0, 2);
            else
                _displayMode = PlayerPrefs.GetInt(PrefFull, defaultDisplayMode == 0 ? 1 : 0) == 1 ? 0 : 2;
            _fullscreen = _displayMode != 2;

            // Volume maitre gere uniformement par RetroAudioManager (evite la double attenuation et garantit la compatibilite WebGL)
            AudioListener.volume = 1f;
            if (_audio != null)
            {
                _audio.MasterVolume = _masterVolume;
                _audio.SfxVolume = _sfxVolume;
                _audio.MusicVolume = _musicVolume;
                _audio.EnemyAlertBoost = _enemyAlertBoost;
            }

            BuildResolutionList();
            int w = PlayerPrefs.GetInt(PrefResW, Screen.width);
            int h = PlayerPrefs.GetInt(PrefResH, Screen.height);
            _resIndex = FindResolution(w, h);
#if !(UNITY_WEBGL && !UNITY_EDITOR)
            if ((PlayerPrefs.HasKey(PrefResW) || PlayerPrefs.HasKey(PrefDisplayMode)) && !CrimsonSteamDeck.IsGamescope)
                ApplyResolution();
#endif
        }

        private void BuildResolutionList()
        {
            _resolutions.Clear();
            int maxW = Mathf.Max(Screen.width, Screen.currentResolution.width);
            int maxH = Mathf.Max(Screen.height, Screen.currentResolution.height);
            try
            {
                if (Display.main != null && Display.main.systemWidth >= 800 && Display.main.systemHeight >= 480)
                {
                    maxW = Mathf.Max(maxW, Display.main.systemWidth);
                    maxH = Mathf.Max(maxH, Display.main.systemHeight);
                }
            }
            catch { }

            foreach (Resolution r in Screen.resolutions)
            {
                if (r.width < 800 || r.height < 480) continue;
                maxW = Mathf.Max(maxW, r.width);
                maxH = Mathf.Max(maxH, r.height);
                Vector2Int v = new Vector2Int(r.width, r.height);
                if (!_resolutions.Contains(v)) _resolutions.Add(v);
            }

            _nativeResolution = new Vector2Int(Mathf.Max(800, maxW), Mathf.Max(480, maxH));

            // Ajoute les resolutions standards compatibles avec la taille de l'ecran
            for (int i = 0; i < StandardResolutions.Length; i++)
            {
                Vector2Int preset = StandardResolutions[i];
                if (preset.x <= _nativeResolution.x && preset.y <= _nativeResolution.y && !_resolutions.Contains(preset))
                    _resolutions.Add(preset);
            }

            Vector2Int cur = new Vector2Int(Screen.width, Screen.height);
            if (cur.x >= 640 && cur.y >= 400 && !_resolutions.Contains(cur)) _resolutions.Add(cur);
            if (_resolutions.Count == 0) _resolutions.Add(new Vector2Int(1280, 720));

            _resolutions.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
        }

        private string FormatResolutionLabel(Vector2Int r)
        {
            string ratio = GetAspectRatioTag(r.x, r.y);
            bool isNative = (r.x == _nativeResolution.x && r.y == _nativeResolution.y);
            if (isNative)
                return $"{r.x} x {r.y} ({ratio} - {T("Natif")})";
            return $"{r.x} x {r.y} ({ratio})";
        }

        private static string GetAspectRatioTag(int w, int h)
        {
            if (h <= 0) return "16:9";
            float r = (float)w / h;
            if (Mathf.Abs(r - (16f / 9f)) < 0.04f) return "16:9";
            if (Mathf.Abs(r - (16f / 10f)) < 0.04f) return "16:10";
            if (Mathf.Abs(r - (4f / 3f)) < 0.04f) return "4:3";
            if (Mathf.Abs(r - (21f / 9f)) < 0.08f) return "21:9";
            if (Mathf.Abs(r - (32f / 9f)) < 0.10f) return "32:9";
            if (Mathf.Abs(r - (32f / 10f)) < 0.08f) return "32:10";
            if (Mathf.Abs(r - (3f / 2f)) < 0.04f) return "3:2";
            int g = Gcd(w, h);
            return g > 0 ? $"{w / g}:{h / g}" : "16:9";
        }

        private static int Gcd(int a, int b)
        {
            a = Mathf.Abs(a);
            b = Mathf.Abs(b);
            while (b != 0)
            {
                int t = a % b;
                a = b;
                b = t;
            }
            return a;
        }

        private string GetDisplayModeLabel()
        {
            switch (_displayMode)
            {
                case 1: return T("Plein ecran");
                case 2: return T("Fenetre");
                default: return T("Plein ecran fenetre");
            }
        }

        private int FindResolution(int w, int h)
        {
            for (int i = 0; i < _resolutions.Count; i++)
                if (_resolutions[i].x == w && _resolutions[i].y == h) return i;
            int bestIdx = Mathf.Max(0, _resolutions.Count - 1);
            int bestDiff = int.MaxValue;
            for (int i = 0; i < _resolutions.Count; i++)
            {
                int diff = Mathf.Abs(_resolutions[i].x - w) + Mathf.Abs(_resolutions[i].y - h);
                if (diff < bestDiff)
                {
                    bestDiff = diff;
                    bestIdx = i;
                }
            }
            return bestIdx;
        }

        private void ApplyResolution()
        {
            _displayMode = Mathf.Clamp(_displayMode, 0, 2);
            _fullscreen = _displayMode != 2;
#if UNITY_WEBGL && !UNITY_EDITOR
            Screen.fullScreen = _fullscreen;
            PlayerPrefs.SetInt(PrefDisplayMode, _displayMode);
            PlayerPrefs.SetInt(PrefFull, _fullscreen ? 1 : 0);
            PlayerPrefs.Save();
            return;
#else
            if (_resolutions.Count == 0) return;
            Vector2Int r = _resolutions[Mathf.Clamp(_resIndex, 0, _resolutions.Count - 1)];
            FullScreenMode mode;
            if (_displayMode == 2)
                mode = FullScreenMode.Windowed;
            else if (_displayMode == 1)
                mode = (Application.platform == RuntimePlatform.OSXPlayer || Application.platform == RuntimePlatform.OSXEditor)
                    ? FullScreenMode.MaximizedWindow
                    : FullScreenMode.ExclusiveFullScreen;
            else
                mode = FullScreenMode.FullScreenWindow;

            Screen.SetResolution(r.x, r.y, mode);
            PlayerPrefs.SetInt(PrefResW, r.x);
            PlayerPrefs.SetInt(PrefResH, r.y);
            PlayerPrefs.SetInt(PrefDisplayMode, _displayMode);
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
            _pauseHdrCalibrationOpen = false;
            _pauseFocusIdx = 0;
            _pausePadRepeatV = 0f;
            _pausePadRepeatH = 0f;
            if (p) CrimsonGamepad.StopHaptics();
            else PlayerPrefs.Save();
        }

        private void EnsureGlobalSoundUnmuted()
        {
            if (_state != null && !_state.soundOn)
            {
                _state.soundOn = true;
                if (_audio != null) _audio.SoundEnabled = true;
            }
        }

        private void PlayAudioPreviewChime()
        {
            float now = Time.unscaledTime;
            if (now - _lastAudioPreviewTime < 0.14f) return;
            _lastAudioPreviewTime = now;
            _audio?.Play("mystery_chime");
        }

        private void SetMasterVolumeSetting(float v, bool playPreview)
        {
            _masterVolume = Mathf.Clamp01(v);
            if (_masterVolume > 0.05f) _lastNonZeroMasterVol = _masterVolume;
            if (_masterVolume > 0.001f) EnsureGlobalSoundUnmuted();
            if (_audio != null) _audio.MasterVolume = _masterVolume;
            PlayerPrefs.SetFloat(PrefVolume, _masterVolume);
            if (playPreview && _masterVolume > 0.001f && _sfxVolume > 0.001f) PlayAudioPreviewChime();
        }

        private void SetSfxVolumeSetting(float v, bool playPreview)
        {
            _sfxVolume = Mathf.Clamp01(v);
            if (_sfxVolume > 0.05f) _lastNonZeroSfxVol = _sfxVolume;
            if (_sfxVolume > 0.001f) EnsureGlobalSoundUnmuted();
            if (_audio != null) _audio.SfxVolume = _sfxVolume;
            PlayerPrefs.SetFloat(PrefSfxVolume, _sfxVolume);
            if (playPreview && _sfxVolume > 0.001f && _masterVolume > 0.001f) PlayAudioPreviewChime();
        }

        private void SetMusicVolumeSetting(float v)
        {
            _musicVolume = Mathf.Clamp01(v);
            if (_musicVolume > 0.05f) _lastNonZeroMusicVol = _musicVolume;
            if (_musicVolume > 0.001f) EnsureGlobalSoundUnmuted();
            if (_audio != null) _audio.MusicVolume = _musicVolume;
            PlayerPrefs.SetFloat(PrefMusicVolume, _musicVolume);
            PlayerPrefs.SetInt(PrefMusic, _musicVolume > 0.001f ? 1 : 0);
        }

        private void ToggleMasterMute()
        {
            if (_masterVolume > 0.001f) SetMasterVolumeSetting(0f, false);
            else SetMasterVolumeSetting(Mathf.Clamp(_lastNonZeroMasterVol, 0.2f, 1f), true);
        }

        private void ToggleSfxMute()
        {
            if (_sfxVolume > 0.001f) SetSfxVolumeSetting(0f, false);
            else SetSfxVolumeSetting(Mathf.Clamp(_lastNonZeroSfxVol, 0.2f, 1f), true);
        }

        private void ToggleMusicMute()
        {
            if (_musicVolume > 0.001f) SetMusicVolumeSetting(0f);
            else SetMusicVolumeSetting(Mathf.Clamp(_lastNonZeroMusicVol, 0.2f, 1f));
        }

        private void ResetAudioSettingsToDefault()
        {
            EnsureGlobalSoundUnmuted();
            SetMasterVolumeSetting(1f, false);
            SetSfxVolumeSetting(1f, false);
            SetMusicVolumeSetting(1f);
            _enemyAlertBoostEnabled = false;
            _enemyAlertBoost = GetEnemyAlertBoostMultiplier();
            if (_audio != null) _audio.EnemyAlertBoost = _enemyAlertBoost;
            PlayerPrefs.SetInt(PrefEnemyAlertBoost, 0);
            SacrificeAudioCascade.SetEnabled(true);
            PlayerPrefs.Save();
            PlayAudioPreviewChime();
            ShowToast(T("Audio reinitialise a 100%."));
        }

        private void ToggleSacrificeDopamineAudioSetting(bool playPreview)
        {
            bool enabled = SacrificeAudioCascade.Toggle();
            if (playPreview && _sfxVolume > 0.001f)
            {
                if (enabled) _audio?.PlaySacrificeHarpPreview();
                else _audio?.Play("click");
            }
            ShowToast(enabled
                ? CrimsonLoc.Pick6(
                    "Cascade sonore de sacrifice ACTIVEE.",
                    "Rising sacrifice audio ON.",
                    "Audio ascendente de sacrificio ACTIVADO.",
                    "Steigender Opfersound AKTIVIERT.",
                    "Audio sacrificio ascendente ATTIVATO.",
                    "Audio ascendente de sacrificio ATIVADO.")
                : CrimsonLoc.Pick6(
                    "Cascade sonore de sacrifice DESACTIVEE (son classique).",
                    "Rising sacrifice audio OFF (classic sound).",
                    "Audio ascendente de sacrificio DESACTIVADO (sonido clasico).",
                    "Steigender Opfersound DEAKTIVIERT (klassischer Sound).",
                    "Audio sacrificio ascendente DISATTIVATO (suono classico).",
                    "Audio ascendente de sacrificio DESATIVADO (som classico)."));
        }

        private void ToggleEnemyAlertBoostSetting(bool playPreview)
        {
            _enemyAlertBoostEnabled = !_enemyAlertBoostEnabled;
            _enemyAlertBoost = GetEnemyAlertBoostMultiplier();
            if (_audio != null) _audio.EnemyAlertBoost = _enemyAlertBoost;
            PlayerPrefs.SetInt(PrefEnemyAlertBoost, _enemyAlertBoostEnabled ? 1 : 0);
            PlayerPrefs.Save();
            if (playPreview && _sfxVolume > 0.001f)
                _audio?.Play("inquisitor_aim");
        }

        private void SetLanguageSetting(int langIdx)
        {
            int count = CrimsonLoc.LanguageNames.Length;
            _language = ((langIdx % count) + count) % count;
            CrimsonLoc.SetLanguage(_language);
            _audio?.Play("mystery_chime");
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
                case PausePage.Main: return 9;
                case PausePage.Help: return (_pauseHelpTab == 1 && CanReplayVictoryInPause()) ? 3 : 2;
                case PausePage.Options:
                    if (_pauseOptionsTab == 0) return 8;
                    if (_pauseOptionsTab == 1) return 7;
                    if (_pauseOptionsTab == 2) return GetPauseHdrTabItemCount();
                    return 5;
                default: return 1;
            }
        }

        private bool IsPauseMainItemSelectable(int idx)
        {
            if (idx == 1 || idx == 7) return CanSaveCurrentAliveRun();
            if (idx == 6) return !_isDead;
            return true;
        }

        private void StepPauseSubTab(int delta)
        {
            if (_pausePage == PausePage.Help)
            {
                _pauseHelpTab = (_pauseHelpTab + delta + 2) % 2;
                _pauseFocusIdx = _pauseHelpTab == 0 ? 1 : 0;
                if (_pauseHelpTab == 0) GamepadVectorDiagram.ResetAnimationState();
                _audio?.Play("click");
            }
            else if (_pausePage == PausePage.Options)
            {
                _pauseHdrCalibrationOpen = false;
                _pauseOptionsTab = (_pauseOptionsTab + delta + 4) % 4;
                _pauseFocusIdx = 0;
                _audio?.Play("click");
            }
        }

        private void HandlePauseInput()
        {
            if (_isDead || _showVictoryOverlay || _showConfirmModal || _modalClosedThisFrame
                || _showMapSelectorModal || _mapSelectorClosedThisFrame || _showWardrobeModal
                || _wardrobeClosedThisFrame || IsVictorySequenceActive() || IsMorganaIntroLocked()) return;

            bool tutorialSkipChord = !_paused && _state != null && !_state.tutorialCompleted
                && PadHeld(PadButton.Select) && PadHeld(PadButton.Start);
            bool toggleKey = Input.GetKeyDown(KeyCode.P) || (!tutorialSkipChord && PadDown(PadButton.Start));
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
                if (_pausePage == PausePage.Options && _pauseOptionsTab == 2 && _pauseHdrCalibrationOpen)
                {
                    _pauseHdrCalibrationOpen = false;
                    _pauseFocusIdx = 8;
                    _audio?.Play("click");
                    return;
                }
                if (_pausePage != PausePage.Main)
                {
                    _pauseHdrCalibrationOpen = false;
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
                int tries = 0;
                do
                {
                    _pauseFocusIdx = (_pauseFocusIdx + navV + itemCount) % itemCount;
                    tries++;
                }
                while (_pausePage == PausePage.Main && !IsPauseMainItemSelectable(_pauseFocusIdx) && tries < itemCount);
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

            if (_pausePage == PausePage.Help && _pauseHelpTab == 0 && PadDown(PadButton.Y))
            {
                GamepadVectorDiagram.PreviewStyleMode = (GamepadVectorDiagram.PreviewStyleMode + 1) % 4;
                _audio?.Play("click");
                return;
            }

            if (navH != 0)
            {
                _pauseMouseHoverLocked = true;
                if (_pausePage == PausePage.Help)
                {
                    _pauseFocusIdx = (_pauseFocusIdx + navH + itemCount) % itemCount;
                }
                else if (_pausePage == PausePage.Options)
                {
                    if (_pauseOptionsTab == 0 && _pauseFocusIdx >= 6)
                        _pauseFocusIdx = _pauseFocusIdx == 6 ? 7 : 6;
                    else if (_pauseOptionsTab == 2 && _pauseFocusIdx >= 8)
                        _pauseFocusIdx = 8 + ((_pauseFocusIdx - 8 + navH + 3) % 3);
                    else if (_pauseOptionsTab == 3 && _pauseFocusIdx >= 3)
                        _pauseFocusIdx = _pauseFocusIdx == 3 ? 4 : 3;
                    else
                        AdjustOptionByStep(_pauseFocusIdx, navH);
                }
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
                    float nextMaster = Mathf.Clamp01(Mathf.Round((_masterVolume + dir * 0.1f) * 10f) / 10f);
                    SetMasterVolumeSetting(nextMaster, true);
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
                    ToggleEnemyAlertBoostSetting(true);
                }
                else if (idx == 4)
                {
                    ToggleHapticsSetting();
                }
                else if (idx == 5)
                {
                    ToggleSacrificeDopamineAudioSetting(true);
                }
            }
            else if (_pauseOptionsTab == 1)
            {
                if (idx == 0 && _resolutions.Count > 0)
                {
                    _resIndex = (_resIndex + dir + _resolutions.Count) % _resolutions.Count;
                    ApplyResolution();
                    _audio?.Play("mystery_chime");
                }
                else if (idx == 1)
                {
                    _displayMode = (_displayMode + dir + 3) % 3;
                    ApplyResolution();
                    _audio?.Play("mystery_chime");
                }
                else if (idx == 2)
                {
                    int nextVfx = (CrimsonVfxSettings.VfxLevel + dir + CrimsonVfxSettings.LevelCount) % CrimsonVfxSettings.LevelCount;
                    CrimsonVfxSettings.SetVfxLevel(nextVfx);
                    PlayerPrefs.Save();
                    _audio?.Play("mystery_chime");
                }
                else if (idx == 3)
                {
                    CrimsonVfxSettings.SetScreenShakeEnabled(!CrimsonVfxSettings.ScreenShakeEnabled);
                    PlayerPrefs.Save();
                    _audio?.Play("mystery_chime");
                }
                else if (idx == 4)
                {
                    int count = CrimsonSteamDeck.UiScaleMultipliers.Length;
                    CrimsonSteamDeck.SetUiScaleMode((CrimsonSteamDeck.UiScaleMode + dir + count) % count);
                    _audio?.Play("mystery_chime");
                }
                else if (idx == 5)
                {
                    int count = CrimsonSteamDeck.FpsCapValues.Length;
                    CrimsonSteamDeck.SetFpsCapMode((CrimsonSteamDeck.FpsCapMode + dir + count) % count);
                    _audio?.Play("mystery_chime");
                }
            }
            else if (_pauseOptionsTab == 2)
            {
                AdjustPauseHdrOptionByStep(idx, dir);
            }
            else
            {
                if (idx == 0)
                {
                    SetLanguageSetting(_language + dir);
                }
                else if (idx == 1)
                {
                    ToggleGodModeSetting();
                }
                else if (idx == 2)
                {
                    ToggleTeddyVarehimTestFlag();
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
                    case 2: SetPaused(false); OpenWardrobeModal(returnToPause: true); break;
                    case 3: SetPaused(false); OpenMapSelectorModal(returnToPause: true); break;
                    case 4: _pausePage = PausePage.Help; _pauseHelpTab = 0; _pauseFocusIdx = 1; GamepadVectorDiagram.ResetAnimationState(); break;
                    case 5: _pausePage = PausePage.Options; _pauseOptionsTab = 0; _pauseFocusIdx = 0; break;
                    case 6: TriggerRestartRunFromPause(); break;
                    case 7: TriggerSaveAndReturnToMenuConfirm(); break;
                    case 8: TriggerQuitConfirm(); break;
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
                        _pauseFocusIdx = 4;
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
                        _pauseFocusIdx = 4;
                    }
                }
            }
            else if (_pausePage == PausePage.Options)
            {
                if (_pauseOptionsTab == 0)
                {
                    if (_pauseFocusIdx == 0) ToggleMasterMute();
                    else if (_pauseFocusIdx == 1) ToggleSfxMute();
                    else if (_pauseFocusIdx == 2) ToggleMusicMute();
                    else if (_pauseFocusIdx == 3) ToggleEnemyAlertBoostSetting(true);
                    else if (_pauseFocusIdx == 4) ToggleHapticsSetting();
                    else if (_pauseFocusIdx == 5) ToggleSacrificeDopamineAudioSetting(true);
                    else if (_pauseFocusIdx == 6) ResetAudioSettingsToDefault();
                    else if (_pauseFocusIdx == 7) { _pausePage = PausePage.Main; _pauseFocusIdx = 5; }
                }
                else if (_pauseOptionsTab == 1)
                {
                    if (_pauseFocusIdx >= 0 && _pauseFocusIdx <= 5) AdjustOptionByStep(_pauseFocusIdx, 1);
                    else if (_pauseFocusIdx == 6) { _pausePage = PausePage.Main; _pauseFocusIdx = 5; }
                }
                else if (_pauseOptionsTab == 2)
                {
                    ActivateFocusedPauseHdrItem();
                }
                else
                {
                    if (_pauseFocusIdx == 0 || _pauseFocusIdx == 1 || _pauseFocusIdx == 2) AdjustOptionByStep(_pauseFocusIdx, 1);
                    else if (_pauseFocusIdx == 3) TriggerEraseConfirm();
                    else if (_pauseFocusIdx == 4) { _pausePage = PausePage.Main; _pauseFocusIdx = 5; }
                }
            }
        }

        private Action BuildReturnToPauseCancelCallback(bool wasPaused, PausePage page, int focusIdx)
        {
            if (!wasPaused || _onLandingScreen) return null;
            return () =>
            {
                SetPaused(true);
                _pausePage = page;
                _pauseFocusIdx = focusIdx;
            };
        }

        private void TriggerRestartRunFromPause()
        {
            if (_isDead) return;
            Action onCancel = BuildReturnToPauseCancelCallback(_paused, _pausePage, _pauseFocusIdx);
            SetPaused(false);
            bool afterVictory = _state != null && _state.eternalNightAchieved;
            OpenConfirm(
                CrimsonLoc.Pick("Recommencer la run ?", "Restart run?", "Reiniciar partida?"),
                afterVictory
                    ? CrimsonLoc.Pick6(
                        "Lancer une nouvelle partie sur cette carte ? Sang, Ameliorations, Roses et Reliques repartent a zero (tes recompenses et ton Armoire sont conservees).",
                        "Start a fresh run on this map? Blood, Upgrades, Roses and Relics reset to zero (your rewards and Wardrobe are kept).",
                        "Empezar una nueva partida en este mapa? Sangre, Mejoras, Rosas y Reliquias vuelven a cero (tus premios y Armario se conservan).",
                        "Neuen Lauf auf dieser Karte starten? Blut, Upgrades, Rosen und Relikte werden zuruckgesetzt (Belohnungen und Garderobe bleiben erhalten).",
                        "Avviare una nuova partita su questa mappa? Sangue, Potenziamenti, Rose e Reliquie tornano a zero (premi e Guardaroba restano salvati).",
                        "Iniciar uma nova partida neste mapa? Sangue, Melhorias, Rosas e Reliquias voltam a zero (recompensas e Guarda-Roupa sao mantidos).")
                    : CrimsonLoc.Pick(
                        "Recommencer cette run a zero ? Tes Roses Eternelles et tes Reliques sont conservees.",
                        "Restart this run from scratch? Your Eternal Roses and Relics are kept.",
                        "Reiniciar esta partida desde cero? Tus Rosas Eternas y Reliquias se conservan."),
                () =>
                {
                    if (afterVictory)
                        ResetMapChallengeKeepRewards();
                    else
                        ResetRunKeepMeta();
                    SaveGame(false);
                    ShowToast(CrimsonLoc.Pick(
                        "Nouvelle partie commencee !",
                        "New run started!",
                        "Partida reiniciada!"));
                },
                onCancel);
        }

        private void TriggerEraseConfirm()
        {
            Action onCancel = BuildReturnToPauseCancelCallback(_paused, _pausePage, _pauseFocusIdx);
            SetPaused(false);
            OpenConfirm(
                T("Reinitialiser ?"),
                T("Tout effacer (Sang, Meute, Ameliorations et Roses) pour repartir de zero ?"),
                () =>
                {
                    ResetEverythingInternal();
                    ShowToast(T("Partie reinitialisee."));
                },
                onCancel,
                defaultCancel: true);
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
            Action onCancel = BuildReturnToPauseCancelCallback(_paused, _pausePage, _pauseFocusIdx);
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
                SaveAliveRunAndReturnToLanding,
                onCancel);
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
