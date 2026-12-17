#if UNITY_EDITOR
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private bool _varehimPortalDemoInit;
        private bool _varehimPortalDemoSpawned;
        private Vector2 _varehimPortalDemoCenter;
        private float _varehimPortalDemoElapsed;

        public void SetupVarehimPortalDemo()
        {
            if (_varehimPortalDemoInit) return;
            _varehimPortalDemoInit = true;
            _varehimPortalDemoSpawned = false;
            _varehimPortalDemoElapsed = 0f;

            UnityEngine.Random.InitState(202612);
            Time.captureFramerate = 60;
            Time.timeScale = 1f;
            enabled = false;

            _onSplashScreen = false;
            _onLandingScreen = false;
            _onStoryScreen = false;
            _paused = false;
            _drawerOpen = false;
            _isDead = false;
            _showVictoryOverlay = false;
            _showConfirmModal = false;
            _showMapSelectorModal = false;
            _showWardrobeModal = false;

            CrimsonVfxSettings.SetVfxLevel(CrimsonVfxSettings.LevelHigh);
            CrimsonVfxSettings.SetScreenShakeEnabled(false);

            // Cour centrale degagee au sud de l'Autel Cramoisi
            _varehimPortalDemoCenter = WorldConfig.AltarPos + new Vector2(0f, -6.9f);
            _playerPos = _varehimPortalDemoCenter + new Vector2(4.05f, -0.35f);
            _prevPlayerPosForVel = _playerPos;
            _playerVelocity = Vector2.zero;
            _facingAngle = Mathf.PI; // regarde vers la gauche (ou le portail va s'ouvrir)
            _playerDir = 2;
            _usingGamepad = false;

            if (_state != null)
            {
                _state.blood = 5000.0;
                _state.moonTimeLeft = 0f;
                _state.repBoots = 5;
                _state.repGlamour = 0;
                _state.tutorialCompleted = true;
                _state.tutorialStep = TutorialTotalSteps;
                _state.eternalNightAchieved = false;
                _state.upgrades.Clear();
                string[] look = { "hair", "eyes", "fangs", "cape", "bat_dash", "charm_pulse" };
                for (int i = 0; i < look.Length; i++)
                    _state.upgrades.Add(look[i]);
            }

            _teddyVarehimTestEnabled = true;
            ResetSuperPowersState();
            _dashCharges = GetMaxDashCharges();
            _dashCooldown = 0f;
            _dashTimer = 0f;
            _dashInvulnTimer = 0f;

            ClearList(_followers);
            ClearList(_roamingGirls);
            ClearEnemies();
            ClearProjectiles();
            ClearRitualsAndParticles();
            CancelAscensionAnim();
            _fx?.ClearTransientFx();

            if (_playerGo != null)
            {
                _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
                _playerGo.transform.localRotation = Quaternion.identity;
                _playerGo.transform.localScale = Vector3.one;
            }
            RefreshPlayerSprite();
            UpdateAuraVisual(0f);

            if (_cam != null)
            {
                _cam.orthographicSize = 4.10f;
                _baseCamOrthoSize = 4.10f;
                _cam.transform.position = new Vector3(_varehimPortalDemoCenter.x, _varehimPortalDemoCenter.y + 0.55f, -10f);
            }
        }

        public void AdvanceVarehimPortalDemo(float dt, int simStep)
        {
            if (!_varehimPortalDemoInit) return;
            _isDead = false;
            _varehimPortalDemoElapsed += dt;

            // Step 8 (~0.13s) : Varehim dechire le voile sur la gauche de la cour et jaillit vers le vampire
            if (!_varehimPortalDemoSpawned && simStep >= 8)
            {
                _varehimPortalDemoSpawned = true;
                Vector2 spawnPos = _varehimPortalDemoCenter + new Vector2(-2.25f, -0.35f);
                SpawnEnemyAt(EnemyKind.Varehim, spawnPos, 12f, true, true);
                _crimsonFlashAlpha = 0.24f;
            }

            // A partir de 0.52s apres le debut (0.39s apres l'ouverture), le vampire recule vers la droite devant Varehim
            if (_varehimPortalDemoElapsed >= 0.52f)
            {
                _pointerTarget = _varehimPortalDemoCenter + new Vector2(18.0f, -0.35f);
            }
            else
            {
                _pointerTarget = null;
                _facingAngle = Mathf.PI;
                _playerDir = 2;
            }

            UpdateTimers(dt);
            UpdatePlayerMovement(dt);
            _playerVelocity = dt > 0.0001f ? (_playerPos - _prevPlayerPosForVel) / dt : Vector2.zero;
            _prevPlayerPosForVel = _playerPos;

            if (_enemies.Count > 0)
                UpdateActiveEnemies(dt, 0, 0, dt);

            UpdateParticlesAndLabels(dt);

            if (_cam != null)
            {
                _cam.orthographicSize = 4.10f;
                _cam.transform.position = new Vector3(_varehimPortalDemoCenter.x, _varehimPortalDemoCenter.y + 0.55f, -10f);
            }

            _fx?.Tick(dt, _varehimPortalDemoCenter, false);
        }
    }
}
#endif
