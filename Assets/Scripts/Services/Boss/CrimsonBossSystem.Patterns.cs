using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Etat transitoire des patterns Phase II (nettoye sur fin de boss, mort, gel ou etourdissement)
        private GameObject _bossPatternsOwnerGo;
        private int _bossPatternsLastFrame = -10;
        private bool _bossValenPendingSniper;
        private int _bossValenBurstLeft;
        private float _bossValenBurstTimer;
        private float _bossDelayedWaveTimer;
        private Vector2 _bossDelayedWavePos;
        private float _bossDelayedWaveRadius;
        private float _bossDawnWave2Timer;
        private float _bossDawnWave2Angle;
        private int _bossDawnWave2Count;
        private float _bossDawnWave2Speed;

        private void ResetBossPhase2PatternState()
        {
            _bossValenPendingSniper = false;
            _bossValenBurstLeft = 0;
            _bossValenBurstTimer = 0f;
            _bossDelayedWaveTimer = 0f;
            _bossDelayedWavePos = Vector2.zero;
            _bossDelayedWaveRadius = 0f;
            _bossDawnWave2Timer = 0f;
            _bossDawnWave2Angle = 0f;
            _bossDawnWave2Count = 0;
            _bossDawnWave2Speed = 0f;
        }

        private void UpdateBossPhase2DelayedPatterns(float bossDt)
        {
            if (!_bossPhase2 || !_bossActive || _bossDef == null || _isDead)
                return;

            // Boss 0 (Valen) : tirs sniper predictifs echelonnes restants (0.22s d'intervalle)
            if (_bossValenBurstLeft > 0)
            {
                _bossValenBurstTimer -= bossDt;
                if (_bossValenBurstTimer <= 0f)
                {
                    _bossValenBurstLeft--;
                    _bossValenBurstTimer = 0.22f;
                    FireValenPredictiveSniperShot(_bossWorldPos + Vector2.up * 0.55f);
                }
            }

            // Boss 1 (Fenrir) : seconde onde concentrique decalee 0.30s apres le bond final
            if (_bossDelayedWaveTimer > 0f)
            {
                _bossDelayedWaveTimer -= bossDt;
                if (_bossDelayedWaveTimer <= 0f)
                {
                    float radius = _bossDelayedWaveRadius > 0.1f ? _bossDelayedWaveRadius : 7.0f;
                    SpawnBossShockwave(_bossDelayedWavePos, radius, _bossDef.ProjectileColor);
                    _audio?.PlayAt("alpha_howl", _bossDelayedWavePos, 0.95f);
                }
            }

            // Boss 4 (Avatar de l'Aube) : seconde vague radiale de lances decalee de 15 degres (0.32s)
            if (_bossDawnWave2Timer > 0f)
            {
                _bossDawnWave2Timer -= bossDt;
                if (_bossDawnWave2Timer <= 0f)
                {
                    Vector2 dawnOrigin = _bossWorldPos + Vector2.up * 0.55f;
                    int count = _bossDawnWave2Count > 0 ? _bossDawnWave2Count : 12;
                    float spd = _bossDawnWave2Speed > 0.1f ? _bossDawnWave2Speed : 13.0f;
                    FireBossRadialVolley(dawnOrigin, count, spd, true, _bossDef.AuraColor, 0f, _bossDawnWave2Angle);
                    _bossAttackPoseTimer = 0.25f;
                    _audio?.PlayAt("boss_dawn_lances", _bossWorldPos, 0.92f);
                }
            }
        }

        private void UpdateBossAI(float bossDt)
        {
            if (_bossGo != _bossPatternsOwnerGo || !_bossPhase2 || Time.frameCount - _bossPatternsLastFrame > 1)
            {
                ResetBossPhase2PatternState();
                _bossPatternsOwnerGo = _bossGo;
            }
            _bossPatternsLastFrame = Time.frameCount;

            UpdateBossPhase2DelayedPatterns(bossDt);
            if (!_bossActive || _bossDef == null || _isDead) return;

            UpdateEnemyNavFlowField();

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
                    bool willChainLeap = _bossLungeChainLeft > 0 && HasClearLineOfSight(_bossWorldPos, _playerPos, 0.60f);
                    if (_bossSealIndex == 1)
                    {
                        float waveRadius = _bossPhase2 ? 6.2f : 5.0f;
                        SpawnBossShockwave(_bossWorldPos, waveRadius, _bossDef.AuraColor);
                        if (_bossPhase2 && !willChainLeap)
                        {
                            _bossDelayedWavePos = _bossWorldPos;
                            _bossDelayedWaveRadius = waveRadius + 1.15f;
                            _bossDelayedWaveTimer = 0.30f;
                        }
                    }
                    else if (_bossSealIndex == 3)
                    {
                        FireBossRadialVolley(_bossWorldPos + Vector2.up * 0.5f, _bossPhase2 ? 8 : 6, 10.5f, false, _bossDef.ProjectileColor);
                    }
                    else if (_bossSealIndex == 4)
                    {
                        FireBossRadialVolley(_bossWorldPos + Vector2.up * 0.5f, _bossPhase2 ? 10 : 6, 11.5f, true, _bossDef.ProjectileColor);
                    }

                    if (willChainLeap)
                    {
                        _bossLungeChainLeft--;
                        _bossLungeDir = dir;
                        _bossPendingAction = BossPendingAction.Lunge;
                        _bossTelegraphTimer = _bossPhase2 ? 0.36f : 0.45f;
                        _fx?.SpawnEnemyCue(_bossWorldPos + Vector2.up * 0.6f, _bossLungeDir, false);
                        _audio?.PlayAt("alpha_telegraph", _bossWorldPos, _bossSealIndex == 1 ? 1.10f : 0.98f);
                    }
                    else
                    {
                        _bossLungeChainLeft = 0;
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
                    float angleStep = (_bossPhase2 && _bossSpiralShotsLeft <= 6) ? -0.42f : 0.42f;
                    _bossSpiralAngle += angleStep;
                    if (_bossPhase2 && _bossSpiralShotsLeft == 6)
                    {
                        SpawnBurst(_bossWorldPos + Vector2.up * 0.6f, 6, _bossDef.AuraColor);
                        _audio?.PlayAt("boss_seraphina_orb", _bossWorldPos, 0.92f);
                    }

                    if (_bossSpiralShotsLeft <= 0)
                        _bossPatternTimer = _bossPhase2 ? 1.45f : 2.1f;
                }
                return;
            }

            // D. Deplacement par defaut entre les attaques (avec contournement des obstacles)
            bool bossHasLos = HasClearLineOfSight(_bossWorldPos, _playerPos, 0.55f);
            Vector2 moveDir = dir;
            if (bossHasLos && (_bossSealIndex == 0 || _bossSealIndex == 2) && dist < 6.8f)
            {
                Vector2 tangent = new Vector2(-dir.y, dir.x);
                moveDir = AvoidImmediateObstacle(_bossWorldPos, (-dir * 0.35f + tangent * 0.9f).normalized, 0.65f);
            }
            else
            {
                moveDir = ComputeSmartChaseDirection(_bossWorldPos, dir, _playerPos, true, 0.65f, false, out _);
            }
            MoveBossWithSlide(moveDir, baseSpd, bossDt, true);

            _bossPatternTimer -= bossDt;
            if (_bossPatternTimer <= 0f)
            {
                // Les boss a charge/tir direct attendent d'avoir contourne l'obstacle (sauf teleports/colonnes solaires)
                bool needsClearShot = (_bossSealIndex == 0 || _bossSealIndex == 1);
                if (!needsClearShot || HasClearLineOfSight(_bossWorldPos, _playerPos, 0.45f))
                {
                    TriggerNextBossPattern(dir);
                }
                else
                {
                    _bossPatternTimer = 0.25f;
                }
            }
        }

        private void TriggerNextBossPattern(Vector2 dirToPlayer)
        {
            _bossLungeDir = dirToPlayer;
            int cycle = _bossPatternCycle++;

            switch (_bossSealIndex)
            {
                case 0: // Chasseur-Chef Valen : eventail 3/5 carreaux d'argent + salve en croix (+ sniper triple en P2)
                    if (_bossPhase2)
                    {
                        int valenSub = cycle % 3;
                        if (valenSub == 0)
                        {
                            _bossPendingAction = BossPendingAction.ValenFan;
                            _bossValenPendingSniper = false;
                        }
                        else if (valenSub == 1)
                        {
                            _bossPendingAction = BossPendingAction.ValenCrossVolley;
                            _bossValenPendingSniper = false;
                        }
                        else
                        {
                            _bossPendingAction = BossPendingAction.ValenFan;
                            _bossValenPendingSniper = true;
                        }
                    }
                    else
                    {
                        _bossPendingAction = (cycle % 2 == 0) ? BossPendingAction.ValenFan : BossPendingAction.ValenCrossVolley;
                        _bossValenPendingSniper = false;
                    }
                    _bossTelegraphTimer = _bossPhase2 ? (_bossValenPendingSniper ? 0.48f : 0.40f) : 0.52f;
                    _fx?.SpawnEnemyCue(_bossWorldPos + Vector2.up * 0.65f, _bossLungeDir, true);
                    _audio?.PlayAt("inquisitor_aim", _bossWorldPos, 1.08f);
                    break;

                case 1: // Fenrir : chaine de bonds telegraphies (2 en P1, 3 en P2) + onde de choc
                    _bossLungeChainLeft = _bossPhase2 ? 2 : 1;
                    _bossPendingAction = BossPendingAction.Lunge;
                    _bossTelegraphTimer = _bossPhase2 ? 0.38f : 0.48f;
                    _fx?.SpawnEnemyCue(_bossWorldPos + Vector2.up * 0.6f, _bossLungeDir, false);
                    _audio?.PlayAt("alpha_telegraph", _bossWorldPos, 1.10f);
                    break;

                case 2: // Inquisitrice Seraphina : spirale d'orbes sacres + teleportation a l'Autel en P2
                    if (_bossPhase2 && cycle % 2 == 1)
                    {
                        _bossPendingAction = BossPendingAction.SeraphinaTeleport;
                        _bossTelegraphTimer = 0.52f;
                        _fx?.SpawnEnemyCue(_bossWorldPos + Vector2.up * 0.7f, _bossLungeDir, true);
                        _audio?.PlayAt("exorcist_cast", _bossWorldPos, 1.05f);
                    }
                    else
                    {
                        _bossSpiralShotsLeft = _bossPhase2 ? 12 : 9;
                        _bossSpiralTickTimer = 0f;
                        _bossSpiralAngle = Mathf.Atan2(dirToPlayer.y, dirToPlayer.x);
                        _audio?.PlayAt("boss_seraphina_orb", _bossWorldPos);
                    }
                    break;

                case 3: // Seigneur Solarius : 3/5 colonnes solaires telegraphiees + charge solaire
                    if (cycle % 2 == 0)
                    {
                        _bossPendingAction = BossPendingAction.SolariusPillars;
                        _bossTelegraphTimer = _bossPhase2 ? 0.36f : 0.46f;
                        _fx?.SpawnEnemyCue(_bossWorldPos + Vector2.up * 0.7f, _bossLungeDir, true);
                        _audio?.PlayAt("solar_ray_ignite", _bossWorldPos, 0.90f);
                    }
                    else
                    {
                        _bossLungeChainLeft = _bossPhase2 ? 1 : 0;
                        _bossPendingAction = BossPendingAction.Lunge;
                        _bossTelegraphTimer = _bossPhase2 ? 0.38f : 0.48f;
                        _fx?.SpawnEnemyCue(_bossWorldPos + Vector2.up * 0.6f, _bossLungeDir, false);
                        _audio?.PlayAt("alpha_telegraph", _bossWorldPos, 0.95f);
                    }
                    break;

                default: // 4 : L'Avatar de l'Aube - alterne Colonnes Solaires, Lances d'Aube radiales et Bonds
                    int sub = cycle % 3;
                    if (sub == 0)
                    {
                        _bossPendingAction = BossPendingAction.SolariusPillars;
                        _bossTelegraphTimer = _bossPhase2 ? 0.34f : 0.44f;
                        _fx?.SpawnEnemyCue(_bossWorldPos + Vector2.up * 0.7f, _bossLungeDir, true);
                        _audio?.PlayAt("solar_ray_ignite", _bossWorldPos, 0.95f);
                    }
                    else if (sub == 1)
                    {
                        _bossPendingAction = BossPendingAction.DawnLances;
                        _bossTelegraphTimer = _bossPhase2 ? 0.38f : 0.48f;
                        _fx?.SpawnEnemyCue(_bossWorldPos + Vector2.up * 0.7f, _bossLungeDir, true);
                        _audio?.PlayAt("exorcist_cast", _bossWorldPos, 1.08f);
                    }
                    else
                    {
                        _bossLungeChainLeft = _bossPhase2 ? 1 : 0;
                        _bossPendingAction = BossPendingAction.Lunge;
                        _bossTelegraphTimer = _bossPhase2 ? 0.36f : 0.46f;
                        _fx?.SpawnEnemyCue(_bossWorldPos + Vector2.up * 0.6f, _bossLungeDir, false);
                        _audio?.PlayAt("alpha_telegraph", _bossWorldPos, 1.0f);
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
                    if (_bossValenPendingSniper)
                    {
                        _bossValenPendingSniper = false;
                        FireValenPredictiveSniperShot(origin);
                        _bossValenBurstLeft = 2;
                        _bossValenBurstTimer = 0.22f;
                        _bossPatternTimer = 1.90f;
                    }
                    else
                    {
                        FireValenFan(origin, _bossLungeDir, _bossPhase2 ? 5 : 3);
                        _audio?.PlayAt("boss_valen_volley", _bossWorldPos);
                        _bossPatternTimer = _bossPhase2 ? 1.55f : 2.15f;
                    }
                    break;

                case BossPendingAction.ValenCrossVolley:
                    _bossValenPendingSniper = false;
                    FireValenFan(origin, _bossLungeDir, _bossPhase2 ? 5 : 3);
                    FireValenCrossVolley(origin, _bossPhase2);
                    _audio?.PlayAt("boss_valen_volley", _bossWorldPos);
                    _bossPatternTimer = _bossPhase2 ? 1.70f : 2.35f;
                    break;

                case BossPendingAction.Lunge:
                    _bossLungeTimer = _bossPhase2 ? 0.54f : 0.62f;
                    _bossAfterimageTimer = 0f;
                    _audio?.PlayAt(_bossSealIndex == 1 ? "wolf_lunge" : "solar_ray_ignite", _bossWorldPos, 1.12f);
                    break;

                case BossPendingAction.SeraphinaTeleport:
                    PerformSeraphinaAltarTeleport();
                    _bossPatternTimer = _bossPhase2 ? 1.60f : 2.20f;
                    break;

                case BossPendingAction.SolariusPillars:
                    if (_bossPhase2 && _bossSealIndex == 3)
                        SpawnSolarPillarBarrageLine(5);
                    else
                        SpawnSolarPillarWave(_bossPhase2 ? 5 : 3);
                    _audio?.PlayAt("boss_solarius_pillar", _bossWorldPos);
                    _bossPatternTimer = _bossPhase2 ? 1.85f : 2.45f;
                    break;

                case BossPendingAction.DawnLances:
                {
                    int lanceCount = _bossPhase2 ? 12 : 8;
                    float lanceSpd = _bossPhase2 ? 13.0f : 11.2f;
                    float baseAng = Mathf.Atan2(_playerPos.y - origin.y, _playerPos.x - origin.x);
                    FireBossRadialVolley(origin, lanceCount, lanceSpd, true, _bossDef.ProjectileColor, 0f, baseAng);
                    if (_bossPhase2)
                    {
                        _bossDawnWave2Timer = 0.32f;
                        _bossDawnWave2Angle = baseAng + 15f * Mathf.Deg2Rad;
                        _bossDawnWave2Count = lanceCount;
                        _bossDawnWave2Speed = lanceSpd;
                    }
                    _audio?.PlayAt("boss_dawn_lances", _bossWorldPos);
                    _bossPatternTimer = _bossPhase2 ? 1.45f : 2.05f;
                    break;
                }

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

        private void FireValenPredictiveSniperShot(Vector2 origin)
        {
            const float sniperSpd = 17.0f;
            Vector2 toPlayer = _playerPos - origin;
            float dist = toPlayer.magnitude;
            float leadTime = Mathf.Clamp(dist / sniperSpd, 0.08f, 0.34f);
            Vector2 leadOffset = Vector2.ClampMagnitude(_playerVelocity * leadTime, 3.2f);
            Vector2 aimTarget = _playerPos + leadOffset;
            Vector2 aimVec = aimTarget - origin;
            Vector2 aimDir = aimVec.sqrMagnitude > 0.001f ? aimVec.normalized : (dist > 0.01f ? toPlayer / dist : Vector2.right);

            _bossLungeDir = aimDir;
            _bossAttackPoseTimer = 0.24f;
            SpawnBossProjectile(origin, aimDir, sniperSpd, 2.3f, false, false, GameCatalog.Hex("#fde047"));
            SpawnBurst(origin + aimDir * 0.45f, 4, _bossDef.ProjectileColor);
            _audio?.PlayAt("boss_valen_volley", _bossWorldPos, 1.15f);
        }

        private void SpawnSolarPillarBarrageLine(int count)
        {
            Vector2 forward;
            float leadDist;
            if (_playerVelocity.sqrMagnitude > 0.25f)
            {
                forward = _playerVelocity.normalized;
                leadDist = Mathf.Clamp(_playerVelocity.magnitude * 0.48f, 2.2f, 4.4f);
            }
            else
            {
                Vector2 awayFromBoss = _playerPos - _bossWorldPos;
                forward = awayFromBoss.sqrMagnitude > 0.01f ? awayFromBoss.normalized : Vector2.right;
                leadDist = 1.4f;
            }

            Vector2 lineCenter = _playerPos + forward * leadDist;
            Vector2 perp = new Vector2(-forward.y, forward.x);
            const float spacing = 3.25f;
            float half = (count - 1) * 0.5f;

            for (int i = 0; i < count; i++)
            {
                float lateral = (i - half) * spacing;
                Vector2 cand = lineCenter + perp * lateral;
                Vector2 pos = cand;

                if (IsPointBlocked(cand.x, cand.y, 0.6f))
                {
                    Vector2 altBack = cand - forward * 1.6f;
                    Vector2 altFwd = cand + forward * 1.6f;
                    Vector2 altIn = _playerPos + perp * (lateral * 0.55f);
                    if (!IsPointBlocked(altBack.x, altBack.y, 0.6f))
                        pos = altBack;
                    else if (!IsPointBlocked(altFwd.x, altFwd.y, 0.6f))
                        pos = altFwd;
                    else if (!IsPointBlocked(altIn.x, altIn.y, 0.6f))
                        pos = altIn;
                    else
                        pos = _playerPos;
                }

                SpawnSolarPillarAt(pos);
            }
        }

        private void SpawnSolarPillarAt(Vector2 pos)
        {
            pos.x = Mathf.Clamp(pos.x, WorldConfig.BorderPad + 1.0f, WorldConfig.WorldW - WorldConfig.BorderPad - 1.0f);
            pos.y = Mathf.Clamp(pos.y, WorldConfig.BorderPad + 1.0f, WorldConfig.WorldH - WorldConfig.BorderPad - 1.0f);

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

        private void FireBossRadialVolley(Vector2 origin, int count, float speed, bool useSolarBeam, Color tint, float angleOffsetRad = 0f, float? explicitBaseAngleRad = null)
        {
            float baseAng = explicitBaseAngleRad.HasValue
                ? explicitBaseAngleRad.Value
                : Mathf.Atan2(_playerPos.y - origin.y, _playerPos.x - origin.x);
            baseAng += angleOffsetRad;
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
            _audio?.PlayAt("boss_seraphina_teleport", _bossWorldPos);
            FireBossRadialVolley(_bossWorldPos + Vector2.up * 0.55f, _bossPhase2 ? 12 : 8, 9.6f, false, _bossDef.ProjectileColor);
        }

        private void MoveBossWithSlide(Vector2 moveDir, float spd, float bossDt, bool allowSlide)
        {
            MoveEnemyWithSmartSlide(ref _bossWorldPos, moveDir, spd, bossDt, 0.65f, allowSlide, out _);
        }
    }
}
