using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager : MonoBehaviour
    {
        [Header("Dash Chauve-Souris")]
        [Tooltip("Duree de la transformation en chauve-souris (secondes).")]
        public float batDashDuration = 0.28f;
        [Tooltip("Multiplicateur de vitesse pendant le dash.")]
        public float batDashSpeedMult = 3.1f;
        [Tooltip("Temps de recharge normal du dash (secondes).")]
        public float batDashCooldown = 3.2f;
        [Tooltip("Temps de recharge reduit avec l'amelioration Ailes de Chauve-Souris.")]
        public float batDashWingsCooldown = 1.9f;

        [Header("Equilibrage Chasseur de Vampire")]
        [Tooltip("Nombre de fideles a partir duquel un Chasseur peut apparaitre.")]
        public int hunterFollowerThreshold = 6;
        [Tooltip("Intervalle entre deux tirages d'apparition (secondes).")]
        public float hunterCheckInterval = 7f;
        [Tooltip("Probabilite de base d'apparition du Chasseur.")]
        [Range(0.05f, 1f)] public float hunterBaseChance = 0.30f;
        [Tooltip("Duree maximale de traque avant qu'il abandonne (secondes).")]
        public float hunterHuntDuration = 22f;
        public float hunterSpeed = 6.1f;

        [Header("Equilibrage Loups-Garous")]
        [Tooltip("Quantite de sang en poche a partir de laquelle les Loups-Garous te chassent.")]
        public double werewolfBloodThreshold = 300.0;
        [Tooltip("Intervalle entre deux tirages d'apparition des loups (secondes).")]
        public float werewolfCheckInterval = 6f;
        [Range(0.05f, 1f)] public float werewolfSpawnChance = 0.55f;
        public float werewolfHuntDuration = 20f;
        public float werewolfBaseSpeed = 6.3f;

        [Header("Effet Ecran Rouge (Meute)")]
        [Tooltip("Nombre de femmes qui te suivent a partir duquel l'ecran commence a rougir.")]
        public int followerRedStartCount = 3;
        [Tooltip("Nombre de femmes pour atteindre l'intensite sanglante maximale.")]
        public int followerRedMaxCount = 16;
        [Range(0f, 1f)] public float followerRedVignetteMaxAlpha = 0.11f;
        [Range(0f, 0.55f)] public float followerRedWashMaxAlpha = 0.03f;

        // Etat global
        private SaveState _state;
        private RetroAudioManager _audio;
        private CampusAtmosphereController _fx;
        private Camera _cam;

        // Entite Joueur
        private GameObject _playerGo;
        private SpriteRenderer _playerSr;
        private Vector2 _playerPos;
        private Vector2 _playerVelocity;
        private Vector2 _prevPlayerPosForVel;
        private float _facingAngle = -Mathf.PI * 0.5f;
        private float _playerWalkTimer;
        private float _footstepDustTimer;
        private bool _playerMoving;
        private float _pulseCooldown;
        private float _altarTimer;
        private Vector2? _pointerTarget;

        // Etat du Dash Chauve-Souris
        private float _dashTimer;
        private float _dashInvulnTimer;
        private float _dashCooldown;
        private int _dashCharges = 1;
        private Vector2 _dashDir = Vector2.down;
        private float _dashAfterimageAccum;

        // Effets visuels attaches au joueur / autel
        private SpriteRenderer _auraSr;
        private SpriteRenderer _bloodShieldSr;
        private float _pulseWaveAlpha; // Baiser en cours : contour reactif et pose du cousin
        private SpriteRenderer _altarRingSr;
        private SpriteRenderer _altarChargeSr;
        private SpriteRenderer _altarSanctuarySr;
        private float _altarSanctuaryPulse;
        private float _altarRepelFxCooldown;
        private bool _altarShowingAscension;
        private AltarEvolutionService _altarEvolution;
        private AltarGroundMemoryService _altarGroundMemory;

        // Camera & effets de choc / rouge meute
        private float _shakeTimer;
        private float _shakeIntensity;
        private float _crimsonFlashAlpha;
        private bool _hudHidden;
        private float _followerRedIntensity;
        private float _sacrificeHitstopLeft;
        private float _sacrificeHitstopScale = 1f;
        private float _sacrificeAftershockTimer;
        private float _sacrificeAftershockIntensity;

        // Mort & Recommencement
        private bool _isDead;
        private string _deathTitle = "";
        private string _deathReason = "";
        private int _deathSalvagedRoses;
        private int _deathLostRoses;
        private int _deathLostRelics;

        // Menace, notoriete Chasseur & dime passive
        private float _hunterHeat;
        private int _lastThreatTier;
        private double _passiveBloodAccum;
        private float _passiveBloodTickTimer;


        private readonly List<GirlEntity> _roamingGirls = new List<GirlEntity>();
        private readonly List<GirlEntity> _followers = new List<GirlEntity>();
        private readonly List<SacrificeGhost> _sacrificeGhosts = new List<SacrificeGhost>();
        private readonly List<RitualSigilFx> _ritualFx = new List<RitualSigilFx>();
        private readonly List<ParticleFx> _particles = new List<ParticleFx>();
        private readonly List<FloatingLabel> _floatLabels = new List<FloatingLabel>();
        private readonly List<EnemyEntity> _enemies = new List<EnemyEntity>();
        private readonly List<ProjectileEntity> _projectiles = new List<ProjectileEntity>();

        private float _spawnTimer;
        private float _hunterCheckTimer;
        private float _werewolfCheckTimer;
        private float _saveAccum;

        // UI & Notifications
        private int _activeTab;
        private bool _drawerOpen;
        private Vector2 _shopScroll;
        private readonly List<(string msg, float time)> _toasts = new List<(string, float)>();
        private bool _showConfirmModal;
        private string _modalTitle;
        private string _modalBody;
        private Action _modalAction;

        // Styles GUI caches & textures gothiques
        private bool _stylesInit;
        private Font _gothicDisplayFont;
        private Font _gothicBodyBoldFont;
        private Font _gothicBodyFont;
        private GUIStyle _panelStyle;
        private GUIStyle _cardStyle;
        private GUIStyle _cardBuyStyle;
        private GUIStyle _btnRedStyle;
        private GUIStyle _btnGoldStyle;
        private GUIStyle _btnPurpleStyle;
        private GUIStyle _btnDarkStyle;
        private GUIStyle _titleStyle;
        private GUIStyle _boldStyle;
        private GUIStyle _smallStyle;
        private GUIStyle _centerBoldStyle;
        private GUIStyle _worldLabelStyle;
        private GUIStyle _keyStyle;
        private GUIStyle _statValStyle;
        private GUIStyle _alertBannerStyle;
        private Texture2D _whiteTex;
        private Texture2D _bloodVignetteTex;
        private Texture2D _hudSlotTex;
        private Texture2D _gothicCrestTex;
        private Texture2D _threatBarFrameTex;

        // =====================================================================
        // INITIALISATION
        // =====================================================================
        private void Start()
        {
            _audio = gameObject.AddComponent<RetroAudioManager>();
            _fx = gameObject.AddComponent<CampusAtmosphereController>();
            _fx.OnLightningTriggered = () => _audio?.Play("weather_thunder");
            _whiteTex = PixelSpriteFactory.CreateBlankTex(2, 2);
            for (int i = 0; i < 4; i++) _whiteTex.SetPixel(i % 2, i / 2, Color.white);
            _whiteTex.Apply();

            InitTouch();
            InitSteamDeckPlatform();
            InitQuitLifecycleHooks();
            CrimsonDisplayProfile.Initialize();
            InitSettings();
            CrimsonGamepad.Initialize();
            LoadGame();
            _audio.SoundEnabled = _state.soundOn;
            _audio.MasterVolume = _masterVolume;
            _audio.SfxVolume = _sfxVolume;
            _audio.MusicVolume = _musicVolume;
            _audio.EnemyAlertBoost = _enemyAlertBoost;
            _audio.SetListenerPosition(_playerPos);
            _audio.MusicSuppressed = true;

            SetupCamera();
            BuildCampusWorld();
            BuildPlayer();
            _audio.SetListenerPosition(_playerPos);
            _prevPlayerPosForVel = _playerPos;
            _playerVelocity = Vector2.zero;
            RebuildFollowersFromSave();

            for (int i = 0; i < 14; i++) SpawnRoamingGirl();
            ResetTeddyVarehimRunState(true);
            ResetGirlCliquesState();

            _hunterCheckTimer = hunterCheckInterval;
            _werewolfCheckTimer = werewolfCheckInterval;
            _specialEnemyCheckTimer = 8f;
            float baseHunterHeat = CrimsonBalance.HasPact(_state, BloodPactFlags.PermanentHunt) ? 35f : 0f;
            _hunterHeat = (_state.runInProgressAlive && _state.savedHunterHeat > baseHunterHeat)
                ? Mathf.Clamp(_state.savedHunterHeat, 0f, 100f)
                : baseHunterHeat;
            _passiveBloodAccum = 0.0;
            _passiveBloodTickTimer = 0f;
            _lastThreatTier = CrimsonBalance.CalcEffectiveThreatTier(_state);
            _followerRedIntensity = 0f;
            ResetNightAndRaidsState();
            InitSolarSpotlights();
            InitNgPlusForActiveMap();
            InitCompanions();
            UpdateAltarAscensionVisual(true);
            UpdateBloodShieldVisual(0f);
            ResetHudAnimationsOnRestart();
            ResetRankVisualState();
            ResetBloodGoalVisualState();
            ResetSpiderChartVisualState();
            _dashCharges = GetMaxDashCharges();
            _dashCooldown = 0f;
            ResetSuperPowersState();

            InitTutorial();
            InitEternalMoon();
            InitMissions();
            InitBossSystem();
            InitCampusMerchants();
            InitMorganaAntagonist();
            InitProgressiveUnlocks();
            InitLandingScreen();
            InitSplashScreen();
            InitStoryCinematic();
            InitTelemetry();
#if UNITY_IOS && !UNITY_EDITOR
            if (Environment.GetEnvironmentVariable("CRIMSON_CHECK_AUDIO") == "1")
                StartCoroutine(CheckDeviceAudio());
#endif
            if (!TryStartSuperReadyCapture())
                TryStartMenuComparisonCapture();
        }

        private const float MenuSlowMotionScale = 0.02f;

        private void OnDisable()
        {
            ResetTouch();
            Time.timeScale = 1f;
            if (!_isQuitting)
            {
                CrimsonGamepad.StopHaptics();
                CrimsonGamepad.ClearLightFlash();
            }
        }

        private void OnDestroy()
        {
            DisposeQuitLifecycleHooks();
            PerformFinalShutdownCleanup();
        }

        private void LateUpdate()
        {
            if (_isQuitting) return;
            if (_touchMode) UpdateMobileMenuCamera();
            UpdateGamepadHaptics(Time.unscaledDeltaTime);
            LateUpdateDashForm();
            LateUpdateCharacterContour();
            LateUpdateInvisVeil();
            LateUpdateSlowMoTargets();
            LateUpdateWorldV2(Time.unscaledDeltaTime);
            LateUpdateVisualPolish(Time.unscaledDeltaTime);
            LateUpdateHypnoGazes();
            LateUpdateTrailer();
            LateUpdateWetGround();
        }

        private bool IsMenuSlowMotionActive()
        {
            return (_paused || _drawerOpen || _showConfirmModal || _showMapSelectorModal || _showWardrobeModal) && !_isDead && !_showVictoryOverlay && !IsVictorySequenceActive();
        }

        private void UpdateMenuTimeScale()
        {
            bool menuSlow = IsMenuSlowMotionActive();
            if (menuSlow)
                _sacrificeHitstopLeft = 0f;
            float target = menuSlow ? MenuSlowMotionScale : GetTrailerTimeScale();
            if (!Mathf.Approximately(Time.timeScale, target))
                Time.timeScale = target;
        }

        private void TriggerSacrificeHitstop(float duration, float scale)
        {
            if (!CrimsonVfxSettings.ScreenShakeEnabled || duration <= 0f || IsMenuSlowMotionActive()) return;
            _sacrificeHitstopLeft = Mathf.Max(_sacrificeHitstopLeft, duration);
            _sacrificeHitstopScale = Mathf.Clamp(scale, 0.05f, 1f);
        }

        // Lune geante et ecran rouge de la Lune de Sang coupes a la demande de la creatrice ; bonus, jauge et chauves-souris restent
        private static readonly bool BloodMoonSceneryEnabled = false;

        private bool IsBloodMoonFrenzyShown() => _state != null && _state.moonTimeLeft > 0f && !IsMorganaDuelActive();

        private AtmosphereFrameState BuildAtmosphereFrameState(bool inMenuSlowMo = false)
        {
            float bloodProg = _state != null ? CrimsonBalance.CalcBloodGoalProgress01(_state.runBlood) : 0f;
            float morganaProx = CalcMorganaProximity01(bloodProg);
            string mapId = _activeMap != null ? _activeMap.Id : (_state != null ? _state.selectedMapId : "classic");
            return new AtmosphereFrameState(
                _currentNightPhase,
                IsInquisitionRaidActive(),
                BloodMoonSceneryEnabled && IsBloodMoonFrenzyShown(),
                _state != null && _state.eternalNightAchieved,
                bloodProg,
                morganaProx,
                IsMorganaDuelActive(),
                mapId,
                inMenuSlowMo,
                bloodFrenzyActive: IsBloodMoonFrenzyShown());
        }

        private void TickRunSurvivalTimer(float deltaSec)
        {
            if (_state == null || _isDead || _showVictoryOverlay || IsVictorySequenceActive() || deltaSec <= 0f) return;
            _state.runSurvivalTimeSec += deltaSec;
            if (_state.runSurvivalTimeSec >= 0.5f)
                _state.runInProgressAlive = true;
            if (_state.runSurvivalTimeSec > _state.bestSurvivalTimeSec)
                _state.bestSurvivalTimeSec = _state.runSurvivalTimeSec;
        }

        // =====================================================================
        // BOUCLE PRINCIPALE
        // =====================================================================
        private void Update()
        {
            if (ProcessPendingQuitIfRequested())
                return;
            if (HandleSystemQuitAndWindowShortcuts())
                return;
            CrimsonDisplayProfile.Tick();
            CrimsonGamepad.Poll();
            UpdateInputDeviceDetection();
            UpdateHudAnimations(Time.unscaledDeltaTime);
            PollTouch();

            if (_audio != null)
            {
                _audio.MasterVolume = _masterVolume;
                _audio.SfxVolume = _sfxVolume;
                _audio.MusicVolume = _musicVolume;
                _audio.EnemyAlertBoost = _enemyAlertBoost;
                _audio.SetListenerPosition(_playerPos);
                _audio.MusicSuppressed = _onSplashScreen;
                _audio.MenuDimmed = IsMenuSlowMotionActive() || _onStoryScreen;
                _audio.GameOverMusicActive = _isDead;
                UpdateDynamicMusicIntensity();
            }

            if (_onSplashScreen)
            {
                UpdateSplashScreen(Time.unscaledDeltaTime);
                return;
            }
            if (_splashClosedThisFrame)
            {
                _splashClosedThisFrame = false;
                return;
            }

            if (_onStoryScreen)
            {
                UpdateStoryCinematic(Time.unscaledDeltaTime);
                return;
            }
            if (_storyClosedThisFrame)
            {
                _storyClosedThisFrame = false;
                return;
            }

            if (_onLandingScreen)
            {
                UpdateLandingScreen(Time.unscaledDeltaTime);
                return;
            }
            if (_landingClosedThisFrame)
            {
                _landingClosedThisFrame = false;
                return;
            }

            bool wasPaused = _paused;
            HandleGlobalSoundShortcut();
            HandlePauseInput();
            UpdateMenuTimeScale();
            UpdateTelemetryMenuState(Time.unscaledDeltaTime);
            float dt = Mathf.Min(0.08f, Time.deltaTime);

            if (_paused || wasPaused)
            {
                _wardrobeClosedThisFrame = false;
                _mapSelectorClosedThisFrame = false;
                _playerVelocity = Vector2.zero;
                _prevPlayerPosForVel = _playerPos;
                if (_paused && _playerGo != null && _cam != null && _state != null)
                {
                    float slowDt = Mathf.Min(0.08f, Time.unscaledDeltaTime * MenuSlowMotionScale);
                    if (!IsMorganaIntroLocked())
                        TickRunSurvivalTimer(slowDt);
                    _pointerTarget = null;
                    _playerMoving = false;
                    UpdateAuraVisual(slowDt);
                    RefreshPlayerSprite();
                    UpdateRoamingGirls(slowDt);
                    UpdateFollowersFormation(slowDt);
                    UpdateSacrificeAnimations(slowDt);
                    UpdateParticlesAndLabels(slowDt);
                    UpdateCamera(slowDt);
                    _fx?.Tick(slowDt, new Vector2(_cam.transform.position.x, _cam.transform.position.y), BuildAtmosphereFrameState(true));
                }
                return;
            }

            for (int i = _toasts.Count - 1; i >= 0; i--)
            {
                float nt = _toasts[i].time - dt;
                if (nt <= 0f) _toasts.RemoveAt(i);
                else _toasts[i] = (_toasts[i].msg, nt);
            }

            if (_crimsonFlashAlpha > 0f)
                _crimsonFlashAlpha = Mathf.Max(0f, _crimsonFlashAlpha - dt * 1.15f);

            // Intensite progressive de l'ecran rouge selon le nombre de femmes qui te suivent
            int curFollowers = GetTotalGirls();
            float targetRed = 0f;
            if (curFollowers >= followerRedStartCount && !_state.eternalNightAchieved)
            {
                float span = Mathf.Max(1f, followerRedMaxCount - followerRedStartCount);
                float norm = Mathf.Clamp01((curFollowers - followerRedStartCount) / span);
                targetRed = Mathf.Pow(norm, 0.85f);
            }
            float redRate = targetRed > _followerRedIntensity ? 2.2f : 3.6f;
            _followerRedIntensity = Mathf.Lerp(_followerRedIntensity, targetRed, Mathf.Min(1f, dt * redRate));

            if (_isDead)
            {
                _audio?.SetSuperPowerAudioState(false, false, false);
                ResetGrimoireHoldState();
                _altarMoonOfferHolding = false;
                _playerVelocity = Vector2.zero;
                _prevPlayerPosForVel = _playerPos;
                float udt = Mathf.Min(0.06f, Time.unscaledDeltaTime);
                UpdateDeathSequence(udt);
                UpdateParticlesAndLabels(udt * 0.48f);
                HandleDeathScreenGamepadInput();
                UpdateCamera(udt);
                _fx?.Tick(udt * 0.35f, new Vector2(_cam.transform.position.x, _cam.transform.position.y), BuildAtmosphereFrameState(false));
                return;
            }

            if (IsVictorySequenceActive())
            {
                _audio?.SetSuperPowerAudioState(false, false, false);
                ResetGrimoireHoldState();
                _altarMoonOfferHolding = false;
                float udt = Mathf.Min(0.06f, Time.unscaledDeltaTime);
                UpdateVictorySequence(udt);
                return;
            }

            if (_showVictoryOverlay)
            {
                ResetGrimoireHoldState();
                _altarMoonOfferHolding = false;
                _playerVelocity = Vector2.zero;
                _prevPlayerPosForVel = _playerPos;
                float udt = Mathf.Min(0.06f, Time.unscaledDeltaTime);
                UpdateVictoryOverlay(udt);
                HandleVictoryOverlayInput();
                UpdateCamera(dt);
                _fx?.Tick(dt, new Vector2(_cam.transform.position.x, _cam.transform.position.y), BuildAtmosphereFrameState(false));
                return;
            }

            if (_showConfirmModal)
            {
                ResetGrimoireHoldState();
                _altarMoonOfferHolding = false;
                _playerVelocity = Vector2.zero;
                _prevPlayerPosForVel = _playerPos;
                float slowDt = Mathf.Min(0.08f, Time.unscaledDeltaTime * MenuSlowMotionScale);
                TickRunSurvivalTimer(slowDt);
                UpdateRoamingGirls(slowDt);
                UpdateParticlesAndLabels(slowDt);
                UpdateCamera(slowDt);
                _fx?.Tick(slowDt, new Vector2(_cam.transform.position.x, _cam.transform.position.y), BuildAtmosphereFrameState(true));
                return;
            }
            if (_modalClosedThisFrame)
            {
                _playerVelocity = Vector2.zero;
                _prevPlayerPosForVel = _playerPos;
                return;
            }

            if (_showMapSelectorModal)
            {
                HandleMapSelectorModalInput();
                UpdateMenuTimeScale();
                ResetGrimoireHoldState();
                _altarMoonOfferHolding = false;
                _playerVelocity = Vector2.zero;
                _prevPlayerPosForVel = _playerPos;
                float slowDt = Mathf.Min(0.08f, Time.unscaledDeltaTime * MenuSlowMotionScale);
                UpdateRoamingGirls(slowDt);
                UpdateParticlesAndLabels(slowDt);
                UpdateCamera(slowDt);
                _fx?.Tick(slowDt, new Vector2(_cam.transform.position.x, _cam.transform.position.y), BuildAtmosphereFrameState(true));
                return;
            }
            if (_mapSelectorClosedThisFrame)
            {
                _mapSelectorClosedThisFrame = false;
                _playerVelocity = Vector2.zero;
                _prevPlayerPosForVel = _playerPos;
                return;
            }

            if (_showWardrobeModal)
            {
                HandleWardrobeModalInput();
                UpdateMenuTimeScale();
                ResetGrimoireHoldState();
                _altarMoonOfferHolding = false;
                _playerVelocity = Vector2.zero;
                _prevPlayerPosForVel = _playerPos;
                float slowDt = Mathf.Min(0.08f, Time.unscaledDeltaTime * MenuSlowMotionScale);
                UpdateRoamingGirls(slowDt);
                UpdateParticlesAndLabels(slowDt);
                UpdateCamera(slowDt);
                _fx?.Tick(slowDt, new Vector2(_cam.transform.position.x, _cam.transform.position.y), BuildAtmosphereFrameState(true));
                return;
            }
            if (_wardrobeClosedThisFrame)
            {
                _wardrobeClosedThisFrame = false;
                _playerVelocity = Vector2.zero;
                _prevPlayerPosForVel = _playerPos;
                return;
            }

            if (IsMorganaIceHoldActive())
            {
                UpdateMorganaIceHold(dt);
                return;
            }

            TickWardrobeUnlockNotification();

            if (!_state.eternalNightAchieved)
                _state.totalPlayTimeSec += dt;

            bool morganaIntroLocked = IsMorganaIntroLocked();
            bool ascensionLocked = IsAscensionAnimActive();
            if (morganaIntroLocked || ascensionLocked)
            {
                _drawerOpen = false;
                _drawerClosedThisFrame = false;
                ResetGrimoireHoldState();
                UpdateMenuTimeScale();
            }
            else
            {
                // Ouverture / fermeture & navigation du Grimoire : ralenti x0.02, bloque deplacement & raccourcis gameplay
                bool wasDrawerOpen = _drawerOpen || _drawerClosedThisFrame;
                _drawerClosedThisFrame = false;
                bool drawerInputHandled = HandleDrawerMenuInput();
                UpdateMenuTimeScale();
                if (drawerInputHandled || _drawerOpen || wasDrawerOpen)
                {
                    _altarMoonOfferHolding = false;
                    _playerVelocity = Vector2.zero;
                    _prevPlayerPosForVel = _playerPos;
                    float slowDt = Mathf.Min(0.08f, Time.unscaledDeltaTime * MenuSlowMotionScale);
                    TickRunSurvivalTimer(slowDt);
                    UpdateRunTelemetry(slowDt, true);
                    _pointerTarget = null;
                    _playerMoving = false;
                    UpdateTimers(slowDt);
                    UpdateAuraVisual(slowDt);
                    RefreshPlayerSprite();
                    UpdateSpawning(slowDt);
                    UpdateRoamingGirls(slowDt);
                    UpdateFollowersFormation(slowDt);
                    UpdateCompanions(slowDt);
                    UpdateSacrificeAnimations(slowDt);
                    UpdateThreatsAndEnemies(slowDt);
                    UpdateNgPlusSystems(slowDt, slowDt);
                    UpdateBossSystem(slowDt);
                    UpdateCampusMerchants(slowDt);
                    UpdateMorganaAntagonist(slowDt, slowDt);
                    UpdateEternalMoon(slowDt);
                    UpdateBloodGoal(slowDt);
                    UpdateMissions(slowDt);
                    UpdateProgressiveUnlocks();
                    UpdateTutorial(slowDt, true);
                    UpdateParticlesAndLabels(slowDt);
                    UpdateCamera(slowDt);
                    _fx?.Tick(slowDt, new Vector2(_cam.transform.position.x, _cam.transform.position.y), BuildAtmosphereFrameState(true));
                    return;
                }
            }

            if (!morganaIntroLocked)
                TickRunSurvivalTimer(dt);
            UpdateRunTelemetry(dt, false);
            if (!IsAscensionAnimActive() && !morganaIntroLocked)
                HandleShortcuts();
            UpdateTimers(dt);
            if (!ascensionLocked && !morganaIntroLocked) TickRebirthGrace(dt);
            UpdateAscensionAnimation(dt);
            UpdateTreeClimb(dt);
            UpdateTreeWeakness(dt);
            UpdatePlayerMovement(dt);
            _audio?.SetListenerPosition(_playerPos);
            _playerVelocity = dt > 0.0001f ? (_playerPos - _prevPlayerPosForVel) / dt : Vector2.zero;
            _prevPlayerPosForVel = _playerPos;
            if (!morganaIntroLocked)
                UpdateSuperPowers(dt);
            float udtPlay = Mathf.Min(0.06f, Time.unscaledDeltaTime);
            float hitstopMult = 1f;
            if (_sacrificeHitstopLeft > 0f)
            {
                hitstopMult = _sacrificeHitstopScale;
                _sacrificeHitstopLeft = Mathf.Max(0f, _sacrificeHitstopLeft - udtPlay);
            }
            if (_sacrificeAftershockTimer > 0f)
            {
                _sacrificeAftershockTimer = Mathf.Max(0f, _sacrificeAftershockTimer - udtPlay);
                if (_sacrificeAftershockTimer <= 0f)
                    TriggerShake(0.28f, _sacrificeAftershockIntensity);
            }
            float worldDt = dt * GetSuperWorldTimeScale() * hitstopMult;
            if (!morganaIntroLocked)
                UpdateSpawning(worldDt);
            UpdateGirlMoods(worldDt);
            UpdateRoamingGirls(morganaIntroLocked ? worldDt * 0.15f : worldDt, morganaIntroLocked ? worldDt * 0.15f : dt);
            UpdateFollowersFormation(morganaIntroLocked ? worldDt * 0.15f : worldDt);
            UpdateCompanions(dt);
            UpdateSacrificeAnimations(dt);
            UpdateThreatsAndEnemies(worldDt, dt);
            if (!morganaIntroLocked)
            {
                UpdateNgPlusSystems(worldDt, dt);
                UpdateBossSystem(worldDt);
                UpdateCampusMerchants(worldDt);
            }
            UpdateMorganaAntagonist(worldDt, dt);
            if (_morganaIceVeil > 0f) UpdateMorganaIceAmbience(dt);
            if (!morganaIntroLocked)
            {
                UpdateEternalMoon(dt);
                UpdateBloodGoal(dt);
                UpdateMissions(dt);
                UpdateProgressiveUnlocks();
                UpdateTutorial(dt);
            }
            UpdateParticlesAndLabels(dt);
            UpdateCamera(dt);
            _fx?.Tick(dt, new Vector2(_cam.transform.position.x, _cam.transform.position.y), BuildAtmosphereFrameState(false));

            _saveAccum += dt;
            if (_saveAccum >= 6f)
            {
                _saveAccum = 0f;
                SaveGame(false);
            }
        }

        private bool _altarMoonOfferHolding;
        private float _altarMoonOfferHoldTimer;

        private void HandleShortcuts()
        {
            if (IsMorganaIntroLocked()) return;
            if (TryHandleTreeClimbInput())
            {
                _altarMoonOfferHolding = false;
                return;
            }
            if (IsPlayerClimbingOrDropping())
            {
                _altarMoonOfferHolding = false;
                return;
            }

            if (!_touchMode && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E) || PadDown(PadButton.A)))
                TriggerCharmPulse();

            _altarMoonOfferHolding = false;

            if (Input.GetKeyDown(KeyCode.F) || PadDown(PadButton.Y))
            {
                bool atAltar = IsPlayerAtAltar();
                if (IsAltarBlockedByVarehim())
                    NotifyAltarBlockedByVarehim();
                else if (IsAltarBlockedByMorgana())
                    NotifyAltarBlockedByMorgana();
                else if (CanSacrificeAt(atAltar))
                    SacrificeCrowd(atAltar);
                else if (GetTotalGirls() > 0)
                    ShowToast(CrimsonLoc.Pick(
                        "Rejoins le cercle de l'Autel pour sacrifier !",
                        "Return to the Altar circle to sacrifice!",
                        "Vuelve al circulo del Altar para sacrificar!"));
            }

            if (TouchDown(TouchAction.Dash) || Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift) ||
                PadDown(PadButton.B) || PadDown(PadButton.LB) || PadDown(PadButton.RB) ||
                PadDown(PadButton.LT) || PadDown(PadButton.RT) ||
                (Input.GetMouseButtonDown(1) && !IsPointerOverUi()))
                TriggerBatDash();

            if (TouchDown(TouchAction.Super) || Input.GetKeyDown(KeyCode.X) || PadDown(PadButton.X))
                TriggerEquippedSuperPower();
            if (PadDown(PadButton.DpadLeft) || Input.GetKeyDown(KeyCode.Comma) || Input.GetKeyDown(KeyCode.Less))
                CycleEquippedSuperPower(-1);
            if (TouchDown(TouchAction.Cycle) || PadDown(PadButton.DpadRight) || Input.GetKeyDown(KeyCode.Period) || Input.GetKeyDown(KeyCode.Greater))
                CycleEquippedSuperPower(1);
            if (Input.GetKeyDown(KeyCode.M))
                OpenMapSelectorModal();
        }


        private void OnGUI()
        {
            if (_isQuitting) return;
            // Le HUD en jeu utilise des Rect fixes. Ne pas le recalculer au Layout
            // ni pendant le glissement du joystick, sauf si un menu prend la main.
            if (_touchMode && _drawerAnimT <= 0.005f && ShowTouchControls())
            {
                if (Event.current.type == EventType.Layout) return;
                if (Event.current.isMouse && _stickFinger.HasValue && GUIUtility.hotControl == 0)
                {
                    Event.current.Use();
                    return;
                }
            }
            InitStyles();
            if (_touchMode && (_onSplashScreen || _onStoryScreen || _onLandingScreen || _isDead || _paused))
                DrawMobileMargins();

            if (_onSplashScreen)
            {
                Matrix4x4 prevSplashMatrix = GUI.matrix;
                float splashScale = GetUiScale();
                GUI.matrix = UiMatrix(splashScale);
                _uiScreenOrigin = GUIUtility.GUIToScreenPoint(Vector2.zero);
                DrawSplashScreen();
                GUI.matrix = prevSplashMatrix;
                return;
            }

            if (_onStoryScreen)
            {
                Matrix4x4 prevStoryMatrix = GUI.matrix;
                float storyScale = GetUiScale();
                GUI.matrix = UiMatrix(storyScale);
                _uiScreenOrigin = GUIUtility.GUIToScreenPoint(Vector2.zero);
                DrawStoryCinematic();
                GUI.matrix = prevStoryMatrix;
                return;
            }

            if (_onLandingScreen)
            {
                Matrix4x4 prevLandingMatrix = GUI.matrix;
                float landingScale = GetUiScale();
                GUI.matrix = UiMatrix(landingScale);
                _uiScreenOrigin = GUIUtility.GUIToScreenPoint(Vector2.zero);
                DrawLandingScreen();
                GUI.matrix = prevLandingMatrix;
                return;
            }

            // 1. Vignette atmospherique, Lune de Sang, Sceaux Lunaires, Nuit Eternelle, Pre-Aube, Eclipse Morgana & dangers (pixels natifs)
            GetMorganaEclipseOverlayInfo(out int morganaEclipsePhase, out float morganaEclipseIntensity, out Color morganaEclipseTint);
            _fx?.DrawScreenOverlay(
                BloodMoonSceneryEnabled && IsBloodMoonFrenzyShown(), // en duel, un ecran rouge cacherait les attaques
                _crimsonFlashAlpha,
                _state.lunarSealsBroken,
                _state.eternalNightAchieved,
                _currentNightPhase,
                _inSolarBeam,
                _inHolyWater,
                IsPlayerInvisible(),
                IsSlowMoSuperActive(),
                IsFreezeSuperActive(),
                _slowMoClockPulse,
                GetVictoryMoonAwakenIntensity(),
                _invisTimeLeft,
                _slowMoTimeLeft,
                _freezeTimeLeft,
                GetVictoryDaylightIntensity(),
                morganaEclipsePhase,
                morganaEclipseIntensity,
                morganaEclipseTint);
            DrawFollowerBloodScreenFx();
            if (_hudHidden || IsTrailerView()) { DrawTrailerHelp(); return; } // mode trailer et captures : le jeu seul, sans interface

            // 2. Mise a l'echelle responsive du HUD pour ecrans Retina / HiDPI / 1080p / 720p
            Matrix4x4 prevMatrix = GUI.matrix;
            float uiScale = GetUiScale();
            GUI.matrix = UiMatrix(uiScale);
            _uiScreenOrigin = GUIUtility.GUIToScreenPoint(Vector2.zero);

            FilterTouchMouse();

            // Rendu plein cadre cinematographique pendant le climax de victoire "La lune s'est revelee"
            if (IsVictorySequenceActive())
            {
                DrawVictorySequenceHud();
                GUI.matrix = prevMatrix;
                return;
            }

            DrawMorganaIceVeil();
            bool wasEnabled = GUI.enabled;
            if (IsMorganaIceHoldActive() || _paused || _showVictoryOverlay || _showConfirmModal || _showMapSelectorModal || _showWardrobeModal || _isDead) GUI.enabled = false;
            Color prevHudTint = GUI.color;
            float oledHudBright = CrimsonDisplayProfile.EffectiveHudBrightnessScale;
            if (oledHudBright < 0.995f)
                GUI.color = new Color(oledHudBright, oledHudBright, oledHudBright, 1f);

            ResetTutorialFrameRects();
            bool morganaIntroCinematic = IsMorganaIntroLocked();
            if (!_isDead && !_showVictoryOverlay)
            {
                if (!morganaIntroCinematic)
                {
                    DrawWorldLabels();
                    DrawTreeClimbHud();
                    DrawMinimalTopLeftStats();
                    DrawBloodGoalCursorBar();
                    // En duel, le haut de l'ecran est reserve a la barre de Morgana et au but du moment
                    if (!IsMorganaDuelActive())
                    {
                        DrawFirstSelfSacrificeIndicator();
                        if (!_touchMode)
                        {
                            DrawMissionHudTracker();
                            DrawRankUpBanner();
                        }
                    }
                    DrawMinimalTopRightTools();
                }
                if (_bossActive) DrawBossHealthBar();
                else if (IsMorganaDuelActive()) DrawMorganaDuelBar();
                else if (!_touchMode) DrawMinimalThreatPill();
                DrawMorganaHud();
                if (!morganaIntroCinematic)
                {
                    bool prevDockEn = GUI.enabled;
                    if (_drawerOpen || IsAscensionAnimActive()) GUI.enabled = false;
                    if (!_touchMode || !_drawerOpen) DrawMinimalBottomDock();
                    BeginSuperPowerHoverFrame();
                    if (!_touchMode) DrawSuperPowersDock();
                    GUI.enabled = prevDockEn;
                    DrawTutorialOverlay();

                    if (_drawerAnimT > 0.005f)
                    {
                        float shopW = GetDrawerWidth();
                        float slideX = Mathf.Lerp(HudRight + 16f, HudRight - shopW - 10f, EaseOutCubic(_drawerAnimT));
                        DrawRightPanel(slideX, 10f, shopW, UiH - 20f);
                    }

                    DrawSuperPowerHoverPreviewOverlay();
                    DrawTutorialHudHighlights();

                    if (!_touchMode || !_drawerOpen) DrawEnemyEdgeIndicators();
                }

                // Toasts discrets animes (glissement depuis la gauche de la zone sure + fondu)
                if (!morganaIntroCinematic)
                {
                    for (int i = _touchMode ? Mathf.Max(0, _toasts.Count - 1) : 0; i < _toasts.Count; i++)
                    {
                        float age = 2.6f - _toasts[i].time;
                        float slideIn = EaseOutCubic(Mathf.Clamp01(age * 4.5f));
                        float fadeOut = Mathf.Clamp01(_toasts[i].time * 1.4f);
                        float tx = Mathf.Lerp(HudLeft - 260f, HudLeft + 14f, slideIn);
                        GUI.color = new Color(1f, 1f, 1f, slideIn * fadeOut * 0.92f);
                        Rect tr = _touchMode
                            ? new Rect(HudLeft + 14f, UiH - 422f, Mathf.Min(470f, HudSafeW * 0.4f), 78f)
                            : new Rect(tx, UiH - 48f - i * 34f, Mathf.Min(360f, HudSafeW * 0.36f), 30f);
                        if (_touchMode)
                        {
                            GUI.Box(tr, GUIContent.none, _panelStyle);
                            DrawShadowedLabel(tr, _toasts[i].msg, TouchMessage, Color.white);
                        }
                        else GUI.Box(tr, _toasts[i].msg, _cardStyle);
                        // Liseret sanglant anime sur le bord gauche du toast
                        GUI.color = new Color(0.92f, 0.10f, 0.24f, slideIn * fadeOut * 0.9f);
                        GUI.DrawTexture(new Rect(tr.x, tr.y + 2f, 3f, tr.height - 4f), _whiteTex);
                    }
                }
                GUI.color = Color.white;
            }

            GUI.color = prevHudTint;
            GUI.enabled = wasEnabled;
            if (!_isDead && !morganaIntroCinematic && !_showVictoryOverlay)
            {
                bool prevPillEnabled = GUI.enabled;
                if (IsMorganaIceHoldActive() || _paused || _showVictoryOverlay || _showConfirmModal || _showMapSelectorModal || _showWardrobeModal) GUI.enabled = false;
                DrawSurvivalTimerPill();
                DrawMapQuickSwitcherPill();
                DrawNgPlusVarehimCountdownPill();
                DrawGodModeBadgePill();
                GUI.enabled = prevPillEnabled;
            }
            if (ShowTouchControls()) DrawTouchControls();
            if (_showMapSelectorModal) DrawMapSelectorModal();
            if (_showWardrobeModal) DrawWardrobeModal();
            if (_showVictoryOverlay || _sealBreakBannerTimer > 0f) DrawEternalVictoryOverlay();
            if (_isDead) DrawDeathOverlay();
            if (_paused && !_isDead) DrawPauseMenu();
            if (_showConfirmModal) DrawConfirmModal();

            // Gouttes et eclaboussures de sang animees du HUD (hoover + clics + gains)
            DrawHudBloodParticles();
            GUI.matrix = prevMatrix;
        }

    }
}
