using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private bool _menuCaptureActive;

        private void TryStartMenuComparisonCapture()
        {
            string landingDir = GetCliArgValue("-captureLanding");
            if (!string.IsNullOrEmpty(landingDir))
            {
                _menuCaptureActive = true;
                Application.runInBackground = true;
                StartCoroutine(RunLandingCapture(landingDir));
                return;
            }

            string ascDemoDir = GetCliArgValue("-captureFirstAscensionDemo");
            if (!string.IsNullOrEmpty(ascDemoDir))
            {
                _menuCaptureActive = true;
                Application.runInBackground = true;
                StartCoroutine(RunFirstAscensionDemoCapture(ascDemoDir));
                return;
            }

            string fxDir = GetCliArgValue("-captureFx");
            if (!string.IsNullOrEmpty(fxDir))
            {
                _menuCaptureActive = true;
                Application.runInBackground = true;
                StartCoroutine(RunFxCapture(fxDir));
                return;
            }

            string pauseDir = GetCliArgValue("-capturePauseMenu");
            if (!string.IsNullOrEmpty(pauseDir))
            {
                _menuCaptureActive = true;
                Application.runInBackground = true;
                StartCoroutine(RunPauseMenuCapture(pauseDir));
                return;
            }

            string morganaDir = GetCliArgValue("-captureMorgana");
            if (!string.IsNullOrEmpty(morganaDir))
            {
                _menuCaptureActive = true;
                Application.runInBackground = true;
                StartCoroutine(RunMorganaCapture(morganaDir));
                return;
            }

            string designDir = GetCliArgValue("-captureDesigns");
            if (!string.IsNullOrEmpty(designDir))
            {
                _menuCaptureActive = true;
                Application.runInBackground = true;
                StartCoroutine(RunCharacterDesignCapture(designDir));
                return;
            }

            string contourDir = GetCliArgValue("-captureContours");
            if (!string.IsNullOrEmpty(contourDir))
            {
                _menuCaptureActive = true;
                Application.runInBackground = true;
                StartCoroutine(RunCharacterContourCapture(contourDir));
                return;
            }

            string vampireDir = GetCliArgValue("-captureVampires");
            if (!string.IsNullOrEmpty(vampireDir))
            {
                _menuCaptureActive = true;
                Application.runInBackground = true;
                StartCoroutine(RunVampireLookCapture(vampireDir));
                return;
            }

            string clarityDir = GetCliArgValue("-captureProgressClarity");
            if (!string.IsNullOrEmpty(clarityDir))
            {
                _menuCaptureActive = true;
                Application.runInBackground = true;
                StartCoroutine(RunProgressClarityCapture(clarityDir));
                return;
            }

            string iceDir = GetCliArgValue("-captureMorganaIce");
            if (!string.IsNullOrEmpty(iceDir))
            {
                _menuCaptureActive = true;
                Application.runInBackground = true;
                StartCoroutine(RunMorganaIceCapture(iceDir));
                return;
            }

            string outDir = GetCliArgValue("-captureMenuComparison");
            if (string.IsNullOrEmpty(outDir)) return;

            _menuCaptureActive = true;
            Application.runInBackground = true;
            StartCoroutine(RunMenuComparisonCapture(outDir));
        }

        // Capture the real IMGUI menu, including the equipped outfit, in both directions.
        private IEnumerator RunLandingCapture(string outDir)
        {
            Directory.CreateDirectory(outDir);
            _onSplashScreen = _onStoryScreen = false;
            _audio.SoundEnabled = false;
            while (_landingTime < 0.65f) yield return null;
            yield return CaptureScreenshotToFile(Path.Combine(outDir, "landing.png"));
            while (_landingTime < 11.6f) yield return null;
            yield return CaptureScreenshotToFile(Path.Combine(outDir, "landing-return.png"));
            Application.Quit();
        }

        private static string GetCliArgValue(string flag)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase))
                    return args[i + 1];
            }
            return null;
        }

        private IEnumerator RunMenuComparisonCapture(string outDir)
        {
            Directory.CreateDirectory(outDir);

            // Force deterministic window & bypass splash/landing cleanly without touching user save
            _onSplashScreen = false;
            _onLandingScreen = false;
            _paused = false;
            _isDead = false;
            _showVictoryOverlay = false;
            _showConfirmModal = false;
            _saveAccum = -99999f;

            ResetRunKeepMeta(); // efface un duel de Morgana charge depuis la vraie sauvegarde
            _state = new SaveState { soundOn = false };
            _state.EnsureValid();
            _state.tutorialCompleted = true;
            _state.blood = 420.0;
            _state.runBlood = 1400.0;
            _state.lifetimeBlood = 4800.0;
            _state.roses = 12;
            _state.lifetimeRoses = 15;
            _state.semesters = 1;
            _state.totalRuns = 2;
            _state.runSurvivalTimeSec = 147.4f;
            _state.upgrades.Add("charm_pulse");
            _state.upgrades.Add("hair");
            _state.repGlamour = 2;
            _state.repBoots = 1;
            _state.repParty = 1;
            _state.girlCounts[0] = 3;
            _state.girlCounts[1] = 2;
            _state.EnsureValid();

            if (_audio != null) _audio.SoundEnabled = false;
            RebuildFollowersFromSave();
            ClearEnemies();
            ClearProjectiles();

            _playerPos = WorldConfig.PlayerStartPos;
            if (_playerGo != null)
                _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
            if (_cam != null)
                _cam.transform.position = new Vector3(_playerPos.x, _playerPos.y, -10f);

            _hunterHeat = 68f;
            _displayedBlood = _state.blood;
            _hudIntroT = 1f;
            _threatAnimT = 1f;
            ResetRankVisualState();
            ResetSpiderChartVisualState();

            // Spawn combat enemies: right behind the drawer + close danger + off-screen corners
            SpawnEnemyAt(EnemyKind.Hunter, _playerPos + new Vector2(6.5f, 1.3f), 60f, true, true);
            SpawnEnemyAt(EnemyKind.Werewolf, _playerPos + new Vector2(10.5f, -1.7f), 60f, true, true);
            SpawnEnemyAt(EnemyKind.WerewolfAlpha, _playerPos + new Vector2(16.8f, 3.0f), 60f, true, true);
            SpawnEnemyAt(EnemyKind.HunterElite, _playerPos + new Vector2(-14.5f, 8.2f), 60f, true, true);

            // Open upgrade drawer on Boutique -> Pouvoirs
            OpenGrimoireTab(GrimoireTabShop, 0);
            _drawerAnimT = 1f;
            _grimoireKeyboardFocus = true;

            yield return WaitUnscaledFrames(24);
            yield return CaptureScreenshotToFile(Path.Combine(outDir, "01_boutique_pouvoirs.png"));
            Debug.Log("[MenuCapture] Saved 01_boutique_pouvoirs.png");

            // Shot 2: Boutique -> Look
            _shopSubTab = 1;
            _shopScroll = Vector2.zero;
            _grimoireAutoFocusFirstAffordable = true;
            yield return WaitUnscaledFrames(10);
            yield return CaptureScreenshotToFile(Path.Combine(outDir, "02_boutique_look.png"));
            Debug.Log("[MenuCapture] Saved 02_boutique_look.png");

            // Shot 3: Eternel -> Reliques
            _activeTab = GrimoireTabEternal;
            _prestigeSubTab = 0;
            _shopScroll = Vector2.zero;
            _grimoireAutoFocusFirstAffordable = true;
            yield return WaitUnscaledFrames(10);
            yield return CaptureScreenshotToFile(Path.Combine(outDir, "03_eternel_reliques.png"));
            Debug.Log("[MenuCapture] Saved 03_eternel_reliques.png");

            // Shot 4: Player near East Wall + Boutique -> Pouvoirs (verifies zero blind spot at map edge)
            _activeTab = GrimoireTabShop;
            _shopSubTab = 0;
            _shopScroll = Vector2.zero;
            _grimoireAutoFocusFirstAffordable = true;
            _playerPos = new Vector2(WorldConfig.WorldW - 6.0f, WorldConfig.WorldH * 0.5f);
            if (_playerGo != null)
                _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
            if (_cam != null)
                _cam.transform.position = new Vector3(_playerPos.x, _playerPos.y, -10f);
            ClearEnemies();
            SpawnEnemyAt(EnemyKind.Hunter, _playerPos + new Vector2(-5.2f, 1.2f), 60f, true, true);
            SpawnEnemyAt(EnemyKind.Werewolf, _playerPos + new Vector2(3.2f, -1.4f), 60f, true, true);
            yield return WaitUnscaledFrames(24);
            yield return CaptureScreenshotToFile(Path.Combine(outDir, "04_east_wall_visibility.png"));
            Debug.Log("[MenuCapture] Saved 04_east_wall_visibility.png");

            // Shot 5: Expanded Spider Chart in Boutique -> Pouvoirs
            _spiderChartCollapsed = false;
            yield return WaitUnscaledFrames(8);
            yield return CaptureScreenshotToFile(Path.Combine(outDir, "05_spider_expanded.png"));
            Debug.Log("[MenuCapture] Saved 05_spider_expanded.png");

            Application.Quit();
        }

        // Captures du menu Pause reel : page principale, onglets Options, puis Cartes et confirmations apres victoire
        private IEnumerator RunPauseMenuCapture(string outDir)
        {
            Directory.CreateDirectory(outDir);
            // -captureLang 0..5 (FR, EN, ES, DE, IT, PT) ; anglais par defaut
            if (!int.TryParse(GetCliArgValue("-captureLang"), out int captureLang)) captureLang = 1;
            CrimsonLoc.SetLanguage(captureLang);
            _language = CrimsonLoc.Language;
            _onSplashScreen = false;
            _onStoryScreen = false;
            _onLandingScreen = false;
            _state = new SaveState { soundOn = false, tutorialCompleted = true, blood = 420.0, runBlood = 1400.0 };
            _state.EnsureValid();
            ResetRunKeepMeta(); // efface aussi un duel de Morgana charge depuis la vraie sauvegarde
            if (_audio != null) _audio.SoundEnabled = false;
            _hasSavedThisSession = true;
            _hudIntroT = 1f;
            yield return WaitUnscaledFrames(20);

            SetPaused(true);
            yield return CapturePauseShot(outDir, "01_pause.png");

            for (int tab = 0; tab < PauseOptionsTabCount; tab++)
            {
                OpenPauseOptionsPage();
                SelectPauseOptionsTab(tab);
                yield return CapturePauseShot(outDir, $"02_options_{tab}.png");
            }

            ClosePauseOptionsPage();
            _state.gameCompletedOnce = true;
            _state.eternalNightAchieved = true;
            _state.victoryModalDismissed = true;
            _pauseFocusIdx = PauseItemResume;
            yield return CapturePauseShot(outDir, "03_pause_apres_victoire.png");

            ActivatePauseMainItem(PauseItemMaps);
            yield return CapturePauseShot(outDir, "04_cartes.png");
            ActivateMapSelection(GetActiveMap());
            yield return CapturePauseShot(outDir, "05_rejouer_carte.png");
            Action backToMaps = _modalCancelAction;
            _showConfirmModal = false;
            backToMaps?.Invoke();
            CloseMapSelectorModal();
            Debug.Log($"[PauseCapture] retour pause={_paused} focusCartes={_pauseFocusIdx == PauseItemMaps}");
            ActivatePauseMainItem(PauseItemQuit);
            yield return CapturePauseShot(outDir, "06_sauver_quitter.png");
            _showConfirmModal = false;
            _modalAction?.Invoke();
            Debug.Log($"[PauseCapture] titre={_onLandingScreen} continuer={CanContinueInProgressRun()}");
            ActivateLandingAction(LandingAction.Settings, new Rect(0f, 0f, 10f, 10f));
            SelectPauseOptionsTab(PauseTabControls);
            yield return CapturePauseShot(outDir, "07_titre_commandes.png");
            OpenStoryCinematic(false);
            yield return WaitUnscaledFrames(150);
            yield return CapturePauseShot(outDir, "08_histoire.png");
            Application.Quit();
        }

        private static IEnumerator CapturePauseShot(string outDir, string name)
        {
            yield return WaitUnscaledFrames(40);
            yield return CaptureScreenshotToFile(Path.Combine(outDir, name));
        }

        private IEnumerator RunFirstAscensionDemoCapture(string outDir)
        {
            Directory.CreateDirectory(outDir);

            _onSplashScreen = false;
            _onLandingScreen = false;
            _paused = false;
            _isDead = false;
            _showVictoryOverlay = false;
            _showConfirmModal = false;
            _drawerOpen = false;
            _drawerAnimT = 0f;
            _saveAccum = -99999f;

            _state = new SaveState { soundOn = false };
            _state.EnsureValid();
            _state.tutorialCompleted = true;
            _state.tutorialStep = TutorialTotalSteps;
            _state.semesters = 0;
            _state.roses = 0;
            _state.lifetimeRoses = 0;
            _state.blood = 180.0;
            _state.runBlood = 460.0;
            _state.lifetimeBlood = 460.0;
            _state.bestRunBlood = 460.0;
            _state.runSurvivalTimeSec = 74.0f;
            _state.upgrades.Add("charm_pulse");
            _state.upgrades.Add("bat_dash");
            _state.repGlamour = 2;
            _state.repBoots = 1;
            _state.girlCounts[0] = 3;
            _state.EnsureValid();

            if (_audio != null) _audio.SoundEnabled = false;
            ClearEnemies();
            ClearProjectiles();
            RebuildFollowersFromSave();

            Vector2 startPos = WorldConfig.AltarPos + new Vector2(0f, -3.2f);
            Vector2 altarPos = WorldConfig.AltarPos;
            _playerPos = startPos;
            if (_playerGo != null)
                _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
            if (_cam != null)
                _cam.transform.position = new Vector3(altarPos.x, altarPos.y - 1.2f, -10f);

            _hunterHeat = 0f;
            _displayedBlood = _state.blood;
            _hudIntroT = 1f;
            _threatAnimT = 0f;
            ResetRankVisualState();
            ResetSpiderChartVisualState();
            ResetFirstAscensionHudState();
            UpdateAltarAscensionVisual(true);
            InitProgressiveUnlocks();
            _toasts.Clear();

            yield return WaitUnscaledFrames(10);

            const int totalFrames = 92;
            const float frameInterval = 0.10f; // 10 fps -> 9.2s
            float startReal = Time.realtimeSinceStartup;

            bool sacrificed = false;
            bool openedShop = false;
            bool openedAscension = false;
            bool performedAscension = false;

            for (int f = 0; f < totalFrames; f++)
            {
                float elapsed = f * frameInterval;

                // Keep campus peaceful during the UI showcase
                if (_enemies.Count > 0) ClearEnemies();
                _hunterHeat = 0f;

                // Phase 1 (0.0s..0.55s): Walk onto the Altar with 3 followers
                if (elapsed < 0.55f)
                {
                    float t = Mathf.Clamp01(elapsed / 0.55f);
                    _playerPos = Vector2.Lerp(startPos, altarPos, t);
                    _playerDir = 1;
                    _playerMoving = true;
                    if (_playerGo != null)
                        _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
                }
                else
                {
                    _playerMoving = false;
                    if (!sacrificed)
                    {
                        sacrificed = true;
                        _playerPos = altarPos;
                        if (_playerGo != null)
                            _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
                        SacrificeCrowd(true);
                    }
                }

                // Phase 3 (4.4s): Open Grimoire on Boutique first to show pulsing ETERNEL tab + top-left card
                if (!openedShop && elapsed >= 4.4f)
                {
                    openedShop = true;
                    OpenGrimoireTab(GrimoireTabShop, 0);
                }

                // Phase 4 (5.9s): Click top-left card -> jumps straight to ETERNEL -> ASCENSION
                if (!openedAscension && elapsed >= 5.9f)
                {
                    openedAscension = true;
                    OpenFirstAscensionPanel();
                }

                // Phase 5 (7.6s): Perform first self-sacrifice -> Ascension beam + 1 Eternal Rose + Relics tab
                if (!performedAscension && elapsed >= 7.6f)
                {
                    performedAscension = true;
                    PerformAscension(true);
                    // Keep camera centered on the Altar climax beam for a dramatic finale
                    _playerPos = altarPos;
                    if (_playerGo != null)
                        _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
                }

                yield return CaptureScreenshotToFile(Path.Combine(outDir, $"frame_{f:D3}.png"));

                float nextTarget = startReal + (f + 1) * frameInterval;
                while (Time.realtimeSinceStartup < nextTarget)
                    yield return null;
            }

            Debug.Log($"[FirstAscensionDemo] Captured {totalFrames} frames into {outDir}");
            Application.Quit();
        }

        private static IEnumerator WaitUnscaledFrames(int count)
        {
            for (int i = 0; i < count; i++)
                yield return null;
        }

        private static IEnumerator CaptureScreenshotToFile(string path)
        {
            yield return new WaitForEndOfFrame();
            Texture2D tex = ScreenCapture.CaptureScreenshotAsTexture();
            if (tex != null)
            {
                try
                {
                    File.WriteAllBytes(path, tex.EncodeToPNG());
                }
                finally
                {
                    Destroy(tex);
                }
            }
        }
    }
}
