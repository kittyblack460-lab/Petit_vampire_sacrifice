#if UNITY_EDITOR
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private bool _spDemoInit;
        private bool _spDash1Done;
        private bool _spDash2Done;
        private bool _spInvisDone;
        private bool _spSlowDone;
        private bool _spFreezeDone;
        private Vector2 _spDemoCenter;

        public void SetupSuperPowersDemo()
        {
            if (_spDemoInit) return;
            _spDemoInit = true;

            _onSplashScreen = false;
            _onLandingScreen = false;
            _paused = false;
            _drawerOpen = false;
            _isDead = false;
            _showVictoryOverlay = false;
            _showConfirmModal = false;
            Time.timeScale = 1f;

            // Place demo in open sunlit-moonlit central courtyard south of Altar for unobstructed pixel art
            _spDemoCenter = WorldConfig.AltarPos + new Vector2(0f, -6.5f);
            _playerPos = _spDemoCenter + new Vector2(-4.2f, 0f);
            _prevPlayerPosForVel = _playerPos;
            _playerVelocity = Vector2.zero;
            _facingAngle = 0f;
            _playerDir = 3;

            if (_state != null)
            {
                _state.blood = 25000.0;
                _state.tutorialCompleted = true;
                _state.tutorialStep = TutorialTotalSteps;
                _state.eternalNightAchieved = false;
                _state.repGlamour = 6;
                _state.repBoots = 2;
                _state.repParty = 3;
                _state.repRitual = 3;
                _state.repWard = 2;
                string[] unlockIds =
                {
                    "charm_pulse", "bat_dash", "double_dash", "charm_wave_plus",
                    "hair", "eyes", "cape", "fangs",
                    "super_invis", "super_slowmo", "super_freeze"
                };
                for (int i = 0; i < unlockIds.Length; i++)
                {
                    if (!_state.upgrades.Contains(unlockIds[i]))
                        _state.upgrades.Add(unlockIds[i]);
                }
                _state.equippedSuperPowerId = "super_invis";
            }

            ResetSuperPowersState();
            _dashCharges = GetMaxDashCharges();
            _dashCooldown = 0f;
            _dashTimer = 0f;
            _dashInvulnTimer = 0f;

            if (_playerGo != null)
                _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
            RefreshPlayerSprite();

            if (_cam != null)
            {
                _cam.orthographicSize = 6.2f;
                _cam.transform.position = new Vector3(_spDemoCenter.x, _spDemoCenter.y, -10f);
            }

            ClearList(_followers);
            ClearList(_roamingGirls);
            ClearEnemies();
            ClearProjectiles();

            // Spawn enemies on the right with fair spacing for Double Dash & Invisibility
            SpawnEnemyAt(EnemyKind.Werewolf, _spDemoCenter + new Vector2(5.4f, 1.5f), 30f, true, true);
            SpawnEnemyAt(EnemyKind.Hunter, _spDemoCenter + new Vector2(6.2f, -1.6f), 30f, true, true);
            SpawnEnemyAt(EnemyKind.WerewolfAlpha, _spDemoCenter + new Vector2(7.0f, 0.2f), 30f, true, true);
        }

        private void SpawnDemoGirlCluster(Vector2 center)
        {
            Vector2[] offsets =
            {
                new Vector2(-2.2f, 1.4f),
                new Vector2(-0.5f, 2.0f),
                new Vector2(1.4f, 1.5f),
                new Vector2(2.6f, 0.4f),
                new Vector2(1.8f, -1.4f),
                new Vector2(-0.2f, -1.9f),
                new Vector2(-2.4f, -1.1f),
                new Vector2(0.5f, 0.2f),
                new Vector2(3.5f, -0.5f)
            };

            for (int i = 0; i < offsets.Length; i++)
            {
                GirlArchetype type = GameCatalog.GirlTypes[i % GameCatalog.GirlTypes.Length];
                Vector2 p = center + offsets[i];
                if (!IsPointBlocked(p.x, p.y, 0.6f))
                    _roamingGirls.Add(CreateGirlEntity(type, p, false, i * 3));
            }
        }

        public void AdvanceSuperPowersDemo(float dt, float simElapsed)
        {
            if (!_spDemoInit) return;
            _isDead = false;

            // Phase 1 (0.0s - 2.1s): DOUBLE BAT DASH (2 dashes enchaines!)
            if (!_spDash1Done && simElapsed >= 0.35f)
            {
                _spDash1Done = true;
                _facingAngle = 0.28f;
                _playerDir = 3;
                TriggerBatDash();
            }
            if (!_spDash2Done && simElapsed >= 0.90f)
            {
                _spDash2Done = true;
                _facingAngle = -0.65f;
                _playerDir = 0;
                TriggerBatDash();
            }

            // Phase 2 (2.1s - 4.6s): INVISIBILITE (ennemis perdent la trace et errent)
            if (!_spInvisDone && simElapsed >= 2.10f)
            {
                _spInvisDone = true;
                _superPowerCooldownLeft = 0f;
                if (_state != null) _state.equippedSuperPowerId = "super_invis";
                TriggerSuperInvisibility();
            }

            // Phase 3 (4.6s - 7.0s): TEMPS RALENTI (ennemis x0.5 + trainee multi-frames!)
            if (!_spSlowDone && simElapsed >= 4.60f)
            {
                _spSlowDone = true;
                _invisTimeLeft = 0f;
                _superPowerCooldownLeft = 0f;
                if (_state != null) _state.equippedSuperPowerId = "super_slowmo";
                ClearEnemies();
                SpawnEnemyAt(EnemyKind.HunterElite, _playerPos + new Vector2(-5.2f, 1.4f), 20f, true, true);
                SpawnEnemyAt(EnemyKind.Werewolf, _playerPos + new Vector2(5.0f, -1.4f), 20f, true, true);
                SpawnSilverBolt(_playerPos + new Vector2(-4.8f, 1.4f), new Vector2(1f, -0.22f), false);
                SpawnSilverBolt(_playerPos + new Vector2(-4.8f, 0.5f), new Vector2(1f, 0.08f), false);
                TriggerSuperSlowMo();
            }

            // Phase 4 (7.0s - 10.0s): GEL GLACIAL (ennemis et projectiles figes dans la glace!)
            if (!_spFreezeDone && simElapsed >= 7.00f)
            {
                _spFreezeDone = true;
                _slowMoTimeLeft = 0f;
                _slowMoClockPulse = 0f;
                _superPowerCooldownLeft = 0f;
                if (_state != null) _state.equippedSuperPowerId = "super_freeze";
                ClearEnemies();
                ClearProjectiles();
                SpawnEnemyAt(EnemyKind.WerewolfAlpha, _spDemoCenter + new Vector2(-2.2f, 1.4f), 25f, true, true);
                SpawnEnemyAt(EnemyKind.HunterElite, _spDemoCenter + new Vector2(2.6f, 0.9f), 25f, true, true);
                SpawnEnemyAt(EnemyKind.Werewolf, _spDemoCenter + new Vector2(0.4f, -1.8f), 25f, true, true);
                SpawnSilverBolt(_spDemoCenter + new Vector2(1.8f, 0.8f), new Vector2(-1f, -0.15f), false);
                TriggerSuperFreeze();
            }

            // Choreographed smooth movement targets for each phase
            if (simElapsed < 2.10f)
            {
                _pointerTarget = _spDemoCenter + new Vector2(-1.0f, -2.0f);
            }
            else if (simElapsed < 4.60f)
            {
                float t = (simElapsed - 2.10f) / 2.50f;
                _pointerTarget = _spDemoCenter + new Vector2(Mathf.Lerp(-1.0f, -3.5f, t), Mathf.Sin(t * Mathf.PI) * 1.6f);
            }
            else if (simElapsed < 7.00f)
            {
                // Wide fast oval sprint to showcase the multi-frame cyan ghost trail!
                float t = (simElapsed - 4.60f) / 2.40f;
                float ang = t * Mathf.PI * 2.2f;
                _pointerTarget = _spDemoCenter + new Vector2(Mathf.Cos(ang) * 4.8f, Mathf.Sin(ang) * 2.6f);
            }
            else
            {
                // Glide freely right next to frozen enemies encased in ice prisons!
                float t = (simElapsed - 7.00f) / 3.00f;
                float ang = t * Mathf.PI * 2.0f;
                _pointerTarget = _spDemoCenter + new Vector2(Mathf.Cos(ang) * 3.4f, Mathf.Sin(ang) * 2.1f);
            }

            // Step real simulation with world timescale split!
            float worldDt = dt * GetSuperWorldTimeScale();
            UpdateTimers(dt);
            UpdateSuperPowers(dt);
            UpdatePlayerMovement(dt);
            _playerVelocity = dt > 0.0001f ? (_playerPos - _prevPlayerPosForVel) / dt : Vector2.zero;
            _prevPlayerPosForVel = _playerPos;

            UpdateRoamingGirls(worldDt);
            UpdateFollowersFormation(worldDt);
            // Keep player invulnerable to accidental demo collision during transitions
            float savedInvuln = _dashInvulnTimer;
            if (_dashInvulnTimer < 0.02f && simElapsed < 7.0f) _dashInvulnTimer = 0.02f;
            UpdateActiveEnemies(worldDt, GetTotalGirls(), 2);
            _dashInvulnTimer = savedInvuln;
            _isDead = false;
            UpdateParticlesAndLabels(dt);

            if (_cam != null)
            {
                Vector3 targetCam = new Vector3(_playerPos.x, _playerPos.y, -10f);
                _cam.transform.position = Vector3.Lerp(_cam.transform.position, targetCam, Mathf.Min(1f, dt * 6.5f));
            }
            UpdateSuperWorldVeils();
            _fx?.Tick(dt, new Vector2(_cam != null ? _cam.transform.position.x : _playerPos.x, _cam != null ? _cam.transform.position.y : _playerPos.y), false);
        }
    }
}
#endif
