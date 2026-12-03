using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private void UpdateActiveEnemies(float dt, int followersCount, int threatTier)
        {
            float refPlayerSpd = CrimsonBalance.CalcPlayerSpeedWithoutBloodMoon(_state);
            float survivalTime = _state != null ? Mathf.Max(0f, _state.runSurvivalTimeSec) : 0f;
            int rank = CrimsonBalance.CalcVampireRank(_state);
            float nightIntervalMult = GetNightAttackIntervalMult() * CrimsonBalance.CalcRankEnemyAttackIntervalMult(rank);
            int volleyTier = Math.Max(threatTier, rank + 1);
            bool altarRush = IsChannelingAltarSacrifice();
            bool bloodMoonFrenzy = _state != null && _state.moonTimeLeft > 0f && !_state.eternalNightAchieved;
            bool permHunt = CrimsonBalance.HasPact(_state, BloodPactFlags.PermanentHunt);
            bool enragedPack = CrimsonBalance.HasPact(_state, BloodPactFlags.NoShield);

            int activeWolfLungers = 0;
            for (int k = 0; k < _enemies.Count; k++)
            {
                EnemyKind ek = _enemies[k].Kind;
                if (ek == EnemyKind.Werewolf || ek == EnemyKind.WerewolfAlpha)
                {
                    if (_enemies[k].TelegraphTimer > 0f || _enemies[k].LungeActive > 0f)
                        activeWolfLungers++;
                }
            }
            int maxSimultaneousWolfLungers = CrimsonBalance.CalcMaxSimultaneousWolfLeaps(survivalTime);

            for (int i = _enemies.Count - 1; i >= 0; i--)
            {
                EnemyEntity e = _enemies[i];
                bool isHunter = e.Kind == EnemyKind.Hunter || e.Kind == EnemyKind.HunterElite;
                bool isElite = e.Kind == EnemyKind.HunterElite;
                bool isAlpha = e.Kind == EnemyKind.WerewolfAlpha;
                bool isHound = e.Kind == EnemyKind.PackHound;
                bool isExorcist = e.Kind == EnemyKind.Exorcist;
                bool isWolf = e.Kind == EnemyKind.Werewolf || isAlpha;

                if (e.IsRetreating)
                {
                    float retreatSpd = GetBaseEnemySpeed(e.Kind, refPlayerSpd, threatTier, rank, bloodMoonFrenzy, survivalTime);
                    if (UpdateEnemyRetreat(e, retreatSpd, dt))
                    {
                        Destroy(e.Go);
                        _enemies.RemoveAt(i);
                    }
                    continue;
                }

                float distToPlayer = Vector2.Distance(e.Pos, _playerPos);
                bool isRanged = isElite || isExorcist;
                float engageDist = isRanged ? 15.5f : 13.5f;
                bool activelyChasingClose = !IsPlayerInvisible() && !IsPlayerInTree() && !IsEnemyTreeRetreating(e)
                    && (distToPlayer < engageDist || e.TelegraphTimer > 0f || e.LungeActive > 0f);

                e.LifeLeft -= dt;

                if (!e.IsRaidUnit && !permHunt && !activelyChasingClose)
                {
                    if ((isHunter || isHound) && followersCount == 0 && e.LifeLeft > 2.5f) e.LifeLeft = 2.5f;
                    if (isWolf && threatTier <= 0 && !bloodMoonFrenzy && e.LifeLeft > 2.5f) e.LifeLeft = 2.5f;
                }

                // Un ennemi qui poursuit activement le joueur de pres ou attaque ne disparait jamais en plein milieu de la traque
                if (activelyChasingClose && e.LifeLeft < 1.5f)
                    e.LifeLeft = 1.5f;

                if (e.LifeLeft <= 0f)
                {
                    bool alreadyFaded = e.Sr != null && e.Sr.color.a <= 0.05f;
                    if (IsEnemyOffScreen(e.Pos, 1.5f) || alreadyFaded)
                    {
                        if (!e.IsRaidUnit)
                            ShowEnemyRetreatToast(e.Kind);
                        Destroy(e.Go);
                        _enemies.RemoveAt(i);
                    }
                    else
                    {
                        // Au lieu de disparaitre d'un coup a l'ecran, l'ennemi fait demi-tour et quitte le campus
                        StartEnemyRetreat(e, !e.IsRaidUnit);
                    }
                    continue;
                }

                // Etourdissement (apres Esquive Parfaite)
                if (e.StunTimer > 0f)
                {
                    e.StunTimer = Mathf.Max(0f, e.StunTimer - dt);
                    e.TelegraphTimer = 0f;
                    e.LungeActive = 0f;
                    if (e.TelegraphSr != null) e.TelegraphSr.enabled = false;

                    float wobble = Mathf.Sin(Time.time * 28f) * 0.08f;
                    e.Go.transform.position = new Vector3(e.Pos.x + wobble, e.Pos.y, 0f);
                    e.Sr.sortingOrder = Mathf.RoundToInt(-e.Pos.y * 100f);
                    e.Sr.color = new Color(0.76f, 0.66f, 1f, 0.92f);
                    if (e.AuraSr != null)
                    {
                        e.AuraSr.transform.Rotate(0f, 0f, dt * 45f);
                        e.AuraSr.sortingOrder = e.Sr.sortingOrder - 1;
                    }
                    continue;
                }

                // Reaction universelle de tous les ennemis quand le joueur grimpe a un arbre ou qu'ils abandonnent
                if (IsEnemyTreeRetreating(e) || IsPlayerInTree())
                {
                    float baseSpdForTree = GetBaseEnemySpeed(e.Kind, refPlayerSpd, threatTier, rank, bloodMoonFrenzy, survivalTime);
                    if (UpdateEnemyTreeBehavior(e, baseSpdForTree, 1f, dt))
                        continue;
                }

                // Invisibilite : les ennemis perdent la trace du joueur et errent sans attaquer
                if (IsPlayerInvisible())
                {
                    float baseSpdInvis = GetBaseEnemySpeed(e.Kind, refPlayerSpd, threatTier, rank, bloodMoonFrenzy, survivalTime);
                    UpdateEnemyInvisibleWander(e, i, baseSpdInvis, dt);
                    continue;
                }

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

                if (isHound)
                {
                    // LIMIER : rapide, contournement large vers la file de fideles et mortel au contact du joueur
                    float baseHoundSpd = CrimsonBalance.CalcAdaptiveHoundSpeed(refPlayerSpd, threatTier, rank, survivalTime);
                    if (e.AttackTimer > 0f)
                    {
                        // Phase de repli circulaire apres avoir disperse des fideles
                        e.AttackTimer = Mathf.Max(0f, e.AttackTimer - dt);
                        Vector2 away = -dir;
                        Vector2 tangent = new Vector2(-away.y, away.x);
                        moveDir = (away * 0.65f + tangent * 0.75f).normalized;
                        spd = baseHoundSpd * 0.92f;
                    }
                    else
                    {
                        Vector2 targetPos = _playerPos;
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
                        houndSprinting = tgtDist < 8.5f;
                        spd = houndSprinting ? baseHoundSpd * 1.15f : baseHoundSpd;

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
                    // EXORCISTE DE ZONE : maintient mi-distance et jette de l'eau benite vers le joueur
                    float baseExoSpd = CrimsonBalance.CalcAdaptiveExorcistSpeed(refPlayerSpd, threatTier, rank, survivalTime);
                    if (e.TelegraphTimer > 0f)
                    {
                        e.TelegraphTimer -= dt;
                        exorcistCasting = true;
                        moveDir = dir;
                        spd = baseExoSpd * 0.14f;
                        if (e.TelegraphTimer <= 0f)
                        {
                            Vector2 castPos = ChooseExorcistZoneTarget();
                            SpawnHolyWaterZone(castPos, 2.55f, e.Pos);
                            e.AttackTimer = Mathf.Max(2.8f, 5.2f * nightIntervalMult);
                            _audio?.Play("pulse");
                        }
                    }
                    else
                    {
                        e.AttackTimer -= dt;
                        if (dist < 6.2f)
                        {
                            // Recule en biais pour rester a portee de sort
                            Vector2 tangent = new Vector2(-dir.y, dir.x);
                            moveDir = (-dir * 0.65f + tangent * 0.60f).normalized;
                            spd = baseExoSpd * 0.85f;
                        }
                        else if (dist > 11.5f)
                        {
                            moveDir = dir;
                            spd = baseExoSpd;
                        }
                        else
                        {
                            Vector2 tangent = new Vector2(-dir.y, dir.x);
                            moveDir = tangent;
                            spd = baseExoSpd * 0.62f;
                        }

                        if (e.AttackTimer <= 0f && dist < 15.5f)
                        {
                            e.TelegraphTimer = 0.55f;
                            exorcistCasting = true;
                            moveDir = dir;
                            _fx?.SpawnEnemyCue(e.Pos + Vector2.up * 0.7f, dir, true);
                        }
                    }
                }
                else if (isHunter)
                {
                    float baseHunterSpd = CrimsonBalance.CalcAdaptiveHunterSpeed(refPlayerSpd, isElite, threatTier, rank, survivalTime);
                    spd = baseHunterSpd;

                    if (isElite)
                    {
                        if (e.TelegraphTimer > 0f)
                        {
                            e.TelegraphTimer -= dt;
                            hunterAiming = true;
                            moveDir = e.LungeDir;
                            spd = baseHunterSpd * 0.22f;
                            if (e.TelegraphSr != null)
                            {
                                e.TelegraphSr.enabled = true;
                                e.TelegraphSr.transform.localPosition = new Vector3(e.LungeDir.x * 1.15f, e.LungeDir.y * 1.15f + 0.4f, 0f);
                                float ang = Mathf.Atan2(e.LungeDir.y, e.LungeDir.x) * Mathf.Rad2Deg;
                                e.TelegraphSr.transform.rotation = Quaternion.Euler(0f, 0f, ang);
                                float fanBoost = volleyTier >= 5 ? 1.25f : (volleyTier == 4 ? 1.12f : 1.0f);
                                float tp = (0.85f + 0.25f * Mathf.Sin(Time.time * 26f)) * fanBoost;
                                e.TelegraphSr.transform.localScale = Vector3.one * tp;
                            }
                            if (e.TelegraphTimer <= 0f)
                            {
                                if (e.TelegraphSr != null) e.TelegraphSr.enabled = false;
                                FireInquisitorVolley(e.Pos + Vector2.up * 0.55f, e.LungeDir, volleyTier);
                                e.AttackTimer = Mathf.Max(1.75f, 3.8f * nightIntervalMult);
                            }
                        }
                        else
                        {
                            if (e.TelegraphSr != null) e.TelegraphSr.enabled = false;
                            e.AttackTimer -= dt;
                            hunterAiming = dist < 13.5f;

                            // Tireur d'elite : maintient une portee de 8.5..13.5u (recule si < 8.0u, strafe a portee)
                            float strafeSign = (i % 2 == 0) ? 1f : -1f;
                            Vector2 tangent = new Vector2(-dir.y, dir.x) * strafeSign;
                            if (dist < 8.0f)
                            {
                                moveDir = (-dir * 0.78f + tangent * 0.45f).normalized;
                                spd = baseHunterSpd * 0.92f;
                            }
                            else if (dist <= 13.5f)
                            {
                                float radialBias = dist < 8.5f ? -0.25f : (dist > 12.8f ? 0.25f : 0f);
                                moveDir = (tangent * 0.90f + dir * radialBias).normalized;
                                spd = baseHunterSpd * 0.78f;
                            }
                            else
                            {
                                moveDir = dir;
                                spd = baseHunterSpd;
                            }

                            if (e.AttackTimer <= 0f && dist < 14.5f)
                            {
                                e.TelegraphTimer = Mathf.Max(0.38f, 0.55f * Mathf.Lerp(1f, nightIntervalMult, 0.5f));
                                e.LungeDir = dir;
                                if (e.TelegraphSr != null) e.TelegraphSr.enabled = true;
                                _fx?.SpawnEnemyCue(e.Pos + Vector2.up * 0.6f, e.LungeDir, true);
                            }
                        }
                    }
                    else
                    {
                        // Chasseur tactique : anticipe la trajectoire du joueur (_playerPos + _playerVelocity * 0.65f)
                        Vector2 leadTarget = _playerPos + _playerVelocity * 0.65f;
                        Vector2 toLead = leadTarget - e.Pos;
                        if (toLead.sqrMagnitude > 0.01f)
                            moveDir = toLead.normalized;

                        hunterAiming = dist < 8.5f;
                        if (hunterAiming)
                        {
                            e.CueTimer -= dt;
                            if (e.CueTimer <= 0f)
                            {
                                e.CueTimer = 1.05f;
                                _fx?.SpawnEnemyCue(e.Pos + Vector2.up * 0.6f, dir, true);
                            }
                        }
                        else
                        {
                            e.CueTimer = Mathf.Min(e.CueTimer, 0.2f);
                        }
                    }
                }
                else
                {
                    // LOUP-GAROU & ALPHA (+8% vitesse sous Lune de Sang "Frenesie", sur vitesse joueur hors Lune)
                    float baseWolfSpd = CrimsonBalance.CalcAdaptiveWolfSpeed(refPlayerSpd, isAlpha, threatTier, rank, survivalTime);
                    if (bloodMoonFrenzy) baseWolfSpd *= 1.08f;

                    if (e.LungeActive > 0f)
                    {
                        e.LungeActive -= dt;
                        wolfLunging = true;
                        spd = baseWolfSpd * CrimsonBalance.CalcWolfLeapSpeedMult(isAlpha, survivalTime);
                        moveDir = e.LungeDir;
                        if (e.TelegraphSr != null) e.TelegraphSr.enabled = false;
                        if (e.LungeActive <= 0f)
                        {
                            e.LungeActive = 0f;
                            if (isAlpha) e.CueTimer = 0.35f;
                        }
                    }
                    else if (e.TelegraphTimer > 0f)
                    {
                        e.TelegraphTimer -= dt;
                        spd = baseWolfSpd * 0.12f;
                        moveDir = e.LungeDir;
                        if (e.TelegraphSr != null)
                        {
                            e.TelegraphSr.enabled = true;
                            e.TelegraphSr.transform.localPosition = new Vector3(e.LungeDir.x * 1.25f, e.LungeDir.y * 1.25f + 0.3f, 0f);
                            float ang = Mathf.Atan2(e.LungeDir.y, e.LungeDir.x) * Mathf.Rad2Deg;
                            e.TelegraphSr.transform.rotation = Quaternion.Euler(0f, 0f, ang);
                            float tp = 0.95f + 0.25f * Mathf.Sin(Time.time * 30f);
                            e.TelegraphSr.transform.localScale = Vector3.one * tp;
                        }
                        if (e.TelegraphTimer <= 0f)
                        {
                            if (e.TelegraphSr != null) e.TelegraphSr.enabled = false;
                            e.LungeActive = isAlpha ? 0.70f : 0.55f;
                            e.AfterimageTimer = 0f;
                            _fx?.SpawnEnemyCue(e.Pos + e.LungeDir * 0.7f, e.LungeDir, false);
                        }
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

                        // Encerclement par flanc (angle par slot, fondu vers poursuite directe sous 3.6u)
                        float flankDeg = GetFlankSlotAngleDeg(i, enragedPack);
                        if (dist > 3.6f && Mathf.Abs(flankDeg) > 0.5f)
                        {
                            float blend = Mathf.Clamp01((dist - 3.6f) / 3.4f);
                            float flankRadius = Mathf.Clamp(dist * 0.45f, 0f, 4.8f) * blend;
                            Vector2 flankOffset = RotateVec2(-dir, flankDeg) * flankRadius;
                            Vector2 toFlank = (_playerPos + flankOffset) - e.Pos;
                            if (toFlank.sqrMagnitude > 0.01f)
                                moveDir = toFlank.normalized;
                        }

                        e.LungeTimer -= dt;
                        if (e.LungeTimer <= 0f && dist < 11.5f && activeWolfLungers < maxSimultaneousWolfLungers)
                        {
                            float leapCd = CrimsonBalance.CalcWolfLeapCooldownSec(survivalTime);
                            e.LungeTimer = isAlpha ? Mathf.Max(2.6f, leapCd * 0.90f) : leapCd;
                            e.TelegraphTimer = CrimsonBalance.CalcWolfLeapTelegraphSec(survivalTime);
                            e.LungeDir = dir;
                            activeWolfLungers++;
                            if (e.TelegraphSr != null) e.TelegraphSr.enabled = true;
                            _fx?.SpawnEnemyCue(e.Pos + e.LungeDir * 0.5f, e.LungeDir, false);
                        }
                    }
                }

                // Repulsion legere entre ennemis (rayon 2.4u) pour eviter l'empilement et former une tenaille
                if (!wolfLunging && !wolfRecovering && e.TelegraphTimer <= 0f)
                {
                    Vector2 sep = ComputeEnemySeparation(i, e.Pos);
                    if (sep.sqrMagnitude > 0.0001f)
                    {
                        Vector2 combined = moveDir + sep * 0.65f;
                        if (combined.sqrMagnitude > 0.001f)
                            moveDir = combined.normalized;
                    }
                }

                // Rush sur l'Autel : pendant les 0.65s de canalisation, les ennemis proches accelerent (+18%)
                bool isAltarRushing = altarRush && dist < 20f;
                float rushMult = isAltarRushing ? 1.18f : 1.0f;
                float enemySlow = rushMult;

                // Teinte visuelle de frenesie / rush sur l'Autel
                if (isAltarRushing)
                    e.Sr.color = Color.Lerp(Color.white, new Color(1f, 0.52f, 0.58f, 1f), 0.55f + 0.35f * Mathf.Sin(Time.time * 18f));
                else if (isWolf && bloodMoonFrenzy)
                    e.Sr.color = Color.Lerp(Color.white, new Color(1f, 0.66f, 0.68f, 1f), 0.38f + 0.25f * Mathf.Sin(Time.time * 9f));
                else
                    e.Sr.color = Color.white;

                Vector2 prevEnemyPos = e.Pos;
                float nx = e.Pos.x + moveDir.x * spd * enemySlow * dt;
                float ny = e.Pos.y + moveDir.y * spd * enemySlow * dt;
                bool movedX = false;
                bool movedY = false;

                if (!IsPointBlocked(nx, e.Pos.y, 0.5f)) { e.Pos.x = nx; movedX = true; }
                if (!IsPointBlocked(e.Pos.x, ny, 0.5f)) { e.Pos.y = ny; movedY = true; }

                if (!wolfLunging)
                {
                    if (!movedX && Mathf.Abs(moveDir.x) > 0.2f)
                    {
                        float slideY = e.Pos.y + (moveDir.y >= 0 ? 1f : -1f) * spd * enemySlow * dt;
                        if (!IsPointBlocked(e.Pos.x, slideY, 0.5f)) e.Pos.y = slideY;
                    }
                    if (!movedY && Mathf.Abs(moveDir.y) > 0.2f)
                    {
                        float slideX = e.Pos.x + (moveDir.x >= 0 ? 1f : -1f) * spd * enemySlow * dt;
                        if (!IsPointBlocked(slideX, e.Pos.y, 0.5f)) e.Pos.x = slideX;
                    }
                }

                EnforceAltarSanctuaryBarrier(e, moveDir, spd * enemySlow, dt, ref wolfLunging);

                e.WalkTimer += dt * (isHound ? 15f : (isHunter || isExorcist ? 9.5f : 12f));
                int frame = Mathf.FloorToInt(e.WalkTimer) % 4;

                e.Go.transform.position = new Vector3(e.Pos.x, e.Pos.y, 0f);
                e.Sr.sortingOrder = Mathf.RoundToInt(-e.Pos.y * 100f);

                if (isHound)
                    e.Sr.sprite = PixelSpriteFactory.GetPackHoundSprite(frame, houndSprinting);
                else if (isExorcist)
                {
                    int exoFrame = exorcistCasting
                        ? Mathf.Clamp(Mathf.FloorToInt((1f - Mathf.Clamp01(e.TelegraphTimer / 0.55f)) * 4f), 0, 3)
                        : frame;
                    e.Sr.sprite = PixelSpriteFactory.GetExorcistSprite(exoFrame, exorcistCasting);
                }
                else if (isElite)
                    e.Sr.sprite = PixelSpriteFactory.GetHunterEliteSprite(frame, hunterAiming);
                else if (isHunter)
                    e.Sr.sprite = PixelSpriteFactory.GetHunterSprite(frame, hunterAiming);
                else if (isAlpha)
                    e.Sr.sprite = PixelSpriteFactory.GetWerewolfAlphaSprite(frame, wolfLunging);
                else
                    e.Sr.sprite = wolfLunging
                        ? PixelSpriteFactory.GetWerewolfLungeSprite(frame)
                        : PixelSpriteFactory.GetWerewolfSprite(frame, false);

                e.Sr.flipX = moveDir.x < -0.1f;

                if (e.AuraSr != null)
                {
                    e.AuraSr.transform.Rotate(0f, 0f, dt * 48f);
                    e.AuraSr.sortingOrder = e.Sr.sortingOrder - 1;
                    float auraPulse = 1.05f + Mathf.Sin(Time.time * 6f) * 0.12f;
                    e.AuraSr.transform.localScale = Vector3.one * auraPulse;
                }

                if (wolfLunging || houndSprinting)
                {
                    e.AfterimageTimer += dt;
                    if (e.AfterimageTimer >= (houndSprinting ? 0.09f : 0.06f))
                    {
                        e.AfterimageTimer = 0f;
                        Color afterCol = isHound
                            ? new Color(0.64f, 0.90f, 0.21f, 0.44f)
                            : (isAlpha
                                ? new Color(0.95f, 0.14f, 0.28f, 0.58f)
                                : new Color(0.98f, 0.36f, 0.14f, 0.52f));
                        _fx?.SpawnAfterimage(
                            e.Sr.sprite,
                            e.Go.transform.position,
                            e.Sr.flipX,
                            afterCol,
                            0.20f,
                            e.Sr.sortingOrder - 2);
                    }
                }

                float pulse = (isAlpha || isElite ? 1.38f : 1.25f) + Mathf.Sin(Time.time * 8f) * 0.15f;
                e.AlertRingSr.transform.localScale = Vector3.one * pulse;

                float hitRadius = GetEnemyContactRadius(e.Kind, _dashInvulnTimer > 0f);
                Vector2 playerDelta = _playerVelocity * dt;
                Vector2 prevPlayerPos = playerDelta.sqrMagnitude <= 4f ? (_playerPos - playerDelta) : _playerPos;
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
                    else
                    {
                        TriggerDeath(e.Kind);
                        return;
                    }
                }
            }

            UpdateProjectiles(dt);
        }
    }
}
