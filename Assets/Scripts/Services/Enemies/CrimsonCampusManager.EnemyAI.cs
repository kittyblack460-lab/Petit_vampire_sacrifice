using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private int _lastEnemyChronoTrailNormalTick = -1;
        private int _lastEnemyChronoTrailFastTick = -1;

        private void TickEnemySpotlightRig(EnemyEntity e, float dt, bool frozen, float lightningReveal)
        {
            if (e.SpotlightRig == null) { e.PrevPos = e.Pos; return; }
            Vector2 moveDelta = e.Pos - e.PrevPos;
            Vector2 aimDir = moveDelta.sqrMagnitude > 0.0001f ? moveDelta : (_playerPos - e.Pos);
            e.PrevPos = e.Pos;
            EnemySpotlightService.UpdateRig(e.SpotlightRig, e.Sr, aimDir, dt, frozen, e.IsRetreating, lightningReveal);
        }

        private void UpdateActiveEnemies(float dt, int followersCount, int threatTier, float varehimDt = -1f)
        {
            float refPlayerSpd = CrimsonBalance.CalcPlayerSpeedWithoutBloodMoon(_state);
            float survivalTime = _state != null ? Mathf.Max(0f, _state.runSurvivalTimeSec) : 0f;
            int rank = CrimsonBalance.CalcVampireRank(_state);
            float nightIntervalMult = GetNightAttackIntervalMult() * CrimsonBalance.CalcRankEnemyAttackIntervalMult(rank);
            int volleyTier = Math.Max(threatTier, rank + 1);
            bool altarRush = IsChannelingAltarSacrifice();
            bool bloodMoonFrenzy = _state != null && _state.moonTimeLeft > 0f && !IsPeacefulEternalNightActive();
            bool permHunt = CrimsonBalance.HasPact(_state, BloodPactFlags.PermanentHunt);
            bool enragedPack = CrimsonBalance.HasPact(_state, BloodPactFlags.NoShield);
            bool isTutorialMode = IsTutorialEnemiesMode();
            bool isNgPlus = IsNgPlusMapActive();

            int activeWolfLungers = 0;
            int activeWolvesCount = 0;
            EnemyEntity closestActiveWolf = null;
            float closestWolfDistSq = float.MaxValue;
            for (int k = 0; k < _enemies.Count; k++)
            {
                EnemyEntity ekEnt = _enemies[k];
                if (ekEnt == null || ekEnt.IsRetreating) continue;
                EnemyKind ek = ekEnt.Kind;
                if (ek == EnemyKind.Werewolf || ek == EnemyKind.WerewolfAlpha || ek == EnemyKind.WerewolfBoss)
                {
                    if (!IsEnemyTreeRetreating(ekEnt) && ekEnt.LifeLeft > 0f)
                    {
                        activeWolvesCount++;
                        float dSq = (ekEnt.Pos - _playerPos).sqrMagnitude;
                        if (dSq < closestWolfDistSq)
                        {
                            closestWolfDistSq = dSq;
                            closestActiveWolf = ekEnt;
                        }
                    }
                    if (ekEnt.TelegraphTimer > 0f || ekEnt.LungeActive > 0f)
                        activeWolfLungers++;
                }
            }
            int hunterThresh = CrimsonBalance.CalcHunterThreshold(_state);
            int maxSimultaneousWolfLungers = CrimsonBalance.CalcMaxSimultaneousWolfLeaps(survivalTime, rank, followersCount, hunterThresh);
            bool inMorganaDuel = IsMorganaDuelActive();
            float packSpeedBonus = (!isTutorialMode && !inMorganaDuel && !IsPeacefulEternalNightActive())
                ? CrimsonBalance.CalcPackEnemySpeedBonus(followersCount, hunterThresh, survivalTime)
                : 0f;
            int maxAllowedWolves = inMorganaDuel
                ? 2
                : Math.Max(1, CrimsonBalance.CalcMaxWerewolves(threatTier, _state, isNgPlus, followersCount));
            int wolfFlankSlotCounter = 0;

            UpdateEnemyNavFlowField();

            bool slowMoActive = IsSlowMoSuperActive();
            bool emitEnemyChronoNormal = false;
            bool emitEnemyChronoFast = false;
            if (slowMoActive)
            {
                int normalTick = Mathf.FloorToInt(Time.unscaledTime / 0.18f);
                if (normalTick != _lastEnemyChronoTrailNormalTick)
                {
                    _lastEnemyChronoTrailNormalTick = normalTick;
                    emitEnemyChronoNormal = true;
                }
                int fastTick = Mathf.FloorToInt(Time.unscaledTime / 0.09f);
                if (fastTick != _lastEnemyChronoTrailFastTick)
                {
                    _lastEnemyChronoTrailFastTick = fastTick;
                    emitEnemyChronoFast = true;
                }
            }
            else
            {
                _lastEnemyChronoTrailNormalTick = -1;
                _lastEnemyChronoTrailFastTick = -1;
            }

            float lightningReveal = _fx != null ? _fx.LightningRevealIntensity : 0f;

            for (int i = _enemies.Count - 1; i >= 0; i--)
            {
                EnemyEntity e = _enemies[i];
                if (e == null)
                {
                    _enemies.RemoveAt(i);
                    continue;
                }
                if (e.IsVictoryFleeing)
                {
                    float fleeBaseSpd = GetBaseEnemySpeed(e.Kind, refPlayerSpd, threatTier, rank, bloodMoonFrenzy, survivalTime, isNgPlus);
                    if (UpdateEnemyVictoryFlee(e, fleeBaseSpd, dt))
                    {
                        if (e.Go != null) Destroy(e.Go);
                        _enemies.RemoveAt(i);
                    }
                    else
                    {
                        TickEnemySpotlightRig(e, dt, false, lightningReveal);
                    }
                    continue;
                }

                bool isHunter = e.Kind == EnemyKind.Hunter || e.Kind == EnemyKind.HunterElite;
                bool isElite = e.Kind == EnemyKind.HunterElite;
                bool isWolfBoss = e.Kind == EnemyKind.WerewolfBoss;
                bool isAlpha = e.Kind == EnemyKind.WerewolfAlpha || isWolfBoss;
                bool isHound = e.Kind == EnemyKind.PackHound;
                bool isExorcist = e.Kind == EnemyKind.Exorcist;
                bool isVarehim = e.Kind == EnemyKind.Varehim;
                bool isWolf = e.Kind == EnemyKind.Werewolf || isAlpha;

                // Varehim est totalement immunise aux Super Pouvoirs (Temps Ralenti, Gel Glacial, Invisibilite)
                float eDt = (isVarehim && varehimDt >= 0f) ? varehimDt : dt;

                if (!isVarehim && IsFreezeSuperActive())
                {
                    e.TelegraphTimer = 0f;
                    e.LungeActive = 0f;
                    ResetEnemyPatternState(e);
                    e.Sr.sortingOrder = Mathf.RoundToInt(-e.Pos.y * 100f);

                    bool waveReached = IsPositionReachedByFreezeWave(e.Pos);
                    if (!waveReached)
                    {
                        if (e.IceBlockSr != null && e.IceBlockSr.enabled)
                            e.IceBlockSr.enabled = false;
                        if (e.Go != null)
                            e.Go.transform.position = new Vector3(e.Pos.x, e.Pos.y, 0f);
                        TickEnemySpotlightRig(e, eDt, false, lightningReveal);
                        continue;
                    }

                    if (!e.FreezeWaveHit)
                    {
                        e.FreezeWaveHit = true;
                        e.FreezeAnimElapsed = 0f;
                        e.FreezeCrackJoltTimer = 0f;
                        _fx?.SpawnFrostCrystalImpact(e.Pos + Vector2.up * 0.45f, false);
                    }
                    e.FreezeAnimElapsed += Time.unscaledDeltaTime;
                    if (e.FreezeCrackJoltTimer > 0f)
                        e.FreezeCrackJoltTimer = Mathf.Max(0f, e.FreezeCrackJoltTimer - Time.unscaledDeltaTime);

                    bool cracking = IsFreezeCrackingPhase();
                    float crackT = cracking ? GetFreezeCrackProgress01() : 0f;
                    float jolt01 = e.FreezeCrackJoltTimer > 0f ? Mathf.Clamp01(e.FreezeCrackJoltTimer / FreezeCrackJoltDuration) : 0f;

                    Color frozenTint = new Color(0.64f, 0.90f, 1f, 1f);
                    float tintWhite = cracking ? (0.18f * crackT + 0.35f * jolt01) : 0f;
                    e.Sr.color = tintWhite > 0.001f ? Color.Lerp(frozenTint, Color.white, Mathf.Clamp01(tintWhite)) : frozenTint;

                    if (e.IceBlockSr != null)
                    {
                        Sprite targetIce = cracking ? GetIcePrisonCrackedSprite() : GetIcePrisonSprite();
                        if (e.IceBlockSr.sprite != targetIce)
                            e.IceBlockSr.sprite = targetIce;
                        e.IceBlockSr.enabled = true;
                        e.IceBlockSr.sortingOrder = e.Sr.sortingOrder + 2;

                        float baseScale = GetEnemyIceBlockBaseScale(e.Kind);
                        e.IceBlockSr.transform.localScale = EvaluateIceEruptionScale(e.FreezeAnimElapsed, baseScale);
                        e.IceBlockSr.flipX = e.Go != null ? (e.Go.GetInstanceID() & 1) != 0 : (i & 1) != 0;

                        if (jolt01 > 0.001f)
                        {
                            e.IceBlockSr.color = Color.Lerp(new Color(0.86f, 0.96f, 1f, 0.94f), Color.white, jolt01);
                        }
                        else if (cracking)
                        {
                            e.IceBlockSr.color = Color.Lerp(
                                new Color(0.84f, 0.96f, 1f, 0.92f),
                                new Color(0.94f, 0.99f, 1f, 0.97f),
                                0.45f * crackT);
                        }
                        else
                        {
                            float shimmer = 0.89f + 0.07f * Mathf.Sin(Time.unscaledTime * 2.6f + i * 1.3f);
                            e.IceBlockSr.color = new Color(0.86f, 0.97f, 1f, shimmer);
                        }
                    }

                    if (e.Go != null)
                    {
                        if (jolt01 > 0.001f)
                        {
                            float damped = jolt01 * jolt01 * Mathf.Sin(jolt01 * Mathf.PI * 2.5f);
                            float jx = e.FreezeCrackJoltDir * damped * (0.045f + 0.030f * crackT);
                            e.Go.transform.position = new Vector3(e.Pos.x + jx, e.Pos.y, 0f);
                        }
                        else
                        {
                            e.Go.transform.position = new Vector3(e.Pos.x, e.Pos.y, 0f);
                        }
                    }
                    TickEnemySpotlightRig(e, eDt, true, lightningReveal);
                    continue;
                }
                if (e.FreezeWaveHit || (e.IceBlockSr != null && e.IceBlockSr.enabled))
                {
                    e.FreezeWaveHit = false;
                    e.FreezeAnimElapsed = 0f;
                    e.FreezeCrackJoltTimer = 0f;
                    if (e.IceBlockSr != null)
                    {
                        e.IceBlockSr.enabled = false;
                        e.IceBlockSr.flipX = false;
                        e.IceBlockSr.transform.localScale = Vector3.one * GetEnemyIceBlockBaseScale(e.Kind);
                    }
                    if (e.Go != null)
                        e.Go.transform.position = new Vector3(e.Pos.x, e.Pos.y, 0f);
                }

                if (e.IsRetreating)
                {
                    float retreatSpd = GetBaseEnemySpeed(e.Kind, refPlayerSpd, threatTier, rank, bloodMoonFrenzy, survivalTime, isNgPlus);
                    if (UpdateEnemyRetreat(e, retreatSpd, eDt))
                    {
                        Destroy(e.Go);
                        _enemies.RemoveAt(i);
                    }
                    else
                    {
                        TickEnemySpotlightRig(e, eDt, false, lightningReveal);
                    }
                    continue;
                }

                float distToPlayer = Vector2.Distance(e.Pos, _playerPos);
                if (e.PendingRaidRetreat && e.LungeActive <= 0f && e.TelegraphTimer <= 0f && distToPlayer >= 5.5f)
                {
                    e.PendingRaidRetreat = false;
                    StartEnemyRetreat(e, false);
                    TickEnemySpotlightRig(e, eDt, false, lightningReveal);
                    continue;
                }
                bool isRanged = isElite || isExorcist;
                float engageDist = isRanged ? 20.0f : 18.5f;
                bool activelyChasingClose = (isVarehim || !IsPlayerInvisible()) && !IsPlayerInTree() && !IsEnemyTreeRetreating(e)
                    && (distToPlayer < engageDist || !IsEnemyOffScreen(e.Pos, 2.0f) || e.TelegraphTimer > 0f || e.LungeActive > 0f);

                bool preserveGuaranteedWolf = isWolf && !e.IsRaidUnit && !IsEnemyTreeRetreating(e)
                    && e.LifeLeft > 0f && activeWolvesCount <= 1;
                bool isExcessWolf = isWolf && !e.IsRaidUnit && !inMorganaDuel && !isTutorialMode && !permHunt && !bloodMoonFrenzy
                    && !IsEnemyTreeRetreating(e) && activeWolvesCount > maxAllowedWolves;
                bool keepWolfHunting = isWolf && !IsEnemyTreeRetreating(e) && !isExcessWolf
                    && (!e.IsRaidUnit || IsInquisitionRaidActive());

                e.LifeLeft -= eDt;

                if (keepWolfHunting)
                {
                    // Les loups-garous en chasse restent persistants et ne fuient / ne disparaissent jamais de nulle part
                    if (e.LifeLeft < 10f)
                        e.LifeLeft = 10f;
                }
                else if (isExcessWolf)
                {
                    // Un loup excedentaire continue de chasser tant qu'il est visible ou proche ; il ne disparait que loin hors ecran
                    bool farOffScreen = IsEnemyOffScreen(e.Pos, 4.5f) && distToPlayer > 26f;
                    if (!farOffScreen && e.LifeLeft < 2.5f)
                        e.LifeLeft = 2.5f;
                    else if (farOffScreen && e.LifeLeft > 2.5f)
                        e.LifeLeft = 2.5f;
                }
                else if (!e.IsRaidUnit && !permHunt && !activelyChasingClose)
                {
                    if (!isTutorialMode && (isHunter || isHound) && followersCount == 0 && e.LifeLeft > 2.5f) e.LifeLeft = 2.5f;
                }

                // Toujours garder au minimum un loup-garou actif en chasse
                if (preserveGuaranteedWolf && e.LifeLeft < 10f)
                    e.LifeLeft = 10f;

                // Un ennemi qui poursuit activement le joueur de pres ou attaque ne disparait jamais en plein milieu de la traque
                // (Varehim conserve sa duree stricte exacte)
                if (!isVarehim && (activelyChasingClose || e.TelegraphTimer > 0f || e.LungeActive > 0f) && e.LifeLeft < 1.5f)
                    e.LifeLeft = 1.5f;

                if (e.LifeLeft <= 0f)
                {
                    if (isWolf && !IsEnemyTreeRetreating(e))
                        activeWolvesCount = Math.Max(0, activeWolvesCount - 1);
                    if (isVarehim)
                    {
                        OnVarehimSurvived(e);
                        SpawnBurst(e.Pos + Vector2.up * 0.6f, 8, GameCatalog.Hex("#c026d3"));
                    }
                    bool alreadyFaded = e.Sr != null && e.Sr.color.a <= 0.05f;
                    if (IsEnemyOffScreen(e.Pos, 1.5f) || alreadyFaded)
                    {
                        if (!e.IsRaidUnit || isVarehim)
                            ShowEnemyRetreatToast(e.Kind);
                        Destroy(e.Go);
                        _enemies.RemoveAt(i);
                    }
                    else
                    {
                        // Au lieu de disparaitre d'un coup a l'ecran, l'ennemi fait demi-tour et quitte le campus
                        StartEnemyRetreat(e, !e.IsRaidUnit || isVarehim);
                        TickEnemySpotlightRig(e, eDt, false, lightningReveal);
                    }
                    continue;
                }

                // Etourdissement (apres Esquive Parfaite)
                if (e.StunTimer > 0f)
                {
                    e.StunTimer = Mathf.Max(0f, e.StunTimer - eDt);
                    e.TelegraphTimer = 0f;
                    e.LungeActive = 0f;
                    ResetEnemyPatternState(e);

                    float wobble = Mathf.Sin(Time.time * 28f) * 0.08f;
                    e.Go.transform.position = new Vector3(e.Pos.x + wobble, e.Pos.y, 0f);
                    e.Sr.sortingOrder = (isVarehim && IsAnySuperPowerActive()) ? 5598 : Mathf.RoundToInt(-e.Pos.y * 100f);
                    e.Sr.color = new Color(0.76f, 0.66f, 1f, 0.92f);
                    if (e.AuraSr != null)
                    {
                        e.AuraSr.transform.Rotate(0f, 0f, eDt * 45f);
                        e.AuraSr.sortingOrder = e.Sr.sortingOrder - 1;
                    }
                    TickEnemySpotlightRig(e, eDt, false, lightningReveal);
                    continue;
                }

                // Reaction universelle de tous les ennemis quand le joueur grimpe a un arbre ou qu'ils abandonnent
                if (IsEnemyTreeRetreating(e) || IsPlayerInTree())
                {
                    float baseSpdForTree = GetBaseEnemySpeed(e.Kind, refPlayerSpd, threatTier, rank, bloodMoonFrenzy, survivalTime, isNgPlus);
                    if (UpdateEnemyTreeBehavior(e, baseSpdForTree, 1f, eDt))
                    {
                        ResetEnemyPatternState(e);
                        TickEnemySpotlightRig(e, eDt, false, lightningReveal);
                        continue;
                    }
                }

                // Invisibilite : les ennemis perdent la trace du joueur et errent sans attaquer (sauf Varehim, immunise)
                if (!isVarehim && IsPlayerInvisible())
                {
                    float baseSpdInvis = GetBaseEnemySpeed(e.Kind, refPlayerSpd, threatTier, rank, bloodMoonFrenzy, survivalTime, isNgPlus);
                    UpdateEnemyInvisibleWander(e, i, baseSpdInvis, dt);
                    TickEnemySpotlightRig(e, dt, false, lightningReveal);
                    continue;
                }

                bool isRaidOrHunt = permHunt || IsInquisitionRaidActive() || e.IsRaidUnit;
                int targetPowerTier = CalcEnemyPatternPowerTier(
                    e.Kind, threatTier, rank, _currentNightPhase, isTutorialMode, survivalTime, isRaidOrHunt);
                UpdateEnemyVisualPowerTier(e, targetPowerTier, eDt);

                Vector2 toPlayer = _playerPos - e.Pos;
                float dist = toPlayer.magnitude;
                Vector2 dir = dist > 0.01f ? toPlayer / dist : Vector2.right;
                Vector2 moveDir = dir;

                float spd;
                bool hunterAiming = false;
                bool wolfLunging = false;
                bool wolfRecovering = false;
                bool exorcistCasting = false;
                bool houndSprinting = false;
                bool isDetouring = false;
                bool forceNav = e.NavForceTimer > 0f;

                if (isVarehim)
                {
                    // VAREHIM : predateur spectral calibre sur le Bat Dash, avec emergence depuis son portail demoniaque
                    float baseVarehimSpd = CrimsonBalance.CalcVarehimSpeed(_state, refPlayerSpd, bloodMoonFrenzy);
                    float spawnRamp;
                    if (VarehimSpawnRampSec <= 0.01f || e.AliveTime >= VarehimSpawnRampSec)
                    {
                        spawnRamp = 1.0f;
                    }
                    else if (e.AliveTime < 0.22f)
                    {
                        spawnRamp = Mathf.Lerp(0.06f, 0.22f, e.AliveTime / 0.22f);
                    }
                    else
                    {
                        float surgeT = (e.AliveTime - 0.22f) / (VarehimSpawnRampSec - 0.22f);
                        spawnRamp = Mathf.Lerp(0.22f, 1.0f, surgeT * surgeT * (3f - 2f * surgeT));
                    }
                    spd = baseVarehimSpd * spawnRamp;
                    Vector2 leadOffset = Vector2.ClampMagnitude(_playerVelocity * 0.20f, 2.2f);
                    Vector2 leadTarget = _playerPos + leadOffset;
                    Vector2 toLead = leadTarget - e.Pos;
                    Vector2 desiredDir = toLead.sqrMagnitude > 0.04f ? toLead.normalized : dir;
                    moveDir = ComputeSmartChaseDirection(e.Pos, desiredDir, _playerPos, true, 0.50f, forceNav, out isDetouring);
                    UpdateVarehimApproachHorn(e, dist, eDt);
                }
                else if (isHound)
                {
                    // LIMIER : rapide, contournement large vers la file de fideles et mortel au contact du joueur
                    float baseHoundSpd = CrimsonBalance.CalcAdaptiveHoundSpeed(refPlayerSpd, threatTier, rank, survivalTime, packSpeedBonus, isNgPlus);
                    if (e.AttackTimer > 0f)
                    {
                        // Phase de repli circulaire apres avoir disperse des fideles
                        e.AttackTimer = Mathf.Max(0f, e.AttackTimer - dt);
                        Vector2 away = -dir;
                        Vector2 tangent = new Vector2(-away.y, away.x);
                        moveDir = AvoidImmediateObstacle(e.Pos, (away * 0.65f + tangent * 0.75f).normalized, 0.50f);
                        spd = baseHoundSpd * 0.92f;
                    }
                    else
                    {
                        Vector2 targetPos = _playerPos;
                        bool targetIsPlayer = true;
                        if (_followers.Count > 0)
                        {
                            float bestD = float.MaxValue;
                            for (int fIdx = 0; fIdx < _followers.Count; fIdx++)
                            {
                                float fd = Vector2.Distance(e.Pos, _followers[fIdx].Pos);
                                if (fd < bestD)
                                {
                                    bestD = fd;
                                    targetPos = _followers[fIdx].Pos;
                                    targetIsPlayer = false;
                                }
                            }
                        }
                        Vector2 toTgt = targetPos - e.Pos;
                        float tgtDist = toTgt.magnitude;
                        Vector2 baseTgtDir = tgtDist > 0.01f ? toTgt / tgtDist : dir;
                        if (tgtDist > 3.2f)
                        {
                            float arcSign = (i % 2 == 0) ? 1f : -1f;
                            float arcBlend = Mathf.Clamp01((tgtDist - 3.2f) / 5.5f);
                            moveDir = RotateVec2(baseTgtDir, arcSign * 42f * arcBlend);
                        }
                        else
                        {
                            moveDir = baseTgtDir;
                        }
                        moveDir = ComputeSmartChaseDirection(e.Pos, moveDir, targetPos, targetIsPlayer, 0.50f, forceNav, out isDetouring);
                        houndSprinting = tgtDist < 8.5f;
                        spd = houndSprinting ? baseHoundSpd * (isNgPlus ? 1.15f : 1.12f) : baseHoundSpd;

                        // Collision avec la meute : disperse 1-2 fideles sans tuer le joueur
                        if (_followers.Count > 0 && tgtDist < 1.12f)
                        {
                            int countToScatter = (_followers.Count >= 4 && UnityEngine.Random.value < 0.65f) ? 2 : 1;
                            DisperseFollowersFromPack(countToScatter, targetPos);
                            e.AttackTimer = 2.6f * nightIntervalMult;
                        }
                    }
                }
                else if (isExorcist)
                {
                    // EXORCISTE DE ZONE : maintient mi-distance et alterne Eventail / Cercle Consacre / Chapelet
                    float baseExoSpd = CrimsonBalance.CalcAdaptiveExorcistSpeed(refPlayerSpd, threatTier, rank, survivalTime, packSpeedBonus, isNgPlus);
                    UpdateExorcistPendingBurst(e, dt);
                    if (e.TelegraphTimer > 0f)
                    {
                        e.TelegraphTimer -= dt;
                        exorcistCasting = true;
                        moveDir = dir;
                        spd = baseExoSpd * 0.14f;
                        if (e.TelegraphTimer <= 0f)
                        {
                            e.TelegraphTimer = 0f;
                            ExecuteExorcistPattern(e, dir, threatTier, _currentNightPhase, rank, nightIntervalMult);
                        }
                    }
                    else
                    {
                        e.AttackTimer -= dt;
                        bool hasExoLos = HasClearLineOfSight(e.Pos, _playerPos, 0.30f);
                        if (dist > 11.5f || (!hasExoLos && dist > 6.5f))
                        {
                            moveDir = ComputeSmartChaseDirection(e.Pos, dir, _playerPos, true, 0.50f, forceNav, out isDetouring);
                            spd = baseExoSpd;
                        }
                        else if (dist < 6.2f)
                        {
                            // Recule en biais pour rester a portee de sort
                            Vector2 tangent = new Vector2(-dir.y, dir.x);
                            moveDir = AvoidImmediateObstacle(e.Pos, (-dir * 0.65f + tangent * 0.60f).normalized, 0.50f);
                            spd = baseExoSpd * 0.85f;
                        }
                        else
                        {
                            Vector2 tangent = new Vector2(-dir.y, dir.x);
                            moveDir = AvoidImmediateObstacle(e.Pos, tangent, 0.50f);
                            spd = baseExoSpd * 0.62f;
                        }

                        bool canCastExo = e.AttackTimer <= 0f && e.PendingBurstShots <= 0 && dist < 15.5f && hasExoLos;
                        if (canCastExo)
                        {
                            StartExorcistCast(e, dir, threatTier, _currentNightPhase, rank);
                            exorcistCasting = true;
                            moveDir = dir;
                        }
                    }
                }
                else if (isHunter)
                {
                    float baseHunterSpd = (isTutorialMode && !isElite)
                        ? refPlayerSpd * GetTutorialHunterSpeedRatio(followersCount)
                        : CrimsonBalance.CalcAdaptiveHunterSpeed(refPlayerSpd, isElite, threatTier, rank, survivalTime, packSpeedBonus, isNgPlus);
                    spd = baseHunterSpd;

                    if (isElite)
                    {
                        UpdateElitePendingBurst(e, dt, dir, volleyTier);
                        if (e.TelegraphTimer > 0f)
                        {
                            hunterAiming = true;
                            spd = baseHunterSpd * 0.22f;
                            UpdateEliteTelegraph(e, dt, dir, dist, volleyTier, nightIntervalMult);
                            moveDir = e.LungeDir;
                        }
                        else
                        {
                            if (e.TelegraphSr != null) e.TelegraphSr.enabled = false;
                            HideEnemyAimLine(e);
                            e.AttackTimer -= dt;
                            bool hasShotLos = HasClearLineOfSight(e.Pos, _playerPos, 0.25f);
                            hunterAiming = dist < 13.5f && hasShotLos;

                            // Tireur d'elite : contourne les obstacles s'il n'a pas de ligne de vue, sinon maintient 8.5..13.5u
                            if (!hasShotLos || dist > 13.5f)
                            {
                                moveDir = ComputeSmartChaseDirection(e.Pos, dir, _playerPos, true, 0.50f, forceNav, out isDetouring);
                                spd = baseHunterSpd;
                            }
                            else
                            {
                                float strafeSign = (i % 2 == 0) ? 1f : -1f;
                                Vector2 tangent = new Vector2(-dir.y, dir.x) * strafeSign;
                                if (dist < 8.0f)
                                {
                                    moveDir = AvoidImmediateObstacle(e.Pos, (-dir * 0.78f + tangent * 0.45f).normalized, 0.50f);
                                    spd = baseHunterSpd * 0.92f;
                                }
                                else
                                {
                                    float radialBias = dist < 8.5f ? -0.25f : (dist > 12.8f ? 0.25f : 0f);
                                    moveDir = AvoidImmediateObstacle(e.Pos, (tangent * 0.90f + dir * radialBias).normalized, 0.50f);
                                    spd = baseHunterSpd * 0.78f;
                                }
                            }

                            if (e.AttackTimer <= 0f && e.PendingBurstShots <= 0 && dist < 14.5f && hasShotLos)
                            {
                                StartEliteAttackTelegraph(e, dir, volleyTier, nightIntervalMult);
                            }
                        }
                    }
                    else
                    {
                        UpdateHunterAttackPattern(
                            e, dt, baseHunterSpd, dir, dist,
                            threatTier, rank, _currentNightPhase, nightIntervalMult,
                            isTutorialMode, survivalTime, permHunt, forceNav,
                            out moveDir, out spd, out hunterAiming, out isDetouring);
                    }
                }
                else
                {
                    // LOUP-GAROU, ALPHA & BOSS LOUP-GAROU (+8% vitesse sous Lune de Sang "Frenesie", sur vitesse joueur hors Lune)
                    float baseWolfSpd = (isTutorialMode && !isAlpha && !isWolfBoss)
                        ? refPlayerSpd * GetTutorialWolfSpeedRatio(followersCount)
                        : CrimsonBalance.CalcAdaptiveWolfSpeed(refPlayerSpd, isAlpha, threatTier, rank, survivalTime, packSpeedBonus, isNgPlus);
                    if (isWolfBoss)
                    {
                        baseWolfSpd *= 1.06f;
                        if (!isNgPlus)
                            baseWolfSpd = CrimsonBalance.ApplyBaseModeWolfBossSpeedCap(baseWolfSpd, refPlayerSpd);
                    }
                    if (bloodMoonFrenzy) baseWolfSpd *= 1.08f;

                    if (e.LungeActive > 0f)
                    {
                        e.LungeActive -= dt;
                        wolfLunging = true;
                        float leapSpeedMult = isTutorialMode
                            ? 1.12f
                            : CrimsonBalance.CalcWolfLeapSpeedMult(isAlpha, survivalTime, isNgPlus) * (isWolfBoss ? (isNgPlus ? 1.12f : 1.08f) : 1.0f);
                        spd = baseWolfSpd * leapSpeedMult;
                        moveDir = e.LungeDir;
                        if (e.TelegraphSr != null) e.TelegraphSr.enabled = false;
                        if (e.LungeActive <= 0f)
                        {
                            OnWolfLeapFinished(e, dir, isWolfBoss, isAlpha, isTutorialMode, threatTier);
                        }
                    }
                    else if (e.TelegraphTimer > 0f)
                    {
                        spd = baseWolfSpd * 0.12f;
                        UpdateWolfTelegraph(e, dt, dir, isWolfBoss, isAlpha, isTutorialMode);
                        moveDir = e.LungeDir;
                    }
                    else if (e.CueTimer > 0f)
                    {
                        // Courte pause de recuperation apres un bond d'Alpha
                        e.CueTimer = Mathf.Max(0f, e.CueTimer - dt);
                        wolfRecovering = true;
                        spd = baseWolfSpd * 0.25f;
                        moveDir = e.LungeDir.sqrMagnitude > 0.01f ? e.LungeDir : dir;
                        if (e.TelegraphSr != null) e.TelegraphSr.enabled = false;
                    }
                    else
                    {
                        if (e.TelegraphSr != null) e.TelegraphSr.enabled = false;
                        spd = baseWolfSpd;
                        // Si un loup lent se retrouve loin hors ecran, il rattrape dans l'ombre puis reprend sa vitesse normale a l'approche
                        if (dist > 19f && IsEnemyOffScreen(e.Pos, 1.5f))
                            spd = Mathf.Max(spd, refPlayerSpd * (isTutorialMode ? 0.78f : (isNgPlus ? 1.05f : 0.95f)));

                        // Poursuite directe prioritaire (leger angle de flanc uniquement pour les loups supplementaires a bonne distance)
                        Vector2 desiredDir = dir;
                        bool isLeadWolf = (e == closestActiveWolf) || activeWolvesCount <= 1;
                        if (isLeadWolf)
                        {
                            if (dist > 4.0f && _playerVelocity.sqrMagnitude > 0.25f)
                            {
                                Vector2 leadTarget = _playerPos + _playerVelocity * 0.22f;
                                Vector2 toLead = leadTarget - e.Pos;
                                if (toLead.sqrMagnitude > 0.01f)
                                    desiredDir = toLead.normalized;
                            }
                        }
                        else
                        {
                            wolfFlankSlotCounter++;
                            float flankDeg = GetFlankSlotAngleDeg(wolfFlankSlotCounter, enragedPack);
                            if (dist > 5.5f && Mathf.Abs(flankDeg) > 0.5f)
                            {
                                float blend = Mathf.Clamp01((dist - 5.5f) / 4.5f);
                                float flankRadius = Mathf.Clamp(dist * 0.20f, 0f, 2.0f) * blend;
                                Vector2 flankOffset = RotateVec2(-dir, flankDeg) * flankRadius;
                                Vector2 toFlank = (_playerPos + flankOffset) - e.Pos;
                                if (toFlank.sqrMagnitude > 0.01f)
                                    desiredDir = toFlank.normalized;
                            }
                        }

                        moveDir = ComputeSmartChaseDirection(e.Pos, desiredDir, _playerPos, true, 0.50f, forceNav, out isDetouring);

                        e.LungeTimer -= dt;
                        float leapTriggerDist = isWolfBoss ? 13.2f : 11.5f;
                        bool allowWolfLeap = !isTutorialMode || CanTutorialWolfLeap();
                        if (allowWolfLeap && e.LungeTimer <= 0f && dist < leapTriggerDist && activeWolfLungers < maxSimultaneousWolfLungers
                            && !isDetouring && HasClearLineOfSight(e.Pos, _playerPos, 0.50f))
                        {
                            StartWolfAttackPattern(e, dir, isWolfBoss, isAlpha, isTutorialMode, threatTier, survivalTime, activeWolfLungers);
                            activeWolfLungers++;
                        }
                    }
                }

                // Repulsion legere entre ennemis (rayon 2.4u) pour eviter l'empilement et former une tenaille
                // Reduite lors d'un contournement d'obstacle ou a l'approche pour ne jamais ecarter un loup du joueur
                if (!isVarehim && !wolfLunging && !wolfRecovering && e.TelegraphTimer <= 0f && !forceNav)
                {
                    Vector2 sep = ComputeEnemySeparation(i, e.Pos);
                    if (sep.sqrMagnitude > 0.0001f)
                    {
                        float sepWeight = isDetouring
                            ? 0.18f
                            : (isWolf ? (dist < 4.0f ? 0.22f : 0.35f) : 0.55f);
                        Vector2 combined = moveDir + sep * sepWeight;
                        if (combined.sqrMagnitude > 0.001f)
                        {
                            Vector2 candDir = combined.normalized;
                            if (!isWolf || Vector2.Dot(candDir, moveDir) > 0.55f)
                            {
                                Vector2 probe = e.Pos + candDir * 0.90f;
                                if (!IsPointBlocked(probe.x, probe.y, 0.50f))
                                    moveDir = candDir;
                            }
                        }
                    }
                }

                // Rush sur l'Autel : pendant les 0.65s de canalisation, les ennemis proches accelerent (+18%) (desactive en tutoriel)
                bool isAltarRushing = !isTutorialMode && altarRush && dist < 20f;
                float rushMult = isAltarRushing ? 1.18f : 1.0f;
                float enemySlow = rushMult;

                // Teinte visuelle de frenesie / rush sur l'Autel / agitation meute / Varehim
                if (isVarehim)
                    e.Sr.color = Color.Lerp(Color.white, new Color(1f, 0.84f, 0.92f, 1f), 0.10f + 0.10f * Mathf.Sin(Time.time * 12f));
                else if (isAltarRushing)
                    e.Sr.color = Color.Lerp(Color.white, new Color(1f, 0.52f, 0.58f, 1f), 0.55f + 0.35f * Mathf.Sin(Time.time * 18f));
                else if (isWolf && bloodMoonFrenzy)
                    e.Sr.color = Color.Lerp(Color.white, new Color(1f, 0.66f, 0.68f, 1f), 0.38f + 0.25f * Mathf.Sin(Time.time * 9f));
                else if (packSpeedBonus >= 0.05f)
                {
                    float packAgitation = Mathf.Clamp01((packSpeedBonus - 0.05f) / 0.07f);
                    float tintStrength = Mathf.Lerp(0.16f, 0.36f, packAgitation) + 0.08f * Mathf.Sin(Time.time * 7.5f + i);
                    e.Sr.color = Color.Lerp(Color.white, new Color(1f, 0.58f, 0.54f, 1f), Mathf.Clamp01(tintStrength));
                }
                else
                    e.Sr.color = Color.white;

                if (!isVarehim && slowMoActive)
                    e.Sr.color = Color.Lerp(e.Sr.color, new Color(1.0f, 0.88f, 0.52f, 1f), 0.40f);

                Vector2 prevEnemyPos = e.Pos;
                MoveEnemyWithSmartSlide(ref e.Pos, moveDir, spd * enemySlow, eDt, 0.50f, !wolfLunging, out _);
                UpdateEnemyStuckTracker(e, prevEnemyPos, spd * enemySlow, eDt, !wolfLunging && !wolfRecovering && e.TelegraphTimer <= 0f);

                EnforceAltarSanctuaryBarrier(e, moveDir, spd * enemySlow, eDt, ref wolfLunging);

                e.WalkTimer += eDt * (isVarehim ? 18f : (isHound ? 15f : (isHunter || isExorcist ? 9.5f : 12f)));
                int frame = Mathf.FloorToInt(e.WalkTimer) % 4;

                e.Go.transform.position = new Vector3(e.Pos.x, e.Pos.y, 0f);
                e.Sr.sortingOrder = (isVarehim && IsAnySuperPowerActive()) ? 5598 : Mathf.RoundToInt(-e.Pos.y * 100f);

                if (isVarehim)
                    e.Sr.sprite = PixelSpriteFactory.GetVarehimSprite(frame);
                else if (isHound)
                    e.Sr.sprite = PixelSpriteFactory.GetPackHoundSprite(frame, houndSprinting);
                else if (isExorcist)
                {
                    int exoFrame = exorcistCasting
                        ? Mathf.Clamp(Mathf.FloorToInt((1f - Mathf.Clamp01(e.TelegraphTimer / 0.55f)) * 4f), 0, 3)
                        : frame;
                    e.Sr.sprite = PixelSpriteFactory.GetExorcistSprite(exoFrame, exorcistCasting, e.VisualPowerTier);
                }
                else if (isElite)
                    e.Sr.sprite = PixelSpriteFactory.GetHunterEliteSprite(frame, hunterAiming, e.VisualPowerTier);
                else if (isHunter)
                    e.Sr.sprite = PixelSpriteFactory.GetHunterSprite(frame, hunterAiming, e.VisualPowerTier);
                else if (isWolfBoss)
                    e.Sr.sprite = BossMysterySpriteAtlas.GetBossSprite(1, frame, wolfLunging || e.TelegraphTimer > 0f);
                else if (isAlpha)
                    e.Sr.sprite = PixelSpriteFactory.GetWerewolfAlphaSprite(frame, wolfLunging, e.VisualPowerTier);
                else
                    e.Sr.sprite = wolfLunging
                        ? PixelSpriteFactory.GetWerewolfLungeSprite(frame, e.VisualPowerTier)
                        : PixelSpriteFactory.GetWerewolfSprite(frame, false, e.VisualPowerTier);

                e.Sr.flipX = moveDir.x < -0.1f;

                if (e.AuraSr != null)
                {
                    e.AuraSr.transform.Rotate(0f, 0f, eDt * 48f);
                    e.AuraSr.sortingOrder = e.Sr.sortingOrder - 1;
                    float auraPulse = 1.05f + Mathf.Sin(Time.time * 6f) * 0.12f;
                    e.AuraSr.transform.localScale = Vector3.one * auraPulse;
                }

                if ((isVarehim && e.AliveTime >= 0.34f) || wolfLunging || houndSprinting)
                {
                    e.AfterimageTimer += eDt;
                    float afterInterval = isVarehim ? 0.045f : (houndSprinting ? 0.09f : 0.06f);
                    if (e.AfterimageTimer >= afterInterval)
                    {
                        e.AfterimageTimer = 0f;
                        Color afterCol = isVarehim
                            ? new Color(0.68f, 0.10f, 0.42f, 0.56f)
                            : (isHound
                                ? new Color(0.64f, 0.90f, 0.21f, 0.44f)
                                : (isAlpha
                                    ? new Color(0.95f, 0.14f, 0.28f, 0.58f)
                                    : new Color(0.98f, 0.36f, 0.14f, 0.52f)));
                        _fx?.SpawnAfterimage(
                            e.Sr.sprite,
                            e.Go.transform.position,
                            e.Sr.flipX,
                            afterCol,
                            isVarehim ? 0.24f : 0.20f,
                            e.Sr.sortingOrder - 2);
                    }
                }

                if (!isVarehim && slowMoActive && e.Sr != null && e.Sr.sprite != null)
                {
                    if (e.LungeActive > 0f ? emitEnemyChronoFast : emitEnemyChronoNormal)
                        _fx?.SpawnChronoGhostTrail(e.Sr.sprite, e.Go.transform.position, e.Sr.flipX, false);
                }

                if (isVarehim)
                {
                    int runeFrame = Mathf.FloorToInt(Time.time * 10f) % 8;
                    e.AlertRingSr.sprite = PixelSpriteFactory.GetVarehimRunicCircleSprite(runeFrame);
                    float runePulse = 1.02f + Mathf.Sin(Time.time * 4.6f) * 0.045f;
                    e.AlertRingSr.transform.localScale = Vector3.one * runePulse;
                }
                else
                {
                    float pulse = (isAlpha || isElite ? 1.40f : 1.25f) + Mathf.Sin(Time.time * 8f) * 0.15f;
                    e.AlertRingSr.transform.localScale = Vector3.one * pulse;
                }
                TickEnemySpotlightRig(e, eDt, false, lightningReveal);
                if (isVarehim && e.HasVarehimPortal && e.AliveTime <= VarehimSpawnRampSec + 0.06f)
                    ApplyVarehimEmergenceVisual(e);

                float hitRadius = GetEnemyContactRadius(e.Kind, _dashInvulnTimer > 0f);
                Vector2 playerDelta = _playerVelocity * eDt;
                Vector2 prevPlayerPos = playerDelta.sqrMagnitude <= 16f ? (_playerPos - playerDelta) : _playerPos;
                float contactDistSq = DistPointToSegmentSq(Vector2.zero, prevEnemyPos - prevPlayerPos, e.Pos - _playerPos);
                if (contactDistSq < hitRadius * hitRadius)
                {
                    if (HasPostTreeDropInvuln())
                    {
                        continue;
                    }
                    else if (IsPlayerInAltarSanctuary())
                    {
                        Vector2 pushDir = (e.Pos - WorldConfig.AltarPos).sqrMagnitude > 0.001f
                            ? (e.Pos - WorldConfig.AltarPos).normalized
                            : Vector2.up;
                        e.Pos = WorldConfig.AltarPos + pushDir * (AltarEnemyBarrierRadius + 0.25f);
                        TriggerAltarSanctuaryRepelFx(WorldConfig.AltarPos + pushDir * WorldConfig.AltarSanctuaryRadius, false);
                    }
                    else if (_dashInvulnTimer > 0f)
                    {
                        TriggerPerfectDodge(e.Pos + Vector2.up * 0.5f, e);
                    }
                    else if (IsGodModeActive())
                    {
                        TriggerGodModeBlockFx(e.Pos + Vector2.up * 0.5f);
                    }
                    else
                    {
                        TriggerDeath(e.Kind, "melee", null, e.Pos);
                        return;
                    }
                }
            }

            UpdateProjectiles(dt);
            UpdateEnemyAttackHazards(dt);
        }
    }
}
