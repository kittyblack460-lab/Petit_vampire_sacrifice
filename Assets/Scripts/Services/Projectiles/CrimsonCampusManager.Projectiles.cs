using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private void SpawnSilverBolt(Vector2 origin, Vector2 dir, bool playSfx = true)
        {
            float boltSpeed = CrimsonBalance.CalcRankSilverBoltSpeed(CrimsonBalance.CalcVampireRank(_state));
            SpawnTypedProjectile(ProjectileKind.SilverBolt, origin, dir, boltSpeed, 1.9f, 0.85f, playSfx);
        }

        private void SpawnTypedProjectile(
            ProjectileKind kind,
            Vector2 origin,
            Vector2 dir,
            float speed,
            float life,
            float hitRadius = 0.85f,
            bool playSfx = true)
        {
            Vector2 norm = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
            GameObject go = new GameObject("Proj_" + kind);
            go.transform.position = new Vector3(origin.x, origin.y, 0f);
            float ang = Mathf.Atan2(norm.y, norm.x) * Mathf.Rad2Deg;
            go.transform.rotation = Quaternion.Euler(0f, 0f, ang);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            switch (kind)
            {
                case ProjectileKind.HolyWaterJet:
                    sr.sprite = NgPlusHazardSprites.GetHolyWaterJetSprite();
                    break;
                case ProjectileKind.WoodenArrow:
                    sr.sprite = NgPlusHazardSprites.GetWoodenArrowSprite();
                    break;
                case ProjectileKind.WoodenSpear:
                    sr.sprite = NgPlusHazardSprites.GetWoodenSpearSprite();
                    break;
                default:
                    sr.sprite = PixelSpriteFactory.GetSilverBoltSprite();
                    break;
            }
            sr.sortingOrder = 5400;

            _projectiles.Add(new ProjectileEntity
            {
                Kind = kind,
                Go = go,
                Sr = sr,
                Pos = origin,
                Vel = norm * speed,
                LifeLeft = life,
                HitRadius = hitRadius
            });
            if (playSfx)
            {
                if (kind == ProjectileKind.HolyWaterJet)
                    _audio?.PlayAt("holy_water_throw", origin);
                else if (kind == ProjectileKind.WoodenArrow || kind == ProjectileKind.WoodenSpear)
                    _audio?.PlayAt("wood_projectile_fire", origin);
                else
                    _audio?.PlayAt("silver_bolt_fire", origin);
            }
        }

        private readonly Dictionary<ProjectileEntity, SpriteRenderer> _frozenProjHalos = new Dictionary<ProjectileEntity, SpriteRenderer>();
        private float _projChronoTrailAccum;

        private SpriteRenderer GetOrCreateFrozenProjectileHalo(ProjectileEntity p)
        {
            if (p == null || p.Go == null) return null;
            if (_frozenProjHalos.TryGetValue(p, out SpriteRenderer cached) && cached != null)
                return cached;

            Sprite haloSprite = GetProjectileFrostHaloSprite();
            if (haloSprite == null) return null;

            Transform existing = p.Go.transform.Find("FrostHalo");
            SpriteRenderer sr;
            if (existing != null)
            {
                sr = existing.GetComponent<SpriteRenderer>();
                if (sr == null) sr = existing.gameObject.AddComponent<SpriteRenderer>();
            }
            else
            {
                GameObject haloGo = new GameObject("FrostHalo");
                haloGo.transform.SetParent(p.Go.transform, false);
                haloGo.transform.localPosition = Vector3.zero;
                haloGo.transform.localScale = Vector3.one;
                sr = haloGo.AddComponent<SpriteRenderer>();
            }
            sr.sprite = haloSprite;
            sr.sortingOrder = p.Sr != null ? p.Sr.sortingOrder + 1 : 5401;
            _frozenProjHalos[p] = sr;
            return sr;
        }

        private void ClearFrozenProjectileHalos()
        {
            if (_frozenProjHalos.Count == 0) return;
            foreach (KeyValuePair<ProjectileEntity, SpriteRenderer> kv in _frozenProjHalos)
            {
                if (kv.Value != null)
                    kv.Value.enabled = false;
            }
            _frozenProjHalos.Clear();
        }

        private void UpdateProjectiles(float dt)
        {
            bool frozen = IsFreezeSuperActive();
            if (!frozen)
            {
                ClearFrozenProjectileHalos();
            }
            else if (_projectiles.Count == 0 && _frozenProjHalos.Count > 0)
            {
                _frozenProjHalos.Clear();
            }

            bool cracking = frozen && IsFreezeCrackingPhase();
            float crackT = cracking ? GetFreezeCrackProgress01() : 0f;

            bool slowMo = !frozen && IsSlowMoSuperActive();
            bool emitProjChrono = false;
            if (slowMo)
            {
                _projChronoTrailAccum += Time.unscaledDeltaTime;
                if (_projChronoTrailAccum >= 0.20f)
                {
                    _projChronoTrailAccum = 0f;
                    emitProjChrono = true;
                }
            }
            else
            {
                _projChronoTrailAccum = 0f;
            }

            Color frostTint = GameCatalog.Hex("#bae6fd");
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                ProjectileEntity p = _projectiles[i];
                if (frozen)
                {
                    if (p == null || p.Go == null)
                    {
                        if (p != null) _frozenProjHalos.Remove(p);
                        _projectiles.RemoveAt(i);
                        continue;
                    }
                    bool waveReached = IsPositionReachedByFreezeWave(p.Pos);
                    if (!waveReached)
                    {
                        if (_frozenProjHalos.TryGetValue(p, out SpriteRenderer pendingHalo) && pendingHalo != null)
                            pendingHalo.enabled = false;
                        continue;
                    }

                    if (p.Sr != null) p.Sr.color = frostTint;
                    SpriteRenderer haloSr = GetOrCreateFrozenProjectileHalo(p);
                    if (haloSr != null)
                    {
                        haloSr.enabled = true;
                        if (p.Sr != null) haloSr.sortingOrder = p.Sr.sortingOrder + 1;
                        haloSr.transform.Rotate(0f, 0f, Time.unscaledDeltaTime * (cracking ? 120f : 42f));
                        if (cracking)
                        {
                            float flash = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * (24f + crackT * 16f) + i * 1.9f);
                            haloSr.color = Color.Lerp(new Color(0.80f, 0.96f, 1f, 0.85f), Color.white, 0.35f + 0.65f * flash * crackT);
                        }
                        else
                        {
                            float shimmer = 0.72f + 0.22f * Mathf.Sin(Time.unscaledTime * 6.5f + i * 1.4f);
                            haloSr.color = new Color(0.84f, 0.97f, 1f, shimmer);
                        }
                    }

                    if (cracking)
                    {
                        float j = Mathf.Sin(Time.unscaledTime * (38f + crackT * 24f) + i * 2.3f) * (0.015f + 0.04f * crackT);
                        p.Go.transform.position = new Vector3(p.Pos.x + j, p.Pos.y, 0f);
                    }
                    else
                    {
                        p.Go.transform.position = new Vector3(p.Pos.x, p.Pos.y, 0f);
                    }
                    continue;
                }
                if (p.Sr != null && p.Sr.color != Color.white)
                    p.Sr.color = Color.white;

                p.LifeLeft -= dt;
                p.Pos += p.Vel * dt;

                if (p.LifeLeft <= 0f || IsPointBlocked(p.Pos.x, p.Pos.y, 0.22f))
                {
                    _frozenProjHalos.Remove(p);
                    if (p.Go != null) Destroy(p.Go);
                    _projectiles.RemoveAt(i);
                    continue;
                }

                // L'aura sanctuaire de l'autel intercepte et desintegre les carreaux d'argent
                if (IsAltarSanctuaryActive() && Vector2.Distance(p.Pos, WorldConfig.AltarPos) <= WorldConfig.AltarSanctuaryRadius)
                {
                    TriggerAltarSanctuaryRepelFx(p.Pos, true);
                    _frozenProjHalos.Remove(p);
                    if (p.Go != null) Destroy(p.Go);
                    _projectiles.RemoveAt(i);
                    continue;
                }

                p.Go.transform.position = new Vector3(p.Pos.x, p.Pos.y, 0f);

                if (emitProjChrono && p.Sr != null && p.Sr.sprite != null)
                    _fx?.SpawnChronoGhostTrail(p.Sr.sprite, p.Go.transform.position, p.Sr.flipX, true);

                float baseRad = p.HitRadius > 0.1f ? p.HitRadius : 0.85f;
                float hitDist = _dashInvulnTimer > 0f ? (baseRad + 0.30f) : baseRad;
                if (!IsPlayerInTree() && !HasPostTreeDropInvuln()
                    && Vector2.Distance(p.Pos, _playerPos + Vector2.up * 0.35f) < hitDist)
                {
                    ProjectileKind hitKind = p.Kind;
                    Vector2 hitPos = p.Pos;
                    _frozenProjHalos.Remove(p);
                    if (p.Go != null) Destroy(p.Go);
                    _projectiles.RemoveAt(i);

                    if (IsPlayerInAltarSanctuary())
                    {
                        TriggerAltarSanctuaryRepelFx(hitPos, true);
                    }
                    else if (_dashInvulnTimer > 0f)
                    {
                        TriggerPerfectDodge(hitPos, null);
                    }
                    else if (IsGodModeActive())
                    {
                        TriggerGodModeBlockFx(hitPos);
                    }
                    else
                    {
                        if (hitKind == ProjectileKind.HolyWaterJet)
                            TriggerDeath(EnemyKind.Exorcist, "holy_water_jet", null, hitPos);
                        else if (hitKind == ProjectileKind.WoodenArrow)
                            TriggerDeath(EnemyKind.Hunter, "wooden_arrow", null, hitPos);
                        else if (hitKind == ProjectileKind.WoodenSpear)
                            TriggerDeath(EnemyKind.HunterElite, "wooden_spear", null, hitPos);
                        else
                            TriggerDeath(EnemyKind.HunterElite, "silver_bolt", null, hitPos);
                        return;
                    }
                }
            }
        }

        private void TriggerPerfectDodge(Vector2 fxPos, EnemyEntity enemy)
        {
            if (enemy != null)
            {
                if (enemy.PerfectDodgedThisDash) return;
                enemy.PerfectDodgedThisDash = true;
                enemy.StunTimer = Mathf.Max(enemy.StunTimer, 1.1f);
                enemy.TelegraphTimer = 0f;
                enemy.LungeActive = 0f;
                if (enemy.TelegraphSr != null) enemy.TelegraphSr.enabled = false;
            }

            _state.runPerfectDodges++;
            _state.lifetimePerfectDodges++;
            NotifyMissionEvent(MissionEventType.PerfectDodge, 1.0);
            if (_state.moonTimeLeft <= 0f)
            {
                _state.moonCharge = Mathf.Min(100f, _state.moonCharge + 15f);
                if (_state.moonCharge >= 100f)
                {
                    _state.moonCharge = 100f;
                    _state.moonTimeLeft = 18f;
                    _state.lifetimeBloodMoons++;
                    TelemetryOnBloodMoonStarted();
                    _audio.Play("moon");
                    ShowToast(CrimsonLoc.Pick("LUNE DE SANG (FRENESIE) ! x2 Sang & Vitesse, mais les Loups s'enragent (18s) !", "BLOOD MOON FRENZY! x2 Blood & Speed, but Werewolves go berserk (18s)!", "LUNA DE SANGRE (FRENESI)! x2 Sangre y Velocidad, pero los Lobos se enfurecen (18s)!"));
                    NotifyMissionEvent(MissionEventType.BloodMoonStarted, 1.0);
                }
            }

            double adrenaline = 1.0 + 0.25 * CrimsonBalance.GetMetaLevel(_state, "meta_adrenaline");
            double bounty = Math.Round(Math.Max(18.0, 22.0 * GetBloodMultiplier()) * adrenaline);
            _state.blood += bounty;
            _state.runBlood += bounty;
            _state.lifetimeBlood += bounty;
            if (_state.runBlood > _state.bestRunBlood)
                _state.bestRunBlood = _state.runBlood;

            SpawnParticle(fxPos, Vector2.zero, 0.48f, GameCatalog.Hex("#fde047"), ParticleKind.PerfectDodgeRing, 1.0f);
            _audio.Play("perfect_dodge");
            TriggerShake(0.14f, 0.16f);
            TriggerHapticPerfectDodge();
            SpawnFloatLabel(_playerPos + Vector2.up * 1.55f, $"{T("ESQUIVE PARFAITE !")} +{GameCatalog.FormatNumber(bounty)}", GameCatalog.Hex("#fde047"));
        }
    }
}
