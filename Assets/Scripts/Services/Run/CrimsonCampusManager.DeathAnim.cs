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
        private const float DeathTitleStart = 1.02f;
        private const float DeathTitleDuration = 0.50f;
        private const float DeathPanelStart = 1.54f;
        private const float DeathPanelDuration = 0.52f;
        private const float DeathInputUnlockDelay = 1.48f;

        private float _deathElapsed;
        private Vector2 _deathOriginPos;
        private Vector2 _deathFallDir = Vector2.right;
        private bool _deathFlipX;
        private bool _deathImpactDone;
        private bool _deathTitleSlamDone;
        private float _deathMistAccum;

        // Apparence du vampire figee au moment du coup mortel (avant reinitialisation des ameliorations)
        private bool _deathSnapHair, _deathSnapEyes, _deathSnapFangs, _deathSnapCape, _deathSnapRose, _deathSnapWings;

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

            // Figer les cosmetiques actuels avant que TriggerDeath ne reinitialise l'etat de run
            bool hasUpg = _state != null && _state.upgrades != null;
            _deathSnapHair = hasUpg && _state.upgrades.Contains("hair");
            _deathSnapEyes = hasUpg && _state.upgrades.Contains("eyes");
            _deathSnapFangs = hasUpg && _state.upgrades.Contains("fangs");
            _deathSnapCape = hasUpg && _state.upgrades.Contains("cape");
            _deathSnapRose = hasUpg && _state.upgrades.Contains("rose");
            _deathSnapWings = hasUpg && _state.upgrades.Contains("wings");

            _deathElapsed = 0f;
            _deathOriginPos = _playerPos;
            _deathImpactDone = false;
            _deathTitleSlamDone = false;
            _deathMistAccum = 0f;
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
            _deathFlipX = _deathFallDir.x < 0f;

            // Fermer les panneaux ouverts, desactiver les super-pouvoirs et masquer les auras joueur
            ResetSuperPowersState();
            _drawerOpen = false;
            _showConfirmModal = false;
            _paused = false;
            if (_auraSr != null) _auraSr.enabled = false;
            if (_bloodShieldSr != null) _bloodShieldSr.enabled = false;
            if (_pulseWaveSr != null) _pulseWaveSr.enabled = false;

            CreateDeathVisualHelpers();
            SpawnDeathBloodBurst(_playerPos + Vector2.up * 0.65f, 16, 1.8f, 4.6f);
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
            if (_deathElapsed < DeathTippingEnd)
            {
                float moveT = Mathf.Clamp01(_deathElapsed / DeathTippingEnd);
                float speed = Mathf.Lerp(1.35f, 0.12f, EaseOutCubic(moveT));
                float nx = _playerPos.x + _deathFallDir.x * speed * step;
                float ny = _playerPos.y + _deathFallDir.y * speed * step;
                if (!IsPointBlocked(nx, _playerPos.y, 0.45f)) _playerPos.x = nx;
                if (!IsPointBlocked(_playerPos.x, ny, 0.45f)) _playerPos.y = ny;
            }

            // Impact au sol : secousse lourde + eclaboussure sanglante + demarrage de la mare
            if (!_deathImpactDone && _deathElapsed >= DeathTippingEnd)
            {
                _deathImpactDone = true;
                TriggerShake(0.24f, 0.28f);
                _crimsonFlashAlpha = Mathf.Max(_crimsonFlashAlpha, 0.42f);
                SpawnDeathBloodBurst(_playerPos + Vector2.up * 0.22f, 20, 1.4f, 4.2f);
                _audio?.Play("sacrifice_start");
            }

            // Climax sonore/visuel discret quand "GAME OVER" s'abat sur l'ecran
            if (!_deathTitleSlamDone && _deathElapsed >= DeathTitleStart + 0.08f)
            {
                _deathTitleSlamDone = true;
                TriggerShake(0.18f, 0.16f);
                SpawnGameOverTitleBloodBurst();
            }

            // Gouttes / brumes sanglantes lentes s'elevant du corps sur le fond sombre
            _deathMistAccum += step;
            if (_deathElapsed >= DeathRecoilEnd && _deathMistAccum >= (_deathImpactDone ? 0.24f : 0.08f))
            {
                _deathMistAccum = 0f;
                Vector2 offset = new Vector2(UnityEngine.Random.Range(-0.75f, 0.75f), _deathImpactDone ? 0.14f : UnityEngine.Random.Range(0.25f, 0.70f));
                Vector2 vel = _deathImpactDone
                    ? new Vector2(UnityEngine.Random.Range(-0.25f, 0.25f), UnityEngine.Random.Range(0.35f, 0.85f))
                    : new Vector2(_deathFallDir.x * UnityEngine.Random.Range(0.5f, 1.6f), UnityEngine.Random.Range(-0.4f, 0.8f));
                Color col = UnityEngine.Random.value < 0.55f ? GameCatalog.Hex("#be123c") : GameCatalog.Hex("#e11d48");
                SpawnDeathBloodParticle(_playerPos + offset, vel, UnityEngine.Random.Range(0.55f, 0.95f), col, UnityEngine.Random.Range(0.32f, 0.58f));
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
                _deathPoolSr.color = new Color(1f, 1f, 1f, poolAlpha);
            }
        }

        private void ApplyDeathPlayerVisuals()
        {
            if (_playerSr == null || _playerGo == null) return;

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

            // Teinte dramatique : flash rouge au coup mortel puis paleur livide / ombree dans la mort
            Color tint;
            if (_deathElapsed < 0.16f)
            {
                float flash = 1f - (_deathElapsed / 0.16f);
                tint = Color.Lerp(Color.white, new Color(1f, 0.38f, 0.46f, 1f), flash * 0.72f);
            }
            else
            {
                float pallor = Mathf.Clamp01((_deathElapsed - 0.55f) / 1.15f);
                tint = Color.Lerp(Color.white, new Color(0.86f, 0.76f, 0.80f, 1f), pallor);
            }
            _playerSr.color = tint;

            _playerSr.sprite = PixelSpriteFactory.GetVampireDeathSprite(
                pose, frame,
                _deathSnapHair, _deathSnapEyes, _deathSnapFangs,
                _deathSnapCape, _deathSnapRose, _deathSnapWings);

            _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y + liftY, 0f);
            _playerGo.transform.rotation = Quaternion.Euler(0f, 0f, tiltDeg);
            _playerGo.transform.localScale = new Vector3(squashX, squashY, 1f);
        }

        private void SpawnDeathBloodBurst(Vector2 pos, int count, float speedMin, float speedMax)
        {
            for (int i = 0; i < count; i++)
            {
                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float spd = UnityEngine.Random.Range(speedMin, speedMax);
                Vector2 vel = new Vector2(
                    Mathf.Cos(ang) * spd + _deathFallDir.x * 0.7f,
                    Mathf.Sin(ang) * spd * 0.65f + UnityEngine.Random.Range(0.2f, 1.4f));
                Color col = (i % 3 == 0)
                    ? GameCatalog.Hex("#fb7185")
                    : (i % 2 == 0 ? GameCatalog.Hex("#e11d48") : GameCatalog.Hex("#881337"));
                SpawnDeathBloodParticle(pos, vel, UnityEngine.Random.Range(0.45f, 0.92f), col, UnityEngine.Random.Range(0.40f, 0.78f));
            }
        }

        private void SpawnDeathBloodParticle(Vector2 pos, Vector2 vel, float life, Color color, float scale)
        {
            SpawnParticle(pos, vel, life, color, ParticleKind.BloodOrb, scale);
            if (_particles.Count > 0)
            {
                ParticleFx last = _particles[_particles.Count - 1];
                if (last.Sr != null)
                    last.Sr.sortingOrder = 6015;
            }
        }
    }
}
