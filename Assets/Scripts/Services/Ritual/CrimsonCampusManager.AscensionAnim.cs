using System;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private enum AscensionAnimPhase
        {
            None,
            Levitate,
            CircleAbsorb,
            CrimsonFadeOut,
            NextRunBloodPool,
            NextRunHandRise,
            NextRunReform,
            NextRunReborn
        }

        private float AscLevitateDuration => _ascArt ? AscArtStart(VampireAnimArt.Ascension, VampireAnimArt.AscensionDissolve) : 1.15f;
        private float AscAbsorbDuration => _ascArt ? AscAbsorbVanishTime + 0.85f : 1.08f;
        private float AscAbsorbVanishTime => _ascArt ? AscArtStart(VampireAnimArt.Ascension, VampireAnimArt.AscensionGone) - AscLevitateDuration : 0.76f;
        private const float AscFadeOutDuration = 0.38f;
        private float AscBloodPoolDuration => _ascArt ? AscArtStart(_ascRebirth.Clip, _ascRebirth.Sign) : 0.45f;
        private float AscHandRiseDuration => _ascArt ? AscArtStart(_ascRebirth.Clip, _ascRebirth.Burst) - AscBloodPoolDuration : 0.46f;
        private float AscReformDuration => _ascArt ? AscArtStart(_ascRebirth.Clip, _ascRebirth.Peak) - AscArtStart(_ascRebirth.Clip, _ascRebirth.Burst) : 0.72f;
        private float AscRebornDuration => _ascArt ? _ascRebirth.Clip.Duration - AscArtStart(_ascRebirth.Clip, _ascRebirth.Peak) : 0.55f;

        private AscensionAnimPhase _ascPhase = AscensionAnimPhase.None;
        private float _ascPhaseTimer;
        private float _ascParticleAccum;
        private bool _ascAbsorbClimaxDone;
        private bool _ascHandBurstDone;
        private bool _ascRebornBurstDone;
        private bool _ascOpenRelicsOnComplete;
        private bool _ascAtAltar;
        private int _ascPendingRoses;
        private bool _ascResetInProgress;
        private float _rebirthGrace;
        private Vector2? _pendingRebirthHunt;

        private bool AreThreatsHeldByRebirth() => _rebirthGrace > 0f || _ascResetInProgress
            || _ascPhase >= AscensionAnimPhase.NextRunBloodPool;

        // Le delai ne s'ecoule que quand le joueur a repris la main, hors menus.
        private void TickRebirthGrace(float dt)
        {
            if (_rebirthGrace <= 0f) return;
            _rebirthGrace = Mathf.Max(0f, _rebirthGrace - dt);
            if (_rebirthGrace == 0f && _pendingRebirthHunt.HasValue)
            {
                Vector2 origin = _pendingRebirthHunt.Value;
                _pendingRebirthHunt = null;
                TriggerVarehimFromTeddyGirl(origin);
            }
        }
        private Vector2 _ascOriginPos;

        // Snapshot of cosmetic look during the sacrifice half (before run resets)
        private bool _ascSnapHair, _ascSnapEyes, _ascSnapFangs, _ascSnapCape, _ascSnapRose, _ascSnapWings;
        private bool _ascSnapKingRegalia;
        private VampireAppearance _ascSnapAppearance;

        // World-space helper visuals (ground shadow, sigil, light pillar, crimson transition veil, animated Eternal Rose)
        private GameObject _ascShadowGo;
        private SpriteRenderer _ascShadowSr;
        private GameObject _ascSigilGo;
        private SpriteRenderer _ascSigilSr;
        private GameObject _ascBeamGo;
        private SpriteRenderer _ascBeamSr;
        private GameObject _ascVeilGo;
        private SpriteRenderer _ascVeilSr;
        private GameObject _ascRoseGo;
        private SpriteRenderer _ascRoseSr;
        private GameObject _ascRoseHaloGo;
        private SpriteRenderer _ascRoseHaloSr;

        private bool IsAscensionAnimActive() => _ascPhase != AscensionAnimPhase.None;

        private float GetAscensionCameraZoomFactor()
        {
            switch (_ascPhase)
            {
                case AscensionAnimPhase.Levitate:
                {
                    float t = EaseOutCubic(Mathf.Clamp01(_ascPhaseTimer / AscLevitateDuration));
                    return Mathf.Lerp(1f, 0.70f, t);
                }
                case AscensionAnimPhase.CircleAbsorb:
                case AscensionAnimPhase.CrimsonFadeOut:
                case AscensionAnimPhase.NextRunBloodPool:
                case AscensionAnimPhase.NextRunHandRise:
                case AscensionAnimPhase.NextRunReform:
                    return 0.70f;
                case AscensionAnimPhase.NextRunReborn:
                {
                    float t = EaseOutCubic(Mathf.Clamp01(_ascPhaseTimer / AscRebornDuration));
                    return Mathf.Lerp(0.70f, 1f, t);
                }
                default:
                    return 1f;
            }
        }

        private void StartSelfSacrificeAscension(bool atAltar, int roseGain, bool openRelicsOnComplete)
        {
            CleanupAscensionVisuals();
            ResetTreeClimbState();

            _drawerOpen = false;
            _showConfirmModal = false;
            _paused = false;
            _pointerTarget = null;
            _playerMoving = false;
            _dashTimer = 0f;
            _dashInvulnTimer = 0f;
            Time.timeScale = 1f;

            _ascAtAltar = atAltar;
            _ascPendingRoses = roseGain;
            _ascOpenRelicsOnComplete = openRelicsOnComplete;
            _ascOriginPos = atAltar ? WorldConfig.AltarPos : _playerPos;
            _playerPos = _ascOriginPos;
            _playerDir = 0;

            SnapshotAscensionLook();

            _ascArt = VampireAnimArt.Available;
            _ascArtSpreadDone = false;
            _ascRebirth = VampireRebirthArt.Find(WardrobeCatalog.ResolveRebirth(_state).Id);
            _ascRebirthBeat = 0;
            _ascVfxAccum = 0f;
            _ascPhase = AscensionAnimPhase.Levitate;
            _ascPhaseTimer = 0f;
            _ascParticleAccum = 0f;
            _ascAbsorbClimaxDone = false;
            _ascHandBurstDone = false;
            _ascRebornBurstDone = false;

            if (_playerSr != null) _playerSr.enabled = true;
            CreateAscensionVisualHelpers();
            _audio?.Play("prestige_ascend");
            ApplyAscensionPlayerVisuals();
        }

        private void CancelAscensionAnim()
        {
            if (_ascResetInProgress) return;
            _ascPhase = AscensionAnimPhase.None;
            _ascPhaseTimer = 0f;
            CleanupAscensionVisuals();
            if (_playerSr != null)
            {
                _playerSr.enabled = true;
                _playerSr.color = Color.white;
            }
            if (_playerGo != null)
            {
                _playerGo.transform.rotation = Quaternion.identity;
                _playerGo.transform.localScale = Vector3.one;
                _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
            }
        }

        private void SnapshotAscensionLook()
        {
            bool hasUpg = _state != null && _state.upgrades != null;
            _ascSnapHair = hasUpg && _state.upgrades.Contains("hair");
            _ascSnapEyes = hasUpg && _state.upgrades.Contains("eyes");
            _ascSnapFangs = hasUpg && _state.upgrades.Contains("fangs");
            _ascSnapCape = hasUpg && _state.upgrades.Contains("cape");
            _ascSnapRose = hasUpg && _state.upgrades.Contains("rose");
            _ascSnapWings = hasUpg && _state.upgrades.Contains("wings");
            _ascSnapKingRegalia = _state != null && _state.vampireKingUnlocked;
            _ascSnapAppearance = WardrobeCatalog.BuildAppearance(_state);
        }

        private void CreateAscensionVisualHelpers()
        {
            // Shrinking ground shadow below the levitating vampire
            _ascShadowGo = new GameObject("AscensionGroundShadow");
            _ascShadowGo.transform.position = new Vector3(_ascOriginPos.x, _ascOriginPos.y - 0.05f, 0f);
            _ascShadowSr = _ascShadowGo.AddComponent<SpriteRenderer>();
            _ascShadowSr.sprite = PixelSpriteFactory.GetRingSprite("asc_ground_shadow", 48, new Color(0.04f, 0.01f, 0.08f, 0.65f), Color.clear, 0f);
            _ascShadowSr.sortingOrder = Mathf.RoundToInt(-_ascOriginPos.y * 100f) - 4;
            _ascShadowGo.transform.localScale = new Vector3(1.1f, 0.34f, 1f);

            // Rotating ritual sigil on the floor
            _ascSigilGo = new GameObject("AscensionSigil");
            _ascSigilGo.transform.position = new Vector3(_ascOriginPos.x, _ascOriginPos.y, 0f);
            _ascSigilSr = _ascSigilGo.AddComponent<SpriteRenderer>();
            _ascSigilSr.sprite = EnvironmentSpriteAtlas.GetAltarSigilSprite(true);
            _ascSigilSr.sortingOrder = -9940;
            _ascSigilGo.transform.localScale = Vector3.one * 0.25f;

            // Vertical ethereal beam wrapping the vampire like the follower sacrifice beam
            _ascBeamGo = new GameObject("AscensionBeamFx");
            _ascBeamGo.transform.position = new Vector3(_ascOriginPos.x, _ascOriginPos.y + 0.1f, 0f);
            _ascBeamSr = _ascBeamGo.AddComponent<SpriteRenderer>();
            _ascBeamSr.sprite = VfxSpriteAtlas.GetLightBeamSprite();
            _ascBeamSr.sortingOrder = 5620;
            _ascBeamSr.color = new Color(1f, 0.72f, 0.80f, 0f);
            _ascBeamGo.transform.localScale = new Vector3(1.2f, 0.5f, 1f);
            _ascBeamSr.enabled = !_ascArt; // les ailes de sang des images le remplacent

            // World-space crimson transition curtain (renders identically in gameplay & GIF capture)
            _ascVeilGo = new GameObject("AscensionBloodVeil");
            _ascVeilSr = _ascVeilGo.AddComponent<SpriteRenderer>();
            _ascVeilSr.sprite = PixelSpriteFactory.GetSolidRectSprite("asc_blood_veil", 4, 4, Color.white, 1f);
            _ascVeilSr.sortingOrder = 20000;
            _ascVeilSr.color = new Color(0.14f, 0.01f, 0.05f, 0f);
            _ascVeilSr.enabled = false;

            // Animated Ruby Crystal Eternal Rose forged at ascension climax & reborn crown
            _ascRoseHaloGo = new GameObject("AscensionEternalRoseHalo");
            _ascRoseHaloSr = _ascRoseHaloGo.AddComponent<SpriteRenderer>();
            _ascRoseHaloSr.sprite = PixelSpriteFactory.GetRingSprite("asc_rose_halo", 48, new Color(0.95f, 0.22f, 0.42f, 0.42f), new Color(0.98f, 0.84f, 0.40f, 0.85f), 2f);
            _ascRoseHaloSr.sortingOrder = 5630;
            _ascRoseHaloSr.enabled = false;

            _ascRoseGo = new GameObject("AscensionEternalRose");
            _ascRoseSr = _ascRoseGo.AddComponent<SpriteRenderer>();
            _ascRoseSr.sprite = PixelSpriteFactory.GetEternalRoseSprite(48f, 8.5f);
            _ascRoseSr.sortingOrder = 5635;
            _ascRoseSr.enabled = false;
        }

        private void CleanupAscensionVisuals()
        {
            if (_ascShadowGo != null) { Destroy(_ascShadowGo); _ascShadowGo = null; _ascShadowSr = null; }
            if (_ascSigilGo != null) { Destroy(_ascSigilGo); _ascSigilGo = null; _ascSigilSr = null; }
            if (_ascBeamGo != null) { Destroy(_ascBeamGo); _ascBeamGo = null; _ascBeamSr = null; }
            if (_ascVeilGo != null) { Destroy(_ascVeilGo); _ascVeilGo = null; _ascVeilSr = null; }
            if (_ascRoseGo != null) { Destroy(_ascRoseGo); _ascRoseGo = null; _ascRoseSr = null; }
            if (_ascRoseHaloGo != null) { Destroy(_ascRoseHaloGo); _ascRoseHaloGo = null; _ascRoseHaloSr = null; }
        }

        private void UpdateAscensionEternalRoseVisual(Vector2 worldPos, float scale, float alpha)
        {
            if (_ascRoseGo == null || _ascRoseSr == null) return;
            if (alpha <= 0.01f || scale <= 0.01f)
            {
                _ascRoseSr.enabled = false;
                if (_ascRoseHaloSr != null) _ascRoseHaloSr.enabled = false;
                return;
            }
            _ascRoseSr.enabled = true;
            _ascRoseSr.sprite = PixelSpriteFactory.GetEternalRoseSprite(48f, 8.5f);
            _ascRoseGo.transform.position = new Vector3(worldPos.x, worldPos.y, 0f);
            _ascRoseGo.transform.localScale = Vector3.one * scale;
            _ascRoseSr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));

            if (_ascRoseHaloGo != null && _ascRoseHaloSr != null)
            {
                _ascRoseHaloSr.enabled = true;
                float haloPulse = 1f + 0.14f * Mathf.Sin(Time.unscaledTime * 10f);
                _ascRoseHaloGo.transform.position = new Vector3(worldPos.x, worldPos.y + 0.08f, 0f);
                _ascRoseHaloGo.transform.localScale = Vector3.one * (scale * 1.15f * haloPulse);
                _ascRoseHaloSr.color = new Color(1f, 0.90f, 0.72f, Mathf.Clamp01(alpha) * 0.72f);
            }
        }

        private void UpdateAscensionVeilTransform(float alpha)
        {
            if (_ascVeilGo == null || _ascVeilSr == null) return;
            if (alpha <= 0.002f)
            {
                _ascVeilSr.enabled = false;
                return;
            }
            _ascVeilSr.enabled = true;
            Vector3 cPos = _cam != null ? _cam.transform.position : new Vector3(_playerPos.x, _playerPos.y, -10f);
            float h = _cam != null ? _cam.orthographicSize * 2.5f : 24f;
            float w = _cam != null ? h * Mathf.Max(1.2f, _cam.aspect) : 40f;
            _ascVeilGo.transform.position = new Vector3(cPos.x, cPos.y, 0f);
            _ascVeilGo.transform.localScale = new Vector3(w * 0.35f, h * 0.35f, 1f);
            _ascVeilSr.color = new Color(0.18f, 0.01f, 0.05f, Mathf.Clamp01(alpha));
        }

        private void UpdateAscensionAnimation(float dt)
        {
            if (!IsAscensionAnimActive()) return;

            _ascPhaseTimer += dt;
            _ascParticleAccum += dt;
            _pointerTarget = null;
            _playerMoving = false;
            _dashInvulnTimer = Mathf.Max(_dashInvulnTimer, 0.25f);

            switch (_ascPhase)
            {
                case AscensionAnimPhase.Levitate:
                    TickAscensionLevitate(dt);
                    break;
                case AscensionAnimPhase.CircleAbsorb:
                    TickAscensionCircleAbsorb(dt);
                    break;
                case AscensionAnimPhase.CrimsonFadeOut:
                    TickAscensionFadeOut();
                    break;
                case AscensionAnimPhase.NextRunBloodPool:
                    TickAscensionBloodPool();
                    break;
                case AscensionAnimPhase.NextRunHandRise:
                    TickAscensionHandRise();
                    break;
                case AscensionAnimPhase.NextRunReform:
                    TickAscensionReform();
                    break;
                case AscensionAnimPhase.NextRunReborn:
                    TickAscensionReborn();
                    break;
            }

            if (IsAscensionAnimActive())
            {
                UpdateAscensionCrowd(dt);
                TickRebirthBeats();
                ResetAscensionArtTransform();
                ApplyAscensionPlayerVisuals();
            }
        }

        private void TickAscensionLevitate(float dt)
        {
            float t = Mathf.Clamp01(_ascPhaseTimer / AscLevitateDuration);
            float liftY = EaseOutCubic(t) * 1.45f + Mathf.Sin(t * Mathf.PI * 3f) * 0.06f * t;

            if (_playerGo != null)
            {
                _playerGo.transform.position = new Vector3(_ascOriginPos.x, _ascOriginPos.y + liftY, 0f);
                float stretch = 1f + Mathf.Sin(t * Mathf.PI) * 0.04f;
                _playerGo.transform.localScale = new Vector3(1f / stretch, stretch, 1f);
                _playerGo.transform.rotation = Quaternion.identity;
            }

            if (_ascShadowGo != null && _ascShadowSr != null)
            {
                float s = Mathf.Lerp(1.1f, 0.48f, EaseOutCubic(t));
                _ascShadowGo.transform.position = new Vector3(_ascOriginPos.x, _ascOriginPos.y - 0.05f, 0f);
                _ascShadowGo.transform.localScale = new Vector3(s, s * 0.30f, 1f);
                _ascShadowSr.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.85f, 0.32f, t));
            }

            if (_ascSigilGo != null && _ascSigilSr != null)
            {
                _ascSigilGo.transform.Rotate(0f, 0f, -dt * (100f + t * 180f));
                float sigScale = Mathf.Lerp(0.24f, 0.95f, EaseOutCubic(t));
                _ascSigilGo.transform.localScale = Vector3.one * sigScale;
                _ascSigilSr.color = new Color(1f, 0.85f, 0.72f, Mathf.Lerp(0.25f, 0.92f, t));
            }

            if (_ascBeamGo != null && _ascBeamSr != null)
            {
                _ascBeamGo.transform.position = new Vector3(_ascOriginPos.x, _ascOriginPos.y + 0.1f, 0f);
                _ascBeamGo.transform.localScale = new Vector3(Mathf.Lerp(0.75f, 1.35f, t), Mathf.Lerp(1.2f, 4.4f, t), 1f);
                _ascBeamSr.color = new Color(1f, 0.78f, 0.85f, Mathf.Sin(t * Mathf.PI * 0.75f) * 0.70f);
            }

            TickAscensionArtSpread();
            TickAscensionArtVfx(dt);
            if (_ascParticleAccum >= (_ascArt ? 0.22f : 0.09f))
            {
                _ascParticleAccum = 0f;
                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                Vector2 start = _ascOriginPos + new Vector2(Mathf.Cos(ang) * 1.25f, Mathf.Sin(ang) * 0.45f);
                Color c = AscSparkColor(UnityEngine.Random.value < 0.45f);
                SpawnParticle(start, new Vector2(-Mathf.Cos(ang) * 0.65f, UnityEngine.Random.Range(1.6f, 2.8f)), 0.60f, c, ParticleKind.BloodOrb, 0.50f);
            }

            if (_ascPhaseTimer >= AscLevitateDuration)
            {
                _ascPhase = AscensionAnimPhase.CircleAbsorb;
                _ascPhaseTimer = 0f;
                _ascParticleAccum = 0f;
                if (!_ascArt) _audio?.Play("sacrifice_start");
            }
        }

        // Spirals the levitating vampire down into the glowing ritual circle (just like sacrificing girls!),
        // shifting from crimson-rose to radiant gold and shrinking until bursting & vanishing into the circle.
        private void TickAscensionCircleAbsorb(float dt)
        {
            float absorbT = Mathf.Clamp01(_ascPhaseTimer / AscAbsorbVanishTime);

            if (_ascSigilGo != null && _ascSigilSr != null)
            {
                _ascSigilGo.transform.Rotate(0f, 0f, -dt * (280f + absorbT * 280f));
                float sigScale = absorbT < 1f
                    ? Mathf.Lerp(0.95f, 1.22f, absorbT)
                    : Mathf.Lerp(1.22f, 1.45f, (_ascPhaseTimer - AscAbsorbVanishTime) / Mathf.Max(0.01f, AscAbsorbDuration - AscAbsorbVanishTime));
                _ascSigilGo.transform.localScale = Vector3.one * sigScale;
                float sigAlpha = absorbT < 1f
                    ? 0.95f
                    : Mathf.Lerp(0.95f, 0.15f, (_ascPhaseTimer - AscAbsorbVanishTime) / Mathf.Max(0.01f, AscAbsorbDuration - AscAbsorbVanishTime));
                _ascSigilSr.color = new Color(1f, 0.90f, 0.62f, sigAlpha);
            }

            if (absorbT < 1f)
            {
                // Graceful tightening spiral pulled straight into the heart of the ritual circle
                float easeIn = absorbT * absorbT;
                float spiralAngle = absorbT * Mathf.PI * 3.4f;
                float spiralRadius = Mathf.Sin(absorbT * Mathf.PI) * 0.65f * (1f - absorbT * 0.6f);
                float liftY = Mathf.Lerp(1.45f, 0.05f, easeIn) + Mathf.Sin(absorbT * Mathf.PI) * 0.25f;

                Vector2 pos = _ascOriginPos + new Vector2(
                    Mathf.Cos(spiralAngle) * spiralRadius,
                    Mathf.Sin(spiralAngle) * spiralRadius * 0.45f + liftY);

                float scale = Mathf.Lerp(1f, 0.12f, easeIn);
                if (_playerGo != null)
                {
                    _playerGo.transform.position = new Vector3(pos.x, pos.y, 0f);
                    _playerGo.transform.localScale = new Vector3(scale * (1f - absorbT * 0.25f), scale * (1f + absorbT * 0.45f), 1f);
                }

                if (_ascShadowGo != null && _ascShadowSr != null)
                {
                    float s = Mathf.Lerp(0.48f, 0.12f, easeIn);
                    _ascShadowGo.transform.position = new Vector3(_ascOriginPos.x, _ascOriginPos.y - 0.05f, 0f);
                    _ascShadowGo.transform.localScale = new Vector3(s, s * 0.30f, 1f);
                    _ascShadowSr.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.32f, 0f, absorbT));
                }

                if (_ascBeamGo != null && _ascBeamSr != null)
                {
                    _ascBeamGo.transform.position = new Vector3(pos.x, _ascOriginPos.y, 0f);
                    float beamW = Mathf.Lerp(1.35f, 0.30f, absorbT);
                    float beamH = Mathf.Lerp(4.4f, 6.0f, Mathf.Sin(absorbT * Mathf.PI * 0.7f));
                    _ascBeamGo.transform.localScale = new Vector3(beamW, beamH, 1f);
                    _ascBeamSr.color = Color.Lerp(new Color(1f, 0.50f, 0.62f, 0.85f), new Color(1f, 0.94f, 0.45f, 0.95f), absorbT);
                }

                if (_ascParticleAccum >= 0.065f)
                {
                    _ascParticleAccum = 0f;
                    float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                    Vector2 orbPos = _ascOriginPos + new Vector2(Mathf.Cos(ang) * 1.4f, Mathf.Sin(ang) * 0.8f);
                    Vector2 toCenter = (_ascOriginPos + Vector2.up * 0.25f - orbPos).normalized * 2.8f;
                    Color c = _ascArt ? AscSparkColor(UnityEngine.Random.value < 0.5f) : (UnityEngine.Random.value < 0.5f ? GameCatalog.Hex("#fde047") : GameCatalog.Hex("#fb7185"));
                    SpawnParticle(orbPos, toCenter, 0.42f, c, ParticleKind.BloodOrb, 0.48f);
                }
            }
            else
            {
                // Absorbed completely into the circle! Climax burst + clean empty glowing circle!
                if (!_ascAbsorbClimaxDone)
                {
                    _ascAbsorbClimaxDone = true;
                    if (_playerSr != null) _playerSr.enabled = _ascArt; // vampire 3D : ses chauves-souris s'envolent encore
                    if (_ascShadowSr != null) _ascShadowSr.enabled = false;

                    TriggerShake(0.34f, 0.38f);
                    TriggerHapticSacrifice(6);
                    _crimsonFlashAlpha = 0.50f;
                    _audio?.Play("sacrifice_boom");
                    _fx?.SpawnSacrificeClimax(_ascOriginPos, 8, _ascAtAltar, _ascArt); // vampire 3D : une seule onde rouge au sol
                    if (_ascArt) _fx?.SpawnBloodAscensionDissolve(_ascOriginPos + Vector2.up * AscArtLift);
                    else _fx?.SpawnAscensionClimax(_ascOriginPos);
                    if (!_ascArt) SpawnParticle(_ascOriginPos + Vector2.up * 0.25f, Vector2.zero, 0.65f, GameCatalog.Hex("#fde047"), ParticleKind.PerfectDodgeRing, 1.70f);
                    for (int i = 0; i < 12; i++)
                    {
                        float ang = (i / 12f) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.15f, 0.15f);
                        float spd = UnityEngine.Random.Range(2.0f, 4.4f);
                        Color col = AscSparkColor(i % 2 != 0);
                        SpawnParticle(_ascOriginPos + Vector2.up * (0.2f + AscArtLift), new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd * 0.65f + 0.8f), 0.58f, col, ParticleKind.BloodOrb, 0.55f);
                    }
                    if (_ascPendingRoses > 0)
                    {
                        SpawnFloatLabel(
                            _ascOriginPos + new Vector2(0f, 1.75f + AscArtLift * 0.8f),
                            CrimsonLoc.Pick6($"+{_ascPendingRoses} ROSES ETERNELLES !", $"+{_ascPendingRoses} ETERNAL ROSES!", $"+{_ascPendingRoses} ROSAS ETERNAS!", $"+{_ascPendingRoses} EWIGE ROSEN!", $"+{_ascPendingRoses} ROSE ETERNE!", $"+{_ascPendingRoses} ROSAS ETERNAS!"),
                            GameCatalog.Hex("#f2cc72"));
                    }
                }

                float afterT = Mathf.Clamp01((_ascPhaseTimer - AscAbsorbVanishTime) / Mathf.Max(0.01f, AscAbsorbDuration - AscAbsorbVanishTime));
                if (_ascBeamGo != null && _ascBeamSr != null)
                {
                    _ascBeamGo.transform.position = new Vector3(_ascOriginPos.x, _ascOriginPos.y, 0f);
                    _ascBeamGo.transform.localScale = new Vector3(Mathf.Lerp(0.45f, 0.08f, afterT), Mathf.Lerp(5.5f, 0.3f, afterT), 1f);
                    _ascBeamSr.color = new Color(1f, 0.92f, 0.55f, (1f - afterT) * 0.85f);
                }

                // Forge and elevate the animated Ruby Crystal Eternal Rose out of the glowing circle
                float roseEase = EaseOutCubic(afterT);
                float roseScale = Mathf.Lerp(0.32f, 1.18f, roseEase) + Mathf.Sin(afterT * Mathf.PI) * 0.14f;
                Vector2 rosePos = _ascOriginPos + new Vector2(0f, Mathf.Lerp(0.35f + AscArtLift, 1.25f + AscArtLift * 0.35f, roseEase));
                UpdateAscensionEternalRoseVisual(rosePos, roseScale, 1f);
            }

            if (_ascPhaseTimer >= AscAbsorbDuration)
            {
                if (_ascBeamSr != null) _ascBeamSr.enabled = false;
                _ascPhase = AscensionAnimPhase.CrimsonFadeOut;
                _ascPhaseTimer = 0f;
            }
        }

        private void TickAscensionFadeOut()
        {
            float t = Mathf.Clamp01(_ascPhaseTimer / AscFadeOutDuration);
            UpdateAscensionVeilTransform(EaseOutCubic(t));
            UpdateAscensionEternalRoseVisual(_ascOriginPos + new Vector2(0f, 1.25f + AscArtLift * 0.35f + t * 0.35f), 1.18f * (1f + t * 0.12f), 1f - t);

            if (_ascPhaseTimer >= AscFadeOutDuration)
            {
                // Execute the actual run reset into the NEXT RUN while keeping this cutscene alive!
                _ascResetInProgress = true;
                if (_ascSigilGo != null) { Destroy(_ascSigilGo); _ascSigilGo = null; _ascSigilSr = null; }
                if (_ascShadowGo != null) { Destroy(_ascShadowGo); _ascShadowGo = null; _ascShadowSr = null; }
                if (_ascBeamGo != null) { Destroy(_ascBeamGo); _ascBeamGo = null; _ascBeamSr = null; }
                UpdateAscensionEternalRoseVisual(_ascOriginPos, 0f, 0f);

                ResetRunKeepMeta();
                _ascResetInProgress = false;

                _ascOriginPos = _playerPos;
                _playerDir = 0;
                if (_playerSr != null) _playerSr.enabled = true;
                if (_playerGo != null)
                {
                    _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
                    _playerGo.transform.localScale = Vector3.one;
                    _playerGo.transform.rotation = Quaternion.identity;
                }
                if (_cam != null)
                {
                    _cam.transform.position = new Vector3(_playerPos.x, _playerPos.y, -10f);
                }

                UpdateAscensionVeilTransform(1f);

                _ascPhase = AscensionAnimPhase.NextRunBloodPool;
                _ascPhaseTimer = 0f;
                _ascParticleAccum = 0f;
            }
        }

        private void TickAscensionBloodPool()
        {
            float t = Mathf.Clamp01(_ascPhaseTimer / AscBloodPoolDuration);
            // Smoothly fade the crimson curtain out to reveal the boiling blood pool of the next run
            UpdateAscensionVeilTransform(1f - EaseOutCubic(Mathf.Clamp01(t * 1.35f)));

            if (_playerGo != null)
            {
                _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
                float pulse = 1f + Mathf.Sin(t * Mathf.PI * 3f) * 0.05f;
                _playerGo.transform.localScale = new Vector3(pulse, 1f, 1f);
            }

            if (_ascParticleAccum >= 0.11f)
            {
                _ascParticleAccum = 0f;
                Vector2 p = _playerPos + new Vector2(UnityEngine.Random.Range(-0.55f, 0.55f), 0.10f);
                SpawnParticle(p, new Vector2(UnityEngine.Random.Range(-0.5f, 0.5f), UnityEngine.Random.Range(1.2f, 2.2f)), 0.45f, GameCatalog.Hex("#e11d48"), ParticleKind.BloodOrb, 0.50f);
            }

            if (_ascPhaseTimer >= AscBloodPoolDuration)
            {
                UpdateAscensionVeilTransform(0f);
                _ascPhase = AscensionAnimPhase.NextRunHandRise;
                _ascPhaseTimer = 0f;
                _ascParticleAccum = 0f;
            }
        }

        private void TickAscensionHandRise()
        {
            float t = Mathf.Clamp01(_ascPhaseTimer / AscHandRiseDuration);
            if (_playerGo != null)
            {
                _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
                float pop = t < 0.25f ? Mathf.Lerp(0.92f, 1.08f, t / 0.25f) : Mathf.Lerp(1.08f, 1f, (t - 0.25f) / 0.75f);
                _playerGo.transform.localScale = new Vector3(1f, pop, 1f);
            }

            if (!_ascHandBurstDone && !_ascArt) // vampire 3D : TickRebirthBeats
            {
                _ascHandBurstDone = true;
                TriggerShake(0.14f, 0.14f);
                _audio?.Play("sacrifice_start");
                SpawnParticle(_playerPos + Vector2.up * 0.12f, Vector2.zero, 0.55f, GameCatalog.Hex("#e11d48"), ParticleKind.PerfectDodgeRing, 1.10f);
                for (int i = 0; i < 8; i++)
                {
                    float ang = UnityEngine.Random.Range(0.25f, Mathf.PI - 0.25f);
                    float spd = UnityEngine.Random.Range(1.8f, 3.6f);
                    SpawnParticle(_playerPos + Vector2.up * 0.25f, new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd + 0.8f), 0.50f, GameCatalog.Hex("#fb7185"), ParticleKind.BloodOrb, 0.55f);
                }
            }

            if (_ascPhaseTimer >= AscHandRiseDuration)
            {
                _ascPhase = AscensionAnimPhase.NextRunReform;
                _ascPhaseTimer = 0f;
                _ascParticleAccum = 0f;
            }
        }

        private void TickAscensionReform()
        {
            float t = Mathf.Clamp01(_ascPhaseTimer / AscReformDuration);
            if (_playerGo != null)
            {
                _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
                float riseStretch = 1f + Mathf.Sin(t * Mathf.PI) * 0.08f;
                _playerGo.transform.localScale = new Vector3(1f / riseStretch, riseStretch, 1f);
            }

            if (_ascParticleAccum >= 0.10f)
            {
                _ascParticleAccum = 0f;
                float side = UnityEngine.Random.value < 0.5f ? -1f : 1f;
                Vector2 pos = _playerPos + new Vector2(side * UnityEngine.Random.Range(0.75f, 1.15f), UnityEngine.Random.Range(0.10f, 0.65f));
                SpawnParticle(pos, new Vector2(-side * 0.45f, UnityEngine.Random.Range(1.2f, 2.4f)), 0.46f, GameCatalog.Hex("#e11d48"), ParticleKind.BloodOrb, 0.42f);
            }

            if (_ascPhaseTimer >= AscReformDuration)
            {
                _ascPhase = AscensionAnimPhase.NextRunReborn;
                _ascPhaseTimer = 0f;
                _ascParticleAccum = 0f;
            }
        }

        private void TickAscensionReborn()
        {
            float t = Mathf.Clamp01(_ascPhaseTimer / AscRebornDuration);
            if (_playerGo != null)
            {
                _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
                float bounce = 1f + Mathf.Sin(t * Mathf.PI) * 0.06f;
                _playerGo.transform.localScale = new Vector3(1f, bounce, 1f);
            }

            if (!_ascRebornBurstDone)
            {
                _ascRebornBurstDone = true;
                if (!_ascArt) // vampire 3D : TickRebirthBeats (les eclats dores cacheraient son visage)
                {
                    _crimsonFlashAlpha = 0.34f;
                    TriggerShake(0.20f, 0.22f);
                    _fx?.SpawnUpgradeBurst(_playerPos + Vector2.up * 0.45f);
                    SpawnParticle(_playerPos + Vector2.up * 0.35f, Vector2.zero, 0.65f, GameCatalog.Hex("#fde047"), ParticleKind.PerfectDodgeRing, 1.45f);
                }
                SpawnFloatLabel(
                    _playerPos + Vector2.up * (1.95f + (_ascArt ? _ascRebirth.RoseLift + 0.40f : 0f)),
                    CrimsonLoc.Pick("RENAISSANCE DE SANG !", "REBORN FROM BLOOD!", "RENACIDO DE LA SANGRE!"),
                    GameCatalog.Hex("#fb7185"));
            }

            // Radiant animated Ruby Crystal Eternal Rose crowning the reborn vampire
            float roseIn = EaseOutCubic(Mathf.Clamp01(t * 2.4f));
            float roseOut = 1f - Mathf.Clamp01((t - 0.68f) / 0.32f);
            float roseBob = Mathf.Sin(t * Mathf.PI * 2f) * 0.08f;
            UpdateAscensionEternalRoseVisual(
                _playerPos + new Vector2(0f, 1.48f + roseIn * 0.28f + roseBob + (_ascArt ? _ascRebirth.RoseLift : 0f)),
                Mathf.Lerp(0.35f, 0.92f, roseIn),
                roseIn * roseOut);

            if (_ascPhaseTimer >= AscRebornDuration)
            {
                FinishAscensionAnimation();
            }
        }

        private void FinishAscensionAnimation()
        {
            _rebirthGrace = 2.5f;
            bool openRelics = _ascOpenRelicsOnComplete;
            int roses = _ascPendingRoses;
            _ascPhase = AscensionAnimPhase.None;
            _ascPhaseTimer = 0f;
            _dashInvulnTimer = Mathf.Max(_dashInvulnTimer, 0.85f);

            CleanupAscensionVisuals();
            if (_playerSr != null)
            {
                _playerSr.enabled = true;
                _playerSr.color = Color.white;
            }
            if (_playerGo != null)
            {
                _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
                _playerGo.transform.localScale = Vector3.one;
                _playerGo.transform.rotation = Quaternion.identity;
            }
            RefreshPlayerSprite();

            if (openRelics)
            {
                OpenGrimoireTab(GrimoireTabEternal, 0);
                ShowToast(CrimsonLoc.Pick6(
                    $"Ascension reussie ! +{roses} Rose(s) Eternelle(s) (Total : {_state.roses})",
                    $"Ascension complete! +{roses} Eternal Rose(s) (Total: {_state.roses})",
                    $"Ascension exitosa! +{roses} Rosa(s) Eterna(s) (Total: {_state.roses})",
                    $"Aufstieg vollbracht! +{roses} Ewige Rose(n) (Gesamt: {_state.roses})",
                    $"Ascensione riuscita! +{roses} Rosa(e) Eterna(e) (Totale: {_state.roses})",
                    $"Ascensao concluida! +{roses} Rosa(s) Eterna(s) (Total: {_state.roses})"));
            }
        }

        private void ApplyAscensionPlayerVisuals()
        {
            if (_playerSr == null) return;
            if (_ascArt)
            {
                ApplyAscensionArt();
                return;
            }

            bool useSnap = _ascPhase == AscensionAnimPhase.Levitate
                || _ascPhase == AscensionAnimPhase.CircleAbsorb
                || _ascPhase == AscensionAnimPhase.CrimsonFadeOut;

            bool hasHair = useSnap ? _ascSnapHair : (_state != null && _state.upgrades.Contains("hair"));
            bool hasEyes = useSnap ? _ascSnapEyes : (_state != null && _state.upgrades.Contains("eyes"));
            bool hasFangs = useSnap ? _ascSnapFangs : (_state != null && _state.upgrades.Contains("fangs"));
            bool hasCape = useSnap ? _ascSnapCape : (_state != null && _state.upgrades.Contains("cape"));
            bool hasRose = useSnap ? _ascSnapRose : (_state != null && _state.upgrades.Contains("rose"));
            bool hasWings = useSnap ? _ascSnapWings : (_state != null && _state.upgrades.Contains("wings"));

            VampireAscensionPose pose = VampireAscensionPose.Levitate;
            int frame = 0;
            Color tint = Color.white;

            switch (_ascPhase)
            {
                case AscensionAnimPhase.Levitate:
                    pose = VampireAscensionPose.Levitate;
                    frame = Mathf.FloorToInt(_ascPhaseTimer * 6.5f) % 3;
                    break;
                case AscensionAnimPhase.CircleAbsorb:
                {
                    if (_ascAbsorbClimaxDone)
                    {
                        _playerSr.enabled = false;
                        return;
                    }
                    pose = VampireAscensionPose.Levitate;
                    frame = Mathf.FloorToInt(_ascPhaseTimer * 10f) % 3;
                    float t = Mathf.Clamp01(_ascPhaseTimer / AscAbsorbVanishTime);
                    // Matches follower sacrifice glow: rose -> radiant gold as absorbed into the circle!
                    tint = Color.Lerp(Color.white, Color.Lerp(GameCatalog.Hex("#fb7185"), GameCatalog.Hex("#fde047"), t), Mathf.Clamp01(t * 1.25f));
                    tint.a = Mathf.Lerp(1f, 0.35f, t * t);
                    break;
                }
                case AscensionAnimPhase.CrimsonFadeOut:
                    _playerSr.enabled = false;
                    return;
                case AscensionAnimPhase.NextRunBloodPool:
                    pose = VampireAscensionPose.BloodPool;
                    frame = Mathf.FloorToInt(_ascPhaseTimer * 6f) % 2;
                    break;
                case AscensionAnimPhase.NextRunHandRise:
                    pose = VampireAscensionPose.BloodRiseHand;
                    frame = _ascPhaseTimer < 0.20f ? 0 : 1;
                    break;
                case AscensionAnimPhase.NextRunReform:
                    pose = VampireAscensionPose.BloodReform;
                    frame = _ascPhaseTimer < 0.24f ? 0 : (_ascPhaseTimer < 0.50f ? 1 : 2);
                    break;
                case AscensionAnimPhase.NextRunReborn:
                    pose = VampireAscensionPose.RebornStand;
                    frame = _ascPhaseTimer < 0.28f ? 0 : 1;
                    break;
            }

            bool hasKingRegalia = useSnap ? _ascSnapKingRegalia : (_state != null && _state.vampireKingUnlocked);
            VampireAppearance appearance = useSnap ? _ascSnapAppearance : WardrobeCatalog.BuildAppearance(_state);
            bool hasGoldenGothic = appearance.OutfitId == "golden_gothic";
            bool showKingCrown = hasKingRegalia && appearance.ShowCrown;

            _playerSr.enabled = true;
            _playerSr.flipX = false;
            _playerSr.color = tint;
            _playerSr.sortingOrder = 5610;
            _playerSr.sprite = PixelSpriteFactory.GetVampireAscensionSprite(
                pose, frame, hasHair, hasEyes, hasFangs, hasCape, hasRose, hasWings,
                showKingCrown, hasKingRegalia, hasGoldenGothic, appearance);
        }
    }
}
