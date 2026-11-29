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

            float speedMult = Mathf.Clamp(GetMysteryEnemySpeedMult(), 0.25f, 1.5f);
            float bossDt = dt * speedMult;

            // 1. Runes Lunaires d'Arene (toujours actives)
            UpdateBossArenaRunes(dt);
            if (!_bossActive || _isDead) return;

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
            _bossAnimTimer += bossDt * (_bossPhase2 ? 8.0f : 6.2f);
            int frame = Mathf.FloorToInt(_bossAnimTimer) % 2;
            bool attacking = _bossAttackPoseTimer > 0f || _bossTelegraphTimer > 0f || _bossLungeTimer > 0f || _bossSpiralShotsLeft > 0;

            _bossGo.transform.position = new Vector3(_bossWorldPos.x, _bossWorldPos.y, 0f);
            if (_bossSr != null)
            {
                _bossSr.sprite = BossMysterySpriteAtlas.GetBossSprite(_bossSealIndex, frame, attacking);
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

        private void UpdateBossAI(float bossDt)
        {
            Vector2 toPlayer = _playerPos - _bossWorldPos;
            float dist = toPlayer.magnitude;
            Vector2 dir = dist > 0.01f ? toPlayer / dist : Vector2.right;

            float phaseSpdMult = _bossPhase2 ? 1.18f : 1.0f;
            float adaptiveCap = GetPlayerSpeed() * (_bossPhase2 ? 0.96f : 0.86f);
            float baseSpd = Mathf.Min(_bossDef.BaseSpeed * phaseSpdMult, Mathf.Max(4.2f, adaptiveCap));

            // A. Charge / Bond en cours
            if (_bossLungeTimer > 0f)
            {
                _bossLungeTimer -= bossDt;
                _bossAttackPoseTimer = 0.18f;
                if (_bossTelegraphSr != null) _bossTelegraphSr.enabled = false;

                float lungeSpd = baseSpd * (_bossPhase2 ? 2.55f : 2.25f);
                MoveBossWithSlide(_bossLungeDir, lungeSpd, bossDt, false);

                _bossAfterimageTimer += bossDt;
                if (_bossAfterimageTimer >= 0.055f && _bossSr != null)
                {
                    _bossAfterimageTimer = 0f;
                    Color ac = _bossDef.AuraColor;
                    _fx?.SpawnAfterimage(
                        _bossSr.sprite,
                        _bossGo.transform.position,
                        _bossSr.flipX,
                        new Color(ac.r, ac.g, ac.b, 0.56f),
                        0.24f,
                        _bossSr.sortingOrder - 2);
                }

                if (_bossLungeTimer <= 0f)
                {
                    // Impact de fin de bond
                    if (_bossSealIndex == 1)
                    {
                        SpawnBossShockwave(_bossWorldPos, _bossPhase2 ? 6.2f : 5.0f, _bossDef.AuraColor);
                    }
                    else if (_bossSealIndex == 3)
                    {
                        FireBossRadialVolley(_bossWorldPos + Vector2.up * 0.5f, _bossPhase2 ? 8 : 6, 10.5f, false, _bossDef.ProjectileColor);
                    }
                    else if (_bossSealIndex == 4)
                    {
                        FireBossRadialVolley(_bossWorldPos + Vector2.up * 0.5f, _bossPhase2 ? 10 : 6, 11.5f, true, _bossDef.ProjectileColor);
                    }

                    if (_bossLungeChainLeft > 0)
                    {
                        _bossLungeChainLeft--;
                        _bossLungeDir = dir;
                        _bossPendingAction = BossPendingAction.Lunge;
                        _bossTelegraphTimer = _bossPhase2 ? 0.36f : 0.45f;
                        _fx?.SpawnEnemyCue(_bossWorldPos + Vector2.up * 0.6f, _bossLungeDir, false);
                    }
                    else
                    {
                        _bossPatternTimer = _bossPhase2 ? 1.55f : 2.15f;
                    }
                }
                return;
            }

            // B. Telegraph en cours
            if (_bossTelegraphTimer > 0f)
            {
                _bossTelegraphTimer -= bossDt;
                MoveBossWithSlide(_bossLungeDir, baseSpd * 0.14f, bossDt, true);

                if (_bossTelegraphSr != null)
                {
                    _bossTelegraphSr.enabled = true;
                    _bossTelegraphSr.transform.localPosition = new Vector3(_bossLungeDir.x * 1.45f, _bossLungeDir.y * 1.45f + 0.45f, 0f);
                    float ang = Mathf.Atan2(_bossLungeDir.y, _bossLungeDir.x) * Mathf.Rad2Deg;
                    _bossTelegraphSr.transform.rotation = Quaternion.Euler(0f, 0f, ang);
                    float tp = 1.0f + 0.28f * Mathf.Sin(Time.time * 30f);
                    _bossTelegraphSr.transform.localScale = Vector3.one * tp;
                }

                if (_bossTelegraphTimer <= 0f)
                {
                    if (_bossTelegraphSr != null) _bossTelegraphSr.enabled = false;
                    ExecuteBossPendingAction();
                }
                return;
            }

            if (_bossTelegraphSr != null) _bossTelegraphSr.enabled = false;

            // C. Spirale rotative d'orbes sacres en cours (Seraphina)
            if (_bossSpiralShotsLeft > 0)
            {
                Vector2 strafe = new Vector2(-dir.y, dir.x);
                Vector2 orbitMove = dist > 9f ? (dir * 0.7f + strafe * 0.5f).normalized : strafe;
                MoveBossWithSlide(orbitMove, baseSpd * 0.62f, bossDt, true);

                _bossSpiralTickTimer -= bossDt;
                if (_bossSpiralTickTimer <= 0f)
                {
                    _bossSpiralTickTimer = _bossPhase2 ? 0.11f : 0.15f;
                    _bossSpiralShotsLeft--;
                    _bossAttackPoseTimer = 0.22f;

                    int arms = _bossPhase2 ? 3 : 2;
                    float armStep = (Mathf.PI * 2f) / arms;
                    float orbSpd = _bossPhase2 ? 10.2f : 8.8f;
                    for (int a = 0; a < arms; a++)
                    {
                        float ang = _bossSpiralAngle + a * armStep;
                        Vector2 vDir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                        SpawnBossProjectile(_bossWorldPos + Vector2.up * 0.55f, vDir, orbSpd, 2.5f, false, true, _bossDef.ProjectileColor);
                    }
                    _bossSpiralAngle += 0.42f;

                    if (_bossSpiralShotsLeft <= 0)
                        _bossPatternTimer = _bossPhase2 ? 1.45f : 2.1f;
                }
                return;
            }

            // D. Deplacement par defaut entre les attaques
            Vector2 moveDir = dir;
            if ((_bossSealIndex == 0 || _bossSealIndex == 2) && dist < 6.8f)
            {
                Vector2 tangent = new Vector2(-dir.y, dir.x);
                moveDir = (-dir * 0.35f + tangent * 0.9f).normalized;
            }
            MoveBossWithSlide(moveDir, baseSpd, bossDt, true);

            _bossPatternTimer -= bossDt;
            if (_bossPatternTimer <= 0f)
            {
                TriggerNextBossPattern(dir);
            }
        }

        private void TriggerNextBossPattern(Vector2 dirToPlayer)
        {
            _bossLungeDir = dirToPlayer;
            int cycle = _bossPatternCycle++;

            switch (_bossSealIndex)
            {
                case 0: // Chasseur-Chef Valen : eventail 3/5 carreaux d'argent + salve en croix
                    _bossPendingAction = (cycle % 2 == 0) ? BossPendingAction.ValenFan : BossPendingAction.ValenCrossVolley;
                    _bossTelegraphTimer = _bossPhase2 ? 0.40f : 0.52f;
                    _fx?.SpawnEnemyCue(_bossWorldPos + Vector2.up * 0.65f, _bossLungeDir, true);
                    break;

                case 1: // Fenrir : chaine de bonds telegraphies (2 en P1, 3 en P2) + onde de choc
                    _bossLungeChainLeft = _bossPhase2 ? 2 : 1;
                    _bossPendingAction = BossPendingAction.Lunge;
                    _bossTelegraphTimer = _bossPhase2 ? 0.38f : 0.48f;
                    _fx?.SpawnEnemyCue(_bossWorldPos + Vector2.up * 0.6f, _bossLungeDir, false);
                    break;

                case 2: // Inquisitrice Seraphina : spirale d'orbes sacres + teleportation a l'Autel en P2
                    if (_bossPhase2 && cycle % 2 == 1)
                    {
                        _bossPendingAction = BossPendingAction.SeraphinaTeleport;
                        _bossTelegraphTimer = 0.52f;
                        _fx?.SpawnEnemyCue(_bossWorldPos + Vector2.up * 0.7f, _bossLungeDir, true);
                    }
                    else
                    {
                        _bossSpiralShotsLeft = _bossPhase2 ? 12 : 9;
                        _bossSpiralTickTimer = 0f;
                        _bossSpiralAngle = Mathf.Atan2(dirToPlayer.y, dirToPlayer.x);
                        _audio?.Play("hunter_alert");
                    }
                    break;

                case 3: // Seigneur Solarius : 3/5 colonnes solaires telegraphiees + charge solaire
                    if (cycle % 2 == 0)
                    {
                        _bossPendingAction = BossPendingAction.SolariusPillars;
                        _bossTelegraphTimer = _bossPhase2 ? 0.36f : 0.46f;
                        _fx?.SpawnEnemyCue(_bossWorldPos + Vector2.up * 0.7f, _bossLungeDir, true);
                    }
                    else
                    {
                        _bossLungeChainLeft = _bossPhase2 ? 1 : 0;
                        _bossPendingAction = BossPendingAction.Lunge;
                        _bossTelegraphTimer = _bossPhase2 ? 0.38f : 0.48f;
                        _fx?.SpawnEnemyCue(_bossWorldPos + Vector2.up * 0.6f, _bossLungeDir, false);
                    }
                    break;

                default: // 4 : L'Avatar de l'Aube - alterne Colonnes Solaires, Lances d'Aube radiales et Bonds
                    int sub = cycle % 3;
                    if (sub == 0)
                    {
                        _bossPendingAction = BossPendingAction.SolariusPillars;
                        _bossTelegraphTimer = _bossPhase2 ? 0.34f : 0.44f;
                        _fx?.SpawnEnemyCue(_bossWorldPos + Vector2.up * 0.7f, _bossLungeDir, true);
                    }
                    else if (sub == 1)
                    {
                        _bossPendingAction = BossPendingAction.DawnLances;
                        _bossTelegraphTimer = _bossPhase2 ? 0.38f : 0.48f;
                        _fx?.SpawnEnemyCue(_bossWorldPos + Vector2.up * 0.7f, _bossLungeDir, true);
                    }
                    else
                    {
                        _bossLungeChainLeft = _bossPhase2 ? 1 : 0;
                        _bossPendingAction = BossPendingAction.Lunge;
                        _bossTelegraphTimer = _bossPhase2 ? 0.36f : 0.46f;
                        _fx?.SpawnEnemyCue(_bossWorldPos + Vector2.up * 0.6f, _bossLungeDir, false);
                    }
                    break;
            }
        }

        private void ExecuteBossPendingAction()
        {
            BossPendingAction act = _bossPendingAction;
            _bossPendingAction = BossPendingAction.None;
            _bossAttackPoseTimer = 0.40f;

            Vector2 origin = _bossWorldPos + Vector2.up * 0.55f;

            switch (act)
            {
                case BossPendingAction.ValenFan:
                    FireValenFan(origin, _bossLungeDir, _bossPhase2 ? 5 : 3);
                    _audio?.Play("hunter_alert");
                    _bossPatternTimer = _bossPhase2 ? 1.55f : 2.15f;
                    break;

                case BossPendingAction.ValenCrossVolley:
                    FireValenFan(origin, _bossLungeDir, _bossPhase2 ? 5 : 3);
                    FireValenCrossVolley(origin, _bossPhase2);
                    _audio?.Play("hunter_alert");
                    _bossPatternTimer = _bossPhase2 ? 1.70f : 2.35f;
                    break;

                case BossPendingAction.Lunge:
                    _bossLungeTimer = _bossPhase2 ? 0.54f : 0.62f;
                    _bossAfterimageTimer = 0f;
                    _audio?.Play(_bossSealIndex == 1 ? "alpha_howl" : "boss_spawn");
                    break;

                case BossPendingAction.SeraphinaTeleport:
                    PerformSeraphinaAltarTeleport();
                    _bossPatternTimer = _bossPhase2 ? 1.60f : 2.20f;
                    break;

                case BossPendingAction.SolariusPillars:
                    SpawnSolarPillarWave(_bossPhase2 ? 5 : 3);
                    _audio?.Play("boss_spawn");
                    _bossPatternTimer = _bossPhase2 ? 1.85f : 2.45f;
                    break;

                case BossPendingAction.DawnLances:
                    FireBossRadialVolley(origin, _bossPhase2 ? 12 : 8, _bossPhase2 ? 13.0f : 11.2f, true, _bossDef.ProjectileColor);
                    _audio?.Play("hunter_alert");
                    _bossPatternTimer = _bossPhase2 ? 1.45f : 2.05f;
                    break;

                default:
                    _bossPatternTimer = 1.6f;
                    break;
            }
        }

        private void FireValenFan(Vector2 origin, Vector2 aimDir, int count)
        {
            float baseAng = Mathf.Atan2(aimDir.y, aimDir.x);
            float totalSpread = (count <= 3 ? 34f : 56f) * Mathf.Deg2Rad;
            float spd = _bossPhase2 ? 13.8f : 12.2f;
            for (int i = 0; i < count; i++)
            {
                float frac = count > 1 ? (i / (float)(count - 1)) - 0.5f : 0f;
                float ang = baseAng + frac * totalSpread;
                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                SpawnBossProjectile(origin, dir, spd, 2.2f, false, false, _bossDef.ProjectileColor);
            }
        }

        private void FireValenCrossVolley(Vector2 origin, bool includeDiagonals)
        {
            int count = includeDiagonals ? 8 : 4;
            float spd = includeDiagonals ? 11.4f : 10.4f;
            float offset = (_bossPatternCycle % 2 == 0) ? 0f : (Mathf.PI * 0.25f);
            for (int i = 0; i < count; i++)
            {
                float ang = offset + i * ((Mathf.PI * 2f) / count);
                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                SpawnBossProjectile(origin, dir, spd, 2.3f, false, false, _bossDef.AuraColor);
            }
        }

        private void FireBossRadialVolley(Vector2 origin, int count, float speed, bool useSolarBeam, Color tint)
        {
            float baseAng = Mathf.Atan2(_playerPos.y - origin.y, _playerPos.x - origin.x);
            for (int i = 0; i < count; i++)
            {
                float ang = baseAng + i * ((Mathf.PI * 2f) / count);
                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                SpawnBossProjectile(origin, dir, speed, 2.4f, useSolarBeam, !useSolarBeam, tint);
            }
        }

        private void PerformSeraphinaAltarTeleport()
        {
            SpawnBurst(_bossWorldPos + Vector2.up * 0.7f, 10, _bossDef.AuraColor);
            Vector2 dest = WorldConfig.AltarPos;
            for (int tries = 0; tries < 28; tries++)
            {
                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float rad = UnityEngine.Random.Range(4.0f, 8.5f);
                Vector2 cand = WorldConfig.AltarPos + new Vector2(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad);
                if (!IsPointBlocked(cand.x, cand.y, 1.0f) && Vector2.Distance(cand, _playerPos) >= 5.5f)
                {
                    dest = cand;
                    break;
                }
            }
            _bossWorldPos = dest;
            if (_bossGo != null) _bossGo.transform.position = new Vector3(_bossWorldPos.x, _bossWorldPos.y, 0f);

            SpawnParticle(_bossWorldPos + Vector2.up * 0.5f, Vector2.zero, 0.55f, _bossDef.AuraColor, ParticleKind.PerfectDodgeRing, 1.4f);
            SpawnBurst(_bossWorldPos + Vector2.up * 0.8f, 12, _bossDef.ProjectileColor);
            _audio?.Play("moon");
            FireBossRadialVolley(_bossWorldPos + Vector2.up * 0.55f, _bossPhase2 ? 12 : 8, 9.6f, false, _bossDef.ProjectileColor);
        }

        private void SpawnSolarPillarWave(int count)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 pos = _playerPos;
                if (i == 0)
                {
                    pos = _playerPos;
                }
                else
                {
                    bool found = false;
                    for (int tries = 0; tries < 20; tries++)
                    {
                        float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                        float rad = UnityEngine.Random.Range(3.2f, 8.5f);
                        Vector2 cand = _playerPos + new Vector2(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad);
                        if (!IsPointBlocked(cand.x, cand.y, 0.6f))
                        {
                            pos = cand;
                            found = true;
                            break;
                        }
                    }
                    if (!found) pos = WorldConfig.AltarPos + UnityEngine.Random.insideUnitCircle * 6f;
                }

                GameObject go = new GameObject("BossSolarPillar");
                go.transform.position = new Vector3(pos.x, pos.y, 0f);
                go.transform.localScale = Vector3.one * 1.4f;
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = BossMysterySpriteAtlas.GetSolarPillarTelegraphSprite();
                sr.color = new Color(1f, 0.78f, 0.30f, 0.78f);
                sr.sortingOrder = -9940;

                _bossHazards.Add(new BossHazard
                {
                    Kind = BossHazardKind.SolarPillar,
                    Go = go,
                    Sr = sr,
                    Pos = pos,
                    Elapsed = 0f,
                    WarningDuration = 1.15f,
                    ActiveDuration = 0.42f,
                    MaxRadius = 2.15f,
                    BurstTriggered = false,
                    HitPlayer = false
                });
            }
        }

        private void SpawnBossShockwave(Vector2 center, float maxRadius, Color color)
        {
            GameObject go = new GameObject("BossShockwaveRing");
            go.transform.position = new Vector3(center.x, center.y, 0f);
            go.transform.localScale = Vector3.one * 0.8f;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PixelSpriteFactory.GetRingSprite("boss_shockwave_" + _bossSealIndex, 64, Color.clear, color, 4f);
            sr.color = color;
            sr.sortingOrder = 5150;

            _bossHazards.Add(new BossHazard
            {
                Kind = BossHazardKind.ShockwaveRing,
                Go = go,
                Sr = sr,
                Pos = center,
                Elapsed = 0f,
                WarningDuration = 0f,
                ActiveDuration = 0.85f,
                MaxRadius = maxRadius,
                BurstTriggered = true,
                HitPlayer = false
            });

            TriggerShake(0.18f, 0.22f);
            SpawnBurst(center + Vector2.up * 0.3f, 8, color);
        }

        private void SpawnBossProjectile(Vector2 origin, Vector2 dir, float speed, float life, bool useSolarBeam, bool spinOrb, Color tint)
        {
            Vector2 norm = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
            GameObject go = new GameObject("BossProjectile");
            go.transform.position = new Vector3(origin.x, origin.y, 0f);
            if (!spinOrb)
            {
                float ang = Mathf.Atan2(norm.y, norm.x) * Mathf.Rad2Deg;
                go.transform.rotation = Quaternion.Euler(0f, 0f, ang);
            }

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            if (useSolarBeam)
            {
                sr.sprite = BossMysterySpriteAtlas.GetSolarBeamSprite();
                go.transform.localScale = Vector3.one * 1.15f;
            }
            else if (spinOrb)
            {
                sr.sprite = PixelSpriteFactory.GetRingSprite("boss_orb_" + _bossSealIndex, 24, tint, Color.white, 2.5f);
                go.transform.localScale = Vector3.one * 0.48f;
            }
            else
            {
                sr.sprite = PixelSpriteFactory.GetSilverBoltSprite();
                go.transform.localScale = Vector3.one * 1.15f;
            }
            sr.color = tint;
            sr.sortingOrder = 5420;

            _bossProjectiles.Add(new BossProjectile
            {
                Go = go,
                Sr = sr,
                Pos = origin,
                Vel = norm * speed,
                LifeLeft = life,
                HitRadius = useSolarBeam ? 0.62f : 0.48f,
                Spin = spinOrb
            });
        }

        private void UpdateBossProjectiles(float bossDt)
        {
            Vector2 playerCenter = _playerPos + Vector2.up * 0.35f;
            for (int i = _bossProjectiles.Count - 1; i >= 0; i--)
            {
                BossProjectile p = _bossProjectiles[i];
                if (p == null || p.Go == null)
                {
                    _bossProjectiles.RemoveAt(i);
                    continue;
                }

                p.LifeLeft -= bossDt;
                p.Pos += p.Vel * bossDt;

                if (p.LifeLeft <= 0f || IsPointBlocked(p.Pos.x, p.Pos.y, 0.22f))
                {
                    Destroy(p.Go);
                    _bossProjectiles.RemoveAt(i);
                    continue;
                }

                p.Go.transform.position = new Vector3(p.Pos.x, p.Pos.y, 0f);
                if (p.Spin) p.Go.transform.Rotate(0f, 0f, bossDt * 320f);

                float hitDist = (_dashInvulnTimer > 0f ? 0.75f : 0.48f) + p.HitRadius;
                if (Vector2.Distance(p.Pos, playerCenter) < hitDist)
                {
                    Vector2 hitPos = p.Pos;
                    Destroy(p.Go);
                    _bossProjectiles.RemoveAt(i);

                    HandleBossThreatHitPlayer(hitPos, false, true);
                    if (!_bossActive || _isDead) return;
                }
            }
        }

        private void UpdateBossHazards(float bossDt)
        {
            for (int i = _bossHazards.Count - 1; i >= 0; i--)
            {
                BossHazard h = _bossHazards[i];
                if (h == null || h.Go == null)
                {
                    _bossHazards.RemoveAt(i);
                    continue;
                }

                h.Elapsed += bossDt;

                if (h.Kind == BossHazardKind.SolarPillar)
                {
                    if (!h.BurstTriggered)
                    {
                        float warnT = Mathf.Clamp01(h.Elapsed / Mathf.Max(0.05f, h.WarningDuration));
                        h.Go.transform.Rotate(0f, 0f, bossDt * Mathf.Lerp(40f, 220f, warnT));
                        float s = Mathf.Lerp(1.25f, 1.48f, warnT) + Mathf.Sin(Time.time * 24f) * 0.06f * warnT;
                        h.Go.transform.localScale = Vector3.one * s;
                        if (h.Sr != null)
                        {
                            Color warnCol = Color.Lerp(GameCatalog.Hex("#f59e0b"), GameCatalog.Hex("#ff3855"), warnT);
                            warnCol.a = Mathf.Lerp(0.48f, 0.96f, warnT);
                            h.Sr.color = warnCol;
                        }

                        if (h.Elapsed >= h.WarningDuration)
                        {
                            h.BurstTriggered = true;
                            _audio?.Play("boss_hit");
                            TriggerShake(0.14f, 0.16f);
                            SpawnParticle(h.Pos, Vector2.zero, 0.44f, GameCatalog.Hex("#fde047"), ParticleKind.AscensionBeam, 1.35f);
                            SpawnBurst(h.Pos + Vector2.up * 0.4f, 8, GameCatalog.Hex("#fbbf24"));
                            if (h.Sr != null) h.Sr.sortingOrder = 5160;
                        }
                    }
                    else
                    {
                        float activeElapsed = h.Elapsed - h.WarningDuration;
                        float actT = Mathf.Clamp01(activeElapsed / Mathf.Max(0.05f, h.ActiveDuration));
                        h.Go.transform.localScale = Vector3.one * Mathf.Lerp(1.50f, 1.85f, actT);
                        if (h.Sr != null)
                            h.Sr.color = new Color(1f, 0.95f, 0.72f, 1f - actT);

                        // Fenetre d'impact de la colonne solaire
                        if (!h.HitPlayer && activeElapsed <= 0.26f)
                        {
                            float hitR = _dashInvulnTimer > 0f ? h.MaxRadius + 0.35f : h.MaxRadius;
                            if (Vector2.Distance(_playerPos, h.Pos) <= hitR)
                            {
                                h.HitPlayer = true;
                                HandleBossThreatHitPlayer(h.Pos + Vector2.up * 0.5f, false, false);
                                if (!_bossActive || _isDead) return;
                            }
                        }

                        if (activeElapsed >= h.ActiveDuration)
                        {
                            Destroy(h.Go);
                            _bossHazards.RemoveAt(i);
                        }
                    }
                }
                else // ShockwaveRing (Fenrir)
                {
                    float t = Mathf.Clamp01(h.Elapsed / Mathf.Max(0.05f, h.ActiveDuration));
                    float curRadius = Mathf.Lerp(0.8f, h.MaxRadius, t);
                    h.Go.transform.localScale = Vector3.one * curRadius;
                    if (h.Sr != null)
                    {
                        Color c = _bossDef != null ? _bossDef.AuraColor : GameCatalog.Hex("#f97316");
                        c.a = Mathf.Clamp01(1f - t * 0.95f);
                        h.Sr.color = c;
                    }

                    if (!h.HitPlayer && t < 0.90f)
                    {
                        float dPlayer = Vector2.Distance(_playerPos, h.Pos);
                        float ringBand = _dashInvulnTimer > 0f ? 0.95f : 0.62f;
                        if (Mathf.Abs(dPlayer - curRadius) <= ringBand)
                        {
                            h.HitPlayer = true;
                            HandleBossThreatHitPlayer(_playerPos + Vector2.up * 0.4f, false, false);
                            if (!_bossActive || _isDead) return;
                        }
                    }

                    if (t >= 1f)
                    {
                        Destroy(h.Go);
                        _bossHazards.RemoveAt(i);
                    }
                }
            }
        }

        private void MoveBossWithSlide(Vector2 moveDir, float spd, float bossDt, bool allowSlide)
        {
            float nx = _bossWorldPos.x + moveDir.x * spd * bossDt;
            float ny = _bossWorldPos.y + moveDir.y * spd * bossDt;
            bool movedX = false;
            bool movedY = false;

            if (!IsPointBlocked(nx, _bossWorldPos.y, 0.65f)) { _bossWorldPos.x = nx; movedX = true; }
            if (!IsPointBlocked(_bossWorldPos.x, ny, 0.65f)) { _bossWorldPos.y = ny; movedY = true; }

            if (allowSlide)
            {
                if (!movedX && Mathf.Abs(moveDir.x) > 0.2f)
                {
                    float sy = _bossWorldPos.y + (moveDir.y >= 0f ? 1f : -1f) * spd * bossDt;
                    if (!IsPointBlocked(_bossWorldPos.x, sy, 0.65f)) _bossWorldPos.y = sy;
                }
                if (!movedY && Mathf.Abs(moveDir.y) > 0.2f)
                {
                    float sx = _bossWorldPos.x + (moveDir.x >= 0f ? 1f : -1f) * spd * bossDt;
                    if (!IsPointBlocked(sx, _bossWorldPos.y, 0.65f)) _bossWorldPos.x = sx;
                }
            }
        }

        private void HandleBossThreatHitPlayer(Vector2 hitPos, bool isBossBody, bool isProjectile)
        {
            if (!_bossActive || _isDead) return;

            if (_dashInvulnTimer > 0f)
            {
                if (isBossBody)
                {
                    if (_bossDodgedThisDash) return;
                    _bossDodgedThisDash = true;
                }

                float pct = isProjectile ? 0.08f : 0.16f;
                int dmg = Math.Max(1, Mathf.RoundToInt(_bossMaxHp * pct));

                _bossStunTimer = Mathf.Max(_bossStunTimer, 1.35f);
                _bossTelegraphTimer = 0f;
                _bossLungeTimer = 0f;
                _bossLungeChainLeft = 0;
                _bossSpiralShotsLeft = 0;
                _bossPendingAction = BossPendingAction.None;
                if (_bossTelegraphSr != null) _bossTelegraphSr.enabled = false;

                if (_state != null)
                {
                    _state.runPerfectDodges++;
                    _state.lifetimePerfectDodges++;
                }

                SpawnParticle(hitPos, Vector2.zero, 0.52f, GameCatalog.Hex("#fde047"), ParticleKind.PerfectDodgeRing, 1.15f);
                SpawnFloatLabel(_bossWorldPos + Vector2.up * 2.0f, $"ESQUIVE ! -{dmg} HP", GameCatalog.Hex("#fde047"));
                _audio?.Play("boss_hit");
                _audio?.Play("perfect_dodge");
                NotifyMissionEvent(MissionEventType.PerfectDodge, 1);

                DamageBoss(dmg);
                return;
            }

            // Mort face au Boss : sang de La Lune Eternelle 100% intact
            string bossName = _bossDef != null ? T(_bossDef.Name) : CrimsonLoc.Pick("Le Gardien du Sceau", "The Seal Guardian", "El Guardian del Sello");
            ClearBossEntities();
            TriggerDeath(EnemyKind.HunterElite, "boss", bossName);
            _deathReason = CrimsonLoc.Pick(
                $"{bossName} vous a terrasse ! Votre sang offert a La Lune Eternelle est 100% en securite. Revenez le defier !",
                $"{bossName} defeated you! Your blood offered to The Eternal Moon is 100% safe. Come back and challenge them!",
                $"{bossName} te derroto! Tu sangre ofrecida a La Luna Eterna esta 100% segura. Vuelve a desafiarlo!");
        }

        private void DamageBoss(int amount)
        {
            if (!_bossActive || _bossDef == null || amount <= 0) return;

            _bossHp = Math.Max(0, _bossHp - amount);
            _bossHitFlashTimer = 0.18f;
            TriggerShake(0.18f, 0.22f);
            SpawnBurst(_bossWorldPos + Vector2.up * 0.8f, 6, GameCatalog.Hex("#fde047"));

            // Declenchement de la Phase II a <= 50% HP
            if (!_bossPhase2 && _bossHp > 0 && _bossHp <= _bossMaxHp * 0.5f)
            {
                _bossPhase2 = true;
                _bossPhaseBannerTimer = 2.6f;
                _crimsonFlashAlpha = 0.44f;
                TriggerShake(0.40f, 0.42f);
                _audio?.Play("boss_spawn");
                SpawnParticle(_bossWorldPos + Vector2.up * 0.6f, Vector2.zero, 0.65f, GameCatalog.Hex("#ef1d42"), ParticleKind.PerfectDodgeRing, 1.8f);
                SpawnBurst(_bossWorldPos + Vector2.up * 0.9f, 16, _bossDef.AuraColor);
                SpawnFloatLabel(_bossWorldPos + Vector2.up * 2.4f, "PHASE II !", GameCatalog.Hex("#ff4563"));
                ShowToast(CrimsonLoc.Pick(
                    $"PHASE II ! {T(_bossDef.Name)} accelere ses attaques !",
                    $"PHASE II! {T(_bossDef.Name)} speeds up attacks!",
                    $"FASE II! {T(_bossDef.Name)} acelera sus ataques!"));

                // Boss 4 (Avatar de l'Aube) : 3 Runes simultanees en Phase II
                if (_bossSealIndex == 4 && _bossRunes.Count < 3)
                    SpawnBossArenaRune();
            }

            if (_bossHp <= 0)
            {
                int defeatedSeal = _bossSealIndex;
                Vector2 defeatPos = _bossWorldPos;
                Color auraCol = _bossDef.AuraColor;
                string bossName = _bossDef.Name;

                SpawnBurst(defeatPos + Vector2.up * 0.8f, 22, auraCol);
                SpawnBurst(defeatPos + Vector2.up * 0.8f, 14, GameCatalog.Hex("#fde047"));
                SpawnParticle(defeatPos + Vector2.up * 0.6f, Vector2.zero, 0.75f, GameCatalog.Hex("#fde047"), ParticleKind.PerfectDodgeRing, 2.2f);
                SpawnParticle(defeatPos + Vector2.up * 0.6f, Vector2.zero, 0.85f, auraCol, ParticleKind.AscensionBeam, 1.6f);
                SpawnFloatLabel(defeatPos + Vector2.up * 2.2f, $"{bossName.ToUpperInvariant()} VAINCU !", GameCatalog.Hex("#f2cc72"));
                TriggerShake(0.55f, 0.50f);
                _crimsonFlashAlpha = 0.55f;
                _audio?.Play("boss_defeat");

                ClearBossEntities();
                OnSealBossDefeated(defeatedSeal);
            }
        }

        // =====================================================================
        // RUNES LUNAIRES D'ARENE
        // =====================================================================
        private int GetTargetBossRuneCount()
        {
            return (_bossSealIndex == 4 && _bossPhase2) ? 3 : 2;
        }

        private void SpawnBossArenaRune()
        {
            Vector2 pos = WorldConfig.AltarPos + new Vector2(8f, 0f);
            for (int tries = 0; tries < 32; tries++)
            {
                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float rad = UnityEngine.Random.Range(6f, 15f);
                Vector2 cand = WorldConfig.AltarPos + new Vector2(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad);
                if (IsPointBlocked(cand.x, cand.y, 1.0f)) continue;
                if (Vector2.Distance(cand, _playerPos) < 3.8f) continue;

                bool tooClose = false;
                for (int r = 0; r < _bossRunes.Count; r++)
                {
                    if (Vector2.Distance(cand, _bossRunes[r].Pos) < 4.8f)
                    {
                        tooClose = true;
                        break;
                    }
                }
                if (tooClose) continue;

                pos = cand;
                break;
            }

            GameObject go = new GameObject("BossArenaRune");
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            go.transform.localScale = Vector3.one * 0.1f;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = BossMysterySpriteAtlas.GetBossRuneSprite(false);
            sr.sortingOrder = -9945;

            _bossRunes.Add(new BossArenaRune
            {
                Go = go,
                Sr = sr,
                Pos = pos,
                AnimTimer = UnityEngine.Random.Range(0f, 6f),
                SpawnAge = 0f
            });
        }

        private void UpdateBossArenaRunes(float dt)
        {
            int targetCount = GetTargetBossRuneCount();
            if (_bossRunes.Count < targetCount)
            {
                _bossRuneRespawnTimer -= dt;
                if (_bossRuneRespawnTimer <= 0f)
                {
                    SpawnBossArenaRune();
                    _bossRuneRespawnTimer = _bossPhase2 ? 4.2f : 5.4f;
                }
            }

            for (int i = _bossRunes.Count - 1; i >= 0; i--)
            {
                BossArenaRune rune = _bossRunes[i];
                if (rune == null || rune.Go == null)
                {
                    _bossRunes.RemoveAt(i);
                    continue;
                }

                rune.AnimTimer += dt;
                rune.SpawnAge += dt;
                float appear = Mathf.Clamp01(rune.SpawnAge * 3.5f);
                float pulse = 0.92f + 0.12f * Mathf.Sin(rune.AnimTimer * 5.2f);
                rune.Go.transform.localScale = Vector3.one * (appear * pulse);
                rune.Go.transform.Rotate(0f, 0f, dt * 32f);

                float dist = Vector2.Distance(_playerPos, rune.Pos);
                if (rune.Sr != null)
                {
                    bool near = dist < 3.6f;
                    rune.Sr.sprite = BossMysterySpriteAtlas.GetBossRuneSprite(near);
                }

                if (dist <= 1.55f)
                {
                    ActivateBossRune(i);
                    if (!_bossActive) return;
                }
            }
        }

        private void ActivateBossRune(int index)
        {
            if (index < 0 || index >= _bossRunes.Count) return;
            BossArenaRune rune = _bossRunes[index];
            Vector2 runePos = rune.Pos;

            if (rune.Go != null) Destroy(rune.Go);
            _bossRunes.RemoveAt(index);

            _bossRuneRespawnTimer = Mathf.Min(_bossRuneRespawnTimer > 0f ? _bossRuneRespawnTimer : 5f, _bossPhase2 ? 4.0f : 5.0f);

            // Eclair lunaire dore-cramoisi vers le Boss
            SpawnBurst(runePos + Vector2.up * 0.4f, 10, GameCatalog.Hex("#fde047"));
            SpawnParticle(runePos, Vector2.zero, 0.50f, GameCatalog.Hex("#fde047"), ParticleKind.PerfectDodgeRing, 1.15f);
            for (int k = 0; k < 4; k++)
            {
                Vector2 jitter = UnityEngine.Random.insideUnitCircle * 0.5f;
                Color wCol = (k % 2 == 0) ? GameCatalog.Hex("#fde047") : GameCatalog.Hex("#ef1d42");
                _fx?.SpawnSoulWisp(runePos + jitter, _bossWorldPos + Vector2.up * 0.8f, wCol);
            }

            int dmg = Math.Max(1, Mathf.RoundToInt(_bossMaxHp * 0.12f));
            _audio?.Play("boss_hit");
            SpawnFloatLabel(_bossWorldPos + Vector2.up * 2.1f, $"RUNE LUNAIRE ! -{dmg} HP", GameCatalog.Hex("#38bdf8"));
            DamageBoss(dmg);
        }

        // =====================================================================
        // INTERACTIONS SACRIFICE & CLIN D'OEIL (CHARM PULSE)
        // =====================================================================
        private void OnBossSacrificeTriggered(int sacrificedCount, bool atAltar)
        {
            if (!_bossActive || _bossDef == null || sacrificedCount <= 0) return;

            int dmg = CrimsonBalance.CalcBossSacrificeDamage(_bossMaxHp, sacrificedCount, atAltar);
            if (dmg <= 0) return;

            Vector2 origin = atAltar ? WorldConfig.AltarPos : _playerPos;
            int wispCount = Mathf.Clamp(sacrificedCount + 2, 3, 10);
            for (int i = 0; i < wispCount; i++)
            {
                Vector2 offset = UnityEngine.Random.insideUnitCircle * 1.1f;
                Color col = (i % 3 == 0) ? GameCatalog.Hex("#fde047") : GameCatalog.Hex("#ef1d42");
                _fx?.SpawnSoulWisp(origin + offset + Vector2.up * 0.4f, _bossWorldPos + Vector2.up * 0.8f, col);
            }

            _audio?.Play("boss_hit");
            SpawnFloatLabel(_bossWorldPos + Vector2.up * 2.2f, $"RITUEL ! -{dmg} HP", GameCatalog.Hex("#ff4563"));
            DamageBoss(dmg);
        }

        private void OnBossCharmPulseTriggered(Vector2 origin, float radius)
        {
            if (!_bossActive || _bossDef == null) return;

            for (int i = _bossRunes.Count - 1; i >= 0; i--)
            {
                if (Vector2.Distance(origin, _bossRunes[i].Pos) <= radius + 1.5f)
                {
                    ActivateBossRune(i);
                    if (!_bossActive) return;
                }
            }

            if (_bossCharmPulseChipCd <= 0f && Vector2.Distance(origin, _bossWorldPos) <= radius)
            {
                _bossCharmPulseChipCd = 2.4f;
                int dmg = Math.Max(1, Mathf.RoundToInt(_bossMaxHp * 0.04f));
                _bossStunTimer = Mathf.Max(_bossStunTimer, 0.45f);
                _audio?.Play("boss_hit");
                SpawnFloatLabel(_bossWorldPos + Vector2.up * 1.9f, $"CHARME ! -{dmg} HP", GameCatalog.Hex("#fb7185"));
                DamageBoss(dmg);
            }
        }

        // =====================================================================
        // HUD : BARRE DE VIE DU BOSS & MARQUEURS MINIMAP
        // =====================================================================
        private void DrawBossHealthBar()
        {
            if (!_bossActive || _bossDef == null || _isDead || _whiteTex == null) return;

            if (_bossHintStyle == null && _smallStyle != null)
            {
                _bossHintStyle = new GUIStyle(_smallStyle)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 11,
                    wordWrap = false
                };
            }

            float shopW = GetDrawerWidth();
            float cx = Mathf.Lerp(UiW * 0.5f, (UiW - shopW) * 0.5f, EaseOutCubic(_drawerAnimT));
            float w = Mathf.Min(450f, UiW - 28f);
            float h = 82f;
            float x = cx - w * 0.5f;
            float y = 50f;

            Rect panelR = new Rect(x, y, w, h);
            Color prevCol = GUI.color;

            GUI.Box(panelR, GUIContent.none, _panelStyle);

            // Liseret haut & bas gothique (s'intensifie en Phase II)
            float accentPulse = _bossPhase2 ? (0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 8f)) : 0.85f;
            Color rimCol = _bossPhaseBannerTimer > 0f
                ? GameCatalog.Hex("#fde047")
                : (_bossPhase2 ? GameCatalog.Hex("#ef1d42") : _bossDef.AuraColor);
            GUI.color = new Color(rimCol.r, rimCol.g, rimCol.b, accentPulse);
            GUI.DrawTexture(new Rect(x + 4f, y + 2f, w - 8f, 2f), _whiteTex);
            GUI.DrawTexture(new Rect(x + 4f, y + h - 4f, w - 8f, 2f), _whiteTex);

            // Ligne 1 : Icone + Nom & Titre + Tag Phase I / II
            float nameX = x + 12f;
            Texture2D bossIcon = BossMysterySpriteAtlas.GetUiIconExtension("boss");
            if (bossIcon != null)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(nameX, y + 7f, 18f, 18f), bossIcon);
                nameX += 22f;
            }

            GUI.color = GameCatalog.Hex("#f5e6e8");
            string titleLine = $"{T(_bossDef.Name)} - {T(_bossDef.Title)}";
            GUI.Label(new Rect(nameX, y + 5f, w - (nameX - x) - 82f, 22f), titleLine, _boldStyle);

            string phaseTag = _bossPhase2 ? "PHASE II" : "PHASE I";
            GUI.color = _bossPhase2
                ? Color.Lerp(GameCatalog.Hex("#ff4563"), GameCatalog.Hex("#fde047"), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 9f))
                : GameCatalog.Hex("#f2cc72");
            GUI.Label(new Rect(x + w - 82f, y + 6f, 72f, 20f), phaseTag, _centerBoldStyle);

            // Ligne 2 : Jauge de vie cramoisie / or avec encoche 50%
            Rect barR = new Rect(x + 12f, y + 30f, w - 24f, 20f);
            GUI.color = new Color(0.06f, 0.01f, 0.07f, 0.95f);
            GUI.DrawTexture(barR, _whiteTex);

            float hpFrac = _bossMaxHp > 0 ? Mathf.Clamp01(_bossHp / (float)_bossMaxHp) : 0f;
            if (hpFrac > 0.001f)
            {
                Color fillCol = _bossHitFlashTimer > 0f
                    ? GameCatalog.Hex("#fde047")
                    : (_bossPhase2 ? GameCatalog.Hex("#e11d48") : Color.Lerp(GameCatalog.Hex("#b91c1c"), GameCatalog.Hex("#f2cc72"), 0.25f));
                GUI.color = fillCol;
                GUI.DrawTexture(new Rect(barR.x + 2f, barR.y + 2f, (barR.width - 4f) * hpFrac, barR.height - 4f), _whiteTex);

                // Reflet superieur dore
                GUI.color = new Color(1f, 0.90f, 0.65f, 0.28f);
                GUI.DrawTexture(new Rect(barR.x + 2f, barR.y + 2f, (barR.width - 4f) * hpFrac, 4f), _whiteTex);
            }

            // Encoche Phase II (50%)
            GUI.color = new Color(0.95f, 0.80f, 0.45f, 0.72f);
            GUI.DrawTexture(new Rect(barR.x + barR.width * 0.5f - 1f, barR.y + 1f, 2f, barR.height - 2f), _whiteTex);

            // Texte numerique HP centre
            GUI.color = Color.white;
            GUI.Label(barR, $"{_bossHp} / {_bossMaxHp} HP", _centerBoldStyle);

            // Ligne 3 : Indice concis
            GUI.color = GameCatalog.Hex("#d4b4be");
            GUI.Label(new Rect(x + 10f, y + 53f, w - 20f, 18f), CrimsonLoc.Pick(
                "Esquive Parfaite [Dash] / Sacrifice / Runes Lunaires",
                "Perfect Dodge [Dash] / Sacrifice / Lunar Runes",
                "Esquive Perfecto [Dash] / Sacrificio / Runas Lunares"), _bossHintStyle ?? _smallStyle);

            GUI.color = prevCol;
        }

        private void DrawBossMinimapMarkers(float ix, float iy, float ih, float sx, float sy, float alphaMult)
        {
            if (!_bossActive || _whiteTex == null) return;

            Color prevCol = GUI.color;

            // Points cyan-or pour les Runes Lunaires actives
            float runePulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 6f);
            for (int i = 0; i < _bossRunes.Count; i++)
            {
                BossArenaRune rune = _bossRunes[i];
                if (rune == null) continue;
                float rx = ix + rune.Pos.x * sx;
                float ry = iy + ih - rune.Pos.y * sy;
                GUI.color = new Color(0.22f, 0.74f, 0.97f, 0.45f * runePulse * alphaMult);
                GUI.DrawTexture(new Rect(rx - 3.5f, ry - 3.5f, 7f, 7f), _whiteTex);
                GUI.color = new Color(0.95f, 0.86f, 0.45f, alphaMult);
                GUI.DrawTexture(new Rect(rx - 1.5f, ry - 1.5f, 3f, 3f), _whiteTex);
            }

            // Marqueur or/cramoisi pulsant pour le Boss
            float bx = ix + _bossWorldPos.x * sx;
            float by = iy + ih - _bossWorldPos.y * sy;
            float wave = Mathf.Repeat(Time.unscaledTime * 1.8f, 1f);
            float ping = 6f + wave * 11f;
            GUI.color = new Color(0.95f, 0.14f, 0.28f, (1f - wave) * 0.70f * alphaMult);
            GUI.DrawTexture(new Rect(bx - ping * 0.5f, by - ping * 0.5f, ping, ping), _whiteTex);

            GUI.color = new Color(0.90f, 0.10f, 0.24f, alphaMult);
            GUI.DrawTexture(new Rect(bx - 4f, by - 4f, 8f, 8f), _whiteTex);
            GUI.color = new Color(0.96f, 0.82f, 0.44f, alphaMult);
            GUI.DrawTexture(new Rect(bx - 2.5f, by - 2.5f, 5f, 5f), _whiteTex);

            GUI.color = prevCol;
        }
    }
}
