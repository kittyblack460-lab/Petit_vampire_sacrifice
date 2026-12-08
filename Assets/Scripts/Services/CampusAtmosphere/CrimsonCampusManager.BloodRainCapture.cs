#if UNITY_EDITOR
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private bool _bloodRainCapInit;
        private Vector2 _bloodRainCapCenter;

        public void SetupBloodRainCapture()
        {
            if (_bloodRainCapInit) return;
            _bloodRainCapInit = true;

            UnityEngine.Random.InitState(2026);
            Time.timeScale = 1f;
            enabled = false;

            _onSplashScreen = false;
            _onLandingScreen = false;
            _paused = false;
            _drawerOpen = false;
            _isDead = false;
            _showVictoryOverlay = false;
            _showConfirmModal = false;

            CrimsonVfxSettings.SetVfxLevel(CrimsonVfxSettings.LevelNormal);
            CrimsonVfxSettings.SetScreenShakeEnabled(false);

            _bloodRainCapCenter = WorldConfig.AltarPos + new Vector2(0f, -4.5f);
            _playerPos = _bloodRainCapCenter + new Vector2(-1.6f, -0.6f);
            _prevPlayerPosForVel = _playerPos;
            _playerVelocity = Vector2.zero;
            _facingAngle = -Mathf.PI * 0.5f;
            _playerDir = 0;
            _currentNightPhase = 2;

            if (_state != null)
            {
                _state.blood = 5000.0;
                _state.moonTimeLeft = 60f;
                _state.eternalNightAchieved = false;
                _state.tutorialCompleted = true;
                _state.tutorialStep = TutorialTotalSteps;
                _state.upgrades.Clear();
                string[] look = { "hair", "eyes", "fangs", "cape" };
                for (int i = 0; i < look.Length; i++)
                    _state.upgrades.Add(look[i]);
            }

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
                _cam.orthographicSize = 9.8f;
                _baseCamOrthoSize = 9.8f;
                _cam.transform.position = new Vector3(_bloodRainCapCenter.x, _bloodRainCapCenter.y, -10f);
            }

            // Warm-up ~3.8s so BloodRainBlend=1, density reaches full target, and splashes/ripples are active
            AtmosphereFrameState frame = BuildAtmosphereFrameState(false);
            const float stepDt = 1f / 60f;
            for (int i = 0; i < 228; i++)
                _fx?.Tick(stepDt, _bloodRainCapCenter, in frame);
        }

        public void PrepareBloodRainCaptureShot(int shotIndex)
        {
            if (!_bloodRainCapInit || _cam == null) return;

            if (shotIndex == 0)
            {
                // Vue normale de jeu (zoom reel)
                _cam.orthographicSize = 9.8f;
                _baseCamOrthoSize = 9.8f;
                _cam.transform.position = new Vector3(_bloodRainCapCenter.x, _bloodRainCapCenter.y, -10f);
            }
            else
            {
                // Plan rapproche pour bien voir la finesse des traits et les eclaboussures au sol
                AtmosphereFrameState frame = BuildAtmosphereFrameState(false);
                for (int i = 0; i < 18; i++)
                    _fx?.Tick(1f / 60f, _bloodRainCapCenter, in frame);
                _cam.orthographicSize = 5.2f;
                _baseCamOrthoSize = 5.2f;
                _cam.transform.position = new Vector3(_bloodRainCapCenter.x, _bloodRainCapCenter.y - 0.5f, -10f);
            }
        }
    }
}
#endif
