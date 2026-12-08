using System;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // PATTERNS MULTI-PHASES DE MORGANA, CONTRE-ECLIPSE & GOD MODE LUDIQUE
        // - Phase I   : Teleports telegraphies, eventails rapides, cercles, sbires
        // - Phase II  : Rayons Rotatifs (2-4), 2 Mirages, Vol d'Ames
        // - Phase III : Tempete de Lances (10/14 x2 decales 15°), Cometes (3/5), Ondes
        // - Contre-Eclipse (Esquive Parfaite) + Recul/Dispersion God Mode (2-3 fideles)
        // =====================================================================
        private void UpdateMorganaDuelPatterns(float bossDt, float worldDt, float realDt)
        {
            if (bossDt <= 0.00001f) return;
            float ngScale = _morganaIsNgPlusDuel ? 0.86f : 1.0f;

            // 0. Teleports telegraphies (toutes phases)
            UpdateMorganaTeleportPattern(bossDt, ngScale);

            // 1. Salves d'orbes lunaires rapides (11.2 - 12.5 u/s)
            _morganaOrbCooldown -= bossDt;
            if (_morganaOrbCooldown <= 0f)
            {
                FireMorganaOrbFan();
                float baseCd = _morganaDuelPhase >= 3 ? 1.85f : (_morganaDuelPhase == 2 ? 2.15f : 2.35f);
                _morganaOrbCooldown = baseCd * ngScale;
            }

            // 2. Cercles lunaires maudits au sol (des la Phase I, y compris abords de l'Autel)
            _morganaCurseCooldown -= bossDt;
            if (_morganaCurseCooldown <= 0f)
            {
                _morganaCastPoseTimer = 0.50f;
                int circleCount = _morganaDuelPhase >= 3 ? 3 : (_morganaDuelPhase == 2 ? 3 : 2);
                if (_morganaIsNgPlusDuel) circleCount += 1;
                SpawnMorganaCurseWave(circleCount);
                float baseCd = _morganaDuelPhase >= 3 ? 3.95f : (_morganaDuelPhase == 2 ? 4.35f : 4.75f);
                _morganaCurseCooldown = baseCd * ngScale;
            }

            // 3. Invocations de sbires loyaux (ne fuient jamais aux sacrifices)
            _morganaSummonCooldown -= bossDt;
            if (_morganaSummonCooldown <= 0f)
            {
                SpawnMorganaLoyalMinionIfNeeded();
                _morganaSummonCooldown = (_morganaDuelPhase >= 3 ? 5.6f : 6.8f) * ngScale;
            }

            // === PHASE II & III ===
            if (_morganaDuelPhase >= 2)
            {
                // 4. Rayons d'Eclipse Rotatifs (2/3 Normal ; 3/4 NG+)
                _morganaBeamCooldown -= bossDt;
                if (_morganaBeamCooldown <= 0f && _morganaEclipseBeams.Count == 0)
                {
                    SpawnMorganaRotatingEclipseBeams();
                    _morganaBeamCooldown = (_morganaDuelPhase >= 3 ? 5.8f : 6.6f) * ngScale;
                }

                // 5. Mirages de Morgana (2 illusions tirant des salves croisees)
                _morganaMirageCooldown -= bossDt;
                if (_morganaMirageCooldown <= 0f && _morganaMirages.Count == 0)
                {
                    SpawnMorganaMiragePair();
                    _morganaMirageCooldown = (_morganaDuelPhase >= 3 ? 11.2f : 12.6f) * ngScale;
                }

                // 6. Vol d'Ames (panique brievement les etudiantes proches de l'Autel)
                _morganaSoulStealCooldown -= bossDt;
                if (_morganaSoulStealCooldown <= 0f)
                {
                    TriggerMorganaSoulStealPulse();
                    _morganaSoulStealCooldown = (_morganaDuelPhase >= 3 ? 8.2f : 9.4f) * ngScale;
                }
            }

            // === PHASE III : ECLIPSE TOTALE ===
            if (_morganaDuelPhase >= 3)
            {
                // 7. Tempete de Lances (double vague radiale decalee de 15 degres a 13.8 u/s)
                if (_morganaLanceSecondWaveLeft > 0f)
                {
                    _morganaLanceSecondWaveLeft -= bossDt;
                    if (_morganaLanceSecondWaveLeft <= 0f)
                    {
                        FireMorganaLanceWave(_morganaLanceWaveAngleOffset + 15f * Mathf.Deg2Rad);
                    }
                }
                else
                {
                    _morganaLanceStormCooldown -= bossDt;
                    if (_morganaLanceStormCooldown <= 0f)
                    {
                        _morganaLanceWaveAngleOffset = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                        FireMorganaLanceWave(_morganaLanceWaveAngleOffset);
                        _morganaLanceSecondWaveLeft = 0.42f;
                        _morganaLanceStormCooldown = 4.9f * ngScale;
                    }
                }

                // 8. Pluie de Cometes Maudites (3 Normal / 5 NG+ suivant la course du joueur)
                if (_morganaCometBurstRemaining > 0)
                {
                    _morganaCometBurstTimer -= bossDt;
                    if (_morganaCometBurstTimer <= 0f)
                    {
                        SpawnMorganaTrackingComet();
                        _morganaCometBurstRemaining--;
                        _morganaCometBurstTimer = 0.36f;
                    }
                }
                else
                {
                    _morganaCometCooldown -= bossDt;
                    if (_morganaCometCooldown <= 0f)
                    {
                        _morganaCometBurstRemaining = _morganaIsNgPlusDuel ? 5 : 3;
                        _morganaCometBurstTimer = 0.05f;
                        _morganaCometCooldown = 6.2f * ngScale;
                    }
                }

                // 9. Onde de Choc Concentrique (a traverser au Bat Dash -> Contre-Eclipse !)
                _morganaShockwaveCooldown -= bossDt;
                if (_morganaShockwaveCooldown <= 0f)
                {
                    SpawnMorganaShockwave(_morganaPos, _morganaIsNgPlusDuel ? 13.0f : 11.4f);
                    _morganaShockwaveCooldown = 7.4f * ngScale;
                }
            }
        }

        private void UpdateMorganaTeleportPattern(float bossDt, float ngScale)
        {
            if (_morganaTeleportTelegraphLeft > 0f)
            {
                _morganaTeleportTelegraphLeft -= bossDt;
                if (_morganaTeleportMarkerGo != null && _morganaTeleportMarkerSr != null)
                {
                    _morganaTeleportMarkerGo.transform.Rotate(0f, 0f, bossDt * 180f);
                    float prog = 1f - Mathf.Clamp01(_morganaTeleportTelegraphLeft / 0.72f);
                    float sc = Mathf.Lerp(1.65f, 0.75f, prog);
                    _morganaTeleportMarkerGo.transform.localScale = Vector3.one * sc;
                    GetMorganaThemeColors(out Color primary, out _, out Color accent);
                    Color c = Color.Lerp(primary, accent, prog);
                    _morganaTeleportMarkerSr.color = new Color(c.r, c.g, c.b, 0.55f + 0.45f * prog);
                }

                if (_morganaTeleportTelegraphLeft <= 0f)
                {
                    if (_morganaTeleportMarkerGo != null)
                    {
                        Destroy(_morganaTeleportMarkerGo);
                        _morganaTeleportMarkerGo = null;
                        _morganaTeleportMarkerSr = null;
                    }

                    GetMorganaThemeColors(out Color primary, out _, out Color accent);
                    SpawnBurst(_morganaPos + Vector2.up * 0.6f, 12, primary);
                    _morganaPos = _morganaTeleportTarget;
                    Vector2 rel = _morganaPos - WorldConfig.AltarPos;
                    _morganaOrbitAngle = Mathf.Atan2(rel.y, rel.x);
                    SpawnBurst(_morganaPos + Vector2.up * 0.6f, 16, accent);
                    SpawnParticle(_morganaPos, Vector2.zero, 0.55f, primary, ParticleKind.PerfectDodgeRing, 1.55f);
                    _audio?.PlayAt("boss_seraphina_teleport", _morganaPos);
                    _morganaCastPoseTimer = 0.45f;
                }
                return;
            }

            _morganaTeleportCooldown -= bossDt;
            if (_morganaTeleportCooldown <= 0f)
            {
                _morganaTeleportCooldown = (_morganaDuelPhase >= 3 ? 5.6f : 6.8f) * ngScale;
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
                _morganaTeleportTelegraphLeft = 0.72f;
                if (_morganaTeleportMarkerGo != null) Destroy(_morganaTeleportMarkerGo);
                _morganaTeleportMarkerGo = new GameObject("MorganaTeleportSigil");
                _morganaTeleportMarkerGo.transform.position = new Vector3(chosen.x, chosen.y, 0f);
                _morganaTeleportMarkerSr = _morganaTeleportMarkerGo.AddComponent<SpriteRenderer>();
                GetMorganaThemeColors(out Color primary, out _, out Color accent);
                _morganaTeleportMarkerSr.sprite = PixelSpriteFactory.GetRingSprite(
                    "morgana_tp_sigil_" + _morganaThemeScenario,
                    48,
                    new Color(primary.r, primary.g, primary.b, 0.22f),
                    accent,
                    3.2f);
                _morganaTeleportMarkerSr.sortingOrder = -9934;
            }
        }

        private void FireMorganaOrbFan()
        {
            _morganaCastPoseTimer = 0.42f;
            Vector2 origin = _morganaPos + Vector2.up * 0.68f;
            bool playerInvis = IsPlayerInvisible();

            int orbCount = _morganaDuelPhase >= 3 ? 7 : (_morganaDuelPhase == 2 ? 5 : 5);
            if (_morganaIsNgPlusDuel) orbCount += 2;
            float orbSpeed = _morganaDuelPhase >= 3 ? 12.5f : (_morganaDuelPhase == 2 ? 11.9f : 11.2f);
            if (_morganaIsNgPlusDuel) orbSpeed += 0.7f;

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
                Vector2 aimTarget = _morganaLastKnownPlayerPos + Vector2.up * 0.35f + _playerVelocity * 0.16f;
                Vector2 toTarget = aimTarget - origin;
                float baseAng = toTarget.sqrMagnitude > 0.01f ? Mathf.Atan2(toTarget.y, toTarget.x) : 0f;
                float spreadDeg = _morganaDuelPhase >= 3 ? 108f : (_morganaDuelPhase == 2 ? 78f : 62f);

                for (int i = 0; i < orbCount; i++)
                {
                    float frac = orbCount > 1 ? ((float)i / (orbCount - 1) - 0.5f) : 0f;
                    float ang = baseAng + frac * spreadDeg * Mathf.Deg2Rad;
                    SpawnMorganaOrb(origin, new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)), orbSpeed, false);
                }
            }

            GetMorganaThemeColors(out Color primary, out Color secondary, out _);
            _audio?.PlayAt("morgana_orb_cast", _morganaPos);
            SpawnBurst(origin, 7, _morganaDuelPhase >= 3 ? secondary : primary);
        }

        private void FireMorganaLanceWave(float angleOffsetRad)
        {
            _morganaCastPoseTimer = 0.45f;
            Vector2 origin = _morganaPos + Vector2.up * 0.72f;
            int lanceCount = _morganaIsNgPlusDuel ? 14 : 10;
            const float lanceSpeed = 13.8f;

            for (int i = 0; i < lanceCount; i++)
            {
                float ang = angleOffsetRad + i * (Mathf.PI * 2f / lanceCount);
                SpawnMorganaOrb(origin, new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)), lanceSpeed, true);
            }

            _audio?.PlayAt("boss_dawn_lances", _morganaPos);
            SpawnBurst(origin, 10, GameCatalog.Hex("#fde047"));
        }

        private void SpawnMorganaOrb(Vector2 origin, Vector2 dir, float speed, bool isLance)
        {
            Vector2 norm = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
            GameObject go = new GameObject(isLance ? "MorganaEclipseLance" : "MorganaLunarOrb");
            go.transform.position = new Vector3(origin.x, origin.y, 0f);

            GetMorganaThemeColors(out Color primary, out Color secondary, out Color accent);
            Color coreCol = isLance ? secondary : (_morganaDuelPhase >= 3 ? secondary : primary);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();

            if (isLance)
            {
                float deg = Mathf.Atan2(norm.y, norm.x) * Mathf.Rad2Deg;
                go.transform.rotation = Quaternion.Euler(0f, 0f, deg);
                go.transform.localScale = new Vector3(1.15f, 0.34f, 1f);
                sr.sprite = PixelSpriteFactory.GetSolidRectSprite("morgana_lance_rect", 12, 6, Color.white, 12f);
                sr.color = Color.Lerp(coreCol, accent, 0.35f);
            }
            else
            {
                go.transform.localScale = Vector3.one * 0.56f;
                sr.sprite = PixelSpriteFactory.GetRingSprite(
                    "morgana_orb_" + _morganaThemeScenario + "_" + (_morganaDuelPhase >= 3 ? "p3" : "p1"),
                    24,
                    coreCol,
                    accent,
                    2.5f);
                sr.color = Color.white;
            }
            sr.sortingOrder = 5435;

            _morganaOrbs.Add(new MorganaOrb
            {
                Go = go,
                Sr = sr,
                Pos = origin,
                Vel = norm * speed,
                LifeLeft = isLance ? 2.6f : 3.0f,
                HitRadius = isLance ? 0.50f : 0.55f,
                IsLance = isLance,
                BaseColor = sr.color
            });
        }

        private void SpawnMorganaCurseWave(int count)
        {
            GetMorganaThemeColors(out Color primary, out Color secondary, out Color accent);
            Color rimCol = _morganaDuelPhase >= 3 ? secondary : primary;
            string ringKey = "morgana_curse_" + _morganaThemeScenario + "_" + (_morganaDuelPhase >= 3 ? "p3" : "p1");
            Sprite outerSp = PixelSpriteFactory.GetRingSprite(ringKey, 64, new Color(rimCol.r, rimCol.g, rimCol.b, 0.16f), rimCol, 3.5f);
            Sprite innerSp = PixelSpriteFactory.GetRingSprite(ringKey + "_in", 48, new Color(rimCol.r, rimCol.g, rimCol.b, 0.38f), accent, 2.2f);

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

                CreateMorganaCurseCircleEntity(pos, outerSp, innerSp, 1.15f, 0.36f, 2.15f, false);
            }
            _audio?.PlayAt("morgana_curse_warn", _morganaPos);
        }

        private void SpawnMorganaTrackingComet()
        {
            GetMorganaThemeColors(out _, out Color secondary, out Color accent);
            Sprite outerSp = PixelSpriteFactory.GetRingSprite("morgana_comet_outer", 64, new Color(secondary.r, secondary.g, secondary.b, 0.22f), accent, 4.0f);
            Sprite innerSp = PixelSpriteFactory.GetRingSprite("morgana_comet_inner", 48, new Color(1f, 0.45f, 0.15f, 0.48f), GameCatalog.Hex("#fef08a"), 2.5f);

            Vector2 baseTarget = IsPlayerInvisible()
                ? (WorldConfig.AltarPos + UnityEngine.Random.insideUnitCircle * 11.0f)
                : (_playerPos + _playerVelocity * 0.34f + UnityEngine.Random.insideUnitCircle * 0.85f);

            if (Vector2.Distance(baseTarget, WorldConfig.AltarPos) > MorganaArenaRadius - 1.5f)
                baseTarget = WorldConfig.AltarPos + (baseTarget - WorldConfig.AltarPos).normalized * (MorganaArenaRadius - 1.8f);

            CreateMorganaCurseCircleEntity(baseTarget, outerSp, innerSp, 0.90f, 0.38f, 2.35f, true);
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

            float angSpeed = (_morganaDuelPhase >= 3 ? 0.68f : 0.52f) * (_morganaIsNgPlusDuel ? 1.18f : 1.0f);
            if (UnityEngine.Random.value < 0.5f) angSpeed = -angSpeed;
            float baseOff = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float beamLen = MorganaArenaRadius * 1.02f;

            GetMorganaThemeColors(out Color primary, out Color secondary, out Color accent);
            Sprite rectSp = PixelSpriteFactory.GetSolidRectSprite("morgana_eclipse_beam_rect", 8, 8, Color.white, 8f);

            for (int i = 0; i < count; i++)
            {
                float ang = baseOff + i * (Mathf.PI * 2f / count);

                GameObject go = new GameObject("MorganaEclipseBeam_" + i);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = rectSp;
                sr.color = new Color(primary.r, primary.g, primary.b, 0.35f);
                sr.sortingOrder = 5420;

                GameObject coreGo = new GameObject("MorganaEclipseBeamCore_" + i);
                SpriteRenderer coreSr = coreGo.AddComponent<SpriteRenderer>();
                coreSr.sprite = rectSp;
                coreSr.color = new Color(accent.r, accent.g, accent.b, 0.45f);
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
                    WarnDuration = 0.95f,
                    ActiveDuration = 3.20f,
                    HitCooldown = 0f
                });
            }

            _morganaCastPoseTimer = 0.70f;
            _audio?.PlayAt("morgana_curse_warn", _morganaPos);
            SpawnFloatLabel(
                _morganaPos + Vector2.up * 2.35f,
                CrimsonLoc.Pick("RAYONS D'ECLIPSE !", "ECLIPSE BEAMS!", "RAYOS DE ECLIPSE!"),
                _morganaDuelPhase >= 3 ? secondary : primary);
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
            Sprite auraSp = PixelSpriteFactory.GetRingSprite("morgana_mirage_aura_" + _morganaThemeScenario, 48, new Color(primary.r, primary.g, primary.b, 0.18f), accent, 2.5f);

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
                sr.sprite = MorganaMageSprite.GetSprite(0);
                sr.color = new Color(primary.r, primary.g, primary.b, 0.72f);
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
                    LifeLeft = 9.0f,
                    FireCooldown = 1.25f + i * 0.55f,
                    Index = i
                });

                SpawnBurst(pos + Vector2.up * 0.6f, 10, primary);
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
                    CrimsonLoc.Pick("VOL D'AMES !", "SOUL STEAL!", "ROBO DE ALMAS!"),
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

        private void SpawnMorganaLoyalMinionIfNeeded()
        {
            int activeMinions = CountActiveNonRetreatingEnemies();
            int maxMinions = (_morganaIsNgPlusDuel && _morganaDuelPhase >= 2) ? 3 : 2;
            if (activeMinions >= maxMinions) return;

            Vector2 spot = FindSafeSummonPointAround(_morganaPos, 3.2f, 6.4f);
            EnemyKind minion;
            if (_morganaDuelPhase >= 3)
                minion = (activeMinions % 2 == 0) ? EnemyKind.WerewolfAlpha : EnemyKind.HunterElite;
            else if (_morganaDuelPhase == 2)
                minion = (activeMinions % 2 == 0) ? EnemyKind.HunterElite : EnemyKind.WerewolfAlpha;
            else
                minion = (activeMinions == 0) ? EnemyKind.Werewolf : EnemyKind.Hunter;

            GetMorganaThemeColors(out Color primary, out _, out _);
            SpawnBurst(spot + Vector2.up * 0.5f, 10, primary);
            SpawnEnemyAt(minion, spot, 26f, false, true);
        }
    }
}
