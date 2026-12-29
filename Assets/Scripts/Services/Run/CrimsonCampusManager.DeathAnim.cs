using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Chronologie de la sequence Game Over (chute dramatique -> fond sombre -> titre ensanglante -> recap)
        private const float DeathRecoilEnd = 0.20f;
        private const float DeathKneesEnd = 0.48f;
        private const float DeathTippingEnd = 0.78f;
        private const float DeathGroundImpactEnd = 1.08f;
        // Vampire 3D : la chute est plus longue, le titre s'abat quand le corps touche le sol
        private const float DeathArtSpeed = 1.25f;
        private const float DeathArtSkipFrom = 0.45f;
        private bool _deathArt;
        private float DeathImpactTime => _deathArt ? VampireAnimArt.Death.Starts[VampireAnimArt.DeathImpact] / DeathArtSpeed : DeathTippingEnd;
        private float DeathTitleStart => DeathImpactTime + 0.24f;
        private const float DeathTitleDuration = 0.50f;
        private float DeathPanelStart => DeathImpactTime + 0.76f;
        private const float DeathPanelDuration = 0.52f;
        private float DeathInputUnlockDelay => DeathImpactTime + 0.87f;

        private float _deathElapsed;
        private Vector2 _deathOriginPos;
        private Vector2 _deathFallDir = Vector2.right;
        private bool _deathFlipX;
        private bool _deathImpactDone;
        private bool _deathTitleSlamDone;

        // Apparence du vampire figee au moment du coup mortel (avant reinitialisation des ameliorations)
        private bool _deathSnapHair, _deathSnapEyes, _deathSnapFangs, _deathSnapCape, _deathSnapRose, _deathSnapWings;
        private bool _deathSnapKingRegalia;
        private VampireAppearance _deathSnapAppearance;

        // Elements visuels world-space : fond sombre immersif, halo cramoisi au sol, mare de sang grandissante
        private GameObject _deathWorldVeilGo;
        private SpriteRenderer _deathWorldVeilSr;
        private GameObject _deathSpotlightGo;
        private SpriteRenderer _deathSpotlightSr;
        private GameObject _deathPoolGo;
        private SpriteRenderer _deathPoolSr;

        private float GetDeathDarkBackdropAlpha()
        {
            if (!_isDead) return 0f;
            float t = Mathf.Clamp01((_deathElapsed - 0.04f) / 1.05f);
            return EaseOutCubic(t) * 0.92f;
        }

        private float GetDeathHudFadeAlpha()
        {
            if (!_isDead) return 1f;
            return 1f - EaseOutCubic(Mathf.Clamp01(_deathElapsed / 0.36f));
        }

        private float GetDeathTitleRevealT()
        {
            if (!_isDead) return 0f;
            return Mathf.Clamp01((_deathElapsed - DeathTitleStart) / DeathTitleDuration);
        }

        private float GetDeathPanelRevealT()
        {
            if (!_isDead) return 0f;
            return Mathf.Clamp01((_deathElapsed - DeathPanelStart) / DeathPanelDuration);
        }

        private float GetDeathCameraZoomFactor()
        {
            if (!_isDead) return 1f;
            float t = EaseOutCubic(Mathf.Clamp01(_deathElapsed / 1.05f));
            return Mathf.Lerp(1f, 0.72f, t);
        }

        private Vector2 GetDeathCameraFocusPos(float halfH)
        {
            // Place le vampire tombe legerement au-dessus du centre pour encadrer GAME OVER (haut) et le bilan (bas)
            return _playerPos + new Vector2(0f, -halfH * 0.14f);
        }

        private void StartDeathFallSequence(Vector2? killerPos)
        {
            CleanupDeathVisuals();
            SetTutorialArrowVisible(false);
            _deathArt = VampireAnimArt.Available;

            // Figer les cosmetiques actuels avant que TriggerDeath ne reinitialise l'etat de run
            bool hasUpg = _state != null && _state.upgrades != null;
            _deathSnapHair = hasUpg && _state.upgrades.Contains("hair");
            _deathSnapEyes = hasUpg && _state.upgrades.Contains("eyes");
            _deathSnapFangs = hasUpg && _state.upgrades.Contains("fangs");
            _deathSnapCape = hasUpg && _state.upgrades.Contains("cape");
            _deathSnapRose = hasUpg && _state.upgrades.Contains("rose");
            _deathSnapWings = hasUpg && _state.upgrades.Contains("wings");
            _deathSnapKingRegalia = _state != null && _state.vampireKingUnlocked;
            _deathSnapAppearance = WardrobeCatalog.BuildAppearance(_state);

            _deathElapsed = 0f;
            _deathOriginPos = _playerPos;
            _deathImpactDone = false;
            _deathTitleSlamDone = false;
            _deathInputGraceTimer = DeathInputUnlockDelay;

            // Direction de chute opposee au tueur (ou selon l'orientation courante)
            Vector2 away = Vector2.right;
            if (killerPos.HasValue)
            {
                Vector2 diff = _playerPos - killerPos.Value;
                if (diff.sqrMagnitude > 0.001f) away = diff.normalized;
            }
            else if (_playerDir == 2)
            {
                away = Vector2.left;
            }
            _deathFallDir = new Vector2(away.x >= 0f ? Mathf.Max(0.55f, away.x) : Mathf.Min(-0.55f, away.x), away.y * 0.35f).normalized;
            // Le vampire 3D fait face a son tueur et part en arriere
            if (_deathArt && !killerPos.HasValue) _deathFallDir.x = -_deathFallDir.x;
            _deathFlipX = _deathArt ? _deathFallDir.x > 0f : _deathFallDir.x < 0f;

            // Fermer les panneaux ouverts, desactiver les super-pouvoirs et masquer les auras joueur
            ResetSuperPowersState();
            _drawerOpen = false;
            _showConfirmModal = false;
            _paused = false;
            if (_auraSr != null) _auraSr.enabled = false;
            if (_bloodShieldSr != null) _bloodShieldSr.enabled = false;
            if (_pulseWaveSr != null) _pulseWaveSr.enabled = false;

            CreateDeathVisualHelpers();
            ApplyDeathPlayerVisuals();
        }

        private void CreateDeathVisualHelpers()
        {
            // 1. Fond sombre abyssal world-space au-dessus du campus & des ennemis, juste sous le vampire
            _deathWorldVeilGo = new GameObject("DeathDarkAbyssVeil");
            _deathWorldVeilSr = _deathWorldVeilGo.AddComponent<SpriteRenderer>();
            _deathWorldVeilSr.sprite = PixelSpriteFactory.GetSolidRectSprite("death_dark_veil", 4, 4, Color.white, 1f);
            _deathWorldVeilSr.sortingOrder = 6000;
            _deathWorldVeilSr.color = new Color(0.035f, 0.004f, 0.014f, 0f);

            // 2. Halo cramoisi nocturne discret sous le corps pour detacher la silhouette sur le fond sombre
            _deathSpotlightGo = new GameObject("DeathCrimsonSpotlight");
            _deathSpotlightGo.transform.position = new Vector3(_playerPos.x, _playerPos.y + 0.15f, 0f);
            _deathSpotlightSr = _deathSpotlightGo.AddComponent<SpriteRenderer>();
            _deathSpotlightSr.sprite = PixelSpriteFactory.GetRingSprite(
                "death_spotlight_disc", 64,
                new Color(0.32f, 0.02f, 0.08f, 0.42f),
                new Color(0.18f, 0.01f, 0.04f, 0.08f),
                0f);
            _deathSpotlightSr.sortingOrder = 6002;
            _deathSpotlightSr.color = new Color(1f, 1f, 1f, 0f);
            _deathSpotlightGo.transform.localScale = new Vector3(1.6f, 0.72f, 1f);

            // 3. Mare de sang arteriel qui s'etend sous le vampire apres sa chute
            _deathPoolGo = new GameObject("DeathFloorBloodPool");
            _deathPoolGo.transform.position = new Vector3(_playerPos.x, _playerPos.y + 0.08f, 0f);
            _deathPoolSr = _deathPoolGo.AddComponent<SpriteRenderer>();
            _deathPoolSr.sprite = PixelSpriteFactory.GetDeathFloorBloodPoolSprite();
            _deathPoolSr.sortingOrder = 6005;
            _deathPoolSr.color = new Color(1f, 1f, 1f, 0f);
            _deathPoolSr.flipX = _deathFlipX;
            _deathPoolGo.transform.localScale = new Vector3(0.25f, 0.25f, 1f);
        }

        private void CleanupDeathVisuals()
        {
            if (_deathWorldVeilGo != null) { Destroy(_deathWorldVeilGo); _deathWorldVeilGo = null; _deathWorldVeilSr = null; }
            if (_deathSpotlightGo != null) { Destroy(_deathSpotlightGo); _deathSpotlightGo = null; _deathSpotlightSr = null; }
            if (_deathPoolGo != null) { Destroy(_deathPoolGo); _deathPoolGo = null; _deathPoolSr = null; }

            _deathElapsed = 0f;
            _deathImpactDone = false;
            _deathTitleSlamDone = false;

            if (_playerSr != null)
            {
                _playerSr.enabled = true;
                _playerSr.flipX = false;
                _playerSr.color = Color.white;
                _playerSr.sortingOrder = Mathf.RoundToInt(-_playerPos.y * 100f);
            }
            if (_playerGo != null)
            {
                _playerGo.transform.rotation = Quaternion.identity;
                _playerGo.transform.localScale = Vector3.one;
                _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
            }
        }

        private void UpdateDeathSequence(float udt)
        {
            float step = Mathf.Min(0.05f, Mathf.Max(0f, udt));
            _deathElapsed += step;

            // Recul leger pendant le debut de la chute puis arret net a l'impact au sol
            float moveEnd = _deathArt ? VampireAnimArt.Death.Starts[VampireAnimArt.DeathStagger] / DeathArtSpeed : DeathTippingEnd;
            if (_deathElapsed < moveEnd)
            {
                float moveT = Mathf.Clamp01(_deathElapsed / moveEnd);
                float speed = Mathf.Lerp(1.35f, 0.12f, EaseOutCubic(moveT));
                float nx = _playerPos.x + _deathFallDir.x * speed * step;
                float ny = _playerPos.y + _deathFallDir.y * speed * step;
                if (!IsPointBlocked(nx, _playerPos.y, 0.45f)) _playerPos.x = nx;
                if (!IsPointBlocked(_playerPos.x, ny, 0.45f)) _playerPos.y = ny;
            }

            // Impact au sol : secousse lourde + flash cramoisi + demarrage de la mare
            if (!_deathImpactDone && _deathElapsed >= DeathImpactTime)
            {
                _deathImpactDone = true;
                TriggerShake(0.24f, 0.28f);
                TriggerHapticDeathGroundImpact();
                _crimsonFlashAlpha = Mathf.Max(_crimsonFlashAlpha, 0.42f);
                _audio?.Play("sacrifice_start");
            }

            // Climax sonore/visuel discret quand "GAME OVER" s'abat sur l'ecran
            if (!_deathTitleSlamDone && _deathElapsed >= DeathTitleStart + 0.08f)
            {
                _deathTitleSlamDone = true;
                TriggerShake(0.18f, 0.16f);
                SpawnGameOverTitleBloodBurst();
            }

            UpdateDeathWorldHelpers();
            ApplyDeathPlayerVisuals();
        }

        private void UpdateDeathWorldHelpers()
        {
            float darkAlpha = GetDeathDarkBackdropAlpha();

            if (_deathWorldVeilGo != null && _deathWorldVeilSr != null)
            {
                Vector3 cPos = _cam != null ? _cam.transform.position : new Vector3(_playerPos.x, _playerPos.y, -10f);
                float h = _cam != null ? _cam.orthographicSize * 2.6f : 24f;
                float w = _cam != null ? h * Mathf.Max(1.3f, _cam.aspect) : 42f;
                _deathWorldVeilGo.transform.position = new Vector3(cPos.x, cPos.y, 0f);
                _deathWorldVeilGo.transform.localScale = new Vector3(w * 0.40f, h * 0.40f, 1f);
                _deathWorldVeilSr.color = new Color(0.032f, 0.004f, 0.012f, darkAlpha);
            }

            if (_deathSpotlightGo != null && _deathSpotlightSr != null)
            {
                float spotPulse = 0.88f + 0.12f * Mathf.Sin(Time.unscaledTime * 2.1f);
                float spotAlpha = EaseOutCubic(Mathf.Clamp01(_deathElapsed / 0.85f)) * 0.85f * spotPulse;
                float spotScale = Mathf.Lerp(1.25f, 2.35f, EaseOutCubic(Mathf.Clamp01(_deathElapsed / 1.55f)));
                _deathSpotlightGo.transform.position = new Vector3(_playerPos.x, _playerPos.y + 0.10f, 0f);
                _deathSpotlightGo.transform.localScale = new Vector3(spotScale, spotScale * 0.46f, 1f);
                _deathSpotlightSr.color = new Color(1f, 1f, 1f, spotAlpha);
            }

            if (_deathPoolGo != null && _deathPoolSr != null)
            {
                float poolT = Mathf.Clamp01((_deathElapsed - DeathKneesEnd) / 1.65f);
                float poolEase = EaseOutCubic(poolT);
                float sx = Mathf.Lerp(0.28f, 1.85f, poolEase);
                float sy = Mathf.Lerp(0.24f, 1.55f, poolEase);
                float poolAlpha = Mathf.Clamp01((_deathElapsed - DeathKneesEnd) / 0.32f) * 0.96f;
                _deathPoolGo.transform.position = new Vector3(_playerPos.x + (_deathFlipX ? -0.10f : 0.10f), _playerPos.y + 0.08f, 0f);
                _deathPoolGo.transform.localScale = new Vector3(sx, sy, 1f);
                _deathPoolSr.enabled = !_deathArt; // deja dessinee dans les images du vampire 3D
                _deathPoolSr.color = new Color(1f, 1f, 1f, poolAlpha);
            }
        }

        // Un appui pendant la chute mene droit a l'impact : la scene ne retarde jamais une nouvelle partie
        private void SkipDeathFall()
        {
            if (!_deathArt || _deathElapsed < DeathArtSkipFrom || _deathElapsed >= DeathImpactTime) return;
            _deathElapsed = DeathImpactTime;
            _deathInputGraceTimer = DeathInputUnlockDelay - DeathImpactTime;
        }

        // Teinte dramatique : flash rouge au coup mortel puis paleur livide / ombree dans la mort
        private Color GetDeathTint()
        {
            if (_deathElapsed < 0.16f)
                return Color.Lerp(Color.white, new Color(1f, 0.38f, 0.46f, 1f), (1f - _deathElapsed / 0.16f) * 0.72f);
            float pallor = Mathf.Clamp01((_deathElapsed - 0.55f) / 1.15f);
            return Color.Lerp(Color.white, new Color(0.86f, 0.76f, 0.80f, 1f), pallor);
        }

        private void ApplyDeathPlayerVisuals()
        {
            if (_playerSr == null || _playerGo == null) return;
            if (_deathArt)
            {
                _playerSr.enabled = true;
                _playerSr.flipX = _deathFlipX;
                _playerSr.sortingOrder = 6010;
                _playerSr.color = GetDeathTint();
                int artFrame = VampireAnimArt.Death.FrameAt(_deathElapsed * DeathArtSpeed);
                _playerSr.sprite = VampireAnimArt.Get(VampireAnimArt.Death, artFrame);
                PrepareVampireScene(VampireAnimArt.Death, artFrame);
                _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
                _playerGo.transform.rotation = Quaternion.identity;
                _playerGo.transform.localScale = Vector3.one;
                return;
            }

            VampireDeathPose pose;
            int frame;
            float tiltDeg = 0f;
            float squashX = 1f;
            float squashY = 1f;
            float liftY = 0f;

            if (_deathElapsed < DeathRecoilEnd)
            {
                float t = Mathf.Clamp01(_deathElapsed / DeathRecoilEnd);
                pose = VampireDeathPose.HitRecoil;
                frame = t < 0.45f ? 0 : 1;
                tiltDeg = (_deathFlipX ? -1f : 1f) * Mathf.Lerp(0f, -10f, t);
                squashX = 1f + Mathf.Sin(t * Mathf.PI) * 0.08f;
                squashY = 1f - Mathf.Sin(t * Mathf.PI) * 0.06f;
                liftY = Mathf.Sin(t * Mathf.PI) * 0.14f;
            }
            else if (_deathElapsed < DeathKneesEnd)
            {
                float t = Mathf.Clamp01((_deathElapsed - DeathRecoilEnd) / (DeathKneesEnd - DeathRecoilEnd));
                pose = VampireDeathPose.DropToKnees;
                frame = t < 0.50f ? 0 : 1;
                tiltDeg = (_deathFlipX ? -1f : 1f) * Mathf.Lerp(-8f, -4f, t);
                squashX = Mathf.Lerp(1.04f, 1.0f, t);
                squashY = Mathf.Lerp(0.95f, 1.0f, t);
            }
            else if (_deathElapsed < DeathTippingEnd)
            {
                float t = Mathf.Clamp01((_deathElapsed - DeathKneesEnd) / (DeathTippingEnd - DeathKneesEnd));
                pose = VampireDeathPose.TippingFall;
                frame = t < 0.52f ? 0 : 1;
                tiltDeg = (_deathFlipX ? -1f : 1f) * Mathf.Lerp(6f, -6f, t);
                liftY = (1f - t * t) * 0.10f;
            }
            else if (_deathElapsed < DeathGroundImpactEnd)
            {
                float t = Mathf.Clamp01((_deathElapsed - DeathTippingEnd) / (DeathGroundImpactEnd - DeathTippingEnd));
                pose = VampireDeathPose.GroundImpact;
                frame = t < 0.45f ? 0 : 1;
                float slam = Mathf.Exp(-t * 7f) * Mathf.Cos(t * 18f);
                squashX = 1f + Mathf.Max(0f, slam) * 0.14f;
                squashY = 1f - Mathf.Max(0f, slam) * 0.14f;
            }
            else
            {
                float after = _deathElapsed - DeathGroundImpactEnd;
                pose = VampireDeathPose.FallenDead;
                frame = after < 0.35f ? 0 : (after < 0.85f ? 1 : 2);
            }

            _playerSr.enabled = true;
            _playerSr.flipX = _deathFlipX;
            _playerSr.sortingOrder = 6010;

            _playerSr.color = GetDeathTint();

            bool hasGoldenGothic = _deathSnapAppearance.OutfitId == "golden_gothic";
            bool showKingCrown = _deathSnapKingRegalia && _deathSnapAppearance.ShowCrown;
            _playerSr.sprite = PixelSpriteFactory.GetVampireDeathSprite(
                pose, frame,
                _deathSnapHair, _deathSnapEyes, _deathSnapFangs,
                _deathSnapCape, _deathSnapRose, _deathSnapWings,
                showKingCrown, _deathSnapKingRegalia, hasGoldenGothic, _deathSnapAppearance);

            _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y + liftY, 0f);
            _playerGo.transform.rotation = Quaternion.Euler(0f, 0f, tiltDeg);
            _playerGo.transform.localScale = new Vector3(squashX, squashY, 1f);
        }

