using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private readonly List<EnemyAttackHazard> _enemyAttackHazards = new List<EnemyAttackHazard>();

        private void UpdateEnemyAimLine(EnemyEntity e, Vector2 dir, float length, Color col, float progress01, bool locked)
        {
            if (e == null || e.AimLineSr == null) return;

            Vector2 norm = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
            float parentScale = (e.Go != null && e.Go.transform.localScale.x > 0.01f) ? e.Go.transform.localScale.x : 1f;
            float invScale = 1f / parentScale;

            e.AimLineSr.enabled = true;
            e.AimLineSr.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            float ang = Mathf.Atan2(norm.y, norm.x) * Mathf.Rad2Deg;
            e.AimLineSr.transform.rotation = Quaternion.Euler(0f, 0f, ang);

            float clampedLen = Mathf.Max(0.5f, length) * invScale;
            float thickness = (locked ? 1.35f : Mathf.Lerp(0.85f, 1.15f, Mathf.Clamp01(progress01))) * invScale;
            e.AimLineSr.transform.localScale = new Vector3(clampedLen, thickness, 1f);
            e.AimLineSr.sortingOrder = 5210;

            Color drawCol = locked ? Color.Lerp(col, Color.white, 0.35f) : col;
            float alpha = locked
                ? (0.78f + 0.22f * Mathf.Sin(Time.time * 36f))
                : Mathf.Lerp(0.30f, 0.68f, Mathf.Clamp01(progress01));
            e.AimLineSr.color = new Color(drawCol.r, drawCol.g, drawCol.b, alpha);
        }

        private void HideEnemyAimLine(EnemyEntity e)
        {
            if (e != null && e.AimLineSr != null && e.AimLineSr.enabled)
                e.AimLineSr.enabled = false;
        }

        private void ResetEnemyPatternState(EnemyEntity e)
        {
            if (e == null) return;
            e.PendingBurstShots = 0;
            e.PendingBurstTimer = 0f;
            e.ActivePatternId = 0;
            e.AlphaChainLeft = 0;
            e.BossLungeChainLeft = 0;
            e.TelegraphDuration = 0f;
            e.TelegraphLocked = false;
            HideEnemyAimLine(e);
            if (e.TelegraphSr != null)
            {
                e.TelegraphSr.enabled = false;
                e.TelegraphSr.color = Color.white;
            }
        }

        private void SpawnWolfClawArc(Vector2 origin, Vector2 dir, EnemyKind source)
        {
            if (IsPeacefulEternalNightActive() || _bossActive || IsTutorialEnemiesMode() || _isDead)
                return;
            if (IsAltarSanctuaryActive() && Vector2.Distance(origin, WorldConfig.AltarPos) <= WorldConfig.AltarSanctuaryRadius)
                return;

            Vector2 norm = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
            GameObject go = new GameObject("WolfClawArc");
            go.transform.position = new Vector3(origin.x, origin.y + 0.25f, 0f);
            float ang = Mathf.Atan2(norm.y, norm.x) * Mathf.Rad2Deg;
            go.transform.rotation = Quaternion.Euler(0f, 0f, ang);
            go.transform.localScale = Vector3.one * (EnemyAttackConfig.WolfClawArcRadius * 0.85f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = VfxSpriteAtlas.GetClawSlashArcSprite();
            sr.sortingOrder = 5240;
            sr.color = new Color(1f, 0.90f, 0.78f, 0.96f);

            EnemyAttackHazard hazard = new EnemyAttackHazard
            {
                Go = go,
                Sr = sr,
                Pos = origin,
                Dir = norm,
                Radius = EnemyAttackConfig.WolfClawArcRadius,
                MaxRadius = EnemyAttackConfig.WolfClawArcRadius,
                HalfAngleDeg = EnemyAttackConfig.WolfClawArcHalfAngleDeg,
                Elapsed = 0f,
                Duration = EnemyAttackConfig.WolfClawArcDurationSec,
                DelayLeft = 0f,
                Kind = EnemyAttackHazardKind.WolfClawArc,
                SourceKind = source,
                Dodged = false,
                Triggered = false
            };
            _enemyAttackHazards.Add(hazard);

            SpawnBurst(origin + norm * 0.85f + Vector2.up * 0.2f, 4, GameCatalog.Hex("#fb923c"));
            _audio?.PlayAt("wolf_lunge", origin, 0.76f);

            EvaluateWolfClawArcHit(hazard);
        }

        private void SpawnAlphaHowlShockwave(Vector2 center)
        {
            if (IsPeacefulEternalNightActive() || _bossActive || IsTutorialEnemiesMode() || _isDead)
                return;

            GameObject go = new GameObject("AlphaHowlShockwave");
            go.transform.position = new Vector3(center.x, center.y, 0f);
            go.transform.localScale = Vector3.one * EnemyAttackConfig.AlphaHowlShockwaveStartRadius;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = VfxSpriteAtlas.GetShockwaveRingSprite("alpha_howl_wave", GameCatalog.Hex("#ef4444"), 96);
            sr.sortingOrder = 5160;
            sr.color = new Color(1f, 0.34f, 0.38f, 0.95f);

            _enemyAttackHazards.Add(new EnemyAttackHazard
            {
                Go = go,
                Sr = sr,
                Pos = center,
                Dir = Vector2.right,
                Radius = EnemyAttackConfig.AlphaHowlShockwaveStartRadius,
                MaxRadius = EnemyAttackConfig.AlphaHowlShockwaveRadius,
                HalfAngleDeg = 180f,
                Elapsed = 0f,
                Duration = EnemyAttackConfig.AlphaHowlShockwaveDurationSec,
                DelayLeft = 0f,
                Kind = EnemyAttackHazardKind.AlphaHowlWave,
                SourceKind = EnemyKind.WerewolfAlpha,
                Dodged = false,
                Triggered = false
            });

            TriggerShake(0.14f, 0.16f);
            _audio?.PlayAt("alpha_howl", center, 1.05f);
            SpawnBurst(center + Vector2.up * 0.35f, 8, GameCatalog.Hex("#ef4444"));
        }

        private void SpawnDelayedBossWave(Vector2 center, float delaySec)
        {
            if (IsPeacefulEternalNightActive() || _bossActive || _isDead)
                return;

            _enemyAttackHazards.Add(new EnemyAttackHazard
            {
                Go = null,
                Sr = null,
                Pos = center,
                Dir = Vector2.right,
                Radius = 0f,
                MaxRadius = 0f,
                HalfAngleDeg = 180f,
                Elapsed = 0f,
                Duration = 0f,
                DelayLeft = Mathf.Max(0.05f, delaySec),
                Kind = EnemyAttackHazardKind.DelayedBossWave,
                SourceKind = EnemyKind.WerewolfBoss,
                Dodged = false,
                Triggered = false
            });
        }

        private bool EvaluateWolfClawArcHit(EnemyAttackHazard h)
        {
            if (h == null || _isDead || IsPlayerInTree() || HasPostTreeDropInvuln() || IsPlayerInAltarSanctuary())
                return false;

            Vector2 toPlayer = _playerPos - h.Pos;
            float dist = toPlayer.magnitude;
            float effectiveRad = _dashInvulnTimer > 0f ? (h.Radius + 0.30f) : h.Radius;
            if (dist > effectiveRad)
                return false;

            if (dist > 0.25f)
            {
                float dot = Vector2.Dot(toPlayer / dist, h.Dir);
                float minDot = Mathf.Cos(h.HalfAngleDeg * Mathf.Deg2Rad);
                if (dot < minDot)
                    return false;
            }

            if (_dashInvulnTimer > 0f)
            {
                if (!h.Dodged)
                {
                    h.Dodged = true;
                    TriggerPerfectDodge(_playerPos + Vector2.up * 0.4f, null);
                }
                return false;
            }

            if (IsGodModeActive())
            {
                TriggerGodModeBlockFx(_playerPos + Vector2.up * 0.4f);
                return false;
            }

            TriggerDeath(h.SourceKind, "wolf_claw", null, h.Pos);
            return true;
        }

        private void UpdateEnemyAttackHazards(float dt)
        {
            if (IsPeacefulEternalNightActive() || _bossActive)
            {
                if (_enemyAttackHazards.Count > 0)
                    ClearEnemyAttackEffects();
                return;
            }

            if (_isDead || IsFreezeSuperActive())
                return;

            for (int i = _enemyAttackHazards.Count - 1; i >= 0; i--)
            {
                EnemyAttackHazard h = _enemyAttackHazards[i];
                if (h == null)
                {
                    _enemyAttackHazards.RemoveAt(i);
                    continue;
                }

                if (h.Kind == EnemyAttackHazardKind.DelayedBossWave)
                {
                    h.DelayLeft -= dt;
                    if (h.DelayLeft <= 0f)
                    {
                        bool inSanctuary = IsAltarSanctuaryActive()
                            && Vector2.Distance(h.Pos, WorldConfig.AltarPos) <= WorldConfig.AltarSanctuaryRadius;
                        if (!_isDead && !inSanctuary)
                            SpawnWerewolfBossShockwave(h.Pos);
                        _enemyAttackHazards.RemoveAt(i);
                    }
                    continue;
                }

                if (h.Go == null)
                {
                    _enemyAttackHazards.RemoveAt(i);
                    continue;
                }

                h.Elapsed += dt;
                float prog = Mathf.Clamp01(h.Elapsed / Mathf.Max(0.01f, h.Duration));

                if (h.Kind == EnemyAttackHazardKind.WolfClawArc)
                {
                    float scaleFactor = Mathf.Lerp(0.85f, 1.12f, prog);
                    h.Go.transform.localScale = Vector3.one * (h.Radius * scaleFactor);
                    if (h.Sr != null)
                    {
                        float alpha = (1f - prog * prog) * 0.96f;
                        h.Sr.color = new Color(1f, Mathf.Lerp(0.92f, 0.42f, prog), Mathf.Lerp(0.78f, 0.25f, prog), alpha);
                    }

                    if (prog <= 0.85f && EvaluateWolfClawArcHit(h))
                        return;
                }
                else if (h.Kind == EnemyAttackHazardKind.AlphaHowlWave)
                {
                    float curRad = Mathf.Lerp(h.Radius, h.MaxRadius, prog);
                    h.Go.transform.localScale = Vector3.one * curRad;
                    if (h.Sr != null)
                        h.Sr.color = new Color(1f, 0.32f, 0.38f, (1f - prog) * 0.94f);

                    if (prog >= 0.08f && prog <= 0.92f
                        && !IsPlayerInTree() && !HasPostTreeDropInvuln() && !IsPlayerInAltarSanctuary())
                    {
                        float d = Vector2.Distance(_playerPos, h.Pos);
                        if (Mathf.Abs(d - curRad) <= 0.62f)
                        {
                            if (_dashInvulnTimer > 0f)
                            {
                                if (!h.Dodged)
                                {
                                    h.Dodged = true;
                                    TriggerPerfectDodge(_playerPos + Vector2.up * 0.4f, null);
                                }
                            }
                            else if (IsGodModeActive())
                            {
                                TriggerGodModeBlockFx(_playerPos + Vector2.up * 0.4f);
                            }
                            else
                            {
                                TriggerDeath(EnemyKind.WerewolfAlpha, "alpha_howl_wave", null, h.Pos);
                                return;
                            }
                        }
                    }
                }

                if (h.Elapsed >= h.Duration)
                {
                    if (h.Go != null) Destroy(h.Go);
                    _enemyAttackHazards.RemoveAt(i);
                }
            }
        }

        private void ClearEnemyAttackEffects()
        {
            for (int i = 0; i < _enemyAttackHazards.Count; i++)
            {
                if (_enemyAttackHazards[i] != null && _enemyAttackHazards[i].Go != null)
                    Destroy(_enemyAttackHazards[i].Go);
            }
            _enemyAttackHazards.Clear();

            for (int i = 0; i < _enemies.Count; i++)
            {
                if (_enemies[i] != null)
                    HideEnemyAimLine(_enemies[i]);
            }
        }

        private void UpdateEnemyVisualPowerTier(EnemyEntity e, int newTier, float dt)
        {
            if (e == null) return;

            e.AliveTime += dt;
            int clamped = Mathf.Clamp(newTier, 0, 2);
            if (clamped != e.VisualPowerTier)
            {
                int oldTier = e.VisualPowerTier;
                e.VisualPowerTier = clamped;
                if (clamped > oldTier && e.AliveTime > 0.25f)
                {
                    SpawnBurst(e.Pos + Vector2.up * 0.65f, 5, GetEnemyPowerTierBurstColor(e.Kind, clamped));
                }
            }

            if (e.Kind == EnemyKind.WerewolfBoss && e.PowerCrestSr != null)
            {
                bool showCrest = e.VisualPowerTier >= 1 && !e.IsRetreating && !e.IsVictoryFleeing;
                e.PowerCrestSr.enabled = showCrest;
                if (showCrest)
                {
                    float bob = Mathf.Sin(Time.time * 7.5f) * 0.06f;
                    e.PowerCrestSr.transform.localPosition = new Vector3(0f, 1.38f + bob, 0f);
                    float pulse = (e.VisualPowerTier >= 2 ? 1.12f : 1.0f) + 0.08f * Mathf.Sin(Time.time * 11f);
                    e.PowerCrestSr.transform.localScale = Vector3.one * pulse;
                    e.PowerCrestSr.sortingOrder = e.Sr != null ? e.Sr.sortingOrder + 3 : 5205;
                }
            }
        }

        private static Color GetEnemyPowerTierBurstColor(EnemyKind kind, int tier)
        {
            switch (kind)
            {
                case EnemyKind.Hunter:
                    return tier >= 2 ? GameCatalog.Hex("#f43f5e") : GameCatalog.Hex("#fbbf24");
                case EnemyKind.HunterElite:
                    return tier >= 2 ? GameCatalog.Hex("#ef4444") : GameCatalog.Hex("#f59e0b");
                case EnemyKind.Werewolf:
                    return tier >= 2 ? GameCatalog.Hex("#ef4444") : GameCatalog.Hex("#f97316");
                case EnemyKind.WerewolfAlpha:
                    return tier >= 2 ? GameCatalog.Hex("#f43f5e") : GameCatalog.Hex("#ef4444");
                case EnemyKind.WerewolfBoss:
                    return GameCatalog.Hex("#f59e0b");
                case EnemyKind.Exorcist:
                    return tier >= 2 ? GameCatalog.Hex("#fde047") : GameCatalog.Hex("#38bdf8");
                default:
                    return Color.white;
            }
        }
    }
}
