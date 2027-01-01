#if UNITY_EDITOR
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private bool _ascDemoInit;
        private bool _ascDemoTriggered;
        private bool _ascDemoRestoredLook;

        // Exécuté après TestMobileCrowd sur la scène jetable, avec les acteurs de la poursuite.
        private void TestAscensionClearing()
        {
            int roses = _state.roses;
            TestAscensionAtWall();
            Vector2 origin = WorldConfig.AltarPos;
            _playerPos = origin;
            _roamingGirls.Add(CreateGirlEntity(GameCatalog.GirlTypes[0], origin, false));
            for (int i = 0; i < _followers.Count; i++)
                _followers[i].Pos = origin + new Vector2(Mathf.Cos(i * 2.4f), Mathf.Sin(i * 2.4f)) * (i % 7) * 0.3f;
            for (int i = 0; i < _enemies.Count; i++)
                _enemies[i].Pos = origin + new Vector2(Mathf.Cos(i * 0.52f), Mathf.Sin(i * 0.52f)) * 2.2f;
            StartSelfSacrificeAscension(true, 5, false);
            const float dt = 1f / 60f;
            for (int frame = 0; frame < 100; frame++)
            {
                UpdateAscensionAnimation(dt);
                UpdatePlayerMovement(dt);
                UpdateRoamingGirls(dt);
                UpdateFollowersFormation(dt);
                UpdateActiveEnemies(dt, GetTotalGirls(), 1);
                if (frame == 0 && (_followers[0].Pos - origin).magnitude > 0.25f)
                    throw new System.InvalidOperationException("Ascension crowd jumped");
            }
            float girls = (_roamingGirls[0].Pos - origin).magnitude;
            foreach (var g in _followers) girls = Mathf.Min(girls, (g.Pos - origin).magnitude);
            float enemies = float.MaxValue;
            foreach (var e in _enemies) enemies = Mathf.Min(enemies, (e.Pos - origin).magnitude);
            Debug.Log($"[Ascension] minGirl={girls:F2} minEnemy={enemies:F2} followers={_followers.Count} enemies={_enemies.Count}");
            if (girls < 4.5f || enemies < 5f || _followers.Count != MaxVisibleFollowers || GetTotalGirls() != 100
                || _enemies.Count != 12 || _state.roses != roses || _roamingGirls.Count != 1)
                throw new System.InvalidOperationException("Ascension clearing or rewards changed");
            _cam.transform.position = new Vector3(origin.x, origin.y, -10f);
            _cam.orthographicSize = 6.86f;
            LateUpdateCharacterContour();
        }

        public void TestAscensionRebirth()
        {
            int roses = _state.roses;
            bool respawned = false;
            const float dt = 1f / 30f;
            for (int i = 0; i < 600 && IsAscensionAnimActive(); i++)
            {
                UpdateAscensionAnimation(dt);
                if (!respawned && _ascPhase == AscensionAnimPhase.NextRunBloodPool)
                {
                    respawned = true;
                    if (!AreThreatsHeldByRebirth()) throw new System.InvalidOperationException("Rebirth unguarded");
                    _roamingGirls[0].Pos = _playerPos;
                }
                UpdateRoamingGirls(dt);
                UpdateFollowersFormation(dt);
                if (_ascPhase == AscensionAnimPhase.NextRunReborn &&
                    (_roamingGirls[0].Pos - _playerPos).sqrMagnitude < 4f * 4f)
                    throw new System.InvalidOperationException("Rebirth obscured");
            }
            if (!respawned || IsAscensionAnimActive() || _state.roses != roses || GetTotalGirls() != 0
                || _followers.Count != 0 || !_playerSr.enabled || InAscensionClearing(_playerPos))
                throw new System.InvalidOperationException("Ascension did not release normal gameplay");
            for (int i = 0; i < 249; i++)
            {
                TickRebirthGrace(0.01f);
                UpdateThreatsAndEnemies(0.01f);
                if (!AreThreatsHeldByRebirth() || _enemies.Count != 0)
                    throw new System.InvalidOperationException("Early enemy after rebirth");
            }
            TickRebirthGrace(0.02f);
            if (AreThreatsHeldByRebirth()) throw new System.InvalidOperationException("Enemy spawns still blocked");
            Debug.Log("[Ascension] Rebirth complete, roses retained, crowd released, 2.5s spawn grace passed.");
        }

        private void TestAscensionAtWall()
        {
            // Trouver une portion dégagée de la clôture pour tester le glissement latéral.
            const float edge = WorldConfig.BorderPad + 0.6f;
            Vector2 start = default;
            for (float y = 8f; y < WorldConfig.WorldH - 8f; y += 0.5f)
            {
                if (IsPointBlocked(edge + 1f, y, 0.6f)) continue;
                bool open = true;
                for (int i = -12; i <= 12; i++)
                    if (IsPointBlocked(edge, y + i * 0.5f, 0.55f)) { open = false; break; }
                if (open) { start = new Vector2(edge, y); break; }
            }
            if (start == Vector2.zero) throw new System.InvalidOperationException("No open border for Ascension test");
            _playerPos = start + Vector2.right;
            StartSelfSacrificeAscension(false, 5, false);
            Vector2 pos = start;
            for (int i = 1; i <= 45; i++)
            {
                MoveOutOfAscension(ref pos, 0, 4.65f, FollowerNavPad, Mathf.SmoothStep(0f, 1f, i / 20f), 1f / 30f);
                if (IsPointBlocked(pos.x, pos.y, FollowerNavPad))
                    throw new System.InvalidOperationException("Ascension crossed a wall");
            }
            if ((pos - _playerPos).magnitude < 4.5f)
                throw new System.InvalidOperationException("Ascension blocked against wall");
            CancelAscensionAnim();
            if (InAscensionClearing(pos)) throw new System.InvalidOperationException("Ascension cancellation");
        }

        public void SetupAscensionDemo()
        {
            if (_ascDemoInit) return;
            _ascDemoInit = true;
            _ascDemoTriggered = false;
            _ascDemoRestoredLook = false;

            _onSplashScreen = false;
            _onLandingScreen = false;
            _paused = false;
            _drawerOpen = false;
            _isDead = false;
            _showVictoryOverlay = false;
            _showConfirmModal = false;
            Time.timeScale = 1f;

            _playerPos = WorldConfig.AltarPos;
            _prevPlayerPosForVel = _playerPos;
            _playerVelocity = Vector2.zero;
            _facingAngle = -Mathf.PI * 0.5f;
            _playerDir = 0;

            if (_state != null)
            {
                _state.blood = 50000.0;
                _state.runBlood = 50000.0;
                _state.tutorialCompleted = true;
                _state.tutorialStep = TutorialTotalSteps;
                _state.eternalNightAchieved = false;
                ApplyDemoVampireLook();
            }

            ClearList(_followers);
            ClearList(_roamingGirls);
            ClearEnemies();
            ClearProjectiles();
            ClearRitualsAndParticles();
            CancelAscensionAnim();

            if (_playerGo != null)
            {
                _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
                _playerGo.transform.localScale = Vector3.one;
            }
            RefreshPlayerSprite();
            UpdateAuraVisual(0f);

            if (_cam != null)
            {
                _baseCamOrthoSize = 4.6f;
                _cam.orthographicSize = 4.2f;
                _cam.transform.position = new Vector3(_playerPos.x, _playerPos.y + 0.35f, -10f);
            }
        }

        private void ApplyDemoVampireLook()
        {
            if (_state == null || _state.upgrades == null) return;
            string[] look = { "hair", "eyes", "fangs", "cape", "rose" };
            for (int i = 0; i < look.Length; i++)
            {
                if (!_state.upgrades.Contains(look[i]))
                    _state.upgrades.Add(look[i]);
            }
        }

        private float _ascDemoWalk;

        // Apres la renaissance : arret, puis course a droite, en bas, a gauche, en haut, et marche lente vers le bas
        private void AdvanceAscensionDemoWalk(float dt)
        {
            if (!_ascDemoRestoredLook || IsAscensionAnimActive() || _playerGo == null) return;
            _ascDemoWalk += dt;
            int step = Mathf.FloorToInt(_ascDemoWalk / 0.75f);
            if (step < 1 || step > 5) return;
            _playerDir = new[] { 3, 0, 2, 1, 0 }[step - 1];
            Vector2 dir = new[] { Vector2.down, Vector2.up, Vector2.left, Vector2.right }[_playerDir];
            _playerVelocity = dir * (step == 5 ? 2f : 3.6f);
            _playerPos += _playerVelocity * dt;
            _playerWalkTimer += dt * 9.5f;
            _playerMoving = true;
            _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
            RefreshPlayerSprite();
            _playerMoving = false;
        }

        public void AdvanceAscensionDemo(float dt, float simElapsed)
        {
            if (!_ascDemoInit) return;
            _isDead = false;
            _drawerOpen = false;
            _paused = false;

            // Brief standing beat at the Crimson Altar, then launch self-sacrifice -> next run resurrection
            if (!_ascDemoTriggered && simElapsed >= 0.45f)
            {
                _ascDemoTriggered = true;
                StartSelfSacrificeAscension(true, 5, false);
            }

            // Keep iconic vampire look after ResetRunKeepMeta so the blood rebirth clearly shows our vampire
            if (!_ascDemoRestoredLook && _ascPhase == AscensionAnimPhase.NextRunBloodPool)
            {
                _ascDemoRestoredLook = true;
                ApplyDemoVampireLook();
            }

            UpdateTimers(dt);
            UpdateAscensionAnimation(dt);
            UpdatePlayerMovement(dt);
            AdvanceAscensionDemoWalk(dt);
            UpdateRoamingGirls(dt);
            UpdateParticlesAndLabels(dt);

            if (_cam != null)
            {
                float targetOrtho = _ascPhase == AscensionAnimPhase.None ? 4.1f : 3.55f;
                _cam.orthographicSize = Mathf.Lerp(_cam.orthographicSize, targetOrtho, Mathf.Min(1f, dt * 6f));

                Vector3 targetPos = new Vector3(_playerPos.x, _playerPos.y + 0.40f, -10f);
                Vector3 nextPos = Vector3.Lerp(_cam.transform.position, targetPos, Mathf.Min(1f, dt * 9f));
                if (_shakeTimer > 0f)
                {
                    _shakeTimer = Mathf.Max(0f, _shakeTimer - dt);
                    Vector2 off = UnityEngine.Random.insideUnitCircle * _shakeIntensity * (_shakeTimer / 0.35f);
                    nextPos.x += off.x;
                    nextPos.y += off.y;
                }
                _cam.transform.position = nextPos;
                if (_ascVeilGo != null && _ascVeilSr != null && _ascVeilSr.enabled)
                {
                    float alpha = _ascVeilSr.color.a;
                    UpdateAscensionVeilTransform(alpha);
                }
                _fx?.Tick(dt, new Vector2(_cam.transform.position.x, _cam.transform.position.y), false);
            }
            LateUpdateCharacterContour(); // la capture suit aussitot : sans cela, le film montrerait les images sans contour
        }
    }
}
#endif
