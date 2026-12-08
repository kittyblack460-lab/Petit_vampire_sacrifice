#if UNITY_EDITOR
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private bool _dashDemoInit;
        private bool _dashDemoTriggered;
        private Vector2 _dashDemoCenter;

        public void SetupBatDashDemo()
        {
            if (_dashDemoInit) return;
            _dashDemoInit = true;
            _dashDemoTriggered = false;

            // Determinisme absolu pour comparaison Avant / Apres a la frame pres
            UnityEngine.Random.InitState(2026);
            Time.captureFramerate = 60;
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

            // Cour degagee au sud de l'Autel, cadrage resserre sur la trajectoire du dash
            _dashDemoCenter = WorldConfig.AltarPos + new Vector2(0f, -6.5f);
            _playerPos = _dashDemoCenter + new Vector2(-3.8f, -0.45f);
            _prevPlayerPosForVel = _playerPos;
            _playerVelocity = Vector2.zero;
            _facingAngle = 0.14f;
            _playerDir = 3;
            _usingGamepad = true;

            if (_state != null)
            {
                _state.blood = 5000.0;
                _state.moonTimeLeft = 0f;
                _state.repBoots = 0;
                _state.repGlamour = 2;
                _state.tutorialCompleted = true;
                _state.tutorialStep = TutorialTotalSteps;
                _state.eternalNightAchieved = false;
                _state.upgrades.Clear();
                string[] look = { "hair", "eyes", "fangs", "cape", "bat_dash", "charm_pulse" };
                for (int i = 0; i < look.Length; i++)
                    _state.upgrades.Add(look[i]);
                CrimsonBalance.SetMetaLevel(_state, "meta_reflex", 0);
                CrimsonBalance.SetMetaLevel(_state, "meta_magnet", 1);
            }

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
                _cam.orthographicSize = 3.85f;
                _baseCamOrthoSize = 3.85f;
                _cam.transform.position = new Vector3(_dashDemoCenter.x, _dashDemoCenter.y, -10f);
            }
        }

        public void AdvanceBatDashDemo(float dt, int frameIdx)
        {
            if (!_dashDemoInit) return;
            _isDead = false;

            // Frames 0..7 : courte marche vers la droite avant le dash
            if (frameIdx < 8)
            {
                _pointerTarget = _dashDemoCenter + new Vector2(4.0f, 0.55f);
            }
            else if (!_dashDemoTriggered && frameIdx >= 8)
            {
                _dashDemoTriggered = true;
                _pointerTarget = null;
                _facingAngle = 0.14f;
                _playerDir = 3;
                TriggerBatDash();
            }
            else
            {
                _pointerTarget = null;
            }

            UpdateTimers(dt);
            UpdatePlayerMovement(dt);
            _playerVelocity = dt > 0.0001f ? (_playerPos - _prevPlayerPosForVel) / dt : Vector2.zero;
            _prevPlayerPosForVel = _playerPos;
            UpdateParticlesAndLabels(dt);

            if (_cam != null)
            {
                _cam.orthographicSize = 3.85f;
                _cam.transform.position = new Vector3(_dashDemoCenter.x, _dashDemoCenter.y, -10f);
            }

            _fx?.Tick(dt, _dashDemoCenter, false);
        }
    }
}
#endif
