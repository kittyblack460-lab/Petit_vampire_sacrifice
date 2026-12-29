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
        // - Phase III : Tempete de Lances (8/12 x2 decales 15 deg), Cometes (3/5), Ondes
        // - Une attaque n'est lancee que si CanAddMorganaDanger l'accepte (MorganaRules.cs)
        // =====================================================================
        private void UpdateMorganaDuelPatterns(float bossDt, float worldDt, float realDt)
        {
            if (bossDt <= 0.00001f) return;
            float ngScale = _morganaIsNgPlusDuel ? 0.88f : 1.0f;

            // 0. Teleports telegraphies (toutes phases, sauf en plein pre-shoot)
            if (!IsMorganaRooted())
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
            if (_morganaDuelPhase >= 3 && _morganaLanceStormCooldown <= 0f && _morganaLanceSecondWaveLeft <= 0f && CanAddMorganaDanger(MorganaDanger.Lances))
            {
                _morganaLanceStormCooldown = 6.8f * ngScale;
                BeginMorganaPreShoot(MorganaPreShootKind.LanceStorm, 1.30f);
                return;
            }

            if (_morganaDuelPhase >= 3 && _morganaShockwaveCooldown <= 0f && CanAddMorganaDanger(MorganaDanger.Shockwave))
            {
                _morganaShockwaveCooldown = 9.6f * ngScale;
                BeginMorganaPreShoot(MorganaPreShootKind.Shockwave, 1.30f);
                return;
            }

            if (_morganaDuelPhase >= 2 && _morganaBeamCooldown <= 0f && _morganaEclipseBeams.Count == 0 && CanAddMorganaDanger(MorganaDanger.Beams))
            {
                _morganaBeamCooldown = (_morganaDuelPhase >= 3 ? 7.6f : 8.5f) * ngScale;
                BeginMorganaPreShoot(MorganaPreShootKind.EclipseBeams, 0.65f);
                return;
            }

            if (_morganaOrbCooldown <= 0f && !IsMorganaOrbVolleyBusy() && CanAddMorganaDanger(MorganaDanger.Orbs))
            {
                float baseCd = _morganaDuelPhase >= 3 ? 2.70f : (_morganaDuelPhase == 2 ? 3.05f : 3.30f);
                _morganaOrbCooldown = baseCd * ngScale;
                BeginMorganaPreShoot(MorganaPreShootKind.OrbFan, GetMorganaOrbWarnSec());
                return;
            }

            if (_morganaCurseCooldown <= 0f && CanAddMorganaDanger(MorganaDanger.Curse))
            {
                float baseCd = _morganaDuelPhase >= 3 ? 5.20f : (_morganaDuelPhase == 2 ? 5.75f : 6.20f);
                _morganaCurseCooldown = baseCd * ngScale;
                BeginMorganaPreShoot(MorganaPreShootKind.CurseWave, 0.45f);
                return;
            }

            if (_morganaDuelPhase >= 3 && _morganaCometCooldown <= 0f && _morganaCometBurstRemaining <= 0 && CanAddMorganaDanger(MorganaDanger.Comets))
            {
                _morganaCometBurstRemaining = _morganaIsNgPlusDuel ? 5 : 3;
                _morganaCometBurstTimer = 0.15f;
                _morganaCometCooldown = 8.2f * ngScale;
                _morganaPreShootGlobalGap = 0.45f * ngScale;
                return;
            }

            if (_morganaDuelPhase >= 2 && _morganaMirageCooldown <= 0f && _morganaMirages.Count == 0 && CanAddMorganaDanger(MorganaDanger.Orbs))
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
                    float sc = Mathf.Lerp(1.40f, 0.85f, prog);
                    _morganaTeleportMarkerGo.transform.localScale = Vector3.one * sc;
                    _morganaTeleportMarkerSr.color = new Color(1f, 1f, 1f, 0.58f + 0.42f * prog);
                }

                if (_morganaTeleportTelegraphLeft <= 0f)
                {
                    if (_morganaTeleportMarkerGo != null)
                    {
                        Destroy(_morganaTeleportMarkerGo);
                        _morganaTeleportMarkerGo = null;
                        _morganaTeleportMarkerSr = null;
                    }

                    // Image remanente (afterimage) + eclat arcanique au depart
                    Vector2 departurePos = _morganaPos;
                    Sprite depSprite = (_morganaAntagSr != null && _morganaAntagSr.sprite != null)
                        ? _morganaAntagSr.sprite
                        : MorganaDuelSpriteAtlas.GetSprite(MorganaAnimPose.SpellCast, _morganaAnimFrame, _morganaDuelPhase >= 3);
                    bool depFlipX = _morganaAntagSr != null && _morganaAntagSr.flipX;
                    Vector3 depWorldPos = _morganaAntagGo != null
                        ? _morganaAntagGo.transform.position
                        : new Vector3(departurePos.x, departurePos.y, 0f);
                    Color afterimageTint = Color.Lerp(MorganaSignatureViolet, GameCatalog.Hex("#c084fc"), 0.35f);
                    _fx?.SpawnAfterimage(
                        depSprite,
                        depWorldPos,
                        depFlipX,
                        new Color(afterimageTint.r, afterimageTint.g, afterimageTint.b, 0.85f),
                        0.42f,
                        Mathf.RoundToInt(-departurePos.y * 100f) + 5);

                    PlayMorganaFx("teleport", departurePos + Vector2.up * 2.55f, 1.15f, 0.48f, 5441);

                    // Deplacement instantane + discret eclat dore a l'arrivee
                    _morganaPos = _morganaTeleportTarget;
                    Vector2 rel = _morganaPos - WorldConfig.AltarPos;
                    _morganaOrbitAngle = Mathf.Atan2(rel.y, rel.x);

                    PlayMorganaFx("teleport", _morganaPos + Vector2.up * 2.55f, 1.15f, 0.55f, 5441);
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
                    float rad = UnityEngine.Random.Range(MorganaTeleportMinRadius, MorganaTeleportMaxRadius);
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
                _morganaTeleportMarkerSr.sprite = MorganaFxArt.Get("teleport_marque");
                _morganaTeleportMarkerSr.sortingOrder = -9934;
                if (CrimsonVfxSettings.DecorativeFxEnabled)
                    SpawnBurst(chosen + Vector2.up * 0.2f, 6, MorganaSignatureViolet);
            }
        }

        private void FireMorganaLanceWave(float angleOffsetRad)
        {
            _morganaCastPoseTimer = 0.45f;
            Vector2 origin = _morganaPos + Vector2.up * 0.72f;
            int lanceCount = GetMorganaLanceCount();
            const float lanceSpeed = 9.2f;

            for (int i = 0; i < lanceCount; i++)
            {
                float ang = angleOffsetRad + i * (Mathf.PI * 2f / lanceCount);
                SpawnMorganaOrb(origin, new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)), lanceSpeed, true);
            }

            _audio?.PlayAt("boss_dawn_lances", _morganaPos);
            SpawnBurst(origin, 10, MorganaDangerRed);
        }

        private void SpawnMorganaOrb(Vector2 origin, Vector2 dir, float speed, bool isLance)
        {
            Vector2 norm = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
            GameObject go = new GameObject(isLance ? "MorganaEclipseLance" : "MorganaLunarOrb");
            go.transform.position = new Vector3(origin.x, origin.y, 0f);

            // Rouge fixe a coeur clair sur toutes les cartes : ce qui est rouge tue
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            if (isLance)
            {
                go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(norm.y, norm.x) * Mathf.Rad2Deg);
                sr.sprite = MorganaFxArt.Get("lance");
            }
            else
            {
                go.transform.localScale = Vector3.one * MorganaOrbChargeScale;
                sr.sprite = MorganaFxArt.Get("orbe");
            }
            sr.color = Color.white;
            sr.sortingOrder = 5435;

            _morganaOrbs.Add(new MorganaOrb
            {
                Go = go,
                Sr = sr,
                Pos = origin,
                Vel = norm * speed,
                LifeLeft = isLance ? 3.6f : 4.0f,
                HitRadius = isLance ? 0.50f : MorganaOrbHitRadius,
                IsLance = isLance,
                BaseColor = sr.color
            });
        }

        private void SpawnMorganaCurseWave(int count)
        {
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

                CreateMorganaCurseCircleEntity(pos, 1.45f, 0.36f, 2.15f, false);
            }

            if (CrimsonVfxSettings.DecorativeFxEnabled)
                SpawnBurst(_morganaPos + Vector2.up * 0.72f, 8, MorganaDangerRed);
            _audio?.PlayAt("morgana_curse_warn", _morganaPos);
        }

        private void SpawnMorganaTrackingComet()
        {
            Vector2 baseTarget = IsPlayerInvisible()
                ? (WorldConfig.AltarPos + UnityEngine.Random.insideUnitCircle * 11.0f)
                : (_playerPos + _playerVelocity * 0.34f + UnityEngine.Random.insideUnitCircle * 0.85f);

            if (Vector2.Distance(baseTarget, WorldConfig.AltarPos) > MorganaArenaRadius - 1.5f)
                baseTarget = WorldConfig.AltarPos + (baseTarget - WorldConfig.AltarPos).normalized * (MorganaArenaRadius - 1.8f);

            CreateMorganaCurseCircleEntity(baseTarget, 1.40f, 0.38f, 2.35f, true);
            _audio?.PlayAt("boss_solarius_pillar", baseTarget);
        }

        // Dessin : MorganaTelegraphs.cs
        private void CreateMorganaCurseCircleEntity(Vector2 pos, float warnDur, float activeDur, float radius, bool isComet)
        {
            _morganaCurseCircles.Add(new MorganaCurseCircle
            {
                Pos = pos,
                WarningDuration = warnDur,
                ActiveDuration = activeDur,
                Radius = radius,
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

            for (int i = 0; i < count; i++)
            {
                float ang = baseOff + i * (Mathf.PI * 2f / count);

                _morganaEclipseBeams.Add(new MorganaEclipseBeam
                {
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

            Vector2 flareOrigin = _morganaPos + Vector2.up * 0.55f;
            SpawnBurst(flareOrigin, 10, MorganaDangerRed);

            _morganaCastPoseTimer = 0.70f;
            _audio?.PlayAt("morgana_curse_warn", _morganaPos);
        }

        private void SpawnMorganaMiragePair()
        {
            for (int i = _morganaMirages.Count - 1; i >= 0; i--)
            {
                if (_morganaMirages[i]?.Go != null) Destroy(_morganaMirages[i].Go);
                if (_morganaMirages[i]?.AuraGo != null) Destroy(_morganaMirages[i].AuraGo);
            }
            _morganaMirages.Clear();

            GetMorganaThemeColors(out Color primary, out _, out _);
            Color spectralTint = Color.Lerp(primary, GameCatalog.Hex("#38bdf8"), 0.42f);

            for (int i = 0; i < 2; i++)
            {
                float sideAng = _morganaOrbitAngle + (i == 0 ? 2.09f : -2.09f);
                Vector2 pos = WorldConfig.AltarPos + new Vector2(Mathf.Cos(sideAng) * 9.4f, Mathf.Sin(sideAng) * 7.8f);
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
                auraGo.transform.localScale = Vector3.one * 1.35f;
                SpriteRenderer auraSr = auraGo.AddComponent<SpriteRenderer>();
                auraSr.sprite = MorganaFxArt.Get("mirage_aura");
                auraSr.sortingOrder = sr.sortingOrder - 1;

                _morganaMirages.Add(new MorganaMirage
                {
                    Go = go,
                    Sr = sr,
                    AuraGo = auraGo,
                    AuraSr = auraSr,
                    Pos = pos,
                    LifeLeft = 9.5f,
                    FireCooldown = 2.60f + i * 1.10f,
                    Index = i
                });

                SpawnBurst(pos + Vector2.up * 0.6f, 10, spectralTint);
                SpawnParticle(pos, Vector2.zero, 0.45f, spectralTint, ParticleKind.PerfectDodgeRing, 1.25f);
            }
            _audio?.PlayAt("boss_seraphina_teleport", _morganaPos);
        }

        private void TriggerMorganaSoulStealPulse()
        {
            Vector2 center = WorldConfig.AltarPos;
            _fx?.SpawnSoftRing(center, "morgana_soul_steal_crimson", GameCatalog.Hex("#c81e3a"), 0.5f, 6.2f, 0.68f, 5150, 0.50f);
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
                    MorganaSignatureViolet);
            }
        }

        private void SpawnMorganaShockwave(Vector2 center, float speed, float gapAngle, bool harmless)
        {
            _morganaShockwaves.Add(new MorganaShockwave
            {
                Center = center,
                CurrentRadius = 0.8f,
                MaxRadius = MorganaArenaRadius * 0.92f,
                Speed = speed,
                GapAngle = gapAngle,
                Harmless = harmless,
                HitPlayer = false
            });
            _audio?.PlayAt("wolf_boss_shockwave", center);
        }
    }
}
