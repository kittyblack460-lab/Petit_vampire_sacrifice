using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private void UpdateBossAI(float bossDt)
        {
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

                    if (_bossLungeChainLeft > 0 && HasClearLineOfSight(_bossWorldPos, _playerPos, 0.60f))
                    {
                        _bossLungeChainLeft--;
                        _bossLungeDir = dir;
                        _bossPendingAction = BossPendingAction.Lunge;
                        _bossTelegraphTimer = _bossPhase2 ? 0.36f : 0.45f;
                        _fx?.SpawnEnemyCue(_bossWorldPos + Vector2.up * 0.6f, _bossLungeDir, false);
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
                    _bossSpiralAngle += 0.42f;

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

        private void MoveBossWithSlide(Vector2 moveDir, float spd, float bossDt, bool allowSlide)
        {
            MoveEnemyWithSmartSlide(ref _bossWorldPos, moveDir, spd, bossDt, 0.65f, allowSlide, out _);
        }
    }
}
