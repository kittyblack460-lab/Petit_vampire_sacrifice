using System;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // MISES A JOUR DES PROJECTILES, CERCLES, RAYONS, MIRAGES & ONDES DE MORGANA
        // + RESOLUTION D'IMPACT : CONTRE-ECLIPSE / GOD MODE LUDIQUE / MORT
        // =====================================================================
        private float _morganaLanceTrailCd;
        private float _morganaBeamSparkCd;
        private float _morganaBeamActivateFxCd;

        private void UpdateMorganaOrbs(float dt)
        {
            bool frozen = IsFreezeSuperActive();
            Vector2 playerCenter = _playerPos + Vector2.up * 0.35f;
            bool allowDecorative = CrimsonVfxSettings.DecorativeFxEnabled && !frozen;
            if (_morganaLanceTrailCd > 0f)
                _morganaLanceTrailCd = Mathf.Max(0f, _morganaLanceTrailCd - dt);
            int lanceTrailSpawnsThisTick = 0;

            for (int i = _morganaOrbs.Count - 1; i >= 0; i--)
            {
                MorganaOrb o = _morganaOrbs[i];
                if (o == null || o.Go == null)
                {
                    _morganaOrbs.RemoveAt(i);
                    continue;
                }

                if (frozen)
                {
                    if (o.Sr != null) o.Sr.color = GameCatalog.Hex("#bae6fd");
                    continue;
                }
                if (o.Sr != null) o.Sr.color = o.BaseColor;

                o.LifeLeft -= dt;
                o.Age += dt;
                // Une orbe demarre lentement : on la voit partir avant qu'elle file
                float launch = o.IsLance ? 1f : Mathf.Lerp(0.25f, 1f, Mathf.SmoothStep(0f, 1f, o.Age / MorganaOrbLaunchEaseSec));
                o.Pos += o.Vel * (dt * launch);

                if (o.LifeLeft <= 0f || Vector2.Distance(o.Pos, WorldConfig.AltarPos) > MorganaArenaRadius + 1.8f || IsPointBlocked(o.Pos.x, o.Pos.y, 0.22f))
                {
                    if (!o.IsLance) AddMorganaOrbImpact(o.Pos, 1f);
                    Destroy(o.Go);
                    _morganaOrbs.RemoveAt(i);
                    continue;
                }

                o.Go.transform.position = new Vector3(o.Pos.x, o.Pos.y, 0f);
                SetMorganaOrbFrame(o);
                if (!o.IsLance)
                {
                    o.Go.transform.localScale = Vector3.one * Mathf.Lerp(MorganaOrbChargeScale, 1f, o.Age / MorganaOrbLaunchEaseSec);
                }
                else if (allowDecorative && _morganaLanceTrailCd <= 0f && lanceTrailSpawnsThisTick < 2)
                {
                    Vector2 tailOffset = o.Vel.sqrMagnitude > 0.01f ? (-o.Vel.normalized * 0.28f) : Vector2.zero;
                    SpawnBurst(o.Pos + tailOffset, 1, MorganaDangerRed);
                    lanceTrailSpawnsThisTick++;
                }

                float hitDist = _dashInvulnTimer > 0f ? (o.HitRadius + 0.38f) : o.HitRadius;
                if (Vector2.Distance(o.Pos, playerCenter) < hitDist)
                {
                    Vector2 hitPos = o.Pos;
                    bool isLance = o.IsLance;
                    Destroy(o.Go);
                    _morganaOrbs.RemoveAt(i);

                    if (HandleMorganaPlayerHit(hitPos, isLance, isLance ? "morgana_lance" : "morgana_orb"))
                        return;
                }
            }

            if (!frozen) UpdateMorganaOrbImpacts(dt);
            if (lanceTrailSpawnsThisTick > 0)
                _morganaLanceTrailCd = 0.045f;
        }

        private void UpdateMorganaCurseCircles(float dt)
        {
            if (IsFreezeSuperActive()) return;

            for (int i = _morganaCurseCircles.Count - 1; i >= 0; i--)
            {
                MorganaCurseCircle c = _morganaCurseCircles[i];
                c.Elapsed += dt;
                if (c.Elapsed >= c.WarningDuration)
                {
                    if (!c.Detonated)
                    {
                        c.Detonated = true;
                        SpawnBurst(c.Pos + Vector2.up * 0.25f, c.IsComet ? 14 : 8, MorganaDangerRed);
                        SpawnBurst(c.Pos + Vector2.up * 0.25f, 5, MorganaDangerEdge);
                        if (c.IsComet && CrimsonVfxSettings.ScreenShakeEnabled)
                            TriggerShake(0.14f, 0.16f);
                        _audio?.PlayAt("morgana_curse_boom", c.Pos);
                    }

                    // Les pieds du joueur comptent : c'est ce que montre le disque au sol
                    float checkR = _dashInvulnTimer > 0f ? (c.Radius + 0.25f) : c.Radius;
                    if (!c.HitPlayer && Vector2.Distance(_playerPos, c.Pos) <= checkR)
                    {
                        c.HitPlayer = true;
                        if (HandleMorganaPlayerHit(c.Pos, true, c.IsComet ? "morgana_comet" : "morgana_curse"))
                            return;
                    }
                }

                if (c.Elapsed >= c.WarningDuration + c.ActiveDuration)
                {
                    PlayMorganaFx("explosion", c.Pos, c.Radius / MorganaZoneArtRadius, 0.28f, -9927, 4);
                    _morganaCurseCircles.RemoveAt(i);
                }
            }
        }

        private void UpdateMorganaEclipseBeams(float worldDt, float bossDt)
        {
            if (IsFreezeSuperActive() && !_morganaFreezeBroken) return;

            Vector2 origin = _morganaPos + Vector2.up * 0.55f;
            Vector2 playerCenter = _playerPos + Vector2.up * 0.35f;
            float dt = bossDt > 0f ? bossDt : worldDt;
            _morganaBeamSparkCd = Mathf.Max(0f, _morganaBeamSparkCd - worldDt);
            _morganaBeamActivateFxCd = Mathf.Max(0f, _morganaBeamActivateFxCd - worldDt);

            bool anyActiveBeam = false;
            bool activatedThisTick = false;

            for (int i = _morganaEclipseBeams.Count - 1; i >= 0; i--)
            {
                MorganaEclipseBeam b = _morganaEclipseBeams[i];
                bool wasActive = b.Elapsed >= b.WarnDuration;
                b.Elapsed += dt;
                b.HitCooldown = Mathf.Max(0f, b.HitCooldown - worldDt);

                bool active = b.Elapsed >= b.WarnDuration;
                if (active)
                {
                    anyActiveBeam = true;
                    activatedThisTick |= !wasActive;
                    b.BaseAngle += b.AngularSpeed * dt;
                    Vector2 end = origin + new Vector2(Mathf.Cos(b.BaseAngle), Mathf.Sin(b.BaseAngle)) * b.Length;
                    float hitR = _dashInvulnTimer > 0f ? (b.Width * 0.65f + 0.35f) : (b.Width * 0.56f);
                    if (b.HitCooldown <= 0f && DistancePointToSegment(playerCenter, origin, end) <= hitR)
                    {
                        b.HitCooldown = 0.55f;
                        if (HandleMorganaPlayerHit(playerCenter, true, "morgana_beam"))
                            return;
                    }
                }

                if (b.Elapsed >= b.WarnDuration + b.ActiveDuration)
                    _morganaEclipseBeams.RemoveAt(i);
            }

            if (activatedThisTick && _morganaBeamActivateFxCd <= 0f)
            {
                _morganaBeamActivateFxCd = 0.35f;
                SpawnBurst(origin, 12, MorganaDangerRed);
                _audio?.PlayAt("boss_solarius_pillar", _morganaPos);
                if (CrimsonVfxSettings.ScreenShakeEnabled)
                    TriggerShake(0.16f, 0.14f);
            }
            else if (anyActiveBeam && CrimsonVfxSettings.DecorativeFxEnabled && _morganaBeamSparkCd <= 0f)
            {
                _morganaBeamSparkCd = 0.11f;
                SpawnBurst(origin, 2, MorganaDangerRed);
            }
        }

        private void GetMorganaMirageShots(out int shots, out float spreadDeg)
        {
            shots = _morganaIsNgPlusDuel ? 3 : 2;
            spreadDeg = _morganaIsNgPlusDuel ? 44f : 26f;
        }

        private static float GetMorganaMirageShotAngle(MorganaMirage m, int k, int shots, float spreadDeg)
        {
            float frac = shots > 1 ? ((float)k / (shots - 1) - 0.5f) : 0f;
            return m.AimAngle + frac * spreadDeg * Mathf.Deg2Rad;
        }

        private void UpdateMorganaMirages(float bossDt, float worldDt)
        {
            Color spectralTint = Color.Lerp(MorganaSignatureViolet, GameCatalog.Hex("#38bdf8"), 0.44f);
            bool phase3Awakened = _morganaDuelPhase >= 3;

            for (int i = _morganaMirages.Count - 1; i >= 0; i--)
            {
                MorganaMirage m = _morganaMirages[i];
                if (m == null || m.Go == null)
                {
                    _morganaMirages.RemoveAt(i);
                    continue;
                }

                m.LifeLeft -= worldDt;
                float fade = m.LifeLeft < 0.8f ? Mathf.Clamp01(m.LifeLeft / 0.8f) : 1f;
                float hover = Mathf.Sin(_morganaAnimT * 4.5f + m.Index * 2.1f) * 0.18f;
                m.Go.transform.position = new Vector3(m.Pos.x, m.Pos.y + hover, 0f);
                if (m.Sr != null)
                {
                    bool preShootMirage = m.Aimed;
                    float preProg = preShootMirage ? Mathf.Clamp01(1f - (m.FireCooldown / MorganaMinWarnSec)) : 0f;
                    MorganaAnimPose pose = preShootMirage ? MorganaAnimPose.PreShootWindup : MorganaAnimPose.IdleHover;
                    int frame = preShootMirage ? Mathf.Clamp(Mathf.FloorToInt(preProg * 4f), 0, 3) : _morganaAnimFrame;
                    Vector2 aim = preShootMirage ? new Vector2(Mathf.Cos(m.AimAngle), Mathf.Sin(m.AimAngle)) : _playerPos - m.Pos;
                    var clip = preShootMirage ? CharacterArtV2.Anim.Windup : CharacterArtV2.Anim.Fly;
                    Sprite view = DirectionalArt.Get("morgana", clip, frame, DirectionalArt.Facing(aim), awakened: phase3Awakened);
                    m.Sr.sprite = view != null ? view : MorganaDuelSpriteAtlas.GetSprite(pose, frame, phase3Awakened);
                    m.Sr.flipX = view == null && _playerPos.x < m.Pos.x;
                    float shimmer = 0.64f + 0.14f * Mathf.Sin(_morganaAnimT * 9.0f + m.Index * 2.4f);
                    Color tint = preShootMirage
                        ? Color.Lerp(spectralTint, MorganaDangerRed, 0.20f + 0.45f * preProg)
                        : spectralTint;
                    m.Sr.color = new Color(tint.r, tint.g, tint.b, (preShootMirage ? Mathf.Lerp(shimmer, 0.96f, preProg) : shimmer) * fade);
                    m.Go.transform.localScale = Vector3.one * ((MorganaUsesBossArt ? 0.95f : 1.15f) * (preShootMirage ? (1f + 0.12f * preProg) : 1f));
                }
                if (m.AuraGo != null && m.AuraSr != null)
                {
                    m.AuraGo.transform.position = new Vector3(m.Pos.x, m.Pos.y + 1.6f + hover * 0.5f, 0f);
                    m.AuraSr.sprite = MorganaFxArt.Loop("mirage_aura", _morganaAnimT + m.Index * 0.3f, 9f);
                    m.AuraSr.color = new Color(1f, 1f, 1f, 0.85f * fade);
                }

                if (bossDt > 0f)
                {
                    m.FireCooldown -= bossDt;
                    if (!m.Aimed && _morganaPreShootKind == MorganaPreShootKind.OrbFan)
                        m.FireCooldown = Mathf.Max(m.FireCooldown, MorganaMinWarnSec + 0.9f);
                    if (!m.Aimed && m.FireCooldown <= MorganaMinWarnSec)
                    {
                        // Visee verrouillee des le debut de l'annonce : quitter le couloir suffit
                        Vector2 aimTarget = (IsPlayerInvisible() ? WorldConfig.AltarPos : _playerPos) + Vector2.up * 0.35f;
                        Vector2 to = aimTarget - (m.Pos + Vector2.up * 0.6f);
                        m.AimAngle = Mathf.Atan2(to.y, to.x);
                        m.Aimed = true;
                    }
                    if (m.FireCooldown <= 0f)
                    {
                        Vector2 origin = m.Pos + Vector2.up * 0.6f;
                        GetMorganaMirageShots(out int shots, out float spread);
                        for (int k = 0; k < shots; k++)
                        {
                            float ang = GetMorganaMirageShotAngle(m, k, shots, spread);
                            SpawnMorganaOrb(origin, new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)), _morganaIsNgPlusDuel ? 7.8f : 7.0f, false);
                        }
                        m.Aimed = false;
                        if (CrimsonVfxSettings.DecorativeFxEnabled)
                            SpawnBurst(origin, 4, spectralTint);
                        _audio?.PlayAt("morgana_orb_cast", m.Pos);
                        m.FireCooldown = _morganaIsNgPlusDuel ? 3.15f : 3.85f;
                    }
                }

                if (m.LifeLeft <= 0f)
                {
                    SpawnBurst(m.Pos + Vector2.up * 0.5f, 8, spectralTint);
                    if (m.Go != null) Destroy(m.Go);
                    if (m.AuraGo != null) Destroy(m.AuraGo);
                    _morganaMirages.RemoveAt(i);
                }
            }
        }

        private void UpdateMorganaShockwaves(float dt)
        {
            if (IsFreezeSuperActive()) return;

            for (int i = _morganaShockwaves.Count - 1; i >= 0; i--)
            {
                MorganaShockwave w = _morganaShockwaves[i];
                w.CurrentRadius += w.Speed * dt;

                Vector2 rel = _playerPos - w.Center;
                float band = _dashInvulnTimer > 0f ? 1.05f : 0.68f;
                if (!w.HitPlayer && Mathf.Abs(rel.magnitude - w.CurrentRadius) <= band)
                {
                    if (w.Harmless)
                    {
                        w.HitPlayer = true;
                        PushPlayerFromMorganaWave(w.Center);
                    }
                    else if (!IsInMorganaShockwaveGap(rel, w.GapAngle))
                    {
                        w.HitPlayer = true;
                        if (HandleMorganaPlayerHit(_playerPos + Vector2.up * 0.25f, true, "morgana_shockwave"))
                            return;
                    }
                }

                if (w.CurrentRadius >= w.MaxRadius)
                    _morganaShockwaves.RemoveAt(i);
            }
        }

        private bool HandleMorganaPlayerHit(Vector2 hitPos, bool isHeavyAttack, string deathKey)
        {
            if (IsPlayerInTree() || HasPostTreeDropInvuln()) return false;

            if (_dashInvulnTimer > 0f)
            {
                TriggerMorganaCounterEclipse(hitPos);
                return false;
            }

            if (IsGodModeActive())
            {
                HandleMorganaGodModeImpact(hitPos, isHeavyAttack);
                return false;
            }

            if (_morganaCaptureImmune)
            {
                NoteMorganaCaptureHit(deathKey);
                return false;
            }

            TriggerDeath(EnemyKind.Exorcist, deathKey, "Morgana", hitPos);
            return true;
        }

        private void TriggerMorganaCounterEclipse(Vector2 fxPos)
        {
            TriggerPerfectDodge(fxPos, null);

            // 1) Si une Ancre d'Eclipse est active -> Eclair Dore qui la brise immediatement !
            if (TryBreakOneMorganaAnchorByCounterEclipse(fxPos))
                return;

            // 2) Sinon : Eclair Dore vers Morgana -> etourdit 0.85s + charge +4 fideles virtuels !
            _morganaStunTimer = Mathf.Max(_morganaStunTimer, 0.85f);
            _morganaHitFlashTimer = Mathf.Max(_morganaHitFlashTimer, 0.45f);
            CancelMorganaPreShoot();
            _morganaCounterStacks = Math.Min(2, _morganaCounterStacks + 1);
            int bonusTotal = _morganaCounterStacks * 4;

            Vector2 target = _morganaPos + Vector2.up * 0.85f;
            SpawnMorganaBloodStrikeBeam(_playerPos + Vector2.up * 0.5f, target, GameCatalog.Hex("#fef08a"), GameCatalog.Hex("#f59e0b"), 0.48f);
            SpawnBurst(target, 14, GameCatalog.Hex("#fde047"));
            SpawnFloatLabel(
                _playerPos + Vector2.up * 2.1f,
                CrimsonLoc.Pick6(
                    $"CONTRE-ECLIPSE ! +{bonusTotal} FIDELES",
                    $"COUNTER-ECLIPSE! +{bonusTotal} FOLLOWERS",
                    $"CONTRA-ECLIPSE! +{bonusTotal} FIELES",
                    $"KONTER-FINSTERNIS! +{bonusTotal} ANHAENGER",
                    $"CONTRO-ECLISSI! +{bonusTotal} FEDELI",
                    $"CONTRA-ECLIPSE! +{bonusTotal} FIEIS"),
                GameCatalog.Hex("#fde047"));
        }

        private void HandleMorganaGodModeImpact(Vector2 hitPos, bool isHeavyAttack)
        {
            TriggerGodModeBlockFx(hitPos);
            if (!isHeavyAttack || _morganaGodModeKnockCd > 0f) return;

            _morganaGodModeKnockCd = 1.15f;

            // Recul arcanique doux
            Vector2 pushDir = (_playerPos - hitPos).sqrMagnitude > 0.04f
                ? (_playerPos - hitPos).normalized
                : ((_playerPos - _morganaPos).sqrMagnitude > 0.04f ? (_playerPos - _morganaPos).normalized : Vector2.down);
            Vector2 pushed = _playerPos + pushDir * 2.2f;
            if (!IsPointBlocked(pushed.x, pushed.y, 0.55f))
            {
                _playerPos = pushed;
                ClampPlayerInsideMorganaArena();
                if (_playerGo != null)
                    _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
            }

            if (CrimsonVfxSettings.ScreenShakeEnabled)
                TriggerShake(0.20f, 0.22f);
            int dispersed = DisperseFollowersByMorganaHit(UnityEngine.Random.Range(2, 4));
            if (dispersed > 0)
            {
                SpawnFloatLabel(
                    _playerPos + Vector2.up * 2.2f,
                    CrimsonLoc.Pick6(
                        $"ECLIPSE ! -{dispersed} FIDELES",
                        $"ECLIPSE! -{dispersed} FOLLOWERS",
                        $"ECLIPSE! -{dispersed} FIELES",
                        $"FINSTERNIS! -{dispersed} ANHAENGER",
                        $"ECLISSI! -{dispersed} FEDELI",
                        $"ECLIPSE! -{dispersed} FIEIS"),
                    GameCatalog.Hex("#fb7185"));
            }
        }

        private int DisperseFollowersByMorganaHit(int maxToDisperse)
        {
            if (_followers.Count <= 0 || maxToDisperse <= 0) return 0;
            int toDrop = Math.Min(maxToDisperse, _followers.Count);
            int dropped = 0;

            for (int k = 0; k < toDrop && _followers.Count > 0; k++)
            {
                int idx = _followers.Count - 1;
                GirlEntity g = _followers[idx];
                _followers.RemoveAt(idx);
                if (g == null) continue;

                if (_state != null && g.Type != null && g.Type.Index >= 0 && g.Type.Index < _state.girlCounts.Length)
                    _state.girlCounts[g.Type.Index] = Math.Max(0, _state.girlCounts[g.Type.Index] - 1);

                g.Following = false;
                g.CharmProgress = 0f;
                if (g.HeartIndicatorSr != null) g.HeartIndicatorSr.enabled = false;
                Vector2 away = (g.Pos - _playerPos).sqrMagnitude > 0.04f ? (g.Pos - _playerPos).normalized : UnityEngine.Random.insideUnitCircle.normalized;
                _roamingGirls.Add(g);
                _panickedGirls[g] = new GirlPanicState
                {
                    PanicTimer = 2.8f,
                    RecharmLockTimer = 1.0f,
                    ZigZagTimer = 0.4f,
                    FleeDir = away,
                    LabelCooldown = 0.4f,
                    DustTimer = 0.1f
                };
                SpawnBurst(g.Pos + Vector2.up * 0.6f, 4, GameCatalog.Hex("#fb7185"));
                dropped++;
            }

            return dropped;
        }

        private static float DistancePointToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.0001f) return Vector2.Distance(p, a);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            Vector2 proj = a + ab * t;
            return Vector2.Distance(p, proj);
        }
    }
}
