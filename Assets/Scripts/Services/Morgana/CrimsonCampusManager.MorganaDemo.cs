#if UNITY_EDITOR
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private bool _morganaDemoInit;
        private bool _morganaDemoDash1;
        private bool _morganaDemoSac1;
        private bool _morganaDemoRefill2;
        private bool _morganaDemoDash2;
        private bool _morganaDemoSac2;
        private bool _morganaDemoRefill3;
        private bool _morganaDemoSac3;

        public void SetupMorganaDuelDemo()
        {
            if (_morganaDemoInit) return;
            _morganaDemoInit = true;
            _morganaDemoDash1 = false;
            _morganaDemoSac1 = false;
            _morganaDemoRefill2 = false;
            _morganaDemoDash2 = false;
            _morganaDemoSac2 = false;
            _morganaDemoRefill3 = false;
            _morganaDemoSac3 = false;

            CrimsonLoc.SetLanguage(2); // Espanol para la vista previa

            _onSplashScreen = false;
            _onStoryScreen = false;
            _onLandingScreen = false;
            _paused = false;
            _drawerOpen = false;
            _isDead = false;
            _showVictoryOverlay = false;
            _showConfirmModal = false;
            _showMapSelectorModal = false;
            _showWardrobeModal = false;
            Time.timeScale = 1f;

            if (_state != null)
            {
                _state.blood = CrimsonBalance.BloodGoalTarget;
                _state.runBlood = CrimsonBalance.BloodGoalTarget;
                _state.tutorialCompleted = true;
                _state.tutorialStep = TutorialTotalSteps;
                _state.eternalNightAchieved = false;
                _state.morganaIntroVisitSeen = true;
                _state.morganaTauntStage = 2;
                _state.morganaPendingTauntStage = 2;
                _state.morganaFinalDuelPending = true;
                string[] look = { "hair", "eyes", "fangs", "cape", "rose", "wings", "bat_dash", "charm_pulse" };
                for (int i = 0; i < look.Length; i++)
                {
                    if (!_state.upgrades.Contains(look[i]))
                        _state.upgrades.Add(look[i]);
                }
            }

            ClearList(_followers);
            ClearList(_roamingGirls);
            ClearEnemies();
            ClearProjectiles();
            ClearHolyWaterZones();
            ClearRitualsAndParticles();
            CancelAscensionAnim();
            ResetMorganaAntagonistState();

            _playerPos = WorldConfig.AltarPos + new Vector2(-2.2f, -2.1f);
            _prevPlayerPosForVel = _playerPos;
            _playerVelocity = Vector2.zero;
            _facingAngle = Mathf.PI * 0.35f;
            _playerDir = 1;
            _dashCharges = GetMaxDashCharges();
            _dashCooldown = 0f;

            if (_playerGo != null)
            {
                _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
                _playerGo.transform.localScale = Vector3.one;
            }
            RefreshPlayerSprite();
            UpdateAuraVisual(0f);

            // Arranca el Duelo Final de Morgana justo al norte del Altar Carmesi
            TryStartMorganaFinalDuel();
            // Avance rapide de la cinematique d'intro pour la demo editeur
            _morganaMode = MorganaMode.DuelActive;
            _morganaModeElapsed = 0f;
            _morganaBannerTimer = 1.2f;
            _morganaOrbCooldown = 0.65f;
            _morganaCurseCooldown = 0.90f;
            ClearMorganaEclipseAnchors();
            _morganaAltarSealed = false;

            SpawnDemoFollowersAroundPlayer(GetMorganaCritRitualFollowers());
            for (int i = 0; i < 8; i++) SpawnRoamingGirl();

            if (_cam != null)
            {
                _baseCamOrthoSize = 8.4f;
                _cam.orthographicSize = 8.8f;
                Vector2 focus = WorldConfig.AltarPos + new Vector2(0f, 2.95f);
                _cam.transform.position = new Vector3(focus.x, focus.y, -10f);
            }
        }

        private void SpawnDemoFollowersAroundPlayer(int count)
        {
            ClearList(_followers);
            if (_state != null)
            {
                for (int i = 0; i < _state.girlCounts.Length; i++) _state.girlCounts[i] = 0;
            }
            for (int i = 0; i < count; i++)
            {
                GirlArchetype type = GameCatalog.GirlTypes[(i * 2) % GameCatalog.GirlTypes.Length];
                float ang = (i / (float)Mathf.Max(1, count)) * Mathf.PI * 2f + 0.4f;
                Vector2 offset = new Vector2(Mathf.Cos(ang) * 1.65f, Mathf.Sin(ang) * 1.15f);
                GirlEntity g = CreateGirlEntity(type, _playerPos + offset, true, i * 3);
                _followers.Add(g);
                if (_state != null && type.Index < _state.girlCounts.Length)
                    _state.girlCounts[type.Index]++;
            }
        }

        public void AdvanceMorganaDuelDemo(float dt, float simElapsed)
        {
            if (!_morganaDemoInit) return;
            _isDead = false;
            _paused = false;
            _drawerOpen = false;
            _dashInvulnTimer = Mathf.Max(_dashInvulnTimer, 0.25f);

            Vector2 desiredPos;
            if (simElapsed < 1.35f)
                desiredPos = Vector2.Lerp(WorldConfig.AltarPos + new Vector2(-2.2f, -2.1f), WorldConfig.AltarPos + new Vector2(2.6f, -1.6f), simElapsed / 1.35f);
            else if (simElapsed < 2.25f)
                desiredPos = Vector2.Lerp(WorldConfig.AltarPos + new Vector2(2.6f, -1.6f), WorldConfig.AltarPos + new Vector2(0.1f, -0.4f), (simElapsed - 1.35f) / 0.90f);
            else if (simElapsed < 4.15f)
            {
                float a = (simElapsed - 2.25f) / 1.90f;
                desiredPos = WorldConfig.AltarPos + new Vector2(Mathf.Sin(a * Mathf.PI * 1.4f) * -3.8f, -1.8f + Mathf.Cos(a * Mathf.PI) * 1.1f);
            }
            else if (simElapsed < 5.10f)
                desiredPos = Vector2.Lerp(WorldConfig.AltarPos + new Vector2(-3.2f, -1.8f), WorldConfig.AltarPos + new Vector2(0.0f, -0.35f), (simElapsed - 4.15f) / 0.95f);
            else if (simElapsed < 6.15f)
            {
                float a = (simElapsed - 5.10f) / 1.05f;
                desiredPos = WorldConfig.AltarPos + new Vector2(Mathf.Sin(a * Mathf.PI) * 3.1f, -1.35f + (1f - Mathf.Sin(a * Mathf.PI)) * 0.9f);
            }
            else
                desiredPos = WorldConfig.AltarPos + new Vector2(0f, -0.4f);

            Vector2 prevPos = _playerPos;
            _playerPos = Vector2.Lerp(_playerPos, desiredPos, Mathf.Min(1f, dt * 6.5f));
            Vector2 delta = _playerPos - prevPos;
            _playerMoving = delta.sqrMagnitude > 0.0002f;
            if (_playerMoving)
            {
                _facingAngle = Mathf.Atan2(delta.y, delta.x);
                _playerDir = Mathf.Abs(delta.x) > Mathf.Abs(delta.y) ? (delta.x >= 0f ? 3 : 2) : (delta.y >= 0f ? 1 : 0);
            }
            if (_playerGo != null)
                _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);

            if (!_morganaDemoDash1 && simElapsed >= 1.30f)
            {
                _morganaDemoDash1 = true;
                _dashCharges = GetMaxDashCharges();
                _dashTimer = 0f;
                TriggerBatDash();
            }

            if (!_morganaDemoSac1 && simElapsed >= 2.15f)
            {
                _morganaDemoSac1 = true;
                ClearMorganaEclipseAnchors();
                _morganaAltarSealed = false;
                _morganaMode = MorganaMode.DuelActive;
                _playerPos = WorldConfig.AltarPos + new Vector2(0f, -0.35f);
                SacrificeCrowd(true);
            }

            if (!_morganaDemoRefill2 && simElapsed >= 3.55f)
            {
                _morganaDemoRefill2 = true;
                SpawnDemoFollowersAroundPlayer(GetMorganaCritRitualFollowers());
                _morganaCurseCooldown = 0.05f;
            }

            if (!_morganaDemoDash2 && simElapsed >= 4.05f)
            {
                _morganaDemoDash2 = true;
                _dashCharges = GetMaxDashCharges();
                _dashTimer = 0f;
                TriggerBatDash();
            }

            if (!_morganaDemoSac2 && simElapsed >= 4.65f)
            {
                _morganaDemoSac2 = true;
                ClearMorganaEclipseAnchors();
                _morganaAltarSealed = false;
                _morganaMode = MorganaMode.DuelActive;
                _playerPos = WorldConfig.AltarPos + new Vector2(0f, -0.35f);
                SacrificeCrowd(true);
            }

            if (!_morganaDemoRefill3 && simElapsed >= 5.60f)
            {
                _morganaDemoRefill3 = true;
                SpawnDemoFollowersAroundPlayer(GetMorganaCritRitualFollowers());
                _morganaOrbCooldown = 0.05f;
                _morganaCurseCooldown = 0.10f;
            }

            if (!_morganaDemoSac3 && simElapsed >= 6.15f)
            {
                _morganaDemoSac3 = true;
                ClearMorganaEclipseAnchors();
                _morganaAltarSealed = false;
                _morganaMode = MorganaMode.DuelActive;
                _playerPos = WorldConfig.AltarPos + new Vector2(0f, -0.35f);
                SacrificeCrowd(true);
            }

            UpdateTimers(dt);
            UpdateAuraVisual(dt);
            RefreshPlayerSprite();
            UpdateRoamingGirls(dt);
            UpdateFollowersFormation(dt);
            UpdateSacrificeAnimations(dt);
            UpdateThreatsAndEnemies(dt, dt);
            UpdateMorganaAntagonist(dt, dt);
            UpdateParticlesAndLabels(dt);

            if (_cam != null)
            {
                Vector2 focus = Vector2.Lerp(WorldConfig.AltarPos + new Vector2(0f, 2.85f), _morganaPos + new Vector2(0f, -0.4f), 0.35f);
                Vector3 nextPos = Vector3.Lerp(_cam.transform.position, new Vector3(focus.x, focus.y, -10f), Mathf.Min(1f, dt * 5f));
                if (_shakeTimer > 0f)
                {
                    _shakeTimer = Mathf.Max(0f, _shakeTimer - dt);
                    Vector2 off = UnityEngine.Random.insideUnitCircle * _shakeIntensity * 0.45f;
                    nextPos.x += off.x;
                    nextPos.y += off.y;
                }
                _cam.transform.position = nextPos;
            }
        }

        public Sprite GetMorganaDemoPortraitSprite(int frame)
        {
            return MorganaDuelSpriteAtlas.GetSprite(MorganaAnimPose.IdleHover, frame, false);
        }

        public void GetMorganaDemoHudState(
            out int shieldsLeft,
            out int shieldsMax,
            out int phase,
            out bool defeated,
            out float hitFlash,
            out string quote,
            out string sub,
            out float quoteAlpha,
            out int animFrame)
        {
            shieldsLeft = _morganaShieldSeals;
            shieldsMax = _morganaShieldMaxSeals;
            phase = _morganaDuelPhase;
            defeated = _morganaMode == MorganaMode.DuelDefeat || (_state != null && _state.eternalNightAchieved);
            hitFlash = _morganaHitFlashTimer;
            quote = _morganaDialogueText;
            sub = _morganaDialogueSub;
            quoteAlpha = _morganaDialogueTimer > 0.01f ? Mathf.Clamp01(_morganaDialogueTimer * 1.4f) : 0f;
            animFrame = _morganaAnimFrame;
        }
    }
}
#endif
