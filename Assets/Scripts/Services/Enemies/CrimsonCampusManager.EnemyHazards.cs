using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // DANGERS DE ZONE : EAU BENITE (EXORCISTE), DISPERSION MEUTE (LIMIER)
        // ET PROJECTEURS SOLAIRES DU CAMPUS (BIBLIOTHEQUE / OBSERVATOIRE)
        // =====================================================================
        private readonly List<HolyWaterZoneEntity> _holyWaterZones = new List<HolyWaterZoneEntity>();
        private readonly List<SolarSpotlightEntity> _solarSpotlights = new List<SolarSpotlightEntity>();

        private bool _inHolyWater;
        private float _holyWaterBurnTimer;
        private float _holyWaterFxCooldown;

        private bool _inSolarBeam;
        private float _solarBeamFxCooldown;
        private bool _solarSpotlightsAnnounced;

        private bool IsPlayerInHolyWater() => _inHolyWater;
        private bool IsPlayerInSolarBeam() => _inSolarBeam;

        private bool IsChannelingAltarSacrifice()
        {
            return _altarTimer > 0.02f && IsPlayerAtAltar() && GetTotalGirls() > 0 && !_isDead;
        }

        private void ClearHolyWaterZones()
        {
            for (int i = 0; i < _holyWaterZones.Count; i++)
            {
                if (_holyWaterZones[i].Go != null) Destroy(_holyWaterZones[i].Go);
            }
            _holyWaterZones.Clear();
            _inHolyWater = false;
            _holyWaterBurnTimer = 0f;
            _holyWaterFxCooldown = 0f;
        }

        private void SpawnHolyWaterZone(Vector2 pos, float radius = 2.55f, Vector2? throwOrigin = null, float activeDuration = 6.5f, float telegraphDuration = 1.15f)
        {
            float teleDur = Mathf.Max(0.15f, telegraphDuration);
            float actDur = Mathf.Max(0.5f, activeDuration);

            // Evite de recouvrir le centre exact de l'Autel pour garder un acces tactique en courbe
            Vector2 fromAltar = pos - WorldConfig.AltarPos;
            float distAltar = fromAltar.magnitude;
            if (distAltar < 2.2f)
            {
                Vector2 push = distAltar > 0.01f ? fromAltar / distAltar : Vector2.right;
                pos = WorldConfig.AltarPos + push * 2.5f;
            }

            pos.x = Mathf.Clamp(pos.x, WorldConfig.BorderPad + 1.2f, WorldConfig.WorldW - WorldConfig.BorderPad - 1.2f);
            pos.y = Mathf.Clamp(pos.y, WorldConfig.BorderPad + 1.2f, WorldConfig.WorldH - WorldConfig.BorderPad - 1.2f);

            if (throwOrigin.HasValue)
            {
                SpawnHolyWaterThrowSplash(throwOrigin.Value, pos);
            }

            // Cap a 6 cercles simultanes (supprime le plus ancien)
            if (_holyWaterZones.Count >= 6)
            {
                if (_holyWaterZones[0].Go != null) Destroy(_holyWaterZones[0].Go);
                _holyWaterZones.RemoveAt(0);
            }

            GameObject go = new GameObject("HolyWaterZone");
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            go.transform.localScale = Vector3.one * radius;

            SpriteRenderer ringSr = go.AddComponent<SpriteRenderer>();
            ringSr.sprite = VfxSpriteAtlas.GetHolyWaterZoneSprite(false);
            ringSr.sortingOrder = -9968;

            GameObject innerGo = new GameObject("TelegraphFill");
            innerGo.transform.SetParent(go.transform);
            innerGo.transform.localPosition = Vector3.zero;
            innerGo.transform.localScale = Vector3.one * 0.15f;
            SpriteRenderer innerSr = innerGo.AddComponent<SpriteRenderer>();
            innerSr.sprite = PixelSpriteFactory.GetRingSprite("holy_fill", 48, new Color(0.22f, 0.74f, 0.97f, 0.22f), GameCatalog.Hex("#bae6fd"), 2f);
            innerSr.sortingOrder = -9967;

            _holyWaterZones.Add(new HolyWaterZoneEntity
            {
                Go = go,
                RingSr = ringSr,
                InnerSr = innerSr,
                Pos = pos,
                Radius = radius,
                TelegraphLeft = teleDur,
                TelegraphTotal = teleDur,
                ActiveLeft = actDur,
                ActiveTotal = actDur,
                IsActive = false,
                PerfectDodged = false
            });
        }

        private void SpawnHolyWaterThrowSplash(Vector2 origin, Vector2 target)
        {
            Vector2 handPos = origin + new Vector2(0f, 0.95f);
            Vector2 delta = target - handPos;
            float dist = delta.magnitude;
            Vector2 dir = dist > 0.01f ? delta / dist : Vector2.right;
            Vector2 perp = new Vector2(-dir.y, dir.x);

            Color holyBright = GameCatalog.Hex("#bae6fd");
            Color holyWhite = GameCatalog.Hex("#f0f9ff");

            float baseSpeed = Mathf.Clamp(dist * 1.2f, 2.4f, 4.8f);
            for (int i = 0; i < 4; i++)
            {
                float frac = i / 3f;
                float lateral = UnityEngine.Random.Range(-0.18f, 0.18f);
                Vector2 spawnPos = handPos + dir * (0.25f + frac * 0.45f) + perp * lateral;
                Vector2 vel = dir * (baseSpeed * UnityEngine.Random.Range(0.75f, 1.05f))
                    + perp * UnityEngine.Random.Range(-0.6f, 0.6f)
                    + Vector2.up * UnityEngine.Random.Range(0.35f, 0.9f);
                Color col = (i % 2 == 0) ? holyWhite : holyBright;
                float life = UnityEngine.Random.Range(0.22f, 0.36f);
                float scale = UnityEngine.Random.Range(0.32f, 0.48f);
                SpawnParticle(spawnPos, vel, life, col, ParticleKind.Heart, scale);
            }
        }

        private void UpdateHolyWaterZones(float dt)
        {
            _inHolyWater = false;
            if (_holyWaterFxCooldown > 0f)
                _holyWaterFxCooldown = Mathf.Max(0f, _holyWaterFxCooldown - dt);

            if (IsPeacefulEternalNightActive() || IsTutorialSafePhase() || _bossActive)
            {
                if (_holyWaterZones.Count > 0) ClearHolyWaterZones();
                return;
            }

            bool playerInsideActive = false;

            for (int i = _holyWaterZones.Count - 1; i >= 0; i--)
            {
                HolyWaterZoneEntity z = _holyWaterZones[i];
                if (!z.IsActive)
                {
                    z.TelegraphLeft -= dt;
                    float prog = 1f - Mathf.Clamp01(z.TelegraphLeft / Mathf.Max(0.01f, z.TelegraphTotal));
                    if (z.InnerSr != null)
                        z.InnerSr.transform.localScale = Vector3.one * Mathf.Lerp(0.15f, 0.98f, prog);
                    if (z.RingSr != null)
                    {
                        float pulse = 0.65f + 0.35f * Mathf.Sin(Time.time * 18f);
                        z.RingSr.color = new Color(1f, 1f, 1f, pulse);
                    }

                    if (z.TelegraphLeft <= 0f)
                    {
                        z.IsActive = true;
                        if (z.RingSr != null)
                        {
                            z.RingSr.sprite = VfxSpriteAtlas.GetHolyWaterZoneSprite(true);
                            z.RingSr.color = Color.white;
                        }
                        if (z.InnerSr != null) z.InnerSr.enabled = false;
                        SpawnBurst(z.Pos, 6, GameCatalog.Hex("#7dd3fc"));
                        _audio?.PlayAt("holy_water_throw", z.Pos, 0.78f);
                    }
                    continue;
                }

                z.ActiveLeft -= dt;
                if (z.ActiveLeft <= 0f)
                {
                    if (z.Go != null) Destroy(z.Go);
                    _holyWaterZones.RemoveAt(i);
                    continue;
                }

                if (z.RingSr != null)
                {
                    z.Go.transform.Rotate(0f, 0f, dt * 16f);
                    float fadeOut = z.ActiveLeft < 1.0f ? Mathf.Clamp01(z.ActiveLeft) : 1f;
                    float shimmer = 0.85f + 0.15f * Mathf.Sin(Time.time * 7f + i);
                    z.RingSr.color = new Color(1f, 1f, 1f, fadeOut * shimmer);
                }

                if (!IsPlayerInTree() && !HasPostTreeDropInvuln()
                    && Vector2.Distance(_playerPos, z.Pos) <= z.Radius * 0.92f)
                {
                    if (_dashInvulnTimer > 0f)
                    {
                        if (!z.PerfectDodged)
                        {
                            z.PerfectDodged = true;
                            TriggerPerfectDodge(_playerPos + Vector2.up * 0.5f, null);
                        }
                    }
                    else if (IsGodModeActive())
                    {
                        TriggerGodModeBlockFx(_playerPos + Vector2.up * 0.4f);
                    }
                    else
                    {
                        playerInsideActive = true;
                    }
                }
            }

            _inHolyWater = playerInsideActive;
            if (playerInsideActive)
            {
                _holyWaterBurnTimer += dt;
                _hunterHeat = Mathf.Clamp(_hunterHeat + 16f * dt, 0f, 100f);

                if (_holyWaterFxCooldown <= 0f)
                {
                    _holyWaterFxCooldown = 0.55f;
                    SpawnBurst(_playerPos + Vector2.up * 0.4f, 4, GameCatalog.Hex("#7dd3fc"));
                    _audio?.PlayAt("holy_water_sizzle", _playerPos);
                    SpawnFloatLabel(
                        _playerPos + Vector2.up * 1.55f,
                        CrimsonLoc.Pick("EAU BENITE !", "HOLY WATER!", "AGUA BENDITA!"),
                        GameCatalog.Hex("#7dd3fc"));
                }

                if (_holyWaterBurnTimer >= 2.20f)
                {
                    _holyWaterBurnTimer = 0f;
                    TriggerDeath(EnemyKind.Exorcist, "holy_water");
                }
            }
            else
            {
                _holyWaterBurnTimer = Mathf.Max(0f, _holyWaterBurnTimer - dt * 1.8f);
            }
        }

        // =====================================================================
        // DISPERSION DE MEUTE PAR LE LIMIER (1-2 FIDELES)
        // =====================================================================
        private int DisperseFollowersFromPack(int maxDisperse, Vector2 impactPos)
        {
            if (_followers.Count <= 0 || maxDisperse <= 0) return 0;

            int dispersed = 0;
            for (int n = 0; n < maxDisperse && _followers.Count > 0; n++)
            {
                int bestIdx = -1;
                float bestDist = float.MaxValue;
                for (int i = 0; i < _followers.Count; i++)
                {
                    float d = Vector2.Distance(_followers[i].Pos, impactPos);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        bestIdx = i;
                    }
                }
                if (bestIdx < 0) break;

                GirlEntity f = _followers[bestIdx];
                _followers.RemoveAt(bestIdx);
                OnTeddyFollowerRemovedFromPack(f);
                if (f.Type != null && f.Type.Index >= 0 && f.Type.Index < _state.girlCounts.Length)
                    _state.girlCounts[f.Type.Index] = Math.Max(0, _state.girlCounts[f.Type.Index] - 1);

                Vector2 away = f.Pos - impactPos;
                if (away.sqrMagnitude < 0.01f)
                    away = UnityEngine.Random.insideUnitCircle.normalized;
                else
                    away.Normalize();

                f.Following = false;
                f.CharmProgress = 0f;
                f.HeartIndicatorSr.enabled = false;
                f.BarBgSr.enabled = false;
                f.BarFillSr.enabled = false;
                f.Vel = away * 3.8f;
                f.WanderTimer = 1.6f;

                Vector2 scatterPos = f.Pos + away * 1.15f;
                if (!IsPointBlocked(scatterPos.x, scatterPos.y, 0.7f))
                    f.Pos = scatterPos;
                f.Go.transform.position = new Vector3(f.Pos.x, f.Pos.y, 0f);
                f.Sr.sprite = PixelSpriteFactory.GetGirlSprite(f.Type, false, f.Dir, 0, f.Variant);
                if (f.IsTeddyBearGirl)
                    UpdateTeddyBearIndicatorVisual(f, Mathf.RoundToInt(-f.Pos.y * 100f));

                _roamingGirls.Add(f);
                SpawnBurst(f.Pos + Vector2.up * 0.6f, 5, GameCatalog.Hex("#a3e635"));
                dispersed++;
            }

            if (dispersed > 0)
            {
                TelemetryOnFollowersDispersed(dispersed);
                TriggerShake(0.18f, 0.22f);
                _audio?.PlayAt("hound_scatter", impactPos);
                SpawnFloatLabel(
                    impactPos + Vector2.up * 1.45f,
                    CrimsonLoc.Pick6($"MEUTE DISPERSEE ! -{dispersed}", $"PACK SCATTERED! -{dispersed}", $"MANADA DISPERSA! -{dispersed}", $"GEFOLGE ZERSTREUT! -{dispersed}", $"SEGUACI DISPERSI! -{dispersed}", $"BANDO DISPERSO! -{dispersed}"),
                    GameCatalog.Hex("#a3e635"));
                ShowToast(CrimsonLoc.Pick6(
                    $"Un Limier a disperse {dispersed} fidele(s) ! Protege ta file au Dash !",
                    $"A Pack Hound scattered {dispersed} follower(s)! Protect your pack with Dash!",
                    $"Un Sabueso disperso {dispersed} fiel(es)! Protege tu fila con Dash!",
                    $"Ein Bluthund hat {dispersed} Anhangerin(nen) zerstreut! Schutze dein Gefolge mit dem Dash!",
                    $"Un Segugio ha disperso {dispersed} seguace(i)! Proteggi il gruppo con lo Scatto!",
                    $"Um Sabujo dispersou {dispersed} fiel(eis)! Proteja seu bando com o Dash!"));
            }

            return dispersed;
        }

        // =====================================================================
        // PROJECTEURS SOLAIRES DU CAMPUS (BIBLIOTHEQUE / OBSERVATOIRE)
        // =====================================================================
        private void InitSolarSpotlights()
        {
            ClearSolarSpotlights();

            CreateSolarSpotlight("BIBLIOTHEQUE", new Vector2(26.44f, 55.76f), -138f, -52f, 0.52f, 0.0f, 11.8f, 17f, 3, 2);
            CreateSolarSpotlight("OBSERVATOIRE", new Vector2(77.18f, 19.83f), 42f, 128f, 0.56f, 1.7f, 11.8f, 17f, 3, 2);
            CreateSolarSpotlight("COULOIR OUEST", new Vector2(36.23f, 43.58f), -142f, -62f, 0.62f, 0.8f, 10.5f, 15f, 5, 3);
            CreateSolarSpotlight("COULOIR EST", new Vector2(67.73f, 31.50f), 38f, 118f, 0.64f, 2.5f, 10.5f, 15f, 5, 3);
            _solarSpotlightsAnnounced = false;
            _inSolarBeam = false;
            _solarBeamFxCooldown = 0f;
        }

        private void ClearSolarSpotlights()
        {
            for (int i = 0; i < _solarSpotlights.Count; i++)
            {
                if (_solarSpotlights[i].Go != null) Destroy(_solarSpotlights[i].Go);
            }
            _solarSpotlights.Clear();
            _inSolarBeam = false;
        }

        private void ResetSolarSpotlightsForRun()
        {
            _solarSpotlightsAnnounced = false;
            _inSolarBeam = false;
            _solarBeamFxCooldown = 0f;
            for (int i = 0; i < _solarSpotlights.Count; i++)
            {
                SolarSpotlightEntity sp = _solarSpotlights[i];
                sp.Active = false;
                if (sp.BeamSr != null) sp.BeamSr.enabled = false;
                if (sp.EmitterSr != null) sp.EmitterSr.enabled = false;
            }
        }

        private void CreateSolarSpotlight(
            string zoneLabel, Vector2 pivot, float minDeg, float maxDeg,
            float sweepSpeed, float phase, float reach, float halfAngleDeg,
            int minThreatTier, int minNightPhase)
        {
            GameObject go = new GameObject("SolarSpotlight_" + zoneLabel);
            go.transform.position = new Vector3(pivot.x, pivot.y, 0f);

            GameObject emitterGo = new GameObject("Emitter");
            emitterGo.transform.SetParent(go.transform);
            emitterGo.transform.localPosition = Vector3.zero;
            emitterGo.transform.localScale = Vector3.one * 2.2f;
            SpriteRenderer emitterSr = emitterGo.AddComponent<SpriteRenderer>();
            emitterSr.sprite = VfxSpriteAtlas.GetSoftGlowSprite("solar_emitter", new Color(1f, 0.88f, 0.32f, 0.65f), 48);
            emitterSr.sortingOrder = -9969;
            emitterSr.enabled = false;

            GameObject beamGo = new GameObject("Beam");
            beamGo.transform.SetParent(go.transform);
            beamGo.transform.localPosition = Vector3.zero;
            float widthScale = reach * Mathf.Tan(halfAngleDeg * Mathf.Deg2Rad) * 2f;
            beamGo.transform.localScale = new Vector3(reach, widthScale, 1f);
            SpriteRenderer beamSr = beamGo.AddComponent<SpriteRenderer>();
            beamSr.sprite = VfxSpriteAtlas.GetSolarSpotlightBeamSprite();
            beamSr.sortingOrder = -9970;
            beamSr.enabled = false;

            _solarSpotlights.Add(new SolarSpotlightEntity
            {
                ZoneLabel = zoneLabel,
                Pivot = pivot,
                MinAngleDeg = minDeg,
                MaxAngleDeg = maxDeg,
                CurrentAngleDeg = (minDeg + maxDeg) * 0.5f,
                SweepSpeed = sweepSpeed,
                SweepPhase = phase,
                Reach = reach,
                HalfAngleDeg = halfAngleDeg,
                MinThreatTier = minThreatTier,
                MinNightPhase = minNightPhase,
                Active = false,
                Go = go,
                BeamSr = beamSr,
                EmitterSr = emitterSr
            });
        }

        private void UpdateSolarSpotlights(float dt, int threatTier)
        {
            _inSolarBeam = false;
            if (_solarBeamFxCooldown > 0f)
                _solarBeamFxCooldown = Mathf.Max(0f, _solarBeamFxCooldown - dt);

            bool disableAll = IsPeacefulEternalNightActive() || IsTutorialSafePhase() || _bossActive;
            int anyActive = 0;
            bool hitBeam = false;
            float phaseSpeedMult = _currentNightPhase >= 3 ? 1.25f : 1.0f;

            for (int i = 0; i < _solarSpotlights.Count; i++)
            {
                SolarSpotlightEntity sp = _solarSpotlights[i];
                bool shouldBeActive = !disableAll && (threatTier >= sp.MinThreatTier || _currentNightPhase >= sp.MinNightPhase);
                sp.Active = shouldBeActive;

                if (sp.BeamSr != null) sp.BeamSr.enabled = shouldBeActive;
                if (sp.EmitterSr != null) sp.EmitterSr.enabled = shouldBeActive;
                if (!shouldBeActive) continue;

                anyActive++;
                sp.SweepPhase += dt * sp.SweepSpeed * phaseSpeedMult;
                float t = 0.5f + 0.5f * Mathf.Sin(sp.SweepPhase);
                sp.CurrentAngleDeg = Mathf.Lerp(sp.MinAngleDeg, sp.MaxAngleDeg, t);

                if (sp.BeamSr != null)
                {
                    sp.BeamSr.transform.rotation = Quaternion.Euler(0f, 0f, sp.CurrentAngleDeg);
                    float flicker = 0.88f + 0.12f * Mathf.Sin(Time.time * 9f + i * 2.1f);
                    sp.BeamSr.color = new Color(1f, 0.96f, 0.78f, flicker);
                }

                // Test geometrique exact du cone sur le joueur (Bat Dash & Invisibilite permettent de traverser sans penalite)
                if (_dashInvulnTimer <= 0f && !IsPlayerInvisible())
                {
                    Vector2 toPlayer = _playerPos - sp.Pivot;
                    float dist = toPlayer.magnitude;
                    if (dist >= 0.4f && dist <= sp.Reach)
                    {
                        float playerAng = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;
                        float deltaAng = Mathf.Abs(Mathf.DeltaAngle(sp.CurrentAngleDeg, playerAng));
                        if (deltaAng <= sp.HalfAngleDeg)
                        {
                            hitBeam = true;
                        }
                    }
                }
            }

            if (anyActive > 0 && !_solarSpotlightsAnnounced)
            {
                _solarSpotlightsAnnounced = true;
                ShowToast(CrimsonLoc.Pick(
                    "ALERTE : Projecteurs solaires actives (Bibliotheque / Observatoire) !",
                    "ALERT: Solar spotlights activated (Library / Observatory)!",
                    "ALERTA: Focos solares activados (Biblioteca / Observatorio)!"));
            }

            if ((_state != null && _state.daylightWalkUnlocked) || IsGodModeActive())
                hitBeam = false;

            _inSolarBeam = hitBeam;
            if (hitBeam)
            {
                _hunterHeat = Mathf.Clamp(_hunterHeat + 22f * dt, 0f, 100f);
                if (_solarBeamFxCooldown <= 0f)
                {
                    _solarBeamFxCooldown = 1.45f;
                    SpawnBurst(_playerPos + Vector2.up * 0.5f, 5, GameCatalog.Hex("#fde047"));
                    _audio?.PlayAt("solar_ray_ignite", _playerPos, 0.72f);
                    SpawnFloatLabel(
                        _playerPos + Vector2.up * 1.65f,
                        CrimsonLoc.Pick("PROJECTEUR SOLAIRE ! (+Chasseur)", "SOLAR BEAM! (+Hunter)", "FOCO SOLAR! (+Cazador)"),
                        GameCatalog.Hex("#fde047"));
                }
            }
        }

        private void DrawSolarSpotlightsOnMinimap(float ix, float iy, float ih, float sx, float sy, float alphaMult)
        {
            for (int i = 0; i < _solarSpotlights.Count; i++)
            {
                SolarSpotlightEntity sp = _solarSpotlights[i];
                if (!sp.Active) continue;

                float rad = sp.CurrentAngleDeg * Mathf.Deg2Rad;
                Vector2 mid = sp.Pivot + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * (sp.Reach * 0.55f);
                if (IsWithinRadarRange(mid))
                {
                    float mx = ix + mid.x * sx;
                    float my = iy + ih - mid.y * sy;
                    GUI.color = new Color(1f, 0.90f, 0.35f, 0.55f * alphaMult);
                    GUI.DrawTexture(new Rect(mx - 3f, my - 3f, 6f, 6f), _whiteTex);
                }
                if (IsWithinRadarRange(sp.Pivot))
                {
                    float px = ix + sp.Pivot.x * sx;
                    float py = iy + ih - sp.Pivot.y * sy;
                    GUI.color = new Color(1f, 0.96f, 0.65f, 0.90f * alphaMult);
                    GUI.DrawTexture(new Rect(px - 2f, py - 2f, 4f, 4f), _whiteTex);
                }
            }

            for (int i = 0; i < _holyWaterZones.Count; i++)
            {
                HolyWaterZoneEntity z = _holyWaterZones[i];
                if (!IsWithinRadarRange(z.Pos)) continue;
                float zx = ix + z.Pos.x * sx;
                float zy = iy + ih - z.Pos.y * sy;
                float s = z.IsActive ? 5f : 3.5f;
                GUI.color = z.IsActive
                    ? new Color(0.35f, 0.85f, 1f, 0.72f * alphaMult)
                    : new Color(0.95f, 0.90f, 0.45f, 0.60f * alphaMult);
                GUI.DrawTexture(new Rect(zx - s * 0.5f, zy - s * 0.5f, s, s), _whiteTex);
            }
        }
    }
}
