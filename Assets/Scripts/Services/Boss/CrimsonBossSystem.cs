using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // SYSTEME DES 5 BOSS GARDIENS DES SCEAUX LUNAIRES
        // =====================================================================
        private enum BossPendingAction
        {
            None,
            ValenFan,
            ValenCrossVolley,
            Lunge,
            SeraphinaTeleport,
            SolariusPillars,
            DawnLances
        }

        private enum BossHazardKind
        {
            SolarPillar,
            ShockwaveRing
        }

        private class BossProjectile
        {
            public GameObject Go;
            public SpriteRenderer Sr;
            public Vector2 Pos;
            public Vector2 Vel;
            public float LifeLeft;
            public float HitRadius;
            public bool Spin;
        }

        private class BossHazard
        {
            public BossHazardKind Kind;
            public GameObject Go;
            public SpriteRenderer Sr;
            public Vector2 Pos;
            public float Elapsed;
            public float WarningDuration;
            public float ActiveDuration;
            public float MaxRadius;
            public bool BurstTriggered;
            public bool HitPlayer;
        }

        private class BossArenaRune
        {
            public GameObject Go;
            public SpriteRenderer Sr;
            public Vector2 Pos;
            public float AnimTimer;
            public float SpawnAge;
        }

        private bool _bossActive;
        private Vector2 _bossWorldPos;
        private bool IsBossActive => _bossActive;

        private int _bossSealIndex = -1;
        private BossDef _bossDef;
        private int _bossHp;
        private int _bossMaxHp;
        private bool _bossPhase2;

        private GameObject _bossGo;
        private SpriteRenderer _bossSr;
        private SpriteRenderer _bossAuraSr;
        private SpriteRenderer _bossTelegraphSr;
        private SpriteRenderer _bossIceSr;
        private readonly Dictionary<BossProjectile, Color> _frozenBossProjColors = new Dictionary<BossProjectile, Color>();

        private float _bossAnimTimer;
        private float _bossAttackPoseTimer;
        private float _bossStunTimer;
        private float _bossHitFlashTimer;
        private float _bossPatternTimer;
        private int _bossPatternCycle;
        private float _bossTelegraphTimer;
        private BossPendingAction _bossPendingAction;
        private float _bossLungeTimer;
        private Vector2 _bossLungeDir;
        private int _bossLungeChainLeft;
        private float _bossSpiralAngle;
        private int _bossSpiralShotsLeft;
        private float _bossSpiralTickTimer;
        private float _bossAfterimageTimer;
        private bool _bossDodgedThisDash;
        private float _bossLastDashTimer;
        private float _bossCharmPulseChipCd;
        private float _bossRuneRespawnTimer;
        private float _bossPhaseBannerTimer;
        private GUIStyle _bossHintStyle;

        private readonly List<BossProjectile> _bossProjectiles = new List<BossProjectile>();
        private readonly List<BossHazard> _bossHazards = new List<BossHazard>();
        private readonly List<BossArenaRune> _bossRunes = new List<BossArenaRune>();

        private void InitBossSystem()
        {
            ClearBossEntities();
            _bossSealIndex = -1;
            _bossDef = null;
            _bossHp = 0;
            _bossMaxHp = 0;
            _bossPhase2 = false;
            _bossWorldPos = WorldConfig.AltarPos;
            _bossAnimTimer = 0f;
            _bossAttackPoseTimer = 0f;
            _bossStunTimer = 0f;
            _bossHitFlashTimer = 0f;
            _bossPatternTimer = 0f;
            _bossPatternCycle = 0;
            _bossTelegraphTimer = 0f;
            _bossPendingAction = BossPendingAction.None;
            _bossLungeTimer = 0f;
            _bossLungeChainLeft = 0;
            _bossSpiralAngle = 0f;
            _bossSpiralShotsLeft = 0;
            _bossSpiralTickTimer = 0f;
            _bossAfterimageTimer = 0f;
            _bossDodgedThisDash = false;
            _bossLastDashTimer = 0f;
            _bossCharmPulseChipCd = 0f;
            _bossRuneRespawnTimer = 0f;
            _bossPhaseBannerTimer = 0f;
        }

        private void ClearBossEntities()
        {
            if (_bossGo != null) Destroy(_bossGo);
            _bossGo = null;
            _bossSr = null;
            _bossAuraSr = null;
            _bossTelegraphSr = null;
            _bossIceSr = null;
            _frozenBossProjColors.Clear();

            for (int i = 0; i < _bossProjectiles.Count; i++)
            {
                if (_bossProjectiles[i] != null && _bossProjectiles[i].Go != null)
                    Destroy(_bossProjectiles[i].Go);
            }
            _bossProjectiles.Clear();

            for (int i = 0; i < _bossHazards.Count; i++)
            {
                if (_bossHazards[i] != null && _bossHazards[i].Go != null)
                    Destroy(_bossHazards[i].Go);
            }
            _bossHazards.Clear();

            for (int i = 0; i < _bossRunes.Count; i++)
            {
                if (_bossRunes[i] != null && _bossRunes[i].Go != null)
                    Destroy(_bossRunes[i].Go);
            }
            _bossRunes.Clear();

            _bossActive = false;
            _bossPendingAction = BossPendingAction.None;
            _bossTelegraphTimer = 0f;
            _bossLungeTimer = 0f;
            _bossLungeChainLeft = 0;
            _bossSpiralShotsLeft = 0;
            _bossDodgedThisDash = false;
        }

        public void StartSealBossFight(int sealIndex)
        {
            if (sealIndex < 0 || GameCatalog.Bosses == null || sealIndex >= GameCatalog.Bosses.Length)
                return;
            if (_isDead) return;

            ClearBossEntities();
            ClearEnemies();
            ClearProjectiles();

            _bossSealIndex = sealIndex;
            _bossDef = GameCatalog.Bosses[sealIndex];
            _bossMaxHp = Math.Max(1, _bossDef.MaxHp);
            _bossHp = _bossMaxHp;
            _bossPhase2 = false;

            _bossAnimTimer = 0f;
            _bossAttackPoseTimer = 0f;
            _bossStunTimer = 0f;
            _bossHitFlashTimer = 0f;
            _bossPatternTimer = 1.65f;
            _bossPatternCycle = 0;
            _bossTelegraphTimer = 0f;
            _bossPendingAction = BossPendingAction.None;
            _bossLungeTimer = 0f;
            _bossLungeDir = Vector2.down;
            _bossLungeChainLeft = 0;
            _bossSpiralAngle = 0f;
            _bossSpiralShotsLeft = 0;
            _bossSpiralTickTimer = 0f;
            _bossAfterimageTimer = 0f;
            _bossDodgedThisDash = false;
            _bossLastDashTimer = _dashTimer;
            _bossCharmPulseChipCd = 0f;
            _bossRuneRespawnTimer = 4.5f;
            _bossPhaseBannerTimer = 0f;

            _bossWorldPos = FindBossSpawnPosition();

            _bossGo = new GameObject("SealBoss_" + _bossDef.Id);
            _bossGo.transform.position = new Vector3(_bossWorldPos.x, _bossWorldPos.y, 0f);
            _bossGo.transform.localScale = Vector3.one * 1.18f;

            _bossSr = _bossGo.AddComponent<SpriteRenderer>();
            _bossSr.sprite = BossMysterySpriteAtlas.GetBossSprite(sealIndex, 0, false);
            _bossSr.sortingOrder = Mathf.RoundToInt(-_bossWorldPos.y * 100f);

            GameObject auraGo = new GameObject("BossAuraRing");
            auraGo.transform.SetParent(_bossGo.transform);
            auraGo.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            _bossAuraSr = auraGo.AddComponent<SpriteRenderer>();
            Color ac = _bossDef.AuraColor;
            _bossAuraSr.sprite = PixelSpriteFactory.GetRingSprite(
                "boss_aura_" + sealIndex,
                64,
                new Color(ac.r, ac.g, ac.b, 0.16f),
                ac,
                3f);
            _bossAuraSr.sortingOrder = -9955;

            GameObject teleGo = new GameObject("BossTelegraph");
            teleGo.transform.SetParent(_bossGo.transform);
            teleGo.transform.localPosition = Vector3.zero;
            _bossTelegraphSr = teleGo.AddComponent<SpriteRenderer>();
            _bossTelegraphSr.sprite = PixelSpriteFactory.GetLungeTelegraphSprite();
            _bossTelegraphSr.color = ac;
            _bossTelegraphSr.sortingOrder = 5300;
            _bossTelegraphSr.enabled = false;

            GameObject iceGo = new GameObject("BossIcePrison");
            iceGo.transform.SetParent(_bossGo.transform);
            iceGo.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            iceGo.transform.localScale = Vector3.one * 1.65f;
            _bossIceSr = iceGo.AddComponent<SpriteRenderer>();
            _bossIceSr.sprite = GetIcePrisonSprite();
            _bossIceSr.sortingOrder = _bossSr.sortingOrder + 2;
            _bossIceSr.enabled = false;

            _bossActive = true;

            _audio?.Play("boss_spawn");
            TriggerShake(0.45f, 0.42f);
            _crimsonFlashAlpha = 0.36f;

            SpawnBurst(_bossWorldPos + Vector2.up * 0.8f, 14, ac);
            SpawnParticle(_bossWorldPos + Vector2.up * 0.5f, Vector2.zero, 0.65f, ac, ParticleKind.PerfectDodgeRing, 1.5f);
            SpawnFloatLabel(_bossWorldPos + Vector2.up * 2.2f, _bossDef.Name.ToUpperInvariant(), ac);

            // 2 Runes Lunaires initiales dans la cour de l'Autel
            SpawnBossArenaRune();
            SpawnBossArenaRune();

            ShowToast($"{CrimsonLoc.Pick("BOSS", "BOSS", "JEFE")} : {T(_bossDef.Name)} - {T(_bossDef.PatternHint)}");
        }

        private Vector2 FindBossSpawnPosition()
        {
            // Priorite : dans la cour de l'Autel, a ~13u du joueur, non bloque
            for (int tries = 0; tries < 36; tries++)
            {
                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float rad = UnityEngine.Random.Range(4.5f, 13.5f);
                Vector2 cand = WorldConfig.AltarPos + new Vector2(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad);
                float dPlayer = Vector2.Distance(cand, _playerPos);
                if (dPlayer >= 11.5f && dPlayer <= 15.5f && !IsPointBlocked(cand.x, cand.y, 1.0f))
                    return cand;
            }

            // Repli : anneau a 13u du joueur oriente vers l'Autel
            Vector2 toAltar = WorldConfig.AltarPos - _playerPos;
            float baseAng = toAltar.sqrMagnitude > 0.1f ? Mathf.Atan2(toAltar.y, toAltar.x) : 0f;
            for (int tries = 0; tries < 24; tries++)
            {
                float offset = (tries % 2 == 0 ? 1f : -1f) * (tries / 2) * 0.26f;
                float ang = baseAng + offset;
                Vector2 cand = _playerPos + new Vector2(Mathf.Cos(ang) * 13f, Mathf.Sin(ang) * 13f);
                if (!IsPointBlocked(cand.x, cand.y, 1.0f))
                    return cand;
            }

            return WorldConfig.AltarPos + new Vector2(0f, 8f);
        }

        private void UpdateBossSystem(float dt)
        {
            if (!_bossActive || _bossDef == null || _bossGo == null || _isDead) return;

            // Reinitialisation du drapeau d'esquive corps-a-corps a chaque nouveau dash
            if (_dashInvulnTimer <= 0f || _dashTimer > _bossLastDashTimer + 0.05f)
                _bossDodgedThisDash = false;
            _bossLastDashTimer = _dashTimer;

            _bossCharmPulseChipCd = Mathf.Max(0f, _bossCharmPulseChipCd - dt);
            _bossHitFlashTimer = Mathf.Max(0f, _bossHitFlashTimer - dt);
            _bossAttackPoseTimer = Mathf.Max(0f, _bossAttackPoseTimer - dt);
            _bossPhaseBannerTimer = Mathf.Max(0f, _bossPhaseBannerTimer - dt);

            float bossDt = dt;

            // 1. Runes Lunaires d'Arene (toujours actives)
            UpdateBossArenaRunes(dt);
            if (!_bossActive || _isDead) return;

            // 1b. Gel Glacial : fige totalement le boss et ses projectiles sans blesser au contact
            if (IsFreezeSuperActive())
            {
                _bossTelegraphTimer = 0f;
                _bossLungeTimer = 0f;
                _bossLungeChainLeft = 0;
                _bossSpiralShotsLeft = 0;
                _bossPendingAction = BossPendingAction.None;
                if (_bossTelegraphSr != null) _bossTelegraphSr.enabled = false;

                bool cracking = IsFreezeCrackingPhase();
                float crackT = cracking ? GetFreezeCrackProgress01() : 0f;

                Color frostTint = GameCatalog.Hex("#bae6fd");
                for (int i = 0; i < _bossProjectiles.Count; i++)
                {
                    BossProjectile bp = _bossProjectiles[i];
                    if (bp == null || bp.Sr == null) continue;
                    if (!IsPositionReachedByFreezeWave(bp.Pos)) continue;
                    if (!_frozenBossProjColors.ContainsKey(bp))
                        _frozenBossProjColors[bp] = bp.Sr.color;
                    bp.Sr.color = frostTint;
                }

                if (_bossSr != null)
                    _bossSr.sortingOrder = Mathf.RoundToInt(-_bossWorldPos.y * 100f);

                bool waveReached = IsPositionReachedByFreezeWave(_bossWorldPos);
                if (!waveReached)
                {
                    if (_bossIceSr != null && _bossIceSr.enabled)
                        _bossIceSr.enabled = false;
                    _bossGo.transform.position = new Vector3(_bossWorldPos.x, _bossWorldPos.y, 0f);
                    return;
                }

                if (!_bossFreezeWaveHit)
                {
                    _bossFreezeWaveHit = true;
                    _bossFreezeAnimElapsed = 0f;
                    _bossFreezeCrackJoltTimer = 0f;
                    _fx?.SpawnFrostCrystalImpact(_bossWorldPos + Vector2.up * 0.65f, true);
                }
                _bossFreezeAnimElapsed += Time.unscaledDeltaTime;
                if (_bossFreezeCrackJoltTimer > 0f)
                    _bossFreezeCrackJoltTimer = Mathf.Max(0f, _bossFreezeCrackJoltTimer - Time.unscaledDeltaTime);

                float jolt01 = _bossFreezeCrackJoltTimer > 0f ? Mathf.Clamp01(_bossFreezeCrackJoltTimer / FreezeCrackJoltDuration) : 0f;

                if (_bossSr != null)
                {
                    Color frozenTint = new Color(0.64f, 0.90f, 1f, 1f);
                    float tintWhite = cracking ? (0.18f * crackT + 0.35f * jolt01) : 0f;
                    _bossSr.color = tintWhite > 0.001f ? Color.Lerp(frozenTint, Color.white, Mathf.Clamp01(tintWhite)) : frozenTint;
                }
                if (_bossIceSr != null)
                {
                    Sprite targetIce = cracking ? GetIcePrisonCrackedSprite() : GetIcePrisonSprite();
                    if (_bossIceSr.sprite != targetIce)
                        _bossIceSr.sprite = targetIce;
                    _bossIceSr.enabled = true;
                    if (_bossSr != null) _bossIceSr.sortingOrder = _bossSr.sortingOrder + 2;
                    _bossIceSr.transform.localScale = EvaluateIceEruptionScale(_bossFreezeAnimElapsed, BossIceBlockBaseScale);

                    if (jolt01 > 0.001f)
                    {
                        _bossIceSr.color = Color.Lerp(new Color(0.86f, 0.96f, 1f, 0.94f), Color.white, jolt01);
                    }
                    else if (cracking)
                    {
                        _bossIceSr.color = Color.Lerp(
                            new Color(0.84f, 0.96f, 1f, 0.92f),
                            new Color(0.94f, 0.99f, 1f, 0.97f),
                            0.45f * crackT);
                    }
                    else
                    {
                        float shimmer = 0.89f + 0.07f * Mathf.Sin(Time.unscaledTime * 2.4f);
                        _bossIceSr.color = new Color(0.86f, 0.97f, 1f, shimmer);
                    }
                }
                if (jolt01 > 0.001f)
                {
                    float damped = jolt01 * jolt01 * Mathf.Sin(jolt01 * Mathf.PI * 2.5f);
                    float jx = _bossFreezeCrackJoltDir * damped * (0.055f + 0.035f * crackT);
                    _bossGo.transform.position = new Vector3(_bossWorldPos.x + jx, _bossWorldPos.y, 0f);
                }
                else
                {
                    _bossGo.transform.position = new Vector3(_bossWorldPos.x, _bossWorldPos.y, 0f);
                }
                return;
            }

            if (_bossFreezeWaveHit || (_bossIceSr != null && _bossIceSr.enabled))
            {
                _bossFreezeWaveHit = false;
                _bossFreezeAnimElapsed = 0f;
                _bossFreezeCrackJoltTimer = 0f;
                if (_bossIceSr != null)
                {
                    _bossIceSr.enabled = false;
                    _bossIceSr.flipX = false;
                    _bossIceSr.transform.localScale = Vector3.one * BossIceBlockBaseScale;
                }
                _bossGo.transform.position = new Vector3(_bossWorldPos.x, _bossWorldPos.y, 0f);
            }
            if (_frozenBossProjColors.Count > 0)
            {
                foreach (KeyValuePair<BossProjectile, Color> kv in _frozenBossProjColors)
                {
                    if (kv.Key != null && kv.Key.Sr != null)
                        kv.Key.Sr.color = kv.Value;
                }
                _frozenBossProjColors.Clear();
            }

            // 2. Projectiles & Zones de Danger du Boss
            UpdateBossProjectiles(bossDt);
            if (!_bossActive || _isDead) return;

            UpdateBossHazards(bossDt);
            if (!_bossActive || _isDead) return;

            // 3. Etat etourdi (apres Esquive Parfaite ou Bouclier de Sang)
            if (_bossStunTimer > 0f)
            {
                _bossStunTimer = Mathf.Max(0f, _bossStunTimer - dt);
                _bossTelegraphTimer = 0f;
                _bossLungeTimer = 0f;
                _bossLungeChainLeft = 0;
                _bossSpiralShotsLeft = 0;
                _bossPendingAction = BossPendingAction.None;
                if (_bossTelegraphSr != null) _bossTelegraphSr.enabled = false;

                float wobble = Mathf.Sin(Time.time * 30f) * 0.10f;
                _bossGo.transform.position = new Vector3(_bossWorldPos.x + wobble, _bossWorldPos.y, 0f);
                if (_bossSr != null)
                {
                    _bossSr.sortingOrder = Mathf.RoundToInt(-_bossWorldPos.y * 100f);
                    _bossSr.color = new Color(0.82f, 0.72f, 1f, 0.94f);
                }
                UpdateBossAuraVisual(dt);
                return;
            }

            // 4. IA de mouvement et patterns par Boss
            UpdateBossAI(bossDt);
            if (!_bossActive || _isDead) return;

            // 5. Rendu du Boss
            _bossAnimTimer += bossDt * (_bossPhase2 ? 9.5f : 7.5f);
            int frame = Mathf.FloorToInt(_bossAnimTimer) % 4;
            bool attacking = _bossAttackPoseTimer > 0f || _bossTelegraphTimer > 0f || _bossLungeTimer > 0f || _bossSpiralShotsLeft > 0;

            _bossGo.transform.position = new Vector3(_bossWorldPos.x, _bossWorldPos.y, 0f);
            if (_bossSr != null)
            {
                Sprite bossV2 = CharacterArtV2.GetBoss(_bossSealIndex, _bossAnimTimer, attacking);
                _bossSr.sprite = bossV2 != null ? bossV2 : BossMysterySpriteAtlas.GetBossSprite(_bossSealIndex, frame, attacking);
                _bossSr.flipX = (_playerPos.x - _bossWorldPos.x) < -0.1f;
                _bossSr.sortingOrder = Mathf.RoundToInt(-_bossWorldPos.y * 100f);

                if (_bossHitFlashTimer > 0f)
                {
                    _bossSr.color = Color.Lerp(Color.white, GameCatalog.Hex("#fde047"), _bossHitFlashTimer / 0.18f);
                }
                else if (_bossPhase2)
                {
                    float p2Glow = 0.12f + 0.10f * Mathf.Sin(Time.time * 9f);
                    _bossSr.color = Color.Lerp(Color.white, GameCatalog.Hex("#fb7185"), p2Glow);
                }
                else
                {
                    _bossSr.color = Color.white;
                }
                _bossSr.color = ApplySlowMoTargetTint(_bossSr.color);
            }
            UpdateBossAuraVisual(dt);

            // 6. Detection de collision corps-a-corps avec le joueur
            float contactRadius = _dashInvulnTimer > 0f ? 1.55f : 1.15f;
            if (Vector2.Distance(_bossWorldPos, _playerPos) < contactRadius)
            {
                HandleBossThreatHitPlayer(_bossWorldPos + Vector2.up * 0.6f, true, false);
            }
        }

        private void UpdateBossAuraVisual(float dt)
        {
            if (_bossAuraSr == null) return;
            _bossAuraSr.transform.Rotate(0f, 0f, dt * (_bossPhase2 ? 96f : 52f));
            float pulse = (_bossPhase2 ? 1.62f : 1.44f) + Mathf.Sin(Time.time * 6.5f) * 0.15f;
            _bossAuraSr.transform.localScale = Vector3.one * pulse;
            if (_bossSr != null)
                _bossAuraSr.sortingOrder = _bossSr.sortingOrder - 1;
        }
    }
}
