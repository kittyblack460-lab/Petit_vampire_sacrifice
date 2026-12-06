using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// In-game victory climax state machine ("La lune s'est revelee"):
    /// runs a ~4.55s cinematic sequence before handing off seamlessly into the 4-page Victory storybook:
    /// seismic camera quake + gamepad rumble, universal enemy panic flee, blood-red sky beams on the floor,
    /// player invulnerability, gothic banner reveal, and crimson-to-parchment curtain transition.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private enum VictorySequencePhase
        {
            None = 0,
            MoonAwakening = 1,
            TransitionFade = 2
        }

        private const float VictoryAwakeningDuration = 3.70f;
        private const float VictoryTransitionFadeDuration = 0.85f;
        private const float VictoryTotalDuration = VictoryAwakeningDuration + VictoryTransitionFadeDuration;

        private VictorySequencePhase _victorySeqPhase = VictorySequencePhase.None;
        private float _victorySeqElapsed;
        private bool _victoryAftershock1Fired;
        private bool _victoryAftershock2Fired;
        private bool _victoryBossFleeActive;
        private Vector2 _victoryBossFleeDir = Vector2.right;
        private float _victoryBossFleeTimer;

        private readonly VictoryBeamVfxService _victoryBeams = new VictoryBeamVfxService();

        private bool IsVictorySequenceActive()
        {
            return _victorySeqPhase != VictorySequencePhase.None;
        }

        private void StartVictoryInGameSequence()
        {
            if (IsVictorySequenceActive()) return;

            // 1. Close menus/modals, restore normal timeScale, cancel active hazards & superpowers
            _paused = false;
            _drawerOpen = false;
            _drawerAnimT = 0f;
            _showConfirmModal = false;
            _showVictoryOverlay = false;
            _pointerTarget = null;
            _altarMoonOfferHolding = false;
            _playerVelocity = Vector2.zero;
            _dashTimer = 0f;
            _dashInvulnTimer = 0f;
            CancelAscensionAnim();
            ResetTreeClimbState();
            ResetSuperPowersState();
            ResetGrimoireHoldState();
            Time.timeScale = 1f;

            // Cancel active hostile projectiles, holy water zones & solar beams immediately
            ClearProjectiles();
            ClearHolyWaterZones();
            ResetSolarSpotlightsForRun();
            ClearBossHazardsOnlyForVictory();
            ClearMorganaHazardsOnlyForVictory();

            _victorySeqPhase = VictorySequencePhase.MoonAwakening;
            _victorySeqElapsed = 0f;
            _victoryAftershock1Fired = false;
            _victoryAftershock2Fired = false;

            // Preload Victory storybook textures early so the fade-in to Page I has zero hitch
            StoryPageCatalog.PreloadChapter(StoryChapterId.Victory);

            // 2. Seismic audio, screen flash & haptic shockwave
            _audio?.Play("victory_moon_quake");
            _crimsonFlashAlpha = 0.72f;
            TriggerHapticVictoryQuakePulse(0.95f, 0.34f, 0.28f);

            // 3. Spawn dramatic world VFX (10 blood-red beams + ground pools + shockwaves + embers)
            _victoryBeams.Begin(transform, _playerPos, WorldConfig.AltarPos, _cam);
            SpawnBurst(_playerPos + Vector2.up * 0.9f, 22, GameCatalog.Hex("#ef1d42"));
            SpawnBurst(_playerPos + Vector2.up * 1.0f, 14, GameCatalog.Hex("#f2cc72"));
            SpawnParticle(_playerPos + Vector2.up * 0.3f, Vector2.zero, 1.9f, GameCatalog.Hex("#ef1d42"), ParticleKind.AscensionBeam, 2.2f);

            // 4. Make every enemy (and active boss) panic and flee off-screen immediately
            TriggerAllEnemiesVictoryFlee();
        }

        private void UpdateVictorySequence(float dt)
        {
            if (!IsVictorySequenceActive()) return;

            if (!Mathf.Approximately(Time.timeScale, 1f))
                Time.timeScale = 1f;

            _victorySeqElapsed += dt;

            // Seismic aftershocks at t = 1.6s and t = 2.6s
            if (!_victoryAftershock1Fired && _victorySeqElapsed >= 1.60f)
            {
                _victoryAftershock1Fired = true;
                _crimsonFlashAlpha = Mathf.Max(_crimsonFlashAlpha, 0.36f);
                TriggerHapticVictoryQuakePulse(0.76f, 0.30f, 0.20f);
                SpawnBurst(_playerPos + Vector2.up * 0.8f, 12, GameCatalog.Hex("#ef1d42"));
            }
            if (!_victoryAftershock2Fired && _victorySeqElapsed >= 2.60f)
            {
                _victoryAftershock2Fired = true;
                _crimsonFlashAlpha = Mathf.Max(_crimsonFlashAlpha, 0.28f);
                TriggerHapticVictoryQuakePulse(0.64f, 0.26f, 0.18f);
            }

            if (_victorySeqPhase == VictorySequencePhase.MoonAwakening && _victorySeqElapsed >= VictoryAwakeningDuration)
            {
                _victorySeqPhase = VictorySequencePhase.TransitionFade;
            }

            float fadeProgress = _victorySeqPhase == VictorySequencePhase.TransitionFade
                ? Mathf.Clamp01((_victorySeqElapsed - VictoryAwakeningDuration) / VictoryTransitionFadeDuration)
                : 0f;

            // Update blood-red sky beams & floor pools
            _victoryBeams.Tick(dt, 1f - fadeProgress * 0.65f);

            // Keep the vampire regal in place (gentle aura & cloak idle) while world erupts around him
            _playerMoving = false;
            _playerVelocity = Vector2.zero;
            _prevPlayerPosForVel = _playerPos;
            UpdateAuraVisual(dt);
            RefreshPlayerSprite();

            // Keep campus alive while all enemies flee in terror
            UpdateRoamingGirls(dt);
            UpdateFollowersFormation(dt);
            UpdateSacrificeAnimations(dt);
            UpdateActiveEnemies(dt, GetTotalGirls(), 0);
            UpdateVictoryBossFlee(dt);
            UpdateParticlesAndLabels(dt);
            UpdateCamera(dt);
            _fx?.Tick(dt, _cam != null ? new Vector2(_cam.transform.position.x, _cam.transform.position.y) : _playerPos, true);

            if (_victorySeqElapsed >= VictoryTotalDuration)
            {
                CompleteVictoryInGameSequence();
            }
        }

        private void CompleteVictoryInGameSequence()
        {
            CleanupVictorySequence();
            ClearEnemies();
            ClearBossEntities();
            ClearProjectiles();
            ClearHolyWaterZones();
            CrimsonGamepad.StopHaptics();
            OpenVictoryStoryCinematic(returnToPause: false, returnToVictoryOverlay: true);
        }

        private void CleanupVictorySequence()
        {
            _victorySeqPhase = VictorySequencePhase.None;
            _victorySeqElapsed = 0f;
            _victoryAftershock1Fired = false;
            _victoryAftershock2Fired = false;
            _victoryBossFleeActive = false;
            _victoryBossFleeTimer = 0f;
            _victoryBeams.Cleanup();
        }

        private float GetVictoryMoonAwakenIntensity()
        {
            if (!IsVictorySequenceActive()) return 0f;
            float rampIn = Mathf.Clamp01(_victorySeqElapsed / 0.55f);
            float rampEase = rampIn * rampIn * (3f - 2f * rampIn);
            return Mathf.Lerp(0.15f, 1.0f, rampEase);
        }

        private Vector2 GetVictoryCameraQuakeOffset()
        {
            if (!IsVictorySequenceActive()) return Vector2.zero;

            float t = _victorySeqElapsed;
            // Strong initial seismic shock (0..0.9s), sustained tremor, and two aftershocks at 1.6s & 2.6s
            float initialPeak = Mathf.Exp(-Mathf.Max(0f, t - 0.15f) * 2.15f);
            float aftershock1 = Mathf.Exp(-Mathf.Pow((t - 1.68f) / 0.34f, 2f)) * 0.72f;
            float aftershock2 = Mathf.Exp(-Mathf.Pow((t - 2.68f) / 0.36f, 2f)) * 0.58f;
            float baseRumble = 0.26f;

            float fadeOut = t > VictoryAwakeningDuration
                ? Mathf.Clamp01(1f - (t - VictoryAwakeningDuration) / (VictoryTransitionFadeDuration * 0.85f))
                : 1f;

            float amp = Mathf.Clamp01(initialPeak * 0.95f + aftershock1 + aftershock2 + baseRumble) * 0.44f * fadeOut;

            float lowX = Mathf.Sin(t * 24.0f) * 0.58f + Mathf.Cos(t * 15.5f + 0.7f) * 0.42f;
            float lowY = Mathf.Cos(t * 21.5f + 1.1f) * 0.56f + Mathf.Sin(t * 13.0f) * 0.44f;
            float highX = Mathf.Sin(t * 61.0f + 0.4f) * 0.32f;
            float highY = Mathf.Cos(t * 57.5f + 2.1f) * 0.32f;

            return new Vector2((lowX + highX) * amp, (lowY + highY) * amp * 0.88f);
        }

        private float GetVictoryCameraZoomFactor()
        {
            if (!IsVictorySequenceActive()) return 1f;
            float u = Mathf.Clamp01(_victorySeqElapsed / VictoryAwakeningDuration);
            float ease = 1f - Mathf.Pow(1f - u, 2.6f);
            return Mathf.Lerp(1.0f, 1.12f, ease);
        }

        private float GetVictoryHapticSeismicIntensity()
        {
            if (!IsVictorySequenceActive()) return 0f;
            float t = _victorySeqElapsed;
            float initialPeak = Mathf.Exp(-t * 1.45f) * 0.78f;
            float after1 = Mathf.Exp(-Mathf.Pow((t - 1.65f) / 0.35f, 2f)) * 0.58f;
            float after2 = Mathf.Exp(-Mathf.Pow((t - 2.65f) / 0.35f, 2f)) * 0.46f;
            float rumble = 0.24f + 0.08f * Mathf.Sin(t * 14f);
            float fade = t > VictoryAwakeningDuration
                ? Mathf.Clamp01(1f - (t - VictoryAwakeningDuration) / (VictoryTransitionFadeDuration * 0.85f))
                : 1f;
            return Mathf.Clamp01((initialPeak + after1 + after2 + rumble) * fade);
        }

        private void ClearBossHazardsOnlyForVictory()
        {
            for (int i = 0; i < _bossProjectiles.Count; i++)
                if (_bossProjectiles[i] != null && _bossProjectiles[i].Go != null) Destroy(_bossProjectiles[i].Go);
            _bossProjectiles.Clear();

            for (int i = 0; i < _bossHazards.Count; i++)
                if (_bossHazards[i] != null && _bossHazards[i].Go != null) Destroy(_bossHazards[i].Go);
            _bossHazards.Clear();

            for (int i = 0; i < _bossRunes.Count; i++)
                if (_bossRunes[i] != null && _bossRunes[i].Go != null) Destroy(_bossRunes[i].Go);
            _bossRunes.Clear();

            _bossPendingAction = BossPendingAction.None;
            _bossTelegraphTimer = 0f;
            _bossLungeTimer = 0f;
            _bossLungeChainLeft = 0;
            _bossSpiralShotsLeft = 0;
            if (_bossTelegraphSr != null) _bossTelegraphSr.enabled = false;
            if (_bossIceSr != null) _bossIceSr.enabled = false;
        }

        private void TriggerAllEnemiesVictoryFlee()
        {
            // 1. Convert every currently active enemy into panicked victory-flee mode
            int visibleCount = 0;
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null || e.Go == null) continue;
                StartEnemyVictoryFlee(e);
                if (!IsEnemyOffScreen(e.Pos, 0.4f))
                    visibleCount++;
            }

            // 2. If a Seal Boss is currently on screen, make it flee in panic too
            if (_bossActive && _bossGo != null && _bossSr != null)
            {
                _victoryBossFleeActive = true;
                _victoryBossFleeTimer = 0f;
                Vector2 away = _bossWorldPos - _playerPos;
                _victoryBossFleeDir = away.sqrMagnitude > 0.01f ? away.normalized : Vector2.right;
                SpawnFloatLabel(_bossWorldPos + Vector2.up * 1.85f, "!", new Color(1f, 0.72f, 0.74f, 1f));
                visibleCount++;
            }

            // 3. Ensure at least 3 visible panicking enemies flee under the red beams for maximum spectacle
            int missing = Mathf.Max(0, 3 - visibleCount);
            if (missing > 0)
            {
                SpawnVictoryPanicFleeEnemies(missing);
            }
        }

        private void SpawnVictoryPanicFleeEnemies(int count)
        {
            float halfH = _cam != null ? _cam.orthographicSize : 8.5f;
            float halfW = halfH * (_cam != null ? _cam.aspect : 1.77f);
            Vector2 center = _cam != null
                ? new Vector2(_cam.transform.position.x, _cam.transform.position.y)
                : _playerPos;

            EnemyKind[] panicKinds = { EnemyKind.Hunter, EnemyKind.Werewolf, EnemyKind.HunterElite, EnemyKind.Exorcist };
            float baseAngle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);

            for (int k = 0; k < count; k++)
            {
                float ang = baseAngle + k * (Mathf.PI * 2f / Mathf.Max(1, count)) + UnityEngine.Random.Range(-0.25f, 0.25f);
                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                Vector2 pos = new Vector2(
                    center.x + dir.x * halfW * 0.56f,
                    center.y + dir.y * halfH * 0.54f);
                pos.x = Mathf.Clamp(pos.x, WorldConfig.BorderPad + 1.4f, WorldConfig.WorldW - WorldConfig.BorderPad - 1.4f);
                pos.y = Mathf.Clamp(pos.y, WorldConfig.BorderPad + 1.4f, WorldConfig.WorldH - WorldConfig.BorderPad - 1.4f);

                if (Vector2.Distance(pos, _playerPos) < 3.2f)
                {
                    pos = _playerPos + dir * 4.2f;
                    pos.x = Mathf.Clamp(pos.x, WorldConfig.BorderPad + 1.4f, WorldConfig.WorldW - WorldConfig.BorderPad - 1.4f);
                    pos.y = Mathf.Clamp(pos.y, WorldConfig.BorderPad + 1.4f, WorldConfig.WorldH - WorldConfig.BorderPad - 1.4f);
                }

                EnemyKind kind = panicKinds[k % panicKinds.Length];
                SpawnEnemyAt(kind, pos, 5f, false, true);
                if (_enemies.Count > 0)
                {
                    StartEnemyVictoryFlee(_enemies[_enemies.Count - 1]);
                }
            }
        }

        private void UpdateVictoryBossFlee(float dt)
        {
            if (!_victoryBossFleeActive || _bossGo == null || _bossSr == null) return;

            _victoryBossFleeTimer += dt;
            float speed = 13.5f;
            _bossWorldPos += _victoryBossFleeDir * speed * dt;
            _bossGo.transform.position = new Vector3(_bossWorldPos.x, _bossWorldPos.y, 0f);
            _bossSr.sortingOrder = Mathf.RoundToInt(-_bossWorldPos.y * 100f);
            _bossSr.flipX = _victoryBossFleeDir.x < -0.1f;

            float alpha = Mathf.Clamp01(1f - Mathf.Max(0f, _victoryBossFleeTimer - 1.4f) / 0.8f);
            _bossSr.color = new Color(1f, 0.72f, 0.76f, alpha);
            if (_bossAuraSr != null)
            {
                Color ac = _bossAuraSr.color;
                _bossAuraSr.color = new Color(ac.r, ac.g, ac.b, alpha * 0.4f);
            }

            if (alpha <= 0.01f || IsEnemyOffScreen(_bossWorldPos, 3.0f))
            {
                _victoryBossFleeActive = false;
                ClearBossEntities();
            }
        }
    }
}
