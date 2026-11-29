using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private const float AltarEnemyBarrierRadius = WorldConfig.AltarSanctuaryRadius + 0.55f;

        private void TriggerAltarSanctuaryRepelFx(Vector2 impactPos, bool strong)
        {
            _altarSanctuaryPulse = Mathf.Max(_altarSanctuaryPulse, strong ? 1.0f : 0.45f);
            if (!strong && _altarRepelFxCooldown > 0f) return;

            _altarRepelFxCooldown = strong ? 0.22f : 0.48f;
            SpawnBurst(impactPos, strong ? 6 : 3, GameCatalog.Hex("#f2cc72"));
            if (strong)
            {
                SpawnParticle(impactPos, Vector2.zero, 0.36f, GameCatalog.Hex("#f2cc72"), ParticleKind.PerfectDodgeRing, 0.65f);
                _audio?.Play("pulse");
            }
        }

        private void EnforceAltarSanctuaryBarrier(EnemyEntity e, Vector2 moveDir, float moveSpeed, float dt, ref bool wolfLunging)
        {
            if (!IsAltarSanctuaryActive()) return;

            Vector2 fromAltar = e.Pos - WorldConfig.AltarPos;
            float dist = fromAltar.magnitude;
            if (dist >= AltarEnemyBarrierRadius) return;

            Vector2 outDir = dist > 0.001f ? fromAltar / dist : Vector2.up;
            Vector2 rimPos = WorldConfig.AltarPos + outDir * WorldConfig.AltarSanctuaryRadius;

            if (wolfLunging || e.LungeActive > 0f)
            {
                wolfLunging = false;
                e.LungeActive = 0f;
                e.TelegraphTimer = 0f;
                if (e.TelegraphSr != null) e.TelegraphSr.enabled = false;
                e.StunTimer = Mathf.Max(e.StunTimer, 0.55f);

                Vector2 bouncePos = WorldConfig.AltarPos + outDir * (AltarEnemyBarrierRadius + 0.45f);
                e.Pos = !IsPointBlocked(bouncePos.x, bouncePos.y, 0.5f)
                    ? bouncePos
                    : WorldConfig.AltarPos + outDir * AltarEnemyBarrierRadius;

                TriggerAltarSanctuaryRepelFx(rimPos, true);
                return;
            }

            Vector2 perimeterPos = WorldConfig.AltarPos + outDir * AltarEnemyBarrierRadius;
            Vector2 tangent = new Vector2(-outDir.y, outDir.x);
            float tangSign = Vector2.Dot(moveDir, tangent);
            if (Mathf.Abs(tangSign) < 0.08f) tangSign = 1f;
            Vector2 slidePos = perimeterPos + tangent * (Mathf.Sign(tangSign) * moveSpeed * 0.45f * dt);
            Vector2 slideFromAltar = slidePos - WorldConfig.AltarPos;
            if (slideFromAltar.sqrMagnitude > 0.001f)
                slidePos = WorldConfig.AltarPos + slideFromAltar.normalized * AltarEnemyBarrierRadius;

            e.Pos = !IsPointBlocked(slidePos.x, slidePos.y, 0.5f) ? slidePos : perimeterPos;
            TriggerAltarSanctuaryRepelFx(rimPos, false);
        }

        private void FireInquisitorVolley(Vector2 origin, Vector2 aimDir, int threatTier)
        {
            Vector2 baseDir = aimDir.sqrMagnitude > 0.001f ? aimDir.normalized : Vector2.right;
            if (threatTier >= 5)
            {
                // N.5+ : salve de 3 carreaux en eventail (-16, 0, +16 deg)
                SpawnSilverBolt(origin, RotateVec2(baseDir, -16f));
                SpawnSilverBolt(origin, baseDir, false);
                SpawnSilverBolt(origin, RotateVec2(baseDir, 16f), false);
            }
            else if (threatTier == 4)
            {
                // N.4 : salve double (-7, +7 deg)
                SpawnSilverBolt(origin, RotateVec2(baseDir, -7.5f));
                SpawnSilverBolt(origin, RotateVec2(baseDir, 7.5f), false);
            }
            else
            {
                // N.1-3 : tir simple
                SpawnSilverBolt(origin, baseDir);
            }
        }

        private static Vector2 RotateVec2(Vector2 v, float deg)
        {
            float rad = deg * Mathf.Deg2Rad;
            float c = Mathf.Cos(rad);
            float s = Mathf.Sin(rad);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        private static float CalcTunedHoundSpeed(float playerSpeed, int threatTier)
        {
            int clamped = Math.Max(0, Math.Min(6, threatTier));
            return 7.2f + clamped * 0.22f;
        }

        private static float CalcTunedExorcistSpeed(float playerSpeed, int threatTier)
        {
            int clamped = Math.Max(0, Math.Min(6, threatTier));
            return 4.8f + clamped * 0.14f;
        }

        private static float GetBaseEnemySpeed(EnemyKind kind, float playerSpd, int threatTier, bool bloodMoonFrenzy)
        {
            switch (kind)
            {
                case EnemyKind.PackHound:
                    return CalcTunedHoundSpeed(playerSpd, threatTier);
                case EnemyKind.Exorcist:
                    return CalcTunedExorcistSpeed(playerSpd, threatTier);
                case EnemyKind.Hunter:
                    return CrimsonBalance.CalcAdaptiveHunterSpeed(playerSpd, false, threatTier);
                case EnemyKind.HunterElite:
                    return CrimsonBalance.CalcAdaptiveHunterSpeed(playerSpd, true, threatTier);
                case EnemyKind.WerewolfAlpha:
                    return CrimsonBalance.CalcAdaptiveWolfSpeed(playerSpd, true, threatTier) * (bloodMoonFrenzy ? 1.05f : 1f);
                default:
                    return CrimsonBalance.CalcAdaptiveWolfSpeed(playerSpd, false, threatTier) * (bloodMoonFrenzy ? 1.05f : 1f);
            }
        }

        private static float GetFlankSlotAngleDeg(int index, bool enragedPack)
        {
            int slot = Mathf.Abs(index) % 7;
            float deg;
            switch (slot)
            {
                case 0: deg = 0f; break;
                case 1: deg = 50f; break;
                case 2: deg = -50f; break;
                case 3: deg = 85f; break;
                case 4: deg = -85f; break;
                case 5: deg = 120f; break;
                default: deg = -120f; break;
            }
            return enragedPack ? deg * 0.82f : deg;
        }

        private Vector2 ComputeEnemySeparation(int selfIndex, Vector2 selfPos)
        {
            Vector2 sep = Vector2.zero;
            const float sepRadius = 2.4f;
            const float sepRadiusSq = sepRadius * sepRadius;
            for (int j = 0; j < _enemies.Count; j++)
            {
                if (j == selfIndex) continue;
                Vector2 diff = selfPos - _enemies[j].Pos;
                float sq = diff.sqrMagnitude;
                if (sq > 0.0001f && sq < sepRadiusSq)
                {
                    float d = Mathf.Sqrt(sq);
                    float weight = (sepRadius - d) / sepRadius;
                    sep += (diff / d) * weight;
                }
                else if (sq <= 0.0001f)
                {
                    float a = (selfIndex * 1.618f) * Mathf.PI * 2f;
                    sep += new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.5f;
                }
            }
            if (sep.sqrMagnitude > 1f) sep.Normalize();
            return sep;
        }

        private void UpdateActiveEnemies(float dt, int followersCount, int threatTier)
        {
            float playerSpd = GetPlayerSpeed();
            float nightIntervalMult = GetNightAttackIntervalMult();
            bool altarRush = IsChannelingAltarSacrifice();
            bool bloodMoonFrenzy = _state != null && _state.moonTimeLeft > 0f;
            bool permHunt = CrimsonBalance.HasPact(_state, BloodPactFlags.PermanentHunt);
            bool enragedPack = CrimsonBalance.HasPact(_state, BloodPactFlags.NoShield);

            int activeWolfCount = 0;
            int activeWolfLungers = 0;
            for (int k = 0; k < _enemies.Count; k++)
            {
                EnemyKind ek = _enemies[k].Kind;
                if (ek == EnemyKind.Werewolf || ek == EnemyKind.WerewolfAlpha)
                {
                    activeWolfCount++;
                    if (_enemies[k].TelegraphTimer > 0f || _enemies[k].LungeActive > 0f)
                        activeWolfLungers++;
                }
            }
            int maxSimultaneousWolfLungers = activeWolfCount <= 3 ? 1 : 2;

            for (int i = _enemies.Count - 1; i >= 0; i--)
            {
                EnemyEntity e = _enemies[i];
                bool isHunter = e.Kind == EnemyKind.Hunter || e.Kind == EnemyKind.HunterElite;
                bool isElite = e.Kind == EnemyKind.HunterElite;
                bool isAlpha = e.Kind == EnemyKind.WerewolfAlpha;
                bool isHound = e.Kind == EnemyKind.PackHound;
                bool isExorcist = e.Kind == EnemyKind.Exorcist;
                bool isWolf = e.Kind == EnemyKind.Werewolf || isAlpha;

                e.LifeLeft -= dt;

                if (!e.IsRaidUnit && !permHunt)
                {
                    if ((isHunter || isHound) && followersCount == 0 && e.LifeLeft > 4f) e.LifeLeft = 4f;
                    if (isWolf && threatTier <= 0 && !bloodMoonFrenzy && e.LifeLeft > 4f) e.LifeLeft = 4f;
                }

                if (e.LifeLeft <= 0f)
                {
                    if (!e.IsRaidUnit)
                        ShowEnemyRetreatToast(e.Kind);
                    Destroy(e.Go);
                    _enemies.RemoveAt(i);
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
                    float baseSpdForTree = GetBaseEnemySpeed(e.Kind, playerSpd, threatTier, bloodMoonFrenzy);
                    if (UpdateEnemyTreeBehavior(e, baseSpdForTree, GetMysteryEnemySpeedMult(), dt))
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
                    // LIMIER : rapide, contournement large vers la file de fideles, ne tue jamais en 1 coup
                    float baseHoundSpd = CalcTunedHoundSpeed(playerSpd, threatTier);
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
                    float baseExoSpd = CalcTunedExorcistSpeed(playerSpd, threatTier);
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
                    float baseHunterSpd = CrimsonBalance.CalcAdaptiveHunterSpeed(playerSpd, isElite, threatTier);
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
                                float fanBoost = threatTier >= 5 ? 1.25f : (threatTier == 4 ? 1.12f : 1.0f);
                                float tp = (0.85f + 0.25f * Mathf.Sin(Time.time * 26f)) * fanBoost;
                                e.TelegraphSr.transform.localScale = Vector3.one * tp;
                            }
                            if (e.TelegraphTimer <= 0f)
                            {
                                if (e.TelegraphSr != null) e.TelegraphSr.enabled = false;
                                FireInquisitorVolley(e.Pos + Vector2.up * 0.55f, e.LungeDir, threatTier);
                                e.AttackTimer = Mathf.Max(2.2f, 4.0f * nightIntervalMult);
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
                    // LOUP-GAROU & ALPHA (+5% vitesse sous Lune de Sang "Frenesie")
                    float baseWolfSpd = CrimsonBalance.CalcAdaptiveWolfSpeed(playerSpd, isAlpha, threatTier);
                    if (bloodMoonFrenzy) baseWolfSpd *= 1.05f;

                    if (e.LungeActive > 0f)
                    {
                        e.LungeActive -= dt;
                        wolfLunging = true;
                        spd = baseWolfSpd * (isAlpha ? 1.45f : 1.38f);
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
                            float baseLungeCd = isAlpha ? 3.3f : 4.0f;
                            e.LungeTimer = Mathf.Max(2.0f, baseLungeCd * nightIntervalMult);
                            e.TelegraphTimer = 0.42f;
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
                float enemySlow = GetMysteryEnemySpeedMult() * rushMult;

                // Teinte visuelle de frenesie / rush sur l'Autel
                if (isAltarRushing)
                    e.Sr.color = Color.Lerp(Color.white, new Color(1f, 0.52f, 0.58f, 1f), 0.55f + 0.35f * Mathf.Sin(Time.time * 18f));
                else if (isWolf && bloodMoonFrenzy)
                    e.Sr.color = Color.Lerp(Color.white, new Color(1f, 0.66f, 0.68f, 1f), 0.38f + 0.25f * Mathf.Sin(Time.time * 9f));
                else
                    e.Sr.color = Color.white;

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
                    e.Sr.sprite = PixelSpriteFactory.GetHunterEliteSprite(hunterAiming ? 0 : frame, hunterAiming);
                else if (isHunter)
                    e.Sr.sprite = PixelSpriteFactory.GetHunterSprite(frame, hunterAiming);
                else if (isAlpha)
                    e.Sr.sprite = PixelSpriteFactory.GetWerewolfAlphaSprite(wolfLunging ? 0 : frame, wolfLunging);
                else
                    e.Sr.sprite = wolfLunging
                        ? PixelSpriteFactory.GetWerewolfLungeSprite()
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

                float hitRadius = _dashInvulnTimer > 0f ? 1.18f : 0.74f;
                if (Vector2.Distance(e.Pos, _playerPos) < hitRadius)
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
                    else if (isHound)
                    {
                        // Le Limier ne tue pas en un coup : il disperse 1-2 fideles et repousse legerement
                        if (e.AttackTimer <= 0f)
                        {
                            int dispersed = DisperseFollowersFromPack(Mathf.Min(2, Mathf.Max(1, _followers.Count)), _playerPos);
                            if (dispersed == 0)
                            {
                                _hunterHeat = Mathf.Clamp(_hunterHeat + 14f, 0f, 100f);
                                TriggerShake(0.12f, 0.14f);
                                SpawnFloatLabel(_playerPos + Vector2.up * 1.5f, CrimsonLoc.Pick("MORSURE DE LIMIER !", "HOUND SNAP!", "MORDIDA DE SABUESO!"), GameCatalog.Hex("#a3e635"));
                            }
                            e.AttackTimer = 2.6f * nightIntervalMult;
                        }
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

        private Vector2 ChooseExorcistZoneTarget()
        {
            // Si le joueur porte une meute, coupe la ligne droite entre le joueur et l'Autel
            Vector2 toAltar = WorldConfig.AltarPos - _playerPos;
            float distAltar = toAltar.magnitude;
            if (GetTotalGirls() > 0 && distAltar > 4.5f && distAltar < 24f)
            {
                return _playerPos + toAltar.normalized * Mathf.Min(5.0f, distAltar * 0.45f);
            }
            // Sinon, anticipe legerement devant le deplacement du joueur
            Vector2 ahead = new Vector2(Mathf.Cos(_facingAngle), Mathf.Sin(_facingAngle));
            return _playerPos + ahead * 2.4f;
        }

        private void ShowEnemyRetreatToast(EnemyKind kind)
        {
            if (kind == EnemyKind.HunterElite)
                ShowToast(CrimsonLoc.Pick("L'Inquisiteur d'Argent a perdu ta trace.", "The Silver Inquisitor lost your trail.", "El Inquisidor de Plata perdio tu rastro."));
            else if (kind == EnemyKind.Hunter)
                ShowToast(CrimsonLoc.Pick("Le Chasseur de Vampire a perdu ta trace.", "The Vampire Hunter lost your trail.", "El Cazador de Vampiros perdio tu rastro."));
            else if (kind == EnemyKind.PackHound)
                ShowToast(CrimsonLoc.Pick("Le Limier de Meute a abandonne la poursuite.", "The Pack Hound broke off the chase.", "El Sabueso de Manada abandono la persecucion."));
            else if (kind == EnemyKind.Exorcist)
                ShowToast(CrimsonLoc.Pick("L'Exorciste s'est retire du campus.", "The Exorcist withdrew from campus.", "El Exorcista se retiro del campus."));
            else if (kind == EnemyKind.WerewolfAlpha)
                ShowToast(CrimsonLoc.Pick("Un Loup-Garou Alpha s'est retire dans la nuit.", "An Alpha Werewolf retreated into the night.", "Un Hombre Lobo Alfa se retiro en la noche."));
            else
                ShowToast(CrimsonLoc.Pick("Un Loup-Garou s'est retire dans la nuit.", "A Werewolf retreated into the night.", "Un Hombre Lobo se retiro en la noche."));
        }

        private static readonly float[] MultiDirSectorOffsetsDeg =
        {
            45f, -45f, 90f, -90f, 135f, -135f, 0f, 180f
        };

        private int PickBalancedSpawnSector(float baseAngleRad)
        {
            int bestSector = 0;
            float bestScore = float.MaxValue;
            for (int s = 0; s < MultiDirSectorOffsetsDeg.Length; s++)
            {
                float sectorAng = baseAngleRad + MultiDirSectorOffsetsDeg[s] * Mathf.Deg2Rad;
                Vector2 sectorDir = new Vector2(Mathf.Cos(sectorAng), Mathf.Sin(sectorAng));
                int occupants = 0;
                for (int i = 0; i < _enemies.Count; i++)
                {
                    Vector2 toEnemy = _enemies[i].Pos - _playerPos;
                    if (toEnemy.sqrMagnitude > 0.01f && Vector2.Dot(toEnemy.normalized, sectorDir) > 0.72f)
                        occupants++;
                }

                // Favorise les flancs et les cotes vides, evite de repeter le meme secteur ou d'empiler derriere
                float score = occupants * 3.0f
                    + (s == _lastSpawnSector ? 2.6f : 0f)
                    + (s == 7 ? 0.65f : 0f)
                    + UnityEngine.Random.Range(0f, 1.35f);
                if (score < bestScore)
                {
                    bestScore = score;
                    bestSector = s;
                }
            }
            _lastSpawnSector = bestSector;
            return bestSector;
        }

        private void SpawnEnemy(EnemyKind kind)
        {
            bool sanctuaryActive = IsAltarSanctuaryActive();
            float baseAngle = _playerVelocity.sqrMagnitude > 0.25f
                ? Mathf.Atan2(_playerVelocity.y, _playerVelocity.x)
                : _facingAngle;

            int preferredSector = PickBalancedSpawnSector(baseAngle);
            float preferredRad = baseAngle + MultiDirSectorOffsetsDeg[preferredSector] * Mathf.Deg2Rad;
            Vector2 spawnPos = _playerPos + new Vector2(Mathf.Cos(preferredRad) * 16.5f, Mathf.Sin(preferredRad) * 16.5f);
            bool found = false;

            for (int tries = 0; tries < 28; tries++)
            {
                int sectorIdx = (preferredSector + (tries / 3)) % MultiDirSectorOffsetsDeg.Length;
                float relDeg = MultiDirSectorOffsetsDeg[sectorIdx] + UnityEngine.Random.Range(-18f, 18f);
                float ang = baseAngle + relDeg * Mathf.Deg2Rad;
                // Distance de reaction plus genereuse devant le joueur pour rester equitable
                bool isAhead = Mathf.Abs(Mathf.DeltaAngle(0f, relDeg)) < 55f;
                float dist = isAhead ? UnityEngine.Random.Range(17.5f, 21.5f) : UnityEngine.Random.Range(15.0f, 19.5f);
                Vector2 cand = _playerPos + new Vector2(Mathf.Cos(ang) * dist, Mathf.Sin(ang) * dist);
                cand.x = Mathf.Clamp(cand.x, WorldConfig.BorderPad + 1.5f, WorldConfig.WorldW - WorldConfig.BorderPad - 1.5f);
                cand.y = Mathf.Clamp(cand.y, WorldConfig.BorderPad + 1.5f, WorldConfig.WorldH - WorldConfig.BorderPad - 1.5f);
                if (Vector2.Distance(cand, _playerPos) >= 12.5f &&
                    !IsPointBlocked(cand.x, cand.y, 0.9f) &&
                    (!sanctuaryActive || Vector2.Distance(cand, WorldConfig.AltarPos) > AltarEnemyBarrierRadius + 1.8f))
                {
                    spawnPos = cand;
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                spawnPos.x = Mathf.Clamp(spawnPos.x, WorldConfig.BorderPad + 1.5f, WorldConfig.WorldW - WorldConfig.BorderPad - 1.5f);
                spawnPos.y = Mathf.Clamp(spawnPos.y, WorldConfig.BorderPad + 1.5f, WorldConfig.WorldH - WorldConfig.BorderPad - 1.5f);
            }
            if (sanctuaryActive && Vector2.Distance(spawnPos, WorldConfig.AltarPos) < AltarEnemyBarrierRadius + 1.2f)
            {
                Vector2 outDir = (spawnPos - WorldConfig.AltarPos).sqrMagnitude > 0.001f
                    ? (spawnPos - WorldConfig.AltarPos).normalized
                    : Vector2.right;
                spawnPos = WorldConfig.AltarPos + outDir * (AltarEnemyBarrierRadius + 2.5f);
            }

            SpawnEnemyAt(kind, spawnPos, -1f, false, false);
        }

        private void SpawnEnemyAt(EnemyKind kind, Vector2 spawnPos, float lifeOverride, bool isRaidUnit, bool silentToast)
        {
            bool isHunter = kind == EnemyKind.Hunter || kind == EnemyKind.HunterElite;
            bool isElite = kind == EnemyKind.HunterElite;
            bool isAlpha = kind == EnemyKind.WerewolfAlpha;
            bool isHound = kind == EnemyKind.PackHound;
            bool isExorcist = kind == EnemyKind.Exorcist;

            string goName = isElite ? "HunterElite"
                : (isHound ? "PackHound"
                : (isExorcist ? "Exorcist"
                : (isHunter ? "VampireHunter"
                : (isAlpha ? "WerewolfAlpha" : "Werewolf"))));

            GameObject go = new GameObject(goName);
            go.transform.position = new Vector3(spawnPos.x, spawnPos.y, 0f);
            if (isAlpha) go.transform.localScale = Vector3.one * 1.10f;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            if (isHound) sr.sprite = PixelSpriteFactory.GetPackHoundSprite(0, false);
            else if (isExorcist) sr.sprite = PixelSpriteFactory.GetExorcistSprite(0, false);
            else if (isElite) sr.sprite = PixelSpriteFactory.GetHunterEliteSprite(0, false);
            else if (isHunter) sr.sprite = PixelSpriteFactory.GetHunterSprite(0, false);
            else if (isAlpha) sr.sprite = PixelSpriteFactory.GetWerewolfAlphaSprite(0, false);
            else sr.sprite = PixelSpriteFactory.GetWerewolfSprite(0, false);

            GameObject ringGo = new GameObject("ThreatRing");
            ringGo.transform.SetParent(go.transform);
            ringGo.transform.localPosition = Vector3.zero;
            SpriteRenderer ringSr = ringGo.AddComponent<SpriteRenderer>();
            Color ringCol = GameCatalog.Hex("#f97316");
            const string ringKey = "ring_enemy_orange";
            ringSr.sprite = PixelSpriteFactory.GetRingSprite(ringKey, 48, new Color(ringCol.r, ringCol.g, ringCol.b, 0.14f), ringCol, 2.5f);
            ringSr.sortingOrder = -9960;

            GameObject teleGo = new GameObject("Telegraph");
            teleGo.transform.SetParent(go.transform);
            teleGo.transform.localPosition = Vector3.zero;
            SpriteRenderer teleSr = teleGo.AddComponent<SpriteRenderer>();
            teleSr.sprite = PixelSpriteFactory.GetLungeTelegraphSprite();
            teleSr.sortingOrder = 5200;
            teleSr.enabled = false;

            SpriteRenderer auraSr = null;
            if (isElite || isAlpha || isExorcist)
            {
                GameObject auraGo = new GameObject("ThreatAura");
                auraGo.transform.SetParent(go.transform);
                auraGo.transform.localPosition = new Vector3(0f, 0.55f, 0f);
                auraSr = auraGo.AddComponent<SpriteRenderer>();
                auraSr.sprite = PixelSpriteFactory.GetThreatSkullAuraSprite();
                auraSr.sortingOrder = -9958;
            }

            float defaultLife = isHound ? 21f
                : (isExorcist ? 24f
                : (isHunter ? (isElite ? hunterHuntDuration + 5f : hunterHuntDuration)
                : (isAlpha ? werewolfHuntDuration + 6f : werewolfHuntDuration)));

            _enemies.Add(new EnemyEntity
            {
                Kind = kind,
                Go = go,
                Sr = sr,
                AlertRingSr = ringSr,
                TelegraphSr = teleSr,
                AuraSr = auraSr,
                Pos = spawnPos,
                LifeLeft = lifeOverride > 0f ? lifeOverride : defaultLife,
                LungeTimer = isAlpha ? 2.1f : 2.6f,
                AttackTimer = isHound ? 0f : (isExorcist ? 2.1f : 2.4f),
                IsRaidUnit = isRaidUnit
            });

            if (silentToast) return;

            if (isElite)
            {
                _audio.Play("hunter_alert");
                ShowToast(CrimsonLoc.Pick("DANGER : Un Inquisiteur d'Argent traque ta meute !", "DANGER: A Silver Inquisitor is hunting your pack!", "PELIGRO: Un Inquisidor de Plata caza tu manada!"));
            }
            else if (isHound)
            {
                _audio.Play("wolf_howl");
                ShowToast(CrimsonLoc.Pick("DANGER : Un Limier de Meute fonce sur tes fideles !", "DANGER: A Pack Hound is charging your followers!", "PELIGRO: Un Sabueso de Manada carga contra tus fieles!"));
            }
            else if (isExorcist)
            {
                _audio.Play("hunter_alert");
                ShowToast(CrimsonLoc.Pick("DANGER : Un Exorciste benit le sol autour de l'Autel !", "DANGER: An Exorcist is consecrating the ground!", "PELIGRO: Un Exorcista consagra el suelo alrededor del Altar!"));
            }
            else if (isHunter)
            {
                _audio.Play("hunter_alert");
                ShowToast(CrimsonLoc.Pick("DANGER : Un Chasseur de Vampire a repere ta meute !", "DANGER: A Vampire Hunter spotted your pack!", "PELIGRO: Un Cazador de Vampiros avisto tu manada!"));
            }
            else if (isAlpha)
            {
                _audio.Play("alpha_howl");
                ShowToast(CrimsonLoc.Pick("DANGER : Un Loup-Garou ALPHA entre en chasse !", "DANGER: An ALPHA Werewolf joins the hunt!", "PELIGRO: Un Hombre Lobo ALFA entra en caza!"));
            }
            else
            {
                _audio.Play("wolf_howl");
                ShowToast(CrimsonLoc.Pick("DANGER : Un Loup-Garou est attire par ton sang !", "DANGER: A Werewolf is drawn to your blood!", "PELIGRO: Un Hombre Lobo es atraido por tu sangre!"));
            }
        }
    }
}
