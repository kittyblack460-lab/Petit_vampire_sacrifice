using System;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private static int CalcEnemyPatternPowerTier(
            EnemyKind kind,
            int threatTier,
            int rank,
            int nightPhase,
            bool isTutorial,
            float survivalTime,
            bool isRaidOrHunt)
        {
            return EnemyAttackConfig.CalcEnemyPatternPowerTier(
                (int)kind, threatTier, rank, nightPhase, isTutorial, survivalTime, isRaidOrHunt);
        }

        private Vector2 ComputeLeadAimDir(Vector2 origin, float leadSec, float maxLeadOffset, Vector2 fallbackDir)
        {
            Vector2 offset = _playerVelocity * leadSec;
            float mag = offset.magnitude;
            if (mag > maxLeadOffset && mag > 0.0001f)
                offset = offset * (maxLeadOffset / mag);
            Vector2 toTarget = (_playerPos + offset) - origin;
            return toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : fallbackDir;
        }

        private static Vector2 ClampTurnDir(Vector2 baseDir, Vector2 targetDir, float maxAngleDeg)
        {
            Vector2 b = baseDir.sqrMagnitude > 0.0001f ? baseDir.normalized : Vector2.right;
            Vector2 t = targetDir.sqrMagnitude > 0.0001f ? targetDir.normalized : b;
            float baseAng = Mathf.Atan2(b.y, b.x) * Mathf.Rad2Deg;
            float tgtAng = Mathf.Atan2(t.y, t.x) * Mathf.Rad2Deg;
            float delta = Mathf.Clamp(Mathf.DeltaAngle(baseAng, tgtAng), -maxAngleDeg, maxAngleDeg);
            return RotateVec2(b, delta).normalized;
        }

        // =====================================================================
        // CHASSEUR DE VAMPIRE : Fleche en Bois anticipee + Double Tir echelonne
        // =====================================================================
        private void UpdateHunterAttackPattern(
            EnemyEntity e,
            float dt,
            float baseHunterSpd,
            Vector2 dir,
            float dist,
            int threatTier,
            int rank,
            int nightPhase,
            float nightIntervalMult,
            bool isTutorialMode,
            float survivalTime,
            bool permHunt,
            bool forceNav,
            out Vector2 moveDir,
            out float spd,
            out bool hunterAiming,
            out bool isDetouring)
        {
            if (e.PendingBurstShots > 0)
            {
                e.PendingBurstTimer -= dt;
                if (e.PendingBurstTimer <= 0f)
                {
                    e.PendingBurstShots--;
                    Vector2 leadDir = ComputeLeadAimDir(e.Pos, 0.14f, 1.4f, dir);
                    Vector2 shotDir = ClampTurnDir(e.PendingBurstDir, leadDir, 22f);
                    SpawnTypedProjectile(
                        ProjectileKind.WoodenArrow,
                        e.Pos + Vector2.up * 0.55f,
                        shotDir,
                        EnemyAttackConfig.HunterArrowSpeed,
                        EnemyAttackConfig.HunterArrowLife,
                        EnemyAttackConfig.HunterArrowHitRadius,
                        true);
                }
            }

            if (e.TelegraphTimer > 0f)
            {
                e.TelegraphTimer -= dt;
                hunterAiming = true;
                isDetouring = false;
                spd = baseHunterSpd * 0.18f;

                float totalDur = e.TelegraphDuration > 0.01f ? e.TelegraphDuration : EnemyAttackConfig.HunterAimTelegraphSec;
                float progress01 = 1f - Mathf.Clamp01(e.TelegraphTimer / totalDur);

                if (!e.TelegraphLocked)
                {
                    if (e.TelegraphTimer > EnemyAttackConfig.HunterAimLockBeforeShotSec)
                    {
                        Vector2 desired = ComputeLeadAimDir(e.Pos, 0.18f, 1.8f, dir);
                        e.LungeDir = Vector2.Lerp(e.LungeDir, desired, Mathf.Clamp01(dt * 10f)).normalized;
                    }
                    else
                    {
                        e.TelegraphLocked = true;
                    }
                }

                moveDir = e.LungeDir;
                Color aimCol = e.ActivePatternId == 1 ? GameCatalog.Hex("#fbbf24") : GameCatalog.Hex("#38bdf8");
                UpdateEnemyAimLine(e, e.LungeDir, Mathf.Clamp(dist + 1.5f, 5.5f, 13.5f), aimCol, progress01, e.TelegraphLocked);

                if (e.TelegraphTimer <= 0f)
                {
                    e.TelegraphTimer = 0f;
                    e.TelegraphLocked = false;
                    HideEnemyAimLine(e);
                    SpawnTypedProjectile(
                        ProjectileKind.WoodenArrow,
                        e.Pos + Vector2.up * 0.55f,
                        e.LungeDir,
                        EnemyAttackConfig.HunterArrowSpeed,
                        EnemyAttackConfig.HunterArrowLife,
                        EnemyAttackConfig.HunterArrowHitRadius,
                        true);

                    if (e.ActivePatternId == 1)
                    {
                        e.PendingBurstShots = 1;
                        e.PendingBurstTimer = EnemyAttackConfig.HunterDoubleShotDelaySec;
                        e.PendingBurstDir = e.LungeDir;
                    }

                    e.AttackTimer = Mathf.Max(
                        EnemyAttackConfig.HunterMinShootCooldown,
                        EnemyAttackConfig.HunterBaseShootCooldown * nightIntervalMult);
                }
                return;
            }

            HideEnemyAimLine(e);
            spd = baseHunterSpd;

            // Poursuite tactique d'origine (vitesse 100% intacte)
            float leadSec = isTutorialMode ? 0.30f : 0.65f;
            Vector2 leadTarget = _playerPos + _playerVelocity * leadSec;
            Vector2 toLead = leadTarget - e.Pos;
            Vector2 desiredDir = toLead.sqrMagnitude > 0.01f ? toLead.normalized : dir;
            moveDir = ComputeSmartChaseDirection(e.Pos, desiredDir, _playerPos, true, 0.50f, forceNav, out isDetouring);

            e.AttackTimer -= dt;
            bool shootingUnlocked = !isTutorialMode && (survivalTime >= EnemyAttackConfig.HunterFirstShotSurvivalSec || permHunt);
            if (shootingUnlocked && e.AttackTimer <= 0f && e.PendingBurstShots <= 0
                && dist >= EnemyAttackConfig.HunterMinShootDist && dist <= EnemyAttackConfig.HunterMaxShootDist
                && !isDetouring && HasClearLineOfSight(e.Pos, _playerPos, 0.25f))
            {
                bool doubleUnlocked = threatTier >= 3 || nightPhase >= 2 || rank >= 4;
                e.ActivePatternId = doubleUnlocked ? (e.PatternCycle++ % 2) : 0;
                e.TelegraphDuration = EnemyAttackConfig.HunterAimTelegraphSec;
                e.TelegraphTimer = e.TelegraphDuration;
                e.TelegraphLocked = false;
                e.LungeDir = ComputeLeadAimDir(e.Pos, 0.18f, 1.8f, dir);
                hunterAiming = true;
                moveDir = e.LungeDir;
                spd = baseHunterSpd * 0.18f;
                _fx?.SpawnEnemyCue(e.Pos + Vector2.up * 0.6f, e.LungeDir, true);
                _audio?.PlayAt("hunter_stalk_cue", e.Pos, 0.92f);
                return;
            }

            hunterAiming = dist < 8.5f && !isDetouring;
            if (hunterAiming)
            {
                e.CueTimer -= dt;
                if (e.CueTimer <= 0f)
                {
                    e.CueTimer = 1.05f;
                    _fx?.SpawnEnemyCue(e.Pos + Vector2.up * 0.6f, dir, true);
                    _audio?.PlayAt("hunter_stalk_cue", e.Pos, 0.85f);
                }
            }
            else
            {
                e.CueTimer = Mathf.Min(e.CueTimer, 0.2f);
            }
        }

        // =====================================================================
        // INQUISITEUR D'ARGENT : Eventail / Double Salve decalee / Lance Sniper
        // =====================================================================
        private void UpdateElitePendingBurst(EnemyEntity e, float dt, Vector2 dir, int volleyTier)
        {
            if (e.PendingBurstShots <= 0) return;

            e.PendingBurstTimer -= dt;
            if (e.PendingBurstTimer > 0f) return;

            e.PendingBurstShots--;
            Vector2 origin = e.Pos + Vector2.up * 0.55f;
            Vector2 leadDir = ComputeLeadAimDir(e.Pos, 0.20f, 2.0f, dir);
            Vector2 baseDir = ClampTurnDir(e.PendingBurstDir, leadDir, 24f);
            float shift = EnemyAttackConfig.EliteStaggerShiftDeg;

            if (volleyTier >= 5)
            {
                SpawnSilverBolt(origin, RotateVec2(baseDir, -shift * 2f), true);
                SpawnSilverBolt(origin, RotateVec2(baseDir, -shift), false);
                SpawnSilverBolt(origin, RotateVec2(baseDir, shift), false);
                SpawnSilverBolt(origin, RotateVec2(baseDir, shift * 2f), false);
            }
            else
            {
                SpawnSilverBolt(origin, RotateVec2(baseDir, -shift), true);
                SpawnSilverBolt(origin, RotateVec2(baseDir, shift), false);
            }
        }

        private void StartEliteAttackTelegraph(EnemyEntity e, Vector2 dir, int volleyTier, float nightIntervalMult)
        {
            int patternCount = volleyTier >= 3 ? 3 : 2;
            int patternId = e.PatternCycle++ % patternCount;
            e.ActivePatternId = patternId;
            e.TelegraphLocked = false;

            if (patternId == 2)
            {
                e.TelegraphDuration = EnemyAttackConfig.EliteSniperTelegraphSec;
                e.TelegraphTimer = e.TelegraphDuration;
                e.LungeDir = ComputeLeadAimDir(e.Pos, 0.22f, 2.2f, dir);
            }
            else
            {
                e.TelegraphDuration = Mathf.Max(0.38f, 0.55f * Mathf.Lerp(1f, nightIntervalMult, 0.5f));
                e.TelegraphTimer = e.TelegraphDuration;
                e.LungeDir = dir;
            }

            if (e.TelegraphSr != null) e.TelegraphSr.enabled = true;
            _fx?.SpawnEnemyCue(e.Pos + Vector2.up * 0.6f, e.LungeDir, true);
            _audio?.PlayAt("inquisitor_aim", e.Pos);
        }

        private void UpdateEliteTelegraph(EnemyEntity e, float dt, Vector2 dir, float dist, int volleyTier, float nightIntervalMult)
        {
            e.TelegraphTimer -= dt;
            float totalDur = e.TelegraphDuration > 0.01f ? e.TelegraphDuration : 0.55f;
            float progress01 = 1f - Mathf.Clamp01(e.TelegraphTimer / totalDur);

            if (e.ActivePatternId == 2)
            {
                if (!e.TelegraphLocked)
                {
                    if (e.TelegraphTimer > EnemyAttackConfig.EliteSniperLockBeforeShotSec)
                    {
                        Vector2 desired = ComputeLeadAimDir(e.Pos, 0.22f, 2.2f, dir);
                        e.LungeDir = Vector2.Lerp(e.LungeDir, desired, Mathf.Clamp01(dt * 9.5f)).normalized;
                    }
                    else
                    {
                        e.TelegraphLocked = true;
                    }
                }

                UpdateEnemyAimLine(
                    e,
                    e.LungeDir,
                    Mathf.Clamp(dist + 2.5f, 8.0f, 16.5f),
                    GameCatalog.Hex("#fde047"),
                    progress01,
                    e.TelegraphLocked);

                if (e.TelegraphSr != null)
                {
                    e.TelegraphSr.enabled = true;
                    e.TelegraphSr.transform.localPosition = new Vector3(e.LungeDir.x * 1.15f, e.LungeDir.y * 1.15f + 0.4f, 0f);
                    float ang = Mathf.Atan2(e.LungeDir.y, e.LungeDir.x) * Mathf.Rad2Deg;
                    e.TelegraphSr.transform.rotation = Quaternion.Euler(0f, 0f, ang);
                    float tp = e.TelegraphLocked ? (1.15f + 0.18f * Mathf.Sin(Time.time * 38f)) : 0.92f;
                    e.TelegraphSr.transform.localScale = Vector3.one * tp;
                    e.TelegraphSr.color = e.TelegraphLocked ? GameCatalog.Hex("#fef08a") : GameCatalog.Hex("#fbbf24");
                }
            }
            else
            {
                HideEnemyAimLine(e);
                if (e.TelegraphSr != null)
                {
                    e.TelegraphSr.enabled = true;
                    e.TelegraphSr.color = Color.white;
                    e.TelegraphSr.transform.localPosition = new Vector3(e.LungeDir.x * 1.15f, e.LungeDir.y * 1.15f + 0.4f, 0f);
                    float ang = Mathf.Atan2(e.LungeDir.y, e.LungeDir.x) * Mathf.Rad2Deg;
                    e.TelegraphSr.transform.rotation = Quaternion.Euler(0f, 0f, ang);
                    float fanBoost = volleyTier >= 5 ? 1.25f : (volleyTier == 4 ? 1.12f : 1.0f);
                    float tp = (0.85f + 0.25f * Mathf.Sin(Time.time * 26f)) * fanBoost;
                    e.TelegraphSr.transform.localScale = Vector3.one * tp;
                }
            }

            if (e.TelegraphTimer <= 0f)
            {
                e.TelegraphTimer = 0f;
                e.TelegraphLocked = false;
                if (e.TelegraphSr != null)
                {
                    e.TelegraphSr.enabled = false;
                    e.TelegraphSr.color = Color.white;
                }
                HideEnemyAimLine(e);
                ExecuteEliteAttackPattern(e, volleyTier, nightIntervalMult);
            }
        }

        private void ExecuteEliteAttackPattern(EnemyEntity e, int volleyTier, float nightIntervalMult)
        {
            Vector2 origin = e.Pos + Vector2.up * 0.55f;
            Vector2 baseDir = e.LungeDir.sqrMagnitude > 0.001f ? e.LungeDir.normalized : Vector2.right;

            if (e.ActivePatternId == 0)
            {
                // Pattern 0 : Eventail d'Argent (2 / 3 / 5 carreaux avec couloirs lisibles)
                FireInquisitorVolley(origin, baseDir, volleyTier);
            }
            else if (e.ActivePatternId == 1)
            {
                // Pattern 1 : Double Salve en Quinconce (salve 1 centree, puis salve 2 decalee +/-13 deg)
                if (volleyTier >= 3)
                {
                    SpawnSilverBolt(origin, RotateVec2(baseDir, -22f), true);
                    SpawnSilverBolt(origin, baseDir, false);
                    SpawnSilverBolt(origin, RotateVec2(baseDir, 22f), false);
                }
                else
                {
                    SpawnSilverBolt(origin, baseDir, true);
                }
                e.PendingBurstShots = 1;
                e.PendingBurstTimer = EnemyAttackConfig.EliteStaggerDelaySec;
                e.PendingBurstDir = baseDir;
            }
            else
            {
                // Pattern 2 : Lance de Bois Sniper haute visibilite
                SpawnTypedProjectile(
                    ProjectileKind.WoodenSpear,
                    origin,
                    baseDir,
                    EnemyAttackConfig.EliteSniperSpearSpeed,
                    EnemyAttackConfig.EliteSniperSpearLife,
                    EnemyAttackConfig.EliteSniperSpearHitRadius,
                    true);
                SpawnBurst(origin + baseDir * 0.45f, 5, GameCatalog.Hex("#fde047"));
            }

            float baseCd = e.ActivePatternId == 2 ? 4.1f : 3.8f;
            e.AttackTimer = Mathf.Max(1.75f, baseCd * nightIntervalMult);
        }

        // =====================================================================
        // LOUP-GAROU, ALPHA & CHEF FENRIR : Anticipation, Griffe, Tenaille, Hurlement
        // =====================================================================
        private Vector2 ComputePredictiveWolfLeapDir(
            EnemyEntity e,
            Vector2 fallbackDir,
            bool isTutorialMode,
            int activeWolfLungers,
            bool applyPincer)
        {
            if (isTutorialMode)
                return fallbackDir;

            Vector2 aimDir = ComputeLeadAimDir(e.Pos, EnemyAttackConfig.WolfLeadSec, EnemyAttackConfig.WolfLeadMaxOffset, fallbackDir);
            if (applyPincer && activeWolfLungers >= 1)
            {
                Vector2 perp = new Vector2(-aimDir.y, aimDir.x);
                float lateralVel = Vector2.Dot(_playerVelocity, perp);
                float sideSign = Mathf.Abs(lateralVel) > 0.25f
                    ? Mathf.Sign(lateralVel)
                    : ((e.PatternCycle % 2 == 0) ? 1f : -1f);
                aimDir = RotateVec2(aimDir, sideSign * EnemyAttackConfig.WolfPincerAngleDeg).normalized;
            }
            return aimDir;
        }

        private void StartWolfAttackPattern(
            EnemyEntity e,
            Vector2 dir,
            bool isWolfBoss,
            bool isAlpha,
            bool isTutorialMode,
            int threatTier,
            float survivalTime,
            int activeWolfLungers)
        {
            float leapCd = isTutorialMode ? 7.2f : CrimsonBalance.CalcWolfLeapCooldownSec(survivalTime);
            e.LungeTimer = isWolfBoss ? Mathf.Max(2.9f, leapCd * 0.85f) : (isAlpha ? Mathf.Max(2.6f, leapCd * 0.90f) : leapCd);

            if (!isWolfBoss && isAlpha && !isTutorialMode)
            {
                int cycle = e.PatternCycle++ % 2;
                if (cycle == 1)
                {
                    // Alpha : Hurlement de Meute (onde de choc + synchro des loups proches, sans bonus de vitesse)
                    e.ActivePatternId = 2;
                    e.AlphaChainLeft = 0;
                    e.TelegraphDuration = EnemyAttackConfig.AlphaHowlTelegraphSec;
                    e.TelegraphTimer = e.TelegraphDuration;
                    e.TelegraphLocked = true;
                    e.LungeDir = dir;
                    if (e.TelegraphSr != null) e.TelegraphSr.enabled = true;
                    _fx?.SpawnEnemyCue(e.Pos + Vector2.up * 0.65f, dir, false);
                    _audio?.PlayAt("alpha_telegraph", e.Pos, 1.08f);
                    return;
                }

                // Alpha : Double Bond en Zig-Zag
                e.ActivePatternId = 0;
                e.AlphaChainLeft = 1;
                e.TelegraphDuration = CrimsonBalance.CalcWolfLeapTelegraphSec(survivalTime);
                e.TelegraphTimer = e.TelegraphDuration;
                e.TelegraphLocked = false;
                e.LungeDir = ComputePredictiveWolfLeapDir(e, dir, false, activeWolfLungers, true);
                if (e.TelegraphSr != null) e.TelegraphSr.enabled = true;
                _fx?.SpawnEnemyCue(e.Pos + e.LungeDir * 0.5f, e.LungeDir, false);
                _audio?.PlayAt("alpha_telegraph", e.Pos);
                return;
            }

            if (isWolfBoss)
            {
                bool furyUnlocked = !isTutorialMode && (threatTier >= 4 || IsInquisitionRaidActive());
                int cycle = furyUnlocked ? (e.PatternCycle++ % 2) : 0;
                e.ActivePatternId = cycle; // 0 = Classique (2 bonds), 1 = Fureur du Chef (3 bonds + double onde + eclats)
                e.BossLungeChainLeft = cycle == 1 ? 2 : 1;
                e.TelegraphDuration = CrimsonBalance.CalcWolfLeapTelegraphSec(survivalTime);
                e.TelegraphTimer = e.TelegraphDuration;
                e.TelegraphLocked = false;
                e.LungeDir = ComputePredictiveWolfLeapDir(e, dir, isTutorialMode, activeWolfLungers, false);
                if (e.TelegraphSr != null) e.TelegraphSr.enabled = true;
                _fx?.SpawnEnemyCue(e.Pos + e.LungeDir * 0.5f, e.LungeDir, false);
                _audio?.PlayAt("alpha_telegraph", e.Pos);
                return;
            }

            // Loup-Garou standard (anticipation verrouillee + tenaille de meute)
            e.ActivePatternId = activeWolfLungers >= 1 && !isTutorialMode ? 1 : 0;
            e.AlphaChainLeft = 0;
            e.BossLungeChainLeft = 0;
            e.PatternCycle++;
            e.TelegraphDuration = isTutorialMode ? 0.78f : CrimsonBalance.CalcWolfLeapTelegraphSec(survivalTime);
            e.TelegraphTimer = e.TelegraphDuration;
            e.TelegraphLocked = false;
            e.LungeDir = ComputePredictiveWolfLeapDir(e, dir, isTutorialMode, activeWolfLungers, true);
            if (e.TelegraphSr != null) e.TelegraphSr.enabled = true;
            _fx?.SpawnEnemyCue(e.Pos + e.LungeDir * 0.5f, e.LungeDir, false);
            _audio?.PlayAt("wolf_telegraph", e.Pos);
        }

        private void UpdateWolfTelegraph(
            EnemyEntity e,
            float dt,
            Vector2 dir,
            bool isWolfBoss,
            bool isAlpha,
            bool isTutorialMode)
        {
            e.TelegraphTimer -= dt;

            // Alpha : Hurlement de Meute en cours d'armement
            if (!isWolfBoss && isAlpha && e.ActivePatternId == 2)
            {
                float totalHowl = e.TelegraphDuration > 0.01f ? e.TelegraphDuration : EnemyAttackConfig.AlphaHowlTelegraphSec;
                float prog = 1f - Mathf.Clamp01(e.TelegraphTimer / totalHowl);

                if (e.TelegraphSr != null)
                {
                    e.TelegraphSr.enabled = true;
                    e.TelegraphSr.transform.localPosition = new Vector3(0f, 0.45f, 0f);
                    e.TelegraphSr.transform.Rotate(0f, 0f, dt * 360f);
                    float pulse = Mathf.Lerp(1.35f, 0.75f, prog) + 0.14f * Mathf.Sin(Time.time * 32f);
                    e.TelegraphSr.transform.localScale = Vector3.one * pulse;
                    e.TelegraphSr.color = new Color(1f, 0.24f, 0.30f, 0.96f);
                }

                if (e.TelegraphTimer <= 0f)
                {
                    e.TelegraphTimer = 0f;
                    e.ActivePatternId = 0;
                    if (e.TelegraphSr != null)
                    {
                        e.TelegraphSr.enabled = false;
                        e.TelegraphSr.color = Color.white;
                        e.TelegraphSr.transform.rotation = Quaternion.identity;
                    }
                    ExecuteAlphaHowl(e);
                }
                return;
            }

            // Telegraphe de bond (anticipation puis verrouillage pendant les 0.26s finales)
            if (!isTutorialMode && !e.TelegraphLocked)
            {
                if (e.TelegraphTimer > EnemyAttackConfig.WolfLockBeforeLeapSec)
                {
                    bool isPincerLeap = !isWolfBoss && !isAlpha && e.ActivePatternId == 1;
                    if (!isPincerLeap) // conserve l'angle en tenaille s'il a ete applique sur un Loup normal
                    {
                        Vector2 desired = ComputeLeadAimDir(e.Pos, EnemyAttackConfig.WolfLeadSec, EnemyAttackConfig.WolfLeadMaxOffset, dir);
                        e.LungeDir = Vector2.Lerp(e.LungeDir, desired, Mathf.Clamp01(dt * 8f)).normalized;
                    }
                }
                else
                {
                    e.TelegraphLocked = true;
                }
            }

            if (e.TelegraphSr != null)
            {
                e.TelegraphSr.enabled = true;
                e.TelegraphSr.transform.localPosition = new Vector3(e.LungeDir.x * 1.25f, e.LungeDir.y * 1.25f + 0.3f, 0f);
                float ang = Mathf.Atan2(e.LungeDir.y, e.LungeDir.x) * Mathf.Rad2Deg;
                e.TelegraphSr.transform.rotation = Quaternion.Euler(0f, 0f, ang);
                float tp = e.TelegraphLocked
                    ? (1.05f + 0.22f * Mathf.Sin(Time.time * 38f))
                    : (0.95f + 0.20f * Mathf.Sin(Time.time * 24f));
                e.TelegraphSr.transform.localScale = Vector3.one * tp;
                e.TelegraphSr.color = e.TelegraphLocked
                    ? new Color(1f, 0.22f, 0.24f, 1f)
                    : new Color(1f, 0.74f, 0.32f, 0.90f);
            }

            if (e.TelegraphTimer <= 0f)
            {
                e.TelegraphTimer = 0f;
                e.TelegraphLocked = false;
                if (e.TelegraphSr != null)
                {
                    e.TelegraphSr.enabled = false;
                    e.TelegraphSr.color = Color.white;
                }
                e.LungeActive = isAlpha ? 0.70f : 0.55f;
                e.AfterimageTimer = 0f;
                _fx?.SpawnEnemyCue(e.Pos + e.LungeDir * 0.7f, e.LungeDir, false);
                _audio?.PlayAt("wolf_lunge", e.Pos, isAlpha ? 1.1f : 1.0f);
            }
        }

        private void ExecuteAlphaHowl(EnemyEntity alpha)
        {
            SpawnAlphaHowlShockwave(alpha.Pos);

            // Synchronisation de meute : reduit LungeTimer des loups allies proches (ZERO bonus de vitesse)
            float syncRadSq = EnemyAttackConfig.AlphaHowlPackSyncRadius * EnemyAttackConfig.AlphaHowlPackSyncRadius;
            for (int k = 0; k < _enemies.Count; k++)
            {
                EnemyEntity ally = _enemies[k];
                if (ally == null || ally == alpha || ally.IsRetreating || ally.IsVictoryFleeing || ally.StunTimer > 0f)
                    continue;
                if (ally.Kind != EnemyKind.Werewolf && ally.Kind != EnemyKind.WerewolfAlpha)
                    continue;
                if (IsEnemyTreeRetreating(ally))
                    continue;

                if ((ally.Pos - alpha.Pos).sqrMagnitude <= syncRadSq)
                {
                    ally.LungeTimer = Mathf.Min(ally.LungeTimer, EnemyAttackConfig.AlphaHowlPackSyncTimerCap);
                    SpawnBurst(ally.Pos + Vector2.up * 0.5f, 3, GameCatalog.Hex("#ef4444"));
                }
            }

            alpha.CueTimer = 0.35f;
        }

        private void OnWolfLeapFinished(
            EnemyEntity e,
            Vector2 dir,
            bool isWolfBoss,
            bool isAlpha,
            bool isTutorialMode,
            int threatTier)
        {
            e.LungeActive = 0f;

            if (isWolfBoss)
            {
                SpawnWerewolfBossShockwave(e.Pos);
                if (e.BossLungeChainLeft > 0 && HasClearLineOfSight(e.Pos, _playerPos, 0.50f))
                {
                    e.BossLungeChainLeft--;
                    e.TelegraphDuration = 0.44f;
                    e.TelegraphTimer = 0.44f;
                    e.TelegraphLocked = false;
                    e.LungeDir = ComputePredictiveWolfLeapDir(e, dir, isTutorialMode, 0, false);
                    if (e.TelegraphSr != null) e.TelegraphSr.enabled = true;
                    _fx?.SpawnEnemyCue(e.Pos + Vector2.up * 0.6f, e.LungeDir, false);
                    _audio?.PlayAt("alpha_telegraph", e.Pos);
                }
                else
                {
                    if (e.ActivePatternId == 1)
                    {
                        SpawnDelayedBossWave(e.Pos, EnemyAttackConfig.BossDelayedWaveDelaySec);
                        SpawnBossCrossShards(e.Pos);
                    }
                    e.BossLungeChainLeft = 0;
                    e.ActivePatternId = 0;
                    e.CueTimer = 0.45f;
                }
                return;
            }

            if (isAlpha)
            {
                if (e.AlphaChainLeft > 0 && !isTutorialMode && HasClearLineOfSight(e.Pos, _playerPos, 0.50f))
                {
                    e.AlphaChainLeft--;
                    e.TelegraphDuration = EnemyAttackConfig.AlphaSecondLeapTelegraphSec;
                    e.TelegraphTimer = EnemyAttackConfig.AlphaSecondLeapTelegraphSec;
                    e.TelegraphLocked = false;
                    e.LungeDir = ComputePredictiveWolfLeapDir(e, dir, false, 0, false);
                    if (e.TelegraphSr != null) e.TelegraphSr.enabled = true;
                    _fx?.SpawnEnemyCue(e.Pos + Vector2.up * 0.6f, e.LungeDir, false);
                    _audio?.PlayAt("alpha_telegraph", e.Pos);
                }
                else
                {
                    if (!isTutorialMode && threatTier >= 2)
                        SpawnWolfClawArc(e.Pos, e.LungeDir, e.Kind);
                    e.AlphaChainLeft = 0;
                    e.CueTimer = 0.35f;
                }
                return;
            }

            // Loup-Garou standard : Coup de Griffe d'Impact a Menace 2+ (hors tutoriel)
            if (!isTutorialMode && threatTier >= 2)
                SpawnWolfClawArc(e.Pos, e.LungeDir, e.Kind);
        }

        private void SpawnBossCrossShards(Vector2 center)
        {
            Vector2 origin = center + Vector2.up * 0.45f;
            for (int k = 0; k < 4; k++)
            {
                float rad = (45f + k * 90f) * Mathf.Deg2Rad;
                Vector2 d = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                SpawnTypedProjectile(
                    ProjectileKind.SilverBolt,
                    origin,
                    d,
                    EnemyAttackConfig.BossCrossShardSpeed,
                    EnemyAttackConfig.BossCrossShardLife,
                    EnemyAttackConfig.BossCrossShardHitRadius,
                    k == 0);
            }
        }

        // =====================================================================
        // EXORCISTE : Aspersion en Eventail / Cercle Consacre / Chapelet de Sceaux
        // =====================================================================
        private void UpdateExorcistPendingBurst(EnemyEntity e, float dt)
        {
            if (e.PendingBurstShots <= 0) return;

            e.PendingBurstTimer -= dt;
            if (e.PendingBurstTimer > 0f) return;

            e.PendingBurstShots--;
            if (e.ActivePatternId == 0)
            {
                Vector2 origin = e.Pos + Vector2.up * 0.65f;
                Vector2 baseDir = e.PendingBurstDir.sqrMagnitude > 0.001f ? e.PendingBurstDir.normalized : Vector2.right;
                float spread = EnemyAttackConfig.ExorcistDoubleWaveSpreadDeg;
                SpawnTypedProjectile(
                    ProjectileKind.HolyWaterJet,
                    origin,
                    RotateVec2(baseDir, -spread),
                    EnemyAttackConfig.ExorcistJetSpeed,
                    EnemyAttackConfig.ExorcistJetLife,
                    EnemyAttackConfig.ExorcistJetHitRadius,
                    true);
                SpawnTypedProjectile(
                    ProjectileKind.HolyWaterJet,
                    origin,
                    RotateVec2(baseDir, spread),
                    EnemyAttackConfig.ExorcistJetSpeed,
                    EnemyAttackConfig.ExorcistJetLife,
                    EnemyAttackConfig.ExorcistJetHitRadius,
                    false);
            }
            else if (e.ActivePatternId == 2)
            {
                SpawnHolyWaterZone(
                    e.PendingBurstDir,
                    EnemyAttackConfig.ExorcistChainCircleRadius,
                    e.Pos,
                    EnemyAttackConfig.ExorcistZoneDurationSec,
                    EnemyAttackConfig.ExorcistZoneTelegraphSec);
                _audio?.PlayAt("holy_water_throw", e.Pos, 0.86f);
            }
        }

        private void StartExorcistCast(EnemyEntity e, Vector2 dir, int threatTier, int nightPhase, int rank)
        {
            bool highTier = threatTier >= 4 || nightPhase >= 2 || rank >= 4;
            int patternCount = highTier ? 3 : 2;
            e.ActivePatternId = e.PatternCycle++ % patternCount;
            e.TelegraphDuration = EnemyAttackConfig.ExorcistCastTelegraphSec;
            e.TelegraphTimer = e.TelegraphDuration;
            e.LungeDir = dir;
            _fx?.SpawnEnemyCue(e.Pos + Vector2.up * 0.7f, dir, true);
            _audio?.PlayAt("exorcist_cast", e.Pos);
        }

        private void ExecuteExorcistPattern(EnemyEntity e, Vector2 dir, int threatTier, int nightPhase, int rank, float nightIntervalMult)
        {
            bool highTier = threatTier >= 4 || nightPhase >= 2 || rank >= 4;
            Vector2 throwDir = (_playerPos - e.Pos).sqrMagnitude > 0.01f ? (_playerPos - e.Pos).normalized : dir;
            Vector2 origin = e.Pos + Vector2.up * 0.65f;

            if (e.ActivePatternId == 0)
            {
                // Sort 0 : Aspersion en Eventail (3 jets -18, 0, +18 deg + 2e vague a Menace 4+ / Nuit 2+)
                float spread = EnemyAttackConfig.ExorcistFanSpreadDeg;
                SpawnHolyWaterThrowSplash(e.Pos, _playerPos);
                SpawnTypedProjectile(ProjectileKind.HolyWaterJet, origin, RotateVec2(throwDir, -spread), EnemyAttackConfig.ExorcistJetSpeed, EnemyAttackConfig.ExorcistJetLife, EnemyAttackConfig.ExorcistJetHitRadius, false);
                SpawnTypedProjectile(ProjectileKind.HolyWaterJet, origin, throwDir, EnemyAttackConfig.ExorcistJetSpeed, EnemyAttackConfig.ExorcistJetLife, EnemyAttackConfig.ExorcistJetHitRadius, false);
                SpawnTypedProjectile(ProjectileKind.HolyWaterJet, origin, RotateVec2(throwDir, spread), EnemyAttackConfig.ExorcistJetSpeed, EnemyAttackConfig.ExorcistJetLife, EnemyAttackConfig.ExorcistJetHitRadius, false);
                _audio?.PlayAt("holy_water_throw", e.Pos);

                if (highTier)
                {
                    e.PendingBurstShots = 1;
                    e.PendingBurstTimer = EnemyAttackConfig.ExorcistDoubleWaveDelaySec;
                    e.PendingBurstDir = throwDir;
                }
            }
            else if (e.ActivePatternId == 1)
            {
                // Sort 1 : Cercle Consacre (controle de zone sur la route vers l'Autel)
                Vector2 zoneTarget = ChooseExorcistZoneTarget();
                SpawnHolyWaterZone(
                    zoneTarget,
                    EnemyAttackConfig.ExorcistZoneRadius,
                    e.Pos,
                    EnemyAttackConfig.ExorcistZoneDurationSec,
                    EnemyAttackConfig.ExorcistZoneTelegraphSec);
                _audio?.PlayAt("holy_water_throw", e.Pos);
            }
            else
            {
                // Sort 2 : Chapelet de 2 Sceaux en quinconce devant la trajectoire du joueur
                Vector2 ahead = _playerVelocity.sqrMagnitude > 0.25f
                    ? _playerVelocity.normalized
                    : new Vector2(Mathf.Cos(_facingAngle), Mathf.Sin(_facingAngle));
                Vector2 perp = new Vector2(-ahead.y, ahead.x);
                float sideSign = (e.PatternCycle % 2 == 0) ? 1f : -1f;
                Vector2 firstPos = _playerPos + ahead * 2.1f + perp * (sideSign * 1.15f);
                Vector2 secondPos = _playerPos + ahead * 4.8f - perp * (sideSign * 1.15f);

                SpawnHolyWaterZone(
                    firstPos,
                    EnemyAttackConfig.ExorcistChainCircleRadius,
                    e.Pos,
                    EnemyAttackConfig.ExorcistZoneDurationSec,
                    EnemyAttackConfig.ExorcistZoneTelegraphSec);
                e.PendingBurstShots = 1;
                e.PendingBurstTimer = EnemyAttackConfig.ExorcistChainDelaySec;
                e.PendingBurstDir = secondPos;
                _audio?.PlayAt("holy_water_throw", e.Pos);
            }

            e.AttackTimer = Mathf.Max(2.8f, 5.2f * nightIntervalMult);
        }
    }
}