#if UNITY_EDITOR
        public void SetupGameOverDemo()
        {
            _onSplashScreen = false;
            _onLandingScreen = false;
            _paused = false;
            _drawerOpen = false;
            _showVictoryOverlay = false;
            _showConfirmModal = false;
            _showMapSelectorModal = false;
            _showWardrobeModal = false;
            Time.timeScale = 1f;

            _playerPos = WorldConfig.AltarPos + new Vector2(0f, -0.35f);
            _prevPlayerPosForVel = _playerPos;
            _playerVelocity = Vector2.zero;
            _facingAngle = 0f;
            _playerDir = 3;

            if (_state != null)
            {
                _state.tutorialCompleted = true;
                _state.tutorialStep = TutorialTotalSteps;
                _state.eternalNightAchieved = false;
            }

            ClearList(_followers);
            ClearList(_roamingGirls);
            ClearEnemies();
            ClearProjectiles();
            ClearRitualsAndParticles();

            // Place a few charmed students around the altar for authentic gothic backdrop
            Vector2[] offsets =
            {
                new Vector2(-2.2f, 1.7f), new Vector2(-1.1f, 2.0f), new Vector2(0.4f, 1.9f),
                new Vector2(1.9f, 1.6f), new Vector2(-2.5f, 0.2f), new Vector2(2.4f, 0.3f)
            };
            for (int i = 0; i < offsets.Length; i++)
            {
                GirlArchetype type = GameCatalog.GirlTypes[i % GameCatalog.GirlTypes.Length];
                GirlEntity g = CreateGirlEntity(type, _playerPos + offsets[i], true, i * 2);
                _followers.Add(g);
            }

            if (_cam != null)
            {
                _baseCamOrthoSize = 6.2f;
                _cam.orthographicSize = _baseCamOrthoSize;
                _cam.transform.position = new Vector3(_playerPos.x, _playerPos.y - 0.5f, -10f);
            }

            _isDead = true;
            StartDeathFallSequence(_playerPos + new Vector2(2.2f, 0.2f));
        }

        public void AdvanceGameOverDemo(float dt)
        {
            UpdateDeathSequence(dt);
            if (_cam != null)
            {
                float targetOrtho = _baseCamOrthoSize * GetDeathCameraZoomFactor();
                _cam.orthographicSize = Mathf.Lerp(_cam.orthographicSize, targetOrtho, Mathf.Min(1f, dt * 8.5f));
                float halfH = _cam.orthographicSize;
                Vector2 focus = GetDeathCameraFocusPos(halfH);
                Vector3 cur = _cam.transform.position;
                Vector3 next = Vector3.Lerp(cur, new Vector3(focus.x, focus.y, -10f), Mathf.Min(1f, dt * 10f));
                if (_shakeTimer > 0f)
                {
                    _shakeTimer = Mathf.Max(0f, _shakeTimer - dt);
                    Vector2 off = UnityEngine.Random.insideUnitCircle * _shakeIntensity * (_shakeTimer / 0.35f);
                    next.x += off.x;
                    next.y += off.y;
                }
                _cam.transform.position = next;
            }
            LateUpdateCharacterContour(); // la capture suit aussitot
        }

        public void GetGameOverDemoState(out float darkAlpha, out float titleT, out float panelT, out float sinceTitle)
        {
            darkAlpha = GetDeathDarkBackdropAlpha();
            titleT = GetDeathTitleRevealT();
            panelT = GetDeathPanelRevealT();
            sinceTitle = Mathf.Max(0f, _deathElapsed - DeathTitleStart);
        }
#endif
    }
}
