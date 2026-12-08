using System;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // PATTERNS MULTI-PHASES DE MORGANA, CONTRE-ECLIPSE & GOD MODE LUDIQUE
        // - Duel pur 1v1 sans sbires externes (loup-garou/chasseur bannis)
        // - Phase I   : Teleports telegraphies, eventails rapides, cercles maudits
        // - Phase II  : Rayons Rotatifs (2-4), 2 Mirages spectraux, Vol d'Ames
        // - Phase III : Tempete de Lances (10/14 x2 decales 15 deg), Cometes (3/5), Ondes
        // =====================================================================
        private void UpdateMorganaDuelPatterns(float bossDt, float worldDt, float realDt)
        {
            if (bossDt <= 0.00001f) return;
            float ngScale = _morganaIsNgPlusDuel ? 0.88f : 1.0f;

            // 0. Teleports telegraphies (toutes phases, sauf en plein pre-shoot)
            if (!IsMorganaPreShooting())
                UpdateMorganaTeleportPattern(bossDt, ngScale);

            // 0b. Phase III : 2e vague decalee de la Tempete de Lances & rafale de Cometes deja engagees
            if (_morganaDuelPhase >= 3)
            {
                if (_morganaLanceSecondWaveLeft > 0f)
                {
                    _morganaLanceSecondWaveLeft -= bossDt;
                    if (_morganaLanceSecondWaveLeft <= 0f)
                        FireMorganaLanceWave(_morganaLanceWaveAngleOffset + 15f * Mathf.Deg2Rad);
                }

                if (_morganaCometBurstRemaining > 0)
                {
                    _morganaCometBurstTimer -= bossDt;
                    if (_morganaCometBurstTimer <= 0f)
                    {
                        SpawnMorganaTrackingComet();
                        _morganaCometBurstRemaining--;
                        _morganaCometBurstTimer = 0.58f;
                    }
                }
            }

            // 0c. Animation & resolution du pre-shoot en cours (une attaque telegraphiee a la fois)
            if (UpdateMorganaPreShoot(bossDt, ngScale))
                return;

            // Decompte calme des cooldowns tant qu'aucun pre-shoot n'est en cours
            _morganaOrbCooldown -= bossDt;
            _morganaCurseCooldown -= bossDt;
            if (_morganaDuelPhase >= 2)
            {
                if (_morganaEclipseBeams.Count == 0) _morganaBeamCooldown -= bossDt;
                if (_morganaMirages.Count == 0) _morganaMirageCooldown -= bossDt;
                _morganaSoulStealCooldown -= bossDt;
            }
            if (_morganaDuelPhase >= 3)
            {
                if (_morganaLanceSecondWaveLeft <= 0f) _morganaLanceStormCooldown -= bossDt;
                if (_morganaCometBurstRemaining <= 0) _morganaCometCooldown -= bossDt;
                _morganaShockwaveCooldown -= bossDt;
            }

            if (_morganaPreShootGlobalGap > 0f || _morganaTeleportTelegraphLeft > 0f)
                return;

            // Priorite aux attaques majeures de phase, une par une avec animation de pre-shoot lisible
            if (_morganaDuelPhase >= 3 && _morganaLanceStormCooldown <= 0f && _morganaLanceSecondWaveLeft <= 0f)
            {
                _morganaLanceStormCooldown = 6.8f * ngScale;
                BeginMorganaPreShoot(MorganaPreShootKind.LanceStorm, (_morganaIsNgPlusDuel ? 0.66f : 0.78f));
                return;
            }

            if (_morganaDuelPhase >= 3 && _morganaShockwaveCooldown <= 0f)
            {
                _morganaShockwaveCooldown = 9.6f * ngScale;
                BeginMorganaPreShoot(MorganaPreShootKind.Shockwave, (_morganaIsNgPlusDuel ? 0.64f : 0.74f));
                return;
            }

            if (_morganaDuelPhase >= 2 && _morganaBeamCooldown <= 0f && _morganaEclipseBeams.Count == 0)
            {
                _morganaBeamCooldown = (_morganaDuelPhase >= 3 ? 7.6f : 8.5f) * ngScale;
                BeginMorganaPreShoot(MorganaPreShootKind.EclipseBeams, 0.65f);
                return;
            }

            if (_morganaOrbCooldown <= 0f)
            {
                float baseCd = _morganaDuelPhase >= 3 ? 2.70f : (_morganaDuelPhase == 2 ? 3.05f : 3.30f);
                _morganaOrbCooldown = baseCd * ngScale;
                BeginMorganaPreShoot(MorganaPreShootKind.OrbFan, (_morganaIsNgPlusDuel ? 0.60f : 0.70f));
                return;
            }

            if (_morganaCurseCooldown <= 0f)
            {
                float baseCd = _morganaDuelPhase >= 3 ? 5.20f : (_morganaDuelPhase == 2 ? 5.75f : 6.20f);
                _morganaCurseCooldown = baseCd * ngScale;
                BeginMorganaPreShoot(MorganaPreShootKind.CurseWave, 0.60f);
                return;
            }

            if (_morganaDuelPhase >= 3 && _morganaCometCooldown <= 0f && _morganaCometBurstRemaining <= 0)
            {
                _morganaCometBurstRemaining = _morganaIsNgPlusDuel ? 5 : 3;
                _morganaCometBurstTimer = 0.15f;
                _morganaCometCooldown = 8.2f * ngScale;
                _morganaPreShootGlobalGap = 0.45f * ngScale;
                return;
            }

            if (_morganaDuelPhase >= 2 && _morganaMirageCooldown <= 0f && _morganaMirages.Count == 0)
            {
                SpawnMorganaMiragePair();
                _morganaMirageCooldown = (_morganaDuelPhase >= 3 ? 14.0f : 15.5f) * ngScale;
                _morganaPreShootGlobalGap = 0.45f * ngScale;
                return;
            }

            if (_morganaDuelPhase >= 2 && _morganaSoulStealCooldown <= 0f)
            {
                TriggerMorganaSoulStealPulse();
                _morganaSoulStealCooldown = (_morganaDuelPhase >= 3 ? 9.8f : 11.2f) * ngScale;
                _morganaPreShootGlobalGap = 0.40f * ngScale;
            }
        }

        private void UpdateMorganaTeleportPattern(float bossDt, float ngScale)
        {
            if (_morganaTeleportTelegraphLeft > 0f)
            {
                _morganaTeleportTelegraphLeft -= bossDt;
                if (_morganaTeleportMarkerGo != null && _morganaTeleportMarkerSr != null)
                {
                    _morganaTeleportMarkerGo.transform.Rotate(0f, 0f, bossDt * 210f);
                    float prog = 1f - Mathf.Clamp01(_morganaTeleportTelegraphLeft / 0.95f);
                    float sc = Mathf.Lerp(1.85f, 0.78f, prog);
                    _morganaTeleportMarkerGo.transform.localScale = Vector3.one * sc;
                    GetMorganaThemeColors(out Color primary, out Color secondary, out Color accent);
                    Color c = Color.Lerp(primary, accent, prog);
                    if (_morganaDuelPhase >= 3)
                        c = Color.Lerp(c, secondary, 0.35f * prog);
                    _morganaTeleportMarkerSr.color = new Color(c.r, c.g, c.b, 0.58f + 0.42f * prog);
                }

                if (_morganaTeleportTelegraphLeft <= 0f)
                {
                    if (_morganaTeleportMarkerGo != null)
                    {
                        Destroy(_morganaTeleportMarkerGo);
                        _morganaTeleportMarkerGo = null;
                        _morganaTeleportMarkerSr = null;
                    }

                    GetMorganaThemeColors(out Color primary, out Color secondary, out Color accent);

                    // Image remanente (afterimage) + eclat arcanique au depart
                    Vector2 departurePos = _morganaPos;
                    Sprite depSprite = (_morganaAntagSr != null && _morganaAntagSr.sprite != null)
                        ? _morganaAntagSr.sprite
                        : MorganaDuelSpriteAtlas.GetSprite(MorganaAnimPose.SpellCast, _morganaAnimFrame, _morganaDuelPhase >= 3);
                    bool depFlipX = _morganaAntagSr != null && _morganaAntagSr.flipX;
                    Vector3 depWorldPos = _morganaAntagGo != null
                        ? _morganaAntagGo.transform.position
                        : new Vector3(departurePos.x, departurePos.y, 0f);
                    Color afterimageTint = Color.Lerp(primary, GameCatalog.Hex("#c084fc"), 0.35f);
                    _fx?.SpawnAfterimage(
                        depSprite,
                        depWorldPos,
                        depFlipX,
                        new Color(afterimageTint.r, afterimageTint.g, afterimageTint.b, 0.85f),
                        0.42f,
                        Mathf.RoundToInt(-departurePos.y * 100f) + 5);

                    SpawnBurst(departurePos + Vector2.up * 0.65f, 14, primary);
                    SpawnParticle(departurePos, Vector2.zero, 0.42f, primary, ParticleKind.PerfectDodgeRing, 1.20f);

                    // Deplacement instantane + pilier AscensionBeam violet a l'arrivee
                    _morganaPos = _morganaTeleportTarget;
                    Vector2 rel = _morganaPos - WorldConfig.AltarPos;
                    _morganaOrbitAngle = Mathf.Atan2(rel.y, rel.x);

                    Color arrivalViolet = Color.Lerp(primary, GameCatalog.Hex("#a855f7"), 0.50f);
                    SpawnParticle(_morganaPos, Vector2.zero, 0.58f, arrivalViolet, ParticleKind.AscensionBeam, 1.35f);
                    SpawnBurst(_morganaPos + Vector2.up * 0.65f, 16, accent);
                    SpawnBurst(_morganaPos + Vector2.up * 0.55f, 10, _morganaDuelPhase >= 3 ? secondary : arrivalViolet);
                    SpawnParticle(_morganaPos, Vector2.zero, 0.56f, primary, ParticleKind.PerfectDodgeRing, 1.68f);
                    _audio?.PlayAt("boss_seraphina_teleport", _morganaPos);
                    _morganaCastPoseTimer = 0.45f;
                }
                return;
            }

            _morganaTeleportCooldown -= bossDt;
            if (_morganaTeleportCooldown <= 0f)
            {
                _morganaTeleportCooldown = (_morganaDuelPhase >= 3 ? 7.2f : 8.4f) * ngScale;
                Vector2 altar = WorldConfig.AltarPos;
                Vector2 chosen = altar + new Vector2(0f, 8.5f);
                for (int tries = 0; tries < 20; tries++)
                {
                    float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                    float rad = UnityEngine.Random.Range(7.2f, 12.6f);
                    Vector2 cand = altar + new Vector2(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad);
                    if (Vector2.Distance(cand, _morganaPos) < 6.5f) continue;
                    if (Vector2.Distance(cand, _playerPos) < 4.5f) continue;
                    if (IsPointBlocked(cand.x, cand.y, 0.95f)) continue;
                    chosen = cand;
                    break;
                }

                _morganaTeleportTarget = chosen;
                _morganaTeleportTelegraphLeft = 0.95f;
                if (_morganaTeleportMarkerGo != null) Destroy(_morganaTeleportMarkerGo);
                _morganaTeleportMarkerGo = new GameObject("MorganaTeleportSigil");
                _morganaTeleportMarkerGo.transform.position = new Vector3(chosen.x, chosen.y, 0f);
                _morganaTeleportMarkerSr = _morganaTeleportMarkerGo.AddComponent<SpriteRenderer>();
                GetMorganaThemeColors(out Color primary, out _, out Color accent);
                _morganaTeleportMarkerSr.sprite = PixelSpriteFactory.GetRingSprite(
                    "morgana_tp_sigil_" + _morganaThemeScenario,
                    48,
                    new Color(primary.r, primary.g, primary.b, 0.28f),
                    accent,
                    3.6f);
                _morganaTeleportMarkerSr.sortingOrder = -9934;
                if (CrimsonVfxSettings.DecorativeFxEnabled)
                    SpawnBurst(chosen + Vector2.up * 0.2f, 6, primary);
            }
        }

        private void FireMorganaOrbFan(float? lockedAngleRad = null)
        {
            _morganaCastPoseTimer = 0.42f;
            Vector2 origin = _morganaPos + Vector2.up * 0.68f;
            bool playerInvis = IsPlayerInvisible();

            int orbCount = _morganaDuelPhase >= 3 ? 7 : (_morganaDuelPhase == 2 ? 5 : 5);
            if (_morganaIsNgPlusDuel) orbCount += 2;
            float orbSpeed = _morganaDuelPhase >= 3 ? 8.8f : (_morganaDuelPhase == 2 ? 8.2f : 7.6f);
            if (_morganaIsNgPlusDuel) orbSpeed += 0.5f;

            if (playerInvis)
            {
                // Invisibilite : Morgana perd la visee directe -> tir radial aveugle !
                float baseAng = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                for (int i = 0; i < orbCount; i++)
                {
                    float ang = baseAng + i * (Mathf.PI * 2f / orbCount);
                    SpawnMorganaOrb(origin, new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)), orbSpeed * 0.92f, false);
                }
            }
            else
            {
                float baseAng;
                if (lockedAngleRad.HasValue)
                {
                    baseAng = lockedAngleRad.Value;
                }
                else
                {
                    Vector2 aimTarget = _morganaLastKnownPlayerPos + Vector2.up * 0.35f + _playerVelocity * 0.10f;
                    Vector2 toTarget = aimTarget - origin;
                    baseAng = toTarget.sqrMagnitude > 0.01f ? Mathf.Atan2(toTarget.y, toTarget.x) : 0f;
                }
                float spreadDeg = _morganaDuelPhase >= 3 ? 104f : (_morganaDuelPhase == 2 ? 76f : 60f);

                for (int i = 0; i < orbCount; i++)
                {
                    float frac = orbCount > 1 ? ((float)i / (orbCount - 1) - 0.5f) : 0f;
                    float ang = baseAng + frac * spreadDeg * Mathf.Deg2Rad;
                    SpawnMorganaOrb(origin, new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)), orbSpeed, false);
                }
            }

            _audio?.PlayAt("morgana_orb_cast", _morganaPos);
            SpawnBurst(origin, 8, GameCatalog.Hex("#f43f5e"));
        }

        private void FireMorganaLanceWave(float angleOffsetRad)
        {
            _morganaCastPoseTimer = 0.45f;
            Vector2 origin = _morganaPos + Vector2.up * 0.72f;
            int lanceCount = _morganaIsNgPlusDuel ? 12 : 8;
            const float lanceSpeed = 9.2f;

            for (int i = 0; i < lanceCount; i++)
            {
                float ang = angleOffsetRad + i * (Mathf.PI * 2f / lanceCount);
                SpawnMorganaOrb(origin, new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)), lanceSpeed, true);
            }

            _audio?.PlayAt("boss_dawn_lances", _morganaPos);
            SpawnBurst(origin, 12, GameCatalog.Hex("#ff2a55"));
            SpawnParticle(origin, Vector2.zero, 0.40f, GameCatalog.Hex("#fde047"), ParticleKind.PerfectDodgeRing, 1.35f);
        }

        private void SpawnMorganaOrb(Vector2 origin, Vector2 dir, float speed, bool isLance)
        {
            Vector2 norm = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
            GameObject go = new GameObject(isLance ? "MorganaEclipseLance" : "MorganaLunarOrb");
            go.transform.position = new Vector3(origin.x, origin.y, 0f);

            GetMorganaThemeColors(out Color primary, out Color secondary, out Color accent);
            string themeKey = _morganaThemeScenario + (_morganaDuelPhase >= 3 ? "_p3" : "_p1");
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();

            if (isLance)
            {
                float deg = Mathf.Atan2(norm.y, norm.x) * Mathf.Rad2Deg;
                go.transform.rotation = Quaternion.Euler(0f, 0f, deg);
                go.transform.localScale = Vector3.one * 1.05f;
                Color lanceCore = Color.Lerp(secondary, GameCatalog.Hex("#ff2a55"), 0.55f);
                Color lanceRim = Color.Lerp(accent, GameCatalog.Hex("#fda4af"), 0.35f);
                sr.sprite = MorganaAnchorSprites.GetHostileLanceSprite(themeKey, lanceCore, lanceRim);
                sr.color = Color.white;
            }
            else
            {
                go.transform.localScale = Vector3.one * 0.78f;
                // Orbe hostile cramoisi-magenta a pointes : 100% distinct des Ancres dorees-cyan
                Color hostileCore = Color.Lerp(GameCatalog.Hex("#ef1d42"), secondary, 0.45f);
                Color hostileRim = Color.Lerp(GameCatalog.Hex("#ec4899"), primary, _morganaDuelPhase >= 3 ? 0.25f : 0.45f);
                sr.sprite = MorganaAnchorSprites.GetHostileOrbSprite(themeKey, hostileCore, hostileRim);
                sr.color = Color.white;
            }
            sr.sortingOrder = 5435;

            _morganaOrbs.Add(new MorganaOrb
            {
                Go = go,
                Sr = sr,
                Pos = origin,
                Vel = norm * speed,
                LifeLeft = isLance ? 3.6f : 4.0f,
                HitRadius = isLance ? 0.50f : 0.55f,
                IsLance = isLance,
                BaseColor = sr.color
            });
        }

        private void SpawnMorganaCurseWave(int count)
        {
            GetMorganaThemeColors(out Color primary, out Color secondary, out Color accent);
            Color dangerCrimson = GameCatalog.Hex("#ef1d42");
            Color rimCol = _morganaDuelPhase >= 3
                ? Color.Lerp(secondary, dangerCrimson, 0.55f)
                : Color.Lerp(primary, dangerCrimson, 0.42f);
            Color innerFill = Color.Lerp(rimCol, GameCatalog.Hex("#fb7185"), 0.40f);
            string ringKey = "morgana_curse_v2_" + _morganaThemeScenario + "_" + (_morganaDuelPhase >= 3 ? "p3" : "p1");
            Sprite outerSp = PixelSpriteFactory.GetRingSprite(
                ringKey,
                64,
                new Color(rimCol.r, rimCol.g, rimCol.b, 0.22f),
                Color.Lerp(rimCol, accent, 0.25f),
                4.2f);
            Sprite innerSp = PixelSpriteFactory.GetRingSprite(
                ringKey + "_in",
                48,
                new Color(innerFill.r, innerFill.g, innerFill.b, 0.46f),
                accent,
                2.8f);

            Vector2 targetCenter = IsPlayerInvisible() ? _morganaLastKnownPlayerPos : _playerPos;

            for (int i = 0; i < count; i++)
            {
                Vector2 pos;
                if (i == 0)
                {
                    pos = targetCenter + _playerVelocity * 0.25f + UnityEngine.Random.insideUnitCircle * 0.9f;
                }
                else if (i == 1)
                {
                    // Cible aussi les abords de l'Autel pour interdire le camping statique
                    float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                    pos = WorldConfig.AltarPos + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * UnityEngine.Random.Range(3.2f, 5.2f);
                }
                else
                {
                    pos = targetCenter + UnityEngine.Random.insideUnitCircle * 5.2f;
                }

                if (Vector2.Distance(pos, WorldConfig.AltarPos) > MorganaArenaRadius - 1.5f)
                {
                    Vector2 dir = (pos - WorldConfig.AltarPos).normalized;
                    pos = WorldConfig.AltarPos + dir * (MorganaArenaRadius - 2.2f);
                }
                if (IsPointBlocked(pos.x, pos.y, 0.55f)) continue;

                CreateMorganaCurseCircleEntity(pos, outerSp, innerSp, 1.45f, 0.36f, 2.15f, false);
            }

            if (CrimsonVfxSettings.DecorativeFxEnabled)
                SpawnBurst(_morganaPos + Vector2.up * 0.72f, 8, rimCol);
            _audio?.PlayAt("morgana_curse_warn", _morganaPos);
        }

        private void SpawnMorganaTrackingComet()
        {
            GetMorganaThemeColors(out _, out Color secondary, out Color accent);
            Color cometCrimson = GameCatalog.Hex("#ff2a55");
            Color cometGold = GameCatalog.Hex("#fef08a");
            Color cometCore = Color.Lerp(secondary, GameCatalog.Hex("#fb923c"), 0.45f);

            Sprite outerSp = PixelSpriteFactory.GetRingSprite(
                "morgana_comet_outer_v2",
                64,
                new Color(cometCrimson.r, cometCrimson.g, cometCrimson.b, 0.28f),
                cometGold,
                4.4f);
            Sprite innerSp = PixelSpriteFactory.GetRingSprite(
                "morgana_comet_inner_v2",
                48,
                new Color(cometCore.r, cometCore.g, cometCore.b, 0.56f),
                cometGold,
                3.0f);

            Vector2 baseTarget = IsPlayerInvisible()
                ? (WorldConfig.AltarPos + UnityEngine.Random.insideUnitCircle * 11.0f)
                : (_playerPos + _playerVelocity * 0.34f + UnityEngine.Random.insideUnitCircle * 0.85f);

            if (Vector2.Distance(baseTarget, WorldConfig.AltarPos) > MorganaArenaRadius - 1.5f)
                baseTarget = WorldConfig.AltarPos + (baseTarget - WorldConfig.AltarPos).normalized * (MorganaArenaRadius - 1.8f);

            CreateMorganaCurseCircleEntity(baseTarget, outerSp, innerSp, 1.25f, 0.38f, 2.35f, true);
            if (CrimsonVfxSettings.DecorativeFxEnabled)
                SpawnBurst(baseTarget + Vector2.up * 0.25f, 6, accent);
            _audio?.PlayAt("boss_solarius_pillar", baseTarget);
        }

        private void CreateMorganaCurseCircleEntity(
            Vector2 pos, Sprite outerSp, Sprite innerSp,
            float warnDur, float activeDur, float radius, bool isComet)
        {
            GameObject go = new GameObject(isComet ? "MorganaCursedComet" : "MorganaCurseCircle");
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            go.transform.localScale = Vector3.one * (radius / 0.96f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = outerSp;
            sr.sortingOrder = -9938;

            GameObject innerGo = new GameObject(isComet ? "MorganaCometInner" : "MorganaCurseInner");
            innerGo.transform.position = new Vector3(pos.x, pos.y, 0f);
            innerGo.transform.localScale = Vector3.one * 0.12f;
            SpriteRenderer innerSr = innerGo.AddComponent<SpriteRenderer>();
            innerSr.sprite = innerSp;
            innerSr.sortingOrder = -9937;

            _morganaCurseCircles.Add(new MorganaCurseCircle
            {
                Go = go,
                Sr = sr,
                InnerGo = innerGo,
                InnerSr = innerSr,
                Pos = pos,
                Elapsed = 0f,
                WarningDuration = warnDur,
                ActiveDuration = activeDur,
                Radius = radius,
                Detonated = false,
                HitPlayer = false,
                IsComet = isComet
            });
        }

        private void SpawnMorganaRotatingEclipseBeams()
        {
            int count;
            if (_morganaIsNgPlusDuel)
                count = _morganaDuelPhase >= 3 ? 4 : 3;
            else
                count = _morganaDuelPhase >= 3 ? 3 : 2;

            float angSpeed = (_morganaDuelPhase >= 3 ? 0.46f : 0.36f) * (_morganaIsNgPlusDuel ? 1.14f : 1.0f);
            if (UnityEngine.Random.value < 0.5f) angSpeed = -angSpeed;
            float baseOff = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float beamLen = MorganaArenaRadius * 1.02f;

            GetMorganaThemeColors(out Color primary, out Color secondary, out Color accent);
            Color beamTint = _morganaDuelPhase >= 3 ? secondary : primary;
            Sprite rectSp = PixelSpriteFactory.GetSolidRectSprite("morgana_eclipse_beam_rect", 8, 8, Color.white, 8f);

            for (int i = 0; i < count; i++)
            {
                float ang = baseOff + i * (Mathf.PI * 2f / count);

                GameObject go = new GameObject("MorganaEclipseBeam_" + i);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = rectSp;
                sr.color = new Color(beamTint.r, beamTint.g, beamTint.b, 0.38f);
                sr.sortingOrder = 5420;

                GameObject coreGo = new GameObject("MorganaEclipseBeamCore_" + i);
                SpriteRenderer coreSr = coreGo.AddComponent<SpriteRenderer>();
                coreSr.sprite = rectSp;
                coreSr.color = new Color(accent.r, accent.g, accent.b, 0.52f);
                coreSr.sortingOrder = 5421;

                _morganaEclipseBeams.Add(new MorganaEclipseBeam
                {
                    Go = go,
                    Sr = sr,
                    CoreGo = coreGo,
                    CoreSr = coreSr,
                    BaseAngle = ang,
                    AngularSpeed = angSpeed,
                    Length = beamLen,
                    Width = 0.92f,
                    Elapsed = 0f,
                    WarnDuration = 1.35f,
                    ActiveDuration = 3.20f,
                    HitCooldown = 0f
                });
            }

            // Eclat dramatique au foyer des rayons autour de Morgana
            Vector2 flareOrigin = _morganaPos + Vector2.up * 0.55f;
            SpawnBurst(flareOrigin, 14, beamTint);
            SpawnBurst(flareOrigin, 8, accent);
            SpawnParticle(_morganaPos, Vector2.zero, 0.65f, beamTint, ParticleKind.PerfectDodgeRing, 1.85f);
            SpawnParticle(_morganaPos, Vector2.zero, 0.62f, accent, ParticleKind.AscensionBeam, 1.25f);

            _morganaCastPoseTimer = 0.70f;
            _audio?.PlayAt("morgana_curse_warn", _morganaPos);
            SpawnFloatLabel(
                _morganaPos + Vector2.up * 2.35f,
                CrimsonLoc.Pick6(
                    "RAYONS D'ECLIPSE !",
                    "ECLIPSE BEAMS!",
                    "RAYOS DE ECLIPSE!",
                    "FINSTERNISSTRAHLEN!",
                    "RAGGI D'ECLISSI!",
                    "RAIOS DE ECLIPSE!"),
                beamTint);
        }

        private void SpawnMorganaMiragePair()
        {
            for (int i = _morganaMirages.Count - 1; i >= 0; i--)
            {
                if (_morganaMirages[i]?.Go != null) Destroy(_morganaMirages[i].Go);
                if (_morganaMirages[i]?.AuraGo != null) Destroy(_morganaMirages[i].AuraGo);
            }
            _morganaMirages.Clear();

            GetMorganaThemeColors(out Color primary, out _, out Color accent);
            Color spectralTint = Color.Lerp(primary, GameCatalog.Hex("#38bdf8"), 0.42f);
            Sprite auraSp = PixelSpriteFactory.GetRingSprite(
                "morgana_mirage_aura_" + _morganaThemeScenario,
                48,
                new Color(spectralTint.r, spectralTint.g, spectralTint.b, 0.22f),
                accent,
                2.8f);

            for (int i = 0; i < 2; i++)
            {
                float sideAng = _morganaOrbitAngle + (i == 0 ? 2.09f : -2.09f);
                Vector2 pos = WorldConfig.AltarPos + new Vector2(Mathf.Cos(sideAng) * 10.5f, Mathf.Sin(sideAng) * 8.6f);
                if (IsPointBlocked(pos.x, pos.y, 0.75f))
                    pos = WorldConfig.AltarPos + new Vector2(Mathf.Cos(sideAng) * 7.2f, Mathf.Sin(sideAng) * 6.2f);

                GameObject go = new GameObject("MorganaMirage_" + i);
                go.transform.position = new Vector3(pos.x, pos.y, 0f);
                go.transform.localScale = Vector3.one * 1.15f;
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = MorganaDuelSpriteAtlas.GetSprite(MorganaAnimPose.IdleHover, _morganaAnimFrame, _morganaDuelPhase >= 3);
                sr.color = new Color(spectralTint.r, spectralTint.g, spectralTint.b, 0.74f);
                sr.sortingOrder = Mathf.RoundToInt(-pos.y * 100f) + 8;

                GameObject auraGo = new GameObject("MorganaMirageAura_" + i);
                auraGo.transform.position = new Vector3(pos.x, pos.y + 0.35f, 0f);
                auraGo.transform.localScale = Vector3.one * 1.65f;
                SpriteRenderer auraSr = auraGo.AddComponent<SpriteRenderer>();
                auraSr.sprite = auraSp;
                auraSr.sortingOrder = -9941;

                _morganaMirages.Add(new MorganaMirage
                {
                    Go = go,
                    Sr = sr,
                    AuraGo = auraGo,
                    AuraSr = auraSr,
                    Pos = pos,
                    LifeLeft = 9.5f,
                    FireCooldown = 1.85f + i * 0.70f,
                    Index = i
                });

                SpawnBurst(pos + Vector2.up * 0.6f, 10, spectralTint);
                SpawnParticle(pos, Vector2.zero, 0.45f, spectralTint, ParticleKind.PerfectDodgeRing, 1.25f);
            }
            _audio?.PlayAt("boss_seraphina_teleport", _morganaPos);
        }

        private void TriggerMorganaSoulStealPulse()
        {
            GetMorganaThemeColors(out Color primary, out _, out Color accent);
            Vector2 center = WorldConfig.AltarPos;
            SpawnParticle(center, Vector2.zero, 0.80f, primary, ParticleKind.PerfectDodgeRing, 2.6f);
            _audio?.PlayAt("varehim_altar_seal", center);

            int panicked = 0;
            for (int i = 0; i < _roamingGirls.Count && panicked < 6; i++)
            {
                GirlEntity g = _roamingGirls[i];
                if (g == null || Vector2.Distance(g.Pos, center) > 12.5f) continue;
                Vector2 away = (g.Pos - center).sqrMagnitude > 0.05f ? (g.Pos - center).normalized : Vector2.right;
                _panickedGirls[g] = new GirlPanicState
                {
                    PanicTimer = 2.6f,
                    RecharmLockTimer = 0.85f,
                    ZigZagTimer = 0.4f,
                    FleeDir = away,
                    LabelCooldown = 0.3f,
                    DustTimer = 0.1f
                };
                panicked++;
            }

            if (panicked > 0)
            {
                SpawnFloatLabel(
                    center + Vector2.up * 2.2f,
                    CrimsonLoc.Pick6(
                        "VOL D'AMES !",
                        "SOUL STEAL!",
                        "ROBO DE ALMAS!",
                        "SEELENRAUB!",
                        "FURTO D'ANIME!",
                        "ROUBO DE ALMAS!"),
                    accent);
            }
        }

        private void SpawnMorganaShockwave(Vector2 center, float speed)
        {
            GetMorganaThemeColors(out Color primary, out Color secondary, out _);
            Color ringCol = _morganaDuelPhase >= 3 ? secondary : primary;

            GameObject go = new GameObject("MorganaEclipseShockwave");
            go.transform.position = new Vector3(center.x, center.y, 0f);
            go.transform.localScale = Vector3.one * 0.8f;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PixelSpriteFactory.GetRingSprite("morgana_shockwave_" + _morganaThemeScenario, 64, Color.clear, ringCol, 4.5f);
            sr.sortingOrder = 5430;

            _morganaShockwaves.Add(new MorganaShockwave
            {
                Go = go,
                Sr = sr,
                Center = center,
                CurrentRadius = 0.8f,
                MaxRadius = MorganaArenaRadius * 1.05f,
                Speed = speed,
                HitPlayer = false
            });
            _audio?.PlayAt("wolf_boss_shockwave", center);
        }
    }
}
